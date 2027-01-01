using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Windows.Data.Json;

namespace FynzBerryW10M.Services
{
    public class CachedProfile
    {
        public string Pin { get; set; }
        public string Name { get; set; }
        public string PhotoUrl { get; set; }
        public string Status { get; set; }
    }

    public static class ProfileCache
    {
        private static readonly Dictionary<string, CachedProfile> Map = new Dictionary<string, CachedProfile>(StringComparer.OrdinalIgnoreCase);

        public static CachedProfile Get(string pin)
        {
            if (string.IsNullOrWhiteSpace(pin)) return null;
            return Map.TryGetValue(pin.Trim(), out var p) ? p : null;
        }

        public static async Task LoadAllAsync()
        {
            string raw = await RestClient.GetAsync(FirebaseConfig.URL_PROFILE + "/profiles.json");
            if (string.IsNullOrWhiteSpace(raw) || raw.Trim() == "null") return;
            try
            {
                var root = JsonObject.Parse(raw);
                foreach (var kv in root)
                {
                    if (kv.Value.ValueType != JsonValueType.Object) continue;
                    var o = kv.Value.GetObject();
                    string pin = kv.Key;
                    string name = GetStr(o, "name", GetStr(o, "displayName", pin));
                    string photo = GetStr(o, "photoUrl", GetStr(o, "avatarUrl", GetStr(o, "avatar", "")));
                    string status = GetStr(o, "status", GetStr(o, "bio", ""));
                    Map[pin] = new CachedProfile
                    {
                        Pin = pin,
                        Name = name,
                        PhotoUrl = photo,
                        Status = status
                    };
                }
            }
            catch { }
        }

        public static string GetStr(JsonObject o, string key, string def)
        {
            if (o != null && o.ContainsKey(key) && o[key].ValueType == JsonValueType.String)
                return o.GetNamedString(key);
            return def;
        }
    }
}
