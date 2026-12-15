"""Check a staged runtime in isolation. Reads PE tables and resources as bytes, never executes a vendor image."""
from pathlib import Path
from collections import Counter, defaultdict
import hashlib, json, sys, io, struct, zipfile
from pe_imports import imports
root=Path(sys.argv[1]).resolve()
def require(ok,msg):
    if not ok: raise ValueError(msg)
def read(name):return json.loads((root/name).read_text('utf-8-sig'))
def digest(path):
    with path.open('rb') as f:return hashlib.file_digest(f,'sha256').hexdigest()
catalog=read('vendor-manifest.json')
plan=read('deployment-plan.json')
entries={f['destination'].casefold():f for f in catalog['files']}
require(len(entries)==len(catalog['files']),'case collision')
require(plan['candidate']==catalog['candidate']=='V2_Demo' and not plan['approved'] and not catalog['runtimeApproved'],'wrong identity')
require(all(plan[k] is False for k in ('automaticServiceRegistration','automaticDriverInstallation','reuseExistingVendorServices','writeVendorRegistry')),'unexpected activation')
actual=set()
for path in root.rglob('*'):
    require(not path.is_symlink() and not path.is_junction(),'redirected entry')
    if path.is_file():actual.add(path.relative_to(root).as_posix().casefold())
require(actual==set(entries)|{'vendor-manifest.json','deployment-plan.json'},'runtime file set mismatch')
routes=defaultdict(set)
pe_total=0;edges=Counter();names=defaultdict(set);architectures=Counter()
for key,item in entries.items():
    p=root/item['destination'];require(p.resolve().is_relative_to(root),'escaping tree')
    require(digest(p)==item['sha256'] and p.stat().st_size==item['bytes'],key)
    normal,delay,arch,pe=imports(p)
    require((arch,normal,delay)==(item['architecture'],item['imports'],item['delayImports']),'import list differs '+key)
    if arch:pe_total+=1;architectures[arch]+=1
    for kind,table in [('PE-import',normal),('PE-delay-import',delay)]:
        for name in table:
            target=(p.parent/name).relative_to(root).as_posix().casefold()
            if target in entries:
                require(arch==entries[target]['architecture'],'cross-architecture import')
                routes[key].add(target)
            else:names[arch].add(name.lower())
            edges[(key,kind,name,target if target in entries else None)]+=1
source=Counter((x['source'].casefold(),x['kind'],x['name'],x.get('target','').casefold() or None) for x in catalog['edges'])
require(source==edges,'edge list differs')
def reachable(seeds):
    pending=[n.casefold() for n in seeds];seen=set()
    while pending:
        node=pending.pop()
        require(node in entries,'missing file '+node)
        if node in seen:continue
        seen.add(node);pending.extend(routes[node]-seen)
    return dict(entries=len(seen),bytes=sum(entries[n]['bytes'] for n in seen),privateFiles=[entries[n]['destination'] for n in sorted(seen)])
traces={name:reachable(paths) for name,paths in plan['featureFiles'].items()}
for s in plan['serviceCandidates']:
    main=s['binary'];require(entries[main.casefold()]['architecture']==s['architecture'],'wrong service architecture')
    traces[s['name']]=reachable([main]+([s['entryLibrary']] if 'entryLibrary' in s else []))
for d in plan['driverCandidates']:traces[d['name']]=reachable(d['files'])
traces['declaredLegacyPlugins']=reachable(['vendor/service/MiDeviceService/'+n for n in ('MKLDNNPlugin.dll','clDNNPlugin.dll')])
# Locate the named ZIPRES directory and resource 109 from the PE data directory.
b=(root/'vendor/pcmanager/SvrCModule.dll').read_bytes()
def u32(n):return struct.unpack_from('<I',b,n)[0]
def u16(n):return struct.unpack_from('<H',b,n)[0]
pe=u32(60);opt=pe+24
require(u16(opt)==0x20b,'unexpected PE type')
def rva(x):
    for i in range(u16(pe+6)):
        s=opt+u16(pe+20)+40*i
        if u32(s+12)<=x<u32(s+12)+u32(s+16):return x-u32(s+12)+u32(s+20)
    raise ValueError('unmapped resource')
res=rva(u32(opt+112+2*8))
def directory(offset):
    result={}
    for i in range(u16(offset+12)+u16(offset+14)):
        entry=offset+16+i*8;k=u32(entry);v=u32(entry+4)
        if k&0x80000000:
            p=res+(k&0x7fffffff)
            k=b[p+2:p+2+2*u16(p)].decode('utf-16le')
        result[k]=res+(v&0x7fffffff)
    return result
zipres=directory(directory(res)['ZIPRES'])[109]
languages=directory(zipres)
record=next(iter(languages.values()));off=rva(u32(record));size=u32(record+4)
require(size==241884,'ZIPRES length changed')
payload=b[off:off+size]
z=zipfile.ZipFile(io.BytesIO(payload));require(z.testzip() is None,'embedded archive CRC')
require('xml/DecepticonPowerRemove.xml' in z.namelist(),'missing original alert XML')
exports=rva(u32(opt+112));pointers=rva(u32(exports+32))
exported=[]
for i in range(u32(exports+24)):
    a=rva(u32(pointers+4*i));exported.append(b[a:b.index(b'\0',a)].decode('ascii'))
factory=[name for name in exported if name.startswith(('?CreateModule@ModuleFactory','?DestroyModule@ModuleFactory'))]
require(len(factory)==2,'module factory exports missing')
summary=dict(scope='Static file-only audit of staged tree. No original directories, service, IPC, driver or vendor code invoked by this verifier. Candidate startup and clean-system availability unverified.',
             passed=True,files=len(entries),bytes=sum(f['bytes'] for f in entries.values()),images=pe_total,architectures=dict(architectures),
             internalEdges=sum(v for k,v in edges.items() if k[-1]),externalEdges=sum(v for k,v in edges.items() if not k[-1]),
             externalNamesByArchitecture={k:sorted(v) for k,v in names.items()},factoryExportNames=factory,
             duiLib=dict(type='ZIPRES',id=109,bytes=size,sha256=hashlib.sha256(payload).hexdigest(),members=len(z.namelist()),crcVerified=True,alertXml='xml/DecepticonPowerRemove.xml'),
             groups=traces,limitations=['Per-group totals overlap and include normal and delay imports. Only edges resolved in the same folder are traversed.','External names are requirements to investigate, not clean OS results.','File equality does not show that encrypted or opaque model content can be loaded or executed.'])
Path(sys.argv[2]).write_text(json.dumps(summary,indent=2)+'\n','utf-8')
print(json.dumps({k:v for k,v in summary.items() if k not in ('groups','externalNamesByArchitecture','limitations','factoryExportNames')}))
