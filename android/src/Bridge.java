package az.mintess.connect735;
import android.hardware.usb.*;
import android.security.keystore.*;
import java.io.*;
import java.nio.*;
import java.nio.charset.StandardCharsets;
import java.security.*;
import java.security.interfaces.RSAPublicKey;
import java.math.BigInteger;
import java.util.*;
import java.util.function.Consumer;

final class Bridge implements Closeable {
 final UsbDeviceConnection port;
 final UsbInterface face;
 final Consumer<String> log;
 UsbEndpoint in,out;
 volatile boolean closed;
 int channel;
 Bridge(UsbDeviceConnection p,UsbInterface f,Consumer<String> l)throws IOException{
  port=p;face=f;log=l;
  for(int i=0;i<f.getEndpointCount();i++){
   UsbEndpoint e=f.getEndpoint(i);
   if(e.getType()==2){if(e.getDirection()==128)in=e;else out=e;}
  }
  if(in==null||out==null||!p.claimInterface(f,false)){p.close();throw new IOException(Lang.t("USB interfeysi tutulub. Digər ADB tətbiqlərini bağla."));}
 }
 public synchronized void close(){if(!closed){closed=true;port.close();}}
 static int code(String s){return ByteBuffer.wrap(s.getBytes(StandardCharsets.US_ASCII)).order(ByteOrder.LITTLE_ENDIAN).getInt();}
 static byte[] str(String s){return (s+"\0").getBytes(StandardCharsets.UTF_8);}
 static int sum(byte[] a){int s=0;for(byte b:a)s+=b&255;return s;}
 void write(byte[] bytes)throws IOException{
  if(bytes.length>0&&(closed||port.bulkTransfer(out,bytes,bytes.length,5000)!=bytes.length))throw new IOException(Lang.t("USB yazma xətası"));
 }
 void send(String cmd,int a,int b,byte[] data)throws IOException{
  int c=code(cmd);
  write(ByteBuffer.allocate(24).order(ByteOrder.LITTLE_ENDIAN).putInt(c).putInt(a).putInt(b).putInt(data.length).putInt(sum(data)).putInt(~c).array());
  write(data);
 }
 byte[] read(int n,int timeout)throws IOException{
  byte[] bytes=new byte[n];int at=0;
  while(at<n){
   if(closed)throw new IOException(Lang.t("USB ayrıldı"));
   int k=port.bulkTransfer(in,bytes,at,n-at,timeout);
   if(k<=0)throw new IOException(Lang.t("USB cavabı gəlmədi · kabeli və ekran təsdiqini yoxla"));
   at+=k;
  }
  return bytes;
 }
 int cmd,a,b;byte[] data;
 void receive(int timeout)throws IOException{
  ByteBuffer h=ByteBuffer.wrap(read(24,timeout)).order(ByteOrder.LITTLE_ENDIAN);
  cmd=h.getInt();a=h.getInt();b=h.getInt();int n=h.getInt(),check=h.getInt();
  if(h.getInt()!=~cmd||n<0||n>4096)throw new IOException(Lang.t("ADB başlığı səhvdir"));
  data=read(n,5000);if(sum(data)!=check)throw new IOException(Lang.t("ADB paket xətası"));
 }
 static void little(ByteBuffer buf,BigInteger n){
  byte[] bytes=n.toByteArray();
  for(int i=0;i<256;i++)buf.put(i<bytes.length?bytes[bytes.length-1-i]:(byte)0);
 }
 static byte[] publicBlob(RSAPublicKey k){
  BigInteger n=k.getModulus();
  ByteBuffer buf=ByteBuffer.allocate(524).order(ByteOrder.LITTLE_ENDIAN);
  buf.putInt(64).putInt(n.modInverse(BigInteger.ONE.shiftLeft(32)).negate().intValue());
  little(buf,n);little(buf,BigInteger.ONE.shiftLeft(4096).mod(n));buf.putInt(k.getPublicExponent().intValue());
  return str(Base64.getEncoder().encodeToString(buf.array())+" 735@android");
 }
 void connect()throws Exception{
  log.accept("ADB · CNXN");
  send("CNXN",0x01000000,4096,str("host::"));
  receive(9000);
  if(cmd==code("AUTH")&&a==1&&data.length==20){
   log.accept("ADB · AUTH");
   String id="connect735.usb";
   KeyStore store=KeyStore.getInstance("AndroidKeyStore");store.load(null);
   if(!store.containsAlias(id)){
    KeyPairGenerator g=KeyPairGenerator.getInstance("RSA","AndroidKeyStore");
    g.initialize(new KeyGenParameterSpec.Builder(id,KeyProperties.PURPOSE_SIGN).setKeySize(2048)
     .setDigests(KeyProperties.DIGEST_NONE).setSignaturePaddings(KeyProperties.SIGNATURE_PADDING_RSA_PKCS1).build());
    g.generateKeyPair();
   }
   Signature sig=Signature.getInstance("NONEwithRSA");sig.initSign((PrivateKey)store.getKey(id,null));
   sig.update(new byte[]{48,33,48,9,6,5,43,14,3,2,26,5,0,4,20});sig.update(data);
   send("AUTH",2,0,sig.sign());receive(9000);
   if(cmd==code("AUTH")&&a==1){
    log.accept(Lang.t("Avtomobil ekranında USB icazəsini təsdiqlə · 45 s"));
    send("AUTH",3,0,publicBlob((RSAPublicKey)store.getCertificate(id).getPublicKey()));receive(45000);
   }
  }
  if(cmd!=code("CNXN"))throw new IOException(Lang.t("ADB icazəsi alınmadı"));
  log.accept(Lang.t("ADB · bağlantı təsdiqləndi"));
 }
 // SYNC v1 over a single ADB stream. Keep each WRTE within the negotiated limit.
 private void packet(int local)throws IOException{
  do{receive(15000);}while(b!=local);
 }
 private void syncWrite(int local,int remote,String type,int value,byte[] bytes,int count)throws IOException{
  ByteBuffer frame=ByteBuffer.allocate(8+count).order(ByteOrder.LITTLE_ENDIAN);
  frame.putInt(code(type)).putInt(value).put(bytes,0,count);
  send("WRTE",local,remote,frame.array());
  packet(local);
  if(cmd!=code("OKAY")||a!=remote)throw new IOException("SYNC · "+type+Lang.t(" qəbul edilmədi"));
 }
 void pull(File dest,String path)throws IOException{pull(dest,path,25165824L);}
 void pull(File dest,String path,long limit)throws IOException{
  int local=++channel;send("OPEN",local,0,str("sync:"));packet(local);
  if(cmd!=code("OKAY")||a==0)throw new IOException();
  int remote=a;
  byte[] name=path.getBytes(StandardCharsets.UTF_8);
  syncWrite(local,remote,"RECV",name.length,name,name.length);
  ByteBuffer header=ByteBuffer.allocate(8).order(ByteOrder.LITTLE_ENDIAN);
  int remaining=0;long total=0;
  try(OutputStream out=new BufferedOutputStream(new FileOutputStream(dest))){
   while(true){
    packet(local);if(cmd!=code("WRTE")||a!=remote||data.length==0)throw new IOException();
    send("OKAY",local,remote,new byte[0]);int pos=0;
    while(pos<data.length){
     if(remaining>0){
      int n=Math.min(remaining,data.length-pos);out.write(data,pos,n);pos+=n;remaining-=n;
     }else{
      header.put(data[pos++]);if(header.hasRemaining())continue;
      int type=header.getInt(0),n=header.getInt(4);header.clear();
      if(type==code("DONE"))return;
      if(type!=code("DATA")||n<=0||n>65536||(total+=n)>limit)throw new IOException();
      remaining=n;
     }
    }
   }
  }finally{send("CLSE",local,remote,new byte[0]);}
 }
 void push(File file,String path,java.util.function.IntConsumer progress)throws IOException{
  int local=++channel;
  send("OPEN",local,0,str("sync:"));packet(local);
  if(cmd!=code("OKAY")||a==0)throw new IOException(Lang.t("ADB SYNC açılmadı"));
  int remote=a;
  byte[] name=(path+",33188").getBytes(StandardCharsets.UTF_8);
  syncWrite(local,remote,"SEND",name.length,name,name.length);
  long sent=0,size=file.length();int percent=-1;
  try(InputStream input=new BufferedInputStream(new FileInputStream(file),65536)){
   byte[] buf=new byte[4088];int n;
   while((n=input.read(buf))!=-1){
    syncWrite(local,remote,"DATA",n,buf,n);
    sent+=n;int now=(int)(sent*100/Math.max(1,size));
    if(now!=percent){progress.accept(now);percent=now;}
   }
  }
  if(sent!=size||size==0)throw new IOException(Lang.t("APK ölçüsü dəyişdi"));
  syncWrite(local,remote,"DONE",(int)(System.currentTimeMillis()/1000),new byte[0],0);
  ByteArrayOutputStream reply=new ByteArrayOutputStream();
  while(reply.size()<8){
   packet(local);
   if(cmd!=code("WRTE")||a!=remote||data.length==0)throw new IOException(Lang.t("SYNC cavabı yoxdur"));
   reply.write(data);send("OKAY",local,remote,new byte[0]);
  }
  send("CLSE",local,remote,new byte[0]);
  if(ByteBuffer.wrap(reply.toByteArray()).order(ByteOrder.LITTLE_ENDIAN).getInt()!=code("OKAY"))
   throw new IOException(Lang.t("Köçürmə alınmadı · yaddaşı və yazma icazəsini yoxla"));
 }
 String shell(String query,String password)throws Exception{
  return shell(query,password,10000);
 }
 String shell(String query,String password,int wait)throws Exception{
  int local=++channel,remote=0;
  send("OPEN",local,0,str("shell:"+query));
  ByteArrayOutputStream result=new ByteArrayOutputStream();boolean sent=false;
  long end=android.os.SystemClock.elapsedRealtime()+wait+10000;
  while(android.os.SystemClock.elapsedRealtime()<end){
   receive(wait);
   if(b!=local)continue;
   if(cmd==code("CLSE")){
    if(remote!=0)send("CLSE",local,remote,new byte[0]);
    if(remote==0)throw new IOException(Lang.t("Shell açılmadı"));
    return result.toString("UTF-8").replace("\r","");
   }
   if(cmd==code("OKAY")){remote=a;continue;}
   if(cmd!=code("WRTE")||remote==0||remote!=a)throw new IOException(Lang.t("ADB axını kəsildi"));
   send("OKAY",local,remote,new byte[0]);result.write(data);
   if(result.size()>(query.contains("__735_PNG__")?8388608:65536))throw new IOException(Lang.t("Cavab 64 KiB limitini keçdi"));
   if(!sent&&result.size()<8192&&result.toString("UTF-8").toLowerCase(Locale.ROOT).contains("verify password")){
    log.accept(Lang.t("Shell · parol sorğusu"));
    if(password.isEmpty())throw new IOException(Lang.t("ADB parolunu daxil edib yenidən qoşul"));
    sent=true;send("WRTE",local,remote,(password+"\n").getBytes(StandardCharsets.UTF_8));
   }
  }
  throw new IOException(Lang.t("Shell · vaxt bitdi"));
 }
}
