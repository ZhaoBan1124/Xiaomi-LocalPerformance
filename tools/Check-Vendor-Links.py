"""Read only the pinned V2_Demo runtime, inspect PE imports, exports, and selected references.
Requires Python 3.10+ and optionally an explicit path to Visual Studio dumpbin.exe.
No vendor image is loaded as executable code. Reports are written to stdout.
"""
import argparse
import bisect
import collections
import hashlib
import json
import re
import struct
import subprocess
import xml.etree.ElementTree as ET
from pathlib import Path

PIN = "945e9e2caf1ca98a0b0723f5dc098e7f9966188609b06bba49e34d732a4031e1"

def sha(data):
    return hashlib.sha256(data).hexdigest()

def require(condition, why):
    if not condition:
        raise ValueError(why)

class Image:
    """Parse on-disk sections, named/ordinal thunks, exception ranges and exports."""
    def __init__(self, data):
        self.b = data
        pe = self.d(0x3c)
        require(data[:2] == b'MZ' and data[pe:pe+4] == b'PE\0\0','Bad PE')
        opt = pe+24
        self.wide = self.w(opt)==0x20b
        self.width = 8 if self.wide else 4
        self.arch = 'x64' if self.wide else 'x86'
        require(self.w(pe+4)==(0x8664 if self.wide else 0x14c),'Bad machine')
        self.base = self.ptr(opt+(24 if self.wide else 28))
        self.dd = opt+(112 if self.wide else 96)
        self.sec = []
        for i in range(self.w(pe+6)):
            pos = opt+self.w(pe+20)+40*i
            self.sec.append((self.d(pos+12),self.d(pos+16),self.d(pos+20)))
    def ptr(self,i):return struct.unpack_from('<Q' if self.wide else '<I',self.b,i)[0]
    def w(self,i):return struct.unpack_from('<H',self.b,i)[0]
    def d(self,i):return struct.unpack_from('<I',self.b,i)[0]
    def raw(self,rva):
        for start,size,offset in self.sec:
            if start<=rva<start+size:return offset+(rva-start)
        raise ValueError('Unmapped RVA')
    def va(self,offset):
        for start,size,raw in self.sec:
            if raw<=offset<raw+size:return self.base+start+(offset-raw)
        return None
    def string(self,rva):
        p=self.raw(rva)
        return self.b[p:self.b.index(b'\0',p)].decode('ascii')
    def directory(self,num):return struct.unpack_from('<II',self.b,self.dd+num*8)
    def ranges(self):
        p,length=self.directory(3)
        if not self.wide or not p:return []
        start=self.raw(p)
        return sorted(struct.unpack_from('<II',self.b,i) for i in range(start,start+length-11,12))
    def imports(self):
        for num,stride in [(1,20),(13,32)]:
            rva,length=self.directory(num)
            if not rva:continue
            start=self.raw(rva)
            for pos in range(start,start+length,stride):
                if num==1:
                    name,iat,lookup=self.d(pos+12),self.d(pos+16),self.d(pos) or self.d(pos+16)
                else:
                    name,iat,lookup=self.d(pos+4),self.d(pos+12),self.d(pos+16)
                    if name:require(self.d(pos)&1,'Unsupported delay descriptor')
                if not name:break
                dll=self.string(name)
                pos2=self.raw(lookup)
                index=0
                entries=[]
                while True:
                    val=self.ptr(pos2+index*self.width)
                    if not val:break
                    symbol=('#'+str(val&0xffff)) if val>>(self.width*8-1) else self.string(val+2)
                    entries.append((self.base+iat+index*self.width,symbol))
                    index+=1
                yield ('PE-import' if num==1 else 'PE-delay-import'),dll,entries
    def exports(self):
        rva,length=self.directory(0)
        exports={}
        if not rva:return exports
        p=self.raw(rva)
        first,count,named,values,names,ordinals=struct.unpack_from('<IIIIII',self.b,p+16)
        for i in range(count):
            target=self.d(self.raw(values)+i*4)
            if not target:continue
            exports['#'+str(i+first)]=self.string(target) if rva<=target<rva+length else ''
        for i in range(named):
            name=self.string(self.d(self.raw(names)+i*4))
            idx='#'+str(self.w(self.raw(ordinals)+i*2)+first)
            if idx in exports:exports[name]=exports[idx]
        return exports

class WindowsFiles:
    def __init__(self, root):
        self.root = root.resolve(strict=True)
        self.images={}
        self.records={}
        self.missing=[]
        self.counts=collections.Counter()
        self.forwarded=collections.Counter()
    def check(self,arch,source,dll,kind,items,driver=False):
        require(re.fullmatch(r'[A-Za-z0-9_.-]+',dll) and '..' not in dll,'Invalid system leaf')
        key=arch+'/'+('drivers/' if driver else '')+dll.lower()
        p=self.root/('System32' if arch=='x64' else 'SysWOW64')/('drivers' if driver else '')/dll
        if key not in self.images:
            row={'image':key,'status':'unreadable','sha256':None}
            symbols=None
            try:
                payload=p.read_bytes()
                image=Image(payload)
                row['sha256']=sha(payload)
                if image.arch==arch:
                    symbols=image.exports()
                    row['status']='table-read'
                else:row['status']='wrong-architecture'
            except FileNotFoundError:row['status']='missing'
            except (OSError,ValueError,IndexError,struct.error):pass
            self.records[key]=row
            self.images[key]=symbols
        exports=self.images[key]
        for _,symbol in items:
            self.counts[kind]+=1
            if exports is None or symbol not in exports:
                self.missing.append(dict(source=source,library=key,symbol=symbol,kind=kind))
            elif exports[symbol]:self.forwarded[kind]+=1
    def report(self):
        return dict(scope='This Windows installation only. Host images are not included in the installer. First-level exports and private CRT forwarders only. No resolution of API sets, deeper host forwarders, runtime registrations or actual loader choices.',
            uniqueImages=len(self.records),totalSymbolsByKind=dict(self.counts),hostSymbolsForwardedAgain=dict(self.forwarded),
            missing=self.missing,allRequestedEntriesFound=not self.missing,images=[self.records[k] for k in sorted(self.records)])

def closure(root, catalog, windows=None):
    entries={f['destination']:f for f in catalog['files']}
    for name,row in entries.items():
        b=(root/name).read_bytes()
        require(sha(b)==row['sha256'].lower(), 'Mismatch in '+name)
    edges={(e['source'],e['kind'],e['name'].lower()):e for e in catalog['edges']}
    require(len(edges)==len(catalog['edges']),'Repeated import descriptions')
    cache={}
    result=[]
    by_type=collections.Counter()
    external=collections.Counter()
    missing=[]
    forward=[]
    for src,entry in entries.items():
        if not entry['architecture']:continue
        img=Image((root/src).read_bytes())
        require(img.arch==entry['architecture'],'Source architecture '+src)
        # The catalog has one edge per module, but a PE may split its imports
        # across multiple descriptors. Retain every thunk, including duplicates.
        groups={}
        for kind,dll,thunks in img.imports():
            key=(kind,dll.casefold())
            groups.setdefault(key,(dll,[]))[1].extend(thunks)
        for (kind,_),(dll,items) in groups.items():
            edge=edges.pop((src,kind,dll.lower()))
            if 'target' not in edge:
                external[edge['resolution']]+=len(items)
                if windows and edge['resolution']!='windows-api-set':
                    windows.check(img.arch,src,dll,kind,items,edge['resolution']=='host-driver-file')
                continue
            target=edge['target']
            if target not in cache:
                peer=Image((root/target).read_bytes())
                require(peer.arch==img.arch,'Target architecture '+target)
                cache[target]=peer.exports()
            symbols=cache[target]
            result.append(dict(source=src,target=target,kind=kind,symbols=len(items),ordinals=sum(1 for _,s in items if s.startswith('#'))))
            for _,symbol in items:
                by_type[kind]+=1
                if symbol not in symbols:
                    missing.append(dict(source=src,target=target,symbol=symbol))
                elif symbols[symbol]:
                    forward.append(dict(source=src,target=target,symbol=symbol,redirect=symbols[symbol]))
                    if windows:
                        label,entryName=symbols[symbol].rsplit('.',1)
                        windows.check(img.arch,src,label+'.dll','private-forwarder',[(0,entryName)])
    require(not edges,'Unseen catalog edges')
    return dict(scope='File-level private name/ordinal matches, including delay-load imports. Windows system APIs and forwarder destinations were not checked. No loading, registration, IPC or execution.',
                catalogSha256=PIN,filesHashed=len(entries),peFiles=sum(1 for f in entries.values() if f['architecture']),
                privateEdges=len(result),privateImagesExporting=len(cache),privateSymbols=sum(by_type.values()),
                privateSymbolsByKind=dict(by_type),privateOrdinalImports=sum(x['ordinals'] for x in result),externalSymbolsByCatalogClass=dict(external),
                matchedPrivateSymbols=sum(by_type.values())-len(missing),missing=missing,forwarders=forward,
                allPrivateSymbolsPresent=not missing,edges=result)

PC='vendor/pcmanager/'
SVC='vendor/service/'
DEV=SVC+'MiDeviceService/'
PIPE=r'\\.\pipe\E09DF953-5B84-4CB7-A23B-969218E24781'
HELPER=r'\\.\pipe\miperf_helper_share_data'
REG=['Software\\Timi Personal Computing\\Update\\Clients\\','InstallPath','XiaomiPCManager','MiService','MiDeviceService']
SELECTED={
    PC+'SvrCModule.dll': REG+[PIPE,'micfg.ini','color_style.data','OSDUtility.exe','DecepticonPowerRemove.xml','7z.dll'],
    PC+'OSDLauncher.exe':['OSDUtility.exe'],
    PC+'OSDUtility.exe':REG+[PIPE,'MiDisFre.ini','osd_log.properties','MiOSD.MiOSDEventInfo','OSD_resource.7z'],
    SVC+'MiService.exe':REG+['miservice.properties','mi_oobe_cfg.ini','MiUserLogon.exe'],
    DEV+'MiDeviceService.exe':REG+['MiDeviceServiceEntry.dll'],
    DEV+'MiDeviceServiceEntry.dll':REG+[PIPE,'MiScenarioRecognition.exe','MiAIBrightness.exe','MiScenarioRecognitioncfg.ini',
       'MiSmartSceneConfig.ini','MiSmartTuning.exe','MiSceneRecognitionService.exe','meeting_apps.json','sys_perf_amd_tab.data','OSDLauncher.exe','OSDUtility.exe'],
    DEV+'MiScenarioRecognition.exe':[PIPE,HELPER,'MiScenarioRecognitioncfg.ini','PerfWndHelper.exe','app_info.data','public_configuration_parameters.data',
       'scene_configuration_parameters.data','sys_perf_tab.data','sys_ret_levels_tab.data','sys_perf_amd_tab.data','IPFWrapper.dll','Platform.dll'],
    DEV+'PerfWndHelper.exe':[HELPER],
    DEV+'MiAIBrightness.exe':[PIPE,'bright3.xml','bright3.bin','userMemory.bin','AmbientLightSensor.dll','OpenvinoWrapper.dll'],
    DEV+'MiAISceneRecognition.dll':['ScenariRecognition.xml','ScenariRecognition.bin','OpenvinoWrapper.dll'],
    DEV+'OpenvinoWrapper.dll':['openvino.dll','CPU','GPU','NPU'],
}
OSAPI=set(('GetModuleFileNameW GetModuleFileNameA LoadLibraryW LoadLibraryExW GetProcAddress '
           'OpenServiceW StartServiceW StartServiceCtrlDispatcherW RegisterServiceCtrlHandlerW '
           'RegOpenKeyExW RegQueryValueExW RegGetValueW RegSetValueExW GetPrivateProfileStringW '
           'GetFileAttributesW CreateProcessW CreateProcessAsUserW CreateFileW WaitNamedPipeW '
           'SetNamedPipeHandleState TransactNamedPipe CreateNamedPipeW ConnectNamedPipe DisconnectNamedPipe').split())
INTERFACES={'openvinowrapper.dll':('Init','SetInferenceTensor','RequestInference','UnInit'),
            'miaiscenerecognition.dll':('Init','StartSceneRecognition','StopSceneRecognition','UnInit'),
            'ambientlightsensor.dll':('RegisterLuxNotify',),
            'openvino.dll':('read_model','compile_model','get_input_tensor','get_output_tensor','create_infer_request','start_async','wait')}
DISASM=re.compile(rb'^ +([0-9a-fA-F]{8,16}):\s+(call|jmp|lea|push|mov)\s+(.*)')
MEM=re.compile(rb'\[([0-9a-fA-F]{7,16})h\]')
IMM=re.compile(rb'(?:^|,)([0-9a-fA-F]{7,16})h$')
DIRECT=re.compile(rb'^[0-9a-fA-F]{8,16}$')

def literals(image,words):
    # An exact NUL-terminated value, optionally with one leading backslash.
    # A suffix may also be referenced explicitly. No case folding or fuzzy matching.
    refs=collections.defaultdict(set)
    for text in words:
        for value in (text,'\\'+text):
            for enc in ('ascii','utf-16le'):
                target=(value+'\0').encode(enc)
                i=0
                while True:
                    i=image.b.find(target,i)
                    if i<0:break
                    address=image.va(i)
                    if address is not None:refs[address].add(value)
                    i+=1
    return refs

def inspect_sites(path,name,words,dumpbin):
    img=Image(path.read_bytes())
    ranges=img.ranges()
    starts=[s for s,e in ranges]
    def region(address):
        n=address-img.base
        j=bisect.bisect_right(starts,n)-1
        if j>=0 and n<ranges[j][1]:return starts[j]
        return None
    text=literals(img,words)
    imports={}
    for kind,dll,thunks in img.imports():
        for addr,symbol in thunks:
            label=symbol.split('@')[0].lstrip('?')
            if symbol in OSAPI or label in INTERFACES.get(dll.lower(),()):
                imports[addr]=dll+'!'+label
    sites=collections.defaultdict(list)
    calls=collections.defaultdict(set)
    named=collections.defaultdict(set)
    literal_sites=collections.defaultdict(set)
    with subprocess.Popen([str(dumpbin),'/NOLOGO','/DISASM:NOBYTES',str(path)],stdout=subprocess.PIPE) as process:
        for line in process.stdout:
            if b'[' not in line and b'call ' not in line and (img.wide or b'h' not in line):continue
            m=DISASM.match(line)
            if not m:continue
            op=m.group(2)
            arg=m.group(3).strip()
            ma=MEM.search(arg)
            if not ma and not img.wide:ma=IMM.search(arg)
            if not ma:
                if op==b'call' and ranges and DIRECT.fullmatch(arg):
                    to=region(int(arg,16))
                    if to is not None:
                        fr=region(int(m.group(1),16))
                        if fr is not None and fr!=to:calls[fr].add(to)
                continue
            target=int(ma.group(1),16)
            if op in (b'call',b'jmp') and target in imports:
                found=(imports[target],)
                bucket=named
            elif op in (b'lea',b'mov',b'push') and target in text:
                found=sorted(text[target])
                bucket=literal_sites
            else:continue
            pc=int(m.group(1),16)
            anchor=region(pc)
            for item in found:
                bucket[anchor].add(item)
                sites[item].append([hex(pc-img.base),hex(anchor) if anchor is not None else None])
        require(process.wait()==0,'Disassembly failed: '+name)
    groups=[]
    for anchor in sorted(x for x in literal_sites if x is not None):
        immediate=sorted(named.get(anchor,set()))
        children=[]
        for child in sorted(calls.get(anchor,set())):
            other=sorted(named.get(child,set()))
            if other:children.append(dict(rangeRva=hex(child),imports=other))
        groups.append(dict(rangeRva=hex(anchor),literals=sorted(literal_sites[anchor]),sameRangeImports=immediate,oneDirectCall=children))
    return dict(image=name,sha256=sha(img.b),arch=img.arch,exceptionRanges=len(ranges),
                selectedImportSiteCounts={label:len(sites.get(label,[])) for label in sorted(set(imports.values()))},
                literalSites={label:sites[label] for label in sorted(sites) if '!' not in label},
                importSiteSamples={label:sites[label][:12] for label in sorted(sites) if '!' in label},coReferences=groups)

def models(root):
    result=[]
    for name in ('bright3','ScenariRecognition'):
        graph=(root/DEV/(name+'.xml')).read_bytes()
        data=(root/DEV/(name+'.bin')).read_bytes()
        try:
            ET.fromstring(graph)
            parsed=True
        except (ET.ParseError,ValueError,LookupError):
            parsed=False
        result.append(dict(stem=name,xmlBytes=len(graph),xmlSha256=sha(graph),binBytes=len(data),binSha256=sha(data),plainXmlParsed=parsed,
            pairing='same basename and catalog references only',graphAndWeightsValidated=False))
    return result

def main():
    parser=argparse.ArgumentParser(description=__doc__)
    parser.add_argument('runtime',type=Path)
    opts=parser.add_mutually_exclusive_group()
    opts.add_argument('--windows-root',type=Path,help='Optional local Windows root for a separate host export report.')
    opts.add_argument('--dumpbin',type=Path,help='Path to trusted Visual Studio dumpbin.exe, for additional call-site checks.')
    args=parser.parse_args()
    root=args.runtime.resolve(strict=True)
    raw=(root/'vendor-manifest.json').read_bytes()
    require(sha(raw)==PIN,'Unexpected manifest')
    cat=json.loads(raw.decode('utf-8-sig'))
    windows=WindowsFiles(args.windows_root) if args.windows_root else None
    report=closure(root,cat,windows)
    if args.dumpbin:
        dump=args.dumpbin.resolve(strict=True)
        require(dump.name.lower()=='dumpbin.exe','Use Visual Studio dumpbin.exe')
        images=[inspect_sites(root/key,key,words,dump) for key,words in SELECTED.items()]
        output=dict(scope='Static references in selected images. Rows in site arrays hold instruction RVA and enclosing x64 exception range RVA, or null for unknown. Import samples capped at 12 per label. A co-reference or call to a child does not establish argument flow, branch execution or endpoint ownership. No decryption, model load, IPC, service, driver or hardware operation.',
            catalogSha256=PIN,toolSha256=sha(dump.read_bytes()),models=models(root),images=images)
    elif windows:output=windows.report()
    else:output=report
    print(json.dumps(output,indent=2))
    if not report['allPrivateSymbolsPresent'] or (windows and windows.missing):raise SystemExit(2)
if __name__=='__main__':main()
