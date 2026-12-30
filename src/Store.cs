using System;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Security.Cryptography;

namespace ChanganApp {
    internal sealed class StoreEntry {
        internal string Name,Version,Package,Url,Hash,Description,Source;
        // APK hash, package, min API, native ABIs, publisher certificate SHA-256, bytes.
        static readonly Dictionary<string,string[]> Profiles=LoadProfiles();
        static Dictionary<string,string[]> LoadProfiles(){
            var result=new Dictionary<string,string[]>();
            using(var r=new StreamReader(typeof(StoreEntry).Assembly.GetManifestResourceStream("profiles735"))){
                string line;
                while((line=r.ReadLine())!=null){
                    var fields=line.Split('\t');result.Add(fields[1],fields);
                }
            }
            return result;
        }
        string[] Profile {get{string[] p;return Profiles.TryGetValue(Package,out p)?p:null;}}
        bool Known {get{return Profile!=null&&String.Equals(Profile[0],Hash,StringComparison.OrdinalIgnoreCase);}}
        internal bool Fits(int api,string abis){
            if(!Known||api<int.Parse(Profile[2]))return false;
            if(Profile[3]=="")return true;
            if(String.IsNullOrWhiteSpace(abis))return false;
            var supported=new HashSet<string>(Profile[3].Split(','));
            foreach(string abi in abis.Split(','))if(supported.Contains(abi.Trim()))return true;
            return false;
        }
        internal string Detail(string lang,int api,string abis){
            var p=Profile;
            string state=!Known||api<=0||p[3]!=""&&String.IsNullOrWhiteSpace(abis)?Local(lang,"Uyğunluq naməlumdur","Compatibility unknown","Совместимость неизвестна"):
                Fits(api,abis)?Local(lang,"API və ABI uyğundur","API and ABI match","API и ABI подходят"):Local(lang,"API və ya ABI uyğun deyil","API or ABI mismatch","API или ABI не подходят");
            string specs=Known?"API ≥ "+p[2]+"    ·    "+(p[3]==""?Local(lang,"Bütün ABI-lər","All ABIs","Все ABI"):p[3].Replace(",",", "))+(p[5]=="0"?"":"    ·    "+(long.Parse(p[5])/1048576.0).ToString("0.0")+" MiB"):"";
            return Package+"    ·    "+Version+" ("+Code+")\n"+state+"\n"+specs+"\n"+Url+"\n\n"+
                Local(lang,"Nəşriyyatçı sertifikatı","Publisher certificate","Сертификат издателя")+" · SHA-256\n"+
                (p==null?Local(lang,"Məlum deyil","Unknown","Неизвестен"):p[4])+"\nAPK · SHA-256\n"+Hash;
        }
        internal string CacheAction(string lang){
            return Cached==null?Local(lang,"Oflayn saxla","Save offline","Сохранить офлайн"):Local(lang,"Keşi sil","Clear cache","Очистить кэш");
        }
        internal void RemoveCache(ICollection<string> queue,string lang){
            if(queue.Contains(PathName))throw new IOException(Local(lang,"Əvvəl APK-nı növbədən çıxar","Remove the APK from the queue first","Сначала удалите APK из очереди"));
            File.Delete(PathName);
        }
        internal string Offline(string lang){return Cached==null?"":Local(lang,"  ·  Oflayn","  ·  Offline","  ·  Офлайн");}
        internal void ValidatePublisher(ApkInfo info){
            var p=Profile;
            if(p!=null&&(info.Certificates.Count!=1||!info.Certificates.Contains(p[4].ToUpperInvariant())))
                throw new InvalidDataException("APK certificate SHA-256 × "+Package);
        }
        internal int Category;
        internal long Code;
        byte[] image;
        internal Stream Icon(){return image==null?typeof(StoreEntry).Assembly.GetManifestResourceStream(Package+".png"):new MemoryStream(image,false);}
        const string endpoint="https://raw.githubusercontent.com/mintess-jpg/735-Store/main/catalog.v1";
        static readonly string cache=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"735Connect","catalog.v1");
        internal static volatile string Catalog;
        static DateTime next;
        static readonly object gate=new object();
        internal static bool Due {get{return DateTime.UtcNow>=next;}}
        internal static int VerifyCatalog(string file,out string data){
            if(file.Length>4194304||file.IndexOf('\n')!=512)throw new InvalidDataException();
            var body=file.Substring(513);
            using(var rsa=RSA.Create()){
                rsa.ImportParameters(new RSAParameters{Modulus=Convert.FromBase64String("vQqApZLiBIZ6GkRlrcDGp+gFwN2Yx9i5drcjNUhftx/SFXQOez7Y9TPFyHZzltfwXVJAmebC4dqQQnqW37GwFIAHi6AYVdtdEtqm8wmHrfHAyjcTtkJQxgYYbK8mZBh6oUIjGo6u+5mffo0JLyXsbrWV0akRFEuqwKyP4+YY9V3aB0TVSjleHqKxWHRoRjjEnEEyS4DE5SZwEfembQChnQJdJRa1+MBuHoF3mSxoTbNhBi8OVxRsYyDOwPpe1YyNaaiHs+Uex0QO7B58SQ6hkOQEipvoPaE3U9P86gyynnyZ2KHqzcIUTD/wOE9kgtOhCiaX1wJ2uM128ScQH6vamI4a8yNFGl9Th7MSq7Ji5bKAZReF7HJCeR/V87JDbC2ETQbGzU05W69exwK/YOS9n8PujILAQHuYeYzGuifJSLM8KKXNUd9leGNMsVOe3REoQX0/EXcw9mb/XFqnWbUS+GM66zBIPHgzqZO43giz4+npPevQ93jX9ngK+tPylaZB"),Exponent=new byte[]{1,0,1}});
                if(!rsa.VerifyData(System.Text.Encoding.UTF8.GetBytes(body),Convert.FromBase64String(file.Substring(0,512)),HashAlgorithmName.SHA256,RSASignaturePadding.Pkcs1))throw new InvalidDataException();
            }
            string[] lines=body.Split('\n');
            if(lines.Length>101||!Match(lines[0],@"735-Store\t1\t[1-9][0-9]{0,8}"))throw new InvalidDataException();
            var seen=new HashSet<string>();bool other=false;
            for(int i=1;i<lines.Length;i++){
                var a=lines[i].Split('\t');
                if(a.Length!=11||!Match(a[0],@"[\w .+-]{1,70}")||!Match(a[1],@"[\w.+-]{1,40}")||
                    !Match(a[2],@"[A-Za-z0-9_]+(\.[A-Za-z0-9_]+)+")||!seen.Add(a[2])||
                    !Match(a[3],@"https://(github\.com/[\w.-]+/[\w.-]+/releases/download/[\w.+-]+/[\w.+-]+\.apk|f-droid\.org/repo/[\w.+-]+\.apk|www\.apkmirror\.com/apk/[\w/-]+/)")||!Match(a[4],"[A-Fa-f0-9]{64}")||
                    !Match(a[8],"[0-9]{1,18}")||!Match(a[9],"[1-6]")||other&&a[9]=="1")throw new InvalidDataException();
                other=a[9]!="1";
                for(int j=5;j<=7;j++)if(a[j].Length==0||a[j].Length>1500)throw new InvalidDataException();
                var png=Convert.FromBase64String(a[10]);
                if(png.Length<33||png.Length>196608||BitConverter.ToString(png,0,8)!="89-50-4E-47-0D-0A-1A-0A")throw new InvalidDataException();
                for(int p=16;p<=20;p+=4){
                    int size=IPAddress.NetworkToHostOrder(BitConverter.ToInt32(png,p));
                    if(size<1||size>512)throw new InvalidDataException();
                }
            }
            data=lines.Length==1?"":body.Substring(lines[0].Length+1);
            return int.Parse(lines[0].Split('\t')[2]);
        }
        static bool Match(string s,string regex){return System.Text.RegularExpressions.Regex.IsMatch(s,@"\A"+regex+@"\z");}
        static int revision;
        internal static bool Refresh(bool manual){
            lock(gate){
                if(!manual&&!Due)return true;
                next=DateTime.UtcNow.AddMinutes(10);
                string tmp=cache+"."+Guid.NewGuid().ToString("N");
                try{
                    if(Catalog==null)try{
                        if(new FileInfo(cache).Length<=4194304){
                            string saved;revision=VerifyCatalog(File.ReadAllText(cache),out saved);Catalog=saved;
                        }
                    }catch(Exception){}
                    ServicePointManager.SecurityProtocol|=SecurityProtocolType.Tls12;
                    var req=(HttpWebRequest)WebRequest.Create(endpoint);
                    req.AllowAutoRedirect=false;req.Timeout=req.ReadWriteTimeout=8000;
                    using(var res=(HttpWebResponse)req.GetResponse())
                    using(var input=res.GetResponseStream())
                    using(var mem=new MemoryStream()){
                        if(res.StatusCode!=HttpStatusCode.OK)return false;
                        var buf=new byte[16384];int n;
                        while((n=input.Read(buf,0,buf.Length))>0){
                            if(mem.Length+n>4194304)return false;
                            mem.Write(buf,0,n);
                        }
                        string data;var raw=mem.ToArray();
                        int v=VerifyCatalog(new System.Text.UTF8Encoding(false,true).GetString(raw),out data);
                        if(v<=revision)return v==revision&&data==Catalog;
                        Directory.CreateDirectory(Path.GetDirectoryName(cache));
                        File.WriteAllBytes(tmp,raw);
                        if(File.Exists(cache))File.Replace(tmp,cache,null);else File.Move(tmp,cache);
                        revision=v;Catalog=data;return true;
                    }
                }catch(Exception){return false;}
                finally{try{File.Delete(tmp);}catch(IOException){}catch(UnauthorizedAccessException){}}
            }
        }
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
            var snapshot=Catalog;
            using(TextReader reader=snapshot!=null?(TextReader)new StringReader(snapshot):new StreamReader(typeof(StoreEntry).Assembly.GetManifestResourceStream("store735"))){
                string line;
                while((line=reader.ReadLine())!=null){
                    var a=line.Split('\t');
                    var uri=new Uri(a[3]);
                    if(uri.Scheme!="https"||!uri.IsDefaultPort||uri.UserInfo!="")throw new InvalidDataException();
                    string source=uri.Host=="github.com"?"GitHub":uri.Host=="f-droid.org"?"F-Droid":uri.Host=="www.apkmirror.com"?"APKMirror":null;
                    if(source==null)throw new InvalidDataException();
                    yield return new StoreEntry{image=a.Length==11?Convert.FromBase64String(a[10]):null,Name=a[0],Version=a[1],Package=a[2],Url=a[3],Hash=a[4],Description=Local(lang,a[5],a[6],a[7]),Source=source,Code=long.Parse(a[8]),Category=int.Parse(a[9])};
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
                if(file==entry.PathName){entry.Verify(file);return;}
            throw new InvalidDataException();
        }
        string PathName {get{return Path.Combine(root,Hash,Name+"-"+Version+".apk");}}
        internal string Cached {get{return File.Exists(PathName)?PathName:null;}}
        void Verify(string file){
            Check(file,Hash);
            var info=ApkLabel.Inspect(file,false);
            ValidatePublisher(info);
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
