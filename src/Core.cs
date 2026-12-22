global using System;
global using System.Collections.Generic;
global using System.IO;
global using System.Linq;
global using System.Net.Http;
global using System.Threading;
global using System.Threading.Tasks;
using System.Net;
using System.Globalization;
using System.Xml.Serialization;

namespace System.Runtime.CompilerServices { internal static class IsExternalInit {} }

namespace OldWinAI
{
    public record ClientSpec(string Name, string Directory, string StoreId, string Identity, string Publisher);
    public record PackageInfo(string Identity, string Publisher, Version Version, string Architecture, string Executable);
    public record StorePackage(string FileName, Version Version, Uri? Url, string? Sha256 = null, string? CategoryId = null);

    public class Settings
    {
        public static readonly string Home = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "oldwinai");
        static readonly string Config = Path.Combine(Home, "settings.xml");
        public int Language, Proxy;
        public bool ShowCodex, ShowClaude;
        public bool FirstRun => !ShowCodex && !ShowClaude;
        public bool AutoCheck = true, Clean = true;
        public string Address = "";
        public string Codex = Path.Combine(@"C:\ai_client", "Codex");
        public string Claude = Path.Combine(@"C:\ai_client", "Claude");

        public ClientSpec[] Clients => [
            new("ChatGPT (Codex)", Codex, "9PLM9XGG6VKS", "OpenAI.Codex", "CN=50BDFD77-8903-4850-9FFE-6E8522F64D5B"),
            new("Claude", Claude, "9P6K58THS811", "AnthropicPBC.Claude", "CN=0ED83B57-1FA9-465C-98F8-41F190D0DF7F")
        ];

        public int Locale => Language != 0 ? Language : Detect(CultureInfo.CurrentUICulture.Name);
        public static int Detect(string name) => !name.StartsWith("zh", StringComparison.OrdinalIgnoreCase) ? 1 :
            System.Text.RegularExpressions.Regex.IsMatch(name, "-(TW|HK|MO|Hant|CHT)", System.Text.RegularExpressions.RegexOptions.IgnoreCase) ? 3 : 2;

        public HttpClient Network()
        {
            var handler = new HttpClientHandler { UseProxy = Proxy != 2, AllowAutoRedirect = false };
            if (Proxy == 1)
            {
                if (!Uri.TryCreate(Address, UriKind.Absolute, out var uri) || uri.Scheme != "http" ||
                    uri.UserInfo != "" || uri.PathAndQuery != "/" || uri.Fragment != "")
                    throw new ArgumentException("HTTP proxy · http://127.0.0.1:8080");
                handler.Proxy = new WebProxy(uri);
            }
            return new HttpClient(handler) { Timeout = TimeSpan.FromSeconds(90) };
        }

        public void Validate()
        {
            if (Language is < 0 or > 3 || Proxy is < 0 or > 2) throw new InvalidDataException();
            using var network = Network();
            Codex = Paths.Root(Codex);
            Claude = Paths.Root(Claude);
            if (Paths.Overlap(Codex, Claude)) throw new IOException("Codex / Claude");
        }

        public static Settings Load()
        {
            if (!File.Exists(Config)) return new Settings();
            using var input = File.OpenRead(Config);
            var result = (Settings)new XmlSerializer(typeof(Settings)).Deserialize(input);
            result.Validate();
            return result;
        }

        public void Save()
        {
            Validate();
            Directory.CreateDirectory(Home);
            var temp = Config + "." + Guid.NewGuid().ToString("N");
            using (var output = File.Create(temp)) new XmlSerializer(typeof(Settings)).Serialize(output, this);
            if (File.Exists(Config)) File.Replace(temp, Config, null);
            else File.Move(temp, Config);
        }
    }
}

