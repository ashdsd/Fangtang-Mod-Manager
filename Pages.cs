using System.Windows;
using System.Windows.Controls;
using Microsoft.Win32;
using static Core;

partial class Workshop{
    readonly HashSet<string> expanded=new();

    static UIElement Intro(Mod m){
        var content=new StackPanel();
        foreach(var (title,body) in new[]{("功能介绍",m.Description),("如何使用",m.Usage),("注意事项",m.Tip)}){
            if(string.IsNullOrWhiteSpace(body))continue;
            var heading=Text(title,13,Blue,true);
            heading.Margin=new Thickness(0,content.Children.Count==0?0:10,0,2);
            content.Children.Add(heading);
            var paragraph=Text(body,14,Ink);
            paragraph.LineHeight=23;
            content.Children.Add(paragraph);
        }
        var box=Card(content,"#F5F8FE",15);
        box.Margin=new Thickness(0,12,0,0);
        return box;
    }
    void Mods(Installer env){
        var items=cat.Mods.Select(m=>(m,s:env.Check(m))).ToArray();
        var updates=items.Where(x=>x.s.Action(x.m)=="更新").Select(x=>x.m).ToArray();
        var installed=items.Count(x=>x.s.Version!=null);
        var all=Btn("全部更新",()=>Change(updates),true);
        all.IsEnabled=updates.Length>0&&env.Compatible&&(!updates.Any(m=>m.Base)||env.Base);
        if(page==0){
            var welcome=new StackPanel();
            welcome.Children.Add(Text("地渊珠宝匠",24,White,true));
            var status=(!env.Found?"待定位":env.Compatible?"游戏 "+cat.Game:"未识别版本")+(env.Base?"    /    BaseMod 已就绪":"");
            welcome.Children.Add(Text(status,14,"#E2EDFF"));
            var banner=Card(Split(welcome,Btn("管理模组",()=>Go(1))),Blue,25);
            body.Children.Add(banner);
            var stats=new System.Windows.Controls.Primitives.UniformGrid{Columns=3,Margin=new Thickness(0,4,-12,8)};
            foreach(var item in new[]{("已安装",installed,1),("可更新",updates.Length,1),("存档备份",Directory.Exists(Backups)?Directory.GetFiles(Backups,"*.zip").Length:0,2)}){
                var card=Card(Split(Label(item.Item2.ToString(),item.Item1,26),Glyph("\uE76C",Grey,14)));
                card.Margin=new Thickness(0,0,12,8);card.Cursor=System.Windows.Input.Cursors.Hand;
                card.MouseLeftButtonUp+=(_,_)=>Go(item.Item3);stats.Children.Add(card);
            }
            body.Children.Add(stats);
            body.Children.Add(Card(Split(Label("存档保护","备份原版存档、数字仓、交易所和重塑炉数据。"),Btn("立即备份",Backup,true))));
            body.Children.Add(Card(Split(Label("模组更新",updates.Length==0?"已识别的模组暂无新版本":string.Join("、",updates.Select(m=>m.Name))),all)));
            body.Children.Add(Card(Split(Label("游戏目录",prefs.Game.Length>0?prefs.Game:"未设置"),Btn("更改",PickGame))));
            return;
        }
        var tabs=Row();
        var filters=new[]{$"全部 {items.Length}",$"已安装 {installed}",$"可更新 {updates.Length}",$"未安装 {items.Length-installed}"};
        for(int i=0;i<4;i++){
            int idx=i;var b=Btn(filters[i],()=>{filter=idx;Render();},filter==i);b.Padding=new Thickness(10,8,10,8);
            b.Margin=new Thickness(0,0,5,0);tabs.Children.Add(b);
        }
        var top=Split(tabs,Btn("导入 ZIP",ImportMod),all);top.Margin=new Thickness(0,0,0,15);body.Children.Add(top);
        int count=0;
        foreach(var (m,s) in items){
            var action=s.Action(m);
            if(filter==1&&s.Version==null||filter==2&&action!="更新"||filter==3&&s.Version!=null)continue;
            count++;
            var name=Row();
            name.Children.Add(Text(m.Name,16,Ink,true));
            name.Children.Add(Text("    "+(s.Version==null?"v"+m.Version:action=="更新"?s.Version+" → "+m.Version:s.Version),13,Grey));
            var info=new StackPanel{Margin=new Thickness(0,0,12,0)};
            info.Children.Add(name);info.Children.Add(Text(m.Note,13,Grey));
            var note=(m.Base?"依赖 BaseMod":"独立安装")+(s.Paused?"   ·   已停用":s.Broken?"   ·   文件不完整或已修改":s.Version!=null?"   ·   已安装":"");
            var strip=Row();
            var intro=Intro(m);
            var toggle=Btn("",()=>{});
            toggle.Background=ColorOf(Light);toggle.Foreground=ColorOf(Blue);
            toggle.FontSize=12;toggle.Padding=new Thickness(9,4,9,4);
            toggle.Margin=new Thickness(0,3,12,0);
            void Expand(bool show){
                toggle.Content=show?"收起简介":"查看简介";
                intro.Visibility=show?Visibility.Visible:Visibility.Collapsed;
                if(show)expanded.Add(m.Id);else expanded.Remove(m.Id);
            }
            Expand(expanded.Contains(m.Id));
            toggle.Click+=(_,_)=>Expand(!expanded.Contains(m.Id));
            if(!string.IsNullOrWhiteSpace(m.Description))strip.Children.Add(toggle);
            strip.Children.Add(Text(note,12,s.Broken?Amber:s.Version!=null?Green:Grey));
            info.Children.Add(strip);
            var controls=new List<UIElement>();
            if(s.Version!=null)controls.Add(Btn("卸载",()=>Change([m],true)));
            if(s.Version!=null&&!s.Paused&&!s.Broken)controls.Add(Btn("停用",()=>Toggle(m,false)));
            var install=Btn(action=="已安装"?"重新安装":action,()=>{if(s.Paused)Toggle(m,true);else Change([m]);},action!="已安装");
            install.IsEnabled=env.Compatible&&(!m.Base||env.Base);
            if(m.Base&&env.Found&&!env.Base){
                ToolTipService.SetShowOnDisabled(install,true);
                install.ToolTip=env.MissingBase+"。"+BaseHint;
            }
            controls.Add(install);
            var panel=new StackPanel();
            panel.Children.Add(Split(info,controls.ToArray()));
            panel.Children.Add(intro);
            body.Children.Add(Card(panel));
        }
        if(count==0)body.Children.Add(Card(Label("暂无符合条件的模组","可切换到「全部」查看完整列表。")));
    }
    void Toggle(Mod m,bool on){
        var env=Env;
        var title=(on?"启用":"停用")+m.Name;
        if(!on&&!Ask(title+"？\n程序会备份存档，将模组文件保存在工坊本地目录。停用涉及存档的模组后，请勿加载依赖它的进度。"))return;
        Job(title,async progress=>{
            Idle();
            string? archive=null;
            if(on&&env.NeedsArchive(m)){
                if(!env.Compatible)throw new IOException("游戏版本未适配，已保留停用副本");
                progress.Report("停用版本或来源已变化，正在验证当前安装包");
                archive=await Download(m.Url,m.Hash,".zip",progress);
            }
            env.Apply(m,archive,true,!on,on);
        });
    }
    void Change(Mod[] mods,bool remove=false,string? local=null){
        if(mods.Length==0)return;
        var env=Env;
        var title=(remove?"卸载":"安装或更新")+string.Join("、",mods.Select(x=>x.Name));
        if(local!=null&&env.Check(mods[0]).Paused){MessageBox.Show("请先启用该模组。");return;}
        if(remove||mods.Length>1||mods.Any(x=>env.Check(x).Version!=null)){
            var caution=mods.Any(m=>m.Id=="FangtangMeteorArtifact")&&remove?"\n卸载前请取空磁盘，处理所有陨石设备。残留物品可能使存档无法使用。":"";
            if(!Ask(title+"？\n将自动备份已有存档和涉及的模组文件，请先退出游戏并等待云同步结束。"+caution))return;
        }
        Job(title,async p=>{
            Idle();var results=new List<string>();bool backup=true;
            foreach(var m in mods){
                try{
                    p.Report("正在处理 "+m.Name);
                    string? archive=remove?null:local??await Download(m.Url,m.Hash,".zip",p);
                    p.Report("校验并写入 "+m.Name);
                    env.Apply(m,archive,backup);backup=false;
                    if(local!=null)Write(Path.Combine(Cache,m.Hash+".zip"),File.ReadAllBytes(local));
                }catch(Exception ex){results.Add(m.Name+" · "+ex.Message);}
            }
            if(results.Count>0)throw new IOException(string.Join("\n",results));
        });
    }
    void ImportMod(){
        var pick=new OpenFileDialog{Filter="方糖模组 (*.zip)|*.zip"};
        if(pick.ShowDialog()!=true)return;
        var m=cat.Mods.FirstOrDefault(x=>Match(pick.FileName,x.Hash));
        if(m==null){MessageBox.Show("该压缩包与当前发布索引不匹配。请检查更新或使用本版官方包。");return;}
        Change([m],false,pick.FileName);
    }
    void Backup()=>Job("备份存档",_=>{Snapshot("手动");return Task.CompletedTask;});
    void RestoreFile(string p){
        if(!Ask("恢复整套存档将替换当前所有角色及关联模组数据。工坊会先备份现有存档。\n请确认游戏已退出、Steam 已同步，且备份来自可信来源。\n\n"+Path.GetFileName(p)))return;
        Job("恢复存档",_=>{Restore(p);return Task.CompletedTask;});
    }
    void SavePage(){
        Directory.CreateDirectory(Backups);
        var folders=Directory.Exists(Saves)?Directory.GetDirectories(Saves).Where(x=>File.Exists(Path.Combine(x,"Slot.sav"))).ToArray():[];
        var manual=folders.Where(x=>!Regex.IsMatch(x,@"(AUTO|DAILY)SAVE\d+$")).Select(Path.GetFileName);
        var title=folders.Length==0?"未发现本机存档":"当前存档   ·   "+string.Join("、",manual);
        var summary=folders.Length==0?"可从已有备份恢复。":$"共 {folders.Length} 个槽位，包含自动与每日存档";
        body.Children.Add(Card(Split(Label(title,summary),Btn("导入恢复",()=>{
            var dlg=new OpenFileDialog{Filter="工坊备份 (*.zip)|*.zip"};
            if(dlg.ShowDialog()==true)RestoreFile(dlg.FileName);
        }),Btn("立即备份",Backup,true)),Light));
        body.Children.Add(Text("每份备份包含整个 SaveGames 目录。操作前请退出游戏，并等待 Steam 完成云同步。",13,Grey));
        if(folders.Length>0){
            var slots=new StackPanel();
            foreach(var folder in folders.OrderByDescending(x=>File.GetLastWriteTime(Path.Combine(x,"Slot.sav")))){
                var id=Path.GetFileName(folder);
                var slot=Regex.IsMatch(id,@"AUTOSAVE\d+$")?"自动":Regex.IsMatch(id,@"DAILYSAVE\d+$")?"每日":"手动";
                slots.Children.Add(Split(Text(id,13),Text(slot+"    "+File.GetLastWriteTime(Path.Combine(folder,"Slot.sav")).ToString("yyyy-MM-dd  HH:mm"),13,Grey)));
            }
            body.Children.Add(new Expander{Header="查看本机存档槽位",Content=Card(slots),Margin=new Thickness(0,10,0,0)});
        }
        var row=Split(Text("备份历史",18,Ink,true),Btn("备份目录",()=>Open(Backups)));
        row.Margin=new Thickness(0,16,0,14);body.Children.Add(row);
        var files=new DirectoryInfo(Backups).GetFiles("*.zip").OrderByDescending(x=>x.LastWriteTime).ToList();
        if(files.Count==0)body.Children.Add(Card(Label("还没有备份","创建首份备份后，可在这里导出或恢复。")));
        foreach(var f in files){
            var name=Path.GetFileNameWithoutExtension(f.Name);
            if(Regex.IsMatch(name,@"^\d{8}-\d{6}-\d{3} "))name=name[20..];
            body.Children.Add(Card(Split(Label(f.LastWriteTime.ToString("yyyy-MM-dd  HH:mm:ss"),$"{name}    ·    {f.Length/1048576d:F2} MB"),
                Btn("导出",()=>{
                    var save=new SaveFileDialog{FileName=f.Name,Filter="工坊备份|*.zip"};
                    if(save.ShowDialog()==true)File.Copy(f.FullName,save.FileName,true);
                }),Btn("移除",()=>{
                    if(!Ask("将此备份移入「已移除」文件夹？"))return;
                    var dir=Directory.CreateDirectory(Path.Combine(Backups,"已移除"));
                    File.Move(f.FullName,Path.Combine(dir.FullName,f.Name));Render();
                }),Btn("恢复",()=>RestoreFile(f.FullName),true))));
        }
    }
    void Persist(){Write(Config,JsonSerializer.SerializeToUtf8Bytes(prefs));Render();}
    void PickGame(){
        var pick=new OpenFolderDialog{Title="选择包含 GCMC.exe 的游戏根目录"};
        if(pick.ShowDialog()!=true)return;
        if(!Game(pick.FolderName)){MessageBox.Show("未找到 GCMC.exe 和 GCMC/Content/Paks，请检查路径。");return;}
        prefs=prefs with{Game=pick.FolderName};Persist();
    }
    void Settings(Installer env){
        body.Children.Add(Card(Split(Label("游戏目录",env.Found?prefs.Game:"尚未定位"),Btn("重新检测",()=>{var path=Detect();if(path!="")prefs=prefs with{Game=path};Persist();}),Btn("浏览",PickGame))));
        body.Children.Add(Card(Label("运行环境    ·    UE4SS "+(env.Loader?"已检测":"未检测")+"    /    BaseMod "+(env.Base?"已启用":"未启用"),
            env.Base?"前置模组已就绪。":BaseHint+"\n如已安装，请检查 Mods/BaseMod/Scripts/main.lua 和 Mods/mods.txt 中的 BaseMod 启用状态。")));
        body.Children.Add(Card(Split(Label("本地数据","缓存、安装记录、文件回滚副本和存档备份。"),Btn("打开目录",()=>{Directory.CreateDirectory(Home);Open(Home);}))));
        body.Children.Add(Card(Split(Label("方糖工坊  v"+Core.Version,"MIT 开源   ·   "+online),Btn("许可",()=>{var file=Path.Combine(Home,"NOTICES.txt");Write(file,Resource("NOTICES.txt"));Open(file);}),Btn("源代码",()=>Open(Repo)),Btn("模组发布页",()=>Open("https://github.com/ashdsd/Fangtang-Mods/releases")))));
    }
}
