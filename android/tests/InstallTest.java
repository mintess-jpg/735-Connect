package az.mintess.connect735;
import android.hardware.usb.*;
import java.io.*;
import java.nio.*;
import java.util.*;
public class InstallTest {
 public static void main(String[] args)throws Exception{
  java.util.List<String> q=new java.util.ArrayList<>(java.util.Arrays.asList("first","second","third"));
  if(Installer.InstallResult.remove(q,"second",false)||q.size()!=3)throw new AssertionError("retry");
  if(!Installer.InstallResult.remove(q,"second",true)||!q.equals(java.util.Arrays.asList("first","third")))throw new AssertionError("queue");
  if(!Installer.InstallResult.confirmed("Success\r\n"))throw new AssertionError("Success");
  for(String reply:new String[]{"","Not Success","Failure [INSTALL_FAILED_ABORTED]","Success\nINSTALL_PARSE_FAILED_BAD_MANIFEST","Error: timeout\nSuccess"})
   if(Installer.InstallResult.confirmed(reply))throw new AssertionError(reply);
  File signed=new File("out/test-signed.apk");
  try(InputStream in=new FileInputStream("assets/cert.jks")){
   Signer.sign(in,"123456789".toCharArray(),new File(args[0]),signed,23);
  }
  for(boolean fail:new boolean[]{false,true}){
   UsbDeviceConnection port=new UsbDeviceConnection();
   Bridge b=new Bridge(port,new UsbInterface(),s->{});
   for(int i=0;i<3+(signed.length()+4087)/4088;i++)b.send("OKAY",9,1,new byte[0]);
   b.send("WRTE",9,1,(fail?"FAIL":"OKAY").getBytes("UTF-8"));
   b.send("WRTE",9,1,new byte[4]);
   port.input.addAll(port.output);port.output.clear();
   int[] p={0};
   try{b.push(signed,"/data/local/tmp/sample.apk",value->p[0]=value);if(fail)throw new AssertionError();}
   catch(IOException e){if(!fail||!e.getMessage().startsWith("Köçürmə"))throw e;}
   ByteArrayOutputStream bytes=new ByteArrayOutputStream();
   for(byte[] a:port.output)if(a.length>=8&&new String(a,0,4,"US-ASCII").equals("DATA"))bytes.write(a,8,a.length-8);
   if(!Arrays.equals(bytes.toByteArray(),java.nio.file.Files.readAllBytes(signed.toPath()))||p[0]!=100)throw new AssertionError();
  }
 }
}
