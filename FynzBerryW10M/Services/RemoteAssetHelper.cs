using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Threading.Tasks;
using Windows.Data.Json;
using Windows.Storage;

namespace FynzBerryW10M.Services
{
    public static class RemoteAssetHelper
    {
        public const string ManifestUrl = "https://fynz-assets.farensme6.workers.dev/assets_manifest.json";
        private static readonly HttpClient Client = new HttpClient { Timeout = TimeSpan.FromSeconds(15) };
        private static readonly Dictionary<string, string> PathToUrl = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        public static int TotalAssets => PathToUrl.Count;
        public static string LastStatus { get; private set; } = "Belum disinkronkan";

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
                ParseManifest(raw);
                LastStatus = "Terhubung (" + PathToUrl.Count + " aset)";
            }
            catch (Exception ex)
            {
                string cached = await LocalCache.ReadAsync("assets_manifest");
                if (!string.IsNullOrWhiteSpace(cached))
                {
                    ParseManifest(cached);
                    LastStatus = "Cache lokal (" + PathToUrl.Count + " aset)";
                }
                else
                {
                    LastStatus = "Gagal sinkron: " + ex.Message;
                }
            }
        }

        private static void ParseManifest(string raw)
        {
            try
            {
                string t = raw.Trim();
                if (t.StartsWith("["))
                {
                    ParseArray(JsonArray.Parse(t));
                    return;
                }
                var root = JsonObject.Parse(t);
                foreach (var kv in root)
                {
                    if (kv.Value.ValueType == JsonValueType.String)
                    {
                        string v = kv.Value.GetString();
                        if (v.StartsWith("http", StringComparison.OrdinalIgnoreCase))
                            PathToUrl[kv.Key] = v;
                    }
                    else if (kv.Value.ValueType == JsonValueType.Object)
                    {
                        var sub = kv.Value.GetObject();
                        foreach (var sk in sub)
                        {
                            if (sk.Value.ValueType == JsonValueType.String)
                                PathToUrl[kv.Key + "/" + sk.Key] = sk.Value.GetString();
                            else if (sk.Value.ValueType == JsonValueType.Array)
                                ParseArray(sk.Value.GetArray());
                        }
                    }
                    else if (kv.Value.ValueType == JsonValueType.Array)
                    {
                        ParseArray(kv.Value.GetArray());
                    }
                }
            }
            catch { }
        }

        private static void ParseArray(JsonArray arr)
        {
            foreach (var item in arr)
            {
                if (item.ValueType != JsonValueType.Object) continue;
                var o = item.GetObject();
                string path = o.ContainsKey("path") && o["path"].ValueType == JsonValueType.String ? o.GetNamedString("path") :
                              o.ContainsKey("name") && o["name"].ValueType == JsonValueType.String ? o.GetNamedString("name") : "";
                string url = o.ContainsKey("url") && o["url"].ValueType == JsonValueType.String ? o.GetNamedString("url") : "";
                if (!string.IsNullOrEmpty(path) && !string.IsNullOrEmpty(url))
                    PathToUrl[path] = url;
            }
        }

        public static string GetUrl(string path)
        {
            if (string.IsNullOrWhiteSpace(path)) return "";
            if (PathToUrl.TryGetValue(path, out var url)) return url;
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
