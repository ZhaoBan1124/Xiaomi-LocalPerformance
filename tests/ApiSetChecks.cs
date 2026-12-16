// Resolve pinned Windows contract imports in an isolated process of the importing architecture.
// Never load vendor images and never invoke any resolved export.
using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Runtime.InteropServices;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Web.Script.Serialization;
class ApiSetChecks {
 [DllImport("kernel32.dll",CharSet=CharSet.Unicode,ExactSpelling=true,SetLastError=true)]
 static extern IntPtr LoadLibraryExW(string name,IntPtr reserved,uint flags);
 [DllImport("kernel32.dll",CharSet=CharSet.Ansi,ExactSpelling=true)]
 static extern IntPtr GetProcAddress(IntPtr module,string symbol);
 [DllImport("kernel32.dll",CharSet=CharSet.Unicode,ExactSpelling=true)]
 static extern uint GetModuleFileNameW(IntPtr module,StringBuilder buf,int size);
 [DllImport("kernel32.dll")]static extern bool FreeLibrary(IntPtr module);
 static int Main(string[] args){
  if(args.Length!=1)return 2;
  string arch=Environment.Is64BitProcess?"x64":"x86";
  var data=File.ReadAllBytes(args[0]);string digest;
  using(var h=SHA256.Create())digest=BitConverter.ToString(h.ComputeHash(data)).Replace("-","").ToLowerInvariant();
  if(digest!=(arch=="x64"?"8f383d9bd02c2acda50522673247aab296654c082421a850eec80d3b47113ab6":"7be7d517ef79b5dea98f4cd056661d432929e168de178999231d2f5180c05cd3"))return 3;
  var groups=Encoding.ASCII.GetString(data).Split(new[]{'\n'},StringSplitOptions.RemoveEmptyEntries).Select(x=>x.Split('\t')).GroupBy(x=>x[0]);
  var rows=new List<object>();int imports=0,matched=0,unique=0;
  foreach(var group in groups){
   string key=group.Key;
   var entries=group.Select(x=>x[1]).Distinct(StringComparer.Ordinal).ToArray();
   imports+=group.Count();unique+=entries.Length;
   // The only permitted inputs are the pinned api-ms-win-* names. SYSTEM32 only.
   IntPtr handle=LoadLibraryExW(key,IntPtr.Zero,0x800);
   int error=handle==IntPtr.Zero?Marshal.GetLastWin32Error():0;
   int found=0;string systemImage="";
   try{
    if(handle!=IntPtr.Zero){
     var b=new StringBuilder(1024);uint len=GetModuleFileNameW(handle,b,b.Capacity);
     if(len>0&&len<b.Capacity){
      string root=Environment.GetFolderPath(Environment.SpecialFolder.Windows);
      string directory=Path.GetDirectoryName(b.ToString());
      if(!new[]{Path.Combine(root,"System32"),Path.Combine(root,"SysWOW64")}.Contains(directory,StringComparer.OrdinalIgnoreCase))throw new InvalidDataException("Non-system resolution");
      systemImage=Path.GetFileName(b.ToString());
     }
     found=entries.Count(e=>GetProcAddress(handle,e)!=IntPtr.Zero);
    }
    rows.Add(new{api=key,image=systemImage,imports=group.Count(),distinct=entries.Length,found,loadError=error});
    if(systemImage.Length>0)matched+=found;
   }finally{if(handle!=IntPtr.Zero)FreeLibrary(handle);}
  }
  bool passed=imports>0&&matched==unique;
  Console.WriteLine(new JavaScriptSerializer().Serialize(new{arch,imports,unique,matched,passed,rows,inputSha256=digest,scope="Windows-only system resolution for the pinned OS API contract imports. No resolved functions called. No integration or OEM activation claim."}));
  return passed?0:4;
 }
}
