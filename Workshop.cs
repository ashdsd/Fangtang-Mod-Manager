using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Markup;
using static Core;

partial class Workshop:Window{
    const string Blue="#305DDA",Ink="#192841",Grey="#61728B",Green="#087B65",Light="#EDF3FF",White="#FFFFFF",Amber="#AB5A10";
    static Brush ColorOf(string s)=>(Brush)new BrushConverter().ConvertFromString(s)!;
    static StackPanel Row()=>new(){Orientation=Orientation.Horizontal,VerticalAlignment=VerticalAlignment.Center};
    static TextBlock Text(string s,double size=14,string ink=Ink,bool bold=false)=>new(){
        Text=s,FontSize=size,Foreground=ColorOf(ink),FontWeight=bold?FontWeights.SemiBold:FontWeights.Normal,
        TextWrapping=TextWrapping.Wrap,VerticalAlignment=VerticalAlignment.Center,Margin=new Thickness(0,3,0,3)};
    static TextBlock Glyph(string s,string color,double size=18){
        var t=Text(s,size,color);t.FontFamily=new FontFamily("Segoe MDL2 Assets");t.Margin=new Thickness(0,0,12,0);return t;
    }
    static Border Card(UIElement child,string bg=White,double pad=17)=>new(){
        Child=child,CornerRadius=new CornerRadius(13),BorderThickness=new Thickness(1),
        BorderBrush=ColorOf(bg==White?"#E2E8F2":bg),Padding=new Thickness(pad),Background=ColorOf(bg),Margin=new Thickness(0,0,0,11)};
    static Button Btn(object caption,Action click,bool primary=false){
        var b=new Button{Content=caption,Padding=new Thickness(15,9,15,9),Margin=new Thickness(6,0,0,0),FontSize=14,
            Background=ColorOf(primary?Blue:"#F0F4FA"),Foreground=ColorOf(primary?White:Ink),Cursor=System.Windows.Input.Cursors.Hand};
        b.Click+=(_,_)=>click();return b;
    }
    static Grid Split(UIElement left,params UIElement[] actions){
        var grid=new Grid();var row=Row();
        grid.ColumnDefinitions.Add(new ColumnDefinition());grid.ColumnDefinitions.Add(new ColumnDefinition{Width=GridLength.Auto});
        grid.Children.Add(left);Grid.SetColumn(row,1);grid.Children.Add(row);
        foreach(var a in actions)row.Children.Add(a);
        return grid;
    }
    static StackPanel Label(string title,string info,int size=16){
        var p=new StackPanel{VerticalAlignment=VerticalAlignment.Center,Margin=new Thickness(0,0,10,0)};
        p.Children.Add(Text(title,size,Ink,true));if(info.Length>0)p.Children.Add(Text(info,13,Grey));return p;
    }
    readonly StackPanel nav=new(),body=new();
    readonly TextBlock footer=Text("正在检查更新…",13,Grey);
    readonly ScrollViewer scroll=new(){VerticalScrollBarVisibility=ScrollBarVisibility.Auto};
    readonly ProgressBar progress=new(){Height=3,IsIndeterminate=true,Visibility=Visibility.Hidden,Foreground=ColorOf(Blue)};
    readonly string[] titles=["首页","模组管理","存档管理","设置"];
    readonly string[] icons=["\uE80F","\uE74C","\uE8B7","\uE713"];
    Prefs prefs=Read<Prefs>(Config)??new();
    Catalog cat=Cached();
    Update? update;
    int page,filter;
    bool busy,refreshing;
    string online="正在检查更新";
    Installer Env=>new(prefs.Game,cat,prefs.Oodle);
    const string Repo="https://github.com/ashdsd/Fangtang-Mod-Manager";
    public Workshop(){
        Title="方糖工坊";Width=1080;Height=780;MinWidth=890;MinHeight=610;
        MaxHeight=SystemParameters.WorkArea.Height;
        WindowStartupLocation=WindowStartupLocation.CenterScreen;
        Background=ColorOf("#F5F7FC");FontFamily=new FontFamily("Microsoft YaHei UI");
        Resources.Add(typeof(Button),XamlReader.Parse("""
<Style xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation" TargetType="Button">
<Setter Property="Template"><Setter.Value><ControlTemplate TargetType="Button">
<Border x:Name="box" xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml" Background="{TemplateBinding Background}" Padding="{TemplateBinding Padding}" CornerRadius="8">
<ContentPresenter VerticalAlignment="Center" HorizontalAlignment="{TemplateBinding HorizontalContentAlignment}"/>
</Border>
<ControlTemplate.Triggers>
<Trigger Property="IsMouseOver" Value="True"><Setter TargetName="box" Property="Opacity" Value="0.78"/></Trigger>
<Trigger Property="IsPressed" Value="True"><Setter TargetName="box" Property="Opacity" Value="0.58"/></Trigger>
<Trigger Property="IsEnabled" Value="False"><Setter TargetName="box" Property="Opacity" Value="0.48"/></Trigger>
</ControlTemplate.Triggers></ControlTemplate></Setter.Value></Setter></Style>
"""));
        var area=new DockPanel{Background=Background};Content=area;
        var side=new DockPanel{Width=200,Background=ColorOf(White),LastChildFill=true};
        DockPanel.SetDock(side,Dock.Left);area.Children.Add(side);
        var bottom=Label("方糖工坊  "+Core.Version,"公开测试版",13);
        bottom.Margin=new Thickness(26,16,0,22);DockPanel.SetDock(bottom,Dock.Bottom);side.Children.Add(bottom);
        side.Children.Add(nav);
        var bar=new Border{Background=ColorOf(White),Padding=new Thickness(32,9,20,9),Child=footer};
        DockPanel.SetDock(bar,Dock.Bottom);area.Children.Add(bar);
        DockPanel.SetDock(progress,Dock.Bottom);area.Children.Add(progress);
        area.Children.Add(scroll);scroll.Content=body;body.Margin=new Thickness(32,28,32,24);
        if(!Game(prefs.Game))prefs=prefs with{Game=Detect()};
        var known=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),"Downloads","Output",".data","oodle-data-shared.dll");
        if(prefs.Oodle==""&&Match(known,Installer.OodleHash))prefs=prefs with{Oodle=known};
        Loaded+=(_,_)=>{Refresh();Render();};
        Closing+=(_,e)=>{if(busy){e.Cancel=true;footer.Text="操作进行中，请等待完成后再退出。";}};
    }
    void Go(int n){page=n;filter=0;scroll.ScrollToTop();Render();}
    void Render(){
        nav.Children.Clear();body.Children.Clear();
        var logo=Row();logo.Margin=new Thickness(23,29,0,30);
        logo.Children.Add(new Image{Source=new IconBitmapDecoder(new MemoryStream(Resource("workshop.ico")),BitmapCreateOptions.None,BitmapCacheOption.OnLoad).Frames.Last(),Width=35,Height=35,Margin=new Thickness(0,0,11,0)});
        logo.Children.Add(Text("方糖工坊",21,Ink,true));nav.Children.Add(logo);
        for(int i=0;i<titles.Length;i++){
            var idx=i;var color=page==i?Blue:Grey;var row=Row();
            row.Children.Add(Glyph(icons[i],color));row.Children.Add(Text(titles[i],15,color,page==i));
            var b=Btn(row,()=>Go(idx));b.Margin=new Thickness(14,2,14,3);b.Background=ColorOf(page==i?Light:White);
            b.HorizontalContentAlignment=HorizontalAlignment.Left;nav.Children.Add(b);
        }
        var head=Split(Text(titles[page],28,Ink,true),Btn(refreshing?"检查中…":"检查更新",Refresh));
        head.Margin=new Thickness(0,0,0,20);body.Children.Add(head);
        if(update!=null)body.Children.Add(Card(Split(Label("工坊 "+update.Version+" 可用","更新后自动重启"),Btn("立即更新",Upgrade,true)),Light));
        var env=Env;
        if(page==0||page==1){
            if(!env.Found)body.Children.Add(Card(Split(Label("未找到游戏","请选择包含 GCMC.exe 的游戏根目录。"),Btn("选择目录",PickGame)), "#FFF3E3"));
            else if(!env.Compatible)body.Children.Add(Card(Label("当前游戏版本尚未适配","索引适用于 "+cat.Game+"。安装已暂停，存档管理仍可用。"),"#FFF3E3"));
            else if(!env.Base)body.Children.Add(Card(Split(Label("请先安装 BaseMod","需先安装并启用 UE4SS 和 BaseMod。猫叫替换可独立安装。"),Btn("检测说明",()=>Go(3))),"#FFF3E3"));
            Mods(env);
        }else if(page==2)SavePage();else Settings(env);
    }
    async void Refresh(){
        if(refreshing||busy)return;
        refreshing=true;var mgr="工坊已是最新";
        try{
            var u=await Fetch<Update>("Fangtang-Mod-Manager","manager.json");
            update=new Version(u.Version)>new Version(Core.Version)?u:null;
            if(update!=null)mgr="工坊有更新";
        }catch{mgr="工坊版本检查失败";}
        try{
            var next=await Fetch<Catalog>("Fangtang-Mods","catalog.json");
            if(next.Revision>=cat.Revision)cat=next;
            online="模组索引已同步";
        }catch{online="离线索引";}
        refreshing=false;
        if(!busy){footer.Text=mgr+"    ·    "+online;Render();}
    }
    bool Ask(string msg)=>MessageBox.Show(this,msg,"方糖工坊",MessageBoxButton.YesNo,MessageBoxImage.Question,MessageBoxResult.No)==MessageBoxResult.Yes;
    async void Job(string title,Func<IProgress<string>,Task> action){
        if(busy)return;
        busy=true;body.IsEnabled=nav.IsEnabled=false;progress.Visibility=Visibility.Visible;footer.Text=title;
        var report=new Progress<string>(x=>{if(busy)footer.Text=x;});
        try{await Task.Run(()=>action(report));footer.Text=title+"完成";}
        catch(Exception e){footer.Text="操作未完成";MessageBox.Show(this,e.Message,Title,MessageBoxButton.OK,MessageBoxImage.Warning);}
        finally{busy=false;body.IsEnabled=nav.IsEnabled=true;progress.Visibility=Visibility.Hidden;Render();}
    }
    void Upgrade(){
        if(update is not {} next||!Ask("安装已签名索引中的工坊更新并重启？"))return;
        Job("更新工坊",async p=>{
            var exe=await Download(next.Url,next.Hash,".exe",p);
            var proc=new ProcessStartInfo(exe){UseShellExecute=false};
            proc.ArgumentList.Add("--replace");proc.ArgumentList.Add(Environment.ProcessId.ToString());proc.ArgumentList.Add(Environment.ProcessPath!);
            Process.Start(proc);Dispatcher.Invoke(()=>{busy=false;Close();});
        });
    }
}
