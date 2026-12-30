package az.mintess.connect735;
import android.app.*;
import android.content.*;
import android.content.pm.*;
import android.net.Uri;
import android.widget.*;
import java.io.*;
import java.util.*;

final class Controls {
 static final String[] MODELS=("Auto|Qiyuan A05|UNI-V|CS55 Plus|Nevo A06|Nevo A07|Nevo Q05|Nevo Q06|Nevo Q07|Nevo E07|UNI-T|UNI-K|UNI-Z|CS35 Plus|CS75 Plus|CS95|Alsvin|Eado Plus|Lamore|Lumin|Hunter|CS85|X5 Plus|X7 Plus|CS15|Deepal G318|Deepal S09|Deepal S07|Deepal S05|CS75 Pro|Eado Max|Deepal L07|Deepal SL03|CS35 Max|F70|UNI-S").split("\\|");
 ApkPull pendingPull;
 final Main m;
 final Installer i;
 static final int SHOT=738,LOG=739,EXPORT=740;
 Controls(Main host){m=host;i=m.installer;}
 String T(String s){return Lang.t(s);}
 String[] labels(){
  return new String[]{"Wi-Fi",T("Android ayarları"),T("Ekran görüntüsü"),T("Cihaz profili"),T("Diaqnostika"),T("Model"),T("Dil"),T("Rəng"),T("Şrift"),T("Kataloq"),T("Yeniləmələr")};
 }
 void action(int n){
   if(n<4&&m.bridge==null){Toast.makeText(m,T("Əvvəl qoşul"),0).show();return;}
   switch(n){
    case 0:run("am start -a android.net.wifi.PICK_WIFI_NETWORK",null,null);break;
    case 1:run("am start -a android.settings.SETTINGS",null,null);break;
    case 2:save(SHOT,"image/png","735-screen.png");break;
    case 3:run("echo; echo __735_INFO__; getprop ro.product.model; getprop ro.build.version.release; getprop ro.product.cpu.abilist; wm size; wm density; grep MemTotal /proc/meminfo; df -k /data",null,null);break;
    case 4:save(LOG,"text/plain","735-diagnostics.txt");break;
    case 5:select("model",MODELS);break;
    case 6:select("lang",new String[]{"Azərbaycan","English","Русский"});break;
    case 7:select("accent",new String[]{"Mint","Amber","Coral","Ice"});break;
    case 8:select("font",new String[]{"100%","115%","130%"});break;
    case 9:Updates.catalog(m);break;
    case 10:Updates.menu(m);break;
   }

 }
 void select(String key,String[] values){
  new Popup(m).setTitle("735 Connect").setSingleChoiceItems(values,m.pref.getInt(key,key.equals("lang")?Lang.lang:0),(d,n)->{
   d.dismiss();
   if(key.equals("model")){
    m.pref.edit().putInt(key,n).putString("modelName",values[n]).apply();m.sketch(m.detected);return;
   }
   new Popup(m).setMessage(T("Yenidən başladıqda bağlantı və növbə sıfırlanacaq."))
    .setPositiveButton(T("Davam et"),(a,w)->{m.pref.edit().putInt(key,n).apply();m.recreate();})
    .setNegativeButton(T("Ləğv et"),null).show();
  }).show();
 }
 void save(int id,String mime,String file){
  try{m.startActivityForResult(new Intent(Intent.ACTION_CREATE_DOCUMENT).setType(mime).addCategory(Intent.CATEGORY_OPENABLE).putExtra(Intent.EXTRA_TITLE,file),id);}
  catch(ActivityNotFoundException e){m.log(T("Fayl seçicisi tapılmadı"));}
 }
 void result(int id,Uri uri){
  if(uri==null||i.working||!m.scan.isEnabled())return;
  if(id==SHOT){if(m.bridge!=null)run("echo; echo __735_PNG__; screencap -p | base64",uri,null);return;}
  if(id!=EXPORT&&id!=LOG)return;
  if(id==EXPORT&&i.apk==null)return;
  // Export only allowlisted diagnostics, never the terminal or USB identifiers.
  String report="735 Connect 2.3.0-beta.4\nPhone API "+android.os.Build.VERSION.SDK_INT+
   "\nUSB devices "+m.manager.getDeviceList().size()+"\nADB "+(m.bridge!=null)+"\nHead unit API "+i.api+"\nQueue "+i.queue.size();
  int requested=id==EXPORT?i.zone.pixels:0;Bridge car=m.bridge;String password=m.pass.getText().toString();
  int token=i.begin(T("İxrac"));
  m.worker.execute(()->{
   File tmp=null;
   try{int inset=ZonePicker.resolve(requested,car,password);
   try(OutputStream out=m.getContentResolver().openOutputStream(uri,"wt")){
    if(id==LOG)out.write(report.getBytes("UTF-8"));
    else{
     tmp=File.createTempFile("export735-",".apk",m.getCacheDir());
     try(InputStream in=m.getAssets().open("cert.jks")){
      Signer.signCopy(in,"123456789".toCharArray(),i.apk,tmp,i.info.applicationInfo.minSdkVersion,inset);
     }
     try(InputStream in=new FileInputStream(tmp)){byte[] b=new byte[65536];int n;while((n=in.read(b))!=-1)out.write(b,0,n);}
    }
    out.flush();m.post(token,()->i.finish(T("Saxlanıldı")));
   }}catch(Exception|LinkageError e){m.post(token,()->i.finish("SafezoneAuto".equals(e.getMessage())?ZonePicker.measureError():"Safezone".equals(e.getMessage())?ZonePicker.error():T("İxrac alınmadı")));}
   finally{if(tmp!=null)tmp.delete();}
  });
 }
 void app(String pkg){
  if(!pkg.matches("[a-zA-Z0-9_.]+")||m.bridge==null||i.working)return;
  new Popup(m).setTitle(pkg).setItems(new String[]{T("Aç"),T("Tətbiq məlumatı"),T("Ad və ikon · 24 MiB"),T("APK-nı ixrac et")},(d,n)->{
   if(n==0)run("monkey -p "+pkg+" -c android.intent.category.LAUNCHER 1",null,null);
   if(n==1)run("am start -a android.settings.APPLICATION_DETAILS_SETTINGS -d package:"+pkg,null,null);
   if(n==3)new ApkPull(m,pkg).start();
   if(n==2)run("pm path "+pkg,null,pkg);
  }).show();
 }
 void run(String command,Uri dest,String pkg){
  Bridge link=m.bridge;if(link==null||i.working||!m.scan.isEnabled())return;
  String password=m.pass.getText().toString();int token=i.begin("ADB");
  m.worker.execute(()->{
   File temp=null;
   try{
    String response=link.shell(command,password,45000);
    if(dest!=null){
     int start=response.indexOf("__735_PNG__\n");if(start<0)throw new IOException();
     byte[] png=android.util.Base64.decode(response.substring(start+12),android.util.Base64.DEFAULT);
     if(png.length<20||png[0]!=(byte)137||png[1]!=80)throw new IOException();
     try(OutputStream out=m.getContentResolver().openOutputStream(dest,"wt")){out.write(png);}
     m.post(token,()->i.finish(T("Saxlanıldı")));
    }else if(pkg!=null){
     String path=null;
     for(String line:response.split("\n"))if(line.matches("package:/[A-Za-z0-9_./~+=-]+\\.apk")){path=line.substring(8);break;}
     if(path==null||path.contains("..")){m.post(token,()->i.finish(T("Məlum deyil")));return;}
     temp=File.createTempFile("meta735-",".apk",m.getCacheDir());
     String stat=link.shell("echo; stat -c %s '"+path+"'",password);
     if(!stat.trim().matches("(?s)(.*\\n)?[0-9]{1,8}")||Long.parseLong(stat.trim().substring(stat.trim().lastIndexOf('\n')+1))>25165824L){
      m.post(token,()->i.finish(T("Məlum deyil")));return;
     }
     link.pull(temp,path);
     PackageManager pm=m.getPackageManager();PackageInfo pi=pm.getPackageArchiveInfo(temp.getPath(),0);
     if(pi==null||!pkg.equals(pi.packageName)){m.post(token,()->i.finish(T("Məlum deyil")));return;}
     ApplicationInfo ai=pi.applicationInfo;ai.sourceDir=ai.publicSourceDir=temp.getPath();
     String label=ai.loadLabel(pm).toString();android.graphics.drawable.Drawable icon=ai.loadIcon(pm);
     m.post(token,()->{i.finish(pkg);new Popup(m).setTitle(label).setIcon(icon).setMessage(pkg+"\n"+pi.versionName).setPositiveButton(T("Bağla"),null).show();});
    }else{
     int pos=response.indexOf("__735_INFO__");
     String msg=pos<0?response.substring(Math.max(0,response.length()-500)):response.substring(pos+12);
     String safe=password.isEmpty()?msg:msg.replace(password,"***");
     m.post(token,()->{i.finish("ADB");new Popup(m).setTitle("735 Connect").setMessage(safe).setPositiveButton(T("Bağla"),null).show();});
    }
   }catch(Exception e){i.fail(token,link);}finally{if(temp!=null)temp.delete();}
  });
 }
}
