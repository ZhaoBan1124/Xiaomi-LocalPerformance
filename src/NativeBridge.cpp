#define WIN32_LEAN_AND_MEAN
#define _DISABLE_CONSTEXPR_MUTEX_CONSTRUCTOR
#include <windows.h>
#include <string>
#include <vector>
#include <mutex>
#include <map>
#include <exception>
#include <stdexcept>
#include <cstring>
#include <cwchar>
#include <roapi.h>
#pragma comment(lib,"runtimeobject.lib")
#pragma comment(lib,"user32.lib")

// ABI verified against SvrCModuleClrWrapper.Execute: destructor at slot 0,
// Execute(const std::string&, int64) at slot 1. The relative order below is
// the five selected entries of ModuleController.CreateSvrCModule in 5.8.1.140.
// That wrapper passes stack configurations for type 3 and type 18. It writes
// a zero at byte 8 after construction of the original x64 IConfig subobject.
// The byte is opaque. It is fixed at the value supplied by the OEM host.
namespace sc {
    class IConfig { public: virtual ~IConfig() = default; };
    struct DisplaySettingModuleConfig : IConfig { unsigned char hostValue = 0; };
    struct PerformanceModuleConfig : IConfig { unsigned char hostValue = 0; };
}
static_assert(sizeof(sc::IConfig)==8 && sizeof(sc::DisplaySettingModuleConfig)==16 &&
              sizeof(sc::PerformanceModuleConfig)==16, "Unexpected factory configuration ABI");
typedef void (__stdcall *Reply)(const char*,const char*,long long);
static Reply reply=nullptr;
class Callback {
public:
    virtual ~Callback() {}
    virtual void Success(const std::string& name,const std::string& json,long long id) {
        if(reply) reply(name.c_str(),json.c_str(),id);
    }
    // The verified wrapper vftable maps slot 2 to OnFailureCallback(method,
    // error_code,error_msg,query_id). Preserve the ID and code only. A message
    // may carry private content and must never be treated as a success envelope.
    virtual void Failure(const std::string& name,int code,const std::string&,long long id) {
        try {
            if (!reply || name.empty() || name.size()>120 ||
                name.find_first_not_of("ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789_")!=std::string::npos) return;
            const std::string tag="bridge_failure:"+name;
            const std::string number=std::to_string(code);
            reply(tag.c_str(),number.c_str(),id);
        } catch(...) {}
    }
    // Cookie and unrelated popup notifications stay outside this feature set.
    virtual void Ignore3() {}
    virtual void Ignore4() {}
    virtual void Ignore5() {}
    virtual void Ignore6() {}
};
static Callback callback;
static HMODULE vendor=nullptr;
static std::vector<void*> modules;
typedef void* (__cdecl *Create)(int,void*,void*);
typedef void (__cdecl *Destroy)(void*);
typedef bool (__fastcall *Execute)(void*,const std::string&,long long);
static Destroy destroyModule=nullptr;
static HWINEVENTHOOK powerNoticeHook=nullptr;
static constexpr wchar_t powerNoticeClass[]=L"DuiLibDecepticonPowerRemoveAlertWnd";
static constexpr wchar_t originalProcProperty[]=L"LocalPerformance.OriginalPowerNoticeProc";

static LRESULT CALLBACK QuietPowerNoticeProc(HWND window,UINT message,WPARAM wParam,LPARAM lParam) {
    auto original=reinterpret_cast<WNDPROC>(GetPropW(window,originalProcProperty));
    if(message==WM_WINDOWPOSCHANGING&&lParam) {
        auto position=reinterpret_cast<WINDOWPOS*>(lParam);
        position->flags=(position->flags&~SWP_SHOWWINDOW)|SWP_HIDEWINDOW|SWP_NOACTIVATE;
    }
    if(message==WM_NCDESTROY)RemovePropW(window,originalProcProperty);
    return original?CallWindowProcW(original,window,message,wParam,lParam):DefWindowProcW(window,message,wParam,lParam);
}
static void CALLBACK PowerNoticeCreated(HWINEVENTHOOK,DWORD,HWND window,LONG object,LONG child,DWORD,DWORD) {
    if(!window||object!=OBJID_WINDOW||child!=CHILDID_SELF)return;
    DWORD process=0;GetWindowThreadProcessId(window,&process);if(process!=GetCurrentProcessId())return;
    wchar_t name[128];if(!GetClassNameW(window,name,128)||std::wcscmp(name,powerNoticeClass))return;
    if(GetPropW(window,originalProcProperty))return;
    auto original=reinterpret_cast<WNDPROC>(GetWindowLongPtrW(window,GWLP_WNDPROC));
    if(!original||!SetPropW(window,originalProcProperty,reinterpret_cast<HANDLE>(original)))return;
    SetLastError(0);
    if(!SetWindowLongPtrW(window,GWLP_WNDPROC,reinterpret_cast<LONG_PTR>(QuietPowerNoticeProc))&&GetLastError()) {
        RemovePropW(window,originalProcProperty);return;
    }
    if(reply)reply("bridge_power_notice_suppressed","{\"suppressed\":true}",0);
}
static void InitPowerNoticePolicy() {
    HMODULE bridge=nullptr;
    GetModuleHandleExW(GET_MODULE_HANDLE_EX_FLAG_FROM_ADDRESS|GET_MODULE_HANDLE_EX_FLAG_UNCHANGED_REFCOUNT,
        reinterpret_cast<const wchar_t*>(PowerNoticeCreated),&bridge);
    // Observe only windows created by this process, synchronously on their own
    // creation threads. Subclass only the stock redundant power-removal toast.
    // The separate factory mode OSD and all confirmation/error dialogs remain.
    powerNoticeHook=SetWinEventHook(EVENT_OBJECT_CREATE,EVENT_OBJECT_CREATE,bridge,PowerNoticeCreated,
        GetCurrentProcessId(),0,WINEVENT_INCONTEXT);
    if(!powerNoticeHook)throw std::runtime_error("Could not install the power notice display policy");
}

// SvrCModule 5.8.1.140 statically links its own DuiLib. The public ModuleFactory
// does not initialize that UI library for an external host. Its original ZIPRES
// 109 contains the power-removal alert XML and all matching image/DPI assets.
// Hardware.Start verifies the complete vendor SHA-256 before entering here;
// verify the private ABI entry bytes as an additional fail-closed guard.
static void InitOriginalUiResources() {
    auto image=reinterpret_cast<unsigned char*>(vendor);
    const unsigned char instanceCode[]={0x48,0x89,0x0D,0x61,0x46,0x67,0x00,0xC3};
    const unsigned char zipCode[]={0x48,0x89,0x5C,0x24,0x08,0x48,0x89,0x74,0x24,0x10,0x57,0x48,0x83,0xEC,0x20};
    const unsigned char zipGetter[]={0x48,0x8B,0x05,0xE1,0x9C,0x67,0x00,0xC3};
    if(std::memcmp(image+0xE4DEA8,instanceCode,sizeof(instanceCode)) ||
       std::memcmp(image+0xE4E20C,zipCode,sizeof(zipCode)) ||
       std::memcmp(image+0xE48838,zipGetter,sizeof(zipGetter)))
        throw std::runtime_error("Original UI resource ABI does not match the supported vendor build");
    HRSRC resource=FindResourceW(vendor,MAKEINTRESOURCEW(109),L"ZIPRES");
    if(!resource)throw std::runtime_error("Original UI ZIPRES 109 was not found");
    DWORD size=SizeofResource(vendor,resource);
    HGLOBAL loaded=LoadResource(vendor,resource);
    void* bytes=loaded?LockResource(loaded):nullptr;
    if(!bytes||size!=241884||std::memcmp(bytes,"PK\x03\x04",4))
        throw std::runtime_error("Original UI resource archive is invalid");
    typedef void (__cdecl *SetInstance)(HINSTANCE);
    typedef void (__cdecl *SetMemoryZip)(void*,unsigned,const wchar_t*);
    typedef void* (__cdecl *GetZip)();
    reinterpret_cast<SetInstance>(image+0xE4DEA8)(vendor);
    // Preload the embedded archive in memory. Leave the native file/memory-zip
    // mode intact: selecting ZIPRESOURCE would make this alert look for a
    // per-window resource ID it does not override. No disk paths/CWD required.
    reinterpret_cast<SetMemoryZip>(image+0xE4E20C)(bytes,size,nullptr);
    if(!reinterpret_cast<GetZip>(image+0xE48838)())
        throw std::runtime_error("Original UI resource archive could not be opened");
    if(reply)reply("bridge_ui_resources","{\"ready\":true,\"resource\":109,\"bytes\":241884}",0);
}

extern "C" __declspec(dllexport) int __stdcall BridgeStart(const wchar_t* path,Reply fn) {
    reply=fn;
    try {
    RoInitialize(RO_INIT_SINGLETHREADED);
    if(vendor) return (int)modules.size();
    reply=fn;
    if(!AddDllDirectory(path))return -(int)GetLastError();
    std::wstring dll=std::wstring(path)+L"\\SvrCModule.dll";
    vendor=LoadLibraryExW(dll.c_str(),nullptr,LOAD_LIBRARY_SEARCH_DLL_LOAD_DIR|LOAD_LIBRARY_SEARCH_SYSTEM32);
    if(!vendor) return -(int)GetLastError();
    auto create=(Create)GetProcAddress(vendor,"?CreateModule@ModuleFactory@sc@@SAPEAVIModule@2@W4ModuleType@2@PEAVIModuleCallback@2@PEAVIConfig@2@@Z");
    destroyModule=(Destroy)GetProcAddress(vendor,"?DestroyModule@ModuleFactory@sc@@SAXPEAVIModule@2@@Z");
    if(!create||!destroyModule) return -10001;
    InitOriginalUiResources();
    InitPowerNoticePolicy();
    typedef void (__cdecl *InitLog)(std::wstring&,bool,unsigned,unsigned,unsigned);
    auto initLog=(InitLog)GetProcAddress(vendor,"?InitLog@ModuleFactory@sc@@SAXAEAV?$basic_string@_WU?$char_traits@_W@std@@V?$allocator@_W@2@@std@@_NKKK@Z");
    if(initLog) { wchar_t local[MAX_PATH];GetEnvironmentVariableW(L"LOCALAPPDATA",local,MAX_PATH);std::wstring folder=std::wstring(local)+L"\\LocalPerformance-V2_Demo";CreateDirectoryW(folder.c_str(),nullptr);folder+=L"\\logs";CreateDirectoryW(folder.c_str(),nullptr);std::wstring file=folder+L"\\hardware.log";initLog(file,false,1048576,2,8); }
    sc::DisplaySettingModuleConfig display;
    sc::PerformanceModuleConfig performance;
    if(reinterpret_cast<const unsigned char*>(&display.hostValue)-reinterpret_cast<const unsigned char*>(&display)!=8 ||
       reinterpret_cast<const unsigned char*>(&performance.hostValue)-reinterpret_cast<const unsigned char*>(&performance)!=8) return -10003;
    for(int type : {3,0,17,18,21}) {
        try {
            sc::IConfig* config = type==3 ? static_cast<sc::IConfig*>(&display) :
                                    type==18 ? static_cast<sc::IConfig*>(&performance) : nullptr;
            void* m=create(type,&callback,config);
            if(m) modules.push_back(m);
        } catch(const std::exception& e) {
            if(reply) reply("bridge_error",e.what(),type);
            return -20000-type;
        } catch(...) {
            if(reply) reply("bridge_error","native exception",type);
            return -21000-type;
        }
    }
    return (int)modules.size();
    } catch(const std::exception& e) { if(reply) reply("bridge_start_error",e.what(),0);return -22000; }
    catch(...) { if(reply) reply("bridge_start_error","native startup exception",0);return -23000; }
}
extern "C" __declspec(dllexport) int __stdcall BridgeSend(const char* json,long long id) {
    if(!vendor||!json) return -1;
    std::string request(json);
    for(void* m:modules) {
        auto vt=*(void***)m;
        auto execute=(Execute)vt[1];
        if(execute(m,request,id)) return 1;
    }
    return 0;
}
extern "C" __declspec(dllexport) void __stdcall BridgeStop() {
    if(destroyModule) for(auto i=modules.rbegin();i!=modules.rend();++i) destroyModule(*i);
    modules.clear();
    if(powerNoticeHook){UnhookWinEvent(powerNoticeHook);powerNoticeHook=nullptr;}
    // Vendor libraries have background callbacks; keep their image mapped until
    // process exit so no callback can return into an unmapped image.
    reply=nullptr;
}

// Explicit QA entry point, used only by --ui-check through the managed host.
// Both windows stay far off-screen even if a display-policy regression occurs.
extern "C" __declspec(dllexport) int __stdcall BridgeCheckPowerNoticePolicy() {
    HMODULE bridge=nullptr;GetModuleHandleExW(GET_MODULE_HANDLE_EX_FLAG_FROM_ADDRESS|GET_MODULE_HANDLE_EX_FLAG_UNCHANGED_REFCOUNT,
        reinterpret_cast<const wchar_t*>(BridgeCheckPowerNoticePolicy),&bridge);
    auto check=[&](const wchar_t* name,bool expectedVisible) {
        WNDCLASSW type={};type.lpfnWndProc=DefWindowProcW;type.hInstance=bridge;type.lpszClassName=name;
        if(!RegisterClassW(&type))return false;
        HWND w=CreateWindowExW(WS_EX_NOACTIVATE|WS_EX_TOOLWINDOW,name,L"",WS_POPUP,-32000,-32000,80,30,nullptr,nullptr,bridge,nullptr);
        if(!w){UnregisterClassW(name,bridge);return false;}
        ShowWindow(w,SW_SHOWNOACTIVATE);bool first=!!IsWindowVisible(w);
        ShowWindow(w,SW_SHOWNOACTIVATE);bool second=!!IsWindowVisible(w);
        DestroyWindow(w);UnregisterClassW(name,bridge);
        return first==expectedVisible&&second==expectedVisible;
    };
    return check(powerNoticeClass,false)&&check(L"LocalPerformance.UnfilteredNoticeCheck",true)?1:0;
}
