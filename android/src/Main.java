package az.mintess.connect735;
import android.app.*;
import android.os.*;
import android.view.*;
import android.widget.*;
import android.content.*;
import android.graphics.*;
import android.graphics.drawable.*;
import android.hardware.usb.*;
import java.io.*;
import java.util.*;
import java.util.concurrent.*;

public class Main extends Activity {
 static final int BG=0xff121212,CARD=0xff1c1c1c,TEXT=0xfff5f5f5,MUTED=0xffbcbcbc,EDGE=0xff343434;
 static final String PERM="az.mintess.connect735.USB";
 static int MINT;
 SharedPreferences pref;
 Controls controls;Button menu;String detected="";String automatic="";
 Installer installer;TextView queueCount;
 protected void onActivityResult(int request,int code,Intent intent){
  super.onActivityResult(request,code,intent);
  if(code==RESULT_OK&&intent!=null){
   if(request==Installer.PICK)installer.read(intent);
   else if(request==Installer.KEY)installer.result(request,intent.getData());
   else controls.result(request,intent.getData());
  }
 }
 UsbManager manager; UsbDevice selected; UsbInterface adb;
 volatile Bridge bridge; volatile int generation;
 ExecutorService worker=Executors.newSingleThreadExecutor();
 TextView status,model,details,terminal; EditText pass,command; ImageView art;
 ScrollView logs; Button connect,send,scan; Typeface bold,mono,regular;
 int dp(int x){return Math.round(x*getResources().getDisplayMetrics().density);}
 GradientDrawable box(int c){GradientDrawable d=new GradientDrawable();d.setColor(c);d.setCornerRadius(dp(14));d.setStroke(dp(1),c==MINT?MINT:EDGE);return d;}
 LinearLayout panel(LinearLayout parent,boolean row,boolean card){
  LinearLayout p=new LinearLayout(this);p.setOrientation(row?0:1);p.setGravity(Gravity.CENTER_VERTICAL);
  if(card){p.setPadding(dp(14),dp(12),dp(14),dp(12));p.setBackground(box(CARD));}
  if(parent!=null)add(parent,p,-2,card?12:6);return p;
 }
 void add(LinearLayout p,View v,int h,int margin){
  LinearLayout.LayoutParams lp=new LinearLayout.LayoutParams(-1,h<0?h:dp(h));lp.topMargin=dp(margin);p.addView(v,lp);
 }
 void slot(LinearLayout p,View v,int w,int h){
  LinearLayout.LayoutParams lp=new LinearLayout.LayoutParams(dp(w),dp(h),w==0?1:0);
  if(p.getChildCount()>0)lp.leftMargin=dp(8);p.addView(v,lp);
 }
 TextView text(LinearLayout p,String s,int size,int color,Typeface font){
  TextView v=new TextView(this);v.setText(s);v.setTextSize(size*(1+.15f*pref.getInt("font",0)));v.setTextColor(color);v.setTypeface(font);
  if(p!=null)add(p,v,-2,3);return v;
 }
 Button button(LinearLayout p,String s,boolean primary,Runnable r){
  Button v=new Button(this);v.setAllCaps(false);v.setTypeface(bold);v.setTextSize(14);v.setText(s);
  v.setTextColor(primary?BG:TEXT);v.setBackground(box(primary?MINT:BG));v.setOnClickListener(x->r.run());v.setMinHeight(dp(46));v.setPadding(dp(5),dp(7),dp(5),dp(7));slot(p,v,0,46);v.getLayoutParams().height=-2;return v;
 }
 EditText input(String hint,boolean secret){
  EditText e=new EditText(this);e.setSingleLine();e.setTextSize(14);e.setHint(hint);e.setHintTextColor(MUTED);e.setTextColor(TEXT);
  e.setBackground(box(BG));e.setPadding(dp(10),0,dp(10),0);e.setSaveEnabled(false);e.setImportantForAutofill(View.IMPORTANT_FOR_AUTOFILL_NO);
  e.setInputType(secret?129:android.text.InputType.TYPE_CLASS_TEXT|android.text.InputType.TYPE_TEXT_FLAG_NO_SUGGESTIONS);e.setTypeface(mono);return e;
 }
 void log(String msg){
  String s=terminal.getText()+"\n"+new java.text.SimpleDateFormat("HH:mm:ss",Locale.ROOT).format(new Date())+"  "+msg;
  terminal.setText(s.substring(Math.max(0,s.length()-6000)).trim());logs.post(()->logs.fullScroll(View.FOCUS_DOWN));
 }
 void state(String s,boolean busy){
  for(Button b:options)b.setEnabled(!busy);status.setText(s);scan.setEnabled(!busy);scan.setAlpha(busy?.45f:1);
  connect.setText(busy||bridge!=null?Lang.t("Ayır"):Lang.t("Qoşul"));connect.setEnabled(selected!=null);
  connect.setAlpha(selected==null?.5f:1);send.setEnabled(!busy&&bridge!=null);send.setAlpha(send.isEnabled()?1:.4f);installer.update(busy);
 }
 String[] codes="A05 UNIV CS55 A06 A07 Q05 Q06 Q07 E07 UNIT UNIK UNIZ CS35 CS75 CS95 ALSVIN EADO LAMORE LUMIN HUNTER CS85 X5 X7 CS15 G318 S09 S07 S05 CS75PRO EADOMAX L07 SL03 CS35MAX F70 UNIS".split(" ");
 void sketch(String name){
  if(!name.equals(detected)||name.isEmpty())automatic=model.getText().toString();
  detected=name;
  String key=name.toUpperCase(Locale.ROOT).replaceAll("[^A-Z0-9]","");int idx=-1;
  for(int i=0;i<codes.length;i++)if(key.contains(codes[i])&&(idx<0||codes[i].length()>codes[idx].length()))idx=i;
  int manual=pref.getInt("model",0);
  if(manual>0)idx=manual-1;
  model.setText(manual>0?pref.getString("modelName",""):automatic);
  art.setVisibility(idx<0&&!name.isEmpty()?View.GONE:View.VISIBLE);
  try(InputStream f=getAssets().open("trace"+Math.max(idx,0)+".png")){Bitmap raw=BitmapFactory.decodeStream(f);
   Bitmap pixels=Bitmap.createScaledBitmap(raw,144,Math.max(1,144*raw.getHeight()/raw.getWidth()),true);
   android.graphics.drawable.BitmapDrawable image=new android.graphics.drawable.BitmapDrawable(getResources(),pixels);
   image.setFilterBitmap(false);art.setImageDrawable(image);}catch(IOException ignored){}
 }
 ScrollView page;
 TextView home;
 int section;
 View[][] sections;
 ArrayList<Button> options=new ArrayList<>();
 String[] titles(){
  int l=Lang.lang;
  return new String[]{Lang.t("İdarə paneli"),Lang.t("APK quraşdır"),
   l==0?"Alətlər":l==1?"Tools":"Инструменты",l==0?"Terminal":l==1?"Terminal":"Терминал",
   l==0?"Ayarlar":l==1?"Settings":"Настройки"};
 }
 void open(int index){
  boolean changed=section!=index;
  section=index;
  home.setText(titles()[index]);
  for(int i=0;i<sections.length;i++)
   for(View v:sections[i])v.setVisibility(i==index?View.VISIBLE:View.GONE);
  sections[3][0].setVisibility(index>=1&&index<=3?View.VISIBLE:View.GONE);
  page.scrollTo(0,0);
  if(changed){
   page.animate().cancel();page.setAlpha(.72f);page.setTranslationY(dp(8));
   page.animate().alpha(1f).translationY(0).setDuration(200)
    .setInterpolator(new android.view.animation.DecelerateInterpolator(1.6f)).start();
  }
 }
 @Override public void onBackPressed(){if(section!=0)open(0);else super.onBackPressed();}
 void drawer(){
  Dialog dialog=new Dialog(this);
  dialog.requestWindowFeature(Window.FEATURE_NO_TITLE);
  ScrollView scroll=new ScrollView(this);
  LinearLayout list=panel(null,false,false);scroll.addView(list);
  list.setPadding(dp(18),dp(32),dp(18),dp(24));
  ImageView mark=new ImageView(this);mark.setImageResource(R.drawable.mark);
  mark.setScaleType(ImageView.ScaleType.FIT_START);add(list,mark,32,0);
  text(list,"Connect   /   2.2.0",13,MUTED,mono);
  String[] items=titles();
  String[] symbols={"▦","↓","◇",">_","⚙"};
  for(int i=0;i<items.length;i++){
   final int target=i;
   LinearLayout row=panel(list,true,false);
   Button b=button(row,symbols[i]+"     "+items[i],i==section,()->{dialog.dismiss();open(target);});
   b.setGravity(Gravity.START|Gravity.CENTER_VERTICAL);b.setPadding(dp(16),dp(16),dp(12),dp(16));
  }
  text(list,status.getText().toString(),12,MINT,mono);
  dialog.setContentView(scroll);
  Window w=dialog.getWindow();w.setGravity(Gravity.LEFT);
  w.setBackgroundDrawable(new ColorDrawable(CARD));
  w.setLayout(Math.min(dp(310),getResources().getDisplayMetrics().widthPixels*85/100),-1);
  dialog.setCanceledOnTouchOutside(true);dialog.show();
  scroll.setTranslationX(-dp(310));scroll.animate().translationX(0).setInterpolator(new android.view.animation.DecelerateInterpolator(1.5f)).setDuration(240).start();
 }
 public void onCreate(Bundle bundle){
  super.onCreate(bundle);
  pref=getSharedPreferences("mobile",0);String locale=Locale.getDefault().getLanguage();Lang.lang=pref.getInt("lang",locale.equals("az")?0:locale.equals("ru")?2:1);
  MINT=new int[]{0xff65e6be,0xffffbf60,0xffff937a,0xff93daf3}[pref.getInt("accent",0)];
  manager=(UsbManager)getSystemService(USB_SERVICE);
  regular=Typeface.createFromAsset(getAssets(),"Geist-Regular.ttf");bold=Typeface.createFromAsset(getAssets(),"Geist-Bold.ttf");mono=Typeface.createFromAsset(getAssets(),"GeistMono-Regular.ttf");
  page=new ScrollView(this);page.setBackgroundColor(BG);page.setFillViewport(true);
  LinearLayout shell=panel(null,false,false);shell.setBackgroundColor(BG);shell.setGravity(Gravity.TOP);shell.setOnApplyWindowInsetsListener((v,i)->{v.setPadding(0,i.getSystemWindowInsetTop(),0,i.getSystemWindowInsetBottom());return i;});
  LinearLayout root=panel(null,false,false);root.setGravity(Gravity.TOP);root.setPadding(dp(16),dp(8),dp(16),dp(20));page.addView(root);
  LinearLayout header=panel(shell,true,false);header.setPadding(dp(12),0,dp(12),dp(6));
  menu=button(header,"☰",false,this::drawer);menu.setContentDescription(Lang.t("Alətlər və ayarlar"));
  menu.setLayoutParams(new LinearLayout.LayoutParams(dp(46),dp(46)));menu.setTextSize(21);
  shell.addView(page,new LinearLayout.LayoutParams(-1,0,1));ImageView logo=new ImageView(this);
  logo.setScaleType(ImageView.ScaleType.FIT_CENTER);
  logo.setImageResource(R.drawable.mark);logo.setContentDescription("735");slot(header,logo,64,40);
  TextView title=text(null,"Connect",18,TEXT,bold);title.setGravity(Gravity.CENTER_VERTICAL);slot(header,title,0,40);
  TextView tag=text(null,"2.2.0",12,MINT,mono);tag.setGravity(Gravity.CENTER);slot(header,tag,78,40);
  LinearLayout nav=panel(root,true,false);
  home=text(null,Lang.t("İdarə paneli"),22,TEXT,bold);slot(nav,home,0,48);home.getLayoutParams().height=-2;
  LinearLayout car=panel(root,false,true);
  status=text(car,"USB  /  ADB",12,MINT,mono);
  model=text(car,"",26,TEXT,bold);details=text(car,"",13,MUTED,regular);
  art=new ImageView(this);art.setColorFilter(MINT,PorterDuff.Mode.SRC_IN);add(car,art,144,6);
  LinearLayout quick=panel(car,true,false);
  LinearLayout usb=panel(root,false,true);
  text(usb,"USB  /  ADB",12,MUTED,mono);
  pass=input(Lang.t("ADB parolu · tələb olunarsa"),true);pass.setText("adb36987");add(usb,pass,45,8);
  LinearLayout controls=panel(usb,true,false);
  scan=button(controls,Lang.t("Axtar"),false,this::scan);
  connect=button(controls,Lang.t("Qoşul"),true,()->{if(bridge!=null||!scan.isEnabled()){reset();state(Lang.t("USB  /  Ayrıldı"),false);}else permission();});
  LinearLayout queue=panel(root,true,true);
  queueCount=text(null,"APK",16,TEXT,bold);slot(queue,queueCount,0,48);queueCount.getLayoutParams().height=-2;
  LinearLayout work=panel(root,false,false);
  installer=new Installer(this,work);this.controls=new Controls(this);
  button(quick,Lang.t("APK quraşdır"),true,()->open(1));
  button(quick,Lang.t("Mağaza")+"  ↗",false,()->Updates.catalog(this));
  button(queue,Lang.t("Növbə")+"  →",false,()->open(1));
  getWindow().setSoftInputMode(WindowManager.LayoutParams.SOFT_INPUT_ADJUST_RESIZE);
  LinearLayout console=panel(root,false,true);text(console,Lang.t("ADB  /  TERMİNAL"),12,MINT,mono);
  logs=new ScrollView(this);logs.setBackground(box(BG));terminal=text(null,"",12,TEXT,mono);terminal.setTextIsSelectable(true);
  terminal.setPadding(dp(9),dp(9),dp(9),dp(9));logs.addView(terminal);add(console,logs,156,10);
  logs.setOnTouchListener((v,e)->{if(logs.canScrollVertically(1)||logs.canScrollVertically(-1))v.getParent().requestDisallowInterceptTouchEvent(true);return false;});
  command=input("getprop ro.product.model",false);add(console,command,44,8);
  command.setImeOptions(android.view.inputmethod.EditorInfo.IME_ACTION_SEND);
  command.setOnEditorActionListener((v,id,event)->{
   if(id!=android.view.inputmethod.EditorInfo.IME_ACTION_SEND||!send.isEnabled())return false;
   send.performClick();return true;
  });
  LinearLayout actions=panel(console,true,false);button(actions,Lang.t("Kopyala"),false,()->{
   ((ClipboardManager)getSystemService(CLIPBOARD_SERVICE)).setPrimaryClip(ClipData.newPlainText("735",terminal.getText()));Toast.makeText(this,Lang.t("Jurnal kopyalandı"),0).show();});
  send=button(actions,Lang.t("Göndər"),true,()->execute(false));
  LinearLayout tools=panel(root,false,true),settings=panel(root,false,true);
  root.removeView(console);root.addView(console);
  text(settings,Lang.lang==0?"APK imzası":Lang.lang==1?"APK signing":"Подпись APK",13,MINT,mono);
  add(settings,installer.sign,52,4);
  String[] labels=this.controls.labels();
  for(int i=0;i<labels.length;i++){
   final int index=i;
   LinearLayout row=panel(i<5?tools:settings,true,false);
   Button b=button(row,labels[i]+"    ›",false,()->this.controls.action(index));
   b.setGravity(Gravity.START|Gravity.CENTER_VERTICAL);b.setPadding(dp(16),dp(13),dp(14),dp(13));options.add(b);
  }
  sections=new View[][]{{car,usb,queue},{work},{tools},{console},{settings}};
  setContentView(shell);open(0);
  if(Build.VERSION.SDK_INT>=33)registerReceiver(receiver,new IntentFilter(PERM),RECEIVER_NOT_EXPORTED);else registerReceiver(receiver,new IntentFilter(PERM));
  IntentFilter filter=new IntentFilter(UsbManager.ACTION_USB_DEVICE_DETACHED);filter.addAction(UsbManager.ACTION_USB_DEVICE_ATTACHED);
  if(Build.VERSION.SDK_INT>=33)registerReceiver(events,filter,RECEIVER_NOT_EXPORTED);else registerReceiver(events,filter);
  scan();
  if(pref.getBoolean("pending",false)){
   log(Lang.t("Bağlantı kəsildi · nəticəni yoxla"));
   pref.edit().remove("pending").apply();
  }
 }
 void reset(){
  installer.reset();
  generation++;Bridge old=bridge;bridge=null;if(old!=null)old.close();
  model.setText(Lang.t("Qiyuan A05  ·  önbaxış"));details.setText("Android  /  USB OTG");sketch("");
 }
 void scan(){
  reset();selected=null;adb=null;
  Map<String,UsbDevice> devices=manager.getDeviceList();
  log("USB · "+devices.size()+Lang.t(" cihaz"));
  for(UsbDevice d:devices.values())for(int i=0;i<d.getInterfaceCount();i++){
   UsbInterface f=d.getInterface(i);
   if(f.getInterfaceClass()==255&&f.getInterfaceSubclass()==66&&f.getInterfaceProtocol()==1){
    if(selected!=null){selected=null;state(Lang.t("Bir ADB cihazı saxla"),false);return;}
    selected=d;adb=f;log(String.format(Locale.ROOT,"ADB · %04X:%04X",d.getVendorId(),d.getProductId()));
   }
  }
  state(selected==null?Lang.t("USB  /  ADB tapılmadı"):Lang.t("USB  /  ADB aşkarlandı"),false);
  if(selected==null)log(Lang.t("OTG, data kabeli və avtomobildə ADB rejimini yoxla."));
 }
 void permission(){
  if(selected==null)return;
  if(manager.hasPermission(selected)){execute(true);return;}
  state(Lang.t("USB  /  İcazə gözlənilir"),true);
  try{manager.requestPermission(selected,PendingIntent.getBroadcast(this,generation,new Intent(PERM).setPackage(getPackageName()).putExtra("generation",generation),PendingIntent.FLAG_IMMUTABLE));}
  catch(Exception e){state(Lang.t("USB  /  İcazə alınmadı"),false);}
 }
 BroadcastReceiver receiver=new BroadcastReceiver(){public void onReceive(Context c,Intent i){
  if(selected==null||generation!=i.getIntExtra("generation",-1))return;
  if(manager.hasPermission(selected))execute(true);else{log(Lang.t("USB icazəsi verilmədi"));state(Lang.t("USB  /  İcazə yoxdur"),false);}
 }};
 BroadcastReceiver events=new BroadcastReceiver(){public void onReceive(Context c,Intent i){
  UsbDevice d=i.getParcelableExtra(UsbManager.EXTRA_DEVICE);
  if(selected==null||selected.equals(d))scan();
 }};
 void post(int token,Runnable r){runOnUiThread(()->{if(token==generation)r.run();});}
 void execute(boolean first){
  int token=++generation;UsbDevice device=selected;UsbInterface face=adb;Bridge existing=bridge;
  String password=pass.getText().toString(),cmd=command.getText().toString().trim().replaceFirst("(?i)^adb\\s+shell(?:\\s+|$)","");
  String query=first?"echo; echo __735__; getprop ro.product.model; getprop ro.build.version.release; getprop ro.build.version.sdk; getprop ro.product.device":cmd.isEmpty()?"getprop ro.product.model":cmd;
  state(first?Lang.t("ADB  /  Qoşulur…"):Lang.t("ADB  /  Cavab gözlənilir"),true);log(first?Lang.t("USB · icazə var"):Lang.t("Shell · sorğu göndərilir"));
  worker.execute(()->{
   Bridge link=existing;
   try{
    if(first){
     UsbDeviceConnection conn=manager.openDevice(device);if(conn==null)throw new IOException(Lang.t("USB açıla bilmədi"));
     link=new Bridge(conn,face,s->post(token,()->log(s)));
     Bridge opened=link;post(token,()->bridge=opened);
     if(token!=generation){link.close();return;}
     link.connect();
    }
    post(token,()->log(Lang.t("ADB · shell açılır")));
    String reply=link.shell(query,password);
    if(!password.isEmpty())reply=reply.replace(password,"***");
    if(first&&!reply.contains("__735__"))throw new IOException(Lang.t("Shell təsdiqlənmədi · ADB parolunu yoxla"));
    String result=reply.replaceAll("(?im)^\\s*(please input verify password:|verify success!)\\s*","");
    post(token,()->{
     if(first){
      String[] lines=(result.substring(result.indexOf("__735__")+7).replaceFirst("^\\n","")+"\n\n\n\n").split("\n",-1);
      try{installer.api=Integer.parseInt(lines[2].trim());}catch(NumberFormatException ignored){}
      model.setText(lines[0].isEmpty()?"Changan":lines[0]);details.setText("Android "+lines[1]+"   /   API "+lines[2]);sketch(lines[0]+" "+lines[3]);
      log("Shell · "+model.getText()+" · "+details.getText());
     }else log(result.trim().isEmpty()?Lang.t("Əmr bitdi · boş cavab"):result.trim());
     state(Lang.t("USB  /  Qoşuldu"),false);
    });
   }catch(Exception e){
    if(link!=null)link.close();
    post(token,()->{reset();state(Lang.t("ADB  /  Xəta"),false);log(e instanceof IOException?e.getMessage():e.getClass().getSimpleName());});
   }
  });
 }
 protected void onDestroy(){generation++;if(installer!=null)for(Installer.Item item:installer.queue)item.file.delete();if(bridge!=null)bridge.close();worker.shutdownNow();unregisterReceiver(receiver);unregisterReceiver(events);super.onDestroy();}
}
