import java.nio.file.*;
import java.security.*;
import java.io.*;
import java.util.*;

class ReleaseManifest {
 public static void main(String[] args)throws Exception{
  String tag="v2.3.0-beta.4",name="735-Connect-Mobile-"+tag+".apk";
  Path folder=Paths.get("release");
  Files.createDirectories(folder);
  Path apk=Files.copy(Paths.get(name),folder.resolve(name),StandardCopyOption.REPLACE_EXISTING);
  byte[] bytes=Files.readAllBytes(apk);
  StringBuilder hash=new StringBuilder();
  for(byte b:MessageDigest.getInstance("SHA-256").digest(bytes))hash.append(String.format("%02x",b&255));
  byte[] data=(tag+ " 19 "+name+" "+hash+"\n").getBytes("UTF-8");
  char[] password=Files.readAllLines(Paths.get("sdk/alpha.pass")).get(0).toCharArray();
  KeyStore store=KeyStore.getInstance("PKCS12");
  try(InputStream in=Files.newInputStream(Paths.get("sdk/alpha.jks"))){store.load(in,password);}
  Signature sig=Signature.getInstance("SHA256withRSA");
  sig.initSign((PrivateKey)store.getKey("mobile",password));Arrays.fill(password,'\0');
  sig.update(data);byte[] signed=sig.sign();
  sig.initVerify(store.getCertificate("mobile"));sig.update(data);
  if(!sig.verify(signed))throw new SignatureException();
  Files.write(folder.resolve("mobile.txt"),data);
  Files.write(folder.resolve("mobile.sig"),signed);
  Files.write(folder.resolve("SHA256SUMS"),(hash+"  "+name+"\n").getBytes("UTF-8"));
 }
}
