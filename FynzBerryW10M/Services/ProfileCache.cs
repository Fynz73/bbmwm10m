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
        public string Bio { get; set; }
        public long Coins { get; set; }
    }

    public class CachedGroup
    {
        public string GroupId { get; set; }
        public string Name { get; set; }
        public string Description { get; set; }
        public string PhotoUrl { get; set; }
    }

    public static class ProfileCache
    {
        private static readonly Dictionary<string, CachedProfile> Profiles = new Dictionary<string, CachedProfile>(StringComparer.OrdinalIgnoreCase);
        private static readonly Dictionary<string, CachedGroup> Groups = new Dictionary<string, CachedGroup>(StringComparer.OrdinalIgnoreCase);

        public static CachedProfile Get(string pin)
        {
            if (string.IsNullOrWhiteSpace(pin)) return null;
            return Profiles.TryGetValue(pin.Trim(), out var p) ? p : null;
        }

        public static CachedGroup GetGroup(string groupId)
        {
            if (string.IsNullOrWhiteSpace(groupId)) return null;
            return Groups.TryGetValue(groupId.Trim(), out var g) ? g : null;
        }

        public static IEnumerable<CachedGroup> AllGroups => Groups.Values;

        public static async Task LoadAllAsync()
        {
            await Task.WhenAll(LoadProfilesAsync(), LoadGroupsAsync());
        }

        private static async Task LoadProfilesAsync()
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
                    Profiles[pin] = new CachedProfile
                    {
                        Pin = pin,
                        Name = GetStr(o, "name", GetStr(o, "displayName", pin)),
                        PhotoUrl = GetStr(o, "photoUrl", GetStr(o, "avatarUrl", GetStr(o, "avatar", ""))),
                        Status = GetStr(o, "status", "Ada"),
                        Bio = GetStr(o, "bio", ""),
                        Coins = GetLong(o, "coins", GetLong(o, "koin", 0))
                    };
                }
            }
            catch { }
        }

        private static async Task LoadGroupsAsync()
        {
            string raw = await RestClient.GetAsync(FirebaseConfig.URL_CHAT_GROUP + "/groups.json");
            if (string.IsNullOrWhiteSpace(raw) || raw.Trim() == "null") return;
            try
            {
                var root = JsonObject.Parse(raw);
                foreach (var kv in root)
                {
                    if (kv.Value.ValueType != JsonValueType.Object) continue;
                    var o = kv.Value.GetObject();
                    string gid = kv.Key;
                    Groups[gid] = new CachedGroup
                    {
                        GroupId = gid,
                        Name = GetStr(o, "name", GetStr(o, "title", gid)),
                        Description = GetStr(o, "description", GetStr(o, "desc", "")),
                        PhotoUrl = GetStr(o, "photoUrl", GetStr(o, "avatar", GetStr(o, "icon", GetStr(o, "imageUrl", ""))))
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

        public static long GetLong(JsonObject o, string key, long def)
        {
            if (o != null && o.ContainsKey(key) && o[key].ValueType == JsonValueType.Number)
                return (long)o.GetNamedNumber(key);
            return def;
        }
    }
}
