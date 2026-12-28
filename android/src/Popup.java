package az.mintess.connect735;

import android.app.Dialog;
import android.content.DialogInterface.OnClickListener;
import android.graphics.drawable.*;
import android.view.*;
import android.widget.*;

final class Popup {
 private final Main m;
 private final Dialog dialog;
 private final LinearLayout card,body,actions;
 private final ScrollView scroll;
 private boolean hasClose;

 Popup(Main m){
  this.m=m;
  dialog=new Dialog(m);
  dialog.requestWindowFeature(Window.FEATURE_NO_TITLE);
  card=m.panel(null,false,true);
  scroll=new ScrollView(m);
  body=m.panel(null,false,false);
  scroll.addView(body);
  card.addView(scroll,new LinearLayout.LayoutParams(-1,-2,1));
  actions=m.panel(card,true,false);
  ((LinearLayout.LayoutParams)actions.getLayoutParams()).topMargin=m.dp(16);
 }
 Popup setTitle(String title){
  TextView heading=m.text(null,title,20,m.TEXT,m.bold);
  heading.setPadding(0,0,0,m.dp(10));
  heading.setAccessibilityHeading(true);
  card.addView(heading,0,new LinearLayout.LayoutParams(-1,-2));
  dialog.setTitle(title);return this;
 }
 Popup setIcon(Drawable icon){
  ImageView v=new ImageView(m);v.setImageDrawable(icon);
  card.addView(v,0,new LinearLayout.LayoutParams(m.dp(44),m.dp(44)));return this;
 }
 Popup setMessage(String message){
  TextView t=m.text(body,message,14,m.TEXT,m.regular);
  t.setLineSpacing(m.dp(3),1);t.setTextIsSelectable(true);return this;
 }
 Popup setView(View view){m.add(body,view,-2,4);return this;}
 Popup setItems(String[] labels,OnClickListener listener){return choices(labels,-1,listener,false);}
 Popup setSingleChoiceItems(String[] labels,int selected,OnClickListener listener){return choices(labels,selected,listener,true);}
 private Popup choices(String[] labels,int selected,OnClickListener listener,boolean radio){
  for(int i=0;i<labels.length;i++){
   final int index=i;
   TextView row=m.text(body,labels[i].trim(),14,m.TEXT,m.regular);
   row.setGravity(Gravity.CENTER_VERTICAL);row.setMinHeight(m.dp(48));
   row.setPadding(m.dp(13),m.dp(11),m.dp(13),m.dp(11));
   row.setLineSpacing(m.dp(3),1);row.setFocusable(true);
   row.setOnClickListener(v->{
    if(!radio)dialog.dismiss();else highlight(index,true);
    listener.onClick(dialog,index);
   });
  }
  highlight(selected,radio);return this;
 }
 private void highlight(int selected,boolean radio){
  for(int i=0;i<body.getChildCount();i++){
   TextView row=(TextView)body.getChildAt(i);
   boolean active=radio?i==selected:row.getText().toString().startsWith("✓");
   GradientDrawable bg=m.box(active?0xff203630:m.BG);
   if(active)bg.setStroke(m.dp(1),m.MINT);
   row.setBackground(new RippleDrawable(android.content.res.ColorStateList.valueOf(0x30ffffff),bg,null));
   row.setTextColor(active?m.MINT:m.TEXT);row.setSelected(active);
  }
 }
 private Popup action(String text,int code,OnClickListener listener){
  Button b=m.button(actions,text,code==-1,()->{dialog.dismiss();if(listener!=null)listener.onClick(dialog,code);});
  b.setMinWidth(0);b.setMinimumWidth(0);
  if(code==-3)b.setTextColor(0xffff9588);
  hasClose=true;return this;
 }
 Popup setPositiveButton(String text,OnClickListener listener){return action(text,-1,listener);}
 Popup setNegativeButton(String text,OnClickListener listener){return action(text,-2,listener);}
 Popup setNeutralButton(String text,OnClickListener listener){return action(text,-3,listener);}
 void show(){
  if(!hasClose)setNegativeButton(Lang.t("Bağla"),null);
  dialog.setContentView(card);
  Window w=dialog.getWindow();
  w.setBackgroundDrawable(new ColorDrawable(0));
  w.setDimAmount(.65f);w.setSoftInputMode(WindowManager.LayoutParams.SOFT_INPUT_ADJUST_RESIZE);
  dialog.setCanceledOnTouchOutside(true);
  dialog.show();
  int width=m.getWindow().getDecorView().getWidth();
  w.setLayout(Math.min(m.dp(460),width-m.dp(32)),WindowManager.LayoutParams.WRAP_CONTENT);
 }
}
