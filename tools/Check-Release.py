"""Verify the local V2_Demo release tree. Reads existing bytes only."""
from pathlib import Path
from collections import Counter
import os,sys,json,re,zipfile,io,struct,hashlib,posixpath,subprocess
base=Path(sys.argv[1]).resolve()
out=base/'deliverables';src=base/'source'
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
exe=next(out.glob('*Setup.exe'));blob=exe.read_bytes()
off=blob.index(b'PK\x03\x04');length=struct.unpack_from('<I',blob,off-4)[0]
pe=struct.unpack_from('<I',blob,60)[0]
require(blob[pe:pe+6]==b'PE\0\0d\x86' and struct.unpack_from('<H',blob,pe+92)[0]==2,'x64 GUI')
zf=zipfile.ZipFile(io.BytesIO(blob[off:off+length]));names=inventory(zf)
payload=read(out/'Payload-SHA256.json')
require(zf.read(names['SHA256.json'])==(out/'Payload-SHA256.json').read_bytes(),'payload copy')
require(set(names)=={'SHA256.json'}|{f['path'] for f in payload} and len(names)==len(payload)+1,'payload list')
manifest=read(out/'Vendor-Manifest.json')
vendor={'runtime/'+f['destination']:f for f in manifest['files']}
require(len(vendor)==len(set(n.casefold() for n in vendor))==len(manifest['files'])==145,'vendor uniqueness')
require(set(n for n in names if n.startswith('runtime/vendor/'))==set(vendor),'vendor file set')
require(manifest['runtimeApproved'] is False,'invalid approval')
for n in ('Vendor-Manifest.json','Deployment-Plan.json'):
    original=(out/n).read_bytes()
    require(original==(src/'catalog'/n.lower()).read_bytes()==(src/'runtime'/n.lower()).read_bytes()==zf.read(names['runtime/'+n.lower()]),'metadata '+n)
    require(sha(original).upper() in (src/'src'/'CandidateRuntime.cs').read_text('utf-8'),'compiled pin '+n)
files={}
for row in payload:
    n=row['path'];b=zf.read(names[n]);inspect(n,b)
    require(sha(b)==row['sha256'].lower(),'payload '+n)
    if n in vendor:
        f=vendor[n];source=Path(manifest['sourceRoots'][f['sourceRoot']])/f['sourceRelativePath']
        require(sha(b)==f['sha256'].lower()==sha((src/n).read_bytes())==sha(source.read_bytes()),'vendor '+n)
    else:
        if n.startswith('runtime/'):continue
        files[n]=b
        path=src/('packaging' if n.endswith('.ps1') else 'build' if n.endswith(('.exe','.dll')) or n=='App.ico' else '')/n
        require(path.read_bytes()==b,'source or built file '+n)
        if n.endswith('.md') or n.startswith('assets/') or n=='docs/COMPONENTS.csv':
            require(b==(out/n).read_bytes(),'external copy '+n)
setupLinks=links(files)
archive=next(out.glob('*Source.zip'))
zs=zipfile.ZipFile(archive);sourceNames=inventory(zs)
from source_files import listed
tracked=set(listed(src))
require(set(sourceNames)==tracked,'source archive completeness')
sourceFiles={}
for n,actual in sourceNames.items():
    b=zs.read(actual);inspect(n,b)
    require(not n.lower().endswith(('.dll','.exe','.sys','.cat','.inf','.bin','.7z','.zip')) and not n.startswith('runtime/'),'source contains payload')
    require(b==(src/n).read_bytes(),'source mismatch '+n);sourceFiles[n]=b
sourceLinks=links(sourceFiles)
for n in ['Host-Installer','Host-Shell','Entry-Fixture','Layout','OriginalContracts','ReplyPolicyChecks','ShortcutPolicyChecks','MutationCheck','Protected-State','Previous-Candidate','HostImportChecks','Upgrade-Compatibility']:
    r=read(out/'evidence'/(n+'.json'));require(r['passed'] is True,n+' did not pass')
    if n=='Host-Installer':
        require(r['setupSha256'].lower()==sha(blob) and r['predecessorSha256']!=r['setupSha256'] and r['inventoryCount']==len(payload),'tested setup identity')
    if n=='Host-Shell':require(len(r['assertions'])==31,'shell assertions')
    if n=='OriginalContracts':require(r['modeCasesComparedToExtractedOriginal']==296,'mode assertions')
    if n=='Protected-State':require(len(r['checks'])>=22,'protection checks')
    if n=='Host-Installer':
        require(len(r['assertions'])==34,'installer assertion count')
        require(r['fromBuild']=='2.0.0.0' and r['toBuild']==r['liveVersion']=='2.0.4.0' and r['restartedInBackground'],'running upgrade')
        require(r['predecessorSha256'].lower()=='39060d2f40f1b2a7c1c121cd1a9224d6860be86c92842ca1f180b7ca49c38a5c','published local predecessor identity')
    if n=='Upgrade-Compatibility':
        require(r['setupSha256'].lower()==sha(blob) and len(r['assertions'])==18,'earlier version migration')
    if n=='Entry-Fixture':require(len(r['assertions'])==10,'entry fixture tests')
    if n=='HostImportChecks':require(len(r['assertions'])==r['checks']==18,'system header and API contract tests')
second=read(out/'evidence/Upgrade-2.0.1.0.json')
first_demo=read(out/'evidence/Upgrade-2.0.2.0.json')
second_demo=read(out/'evidence/Upgrade-2.0.3.0.json')
require(second_demo['passed'] and second_demo['fromBuild']=='2.0.3.0' and second_demo['toBuild']==second_demo['liveVersion']=='2.0.4.0','upgrade from second Demo')
require(first_demo['passed'] and first_demo['fromBuild']=='2.0.2.0' and first_demo['toBuild']==first_demo['liveVersion']=='2.0.4.0','upgrade from first Demo')
require(first_demo['restartedInBackground'] and first_demo['setupSha256'].lower()==sha(blob) and len(first_demo['assertions'])==34 and first_demo['predecessorSha256'].lower()=='8a85745b4fd191287bfa896aeba16cf32a04e9cd96a6155fa90a18bd18985ed4','first Demo identity and recovery')
require(second['passed'] and len(second['assertions'])==34 and second['setupSha256'].lower()==sha(blob),'second real upgrade')
require(second['fromBuild']=='2.0.1.0' and second['toBuild']==second['liveVersion']=='2.0.4.0' and second['restartedInBackground'],'second live upgrade')
require(second['predecessorSha256'].lower()=='1609cbb76cd02ec21f21b7da9ee00ffcb63d5f2d7202b0587e5c76b3d1e0f792','interim installer')
for record in [first_demo,second,read(out/'evidence/Host-Installer.json'),read(out/'evidence/Installed-Preflight.json')]:
    require(record['releaseVersion']=='V2.0.0.3' and record['channel']=='Demo','release identity')
require(files['version.txt'].decode('utf-8-sig').strip()=='V2.0.0.3','public version file')
app_hash=sha(files['LocalPerformance.exe'])
expectedV2=read(out/'evidence/Power-Replay.json')
require(expectedV2['passed'] and expectedV2['assemblySha256'].lower()==app_hash and expectedV2['capturedInputs']==23 and expectedV2['transitionRows']==204 and expectedV2['observedOSEdges']==8 and not expectedV2['nativeBridgeLoaded'],'recorded power replay')
review=read(out/'evidence/Offline-Review.json')
trial=read(out/'evidence/Inspection-Tests.json')
require(trial['passed'] and trial['setupSha256'].lower()==sha(blob) and trial['reportSha256'].lower()==sha((out/'evidence/Offline-Review.json').read_bytes()) and len(trial['checks'])>=20,'offline preflight workflow')
require(review['offlineInspection']=='passed' and not review['executableVendorImagesObserved'] and review['matchedFiles']==145 and review['resourceInspection']['mapping']=='data-file-only','no executable mapping')
require(review['deployment']['nativeWritesPermitted'] is False and review['deployment']['pipeOwnersVerified'] is False and len(review['deployment']['registry'])==4,'offline policy')
require(review['resourceInspection']['sha256'].lower()==read(out/'evidence/Layout.json')['duiLib']['sha256'].lower(),'matches independent resource digest')
profiles=read(out/'evidence/Private-Hive-Current.json')
require(profiles['passed'] and profiles['liveClientValuesUnchanged'] and not profiles['OEMCodeExecuted'] and len(profiles['cases'])==8 and all(t['case']==t['explicit64'] for t in profiles['cases']),'private client keys')
contract=read(out/'evidence/ApiSets.json')
require(contract['passed'] and {r['arch'] for r in contract['results']}=={'x86','x64'} and sum(r['imports'] for r in contract['results'])==2923 and all(r['unique']==r['matched'] for r in contract['results']),'platform contract symbols')
lookup=read(out/'evidence/Stock-File-Users-Current.json')
require(lookup['manifest'].lower()==sha((out/'Vendor-Manifest.json').read_bytes()) and all(f['sessionClosed'] and not f['status'] for f in lookup['files']),'read-only file usage sessions')
newfile=read(out/'evidence/Additional-File.json')
require(newfile['sha256'].lower()==vendor['runtime/vendor/service/SSO_dat.dll']['sha256'] and newfile['status']=='Valid' and newfile['sdkLiteralCount']>0 and any(a['file']==newfile['file'] and 'MiService' in a['serviceNames'] for a in lookup['files']),'matched conditional service dependency')
require(read(out/'evidence/Trace-Session.json')['rawETLSaved'] is False and read(out/'evidence/Trace-Elevated.json')['stopStatus']==0,'bounded trace closed')
require(not read(out/'evidence/Trace-Elevated.json')['valid'],'missing value-query control preserved')
require(read(out/'evidence/Isolated-Recovery.json')['passed'],'isolated app recovery')
interactive=read(out/'evidence/Interactive-Upgrade.json')
require(interactive['passed'] and interactive['setupSha256'].lower()==sha(blob) and len(interactive['assertions'])==10 and len(interactive['dialogs'])==13,'interactive setup')
require([x['button'] for x in interactive['dialogs']]==['Cancel','OK','Cancel','OK','No','OK','OK','Yes','OK','Cancel','OK','OK','OK'],'interactive decisions')
for origin in ['light','dark']:
    check=read(out/('evidence/Source-Shell-'+origin+'.json'))
    require(check['passed'] and len(check['assertions'])==31 and check['initialTheme']==origin and check['applicationSha256'].lower()==app_hash,'shell start '+origin)
    require(all(r['inspection']['status']=='failed' and not r['inspection']['native'] for r in check['surfaces']),'source review must report missing files')
require(all(r['inspection']['status']=='passed' and r['inspection']['matched']==145 and not r['inspection']['native'] for r in read(out/'evidence/Host-Shell.json')['surfaces']),'packaged UI checks actual managed files')
check=read(out/'evidence/SourceDemo.json')
require(check['passed'] and check['checks']==15 and check['applicationSha256'].lower()==app_hash,'no-runtime checks')
require(read(out/'evidence/Host-Shell.json')['applicationSha256'].lower()==app_hash,'installed program identity')
require(read(out/'evidence/Host-State.json')['passed'] and read(out/'evidence/Host-Installation-Check.json')==read(out/'evidence/After-Installation-Check.json'),'host state')
require(read(out/'evidence/Source-Audit.json')['files']==len(sourceFiles),'source audit')
private_symbols=read(out/'evidence/Private-Symbols.json')
require(private_symbols['allPrivateSymbolsPresent'] and not private_symbols['missing'] and private_symbols['privateSymbols']==private_symbols['matchedPrivateSymbols']==17023,'private imports')
require(private_symbols['catalogSha256']==sha((out/'Vendor-Manifest.json').read_bytes()),'symbols catalog')
host=read(out/'evidence/Windows-Symbols.json')
require(host['allRequestedEntriesFound'] and not host['missing'] and sum(host['totalSymbolsByKind'].values())==10172,'host exports')
calls=read(out/'evidence/Call-Sites.json')
require(len(calls['images'])==11 and calls['catalogSha256']==private_symbols['catalogSha256'],'inspection scope')
for img in calls['images']:require(img['sha256']==sha((src/'runtime'/img['image']).read_bytes()),'code reference digest')
byName={Path(img['image']).name:img for img in calls['images']}
for name,methods in {'MiAIBrightness.exe':['RegisterLuxNotify','SetInferenceTensor','RequestInference'],'MiAISceneRecognition.dll':['Init','SetInferenceTensor','RequestInference'],'MiDeviceService.exe':['LoadLibraryW','GetProcAddress'],'MiScenarioRecognition.exe':['StartSceneRecognition','StopSceneRecognition'],'OpenvinoWrapper.dll':['read_model','compile_model','create_infer_request','start_async','wait']}.items():
    for method in methods:require(any(k.split('!')[-1]==method and n>0 for k,n in byName[name]['selectedImportSiteCounts'].items()),'missing reference '+method)
for model in calls['models']:require(model['graphAndWeightsValidated'] is False,'model claim')
binding=read(out/'evidence/Driver-Bindings.json')
require(len(binding['drivers'])==5,'driver inventory')
require(sum(f['matchesDemoCatalog'] is True for item in binding['drivers'] for f in item['files'])==10,'driver digests')
require(all(f['inDemoCatalog'] is False for item in binding['drivers'] if item['service']=='VirtualControlHID' for f in item['files']),'unapproved HID packaging')
require((out/'verification/Check-Vendor-Links.py').read_bytes()==(src/'tools/Check-Vendor-Links.py').read_bytes(),'supplement source')
preflight=read(out/'evidence/Installed-Preflight.json')
require(preflight['buildVersion']=='2.0.4.0','version in installed preflight')
scan=preflight['systemImports']
require(scan['checkedEdges']==479 and scan['apiSetEdges']==scan['apiSetEdgesPresent']==440 and scan['apiSetEdgesNotChecked']==0 and scan['matchingHeaderEdges']+len(scan['issues'])==479,'Windows header coverage')
require(preflight['matchedFiles']==145 and preflight['readyForNativeFunctions'] is False and preflight['nativeModulesStarted'] is False,'preflight')
# Confirm the final privacy pass still uses profile fragments after all other reports were read.
inspect('neutral.md',b'scope checks: missing imports, edges and model hashes')
if identity:
    for enc in ('utf-8','utf-16le'):
        try:inspect('fixture.md',('C:'+profile_fragments[0]+'\\fixture').encode(enc))
        except ValueError as ex:require('local profile in fixture.md' in str(ex),'unexpected privacy rejection')
        else:raise ValueError('profile canary was not detected')
idle=read(out/'evidence/Idle-120s.json')
require(idle['passed'] and len(idle['samples'])==13 and idle['elapsedSeconds']>=120 and idle['applicationSha256'].lower()==sha(files['LocalPerformance.exe']),'idle measurement')
require((out/'verification/Measure-Idle.ps1').read_bytes()==(src/'tests/Measure-Idle.ps1').read_bytes(),'idle test source')
rebuilt=read(out/'evidence/Source-Rebuild.json')
require(rebuilt['passed'] and rebuilt['sourceZipSha256'].lower()==sha(archive.read_bytes()) and rebuilt['rebuiltInstallerSha256'].lower()==sha(blob) and rebuilt['releasedInstallerSha256'].lower()==sha(blob),'rebuild provenance')
for p in out.rglob('*'):
    if p.is_file() and p!=exe:inspect(normalized(p.relative_to(out).as_posix()),p.read_bytes())
result=dict(version='V2.0.0.3',channel='Demo',product='V2_Demo',build='2.0.4.0',testedPredecessors=['2.0.0.0','2.0.1.0','2.0.2.0','2.0.3.0'],setupSha256=sha(blob),setupBytes=len(blob),sourceSha256=sha(archive.read_bytes()),setupX64Gui=True,privateSymbolsMatched=private_symbols['matchedPrivateSymbols'],windowsHeadersChecked=scan['uniqueFiles'],windowsHeaderIssues=len(scan['issues']),staticCallSiteImages=len(calls['images']),embeddedInventory=len(payload),originalStageSetupByteMatches=len(vendor),stockEvidenceLevels=dict(Counter(row['evidenceStatus'] for row in vendor.values())),sourceArchiveExactByteMatches=len(sourceFiles),sourceRelativeLinks=sourceLinks,embeddedRelativeLinks=setupLinks,privacyCanariesChecked=2 if identity else 0,knownPersonalPathsAndExcludedNamesDetected=False,privacyScope='Filename checks, known local profile path byte checks, selected-file allowlist. No assertion about arbitrary opaque content.',nativeDeploymentValidated=False,hardwareTested=False,guestTested=False,passed=True)
print(json.dumps(result,indent=2))
