using System;
using System.IO;
using System.Collections.Generic;
using System.Security.Cryptography;
namespace PreC.Unified {
 internal static partial class ReleaseGate {
  static void Real(DirectoryInfo d){
   if(!d.Exists||(d.Attributes&FileAttributes.ReparsePoint)!=0)throw new InvalidOperationException("directory "+d.Name);
  }
  internal static void Verify(string folder){
   if(!Path.IsPathFullyQualified(folder))throw new InvalidOperationException("folder");
   var owner=new DirectoryInfo(folder);Real(owner);
   if(owner.Name!="YDPreCHost01")throw new InvalidOperationException("profile ID");
   var baseDir=owner.Parent;Real(baseDir);
   // Direct, pinned project paths only. No user documents, game saves or scene discovery.
   foreach(var mod in roles){
    var dir=new DirectoryInfo(Path.Combine(baseDir.FullName,mod));Real(dir);
    var code=new DirectoryInfo(Path.Combine(dir.FullName,"code"));
    if(!code.Exists)continue;
    Real(code);
    foreach(var f in code.EnumerateFiles("*",SearchOption.TopDirectoryOnly)){
     if(!f.Extension.Equals(".dll",StringComparison.OrdinalIgnoreCase))continue;
     var key=mod+"/code/"+f.Name;
     if(key!="YDPreCHost01/code/YDPreCHost01.dll"&&!pins.ContainsKey(key))throw new InvalidOperationException("unverified writer "+key);
    }
   }
   foreach(var pair in pins){
    var f=new FileInfo(Path.Combine(baseDir.FullName,pair.Key));Real(f.Directory);
    if(!f.Exists||(f.Attributes&FileAttributes.ReparsePoint)!=0)throw new InvalidOperationException("missing "+pair.Key);
    using(var stream=f.OpenRead())using(var hash=SHA256.Create())
      if(Convert.ToHexString(hash.ComputeHash(stream))!=pair.Value)throw new InvalidOperationException("profile changed "+pair.Key);
   }
  }
 }
}