using System.Threading.Tasks;
using System.Threading;
using System.Net.Http;
using System.Collections.Generic;
using System.Linq;
using System.IO;
using System;
namespace OldWinAI
{

    public sealed class PackageInfo : Installed
    {
        public string Identity { get; }
        public string Publisher { get; }
        public string Architecture { get; }
        public string Executable { get; }
        public override bool Incomplete => Executable == null;
        public PackageInfo(string Identity, string Publisher, Version Version, string Architecture, string Executable) : base(Version)
        {
            this.Identity = Identity;
            this.Publisher = Publisher;
            this.Architecture = Architecture;
            this.Executable = Executable;
        }
        public override bool Equals(object obj) => obj is PackageInfo other && Identity == other.Identity && Publisher == other.Publisher && Version == other.Version && Architecture == other.Architecture && Executable == other.Executable;
        public override int GetHashCode() => Version.GetHashCode();
    }
    public sealed class StorePackage : ReleaseInfo
    {
        public string FileName { get; }
        public Uri Url { get; }
        public string Sha256 { get; }
        public string CategoryId { get; }
        public StorePackage(string FileName, Version Version, Uri Url, string Sha256 = null, string CategoryId = null) : base(Version)
        {
            this.FileName = FileName;
            this.Url = Url;
            this.Sha256 = Sha256;
            this.CategoryId = CategoryId;
        }
        public override bool Equals(object obj) => obj is StorePackage other && FileName == other.FileName && Version == other.Version && Url == other.Url && Sha256 == other.Sha256 && CategoryId == other.CategoryId;
        public override int GetHashCode() => Version.GetHashCode();
    }

    public sealed class StoreSource : IClientSource
    {
        public string ProductId { get; }
        public string Identity { get; }
        public string Publisher { get; }
        public StoreSource(string ProductId, string Identity, string Publisher)
        {
            this.ProductId = ProductId;
            this.Identity = Identity;
            this.Publisher = Publisher;
        }

        public string ProductPage => "https://apps.microsoft.com/detail/" + ProductId;
        public Installed Local(ClientSpec client) => UpdateService.Local(client);
        public async Task<ReleaseInfo> Check(HttpClient http, ClientSpec client, CancellationToken token) =>
            await new MicrosoftStoreClient(http).CheckAsync(client, token);
        public Task<Installed> Install(HttpClient http, ClientSpec client, ReleaseInfo release, bool clean, Action<int> progress, CancellationToken token) =>
            new UpdateService(http).Install(client, (StorePackage)release, clean, progress, token);
        public void Launch(ClientSpec client, Installed local) => UpdateService.Launch(client, (PackageInfo)local);
    }

}
