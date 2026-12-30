package az.mintess.connect735;
import java.io.*;
import java.util.HashSet;
import java.util.zip.*;
import java.nio.charset.StandardCharsets;

final class Safezone {
    // The phone's WindowInsets belong to the phone. Query display 0 on the USB target.
    static int detect(String dump){
        if(dump==null||dump.length()>1048576)return 0;
        java.util.regex.Pattern display=java.util.regex.Pattern.compile("(?i)(?:^|\\s)(?:Display:\\s*(?:mDisplayId=)?|Display\\s+#?|mDisplayId=|displayId=)([0-9]+)\\b");
        java.util.regex.Pattern type=java.util.regex.Pattern.compile("(?i)(?:m?type=|InsetsSource[: ]+\\s*)(?:ITYPE_STATUS_BAR|statusBars|STATUS_BAR)\\b");
        java.util.regex.Pattern frame=java.util.regex.Pattern.compile("(?i)(?:mFrame|frame)\\s*=\\s*(?:Rect\\(\\s*|\\[)\\s*0\\s*,\\s*0\\s*(?:\\]\\[|-)\\s*([0-9]{2,5})\\s*,\\s*([0-9]{1,4})\\s*[\\])]");
        java.util.regex.Pattern stable=java.util.regex.Pattern.compile("(?i)\\b(?:mStable|stable|mStableInsets|stableInsets)\\s*=\\s*(?:Rect\\(\\s*|\\[)\\s*0\\s*,\\s*([0-9]{1,4})\\s*(?:\\]\\[|-)");
        java.util.regex.Pattern hidden=java.util.regex.Pattern.compile("(?i)(?:mVisible|visible)\\s*=\\s*false");
        int top=0,fallback=0;boolean primary=true;
        for(String line:dump.split("\n")){
            java.util.regex.Matcher id=display.matcher(line);
            if(id.find())primary=id.group(1).equals("0");
            if(!primary)continue;
            if(type.matcher(line).find()){
                java.util.regex.Matcher f=frame.matcher(line);
                if(hidden.matcher(line).find()||!f.find())return 0;
                int px=Integer.parseInt(f.group(2));
                if(px<1||px>320||Integer.parseInt(f.group(1))<320||top!=0&&top!=px)return 0;
                top=px;
            }else{
                java.util.regex.Matcher s=stable.matcher(line);
                if(s.find()){
                    int px=Integer.parseInt(s.group(1));
                    if(px!=0)fallback=fallback==0||fallback==px?px:-1;
                }
            }
        }
        return top>0?top:fallback>0&&fallback<=320?fallback:0;
    }
    static class Source {
        final RandomAccessFile file;
        final ZipFile zip;
        final int length;
        final byte[] buffer=new byte[65536];
        Source(RandomAccessFile f,ZipFile z)throws IOException{
            file=f;zip=z;require(f.length()<Integer.MAX_VALUE);length=(int)f.length();
        }
        byte[] read(int offset,int n)throws IOException{
            file.seek(offset);byte[] data=new byte[n];file.readFully(data);return data;
        }
        byte[] entry(String path,int limit)throws IOException{
            ZipEntry entry=zip.getEntry(path);
            require(entry!=null&&entry.getSize()>0&&entry.getSize()<=limit&&entry.getCompressedSize()<=limit);
            try(DataInputStream in=new DataInputStream(zip.getInputStream(entry))){
                byte[] data=new byte[(int)entry.getSize()];in.readFully(data);require(in.read()==-1);return data;
            }
        }
        void copy(Sink sink,int offset,int n)throws IOException{
            file.seek(offset);
            while(n>0){int size=Math.min(n,buffer.length);file.readFully(buffer,0,size);sink.write(buffer,0,size);n-=size;}
        }
    }
    static class Sink {
        final OutputStream file;
        int pos;
        Sink(OutputStream out){file=out;}
        void write(byte[] b,int start,int n)throws IOException{file.write(b,start,n);pos=Math.addExact(pos,n);}
        void zeros(int n)throws IOException{if(n>0)write(new byte[n],0,n);}
    }
    static int crc32(byte[] data){CRC32 crc=new CRC32();crc.update(data);return (int)crc.getValue();}
    static File create(File source,File cache,int pixels)throws IOException{
        File dest=File.createTempFile("safezone735-",".apk",cache);
        try{
            try(RandomAccessFile f=new RandomAccessFile(source,"r");ZipFile z=new ZipFile(source);
                OutputStream out=new BufferedOutputStream(new FileOutputStream(dest))){
                rebuild(new Source(f,z),new Sink(out),pixels);
            }
            return dest;
        }catch(Exception e){dest.delete();throw new IOException("Safezone",e);}
    }
    // Android binary resources, little endian. Only the main layout root is edited.
    static int u(byte[] b,int p){return (b[p]&255)|((b[p+1]&255)<<8);}
    static int get(byte[] b,int p){return u(b,p)|(u(b,p+2)<<16);}
    static void set2(byte[] b,int p,int v){b[p]=(byte)v;b[p+1]=(byte)(v>>8);}
    static void put(byte[] b,int p,int v){set2(b,p,v);set2(b,p+2,v>>16);}
    static void require(boolean valid){if(!valid)throw new IllegalArgumentException("Safezone: unsupported APK");}
    static int end(byte[] b,int p,int limit){
        int n=get(b,p+4);
        require(n>=8&&n<=limit-p&&u(b,p+2)>=8&&u(b,p+2)<=n);
        return p+n;
    }
    static String str(byte[] b,int pool,int i){
        require(u(b,pool)==1&&i>=0&&i<get(b,pool+8));
        int p=pool+get(b,pool+20)+get(b,pool+u(b,pool+2)+i*4);
        boolean utf=(get(b,pool+16)&256)!=0;
        if(utf){
            p+=(b[p]&128)!=0?2:1;
            int n=b[p++]&255;
            if(n>127)n=((n&127)<<8)|(b[p++]&255);
            return new String(b,p,n,StandardCharsets.UTF_8);
        }
        int units=u(b,p);
        require(units<32768);
        return new String(b,p+2,units*2,StandardCharsets.UTF_16LE);
    }
    static boolean main(String key){
        return key.equals("activity_main")||key.equals("main_activity")||key.equals("main")||
               key.equals("youtube_activity")||key.equals("activity_youtube")||key.equals("watch_while_activity");
    }
    static HashSet<String> layouts(byte[] b){
        HashSet<String> paths=new HashSet<String>();
        require(u(b,0)==2);
        int global=u(b,2);
        for(int pkg=global;pkg<b.length;pkg=end(b,pkg,b.length)){
            if(u(b,pkg)!=512)continue;
            int limit=end(b,pkg,b.length);
            int types=pkg+get(b,pkg+268), keys=pkg+get(b,pkg+276);
            for(int t=pkg+u(b,pkg+2);t<limit;t=end(b,t,limit)){
                if(u(b,t)!=513||!str(b,types,(b[t+8]&255)-1).equals("layout"))continue;
                int flags=b[t+9]&255, count=get(b,t+12),off=t+u(b,t+2);
                require(count>=0&&count<=65536);
                for(int j=0;j<count;j++){
                    int delta;
                    if((flags&1)!=0)delta=u(b,off+4*j+2)*4;
                    else if((flags&2)!=0){delta=u(b,off+2*j);if(delta==65535)continue;delta*=4;}
                    else delta=get(b,off+4*j);
                    if(delta<0)continue;
                    int e=t+get(b,t+16)+delta;
                    int f=u(b,e+2);
                    if((f&1)!=0)continue;
                    boolean compact=(f&8)!=0;
                    int key=compact?u(b,e):get(b,e+4);
                    if(!main(str(b,keys,key)))continue;
                    int value=e+u(b,e);
                    if((compact?(f>>8):(b[value+3]&255))!=3)continue;
                    String path=str(b,global,get(b,compact?e+4:value+4));
                    if(path.startsWith("res/")&&path.endsWith(".xml"))paths.add(path);
                    require(paths.size()<=64);
                }
            }
        }
        return paths;
    }
    static byte[] gap(byte[] b,int at,int n){
        require(at>=0&&at<=b.length&&n>=0&&n<=1048576);
        byte[] r=new byte[b.length+n];
        System.arraycopy(b,0,r,0,at);
        System.arraycopy(b,at,r,at+n,b.length-at);
        return r;
    }
    static byte[] patch(byte[] b,int pixels){
        require(pixels>=1&&pixels<=320&&u(b,0)==3&&get(b,4)==b.length);
        int pool=u(b,2), map=end(b,pool,b.length);
        require(u(b,pool)==1&&u(b,pool+2)==28&&get(b,pool+12)==0&&u(b,map)==384);
        int count=get(b,pool+8), size=get(b,map+4), ids=(size-8)/4, ns=-1,name=-1;
        require(count>0&&count<65536&&ids<=count);
        for(int i=0;i<count;i++){
            if(str(b,pool,i).equals("http://schemas.android.com/apk/res/android"))ns=i;
            if(i<ids&&get(b,map+8+4*i)==16843000)name=i;
        }
        require(ns>=0);
        if(name<0){
            boolean utf=(get(b,pool+16)&256)!=0;
            int extra=utf?20:36;
            b=gap(b,pool+28+count*4,4);
            put(b,pool+28+count*4,map-pool-get(b,pool+20));
            put(b,pool+8,count+1);put(b,pool+16,get(b,pool+16)&~1);
            put(b,pool+20,get(b,pool+20)+4);put(b,pool+4,map-pool+4+extra);
            map+=4;b=gap(b,map,extra);
            b[map]=16;if(utf)b[map+1]=16;
            for(int i=0;i<16;i++)b[map+2+i*(utf?1:2)]=(byte)"layout_marginTop".charAt(i);
            map+=extra;name=count;
            int grow=4*(count+1-ids);
            b=gap(b,map+size,grow);size+=grow;
            put(b,map+4,size);put(b,map+8+4*name,16843000);
        }
        int root=map+size;
        while(root<b.length&&u(b,root)==256)root=end(b,root,b.length);
        require(u(b,root)==258&&u(b,root+2)==16&&u(b,root+26)==20);
        String tag=str(b,pool,get(b,root+20));
        require(!tag.equals("merge")&&!tag.equals("include")&&!tag.equals("layout")&&!tag.equals("fragment"));
        int a=root+16+u(b,root+24),n=u(b,root+28),index=0;
        require(n<1024&&a+20*n<=end(b,root,b.length));
        boolean exists=false;
        for(;index<n;index++){
            int key=get(b,a+4);
            require(key>=0&&key<count);
            int id=key<(size-8)/4?get(b,map+8+key*4):0;
            if(id==16843000){exists=true;break;}
            if(id==0||id>16843000)break;
            a+=20;
        }
        if(!exists){
            b=gap(b,a,20);put(b,root+4,get(b,root+4)+20);set2(b,root+28,n+1);
            for(int j=root+30;j<=root+34;j+=2)if(u(b,j)>index)set2(b,j,u(b,j)+1);
        }else{
            int dim=get(b,a+16);
            require(b[a+15]==5&&dim>=0&&(dim==0||(dim&255)==0));
            pixels=Math.max(pixels,dim>>8);
        }
        put(b,a,ns);put(b,a+4,name);put(b,a+8,-1);put(b,a+12,0x05000008);
        put(b,a+16,pixels<<8);put(b,4,b.length);
        return b;
    }
    // Copy unchanged local records verbatim. Preserve alignment for native libraries and resources.
    static void rebuild(Source input,Sink output,int pixels) throws IOException {
        int length=input.length;
        byte[] tail=input.read(Math.max(0,length-65557),Math.min(length,65557));
        int e=tail.length-22;
        while(e>=0&&(get(tail,e)!=0x06054b50||e+22+u(tail,e+20)!=tail.length))e--;
        require(e>=0);
        int cd=get(tail,e+16),size=get(tail,e+12),count=u(tail,e+10);
        require(cd>0&&size>0&&size<=16777216&&cd+size==length-tail.length+e&&count<65535);
        byte[] table=input.read(cd,size);
        int p=0,total=0,changed=0,layoutBytes=0;
        HashSet<String> names=new HashSet<String>();
        HashSet<String> targets=new HashSet<String>();
        for(int i=0;i<count;i++){
            require(get(table,p)==0x02014b50);
            String path=new String(table,p+46,u(table,p+28),StandardCharsets.UTF_8);
            require(names.add(path));
            if(path.equals("resources.arsc"))targets=layouts(input.entry(path,33554432));
            p+=46+u(table,p+28)+u(table,p+30)+u(table,p+32);
        }
        require(p==size&&targets.size()>0);
        p=0;
        int cursor=0;
        for(int i=0;i<count;i++){
            int n=u(table,p+28),record=46+n+u(table,p+30)+u(table,p+32);
            String path=new String(table,p+46,n,StandardCharsets.UTF_8);
            int offset=get(table,p+42),packed=get(table,p+20),flags=u(table,p+8);
            byte[] h=input.read(offset,30);
            require(get(h,0)==0x04034b50&&u(h,26)==n&&packed>=0&&(flags&1)==0);
            int header=30+n+u(h,28);
            int span=header+packed;
            if((flags&8)!=0)span+=get(input.read(offset+span,4),0)==0x08074b50?16:12;
            require(span>0&&offset<=cd-span);
            if(path.startsWith("META-INF/")&&(path.endsWith(".SF")||path.endsWith(".RSA")||path.endsWith(".DSA")||path.endsWith(".EC")||path.equals("META-INF/MANIFEST.MF"))){p+=record;continue;}
            if(targets.contains(path)){
                byte[] xml=patch(input.entry(path,1048576),pixels);
                layoutBytes+=xml.length;require(layoutBytes<=16777216);
                int crc=crc32(xml),pad=(4-(output.pos+30+n)%4)%4;
                put(table,p+42,output.pos);
                set2(h,28,pad);set2(h,6,flags&2048);set2(h,8,0);
                put(h,14,crc);put(h,18,xml.length);put(h,22,xml.length);
                System.arraycopy(h,6,table,p+8,20);
                output.write(h,0,30);output.write(table,p+46,n);output.zeros(pad);output.write(xml,0,xml.length);
                changed++;
            }else{
                if(u(h,8)==0){
                    int alignment=path.endsWith(".so")?16384:4;
                    output.zeros((offset-output.pos)&(alignment-1));
                }
                put(table,p+42,output.pos);input.copy(output,offset,span);
            }
            System.arraycopy(table,p,table,cursor,record);
            cursor+=record;total++;p+=record;
        }
        require(changed==targets.size());
        set2(tail,e+8,total);set2(tail,e+10,total);put(tail,e+12,cursor);put(tail,e+16,output.pos);
        output.write(table,0,cursor);output.write(tail,e,tail.length-e);
    }
}
