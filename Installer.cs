using System.Runtime.InteropServices;
using static Core;

record Installed(string Version,Dictionary<string,string> Files);
record Status(string? Version,bool Broken=false,bool Paused=false){
    public string Action(Mod m)=>Paused?"启用":Version==null?"安装":Broken?"修复":System.Version.TryParse(Version,out var v)&&v<new System.Version(m.Version)?"更新":"已安装";
}
class Installer(string root,Catalog catalog,string dll){
    const string UE="GCMC/Binaries/Win64/ue4ss/";
    const string Pak="GCMC/Content/Paks/~mods/";
    static string Folder(Mod m)=>UE+"BaseMod/BaseMods/"+m.Id+"/";
    string FileAt(string name)=>Under(root,name);
    string Record(Mod m)=>Path.Combine(Home,"Installed",Convert.ToHexString(SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(Path.GetFullPath(root).ToUpperInvariant())))[..12],m.Id+".json");
    public bool Found=>Game(root);
    public bool Compatible=>Found&&Match(FileAt("GCMC/Content/Paks/GCMC-Windows.utoc"),catalog.Toc);
    public bool Loader=>Found&&File.Exists(FileAt(UE+"UE4SS.dll"));
    public bool Base{
        get{
            if(!Loader||!File.Exists(FileAt(UE+"Mods/BaseMod/Scripts/main.lua")))return false;
            var txt=FileAt(UE+"Mods/mods.txt");
            return File.Exists(FileAt(UE+"Mods/BaseMod/enabled.txt"))||(File.Exists(txt)&&Regex.IsMatch(File.ReadAllText(txt),@"(?im)^\s*BaseMod\s*:\s*1\b"));
        }
    }
    static IEnumerable<string> Packs(Mod m)=>m.Packs.SelectMany(p=>new[]{"pak","ucas","utoc"}.Select(e=>Pak+p+"."+e));
    static bool Allowed(Mod m,string rel){
        if(Packs(m).Contains(rel))return true;
        if(!m.Base||!rel.StartsWith(Folder(m),StringComparison.Ordinal))return false;
        var tail=rel[Folder(m).Length..];
        return tail is "mod.json" or "LICENSE"||Regex.IsMatch(tail,@"^Scripts/[\w./-]+\.lua$");
    }
    public Status Check(Mod m){
        if(!Found)return new(null);
        var meta=FileAt(Folder(m)+"mod.json");
        var record=Read<Installed>(Record(m));
        var any=Packs(m).Any(x=>File.Exists(FileAt(x)));
        if(!File.Exists(meta)&&!any&&!File.Exists(FileAt(Folder(m)+"Scripts/main.lua"))){
            var saved=Read<Installed>(Record(m)+".paused");
            return saved==null?new(null):new(saved.Version,false,true);
        }
        string? version=null;
        if(m.Base&&File.Exists(meta)){
            try{version=JsonDocument.Parse(File.ReadAllText(meta)).RootElement.GetProperty("version").GetString();}catch{}
        }else if(!m.Base){
            string[] known=["4ef47831691341cab2c990d69c61f94522f54d89839d12cec304fff2f46a860b","5c49fc14fec879fc6b66cf3d569ddff4b54792f35eac020c5493123e21ade8b4","b67f208ab9bc6cb00046a24d83e614aa9714902c6169657b67ce890a0d5d9258"];
            version=record?.Version??(m.Id=="FangtangMaodieCat"&&Packs(m).Count()==3&&Packs(m).Zip(known).All(x=>Match(FileAt(x.First),x.Second))?"1.0.1":"手动安装");
        }
        bool damaged=version==null||Packs(m).Any(x=>!File.Exists(FileAt(x)))||m.Base&&!File.Exists(FileAt(Folder(m)+"Scripts/main.lua"));
        if(record!=null&&record.Version==version)damaged|=record.Files.Any(x=>!Allowed(m,x.Key)||!Match(FileAt(x.Key),x.Value));
        return new(version??"未知版本",damaged);
    }
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    delegate nint Decode(byte[] input,nint size,[Out] byte[] output,nint length,int safe,int crc,int verbose,nint basePtr,nint limit,nint cb,nint context,nint mem,nint memSize,int phase);
    public const string OodleHash="CBA19529D0A3B5EC9C630E95652AF01E123AE29A34A8A5F7507F5BCF23D9E82B";
    static string Digest(byte[] bytes)=>Convert.ToHexString(SHA256.HashData(bytes)).ToLowerInvariant();
    byte[] Generate(string name,JsonElement spec){
        var existing=FileAt(Pak+name);
        var destHash=spec[5].GetString()!;
        if(Match(existing,destHash))return File.ReadAllBytes(existing);
        if(!File.Exists(dll)||!Path.IsPathFullyQualified(dll))throw new IOException("数字仓首次生成需要本地 Oodle 库。请到设置中选择可信的 64 位 DLL。");
        var handle=NativeLibrary.Load(dll);
        try{
            var decode=Marshal.GetDelegateForFunctionPointer<Decode>(NativeLibrary.GetExport(handle,"OodleLZ_Decompress"));
            using var source=File.OpenRead(FileAt("GCMC/Content/Paks/GCMC-Windows.ucas"));
            using var decoded=new MemoryStream();
            foreach(var block in spec[0].EnumerateArray()){
                source.Position=block[0].GetInt64();
                var bytes=new byte[block[1].GetInt32()];source.ReadExactly(bytes);
                // Extra room for the decoder's documented output padding.
                int count=block[2].GetInt32();
                var raw=new byte[count+256];
                if(decode(bytes,bytes.Length,raw,count,1,0,0,0,0,0,0,0,0,3)!=count)throw new IOException("本地资源解压失败");
                decoded.Write(raw,0,count);
            }
            var data=decoded.ToArray().AsSpan(spec[1].GetInt32(),spec[2].GetInt32()).ToArray();
            if(Digest(data)!=spec[3].GetString())throw new IOException("游戏资源版本不匹配");
            using var output=new MemoryStream();
            foreach(var op in spec[4].EnumerateArray()){
                if(op.ValueKind==JsonValueKind.String)output.Write(Convert.FromHexString(op.GetString()!));
                else output.Write(data,op[0].GetInt32(),op[1].GetInt32());
            }
            var result=output.ToArray();
            if(Digest(result)!=destHash)throw new IOException("生成资源校验失败");
            return result;
        }finally{NativeLibrary.Free(handle);}
    }
    Dictionary<string,byte[]> Extract(Mod m,string path){
        if(!Match(path,m.Hash))throw new IOException("文件与发布索引不匹配");
        using var z=ZipFile.OpenRead(path);
        Dictionary<string,byte[]> files=new(StringComparer.OrdinalIgnoreCase);
        foreach(var e in z.Entries){
            if(e.Length>64*1024*1024)throw new IOException("文件过大");
            if(e.Name=="changes.json"&&m.Id=="FangtangMeteorArtifact"){
                using var input=e.Open();using var recipe=JsonDocument.Parse(input);
                foreach(var j in recipe.RootElement.EnumerateObject()){
                    if(!Allowed(m,Pak+j.Name))throw new IOException("未知资源");
                    files.Add(Pak+j.Name,Generate(j.Name,j.Value));
                }
            }
            var at=e.FullName.IndexOf("GCMC/",StringComparison.Ordinal);
            if(at<0||e.Name==""||e.Name==".gitkeep")continue;
            var rel=e.FullName[at..];
            if(!Allowed(m,rel))throw new IOException("未授权路径 "+rel);
            FileAt(rel);
            using var buffer=new MemoryStream();using var s=e.Open();
            s.CopyTo(buffer);files.Add(rel,buffer.ToArray());
        }
        if(Packs(m).Any(x=>!files.ContainsKey(x))||m.Base&&(!files.ContainsKey(Folder(m)+"Scripts/main.lua")||
           JsonDocument.Parse(files[Folder(m)+"mod.json"]).RootElement.GetProperty("version").GetString()!=m.Version))
           throw new IOException("安装包不完整或版本不匹配");
        return files;
    }
    public void Apply(Mod m,string? archive,bool backup=true,bool pause=false,bool resume=false){
        Idle();
        if(!Found)throw new IOException("请先定位游戏目录");
        if((archive!=null||resume)&&(!Compatible||m.Base&&!Base))throw new IOException("请检查游戏版本及 BaseMod 安装状态");
        var files=archive==null?new Dictionary<string,byte[]>():Extract(m,archive);
        var rec=Record(m);
        var old=Read<Installed>(rec);
        string paused=rec+".paused",store=rec+".payload";
        if(resume){
            var saved=Read<Installed>(paused)??throw new IOException("未找到停用记录");
            foreach(var (key,hash) in saved.Files){
                if(!Allowed(m,key)||File.Exists(FileAt(key))||!Match(Under(store,key),hash))throw new IOException("停用文件冲突或已损坏");
                files.Add(key,File.ReadAllBytes(Under(store,key)));
            }
        }
        if(!resume&&!pause&&archive==null&&Check(m).Paused){
            File.Move(paused,paused+"."+Guid.NewGuid()+".removed");
            return;
        }
        if(pause&&(File.Exists(paused)||Check(m).Version==null))throw new IOException("无法停用，已有待恢复记录或模组不存在");
        var owned=old?.Files.Keys.Where(x=>Allowed(m,x)).ToList()??new List<string>();
        if(old==null){
            // Adopt only paths shipped for this mod. Never enumerate or erase its user directory.
            owned.AddRange(Packs(m));
            if(m.Base){
                owned.Add(Folder(m)+"mod.json");owned.Add(Folder(m)+"LICENSE");
                foreach(var path in Known.Paths.GetValueOrDefault(m.Id,[]))owned.Add(Folder(m)+path);
            }
        }
        var changes=owned.Concat(files.Keys).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
        var dir=Path.Combine(Home,"Rollback",DateTime.Now.ToString("yyyyMMdd-HHmmss-fff")+"-"+m.Id+"-"+Guid.NewGuid().ToString("N")[..6]);
        Directory.CreateDirectory(dir);
        foreach(var rel in changes){
            var f=FileAt(rel);var dest=Under(dir,rel);
            if(!File.Exists(f))continue;
            Directory.CreateDirectory(Path.GetDirectoryName(dest)!);File.Copy(f,dest);
        }
        if(backup&&Directory.Exists(Saves)&&Directory.EnumerateFileSystemEntries(Saves).Any())Snapshot(m.Name+"变更前");
        Idle();
        if(pause){
            Dictionary<string,string> hashes=new();
            foreach(var rel in changes){
                var src=Under(dir,rel);
                if(!File.Exists(src))continue;
                Write(Under(store,rel),File.ReadAllBytes(src));
                hashes.Add(rel,Hash(src));
            }
            Write(paused,JsonSerializer.SerializeToUtf8Bytes(new Installed(Check(m).Version!,hashes)));
        }
        var done=new Stack<string>();
        try{
            foreach(var rel in changes){
                var f=FileAt(rel);
                if(!files.ContainsKey(rel)&&!File.Exists(f))continue;
                if(files.TryGetValue(rel,out var bytes)){
                    Write(f,bytes);done.Push(rel);
                    if(!Match(f,Digest(bytes)))throw new IOException("写入校验失败");
                }else {File.Delete(f);done.Push(rel);}
            }
            if(resume)File.Delete(paused);
            else if(pause)return;
            else if(archive==null)File.Delete(rec);
            else Write(rec,JsonSerializer.SerializeToUtf8Bytes(new Installed(m.Version,files.ToDictionary(x=>x.Key,x=>Digest(x.Value)))));
        }catch(Exception ex){
            var failed=false;
            if(pause)File.Delete(paused);
            foreach(var rel in done){
                try{
                    var src=Under(dir,rel);var f=FileAt(rel);
                    if(File.Exists(src))Write(f,File.ReadAllBytes(src));else File.Delete(f);
                }catch{failed=true;}
            }
            throw new IOException((failed?"回滚不完整，备份位于 "+dir:"安装变更已回滚")+"。"+ex.Message);
        }
    }
}
