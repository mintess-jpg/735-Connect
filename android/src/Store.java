package az.mintess.connect735;

import android.app.Dialog;
import android.content.Intent;
import android.net.Uri;
import android.widget.*;
import java.io.*;
import java.net.URL;
import java.security.MessageDigest;
import javax.net.ssl.HttpsURLConnection;

final class Store {
 static String local(String az,String en,String ru){return Lang.lang==0?az:Lang.lang==2?ru:en;}
 static String glyph(String name){
  switch(name){
   case "735 Soundpad":return "♫";
   case "DVR Share":return "◉";
   case "HeliBoard":return "⌨";
   case "Waze":return "➤";
   case "NewPipe":return "▶";
   case "microG":return "µG";
   default:return name.substring(0,1);
  }
 }
 static void show(Main m){
  java.util.List<Button> directButtons=new java.util.ArrayList<>();
  Dialog dialog=new Dialog(m,android.R.style.Theme_Material_NoActionBar);
  ScrollView scroll=new ScrollView(m);scroll.setBackgroundColor(m.BG);
  LinearLayout list=m.panel(null,false,false);scroll.addView(list);
  int pad=m.dp(18);list.setPadding(pad,pad,pad,pad*2);
  LinearLayout top=m.panel(list,true,false);
  m.button(top,"‹  "+Lang.t("Bağla"),false,dialog::dismiss);
  m.text(list,Lang.t("Mağaza"),26,m.TEXT,m.bold);
  try(BufferedReader reader=new BufferedReader(new InputStreamReader(m.getAssets().open("store.tsv"),"UTF-8"))){
   int index=0;String line;
   while((line=reader.readLine())!=null){
    String[] row=line.split("\t");
    URL url=new URL(row[3]);String host=url.getHost();
    if(!url.getProtocol().equals("https")||url.getPort()!=-1||url.getUserInfo()!=null)throw new IOException();
    boolean manual=host.equals("www.apkmirror.com");
    if(!manual&&!host.equals("github.com")&&!host.equals("f-droid.org"))throw new IOException();
    if(index==0||index==2)m.text(list,index==0?"735   /   "+local("Bizim tətbiqlər","Our apps","Наши приложения"):local("Digər tətbiqlər","More apps","Другие приложения"),14,m.MINT,m.mono);
    LinearLayout card=m.panel(list,false,true);
    LinearLayout heading=m.panel(card,true,false);
    int tint=(m.MINT&0xffffff)|0x25000000;
    TextView icon=m.text(null,glyph(row[0]),19,m.MINT,m.bold);
    icon.setGravity(android.view.Gravity.CENTER);icon.setBackground(m.box(tint));m.slot(heading,icon,38,38);
    TextView title=m.text(null,row[0],19,m.TEXT,m.bold);m.slot(heading,title,0,40);
    title.getLayoutParams().height=-2;
    if(index++<2){android.graphics.drawable.GradientDrawable border=m.box(m.CARD);border.setStroke(m.dp(1),m.MINT);card.setBackground(border);}
    TextView badge=m.text(card,(manual?"APKMirror":host.equals("github.com")?"GitHub":"F-Droid")+"  ·  "+row[1],13,m.MINT,m.regular);
    badge.getLayoutParams().width=-2;badge.setPadding(m.dp(9),m.dp(4),m.dp(9),m.dp(4));badge.setBackground(m.box(tint));
    m.text(card,local(row[5],row[6],row[7]),14,m.TEXT,null);
    LinearLayout actions=m.panel(card,false,false);
    for(boolean direct:new boolean[]{false,true}){
     Button action=m.button(m.panel(actions,true,false),direct?local("Changan imzası ilə quraşdır","Install with Changan signing","Установить с подписью Changan"):local("+ Növbəyə əlavə et","+ Add to queue","+ В очередь"),direct,()->{
      if(m.installer.working||!m.scan.isEnabled()||direct&&m.bridge==null){
       Toast.makeText(m,direct&&m.bridge==null?local("Cihazı qoş","Connect a device","Подключите устройство"):local("Gözlə","Please wait","Подождите"),Toast.LENGTH_SHORT).show();return;
      }
      dialog.dismiss();m.open(1);
      if(!manual){m.installer.read(new Intent(),row,direct);return;}
      android.app.AlertDialog choice=new android.app.AlertDialog.Builder(m).setTitle(row[0]+" "+row[1])
       .setMessage(local("APKMirror-dan endir, sonra APK-nı seç.","Download from APKMirror, then select the APK.","Скачайте APK с APKMirror и выберите файл."))
       .setNeutralButton("APKMirror ↗",null).setPositiveButton(local("APK seç","Select APK","Выбрать APK"),(d,n)->{
        try{
         m.storeRow=row;m.storeDirect=direct;m.storeBridge=m.bridge;
         m.startActivityForResult(new Intent(Intent.ACTION_OPEN_DOCUMENT).setType("*/*").addCategory(Intent.CATEGORY_OPENABLE),1735);
        }catch(Exception e){m.storeRow=null;m.storeBridge=null;m.log(e.toString());}
       }).show();
       choice.getButton(-3).setOnClickListener(v->{
        try{m.startActivity(new Intent(Intent.ACTION_VIEW,Uri.parse(row[3])));}
        catch(Exception e){m.log(row[3]);}
       });
     });
     if(direct)directButtons.add(action);
    }
   }
  }catch(Exception e){m.expandTerminal(true);m.log(e.toString());return;}
  m.refreshStore=()->{
   boolean ready=m.bridge!=null&&!m.installer.working&&m.scan.isEnabled();
   for(Button b:directButtons){
    b.setEnabled(ready);b.setAlpha(ready?1f:.45f);
    b.setTooltipText(ready?null:m.bridge==null?Lang.t("Əvvəl qoşul"):local("Gözlə","Please wait","Подождите"));
   }
  };
  m.refreshStore.run();
  dialog.setOnDismissListener(d->m.refreshStore=null);
  dialog.setContentView(scroll);dialog.show();
 }
 static InputStream download(String source)throws Exception{
  URL url=new URL(source);
  for(int i=0;i<4;i++){
   if(!url.getProtocol().equals("https")||url.getPort()!=-1||url.getUserInfo()!=null||
      !(i==0?(url.getHost().equals("github.com")||url.getHost().equals("f-droid.org")):
        source.startsWith("https://github.com/")&&url.getHost().equals("release-assets.githubusercontent.com")))throw new IOException();
   HttpsURLConnection c=(HttpsURLConnection)url.openConnection();
   c.setInstanceFollowRedirects(false);c.setConnectTimeout(30000);c.setReadTimeout(30000);
   int code=c.getResponseCode();
   if(code==200)return c.getInputStream();
   String next=c.getHeaderField("Location");c.disconnect();
   if(code<300||code>=400||next==null)throw new IOException();
   url=new URL(url,next);
  }
  throw new IOException();
 }
 static void check(File file,String hash)throws Exception{
  MessageDigest sha=MessageDigest.getInstance("SHA-256");
  try(InputStream in=new FileInputStream(file)){
   byte[] bytes=new byte[65536];int n;
   while((n=in.read(bytes))!=-1)sha.update(bytes,0,n);
  }
  byte[] actual=sha.digest();
  for(int i=0;i<actual.length;i++)if((actual[i]&255)!=Integer.parseInt(hash.substring(i*2,i*2+2),16))throw new IOException("SHA-256");
 }
}
