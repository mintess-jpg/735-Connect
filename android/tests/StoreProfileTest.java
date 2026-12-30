package az.mintess.connect735;
import java.io.*;
import java.nio.file.*;
import java.util.*;
import java.lang.reflect.Field;

public final class StoreProfileTest {
 @SuppressWarnings("unchecked")
 public static void main(String[] args)throws Exception{
  Field field=Store.class.getDeclaredField("profiles");field.setAccessible(true);
  Map<String,String[]> profiles=(Map<String,String[]>)field.get(null);
  for(String line:Files.readAllLines(Paths.get(args[0]))){
   String[] p=line.split("\t");profiles.put(p[1],p);
   int min=Integer.parseInt(p[2]);
   if(!Store.fits(p,p[0],min,"arm64-v8a")||Store.fits(p,p[0],min-1,"arm64-v8a")||
      Store.fits(p,"different",min,"arm64-v8a")||(!p[3].isEmpty()&&Store.fits(p,p[0],min,"riscv64")))throw new AssertionError(p[1]);
  }
  File cache=File.createTempFile("store-test",".apk");
  try{
   for(int i=1;i<args.length;i++){
    File apk=new File(args[i]);
    for(String[] p:profiles.values())if(Long.parseLong(p[5])==apk.length()){
     String[] row={"","",p[1],"",p[0]};
     Store.save(apk,cache);Store.check(cache,p[0]);Store.verifyPublisher(cache,row);
     if(i==1){
      String good=p[4];p[4]=good.replaceFirst("^.",good.startsWith("0")?"1":"0");
      try{Store.verifyPublisher(cache,row);throw new AssertionError("wrong publisher");}catch(IOException expected){}finally{p[4]=good;}
      try(FileOutputStream out=new FileOutputStream(cache,true)){out.write(1);}
      try{Store.check(cache,p[0]);throw new AssertionError("corrupt cache");}catch(IOException expected){}
     }
    }
   }
  }finally{cache.delete();}
 }
}