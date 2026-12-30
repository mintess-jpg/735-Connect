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
 static final int BG=0xff101113,CARD=0xff1a1c1f,TEXT=0xfff6f7f9,MUTED=0xffbac0c8,EDGE=0xff303236,CHROME=0xff17181b;
 static final String PERM="az.mintess.connect735.USB";
 static int MINT;
 SharedPreferences pref;
 Controls controls;Button menu;String detected="";String automatic="";
 SignPage signing;
 Installer installer;TextView queueCount;
 String[] storeRow;boolean storeDirect;Bridge storeBridge;
 protected void onActivityResult(int request,int code,Intent intent){
  super.onActivityResult(request,code,intent);
  if(signing!=null&&signing.result(request,code,intent))return;
  if(request==ApkPull.SAVE){
   ApkPull pull=controls.pendingPull;controls.pendingPull=null;
   if(pull!=null&&code==RESULT_OK&&intent!=null&&intent.getData()!=null)pull.write(intent.getData());
   return;
  }
  if(request==1735){
   if(code==RESULT_OK&&intent!=null&&intent.getData()!=null&&storeRow!=null&&(!storeDirect||bridge!=null&&bridge==storeBridge))
    installer.read(intent,storeRow,storeDirect);
   storeRow=null;storeBridge=null;return;
  }
  if(code==RESULT_OK&&intent!=null){
   if(request==Installer.PICK)installer.read(intent);
   else if(request==Installer.KEY)installer.result(request,intent.getData());
   else controls.result(request,intent.getData());
  }
 }
 UsbManager manager; UsbDevice selected; UsbInterface adb;
 volatile Bridge bridge; volatile int generation;
 ExecutorService worker=Executors.newSingleThreadExecutor();
 LinearLayout usb;TextView drawerStatus;Button checkUsb;
 TextView status,model,details,terminal; EditText pass,command; ImageView art;
 ScrollView logs; Button connect,send,scan; Typeface bold,mono,regular;
 int dp(int x){return Math.round(x*getResources().getDisplayMetrics().density);}
 GradientDrawable box(int c){GradientDrawable d=new GradientDrawable();d.setColor(c);d.setCornerRadius(dp(c==CARD?17:10));d.setStroke(dp(1),c==MINT?MINT:EDGE);return d;}
 LinearLayout panel(LinearLayout parent,boolean row,boolean card){
  LinearLayout p=new LinearLayout(this);p.setOrientation(row?0:1);p.setGravity(Gravity.CENTER_VERTICAL);
  if(card){p.setPadding(dp(17),dp(16),dp(17),dp(16));p.setBackground(box(CARD));}
  if(parent!=null)add(parent,p,-2,card?12:6);return p;
 }
 void add(LinearLayout p,View v,int h,int margin){
  LinearLayout.LayoutParams lp=new LinearLayout.LayoutParams(-1,h<0?h:dp(h));lp.topMargin=dp(margin);p.addView(v,lp);
 }
 void slot(LinearLayout p,View v,int w,int h){
  LinearLayout.LayoutParams lp=new LinearLayout.LayoutParams(dp(w),dp(h),w==0?1:0);
  if(p.getChildCount()>0)lp.leftMargin=dp(8);p.addView(v,lp);
 }
 void smooth(TextView view){
  view.setPaintFlags(view.getPaintFlags()|Paint.ANTI_ALIAS_FLAG|Paint.SUBPIXEL_TEXT_FLAG);
  view.getPaint().setHinting(Paint.HINTING_OFF);
 }
 static String tr(String az,String en,String ru){return SignPage.local(az,en,ru);}
 String guideTitle(){return tr("USB təlimatı","USB guide","Инструкция USB");}
 String usbSteps(){
  return tr("1   Telefonu USB OTG məlumat kabeli ilə qoş.\n2   Avtomobildə USB sazlamasını aktiv et və icazəni təsdiqlə.\n3   USB / ADB bölməsində Axtar, sonra Qoşul düyməsinə toxun.",
   "1   Connect your phone with a USB OTG data cable.\n2   Enable USB debugging in the car and approve the prompt.\n3   Open USB / ADB, scan and tap Connect.",
   "1   Подключите телефон кабелем USB OTG для передачи данных.\n2   Включите отладку по USB в автомобиле и подтвердите запрос.\n3   Откройте USB / ADB, выполните поиск и нажмите «Подключить».");
 }
 Button primary,reveal;
 LinearLayout consoleBody;
 TextView usbHelp;
 ImageButton terminalToggle;
 Runnable refreshStore;
 void expandTerminal(boolean open){
  if(consoleBody==null)return;
  consoleBody.setVisibility(open?View.VISIBLE:View.GONE);
  terminalToggle.setRotation(open?180:0);
  String hint=open?tr("Terminalı yığ","Collapse terminal","Свернуть терминал"):tr("Terminalı aç","Expand terminal","Развернуть терминал");
  terminalToggle.setContentDescription(hint);terminalToggle.setTooltipText(hint);
  if(open)logs.post(()->logs.fullScroll(View.FOCUS_DOWN));
 }
 void mask(boolean hidden){
  pass.setTransformationMethod(hidden?android.text.method.PasswordTransformationMethod.getInstance():null);
  pass.setSelection(pass.length());
  reveal.setText(hidden?tr("Göstər","Show","Показать"):tr("Gizlət","Hide","Скрыть"));
 }
 @Override protected void onPause(){if(pass!=null&&reveal!=null)mask(true);super.onPause();}
 TextView text(LinearLayout p,String s,int size,int color,Typeface font){
  TextView v=new TextView(this);smooth(v);v.setText(s);v.setTextSize(Math.max(13,size)*(1+.15f*pref.getInt("font",0)));v.setTextColor(color);v.setTypeface(font);
  if(p!=null)add(p,v,-2,3);return v;
 }
 Button button(LinearLayout p,String s,boolean primary,Runnable r){
  Button v=new Button(this);smooth(v);v.setAllCaps(false);v.setTypeface(bold);v.setTextSize(14);v.setText(s);
  v.setTextColor(primary?BG:TEXT);v.setBackground(new RippleDrawable(android.content.res.ColorStateList.valueOf(0x25ffffff),box(primary?MINT:0xff24272b),null));v.setOnClickListener(x->r.run());v.setMinHeight(dp(48));v.setPadding(dp(5),dp(7),dp(5),dp(7));slot(p,v,0,46);v.getLayoutParams().height=-2;return v;
 }
 EditText input(String hint,boolean secret){
  EditText e=new EditText(this);smooth(e);e.setSingleLine();e.setTextSize(14);e.setHint(hint);e.setHintTextColor(MUTED);e.setTextColor(TEXT);
  e.setBackground(box(BG));e.setPadding(dp(10),0,dp(10),0);e.setSaveEnabled(false);e.setImportantForAutofill(View.IMPORTANT_FOR_AUTOFILL_NO);
  e.setInputType(secret?129:android.text.InputType.TYPE_CLASS_TEXT|android.text.InputType.TYPE_TEXT_FLAG_NO_SUGGESTIONS);e.setTypeface(mono);return e;
 }
 void log(String msg){
  String s=terminal.getText()+"\n"+new java.text.SimpleDateFormat("HH:mm:ss",Locale.ROOT).format(new Date())+"  "+msg;
  terminal.setText(s.substring(Math.max(0,s.length()-6000)).trim());logs.post(()->logs.fullScroll(View.FOCUS_DOWN));
 }
 void state(String s,boolean busy){
  boolean online=bridge!=null;
  if(busy&&section==3)expandTerminal(true);
  primary.setText(online?Lang.t("APK quraşdır"):selected==null?Lang.t("Axtar"):Lang.t("Qoşul"));
  primary.setEnabled(!busy&&!installer.working);primary.setAlpha(primary.isEnabled()?1f:.55f);
  usbHelp.setVisibility(section!=0||online?View.GONE:View.VISIBLE);
  int color=online?MINT:busy?MUTED:0xfff07a6a;
  usbChip.setText(online?"● USB":busy?"… USB":"○ USB");usbChip.setTextColor(online?MINT:MUTED);usbChip.setContentDescription(s+" · USB / ADB");
  status.setTextColor(color);status.getCompoundDrawables()[0].setTint(color);
  if(drawerStatus!=null)drawerStatus.setTextColor(color);
  String hint=busy?tr("Gözlə","Please wait","Подождите"):Lang.t("Əvvəl qoşul");
  for(Button b:options){b.setEnabled(!busy);b.setTooltipText(busy?hint:null);}status.setText(s);if(drawerStatus!=null)drawerStatus.setText(s);
  checkUsb.setEnabled(!busy && bridge!=null);checkUsb.setAlpha(checkUsb.isEnabled()?1:.45f);scan.setEnabled(!busy);scan.setAlpha(busy?.45f:1);
  connect.setText(busy||bridge!=null?Lang.t("Ayır"):Lang.t("Qoşul"));connect.setEnabled(selected!=null);
  connect.setAlpha(selected==null?.5f:1);send.setEnabled(!busy&&bridge!=null);send.setAlpha(send.isEnabled()?1:.4f);installer.update(busy);
  for(Button b:new Button[]{checkUsb,send,scan,connect})b.setTooltipText(b.isEnabled()?null:b==connect?Lang.t("OTG, data kabeli və avtomobildə ADB rejimini yoxla."):hint);
  if(signing!=null)signing.zone.refresh();
  if(refreshStore!=null)refreshStore.run();
 }
 String[] codes="A05 UNIV CS55 A06 A07 Q05 Q06 Q07 E07 UNIT UNIK UNIZ CS35 CS75 CS95 ALSVIN EADO LAMORE LUMIN HUNTER CS85 X5 X7 CS15 G318 S09 S07 S05 CS75PRO EADOMAX L07 SL03 CS35MAX F70 UNIS".split(" ");
 GradientDrawable vehiclePanel(){
  GradientDrawable bg=new GradientDrawable(){
   final Paint dots=new Paint(Paint.ANTI_ALIAS_FLAG);
   @Override protected void onBoundsChange(Rect bounds){
    super.onBoundsChange(bounds);
    setGradientRadius(Math.max(1,bounds.width()*.75f));
   }
   @Override public void draw(Canvas canvas){
    super.draw(canvas);
    dots.setColor(MINT);dots.setAlpha(40);
    Rect b=getBounds();
    for(int x=b.right-dp(15);x>b.width()*.38;x-=dp(15))
     for(int y=dp(16);y<b.height()-dp(15);y+=dp(15))canvas.drawCircle(x,y,dp(1),dots);
   }
  };
  bg.setGradientType(GradientDrawable.RADIAL_GRADIENT);bg.setGradientCenter(.8f,.54f);
  bg.setColors(new int[]{Color.rgb((Color.red(MINT)+5*26)/6,(Color.green(MINT)+5*28)/6,(Color.blue(MINT)+5*31)/6),CARD});
  bg.setCornerRadius(dp(17));bg.setStroke(dp(1),EDGE);return bg;
 }
 Bitmap pixelArt(Bitmap raw){
  int w=raw.getWidth(),h=raw.getHeight(),step=Math.max(1,(w+108)/216);
  int[] data=new int[w*h];raw.getPixels(data,0,w,0,0,w,h);
  int cols=(w+step-1)/step,rows=(h+step-1)/step;
  int[] pixels=new int[cols*rows];
  for(int y=0;y<h;y+=step)for(int x=0;x<w;x+=step){
   int peak=0,sum=0,count=0;
   for(int j=y;j<Math.min(y+step,h);j++)for(int i=x;i<Math.min(x+step,w);i++){
    int a=data[j*w+i]>>>24;peak=Math.max(peak,a);sum+=a;count++;
   }
   int tone=(3*(sum/count)+peak)/4;
   int alpha=tone<32?0:tone<65?74:tone<105?136:tone<165?202:255;
   pixels[(y/step)*cols+x/step]=(alpha<<24)|0xffffff;
  }
  return Bitmap.createBitmap(pixels,cols,rows,Bitmap.Config.ARGB_8888);
 }
 void sketch(String name){
  if(!name.equals(detected)||name.isEmpty())automatic=model.getText().toString();
  detected=name;
  String key=name.toUpperCase(Locale.ROOT).replaceAll("[^A-Z0-9]","");int idx=-1;
  for(int i=0;i<codes.length;i++)if(key.contains(codes[i])&&(idx<0||codes[i].length()>codes[idx].length()))idx=i;
  int manual=pref.getInt("model",0);
  if(manual>0)idx=manual-1;
  model.setText(bridge==null?tr("USB bağlantısı","USB connection","USB-подключение"):manual>0?pref.getString("modelName",""):automatic);
  art.setVisibility(idx<0&&!name.isEmpty()?View.GONE:View.VISIBLE);
  try(InputStream f=getAssets().open("trace"+Math.max(idx,0)+".png")){Bitmap raw=BitmapFactory.decodeStream(f);
   Bitmap pixels=pixelArt(raw);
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
   l==0?"Ayarlar":l==1?"Settings":"Настройки",SignPage.local("APK imzala","Sign APK","Подписать APK"),Lang.t("Mağaza")};
 }
 TextView usbChip;
 String marketSnapshot;long nextStore;TextView storeInfo;
 LinearLayout market;Button syncStore;EditText marketSearch;int[] marketKind;
 final int[] routes={0,1,6,2};
 final TextView[] shortcuts=new TextView[4];
 void bottomBar(LinearLayout shell){
  LinearLayout bar=panel(null,true,false);
  bar.setBackgroundColor(CHROME);bar.setPadding(dp(8),dp(6),dp(8),dp(6));
  shell.addView(bar,new LinearLayout.LayoutParams(-1,-2));
  String[] names={tr("Ana","Home","Главная"),"APK",Lang.t("Mağaza"),tr("Alətlər","Tools","Сервис")};
  for(int i=0;i<routes.length;i++){
   final int target=routes[i];
   TextView item=shortcuts[i]=text(null,names[i],13,MUTED,bold);
   item.setGravity(Gravity.CENTER);item.setMinHeight(dp(58));item.setPadding(0,dp(6),0,dp(6));
   item.setContentDescription(titles()[target]);item.setOnClickListener(v->open(target));
   item.setFocusable(true);bar.addView(item,new LinearLayout.LayoutParams(0,-2,1));
  }
 }
 void selectTab(int pageId){
  for(int i=0;i<routes.length;i++){
   TextView item=shortcuts[i];
   boolean on=routes[i]==pageId||(pageId==5&&i==1)||(pageId==3&&i==3);
   int color=on?MINT:MUTED;
   glyph(item,new int[]{0,1,5,2}[i],color);
   Drawable icon=item.getCompoundDrawablesRelative()[0];
   icon.setBounds(0,0,dp(22),dp(22));
   item.setCompoundDrawables(null,icon,null,null);item.setCompoundDrawablePadding(dp(3));
   item.setSelected(on);item.setTextColor(color);
   GradientDrawable bg=box(CHROME);bg.setStroke(0,0);
   if(on)bg.setColor((MINT&0xffffff)|0x20000000);
   item.setBackground(new RippleDrawable(android.content.res.ColorStateList.valueOf(0x26ffffff),bg,null));
  }
 }
 void usbDrawer(){drawer(true);}
 void destination(LinearLayout parent,String label,int icon,Runnable action){
  Button b=button(panel(parent,true,false),label,false,action);
  glyph(b,icon,MINT);b.setGravity(Gravity.CENTER_VERTICAL|Gravity.START);
  b.setPadding(dp(14),dp(12),dp(12),dp(12));b.setTypeface(regular);
 }
 void open(int index){
  if(section!=index&&getCurrentFocus()!=null){
   getSystemService(android.view.inputmethod.InputMethodManager.class).hideSoftInputFromWindow(page.getWindowToken(),0);
   if(getCurrentFocus()!=null)getCurrentFocus().clearFocus();
  }
  selectTab(index);
  boolean changed=section!=index;
  section=index;
  home.setText(titles()[index]);
  for(int i=0;i<sections.length;i++)
   for(View v:sections[i])v.setVisibility(i==index?View.VISIBLE:View.GONE);
  if(index==6)Store.mount(this);
  if(index==0)usbHelp.setVisibility(bridge==null?View.VISIBLE:View.GONE);
  if(index==1||index==0)sections[3][0].setVisibility(View.VISIBLE);
  if(changed||index==3)expandTerminal(index==3);
  page.scrollTo(0,0);
  if(changed&&android.animation.ValueAnimator.areAnimatorsEnabled()){
   page.animate().cancel();page.setAlpha(.72f);page.setTranslationY(dp(8));
   page.animate().alpha(1f).translationY(0).setDuration(200)
    .setInterpolator(new android.view.animation.DecelerateInterpolator(1.6f)).start();
  }
 }
 @Override public void onBackPressed(){if(section==5)open(1);else if(section==3)open(2);else if(section!=0)open(0);else super.onBackPressed();}
 void glyph(TextView view,int index,int color){
  int[] ids={R.drawable.nav_0,R.drawable.nav_1,R.drawable.nav_2,R.drawable.nav_3,R.drawable.nav_4,R.drawable.nav_5,R.drawable.nav_6,R.drawable.nav_7};
  Drawable icon=getDrawable(ids[index]).mutate();icon.setTint(color);
  view.setCompoundDrawablesRelativeWithIntrinsicBounds(icon,null,null,null);
  view.setCompoundDrawablePadding(dp(12));
 }
 void drawer(){drawer(false);}
 void drawer(boolean focusUsb){
  Dialog dialog=new Dialog(this);
  dialog.requestWindowFeature(Window.FEATURE_NO_TITLE);
  ScrollView scroll=new ScrollView(this);
  LinearLayout list=panel(null,false,false);scroll.addView(list);
  list.setPadding(dp(18),dp(32),dp(18),dp(24));
  if(!focusUsb){
  ImageView mark=new ImageView(this);mark.setImageResource(R.drawable.mark);
  mark.setScaleType(ImageView.ScaleType.FIT_START);add(list,mark,32,0);
  text(list,"Connect   /   v2.3.0 β3",14,TEXT,bold);
  TextView workspace=text(list,Lang.lang==0?"İŞ SAHƏSİ":Lang.lang==1?"WORKSPACE":"РАБОЧАЯ ОБЛАСТЬ",11,MUTED,mono);
  workspace.setPadding(dp(12),dp(26),0,dp(8));
  String[] items=titles();
  for(int i:new int[]{0,1,6,5,2,3,4}){
   final int target=i;
   if(i==2){
    TextView sys=text(list,Lang.lang==0?"SİSTEM":Lang.lang==1?"SYSTEM":"СИСТЕМА",11,MUTED,mono);
    sys.setPadding(dp(12),dp(22),0,dp(8));
   }
   LinearLayout row=panel(list,true,false);
   Button b=button(row,items[i],i==section,()->{dialog.dismiss();open(target);});
   b.setTextColor(i==section?MINT:TEXT);glyph(b,i==6?5:i==5?7:i,i==section?MINT:MUTED);
   GradientDrawable pill=box(CHROME);pill.setStroke(0,0);
   pill.setColor(i==section?(MINT&0xffffff)|0x25000000:CHROME);
   b.setBackground(new RippleDrawable(android.content.res.ColorStateList.valueOf(0x23ffffff),pill,null));
   b.setGravity(Gravity.START|Gravity.CENTER_VERTICAL);b.setPadding(dp(16),dp(16),dp(12),dp(16));
  }
  }else{
   TextView heading=text(null,tr("USB bağlantısı","USB connection","USB-подключение"),20,TEXT,bold);
   LinearLayout head=panel(list,true,false);slot(head,heading,0,48);heading.getLayoutParams().height=-2;
   Button close=button(head,"×",false,dialog::dismiss);close.setContentDescription(Lang.t("Bağla"));
   close.setLayoutParams(new LinearLayout.LayoutParams(dp(48),dp(48)));close.setTextSize(20);
  }
  drawerStatus=text(list,status.getText().toString(),13,status.getCurrentTextColor(),mono);
  drawerStatus.setPadding(dp(10),dp(20),0,0);
  if(usb.getParent()!=null)((ViewGroup)usb.getParent()).removeView(usb);
  add(list,usb,-2,10);
  dialog.setOnDismissListener(d->{mask(true);list.removeView(usb);drawerStatus=null;});
  dialog.setContentView(scroll);
  Window w=dialog.getWindow();w.setGravity(focusUsb?Gravity.BOTTOM:Gravity.START);
  w.setBackgroundDrawable(new ColorDrawable(CHROME));
  w.setLayout(focusUsb?-1:Math.min(dp(328),getResources().getDisplayMetrics().widthPixels*90/100),focusUsb?-2:-1);
  dialog.setCanceledOnTouchOutside(true);dialog.show();
  if(focusUsb){scroll.setTranslationY(dp(48));scroll.animate().translationY(0).setDuration(180).start();return;}
  scroll.setTranslationX(-dp(310));scroll.animate().translationX(0).setInterpolator(new android.view.animation.DecelerateInterpolator(1.5f)).setDuration(240).start();
 }
 final Button[] tabs=new Button[4];
 final LinearLayout[] tabPages=new LinearLayout[4];
 void settingsTab(int selectedTab){
  for(int i=0;i<tabs.length;i++){
   boolean active=i==selectedTab;
   tabPages[i].setVisibility(active?View.VISIBLE:View.GONE);
   tabs[i].setSelected(active);
   tabs[i].setTextColor(active?MINT:TEXT);
   tabs[i].setBackground(box(active?(MINT&0xffffff)|0x25000000:CHROME));
  }
  tabs[selectedTab].post(()->tabs[selectedTab].requestRectangleOnScreen(new Rect(0,0,tabs[selectedTab].getWidth(),tabs[selectedTab].getHeight())));
 }
 public void onCreate(Bundle bundle){
  super.onCreate(bundle);
  pref=getSharedPreferences("mobile",0);String locale=Locale.getDefault().getLanguage();Lang.lang=pref.getInt("lang",locale.equals("az")?0:locale.equals("ru")?2:1);
  MINT=new int[]{0xff66e7bf,0xffffbf60,0xffff937a,0xff93daf3}[pref.getInt("accent",0)];
  manager=(UsbManager)getSystemService(USB_SERVICE);
  regular=Typeface.createFromAsset(getAssets(),"Geist-Regular.ttf");bold=Typeface.createFromAsset(getAssets(),"Geist-Bold.ttf");mono=Typeface.createFromAsset(getAssets(),"GeistMono-Regular.ttf");
  page=new ScrollView(this);page.setBackgroundColor(BG);page.setFillViewport(true);
  LinearLayout shell=panel(null,false,false);shell.setBackgroundColor(BG);shell.setGravity(Gravity.TOP);shell.setOnApplyWindowInsetsListener((v,i)->{v.setPadding(0,i.getSystemWindowInsetTop(),0,i.getSystemWindowInsetBottom());return i;});
  LinearLayout root=panel(null,false,false);root.setGravity(Gravity.TOP);root.setPadding(dp(16),dp(8),dp(16),dp(20));page.addView(root);
  LinearLayout header=panel(shell,true,false);header.setBackgroundColor(CHROME);header.setPadding(dp(12),dp(6),dp(14),dp(10));
  menu=button(header,"☰",false,this::drawer);menu.setContentDescription(Lang.t("Alətlər və ayarlar"));
  menu.setLayoutParams(new LinearLayout.LayoutParams(dp(46),dp(46)));menu.setTextSize(21);
  shell.addView(page,new LinearLayout.LayoutParams(-1,0,1));ImageView logo=new ImageView(this);
  logo.setScaleType(ImageView.ScaleType.FIT_CENTER);
  logo.setImageResource(R.drawable.mark);logo.setContentDescription("735");slot(header,logo,64,40);
  TextView title=text(null,"Connect",18,TEXT,bold);title.setGravity(Gravity.CENTER_VERTICAL);slot(header,title,0,40);
  usbChip=text(null,"USB",13,MUTED,mono);usbChip.setGravity(Gravity.CENTER);
  usbChip.setBackground(box(BG));usbChip.setOnClickListener(v->usbDrawer());usbChip.setFocusable(true);
  slot(header,usbChip,76,48);
  title.setSingleLine(true);title.setAutoSizeTextTypeUniformWithConfiguration(12,18,1,android.util.TypedValue.COMPLEX_UNIT_SP);
  LinearLayout nav=panel(root,true,false);
  home=text(null,Lang.t("İdarə paneli"),25,TEXT,bold);slot(nav,home,0,48);home.getLayoutParams().height=-2;
  LinearLayout car=panel(root,false,true);car.setBackground(vehiclePanel());
  status=text(car,"USB  /  ADB",12,MINT,mono);
  GradientDrawable dot=new GradientDrawable();dot.setShape(GradientDrawable.OVAL);dot.setColor(MINT);dot.setBounds(0,0,dp(8),dp(8));status.setCompoundDrawables(dot,null,null,null);status.setCompoundDrawablePadding(dp(8));
  model=text(car,"",29,TEXT,bold);details=text(car,"",13,MUTED,regular);
  art=new ImageView(this);art.setColorFilter(MINT,PorterDuff.Mode.SRC_IN);add(car,art,118,6);
  LinearLayout quick=panel(car,true,false);
  usb=panel(null,false,true);
  text(usb,"USB  /  ADB",12,MUTED,mono);
  pass=input(Lang.t("ADB parolu · tələb olunarsa"),true);pass.setText("adb36987");
  LinearLayout passwordRow=panel(usb,true,false);slot(passwordRow,pass,0,46);
  reveal=button(passwordRow,"",false,()->mask(pass.getTransformationMethod()==null));
  reveal.setLayoutParams(new LinearLayout.LayoutParams(-2,dp(46)));mask(true);
  LinearLayout controls=panel(usb,true,false);
  scan=button(controls,Lang.t("Axtar"),false,this::scan);
  checkUsb=button(controls,Lang.lang==0?"Yoxla":Lang.lang==1?"Check":"Проверить",false,()->execute(false,true));
  controls=panel(usb,true,false);
  connect=button(controls,Lang.t("Qoşul"),true,()->{if(bridge!=null||!scan.isEnabled()){reset();state(Lang.t("USB  /  Ayrıldı"),false);}else permission();});
  LinearLayout usbLink=panel(root,true,false);
  button(usbLink,"USB / ADB   ›",false,this::usbDrawer);
  button(usbLink,guideTitle(),false,()->{open(4);settingsTab(3);});
  usbHelp=text(root,tr("OTG kabelini qoş və avtomobildə USB sazlamasını aktiv et.","Connect an OTG data cable and enable USB debugging in the car.","Подключите кабель OTG и включите отладку по USB в автомобиле."),14,MUTED,regular);usbHelp.setLineSpacing(dp(4),1);
  usbHelp.setBackground(box(CARD));usbHelp.setPadding(dp(16),dp(12),dp(16),dp(12));
  LinearLayout queue=panel(root,true,true);
  queueCount=text(null,"APK",16,TEXT,bold);slot(queue,queueCount,0,48);queueCount.getLayoutParams().height=-2;glyph(queueCount,1,MINT);
  LinearLayout work=panel(root,false,false);
  installer=new Installer(this,work);this.controls=new Controls(this);
  primary=button(quick,Lang.t("Qoşul"),true,()->{if(bridge!=null)open(1);else if(selected==null)scan.performClick();else connect.performClick();});
  glyph(button(quick,Lang.t("Mağaza"),false,()->Updates.catalog(this)),5,MINT);
  button(queue,Lang.t("Növbə")+"  →",false,()->open(1));
  getWindow().setSoftInputMode(WindowManager.LayoutParams.SOFT_INPUT_ADJUST_RESIZE);
  LinearLayout console=panel(root,false,true);console.setBackground(box(0xff121416));console.setPadding(dp(12),dp(6),dp(12),dp(8));
  LinearLayout terminalHead=panel(console,true,false);
  terminalToggle=new ImageButton(this);terminalToggle.setImageResource(R.drawable.chevron);terminalToggle.setColorFilter(MINT);
  terminalToggle.setBackground(box(CHROME));slot(terminalHead,terminalToggle,46,46);
  TextView label=text(null,Lang.t("ADB  /  TERMİNAL"),13,TEXT,mono);slot(terminalHead,label,0,46);label.setGravity(Gravity.CENTER_VERTICAL);
  consoleBody=panel(console,false,false);
  terminalToggle.setOnClickListener(v->expandTerminal(consoleBody.getVisibility()!=View.VISIBLE));
  label.setOnClickListener(v->terminalToggle.performClick());
  logs=new ScrollView(this);logs.setBackground(box(BG));terminal=text(null,"",12,TEXT,mono);terminal.setTextIsSelectable(true);
  terminal.setPadding(dp(9),dp(9),dp(9),dp(9));logs.addView(terminal);add(consoleBody,logs,156,10);
  logs.setOnTouchListener((v,e)->{if(logs.canScrollVertically(1)||logs.canScrollVertically(-1))v.getParent().requestDisallowInterceptTouchEvent(true);return false;});
  command=input("getprop ro.product.model",false);add(consoleBody,command,44,8);
  command.setImeOptions(android.view.inputmethod.EditorInfo.IME_ACTION_SEND);
  command.setOnEditorActionListener((v,id,event)->{
   if(id!=android.view.inputmethod.EditorInfo.IME_ACTION_SEND||!send.isEnabled())return false;
   send.performClick();return true;
  });
  LinearLayout actions=panel(consoleBody,true,false);button(actions,Lang.t("Kopyala"),false,()->{
   ((ClipboardManager)getSystemService(CLIPBOARD_SERVICE)).setPrimaryClip(ClipData.newPlainText("735",terminal.getText()));Toast.makeText(this,Lang.t("Jurnal kopyalandı"),0).show();});
  send=button(actions,Lang.t("Göndər"),true,()->execute(false));expandTerminal(false);
  LinearLayout toolbox=panel(root,false,false),tools=panel(toolbox,false,true),settings=panel(root,false,true);
  root.removeView(console);root.addView(console);
  LinearLayout choices=panel(settings,false,false);
  LinearLayout[] tabRows={panel(choices,true,false),panel(choices,true,false)};
  String[] headings={tr("Ümumi","General","Общие"),tr("Mövzular","Themes","Темы"),Lang.t("Yeniləmələr"),guideTitle()};
  for(int i=0;i<tabs.length;i++){
   final int n=i;tabs[i]=button(tabRows[i/2],headings[i],false,()->settingsTab(n));
   tabs[i].setPadding(dp(12),dp(8),dp(12),dp(8));tabPages[i]=panel(settings,false,false);
  }
  text(tabPages[3],usbSteps(),14,TEXT,regular).setLineSpacing(dp(5),1);
  button(panel(tabPages[3],true,false),"USB / ADB    ›",true,this::usbDrawer);
  settingsTab(0);
  text(tabPages[0],Lang.lang==0?"APK imzası":Lang.lang==1?"APK signing":"Подпись APK",13,MINT,mono);
  add(tabPages[0],installer.sign,52,4);
  String[] labels=this.controls.labels();
  for(int i=0;i<labels.length;i++){
   final int index=i;
   if(i==3)tools=panel(toolbox,false,true);
   if(i==0||i==3){
    String[] groups=Lang.lang==0?new String[]{"AVTOMOBİL","DİAQNOSTİKA","GÖRÜNÜŞ","SİSTEM"}:
      Lang.lang==1?new String[]{"VEHICLE","DIAGNOSTICS","APPEARANCE","SYSTEM"}:new String[]{"АВТОМОБИЛЬ","ДИАГНОСТИКА","ОФОРМЛЕНИЕ","СИСТЕМА"};
    TextView group=text(tools,groups[i==0?0:1],13,MINT,mono);
    group.setPadding(0,0,0,dp(4));
   }
   LinearLayout row=panel(i<5?tools:tabPages[i==6?0:i<9?1:2],true,false);
   Button b=button(row,labels[i]+"    ›",false,()->this.controls.action(index));
   b.setTypeface(regular);b.setGravity(Gravity.START|Gravity.CENTER_VERTICAL);b.setPadding(dp(16),dp(13),dp(14),dp(13));options.add(b);
  }
  signing=new SignPage(this,root);
  destination(work,titles()[5],7,()->open(5));
  destination(tools,titles()[3],3,()->open(3));
  destination(toolbox,titles()[4],4,()->open(4));
  market=panel(root,false,false);bottomBar(shell);
  sections=new View[][]{{car,usbLink,usbHelp,queue},{work},{toolbox},{console},{settings},{signing.page},{market}};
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
  details.setText("Android  /  USB OTG");sketch("");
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
 void execute(boolean first){execute(first,false);}
 void execute(boolean first,boolean probe){
  if(probe && (bridge==null||!scan.isEnabled()))return;
  int token=++generation;UsbDevice device=selected;UsbInterface face=adb;Bridge existing=bridge;
  String password=pass.getText().toString(),cmd=command.getText().toString().trim().replaceFirst("(?i)^adb\\s+shell(?:\\s+|$)","");
  String query=probe?"echo __735_OK__":first?"echo; echo __735__; getprop ro.product.model; getprop ro.build.version.release; getprop ro.build.version.sdk; getprop ro.product.device":cmd.isEmpty()?"getprop ro.product.model":cmd;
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
    if(probe&&!reply.contains("__735_OK__"))throw new IOException(Lang.t("ADB  /  Xəta"));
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
    post(token,()->{reset();expandTerminal(true);state(Lang.t("ADB  /  Xəta"),false);log(e instanceof IOException?e.getMessage():e.getClass().getSimpleName());});
   }
  });
 }
 protected void onDestroy(){generation++;if(signing!=null)signing.close();if(installer!=null)for(Installer.Item item:installer.queue)item.file.delete();if(bridge!=null)bridge.close();worker.shutdownNow();unregisterReceiver(receiver);unregisterReceiver(events);super.onDestroy();}
}
