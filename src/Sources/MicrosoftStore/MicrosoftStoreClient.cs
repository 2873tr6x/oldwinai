using System.Threading.Tasks;
using System.Threading;
using System.Net.Http;
using System.Collections.Generic;
using System.Linq;
using System.IO;
using System;
using System.Net.Http.Headers;
using System.Text;
using System.Runtime.Serialization.Json;
using System.Text.RegularExpressions;
using System.Xml.Linq;

namespace OldWinAI
{

    // Protocol references: StoreDev/StoreLib and 1NobleCyber/Get-MSStoreDownloadLinks.
    // Requests and parsers below are implemented locally; no third-party proxy or runtime is used.
    public sealed class MicrosoftStoreClient
    {
        private const string Endpoint = "https://fe3.delivery.mp.microsoft.com/ClientWebService/client.asmx";
        private const string Namespace = "http://www.microsoft.com/SoftwareDistribution/Server/ClientWebService";
        private const string Device = "BranchReadinessLevel=CB;CurrentBranch=rs_release;FlightRing=Retail;AttrDataVer=21;InstallLanguage=en-US;OSUILocale=en-US;InstallationType=Client;OSSkuId=48;App=WU;AppVer=10.0.26100.0;OSArchitecture=AMD64;IsFlightingEnabled=0;IsDeviceRetailDemo=0;OSVersion=10.0.26100.0;DeviceFamily=Windows.Desktop;";
        private readonly HttpClient Http;
        public MicrosoftStoreClient(HttpClient http) => Http = http;
        private static IEnumerable<XElement> Elements(XContainer node, string name) => node.Descendants().Where(e => e.Name.LocalName == name);
        private static string Escape(string text) => System.Security.SecurityElement.Escape(text);

        // Only bind the catalog fields used for package selection.
        public sealed class Catalog { public ProductData Product { get; set; } }
        public sealed class ProductData { public Availability[] DisplaySkuAvailabilities { get; set; } }
        public sealed class Availability { public SkuData Sku { get; set; } }
        public sealed class SkuData { public PropertiesData Properties { get; set; } }
        public sealed class PropertiesData { public Entry[] Packages { get; set; } }
        public sealed class Fulfillment { public string WuCategoryId { get; set; } }
        public sealed class Entry
        {
            public string PackageFullName { get; set; }
            public string PackageFormat { get; set; }
            public string HashAlgorithm { get; set; }
            public string Hash { get; set; }
            public Fulfillment FulfillmentData { get; set; }
        }

        public static StorePackage ParseCatalog(string json, string identity)
        {
            using (var input = new MemoryStream(Encoding.UTF8.GetBytes(json)))
            {
                var doc = (Catalog)new DataContractJsonSerializer(typeof(Catalog)).ReadObject(input);
                var candidates = new List<StorePackage>();
                foreach (var availability in doc.Product?.DisplaySkuAvailabilities ?? Array.Empty<Availability>())
                {
                    foreach (var p in availability.Sku?.Properties?.Packages ?? Array.Empty<Entry>())
                    {
                        var fullName = p.PackageFullName ?? "";
                        var parts = fullName.Split('_');
                        var format = p.PackageFormat?.ToLowerInvariant();
                        if (parts.Length != 5 || parts[0] != identity || parts[2] != "x64" || parts[3] != "" || (format != "msix" && format != "appx") || !Version.TryParse(parts[1], out var version)) continue;
                        var hash = p.HashAlgorithm == "SHA256" ? p.Hash : null;
                        var category = p.FulfillmentData?.WuCategoryId;
                        candidates.Add(new StorePackage(fullName + "." + format, version, null, hash, category));
                    }
                }
                return candidates.OrderByDescending(p => p.Version).FirstOrDefault() ?? throw new InvalidDataException("Catalog · x64 MSIX / APPX");
            }
        }
        public async Task<StorePackage> CheckAsync(ClientSpec client, CancellationToken token)
        {
            using (var response = await Http.GetAsync($"https://displaycatalog.mp.microsoft.com/v7.0/products/{Uri.EscapeDataString(((StoreSource)client.Source).ProductId)}?market=US&languages=en-US", token))
            {
                response.EnsureSuccessStatusCode();
                return ParseCatalog(await response.Content.ReadAsStringAsync(), ((StoreSource)client.Source).Identity);
            }
        }
        private async Task<XDocument> SoapAsync(string action, string body, CancellationToken token)
        {
            var url = Endpoint + (action == "GetExtendedUpdateInfo2" ? "/secured" : "");
            var now = DateTime.UtcNow;
            var ticket = action == "GetCookie" ? "<User />" : "Retail";
            var xml = $"<s:Envelope xmlns:s=\"http://www.w3.org/2003/05/soap-envelope\" xmlns:a=\"http://www.w3.org/2005/08/addressing\">" +
                $"<s:Header><a:Action s:mustUnderstand=\"1\">{Namespace}/{action}</a:Action><a:MessageID>urn:uuid:{Guid.NewGuid()}</a:MessageID><a:To s:mustUnderstand=\"1\">{url}</a:To>" +
                $"<o:Security s:mustUnderstand=\"1\" xmlns:o=\"http://docs.oasis-open.org/wss/2004/01/oasis-200401-wss-wssecurity-secext-1.0.xsd\">" +
                $"<Timestamp xmlns=\"http://docs.oasis-open.org/wss/2004/01/oasis-200401-wss-wssecurity-utility-1.0.xsd\"><Created>{now:yyyy-MM-ddTHH:mm:ss.fffZ}</Created><Expires>{now.AddMinutes(5):yyyy-MM-ddTHH:mm:ss.fffZ}</Expires></Timestamp>" +
                $"<w:WindowsUpdateTicketsToken xmlns:w=\"http://schemas.microsoft.com/msus/2014/10/WindowsUpdateAuthorization\" xmlns:u=\"http://docs.oasis-open.org/wss/2004/01/oasis-200401-wss-wssecurity-utility-1.0.xsd\" u:id=\"ClientMSA\"><TicketType Name=\"MSA\" Version=\"1.0\" Policy=\"MBI_SSL\">{ticket}</TicketType></w:WindowsUpdateTicketsToken></o:Security></s:Header>" +
                $"<s:Body><{action} xmlns=\"{Namespace}\">{body}</{action}></s:Body></s:Envelope>";
            using (var content = new StringContent(xml, Encoding.UTF8))
            {
                content.Headers.ContentType = MediaTypeHeaderValue.Parse("application/soap+xml; charset=utf-8");
                using (var response = await Http.PostAsync(url, content, token))
                {
                    var text = await response.Content.ReadAsStringAsync();
                    XDocument result;
                    try { result = XDocument.Parse(text); } catch (System.Xml.XmlException) { throw new HttpRequestException($"Microsoft {action} · XML (HTTP {(int)response.StatusCode})"); }
                    var fault = Elements(result, "Fault").FirstOrDefault();
                    if (fault != null) throw new HttpRequestException($"Microsoft {action} · {fault.Value}");
                    response.EnsureSuccessStatusCode();
                    return result;
                }
            }
        }
        public static XDocument ExpandFragments(XDocument document)
        {
            foreach (var fragment in Elements(document, "Xml").Where(e => !e.HasElements && !string.IsNullOrWhiteSpace(e.Value)).ToArray())
            {
                var parsed = XElement.Parse("<Fragment>" + fragment.Value + "</Fragment>");
                fragment.ReplaceNodes(parsed.Nodes().ToArray());
            }
            return document;
        }
        public async Task<StorePackage> ResolveDownloadAsync(StorePackage package, CancellationToken token)
        {
            if (package.Sha256 == null || Convert.FromBase64String(package.Sha256).Length != 32)
                throw new InvalidDataException("SHA-256");
            if (package.Url != null && IsMicrosoftDownload(package.Url)) return package;
            if (!Guid.TryParse(package.CategoryId, out _)) throw new InvalidDataException("FE3 · Category ID");
            var cookie = await SoapAsync("GetCookie", $"<oldCookie/><lastChange>{DateTime.UtcNow.AddYears(-2):yyyy-MM-ddTHH:mm:ss.fffffffZ}</lastChange><currentTime>{DateTime.UtcNow:yyyy-MM-ddTHH:mm:ss.fffZ}</currentTime><protocolVersion>1.40</protocolVersion>", token);
            var cookieNode = Elements(cookie, "GetCookieResult").Single();
            var expiration = Elements(cookieNode, "Expiration").Single().Value;
            var encrypted = Elements(cookieNode, "EncryptedData").Single().Value;
            int[] baseline = { 1, 2, 3, 11, 19, 544, 549, 2359974, 2359977, 5169044, 8788830, 23110993, 23110994, 54341900, 54343656, 59830006, 59830007, 59830008, 60484010, 62450018, 62450019, 62450020, 66027979, 66053150, 97657898, 98822896, 98959022, 98959023, 98959024, 98959025, 98959026, 104433538, 104900364, 105489019, 117765322, 129905029, 130040031, 132387090, 132393049, 133399034, 138537048, 140377312, 143747671, 158941041, 158941042, 158941043, 158941044, 159123858, 159130928, 164836897, 164847386, 164848327, 164852241, 164852246, 164852252, 164852253 };
            var cached = new HashSet<string>();
            XDocument sync = new XDocument(new XElement("Responses"));
            var fullName = Path.GetFileNameWithoutExtension(package.FileName);
            for (var round = 0; round < 8; round++)
            {
                var page = ExpandFragments(await SoapAsync("SyncUpdates", $"<cookie><Expiration>{Escape(expiration)}</Expiration><EncryptedData>{Escape(encrypted)}</EncryptedData></cookie>" +
                $"<parameters><ExpressQuery>false</ExpressQuery>" +
                $"<InstalledNonLeafUpdateIDs>{string.Concat(baseline.Select(i => $"<int>{i}</int>"))}</InstalledNonLeafUpdateIDs>" +
                $"<OtherCachedUpdateIDs>{string.Concat(cached.Select(i => $"<int>{i}</int>"))}</OtherCachedUpdateIDs>" +
                $"<SkipSoftwareSync>false</SkipSoftwareSync><NeedTwoGroupOutOfScopeUpdates>true</NeedTwoGroupOutOfScopeUpdates>" +
                $"<FilterAppCategoryIds><CategoryIdentifier><Id>{Escape(package.CategoryId)}</Id></CategoryIdentifier></FilterAppCategoryIds><TreatAppCategoryIdsAsInstalled>true</TreatAppCategoryIdsAsInstalled><AlsoPerformRegularSync>false</AlsoPerformRegularSync><ComputerSpec/>" +
                $"<ExtendedUpdateInfoParameters><XmlUpdateFragmentTypes><XmlUpdateFragmentType>Extended</XmlUpdateFragmentType></XmlUpdateFragmentTypes><Locales><string>en-US</string><string>en</string></Locales></ExtendedUpdateInfoParameters><ClientPreferredLanguages><string>en-US</string></ClientPreferredLanguages>" +
                $"<ProductsParameters><SyncCurrentVersionOnly>false</SyncCurrentVersionOnly><DeviceAttributes>{Device}</DeviceAttributes><CallerAttributes>Interactive=1;IsSeeker=0;</CallerAttributes><Products/></ProductsParameters></parameters>", token));
                sync.Root.Add(new XElement(page.Root));
                if (Elements(sync, "File").Any(e => (string)e.Attribute("InstallerSpecificIdentifier") == fullName)) break;
                var count = cached.Count;
                foreach (var entry in Elements(page, "UpdateInfo").Concat(Elements(page, "Update")))
                {
                    var value = entry.Elements().FirstOrDefault(e => e.Name.LocalName == "ID")?.Value;
                    if (long.TryParse(value, out _)) cached.Add(value);
                }
                var nextCookie = Elements(page, "NewCookie").FirstOrDefault();
                if (nextCookie != null)
                {
                    expiration = Elements(nextCookie, "Expiration").FirstOrDefault()?.Value ?? expiration;
                    encrypted = Elements(nextCookie, "EncryptedData").FirstOrDefault()?.Value ?? encrypted;
                }
                if (count == cached.Count) break;
            }
            var file = Elements(sync, "File").FirstOrDefault(e => (string)e.Attribute("InstallerSpecificIdentifier") == fullName && ((string)e.Attribute("FileName"))?.EndsWith(Path.GetExtension(package.FileName), StringComparison.OrdinalIgnoreCase) == true)
                ?? throw new InvalidDataException($"FE3 · {fullName}");
            var update = file.Ancestors().FirstOrDefault(e => e.Elements().Any(c => c.Name.LocalName == "ID")) ?? throw new InvalidDataException("FE3 · ID");
            var id = update.Elements().Single(e => e.Name.LocalName == "ID").Value;
            var metadata = Elements(sync, "UpdateInfo").Concat(Elements(sync, "Update")).Where(e => e.Elements().Any(c => c.Name.LocalName == "ID" && c.Value == id)).SelectMany(e => Elements(e, "UpdateIdentity")).FirstOrDefault()
                ?? throw new InvalidDataException("FE3 · UpdateIdentity");
            var locations = await SoapAsync("GetExtendedUpdateInfo2", $"<updateIDs><UpdateIdentity><UpdateID>{Escape((string)metadata.Attribute("UpdateID"))}</UpdateID><RevisionNumber>{Escape((string)metadata.Attribute("RevisionNumber"))}</RevisionNumber></UpdateIdentity></updateIDs>" +
                $"<infoTypes><XmlUpdateFragmentType>FileUrl</XmlUpdateFragmentType></infoTypes><deviceAttributes>{Device}</deviceAttributes>", token);
            var digest = (string)file.Attribute("Digest");
            if (string.IsNullOrEmpty(digest)) throw new InvalidDataException("FE3 digest");
            foreach (var location in Elements(locations, "FileLocation"))
            {
                if (location.Elements().FirstOrDefault(e => e.Name.LocalName == "FileDigest")?.Value != digest) continue;
                if (!Uri.TryCreate(location.Elements().FirstOrDefault(e => e.Name.LocalName == "Url")?.Value, UriKind.Absolute, out var url)) continue;
                // Some official Delivery CDN hosts do not support HTTPS. The expected
                // SHA-256 comes from the TLS-validated catalog and is checked before extraction.
                if (IsMicrosoftDownload(url) && package.Sha256 != null) return new StorePackage(package.FileName, package.Version, url, package.Sha256, package.CategoryId);
            }
            throw new InvalidDataException("FE3 · CDN URL");
        }
        public static bool IsMicrosoftDownload(Uri uri) => (uri.Scheme == "http" || uri.Scheme == "https") && (uri.Host == "delivery.mp.microsoft.com" || uri.Host.EndsWith(".delivery.mp.microsoft.com", StringComparison.OrdinalIgnoreCase));
    }

}
