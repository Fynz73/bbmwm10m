using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Threading.Tasks;
using Windows.Data.Json;
using Windows.Storage;

namespace FynzBerryW10M.Services
{
    public class RemoteAssetItem
    {
        public string Path { get; set; }
        public string Name { get; set; }
        public string Folder { get; set; }
        public string Url { get; set; }
    }

    public static class RemoteAssetHelper
    {
        public const string ManifestUrl = "https://fynz-assets.farensme6.workers.dev/assets_manifest.json";
        private static readonly HttpClient Client = new HttpClient { Timeout = TimeSpan.FromSeconds(15) };
        private static readonly Dictionary<string, string> PathToUrl = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        private static readonly Dictionary<string, List<RemoteAssetItem>> ByFolder = new Dictionary<string, List<RemoteAssetItem>>(StringComparer.OrdinalIgnoreCase);
        private static string _baseUrl = "";

        public static int TotalAssets => PathToUrl.Count;
        public static string LastStatus { get; private set; } = "Belum disinkronkan";

        static RemoteAssetHelper()
        {
            try
            {
                Client.DefaultRequestHeaders.TryAddWithoutValidation("User-Agent", "FynzBerryW10M/1.6.0.21");
            }
            catch { }
        }

        public static string ResolveUrl(string relPath)
        {
            if (string.IsNullOrWhiteSpace(relPath)) return "";
            string clean = relPath.Trim().TrimStart('/').Replace("\\", "/");
            if (PathToUrl.TryGetValue(clean, out string mapped) && !string.IsNullOrWhiteSpace(mapped))
                return mapped;
            if (!string.IsNullOrWhiteSpace(_baseUrl))
                return _baseUrl.TrimEnd('/') + "/" + clean;
            return "https://fynz-assets.farensme6.workers.dev/" + clean;
        }

        public static async Task SyncManifestAsync()
        {
            try
            {
                string raw = await Client.GetStringAsync(ManifestUrl);
                if (string.IsNullOrWhiteSpace(raw) || raw.Trim() == "null")
                {
                    LastStatus = "Manifest kosong";
                    return;
                }
                await LocalCache.WriteAsync("assets_manifest", raw);
                int count = ParseManifest(raw);
                LastStatus = "Terhubung (" + count + " aset)";
            }
            catch (Exception ex)
            {
                string cached = await LocalCache.ReadAsync("assets_manifest");
                if (!string.IsNullOrWhiteSpace(cached))
                {
                    int count = ParseManifest(cached);
                    LastStatus = "Cache lokal (" + count + " aset)";
                }
                else
                {
                    LastStatus = "Gagal sinkron: " + ex.Message;
                }
            }
        }

        public static int ParseManifest(string raw)
        {
            try
            {
                PathToUrl.Clear();
                ByFolder.Clear();

                string t = raw.Trim();
                var root = JsonObject.Parse(t);

                _baseUrl = "";
                if (root.ContainsKey("baseUrl") && root["baseUrl"].ValueType == JsonValueType.String)
                    _baseUrl = root.GetNamedString("baseUrl").Trim().TrimEnd('/');

                // Format utama FynzBerry: { "baseUrl": "...", "assets": { "gif": [...], "sticker": [...], "emoji": [...] } }
                if (root.ContainsKey("assets") && root["assets"].ValueType == JsonValueType.Object)
                {
                    var assetsObj = root.GetNamedObject("assets");
                    foreach (var folderKv in assetsObj)
                    {
                        string folder = folderKv.Key.Trim().ToLowerInvariant();
                        if (folderKv.Value.ValueType != JsonValueType.Array) continue;
                        var arr = folderKv.Value.GetArray();
                        var list = new List<RemoteAssetItem>();

                        foreach (var elem in arr)
                        {
                            if (elem.ValueType != JsonValueType.Object) continue;
                            var item = elem.GetObject();
                            string path = item.ContainsKey("path") && item["path"].ValueType == JsonValueType.String
                                ? item.GetNamedString("path").Trim().TrimStart('/')
                                : "";
                            string url = item.ContainsKey("url") && item["url"].ValueType == JsonValueType.String
                                ? item.GetNamedString("url").Trim()
                                : "";

                            if (string.IsNullOrEmpty(path)) continue;
                            if (string.IsNullOrEmpty(url) && !string.IsNullOrEmpty(_baseUrl))
                                url = _baseUrl + "/" + path;

                            if (url.StartsWith("http://", StringComparison.OrdinalIgnoreCase) ||
                                url.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
                            {
                                PathToUrl[path] = url;
                                string name = path.Contains("/") ? path.Substring(path.LastIndexOf('/') + 1) : path;
                                list.Add(new RemoteAssetItem { Path = path, Name = name, Folder = folder, Url = url });
                            }
                        }

                        if (list.Count > 0)
                            ByFolder[folder] = list;
                    }
                    return PathToUrl.Count;
                }

                // Fallback: array root langsung
                if (t.StartsWith("["))
                {
                    ParseFlatArray(JsonArray.Parse(t), "misc");
                }
            }
            catch { }
            return PathToUrl.Count;
        }

        private static void ParseFlatArray(JsonArray arr, string folder)
        {
            var list = new List<RemoteAssetItem>();
            foreach (var elem in arr)
            {
                if (elem.ValueType != JsonValueType.Object) continue;
                var o = elem.GetObject();
                string path = o.ContainsKey("path") && o["path"].ValueType == JsonValueType.String ? o.GetNamedString("path").Trim().TrimStart('/') : "";
                string url = o.ContainsKey("url") && o["url"].ValueType == JsonValueType.String ? o.GetNamedString("url").Trim() : "";
                if (string.IsNullOrEmpty(url) && !string.IsNullOrEmpty(_baseUrl) && !string.IsNullOrEmpty(path))
                    url = _baseUrl + "/" + path;
                if (!string.IsNullOrEmpty(path) && !string.IsNullOrEmpty(url))
                {
                    PathToUrl[path] = url;
                    list.Add(new RemoteAssetItem { Path = path, Name = path, Folder = folder, Url = url });
                }
            }
            if (list.Count > 0) ByFolder[folder] = list;
        }

        public static List<RemoteAssetItem> ListByFolder(string folder)
        {
            if (ByFolder.TryGetValue(folder.ToLowerInvariant(), out var list))
                return list;
            return new List<RemoteAssetItem>();
        }

        public static string GetUrl(string path)
        {
            if (string.IsNullOrWhiteSpace(path)) return "";
            if (PathToUrl.TryGetValue(path.TrimStart('/'), out var url)) return url;
            foreach (var kv in PathToUrl)
            {
                if (kv.Key.EndsWith(path, StringComparison.OrdinalIgnoreCase))
                    return kv.Value;
            }
            return "";
        }

        public static async Task<StorageFile> DownloadAssetAsync(string path)
        {
            string url = GetUrl(path);
            if (string.IsNullOrEmpty(url)) return null;
            try
            {
                var rootFolder = ApplicationData.Current.LocalFolder;
                var assetFolder = await rootFolder.CreateFolderAsync("remote_assets", CreationCollisionOption.OpenIfExists);
                string safeName = path.Replace("/", "_").Replace("\\", "_");
                var existing = await assetFolder.TryGetItemAsync(safeName);
                if (existing is StorageFile f) return f;

                byte[] data = await Client.GetByteArrayAsync(url);
                var file = await assetFolder.CreateFileAsync(safeName, CreationCollisionOption.ReplaceExisting);
                await FileIO.WriteBytesAsync(file, data);
                return file;
            }
            catch { return null; }
        }
    }
}
