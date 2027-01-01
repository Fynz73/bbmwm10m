using System;
using System.Threading.Tasks;
using Windows.Data.Json;
using Windows.System;

namespace FynzBerryW10M.Services
{
    public class UpdateInfo
    {
        public bool HasUpdate { get; set; }
        public string LatestVersion { get; set; } = UpdateHelper.CURRENT_VERSION;
        public string Changelog { get; set; } = "";
        public string DownloadUrl { get; set; } = "";
        public string Source { get; set; } = "";
        public bool ForceUpdate { get; set; }
        public string ErrorMessage { get; set; } = "";
    }

    public static class UpdateHelper
    {
        public const string CURRENT_VERSION = "1.6.0.21";
        public const string GITHUB_LATEST_API = "https://api.github.com/repos/Fynz73/bbmwm10m/releases/latest";
        public const string CURRENT_CHANGELOG =
            "• Background logo aplikasi dibuat transparan (RGBA) & splash dark theme.\n" +
            "• Profil disamakan aplikasi utama: banner/cover foto, avatar bulat, upload foto profil & banner, Status Ketersediaan, PIN BBM dengan ikon SVG Salin / QR Code / Share, Lokasi, Link/Bio, serta sub-tab Feed & Archive Story.\n" +
            "• Tab Grup dan Channel dipisahkan sepenuhnya.\n" +
            "• Asset server diperbaiki sesuai RemoteAssetManager.kt (baseUrl + assets.{folder}[]), sehingga semua stiker, GIF, dan emoji tampil.\n" +
            "• Upload media (Foto/Video/Audio) berfungsi di Profil, Feed, Story, dan Chat via FileOpenPicker + DriveBridge endpoint.\n" +
            "• Voice Note (VN) nyata dengan MediaCapture, signaling Call/Video Call ke node /calls, dan notifikasi toast untuk Pesan, PING!!!, serta Panggilan masuk.";

        public static async Task<UpdateInfo> CheckUpdateAsync()
        {
            var info = new UpdateInfo();

            // 1. Cek prioritas dari Firebase RTDB (node: /app_update_w10m.json)
            try
            {
                string fbUrl = FirebaseConfig.URL_MAIN + "/app_update_w10m.json";
                string raw = await RestClient.GetAsync(fbUrl);
                if (!string.IsNullOrWhiteSpace(raw) && raw.Trim() != "null")
                {
                    var obj = JsonObject.Parse(raw);
                    string ver = GetStr(obj, "versionName", GetStr(obj, "version", "")).Trim().TrimStart('v', 'V');
                    string dl = GetStr(obj, "downloadUrl", GetStr(obj, "url", "")).Trim();
                    string log = GetStr(obj, "changelog", GetStr(obj, "notes", "")).Trim();
                    bool force = obj.ContainsKey("forceUpdate") && obj["forceUpdate"].ValueType == JsonValueType.Boolean && obj.GetNamedBoolean("forceUpdate");

                    if (!string.IsNullOrEmpty(ver))
                    {
                        info.LatestVersion = ver;
                        info.DownloadUrl = dl;
                        info.Changelog = string.IsNullOrEmpty(log) ? "Pembaruan tersedia." : log;
                        info.ForceUpdate = force;
                        info.Source = "Firebase Server";
                        info.HasUpdate = IsNewerVersion(ver, CURRENT_VERSION);
                        return info;
                    }
                }
            }
            catch { }

            // 2. Fallback: Cek GitHub Releases terbaru (repo Fynz73/bbmwm10m)
            try
            {
                string rawGh = await RestClient.GetAsync(GITHUB_LATEST_API);
                if (!string.IsNullOrWhiteSpace(rawGh) && rawGh.Trim().StartsWith("{"))
                {
                    var obj = JsonObject.Parse(rawGh);
                    string tag = GetStr(obj, "tag_name", "").Trim().TrimStart('v', 'V');
                    string body = GetStr(obj, "body", "").Trim();
                    string dl = GetStr(obj, "html_url", "https://github.com/Fynz73/bbmwm10m/releases");

                    if (obj.ContainsKey("assets") && obj["assets"].ValueType == JsonValueType.Array)
                    {
                        var assets = obj.GetNamedArray("assets");
                        foreach (var a in assets)
                        {
                            if (a.ValueType != JsonValueType.Object) continue;
                            var ao = a.GetObject();
                            string aName = GetStr(ao, "name", "").ToLowerInvariant();
                            string aUrl = GetStr(ao, "browser_download_url", "");
                            if (!string.IsNullOrEmpty(aUrl) && (aName.EndsWith(".appx") || aName.EndsWith(".appxbundle") || aName.EndsWith(".msix")))
                            {
                                dl = aUrl;
                                break;
                            }
                        }
                    }

                    if (!string.IsNullOrEmpty(tag))
                    {
                        info.LatestVersion = tag;
                        info.DownloadUrl = dl;
                        info.Changelog = string.IsNullOrEmpty(body) ? "Rilis terbaru di GitHub." : body;
                        info.Source = "GitHub Releases";
                        info.HasUpdate = IsNewerVersion(tag, CURRENT_VERSION);
                        return info;
                    }
                }
            }
            catch { }

            info.ErrorMessage = "Belum ada rilis baru di server saat ini.";
            return info;
        }

        public static bool IsNewerVersion(string remote, string current)
        {
            var rParts = ParseVersionParts(remote);
            var cParts = ParseVersionParts(current);
            int max = Math.Max(rParts.Length, cParts.Length);
            for (int i = 0; i < max; i++)
            {
                int rv = i < rParts.Length ? rParts[i] : 0;
                int cv = i < cParts.Length ? cParts[i] : 0;
                if (rv > cv) return true;
                if (rv < cv) return false;
            }
            return false;
        }

        private static int[] ParseVersionParts(string v)
        {
            if (string.IsNullOrWhiteSpace(v)) return new[] { 0 };
            var tokens = v.Trim().TrimStart('v', 'V').Split('.');
            var res = new int[tokens.Length];
            for (int i = 0; i < tokens.Length; i++)
            {
                int num = 0;
                int.TryParse(tokens[i].Trim(), out num);
                res[i] = num;
            }
            return res;
        }

        public static async Task<bool> LaunchUpdateAsync(string url)
        {
            if (string.IsNullOrWhiteSpace(url)) return false;
            try
            {
                return await Launcher.LaunchUriAsync(new Uri(url));
            }
            catch
            {
                return false;
            }
        }

        private static string GetStr(JsonObject o, string key, string def)
        {
            if (o != null && o.ContainsKey(key) && o[key].ValueType == JsonValueType.String)
                return o.GetNamedString(key);
            return def;
        }
    }
}
