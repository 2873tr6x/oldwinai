using System.Threading.Tasks;
using System.Threading;
using System.Net.Http;
using System.Collections.Generic;
using System.Linq;
using System.IO;
using System;
using System.Net;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Diagnostics;
using System.Windows.Threading;

namespace OldWinAI
{

    internal sealed class Dashboard : Surface
    {
        internal readonly List<Card> Cards = new List<Card>();
        Button settings = null;
        public Dashboard(Settings options) : base(options)
        {
            Title = "oldwinai";
            Width = 752; Height = 562; MinWidth = 630; MinHeight = 350;
            Build();
            Loaded += (sender, args) => Refresh();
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
                config = dialog.Result;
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
                    path.Margin = new Thickness(42, 5, 0, 0);
                    content.Children.Add(path);
                    var choice = new CheckBox { Content = content, Padding = new Thickness(14, 0, 0, 0), VerticalContentAlignment = VerticalAlignment.Center };
                    choices.Add(choice);
                    panel.Children.Add(new Border { Background = White, Child = choice, CornerRadius = new CornerRadius(12), Padding = new Thickness(22, 16, 22, 16), Margin = Gap(14) });
                }
                var start = ButtonOf(T("Continue|继续|繼續"), () =>
                {
                    var previous = config.Choices;
                    config.Choices = config.Clients.Select((c, i) => new Choice
                    {
                        Key = c.Key,
                        Directory = c.Directory,
                        Enabled = choices[i].IsChecked == true
                    }).ToList();
                    try { config.Save(); }
                    catch (Exception ex) { config.Choices = previous; MessageBox.Show(this, ex.Message); return; }
                    Build();
                    Refresh();
                }, true);
                start.HorizontalAlignment = HorizontalAlignment.Right;
                start.IsEnabled = false;
                foreach (var box in choices) box.Click += (sender, args) => start.IsEnabled = choices.Any(c => c.IsChecked == true);
                panel.Children.Add(start);
                return;
            }
            foreach (var spec in config.Clients.Where(c => config.Enabled(c.Key)))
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
            readonly TextBlock detail = LabelOf("", 13, Muted);
            readonly ProgressBar progress = new ProgressBar() { Minimum = 0, Maximum = 100, Height = 4, Foreground = Teal, BorderThickness = new Thickness(0), Background = Paper };
            readonly Button check, apply, launch, more;
            readonly ComboBox mode;
            internal readonly Border View;
            internal CancellationTokenSource job;
            internal bool Busy => job != null;
            internal Installed local;
            internal ReleaseInfo remote;
            string T(string text) => owner.T(text);

            internal Card(Dashboard window, ClientSpec client)
            {
                owner = window;
                spec = client;
                var name = Brand(spec);
                check = ButtonOf(T("Check|检查|檢查"), () => Check(true));
                launch = ButtonOf(T("Launch|启动|啟動"), () => Open(() => spec.Source.Launch(spec)));
                more = ButtonOf("···", Menu);
                apply = ButtonOf("", Apply, true);
                mode = new ComboBox
                {
                    ItemsSource = new[] { T("Launch after install|完成后启动|完成後啟動"), T("Install only|完成后不启动|完成後不啟動") },
                    SelectedIndex = 0,
                    Padding = new Thickness(8),
                    VerticalContentAlignment = VerticalAlignment.Center,
                    MinHeight = 34
                };
                var panel = new StackPanel { Margin = new Thickness(20, 15, 20, 17) };
                panel.Children.Add(Line(name, Row(check, launch, more)));
                versions.Margin = new Thickness(0, 5, 0, 14);
                panel.Children.Add(versions);
                panel.Children.Add(progress);
                detail.Visibility = Visibility.Collapsed;
                panel.Children.Add(detail);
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
                    item.Click += (sender, args) => Open(action);
                    menu.Items.Add(item);
                }
                if (Directory.Exists(spec.Directory)) Add(T("Open folder|打开目录|開啟資料夾"), () => Process.Start("explorer.exe", "\"" + spec.Directory + "\""));
                Add(T("Product page|产品页面|產品頁面"), () => Process.Start(spec.Source.ProductPage));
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
                if (!Busy) { detail.Visibility = Visibility.Collapsed; progress.IsIndeterminate = false; progress.Value = 0; }
            }

            internal void Check(bool online)
            {
                remote = null;
                local = null;
                Run(async (http, token) =>
                {
                    local = await Task.Run(() => spec.Source.Local(spec));
                    Render();
                    if (online) remote = await Task.Run(() => spec.Source.Check(http, spec, token));
                    status.Text = !online ? "" : local == null ? T("Available|可安装|可安裝") :
                        local.Version < remote.Version ? T("Update available|有新版本|有新版本") : T("Up to date|已是最新|已是最新");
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
                    remote = await Task.Run(() => spec.Source.Check(http, spec, token));
                    if (!Equals(remote, target) || !Equals(await Task.Run(() => spec.Source.Local(spec)), local))
                        throw new IOException(T("Version changed. Check again.|版本已变化，请重新检查。|版本已變更，請重新檢查。"));
                    ShowProgress(0);
                    await Task.Run(() => spec.Source.Install(http, spec, target, owner.config.Clean,
                        n => owner.Dispatcher.Invoke(() => ShowProgress(n)), token));
                    local = await Task.Run(() => spec.Source.Local(spec));
                    status.Text = T("Installed|已安装|已安裝");
                    if (restart) await Task.Run(() => spec.Source.Launch(spec));
                });
            }

            internal void ShowTransfer(Transfer data)
            {
                if (data.Verifying)
                {
                    detail.Visibility = Visibility.Collapsed;
                    status.Text = T("Verifying SHA-256…|正在校验 SHA-256…|正在驗證 SHA-256…");
                    progress.IsIndeterminate = true;
                    return;
                }
                double percent = data.Total > 0 ? 100d * data.Bytes / data.Total : 0;
                progress.IsIndeterminate = data.Total <= 0;
                progress.Value = percent;
                string total = data.Total > 0 ? Size(data.Total) : "—";
                string eta = data.Rate > 0 && data.Total > data.Bytes ? Duration((data.Total - data.Bytes) / data.Rate) : "—";
                status.Text = T("Downloading|下载中|下載中") + (data.Total > 0 ? $"  {percent:F1}%" : "") + $"    {Size(data.Rate)}/s";
                detail.Visibility = Visibility.Visible;
                detail.Margin = new Thickness(0, 8, 0, 0);
                detail.Text = $"{Size(data.Bytes)} / {total}    ·    aria2 × {data.Connections}    ·    " +
                    T("Elapsed |已用 |已用 ") + Duration(data.Elapsed.TotalSeconds) + "    ·    " +
                    T("ETA |剩余 |剩餘 ") + eta;
            }

            static string Size(double bytes) => bytes >= 1048576 ? $"{bytes / 1048576:F1} MiB" : $"{bytes / 1024:F1} KiB";
            static string Duration(double seconds) => $"{(long)seconds / 60:00}:{(long)seconds % 60:00}";

            internal void ShowProgress(int n)
            {
                detail.Visibility = Visibility.Collapsed;
                progress.IsIndeterminate = n == 0;
                progress.Value = n;
                if (n >= 80) apply.IsEnabled = false;
                status.Text = n == 0 ? T("Resolving package…|正在解析包…|正在解析套件…") : n < 70 ? T("Downloading|下载中|下載中") : n == 70 ? T("Extracting…|正在解压…|正在解壓縮…") : n == 80 ? T("Closing client…|正在关闭客户端…|正在關閉用戶端…") : T("Installing…|正在安装…|正在安裝…");
            }

            async void Run(Func<HttpClient, CancellationToken, Task> action)
            {
                if (Busy) return;
                using (var source = job = new CancellationTokenSource())
                {
                    status.Foreground = Teal;
                    status.Text = T("Checking…|检查中…|檢查中…");
                    progress.IsIndeterminate = true;
                    Render();
                    try
                    {
                        using (var http = owner.config.Network())
                        {
                            http.Changed = data => owner.Dispatcher.Invoke(() => ShowTransfer(data));
                            await action(http, source.Token);
                        }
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
    }

}
