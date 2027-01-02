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
        public string OwnerPin { get; set; } = "";
        public HashSet<string> MemberPins { get; set; } = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        public bool HasMember(string pin)
        {
            if (string.IsNullOrWhiteSpace(pin)) return false;
            string norm = pin.Trim().ToUpperInvariant();
            if (!string.IsNullOrEmpty(OwnerPin) && OwnerPin.Trim().Equals(norm, StringComparison.OrdinalIgnoreCase))
                return true;
            return MemberPins.Contains(norm);
        }
    }

    public static class ProfileCache
    {
        private static readonly Dictionary<string, CachedProfile> Profiles = new Dictionary<string, CachedProfile>(StringComparer.OrdinalIgnoreCase);
        private static readonly Dictionary<string, CachedGroup> Groups = new Dictionary<string, CachedGroup>(StringComparer.OrdinalIgnoreCase);
        private static string _sigProfiles = "";
        private static string _sigGroups = "";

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

        public static async Task LoadFromDiskAsync()
        {
            string pRaw = await LocalCache.ReadAsync("profiles");
            if (!string.IsNullOrWhiteSpace(pRaw)) ParseProfiles(pRaw);
            string gRaw = await LocalCache.ReadAsync("groups");
            if (!string.IsNullOrWhiteSpace(gRaw)) ParseGroups(gRaw);
        }

        public static async Task<bool> SyncRemoteAsync()
        {
            var t1 = SyncProfilesAsync();
            var t2 = SyncGroupsAsync();
            await Task.WhenAll(t1, t2);
            return t1.Result || t2.Result;
        }

        public static async Task LoadAllAsync()
        {
            await LoadFromDiskAsync();
            await SyncRemoteAsync();
        }

        private static async Task<bool> SyncProfilesAsync()
        {
            string raw = await RestClient.GetAsync(FirebaseConfig.URL_PROFILE + "/profiles.json");
            if (string.IsNullOrWhiteSpace(raw) || raw.Trim() == "null") return false;
            string sig = LocalCache.Signature(raw);
            if (sig == _sigProfiles) return false;
            _sigProfiles = sig;
            ParseProfiles(raw);
            await LocalCache.WriteAsync("profiles", raw);
            return true;
        }

        private static async Task<bool> SyncGroupsAsync()
        {
            string raw = await RestClient.GetAsync(FirebaseConfig.URL_CHAT_GROUP + "/groups.json");
            if (string.IsNullOrWhiteSpace(raw) || raw.Trim() == "null") return false;
            string sig = LocalCache.Signature(raw);
            if (sig == _sigGroups) return false;
            _sigGroups = sig;
            ParseGroups(raw);
            await LocalCache.WriteAsync("groups", raw);
            return true;
        }

        private static void ParseProfiles(string raw)
        {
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

        private static void ParseGroups(string raw)
        {
            try
            {
                var root = JsonObject.Parse(raw);
                foreach (var kv in root)
                {
                    if (kv.Value.ValueType != JsonValueType.Object) continue;
                    var o = kv.Value.GetObject();
                    string gid = kv.Key;
                    var members = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                    string owner = GetStr(o, "ownerPin", GetStr(o, "creatorPin", GetStr(o, "adminPin", "")));
                    if (!string.IsNullOrWhiteSpace(owner)) members.Add(owner.Trim().ToUpperInvariant());
                    foreach (var field in new[] { "members", "participants", "memberPins", "admins" })
                    {
                        if (!o.ContainsKey(field)) continue;
                        var fv = o[field];
                        if (fv.ValueType == JsonValueType.Object)
                        {
                            foreach (var mk in fv.GetObject().Keys)
                            {
                                var val = fv.GetObject()[mk];
                                if (val.ValueType == JsonValueType.Boolean && !val.GetBoolean()) continue;
                                members.Add(mk.Trim().ToUpperInvariant());
                            }
                        }
                        else if (fv.ValueType == JsonValueType.Array)
                        {
                            foreach (var av in fv.GetArray())
                            {
                                if (av.ValueType == JsonValueType.String)
                                    members.Add(av.GetString().Trim().ToUpperInvariant());
                            }
                        }
                        else if (fv.ValueType == JsonValueType.String)
                        {
                            foreach (var part in fv.GetString().Split(','))
                            {
                                var pt = part.Trim().ToUpperInvariant();
                                if (!string.IsNullOrEmpty(pt)) members.Add(pt);
                            }
                        }
                    }
                    Groups[gid] = new CachedGroup
                    {
                        GroupId = gid,
                        Name = GetStr(o, "name", GetStr(o, "title", gid)),
                        Description = GetStr(o, "description", GetStr(o, "desc", "")),
                        PhotoUrl = GetStr(o, "photoUrl", GetStr(o, "avatar", GetStr(o, "icon", GetStr(o, "imageUrl", "")))),
                        OwnerPin = owner,
                        MemberPins = members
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
