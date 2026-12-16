"""Build a proposed inventory, without loading images, editing pins or installing components."""
from pathlib import Path
import hashlib, json, re, csv, xml.etree.ElementTree as ET, subprocess
from pe_imports import imports
base=Path(__file__).resolve().parents[1]
work=base/'artifacts'/'inventory'
work.mkdir(parents=True,exist_ok=True)
def read(name):
    return json.loads((base/'catalog'/name).read_text('utf-8-sig'))
def save(name,obj):
    (work/name).write_text(json.dumps(obj,ensure_ascii=False,indent=2)+'\n','utf-8',newline='\n')
def digest(path):
    with path.open('rb') as f: return hashlib.file_digest(f,'sha256').hexdigest()
prior=read('prior-selection.json')
# Local observations are never checked in. Produce this input on the developer's own host.
observation=base/'artifacts'/'investigation'/'Host-Observation.json'
if not observation.is_file():
    raise SystemExit('Run tools/Capture-ReadOnlyEvidence.ps1 before regenerating a proposed inventory.')
host=json.loads(observation.read_text('utf-8-sig'))
observation_tag='stock-'+host['capturedUtc'][:10]
roots={'pcmanager':Path(r'C:\Program Files\MI\XiaomiPCManager\5.8.1.140'),
       'service':Path(r'C:\Program Files (x86)\Timi Personal Computing\MiService\4.1.1.778')}
roots['device']=roots['service']/'MiDeviceService'
prefix={'pcmanager':'vendor/pcmanager/','service':'vendor/service/','device':'vendor/service/MiDeviceService/'}
items={}; queue=[]; links=[]; missing=[]
def add(root,name,reason,feature,pin=None,observed=None):
    name=name.replace('\\','/')
    if root=='service' and name.lower().startswith('mideviceservice/'):
        root='device';name=name.split('/',1)[1]
    if not re.fullmatch(r'[\w./_-]+',name) or '..' in name or name.startswith('/') or re.search(r'(?i)usermemory|cache\.json|\.log$|\.pem$|\.key$|token|\.dmp$',name):
        raise ValueError('Excluded source '+name)
    p=roots[root]/name
    if not p.is_file() or not p.resolve().is_relative_to(roots[root].resolve()):raise ValueError('Missing or redirected '+name)
    name=p.resolve().relative_to(roots[root].resolve()).as_posix()
    dest=prefix[root]+name
    key=dest.casefold()
    if key not in items:
        items[key]=dict(sourceRoot=root,sourceRelativePath=name,destination=dest,sha256=digest(p),bytes=p.stat().st_size,
            sourceVersion='5.8.1.140' if root=='pcmanager' else '4.1.1.778',feature=feature,reasons=set(),observations=set(),
            redistribution='not-confirmed-local-only',requiredness='not-proven-minimal')
        queue.append(key)
    item=items[key]
    if pin and pin.lower()!=item['sha256']:raise RuntimeError('Unexpected version at '+dest)
    if reason:item['reasons'].add(reason)
    if observed:item['observations'].add(observed)
    return item['destination']
for x in prior:
    for reason in x['reasons']:
        add(x['root'],x['path'],'candidate.1: '+reason,x['feature'],x['sha256'],'stock-2026-12-07' if x['observed'] else None)
initial=len(items)
for proc in host['processes']:
    for m in proc['modules']:
        # Observations annotate selected files. Never implicitly ingest a new module.
        key=(prefix[m['root']]+m['relativePath']).casefold()
        if key in items:add(m['root'],m['relativePath'],'Mapped by '+proc['name']+' on stock host',items[key]['feature'],observed=observation_tag)
extra=[
 ('pcmanager','OSDLauncher.exe','OSD','MiDeviceServiceEntry.dll references OSDLauncher.exe'),
 ('pcmanager','OSDUtility.exe','OSD','OSDLauncher.exe and SvrCModule.dll reference OSDUtility.exe'),
 ('pcmanager','OSD_resource.7z','OSD','Archive lists NewIntelligentMode, NewLongBatteryMode and WorkloadSilent/Speed images. Path lookup untraced.'),
 ('pcmanager','7z.dll','resources','SvrCModule.dll references 7z.dll. Dynamic use unverified.'),
 ('pcmanager','color_style.data','resources','SvrCModule.dll references color_style.data'),
 ('pcmanager','micfg.ini','resources','SvrCModule.dll references micfg.ini'),
 ('device','app_info.data','AI scheduling','MiScenarioRecognition.exe references app_info.data'),
 ('device','meeting_apps.json','scene classification','MiDeviceServiceEntry.dll references meeting_apps.json'),
 ('device','Platform.dll','AI scheduling','MiScenarioRecognition.exe references Platform.dll. Runtime branch not established.'),
 ('service','mi_oobe_cfg.ini','service configuration','MiService.exe references mi_oobe_cfg.ini'),
]
dynamic='D95E3E64965E156E4BBCFED86F9DFB69B436108C155F6690048D60F46A114EA6'
add('service','SSO_dat.dll','Stock MiService file-use observation and an SSO_SDK.dll literal. No login performed.','service-host',dynamic)
for ext in ('inf','cat','sys'):
    extra.append(('pcmanager','Drivers/Bus/XiaomiBusEnumerator.'+ext,'driver-candidate','Stock service and matching DriverStore package. Device binding and feature requirement unverified.'))
for r,n,f,why in extra:add(r,n,why,f)
plugins=[e.attrib['location'] for e in ET.parse(roots['device']/'plugins.xml').iter('plugin')]
for dll in plugins:
    if dll not in ('MKLDNNPlugin.dll','clDNNPlugin.dll'):raise ValueError('Review changed plugin list')
    add('device',dll,'plugins.xml declaration only. Separate legacy inference path, actual selection unknown.','legacy-plugin-candidate')
while queue:
    item=items[queue.pop(0)]
    r=item['sourceRoot'];p=roots[r]/item['sourceRelativePath']; dest=item['destination']
    normal,delay,arch,pe=imports(p)
    item.update(architecture=arch,imports=normal,delayImports=delay,pe=pe)
    for kind,names in (('PE-import',normal),('PE-delay-import',delay)):
        for dll in names:
            if not re.fullmatch(r'[\w.-]+',dll):raise ValueError(dll)
            target=p.parent/dll
            edge=dict(source=dest,kind=kind,name=dll)
            if target.is_file():
                out=add(r,target.relative_to(roots[r]).as_posix(),kind+' of '+dest,item['feature'])
                edge.update(target=out,resolution='same-folder')
            else:
                sysdir=Path(r'C:\Windows')/('System32' if arch=='x64' else 'SysWOW64')
                status='windows-api-set' if dll.lower().startswith(('api-ms-','ext-ms-')) else 'host-system-file' if (sysdir/dll).is_file() else 'host-driver-file' if (sysdir/'drivers'/dll).is_file() else 'unknown'
                if status=='unknown':missing.append(edge)
                edge.update(resolution=status)
            links.append(edge)
previous={r['destination'].casefold():r for r in read('vendor-manifest.json')['files']}
for item in items.values():
    old=previous.get(item['destination'].casefold())
    if old and old['sha256'].lower()==item['sha256'].lower():
        item['observations'].update(e for e in old.get('observations',[]) if e.startswith('stock-') and not e.startswith('stock-file-'))
    item['fileUsers']=[]
for report_name in ('Stock-File-Users.json','Stock-Adjacent-File-Users.json'):
    path=observation.parent/report_name
    if not path.exists():continue
    data=json.loads(path.read_text('utf-8-sig'))
    for rec in data.get('files',data.get('matches',[])):
        if rec.get('status',0) or not rec.get('sessionClosed',True):continue
        item=items.get(rec['file'].casefold())
        if not item or rec.get('sha256',item['sha256']).lower()!=item['sha256'].lower():continue
        allowed={'LocalPerformance','MiDeviceService','MiService','MiAIBrightness','MiScenarioRecognition','PerfWndHelper','OSDLauncher','OSDUtility'}
        labels=set(rec.get('observed',rec.get('holders',[])))|set(rec.get('serviceNames',rec.get('services',[])))
        consumers=sorted(allowed.intersection(labels))
        if not consumers:continue
        item['fileUsers']=sorted(set(item['fileUsers']).union(consumers))
        item['observations'].add('stock-file-user-'+data['utc'][:10])
        item['reasons'].add('Restart Manager associated this original file with '+', '.join(consumers)+'. Necessity remains unverified.')
for item in items.values():
    item['reasons']=sorted(item['reasons']);item['observations']=sorted(item['observations'])
    item['evidenceStatus']='stock-mapped' if observation_tag in item['observations'] else 'historical-stock-only' if item['observations'] else 'static-or-config-candidate'
    if item['fileUsers'] and item['evidenceStatus']!='stock-mapped':item['evidenceStatus']='stock-file-user'
    if item['feature']=='driver-candidate':item['evidenceStatus']='driver-package-candidate'
    if item['sourceRoot']=='device' and item['sourceRelativePath'] in ('MiAIBrightness.exe','OpenvinoWrapper.dll','AmbientLightSensor.dll','opencv_world4100.dll','openvino.dll','openvino_ir_frontend.dll','tbb12.dll','tbbbind_2_5.dll','tbbmalloc.dll') or item['sourceRelativePath'].startswith('openvino_'):
        item['feature']='AI brightness / inference'
    if item['sourceRelativePath'] in ('MiScenarioRecognition.exe','MiAISceneRecognition.dll','IPFWrapper.dll','PerfWndHelper.exe'):item['feature']='AI scheduling'
files=[items[k] for k in sorted(items)]
for edge in links:
    if 'target' in edge and items[edge['source'].casefold()]['architecture']!=items[edge['target'].casefold()]['architecture']:raise ValueError('Architecture mismatch '+str(edge))
# Use Windows version resources as data, never import or execute a vendor image.
save('version-input.json',[str(roots[f['sourceRoot']]/f['sourceRelativePath']) for f in files])
cmd="""[Console]::OutputEncoding=[Text.UTF8Encoding]::new($false)
$files=Get-Content version-input.json -Raw -Encoding utf8|ConvertFrom-Json
@(foreach($file in $files){$v=[Diagnostics.FileVersionInfo]::GetVersionInfo($file);[ordered]@{fileVersion=$v.FileVersion;productVersion=$v.ProductVersion}})|ConvertTo-Json -Compress"""
versions=json.loads(subprocess.check_output(['powershell.exe','-NoProfile','-NonInteractive','-Command',cmd],cwd=work).decode('utf-8-sig'))
for f,ver in zip(files,versions,strict=True):f.update(ver)
manifest=dict(schemaVersion=2,candidate='V2_Demo',sourceRoots={r:str(p) for r,p in roots.items()},runtimeApproved=False,originalBytesModified=False,
    files=files,edges=links,unresolvedImports=missing,
    exclusions=['personal preferences','userMemory.bin','cache.json','logs','credentials','startup backup','complete PC Manager UI'],
    limitations=['Stock image mappings do not demonstrate execution of a feature or candidate.','Same-folder PE resolution does not test dynamic loads. Host API sets and system files require guest validation.','Ownership, IPC, registry access, default/mutable configuration, network and hardware effects unverified.'])
save('vendor-manifest.json',manifest)
with (work/'Components.csv').open('w',encoding='utf-8-sig',newline='') as file:
    cols=['sourceRoot','sourceRelativePath','destination','sourceVersion','fileVersion','productVersion','feature','architecture','bytes','sha256','evidenceStatus','fileUsers','observations','reasons','imports','delayImports','requiredness','redistribution']
    writer=csv.DictWriter(file,cols,extrasaction='ignore')
    writer.writeheader()
    for row in files:writer.writerow({k:(' | '.join(v) if isinstance(v,list) else v) for k,v in row.items()})
summary=dict(priorRecords=len(prior),priorDistinct=initial,selected=len(items),added=len(items)-initial,bytes=sum(x['bytes'] for x in files),localImports=sum('target' in x for x in links),externalImports=sum('target' not in x for x in links),delayImports=sum(x['kind']=='PE-delay-import' for x in links),unknownImports=len(missing),
    levels={l:sum(x['evidenceStatus']==l for x in files) for l in sorted(set(x['evidenceStatus'] for x in files))})
save('selection.json',summary)
print(json.dumps(summary))
if missing:print(missing);raise SystemExit(2)
