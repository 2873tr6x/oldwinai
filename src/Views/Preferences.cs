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

    internal sealed class Preferences : Surface
    {
        void ShowAbout() => AboutDialog().ShowDialog();

        internal Window AboutDialog()
        {
            var dialog = new Window
            {
                Owner = IsLoaded ? this : null, Icon = Icon, Title = T("About oldwinai|关于 oldwinai|關於 oldwinai"),
                WindowStartupLocation = WindowStartupLocation.CenterOwner, Background = Paper,
                ResizeMode = ResizeMode.NoResize, Width = 460, SizeToContent = SizeToContent.Height,
                FontFamily = FontFamily, FontSize = 14, ShowInTaskbar = false
            };
            var panel = new StackPanel { Margin = new Thickness(24) };
            var name = LabelOf("  oldwinai", 24);
            name.FontWeight = FontWeights.Bold;
            panel.Children.Add(Row(new Image { Source = Icon, Width = 40, Height = 40 }, name,
                LabelOf("    v" + ManagerUpdate.Current, 15, Muted)));
            var platform = LabelOf("Windows x64   ·   .NET Framework 4.7.2   ·   MIT", 13, Muted);
            platform.Margin = new Thickness(0, 12, 0, 20);
            panel.Children.Add(platform);
            var status = LabelOf(T("Checking…|检查中…|檢查中…"), 14, Teal);
            panel.Children.Add(status);
            var progress = new ProgressBar { Height = 4, Foreground = Teal, IsIndeterminate = true, Margin = new Thickness(0, 10, 0, 0) };
            panel.Children.Add(progress);
            ManagerUpdate available = null;
            CancellationTokenSource cancel = null;
            bool downloading = false, committing = false;
            var closeLabel = T("Close|关闭|關閉");
            var close = ButtonOf(closeLabel, dialog.Close);
            close.IsCancel = true;
            Button update = null;
            string check = T("Check again|重新检查|重新檢查");

            async Task Run()
            {
                update.IsEnabled = false;
                status.Foreground = Teal;
                progress.Visibility = Visibility.Visible;
                progress.IsIndeterminate = true;
                bool restart = false;
                cancel = new CancellationTokenSource();
                var token = cancel.Token;
                try
                {
                    if (available == null)
                    {
                        status.Text = T("Checking…|检查中…|檢查中…");
                        var release = await Task.Run(() => ManagerUpdate.Check(config, token));
                        if (release.Version > ManagerUpdate.Current)
                        {
                            available = release;
                            status.Text = T("Available|发现新版本|發現新版本") + "   v" + release.Version;
                            update.Content = T("Update & restart|更新并重启|更新並重新啟動");
                        }
                        else status.Text = T("Up to date|已是最新|已是最新");
                        return;
                    }
                    downloading = true;
                    close.Content = T("Cancel|取消|取消");
                    status.Text = T("Downloading…|正在下载…|正在下載…");
                    await Task.Run(() => available.Apply(config, data => Dispatcher.Invoke(() =>
                    {
                        if (data == null)
                        {
                            status.Text = T("Verifying SHA-256…|校验 SHA-256…|驗證 SHA-256…");
                            progress.IsIndeterminate = true;
                            return;
                        }
                        if (data.Total <= 0) return;
                        progress.IsIndeterminate = false;
                        progress.Value = data.Bytes * 100d / data.Total;
                        status.Text = $"{progress.Value:F1}%   {Dashboard.Card.Size(data.Bytes)} / {Dashboard.Card.Size(data.Total)}   ·   {Dashboard.Card.Size(data.Rate)}/s";
                    }), () => Dispatcher.Invoke(() =>
                    {
                        token.ThrowIfCancellationRequested();
                        committing = true;
                        close.IsEnabled = false;
                        status.Text = T("Restarting…|正在重启…|正在重新啟動…");
                    }), token));
                    restart = true;
                }
                catch (OperationCanceledException)
                {
                    status.Text = cancel.IsCancellationRequested ? T("Canceled|已取消|已取消") : T("Timed out|请求超时|請求逾時");
                }
                catch (Exception ex)
                {
                    status.Text = T("Failed|失败|失敗") + " · " + ex.Message;
                    status.Foreground = Brushes.Firebrick;
                }
                finally
                {
                    downloading = committing = false;
                    progress.Visibility = Visibility.Collapsed;
                    close.Content = closeLabel;
                    close.IsEnabled = update.IsEnabled = true;
                    cancel.Dispose();
                    cancel = null;
                }
                if (restart) Application.Current.Shutdown();
            }

            update = ButtonOf(check, async () => await Run(), true);
            update.IsEnabled = false;
            var actions = Row(ButtonOf("GitHub", () =>
            {
                try { Process.Start("https://github.com/2873tr6x/oldwinai/releases/latest"); }
                catch (System.ComponentModel.Win32Exception ex) { MessageBox.Show(dialog, ex.Message, "GitHub"); }
            }), close, update);
            actions.HorizontalAlignment = HorizontalAlignment.Right;
            actions.Margin = new Thickness(0, 22, 0, 0);
            panel.Children.Add(actions);
            dialog.Content = panel;
            dialog.Loaded += async (_, e) => await Run();
            dialog.Closing += (_, e) =>
            {
                e.Cancel = downloading;
                if (!committing) cancel?.Cancel();
            };
            return dialog;
        }

        public Settings Result;
        public Preferences(Settings settings) : base(settings)
        {
            Title = T("Settings|设置|設定");
            WindowStartupLocation = WindowStartupLocation.CenterOwner;
            Width = 570;
            MinWidth = 440;
            Height = Math.Min(730, SystemParameters.WorkArea.Height);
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

            var language = new ComboBox
            {
                ItemsSource = new[] { T("System|跟随系统|跟隨系統"), "English", "简体中文", "繁體中文" },
                SelectedIndex = config.Language,
                Padding = new Thickness(8)
            };
            Field(T("Language|语言|語言"), language);
            TextBox Folder(ClientSpec spec, CheckBox enabled)
            {
                var box = new TextBox { Text = spec.Directory, Padding = new Thickness(6), VerticalContentAlignment = VerticalAlignment.Center };
                enabled.Margin = new Thickness(0, 0, 10, 0);
                var heading = Row(enabled, Brand(spec));
                heading.Margin = Gap(5);
                panel.Children.Add(heading);
                var field = Line(box, ButtonOf(T("Browse…|浏览…|瀏覽…"), () =>
                {
                    using (var dialog = new System.Windows.Forms.FolderBrowserDialog { SelectedPath = box.Text, Description = spec.Name })
                    {
                        if (dialog.ShowDialog() == System.Windows.Forms.DialogResult.OK) box.Text = dialog.SelectedPath;
                    }
                }));
                field.Margin = Gap(13);
                panel.Children.Add(field);
                return box;
            }
            var folders = new List<(ClientSpec Client, CheckBox Enabled, TextBox Path)>();
            foreach (var client in config.Clients)
            {
                var toggle = new CheckBox { IsChecked = config.Enabled(client.Key), VerticalAlignment = VerticalAlignment.Center };
                folders.Add((client, toggle, Folder(client, toggle)));
            }
            var proxy = new ComboBox
            {
                Padding = new Thickness(8),
                SelectedIndex = config.Proxy,
                ItemsSource = new[] { T("System|系统代理|系統代理"), T("Custom HTTP|自定义 HTTP|自訂 HTTP"), T("Direct|不使用代理|不使用代理"), "SOCKS5", "SOCKS4a" }
            };
            proxy.SelectedIndex = config.Proxy;
            Field(T("Proxy|网络代理|網路代理"), proxy);
            var address = new TextBox { Padding = new Thickness(6), Text = config.Address, Margin = Gap(16) };
            var proxyLabel = LabelOf("", 14, Muted);
            proxyLabel.Margin = Gap(5);
            panel.Children.Add(proxyLabel);
            panel.Children.Add(address);
            void ProxyChanged()
            {
                var scheme = Settings.Scheme(proxy.SelectedIndex);
                address.IsEnabled = proxy.SelectedIndex == 1 || proxy.SelectedIndex >= 3;
                proxyLabel.Text = scheme + "://host:port";
                if (address.IsEnabled && address.Text.Contains("://"))
                    address.Text = scheme + address.Text.Substring(address.Text.IndexOf("://", StringComparison.Ordinal));
            }
            proxy.SelectionChanged += (_, e) => ProxyChanged();
            ProxyChanged();
            var connections = new ComboBox { ItemsSource = Enumerable.Range(1, 16), SelectedIndex = config.Connections - 1, Padding = new Thickness(8) };
            Field(T("aria2 connections per client|aria2 下载线程数（每个客户端）|aria2 下載執行緒數（每個用戶端）"), connections);
            var check = new CheckBox { Content = T("Check versions at startup|启动时检查版本|啟動時檢查版本"), IsChecked = config.AutoCheck, Margin = Gap(12) };
            var clean = new CheckBox { Content = T("Remove obsolete package files|清理旧版包文件|清理舊版套件檔案"), IsChecked = config.Clean, Margin = Gap(22) };
            panel.Children.Add(check);
            panel.Children.Add(clean);
            var actions = Row(ButtonOf(T("Cancel|取消|取消"), Close), ButtonOf(T("Save|保存|儲存"), () =>
            {
                try
                {
                    if (!folders.Any(f => f.Enabled.IsChecked == true))
                        throw new ArgumentException(T("Select a client|请选择客户端|請選擇用戶端"));
                    var next = new Settings
                    {
                        Choices = folders.Select(f => new Choice
                        {
                            Key = f.Client.Key,
                            Directory = f.Path.Text.Trim(),
                            Enabled = f.Enabled.IsChecked == true
                        }).ToList(),
                        Language = language.SelectedIndex,
                        Connections = connections.SelectedIndex + 1,
                        Proxy = proxy.SelectedIndex,
                        Address = address.Text.Trim(),
                        AutoCheck = check.IsChecked == true,
                        Clean = clean.IsChecked == true
                    };
                    if (!next.CustomProxy) next.Address = "";
                    next.Save();
                    Result = next;
                    DialogResult = true;
                }
                catch (Exception ex) { MessageBox.Show(this, ex.Message, T("Check settings|请检查设置|請檢查設定")); }
            }, true));
            actions.HorizontalAlignment = HorizontalAlignment.Right;
            var about = ButtonOf(T("About|关于|關於"), ShowAbout);
            about.Margin = new Thickness(0);
            about.HorizontalAlignment = HorizontalAlignment.Left;
            panel.Children.Add(Line(about, actions));
        }
    }

}
