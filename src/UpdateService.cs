using System.Diagnostics;
using System.IO.Compression;
using System.Security.Cryptography;
using System.Xml.Linq;
using System.Text.RegularExpressions;

namespace OldWinAI;

public static class Paths
{
    static readonly StringComparison Ignore = StringComparison.OrdinalIgnoreCase;
    public static bool Overlap(string a, string b) =>
        (a + "\\").StartsWith(b + "\\", Ignore) || (b + "\\").StartsWith(a + "\\", Ignore);

    public static string Root(string input)
    {
        if (!Regex.IsMatch(input, @"^[A-Za-z]:\\")) throw new IOException(input);
        var path = Path.GetFullPath(input).TrimEnd('\\');
        if (path.Length <= 3 || !path.Equals(input.TrimEnd('\\'), Ignore) ||
            path.Substring(3).Split('\\').Any(Invalid) ||
            Overlap(path, AppDomain.CurrentDomain.BaseDirectory.TrimEnd('\\')) ||
            (Settings.Home + "\\").StartsWith(path + "\\", Ignore))
            throw new IOException(input);
        for (var dir = new DirectoryInfo(path); dir != null; dir = dir.Parent) RejectLink(dir.FullName);
        return path;
    }

    static bool Invalid(string part) => part.Length == 0 || part.EndsWith(".") || part.EndsWith(" ") ||
        part.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0 ||
        Regex.IsMatch(part, @"^(con|prn|aux|nul|com\d|lpt\d)(\.|$)", RegexOptions.IgnoreCase);

    static void RejectLink(string path)
    {
        try
        {
            if ((File.GetAttributes(path) & FileAttributes.ReparsePoint) != 0) throw new IOException(path);
        }
        catch (FileNotFoundException) { }
        catch (DirectoryNotFoundException) { }
    }

    public static string FileIn(string root, string relative)
    {
        var parts = relative.Replace('/', '\\').Split('\\');
        if (parts.Any(Invalid)) throw new InvalidDataException(relative);
        var result = root;
        foreach (var part in parts)
        {
            result = Path.Combine(result, part);
            RejectLink(result);
        }
        return result;
    }
}

public sealed class UpdateService(HttpClient http)
{
    public static PackageInfo ReadManifest(string root)
    {
        var doc = XDocument.Load(Paths.FileIn(root, "AppxManifest.xml"));
        var id = doc.Root!.Elements().Single(e => e.Name.LocalName == "Identity");
        var app = doc.Descendants().First(e => e.Name.LocalName == "Application" && e.Attribute("Executable") != null);
        return new((string)id.Attribute("Name")!, (string)id.Attribute("Publisher")!,
            Version.Parse((string)id.Attribute("Version")!), (string?)id.Attribute("ProcessorArchitecture") ?? "",
            (string)app.Attribute("Executable")!);
    }

    static string Verify(ClientSpec client, PackageInfo info, string root)
    {
        var exe = Paths.FileIn(root, info.Executable);
        if (info.Identity != client.Identity || info.Architecture != "x64" ||
            info.Publisher != client.Publisher || !exe.EndsWith(".exe", StringComparison.OrdinalIgnoreCase) ||
            !File.Exists(exe)) throw new InvalidDataException(client.Identity + " · AppxManifest.xml");
        return exe;
    }

    public static PackageInfo? Local(ClientSpec client)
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
        var work = Path.Combine(Path.GetDirectoryName(root)!, ".oldwinai-" + Guid.NewGuid().ToString("N"));
        var stage = Path.Combine(work, "new");
        var backup = Path.Combine(work, "old");
        Directory.CreateDirectory(stage);
        bool preserve = false;
        try
        {
            using (var archive = new FileStream(Path.Combine(work, "package"), FileMode.CreateNew, FileAccess.ReadWrite, FileShare.None))
            {
                await Download(package, archive, report, token);
                report(70);
                archive.Position = 0;
                using var zip = new ZipArchive(archive, ZipArchiveMode.Read);
                foreach (var entry in zip.Entries)
                {
                    token.ThrowIfCancellationRequested();
                    var name = entry.FullName.TrimEnd('/', '\\');
                    var dest = Paths.FileIn(stage, name);
                    if (entry.FullName.Length != name.Length) continue;
                    Directory.CreateDirectory(Path.GetDirectoryName(dest)!);
                    using var input = entry.Open();
                    using var output = new FileStream(dest, FileMode.CreateNew);
                    await input.CopyToAsync(output, 131072, token);
                }
            }
            var next = ReadManifest(stage);
            Verify(client, next, stage);
            if (next.Version != package.Version || Local(client) != old) throw new InvalidDataException("AppxManifest.xml");
            var files = Directory.GetFiles(stage, "*", SearchOption.AllDirectories)
                .Select(f => f.Substring(stage.Length + 1)).ToArray();
            var stale = clean && old != null ? Obsolete(root, files, token).ToArray() : [];
            token.ThrowIfCancellationRequested();
            report(80);
            if (old != null) Stop(root);
            report(90);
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
                        Directory.CreateDirectory(Path.GetDirectoryName(saved)!);
                        File.Move(dest, saved);
                        journal.Push(() => File.Move(saved, dest));
                    }
                    if (!File.Exists(source)) continue;
                    Directory.CreateDirectory(Path.GetDirectoryName(dest)!);
                    File.Move(source, dest);
                    journal.Push(() => File.Delete(dest));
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

    async Task Download(StorePackage package, Stream output, Action<int> report, CancellationToken token)
    {
        using var response = await http.GetAsync(package.Url, HttpCompletionOption.ResponseHeadersRead, token);
        response.EnsureSuccessStatusCode();
        var length = response.Content.Headers.ContentLength;
        using var stream = await response.Content.ReadAsStreamAsync();
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(token);
        using var abort = timeout.Token.Register(stream.Dispose);
        using var sha = SHA256.Create();
        var buffer = new byte[131072];
        int last = -1;
        while (true)
        {
            timeout.CancelAfter(90000);
            int n = await stream.ReadAsync(buffer, 0, buffer.Length, timeout.Token);
            timeout.Token.ThrowIfCancellationRequested();
            if (n == 0) break;
            sha.TransformBlock(buffer, 0, n, null, 0);
            output.Write(buffer, 0, n);
            int progress = length > 0 ? (int)Math.Min(68, output.Length * 68 / length.Value) + 1 : 1;
            if (last != progress) report(last = progress);
        }
        sha.TransformFinalBlock([], 0, 0);
        if (Convert.ToBase64String(sha.Hash!) != package.Sha256) throw new InvalidDataException("SHA-256");
    }

    // Preserve unknown files and modified obsolete files, including on first adoption.
    static IEnumerable<string> Obsolete(string root, string[] incoming, CancellationToken token)
    {
        var map = Paths.FileIn(root, "AppxBlockMap.xml");
        if (!File.Exists(map)) yield break;
        var xml = XDocument.Load(map).Root!;
        if ((string?)xml.Attribute("HashMethod") != "http://www.w3.org/2001/04/xmlenc#sha256") yield break;
        var seen = new HashSet<string>(incoming, StringComparer.OrdinalIgnoreCase);
        using var hash = SHA256.Create();
        var block = new byte[65536];
        foreach (var file in xml.Elements().Where(e => e.Name.LocalName == "File"))
        {
            token.ThrowIfCancellationRequested();
            var name = ((string)file.Attribute("Name")!).Replace('/', '\\');
            if (!seen.Add(name)) continue;
            var path = Paths.FileIn(root, name);
            if (!File.Exists(path)) continue;
            using var input = File.OpenRead(path);
            if ((long?)file.Attribute("Size") != input.Length) continue;
            bool matches = true;
            foreach (var part in file.Elements().Where(e => e.Name.LocalName == "Block"))
            {
                token.ThrowIfCancellationRequested();
                var size = input.Read(block, 0, block.Length);
                if (Convert.ToBase64String(hash.ComputeHash(block, 0, size)) != (string?)part.Attribute("Hash"))
                { matches = false; break; }
            }
            if (matches && input.Position == input.Length) yield return name;
        }
    }

    static void Stop(string root)
    {
        using var self = Process.GetCurrentProcess();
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
