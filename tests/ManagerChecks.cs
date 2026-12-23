using OldWinAI;
using System;
using System.IO;
using System.Diagnostics;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.IO.Compression;
using System.Security.Cryptography;

internal static class ManagerChecks
{
    static ManagerUpdate Parse(string version, string digest, string repo = "2873tr6x")
    {
        var data = new { tag_name = "v" + version, draft = false, prerelease = false,
            assets = new[] { new { name = "oldwinai-win-x64.zip", digest = "sha256:" + digest,
                browser_download_url = $"https://github.com/{repo}/oldwinai/releases/download/v{version}/oldwinai-win-x64.zip" } } };
        using (var stream = new MemoryStream(Encoding.UTF8.GetBytes(new System.Web.Script.Serialization.JavaScriptSerializer().Serialize(data))))
            return ManagerUpdate.Parse(stream);
    }

    internal static async Task Run(Action<bool, string> check)
    {
        var root = Path.Combine(Path.GetTempPath(), "oldwinai-check-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);
        try
        {
            var package = Path.Combine(root, "package");
            using (var zip = ZipFile.Open(package, ZipArchiveMode.Create))
            {
                zip.CreateEntryFromFile(typeof(ManagerUpdate).Assembly.Location, "oldwinai.exe");
                zip.CreateEntry("tools/aria2/aria2c.exe");
            }
            string hash;
            using (var sha = SHA256.Create()) hash = BitConverter.ToString(sha.ComputeHash(File.ReadAllBytes(package))).Replace("-", "");
            bool rejected = false;
            try { Parse("1.2.3", hash, "other"); } catch (InvalidDataException) { rejected = true; }
            check(rejected, "reject unrelated release URL");
            rejected = false;
            try { Parse("1.2.3", new string('0', 64)).Unpack(root, default); } catch (InvalidDataException) { rejected = true; }
            check(rejected && !File.Exists(Path.Combine(root, "oldwinai.exe")), "reject manager digest before unpacking");
            Parse(ManagerUpdate.Current.ToString(), hash).Unpack(root, default);
            check(File.Exists(Path.Combine(root, "oldwinai.exe")), "verified manager ZIP and assembly version");
        }
        finally { Directory.Delete(root, true); }

        foreach (var mode in new[] { 3, 4 })
        {
            var server = new TcpListener(IPAddress.Loopback, 0);
            server.Start();
            try
            {
                var settings = new Settings { Proxy = mode, Address = Settings.Scheme(mode) + "://" + server.LocalEndpoint };
                using (var http = settings.Network())
                {
                    http.Timeout = TimeSpan.FromSeconds(5);
                    var fixture = Task.Run(() =>
                    {
                        using (var proxy = server.AcceptTcpClient())
                        {
                            proxy.ReceiveTimeout = 5000;
                            var stream = proxy.GetStream();
                            var reader = new BinaryReader(stream);
                            var writer = new BinaryWriter(stream);
                            string host;
                            if (mode == 3)
                            {
                                if (!reader.ReadBytes(3).SequenceEqual(new byte[] { 5, 1, 0 })) throw new IOException();
                                writer.Write(new byte[] { 5, 0 });
                                if (!reader.ReadBytes(4).SequenceEqual(new byte[] { 5, 1, 0, 3 })) throw new IOException();
                                host = Encoding.ASCII.GetString(reader.ReadBytes(reader.ReadByte()));
                                if (reader.ReadByte() != 0 || reader.ReadByte() != 80) throw new IOException();
                                writer.Write(new byte[] { 5, 0, 0, 1, 127, 0, 0, 1, 0, 80 });
                            }
                            else
                            {
                                if (!reader.ReadBytes(9).SequenceEqual(new byte[] { 4, 1, 0, 80, 0, 0, 0, 1, 0 })) throw new IOException();
                                host = "";
                                int b;
                                while ((b = reader.ReadByte()) != 0) host += (char)b;
                                writer.Write(new byte[] { 0, 90, 0, 80, 0, 0, 0, 0 });
                            }
                            if (host != "fixture.delivery.mp.microsoft.com") throw new IOException(host);
                            var request = new StreamReader(stream);
                            if (request.ReadLine() != "GET /test HTTP/1.1") throw new IOException();
                            while (!string.IsNullOrEmpty(request.ReadLine())) { }
                            writer.Write(Encoding.ASCII.GetBytes("HTTP/1.1 200 OK\r\nConnection: close\r\nContent-Length: 2\r\n\r\nOK"));
                        }
                    });
                    var result = await http.GetStringAsync("http://fixture.delivery.mp.microsoft.com/test");
                    await fixture;
                    check(result == "OK", Settings.Scheme(mode) + " loopback handshake and remote DNS");
                }
            }
            finally { server.Stop(); }
        }
    }

    internal static async Task RestartFixture(string[] args)
    {
        var root = AppDomain.CurrentDomain.BaseDirectory;
        if (args[0] == "--restart")
        {
            ManagerUpdate.WaitForExit(args);
            File.WriteAllText(Path.Combine(root, "restarted"), "ok");
            return;
        }
        if (args[0] == "--fixture-child")
        {
            if (!new DirectoryInfo(root).Name.StartsWith("oldwinai-restart-") ||
                Path.GetFileName(typeof(ManagerChecks).Assembly.Location) != "oldwinai.exe") throw new IOException();
            var id = Guid.NewGuid().ToString("N");
            var work = Path.Combine(root, ".oldwinai-update-" + id);
            Directory.CreateDirectory(Path.Combine(work, "tools"));
            File.WriteAllText(Path.Combine(work, "tools", "sample"), "new");
            File.Copy(typeof(ManagerChecks).Assembly.Location, Path.Combine(work, "oldwinai.exe"));
            ManagerUpdate.ReplaceAndRestart(root, id);
            return;
        }
        var folder = Path.Combine(Path.GetTempPath(), "oldwinai-restart-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(Path.Combine(folder, "tools"));
        try
        {
            var exe = Path.Combine(folder, "oldwinai.exe");
            File.Copy(typeof(ManagerChecks).Assembly.Location, exe);
            File.Copy(typeof(ManagerUpdate).Assembly.Location, Path.Combine(folder, "oldwinai.dll"));
            File.WriteAllText(Path.Combine(folder, "tools", "sample"), "old");
            using (var process = Process.Start(new ProcessStartInfo(exe, "--fixture-child")
                { UseShellExecute = false, WorkingDirectory = folder, CreateNoWindow = true }))
            {
                if (!process.WaitForExit(15000) || process.ExitCode != 0) throw new IOException("fixture");
            }
            for (int i = 0; i < 100 && !File.Exists(Path.Combine(folder, "restarted")); i++) await Task.Delay(100);
            if (!File.Exists(Path.Combine(folder, "restarted")) || Directory.GetDirectories(folder, ".oldwinai-*").Any() ||
                File.ReadAllText(Path.Combine(folder, "tools", "sample")) != "new") throw new IOException("restart");
            Console.WriteLine("PASS rename running image, replace tools, restart, cleanup");
        }
        finally
        {
            for (int i = 0; i < 40; i++)
                try { Directory.Delete(folder, true); break; } catch (IOException) { await Task.Delay(100); }
        }
    }

    internal static async Task Live()
    {
        var options = new Settings();
        string proxy = Environment.GetEnvironmentVariable("OLDWINAI_TEST_SOCKS5");
        if (!string.IsNullOrEmpty(proxy)) { options.Proxy = 3; options.Address = proxy; }
        var release = await ManagerUpdate.Check(options, default);
        Console.WriteLine("Latest " + release.Version);
        var dir = Path.Combine(Path.GetTempPath(), "oldwinai-live-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dir);
        try
        {
            await Aria.Download(release.Url, dir, options, null, default);
            release.Unpack(dir, default);
            Console.WriteLine("PASS release download via aria2, SHA-256, ZIP and assembly version");
        }
        finally { Directory.Delete(dir, true); }
    }
}
