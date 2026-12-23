using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Reflection;
using System.Runtime.Serialization;
using System.Runtime.Serialization.Json;
using System.Security.Cryptography;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;

namespace OldWinAI
{
    internal sealed class ManagerUpdate
    {
        const string Repository = "2873tr6x/oldwinai";
        const string AssetName = "oldwinai-win-x64.zip";
        const string Launcher = "oldwinai.exe";
        const string Prefix = ".oldwinai-update-";
        internal static readonly Version Current = new Version(typeof(ManagerUpdate).Assembly.GetName().Version.ToString(3));
        internal Version Version { get; private set; }
        internal Uri Url { get; private set; }
        internal string Hash { get; private set; }

        [DataContract]
        sealed class Release
        {
            [DataMember(IsRequired = true)] public string tag_name { get; set; }
            [DataMember(IsRequired = true)] public bool draft { get; set; }
            [DataMember(IsRequired = true)] public bool prerelease { get; set; }
            [DataMember(IsRequired = true)] public Asset[] assets { get; set; }
        }

        [DataContract]
        sealed class Asset
        {
            [DataMember] public string name { get; set; }
            [DataMember] public string digest { get; set; }
            [DataMember] public string browser_download_url { get; set; }
        }

        internal static ManagerUpdate Parse(Stream json)
        {
            var release = (Release)new DataContractJsonSerializer(typeof(Release)).ReadObject(json);
            if (release == null || release.draft || release.prerelease ||
                !Regex.IsMatch(release.tag_name ?? "", @"\Av[0-9]+\.[0-9]+\.[0-9]+\z") ||
                !System.Version.TryParse(release.tag_name.Substring(1), out var version))
                throw new InvalidDataException("GitHub release");
            var asset = release.assets?.SingleOrDefault(a => a.name == AssetName);
            var url = $"https://github.com/{Repository}/releases/download/{release.tag_name}/{AssetName}";
            if (asset?.browser_download_url != url || !Regex.IsMatch(asset.digest ?? "", @"\Asha256:[a-fA-F0-9]{64}\z"))
                throw new InvalidDataException(AssetName + " · SHA-256");
            return new ManagerUpdate { Version = version, Url = new Uri(url), Hash = asset.digest.Substring(7) };
        }

        internal static async Task<ManagerUpdate> Check(Settings settings, CancellationToken token)
        {
            using (var http = settings.Network())
            {
                http.DefaultRequestHeaders.UserAgent.ParseAdd("oldwinai/" + Current);
                http.MaxResponseContentBufferSize = 1024 * 1024;
                using (var response = await http.GetAsync($"https://api.github.com/repos/{Repository}/releases/latest", token).ConfigureAwait(false))
                {
                    response.EnsureSuccessStatusCode();
                    using (var json = await response.Content.ReadAsStreamAsync().ConfigureAwait(false))
                        return Parse(json);
                }
            }
        }

        internal void Unpack(string work, CancellationToken token)
        {
            using (var input = new FileStream(Path.Combine(work, "package"), FileMode.Open, FileAccess.Read, FileShare.None))
            using (var sha = SHA256.Create())
            {
                var actual = BitConverter.ToString(sha.ComputeHash(input)).Replace("-", "");
                if (!actual.Equals(Hash, StringComparison.OrdinalIgnoreCase)) throw new InvalidDataException("SHA-256");
                input.Position = 0;
                var names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                using (var zip = new ZipArchive(input, ZipArchiveMode.Read))
                {
                    long available = 256L * 1024 * 1024;
                    foreach (var entry in zip.Entries)
                    {
                        token.ThrowIfCancellationRequested();
                        var name = Paths.Normalize(entry.FullName);
                        if ((name != Launcher && !name.StartsWith(@"tools\", StringComparison.Ordinal)) ||
                            !names.Add(name) || entry.Length > available) throw new InvalidDataException(name);
                        available -= entry.Length;
                        var file = Paths.FileIn(work, name);
                        Directory.CreateDirectory(Path.GetDirectoryName(file));
                        entry.ExtractToFile(file);
                    }
                }
                if (!names.Contains(Launcher) || !names.Contains(@"tools\aria2\aria2c.exe"))
                    throw new InvalidDataException(AssetName);
                var assembly = AssemblyName.GetAssemblyName(Path.Combine(work, Launcher));
                if (assembly.Name != "oldwinai" || assembly.Version.ToString(3) != Version.ToString())
                    throw new InvalidDataException(Launcher);
            }
        }

        internal async Task Apply(Settings settings, Action<Transfer> report, Action committing, CancellationToken token)
        {
            if (Version <= Current) throw new InvalidOperationException(Version.ToString());
            var root = AppDomain.CurrentDomain.BaseDirectory;
            if (!string.Equals(Assembly.GetEntryAssembly().Location, Path.Combine(root, Launcher), StringComparison.OrdinalIgnoreCase))
                throw new IOException(Launcher);
            var id = Guid.NewGuid().ToString("N");
            var work = Paths.FileIn(root, Prefix + id);
            Directory.CreateDirectory(work);
            bool started = false;
            try
            {
                await Aria.Download(Url, work, settings, report, token).ConfigureAwait(false);
                report(null);
                Unpack(work, token);
                File.Delete(Path.Combine(work, "package"));
                token.ThrowIfCancellationRequested();
                committing();
                token.ThrowIfCancellationRequested();
                ReplaceAndRestart(root, id);
                started = true;
            }
            finally
            {
                if (!started && !File.Exists(Path.Combine(work, "previous")))
                    try { Directory.Delete(work, true); } catch (IOException) { } catch (UnauthorizedAccessException) { }
            }
        }

        // Windows allows a running image to be renamed. The new process waits for
        // the old process to release the single-instance mutex before showing UI.
        internal static void ReplaceAndRestart(string root, string id)
        {
            var work = Paths.FileIn(root, Prefix + id);
            var exe = Paths.FileIn(root, Launcher);
            var previous = Path.Combine(work, "previous");
            var files = Directory.GetFiles(Path.Combine(work, "tools"), "*", SearchOption.AllDirectories);
            foreach (var file in files)
            {
                var target = Paths.FileIn(root, file.Substring(work.Length + 1));
                Directory.CreateDirectory(Path.GetDirectoryName(target));
                if (File.Exists(target)) File.Replace(file, target, null);
                else File.Move(file, target);
            }
            Directory.Delete(Path.Combine(work, "tools"), true);
            File.Move(exe, previous);
            try
            {
                File.Move(Path.Combine(work, Launcher), exe);
                using (var self = Process.GetCurrentProcess())
                using (var child = Process.Start(new ProcessStartInfo(exe, $"--restart {self.Id} {id}")
                    { WorkingDirectory = root, UseShellExecute = false }))
                    if (child == null) throw new IOException(Launcher);
            }
            catch
            {
                if (!File.Exists(exe)) File.Move(previous, exe);
                throw;
            }
        }

        internal static void WaitForExit(string[] args)
        {
            if (args.Length != 3 || args[0] != "--restart" || !int.TryParse(args[1], out var pid) ||
                !Guid.TryParseExact(args[2], "N", out var id)) return;
            try
            {
                using (var parent = Process.GetProcessById(pid))
                    if (!parent.WaitForExit(15000)) return;
            }
            catch (ArgumentException) { }
            catch (System.ComponentModel.Win32Exception) { return; }
            try
            {
                var work = Paths.FileIn(AppDomain.CurrentDomain.BaseDirectory, Prefix + id.ToString("N"));
                File.Delete(Paths.FileIn(work, "previous"));
                Directory.Delete(work, false);
            }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
        }
    }
}
