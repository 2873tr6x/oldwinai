using System;
using System.IO;
using System.Threading;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Controls;
using OldWinAI;

internal static class Preview
{
    public static void Run()
    {
        Exception error = null;
        var thread = new Thread(() =>
        {
            try { Draw(); } catch (Exception e) { error = e; }
        });
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        thread.Join();
        if (error != null) throw error;
    }

    static BitmapFrame Capture(Window window, string name = null)
    {
        var root = (FrameworkElement)window.Content;
        var size = new Size(window.Width - 16, window.Height - 40);
        root.DataContext = window.DataContext;
        root.Measure(size);
        root.Arrange(new Rect(size));
        root.UpdateLayout();
        var output = new RenderTargetBitmap((int)size.Width, (int)size.Height, 96, 96, PixelFormats.Pbgra32);
        var background = new DrawingVisual();
        using (var context = background.RenderOpen()) context.DrawRectangle(window.Background, null, new Rect(size));
        output.Render(background);
        output.Render(root);
        if (name != null)
        {
            var png = new PngBitmapEncoder();
            png.Frames.Add(BitmapFrame.Create(output));
            using (var stream = File.Create("assets/" + name + ".png"))
            {
                png.Save(stream);
            }
        }
        var meta = new BitmapMetadata("gif");
        meta.SetQuery("/grctlext/Delay", (ushort)80);
        return BitmapFrame.Create(output, null, meta, null);
    }

    static Transfer Example(bool extract) => new Transfer {
        Stage = extract ? Transfer.Phase.Extract : Transfer.Phase.Verify,
        Bytes = extract ? 784000000 : 534000000, Total = extract ? 1260000000 : 940000000,
        Files = extract ? 315 : 0, FileCount = extract ? 821 : 0,
        Name = extract ? "app.asar" : null, Elapsed = TimeSpan.FromSeconds(extract ? 12 : 3)
    };

    static void Draw()
    {
        var app = new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
        DashboardChecks.Run();
        var config = new Settings { Language = 1, AutoCheck = false };
        Capture(new Dashboard(config), "welcome");
        foreach (var spec in config.Clients) config.Choices.Add(new Choice { Key = spec.Key, Directory = spec.Directory, Enabled = true });
        var preferences = new Preferences(config);
        Capture(preferences, "settings");
        var about = preferences.AboutDialog();
        about.Height = 274;
        Capture(about, "about");
        var gif = new GifBitmapEncoder();
        for (int language = 1; language <= 3; language++)
        {
            config.Language = language;
            var window = new Dashboard(config);
            int i = 0;
            foreach (var card in window.Cards)
            {
                i++;
                if (i == 1) card.local = new Installed(new Version("26.1027.6604.0"));
                card.remote = new StorePackage("", new Version(i == 1 ? "26.1215.9514.0" : "19.39161.7.0"), null);
                card.Render();
                card.status.Text = (i == 1 ? new[] { "Update available", "有新版本", "有新版本" } : new[] { "Available", "可获取", "可取得" })[language - 1];
            }
            if (!window.Cards[0].CanUpdate || window.Cards[1].CanUpdate) throw new Exception("Update all selection");
            Capture(window, "dashboard-" + language);
            if (language == 2)
                {
                    window.Width = 630;
                    window.Cards[0].local = new Installed(new Version("26.1225.9000.0"));
                    window.Cards[0].status.Text = "本机版本更高";
                    window.Cards[1].local = new Installed(window.Cards[1].remote.Version);
                    window.Cards[1].status.Text = "已是最新";
                    foreach (var item in window.Cards) item.Render();
                    Capture(window, "comparison");
                }
                if (language == 3)
                {
                    foreach (var item in window.Cards)
                    {
                        item.job = new CancellationTokenSource();
                        item.Render();
                    }
                    window.Cards[0].ShowTransfer(Example(false));
                    window.Cards[1].ShowProgress(90);
                    window.Cards[1].ShowTransfer(Example(true));
                    Capture(window, "progress");
                }
                if (language != 1) continue;
            window.Width = 630;
            Capture(window, "compact");
            window.Width = 664;
            window.Cards[1].local = new Installed(new Version("19.38000.1.0"));
            window.Cards[1].status.Text = "Update available";
            window.Cards[1].Render();
            gif.Frames.Add(Capture(window, "batch"));
            foreach (int n in new[] { 10, 25, 41, 56, 69, 70, 90 })
            {
                var first = window.Cards[0];
                if (first.job == null) first.job = new CancellationTokenSource();
                first.Render();
                if (n >= 70) { first.ShowProgress(n); first.ShowTransfer(Example(n == 90)); }
                else first.ShowTransfer(new Transfer { Total = 1052222680, Bytes = 15000000L * n, Connections = 4, Rate = 12000000, Elapsed = TimeSpan.FromSeconds(n) });
                if (n >= 25)
                {
                    var second = window.Cards[1];
                    if (second.job == null) second.job = new CancellationTokenSource();
                    second.Render();
                    second.ShowTransfer(new Transfer { Total = 600000000, Bytes = 8000000L * (n - 19), Connections = 4, Rate = 7000000, Elapsed = TimeSpan.FromSeconds(n - 19) });
                }
                gif.Frames.Add(Capture(window, n == 41 ? "transfers" : null));
            }
        }
        using (var buffer = new MemoryStream())
        {
            gif.Save(buffer);
            var bytes = buffer.ToArray();
            int start = 13 + ((bytes[10] & 128) == 0 ? 0 : 6 << (bytes[10] & 7));
            using (var file = File.Create("assets/parallel.gif"))
            {
                file.Write(bytes, 0, start);
                using (var writer = new BinaryWriter(file))
                {
                    writer.Write(new byte[] { 33, 255, 11 });
                    writer.Write(System.Text.Encoding.ASCII.GetBytes("NETSCAPE2.0"));
                    writer.Write(new byte[] { 3, 1, 0, 0, 0 });
                    file.Write(bytes, start, bytes.Length - start);
                    app.Shutdown();
                }
            }
        }
    }
}
