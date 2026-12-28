using static Core;
static class Checks {
    public static async Task Run(string game,string log){
        void Pass(string x)=>File.AppendAllText(log,x+"\n");
        var dir=Directory.CreateTempSubdirectory("WorkshopTest").FullName;
        Home=Path.Combine(dir,"Home");Saves=Path.Combine(dir,"SaveGames");
        var sandbox=Path.Combine(dir,"Game");
        void Require(bool ok){if(!ok)throw new Exception("断言失败");}
        try{
            var cat=await Fetch<Catalog>("Fangtang-Mods","catalog.json");
            Require(cat.Mods.Length==7);Pass("Signed catalog OK");
            Require(cat.Mods.All(m=>!string.IsNullOrWhiteSpace(m.Description)&&!string.IsNullOrWhiteSpace(m.Usage)));
            if(cat.Revision<Cached().Revision)cat=Cached();
            Require(JsonSerializer.Serialize(Cached())==JsonSerializer.Serialize(cat));
            Pass("Online and cached introductions OK");
            Write(Under(sandbox,"GCMC.exe"),[]);
            string basePath="GCMC/Binaries/Win64/ue4ss/";
            string pak="GCMC/Content/Paks/";
            Write(Under(sandbox,pak+"GCMC-Windows.utoc"),File.ReadAllBytes(Under(game,pak+"GCMC-Windows.utoc")));
            var install=new Installer(sandbox,cat);
            Require(install.Compatible&&!install.Base);
            void CheckHint(string missing){
                try{install.Apply(cat.Mods.First(m=>m.Base),"unused.zip");throw new Exception("Missing prerequisite accepted");}
                catch(IOException e){Require(e.Message.Contains(missing)&&e.Message.Contains("行光")&&e.Message.Contains("官方 QQ 群"));}
            }
            CheckHint("UE4SS");
            Write(Under(sandbox,basePath+"UE4SS.dll"),[]);
            CheckHint("BaseMod");
            Write(Under(sandbox,basePath+"Mods/BaseMod/Scripts/main.lua"),[]);
            CheckHint("BaseMod");
            Pass("Missing UE4SS / absent or disabled BaseMod hints OK");
            Write(Under(sandbox,basePath+"Mods/BaseMod/enabled.txt"),[]);
            Require(install.Base);
            var data=Under(sandbox,pak+"GCMC-Windows.ucas");
            using(var src=File.OpenRead(Under(game,pak+"GCMC-Windows.ucas")))
            using(var dst=File.Create(data)){
                foreach(var (offset,length) in new[]{(356632576,19287),(356651872,1394),(344016896,5170)}){
                    src.Position=dst.Position=offset;var bytes=new byte[length];src.ReadExactly(bytes);dst.Write(bytes);
                }
            }
            foreach(var m in cat.Mods){
                var zip=await Download(m.Url,m.Hash,".zip",new Progress<string>());
                if(m.Id=="FangtangMeteorArtifact"){
                    using(var file=File.OpenWrite(data)){file.Position=344016896;file.WriteByte(0);}
                    try{install.Apply(m,zip);throw new Exception("Accepted corrupt block");}catch(IOException){}
                    Require(install.Check(m).Version==null);
                    using(var file=File.OpenWrite(data)){file.Position=344016896;file.WriteByte(0x8c);}
                    Pass("Corrupt block rejected before installation OK");
                }
                install.Apply(m,zip);
                Require(install.Check(m).Action(m)=="已安装");
                var cfg=Under(sandbox,basePath+"BaseMod/BaseMods/"+m.Id+"/Saves/user.sav");
                Write(cfg,[7]);
                if(m.Base){
                    var script=Under(sandbox,basePath+"BaseMod/BaseMods/"+m.Id+"/Scripts/main.lua");
                    File.Delete(script);Require(install.Check(m).Broken);
                    install.Apply(m,zip);Require(!install.Check(m).Broken);
                    Write(Under(sandbox,basePath+"BaseMod/BaseMods/"+m.Id+"/mod.json"),"{\"version\":\"0.0.1\"}"u8.ToArray());
                    Require(install.Check(m).Action(m)=="更新");install.Apply(m,zip);
                }
                if(m.Id=="FangtangMeteorArtifact"){
                    foreach(var name in new[]{"Artifact","Collection"}){
                        string rel=pak+"~mods/FangtangMeteor"+name+"_P.ucas";
                        Require(File.ReadAllBytes(Under(sandbox,rel)).SequenceEqual(File.ReadAllBytes(Under(game,rel))));
                        Pass(name+" byte match OK");
                    }
                }
                install.Apply(m,null,true,true);Require(install.Check(m).Paused&&File.Exists(cfg));
                install.Apply(m,null,true,false,true);Require(install.Check(m).Action(m)=="已安装");
                if(m.Base){
                    var meta=Under(sandbox,basePath+"BaseMod/BaseMods/"+m.Id+"/mod.json");
                    var main=Under(sandbox,basePath+"BaseMod/BaseMods/"+m.Id+"/Scripts/main.lua");
                    var before=Hash(meta);
                    using(var locked=File.Open(main,FileMode.Open,FileAccess.Read,FileShare.Read)){
                        try{install.Apply(m,null);throw new Exception("locked file not detected");}catch(IOException){}
                    }
                    Require(Match(meta,before)&&File.Exists(main));
                }
                install.Apply(m,null);
                Require(install.Check(m).Version==null&&File.Exists(cfg));
                Pass(m.Name+" OK");
            }
            Write(Under(Saves,"Test/Slot.sav"),[1]);Write(Under(Saves,"Test/Level.sav"),[2]);
            Write(Under(Saves,"FangtangMeteor/slot_Test.sav"),[3]);
            var snap=Snapshot("测试");
            Write(Under(Saves,"Test/Level.sav"),[4]);Restore(snap);
            Require(File.ReadAllBytes(Under(Saves,"Test/Level.sav"))[0]==2&&Directory.GetFiles(Backups).Length==2);
            try{Under(Saves,"../escape");throw new Exception();}catch(IOException){}
            Pass("Save roundtrip and traversal guard OK");
        }catch(Exception e){Pass(e.ToString());throw;}
        finally{Directory.Delete(dir,true);}
    }
}
