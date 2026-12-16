// Developer diagnostic, never loaded by the app or installed. Real-time ETW only.
// Accept only known process names. Never write an ETL, registry data or unrestricted paths.
#define WIN32_LEAN_AND_MEAN
#define NOMINMAX
#include <windows.h>
#include <evntrace.h>
#include <evntcons.h>
#include <tdh.h>
#include <tlhelp32.h>
#include <algorithm>
#include <array>
#include <cstdio>
#include <io.h>
#include <fcntl.h>
#include <climits>
#include <cctype>
#include <cwctype>
#include <map>
#include <set>
#include <string>
#include <thread>
#include <vector>
#include <chrono>
#pragma comment(lib,"advapi32.lib")
#pragma comment(lib,"tdh.lib")
using namespace std;
static const GUID files={0xedd08927,0x9cc4,0x4e65,{0xb9,0x70,0xc2,0x56,0x0f,0xb5,0xc2,0x89}};
static const GUID registry={0x70eb4f03,0xc1de,0x4f73,{0xa0,0x51,0x33,0xd1,0x3d,0x54,0x13,0xbd}};
static map<ULONG,string> sources;
static const wchar_t sessionName[]=L"Xiaomi-LocalPerformance-PathCheck";
static map<string,ULONGLONG> counts;
static set<wstring> approved;
static LONG stopNow=0;
static BOOL WINAPI interrupt(DWORD){InterlockedExchange(&stopNow,1);return TRUE;}
static wstring lower(wstring s){for(auto& c:s)c=(wchar_t)towlower(c);return s;}
static string ascii(const wstring& s){
    string out;for(auto c:s){if(c>127)return "unknown";out+=static_cast<char>(c);}return out;
}
static wstring getString(PEVENT_RECORD record,const wchar_t* field){
    PROPERTY_DATA_DESCRIPTOR d={};d.PropertyName=(ULONGLONG)field;d.ArrayIndex=ULONG_MAX;
    ULONG n=0;
    if(TdhGetPropertySize(record,0,nullptr,1,&d,&n)||n<2||n>65534||n%2)return {};
    vector<wchar_t> s(n/2+1,0);
    if(TdhGetProperty(record,0,nullptr,1,&d,n,(PBYTE)s.data()))return {};
    return lower(s.data());
}
static bool ends(const wstring& str,const wstring& suffix){
    return str.size()>=suffix.size()&&str.compare(str.size()-suffix.size(),suffix.size(),suffix)==0;
}
static void WINAPI receive(PEVENT_RECORD r){
    auto at=sources.find(r->EventHeader.ProcessId);
    if(at==sources.end())return;
    const auto& source=at->second;
    auto id=r->EventHeader.EventDescriptor.Id;
    if(IsEqualGUID(r->EventHeader.ProviderId,files)&&(id==12||id==30)){
        auto file=getString(r,L"FileName");if(file.empty())return;
        if(source=="control"){
            if(ends(file,L"\\lp-path-observer.exe"))counts["control.file"]++;
            return;
        }
        if(ends(file,L"\\namedpipe\\e09df953-5b84-4cb7-a23b-969218e24781")||ends(file,L"\\pipe\\e09df953-5b84-4cb7-a23b-969218e24781"))counts[source+".pipe.main"]++;
        if(ends(file,L"\\namedpipe\\miperf_helper_share_data")||ends(file,L"\\pipe\\miperf_helper_share_data"))counts[source+".pipe.helper"]++;
        const pair<const wchar_t*,const char*> roots[]={
            {L"\\program files\\mi\\xiaomipcmanager\\","pcmanager"},{L"\\program files (x86)\\timi personal computing\\miservice\\","service"},
            {L"\\programdata\\mi\\miscenariorecognition\\","scenario-data"},{L"\\programdata\\mi\\miaibrightness\\","brightness-data"},
            {L"\\programdata\\mi\\mideviceservice\\","device-data"},{L"\\runtime\\vendor\\","demo"}
        };
        for(auto& pair:roots){
            if(file.find(pair.first)==wstring::npos)continue;
            auto name=file.substr(file.find_last_of(L"\\")+1);
            string label=source+"."+pair.second+".";
            if(approved.count(name))label+=ascii(name);else label+="other";
            counts[label]++;break;
        }
    }
    if(IsEqualGUID(r->EventHeader.ProviderId,registry)&&(id==1||id==2||id==7)){
        wstring key=id==7?getString(r,L"KeyName"):getString(r,L"BaseName")+L"\\"+getString(r,L"RelativeName");
        auto val=id==7?getString(r,L"ValueName"):wstring();
        if(source=="control"){
            if(ends(key,L"\\microsoft\\windows nt\\currentversion") && (id==2||val==L"currentbuildnumber"))counts[id==2?"control.open":"control.query"]++;
            return;
        }
        const wchar_t* products[]={L"xiaomipcmanager",L"miservice",L"mideviceservice"};
        for(auto product:products){
            if(!ends(key,wstring(L"\\")+product))continue;
            if(key.find(L"\\update\\clients\\")==wstring::npos&&key.find(L"\\software\\mi\\")==wstring::npos)continue;
            string field=id==7?(val==L"installpath"?"InstallPath":val==L"version"?"Version":"other"):"open";
            string name=ascii(product);
            counts[source+".registry."+name+"."+field]++;break;
        }
    }
}
static ULONG enable(TRACEHANDLE s,const GUID& id,ULONGLONG mask){
    ULONG pids[8]={};size_t i=0;for(auto& x:sources)pids[i++]=x.first;
    EVENT_FILTER_DESCRIPTOR d={};d.Ptr=(ULONGLONG)pids;d.Size=ULONG(i*sizeof(ULONG));d.Type=EVENT_FILTER_TYPE_PID;
    ENABLE_TRACE_PARAMETERS e={};e.Version=ENABLE_TRACE_PARAMETERS_VERSION_2;e.EnableFilterDesc=&d;e.FilterDescCount=1;
    return EnableTraceEx2(s,&id,EVENT_CONTROL_CODE_ENABLE_PROVIDER,TRACE_LEVEL_INFORMATION,mask,0,5000,&e);
}
static void selfCheck(){
    WCHAR p[32768];if(GetModuleFileNameW(nullptr,p,_countof(p))){
        HANDLE h=CreateFileW(p,GENERIC_READ,FILE_SHARE_READ|FILE_SHARE_DELETE,nullptr,OPEN_EXISTING,FILE_ATTRIBUTE_NORMAL,nullptr);
        if(h!=INVALID_HANDLE_VALUE)CloseHandle(h);
    }
    HKEY key;
    if(!RegOpenKeyExW(HKEY_LOCAL_MACHINE,L"SOFTWARE\\Microsoft\\Windows NT\\CurrentVersion",0,KEY_QUERY_VALUE,&key)){
        DWORD n=0;RegQueryValueExW(key,L"CurrentBuildNumber",nullptr,nullptr,nullptr,&n);
        RegCloseKey(key);
    }
}
int wmain(int argc,wchar_t** argv){
    if(argc!=3&&(argc!=4||wcscmp(argv[3],L"--save")))return 2;
    int seconds=_wtoi(argv[1]);if(seconds<2||seconds>30)return 2;
    if(argc==4){
        wchar_t exe[32768]={};auto len=GetModuleFileNameW(nullptr,exe,_countof(exe));
        if(!len||len>=_countof(exe))return 8;
        wstring path=wstring(exe).substr(0,wstring(exe).find_last_of(L"\\")+1)+L"LP-scoped-events.json";
        HANDLE f=CreateFileW(path.c_str(),GENERIC_WRITE,FILE_SHARE_READ,nullptr,CREATE_NEW,FILE_ATTRIBUTE_NORMAL,nullptr);
        if(f==INVALID_HANDLE_VALUE)return 8;
        int fd=_open_osfhandle((intptr_t)f,_O_BINARY|_O_WRONLY);
        if(fd<0){CloseHandle(f);return 8;}
        if(_dup2(fd,1)!=0){_close(fd);return 8;}
        _close(fd);
    }
    FILE* names=nullptr;if(_wfopen_s(&names,argv[2],L"r")||!names)return 3;
    char raw[256];
    while(fgets(raw,sizeof(raw),names)){
        string n(raw);while(!n.empty()&&isspace((unsigned char)n.back()))n.pop_back();
        if(!n.empty()&&n.find_first_not_of("ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789_.-")==string::npos)
            approved.insert(lower(wstring(n.begin(),n.end())));
    }
    fclose(names);
    sources[GetCurrentProcessId()]="control";
    const wchar_t* targets[]={L"LocalPerformance.exe",L"MiDeviceService.exe",L"MiService.exe",L"MiAIBrightness.exe",L"MiScenarioRecognition.exe",L"PerfWndHelper.exe",L"OSDUtility.exe"};
    HANDLE shot=CreateToolhelp32Snapshot(TH32CS_SNAPPROCESS,0);
    if(shot==INVALID_HANDLE_VALUE)return 3;
    PROCESSENTRY32W proc={sizeof(proc)};
    if(Process32FirstW(shot,&proc))do{
        for(auto name:targets)if(!_wcsicmp(proc.szExeFile,name)&&sources.size()<8)sources[proc.th32ProcessID]=ascii(wstring(name,wcslen(name)-4));
    }while(Process32NextW(shot,&proc));
    CloseHandle(shot);
    struct Config{EVENT_TRACE_PROPERTIES props;wchar_t label[128];} info={};
    auto& p=info.props;p.Wnode.BufferSize=sizeof(info);p.Wnode.Flags=WNODE_FLAG_TRACED_GUID;p.Wnode.ClientContext=1;
    p.LogFileMode=EVENT_TRACE_REAL_TIME_MODE;p.BufferSize=64;p.MinimumBuffers=8;p.MaximumBuffers=64;p.FlushTimer=1;
    p.LoggerNameOffset=offsetof(Config,label);
    TRACEHANDLE session=0;
    DWORD start=StartTraceW(&session,sessionName,&p);
    if(start!=ERROR_SUCCESS){printf("{\"startError\":%u,\"valid\":false}\n",start);return 4;}
    SetConsoleCtrlHandler(interrupt,TRUE);
    DWORD fileStatus=enable(session,files,0x1080);
    DWORD regStatus=enable(session,registry,0x3400);
    EVENT_TRACE_LOGFILEW stream={};stream.LoggerName=(LPWSTR)sessionName;
    stream.ProcessTraceMode=PROCESS_TRACE_MODE_REAL_TIME|PROCESS_TRACE_MODE_EVENT_RECORD;stream.EventRecordCallback=receive;
    auto listener=OpenTraceW(&stream);DWORD err=listener==INVALID_PROCESSTRACE_HANDLE?GetLastError():0;
    DWORD consume=ERROR_INVALID_HANDLE;int duration=0;DWORD stopStatus=ERROR_INVALID_HANDLE;
    if(!err&&(!fileStatus||!regStatus)){
        thread worker([&]{consume=ProcessTrace(&listener,1,nullptr,nullptr);});
        for(int i=0;i<seconds && !InterlockedCompareExchange(&stopNow,0,0);++i){selfCheck();Sleep(1000);duration++;}
        DWORD stop=ControlTraceW(session,nullptr,&p,EVENT_TRACE_CONTROL_STOP);stopStatus=stop;
        if(stop!=ERROR_SUCCESS)CloseTrace(listener);
        worker.join();
        if(!stop)CloseTrace(listener);
        err=stop;
    }else{
        if(!err)CloseTrace(listener);
        auto stop=ControlTraceW(session,nullptr,&p,EVENT_TRACE_CONTROL_STOP);stopStatus=stop;
        if(!err)err=stop;
    }
    bool valid=(!err && !consume && !fileStatus && !regStatus && !p.EventsLost && !p.RealTimeBuffersLost &&
                counts["control.file"]>0 && counts["control.query"]>0);
    printf("{\"startError\":0,\"fileStatus\":%u,\"registryStatus\":%u,\"streamOrStopError\":%u,\"consume\":%u,\"lost\":%u,\"durationSeconds\":%d,\"valid\":%s,\"subjects\":[",fileStatus,regStatus,err,consume,p.EventsLost+p.RealTimeBuffersLost,duration,valid?"true":"false");
    bool first=true;
    for(auto& pair:sources){printf("%s\"%s\"",first?"":",",pair.second.c_str());first=false;}
    printf("],\"stopStatus\":%u,\"observed\":{",stopStatus);first=true;
    for(auto& pair:counts){printf("%s\"%s\":%llu",first?"":",",pair.first.c_str(),pair.second);first=false;}
    puts("}}");
    return valid?0:5;
}
