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
        public bool Verifying;
    }

    internal sealed class DownloadClient : HttpClient
    {
        internal Settings Options;
        internal Action<Transfer> Changed;
        internal DownloadClient(HttpMessageHandler handler, Settings options) : base(handler) { Options = options; }
    }

}
