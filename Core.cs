global using System.IO;
global using System.IO.Compression;
global using System.Diagnostics;
global using System.Text.Json;
global using System.Security.Cryptography;
global using System.Text.RegularExpressions;
using System.Net.Http;
using System.Reflection;
using Microsoft.Win32;

record Mod(string Id,string Name,string Note,string Version,bool Base,string[] Packs,string Hash,string Url,
    string Description="",string Usage="",string Tip="");
record Catalog(int Revision,string Game,string Toc,Mod[] Mods);
record Update(string Version,string Hash,string Url);
record Prefs(string Game="");
static class Core {
    public const string Version="0.1.4";
    public const string BaseHint="可在官方 QQ 群下载「行光的 BaseMod 一键安装包」，一次安装 UE4SS 和 BaseMod。";
    public static readonly string Local=Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
    public static string Home=Path.Combine(Local,"FangtangWorkshop");
    public static string Saves=Path.Combine(Local,"GCMC","Saved","SaveGames");
    public static string Backups=>Path.Combine(Home,"Backups");
    public static string Cache=>Path.Combine(Home,"Cache");
    public static string Config=>Path.Combine(Home,"settings.json");
    public static string Hash(string path){using var f=File.OpenRead(path);return Convert.ToHexString(SHA256.HashData(f));}
    public static bool Match(string path,string hash)=>File.Exists(path)&&Hash(path).Equals(hash,StringComparison.OrdinalIgnoreCase);
    public static void Write(string file,byte[] data){
        Directory.CreateDirectory(Path.GetDirectoryName(file)!);
        var tmp=file+"."+Guid.NewGuid()+".tmp";
        try{File.WriteAllBytes(tmp,data);File.Move(tmp,file,true);}finally{File.Delete(tmp);}
    }
    public static T? Read<T>(string path){try{return JsonSerializer.Deserialize<T>(File.ReadAllBytes(path));}catch{return default;}}
    public static byte[] Resource(string name){
        var a=Assembly.GetExecutingAssembly();
        using var s=a.GetManifestResourceStream(a.GetManifestResourceNames().Single(x=>x.EndsWith("."+name)))!;
        using var b=new MemoryStream();s.CopyTo(b);return b.ToArray();
    }
    public static Catalog Builtin=>JsonSerializer.Deserialize<Catalog>(Resource("catalog.json"))!;
    static readonly HttpClient http=new(){Timeout=TimeSpan.FromMinutes(4)};
    static async Task<byte[]> Get(string url,int limit,IProgress<string>? progress=null){
        using var timeout=new CancellationTokenSource(TimeSpan.FromSeconds(progress==null?12:240));
        var ct=timeout.Token;
        using var resp=await http.GetAsync(url,HttpCompletionOption.ResponseHeadersRead,ct);
        resp.EnsureSuccessStatusCode();
        var total=resp.Content.Headers.ContentLength;
        using var src=await resp.Content.ReadAsStreamAsync(ct);using var b=new MemoryStream();
        byte[] buf=new byte[131072];int n;
        while((n=await src.ReadAsync(buf,ct))!=0){
            if(b.Length+n>limit)throw new IOException("下载内容超出限制");
            b.Write(buf,0,n);
            progress?.Report(total>0?$"下载中  {100*b.Length/total}%":$"下载中  {b.Length/1024} KB");
        }
        return b.ToArray();
    }
    static T Signed<T>(byte[] data,byte[] signature){
        using var ec=ECDsa.Create();
        ec.ImportSubjectPublicKeyInfo(Resource("public.key"),out _);
        if(!ec.VerifyData(data,Convert.FromBase64String(System.Text.Encoding.UTF8.GetString(signature)),HashAlgorithmName.SHA256))
            throw new IOException("更新索引签名无效");
        return JsonSerializer.Deserialize<T>(data)!;
    }
    public static async Task<T> Fetch<T>(string repo,string name){
        var url="https://raw.githubusercontent.com/ashdsd/"+repo+"/main/"+name;
        var a=Get(url,1048576);var b=Get(url+".sig",1024);
        await Task.WhenAll(a,b);
        var item=Signed<T>(a.Result,b.Result);
        if(item is Catalog incoming && incoming.Revision<Cached().Revision)return item;
        Write(Path.Combine(Cache,name),a.Result);Write(Path.Combine(Cache,name+".sig"),b.Result);
        return item;
    }
    public static Catalog Cached(){
        var p=Path.Combine(Cache,"catalog.json");
        try{
            var cached=Signed<Catalog>(File.ReadAllBytes(p),File.ReadAllBytes(p+".sig"));
            return cached.Revision>=Builtin.Revision?cached:Builtin;
        }catch{return Builtin;}
    }
    public static async Task<string> Download(string url,string hash,string ext,IProgress<string> progress){
        if(!Regex.IsMatch(hash,"^[0-9a-fA-F]{64}$")||!url.StartsWith("https://github.com/ashdsd/Fangtang-")) throw new IOException("无效发布源");
        var path=Path.Combine(Cache,hash+ext);
        if(Match(path,hash))return path;
        for(int attempt=0;;attempt++){
            try{
                var data=await Get(url,180*1024*1024,progress);
                if(!Convert.ToHexString(SHA256.HashData(data)).Equals(hash,StringComparison.OrdinalIgnoreCase))throw new IOException("下载校验失败");
                Write(path,data);return path;
            }catch(HttpRequestException) when(attempt==0){await Task.Delay(600);}
        }
    }
    public static bool Running()=>Process.GetProcesses().Any(p=>p.ProcessName.StartsWith("GCMC",StringComparison.OrdinalIgnoreCase));
    public static void Idle(){if(Running())throw new IOException("请退出游戏，等待 Steam 云同步完成后重试。");}
    public static bool Game(string path)=>Path.IsPathFullyQualified(path)&&File.Exists(Path.Combine(path,"GCMC.exe"))&&Directory.Exists(Path.Combine(path,"GCMC","Content","Paks"));
    public static string Detect(){
        var steam=Registry.GetValue(@"HKEY_CURRENT_USER\Software\Valve\Steam","SteamPath",null) as string;
        List<string> libs=new();
        if(steam!=null){
            libs.Add(steam);
            var f=Path.Combine(steam,"steamapps","libraryfolders.vdf");
            if(File.Exists(f))foreach(Match m in Regex.Matches(File.ReadAllText(f),"\"path\"\\s+\"([^\"]+)\""))libs.Add(m.Groups[1].Value.Replace(@"\\",@"\"));
        }
        foreach(var drive in DriveInfo.GetDrives().Where(x=>x.DriveType==DriveType.Fixed))libs.AddRange([""+drive+"Steam",""+drive+"SteamLibrary"]);
        return libs.Select(l=>Path.Combine(l,"steamapps","common","Abyssal Lapidary")).FirstOrDefault(Game)??"";
    }
    public static string Under(string root,string relative){
        var path=Path.GetFullPath(root);
        foreach(var s in relative.Replace('\\','/').Split('/')){
            if(s.Length==0||s is "." or ".."||s.EndsWith('.')||s.EndsWith(' ')||s.IndexOfAny(Path.GetInvalidFileNameChars())>=0) throw new IOException("文件路径无效");
            path=Path.Combine(path,s);
            if((File.Exists(path)||Directory.Exists(path))&&File.GetAttributes(path).HasFlag(FileAttributes.ReparsePoint))throw new IOException("拒绝访问链接 "+path);
        }
        return path;
    }
    public static void Open(string path)=>Process.Start(new ProcessStartInfo(path){UseShellExecute=true});
    public static string Snapshot(string label){
        Idle();
        if(!Directory.Exists(Saves)||!Directory.EnumerateFileSystemEntries(Saves).Any())throw new IOException("未发现存档");
        Directory.CreateDirectory(Backups);
        var dst=Path.Combine(Backups,DateTime.Now.ToString("yyyyMMdd-HHmmss-fff")+" "+label+".zip");
        var tmp=dst+".part";
        try{
            using(var zip=ZipFile.Open(tmp,ZipArchiveMode.Create)){
                void Walk(string src){
                    foreach(var f in Directory.EnumerateFileSystemEntries(src)){
                        var attr=File.GetAttributes(f);
                        if(attr.HasFlag(FileAttributes.ReparsePoint))throw new IOException("存档中包含链接");
                        if(Directory.Exists(f))Walk(f);
                        else zip.CreateEntryFromFile(f,Path.GetRelativePath(Saves,f).Replace('\\','/'),CompressionLevel.Fastest);
                    }
                }
                Walk(Saves);
            }
            Idle();File.Move(tmp,dst);return dst;
        }finally{File.Delete(tmp);}
    }
    public static void Restore(string path){
        Idle();var temp=Saves+".import-"+Guid.NewGuid();
        Directory.CreateDirectory(temp);
        try{
            using(var zip=ZipFile.OpenRead(path)){
                long left=8L<<30;
                if(zip.Entries.Count>100000)throw new IOException("备份文件数量过多");
                foreach(var e in zip.Entries){
                    if(e.Name.Length==0)continue;
                    if((left-=e.Length)<0)throw new IOException("备份过大");
                    var f=Under(temp,e.FullName);Directory.CreateDirectory(Path.GetDirectoryName(f)!);e.ExtractToFile(f);
                }
            }
            if(!Directory.EnumerateDirectories(temp).Any(x=>File.Exists(Path.Combine(x,"Slot.sav"))&&File.Exists(Path.Combine(x,"Level.sav"))))throw new IOException("未找到完整的游戏存档，请选择工坊备份。");
            if(Directory.Exists(Saves)&&Directory.EnumerateFileSystemEntries(Saves).Any())Snapshot("恢复前");
            Idle();
            var prev=Saves+".previous-"+Guid.NewGuid();
            if(Directory.Exists(Saves))Directory.Move(Saves,prev);
            try{Directory.Move(temp,Saves);}catch{if(Directory.Exists(prev))Directory.Move(prev,Saves);throw;}
            if(Directory.Exists(prev))Directory.Delete(prev,true);
        }finally{if(Directory.Exists(temp))Directory.Delete(temp,true);}
    }
}
