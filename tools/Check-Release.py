"""Verify the local V2_Demo release tree. Reads existing bytes only."""
from pathlib import Path
from collections import Counter
import os,sys,json,re,zipfile,io,struct,hashlib,posixpath,subprocess
base=Path(sys.argv[1]).resolve() if len(sys.argv)>1 else Path(__file__).resolve().parents[1]
out=base if (base/'Payload-SHA256.json').is_file() else base/'deliverables'
src=out.parent/'source'
def read(path):return json.loads(path.read_text('utf-8-sig'))
def sha(b):return hashlib.sha256(b).hexdigest()
def require(ok,why):
    if not ok:raise ValueError(why)
def normalized(p):
    p=p.replace('\\','/')
    require(p.isascii() and not p.startswith('/') and ':' not in p and '..' not in p.split('/'),'path '+p)
    return p
def inventory(z):
    names={normalized(n):n for n in z.namelist() if not n.endswith(('/','\\'))}
    require(len(names)==len(set(n.lower() for n in names))==len(z.infolist()),'archive duplicate/extra entries')
    return names
identity=os.environ.get('USERNAME','')
profile_fragments=['\\Users\\'+identity,'/Users/'+identity,'\\\\Users\\\\'+identity,'/home/'+identity]
banned={'usermemory.bin','cache.json','appearance.json','hotkeys.json','last-confirmed-state.json','auth.json','token.json','.env'}
def inspect(name,b):
    require(not any(part.lower() in banned|{'startup-backup','logs','webview','private','.git'} for part in name.split('/')),'private file '+name)
    require(not name.lower().endswith(('.log','.dmp','.pdb','.pem','.key','.private.json','.sqlite','.db','.bak','.lnk')),'private suffix '+name)
    for item in profile_fragments:
        require(not identity or all(item.encode(enc) not in b for enc in ('utf-8','utf-16le')),'local profile in '+name)
def links(files):
    total=0
    for name,data in files.items():
        if not name.endswith('.md'):continue
        t=data.decode('utf-8-sig')
        for target in re.findall(r'\]\(([^)\s]+)\)|(?:href|src)="([^"]+)"',t):
            dest=(target[0] or target[1]).split('#')[0]
            if not dest or '://' in dest:continue
            key=posixpath.normpath(posixpath.join(posixpath.dirname(name),dest))
            require(key in files,f'{name} missing {key}')
            total+=1
    require('language-en-active.svg' in files['README.md'].decode() and 'language-zh-CN-inactive.svg' in files['README.md'].decode(),'English button')
    require('language-en.svg' in files['README.zh-CN.md'].decode() and 'language-zh-CN.svg' in files['README.zh-CN.md'].decode(),'Chinese button')
    return total
# Offline audit. Do not import code from the package, run applications or contact a service.
release='V2.0.0.4';build='2.0.5.0';stem='Xiaomi-LocalPerformance-'+release+'-Demo-'
def evidence(name):return read(out/'evidence'/(name+'.json'))
def member_set(z):
    names=inventory(z)
    require(all('..' not in k.split('/') and not k.startswith('/') and posixpath.normpath(k)==k for k in names),'archive paths')
    return names
def checksum_index():
    actual={p.relative_to(out).as_posix() for p in out.rglob('*') if p.is_file()}
    names=set()
    for line in (out/'SHA256SUMS.txt').read_text('ascii').splitlines():
        h,rel=line.split('  ',1);n=normalized(rel);f=out/n
        require(re.fullmatch('[A-Fa-f0-9]{64}',h) and n not in names and f.is_file() and f.resolve()==f and f.resolve().is_relative_to(out),'inventory '+n)
        with f.open('rb') as u: require(hashlib.file_digest(u,'sha256').hexdigest()==h.lower(),'digest '+n)
        names.add(n)
    require(actual==names|{'SHA256SUMS.txt'},'unlisted or missing files')
    return len(names)
count=checksum_index()
exe=out/(stem+'Setup.exe');archive=out/(stem+'Source.zip')
blob=exe.read_bytes();setup=sha(blob)
pe=struct.unpack_from('<I',blob,60)[0]
require(blob[pe:pe+6]==b'PE\0\0d\x86' and struct.unpack_from('<H',blob,pe+92)[0]==2,'x64 GUI')
for path in [exe,archive]:
    require((out/(path.name+'.sha256')).read_text('ascii').strip().lower().split()==[sha(path.read_bytes()),path.name.lower()],'sidecar')
manifest=read(out/'Vendor-Manifest.json')
plan=read(out/'Deployment-Plan.json')
require(len(manifest['files'])==145 and not manifest['runtimeApproved'] and not manifest['originalBytesModified'],'vendor contract')
require(all(plan[k] is False for k in ('approved','automaticServiceRegistration','automaticDriverInstallation','reuseExistingVendorServices','writeVendorRegistry')),'unauthorized operation')
require(plan['diagnosticPolicy']['communication']['allowBroadcastAck'] is False and plan['diagnosticPolicy']['communication']['moduleTypes']==[3,0,17,18,21],'protocol')
off=blob.index(b'PK\x03\x04');length=struct.unpack_from('<I',blob,off-4)[0]
payloadBytes=blob[off:off+length];payload=read(out/'Payload-SHA256.json')
vendor={'runtime/'+r['destination']:r for r in manifest['files']}
require(len(vendor)==145,'inventory collision')
with zipfile.ZipFile(io.BytesIO(payloadBytes)) as z:
    paths=member_set(z)
    require(z.read(paths['SHA256.json'])==(out/'Payload-SHA256.json').read_bytes(),'packaged inventory')
    require(len(paths)==len(payload)+1 and set(paths)=={'SHA256.json'}|{f['path'] for f in payload},'payload identity')
    require(set(n for n in paths if n.startswith('runtime/vendor/'))==set(vendor),'unexpected vendor material')
    files={}
    for row in payload:
        name=row['path'];data=z.read(paths[name]);inspect(name,data)
        require(sha(data)==row['sha256'].lower(),name)
        if name in vendor:
            require(vendor[name]['sha256'].lower()==sha(data) and len(data)==vendor[name]['bytes'],name)
        else:files[name]=data
    require(files['version.txt'].decode('utf-8-sig').strip()==release,'version')
    exeLinks=links(files)
    for k in ['Vendor-Manifest.json','Deployment-Plan.json']:
        require((out/k).read_bytes()==files['runtime/'+k.lower()],k)
    for k in files:
        if k.endswith('.md') or k.startswith(('assets/','docs/','ui/','catalog/','licenses/')):
            require((out/k).read_bytes()==files[k],'external copy '+k)
with zipfile.ZipFile(archive) as z:
    paths=member_set(z)
    sources={n:z.read(path) for n,path in paths.items()}
    allowed=sources['catalog/source-files.txt'].decode('utf-8-sig').splitlines()
    require(sorted(paths)==allowed and len(set(n.casefold() for n in paths))==len(paths),'source allowlist')
    vendorHashes={k['sha256'].lower() for k in vendor.values()}
    for n,b in sources.items():
        inspect(n,b)
        require(not n.lower().endswith(('.dll','.exe','.sys','.cat','.inf','.bin','.onnx','.dat','.7z','.zip','.pfx')) and not n.startswith(('runtime/','work/','evidence/')),'excluded '+n)
        require(sha(b) not in vendorHashes and not b.startswith((b'MZ',b'PK\x03\x04')),'binary in source')
        if (src/'catalog/source-files.txt').is_file():
            require((src/n).read_bytes()==b,'source differs '+n)
    sourceLinks=links(sources)
    for n,b in files.items():
        if n.startswith('runtime/'):key='catalog/'+n.split('/')[-1]
        elif n.endswith('.ps1'):key='packaging/'+n
        elif n=='App.ico':key='assets/App.ico'
        elif n.endswith(('.exe','.dll')):continue
        else:key=n
        require(b==sources[key],'source or payload difference '+key)
    pins=sources['src/CandidateRuntime.cs'].decode('utf-8-sig')
    require('DeploymentValidated=false' in pins and all(sha(files['runtime/'+n]).upper() in pins for n in ('vendor-manifest.json','deployment-plan.json')),'compiled product policy')
    require(sha(sources['catalog/notebooks.json']).upper()==plan['diagnosticPolicy']['notebookGate']['sha256'],'model profiles')
    require(b'allowBroadcastAck' in sources['src/CandidateRuntime.cs'],'broadcast protection')
    require(b'--check-notebook' in sources['packaging/Install-Candidate.ps1'],'inner gate')
    require(b'NotebookGate.Inspect()' in sources['packaging/SetupBootstrap.cs'],'outer gate')
    require(b'NotebookGate' not in sources['packaging/Uninstall-Candidate.ps1']+sources['packaging/Rollback-Candidate.ps1'],'recovery')
app_hash=sha(files['LocalPerformance.exe'])
for label,num in [('NotebookChecks',40),('RouteChecks',33),('ReplyPolicyChecks',41),('ShortcutPolicyChecks',28),('SystemBatteryChecks',16),('HostImportChecks',18),('SourceDemo',15)]:
    rec=evidence(label);require(rec['passed'] and rec['checks']==num,label)
require(evidence('SourceDemo')['applicationSha256'].lower()==app_hash,'source build')
require(evidence('MutationCheck')['passed'],'negative mode control')
o=evidence('Original-Checks')
require(o['passed'] and o['modeCasesComparedToExtractedOriginal']==296 and o['modeMetadataFieldsCompared']==24 and o['apiNamesCrossReferenced']==18 and o['boundaryAssertions']==9,'factory contracts')
require(evidence('Layout')['passed'] and evidence('Layout')['duiLib']['crcVerified'] and evidence('Layout')['duiLib']['members']==135,'resource check')
require(len(evidence('Private-Routes-Final')['cases'])==14 and evidence('Private-Routes-Final')['liveClientValuesUnchanged'],'private paths')
require(evidence('ApiSets')['passed'] and sum(r['imports'] for r in evidence('ApiSets')['results'])==2923,'API imports')
require(evidence('Imports-private')['allPrivateSymbolsPresent'] and evidence('Imports-private')['matchedPrivateSymbols']==17023 and not evidence('Imports-private')['missing'],'private imports')
require(evidence('Imports-windows')['allRequestedEntriesFound'] and not evidence('Imports-windows')['missing'],'system exports')
views=evidence('Imports-instructions')
require(all(row['sha256'].lower()==vendor['runtime/'+row['image']]['sha256'].lower() for row in views['images']),'mapped files')
routes=evidence('Callback-Final')
require(routes['app'].lower()==app_hash and not routes['nativeDispatch'],'router assembly')
require(sum(r['defaultsCompared'] for r in routes['streams'])==2259 and all(not r['differences'] and not r['exactReadIds'] and r['reads']==r['observedReadDestinations'] for r in routes['streams']),'callback comparison')
require(sum(r['reads'] for r in routes['streams'] if r['series'].startswith('history-'))==234,'historic reads')
require(sum(r['reads'] for r in routes['streams'] if r['series'].startswith('live-'))==78,'new reads')
require(len(evidence('Oem-Callback-Original')['fixtures'])==10 and len(evidence('WebView-Contract')['tested'])==9,'interface tests')
for area in ('Standalone-Observation','Stock-Observation'):
    item=evidence(area);require(item['passed'] and item['productNativeActive'] is False,area)
hive=evidence('Protected-Final')
require(hive['passed'] and len(hive['checks'])==22 and all(c['unchanged'] for c in hive['checks']),'host protection')
for tag in ['2000','2010','2020','2030','2040']:
    trial=evidence('upgrade-'+tag)
    require(trial['passed'] and trial['setupSha256'].lower()==setup and trial['fromBuild']=='.'.join(tag) and trial['toBuild']==trial['liveVersion']==build and trial['releaseVersion']==release and trial['restartedInBackground'],'upgrade '+tag)
    require(len(trial['assertions'])==34 and trial['vendorMatched']==145 and trial['inventoryCount']==len(payload) and not trial['readyForNativeFunctions'],'protected setup '+tag)
    require(all(trial[x]==0 for x in ('initialExit','updateExit','rollbackExit','uninstallExit')) and len(trial['negativeIntegrity'])==5,'recovery '+tag)
inspection=evidence('Inspection-Tests');review=evidence('Offline-Review')
require(inspection['passed'] and len(inspection['checks'])==20 and inspection['setupSha256'].lower()==setup and inspection['reportSha256'].lower()==sha((out/'evidence/Offline-Review.json').read_bytes()),'inspection')
require(review['offlineInspection']=='passed' and review['packageIntegrity']=='verified' and review['matchedFiles']==145 and review['notebook']['eligible'] and not review['notebook']['nativeWritesPermitted'],'model')
require(not review['executableVendorImagesObserved'] and not review['nativeModulesStarted'] and not review['existingVendorServicesReused'] and not review['deploymentValidated'],'no OEM execution')
require(not review['deployment']['nativeWritesPermitted'] and not review['deployment']['pipeOwnersVerified'] and len(review['deployment']['drivers'])==4,'scope')
require(review['resourceInspection']['sha256'].lower()==evidence('Layout')['duiLib']['sha256'].lower(),'Duilib')
for label in ('Managed-Shell','Source-Shell'):
    sh=evidence(label)
    require(sh['passed'] and sh['releaseVersion']==release and sh['applicationSha256'].lower()==app_hash and len(sh['assertions'])==33,label)
    require(all(x['web']['disabledHardware'] and not x['web']['connected'] for x in sh['surfaces']),'unavailable controls')
require(evidence('Restart')['passed'] and evidence('Restart')['image'].lower()==app_hash,'restart')
idle=evidence('Idle')
require(idle['passed'] and idle['applicationSha256'].lower()==app_hash and idle['elapsedSeconds']>=120 and len(idle['samples'])==13 and not idle['windowCreatedAtEnd'] and not idle['webViewAtEnd'],'background')
g=evidence('Interactive')
require(g['passed'] and g['sha'].lower()==setup and g['exeRollback'] and g['exeUninstallCount']==2,'window')
for n in ('cancel','current','install','upgrade'):
    k=evidence('ui-'+n)
    require(k['verified'] and k['setupHash'].lower()==setup and k['rc']==(2 if n in ('cancel','current') else 0) and k['progress']==sorted(k['progress']),'UI '+n)
require(evidence('Upgrade-Compatibility')['passed'] and len(evidence('Upgrade-Compatibility')['assertions'])==18 and evidence('Upgrade-Compatibility')['setupSha256'].lower()==setup,'settings')
require(evidence('Entry-Final')['passed'] and len(evidence('Entry-Final')['assertions'])==10,'startup fixture')
rebuilt=evidence('Rebuild')
require(rebuilt['passed'] and rebuilt['source'].lower()==sha(archive.read_bytes()) and rebuilt['setup'].lower()==setup==rebuilt['rebuilt'].lower(),'reproducibility')
for p in out.rglob('*'):
    if p.is_file() and p!=exe:inspect(normalized(p.relative_to(out).as_posix()),p.read_bytes())
if identity:
    for enc in ('utf-8','utf-16le'):
        try:inspect('fixture.md',('C:'+profile_fragments[0]+'\\fixture').encode(enc))
        except ValueError as problem:require('local profile in fixture.md' in str(problem),'unexpected privacy rejection')
        else:raise ValueError('privacy guard')
print(json.dumps(dict(version=release,build=build,files=count,sourceFiles=len(sources),payload=len(payload),vendorFiles=len(vendor),sourceLinks=sourceLinks,setupLinks=exeLinks,upgrades=5,hostProfiles=14,standaloneNative=False,virtualMachineTested=False,passed=True),indent=2))
