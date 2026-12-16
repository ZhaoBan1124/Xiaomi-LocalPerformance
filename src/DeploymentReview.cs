using System;
using System.IO;
using System.Text;
using System.Collections.Generic;
using Map=System.Collections.Generic.Dictionary<string,object>;
namespace LocalPerformance {
 internal static class DeploymentReview {
  internal static Map Run(bool checkLocal=true){
   var device=NotebookGate.Inspect();
   var found=new List<string>();
   int files=0,publishers=0;
   try{LocalEnvironment.VerifyAppFiles();}catch(Exception ex){found.Add(ex.Message);}
   string note="";
   bool available=false;
   if(checkLocal&&device.Reference&&found.Count==0){
    try{
     var proof=LocalEnvironment.Verify();files=proof.Files;publishers=proof.Signatures;available=true;
    }catch(Exception ex){note=ex.Message;}
   }
   string browser=null;
   try{browser=Microsoft.Web.WebView2.Core.CoreWebView2Environment.GetAvailableBrowserVersionString();}catch{}
   bool valid=found.Count==0;
   return new Map{
    {"candidateVersion",CandidateRuntime.Version},{"releaseVersion",ReleaseIdentity.Release},{"channel",ReleaseIdentity.Channel},
    {"buildVersion",CandidateRuntime.BuildVersion},{"checkedUtc",DateTime.UtcNow.ToString("o")},{"packageIntegrity",valid?"verified":"failed"},
    {"offlineInspection",valid?"passed":"failed"},{"webView2Detected",!String.IsNullOrEmpty(browser)},{"webView2Version",browser},
    {"notebook",device.Describe()},{"checkedLocal",checkLocal&&device.Reference},{"matchedFiles",files},{"publisherChecks",publishers},
    {"localEnvironmentVerified",available},{"localError",note},{"standaloneHardware",false},{"deploymentValidated",false},
    {"nativeModulesStarted",false},{"modelsLoadedByCandidate",false},{"hardwareChangedByCandidate",false},{"servicesInstalled",0},
    {"driversInstalled",0},{"includedVendorFiles",0},{"existingVendorServicesReused",false},{"originalInstallationFallback",false},
    {"readyForNativeFunctions",false},{"failures",found},{"scope",checkLocal?"Explicit user inspection. No feature requests.":"Application integrity and notebook check. No OEM probe."}};
  }
  internal static string[] Summarize(Map result){
   var device=(Map)result["notebook"];
   var note=Convert.ToString(result["localError"]);
   var active=Program.Control!=null&&Program.Control.Hw.NativeActive;
   return new[]{
    "应用文件    "+(Equals(result["packageIntegrity"],"verified")?"校验通过":"文件异常，请重新安装"),
    "设备身份    "+(Equals(device["eligible"],true)?device["family"]+" · "+device["board"]:"不支持或未识别"),
    "界面引擎    "+(Equals(result["webView2Detected"],true)?"WebView2 已就绪":"请安装 WebView2"),
    "当前来源    "+(active?"本机原厂组件":"Windows 电池信息"),
    "原厂兼容    "+(Equals(result["localEnvironmentVerified"],true)?"机型、版本、服务和端点匹配":note.Length>0?note:"未通过适配检查"),
    "校验结果    "+result["matchedFiles"]+" 个匹配文件，"+result["publisherChecks"]+" 项签名通过"};
  }
  internal static int Save(string destination,bool review){
   try{
    if(String.IsNullOrEmpty(destination)||destination.Length<8||!Char.IsLetter(destination[0])||destination[1]!=':'||
       destination[2]!='\\'||destination.Substring(2).Contains(":")||!String.Equals(Path.GetExtension(destination),".json",StringComparison.OrdinalIgnoreCase))return 3;
    var path=Path.GetFullPath(destination);
    LocalEnvironment.Plain(Path.GetDirectoryName(path));
    var result=Run(false);
    using(var file=new FileStream(path,FileMode.CreateNew,FileAccess.Write,FileShare.None)){
     var bytes=new UTF8Encoding(false).GetBytes(Json.Write(result));file.Write(bytes,0,bytes.Length);
    }
    return Equals(result["packageIntegrity"],"verified")?0:2;
   }catch{return 3;}
  }
 }
}
