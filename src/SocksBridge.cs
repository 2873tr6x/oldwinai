using System;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace OldWinAI
{
    // Both Framework HttpClient and aria2 speak HTTP proxy protocol. Bind only
    // to loopback for the lifetime of one job. TLS stays between client and origin.
    internal sealed class SocksBridge : IDisposable
    {
        readonly TcpListener listener = new TcpListener(IPAddress.Loopback, 0);
        readonly CancellationTokenSource stop = new CancellationTokenSource();
        readonly Uri upstream;
        internal Uri Address { get; }

        internal SocksBridge(Uri proxy)
        {
            upstream = proxy;
            listener.Start(32);
            Address = new Uri("http://" + listener.LocalEndpoint);
            _ = Accept(stop.Token);
        }

        public void Dispose()
        {
            stop.Cancel();
            listener.Stop();
        }

        async Task Accept(CancellationToken token)
        {
            try
            {
                while (!token.IsCancellationRequested)
                {
                    var client = await listener.AcceptTcpClientAsync().ConfigureAwait(false);
                    _ = Serve(client, token);
                }
            }
            catch (ObjectDisposedException) { }
            catch (SocketException) { }
            catch (InvalidOperationException) { }
        }

        static async Task<byte[]> Read(Stream stream, int length)
        {
            var bytes = new byte[length];
            int pos = 0;
            while (pos < length)
            {
                int n = await stream.ReadAsync(bytes, pos, length - pos).ConfigureAwait(false);
                if (n == 0) throw new EndOfStreamException();
                pos += n;
            }
            return bytes;
        }

        static Task Send(Stream stream, byte[] bytes) => stream.WriteAsync(bytes, 0, bytes.Length);

        static async Task Connect(Stream remote, bool v5, string host, int port)
        {
            byte[] name = Encoding.ASCII.GetBytes(host);
            var endpoint = new byte[] { (byte)(port >> 8), (byte)port };
            if (!v5)
            {
                await Send(remote, new byte[] { 4, 1 }.Concat(endpoint)
                    .Concat(new byte[] { 0, 0, 0, 1, 0 }).Concat(name).Concat(new byte[] { 0 }).ToArray()).ConfigureAwait(false);
                var response = await Read(remote, 8).ConfigureAwait(false);
                if (response[0] != 0 || response[1] != 90) throw new IOException("SOCKS4a");
                return;
            }
            await Send(remote, new byte[] { 5, 1, 0 }).ConfigureAwait(false);
            var auth = await Read(remote, 2).ConfigureAwait(false);
            if (auth[0] != 5 || auth[1] != 0) throw new IOException("SOCKS5");
            await Send(remote, new byte[] { 5, 1, 0, 3, (byte)name.Length }.Concat(name).Concat(endpoint).ToArray()).ConfigureAwait(false);
            var reply = await Read(remote, 4).ConfigureAwait(false);
            if (reply[0] != 5 || reply[1] != 0) throw new IOException("SOCKS5");
            int length = reply[3] == 1 ? 4 : reply[3] == 4 ? 16 :
                reply[3] == 3 ? (await Read(remote, 1).ConfigureAwait(false))[0] : throw new IOException("SOCKS5");
            await Read(remote, length + 2).ConfigureAwait(false);
        }

        static bool Allowed(Uri target)
        {
            if (target.UserInfo != "" || !target.IsDefaultPort || target.Host.Length > 253 ||
                target.HostNameType != UriHostNameType.Dns) return false;
            if (MicrosoftStoreClient.IsMicrosoftDownload(target)) return true;
            return target.Scheme == "https" && (target.Host == "displaycatalog.mp.microsoft.com" ||
                target.Host == "github.com" || target.Host == "api.github.com" ||
                target.Host == "release-assets.githubusercontent.com" || target.Host == "objects.githubusercontent.com");
        }

        async Task Serve(TcpClient client, CancellationToken stopToken)
        {
            using (client)
            using (var server = new TcpClient(upstream.HostNameType == UriHostNameType.IPv6 ? AddressFamily.InterNetworkV6 : AddressFamily.InterNetwork))
            using (var timeout = CancellationTokenSource.CreateLinkedTokenSource(stopToken))
            using (timeout.Token.Register(() => { client.Close(); server.Close(); }))
            try
            {
                timeout.CancelAfter(25000);
                var local = client.GetStream();
                var buffer = new byte[32768];
                int count = 0;
                string header;
                do
                {
                    int n = await local.ReadAsync(buffer, count, buffer.Length - count).ConfigureAwait(false);
                    if (n == 0) return;
                    count += n;
                    header = Encoding.ASCII.GetString(buffer, 0, count);
                } while (!header.Contains("\r\n\r\n") && count < buffer.Length);
                if (!header.EndsWith("\r\n\r\n", StringComparison.Ordinal)) return;
                var lines = header.Split(new[] { "\r\n" }, StringSplitOptions.RemoveEmptyEntries);
                if (lines.Length == 0) return;
                var request = lines[0].Split(' ');
                if (request.Length != 3) return;
                bool tunnel = request[0] == "CONNECT";
                if (!tunnel && request[0] != "GET" && request[0] != "HEAD") return;
                if (!Uri.TryCreate(tunnel ? "https://" + request[1] : request[1], UriKind.Absolute, out var target) ||
                    !Allowed(target) || target.Scheme != (tunnel ? "https" : "http")) return;
                await server.ConnectAsync(upstream.DnsSafeHost, upstream.Port).ConfigureAwait(false);
                var remote = server.GetStream();
                await Connect(remote, upstream.Scheme == "socks5", target.IdnHost, target.Port).ConfigureAwait(false);
                timeout.CancelAfter(Timeout.Infinite);
                if (tunnel)
                {
                    await Send(local, Encoding.ASCII.GetBytes("HTTP/1.1 200 Connection Established\r\n\r\n")).ConfigureAwait(false);
                    await Task.WhenAny(Copy(local, remote), Copy(remote, local)).ConfigureAwait(false);
                }
                else
                {
                    var origin = new StringBuilder($"{request[0]} {target.PathAndQuery} HTTP/1.1\r\nHost: {target.Host}\r\n");
                    foreach (var line in lines.Skip(1))
                        if (!line.StartsWith("Proxy-", StringComparison.OrdinalIgnoreCase) &&
                            !line.StartsWith("Host:", StringComparison.OrdinalIgnoreCase) &&
                            !line.StartsWith("Connection:", StringComparison.OrdinalIgnoreCase))
                            origin.Append(line).Append("\r\n");
                    await Send(remote, Encoding.ASCII.GetBytes(origin + "Connection: close\r\n\r\n")).ConfigureAwait(false);
                    await Copy(remote, local).ConfigureAwait(false);
                }
            }
            catch (Exception ex) when (ex is IOException || ex is SocketException || ex is InvalidOperationException) { }
        }

        static async Task Copy(Stream input, Stream output)
        {
            try { await input.CopyToAsync(output).ConfigureAwait(false); }
            catch (IOException) { }
            catch (ObjectDisposedException) { }
        }
    }
}
