package az.mintess.connect735;

import android.net.Uri;
import android.widget.Toast;
import java.io.*;
import java.util.*;
import java.util.zip.*;

final class ApkPull {
 static final int SAVE=741;
 final Main m;
 final Bridge link;
 final String pkg;
 final List<String> paths=new ArrayList<>();
 ApkPull(Main m,String pkg){this.m=m;this.link=m.bridge;this.pkg=pkg;}

 static List<String> parse(String reply)throws IOException{
  Set<String> files=new LinkedHashSet<>();
  Set<String> names=new HashSet<>();
  boolean done=false;
  for(String raw:reply.split("\n")){
   String line=raw.trim();
   if(line.equals("__735_PATHS__"))done=true;
   if(!line.startsWith("package:"))continue;
   String path=line.substring(8);
   if(!path.matches("/(?:[a-zA-Z0-9_~+=.@-]+/)+[a-zA-Z0-9_~+=.@-]+\\.apk")||
      path.contains("/../")||path.contains("/./")||!names.add(new File(path).getName()))throw new IOException();
   files.add(path);
  }
  if(!done||files.isEmpty())throw new IOException();
  return new ArrayList<>(files);
 }
 void start(){
  if(link==null||!m.scan.isEnabled()||m.installer.working||!pkg.matches("[a-zA-Z0-9_.]+"))return;
  String password=m.pass.getText().toString();
  int token=m.installer.begin(Lang.t("Tətbiqlər oxunur…"));
  m.worker.execute(()->{
   try{
    paths.addAll(parse(link.shell("pm path "+pkg+" && echo __735_PATHS__",password,30000)));
    m.post(token,()->{
     m.installer.finish(pkg+" · "+paths.size()+" APK");
     boolean split=paths.size()>1;
     m.controls.pendingPull=this;
     m.controls.save(SAVE,split?"application/zip":"application/vnd.android.package-archive",pkg+(split?".zip":".apk"));
    });
   }catch(Exception e){m.post(token,()->report(false));}
  });
 }
 void report(boolean ok){
  String msg=Lang.t(ok?"APK ixrac edildi":"APK ixrac edilmədi")+" · "+pkg;
  m.installer.finish(msg);
  Toast.makeText(m,msg,Toast.LENGTH_LONG).show();
 }
 void write(Uri uri){
  if(link!=m.bridge||m.installer.working||!m.scan.isEnabled()){
   Toast.makeText(m,Lang.t("APK ixrac edilmədi"),Toast.LENGTH_LONG).show();return;
  }
  int token=m.installer.begin(Lang.t("APK ixrac edilir…"));
  m.worker.execute(()->{
   boolean complete=false;
   try{
    File tmp=File.createTempFile("pull735-",".apk",m.getCacheDir());
    try(OutputStream dest=m.getContentResolver().openOutputStream(uri,"wt")){
     if(dest==null)throw new IOException();
     if(paths.size()==1)copy(tmp,paths.get(0),dest,token);
     else try(ZipOutputStream zip=new ZipOutputStream(new BufferedOutputStream(dest))){
      zip.setLevel(0);
      for(String path:paths){
       zip.putNextEntry(new ZipEntry(new File(path).getName()));
       copy(tmp,path,zip,token);zip.closeEntry();
      }
     }
    }finally{tmp.delete();}
    complete=true;
   }catch(Exception e){
    try{android.provider.DocumentsContract.deleteDocument(m.getContentResolver(),uri);}catch(Exception ignored){}
   }
   final boolean ok=complete;
   m.post(token,()->report(ok));
  });
 }
 void copy(File tmp,String path,OutputStream out,int token)throws IOException{
  if(token!=m.generation)throw new IOException();
  int index=paths.indexOf(path)+1;
  m.post(token,()->m.installer.note("APK  "+index+" / "+paths.size()));
  link.pull(tmp,path,Math.max(0,tmp.getParentFile().getUsableSpace()-16777216L));
  try(ZipFile apk=new ZipFile(tmp)){
   if(apk.getEntry("AndroidManifest.xml")==null)throw new IOException();
  }
  android.content.pm.PackageInfo info=m.getPackageManager().getPackageArchiveInfo(tmp.getPath(),0);
  if((paths.size()==1||path.endsWith("/base.apk"))&&(info==null||!pkg.equals(info.packageName)))throw new IOException();
  try(InputStream in=new FileInputStream(tmp)){
   byte[] buffer=new byte[65536];int n;
   while((n=in.read(buffer))!=-1){
    if(token!=m.generation)throw new IOException();
    out.write(buffer,0,n);
   }
  }
  tmp.delete();
 }
}
