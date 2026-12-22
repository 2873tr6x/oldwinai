using OldWinAI;
using System;
using System.Net;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using System.IO;
using System.IO.Compression;
using System.Security.Cryptography;
using System.Linq;
using System.Text;

internal sealed class InstallChecks : HttpMessageHandler
{
    public byte[] Bytes = [];
    internal readonly TaskCompletionSource<bool> Entered = new(), Resume = new();

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken token)
    {
        if (request.RequestUri.AbsolutePath == "/pause")
        {
            Entered.TrySetResult(true);
            await Resume.Task;
        }
        return new HttpResponseMessage(HttpStatusCode.OK) { Content = new ByteArrayContent(Bytes) };
    }

    static string Digest(byte[] data)
    {
        using var hash = SHA256.Create();
        return Convert.ToBase64String(hash.ComputeHash(data));
    }

    StorePackage Payload(ClientSpec client, int version, string url = "file")
    {
        using var output = new MemoryStream();
        using (var zip = new ZipArchive(output, ZipArchiveMode.Create, true))
        {
            void Add(string file, string data)
            {
                using var entry = zip.CreateEntry(file).Open();
                var bytes = Encoding.UTF8.GetBytes(data);
                entry.Write(bytes, 0, bytes.Length);
            }
            Add("AppxManifest.xml", $"<Package><Identity Name='{((StoreSource)client.Source).Identity}' Publisher='{((StoreSource)client.Source).Publisher}' Version='{version}.0.0.0' ProcessorArchitecture='x64'/><Application Executable='app/test.exe'/></Package>");
            Add("app/test.exe", version.ToString());
            string map = "";
            if (version == 1)
                foreach (var name in new[] { "stale", "modified" })
                {
                    Add(name, "old");
                    map += $"<File Name='{name}' Size='3'><Block Hash='{Digest(Encoding.UTF8.GetBytes("old"))}'/></File>";
                }
            if (version == 3) Add("app/conflict/test", "new");
            Add("AppxBlockMap.xml", $"<BlockMap HashMethod='http://www.w3.org/2001/04/xmlenc#sha256'>{map}</BlockMap>");
        }
        Bytes = output.ToArray();
        return new StorePackage("test.msix", new Version(version,0,0,0), new Uri("https://delivery.mp.microsoft.com/" + url), Digest(Bytes));
    }

    public static async Task Run(Action<bool,string> check)
    {
        var temp = Path.Combine(Path.GetTempPath(), "oldwinai-" + Guid.NewGuid().ToString("N"));
        var a = Catalog.All[0] with { Directory = Path.Combine(temp,"A") };
        var b = Catalog.All[1] with { Directory = Path.Combine(temp,"B") };
        var third = a with { Key = "fixture", Directory = Path.Combine(temp,"C") };
        var settings = new Settings { Choices = [new Choice { Key = third.Key, Directory = temp, Enabled = true }] };
        using var xml = new MemoryStream();
        var serializer = new System.Xml.Serialization.XmlSerializer(typeof(Settings));
        serializer.Serialize(xml, settings);
        xml.Position = 0;
        var restored = (Settings)serializer.Deserialize(xml);
        var bound = restored.Bind(Catalog.Register(third,b,a));
        bool duplicate = false;
        try { Catalog.Register(a,a); } catch (InvalidDataException) { duplicate = true; }
        check(duplicate, "duplicate module keys rejected");
        check(bound.Length == 3 && bound[0].Directory == temp && restored.Enabled("fixture") && bound[2] == a, "third client settings survive reorder and XML roundtrip");
        var server = new InstallChecks();
        var other = new InstallChecks();
        using var one = new HttpClient(server);
        using var two = new HttpClient(other);
        var installer = new UpdateService(one);
        async Task Reject(StorePackage package, string name)
        {
            bool failed = false;
            try { await installer.Install(a, package, true, _ => {}, default); }
            catch (Exception ex) when (ex is IOException or InvalidDataException or InvalidOperationException) { failed = true; }
            check(failed, name);
        }

        try
        {
            var v1 = server.Payload(a,1,"pause");
            await Reject(new StorePackage("invalid", v1.Version,v1.Url), "missing digest");
            var active = installer.Install(a, v1, true, _ => {}, default);
            await server.Entered.Task;
            await new UpdateService(two).Install(b, other.Payload(b,1), true, _ => {}, default);
            check(!active.IsCompleted && UpdateService.Local(b)?.Version.Major == 1, "B installs while A is paused");
            server.Resume.SetResult(true);
            await active;
            var path = a.Directory;
            File.WriteAllText(Path.Combine(path, "modified"), "new");
            File.WriteAllText(Path.Combine(path, "extra"), "keep");
            await Reject(server.Payload(b,2), "wrong identity");
            var next = server.Payload(a,2);
            await Reject(new StorePackage("bad", next.Version,next.Url,Digest([])), "wrong digest");
            using var cancel = new CancellationTokenSource();
            try { await installer.Install(a, next, true, n => { if (n == 70) cancel.Cancel(); }, cancel.Token); }
            catch (OperationCanceledException) { }
            check(UpdateService.Local(a)?.Version.Major == 1, "cancel before commit");
            await installer.Install(a, next, true, _ => {}, default);
            check(!File.Exists(Path.Combine(path,"stale")) && File.ReadAllText(Path.Combine(path,"extra")) == "keep" &&
                File.ReadAllText(Path.Combine(path,"modified")) == "new", "only unchanged obsolete files removed");
            await Reject(server.Payload(a,1), "no downgrade");
            File.WriteAllText(Path.Combine(path, "app/conflict"), "keep");
            await Reject(server.Payload(a,3), "file/directory collision");
            check(UpdateService.Local(a)?.Version.Major == 2 && File.ReadAllText(Path.Combine(path,"app/test.exe")) == "2", "rollback");
            check(Settings.Detect("zh-HK") == 3 && Settings.Detect("zh-CN") == 2 && Settings.Detect("de-DE") == 1, "language selection");
            check(Paths.Overlap(path, Path.Combine(path, "child")) && !Paths.Overlap(path,b.Directory), "folder overlap");
        }
        finally
        {
            server.Resume.TrySetResult(true);
            for (int i = 0; i < 100 && Directory.Exists(temp) && Directory.EnumerateDirectories(temp,".oldwinai-*").Any(); i++)
                await Task.Delay(50);
            if (Directory.Exists(temp)) Directory.Delete(temp, true);
        }
    }
}
