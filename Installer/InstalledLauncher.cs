using System.Diagnostics;
using System.Net.Http;
using System.Windows;

partial class Launcher
{
    static Process StartClient(bool tray=false,bool previewTest=false)
    {
        using var locked=File.OpenRead(Updates.Exe);
        if(Updates.Hash(Updates.Exe)!=Updates.Hash(Updates.Self))
            throw new IOException("App verification failed. Run setup to repair.");
        var info=new ProcessStartInfo(Updates.Exe){WorkingDirectory=previewTest?Environment.CurrentDirectory:Updates.Root};
        info.ArgumentList.Add("--from-launcher");
        if(tray)info.ArgumentList.Add("--tray");
        if(previewTest) { info.ArgumentList.Add("--preview"); info.ArgumentList.Add("--pages"); info.ArgumentList.Add("--wide"); }
        return Process.Start(info) ?? throw new IOException("Could not open HyperEmu.");
    }
    internal static int StartInstalled(string[] args)
    {
        if(args is ["--handoff-preview"])
        {
            using var client=StartClient(previewTest:true);
            return client.WaitForExit(60000)?client.ExitCode:1;
        }
        if(args is ["--tray"]) { if(!Updates.Running)StartClient(true).Dispose();return 0; }
        using var gate=new Mutex(true,@"Local\HyperEmu.Installed.Launcher",out bool own);
        if(!own)return 0;
        return new Application().Run(new Launcher(args.Contains("--preview")));
    }
    void Buttons()
    {
        launch.IsEnabled=!busy && (ready || loadedFeed || Updates.Running);
        launch.Content=Updates.Running?"Open HyperEmu":update?"Update HyperEmu":ready?"▶   Launch HyperEmu":"Repair HyperEmu";
    }
    async Task Check(bool auto=false)
    {
        if(busy)return;
        busy=true;ready=loadedFeed=update=false;Buttons();Status("Verifying installed files…");
        try
        {
            ready=await Task.Run(()=>File.Exists(Updates.Exe) && Updates.Hash(Updates.Exe)==Updates.Hash(Updates.Self));
            Status("Checking GitHub…");
            manifest=await Updates.Check();
            var p=Updates.Verify(manifest);
            loadedFeed=true;notes=p.Notes;
            update=Version.Parse(p.Version)>Version.Parse(Updates.VersionText);
            Status(update?"Update available   ·   "+p.Version:ready?"✓   Up to date":"Repair needed");
        }
        catch(Exception e){ Status(e is HttpRequestException or OperationCanceledException ?
            ready?"Offline   ·   Local files verified":"Run setup to repair HyperEmu":e.Message); }
        finally { busy=false;Buttons();Tab(tab); }
        if(auto && quick && ready && !update && !Updates.Running)Open();
    }
    void Open()
    {
        Try(()=>{
            if(Updates.Running){using var signal=EventWaitHandle.OpenExisting(@"Local\HyperEmu.Show");signal.Set();}
            else StartClient().Dispose();
            Close();
        });
    }
    void Repair(){if(!loadedFeed){Status("Run setup again to repair offline.");return;}ready=false;Run();}
    async void Run()
    {
        if(busy)return;
        if(Updates.Running || ready && !update){Open();return;}
        if(!loadedFeed){await Check();return;}
        busy=true;Buttons();
        try
        {
            var p=Updates.Verify(manifest);
            Status("Downloading installer…");
            var part=await Updates.Download("HyperEmuSetup.exe",p.Setup,n=>launch.Content=$"Downloading   {n}%");
            var file=System.IO.Path.Combine(Updates.Cache,"HyperEmuSetup.exe");
            File.Move(part,file,true);
            using var locked=File.OpenRead(file);
            if(Updates.Hash(file)!=p.Setup)throw new InvalidDataException("Installer checksum rejected.");
            Process.Start(new ProcessStartInfo(file){WorkingDirectory=Updates.Cache})?.Dispose();
            Close();
        }
        catch(Exception e){Status(e.Message);}
        finally{busy=false;Buttons();}
    }
}
