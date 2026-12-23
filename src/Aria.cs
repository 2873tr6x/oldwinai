using System;
using System.Diagnostics;
using System.IO;
using System.Net;
using System.Security.Cryptography;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;

namespace OldWinAI
{
    internal static class Aria
    {
        const string Fingerprint = "BE2099C214F63A3CB4954B09A0BECD6E2E34660B886D4C898D260FEBFE9D70C2";
        internal static string PathToExe => Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "tools", "aria2", "aria2c.exe");

        internal static string Limits(int count)
        {
            if (count < 1 || count > 16) throw new ArgumentOutOfRangeException(nameof(count));
            return $"--split={count} --max-connection-per-server={count}";
        }

        internal static async Task Download(Uri url, string folder, Settings config, Action<Transfer> changed, CancellationToken token)
        {
            using (var bridge = config.Proxy >= 3 ? new SocksBridge(config.ProxyUri()) : null)
            using (var binary = File.OpenRead(PathToExe))
            using (var sha = SHA256.Create())
            {
                if (BitConverter.ToString(sha.ComputeHash(binary)).Replace("-", "") != Fingerprint)
                    throw new InvalidDataException("aria2c.exe · SHA-256");
                var start = new ProcessStartInfo(PathToExe,
                    "--no-conf --no-netrc=true --input-file=- " + Limits(config.Connections) + " --min-split-size=4M " +
                    "--max-tries=3 --retry-wait=2 --timeout=60 --connect-timeout=20 --file-allocation=none " +
                    "--follow-torrent=false --follow-metalink=false --auto-file-renaming=false --enable-color=false " +
                    "--summary-interval=1 --human-readable=false --truncate-console-readout=false --download-result=hide")
                {
                    WorkingDirectory = folder,
                    UseShellExecute = false,
                    CreateNoWindow = true,
                    RedirectStandardInput = true,
                    RedirectStandardOutput = true,
                    RedirectStandardError = true
                };
                foreach (var key in new[] { "http_proxy", "https_proxy", "all_proxy", "no_proxy" })
                    start.EnvironmentVariables.Remove(key);
                Uri proxy = null;
                if (config.CustomProxy) proxy = bridge?.Address ?? config.ProxyUri();
                else if (config.Proxy == 0) proxy = WebRequest.DefaultWebProxy?.GetProxy(url);
                if (proxy != null && proxy != url)
                {
                    if (proxy.Scheme != "http" || proxy.UserInfo != "") throw new InvalidDataException("HTTP proxy");
                    start.EnvironmentVariables["all_proxy"] = proxy.AbsoluteUri;
                }

                using (var process = new Process { StartInfo = start })
                {
                    var clock = Stopwatch.StartNew();
                    var state = new Transfer();
                    DataReceivedEventHandler parse = (sender, e) =>
                    {
                        if (e.Data == null) return;
                        var m = Regex.Match(e.Data, @"\[#\w+\s+(\d+)B?/(\d+)B?.*?CN:(\d+).*?DL:(\d+)");
                        if (!m.Success || !long.TryParse(m.Groups[1].Value, out long bytes)
                            || !long.TryParse(m.Groups[2].Value, out long total)
                            || !int.TryParse(m.Groups[3].Value, out int connections)
                            || !long.TryParse(m.Groups[4].Value, out long rate)) return;
                        lock (clock)
                            state = new Transfer { Bytes = bytes, Total = total, Connections = connections, Rate = rate, Elapsed = clock.Elapsed };
                    };
                    process.OutputDataReceived += parse;
                    process.ErrorDataReceived += parse;
                    token.ThrowIfCancellationRequested();
                    process.Start();
                    try
                    {
                        process.BeginOutputReadLine();
                        process.BeginErrorReadLine();
                        using (var input = process.StandardInput)
                        {
                            input.WriteLine(url.AbsoluteUri);
                            input.WriteLine("  out=package");
                        }
                        while (!process.HasExited)
                        {
                            Transfer snapshot;
                            lock (clock) { state.Elapsed = clock.Elapsed; snapshot = state; }
                            changed?.Invoke(snapshot);
                            await Task.Delay(500, token).ConfigureAwait(false);
                        }
                        process.WaitForExit();
                        token.ThrowIfCancellationRequested();
                        if (process.ExitCode != 0) throw new IOException("aria2 · " + process.ExitCode);
                    }
                    finally
                    {
                        if (!process.HasExited)
                        {
                            try { process.Kill(); } catch (InvalidOperationException) { }
                            process.WaitForExit();
                        }
                    }
                }
            }
        }
    }
}
