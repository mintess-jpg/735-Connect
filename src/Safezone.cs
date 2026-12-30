using System.Text.RegularExpressions;
using System;
using System.IO;
using System.Text;
using System.Collections.Generic;

namespace ChanganApp {
 public static partial class ApkLabel {
  internal sealed class ZoneSelection {
    internal static int Detect(string dump){
        if(string.IsNullOrEmpty(dump)||dump.Length>1048576)return 0;
        int top=0,fallback=0;bool primary=true;
        foreach(string line in dump.Split('\n')){
            var id=Regex.Match(line,@"(?i)(?:^|\s)(?:Display:\s*(?:mDisplayId=)?|Display\s+#?|mDisplayId=|displayId=)([0-9]+)\b");
            if(id.Success)primary=id.Groups[1].Value=="0";
            if(!primary)continue;
            if(Regex.IsMatch(line,@"(?i)(?:m?type=|InsetsSource[: ]+\s*)(?:ITYPE_STATUS_BAR|statusBars|STATUS_BAR)\b")){
                var frame=Regex.Match(line,@"(?i)(?:mFrame|frame)\s*=\s*(?:Rect\(\s*|\[)\s*0\s*,\s*0\s*(?:\]\[|-)\s*([0-9]{2,5})\s*,\s*([0-9]{1,4})\s*[\])]");
                if(Regex.IsMatch(line,@"(?i)(?:mVisible|visible)\s*=\s*false")||!frame.Success)return 0;
                int px=int.Parse(frame.Groups[2].Value);
                if(px<1||px>320||int.Parse(frame.Groups[1].Value)<320||top!=0&&top!=px)return 0;
                top=px;
            }else{
                var stable=Regex.Match(line,@"(?i)\b(?:mStable|stable|mStableInsets|stableInsets)\s*=\s*(?:Rect\(\s*|\[)\s*0\s*,\s*([0-9]{1,4})\s*(?:\]\[|-)");
                if(stable.Success){
                    int px=int.Parse(stable.Groups[1].Value);
                    if(px!=0)fallback=fallback==0||fallback==px?px:-1;
                }
            }
        }
        return top>0?top:fallback>0&&fallback<=320?fallback:0;
    }
    internal int Model;
    readonly Dictionary<int,int> values=new Dictionary<int,int>();
    internal int Top {
        get{int value;return Model==0?0:Model==1?-1:Model==3?149:values.TryGetValue(Model,out value)?value:0;}
        set{if(Model>=2)values[Model]=value>=1&&value<=320?value:0;}
    }

  }
  internal static class Safezone {
    sealed class Source {
        readonly FileStream f;
        readonly Dictionary<string,ZipEntry> entries;
        public int length;
        readonly byte[] buffer=new byte[65536];
        public Source(FileStream file){
            f=file;length=checked((int)f.Length);long dir;
            entries=ReadCentralDirectory(f,out dir);
            require(entries!=null);
        }
        public byte[] read(int offset,int n){
            f.Position=offset;byte[] data=new byte[n];require(ReadFully(f,data,n)==n);return data;
        }
        public byte[] entry(string path,int limit){
            var entry=entries[path];
            require(entry.UncompressedSize<=limit&&entry.CompressedSize<=limit);
            var data=ReadEntry(f,entry);require(data!=null);return data;
        }
        public void copy(Sink sink,int offset,int n){
            f.Position=offset;
            while(n>0){int size=Math.Min(n,buffer.Length);require(ReadFully(f,buffer,size)==size);sink.write(buffer,0,size);n-=size;}
        }
    }
    sealed class Sink {
        readonly Stream f;
        public int pos;
        public Sink(Stream stream){f=stream;}
        public void write(byte[] b,int start,int n){f.Write(b,start,n);pos=checked(pos+n);}
        public void zeros(int n){if(n>0)write(new byte[n],0,n);}
    }
    static int crc32(byte[] data){
        uint c=uint.MaxValue;
        foreach(byte b in data){
            c^=b;for(int i=0;i<8;i++)c=(c>>1)^((c&1)==0?0u:0xedb88320u);
        }
        return unchecked((int)~c);
    }
    internal static void Create(string file,string dest,int pixels){
        using(var input=File.OpenRead(file))
        using(var output=new FileStream(dest,FileMode.CreateNew,FileAccess.Write))
            rebuild(new Source(input),new Sink(output),pixels);
    }
    // Android binary resources, little endian. Only the main layout root is edited.
    static int u(byte[] b,int p){return (b[p]&255)|((b[p+1]&255)<<8);}
    static int get(byte[] b,int p){return u(b,p)|(u(b,p+2)<<16);}
    static void set2(byte[] b,int p,int v){b[p]=(byte)v;b[p+1]=(byte)(v>>8);}
    static void put(byte[] b,int p,int v){set2(b,p,v);set2(b,p+2,v>>16);}
    static void require(bool valid){if(!valid)throw new InvalidDataException("Safezone: unsupported APK");}
    static int end(byte[] b,int p,int limit){
        int n=get(b,p+4);
        require(n>=8&&n<=limit-p&&u(b,p+2)>=8&&u(b,p+2)<=n);
        return p+n;
    }
    static string str(byte[] b,int pool,int i){
        require(u(b,pool)==1&&i>=0&&i<get(b,pool+8));
        int p=pool+get(b,pool+20)+get(b,pool+u(b,pool+2)+i*4);
        bool utf=(get(b,pool+16)&256)!=0;
        if(utf){
            p+=(b[p]&128)!=0?2:1;
            int n=b[p++]&255;
            if(n>127)n=((n&127)<<8)|(b[p++]&255);
            return Encoding.UTF8.GetString(b,p,n);
        }
        int units=u(b,p);
        require(units<32768);
        return Encoding.Unicode.GetString(b,p+2,units*2);
    }
    static bool main(string key){
        return key.Equals("activity_main")||key.Equals("main_activity")||key.Equals("main")||
               key.Equals("youtube_activity")||key.Equals("activity_youtube")||key.Equals("watch_while_activity");
    }
    static HashSet<string> layouts(byte[] b){
        HashSet<string> paths=new HashSet<string>();
        require(u(b,0)==2);
        int global=u(b,2);
        for(int pkg=global;pkg<b.Length;pkg=end(b,pkg,b.Length)){
            if(u(b,pkg)!=512)continue;
            int limit=end(b,pkg,b.Length);
            int types=pkg+get(b,pkg+268), keys=pkg+get(b,pkg+276);
            for(int t=pkg+u(b,pkg+2);t<limit;t=end(b,t,limit)){
                if(u(b,t)!=513||!str(b,types,(b[t+8]&255)-1).Equals("layout"))continue;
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
                    bool compact=(f&8)!=0;
                    int key=compact?u(b,e):get(b,e+4);
                    if(!main(str(b,keys,key)))continue;
                    int value=e+u(b,e);
                    if((compact?(f>>8):(b[value+3]&255))!=3)continue;
                    string path=str(b,global,get(b,compact?e+4:value+4));
                    if(path.StartsWith("res/")&&path.EndsWith(".xml"))paths.Add(path);
                    require(paths.Count<=64);
                }
            }
        }
        return paths;
    }
    static byte[] gap(byte[] b,int at,int n){
        require(at>=0&&at<=b.Length&&n>=0&&n<=1048576);
        byte[] r=new byte[b.Length+n];
        Array.Copy(b,0,r,0,at);
        Array.Copy(b,at,r,at+n,b.Length-at);
        return r;
    }
    static byte[] patch(byte[] b,int pixels){
        require(pixels>=1&&pixels<=320&&u(b,0)==3&&get(b,4)==b.Length);
        int pool=u(b,2), map=end(b,pool,b.Length);
        require(u(b,pool)==1&&u(b,pool+2)==28&&get(b,pool+12)==0&&u(b,map)==384);
        int count=get(b,pool+8), size=get(b,map+4), ids=(size-8)/4, ns=-1,name=-1;
        require(count>0&&count<65536&&ids<=count);
        for(int i=0;i<count;i++){
            if(str(b,pool,i).Equals("http://schemas.android.com/apk/res/android"))ns=i;
            if(i<ids&&get(b,map+8+4*i)==16843000)name=i;
        }
        require(ns>=0);
        if(name<0){
            bool utf=(get(b,pool+16)&256)!=0;
            int extra=utf?20:36;
            b=gap(b,pool+28+count*4,4);
            put(b,pool+28+count*4,map-pool-get(b,pool+20));
            put(b,pool+8,count+1);put(b,pool+16,get(b,pool+16)&~1);
            put(b,pool+20,get(b,pool+20)+4);put(b,pool+4,map-pool+4+extra);
            map+=4;b=gap(b,map,extra);
            b[map]=16;if(utf)b[map+1]=16;
            for(int i=0;i<16;i++)b[map+2+i*(utf?1:2)]=(byte)"layout_marginTop"[i];
            map+=extra;name=count;
            int grow=4*(count+1-ids);
            b=gap(b,map+size,grow);size+=grow;
            put(b,map+4,size);put(b,map+8+4*name,16843000);
        }
        int root=map+size;
        while(root<b.Length&&u(b,root)==256)root=end(b,root,b.Length);
        require(u(b,root)==258&&u(b,root+2)==16&&u(b,root+26)==20);
        string tag=str(b,pool,get(b,root+20));
        require(!tag.Equals("merge")&&!tag.Equals("include")&&!tag.Equals("layout")&&!tag.Equals("fragment"));
        int a=root+16+u(b,root+24),n=u(b,root+28),index=0;
        require(n<1024&&a+20*n<=end(b,root,b.Length));
        bool exists=false;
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
            pixels=Math.Max(pixels,dim>>8);
        }
        put(b,a,ns);put(b,a+4,name);put(b,a+8,-1);put(b,a+12,0x05000008);
        put(b,a+16,pixels<<8);put(b,4,b.Length);
        return b;
    }
    // Copy unchanged local records verbatim. Preserve alignment for native libraries and resources.
    static void rebuild(Source input,Sink output,int pixels)  {
        int length=input.length;
        byte[] tail=input.read(Math.Max(0,length-65557),Math.Min(length,65557));
        int e=tail.Length-22;
        while(e>=0&&(get(tail,e)!=0x06054b50||e+22+u(tail,e+20)!=tail.Length))e--;
        require(e>=0);
        int cd=get(tail,e+16),size=get(tail,e+12),count=u(tail,e+10);
        require(cd>0&&size>0&&size<=16777216&&cd+size==length-tail.Length+e&&count<65535);
        byte[] table=input.read(cd,size);
        int p=0,total=0,changed=0,layoutBytes=0;
        HashSet<string> names=new HashSet<string>();
        HashSet<string> targets=new HashSet<string>();
        for(int i=0;i<count;i++){
            require(get(table,p)==0x02014b50);
            string path=Encoding.UTF8.GetString(table,p+46,u(table,p+28));
            require(names.Add(path));
            if(path.Equals("resources.arsc"))targets=layouts(input.entry(path,33554432));
            p+=46+u(table,p+28)+u(table,p+30)+u(table,p+32);
        }
        require(p==size&&targets.Count>0);
        p=0;
        int cursor=0;
        for(int i=0;i<count;i++){
            int n=u(table,p+28),record=46+n+u(table,p+30)+u(table,p+32);
            string path=Encoding.UTF8.GetString(table,p+46,n);
            int offset=get(table,p+42),packed=get(table,p+20),flags=u(table,p+8);
            byte[] h=input.read(offset,30);
            require(get(h,0)==0x04034b50&&u(h,26)==n&&packed>=0&&(flags&1)==0);
            int header=30+n+u(h,28);
            int span=header+packed;
            if((flags&8)!=0)span+=get(input.read(offset+span,4),0)==0x08074b50?16:12;
            require(span>0&&offset<=cd-span);
            if(path.StartsWith("META-INF/")&&(path.EndsWith(".SF")||path.EndsWith(".RSA")||path.EndsWith(".DSA")||path.EndsWith(".EC")||path.Equals("META-INF/MANIFEST.MF"))){p+=record;continue;}
            if(targets.Contains(path)){
                byte[] xml=patch(input.entry(path,1048576),pixels);
                layoutBytes+=xml.Length;require(layoutBytes<=16777216);
                int crc=crc32(xml),pad=(4-(output.pos+30+n)%4)%4;
                put(table,p+42,output.pos);
                set2(h,28,pad);set2(h,6,flags&2048);set2(h,8,0);
                put(h,14,crc);put(h,18,xml.Length);put(h,22,xml.Length);
                Array.Copy(h,6,table,p+8,20);
                output.write(h,0,30);output.write(table,p+46,n);output.zeros(pad);output.write(xml,0,xml.Length);
                changed++;
            }else{
                if(u(h,8)==0){
                    int alignment=path.EndsWith(".so")?16384:4;
                    output.zeros((offset-output.pos)&(alignment-1));
                }
                put(table,p+42,output.pos);input.copy(output,offset,span);
            }
            Array.Copy(table,p,table,cursor,record);
            cursor+=record;total++;p+=record;
        }
        require(changed==targets.Count);
        set2(tail,e+8,total);set2(tail,e+10,total);put(tail,e+12,cursor);put(tail,e+16,output.pos);
        output.write(table,0,cursor);output.write(tail,e,tail.Length-e);
    }
  }
 }
}
