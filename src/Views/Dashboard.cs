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
        Button settings;
        internal Button updateAll;
        public Dashboard(Settings options) : base(options)
        {
            Title = "oldwinai";
            Width = 664; Height = Math.Min(588, SystemParameters.WorkArea.Height); MinWidth = 630; MinHeight = 350;
            Build();
            Loaded += (sender, args) => Refresh();
            Closing += (_, e) =>
            {
                if (Cards.Any(c => c.BlocksClose))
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
            var settingsLabel = T("Settings|设置|設定");
            settings = ButtonOf("", () =>
            {
                var dialog = new Preferences(config) { Owner = this };
                if (dialog.ShowDialog() != true) return;
                config = dialog.Result;
                Build();
                Refresh();
            });
            settings.Content = new System.Windows.Shapes.Path
            {
                Data = Geometry.Parse("M9.7,2 H14.3 L15,4.6 17,5.7 19.6,5 22,9 20,11 V13 L22,15 19.6,19 17,18.3 15,19.4 14.3,22 H9.7 L9,19.4 7,18.3 4.4,19 2,15 4,13 V11 L2,9 4.4,5 7,5.7 9,4.6 Z M15.5,12 A3.5,3.5 0 1 1 8.5,12 A3.5,3.5 0 1 1 15.5,12 Z"),
                Stroke = Navy, StrokeThickness = 1.7, StrokeLineJoin = PenLineJoin.Round,
                Width = 20, Height = 20, Stretch = Stretch.Uniform
            };
            // A transparent hit area keeps the gear aligned with the header actions.
            settings.Width = 38;
            settings.Height = 36;
            var hitArea = new FrameworkElementFactory(typeof(Border));
            hitArea.SetValue(Border.BackgroundProperty, Brushes.Transparent);
            hitArea.SetValue(Border.CornerRadiusProperty, new CornerRadius(6));
            var icon = new FrameworkElementFactory(typeof(ContentPresenter));
            icon.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Center);
            icon.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
            hitArea.AppendChild(icon);
            var template = new ControlTemplate(typeof(Button)) { VisualTree = hitArea };
            hitArea.Name = "GearSurface";
            void Highlight(DependencyProperty state, Brush fill)
            {
                var trigger = new Trigger { Property = state, Value = true };
                trigger.Setters.Add(new Setter(Border.BackgroundProperty, fill, "GearSurface"));
                template.Triggers.Add(trigger);
            }
            Highlight(IsMouseOverProperty, Paint("#DFE8F2"));
            Highlight(IsKeyboardFocusedProperty, Paint("#DFE8F2"));
            Highlight(Button.IsPressedProperty, Paint("#CAD5E2"));
            settings.Template = template;
            settings.ToolTip = settingsLabel;
            System.Windows.Automation.AutomationProperties.SetName(settings, settingsLabel);
            var all = ButtonOf(T("Check all|全部检查|全部檢查"), () => Refresh(true));
            updateAll = ButtonOf(T("Update all|全部更新|全部更新"), UpdateAll, true);
            updateAll.IsEnabled = false;
            if (config.FirstRun) all.Visibility = updateAll.Visibility = Visibility.Collapsed;
            var title = Line(Row(new Image { Source = Icon, Width = 40, Height = 40 }, brand),
                Row(all, updateAll, settings));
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
        }

        void Refresh(bool manual = false)
        {
            foreach (var card in Cards.Where(c => !c.Busy)) card.Check(manual || config.AutoCheck);
        }

        void UpdateAll()
        {
            var targets = Cards.Where(c => c.CanUpdate).ToArray();
            if (targets.Length > 0) Confirm(targets);
        }

        void Confirm(params Card[] cards)
        {
            var prompt = string.Join("\n\n", cards.Select(c => c.Summary));
            if (cards.Any(c => c.local != null))
                prompt += "\n\n" + T("Save your work. Running clients will close. Matching files will be overwritten without a backup.|请先保存工作。将关闭对应客户端并覆盖同名文件，不保留备份。|請先儲存工作。將關閉對應用戶端並覆蓋同名檔案，不保留備份。");
            if (MessageBox.Show(this, prompt, "oldwinai", MessageBoxButton.OKCancel, MessageBoxImage.Warning, MessageBoxResult.Cancel) != MessageBoxResult.OK) return;
            foreach (var card in cards) card.StartUpdate();
        }

        internal sealed class Card
        {
            readonly Dashboard owner;
            readonly ClientSpec spec;
            readonly Grid versions = new Grid();
            internal readonly TextBlock status = LabelOf("", 14, Teal);
            readonly TextBlock detail = LabelOf("", 13, Muted);
            readonly ProgressBar progress = new ProgressBar() { Minimum = 0, Maximum = 100, Height = 4, Foreground = Teal, BorderThickness = new Thickness(0), Background = Paper };
            readonly Button check, apply, launch, more;
            readonly ComboBox mode;
            internal readonly Border View;
            internal CancellationTokenSource job;
            internal bool Busy => job != null;
            bool launching;
            internal bool BlocksClose => Busy && !launching;
            internal bool CanUpdate => !Busy && local != null && !local.Incomplete && remote != null && remote.Version > local.Version;
            internal string Summary => $"{apply.Content} {spec.Name} {remote.Version}?\n{spec.Directory}\n{mode.SelectedItem}";
            internal Installed local;
            internal ReleaseInfo remote;
            string T(string text) => owner.T(text);

            internal Card(Dashboard window, ClientSpec client)
            {
                owner = window;
                spec = client;
                var name = Brand(spec);
                check = ButtonOf(T("Check|检查|檢查"), () => Check(true));
                launch = ButtonOf(T("Launch|启动|啟動"), () => Run((http, token) => Launch(true)));
                more = ButtonOf("···", Menu);
                apply = ButtonOf("", Apply, true);
                mode = new ComboBox
                {
                    ItemsSource = new[] { T("Launch when ready|完成后启动|完成後啟動"), T("Do not launch|完成后不启动|完成後不啟動") },
                    SelectedIndex = 0,
                    Padding = new Thickness(8),
                    VerticalContentAlignment = VerticalAlignment.Center,
                    MinHeight = 34
                };
                var panel = new StackPanel { Margin = new Thickness(20, 15, 20, 17) };
                panel.Children.Add(Line(name, Row(check, launch, more)));
                versions.Margin = new Thickness(0, 14, 0, 0);
                versions.ColumnDefinitions.Add(new ColumnDefinition());
                versions.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(40) });
                versions.ColumnDefinitions.Add(new ColumnDefinition());
                progress.Margin = new Thickness(0, 12, 0, 0);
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
                status.Text = (local?.Incomplete == true ? T("Incomplete|解压未完成|解壓縮未完成") : T("Failed|失败|失敗")) + " · " + ex.Message;
                status.Foreground = Brushes.Firebrick;
            }

            Border VersionTile(bool latest, Version value, Version other, bool accent)
            {
                var icon = new System.Windows.Shapes.Path
                {
                    Data = Geometry.Parse(latest
                        ? "M4,13 C0,13 0,6 4,6 C5,0 14,0 15,7 C20,7 20,13 16,13 Z"
                        : "M1,2 H17 V12 H1 Z M9,12 V16 M5,16 H13"),
                    Stroke = accent ? Teal : Muted, StrokeThickness = 1.5,
                    StrokeLineJoin = PenLineJoin.Round, VerticalAlignment = VerticalAlignment.Center,
                    Margin = new Thickness(0, 0, 8, 0)
                };
                var label = LabelOf(latest ? T("Latest|最新|最新") : T("Local|本机|本機"), 13, accent ? Teal : Muted);
                var number = LabelOf("", 17);
                number.Margin = new Thickness(10, 0, 0, 0);
                number.FontFamily = new FontFamily("Consolas");
                if (value == null)
                    number.Text = "—";
                else
                {
                    var parts = value.ToString().Split('.');
                    var baseline = other?.ToString().Split('.');
                    for (int i = 0; i < parts.Length; i++)
                    {
                        if (i > 0) number.Inlines.Add(".");
                        var run = new System.Windows.Documents.Run(parts[i]);
                        if (accent && (baseline == null || i >= baseline.Length || baseline[i] != parts[i]))
                        {
                            run.FontWeight = FontWeights.Bold;
                            run.Foreground = Teal;
                        }
                        number.Inlines.Add(run);
                    }
                }
                var content = new Viewbox
                {
                    Stretch = Stretch.Uniform, StretchDirection = StretchDirection.DownOnly,
                    HorizontalAlignment = HorizontalAlignment.Center,
                    Child = Row(icon, label, number)
                };
                return new Border { Background = accent ? Paint("#E1F7EF") : Paper,
                    Padding = new Thickness(9, 8, 9, 8), CornerRadius = new CornerRadius(8), Child = content };
            }

            void CompareVersions()
            {
                versions.Children.Clear();
                var here = local?.Incomplete == true ? null : local?.Version;
                var there = remote?.Version;
                bool newer = there != null && (here == null || there > here);
                bool ahead = here != null && there != null && here > there;
                versions.Children.Add(VersionTile(false, here, there, ahead));
                var right = VersionTile(true, there, here, newer);
                Grid.SetColumn(right, 2);
                versions.Children.Add(right);
                string glyph = there == null ? "M3,9 H6 M10,9 H13 M17,9 H20" :
                    here == null ? "M11,1 V13 M6,8 L11,13 L16,8 M3,14 V17 H19 V14" :
                    newer ? "M2,9 H20 M14,3 L20,9 L14,15" :
                    ahead ? "M20,9 H2 M8,3 L2,9 L8,15" : "M3,9 L9,15 L19,3";
                var symbol = new System.Windows.Shapes.Path
                {
                    Data = Geometry.Parse(glyph), HorizontalAlignment = HorizontalAlignment.Center,
                    VerticalAlignment = VerticalAlignment.Center, Stroke = there == null ? Muted : Teal,
                    StrokeThickness = 2, StrokeLineJoin = PenLineJoin.Round, StrokeStartLineCap = PenLineCap.Round,
                    StrokeEndLineCap = PenLineCap.Round
                };
                Grid.SetColumn(symbol, 1);
                versions.Children.Add(symbol);
            }

            internal void Render()
            {
                owner.settings.IsEnabled = !owner.Cards.Any(c => c.Busy);
                owner.settings.Opacity = owner.settings.IsEnabled ? 1 : 0.45;
                owner.updateAll.IsEnabled = owner.Cards.Any(c => c.CanUpdate)
                    && !owner.Cards.Any(c => c.Busy && c.remote == null);
                check.IsEnabled = more.IsEnabled = !Busy;
                launch.IsEnabled = !Busy && local != null && !local.Incomplete;
                apply.Content = Busy ? T("Cancel|取消|取消") : local?.Incomplete == true ? T("Retry|重试|重試") : local == null ? T("Get|获取|取得") : T("Update|更新|更新");
                mode.IsEnabled = CanUpdate || !Busy && remote != null && (local == null || local.Incomplete && remote.Version >= local.Version);
                apply.IsEnabled = Busy || mode.IsEnabled;
                CompareVersions();
                progress.Visibility = Busy ? Visibility.Visible : Visibility.Collapsed;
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
                    status.Text = local?.Incomplete == true ? T("Incomplete|解压未完成|解壓縮未完成") : !online ? "" : local == null ? T("Available|可获取|可取得") :
                        local.Version < remote.Version ? T("Update available|有新版本|有新版本") :
                        local.Version > remote.Version ? T("Newer locally|本机版本更高|本機版本較新") : T("Up to date|已是最新|已是最新");
                });
            }

            void Apply()
            {
                if (job != null) { var current = job; _ = Task.Run(() => { try { current.Cancel(); } catch (ObjectDisposedException) { } }); return; }
                if (mode.IsEnabled) owner.Confirm(this);
            }

            async Task Launch(bool refresh = false)
            {
                status.Text = T("Launching…|正在启动…|正在啟動…");
                launching = true;
                apply.IsEnabled = false;
                progress.Visibility = detail.Visibility = Visibility.Collapsed;
                try
                {
                    var current = local;
                    await Task.Run(() =>
                    {
                        if (refresh && !Equals(spec.Source.Local(spec), current))
                            throw new IOException(T("Version changed. Check again.|版本已变化，请重新检查。|版本已變更，請重新檢查。"));
                        spec.Source.Launch(spec, current);
                    });
                    status.Text = T("Launch requested|已请求启动|已要求啟動");
                }
                catch (Exception ex)
                {
                    Error(new IOException(T("Launch|启动|啟動") + " · " + ex.Message));
                }
                finally { launching = false; }
            }

            internal void StartUpdate()
            {
                if (!mode.IsEnabled) return;
                var target = remote;
                bool restart = mode.SelectedIndex == 0;
                Run(async (http, token) =>
                {
                    remote = await Task.Run(() => spec.Source.Check(http, spec, token));
                    if (!Equals(remote, target) || !Equals(await Task.Run(() => spec.Source.Local(spec)), local))
                        throw new IOException(T("Version changed. Check again.|版本已变化，请重新检查。|版本已變更，請重新檢查。"));
                    ShowProgress(0);
                    bool writing = false;
                    try
                    {
                        local = await Task.Run(() => spec.Source.Install(http, spec, target, owner.config.Clean,
                            n => { writing |= n == 90; owner.Dispatcher.Invoke(() => ShowProgress(n)); }, token));
                    }
                    catch when (writing)
                    {
                        local = null;
                        local = await Task.Run(() => spec.Source.Local(spec));
                        throw;
                    }
                    if (restart) await Launch();
                    else status.Text = T("Ready|已就绪|已就緒");
                });
            }

            internal void ShowTransfer(Transfer data)
            {
                double percent = data.Total > 0 ? 100d * data.Bytes / data.Total : 0;
                progress.IsIndeterminate = data.Total <= 0;
                progress.Value = percent;
                if (data.Stage != Transfer.Phase.Download)
                {
                    bool verify = data.Stage == Transfer.Phase.Verify;
                    var phase = verify ? T("Verifying SHA-256|校验 SHA-256|驗證 SHA-256") :
                        T("Extracting|正在解压|正在解壓縮");
                    status.Text = $"{phase}  {percent:F1}%";
                    string count = $"{data.Files:N0} / {data.FileCount:N0}" + T(" files| 个文件| 個檔案");
                    string volume = $"{Size(data.Bytes)} / {Size(data.Total)}";
                    detail.Visibility = Visibility.Visible;
                    detail.Margin = new Thickness(0, 8, 0, 0);
                    detail.TextWrapping = TextWrapping.NoWrap;
                    detail.TextTrimming = TextTrimming.CharacterEllipsis;
                    detail.Text = (verify ? volume : volume + "    ·    " + count)
                        + "    ·    " + T("Elapsed |已用 |已用 ") + Duration(data.Elapsed.TotalSeconds)
                        + (string.IsNullOrEmpty(data.Name) ? "" : "    ·    " + data.Name);
                    return;
                }
                detail.TextWrapping = TextWrapping.Wrap;
                string total = data.Total > 0 ? Size(data.Total) : "—";
                string eta = data.Rate > 0 && data.Total > data.Bytes ? Duration((data.Total - data.Bytes) / data.Rate) : "—";
                status.Text = T("Downloading|下载中|下載中") + (data.Total > 0 ? $"  {percent:F1}%" : "") + $"    {Size(data.Rate)}/s";
                detail.Visibility = Visibility.Visible;
                detail.Margin = new Thickness(0, 8, 0, 0);
                detail.Text = $"{Size(data.Bytes)} / {total}    ·    aria2 × {data.Connections}    ·    " +
                    T("Elapsed |已用 |已用 ") + Duration(data.Elapsed.TotalSeconds) + "    ·    " +
                    T("ETA |剩余 |剩餘 ") + eta;
            }

            internal static string Size(double bytes) => bytes >= 1048576 ? $"{bytes / 1048576:F1} MB" : $"{bytes / 1024:F1} KB";
            static string Duration(double seconds) => $"{(long)seconds / 60:00}:{(long)seconds % 60:00}";

            internal void ShowProgress(int n)
            {
                detail.Visibility = Visibility.Collapsed;
                progress.IsIndeterminate = true;
                progress.Value = 0;
                if (n >= 80) apply.IsEnabled = false;
                switch (n)
                {
                    case 0: status.Text = T("Resolving package…|正在解析包…|正在解析套件…"); break;
                    case 70: status.Text = T("Checking files…|正在检查文件…|正在檢查檔案…"); break;
                    case 80: status.Text = T("Closing client…|正在关闭客户端…|正在關閉用戶端…"); break;
                    case 90: status.Text = T("Extracting…|正在解压…|正在解壓縮…"); break;
                }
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
                        if (ex is InvalidDataException && ex.Message == "SHA-256") Error(new InvalidDataException(T("SHA-256 mismatch|SHA-256 不匹配|SHA-256 不符")));
                        else if (source.IsCancellationRequested) status.Text = T("Canceled|已取消|已取消");
                        else if (ex is OperationCanceledException) Error(new TimeoutException(T("Timed out|请求超时|請求逾時")));
                        else Error(ex);
                    }
                    finally { job = null; Render(); }
                }
            }
        }
    }

}
