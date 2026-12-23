using System;
using System.IO;
using System.Linq;
using System.Threading;
using System.Net.Http;
using System.Threading.Tasks;
using System.IO.Compression;
using System.Security.Cryptography;
using OldWinAI;
internal static class Checks
{
    static async Task Main(string[] args)
    {
        if (args.Length > 0 && new[] { "--manager-live", "--restart", "--fixture-child", "--restart-test" }.Contains(args[0]))
        {
            try
            {
                if (args[0] == "--manager-live") await ManagerChecks.Live();
                else await ManagerChecks.RestartFixture(args);
            }
            catch (Exception ex) { Console.WriteLine(ex); Environment.ExitCode = 1; }
            return;
        }
        if (args.Contains("--preview")) { try { Preview.Run(); } catch (Exception ex) { Console.WriteLine(ex); Environment.ExitCode = 1; } return; }
        if (args.Contains("--aria-test"))
        {
            var dir = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(dir);
            try
            {
                bool metrics = false;
                await Aria.Download(new Uri("http://127.0.0.1:18982/fixture"), dir, new Settings { Proxy = 2 },
                    t => { Console.WriteLine($"{t.Bytes}/{t.Total} {t.Connections} {t.Rate}"); metrics |= t.Bytes > 0 && t.Rate > 0; }, default);
                if (!metrics || new FileInfo(Path.Combine(dir, "package")).Length != 33554432) throw new Exception("aria2");
                Console.WriteLine("aria2 passed");
            }
            finally { Directory.Delete(dir, true); }
            return;
        }
        if (args.Contains("--live"))
        {
            using (var client = new Settings().Network())
            {
                var store = new MicrosoftStoreClient(client);
                foreach (var spec in new Settings().Clients.Where(s => s.Source is StoreSource))
                {
                    var package = await store.CheckAsync(spec, CancellationToken.None);
                    Console.WriteLine($"{spec.Name}: {package.Version}; SHA256={package.Sha256}");
                    package = await store.ResolveDownloadAsync(package, CancellationToken.None);
                    Console.WriteLine($"Resolved: {package.Url.Host}");
                    using (var http = new Settings().Network())
                    {
                        using (var request = new HttpRequestMessage(HttpMethod.Get, package.Url))
                        {
                            request.Headers.Range = new System.Net.Http.Headers.RangeHeaderValue(0, 3);
                            using (var response = await http.SendAsync(request, HttpCompletionOption.ResponseHeadersRead))
                            {
                                response.EnsureSuccessStatusCode();
                                using (var stream = await response.Content.ReadAsStreamAsync())
                                {
                                    if (response.StatusCode != System.Net.HttpStatusCode.PartialContent || !new BinaryReader(stream).ReadBytes(4).SequenceEqual(new byte[] { 80, 75, 3, 4 })) throw new Exception("CDN");
                                    Console.WriteLine($"Download probe: HTTP {(int)response.StatusCode}; ZIP header verified");
                                }
                            }
                        }
                    }
                }
                return;
            }
        }

        int count = 0;
        void Check(bool value, string name) { if (!value) throw new Exception(name); Console.WriteLine("PASS " + name); count++; }
        object CatalogEntry(string fullName, string format = "Msix") => new { PackageFullName = fullName, PackageFormat = format, HashAlgorithm = "SHA256", Hash = "digest", FulfillmentData = new { WuCategoryId = "fdf7dba1-a7bc-4592-ad8e-04aa3b974675" } };
        var entries = new[] { CatalogEntry("OpenAI.Codex_1.0.0.0_x64__abc"), CatalogEntry("OpenAI.Codex_26.1027.6604.0_x64__abc"), CatalogEntry("OpenAI.Codex_99.0.0.0_arm64__abc"), CatalogEntry("OpenAI.Codex_99.0.0.0_x64_scale-100_abc"), CatalogEntry("Other.App_99.0.0.0_x64__abc"), CatalogEntry("OpenAI.Codex_99.0.0.0_x64__abc", "Emsix") };
        var json = new System.Web.Script.Serialization.JavaScriptSerializer().Serialize(new { Product = new { DisplaySkuAvailabilities = new[] { new { Sku = new { Properties = new { Packages = entries } } } } } });
        var selected = MicrosoftStoreClient.ParseCatalog(json, "OpenAI.Codex");
        Check(selected.Version == new Version(26, 1027, 6604, 0), "catalog numeric ordering, identity, architecture, resource and encrypted-package filtering");
        Check(selected.Sha256 == "digest" && selected.CategoryId == "fdf7dba1-a7bc-4592-ad8e-04aa3b974675", "catalog SHA256 and update category preserved");
        bool noPackage = false;
        try { MicrosoftStoreClient.ParseCatalog(json, "Missing.App"); } catch (InvalidDataException) { noPackage = true; }
        Check(noPackage, "no fabricated version for missing identity");
        Check(MicrosoftStoreClient.IsMicrosoftDownload(new Uri("http://tlu.dl.delivery.mp.microsoft.com/test")), "official HTTP CDN accepted for hash-verified downloads");
        Check(!MicrosoftStoreClient.IsMicrosoftDownload(new Uri("https://delivery.mp.microsoft.com.evil.example/test")), "lookalike CDN host rejected");
        Check(!MicrosoftStoreClient.IsMicrosoftDownload(new Uri("file:///C:/test")), "local file URI rejected");
        var fragments = System.Xml.Linq.XDocument.Parse("<Response><Xml>&lt;UpdateIdentity UpdateID=\"test\" /&gt;&lt;Properties /&gt;</Xml></Response>");
        MicrosoftStoreClient.ExpandFragments(fragments);
        Check(fragments.Descendants("UpdateIdentity").Single().Attribute("UpdateID").Value == "test", "escaped SOAP XML fragments expanded");
        var root = Path.Combine(Path.GetTempPath(), "UpdaterChecks-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);
        try
        {
            Check(Paths.FileIn(root, "app/test.exe") == Path.Combine(root, "app", "test.exe"), "valid nested executable");
            foreach (var path in new[] { "../escape.exe", "app/../../escape.exe", "C:\\escape.exe" })
            {
                bool rejected = false;
                try { Paths.FileIn(root, path); } catch (InvalidDataException) { rejected = true; }
                Check(rejected, "reject archive traversal: " + path);
            }
            File.WriteAllText(Path.Combine(root, "AppxManifest.xml"), "<Package xmlns=\"http://schemas.microsoft.com/appx/manifest/foundation/windows10\"><Identity Name=\"OpenAI.Codex\" Publisher=\"CN=test\" Version=\"26.1027.6604.0\" ProcessorArchitecture=\"x64\"/><Applications><Application Executable=\"app/ChatGPT.exe\"/></Applications></Package>");
            var manifest = UpdateService.ReadManifest(root);
            Check(manifest.Identity == "OpenAI.Codex" && manifest.Version == selected.Version && manifest.Executable == "app/ChatGPT.exe", "manifest version and executable detection");
        }
        finally { Directory.Delete(root, true); }
        foreach (var mode in new[] { 0, 1, 2 })
        {
            using (var client = new Settings { Proxy = mode, Address = "http://127.0.0.1:8080" }.Network())
            {
                Check(client.Timeout.TotalSeconds == 90, "HTTP client creation for proxy mode " + mode);
            }
        }
        bool badProxy = false;
        try { new Settings { Proxy = 1, Address = "http://name:pass@localhost" }.Network().Dispose(); }
        catch (ArgumentException) { badProxy = true; }
        Check(badProxy, "proxy credentials rejected");

        Check(new Settings().Connections == 4, "default aria2 connections");
        foreach (int n in new[] { 1, 4, 16 })
            Check(Aria.Limits(n) == $"--split={n} --max-connection-per-server={n}", "aria2 switches " + n);
        foreach (int n in new[] { 0, 17 })
        {
            bool invalid = false;
            try { new Settings { Connections = n }.Validate(); } catch (InvalidDataException) { invalid = true; }
            Check(invalid, "reject invalid connection count " + n);
        }
        Check(Dashboard.Card.Size(1048576) == 1d.ToString("F1") + " MB" &&
            Dashboard.Card.Size(1024) == 1d.ToString("F1") + " KB", "binary sizes with MB and KB labels");
        await InstallChecks.Run(Check);
        await ManagerChecks.Run(Check);
        Console.WriteLine($"{count} checks passed.");

    }
}
