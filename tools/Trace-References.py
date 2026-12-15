"""Inspect selected string literals, PE metadata, stock model configuration and OSD archive entries as data."""
from pathlib import Path
import json, hashlib, configparser, subprocess
from pe_imports import imports
base=Path(__file__).resolve().parents[1]
inventory=json.loads((base/'catalog/vendor-manifest.json').read_text('utf-8-sig'))
out=base/'artifacts/inventory';out.mkdir(parents=True,exist_ok=True)
pc='vendor/pcmanager/';svc='vendor/service/';dev=svc+'MiDeviceService/'
client='Software\\Timi Personal Computing\\Update\\Clients\\'
pipe=r'\\.\pipe\E09DF953-5B84-4CB7-A23B-969218E24781'
helper=r'\\.\pipe\miperf_helper_share_data'
references={
pc+'SvrCModule.dll':[client,'InstallPath','MiDeviceService','MiService','OSDUtility.exe',pipe,'micfg.ini','color_style.data','7z.dll','DecepticonPowerRemove.xml'],
pc+'OSDLauncher.exe':['OSDUtility.exe'],
pc+'OSDUtility.exe':[client,'InstallPath','MiOSD.MiOSDEventInfo','MTX_OSDUtility'],
svc+'MiService.exe':['miservice.properties','mi_oobe_cfg.ini'],
dev+'MiDeviceService.exe':['MiDeviceServiceEntry.dll'],
dev+'MiDeviceServiceEntry.dll':[client,'InstallPath',pipe,'OSDLauncher.exe','OSDUtility.exe','MiAIBrightness.exe','MiScenarioRecognitioncfg.ini','MiSmartSceneConfig.ini','meeting_apps.json','sys_perf_amd_tab.data'],
dev+'MiAIBrightness.exe':[pipe,'bright3.xml','userMemory.bin','OpenvinoWrapper.dll','AmbientLightSensor.dll'],
dev+'MiScenarioRecognition.exe':[pipe,helper,'MiAISceneRecognition.dll','IPFWrapper.dll','Platform.dll','PerfWndHelper.exe','app_info.data','public_configuration_parameters.data','scene_configuration_parameters.data','sys_perf_tab.data','sys_ret_levels_tab.data'],
dev+'MiAISceneRecognition.dll':['ScenariRecognition.xml','ScenariRecognition.bin','OpenvinoWrapper.dll'],
dev+'PerfWndHelper.exe':[helper],dev+'OpenvinoWrapper.dll':['openvino.dll'],
dev+'plugins.xml':['MKLDNNPlugin.dll','clDNNPlugin.dll'],
svc+'miservice.properties':[r'C:\ProgramData\MI\MiService\miservice.log']}
results=[]
for filename,words in references.items():
    p=base/'runtime'/filename;b=p.read_bytes()
    meta=next(f for f in inventory['files'] if f['destination']==filename)
    if hashlib.sha256(b).hexdigest()!=meta['sha256']:raise ValueError(filename)
    hits=[]
    for text in words:
        for encoding in ('ascii','utf-16le'):
            idx=b.find(text.encode(encoding))
            if idx>=0:
                hits.append(dict(literal=text,encoding=encoding,fileOffset=hex(idx)));break
        else:raise ValueError('Missing exact reference '+filename+' '+text)
    normal,delay,arch,pe=imports(p)
    results.append(dict(path=filename,sha256=meta['sha256'],architecture=arch,pe=pe,directImports=normal,delayImports=delay,literals=hits))
cfg=configparser.ConfigParser()
cfg.read(base/'runtime'/dev/'MiScenarioRecognitioncfg.ini',encoding='utf-8-sig')
groups=[section for section in cfg.sections() if 'TM2409' in cfg.get(section,'MACTYPE',fallback='').split(',')]
entries=subprocess.check_output(['tar.exe','-tf',str(base/'runtime'/pc/'OSD_resource.7z')]).decode('utf-8','replace').splitlines()
examples=[p for p in entries if p.startswith(('Workload','NewIntelligentMode','NewLongBatteryMode')) and '@' not in p]
if len(examples)<4:raise ValueError('Check OSD archive')
data=dict(scope='Static literals, PE imports, configuration and archive names. No registry access trace, resource load, process start, network trace, model execution or hardware effect inferred.',images=results,TM2409ConfigGroups=groups,osdArchiveEntries=len(entries),osdExamples=examples)
(out/'Static-References.json').write_text(json.dumps(data,indent=2)+'\n','utf-8')
print('References:',sum(len(x['literals']) for x in results),'in',len(results),'files. TM2409 groups:',groups,'OSD members:',len(entries))
