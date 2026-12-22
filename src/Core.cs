using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using System.Net;
using System.Globalization;
using System.Xml.Serialization;

namespace OldWinAI
{

    public class Settings
    {
        public static readonly string Home = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "oldwinai");
        static readonly string Config = Path.Combine(Home, "settings.xml");
        public int Language, Proxy;
        public int Connections = 4;

        public bool AutoCheck = true, Clean = true;
        public string Address = "";
        public List<Choice> Choices = new List<Choice>();

        public bool Enabled(string key) => Choices.Any(x => x.Key == key && x.Enabled);
        public bool FirstRun => !Catalog.All.Any(c => Enabled(c.Key));

        [XmlIgnore]
        public ClientSpec[] Clients => Bind(Catalog.All);
        internal ClientSpec[] Bind(IEnumerable<ClientSpec> catalog) => catalog.Select(c =>
            c.At(Choices.SingleOrDefault(x => x.Key == c.Key)?.Directory ?? c.Directory)).ToArray();

        public int Locale => Language != 0 ? Language : Detect(CultureInfo.CurrentUICulture.Name);
        public static int Detect(string name) => !name.StartsWith("zh", StringComparison.OrdinalIgnoreCase) ? 1 :
            System.Text.RegularExpressions.Regex.IsMatch(name, "-(TW|HK|MO|Hant|CHT)", System.Text.RegularExpressions.RegexOptions.IgnoreCase) ? 3 : 2;

        internal DownloadClient Network()
        {
            var handler = new HttpClientHandler { UseProxy = Proxy != 2, AllowAutoRedirect = false };
            if (Proxy == 1)
            {
                if (!Uri.TryCreate(Address, UriKind.Absolute, out var uri) || uri.Scheme != "http" ||
                    uri.UserInfo != "" || uri.PathAndQuery != "/" || uri.Fragment != "")
                    throw new ArgumentException("HTTP proxy · http://127.0.0.1:8080");
                handler.Proxy = new WebProxy(uri);
            }
            return new DownloadClient(handler, this) { Timeout = TimeSpan.FromSeconds(90) };
        }

        public void Validate()
        {
            if (Connections < 1 || Connections > 16) throw new InvalidDataException("aria2 · 1–16");
            if (Language < 0 || Language > 3 || Proxy < 0 || Proxy > 2) throw new InvalidDataException();
            using (var network = Network())
            {
                var roots = new List<string>();
                foreach (var spec in Clients)
                {
                    var root = Paths.Root(spec.Directory);
                    if (roots.Any(r => Paths.Overlap(r, root))) throw new IOException(root);
                    roots.Add(root);
                    var choice = Choices.SingleOrDefault(x => x.Key == spec.Key);
                    if (choice != null) choice.Directory = root;
                }
            }
        }

        public static Settings Load()
        {
            if (!File.Exists(Config)) return new Settings();
            using (var input = File.OpenRead(Config))
            {
                var result = (Settings)new XmlSerializer(typeof(Settings)).Deserialize(input);
                result.Validate();
                return result;
            }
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

