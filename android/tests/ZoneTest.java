package az.mintess.connect735;
import java.io.*;
import java.security.*;
import java.util.*;
import java.util.zip.*;

// Run with an APK, its desktop Safezone copy (149 px), output path and test keystore.
public final class ZoneTest {
 static byte[] digest(InputStream stream)throws Exception{
  try(InputStream in=stream){
   MessageDigest sha=MessageDigest.getInstance("SHA-256");
   byte[] buffer=new byte[65536];int n;
   while((n=in.read(buffer))>=0)sha.update(buffer,0,n);
   return sha.digest();
  }
 }
 public static void main(String[] args)throws Exception{
  File source=new File(args[0]),out=new File(args[2]);
  File copy=Safezone.create(source,out.getParentFile(),149);
  try{
   if(!Arrays.equals(digest(new FileInputStream(args[1])),digest(new FileInputStream(copy))))throw new AssertionError("platform mismatch");
  }finally{copy.delete();}
  try(InputStream in=new FileInputStream(args[3])){
   Signer.signCopy(in,"123456789".toCharArray(),source,out,24,149);
  }
  try(ZipFile a=new ZipFile(source);ZipFile b=new ZipFile(out)){
   int changed=0;
   for(ZipEntry entry:Collections.list(a.entries())){
    String path=entry.getName();
    if(path.startsWith("META-INF/"))continue;
    if(!Arrays.equals(digest(a.getInputStream(entry)),digest(b.getInputStream(b.getEntry(path))))){
     if(!path.startsWith("res/")||!path.endsWith(".xml"))throw new AssertionError(path);
     changed++;
    }
   }
   if(changed==0)throw new AssertionError("no layout changed");
  }
 }
}
