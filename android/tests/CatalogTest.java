package az.mintess.connect735;
import java.io.IOException;
import java.nio.file.*;
import java.nio.charset.StandardCharsets;

public final class CatalogTest {
 public static void main(String[] args)throws Exception{
  String raw=new String(Files.readAllBytes(Paths.get(args[0])),StandardCharsets.UTF_8);
  Path dir=Files.createTempDirectory("store-test");
  Path file=dir.resolve("catalog.v1");
  try{
   if(!Catalog.accept(raw,file)||Catalog.current==null)throw new AssertionError("catalog");
   String rows=Catalog.current;
   for(String bad:new String[]{raw+"x",raw.substring(1),"","735-Store"}){
    try{Catalog.accept(bad,file);throw new AssertionError("invalid catalog");}catch(IOException expected){}
    if(!rows.equals(Catalog.current)||!raw.equals(new String(Files.readAllBytes(file),StandardCharsets.UTF_8)))throw new AssertionError("cache");
   }
   try{Catalog.requireListed("missing");throw new AssertionError("removed app");}catch(IOException expected){}
  }finally{Files.deleteIfExists(file);Files.deleteIfExists(dir);}
 }
}
