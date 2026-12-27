package az.mintess.connect735;

import android.app.*;
import android.content.*;
import android.content.pm.*;
import android.net.Uri;
import java.io.*;
import java.net.*;
import java.security.*;
import java.security.cert.CertificateFactory;
import java.util.*;
import org.json.*;

public class Updates extends android.content.BroadcastReceiver {
 static final String repo="mintess-jpg/735-Connect";
 static void catalog(Main m){
  String[] apps={"LocalSend  1.19.1  ·  Apache-2.0","NewPipe  0.29.3  ·  GPL-3.0"};
  String[] links={"localsend/localsend/releases/tag/v1.19.1","TeamNewPipe/NewPipe/releases/tag/v0.29.3"};
  new AlertDialog.Builder(m).setTitle(Lang.t("Kataloq")).setItems(apps,(d,n)->
   new AlertDialog.Builder(m).setTitle(apps[n]).setMessage(Lang.t("Avtomobildə uyğunluq sınağı aparılmayıb. APK-nı mənbədən endirib yoxla.")+"\n\ngithub.com/"+links[n])
    .setPositiveButton("GitHub",(x,y)->{
     try{m.startActivity(new Intent(Intent.ACTION_VIEW,Uri.parse("https://github.com/"+links[n])));}
     catch(ActivityNotFoundException e){m.log("GitHub · "+links[n]);}
    }).setNegativeButton(Lang.t("Bağla"),null).show()).show();
 }
 static void menu(Main m){
  new AlertDialog.Builder(m).setTitle(Lang.t("Yeniləmələr")).setSingleChoiceItems(new String[]{"Stable","Preview"},m.pref.getBoolean("preview",false)?1:0,
    (d,n)->m.pref.edit().putBoolean("preview",n==1).apply())
   .setPositiveButton(Lang.t("Yoxla"),(d,n)->check(m)).setNegativeButton(Lang.t("Bağla"),null).show();
 }
 static byte[] get(String url,int limit)throws Exception{
  HttpURLConnection c=(HttpURLConnection)new URL(url).openConnection();
  c.setConnectTimeout(10000);c.setReadTimeout(15000);c.setRequestProperty("User-Agent","735ConnectMobile");
  try(InputStream in=c.getInputStream()){
   if(!c.getURL().getProtocol().equals("https"))throw new IOException();
   ByteArrayOutputStream bytes=new ByteArrayOutputStream();byte[] buf=new byte[32768];int n;
   while((n=in.read(buf))!=-1){if(bytes.size()+n>limit)throw new IOException();bytes.write(buf,0,n);}
   return bytes.toByteArray();
  }finally{c.disconnect();}
 }
 static String sha(byte[] data)throws Exception{
  StringBuilder s=new StringBuilder();for(byte b:MessageDigest.getInstance("SHA-256").digest(data))s.append(String.format(Locale.ROOT,"%02x",b&255));return s.toString();
 }
 static void check(Main m){
  boolean preview=m.pref.getBoolean("preview",false);
  int token=m.installer.begin(Lang.t("Yeniləmələr"));
  m.worker.execute(()->{
   try{
    JSONArray list=new JSONArray(new String(get("https://api.github.com/repos/"+repo+"/releases?per_page=30",2097152),"UTF-8"));
    JSONObject next=null;
    for(int j=0;j<list.length();j++){
     JSONObject r=list.getJSONObject(j);
     if(r.optBoolean("draft")||!preview&&r.optBoolean("prerelease"))continue;
     if(!r.optString("tag_name").matches("v[0-9]+\\.[0-9]+\\.[0-9]+(-beta(\\.[0-9]+)?)?"))continue;
     JSONArray assets=r.optJSONArray("assets");
     boolean mobile=false;
     if(assets!=null)for(int a=0;a<assets.length();a++)
      if("mobile.txt".equals(assets.getJSONObject(a).optString("name")))mobile=true;
     if(mobile){next=r;break;}
    }
    PackageInfo self=m.getPackageManager().getPackageInfo(m.getPackageName(),PackageManager.GET_SIGNING_CERTIFICATES);
    if(next==null||next.getString("tag_name").equals("v"+self.versionName)){
     m.post(token,()->m.installer.finish(Lang.t("Yeni versiya yoxdur")));return;
    }
    String tag=next.getString("tag_name"),url="https://github.com/"+repo+"/releases/download/"+tag+"/";
    byte[] manifest=get(url+"mobile.txt",2048);
    java.security.Signature verifier=java.security.Signature.getInstance("SHA256withRSA");
    verifier.initVerify(CertificateFactory.getInstance("X.509").generateCertificate(new ByteArrayInputStream(self.signingInfo.getApkContentsSigners()[0].toByteArray())));
    verifier.update(manifest);if(!verifier.verify(get(url+"mobile.sig",1024)))throw new IOException();
    String[] fields=new String(manifest,"UTF-8").trim().split(" ");
    if(fields.length!=4||!fields[0].equals(tag)||!fields[2].equals("735-Connect-Mobile-"+tag+".apk")||!fields[3].matches("[a-f0-9]{64}"))throw new IOException();
    if(Long.parseLong(fields[1])<=self.getLongVersionCode()){m.post(token,()->m.installer.finish(Lang.t("Yeni versiya yoxdur")));return;}
    String body=next.optString("body");
    m.post(token,()->{
     m.installer.finish(tag);
     new AlertDialog.Builder(m).setTitle(tag).setMessage(body).setPositiveButton(Lang.t("Yüklə"),(d,n)->download(m,url,fields))
      .setNegativeButton(Lang.t("Bağla"),null).show();
    });
   }catch(Exception e){m.post(token,()->m.installer.finish(Lang.t("Yeniləmə yoxlanmadı")));}
  });
 }
 static void download(Main m,String url,String[] fields){
  if(!m.getPackageManager().canRequestPackageInstalls()){
   try{m.startActivity(new Intent(android.provider.Settings.ACTION_MANAGE_UNKNOWN_APP_SOURCES,Uri.parse("package:"+m.getPackageName())));}
   catch(Exception e){m.log(Lang.t("İcazə tələb olunur"));}return;
  }
  int token=m.installer.begin(Lang.t("Yüklə"));
  m.worker.execute(()->{
   PackageInstaller pi=m.getPackageManager().getPackageInstaller();int id=-1;
   try{
    byte[] data=get(url+fields[2],16777216);if(!sha(data).equals(fields[3])||token!=m.generation)throw new IOException();
    PackageInstaller.SessionParams params=new PackageInstaller.SessionParams(PackageInstaller.SessionParams.MODE_FULL_INSTALL);
    params.setAppPackageName(m.getPackageName());id=pi.createSession(params);
    try(PackageInstaller.Session session=pi.openSession(id)){
     try(OutputStream out=session.openWrite("base.apk",0,data.length)){out.write(data);session.fsync(out);}
     session.commit(PendingIntent.getBroadcast(m,id,new Intent(m,Updates.class),PendingIntent.FLAG_UPDATE_CURRENT|
      (android.os.Build.VERSION.SDK_INT>=31?PendingIntent.FLAG_MUTABLE:0)).getIntentSender());
    }
    m.post(token,()->m.installer.finish(Lang.t("Android təsdiqi")));
   }catch(Exception e){if(id>=0)try{pi.abandonSession(id);}catch(Exception ignored){}m.post(token,()->m.installer.finish(Lang.t("Yeniləmə yoxlanmadı")));}
  });
 }
 public void onReceive(Context context,Intent intent){
  int status=intent.getIntExtra(PackageInstaller.EXTRA_STATUS,1);
  if(status==PackageInstaller.STATUS_PENDING_USER_ACTION){
   Intent confirm=intent.getParcelableExtra(Intent.EXTRA_INTENT);
   if(confirm!=null)context.startActivity(confirm.addFlags(Intent.FLAG_ACTIVITY_NEW_TASK));
  }else if(status!=PackageInstaller.STATUS_SUCCESS)android.widget.Toast.makeText(context,Lang.t("Yeniləmə yoxlanmadı"),1).show();
 }
}
