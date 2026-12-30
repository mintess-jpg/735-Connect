package az.mintess.connect735;

import com.android.apksig.ApkSigner;
import java.io.*;
import java.security.*;
import java.security.cert.X509Certificate;
import java.util.*;

final class Signer {
 static void signCopy(InputStream input,char[] password,File source,File dest,int minApi,int pixels)throws Exception{
  File adjusted=null;
  try{
   if(pixels<0)throw new IOException("Safezone");
   if(pixels>0)adjusted=Safezone.create(source,dest.getParentFile(),pixels);
   sign(input,password,adjusted==null?source:adjusted,dest,minApi);
  }finally{if(adjusted!=null)adjusted.delete();Arrays.fill(password,'\0');}
 }
 static void sign(InputStream input,char[] password,File source,File dest,int minApi)throws Exception{
  try{
   KeyStore ks=KeyStore.getInstance("PKCS12");ks.load(input,password);
   for(String alias:Collections.list(ks.aliases())){
    if(!ks.isKeyEntry(alias))continue;
    Key key=ks.getKey(alias,password);
    if(!(key instanceof PrivateKey))continue;
    X509Certificate cert=(X509Certificate)ks.getCertificate(alias);
    ApkSigner.SignerConfig cfg=new ApkSigner.SignerConfig.Builder("735",(PrivateKey)key,Collections.singletonList(cert)).build();
    new ApkSigner.Builder(Collections.singletonList(cfg)).setInputApk(source).setOutputApk(dest)
     .setMinSdkVersion(Math.max(24,minApi)).setV1SigningEnabled(false).setV2SigningEnabled(true)
     .setV3SigningEnabled(false).setV4SigningEnabled(false).build().sign();
    return;
   }
   throw new IOException("PKCS#12 · açar tapılmadı");
  }finally{Arrays.fill(password,'\0');}
 }
}
