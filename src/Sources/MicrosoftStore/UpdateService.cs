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
            return ParseManifest(XDocument.Load(Paths.FileIn(root, "AppxManifest.xml")));
        }

        static PackageInfo ParseManifest(XDocument doc)
        {
            var id = doc.Root.Elements().Single(e => e.Name.LocalName == "Identity");
            var app = doc.Descendants().First(e => e.Name.LocalName == "Application" && e.Attribute("Executable") != null);
            return new PackageInfo((string)id.Attribute("Name"), (string)id.Attribute("Publisher"),
                Version.Parse((string)id.Attribute("Version")), (string)id.Attribute("ProcessorArchitecture") ?? "",
                (string)app.Attribute("Executable"));
        }

        static string Verify(ClientSpec client, PackageInfo info, string root, HashSet<string> incoming = null)
        {
            var exe = Paths.FileIn(root, info.Executable);
            var source = (StoreSource)client.Source;
            if (info.Identity != source.Identity || info.Architecture != "x64" ||
                info.Publisher != source.Publisher || !exe.EndsWith(".exe", StringComparison.OrdinalIgnoreCase) ||
                (incoming == null ? !File.Exists(exe) : !incoming.Contains(Paths.Normalize(info.Executable)))) throw new InvalidDataException(source.Identity + " · AppxManifest.xml");
            return exe;
        }

        const string Marker = ".oldwinai-incomplete";

        public static PackageInfo Local(ClientSpec client)
        {
            var dir = Paths.Root(client.Directory);
            if (!Directory.Exists(dir) || !Directory.EnumerateFileSystemEntries(dir).Any()) return null;
            var marker = Paths.FileIn(dir, Marker);
            if (File.Exists(marker))
            {
                var lines = File.ReadAllLines(marker);
                var source = (StoreSource)client.Source;
                if (lines.Length != 2 || lines[0] != source.Identity) throw new InvalidDataException(marker);
                return new PackageInfo(source.Identity, source.Publisher, Version.Parse(lines[1]), "x64", null);
            }
            var info = ReadManifest(dir);
            Verify(client, info, dir);
            return info;
        }

        public static void Launch(ClientSpec client, PackageInfo info)
        {
            if (info.Incomplete) throw new InvalidDataException(Marker);
            var exe = Verify(client, info, Paths.Root(client.Directory));
            Process.Start(new ProcessStartInfo(exe) { WorkingDirectory = Path.GetDirectoryName(exe), UseShellExecute = false })?.Dispose();
        }

        public async Task<Installed> Install(ClientSpec client, StorePackage package, bool clean,
            Action<int> report, CancellationToken token)
        {
            var root = Paths.Root(client.Directory);
            var old = Local(client);
            if (old != null && (old.Version > package.Version || !old.Incomplete && old.Version == package.Version)) throw new InvalidOperationException(old.Version.ToString());
            package = await new MicrosoftStoreClient(http).ResolveDownloadAsync(package, token);
            var work = Path.Combine(Path.GetDirectoryName(root), ".oldwinai-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(work);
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
                        var files = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                        foreach (var entry in entries)
                        {
                            token.ThrowIfCancellationRequested();
                            var relative = Paths.Normalize(entry.FullName);
                            if (!files.Add(relative) || relative.Equals(Marker, StringComparison.OrdinalIgnoreCase))
                                throw new InvalidDataException(relative);
                            if (old != null) Paths.FileIn(root, relative);
                        }
                        var manifest = entries.Single(e => e.FullName.Equals("AppxManifest.xml", StringComparison.OrdinalIgnoreCase));
                        PackageInfo next;
                        using (var input = manifest.Open()) next = ParseManifest(XDocument.Load(input));
                        Verify(client, next, root, files);
                        if (next.Version != package.Version) throw new InvalidDataException("AppxManifest.xml");
                        var stale = clean && old != null && !old.Incomplete ? Obsolete(root, files.ToArray(), token).ToArray() : Array.Empty<string>();
                        long total = entries.Sum(e => e.Length), written = 0;
                        if (!Equals(Local(client), old)) throw new InvalidDataException("AppxManifest.xml");
                        token.ThrowIfCancellationRequested();
                        report(old == null ? 90 : 80);
                        token.ThrowIfCancellationRequested();
                        if (old != null) Stop(root);
                        if (old != null) report(90);
                        Directory.CreateDirectory(root);
                        var marker = Paths.FileIn(root, Marker);
                        var pending = Path.Combine(work, "pending");
                        using (var writer = new StreamWriter(new FileStream(pending, FileMode.CreateNew)))
                        {
                            writer.WriteLine(next.Identity);
                            writer.WriteLine(next.Version);
                        }
                        if (old?.Incomplete == true) File.Replace(pending, marker, null);
                        else File.Move(pending, marker);
                        int completed = 0;
                        var chunk = new byte[131072];
                        timer.Restart();
                        Update(Transfer.Phase.Extract, 0, total, 0, entries.Length, force: true);
                        foreach (var entry in entries)
                        {
                            var name = entry.FullName;
                            var dest = Paths.FileIn(root, name);
                            // Unlink first so overwriting a hard link cannot truncate another file.
                            Directory.CreateDirectory(Path.GetDirectoryName(dest));
                            if (File.Exists(dest)) File.Delete(dest);
                            using (var input = entry.Open())
                            {
                                using (var output = new FileStream(dest, FileMode.CreateNew))
                                {
                                    int read;
                                    while ((read = input.Read(chunk, 0, chunk.Length)) > 0)
                                    {
                                        output.Write(chunk, 0, read);
                                        written += read;
                                        Update(Transfer.Phase.Extract, written, total, completed, entries.Length, name);
                                    }
                                    if (output.Length != entry.Length) throw new InvalidDataException(name);
                                }
                            }
                            completed++;
                            Update(Transfer.Phase.Extract, written, total, completed, entries.Length, name, completed == entries.Length);
                        }
                        foreach (var relative in stale) File.Delete(Paths.FileIn(root, relative));
                        Verify(client, next, root);
                        File.Delete(marker);
                        return next;
                    }
                }
            }
            finally
            {
                // Only the download remains. A locked file must never hold the process open.
                var cleanup = new Thread(() =>
                {
                    try { Directory.Delete(work, true); }
                    catch (IOException) { }
                    catch (UnauthorizedAccessException) { }
                }) { IsBackground = true, Priority = ThreadPriority.Lowest };
                cleanup.Start();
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
