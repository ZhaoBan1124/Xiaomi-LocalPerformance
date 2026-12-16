"""Collect only named, timestamped OEM communication roles for this Windows boot.
This script does not open an IPC endpoint or retain packet contents, user data or paths.
"""
import datetime as dt
import json, os, sys, re
from pathlib import Path
base=Path(os.environ['ProgramData'])/'MI'
output=Path(sys.argv[1])
if output.exists():raise ValueError('Choose a new report file')
now=dt.datetime.now().astimezone()
start=now.replace(hour=0,minute=0,second=0,microsecond=0)
rules={
 'MiDeviceService':[
  ('pipe_server.cpp','server-log',r'.+'),
  ('osd_monitor.cpp','osd-launch-failure',r'CreateInteractiveProcess failed.*OSDLauncher\.exe'),
  ('scenario_recognition_business_manager.cpp','scenario-launch-reference',r'CreateMiScenarioRecognitionProcess.*MiScenarioRecognition\.exe')],
 'MiScenarioRecognition':[
  ('pipe_client_for_mi_dev_service.cpp','device-client-connected',r'PipeMiScenarioRecognitionClientHandler.*OnConnected'),
  ('pipe_client_for_mi_dev_service.cpp','mode-notification-received',r'OnPacketReceived.*MI_SCENARIO_RECOGNITIO_FNK_NOTIFY'),
  ('pipe_server.cpp','helper-server-connection',r'OnConnected')],
 'MiAIBrightness':[('PipeClientManagerForMiDevSrc.cpp','device-client-connected',r'PipeMiBrightClientHandler.*OnConnected')]}
events=[]
for service,spec in rules.items():
    p=base/service/'log'/(service+'_log.txt')
    if not p.is_file():continue
    with p.open(encoding='utf-8-sig',errors='replace') as log:
        for line in log:
            if not line.startswith(start.strftime('%Y-%m-%d ')):continue
            t=dt.datetime.fromisoformat(line[:23].replace(',','.')).astimezone()
            if not start<=t<=now:continue
            for name,role,expr in spec:
                if name.lower() not in line.lower() or not re.search(expr,line,re.I):continue
                events.append(dict(utc=t.astimezone(dt.timezone.utc).isoformat(timespec='milliseconds'),source=service,unit=name,event=role))
events.sort(key=lambda x:x['utc'])
record=dict(capturedUtc=now.astimezone(dt.timezone.utc).isoformat(),since=start.isoformat(),events=events,
    scope='Same-day stock diagnostic markers, including entries before this inspection. No payload or raw log retained. Communication roles do not attribute a particular named instance. A launch failure is not converted to success by later process presence.',
    namedPipeOpened=False,serverPIDForNamedInstanceVerified=False)
output.write_text(json.dumps(record,indent=2)+'\n',encoding='utf8')
from collections import Counter
print(Counter(r['event'] for r in events))
