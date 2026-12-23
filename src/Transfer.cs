using System;
using System.Net.Http;

namespace OldWinAI
{
    public sealed class Transfer
    {
        public long Bytes, Total;
        public double Rate;
        public int Connections;

        public TimeSpan Elapsed;
        internal enum Phase { Download, Verify, Extract }
        internal Phase Stage;
        internal int Files, FileCount;
        internal string Name;
    }

    internal sealed class DownloadClient : HttpClient
    {
        internal Settings Options;
        internal Action<Transfer> Changed;
        readonly SocksBridge bridge;
        internal DownloadClient(HttpMessageHandler handler, Settings options, SocksBridge bridge) : base(handler)
        {
            // Reuse the same job-scoped endpoint for aria2.
            Options = bridge == null ? options : new Settings
            {
                Proxy = 1, Address = bridge.Address.AbsoluteUri, Connections = options.Connections
            };
            this.bridge = bridge;
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) bridge?.Dispose();
            base.Dispose(disposing);
        }
    }

}
