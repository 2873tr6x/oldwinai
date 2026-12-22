using System.Net;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Diagnostics;
using System.Windows.Threading;
using System.Runtime.CompilerServices;
[assembly: InternalsVisibleTo("Checks")]

namespace OldWinAI;

internal static class Program
{
    [STAThread]
    static void Main()
    {
        using var instance = new Mutex(true, @"Local\oldwinai", out var first);
        if (!first) return;
        ServicePointManager.DefaultConnectionLimit = 12;
        var app = new Application();
        Settings config;
        try { config = Settings.Load(); }
        catch (Exception ex) { MessageBox.Show(ex.Message, "oldwinai · settings.xml"); config = new Settings { AutoCheck = false }; }
        app.Run(new Dashboard(config));
    }
}

internal class Surface : Window
{
    protected Settings config;
    protected static readonly Brush Navy = Paint("#10203B"), Muted = Paint("#51627C"),
        Teal = Paint("#007561"), Paper = Paint("#F1F5F9"), White = Brushes.White;
    static Brush Paint(string color) => (Brush)new BrushConverter().ConvertFromString(color)!;
    protected string T(string text) => text.Split('|')[config.Locale - 1];
    protected static Thickness Gap(double n) => new(0, 0, 0, n);
    protected static TextBlock LabelOf(string text, double size = 14, Brush? ink = null) => new()
    { Text = text, FontSize = size, Foreground = ink ?? Navy, VerticalAlignment = VerticalAlignment.Center, TextWrapping = TextWrapping.Wrap };

    protected static Button ButtonOf(string text, Action action, bool primary = false)
    {
        var button = new Button
        {
            Content = text, Padding = new Thickness(15, 7, 15, 7), MinHeight = 34,
            Background = primary ? Teal : White, Foreground = primary ? White : Navy,
            BorderBrush = primary ? Teal : Paint("#CAD5E2"), Margin = new Thickness(6, 0, 0, 0),
            Cursor = System.Windows.Input.Cursors.Hand
        };
        button.Click += (_, _) => action();
        return button;
    }

    protected static StackPanel Row(params UIElement[] items)
    {
        var panel = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
        foreach (var item in items) panel.Children.Add(item);
        return panel;
    }

    protected static DockPanel Line(UIElement left, UIElement right)
    {
        var panel = new DockPanel();
        DockPanel.SetDock(right, Dock.Right);
        panel.Children.Add(right);
        panel.Children.Add(left);
        return panel;
    }

    protected static StackPanel Brand(ClientSpec spec)
    {
        bool claude = spec.Identity == "AnthropicPBC.Claude";
        using var input = typeof(Surface).Assembly.GetManifestResourceStream(claude ? "claude-color.svg" : "openai.svg");
        var svg = System.Xml.Linq.XDocument.Load(input);
        var path = svg.Descendants().Single(e => e.Name.LocalName == "path");
        var icon = new System.Windows.Shapes.Path
        {
            Data = Geometry.Parse((string)path.Attribute("d")!), Fill = Paint((string?)path.Attribute("fill") ?? "#151515"),
            Stretch = Stretch.Uniform, Width = 30, Height = 30, Margin = new Thickness(0,0,12,0)
        };
        var title = LabelOf(spec.Name, 19);
        title.FontWeight = FontWeights.SemiBold;
        return Row(icon, title);
    }

    protected Surface(Settings settings)
    {
        config = settings;
        Background = Paper;
        FontFamily = new FontFamily("Segoe UI, Microsoft YaHei UI, Microsoft JhengHei UI");
        FontSize = 14;
        UseLayoutRounding = true;
        Icon = BitmapDecoder.Create(new Uri("pack://application:,,,/oldwinai;component/oldwinai.ico"), BitmapCreateOptions.None, BitmapCacheOption.OnLoad).Frames.Last();
        WindowStartupLocation = WindowStartupLocation.CenterScreen;
    }
}

internal sealed class Preferences : Surface
{
    public Settings? Result;
    public Preferences(Settings settings) : base(settings)
    {
        Title = T("Settings|设置|設定");
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        Width = 570;
        MinWidth = 440;
        Height = 680;
        var panel = new StackPanel { Margin = new Thickness(26) };
        Content = new ScrollViewer { Content = panel, VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
        void Field(string title, FrameworkElement element)
        {
            var label = LabelOf(title, 14, Muted);
            label.Margin = Gap(5);
            panel.Children.Add(label);
            element.Margin = Gap(16);
            panel.Children.Add(element);
        }

        var language = new ComboBox { ItemsSource = new[] { T("System|跟随系统|跟隨系統"), "English", "简体中文", "繁體中文" },
            SelectedIndex = config.Language, Padding = new Thickness(8) };
        Field(T("Language|语言|語言"), language);
        var first = new CheckBox { IsChecked = config.ShowCodex, VerticalAlignment = VerticalAlignment.Center };
        var second = new CheckBox { IsChecked = config.ShowClaude, VerticalAlignment = VerticalAlignment.Center };
        TextBox Folder(ClientSpec spec, CheckBox enabled)
        {
            var box = new TextBox { Text = spec.Directory, Padding = new Thickness(6), VerticalContentAlignment = VerticalAlignment.Center };
            enabled.Margin = new Thickness(0,0,10,0);
            var heading = Row(enabled, Brand(spec));
            heading.Margin = Gap(5);
            panel.Children.Add(heading);
            var field = Line(box, ButtonOf(T("Browse…|浏览…|瀏覽…"), () =>
            {
                using var dialog = new System.Windows.Forms.FolderBrowserDialog { SelectedPath = box.Text, Description = spec.Name };
                if (dialog.ShowDialog() == System.Windows.Forms.DialogResult.OK) box.Text = dialog.SelectedPath;
            }));
            field.Margin = Gap(13);
            panel.Children.Add(field);
            return box;
        }
        var a = Folder(config.Clients[0], first);
        var b = Folder(config.Clients[1], second);
        var proxy = new ComboBox { Padding = new Thickness(8), SelectedIndex = config.Proxy,
            ItemsSource = new[] { T("System|系统代理|系統代理"), T("Custom HTTP|自定义 HTTP|自訂 HTTP"), T("Direct|不使用代理|不使用代理") } };
        proxy.SelectedIndex = config.Proxy;
        Field(T("Proxy|网络代理|網路代理"), proxy);
        var address = new TextBox { Padding = new Thickness(6), Text = config.Address, IsEnabled = config.Proxy == 1 };
        proxy.SelectionChanged += (_, _) => address.IsEnabled = proxy.SelectedIndex == 1;
        Field("http://host:port", address);
        var check = new CheckBox { Content = T("Check versions at startup|启动时检查版本|啟動時檢查版本"), IsChecked = config.AutoCheck, Margin = Gap(12) };
        var clean = new CheckBox { Content = T("Remove obsolete package files|清理旧版包文件|清理舊版套件檔案"), IsChecked = config.Clean, Margin = Gap(22) };
        panel.Children.Add(check);
        panel.Children.Add(clean);
        var actions = Row(ButtonOf(T("Cancel|取消|取消"), Close), ButtonOf(T("Save|保存|儲存"), () =>
        {
            try
            {
                if (first.IsChecked != true && second.IsChecked != true)
                    throw new ArgumentException(T("Select a client|请选择客户端|請選擇用戶端"));
                var next = new Settings { ShowCodex = first.IsChecked == true, ShowClaude = second.IsChecked == true, Codex = a.Text.Trim(), Claude = b.Text.Trim(), Language = language.SelectedIndex,
                    Proxy = proxy.SelectedIndex, Address = address.Text.Trim(), AutoCheck = check.IsChecked == true, Clean = clean.IsChecked == true };
                if (next.Proxy != 1 && next.Address.Contains("@")) next.Address = "";
                next.Save();
                Result = next;
                DialogResult = true;
            }
            catch (Exception ex) { MessageBox.Show(this, ex.Message, T("Check settings|请检查设置|請檢查設定")); }
        }, true));
        actions.HorizontalAlignment = HorizontalAlignment.Right;
        panel.Children.Add(actions);
    }
}

internal sealed class Dashboard : Surface
{
    internal readonly List<Card> Cards = [];
    Button settings = null!;
    public Dashboard(Settings options) : base(options)
    {
        Title = "oldwinai";
        Width = 752; Height = 524; MinWidth = 630; MinHeight = 350;
        Build();
        Loaded += (_, _) => Refresh();
        Closing += (_, e) =>
        {
            if (Cards.Any(c => c.Busy))
            {
                e.Cancel = true;
                MessageBox.Show(this, T("Wait for active tasks or cancel them first.|请等待任务完成或先取消任务。|請等待工作完成或先取消工作。"), Title);
            }
        };
    }

    void Build()
    {
        Cards.Clear();
        var panel = new StackPanel { Margin = new Thickness(26, 22, 26, 16) };
        Content = new ScrollViewer { Content = panel, VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
        var brand = LabelOf("  oldwinai", 26);
        brand.FontWeight = FontWeights.Bold;
        settings = ButtonOf(T("Settings|设置|設定"), () =>
        {
            var dialog = new Preferences(config) { Owner = this };
            if (dialog.ShowDialog() != true) return;
            config = dialog.Result!;
            Build();
            Refresh();
        });
        var all = ButtonOf(T("Check all|全部检查|全部檢查"), () => Refresh(true));
        if (config.FirstRun) all.Visibility = Visibility.Collapsed;
        var title = Line(Row(new Image { Source = Icon, Width = 40, Height = 40 }, brand),
            Row(all, settings));
        title.Margin = Gap(22);
        panel.Children.Add(title);
        if (config.FirstRun)
        {
            var heading = LabelOf(T("Choose your clients|选择客户端|選擇用戶端"), 21);
            heading.FontWeight = FontWeights.SemiBold;
            heading.Margin = Gap(16);
            panel.Children.Add(heading);
            var choices = new List<CheckBox>();
            foreach (var client in config.Clients)
            {
                var content = new StackPanel();
                content.Children.Add(Brand(client));
                var path = LabelOf(client.Directory, 14, Muted);
                path.Margin = new Thickness(42,5,0,0);
                content.Children.Add(path);
                var choice = new CheckBox { Content = content, Padding = new Thickness(14,0,0,0), VerticalContentAlignment = VerticalAlignment.Center };
                choices.Add(choice);
                panel.Children.Add(new Border { Background = White, Child = choice, CornerRadius = new CornerRadius(12), Padding = new Thickness(22,16,22,16), Margin = Gap(14) });
            }
            var start = ButtonOf(T("Continue|继续|繼續"), () =>
            {
                config.ShowCodex = choices[0].IsChecked == true;
                config.ShowClaude = choices[1].IsChecked == true;
                try { config.Save(); }
                catch (Exception ex) { config.ShowCodex = config.ShowClaude = false; MessageBox.Show(this, ex.Message); return; }
                Build();
                Refresh();
            }, true);
            start.HorizontalAlignment = HorizontalAlignment.Right;
            start.IsEnabled = false;
            foreach (var box in choices) box.Click += (_, _) => start.IsEnabled = choices.Any(c => c.IsChecked == true);
            panel.Children.Add(start);
            return;
        }
        foreach (var spec in config.Clients.Where((_, i) => i == 0 ? config.ShowCodex : config.ShowClaude))
        {
            var card = new Card(this, spec);
            Cards.Add(card);
            panel.Children.Add(card.View);
        }
        panel.Children.Add(LabelOf("v" + typeof(Dashboard).Assembly.GetName().Version.ToString(3) + "    /    Windows x64", 12, Muted));
    }

    void Refresh(bool manual = false)
    {
        foreach (var card in Cards.Where(c => !c.Busy)) card.Check(manual || config.AutoCheck);
    }

    internal sealed class Card
    {
        readonly Dashboard owner;
        readonly ClientSpec spec;
        internal readonly TextBlock versions = LabelOf("", 14, Muted), status = LabelOf("", 14, Teal);
        readonly ProgressBar progress = new() { Minimum = 0, Maximum = 100, Height = 4, Foreground = Teal, BorderThickness = new Thickness(0), Background = Paper };
        readonly Button check, apply, launch, more;
        readonly ComboBox mode;
        internal readonly Border View;
        internal CancellationTokenSource? job;
        internal bool Busy => job != null;
        internal PackageInfo? local;
        internal StorePackage? remote;
        string T(string text) => owner.T(text);

        internal Card(Dashboard window, ClientSpec client)
        {
            owner = window;
            spec = client;
            var name = Brand(spec);
            check = ButtonOf(T("Check|检查|檢查"), () => Check(true));
            launch = ButtonOf(T("Launch|启动|啟動"), () => Open(() => UpdateService.Launch(spec)));
            more = ButtonOf("···", Menu);
            apply = ButtonOf("", Apply, true);
            mode = new ComboBox { ItemsSource = new[] { T("Launch after install|完成后启动|完成後啟動"), T("Install only|完成后不启动|完成後不啟動") },
                SelectedIndex = 0, Padding = new Thickness(8), VerticalContentAlignment = VerticalAlignment.Center, MinHeight = 34 };
            var panel = new StackPanel { Margin = new Thickness(20, 15, 20, 17) };
            panel.Children.Add(Line(name, Row(check, launch, more)));
            versions.Margin = new Thickness(0, 5, 0, 14);
            panel.Children.Add(versions);
            panel.Children.Add(progress);
            var bottom = Line(status, Row(mode, apply));
            bottom.Margin = new Thickness(0, 14, 0, 0);
            panel.Children.Add(bottom);
            View = new Border { Background = White, CornerRadius = new CornerRadius(12), Child = panel, Margin = Gap(14) };
            Render();
        }

        void Open(Action action)
        {
            try { action(); } catch (Exception ex) { Error(ex); }
        }

        void Menu()
        {
            var menu = new ContextMenu { PlacementTarget = more };
            void Add(string title, Action action)
            {
                var item = new MenuItem { Header = title };
                item.Click += (_, _) => Open(action);
                menu.Items.Add(item);
            }
            if (Directory.Exists(spec.Directory)) Add(T("Open folder|打开目录|開啟資料夾"), () => Process.Start("explorer.exe", "\"" + spec.Directory + "\""));
            Add(T("Store page|商店页面|商店頁面"), () => Process.Start("https://apps.microsoft.com/detail/" + spec.StoreId));
            menu.IsOpen = true;
        }

        void Error(Exception ex)
        {
            status.Text = T("Failed|失败|失敗") + " · " + ex.Message;
            status.Foreground = Brushes.Firebrick;
        }

        internal void Render()
        {
            owner.settings.IsEnabled = !owner.Cards.Any(c => c.Busy);
            check.IsEnabled = more.IsEnabled = !Busy;
            launch.IsEnabled = !Busy && local != null;
            apply.Content = Busy ? T("Cancel|取消|取消") : local == null ? T("Install|安装|安裝") : T("Update|更新|更新");
            mode.IsEnabled = !Busy && remote != null && (local == null || remote.Version > local.Version);
            apply.IsEnabled = Busy || mode.IsEnabled;
            versions.Text = T("Installed|本地|本機") + "   " + (local?.Version.ToString() ?? "—") +
                T("        Latest|        最新|        最新") + "   " + (remote?.Version.ToString() ?? "—");
            if (!Busy) { progress.IsIndeterminate = false; progress.Value = 0; }
        }

        internal void Check(bool online)
        {
            remote = null;
            local = null;
            Run(async (http, token) =>
            {
                local = await Task.Run(() => UpdateService.Local(spec));
                if (online) remote = await Task.Run(() => new MicrosoftStoreClient(http).CheckAsync(spec, token));
                status.Text = !online ? "" : local == null ? T("Available|可安装|可安裝") :
                    local.Version < remote!.Version ? T("Update available|有新版本|有新版本") : T("Up to date|已是最新|已是最新");
            });
        }

        void Apply()
        {
            if (job != null) { var current = job; _ = Task.Run(() => { try { current.Cancel(); } catch (ObjectDisposedException) { } }); return; }
            if (remote == null) return;
            var target = remote;
            bool restart = mode.SelectedIndex == 0;
            var prompt = $"{apply.Content} {spec.Name} {target.Version}?\n\n{spec.Directory}\n{mode.SelectedItem}";
            if (local != null) prompt += "\n\n" + T("Running client processes will close. Save your work.|将结束客户端进程，请先保存工作。|將結束用戶端程序，請先儲存工作。");
            if (MessageBox.Show(owner, prompt, "oldwinai", MessageBoxButton.OKCancel, MessageBoxImage.Warning, MessageBoxResult.Cancel) != MessageBoxResult.OK) return;
            Run(async (http, token) =>
            {
                remote = await Task.Run(() => new MicrosoftStoreClient(http).CheckAsync(spec, token));
                if (remote != target || await Task.Run(() => UpdateService.Local(spec)) != local)
                    throw new IOException(T("Version changed. Check again.|版本已变化，请重新检查。|版本已變更，請重新檢查。"));
                ShowProgress(0);
                await Task.Run(() => new UpdateService(http).Install(spec, target, owner.config.Clean,
                    n => owner.Dispatcher.Invoke(() => ShowProgress(n)), token));
                local = await Task.Run(() => UpdateService.Local(spec));
                status.Text = T("Installed|已安装|已安裝");
                if (restart) await Task.Run(() => UpdateService.Launch(spec));
            });
        }

        internal void ShowProgress(int n)
        {
            progress.IsIndeterminate = n == 0;
            progress.Value = n;
            if (n >= 80) apply.IsEnabled = false;
            status.Text = n switch
            {
                0 => T("Resolving package…|正在解析包…|正在解析套件…"),
                < 70 => T("Downloading|下载中|下載中") + $"  {n * 100 / 69}%",
                70 => T("Extracting…|正在解压…|正在解壓縮…"),
                80 => T("Closing client…|正在关闭客户端…|正在關閉用戶端…"),
                _ => T("Installing…|正在安装…|正在安裝…")
            };
        }

        async void Run(Func<HttpClient, CancellationToken, Task> action)
        {
            if (Busy) return;
            using var source = job = new CancellationTokenSource();
            status.Foreground = Teal;
            status.Text = T("Checking…|检查中…|檢查中…");
            progress.IsIndeterminate = true;
            Render();
            try
            {
                using var http = owner.config.Network();
                await action(http, source.Token);
            }
            catch (Exception ex)
            {
                if (source.IsCancellationRequested) status.Text = T("Canceled|已取消|已取消");
                else if (ex is OperationCanceledException) Error(new TimeoutException(T("Timed out|请求超时|請求逾時")));
                else Error(ex);
            }
            finally { job = null; Render(); }
        }
    }
}

