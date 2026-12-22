namespace OldWinAI;

public record PackageInfo(string Identity, string Publisher, Version Version, string Architecture, string Executable) : Installed(Version);
public record StorePackage(string FileName, Version Version, Uri? Url, string? Sha256 = null, string? CategoryId = null) : ReleaseInfo(Version);

public sealed record StoreSource(string ProductId, string Identity, string Publisher) : IClientSource
{
    public string ProductPage => "https://apps.microsoft.com/detail/" + ProductId;
    public Installed? Local(ClientSpec client) => UpdateService.Local(client);
    public async Task<ReleaseInfo> Check(HttpClient http, ClientSpec client, CancellationToken token) =>
        await new MicrosoftStoreClient(http).CheckAsync(client, token);
    public Task Install(HttpClient http, ClientSpec client, ReleaseInfo release, bool clean, Action<int> progress, CancellationToken token) =>
        new UpdateService(http).Install(client, (StorePackage)release, clean, progress, token);
    public void Launch(ClientSpec client) => UpdateService.Launch(client);
}
