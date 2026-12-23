using System.Threading.Tasks;
using System.Threading;
using System.Net.Http;
using System.Collections.Generic;
using System.Linq;
using System.IO;
using System;
namespace OldWinAI
{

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

    public class ClientSpec
    {
        public string Key { get; }
        public string Name { get; }
        public string Directory { get; }
        public string Icon { get; }
        public IClientSource Source { get; }
        public ClientSpec(string Key, string Name, string Directory, string Icon, IClientSource Source)
        {
            this.Key = Key;
            this.Name = Name;
            this.Directory = Directory;
            this.Icon = Icon;
            this.Source = Source;
        }
        public ClientSpec At(string path) => new ClientSpec(Key, Name, path, Icon, Source);
    }
    public class Installed
    {
        public Version Version { get; }
        public virtual bool Incomplete => false;
        public Installed(Version Version)
        {
            this.Version = Version;
        }
    }
    public class ReleaseInfo
    {
        public Version Version { get; }
        public ReleaseInfo(Version Version)
        {
            this.Version = Version;
        }
    }

    public interface IClientSource
    {
        string ProductPage { get; }
        Installed Local(ClientSpec client);
        Task<ReleaseInfo> Check(HttpClient http, ClientSpec client, CancellationToken token);
        Task<Installed> Install(HttpClient http, ClientSpec client, ReleaseInfo release, bool clean, Action<int> progress, CancellationToken token);
        void Launch(ClientSpec client, Installed local);
    }

    public class Choice
    {
        public string Key = "";
        public string Directory = "";
        public bool Enabled;
    }

}
