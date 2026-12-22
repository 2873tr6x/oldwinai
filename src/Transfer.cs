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
        internal enum Phase { Download, Verify, Extract, Install }
        internal Phase Stage;
        internal int Files, FileCount;
        internal string Name;
    }

    internal sealed class DownloadClient : HttpClient
    {
        internal Settings Options;
        internal Action<Transfer> Changed;
        internal DownloadClient(HttpMessageHandler handler, Settings options) : base(handler) { Options = options; }
    }

}
