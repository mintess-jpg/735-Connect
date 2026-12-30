package az.mintess.connect735;

import android.app.Activity;
import android.content.*;
import android.content.pm.*;
import android.net.Uri;
import android.widget.*;
import java.io.*;
import java.util.*;

final class SignPage {
 static final int PICK=812,KEY=813,SAVE=814;
 final Main m;
 final LinearLayout page;
 final TextView summary,status;
 final Button pick,sign,custom;
 final ZonePicker zone;
 File source,output;
 PackageInfo info;
 volatile boolean closed;
 SignPage(Main host,LinearLayout root){
  m=host;
  page=m.panel(root,false,true);
  m.glyph(m.text(page,"APK   /   V2",13,Main.MINT,m.mono),7,Main.MINT);
  m.text(page,local("Faylı telefonda imzala. Avtomobilə qoşulmaq lazım deyil. APK quraşdırılmayacaq.",
    "Sign on your phone without connecting to a vehicle. The APK will not be installed.",
    "Подпишите APK на телефоне без подключения к автомобилю. Установка не выполняется."),14,Main.MUTED,m.regular);
  summary=m.text(page,Lang.t("Telefondan bir APK seç"),16,Main.TEXT,m.bold);
  summary.setPadding(0,m.dp(18),0,m.dp(10));
  pick=m.button(m.panel(page,true,false),Lang.t("APK seç"),false,()->choose(PICK));
  zone=new ZonePicker(m,page);
  sign=m.button(m.panel(page,true,false),local("İmzala və saxla","Sign and save","Подписать и сохранить")+" · Changan",true,()->prepare(null,"123456789".toCharArray()));
  custom=m.button(m.panel(page,true,false),Lang.t("Öz PKCS#12 açarım · APK v2"),false,()->choose(KEY));
  status=m.text(page,"",13,Main.MINT,m.regular);
  status.setAccessibilityLiveRegion(android.view.View.ACCESSIBILITY_LIVE_REGION_POLITE);
  ready("");
 }
 static String local(String az,String en,String ru){return Lang.lang==0?az:Lang.lang==2?ru:en;}
 void ready(String text){
  if(!text.isEmpty()){m.expandTerminal(true);m.log(text);}
  status.setText(text);
  m.installer.enable(zone.button,true);m.installer.enable(pick,true);
  m.installer.enable(sign,source!=null);
  m.installer.enable(custom,source!=null);
 }
 void busy(String text){
  m.expandTerminal(true);m.log(text);
  status.setText(text);
  for(Button b:new Button[]{pick,sign,custom,zone.button})m.installer.enable(b,false);
 }
 void choose(int id){
  try{
   m.startActivityForResult(new Intent(Intent.ACTION_OPEN_DOCUMENT).addCategory(Intent.CATEGORY_OPENABLE)
     .setType(id==PICK?"application/vnd.android.package-archive":"*/*"),id);
  }catch(ActivityNotFoundException e){ready(Lang.t("Fayl seçicisi tapılmadı"));}
 }
 boolean result(int id,int code,Intent data){
  if(id<PICK||id>SAVE)return false;
  Uri uri=code==Activity.RESULT_OK&&data!=null?data.getData():null;
  if(uri==null){if(id==SAVE){discard();ready("");}return true;}
  if(id==PICK)read(uri);
  else if(id==SAVE&&output!=null)save(uri);
  else if(id==KEY&&source!=null){
   EditText password=m.input(Lang.t("Açarın parolu"),true);
   new Popup(m).setTitle("PKCS#12").setView(password)
    .setNegativeButton(Lang.t("Ləğv et"),null)
    .setPositiveButton(Lang.t("Davam et"),(d,n)->{
     char[] secret=new char[password.length()];
     password.getText().getChars(0,secret.length,secret,0);password.setText("");
     prepare(uri,secret);
    }).show();
  }
  return true;
 }
 void copy(InputStream in,OutputStream out,boolean importing)throws IOException{
  byte[] buf=new byte[65536];int n;long size=0;
  while((n=in.read(buf))!=-1){
   if(closed||(size+=n)>2147483648L||importing&&m.getCacheDir().getUsableSpace()<16777216L)throw new IOException();
   out.write(buf,0,n);
  }
 }
 void read(Uri uri){
  if(source!=null)source.delete();
  source=null;info=null;summary.setText("");
  busy(Lang.t("APK oxunur…"));
  m.worker.execute(()->{
   File temp=null;
   try{
    temp=File.createTempFile("sign-input-",".apk",m.getCacheDir());
    try(InputStream in=m.getContentResolver().openInputStream(uri);OutputStream out=new FileOutputStream(temp)){copy(in,out,true);}
    PackageInfo pi=m.getPackageManager().getPackageArchiveInfo(temp.getPath(),0);
    if(pi==null||pi.applicationInfo==null)throw new IOException();
    File file=temp;
    m.runOnUiThread(()->{
     if(closed){file.delete();return;}
     source=file;info=pi;
     summary.setText(pi.packageName+"\n"+pi.versionName+String.format(Locale.ROOT,"   ·   %.1f MiB",file.length()/1048576.0));
     ready("");
    });
   }catch(Exception e){
    if(temp!=null)temp.delete();
    m.runOnUiThread(()->ready(local("APK oxunmadı","Cannot read APK","Не удалось прочитать APK")));
   }
  });
 }
 void prepare(Uri key,char[] secret){
  busy(Lang.t("İmzalanır…"));
  int requested=zone.pixels;Bridge car=m.bridge;String password=m.pass.getText().toString();File input=source;PackageInfo pi=info;
  m.worker.execute(()->{
   File temp=null;
   try{
    int inset=ZonePicker.resolve(requested,car,password);
    if(inset>0)m.runOnUiThread(()->m.log("Safezone 2.0 · "+inset+" px"));
    temp=File.createTempFile("sign-output-",".apk",m.getCacheDir());
    try(InputStream in=key==null?m.getAssets().open("cert.jks"):m.getContentResolver().openInputStream(key)){
     Signer.signCopy(in,secret,input,temp,pi.applicationInfo.minSdkVersion,inset);
    }
    PackageInfo check=m.getPackageManager().getPackageArchiveInfo(temp.getPath(),PackageManager.GET_SIGNING_CERTIFICATES);
    if(check==null||check.signingInfo==null||!pi.packageName.equals(check.packageName))throw new IOException();
    File file=temp;
    m.runOnUiThread(()->{
     if(closed){file.delete();return;}
     output=file;
     try{
      m.startActivityForResult(new Intent(Intent.ACTION_CREATE_DOCUMENT).addCategory(Intent.CATEGORY_OPENABLE)
       .setType("application/vnd.android.package-archive").putExtra(Intent.EXTRA_TITLE,pi.packageName+(inset>0?"-safezone-"+inset:"")+"-signed.apk"),SAVE);
     }catch(ActivityNotFoundException e){discard();ready(Lang.t("Fayl seçicisi tapılmadı"));}
    });
   }catch(Exception|LinkageError e){
    if(temp!=null)temp.delete();
    m.runOnUiThread(()->ready("SafezoneAuto".equals(e.getMessage())?ZonePicker.measureError():"Safezone".equals(e.getMessage())?ZonePicker.error():Lang.t("İmzalama alınmadı · açarı, parolu və APK-nı yoxla")));
   }finally{Arrays.fill(secret,'\0');}
  });
 }
 void save(Uri uri){
  File file=output;
  busy(Lang.t("İxrac"));
  m.worker.execute(()->{
   boolean ok=false;
   try{
    try(InputStream in=new FileInputStream(file);OutputStream out=m.getContentResolver().openOutputStream(uri,"wt")){copy(in,out,false);}
    ok=true;
   }catch(Exception ignored){}
   String msg=Lang.t(ok?"Saxlanıldı":"İxrac alınmadı");
   m.runOnUiThread(()->{discard();ready(msg);});
  });
 }
 void discard(){if(output!=null)output.delete();output=null;}
 void close(){closed=true;discard();if(source!=null)source.delete();}
}
