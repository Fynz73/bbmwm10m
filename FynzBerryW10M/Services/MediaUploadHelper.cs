using System;
using System.IO;
using System.Net.Http;
using System.Runtime.InteropServices.WindowsRuntime;
using System.Text;
using System.Threading.Tasks;
using Windows.Data.Json;
using Windows.Storage;
using Windows.Storage.Pickers;

namespace FynzBerryW10M.Services
{
    public class UploadResult
    {
        public bool Ok { get; set; }
        public string Url { get; set; } = "";
        public string MimeType { get; set; } = "";
        public string Error { get; set; } = "";
    }

    public static class MediaUploadHelper
    {
        public const string DriveEndpoint =
            "https://script.google.com/macros/s/AKfycbwV800u_AZghdnpByaidGJoUueQD4r1-mC0pOvzT927hYiWpDMLk3q55RM8Vkuo3Pgz/exec";
        public const string DriveFolderId = "1b-IuTfloSpZg_2McGMRdmn-4JZA7_HUn";

        private static readonly HttpClient Client = new HttpClient { Timeout = TimeSpan.FromSeconds(60) };

        public static async Task<StorageFile> PickImageAsync()
        {
            var picker = new FileOpenPicker
            {
                ViewMode = PickerViewMode.Thumbnail,
                SuggestedStartLocation = PickerLocationId.PicturesLibrary
            };
            picker.FileTypeFilter.Add(".jpg");
            picker.FileTypeFilter.Add(".jpeg");
            picker.FileTypeFilter.Add(".png");
            picker.FileTypeFilter.Add(".webp");
            picker.FileTypeFilter.Add(".gif");
            return await picker.PickSingleFileAsync();
        }

        public static async Task<StorageFile> PickVideoAsync()
        {
            var picker = new FileOpenPicker
            {
                ViewMode = PickerViewMode.Thumbnail,
                SuggestedStartLocation = PickerLocationId.VideosLibrary
            };
            picker.FileTypeFilter.Add(".mp4");
            picker.FileTypeFilter.Add(".m4v");
            picker.FileTypeFilter.Add(".mov");
            picker.FileTypeFilter.Add(".3gp");
            return await picker.PickSingleFileAsync();
        }

        public static async Task<StorageFile> PickAudioAsync()
        {
            var picker = new FileOpenPicker
            {
                ViewMode = PickerViewMode.List,
                SuggestedStartLocation = PickerLocationId.MusicLibrary
            };
            picker.FileTypeFilter.Add(".m4a");
            picker.FileTypeFilter.Add(".mp3");
            picker.FileTypeFilter.Add(".wav");
            picker.FileTypeFilter.Add(".ogg");
            picker.FileTypeFilter.Add(".aac");
            return await picker.PickSingleFileAsync();
        }

        public static async Task<StorageFile> PickMediaAsync()
        {
            var picker = new FileOpenPicker
            {
                ViewMode = PickerViewMode.Thumbnail,
                SuggestedStartLocation = PickerLocationId.PicturesLibrary
            };
            picker.FileTypeFilter.Add(".jpg");
            picker.FileTypeFilter.Add(".jpeg");
            picker.FileTypeFilter.Add(".png");
            picker.FileTypeFilter.Add(".webp");
            picker.FileTypeFilter.Add(".gif");
            picker.FileTypeFilter.Add(".mp4");
            picker.FileTypeFilter.Add(".m4v");
            picker.FileTypeFilter.Add(".mov");
            picker.FileTypeFilter.Add(".mp3");
            picker.FileTypeFilter.Add(".m4a");
            return await picker.PickSingleFileAsync();
        }

        public static async Task<UploadResult> UploadFileAsync(StorageFile file, string prefix)
        {
            if (file == null) return new UploadResult { Ok = false, Error = "File batal dipilih." };
            try
            {
                string mime = GuessMime(file.Name, file.ContentType);
                var buf = await FileIO.ReadBufferAsync(file);
                byte[] bytes = buf.ToArray();
                string b64 = Convert.ToBase64String(bytes);

                // Exact DriveBridgeClient.kt payload schema (uses "base64", returns "fileId" / "id" / "url")
                var payload = new JsonObject();
                payload.SetNamedValue("folderId", JsonValue.CreateStringValue(DriveFolderId));
                payload.SetNamedValue("fileName", JsonValue.CreateStringValue(prefix + "_" + DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() + "_" + file.Name));
                payload.SetNamedValue("mimeType", JsonValue.CreateStringValue(mime));
                payload.SetNamedValue("base64", JsonValue.CreateStringValue(b64));

                try
                {
                    var content = new StringContent(payload.Stringify(), Encoding.UTF8, "application/json");
                    var resp = await Client.PostAsync(DriveEndpoint, content);
                    string raw = await resp.Content.ReadAsStringAsync();
                    if (resp.IsSuccessStatusCode && !string.IsNullOrWhiteSpace(raw) && raw.Trim().StartsWith("{"))
                    {
                        var o = JsonObject.Parse(raw);
                        string url = "";
                        if (o.ContainsKey("directUrl") && o["directUrl"].ValueType == JsonValueType.String) url = o.GetNamedString("directUrl");
                        else if (o.ContainsKey("url") && o["url"].ValueType == JsonValueType.String) url = o.GetNamedString("url");
                        else if (o.ContainsKey("fileUrl") && o["fileUrl"].ValueType == JsonValueType.String) url = o.GetNamedString("fileUrl");
                        else if (o.ContainsKey("webContentLink") && o["webContentLink"].ValueType == JsonValueType.String) url = o.GetNamedString("webContentLink");

                        if (string.IsNullOrWhiteSpace(url))
                        {
                            string fid = "";
                            if (o.ContainsKey("fileId") && o["fileId"].ValueType == JsonValueType.String) fid = o.GetNamedString("fileId");
                            else if (o.ContainsKey("id") && o["id"].ValueType == JsonValueType.String) fid = o.GetNamedString("id");
                            if (!string.IsNullOrWhiteSpace(fid))
                                url = "https://drive.google.com/uc?export=download&id=" + fid;
                        }

                        if (!string.IsNullOrWhiteSpace(url))
                            return new UploadResult { Ok = true, Url = url, MimeType = mime };
                    }
                }
                catch { }

                // Fallback base64 HANYA untuk gambar kecil (jangan pernah untuk audio/VN agar tidak tampil kode base64 di chat!)
                if (mime.StartsWith("image/", StringComparison.OrdinalIgnoreCase) && bytes.Length <= 1_200_000)
                {
                    return new UploadResult { Ok = true, Url = "data:" + mime + ";base64," + b64, MimeType = mime };
                }

                return new UploadResult { Ok = false, Error = "Gagal mengunggah media ke server DriveBridge. Periksa koneksi internet." };
            }
            catch (Exception ex)
            {
                return new UploadResult { Ok = false, Error = ex.Message };
            }
        }

        private static string GuessMime(string name, string fallback)
        {
            string l = (name ?? "").ToLowerInvariant();
            if (l.EndsWith(".png")) return "image/png";
            if (l.EndsWith(".webp")) return "image/webp";
            if (l.EndsWith(".gif")) return "image/gif";
            if (l.EndsWith(".jpg") || l.EndsWith(".jpeg")) return "image/jpeg";
            if (l.EndsWith(".mp4") || l.EndsWith(".m4v")) return "video/mp4";
            if (l.EndsWith(".mov")) return "video/quicktime";
            if (l.EndsWith(".3gp")) return "video/3gpp";
            if (l.EndsWith(".mp3")) return "audio/mpeg";
            if (l.EndsWith(".m4a")) return "audio/mp4";
            if (l.EndsWith(".wav")) return "audio/wav";
            if (l.EndsWith(".ogg")) return "audio/ogg";
            if (l.EndsWith(".aac")) return "audio/aac";
            return string.IsNullOrEmpty(fallback) ? "application/octet-stream" : fallback;
        }
    }
}
