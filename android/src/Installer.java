package az.mintess.connect735;

import android.app.*;
import android.content.*;
import android.content.pm.*;
import android.net.Uri;
import android.view.*;
import android.widget.*;

import java.io.*;
import java.util.*;
import java.util.zip.ZipFile;

final class Installer {
 String T(String text){return Lang.t(text);}
 final Main m;
 final Button browse,install,apps,systemApps;
 final TextView summary,stage;
 final ProgressBar bar;
 final Spinner sign;
 final ZonePicker zone;
 static final Uri CHANGAN=Uri.parse("asset:///cert.jks");
 File apk;
 PackageInfo info;
 int api;
 boolean working;
 static final int PICK=735,KEY=736;
 final TextView connection;
 Installer(Main host,LinearLayout root){
  m=host;
  LinearLayout panel=m.panel(root,false,true);
  m.glyph(m.text(panel,Lang.t("APK  /  QURAŞDIRMA"),12,Main.MINT,m.mono),1,Main.MINT);
  connection=m.text(panel,"",13,Main.MUTED,m.regular);
  connection.setGravity(android.view.Gravity.CENTER_VERTICAL);connection.setMinHeight(m.dp(48));
  connection.setBackground(m.box(Main.BG));connection.setPadding(m.dp(12),0,m.dp(12),0);
  connection.setOnClickListener(v->m.usbDrawer());
  connection.setAccessibilityLiveRegion(View.ACCESSIBILITY_LIVE_REGION_POLITE);
  summary=m.text(panel,Lang.t("Telefondan bir APK seç"),14,Main.TEXT,m.regular);
  summary.setOnClickListener(v->{if(!working&&m.scan.isEnabled())pick(PICK);});
  emptyZone(true);
  sign=new Spinner(m);
  ArrayAdapter<String> modes=new ArrayAdapter<>(m,android.R.layout.simple_spinner_item,new String[]{Lang.t("Orijinal imzanı saxla"),Lang.t("Changan açarı · APK v2"),Lang.t("Öz PKCS#12 açarım · APK v2")});
  modes.setDropDownViewResource(android.R.layout.simple_spinner_dropdown_item);
  sign.setAdapter(modes);sign.setSelection(m.pref.getInt("apkSigning",1));
  sign.setOnItemSelectedListener(new AdapterView.OnItemSelectedListener(){
   public void onItemSelected(AdapterView<?> parent,android.view.View view,int position,long id){
    m.pref.edit().putInt("apkSigning",position).apply();
   }
   public void onNothingSelected(AdapterView<?> parent){}
  });
  LinearLayout source=m.panel(panel,true,false);
  zone=new ZonePicker(m,panel);
  LinearLayout actions=m.panel(panel,true,false);
  browse=m.button(source,Lang.t("APK seç"),false,()->pick(PICK));
  m.button(source,Lang.t("Mağaza"),false,()->m.open(6));
  install=m.button(actions,Lang.t("Quraşdır"),true,()->inspect(true));
  LinearLayout row=m.panel(panel,true,false);
  jobs=m.button(row,T("Növbə"),false,this::queueDialog);
  inspect=m.button(row,T("Yoxla"),false,()->inspect(false));
  export=m.button(m.panel(panel,true,false),T("Changan v2 · İxrac"),false,()->m.controls.save(Controls.EXPORT,"application/vnd.android.package-archive",info.packageName+"-signed.apk"));
  bar=new ProgressBar(m,null,android.R.attr.progressBarStyleHorizontal);bar.setMax(100);
  bar.setProgressTintList(android.content.res.ColorStateList.valueOf(Main.MINT));m.add(panel,bar,8,8);
  stage=m.text(panel,"",12,Main.MUTED,m.regular);
  LinearLayout managed=m.panel(root,false,true);
  m.text(managed,Main.tr("Avtomobil","Vehicle","Автомобиль"),16,Main.TEXT,m.bold);
  apps=m.button(m.panel(managed,true,false),Lang.t("Avtomobildəki tətbiqlər"),false,()->list(false));
  systemApps=m.button(m.panel(managed,true,false),T("Sistem tətbiqləri"),false,()->list(true));
  m.glyph(apps,6,Main.MINT);
  idle();
 }
 void idle(){bar.setVisibility(View.GONE);stage.setVisibility(View.GONE);}
 void note(String s){stage.setVisibility(View.VISIBLE);stage.setText(s);}
 void enable(View v,boolean ok){
  v.setEnabled(ok);v.setAlpha(ok?1f:.45f);
  boolean needsBridge=v==install||v==apps||v==systemApps;
  v.setTooltipText(ok?null:working||!m.scan.isEnabled()?Main.tr("Gözlə","Please wait","Подождите"):needsBridge&&m.bridge==null?T("Əvvəl qoşul"):T("Telefondan bir APK seç"));
 }
 void update(boolean busy){
  boolean online=m.bridge!=null;
  connection.setText("●   "+T(online?"USB  /  Qoşuldu":m.selected==null?"USB  /  Ayrıldı":"USB  /  ADB aşkarlandı")+"   ›");
  connection.setTextColor(online?Main.MINT:Main.MUTED);
  boolean ready=!busy&&!working;
  zone.refresh();enable(zone.button,ready);enable(browse,ready);enable(sign,ready);enable(apps,ready&&m.bridge!=null);enable(systemApps,ready&&m.bridge!=null);
  enable(install,ready&&m.bridge!=null&&apk!=null);
  enable(jobs,ready&&apk!=null);enable(inspect,ready&&apk!=null);enable(export,ready&&apk!=null);
  ((View)jobs.getParent()).setVisibility(apk==null?View.GONE:View.VISIBLE);
  export.setVisibility(apk==null?View.GONE:View.VISIBLE);
  install.setVisibility(apk==null?View.GONE:View.VISIBLE);
  if(working){enable(m.scan,false);enable(m.send,false);enable(m.connect,false);}
 }
 void reset(){m.getWindow().clearFlags(WindowManager.LayoutParams.FLAG_KEEP_SCREEN_ON);api=0;if(working){working=false;bar.setVisibility(View.GONE);note(Lang.t("Bağlantı kəsildi · nəticəni yoxla"));}}
 void pick(int what){
  try{m.startActivityForResult(new Intent(Intent.ACTION_OPEN_DOCUMENT).addCategory(Intent.CATEGORY_OPENABLE)
    .putExtra(Intent.EXTRA_ALLOW_MULTIPLE,what==PICK).setType(what==PICK?"application/vnd.android.package-archive":"*/*"),what);}
  catch(ActivityNotFoundException e){note(Lang.t("Fayl seçicisi tapılmadı"));}
 }
 void result(int what,Uri uri){
  if(uri==null||working||!m.scan.isEnabled())return;

  if(what==KEY&&m.bridge!=null&&apk!=null){
   EditText input=m.input(Lang.t("Açarın parolu"),true);
   new Popup(m).setTitle("PKCS#12 · APK v2").setView(input)
    .setNegativeButton(Lang.t("Ləğv et"),null).setPositiveButton(Lang.t("İmzala və quraşdır"),(d,w)->{
     char[] key=new char[input.length()];input.getText().getChars(0,key.length,key,0);input.setText("");start(uri,key);
    }).show();
  }
 }
 int begin(String label){
  working=true;note(label);bar.setProgress(0);bar.setVisibility(View.VISIBLE);bar.setIndeterminate(true);
  m.state(label,true);m.getWindow().addFlags(WindowManager.LayoutParams.FLAG_KEEP_SCREEN_ON);
  return ++m.generation;
 }
 void finish(String message){
  working=false;bar.setVisibility(View.GONE);note(message);m.log(message);m.expandTerminal(true);
  m.getWindow().clearFlags(WindowManager.LayoutParams.FLAG_KEEP_SCREEN_ON);
  m.state(m.bridge!=null?Lang.t("USB  /  Qoşuldu"):m.selected==null?Lang.t("USB  /  ADB tapılmadı"):Lang.t("USB  /  ADB aşkarlandı"),false);
 }
 final ArrayList<Item> queue=new ArrayList<>();
 static final class Item{
  boolean direct;String hash;File file;PackageInfo pi;String description,result="";boolean split,manifestKnown=true;Set<String> abi=new TreeSet<>();
 }
 Item current;
 Button jobs,export,inspect;
 void emptyZone(boolean empty){
  summary.setClickable(empty);
  summary.setGravity(empty?Gravity.CENTER:Gravity.START);
  summary.setPadding(0,empty?m.dp(24):0,0,empty?m.dp(24):0);
  summary.setCompoundDrawablesWithIntrinsicBounds(0,empty?R.drawable.upload:0,0,0);
  summary.setCompoundDrawableTintList(android.content.res.ColorStateList.valueOf(Main.MINT));
  summary.setCompoundDrawablePadding(m.dp(10));
  android.graphics.drawable.GradientDrawable zone=m.box(Main.BG);
  zone.setStroke(m.dp(1),0x80bac0c8,m.dp(5),m.dp(4));zone.setCornerRadius(m.dp(14));
  summary.setBackground(empty?zone:null);
 }
 void show(Item item){
  emptyZone(item==null);
  if(current!=null&&current.direct&&current!=item)current.file.delete();
  current=item;apk=item==null?null:item.file;info=item==null?null:item.pi;
  summary.setText(item==null?T("Telefondan bir APK seç"):item.description);
  m.queueCount.setText("APK  ·  "+queue.size());
  jobs.setText(T("Növbə")+" · "+queue.size());
  update(!m.scan.isEnabled());
 }
 void queueDialog(){
  String[] labels=new String[queue.size()];
  for(int i=0;i<labels.length;i++){
   Item item=queue.get(i);labels[i]=(item==current?"✓ ":"")+item.pi.packageName+"  "+item.pi.versionName+"\n"+item.result;
  }
  new Popup(m).setTitle(T("Növbə")).setItems(labels,(d,n)->{show(queue.get(n));note(current.result);})
   .setNeutralButton(T("Sil"),(d,n)->{
    if(current!=null){queue.remove(current);current.file.delete();show(queue.isEmpty()?null:queue.get(0));idle();}
   }).setNegativeButton(T("Bağla"),null).show();
 }
 void read(Intent intent){read(intent,null,false);}
 void read(Intent intent,String[] row,boolean direct){read(intent,row,direct,false);}
 void read(Intent intent,String[] row,boolean direct,boolean saveOnly){
  Bridge selected=m.bridge;
  ArrayList<Uri> uris=new ArrayList<>();
  ClipData clip=intent.getClipData();
  if(row!=null)uris.add(intent.getData());
  else if(clip!=null){for(int i=0;i<clip.getItemCount()&&i<21;i++)uris.add(clip.getItemAt(i).getUri());}
  else if(intent.getData()!=null)uris.add(intent.getData());
  if(uris.isEmpty()||working||!m.scan.isEnabled())return;
  if(!saveOnly&&!direct&&queue.size()+uris.size()>20){note(T("Limit · 20 APK"));return;}
  int token=begin(T("APK oxunur…"));
  m.worker.execute(()->{
   ArrayList<Item> added=new ArrayList<>();
   for(Uri uri:uris){
    if(token!=m.generation)break;
    Item item=new Item();
    try{
     item.file=File.createTempFile("pick735-",".apk",m.getCacheDir());
     File cache=row==null?null:Store.cached(m,row);
     boolean fromCache=cache!=null&&uri==null&&cache.isFile();
     if(row!=null&&uri==null&&!fromCache&&row[3].startsWith("https://www.apkmirror.com/"))throw new IOException();
     long[] length={fromCache?cache.length():-1};
     int last=-1;
     try(InputStream in=row!=null&&uri==null?(!fromCache?Store.download(row[3],length):new FileInputStream(cache)):m.getContentResolver().openInputStream(uri);OutputStream out=new FileOutputStream(item.file)){
      byte[] buf=new byte[65536];long total=0;int n;
      while((n=in.read(buf))!=-1){
       if(token!=m.generation||(total+=n)>(row==null?1073741824L:167772160L)||item.file.getUsableSpace()<16777216L)throw new IOException();
       out.write(buf,0,n);
       if(row!=null){
        int step=(int)(length[0]>0?Math.min(100,total*100/length[0]):total/1048576);
        if(step!=last){
         last=step;
         m.post(token,()->{bar.setIndeterminate(length[0]<=0);bar.setProgress(step);note(row[0]+"  ·  "+step+(length[0]>0?"%":" MiB"));});
        }
       }
      }
     }
     if(row!=null){item.hash=row[4];try{Store.check(item.file,item.hash);}catch(IOException e){if(cache!=null&&uri==null)cache.delete();throw e;}
      Catalog.requireListed(item.hash);
      Store.verifyPublisher(item.file,row);
      item.direct=direct;}
     try(ZipFile zip=new ZipFile(item.file)){
      if(zip.getEntry("AndroidManifest.xml")==null)throw new IOException();
      Enumeration<? extends java.util.zip.ZipEntry> entries=zip.entries();
      while(entries.hasMoreElements()){
       String name=entries.nextElement().getName();
       if(name.matches("lib/[a-zA-Z0-9_-]{1,30}/[^/]+\\.so"))item.abi.add(name.split("/")[1]);
      }
     }
     PackageManager pm=m.getPackageManager();
     PackageInfo pi=pm.getPackageArchiveInfo(item.file.getPath(),PackageManager.GET_SIGNING_CERTIFICATES);
     if(pi==null)pi=pm.getPackageArchiveInfo(item.file.getPath(),0);
     if(pi==null||pi.applicationInfo==null||!pi.packageName.matches("[A-Za-z0-9_.]+"))throw new IOException();
     if(row!=null&&!pi.packageName.equals(row[2]))throw new IOException();
     item.pi=pi;
     ApplicationInfo ai=pi.applicationInfo;ai.sourceDir=ai.publicSourceDir=item.file.getPath();
     String label=ai.loadLabel(pm).toString().replaceAll("[\\p{Cntrl}\\p{Cf}]"," ");
     try(android.content.res.XmlResourceParser xml=pm.getResourcesForApplication(ai).getAssets().openXmlResourceParser("AndroidManifest.xml")){
      while(xml.next()!=2&&xml.getEventType()!=1){}
      item.split=xml.getAttributeValue(null,"split")!=null||xml.getAttributeBooleanValue("http://schemas.android.com/apk/res/android","isSplitRequired",false);
     }catch(Exception ignored){item.manifestKnown=false;}
     item.description=label.substring(0,Math.min(60,label.length()))+"  ·  "+pi.versionName+"\n"+pi.packageName+
      String.format(Locale.ROOT,"\n%.1f MiB   /   min API %d",item.file.length()/1048576.0,ai.minSdkVersion);
     if(cache!=null&&!fromCache&&!item.split)try{Store.save(item.file,cache);}catch(IOException ignored){}
     added.add(item);
    }catch(Exception e){if(item.file!=null)item.file.delete();}
   }
   m.runOnUiThread(()->{
    if(token!=m.generation){for(Item item:added)item.file.delete();return;}
    if(row!=null&&added.isEmpty()){if(saveOnly)Toast.makeText(m,Store.local("APK saxlanılmadı","APK not saved","APK не сохранён"),Toast.LENGTH_SHORT).show();finish(row[0]+" · "+Store.local("Endirmə və ya APK yoxlaması uğursuz oldu","Download or APK verification failed","Ошибка загрузки или проверки APK"));return;}
    if(saveOnly){
     for(Item copy:added)copy.file.delete();
     String result=Store.cached(m,row).isFile()?Store.local("Oflayn saxlanıldı","Saved offline","Сохранено офлайн"):Store.local("Keşə yazılmadı","Could not save offline","Не удалось сохранить");
     finish(result);Toast.makeText(m,result,Toast.LENGTH_SHORT).show();return;
    }
    if(direct&&(selected==null||selected!=m.bridge)){added.get(0).file.delete();finish("USB ×");return;}
    if(!direct)queue.addAll(added);
    finish(T("APK hazırdır")+" · "+added.size()+"/"+uris.size());
    show(added.isEmpty()?current:added.get(0));
    if(direct)inspect(true);
   });
  });
 }
 static String fingerprint(PackageInfo pi){
  try{
   byte[] digest=java.security.MessageDigest.getInstance("SHA-256").digest(pi.signingInfo.getApkContentsSigners()[0].toByteArray());
   StringBuilder s=new StringBuilder();for(byte b:digest)s.append(String.format(Locale.ROOT,"%02X",b&255));return s.toString();
  }catch(Exception e){return "?";}
 }
 void inspect(boolean installNow){
  Item item=current;if(item==null)return;
  String base=item.description+"\nABI · "+(item.abi.isEmpty()?"—":item.abi)+"\nSplit · "+(!item.manifestKnown?"?":item.split?"✓":"—")+
   "\nversionCode · "+info.getLongVersionCode()+"\nSHA-256 · "+fingerprint(info);
  boolean reject=item.split||api>0&&info.applicationInfo.minSdkVersion>api;
  Bridge link=m.bridge;
  if(link==null){report(base,false,reject);return;}
  String pass=m.pass.getText().toString();int token=begin(T("Uyğunluq"));
  m.worker.execute(()->{
   try{
    String response=link.shell("echo; echo ABI=$(getprop ro.product.cpu.abilist); df -k /data; pm list packages --show-versioncode "+item.pi.packageName,pass,20000);
    String abi="?",version="?";long free=-1;boolean blocked=reject;
    for(String l:response.split("\n")){
     if(l.startsWith("ABI=")&&l.length()>4)abi=l.substring(4).trim();
     if(l.startsWith("package:"+item.pi.packageName+" versionCode:"))version=l.substring(l.lastIndexOf(':')+1).trim();
     String[] cols=l.trim().split("\\s+");if(cols.length>=6&&cols[cols.length-1].equals("/data"))
      try{free=Long.parseLong(cols[3]);}catch(NumberFormatException ignored){}
    }
    if(!abi.equals("?")&&!item.abi.isEmpty()&&Collections.disjoint(Arrays.asList(abi.split(",")),item.abi))blocked=true;
    String details=base+"\n\nAndroid API · "+(api==0?"?":api)+"\nABI · "+abi+"\n/data · "+(free<0?"?":free/1024+" MiB")+"\n"+T("Quraşdırılmış versiya")+" · "+version;
    if(free>=0&&free*1024<item.file.length()){blocked=true;details+="\n"+T("Yer çatmır");}
    try{if(Long.parseLong(version)>item.pi.getLongVersionCode())details+="\n"+T("Köhnə versiya");}catch(NumberFormatException ignored){}
    final boolean stop=blocked;final String body=details;
    m.post(token,()->{finish(T("Uyğunluq"));report(body,installNow,stop);});
   }catch(Exception e){fail(token,link);}
  });
 }
 void report(String text,boolean proceed,boolean stop){
  Popup b=new Popup(m).setTitle(stop?T("Uyğun deyil"):T("Uyğunluq"))
   .setMessage(text+"\n\n? · "+T("Məlum deyil")).setNegativeButton(T("Bağla"),null);
  if(proceed&&!stop)b.setPositiveButton(T("Davam et"),(d,n)->{if(m.bridge!=null)confirm();});
  b.show();
 }
 void confirm(){
  if(api>0&&info.applicationInfo.minSdkVersion>api){note(Lang.t("Uyğun deyil · avtomobil API ")+api);return;}
  Item target=current;Bridge session=m.bridge;
  int mode=target.direct?1:sign.getSelectedItemPosition();
  if(zone.pixels!=0&&mode==0){note(Main.tr("Safezone üçün imzalama seç.","Choose signing for Safezone.","Для Safezone выберите подпись."));return;}
  new Popup(m).setTitle(Lang.t("Avtomobilə quraşdırılsın?"))
   .setMessage((zone.pixels==0?"":zone.label()+"\n")+summary.getText()+"\n\n"+(mode==1?Lang.t("Changan açarı ilə imzalanacaq."):mode==2?Lang.t("İmza dəyişəcək. Öz PKCS#12 faylını seç."):Lang.t("Mövcud imza saxlanacaq."))+
    Lang.t("\nEyni paket varsa, yenilənəcək. Yalnız etibar etdiyin APK-nı avtomobil dayananda quraşdır."))
   .setNegativeButton(Lang.t("Ləğv et"),null).setPositiveButton(Lang.t("Davam et"),(d,w)->{
    if(current==target&&session==m.bridge&&m.bridge!=null&&!working){if(mode==1)start(CHANGAN,"123456789".toCharArray());else if(mode==2)pick(KEY);else start(null,new char[0]);}
   }).show();
 }
 void fail(int token,Bridge link){
  link.close();m.post(token,()->{m.reset();finish(Lang.t("ADB cavab vermədi · yenidən qoşul və siyahını yoxla"));});
 }
 static final class InstallResult {
 static boolean confirmed(String output){
  boolean ok=false;
  for(String line:output.split("\n")){
   String value=line.trim();
   if(value.startsWith("Failure")||value.startsWith("Error")||value.contains("INSTALL_FAILED_")||value.contains("INSTALL_PARSE_FAILED_"))return false;
   if(value.equals("Success"))ok=true;
  }
  return ok;
 }
 static <E> boolean remove(java.util.List<E> items,E installed,boolean success){
  return success&&items.remove(installed);
 }
 }
 void start(Uri key,char[] secret){
  if(m.bridge==null||working){Arrays.fill(secret,'\0');return;}
  Item installing=current;
  Bridge link=m.bridge;String pass=m.pass.getText().toString();File source=installing.file;
  if(current.direct&&key!=CHANGAN)return;
  final int requested=zone.pixels;
  String expected=current.hash;
  int min=info.applicationInfo.minSdkVersion;
  int token=begin(key==null?Lang.t("Köçürülür…"):Lang.t("İmzalanır…"));
  m.worker.execute(()->{
   File signed=null;boolean transfer=false;
   try{
    int inset=ZonePicker.resolve(requested,link,pass);
    if(token!=m.generation||link!=m.bridge)return;
    if(inset>0)m.post(token,()->m.log("Safezone 2.0 · "+inset+" px"));
    if(expected!=null){Catalog.requireListed(expected);Store.check(source,expected);}
    if(key!=null){
     signed=File.createTempFile("signed735-",".apk",m.getCacheDir());
     try(InputStream stream=key==CHANGAN?m.getAssets().open("cert.jks"):m.getContentResolver().openInputStream(key)){
      Signer.signCopy(stream,secret,source,signed,min,inset);
     }
     PackageInfo check=m.getPackageManager().getPackageArchiveInfo(signed.getPath(),PackageManager.GET_SIGNING_CERTIFICATES);
     if(check==null||check.signingInfo==null)throw new IOException();
    }
    if(token!=m.generation)return;
    String remote="/data/local/tmp/735-"+UUID.randomUUID()+".apk";
    if(!m.pref.edit().putBoolean("pending",true).commit())throw new IOException();
    if(token!=m.generation)return;
    transfer=true;
    m.post(token,()->{bar.setIndeterminate(false);m.status.setText(Lang.t("ADB  /  Köçürülür"));});
    link.push(signed==null?source:signed,remote,p->m.post(token,()->{bar.setProgress(p);note(Lang.t("Köçürülür · ")+p+"%");}));
    m.post(token,()->{bar.setIndeterminate(true);note(Lang.t("Quraşdırılır…"));m.status.setText(Lang.t("ADB  /  Quraşdırılır"));});
    String output=link.shell("setprop vecentek.model 1; pm install -r '"+remote+"'; rm -f '"+remote+"'",pass,180000);
    String message=Lang.t("Quraşdırma təsdiqlənmədi · siyahını yoxla");
    for(String line:output.split("\n")){
     if(line.contains("INSTALL_FAILED_")||line.contains("INSTALL_PARSE_FAILED_")){
      java.util.regex.Matcher err=java.util.regex.Pattern.compile("INSTALL_[A-Z_]+").matcher(line);
      if(err.find())message=Lang.t("Xəta · ")+err.group();
     }
    }
    m.pref.edit().remove("pending").apply();
    boolean success=InstallResult.confirmed(output);
    String result=success?Lang.t("Quraşdırıldı · ")+installing.pi.packageName:message;
    m.post(token,()->{
     installing.result=result;
     if(InstallResult.remove(queue,installing,success)){
      installing.file.delete();
      show(current==installing?(queue.isEmpty()?null:queue.get(0)):current);
     }
     finish(result);
    });
   }catch(Exception|LinkageError e){
    if(transfer)fail(token,link);else if("SafezoneAuto".equals(e.getMessage()))m.post(token,()->finish(ZonePicker.measureError()));else if("Safezone".equals(e.getMessage()))m.post(token,()->finish(ZonePicker.error()));else m.post(token,()->finish(Lang.t("İmzalama alınmadı · açarı, parolu və APK-nı yoxla")));
   }finally{Arrays.fill(secret,'\0');if(signed!=null)signed.delete();}
  });
 }
 void list(boolean system){
  String title=system?T("Sistem tətbiqləri")+" · ":T("Üçüncü tərəf tətbiqləri · ");
  Bridge link=m.bridge;String pass=m.pass.getText().toString();int token=begin(Lang.t("Tətbiqlər oxunur…"));
  m.worker.execute(()->{
   try{
    String reply=link.shell("pm list packages "+(system?"-s":"-3")+" && echo __735_DONE__",pass,30000);
    ArrayList<String> packages=new ArrayList<>();
    for(String s:reply.split("\n"))if(s.startsWith("package:"))packages.add(s.substring(8).trim());
    Collections.sort(packages);
    m.post(token,()->{
     if(!reply.contains("__735_DONE__")){finish(Lang.t("Siyahı alınmadı"));return;}
     finish(title+packages.size());
     LinearLayout panel=m.panel(null,false,true);
     EditText search=m.input(Lang.t("Paket adı ilə axtar"),false);m.add(panel,search,46,0);
     ListView list=new ListView(m);
     list.setNestedScrollingEnabled(true);
     ArrayAdapter<String> adapter=new ArrayAdapter<>(m,android.R.layout.simple_list_item_1,new ArrayList<>(packages));
     list.setOnItemClickListener((v,view,index,id)->{if(link==m.bridge)m.controls.app(adapter.getItem(index));});
     list.setAdapter(adapter);m.add(panel,list,320,6);
     search.addTextChangedListener(new android.text.TextWatcher(){
      public void beforeTextChanged(CharSequence s,int a,int b,int c){}
      public void onTextChanged(CharSequence s,int a,int b,int c){
       String part=s.toString().trim().toLowerCase(Locale.ROOT);
       adapter.setNotifyOnChange(false);adapter.clear();
       for(String name:packages)if(name.toLowerCase(Locale.ROOT).contains(part))adapter.add(name);
       adapter.notifyDataSetChanged();
      }
      public void afterTextChanged(android.text.Editable s){}
     });
     new Popup(m).setTitle(title+packages.size()).setView(panel).setPositiveButton(Lang.t("Bağla"),null).show();
    });
   }catch(Exception e){fail(token,link);}
  });
 }
}
