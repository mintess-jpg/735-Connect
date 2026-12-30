using System;
using System.Reflection;
using System.IO;
using System.Collections;
class StoreProfileTest {
 static void Main(string[] args){
  var type=Assembly.LoadFrom("735 Connect.exe").GetType("ChanganApp.StoreEntry");
  const BindingFlags flags=BindingFlags.NonPublic|BindingFlags.Instance;
  var read=type.GetMethod("Read",BindingFlags.Static|BindingFlags.NonPublic);
  int checkedCount=0;
  foreach(var row in (IEnumerable)read.Invoke(null,new object[]{"en"})){
   var p=(string[])type.GetProperty("Profile",flags).GetValue(row,null);
   var fits=type.GetMethod("Fits",flags);
   int api=int.Parse(p[2]);
   if(!(bool)fits.Invoke(row,new object[]{api,"arm64-v8a"})||(bool)fits.Invoke(row,new object[]{api-1,"arm64-v8a"})||
    (p[3]!=""&&(bool)fits.Invoke(row,new object[]{api,"riscv64"})))throw new Exception("filter "+p[1]);
   foreach(var path in args)if(new FileInfo(path).Length==long.Parse(p[5])){
    var verify=type.GetMethod("Verify",flags);verify.Invoke(row,new object[]{path});
    string good=p[4];p[4]="wrong";
    try{verify.Invoke(row,new object[]{path});throw new Exception("wrong publisher");}
    catch(TargetInvocationException ex){if(!(ex.InnerException is InvalidDataException))throw;}
    finally{p[4]=good;}
    if(checkedCount==0){
     type.GetField("Name",flags).SetValue(row,"test-"+Guid.NewGuid().ToString("N"));
     string cache=(string)type.GetProperty("PathName",flags).GetValue(row,null);
     Directory.CreateDirectory(Path.GetDirectoryName(cache));
     File.Copy(path,cache);
     try{
      var fetched=type.GetMethod("Fetch",flags).Invoke(row,new object[]{null,null});
      if((string)fetched!=cache)throw new Exception("offline");
      try{type.GetMethod("RemoveCache",flags).Invoke(row,new object[]{new[]{cache},"en"});throw new Exception("queued cache");}
      catch(TargetInvocationException ex){if(!(ex.InnerException is IOException))throw;}
      File.AppendAllText(cache,"x");
      try{verify.Invoke(row,new object[]{cache});throw new Exception("changed bytes");}
      catch(TargetInvocationException ex){if(!(ex.InnerException is InvalidDataException))throw;}
     }finally{File.Delete(cache);}
    }
    checkedCount++;
   }
  }
  if(checkedCount==0||checkedCount!=args.Length)throw new Exception("APK fixtures");
 }
}