namespace OldWinAI;

// Explicit registration keeps executable code and trust metadata out of user settings.
public static class Catalog
{
    public static IReadOnlyList<ClientSpec> All { get; } = Register(
        Clients.ChatGPT.Module.Describe(),
        Clients.Claude.Module.Describe()
    );

    internal static IReadOnlyList<ClientSpec> Register(params ClientSpec[] entries)
    {
        var keys = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var entry in entries)
        {
            if (string.IsNullOrWhiteSpace(entry.Key) || !keys.Add(entry.Key) ||
                !typeof(Catalog).Assembly.GetManifestResourceNames().Contains(entry.Icon) ||
                !Uri.TryCreate(entry.Source.ProductPage, UriKind.Absolute, out var page) || page.Scheme != "https")
                throw new InvalidDataException(entry.Key);
        }
        return Array.AsReadOnly(entries);
    }
}

public record ClientSpec(string Key, string Name, string Directory, string Icon, IClientSource Source);
public record Installed(Version Version);
public record ReleaseInfo(Version Version);

public interface IClientSource
{
    string ProductPage { get; }
    Installed? Local(ClientSpec client);
    Task<ReleaseInfo> Check(HttpClient http, ClientSpec client, CancellationToken token);
    Task Install(HttpClient http, ClientSpec client, ReleaseInfo release, bool clean, Action<int> progress, CancellationToken token);
    void Launch(ClientSpec client);
}

public class Choice
{
    public string Key = "";
    public string Directory = "";
    public bool Enabled;
}
