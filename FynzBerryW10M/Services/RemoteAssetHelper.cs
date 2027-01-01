using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Windows.Data.Json;

namespace FynzBerryW10M.Services
{
    public static class RemoteAssetHelper
    {
        public const string ManifestUrl = "https://fynz-assets.farensme6.workers.dev/assets_manifest.json";
        private static readonly Dictionary<string, string> PathToUrl = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        public static int TotalAssets => PathToUrl.Count;

        public static async Task SyncManifestAsync()
        {
            string raw = await RestClient.GetAsync(ManifestUrl);
            if (string.IsNullOrWhiteSpace(raw) || raw.Trim() == "null") return;
            try
            {
                var root = JsonObject.Parse(raw);
                foreach (var kv in root)
                {
                    if (kv.Value.ValueType == JsonValueType.String)
                    {
                        PathToUrl[kv.Key] = kv.Value.GetString();
                    }
                    else if (kv.Value.ValueType == JsonValueType.Object)
                    {
                        var sub = kv.Value.GetObject();
                        foreach (var sk in sub)
                        {
                            if (sk.Value.ValueType == JsonValueType.String)
                                PathToUrl[kv.Key + "/" + sk.Key] = sk.Value.GetString();
                        }
                    }
                    else if (kv.Value.ValueType == JsonValueType.Array)
                    {
                        var arr = kv.Value.GetArray();
                        foreach (var item in arr)
                        {
                            if (item.ValueType == JsonValueType.Object)
                            {
                                var o = item.GetObject();
                                string path = o.ContainsKey("path") && o["path"].ValueType == JsonValueType.String ? o.GetNamedString("path") : "";
                                string url = o.ContainsKey("url") && o["url"].ValueType == JsonValueType.String ? o.GetNamedString("url") : "";
                                if (!string.IsNullOrEmpty(path) && !string.IsNullOrEmpty(url))
                                    PathToUrl[path] = url;
                            }
                        }
                    }
                }
            }
            catch { }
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
    }
}
