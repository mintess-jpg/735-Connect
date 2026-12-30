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
 static File cached(Main m,String[] row){return new File(m.getCacheDir(),row[4]+".apk");}
 static void show(Main m){
  java.util.List<Button> directButtons=new java.util.ArrayList<>();
  Dialog dialog=new Dialog(m,android.R.style.Theme_Material_NoActionBar);
  ScrollView scroll=new ScrollView(m);scroll.setBackgroundColor(m.BG);
  LinearLayout list=m.panel(null,false,false);scroll.addView(list);
  int pad=m.dp(18);list.setPadding(pad,pad,pad,pad*2);
  LinearLayout top=m.panel(list,true,false);
  m.button(top,"‹  "+Lang.t("Bağla"),false,dialog::dismiss);
  m.text(list,Lang.t("Mağaza"),26,m.TEXT,m.bold);
  EditText search=m.input(local("Tətbiq və ya paket axtar","Search apps or packages","Поиск по приложению или пакету"),false);
  search.setTypeface(m.regular);m.add(list,search,48,12);
  String[] categories={local("Hamısı","All apps","Все приложения"),"735",local("Klaviatura","Keyboard","Клавиатура"),local("Naviqasiya","Navigation","Навигация"),local("Media","Media","Медиа"),local("Xidmətlər","Services","Сервисы"),local("Telefon bağlantısı","Phone projection","Проекция телефона")};
  int[] kind={0};
  java.util.List<Runnable> filters=new java.util.ArrayList<>();
  java.util.List<android.view.View> cards=new java.util.ArrayList<>();
  java.util.List<android.view.View> headings=new java.util.ArrayList<>();
  java.util.Map<String,Long> versions=new java.util.HashMap<>();
  LinearLayout tools=m.panel(list,true,false);
  Button category=m.button(tools,categories[0]+"  ▾",false,()->{});
  Button check=m.button(tools,local("Versiyaları yoxla","Check versions","Проверить версии"),false,()->{});
  TextView status=m.text(list,"",14,m.MUTED,m.regular);
  status.setVisibility(8);
  check.setOnClickListener(v->{
   Bridge link=m.bridge;
   if(link==null||m.installer.working||!m.scan.isEnabled())return;
   String password=m.pass.getText().toString();
   int token=m.installer.begin(Lang.t("Tətbiqlər oxunur…"));
   status.setText(Lang.t("Tətbiqlər oxunur…"));status.setVisibility(0);
   m.worker.execute(()->{
    java.util.Map<String,Long> found=new java.util.HashMap<>();
    try{
     String reply=link.shell("pm list packages --show-versioncode && echo __735_DONE__",password,30000);
     if(reply.contains("__735_DONE__")){
      java.util.regex.Matcher match=java.util.regex.Pattern.compile("(?m)^package:(\\S+)\\s+versionCode:(\\d+)").matcher(reply);
      while(match.find())found.put(match.group(1),Long.valueOf(match.group(2)));
     }
    }catch(Exception ignored){found.clear();}
    m.post(token,()->{
     versions.clear();if(link==m.bridge)versions.putAll(found);
     String msg=versions.isEmpty()?local("Versiyalar oxunmadı","Could not read versions","Не удалось прочитать версии"):local("Yoxlanıldı","Checked","Проверено");
     status.setText(msg);m.installer.finish(msg);
     for(Runnable update:filters)update.run();
    });
   });
  });
  try(BufferedReader reader=new BufferedReader(new InputStreamReader(m.getAssets().open("store.tsv"),"UTF-8"))){
   int index=0;String line;
   while((line=reader.readLine())!=null){
    String[] row=line.split("\t");
    URL url=new URL(row[3]);String host=url.getHost();
    if(!url.getProtocol().equals("https")||url.getPort()!=-1||url.getUserInfo()!=null)throw new IOException();
    boolean manual=host.equals("www.apkmirror.com");
    if(!manual&&!host.equals("github.com")&&!host.equals("f-droid.org"))throw new IOException();
    if(index==0||index==2)headings.add(m.text(list,index==0?"735   /   "+local("Bizim tətbiqlər","Our apps","Наши приложения"):local("Digər tətbiqlər","More apps","Другие приложения"),14,m.MINT,m.mono));
    LinearLayout card=m.panel(list,false,true);
    LinearLayout heading=m.panel(card,true,false);
    int tint=(m.MINT&0xffffff)|0x25000000;
    ImageView icon=new ImageView(m);
    try(InputStream in=m.getAssets().open("icons/"+row[2]+".png")){icon.setImageBitmap(android.graphics.BitmapFactory.decodeStream(in));}
    m.slot(heading,icon,40,40);heading.setGravity(android.view.Gravity.CENTER_VERTICAL);
    TextView title=m.text(null,row[0],19,m.TEXT,m.bold);m.slot(heading,title,0,40);
    title.getLayoutParams().height=-2;
    if(index++<2){android.graphics.drawable.GradientDrawable border=m.box(m.CARD);border.setStroke(m.dp(1),m.MINT);card.setBackground(border);}
    TextView badge=m.text(card,(manual?"APKMirror":host.equals("github.com")?"GitHub":"F-Droid")+"  ·  "+row[1],13,m.MINT,m.regular);
    badge.getLayoutParams().width=-2;badge.setPadding(m.dp(9),m.dp(4),m.dp(9),m.dp(4));badge.setBackground(m.box(tint));
    String summary=local(row[5],row[6],row[7]);
    TextView desc=m.text(card,summary,14,m.TEXT,null);
    cards.add(card);
    String keywords=(row[0]+" "+row[2]+" "+host).toLowerCase(java.util.Locale.ROOT);
    filters.add(()->{
     boolean visible=(kind[0]==0||kind[0]==Integer.parseInt(row[9]))&&keywords.contains(search.getText().toString().trim().toLowerCase(java.util.Locale.ROOT));
     card.setVisibility(visible?0:8);
     Long code=versions.get(row[2]);long target=Long.parseLong(row[8]);
     String state=code==null?"":code<target?local("Yeniləmə var","Update available","Есть обновление"):code>target?local("Daha yeni versiya quraşdırılıb","Newer version installed","Установлена более новая версия"):local("Quraşdırılıb","Installed","Установлено");
     desc.setText(state.isEmpty()?summary:state+"  ·  "+summary);
    });
    LinearLayout actions=m.panel(card,false,false);
    for(boolean direct:new boolean[]{false,true}){
     Button action=m.button(m.panel(actions,true,false),direct?local("Changan imzası ilə quraşdır","Install with Changan signing","Установить с подписью Changan"):local("+ Növbəyə əlavə et","+ Add to queue","+ В очередь"),direct,()->{
      if(m.installer.working||!m.scan.isEnabled()||direct&&m.bridge==null){
       Toast.makeText(m,direct&&m.bridge==null?local("Cihazı qoş","Connect a device","Подключите устройство"):local("Gözlə","Please wait","Подождите"),Toast.LENGTH_SHORT).show();return;
      }
      dialog.dismiss();m.open(1);
      if(!manual||cached(m,row).isFile()){m.installer.read(new Intent(),row,direct);return;}
      Button link=new Button(m);link.setText("APKMirror ↗");link.setTextColor(m.MINT);link.setBackground(m.box(m.BG));
      new Popup(m).setTitle(row[0]+" "+row[1])
       .setMessage(local("APKMirror-dan endir, sonra APK-nı seç.","Download from APKMirror, then select the APK.","Скачайте APK с APKMirror и выберите файл."))
       .setView(link).setPositiveButton(local("APK seç","Select APK","Выбрать APK"),(d,n)->{
        try{
         m.storeRow=row;m.storeDirect=direct;m.storeBridge=m.bridge;
         m.startActivityForResult(new Intent(Intent.ACTION_OPEN_DOCUMENT).setType("*/*").addCategory(Intent.CATEGORY_OPENABLE),1735);
        }catch(Exception e){m.storeRow=null;m.storeBridge=null;m.log(e.toString());}
       }).show();
       link.setOnClickListener(v->{
        try{m.startActivity(new Intent(Intent.ACTION_VIEW,Uri.parse(row[3])));}
        catch(Exception e){m.log(row[3]);}
       });
     });
     if(direct)directButtons.add(action);
    }
   }
  }catch(Exception e){m.expandTerminal(true);m.log(e.toString());return;}
  TextView empty=m.text(list,local("Tətbiq tapılmadı","No apps found","Приложения не найдены"),16,m.MUTED,m.regular);
  Runnable filter=()->{
   for(Runnable update:filters)update.run();
   for(android.view.View h:headings)h.setVisibility(kind[0]==0&&search.length()==0?0:8);
   empty.setVisibility(8);
   for(android.view.View card:cards)if(card.getVisibility()==0)return;
   empty.setVisibility(0);
  };
  category.setOnClickListener(v->new Popup(m).setTitle(Lang.t("Mağaza")).setItems(categories,(d,i)->{
   kind[0]=i;category.setText(categories[i]+"  ▾");filter.run();
  }).show());
  search.addTextChangedListener(new android.text.TextWatcher(){
   public void beforeTextChanged(CharSequence s,int i,int n,int a){}
   public void onTextChanged(CharSequence s,int i,int n,int a){}
   public void afterTextChanged(android.text.Editable text){filter.run();}
  });
  filter.run();
  directButtons.add(check);
  m.refreshStore=()->{
   if(m.bridge==null){versions.clear();status.setVisibility(8);filter.run();}
   boolean ready=m.bridge!=null&&!m.installer.working&&m.scan.isEnabled();
   for(Button b:directButtons){
    b.setEnabled(ready);b.setAlpha(ready?1f:.45f);
    b.setTooltipText(ready?null:m.bridge==null?Lang.t("Əvvəl qoşul"):local("Gözlə","Please wait","Подождите"));
   }
  };
  m.refreshStore.run();
  dialog.setOnDismissListener(d->m.refreshStore=null);
  dialog.setContentView(scroll);dialog.getWindow().setSoftInputMode(android.view.WindowManager.LayoutParams.SOFT_INPUT_STATE_ALWAYS_HIDDEN|android.view.WindowManager.LayoutParams.SOFT_INPUT_ADJUST_RESIZE);dialog.show();
 }
 static InputStream download(String source,long[] length)throws Exception{
  URL url=new URL(source);
  for(int i=0;i<4;i++){
   if(!url.getProtocol().equals("https")||url.getPort()!=-1||url.getUserInfo()!=null||
      !(i==0?(url.getHost().equals("github.com")||url.getHost().equals("f-droid.org")):
        source.startsWith("https://github.com/")&&url.getHost().equals("release-assets.githubusercontent.com")))throw new IOException();
   HttpsURLConnection c=(HttpsURLConnection)url.openConnection();
   c.setInstanceFollowRedirects(false);c.setConnectTimeout(30000);c.setReadTimeout(30000);
   int code=c.getResponseCode();
   if(code==200){length[0]=c.getContentLengthLong();return c.getInputStream();}
   String next=c.getHeaderField("Location");c.disconnect();
   if(code<300||code>=400||next==null)throw new IOException();
   url=new URL(url,next);
  }
  throw new IOException();
 }
 static void check(File file,String hash)throws Exception{
  if(!hash.matches("[0-9a-fA-F]{64}"))throw new IOException("SHA-256");
  MessageDigest sha=MessageDigest.getInstance("SHA-256");
  try(InputStream in=new FileInputStream(file)){
   byte[] bytes=new byte[65536];int n;
   while((n=in.read(bytes))!=-1)sha.update(bytes,0,n);
  }
  byte[] actual=sha.digest();
  for(int i=0;i<actual.length;i++)if((actual[i]&255)!=Integer.parseInt(hash.substring(i*2,i*2+2),16))throw new IOException("SHA-256");
 }
}
