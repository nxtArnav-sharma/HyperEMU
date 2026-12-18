using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Markup;
using System.Windows.Threading;
using Microsoft.Win32;
using FilePath = System.IO.Path;

sealed partial class SetupWindow : Window
{
    const int W=960,H=576;
    static readonly Brush White=Aurora.Brush("#FFFBFF"), Soft=Aurora.Brush("#DBD3EB"), Lilac=Aurora.Brush("#E1C9FF"), Gold=Aurora.Brush("#FFDA86"), Ink=Aurora.Brush("#281A30"), Edge=Aurora.Brush("#3BFFFFFF");
    readonly Canvas page=new(){Width=W,Height=H};
    readonly Installation engine;
    readonly bool gallery;
    readonly Canvas layer=new(){Width=W,Height=H,Background=Aurora.Brush("#A60D0818")};
    readonly Canvas main=new(){Width=W,Height=H};
    readonly Canvas chrome=new(){Width=W,Height=72,Background=Brushes.Transparent};
    string folder;
    bool desktop=true,startup,updating,allowClose,working;
    CancellationTokenSource? cancellation;
    Action? back;
    string? installed;
    TextBlock? detail,percent;
    Border? bar;
    Button? cancel;

    [STAThread] static int Main(string[] args)
    {
        try
        {
            if(args is ["--verify-installer-feed"])
            {
                var package=Updates.Verify(Updates.Check().GetAwaiter().GetResult());
                if(package.Setup!=Installation.Hash(Installation.Source))throw new InvalidDataException("Unexpected installer.");
                var download=Updates.Download("HyperEmuSetup.exe",package.Setup,_=>{}).GetAwaiter().GetResult();
                if(Installation.Hash(download)!=package.Setup)throw new InvalidDataException("Download mismatch.");
                File.Delete(download);
                File.WriteAllText("installer-feed-test.txt","Verified "+package.Version+" from "+package.Source);
                return 0;
            }
            bool gallery=args.SequenceEqual(new[]{"--gallery"});
            var test=gallery ? Directory.CreateTempSubdirectory("HyperEmuQA-").FullName : null;
            var engine=new Installation(test);
            string root=AppContext.BaseDirectory;
            bool app=Installation.Same(Installation.ClientPath(root),Installation.Source);
            bool launcher=Installation.Same(Installation.App(root),Installation.Source);
            if((app || launcher) && !gallery && File.Exists(FilePath.Combine(root,"HyperEmu.install.json")))
            {
                if(!args.Contains("--uninstall"))
                {
                    if(launcher) return Launcher.StartInstalled(args);
                    if(args.Contains("--from-launcher")) MainWindow.Installed(args);
                    else Process.Start(new ProcessStartInfo(Installation.App(root)){WorkingDirectory=root,Arguments=args.Contains("--tray")?"--tray":""});
                    return Environment.ExitCode;
                }
                if(engine.Registered is not string home || !Installation.Same(home,root)) throw new IOException("No matching installation found.");
                var temp=Directory.CreateTempSubdirectory("HyperEmuRemove-").FullName;
                var copy=FilePath.Combine(temp,"HyperEmuSetup.exe");
                File.Copy(Installation.Source,copy);
                Process.Start(new ProcessStartInfo(copy){ArgumentList={"--uninstall"}});
                return 0;
            }
            using var gate=new Mutex(true,gallery?@"Local\HyperEmu.Setup.Preview":@"Local\HyperEmu.Setup",out var first);
            if(!first)return 1;
            var ui=new Application();
            return ui.Run(new SetupWindow(engine,gallery,test,args.Contains("--uninstall")));
        }
        catch(Exception e)
        {
            if(args.Any(x=>x is "--gallery" or "--verify-installer-feed" or "--handoff-preview" or "--preview")) File.WriteAllText("setup-error.txt",e.ToString());
            else MessageBox.Show(e.Message,"HyperEmu Setup",MessageBoxButton.OK,MessageBoxImage.Error);
            return 1;
        }
    }
    static T Add<T>(Panel p,T item,double x,double y) where T:FrameworkElement
    {Canvas.SetLeft(item,x);Canvas.SetTop(item,y);p.Children.Add(item);return item;}
    static TextBlock Label(Panel p,string text,double x,double y,double size=15,Brush? color=null,double width=double.NaN,bool bold=false)
        =>Add(p,new TextBlock{Text=text,FontSize=size,Foreground=color??White,FontWeight=bold?FontWeights.SemiBold:FontWeights.Normal,Width=width,TextWrapping=TextWrapping.Wrap},x,y);
    static TextBlock Middle(Panel p,string s,double y,double size,Brush brush,bool bold=false)
    {var t=Label(p,s,0,y,size,brush,W,bold);t.TextAlignment=TextAlignment.Center;return t;}
    static Border Box(Panel p,double x,double y,double w,double h,Brush brush,double radius=12,bool outline=false)
        =>Add(p,new Border{Width=w,Height=h,CornerRadius=new CornerRadius(radius),Background=brush,BorderThickness=new Thickness(outline?1:0),BorderBrush=Edge},x,y);
    static readonly ControlTemplate ButtonStyle=(ControlTemplate)XamlReader.Parse("""
        <ControlTemplate xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation" TargetType="Button">
          <Border CornerRadius="13" Background="{TemplateBinding Background}" BorderBrush="{TemplateBinding BorderBrush}" BorderThickness="1">
            <ContentPresenter HorizontalAlignment="Center" VerticalAlignment="Center"/>
          </Border>
          <ControlTemplate.Triggers>
            <Trigger Property="IsMouseOver" Value="True"><Setter Property="Opacity" Value=".83"/></Trigger>
            <Trigger Property="IsPressed" Value="True"><Setter Property="Opacity" Value=".66"/></Trigger>
            <Trigger Property="IsEnabled" Value="False"><Setter Property="Opacity" Value=".48"/></Trigger>
          </ControlTemplate.Triggers>
        </ControlTemplate>
        """);
    static Button ButtonAt(Panel p,string label,double x,double y,double width,double height,Action click,int style=0,double font=15)
    {
        var button=Add(p,new Button{Width=width,Height=height,Content=label,Foreground=style==1?Ink:style==2?Lilac:White,
            FontSize=font,FontWeight=style==1?FontWeights.Bold:FontWeights.SemiBold,
            Background=style==1?new LinearGradientBrush(Aurora.ColorOf("#FFE8AB"),Aurora.ColorOf("#FFC66D"),75):style==3?Aurora.Brush("#23FFFFFF"):Brushes.Transparent,
            BorderBrush=style==1||style==3?Edge:Brushes.Transparent,Template=ButtonStyle,Cursor=Cursors.Hand},x,y);
        button.Click+=(_,_)=>click(); return button;
    }
    static CheckBox Option(Panel p,string label,double x,double y,bool value,Action<bool> change)
    {
        var b=Add(p,new CheckBox{Foreground=White,Content=label,IsChecked=value,Cursor=Cursors.Hand,FontSize=15},x,y);
        b.Template=(ControlTemplate)XamlReader.Parse("""
        <ControlTemplate xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation" TargetType="CheckBox">
          <StackPanel Orientation="Horizontal">
            <Border Name="Check" Width="19" Height="19" Margin="0,0,11,0" Background="#50251C32" BorderThickness="1.5" CornerRadius="5" BorderBrush="#D7C8EA">
              <Path Name="Mark" Stroke="#281837" StrokeThickness="2" StrokeLineJoin="Round" Visibility="Hidden" Data="M2 8 L6 12 L14 4"/>
            </Border>
            <ContentPresenter VerticalAlignment="Center"/>
          </StackPanel>
          <ControlTemplate.Triggers>
            <Trigger Property="IsChecked" Value="True">
              <Setter TargetName="Check" Property="Background" Value="#FFDA86"/>
              <Setter TargetName="Check" Property="BorderBrush" Value="#FFDA86"/>
              <Setter TargetName="Mark" Property="Visibility" Value="Visible"/>
            </Trigger>
          </ControlTemplate.Triggers>
        </ControlTemplate>
        """);
        b.Click+=(_,_)=>change(b.IsChecked==true);return b;
    }
    SetupWindow(Installation engine,bool gallery,string? sandbox,bool remove)
    {
        this.engine=engine;this.gallery=gallery;
        installed=engine.Registered;updating=installed!=null;
        folder=installed??(sandbox==null?Installation.Default:FilePath.Combine(sandbox,"HyperEmu"));
        Title="HyperEmu Setup";FontFamily=new FontFamily("Segoe UI Variable Display, Segoe UI");
        WindowStartupLocation=WindowStartupLocation.CenterScreen;WindowStyle=WindowStyle.None;ResizeMode=ResizeMode.NoResize;
        AllowsTransparency=true;Background=Brushes.Transparent;UseLayoutRounding=true;
        Width=Math.Min(W,Math.Min(SystemParameters.WorkArea.Width-16,(SystemParameters.WorkArea.Height-16)*W/H));Height=Width*H/W;
        Content=new Viewbox{Child=page};page.Clip=new RectangleGeometry(new Rect(0,0,W,H),22,22);
        page.Background=new ImageBrush(new BitmapImage(new Uri("pack://application:,,,/Sky.png"))){Stretch=Stretch.UniformToFill};
        var wash=new LinearGradientBrush{StartPoint=new(0,0),EndPoint=new(0,1)};
        foreach(var (c,t) in new[]{("#670F081E",0d),("#000C0415",.21),("#00100720",.47),("#A8170D29",.68),("#EF160E22",1d)})
            wash.GradientStops.Add(new(Aurora.ColorOf(c),t));
        Box(page,0,0,W,H,wash,0);
        Add(page,main,0,0);Add(page,layer,0,0);Add(page,chrome,0,0);
        Box(page,0,0,W,H,Brushes.Transparent,22,true).IsHitTestVisible=false;
        Add(chrome,Aurora.Brand(White,23),28,21);
        chrome.MouseLeftButtonDown+=(_,e)=>{if(e.LeftButton==MouseButtonState.Pressed)DragMove();};
        ButtonAt(chrome,"?",805,14,40,40,()=>{if(!working&&layer.Visibility!=Visibility.Visible)Info(2);},0,20).ToolTip="Setup help";
        Box(chrome,853,25,1,19,Edge,0);
        ButtonAt(chrome,"−",862,14,38,40,()=>WindowState=WindowState.Minimized,0,22).ToolTip="Minimize";
        ButtonAt(chrome,"×",903,14,38,40,Close,0,23).ToolTip="Close";
        Closing+=(_,e)=>{if(working){e.Cancel=true;return;}if(!allowClose){e.Cancel=true;Quit();}};
        PreviewKeyDown+=(_,e)=>{if(e.Key==Key.Escape&&!working){if(back!=null)back();else Close();e.Handled=true;}};
        if(updating){desktop=engine.Desktop(folder);startup=engine.Startup(folder);}
        Welcome();
        if(remove && updating)ConfirmRemoval();
        if(gallery){IsHitTestVisible=false;Loaded+=async(_,_)=>await Gallery(sandbox!);}
    }
    void Reset()
    {
        main.IsEnabled=true;back=null;layer.Children.Clear();layer.Visibility=Visibility.Collapsed;main.Children.Clear();
        Label(main,"Windows x64    ·    v"+Installation.Version,746,532,13,Soft,184).TextAlignment=TextAlignment.Right;
    }
    void Welcome()
    {
        Reset();
        if(updating)
        {
            Middle(main,"HyperEmu is installed",332,26,White,true);
            ButtonAt(main,"Update or repair",354,383,252,55,()=>Start(false),1,19);
            ButtonAt(main,"Uninstall HyperEmu",358,446,244,39,ConfirmRemoval,0,16);
        }
        else
        {
            ButtonAt(main,"Quick Installation",351,353,258,58,()=>Start(false),1,20);
            ButtonAt(main,"Custom Installation   ›",363,420,234,41,Options,0,16);
            Option(main,"Create a desktop shortcut",30,491,desktop,v=>desktop=v);
        }
        ButtonAt(main,"License",22,524,70,34,()=>Info(0),2,14);
        Box(main,99,535,1,14,Edge,0);
        ButtonAt(main,"Privacy",108,524,68,34,()=>Info(1),2,14);
    }
    Canvas Dialog(string title,int height,Action close,int width=666)
    {
        main.IsEnabled=false;layer.Children.Clear();layer.Visibility=Visibility.Visible;back=close;
        var frame=Box(layer,(W-width)/2,(H-height)/2+12,width,height,Aurora.Brush("#FC231D30"),19,true);
        var panel=new Canvas{Width=width,Height=height};frame.Child=panel;
        Label(panel,title,31,24,23,White,width-98,true);
        ButtonAt(panel,"×",width-55,16,40,40,close,0,23).ToolTip="Back";
        return panel;
    }
    void Exit(){allowClose=true;Close();}
    void Quit()
    {
        var p=Dialog("Exit setup?",200,Welcome,480);
        Label(p,"No changes will be made to your installation.",31,73,15,Soft,418);
        ButtonAt(p,"Continue setup",144,131,155,44,Welcome,3);
        ButtonAt(p,"Exit",310,131,140,44,Exit,1);
    }
    string DisplayPath=>gallery?@"C:\Users\Alex\AppData\Local\Programs\HyperEmu":folder;
    void Options()
    {
        var p=Dialog("Custom installation",358,Welcome);
        Label(p,"Installation folder",32,76,15,Soft);
        Box(p,30,104,606,53,Aurora.Brush("#FF342C45"),11,true);
        var location=Label(p,DisplayPath,46,120,15,White,463);location.TextWrapping=TextWrapping.NoWrap;location.TextTrimming=TextTrimming.CharacterEllipsis;location.ToolTip=DisplayPath;
        ButtonAt(p,"Change",518,108,112,44,()=>{
            var dlg=new OpenFolderDialog{Title="Choose a folder for HyperEmu"};
            if(dlg.ShowDialog(this)!=true)return;
            var selected=dlg.FolderName;
            folder=FilePath.GetFileName(selected).Equals("HyperEmu",StringComparison.OrdinalIgnoreCase)?selected:FilePath.Combine(selected,"HyperEmu");
            Options();
        },2);
        string available;
        try{available=$"{Installation.Available(folder)/1073741824d:F1} GB free";}catch{available="Drive unavailable";}
        Label(p,$"{Math.Ceiling(Installation.Size/1048576d)} MB required    ·    {available}",32,169,14,Soft);
        Option(p,"Create a desktop shortcut",32,209,desktop,b=>desktop=b);
        Option(p,"Start minimized when I sign in",32,244,startup,b=>startup=b);
        ButtonAt(p,"Back",327,285,100,46,Welcome,3);
        ButtonAt(p,"Continue & install",439,285,197,46,()=>Start(true),1,16);
    }
    void Info(int kind)
    {
        var p=Dialog(new[]{"Software license","Privacy","Setup help"}[kind],412,Welcome);
        using var license=kind==0 ? new StreamReader(Installation.Resource("LICENSE")) : null;
        var message=kind switch{
          0=>"HyperEmu is distributed under GNU GPLv3. Third-party components retain their own licenses.\n\n"+license!.ReadToEnd(),
          1=>"Setup runs locally\n\nSetup includes the launcher and app. It creates shortcuts and an uninstall entry for your Windows account. No account or analytics service is required.\n\nWhen you open HyperEmu\n\nThe launcher checks GitHub for app updates. HyperEmu checks for driver updates. Your preferences, game profiles and diagnostics stay in your local app data folder.",
          _=>"Quick installation\nInstalls the launcher and app in your local Programs folder with a Start menu shortcut. The .NET runtime is included.\n\nCustom installation\nChoose the installation folder and decide whether HyperEmu starts when you sign in.\n\nController drivers\nOpen Settings in HyperEmu to review USBip, HidHide and VIIPER. Installing drivers may require administrator approval and a restart."
        };
        var scroll=Add(p,new ScrollViewer{Width=603,Height=249,VerticalScrollBarVisibility=ScrollBarVisibility.Auto,Content=new TextBlock{Text=message,Foreground=Soft,FontSize=15,LineHeight=21,TextWrapping=TextWrapping.Wrap,Margin=new Thickness(0,0,14,0)}},32,76);
        scroll.Resources[typeof(System.Windows.Controls.Primitives.ScrollBar)]=XamlReader.Parse("""
        <Style xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation" TargetType="ScrollBar">
          <Setter Property="Width" Value="8"/>
          <Setter Property="Template"><Setter.Value><ControlTemplate TargetType="ScrollBar">
            <Border Background="#193F3354" CornerRadius="4">
              <Track Name="PART_Track" IsDirectionReversed="True" Orientation="Vertical">
                <Track.DecreaseRepeatButton><RepeatButton Opacity="0" Command="ScrollBar.PageUpCommand"/></Track.DecreaseRepeatButton>
                <Track.Thumb><Thumb><Thumb.Template><ControlTemplate TargetType="Thumb">
                  <Border CornerRadius="4" Background="#B69BD2"/>
                </ControlTemplate></Thumb.Template></Thumb></Track.Thumb>
                <Track.IncreaseRepeatButton><RepeatButton Opacity="0" Command="ScrollBar.PageDownCommand"/></Track.IncreaseRepeatButton>
              </Track>
            </Border>
          </ControlTemplate></Setter.Value></Setter>
        </Style>
        """);
        ButtonAt(p,"Done",504,346,130,43,Welcome,1);
    }
}
