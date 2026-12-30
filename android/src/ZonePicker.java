package az.mintess.connect735;
import android.widget.*;

final class ZonePicker {
 final Main m;
 final Button button;
 int dp;
 String model="";
 ZonePicker(Main host,LinearLayout parent){
  m=host;
  button=m.button(m.panel(parent,true,false),"",false,this::choose);
  refresh();
 }
 String label(){return "Safezone  ·  "+(dp==0?Main.tr("Sönülü","Off","Выкл."):model+"  ·  +"+dp+" dp");}
 void refresh(){button.setText(label()+"   ▾");}
 static String error(){return Main.tr("Safezone üçün uyğun əsas ekran tapılmadı. Orijinal fayl dəyişmədi.","Safezone could not adapt the main layout. Original unchanged.","Safezone не удалось адаптировать главный экран. Оригинал не изменён.");}
 void choose(){
  String[] models=Controls.MODELS.clone();
  models[0]=Main.tr("Sönülü","Off","Выкл.");
  new Popup(m).setTitle("Safezone").setMessage(Main.tr(
   "Modeli seç və yuxarı boşluğu təyin et. Yalnız APK nüsxəsi dəyişir və yenidən imzalanır.",
   "Choose a model and a top inset. Only a copy of the APK is adjusted and signed again.",
   "Выберите модель и верхний отступ. Изменяется и подписывается только копия APK."))
   .setItems(models,(d,i)->{
    if(i==0){dp=0;model="";refresh();return;}
    String id="zone."+models[i];
    EditText amount=m.input("1–160 dp",false);
    amount.setInputType(android.text.InputType.TYPE_CLASS_NUMBER);
    amount.setMinHeight(m.dp(48));amount.setText(String.valueOf(m.pref.getInt(id,32)));
    amount.setSelectAllOnFocus(true);
    new Popup(m).setTitle(models[i]+"  /  Safezone")
     .setMessage(Main.tr("Əlavə yuxarı boşluq (1–160 dp). 32 dp sınaq ölçüsüdür.","Extra space at the top (1–160 dp). Start with 32 dp and adjust.","Дополнительный отступ сверху (1–160 dp). Начните с 32 dp."))
     .setView(amount).setNegativeButton(Lang.t("Ləğv et"),null)
     .setPositiveButton(Main.tr("Tətbiq et","Apply","Применить"),(dialog,n)->{
      int value=0;
      try{value=Integer.parseInt(amount.getText().toString());}catch(NumberFormatException ignored){}
      if(value<1||value>160){Toast.makeText(m,"1–160 dp",Toast.LENGTH_SHORT).show();return;}
      dp=value;model=models[i];m.pref.edit().putInt(id,value).apply();refresh();
     }).show();
   }).show();
 }
}
