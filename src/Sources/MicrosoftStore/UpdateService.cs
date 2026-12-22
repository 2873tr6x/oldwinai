using System.Threading.Tasks;
using System.Threading;
using System.Net.Http;
using System.Collections.Generic;
using System.Linq;
using System.IO;
using System;
using System.Diagnostics;
using System.IO.Compression;
using System.Security.Cryptography;
using System.Xml.Linq;

namespace OldWinAI
{

    public sealed class UpdateService
    {
        readonly HttpClient http;
        readonly Func<Uri, string, Settings, Action<Transfer>, CancellationToken, Task> download;
        public UpdateService(HttpClient http) : this(http, Aria.Download) { }
        internal UpdateService(HttpClient http, Func<Uri, string, Settings, Action<Transfer>, CancellationToken, Task> download)
        {
            this.http = http;
            this.download = download;
        }
        public static PackageInfo ReadManifest(string root)
        {
            var doc = XDocument.Load(Paths.FileIn(root, "AppxManifest.xml"));
            var id = doc.Root.Elements().Single(e => e.Name.LocalName == "Identity");
            var app = doc.Descendants().First(e => e.Name.LocalName == "Application" && e.Attribute("Executable") != null);
            return new PackageInfo((string)id.Attribute("Name"), (string)id.Attribute("Publisher"),
                Version.Parse((string)id.Attribute("Version")), (string)id.Attribute("ProcessorArchitecture") ?? "",
                (string)app.Attribute("Executable"));
        }

        static string Verify(ClientSpec client, PackageInfo info, string root)
        {
            var exe = Paths.FileIn(root, info.Executable);
            var source = (StoreSource)client.Source;
            if (info.Identity != source.Identity || info.Architecture != "x64" ||
                info.Publisher != source.Publisher || !exe.EndsWith(".exe", StringComparison.OrdinalIgnoreCase) ||
                !File.Exists(exe)) throw new InvalidDataException(source.Identity + " · AppxManifest.xml");
            return exe;
        }

        public static PackageInfo Local(ClientSpec client)
        {
            var dir = Paths.Root(client.Directory);
            if (!Directory.Exists(dir) || !Directory.EnumerateFileSystemEntries(dir).Any()) return null;
            var info = ReadManifest(dir);
            Verify(client, info, dir);
            return info;
        }

        public static void Launch(ClientSpec client)
        {
            var exe = Verify(client, Local(client) ?? throw new FileNotFoundException(), client.Directory);
            Process.Start(new ProcessStartInfo(exe) { WorkingDirectory = Path.GetDirectoryName(exe), UseShellExecute = false });
        }

        public async Task Install(ClientSpec client, StorePackage package, bool clean,
            Action<int> report, CancellationToken token)
        {
            var root = Paths.Root(client.Directory);
            var old = Local(client);
            if (old != null && old.Version >= package.Version) throw new InvalidOperationException(old.Version.ToString());
            package = await new MicrosoftStoreClient(http).ResolveDownloadAsync(package, token);
            var work = Path.Combine(Path.GetDirectoryName(root), ".oldwinai-" + Guid.NewGuid().ToString("N"));
            var stage = Path.Combine(work, "new");
            var backup = Path.Combine(work, "old");
            Directory.CreateDirectory(stage);
            bool preserve = false;
            try
            {
                var network = http as DownloadClient;
                await download(package.Url, work, network?.Options ?? new Settings(), network?.Changed, token);
                var timer = Stopwatch.StartNew();
                long last = -200;
                void Update(Transfer.Phase phase, long current, long total, int done = 0, int count = 0, string path = null, bool force = false)
                {
                    // Limit synchronous dispatcher calls even for archives with many small files.
                    if (!force && timer.ElapsedMilliseconds - last < 150) return;
                    last = timer.ElapsedMilliseconds;
                    network?.Changed?.Invoke(new Transfer {
                        Stage = phase, Bytes = current, Total = total, Files = done,
                        FileCount = count, Name = Path.GetFileName(path), Elapsed = timer.Elapsed
                    });
                }
                using (var archive = new FileStream(Path.Combine(work, "package"), FileMode.Open, FileAccess.Read, FileShare.None))
                {
                    Update(Transfer.Phase.Verify, 0, archive.Length, force: true);
                    using (var sha = SHA256.Create())
                    {
                        var buffer = new byte[262144];
                        int n;
                        while ((n = archive.Read(buffer, 0, buffer.Length)) > 0)
                        {
                            token.ThrowIfCancellationRequested();
                            sha.TransformBlock(buffer, 0, n, null, 0);
                            Update(Transfer.Phase.Verify, archive.Position, archive.Length, force: archive.Position == archive.Length);
                        }
                        sha.TransformFinalBlock(Array.Empty<byte>(), 0, 0);
                        if (Convert.ToBase64String(sha.Hash) != package.Sha256) throw new InvalidDataException("SHA-256");
                    }
                    report(70);
                    archive.Position = 0;
                    using (var zip = new ZipArchive(archive, ZipArchiveMode.Read))
                    {
                        var entries = zip.Entries.Where(e => !e.FullName.EndsWith("/") && !e.FullName.EndsWith("\\")).ToArray();
                        long total = entries.Sum(e => e.Length), written = 0;
                        int completed = 0;
                        var chunk = new byte[131072];
                        timer.Restart();
                        Update(Transfer.Phase.Extract, 0, total, 0, entries.Length, force: true);
                        foreach (var entry in zip.Entries)
                        {
                            token.ThrowIfCancellationRequested();
                            var name = entry.FullName.TrimEnd('/', '\\');
                            var dest = Paths.FileIn(stage, name);
                            if (entry.FullName.Length != name.Length) continue;
                            Directory.CreateDirectory(Path.GetDirectoryName(dest));
                            using (var input = entry.Open())
                            {
                                using (var output = new FileStream(dest, FileMode.CreateNew))
                                {
                                    int read;
                                    while ((read = await input.ReadAsync(chunk, 0, chunk.Length, token)) > 0)
                                    {
                                        await output.WriteAsync(chunk, 0, read, token);
                                        written += read;
                                        Update(Transfer.Phase.Extract, written, total, completed, entries.Length, name);
                                    }
                                    if (output.Length != entry.Length) throw new InvalidDataException(name);
                                }
                            }
                            completed++;
                            Update(Transfer.Phase.Extract, written, total, completed, entries.Length, name, completed == entries.Length);
                        }
                    }
                }
                report(75);
                var next = ReadManifest(stage);
                Verify(client, next, stage);
                if (next.Version != package.Version || !Equals(Local(client), old)) throw new InvalidDataException("AppxManifest.xml");
                var files = Directory.GetFiles(stage, "*", SearchOption.AllDirectories)
                    .Select(f => f.Substring(stage.Length + 1)).ToArray();
                var stale = clean && old != null ? Obsolete(root, files, token).ToArray() : Array.Empty<string>();
                token.ThrowIfCancellationRequested();
                if (old != null) report(80);
                token.ThrowIfCancellationRequested();
                if (old != null) Stop(root);
                report(90);
                timer.Restart();
                int processed = 0, operations = stale.Length + files.Length;
                Update(Transfer.Phase.Install, 0, operations, 0, operations, force: true);
                var journal = new Stack<Action>();
                try
                {
                    foreach (var relative in stale.Concat(files))
                    {
                        var dest = Paths.FileIn(root, relative);
                        var source = Path.Combine(stage, relative);
                        if (File.Exists(dest))
                        {
                            var saved = Path.Combine(backup, relative);
                            Directory.CreateDirectory(Path.GetDirectoryName(saved));
                            File.Move(dest, saved);
                            journal.Push(() => File.Move(saved, dest));
                        }
                        if (File.Exists(source))
                        {
                            Directory.CreateDirectory(Path.GetDirectoryName(dest));
                            File.Move(source, dest);
                            journal.Push(() => File.Delete(dest));
                        }
                        processed++;
                        Update(Transfer.Phase.Install, processed, operations, processed, operations, relative, processed == operations);
                    }
                }
                catch (Exception failure)
                {
                    while (journal.Count != 0)
                        try { journal.Pop()(); } catch { preserve = true; }
                    if (preserve) throw new IOException("⚠ " + backup, failure);
                    throw;
                }
                report(100);
            }
            finally
            {
                // Keep potentially slow antivirus scans/deletion off the UI and the install path.
                if (!preserve) new Thread(() => { try { Directory.Delete(work, true); } catch (IOException) { } catch (UnauthorizedAccessException) { } }).Start();
            }
        }

        // Preserve unknown files and modified obsolete files, including on first adoption.
        static IEnumerable<string> Obsolete(string root, string[] incoming, CancellationToken token)
        {
            var map = Paths.FileIn(root, "AppxBlockMap.xml");
            if (!File.Exists(map)) yield break;
            var xml = XDocument.Load(map).Root;
            if ((string)xml.Attribute("HashMethod") != "http://www.w3.org/2001/04/xmlenc#sha256") yield break;
            var seen = new HashSet<string>(incoming, StringComparer.OrdinalIgnoreCase);
            using (var hash = SHA256.Create())
            {
                var block = new byte[65536];
                foreach (var file in xml.Elements().Where(e => e.Name.LocalName == "File"))
                {
                    token.ThrowIfCancellationRequested();
                    var name = ((string)file.Attribute("Name")).Replace('/', '\\');
                    if (!seen.Add(name)) continue;
                    var path = Paths.FileIn(root, name);
                    if (!File.Exists(path)) continue;
                    using (var input = File.OpenRead(path))
                    {
                        if ((long?)file.Attribute("Size") != input.Length) continue;
                        bool matches = true;
                        foreach (var part in file.Elements().Where(e => e.Name.LocalName == "Block"))
                        {
                            token.ThrowIfCancellationRequested();
                            var size = input.Read(block, 0, block.Length);
                            if (Convert.ToBase64String(hash.ComputeHash(block, 0, size)) != (string)part.Attribute("Hash"))
                            { matches = false; break; }
                        }
                        if (matches && input.Position == input.Length) yield return name;
                    }
                }
            }
        }

        static void Stop(string root)
        {
            using (var self = Process.GetCurrentProcess())
            {
                for (int pass = 0; pass < 4; pass++)
                {
                    var targets = new List<Process>();
                    try
                    {
                        foreach (var p in Process.GetProcesses())
                        {
                            try
                            {
                                if (p.Id != self.Id && p.MainModule?.FileName.StartsWith(root + "\\", StringComparison.OrdinalIgnoreCase) == true)
                                { targets.Add(p); continue; }
                            }
                            catch (Exception) { /* Other users' processes may be inaccessible. */ }
                            p.Dispose();
                        }
                        if (targets.Count == 0) return;
                        if (pass == 3) throw new IOException(root);
                        foreach (var p in targets) try { p.Kill(); } catch (InvalidOperationException) { }
                        foreach (var p in targets) if (!p.WaitForExit(5000)) throw new TimeoutException(root);
                    }
                    finally { foreach (var p in targets) p.Dispose(); }
                }
            }
        }
    }

}
