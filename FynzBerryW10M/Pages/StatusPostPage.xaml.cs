using System;
using Windows.Data.Json;
using Windows.Storage;
using Windows.UI;
using Windows.UI.Xaml;
using Windows.UI.Xaml.Controls;
using Windows.UI.Xaml.Media;
using Windows.UI.Xaml.Media.Imaging;
using Windows.UI.Xaml.Navigation;
using FynzBerryW10M.Services;

namespace FynzBerryW10M.Pages
{
    public sealed partial class StatusPostPage : Page
    {
        private static readonly string[] BgColors =
        {
            "#0B5D4A", "#7C3AED", "#0089C9", "#DC2626", "#D97706", "#1E293B", "#BE185D"
        };

        private int _bgIndex = 0;
        private string _targetType = "story"; // "story" or "feed"
        private StorageFile _selectedFile;
        private string _mediaKind = ""; // "image", "video", "audio"
        private bool _posting;

        public StatusPostPage()
        {
            this.InitializeComponent();
        }

        protected override void OnNavigatedTo(NavigationEventArgs e)
        {
            base.OnNavigatedTo(e);
            if (e.Parameter is string target && (target == "feed" || target == "story"))
                _targetType = target;
            StoryTextBox.PlaceholderText = _targetType == "feed" ? "Apa yang sedang kamu pikirkan?" : "Ketik story...";
            ApplyBgColor();
        }

        private void ApplyBgColor()
        {
            if (_selectedFile != null)
            {
                RootGrid.Background = new SolidColorBrush(Colors.Black);
                return;
            }
            RootGrid.Background = HexToBrush(BgColors[_bgIndex]);
        }

        private static SolidColorBrush HexToBrush(string hex)
        {
            string h = (hex ?? "#0B5D4A").Trim().TrimStart('#');
            byte r = Convert.ToByte(h.Substring(0, 2), 16);
            byte g = Convert.ToByte(h.Substring(2, 2), 16);
            byte b = Convert.ToByte(h.Substring(4, 2), 16);
            return new SolidColorBrush(Color.FromArgb(255, r, g, b));
        }

        private void BackBtn_Click(object sender, RoutedEventArgs e)
        {
            if (Frame.CanGoBack) Frame.GoBack();
        }

        private void CycleColorBtn_Click(object sender, RoutedEventArgs e)
        {
            _bgIndex = (_bgIndex + 1) % BgColors.Length;
            ApplyBgColor();
        }

        private void RemoveMedia_Click(object sender, RoutedEventArgs e)
        {
            _selectedFile = null;
            _mediaKind = "";
            PreviewImage.Source = null;
            PreviewImage.Visibility = Visibility.Collapsed;
            PreviewVideo.Stop();
            PreviewVideo.Source = null;
            PreviewVideo.Visibility = Visibility.Collapsed;
            PreviewAudioPanel.Visibility = Visibility.Collapsed;
            ImageEditBar.Visibility = Visibility.Collapsed;
            MediaPreviewPanel.Visibility = Visibility.Collapsed;
            RemoveMediaBtn.Visibility = Visibility.Collapsed;
            ColorPill.Visibility = Visibility.Visible;
            StoryTextBox.Visibility = Visibility.Visible;
            ImageTransform.Rotation = 0;
            ImageTransform.ScaleX = 1;
            ApplyBgColor();
        }

        private void RotateBtn_Click(object sender, RoutedEventArgs e)
        {
            ImageTransform.Rotation = (ImageTransform.Rotation + 90) % 360;
        }

        private void FlipBtn_Click(object sender, RoutedEventArgs e)
        {
            ImageTransform.ScaleX = ImageTransform.ScaleX > 0 ? -1 : 1;
        }

        private async void PickPhoto_Click(object sender, RoutedEventArgs e)
        {
            var file = await MediaUploadHelper.PickImageAsync();
            if (file == null) return;
            _selectedFile = file;
            _mediaKind = "image";
            ImageTransform.Rotation = 0;
            ImageTransform.ScaleX = 1;
            using (var stream = await file.OpenReadAsync())
            {
                var bmp = new BitmapImage();
                await bmp.SetSourceAsync(stream);
                PreviewImage.Source = bmp;
            }
            ShowMediaMode();
        }

        private async void PickVideo_Click(object sender, RoutedEventArgs e)
        {
            var file = await MediaUploadHelper.PickVideoAsync();
            if (file == null) return;
            _selectedFile = file;
            _mediaKind = "video";
            var stream = await file.OpenReadAsync();
            PreviewVideo.SetSource(stream, file.ContentType);
            ShowMediaMode();
        }

        private async void PickAudio_Click(object sender, RoutedEventArgs e)
        {
            var file = await MediaUploadHelper.PickAudioAsync();
            if (file == null) return;
            _selectedFile = file;
            _mediaKind = "audio";
            AudioFileNameText.Text = file.Name;
            ShowMediaMode();
        }

        private void ShowMediaMode()
        {
            RootGrid.Background = new SolidColorBrush(Colors.Black);
            ColorPill.Visibility = Visibility.Collapsed;
            RemoveMediaBtn.Visibility = Visibility.Visible;
            StoryTextBox.Visibility = Visibility.Collapsed;
            MediaPreviewPanel.Visibility = Visibility.Visible;
            PreviewImage.Visibility = _mediaKind == "image" ? Visibility.Visible : Visibility.Collapsed;
            ImageEditBar.Visibility = _mediaKind == "image" ? Visibility.Visible : Visibility.Collapsed;
            PreviewVideo.Visibility = _mediaKind == "video" ? Visibility.Visible : Visibility.Collapsed;
            PreviewAudioPanel.Visibility = _mediaKind == "audio" ? Visibility.Visible : Visibility.Collapsed;
            if (string.IsNullOrWhiteSpace(CaptionBox.Text) && !string.IsNullOrWhiteSpace(StoryTextBox.Text))
                CaptionBox.Text = StoryTextBox.Text.Trim();
        }

        private async void PostBtn_Click(object sender, RoutedEventArgs e)
        {
            if (_posting) return;
            string txt = _selectedFile != null ? (CaptionBox.Text ?? "").Trim() : (StoryTextBox.Text ?? "").Trim();
            if (_selectedFile == null && string.IsNullOrEmpty(txt))
            {
                await new ContentDialog
                {
                    Title = "Kosong",
                    Content = new TextBlock { Text = "Ketik teks atau pilih foto/video/suara terlebih dahulu.", TextWrapping = TextWrapping.Wrap },
                    CloseButtonText = "OK"
                }.ShowAsync();
                return;
            }

            _posting = true;
            PostBtn.IsEnabled = false;
            UploadingOverlay.Visibility = Visibility.Visible;
            UploadingText.Text = _selectedFile != null ? "Mengunggah media..." : "Mengirim...";

            try
            {
                string uploadedUrl = "";
                string uploadedMime = "";
                if (_selectedFile != null)
                {
                    var res = await MediaUploadHelper.UploadFileAsync(_selectedFile, _targetType + "_" + SessionStore.Pin);
                    if (!res.Ok || string.IsNullOrWhiteSpace(res.Url))
                    {
                        await new ContentDialog
                        {
                            Title = "Gagal Mengunggah",
                            Content = new TextBlock { Text = string.IsNullOrWhiteSpace(res.Error) ? "Upload gagal." : res.Error, TextWrapping = TextWrapping.Wrap },
                            CloseButtonText = "OK"
                        }.ShowAsync();
                        return;
                    }
                    uploadedUrl = res.Url;
                    uploadedMime = res.MimeType ?? "";
                }

                long now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
                string tag = (_mediaKind == "video" || uploadedMime.StartsWith("video/", StringComparison.OrdinalIgnoreCase)) ? "[VIDEO]" :
                             ((_mediaKind == "audio" || uploadedMime.StartsWith("audio/", StringComparison.OrdinalIgnoreCase)) ? "[AUDIO]" : "[FOTO]");

                var payload = new JsonObject();
                payload.SetNamedValue("authorPin", JsonValue.CreateStringValue(SessionStore.Pin));
                payload.SetNamedValue("authorName", JsonValue.CreateStringValue(SessionStore.Name));
                payload.SetNamedValue("timestamp", JsonValue.CreateNumberValue(now));

                if (_targetType == "feed")
                {
                    string body = string.IsNullOrEmpty(uploadedUrl) ? txt :
                        (string.IsNullOrWhiteSpace(txt) ? (tag + " " + uploadedUrl) : (txt + "\n" + tag + " " + uploadedUrl));
                    payload.SetNamedValue("content", JsonValue.CreateStringValue(body));
                    payload.SetNamedValue("text", JsonValue.CreateStringValue(body));
                    payload.SetNamedValue("timeText", JsonValue.CreateStringValue(DateTime.Now.ToString("dd MMM HH.mm")));
                    payload.SetNamedValue("deviceName", JsonValue.CreateStringValue("Windows 10 Mobile"));
                    payload.SetNamedValue("likes", JsonValue.CreateNumberValue(0));
                    payload.SetNamedValue("comments", JsonValue.CreateNumberValue(0));
                    if (!string.IsNullOrEmpty(uploadedUrl))
                    {
                        if (tag == "[VIDEO]") payload.SetNamedValue("videoUrl", JsonValue.CreateStringValue(uploadedUrl));
                        else if (tag == "[AUDIO]") payload.SetNamedValue("audioUrl", JsonValue.CreateStringValue(uploadedUrl));
                        else payload.SetNamedValue("imageUrl", JsonValue.CreateStringValue(uploadedUrl));
                    }
                    await RestClient.PostAsync(FirebaseConfig.URL_STATUS + "/feeds.json", payload.Stringify());
                }
                else
                {
                    string bgHex = BgColors[_bgIndex];
                    string caption = string.IsNullOrEmpty(uploadedUrl)
                        ? ("[BG:" + bgHex + "] " + txt)
                        : (string.IsNullOrWhiteSpace(txt) ? (tag + " " + uploadedUrl) : (txt + "\n" + tag + " " + uploadedUrl));
                    payload.SetNamedValue("caption", JsonValue.CreateStringValue(caption));
                    if (!string.IsNullOrEmpty(uploadedUrl))
                    {
                        if (tag == "[VIDEO]") payload.SetNamedValue("videoUrl", JsonValue.CreateStringValue(uploadedUrl));
                        else if (tag == "[AUDIO]") payload.SetNamedValue("audioUrl", JsonValue.CreateStringValue(uploadedUrl));
                        else payload.SetNamedValue("imageUrl", JsonValue.CreateStringValue(uploadedUrl));
                    }
                    await RestClient.PostAsync(FirebaseConfig.URL_STATUS + "/stories.json", payload.Stringify());
                }

                if (Frame.CanGoBack) Frame.GoBack();
            }
            finally
            {
                _posting = false;
                PostBtn.IsEnabled = true;
                UploadingOverlay.Visibility = Visibility.Collapsed;
            }
        }
    }
}
