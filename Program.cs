using System.Windows;
using static Core;
class Program{
    [STAThread] static int Main(string[] args){
        try{
            if(args.Length==4&&args[0]=="--check-offline"){
                Checks.Run(args[1],args[2],args[3]).GetAwaiter().GetResult();return 0;
            }
            if(args.Length==3&&args[0]=="--check"){
                Checks.Run(args[1],args[2]).GetAwaiter().GetResult();return 0;
            }
            if(args.Length==3&&args[0]=="--replace"){
                var path=Path.GetFullPath(args[2]);
                if(!path.EndsWith(".exe",StringComparison.OrdinalIgnoreCase)||!File.Exists(path)
                    ||FileVersionInfo.GetVersionInfo(path).ProductName!="FangtangWorkshop")return 2;
                try{if(!Process.GetProcessById(int.Parse(args[1])).WaitForExit(30000))return 2;}catch(ArgumentException){}
                File.Copy(Environment.ProcessPath!,path+".new",true);
                File.Replace(path+".new",path,path+".bak");
                Open(path);return 0;
            }
            if(args.Length==2&&args[0]=="--preview"){
                var a=new Application();var win=new Workshop();win.PreviewPages(args[1]);return 0;
            }
            using var guard=new Mutex(true,"Local\\FangtangWorkshop",out var first);
            if(!first){MessageBox.Show("方糖工坊已打开");return 0;}
            var app=new Application();
            app.DispatcherUnhandledException+=(_,e)=>{MessageBox.Show(e.Exception.Message,"方糖工坊");e.Handled=true;};
            return app.Run(new Workshop());
        }catch(Exception e){
            if(args.Length==0||args[0]!="--check"&&args[0]!="--check-offline"&&args[0]!="--preview")MessageBox.Show(e.Message,"方糖工坊");
            if(args.Length>1&&args[0]=="--preview")File.WriteAllText(args[1]+"/error.txt",e.ToString());return 1;
        }
    }
}
