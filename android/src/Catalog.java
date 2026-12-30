package az.mintess.connect735;

import java.io.*;
import java.net.URL;
import javax.net.ssl.HttpsURLConnection;
import java.nio.file.*;
import java.nio.charset.StandardCharsets;
import java.security.*;
import java.security.spec.RSAPublicKeySpec;
import java.math.BigInteger;
import java.util.*;

final class Catalog {
 static final String URL_V1="https://raw.githubusercontent.com/mintess-jpg/735-Store/main/catalog.v1";
 private static final String MOD="vQqApZLiBIZ6GkRlrcDGp+gFwN2Yx9i5drcjNUhftx/SFXQOez7Y9TPFyHZzltfwXVJAmebC4dqQQnqW37GwFIAHi6AYVdtdEtqm8wmHrfHAyjcTtkJQxgYYbK8mZBh6oUIjGo6u+5mffo0JLyXsbrWV0akRFEuqwKyP4+YY9V3aB0TVSjleHqKxWHRoRjjEnEEyS4DE5SZwEfembQChnQJdJRa1+MBuHoF3mSxoTbNhBi8OVxRsYyDOwPpe1YyNaaiHs+Uex0QO7B58SQ6hkOQEipvoPaE3U9P86gyynnyZ2KHqzcIUTD/wOE9kgtOhCiaX1wJ2uM128ScQH6vamI4a8yNFGl9Th7MSq7Ji5bKAZReF7HJCeR/V87JDbC2ETQbGzU05W69exwK/YOS9n8PujILAQHuYeYzGuifJSLM8KKXNUd9leGNMsVOe3REoQX0/EXcw9mb/XFqnWbUS+GM66zBIPHgzqZO43giz4+npPevQ93jX9ngK+tPylaZB";
 static volatile String current;
 private static int revision;
 private static String read(InputStream in)throws IOException{
  try(InputStream stream=in;ByteArrayOutputStream out=new ByteArrayOutputStream()){
   byte[] buf=new byte[16384];int n;
   while((n=stream.read(buf))!=-1){
    if(out.size()+n>4194304)throw new IOException();
    out.write(buf,0,n);
   }
   return out.toString("UTF-8");
  }
 }
 static int verify(String raw)throws Exception{
  if(raw.length()>4194304||raw.indexOf('\n')!=512)throw new IOException();
  Signature verifier=Signature.getInstance("SHA256withRSA");
  verifier.initVerify(KeyFactory.getInstance("RSA").generatePublic(new RSAPublicKeySpec(
   new BigInteger(1,Base64.getDecoder().decode(MOD)),BigInteger.valueOf(65537))));
  verifier.update(raw.substring(513).getBytes(StandardCharsets.UTF_8));
  if(!verifier.verify(Base64.getDecoder().decode(raw.substring(0,512))))throw new IOException();
  String[] lines=raw.substring(513).split("\n",-1);
  if(lines.length>101||!lines[0].matches("735-Store\\t1\\t[1-9][0-9]{0,8}"))throw new IOException();
  Set<String> seen=new HashSet<>();boolean other=false;
  for(int i=1;i<lines.length;i++){
   String[] a=lines[i].split("\t",-1);
   if(a.length!=11||!a[0].matches("[\\w .+-]{1,70}")||!a[1].matches("[\\w.+-]{1,40}")||
      !a[2].matches("[A-Za-z0-9_]+(\\.[A-Za-z0-9_]+)+")||!seen.add(a[2])||
      !a[3].matches("https://(github\\.com/[\\w.-]+/[\\w.-]+/releases/download/[\\w.+-]+/[\\w.+-]+\\.apk|f-droid\\.org/repo/[\\w.+-]+\\.apk|www\\.apkmirror\\.com/apk/[\\w/-]+/)")||
      !a[4].matches("[A-Fa-f0-9]{64}")||!a[8].matches("[0-9]{1,18}")||
      !a[9].matches("[1-6]")||other&&a[9].equals("1"))throw new IOException();
   other=!a[9].equals("1");
   for(int j=5;j<=7;j++)if(a[j].isEmpty()||a[j].length()>1500)throw new IOException();
   byte[] png=Base64.getDecoder().decode(a[10]);
   if(png.length<33||png.length>196608)throw new IOException();
   java.nio.ByteBuffer b=java.nio.ByteBuffer.wrap(png);
   if(b.getLong()!=0x89504e470d0a1a0aL)throw new IOException();
   for(int p=16;p<=20;p+=4)if(b.getInt(p)<1||b.getInt(p)>512)throw new IOException();
  }
  return Integer.parseInt(lines[0].split("\t")[2]);
 }
 static synchronized boolean accept(String raw,Path dest)throws Exception{
  int v=verify(raw);
  int start=raw.indexOf('\n',513);
  String body=start<0?"":raw.substring(start+1);
  if(v<=revision)return v==revision&&body.equals(current);
  if(dest!=null){
   Path temp=Files.createTempFile(dest.getParent(),"catalog",".tmp");
   try{
    Files.write(temp,raw.getBytes(StandardCharsets.UTF_8));
    Files.move(temp,dest,StandardCopyOption.ATOMIC_MOVE,StandardCopyOption.REPLACE_EXISTING);
   }finally{Files.deleteIfExists(temp);}
  }
  current=body;revision=v;return true;
 }
 static void restore(File dir){
  if(current==null)try{accept(read(new FileInputStream(new File(dir,"catalog.v1"))),null);}catch(Exception ignored){}
 }
 static boolean refresh(File dir){
  HttpsURLConnection c=null;
  try{
   c=(HttpsURLConnection)new URL(URL_V1).openConnection();
   c.setConnectTimeout(8000);c.setReadTimeout(8000);c.setInstanceFollowRedirects(false);
   return c.getResponseCode()==200&&accept(read(c.getInputStream()),new File(dir,"catalog.v1").toPath());
  }catch(Exception e){return false;}finally{if(c!=null)c.disconnect();}
 }
 static void requireListed(String hash)throws IOException{
  String rows=current;
  if(rows==null)return;
  for(String row:rows.split("\n"))if(row.contains("\t"+hash+"\t"))return;
  throw new IOException("APK removed from 735 Store");
 }
}
