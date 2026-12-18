using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
partial class MainWindow
{
    readonly TextBlock deviceHealth = T("Checking drivers…", 14, Soft); Border devices = null!;
    bool wide;
    Button appearance = null!;
    string[] labels = ["System", "Light", "Dark"];
    UniformGrid outputs = null!;
    Border connection = null!;
    readonly List<(Grid grid, StackPanel right, bool main)> pages = new();
    void SetMode(int mode)
    {
        opt.Appearance = mode; appearance.Content = labels[mode]; Appearance(); Save();
        if (!testing) try { Aurora.Save(Component.Root, mode); } catch (Exception ex) { note.Text = ex.Message; }
    }
    void PrepareLayout()
    {
        void Split(StackPanel parent, int split, bool main = false)
        {
            var content = parent.Children.Cast<UIElement>().ToArray(); parent.Children.Clear();
            var grid = new Grid(); grid.ColumnDefinitions.Add(new()); grid.ColumnDefinitions.Add(new());
            grid.RowDefinitions.Add(new() { Height = GridLength.Auto }); grid.RowDefinitions.Add(new() { Height = GridLength.Auto });
            var left = new StackPanel(); var right = new StackPanel(); grid.Children.Add(left); grid.Children.Add(right); parent.Children.Add(grid);
            for (int i = 0; i < content.Length; i++) (i < split ? left : right).Children.Add(content[i]);
            pages.Add((grid, right, main));
        }
        Split(home, 1, true); Split(calibration, 1); Split(setup, 2);
        var drivers=pages[2].right;
        var controls=drivers.Children.Cast<UIElement>().ToArray();
        drivers.Children.Clear();var body=new StackPanel();
        foreach(var control in controls)body.Children.Add(control);
        drivers.Children.Add(Card(body)); Split(credits, 1);
        var intro = (StackPanel)choicePanel.Child;
        intro.Children.Insert(0, new Border { Child = T("Choose an output", 24), Margin = new Thickness(0, 0, 0, 12) });
        var status = new StackPanel(); status.Children.Add(T("Device setup", 19)); status.Children.Add(deviceHealth);
        deviceHealth.Margin = new Thickness(0, 10, 0, 15);
        status.Children.Add(Btn("Drivers and settings", () => Section(2)));
        pages[0].right.Children.Add(devices = Card(status));
    }
    void ArrangePages()
    {
        if (pages.Count == 0) return;
        wide = ActualWidth >= 1040 && !compact;
        foreach (var (grid, right, main) in pages)
        {
            bool two = wide && (!main || !full);
            grid.ColumnDefinitions[0].Width = new GridLength(1, GridUnitType.Star);
            grid.ColumnDefinitions[1].Width = !two ? new GridLength(0) : main ? new GridLength(404) : new GridLength(1, GridUnitType.Star);
            Grid.SetRow(right, two ? 0 : 1); Grid.SetColumn(right, two ? 1 : 0);
            right.Margin = new Thickness(two ? 18 : 0, 0, 0, 0);
        }
        devices.Visibility = wide && !full ? Visibility.Visible : Visibility.Collapsed;
        outputs.Rows = wide ? 3 : 1; outputs.Columns = wide ? 1 : 3;
    }
}
