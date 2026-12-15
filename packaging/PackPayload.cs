using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;

// Fixed entry dates are packaging metadata. Observation timestamps live in the evidence reports.
internal static class PackPayload {
 static readonly DateTimeOffset Epoch = new DateTimeOffset(2026,12,15,0,0,0,TimeSpan.Zero);
 static readonly UTF8Encoding Utf8=new UTF8Encoding(false,true);
 static string Digest(string file){
  using(var s=File.OpenRead(file))using(var hash=SHA256.Create())
   return BitConverter.ToString(hash.ComputeHash(s)).Replace("-","");
 }
 static void Main(string[] args){
  var root=Path.GetFullPath(args[0]).TrimEnd('\\')+"\\";
  var names=Directory.EnumerateFiles(root,"*",SearchOption.AllDirectories)
   .Select(file=>file.Substring(root.Length).Replace('\\','/')).OrderBy(n=>n,StringComparer.Ordinal).ToList();
  if(names.Count!=names.Distinct(StringComparer.OrdinalIgnoreCase).Count())throw new InvalidDataException("Duplicate path.");
  var rows=new List<string>();
  foreach(var name in names){
   if(!Regex.IsMatch(name,@"^[a-zA-Z0-9_./-]+$")||name.Contains("..")||name=="SHA256.json")throw new InvalidDataException(name);
   rows.Add("  {\"path\":\""+name+"\",\"sha256\":\""+Digest(root+name)+"\"}");
  }
  File.WriteAllText(root+"SHA256.json","[\n"+string.Join(",\n",rows)+"\n]\n",Utf8);
  names.Add("SHA256.json");
  using(var stream=new FileStream(args[1],FileMode.CreateNew,FileAccess.Write))
  using(var zip=new ZipArchive(stream,ZipArchiveMode.Create,false,Utf8)){
   foreach(string name in names){
    var entry=zip.CreateEntry(name,CompressionLevel.Optimal);
    entry.LastWriteTime=Epoch;
    using(var source=File.OpenRead(root+name))using(var target=entry.Open())source.CopyTo(target);
   }
  }
 }
}
