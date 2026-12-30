package az.mintess.connect735;
import android.widget.*;

final class ZonePicker {
 final Main m;
 final Button button;
 int pixels;
 String model="";
 Button storeButton;Bridge measuredCar;int measured;
 ZonePicker(Main host,LinearLayout parent){
  m=host;
  button=m.button(m.panel(parent,true,false),"",false,this::choose);
  refresh();
 }
 static String error(){return Main.tr("Safezone üçün uyğun əsas ekran tapılmadı. Orijinal fayl dəyişmədi.","Safezone could not adapt the main layout. Original unchanged.","Safezone не удалось адаптировать главный экран. Оригинал не изменён.");}
 String label(){return "Safezone 2.0  ·  "+(pixels==0?Main.tr("Sönülü","Off","Выкл."):pixels<0?"Auto"+(m.bridge!=null&&m.bridge==measuredCar&&measured>0?" · "+measured+" px":" · USB"):model+"  ·  "+pixels+" px");}
 void refresh(){
  button.setText(label()+"   ▾");
  if(storeButton!=null)storeButton.setText(button.getText());
 }
 void preview(){
  Bridge car=m.bridge;
  measured=0;measuredCar=null;refresh();
  if(car==null||!m.scan.isEnabled()||m.installer.working){
   Toast.makeText(m,Lang.t("Əvvəl qoşul"),Toast.LENGTH_SHORT).show();return;
  }
  String pass=m.pass.getText().toString();
  int token=m.generation;
  m.worker.execute(()->{
   try{
    int result=resolve(-1,car,pass);
    m.post(token,()->{
     if(pixels<0&&m.bridge==car){measuredCar=car;measured=result;refresh();}
    });
   }catch(java.io.IOException ex){
    m.post(token,()->{if(pixels<0&&m.bridge==car)Toast.makeText(m,measureError(),Toast.LENGTH_LONG).show();});
   }
  });
 }
 static String measureError(){return Main.tr("Status bar ölçülmədi. USB bağlantısını yoxla və ya px seç.","Cannot measure the status bar. Check USB or select pixels.","Не удалось измерить строку состояния. Проверьте USB или выберите px.");}
 static int resolve(int choice,Bridge car,String password)throws java.io.IOException{
  if(choice>=0)return choice;
  if(car!=null)try{
   String dump=car.shell("dumpsys window displays | grep -Ei 'Display:|Display #|mDisplayId=|stable=|stableInsets=|statusBars|STATUS_BAR'",password,15000);
   int result=Safezone.detect(dump);
   if(result>0)return result;
  }catch(Exception ignored){}
  throw new java.io.IOException("SafezoneAuto");
 }
 void choose(){
  String[] modes={Main.tr("Sönülü","Off","Выкл."),"Auto · USB",Main.tr("Əl ilə","Custom","Вручную"),"Vehicle Center · 149 px",Main.tr("Avtomobil profili","Vehicle profile","Профиль автомобиля")};
  new Popup(m).setTitle("Safezone 2.0").setMessage(Main.tr(
   "Auto yuxarı boşluğu USB ilə avtomobildən oxuyur. 149 px zavod tətbiqinin sınaq ölçüsüdür. Yalnız APK nüsxəsi dəyişir.",
   "Auto reads the top inset from the car via USB. 149 px is an experimental factory app preset. Only an APK copy changes.",
   "Авто считывает верхний отступ по USB. 149 px — тестовое значение из штатного приложения. Меняется только копия APK."))
   .setItems(modes,(d,i)->{
    if(i<2){pixels=-i;model="";refresh();if(i==1)preview();return;}
    if(i==2){custom(modes[2],"manual");return;}
    if(i==3){model="Vehicle Center";pixels=149;refresh();return;}
    String[] models=java.util.Arrays.copyOfRange(Controls.MODELS,1,Controls.MODELS.length);
    new Popup(m).setTitle(modes[4]).setItems(models,(a,n)->custom(models[n],models[n])).show();
   }).show();
 }
 void custom(String name,String key){
  String id="zone.px."+key;
  EditText amount=m.input("1–320 px",false);
  amount.setInputType(android.text.InputType.TYPE_CLASS_NUMBER);
  amount.setMinHeight(m.dp(48));
  if(m.pref.contains(id))amount.setText(String.valueOf(m.pref.getInt(id,0)));
  amount.setSelectAllOnFocus(true);
  new Popup(m).setTitle(name+"  /  px").setView(amount).setNegativeButton(Lang.t("Ləğv et"),null)
   .setPositiveButton(Main.tr("Tətbiq et","Apply","Применить"),(dialog,n)->{
    int value=0;
    try{value=Integer.parseInt(amount.getText().toString());}catch(NumberFormatException ignored){}
    if(value<1||value>320){Toast.makeText(m,"1–320 px",Toast.LENGTH_SHORT).show();return;}
    pixels=value;model=name;m.pref.edit().putInt(id,value).apply();refresh();
   }).show();
 }
}
