using System.Windows;
using System.Windows.Controls;

partial class MainWindow
{
    readonly StackPanel credits = new();
    const string CopyrightLine = "© 2026 Lesserkeyofsolomon/ArnavSharma";
    const string Rights = "All rights reserved except as granted under the GNU GPLv3.";

    record Attribution(string Name, string Authors, string Repo, string Role, string License);
    static readonly Attribution[] Projects =
    [
        new("DS4Windows Nexus", "EmuCores", "emucores/DS4WindowsNexus", "Controller mapping and VIIPER integration", "GPLv3"),
        new("VIIPER", "Peter Repukat (Alia5)", "Alia5/VIIPER", "Virtual controller server", "GPLv3"),
        new("HidHide", "Benjamin Höglinger-Stelzer (nefarius) and Eric Korff de Gidts", "nefarius/HidHide", "Physical controller hiding", "MIT"),
        new("USBip", "Vadym Hrynchyshyn (vadimgrn)", "vadimgrn/usbip-win2", "USB/IP client for Windows", "BSD 2-Clause")
    ];

    Button CopyLink(string repo)
    {
        string url = "https://github.com/" + repo;
        Button? button = null;
        button = Btn("Copy link", async () =>
        {
            try { Clipboard.SetText(url); button!.Content = "Copied"; await Task.Delay(1300); button.Content = "Copy link"; }
            catch (Exception) { note.Text = url; }
        });
        button.ToolTip = url;
        return button;
    }

    void BuildCredits()
    {
        var intro = new StackPanel();
        intro.Children.Add(Row(T("HyperEmu", 21), CopyLink("nxtArnav-sharma/HyperEMU")));
        intro.Children.Add(T(CopyrightLine, 16));
        intro.Children.Add(T(Rights, 13, Soft));
        credits.Children.Add(Card(intro));
        var list = Block(credits, "Projects and contributors");
        foreach (var p in Projects)
        {
            var group = new StackPanel();
            group.Children.Add(T(p.Name + "   ·   " + p.License, 15, Accent));
            group.Children.Add(T(p.Authors));
            group.Children.Add(T(p.Role, 13, Soft));
            list.Children.Add(Row(group, CopyLink(p.Repo), 12));
        }
        var more = Block(credits, "Libraries and model artists");
        more.Children.Add(T("HIDSharp by James F. Bellinger · Apache 2.0", 14, Soft));
        more.Children.Add(T("Optional models by A Friedemann, Dope Render and stefanomerinoderui.", 14, Soft));
        more.Children.Add(T("Third-party works retain their own licenses. See CREDITS.md for details.", 13, Soft));
        var license = new TextBox
        {
            IsReadOnly = true,
            TextWrapping = TextWrapping.Wrap,
            Foreground = Ink,
            Background = Glass,
            BorderThickness = new Thickness(0),
            MaxHeight = 320,
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto
        };
        var expander = new Expander { Header = "GNU General Public License v3", Foreground = Ink, Content = license, Margin = new Thickness(0, 12, 0, 0) };
        expander.Expanded += (_, _) =>
        {
            if (license.Text.Length > 0) return;
            try { license.Text = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "LICENSE")); }
            catch (IOException e) { note.Text = e.Message; }
        };
        more.Children.Add(expander);
    }

    UIElement SetupCredits()
    {
        var text = new StackPanel();
        text.Children.Add(Row(T("Based on DS4Windows Nexus by EmuCores", 15),
            Btn("Credits", () => Section(3)), 8));
        text.Children.Add(T(CopyrightLine + "  ·  GNU GPLv3", 13));
        text.Children.Add(T(Rights, 13, Soft));
        return text;
    }

    void DriverRow(Component c, string status, string action)
    {
        var author = Projects.Single(p => p.Repo == c.Repo);
        var detail = new StackPanel { Margin = new Thickness(0, 0, 12, 0) };
        detail.Children.Add(T(author.Name, 16, Accent));
        detail.Children.Add(T(author.Authors, 14));
        detail.Children.Add(T(status, 13, Soft));
        var button = Btn(action, () => Install(c), !c.Exists);
        button.ToolTip = author.Role + " · " + author.License;
        var card = Card(Row(detail, button));
        card.Padding = new Thickness(18, 12, 18, 12);
        rows.Children.Add(card);
    }
}
