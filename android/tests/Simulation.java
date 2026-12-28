package az.mintess.connect735;
import android.hardware.usb.*;
import java.util.*;
public class Simulation {
 public static void main(String[] args)throws Exception{
  if(ApkPull.parse("package:/system/priv-app/Maps/Maps.apk\r\n__735_PATHS__").size()!=1)throw new AssertionError();
  if(ApkPull.parse("package:/data/app/~~abc==/com.test/base.apk\npackage:/data/app/~~abc==/com.test/split_config.en.apk\n__735_PATHS__").size()!=2)throw new AssertionError();
  for(String invalid:new String[]{"package:/system/app/base.apk","package:/system/../bad.apk\n__735_PATHS__","__735_PATHS__"}){
   try{ApkPull.parse(invalid);throw new AssertionError();}catch(java.io.IOException expected){}
  }
  UsbDeviceConnection port=new UsbDeviceConnection();
  Bridge b=new Bridge(port,new UsbInterface(),s->{});
  b.send("CNXN",0x01000000,4096,Bridge.str("device::"));
  b.send("OKAY",4,1,new byte[0]);
  for(String part:new String[]{"Please input ver","ify password:","\n__735__\nQiyuan A05\n9\n28\nA05\n"})
   b.send("WRTE",4,1,part.getBytes("UTF-8"));
  b.send("CLSE",4,1,new byte[0]);
  port.input.addAll(port.output);port.output.clear();
  b.connect();
  String result=b.shell("echo __735__","sample");
  if(!result.contains("Qiyuan A05")||port.output.stream().filter(x->Arrays.equals(x,"sample\n".getBytes())).count()!=1)throw new AssertionError();
  b.send("OKAY",5,2,new byte[0]);b.send("WRTE",5,2,"9".getBytes());b.send("CLSE",5,2,new byte[0]);
  port.input.addAll(port.output.subList(port.output.size()-4,port.output.size()));
  if(!b.shell("getprop ro.build.version.release","").equals("9"))throw new AssertionError();
  port.output.clear();
  b.send("OKAY",6,3,new byte[0]);b.send("OKAY",6,3,new byte[0]);
  b.send("WRTE",6,3,new byte[]{68,65});
  b.send("WRTE",6,3,new byte[]{84,65,3,0,0,0,4,5,6,68,79,78,69,0,0,0,0});
  port.input.addAll(port.output);port.output.clear();
  java.io.File dest=new java.io.File("out/metadata-test.bin");
  b.pull(dest,"/data/app/sample/base.apk");
  if(!Arrays.equals(java.nio.file.Files.readAllBytes(dest.toPath()),new byte[]{4,5,6}))throw new AssertionError();
  port.output.clear();
  b.send("OKAY",7,4,new byte[0]);b.send("OKAY",7,4,new byte[0]);
  b.send("WRTE",7,4,new byte[]{68,65,84,65,3,0,0,0,4,5,6,68,79,78,69,0,0,0,0});
  port.input.addAll(port.output);port.output.clear();
  b.pull(dest,"/system/priv-app/Maps/Maps.apk",100000000L);
  if(!Arrays.equals(java.nio.file.Files.readAllBytes(dest.toPath()),new byte[]{4,5,6}))throw new AssertionError("system pull");
  try{b.receive(1);throw new AssertionError();}catch(java.io.IOException expected){}
 }
}
