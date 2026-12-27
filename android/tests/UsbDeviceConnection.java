package android.hardware.usb;
import java.util.*;
public class UsbDeviceConnection {
 public LinkedList<byte[]> input=new LinkedList<>(),output=new LinkedList<>();
 public boolean claimInterface(UsbInterface f,boolean force){return true;}
 public void close(){}
 public int bulkTransfer(UsbEndpoint e,byte[] a,int n,int timeout){output.add(a);return n;}
 public int bulkTransfer(UsbEndpoint e,byte[] a,int at,int n,int timeout){
 if(input.isEmpty())return -1;byte[] bytes=input.removeFirst();System.arraycopy(bytes,0,a,at,bytes.length);return bytes.length;}
}
