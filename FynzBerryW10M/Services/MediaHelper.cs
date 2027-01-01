using System;
using System.Net;
using System.Runtime.InteropServices.WindowsRuntime;
using System.Text.RegularExpressions;
using Windows.Data.Json;
using Windows.Storage.Streams;
using Windows.UI;
using Windows.UI.Xaml.Media;
using Windows.UI.Xaml.Media.Imaging;

namespace FynzBerryW10M.Services
{
    public class ParsedMedia
    {
        public string CleanText { get; set; } = "";
        public string ImageUrl { get; set; } = "";
        public string VideoUrl { get; set; } = "";
        public string AudioUrl { get; set; } = "";
    }

    public static class MediaHelper
    {
        private static readonly Regex TagUrlRegex = new Regex(@"\[(FOTO|IMAGE|VIDEO|AUDIO|VOICE|FILE|STIKER|STICKER)\]\s*(https?://\S+)", RegexOptions.IgnoreCase);
        private static readonly Regex AnyTagRegex = new Regex(@"\[(FOTO|IMAGE|VIDEO|AUDIO|VOICE|FILE|STIKER|STICKER)\]", RegexOptions.IgnoreCase);
        private static readonly Regex GoogleUrlRegex = new Regex(@"https?://(?:drive\.google\.com|docs\.google\.com|lh3\.googleusercontent\.com)/\S+", RegexOptions.IgnoreCase);
        private static readonly Regex DriveIdD = new Regex(@"/d/([a-zA-Z0-9_-]{10,})");
        private static readonly Regex DriveIdParam = new Regex(@"[?&]id=([a-zA-Z0-9_-]{10,})");
        private static readonly Regex DataUriRegex = new Regex(@"(?:\[FOTO\]\s*)?(data:image/[a-zA-Z0-9.+-]+;base64,[A-Za-z0-9+/=]+)", RegexOptions.IgnoreCase);

        public static string StripRawMediaLinks(string raw)
        {
            if (string.IsNullOrWhiteSpace(raw)) return "";
            var pm = Parse(null, raw);
            if (!string.IsNullOrWhiteSpace(pm.CleanText)) return pm.CleanText;
            if (!string.IsNullOrEmpty(pm.VideoUrl)) return "🎥 Video";
            if (!string.IsNullOrEmpty(pm.AudioUrl)) return "🎵 Audio";
            if (!string.IsNullOrEmpty(pm.ImageUrl)) return "📷 Foto";
            return "";
        }

        public static ParsedMedia Parse(JsonObject obj, string rawText)
        {
            var pm = new ParsedMedia();
            string text = WebUtility.HtmlDecode(rawText ?? "");

            if (obj != null)
            {
                string img = FirstNonEmpty(obj, "imageUrl", "mediaUrl", "photoUrl", "media");
                string vid = FirstNonEmpty(obj, "videoUrl");
                string aud = FirstNonEmpty(obj, "audioUrl");
                string type = FirstNonEmpty(obj, "type", "mediaType").ToLowerInvariant();

                if (!string.IsNullOrEmpty(vid)) pm.VideoUrl = vid;
                if (!string.IsNullOrEmpty(aud)) pm.AudioUrl = aud;
                if (!string.IsNullOrEmpty(img))
                {
                    if (type == "video" || IsVideoUrl(img))
                    {
                        if (string.IsNullOrEmpty(pm.VideoUrl)) pm.VideoUrl = img;
                    }
                    else if (type == "audio" || IsAudioUrl(img))
                    {
                        if (string.IsNullOrEmpty(pm.AudioUrl)) pm.AudioUrl = img;
                    }
                    else pm.ImageUrl = img;
                }
            }

            if (text.Contains("data:image/"))
            {
                var dm = DataUriRegex.Match(text);
                if (dm.Success)
                {
                    if (string.IsNullOrEmpty(pm.ImageUrl)) pm.ImageUrl = dm.Groups[1].Value.Trim();
                    text = text.Replace(dm.Groups[0].Value, "").Trim();
                }
            }

            text = TagUrlRegex.Replace(text, m =>
            {
                string tag = m.Groups[1].Value.ToUpperInvariant();
                string url = m.Groups[2].Value.Trim();
                if (tag == "VIDEO" || IsVideoUrl(url))
                {
                    if (string.IsNullOrEmpty(pm.VideoUrl)) pm.VideoUrl = url;
                }
                else if (tag == "AUDIO" || tag == "VOICE" || IsAudioUrl(url))
                {
                    if (string.IsNullOrEmpty(pm.AudioUrl)) pm.AudioUrl = url;
                }
                else
                {
                    if (string.IsNullOrEmpty(pm.ImageUrl)) pm.ImageUrl = url;
                }
                return "";
            });

            // Sembunyikan SEMUA link Google Drive / Docs / googleusercontent dari teks
            text = GoogleUrlRegex.Replace(text, m =>
            {
                string url = m.Value.Trim();
                if (string.IsNullOrEmpty(pm.ImageUrl) && string.IsNullOrEmpty(pm.VideoUrl))
                {
                    if (IsVideoUrl(url)) pm.VideoUrl = url;
                    else pm.ImageUrl = url;
                }
                return "";
            });

            text = AnyTagRegex.Replace(text, "");

            pm.ImageUrl = NormalizeDirectUrl(pm.ImageUrl);
            pm.VideoUrl = NormalizeDirectUrl(pm.VideoUrl);
            pm.AudioUrl = NormalizeDirectUrl(pm.AudioUrl);
            pm.CleanText = Regex.Replace(text, @"[ \t]{2,}", " ").Trim();
            return pm;
        }

        public static string NormalizeDirectUrl(string url)
        {
            if (string.IsNullOrWhiteSpace(url)) return "";
            url = url.Trim();
            if (url.StartsWith("data:", StringComparison.OrdinalIgnoreCase)) return url;

            if (url.Contains("drive.google.com") || url.Contains("docs.google.com"))
            {
                var m1 = DriveIdD.Match(url);
                if (m1.Success) return "https://drive.google.com/uc?export=view&id=" + m1.Groups[1].Value;
                var m2 = DriveIdParam.Match(url);
                if (m2.Success) return "https://drive.google.com/uc?export=view&id=" + m2.Groups[1].Value;
            }
            return url;
        }

        public static bool IsVideoUrl(string url)
        {
            if (string.IsNullOrEmpty(url)) return false;
            string l = url.ToLowerInvariant();
            return l.Contains(".mp4") || l.Contains(".webm") || l.Contains(".mov") || l.Contains(".mkv");
        }

        public static bool IsAudioUrl(string url)
        {
            if (string.IsNullOrEmpty(url)) return false;
            string l = url.ToLowerInvariant();
            return l.Contains(".mp3") || l.Contains(".m4a") || l.Contains(".wav") || l.Contains(".ogg");
        }

        public static ImageSource ToImageSource(string url)
        {
            if (string.IsNullOrWhiteSpace(url)) return null;
            url = NormalizeDirectUrl(url);
            try
            {
                if (url.StartsWith("data:image/", StringComparison.OrdinalIgnoreCase))
                {
                    int comma = url.IndexOf(',');
                    if (comma < 0) return null;
                    string b64 = url.Substring(comma + 1);
                    byte[] bytes = Convert.FromBase64String(b64);
                    var bmp = new BitmapImage();
                    var stream = new InMemoryRandomAccessStream();
                    stream.WriteAsync(bytes.AsBuffer()).AsTask().GetAwaiter().GetResult();
                    stream.Seek(0);
                    bmp.SetSource(stream);
                    return bmp;
                }
                if (url.StartsWith("http://", StringComparison.OrdinalIgnoreCase) || url.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
                {
                    return new BitmapImage(new Uri(url));
                }
            }
            catch { }
            return null;
        }

        public static Brush ParseHexBrush(string hex, Color fallback)
        {
            try
            {
                hex = (hex ?? "").Trim().TrimStart('#');
                if (hex.Length == 6)
                {
                    byte r = Convert.ToByte(hex.Substring(0, 2), 16);
                    byte g = Convert.ToByte(hex.Substring(2, 2), 16);
                    byte b = Convert.ToByte(hex.Substring(4, 2), 16);
                    return new SolidColorBrush(Color.FromArgb(255, r, g, b));
                }
            }
            catch { }
            return new SolidColorBrush(fallback);
        }

        private static string FirstNonEmpty(JsonObject o, params string[] keys)
        {
            foreach (var k in keys)
            {
                if (o.ContainsKey(k) && o[k].ValueType == JsonValueType.String)
                {
                    string v = o.GetNamedString(k).Trim();
                    if (!string.IsNullOrEmpty(v)) return v;
                }
            }
            return "";
        }
    }
}
