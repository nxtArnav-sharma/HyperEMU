using System.Diagnostics;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using FilePath = System.IO.Path;

sealed partial class SetupWindow
{
    void Progress()
    {
        Reset();working=true;
        Middle(main,updating?"Updating HyperEmu":"Installing HyperEmu",344,29,White,true);
        Box(main,214,408,532,10,Aurora.Brush("#4FFFFFFF"),5);
        bar=Box(main,214,408,0,10,new LinearGradientBrush(Aurora.ColorOf("#CAA1FF"),Aurora.ColorOf("#FFDD8F"),0),5);
        detail=Label(main,"",214,433,16,White,455);
        percent=Label(main,"",669,433,16,Gold,77,true);percent.TextAlignment=TextAlignment.Right;
        cancel=ButtonAt(main,"Cancel",425,481,110,39,()=>{cancellation?.Cancel();cancel!.IsEnabled=false;},3);
    }
    void Report(int n,string text)
    {
        bar!.Width=532*n/100d;
        detail!.Text=text;percent!.Text=n+"%";cancel!.IsEnabled=n<90;
    }
    async void Start(bool custom)
    {
        if(working)return;
        if(!custom&&!updating){folder=Installation.Default;startup=false;}
        try
        {
            engine.Validate(folder);
            using var token=new CancellationTokenSource();cancellation=token;
            Progress();Report(0,"Preparing your installation");
            await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
            await engine.Install(folder,desktop,startup,Report,token.Token);
            Success();
        }
        catch(OperationCanceledException){Welcome();}
        catch(Exception e){Welcome();Error(e.Message,custom?Options:Welcome);}
        finally{working=false;cancellation=null;}
    }
    void Error(string msg,Action backTo)
    {
        var p=Dialog("Setup needs your attention",252,backTo,550);
        Label(p,msg,31,80,16,Soft,486);
        ButtonAt(p,"Go back",375,182,145,44,backTo,1);
    }
    void Success()
    {
        Reset();working=false;allowClose=true;
        Middle(main,"HyperEmu is ready",336,31,White,true);
        Middle(main,"Use the launcher to start HyperEmu and check for updates.",384,16,Soft);
        ButtonAt(main,"Open launcher",359,431,242,54,()=>{
            try
            {
                if(Installation.Running)throw new IOException("Exit your other HyperEmu session from the tray first.");
                Process.Start(new ProcessStartInfo(Installation.App(folder)){WorkingDirectory=folder});
                Exit();
            }catch(Exception e){Error(e.Message,Success);}
        },1,18);
        ButtonAt(main,"Finish",416,494,128,40,Exit,0);
    }
    void ConfirmRemoval()
    {
        var p=Dialog("Uninstall HyperEmu?",258,Welcome,564);
        Label(p,"This removes the installed app and its shortcuts. Your settings, controller profiles, drivers and portable copy stay on this computer.",32,78,16,Soft,496);
        ButtonAt(p,"Keep app",229,185,139,45,Welcome,3);
        ButtonAt(p,"Uninstall",380,185,152,45,()=>{
            try{engine.Remove(folder);Removed();}
            catch(Exception e){Error(e.Message,Welcome);}
        },1);
    }
    void Removed()
    {
        Reset();allowClose=true;
        Middle(main,"HyperEmu was uninstalled",353,29,White,true);
        Middle(main,"Your settings and controller drivers were kept.",400,16,Soft);
        ButtonAt(main,"Close",388,453,184,50,Exit,1,17);
    }

    void Capture(string name)
    {
        page.Measure(new Size(W,H));page.Arrange(new Rect(0,0,W,H));page.UpdateLayout();
        var image=new RenderTargetBitmap(W,H,96,96,PixelFormats.Pbgra32);
        image.Render(page);
        var png=new PngBitmapEncoder();png.Frames.Add(BitmapFrame.Create(image));
        using var file=File.Create(name+".png");png.Save(file);
    }
    async Task Gallery(string sandbox)
    {
        var log=new List<string>();
        void Verify(bool condition,string label)
        {
            if(!condition)throw new IOException(label);
            log.Add("PASS "+label);
        }
        try
        {
            Capture("01-welcome");
            Options();Capture("02-custom");
            Welcome();Info(0);Capture("03-license");
            Info(1);Capture("04-privacy");
            Info(2);Capture("05-help");
            Welcome();Quit();Capture("06-exit");
            Welcome();Options();Error("Choose an empty folder. Existing files will be kept.",Options);Capture("07-folder-error");
            Directory.CreateDirectory(folder);
            var sentinel=FilePath.Combine(folder,"unrelated.txt");
            File.WriteAllText(sentinel,"keep");
            bool refused=false;try{engine.Validate(folder);}catch(IOException){refused=true;}
            Verify(refused,"Nonempty destination protected");File.Delete(sentinel);
            using var token=new CancellationTokenSource();
            try{await engine.Install(folder,false,false,(n,_)=>{if(n>=20)token.Cancel();},token.Token);}
            catch(OperationCanceledException){}
            Verify(!Directory.EnumerateFileSystemEntries(folder).Any()&&engine.Registered==null,"Cancellation left no app or registration");
            Progress();bool copied=false;
            await engine.Install(folder,true,false,(n,label)=>{
                Report(n,label);
                if(n==3)Capture("07a-preparing");
                if(n>=47&&!copied){Capture("08-copy");copied=true;}
                if(n==70)Capture("08a-launcher");
                if(n==74)Capture("09-verify");
                if(n==90)Capture("10-shortcuts");
                if(n==97)Capture("11-register");
            },CancellationToken.None);
            Verify(engine.Registered==folder&&engine.Desktop(folder)&&!engine.Startup(folder),"Quick install registration and shortcut defaults");
            Verify(Installation.Hash(Installation.Source)==Installation.Hash(Installation.App(folder)),"Installed executable identical");
            Verify(engine.LauncherLink(Environment.SpecialFolder.DesktopDirectory,folder) &&
                engine.LauncherLink(Environment.SpecialFolder.Programs,folder),"Start menu and desktop both open the launcher");
            Success();Capture("12-ready");
            var previews=Directory.CreateDirectory("Installed").FullName;
            async Task Preview(string arg,string output)
            {
                var path=FilePath.Combine(previews,output);
                if(File.Exists(path))File.Delete(path);
                using var proc=Process.Start(new ProcessStartInfo(Installation.App(folder)){
                    WorkingDirectory=previews,Arguments=arg,WindowStyle=ProcessWindowStyle.Hidden
                })!;
                using var deadline=new CancellationTokenSource(TimeSpan.FromSeconds(90));
                await proc.WaitForExitAsync(deadline.Token);
                Verify(proc.ExitCode==0 && File.Exists(path),"Launcher "+arg+" generated "+output);
            }
            await Preview("--preview","Launcher-2-0.png");
            await Preview("--handoff-preview","controller.png");
            allowClose=false;updating=true;Welcome();Capture("13-maintenance");
            File.WriteAllText(sentinel,"keep");
            File.Delete(Installation.ClientPath(folder));
            File.Delete(FilePath.Combine(folder,"LICENSE"));
            Progress();await engine.Install(folder,false,true,(n,s)=>{Report(n,s);if(n==74)Capture("14-repair");},CancellationToken.None);
            Verify(!engine.Desktop(folder)&&engine.Startup(folder)&&File.Exists(FilePath.Combine(folder,"LICENSE")),"Repair, startup and shortcut changes");
            Verify(engine.LauncherLink(Environment.SpecialFolder.Startup,folder) &&
                Installation.Hash(Installation.ClientPath(folder))==Installation.Hash(Installation.Source),
                "Repair restores app and startup launches the launcher with --tray");
            working=false;Welcome();ConfirmRemoval();Capture("15-uninstall");
            engine.Remove(folder);
            Verify(engine.Registered==null&&!engine.Startup(folder)&&File.ReadAllText(sentinel)=="keep"&&Directory.GetFiles(folder).Length==1,"Uninstall preserves unrelated files");
            File.Delete(sentinel);Directory.Delete(folder);
            Removed();Capture("16-removed");
            foreach(var sub in Directory.GetDirectories(sandbox))if(!Directory.EnumerateFileSystemEntries(sub).Any())Directory.Delete(sub);
            if(!Directory.EnumerateFileSystemEntries(sandbox).Any())Directory.Delete(sandbox);
            File.WriteAllLines("verification.txt",log);
            Application.Current.Shutdown(0);
        }
        catch(Exception e)
        {
            working=false;allowClose=true;
            File.WriteAllText("setup-error.txt",e.ToString());Application.Current.Shutdown(1);
        }
    }
}
