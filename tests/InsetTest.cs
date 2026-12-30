using System;
using System.Reflection;
class Test {
 static Type type=Assembly.LoadFrom("735 Connect.exe").GetType("ChanganApp.ApkLabel+ZoneSelection");
 static void check(string dump,int expected){
  if((int)type.GetMethod("Detect",BindingFlags.NonPublic|BindingFlags.Static).Invoke(null,new object[]{dump})!=expected)throw new Exception(dump);
 }
 static void Main(string[] args){
  check("Display: mDisplayId=0\n mStable=[0,149][1920,946]\nDisplay: mDisplayId=1\n mStable=[0,51][1280,700]",149);
  check("mStable=Rect(0, 68 - 1440, 1900)",68);
  check("mStable=[0,0][1920,586]",0);
  check("mStable=[0,998][1920,1080]",0);
  check("mStable=[0,60][1920,1080]\nmStable=[0,20][1920,960]",0);
  check("InsetsSource: {3 mType=statusBars mFrame=[0,0][1920,61] mVisible=true}",61);
  check("InsetsSource: {mType=ITYPE_STATUS_BAR mFrame=[0,0][1920,84] mVisible=false}",0);
  check("navigationBars mFrame=[0,950][1920,1080]",0);
  check("mStableFullscreen=[0,128][1920,946]",0);
  if(args.Length==2)type.Assembly.GetType("ChanganApp.ApkLabel+Safezone").GetMethod("Create",BindingFlags.NonPublic|BindingFlags.Static).Invoke(null,new object[]{args[0],args[1],149});
 }
}