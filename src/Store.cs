using System;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Security.Cryptography;

namespace ChanganApp {
    internal sealed class StoreEntry {
        internal string Name,Version,Package,Url,Hash,Description,Source;
        internal int Category;
        internal long Code;
        internal Stream Icon(){return typeof(StoreEntry).Assembly.GetManifestResourceStream(Package+".png");}
        internal static string[] Categories(string lang){
            return new[]{Local(lang,"Hamısı","All apps","Все приложения"),"735",Local(lang,"Klaviatura","Keyboard","Клавиатура"),
                Local(lang,"Naviqasiya","Navigation","Навигация"),Local(lang,"Media","Media","Медиа"),Local(lang,"Xidmətlər","Services","Сервисы"),Local(lang,"Telefon bağlantısı","Phone projection","Проекция телефона")};
        }
        internal bool Matches(string query,int category){
            return (category==0||category==Category)&&(Name+" "+Package+" "+Source).IndexOf(query.Trim(),StringComparison.OrdinalIgnoreCase)>=0;
        }
        internal const string Query="pm list packages --show-versioncode";
        internal string State(string output,string lang){
            var match=System.Text.RegularExpressions.Regex.Match(output,@"(?m)^package:"+System.Text.RegularExpressions.Regex.Escape(Package)+@"[ \t]+versionCode:(\d+)");
            long code;
            if(!long.TryParse(match.Groups[1].Value,out code))return "";
            return code<Code?Local(lang,"Yeniləmə var","Update available","Есть обновление"):
                code>Code?Local(lang,"Daha yeni versiya quraşdırılıb","Newer version installed","Установлена более новая версия"):
                Local(lang,"Quraşdırılıb","Installed","Установлено");
        }
        internal bool Manual {get{return Source=="APKMirror";}}
        internal static string Local(string lang,string az,string en,string ru){
            return lang=="az"?az:lang=="ru"?ru:en;
        }
        internal static IEnumerable<StoreEntry> Read(string lang){
            using(var reader=new StreamReader(typeof(StoreEntry).Assembly.GetManifestResourceStream("store735"))){
                string line;
                while((line=reader.ReadLine())!=null){
                    var a=line.Split('\t');
                    var uri=new Uri(a[3]);
                    if(uri.Scheme!="https"||!uri.IsDefaultPort||uri.UserInfo!="")throw new InvalidDataException();
                    string source=uri.Host=="github.com"?"GitHub":uri.Host=="f-droid.org"?"F-Droid":uri.Host=="www.apkmirror.com"?"APKMirror":null;
                    if(source==null)throw new InvalidDataException();
                    yield return new StoreEntry{Name=a[0],Version=a[1],Package=a[2],Url=a[3],Hash=a[4],Description=Local(lang,a[5],a[6],a[7]),Source=source,Code=long.Parse(a[8]),Category=int.Parse(a[9])};
                }
            }
        }
        internal const string Cert="83C5BEC6DFF3B115473688270933A8FC6947CA567E8653DC28CF8ECFD1A80451";
        static readonly string root=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"735Connect","store");
        internal static void Check(string file,string hash){
            using(var sha=SHA256.Create())
            using(var input=File.OpenRead(file))
                if(!String.Equals(BitConverter.ToString(sha.ComputeHash(input)).Replace("-",""),hash,StringComparison.OrdinalIgnoreCase))
                    throw new InvalidDataException("SHA-256 × "+Path.GetFileName(file));
        }
        internal static void Recheck(string file){
            if(!Path.GetFullPath(file).StartsWith(root+Path.DirectorySeparatorChar,StringComparison.Ordinal))return;
            foreach(var entry in Read("en"))
                if(file==entry.PathName){Check(file,entry.Hash);return;}
            throw new InvalidDataException();
        }
        string PathName {get{return Path.Combine(root,Hash,Name+"-"+Version+".apk");}}
        internal string Cached {get{return File.Exists(PathName)?PathName:null;}}
        void Verify(string file){
            Check(file,Hash);
            var info=ApkLabel.Inspect(file,false);
            if(info.Package!=Package||info.Split!=null||info.NeedsSplits)throw new InvalidDataException(Package);
        }
        internal string Fetch(string selected,Action<string> report=null){
            string file=PathName;
            Directory.CreateDirectory(Path.GetDirectoryName(file));
            if(File.Exists(file)){
                try{Verify(file);return file;}catch(InvalidDataException){File.Delete(file);}
            }
            string temp=file+"."+Guid.NewGuid().ToString("N")+".part";
            try{
                if(Manual){
                    if(selected==null)throw new InvalidDataException("SHA-256 × "+Name+" · APKMirror");
                    if(new FileInfo(selected).Length>167772160)throw new InvalidDataException();
                    File.Copy(selected,temp);
                }else Download(temp,report);
                if(report!=null)report("SHA-256…");
                Verify(temp);File.Move(temp,file);return file;
            }finally{File.Delete(temp);}
        }
        void Download(string temp,Action<string> report){
            ServicePointManager.SecurityProtocol|=SecurityProtocolType.Tls12;
            Uri uri=new Uri(Url);
            for(int i=0;i<4;i++){
                if(i>0 && (Source!="GitHub"||uri.Scheme!="https"||!uri.IsDefaultPort||uri.Host!="release-assets.githubusercontent.com"||uri.UserInfo!=""))
                    throw new InvalidDataException("HTTPS");
                var req=(HttpWebRequest)WebRequest.Create(uri);
                req.UserAgent="735Connect/2.3";req.AllowAutoRedirect=false;req.Timeout=30000;req.ReadWriteTimeout=30000;
                using(var res=(HttpWebResponse)req.GetResponse()){
                    if((int)res.StatusCode>=300 && (int)res.StatusCode<400){uri=new Uri(uri,res.Headers["Location"]);continue;}
                    if(res.StatusCode!=HttpStatusCode.OK||res.ContentLength>167772160)throw new InvalidDataException();
                    using(var stream=res.GetResponseStream())
                    using(var output=File.Create(temp)){
                        byte[] b=new byte[65536];int n;long last=-1;
                        while((n=stream.Read(b,0,b.Length))>0){
                            if(output.Length+n>167772160)throw new InvalidDataException();
                            output.Write(b,0,n);
                            long step=res.ContentLength>0?output.Length*100/res.ContentLength:output.Length/1048576;
                            if(report!=null&&step!=last){last=step;report(step+(res.ContentLength>0?"%":" MiB"));}
                        }
                    }
                    return;
                }
            }
            throw new InvalidDataException("HTTPS");
        }
    }
}
