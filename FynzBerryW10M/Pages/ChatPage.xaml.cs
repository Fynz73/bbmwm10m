using System.Runtime.InteropServices.WindowsRuntime;
using System.Net.Http;
using Windows.Storage.Pickers;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using Windows.ApplicationModel.DataTransfer;
using Windows.Data.Json;
using Windows.Media.Capture;
using Windows.Media.MediaProperties;
using Windows.Storage;
using Windows.System;
using Windows.UI;
using Windows.UI.Text;
using Windows.UI.Xaml;
using Windows.UI.Xaml.Controls;
using Windows.UI.Xaml.Input;
using Windows.UI.Xaml.Markup;
using Windows.UI.Xaml.Media;
using Windows.UI.Core;
using Windows.UI.Xaml.Navigation;
using FynzBerryW10M.Models;
using FynzBerryW10M.Services;

namespace FynzBerryW10M.Pages
{
    public sealed partial class ChatPage : Page
    {
        private string _chatId = "";
        private string _title = "";
        private string _peerPin = "";
        private bool _isChannel = false;
        private bool _isChannelAdmin = false;
        private JsonObject _channelMeta = null;
        private MediaCapture _mediaCapture = null;
        private StorageFile _vnFile = null;
        private bool _isRecordingVn = false;
        private string _activeMediaTab = "emoji";
        private ScrollViewer _chatScrollViewer = null;
        private bool _isNearBottom = true;
        private bool _forceScrollNext = true;
        private class RemoteAssetView
        {
            public string Url { get; set; }
            public string Kind { get; set; }
            public ImageSource ImageSource { get; set; }
        }
        private string _replyId = "";
        private string _replySender = "";
        private string _replyText = "";
        private readonly ObservableCollection<MessageItem> _messages = new ObservableCollection<MessageItem>();
        private DispatcherTimer _pollTimer;
        private bool _isLoading = false;
        private string _lastSignature = "";

        private const string MicPath = "M12,3 A3,3 0 0,1 15,6 L15,12 A3,3 0 0,1 9,12 L9,6 A3,3 0 0,1 12,3 Z M6,12 A6,6 0 0,0 18,12 M12,18 L12,21";
        private const string SendPath = "M3,20 L21,12 L3,4 L3,10 L15,12 L3,14 Z";

        public ChatPage()
        {
            this.InitializeComponent();
            MessagesList.ItemsSource = _messages;
        }

        protected override async void OnNavigatedTo(NavigationEventArgs e)
        {
            base.OnNavigatedTo(e);
            string param = (e.Parameter as string) ?? "";
            var parts = param.Split('|');
            _chatId = parts.Length > 0 ? parts[0] : "";
            _title = parts.Length > 1 ? parts[1] : _chatId;
            _peerPin = parts.Length > 2 ? parts[2] : "";

            ChatTitleText.Text = _title;
            ChatAvatarInitial.Text = string.IsNullOrEmpty(_title) ? "C" : _title.Substring(0, 1).ToUpperInvariant();
            _isChannel = string.Equals(_peerPin, "CHANNEL", StringComparison.OrdinalIgnoreCase);
            if (_isChannel)
            {
                CallMenuBtn.Visibility = Visibility.Collapsed;
                ChatIdText.Text = "Channel • Ketuk untuk info";
                await CheckChannelAdminAsync();
            }
            else
            {
                CallMenuBtn.Visibility = Visibility.Visible;
                ChatIdText.Text = FirebaseConfig.IsDirectChat(_chatId) ? "Ketuk untuk profil" : "Grup • Ketuk untuk info";
                _ = LoadPresenceHeaderAsync();
            }

            LoadHeaderAvatar();
            _forceScrollNext = true;

            string cached = await LocalCache.ReadAsync("msg_" + _chatId);
            if (!string.IsNullOrWhiteSpace(cached))
            {
                _lastSignature = LocalCache.Signature(cached);
                RenderMessagesJson(cached);
            }
            await LoadMessagesAsync();

            _pollTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(2500) };
            _pollTimer.Tick += async (s, args) => await LoadMessagesAsync();
            _pollTimer.Start();
        }

        private async Task LoadPresenceHeaderAsync()
        {
            if (_isChannel) return;
            try
            {
                if (FirebaseConfig.IsDirectChat(_chatId) && !string.IsNullOrEmpty(_peerPin))
                {
                    string raw = await RestClient.GetAsync(FirebaseConfig.URL_PROFILE + "/profiles/" + FirebaseConfig.EncodePath(_peerPin) + ".json");
                    if (!string.IsNullOrWhiteSpace(raw) && raw.Trim() != "null")
                    {
                        var o = JsonObject.Parse(raw);
                        bool isOnline = o.ContainsKey("online") && o["online"].ValueType == JsonValueType.Boolean && o.GetNamedBoolean("online");
                        long lastSeen = GetLong(o, "lastSeen", 0);
                        if (isOnline)
                            ChatIdText.Text = "● Online • Ketuk untuk profil";
                        else if (lastSeen > 0)
                        {
                            string t = DateTimeOffset.FromUnixTimeMilliseconds(lastSeen).ToLocalTime().ToString("HH:mm");
                            ChatIdText.Text = "Offline • Terakhir dilihat " + t;
                        }
                        else
                            ChatIdText.Text = "Offline • Ketuk untuk profil";
                    }
                }
            }
            catch { }
        }

        private void LoadHeaderAvatar()
        {
            string url = "";
            if (FirebaseConfig.IsDirectChat(_chatId))
            {
                var p = ProfileCache.Get(_peerPin);
                if (p != null) url = p.PhotoUrl;
            }
            else
            {
                var g = ProfileCache.GetGroup(_chatId);
                if (g != null) url = g.PhotoUrl;
            }
            if (!string.IsNullOrEmpty(url))
                ChatAvatarImg.Source = MediaHelper.ToImageSource(url);
        }

        private async Task CheckChannelAdminAsync()
        {
            _isChannelAdmin = SessionStore.Pin.Equals("FYNZDEVV", StringComparison.OrdinalIgnoreCase);
            try
            {
                string raw = await RestClient.GetAsync(FirebaseConfig.URL_MAIN + "/channels/" + FirebaseConfig.EncodePath(_chatId) + ".json");
                if (!string.IsNullOrWhiteSpace(raw) && raw.Trim() != "null")
                {
                    var o = JsonObject.Parse(raw);
                    _channelMeta = o;
                    string owner = GetStr(o, "ownerPin", GetStr(o, "creatorPin", GetStr(o, "adminPin", GetStr(o, "createdBy", GetStr(o, "admin", "")))));
                    if (!string.IsNullOrEmpty(owner) && owner.Equals(SessionStore.Pin, StringComparison.OrdinalIgnoreCase))
                        _isChannelAdmin = true;
                    if (o.ContainsKey("admins") && o["admins"].ValueType == JsonValueType.Object && o.GetNamedObject("admins").ContainsKey(SessionStore.Pin))
                        _isChannelAdmin = true;
                    string photo = GetStr(o, "photoUrl", GetStr(o, "avatar", GetStr(o, "icon", "")));
                    if (!string.IsNullOrEmpty(photo))
                        ChatAvatarImg.Source = MediaHelper.ToImageSource(photo);
                }
            }
            catch { }

            InputBar.Visibility = _isChannelAdmin ? Visibility.Visible : Visibility.Collapsed;
            ChannelReadOnlyBar.Visibility = _isChannelAdmin ? Visibility.Collapsed : Visibility.Visible;
        }

        private async void CallMenuBtn_Click(object sender, RoutedEventArgs e)
        {
            var dlg = new ContentDialog
            {
                Title = "Panggilan • " + _title,
                Content = new TextBlock { Text = "Pilih jenis panggilan yang ingin dilakukan:", TextWrapping = TextWrapping.Wrap },
                PrimaryButtonText = "Panggilan Suara",
                SecondaryButtonText = "Panggilan Video"
            };
            var res = await dlg.ShowAsync();
            if (res == ContentDialogResult.Primary || res == ContentDialogResult.Secondary)
            {
                string kind = res == ContentDialogResult.Primary ? "voice" : "video";
                long now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
                var log = new JsonObject();
                log.SetNamedValue("callerPin", JsonValue.CreateStringValue(SessionStore.Pin));
                log.SetNamedValue("callerName", JsonValue.CreateStringValue(SessionStore.Name));
                log.SetNamedValue("targetId", JsonValue.CreateStringValue(_chatId));
                log.SetNamedValue("type", JsonValue.CreateStringValue(kind));
                log.SetNamedValue("timestamp", JsonValue.CreateNumberValue(now));
                string callId = "call_" + now + "_" + SessionStore.Pin;
                log.SetNamedValue("receiverPin", JsonValue.CreateStringValue(_peerPin ?? ""));
                log.SetNamedValue("status", JsonValue.CreateStringValue("ringing"));
                await RestClient.PutAsync(FirebaseConfig.URL_MAIN + "/calls/" + callId + ".json", log.Stringify());
                await RestClient.PostAsync(FirebaseConfig.URL_MAIN + "/call_logs.json", log.Stringify());
                await new ContentDialog
                {
                    Title = kind == "voice" ? "Panggilan Suara" : "Panggilan Video",
                    Content = new TextBlock { Text = "Sinyal panggilan " + (kind == "voice" ? "suara" : "video") + " telah dicatat. Fitur panggilan WebRTC W10M sedang disiapkan.", TextWrapping = TextWrapping.Wrap },
                    SecondaryButtonText = "Tutup"
                }.ShowAsync();
            }
        }

        private async void MenuSearch_Click(object sender, RoutedEventArgs e)
        {
            var box = new TextBox { PlaceholderText = "Cari teks pesan..." };
            var dlg = new ContentDialog { Title = "Cari Pesan", Content = box, PrimaryButtonText = "Cari", SecondaryButtonText = "Batal" };
            if (await dlg.ShowAsync() == ContentDialogResult.Primary)
            {
                string q = (box.Text ?? "").Trim();
                if (string.IsNullOrEmpty(q)) return;
                var hit = _messages.LastOrDefault(m => (m.Text ?? "").IndexOf(q, StringComparison.OrdinalIgnoreCase) >= 0);
                if (hit != null) MessagesList.ScrollIntoView(hit);
            }
        }

        private async void MenuMute_Click(object sender, RoutedEventArgs e) =>
            await new ContentDialog { Title = "Mute", Content = new TextBlock { Text = "Notifikasi chat ini dibisukan sementara." }, SecondaryButtonText = "OK" }.ShowAsync();

        private async void MenuStarred_Click(object sender, RoutedEventArgs e) =>
            await new ContentDialog { Title = "Pesan Berbintang", Content = new TextBlock { Text = "Belum ada pesan berbintang di obrolan ini." }, SecondaryButtonText = "Tutup" }.ShowAsync();

        private async void MenuBackground_Click(object sender, RoutedEventArgs e) =>
            await new ContentDialog { Title = "Chat Background", Content = new TextBlock { Text = "Pengaturan wallpaper obrolan segera hadir di W10M." }, SecondaryButtonText = "Tutup" }.ShowAsync();

        private async void PlayVnBtn_Click(object sender, RoutedEventArgs e)
        {
            string url = (sender as Button)?.Tag as string;
            if (string.IsNullOrWhiteSpace(url)) return;
            try
            {
                string playUrl = MediaHelper.NormalizeVideoUrl(url);
                VnPlayer.Stop();
                VnPlayer.Source = new Uri(playUrl);
                VnPlayer.Play();
            }
            catch
            {
                try { await Launcher.LaunchUriAsync(new Uri(MediaHelper.NormalizeVideoUrl(url))); } catch { }
            }
        }

        private async void VnPlayer_MediaFailed(object sender, ExceptionRoutedEventArgs e)
        {
            try
            {
                var uri = (sender as MediaElement)?.Source;
                if (uri != null) await Launcher.LaunchUriAsync(uri);
            }
            catch { }
        }

        private void ChatVideo_MediaFailed(object sender, ExceptionRoutedEventArgs e)
        {
            // Tombol "Buka / Putar Video" sudah selalu tampil di bawah video sebagai fallback eksternal
            var me = sender as MediaElement;
            if (me != null) me.Visibility = Visibility.Collapsed;
        }

        private async void HeaderProfile_Click(object sender, RoutedEventArgs e)
        {
            var panel = new StackPanel();
            if (ChatAvatarImg.Source != null)
                panel.Children.Add(new Image { Source = ChatAvatarImg.Source, Width = 88, Height = 88, Margin = new Thickness(0, 0, 0, 10) });

            if (_isChannel)
            {
                string desc = _channelMeta != null ? GetStr(_channelMeta, "description", GetStr(_channelMeta, "desc", "Channel FynzBerry")) : "Channel FynzBerry";
                panel.Children.Add(new TextBlock { Text = "ID Channel: " + _chatId, FontSize = 11 });
                panel.Children.Add(new TextBlock { Text = desc, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 6, 0, 10) });
                panel.Children.Add(new TextBlock { Text = _isChannelAdmin ? "Status Anda: Admin Channel" : "Status Anda: Pengikut (Hanya baca)", FontSize = 11.5, Foreground = new SolidColorBrush(Color.FromArgb(255, 56, 189, 248)) });

                var menuBtn = new Button { Content = "⋮  Menu Profil Channel", HorizontalAlignment = HorizontalAlignment.Stretch, Margin = new Thickness(0, 12, 0, 0) };
                var mf = new MenuFlyout();
                foreach (var label in new[] { "Ubah Foto Channel", "Ubah Nama Channel", "Ubah Deskripsi", "Lepas Pin Channel", "Warna Badge Api (Channel Dipin)", "Hapus Channel" })
                {
                    var mi = new MenuFlyoutItem { Text = label };
                    mf.Items.Add(mi);
                }
                menuBtn.Flyout = mf;
                panel.Children.Add(menuBtn);
            }
            else if (FirebaseConfig.IsDirectChat(_chatId))
            {
                var p = ProfileCache.Get(_peerPin);
                panel.Children.Add(new TextBlock { Text = "PIN: " + (string.IsNullOrEmpty(_peerPin) ? "-" : _peerPin), FontWeight = FontWeights.Bold });
                panel.Children.Add(new TextBlock { Text = "Status: " + (p?.Status ?? "Ada") });
                if (!string.IsNullOrEmpty(p?.Bio))
                    panel.Children.Add(new TextBlock { Text = "Bio: " + p.Bio, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 6, 0, 0) });
            }
            else
            {
                var g = ProfileCache.GetGroup(_chatId);
                panel.Children.Add(new TextBlock { Text = "ID Grup: " + _chatId, FontSize = 11 });
                panel.Children.Add(new TextBlock { Text = g?.Description ?? "Grup FynzBerry", TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 6, 0, 10) });

                var menuBtn = new Button { Content = "⋮  Menu Profil Grup", HorizontalAlignment = HorizontalAlignment.Stretch, Margin = new Thickness(0, 8, 0, 0) };
                var mf = new MenuFlyout();
                foreach (var label in new[] { "Tampilkan QR Code Grup", "Ubah Foto Grup", "Edit Nama & Deskripsi", "+ Tambah Member", "Keluar dari Grup", "Laporkan Grup", "Hapus Grup" })
                {
                    mf.Items.Add(new MenuFlyoutItem { Text = label });
                }
                menuBtn.Flyout = mf;
                panel.Children.Add(menuBtn);
            }

            await new ContentDialog
            {
                Title = _isChannel ? "Profil Channel • " + _title : (FirebaseConfig.IsDirectChat(_chatId) ? _title : "Profil Grup • " + _title),
                Content = panel,
                SecondaryButtonText = "Tutup"
            }.ShowAsync();
        }

        protected override void OnNavigatedFrom(NavigationEventArgs e)
        {
            NotificationHelper.ActiveChatId = "";
            if (_pollTimer != null) { _pollTimer.Stop(); _pollTimer = null; }
            base.OnNavigatedFrom(e);
        }

        private void MessageBox_TextChanged(object sender, TextChangedEventArgs e)
        {
            bool hasText = !string.IsNullOrWhiteSpace(MessageBox.Text);
            SendOrVnIcon.Data = (Geometry)XamlBindingHelper.ConvertValue(typeof(Geometry), hasText ? SendPath : MicPath);
        }

        private void StartReply(MessageItem msg)
        {
            if (msg == null) return;
            _replyId = msg.Id;
            _replySender = msg.SenderName;
            _replyText = string.IsNullOrEmpty(msg.Text) ? (msg.HasImage == Visibility.Visible ? "Foto" : "Pesan") : msg.Text;
            ReplyBarText.Text = "Membalas " + _replySender + ": " + _replyText;
            ReplyBar.Visibility = Visibility.Visible;
        }

        private void CancelReply_Click(object sender, RoutedEventArgs e)
        {
            _replyId = "";
            _replySender = "";
            _replyText = "";
            ReplyBar.Visibility = Visibility.Collapsed;
        }

        private void Bubble_ManipulationCompleted(object sender, ManipulationCompletedRoutedEventArgs e)
        {
            var msg = (sender as FrameworkElement)?.Tag as MessageItem;
            if (msg == null) return;
            double dx = e.Cumulative.Translation.X;
            if (dx > 45)
            {
                StartReply(msg);
            }
            else if (dx < -45)
            {
                ShowBubbleOptions(msg);
            }
        }

        private void Bubble_Tapped(object sender, TappedRoutedEventArgs e)
        {
            var msg = (sender as FrameworkElement)?.Tag as MessageItem;
            if (msg == null || msg.IsPoll) return;
            ShowQuickReaction(msg);
        }

        private async void ShowQuickReaction(MessageItem msg)
        {
            var row = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Center };
            ContentDialog dlg = null;
            foreach (var em in new[] { "❤️", "😂", "😮", "😢", "👍", "🙏" })
            {
                var btn = new Button { Content = em, FontSize = 22, Background = new SolidColorBrush(Colors.Transparent), Padding = new Thickness(6, 4, 6, 4), Tag = em };
                btn.Click += async (s, a) =>
                {
                    string emoji = (s as Button)?.Tag as string ?? "👍";
                    dlg?.Hide();
                    string url = FirebaseConfig.MessagesBaseUrl(_chatId) + "/" + FirebaseConfig.EncodePath(msg.Id)
                        + "/reactions/" + FirebaseConfig.EncodePath(SessionStore.Pin) + ".json";
                    await RestClient.PutAsync(url, "\"" + emoji + "\"");
                    _lastSignature = "";
                    await LoadMessagesAsync();
                };
                row.Children.Add(btn);
            }
            dlg = new ContentDialog { Title = "Pilih Reaksi", Content = row, SecondaryButtonText = "Batal" };
            await dlg.ShowAsync();
        }

        private async void ChatImage_Tapped(object sender, TappedRoutedEventArgs e)
        {
            e.Handled = true;
            var msg = (sender as FrameworkElement)?.Tag as MessageItem;
            if (msg == null || msg.ImageSource == null) return;
            await ShowImageViewerAsync(msg);
        }

        private async Task ShowImageViewerAsync(MessageItem msg)
        {
            var zoomBox = new ScrollViewer
            {
                ZoomMode = ZoomMode.Enabled,
                MinZoomFactor = 1.0f,
                MaxZoomFactor = 4.0f,
                HorizontalScrollBarVisibility = ScrollBarVisibility.Auto,
                VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
                MaxHeight = 420,
                Content = new Image { Source = msg.ImageSource, Stretch = Stretch.Uniform }
            };
            var dlg = new ContentDialog
            {
                Title = string.IsNullOrWhiteSpace(msg.SenderName) ? "Lihat Gambar" : msg.SenderName,
                Content = zoomBox,
                PrimaryButtonText = "Unduh",
                SecondaryButtonText = "Tutup"
            };
            var res = await dlg.ShowAsync();
            if (res == ContentDialogResult.Primary && !string.IsNullOrWhiteSpace(msg.ImageUrl))
            {
                await DownloadImageAsync(msg.ImageUrl);
            }
        }

        private async Task DownloadImageAsync(string url)
        {
            try
            {
                byte[] bytes;
                string ext = ".jpg";
                if (url.StartsWith("data:image/", StringComparison.OrdinalIgnoreCase))
                {
                    int comma = url.IndexOf(',');
                    if (comma < 0) return;
                    if (url.IndexOf("png", StringComparison.OrdinalIgnoreCase) < comma) ext = ".png";
                    else if (url.IndexOf("gif", StringComparison.OrdinalIgnoreCase) < comma) ext = ".gif";
                    bytes = Convert.FromBase64String(url.Substring(comma + 1));
                }
                else
                {
                    using (var hc = new HttpClient { Timeout = TimeSpan.FromSeconds(25) })
                    {
                        bytes = await hc.GetByteArrayAsync(url);
                    }
                    if (url.ToLowerInvariant().Contains(".png")) ext = ".png";
                    else if (url.ToLowerInvariant().Contains(".gif")) ext = ".gif";
                }

                var picker = new FileSavePicker
                {
                    SuggestedStartLocation = PickerLocationId.PicturesLibrary,
                    SuggestedFileName = "FynzBerry_" + DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()
                };
                picker.FileTypeChoices.Add("Gambar", new System.Collections.Generic.List<string> { ext });
                var file = await picker.PickSaveFileAsync();
                if (file != null)
                {
                    await FileIO.WriteBytesAsync(file, bytes);
                    await new ContentDialog { Title = "Tersimpan", Content = new TextBlock { Text = "Gambar berhasil disimpan: " + file.Name }, CloseButtonText = "OK" }.ShowAsync();
                }
            }
            catch (Exception ex)
            {
                await new ContentDialog { Title = "Gagal Mengunduh", Content = new TextBlock { Text = ex.Message, TextWrapping = TextWrapping.Wrap }, CloseButtonText = "OK" }.ShowAsync();
            }
        }

        private async void ShowBubbleOptions(MessageItem msg)
        {
            ContentDialog dlg = null;
            var stack = new StackPanel();
            Action<string, Action> AddOpt = (label, action) =>
            {
                var btn = new Button
                {
                    Content = label,
                    HorizontalAlignment = HorizontalAlignment.Stretch,
                    HorizontalContentAlignment = HorizontalAlignment.Left,
                    Background = new SolidColorBrush(Color.FromArgb(255, 22, 31, 38)),
                    Foreground = new SolidColorBrush(Colors.White),
                    Padding = new Thickness(12, 10, 12, 10),
                    Margin = new Thickness(0, 0, 0, 6)
                };
                btn.Click += (s, a) => { dlg?.Hide(); action(); };
                stack.Children.Add(btn);
            };

            AddOpt("↩ Balas Pesan", () => StartReply(msg));
            if (!string.IsNullOrWhiteSpace(msg.Text))
            {
                AddOpt("📋 Salin Teks", () =>
                {
                    var dp = new DataPackage();
                    dp.SetText(msg.Text);
                    Clipboard.SetContent(dp);
                });
            }
            AddOpt("😀 Beri Reaksi", () => ShowQuickReaction(msg));
            if (msg.ImageSource != null)
                AddOpt("🔍 Lihat / Unduh Gambar", async () => await ShowImageViewerAsync(msg));
            if (!string.IsNullOrWhiteSpace(msg.AudioUrl))
                AddOpt("▶ Putar Voice Note (VN)", async () => { try { await Launcher.LaunchUriAsync(new Uri(MediaHelper.NormalizeVideoUrl(msg.AudioUrl))); } catch { } });
            if (!string.IsNullOrWhiteSpace(msg.VideoUrl))
                AddOpt("▶ Putar Video", async () => { try { await Launcher.LaunchUriAsync(new Uri(msg.VideoUrl)); } catch { } });
            AddOpt("↗ Teruskan (Salin Kutipan)", () =>
            {
                var dp = new DataPackage();
                string txt = !string.IsNullOrWhiteSpace(msg.Text) ? msg.Text : (!string.IsNullOrWhiteSpace(msg.ImageUrl) ? msg.ImageUrl : msg.VideoUrl);
                dp.SetText("Diteruskan dari " + msg.SenderName + ": " + txt);
                Clipboard.SetContent(dp);
            });
            AddOpt("⭐ Tandai Bintang", async () =>
            {
                var settings = Windows.Storage.ApplicationData.Current.LocalSettings;
                string prev = (settings.Values["starred_msgs"] as string) ?? "";
                string entry = msg.SenderName + ": " + (string.IsNullOrWhiteSpace(msg.Text) ? "Media" : msg.Text);
                settings.Values["starred_msgs"] = string.IsNullOrEmpty(prev) ? entry : (prev + "\n---\n" + entry);
                await new ContentDialog { Title = "Pesan Berbintang", Content = new TextBlock { Text = "Pesan disimpan ke daftar berbintang." }, CloseButtonText = "OK" }.ShowAsync();
            });
            if (msg.IsMine && !string.IsNullOrWhiteSpace(msg.Id))
            {
                if (!msg.IsPoll && !string.IsNullOrWhiteSpace(msg.Text))
                {
                    AddOpt("✏ Edit Pesan", async () =>
                    {
                        var editBox = new TextBox { Text = msg.Text, AcceptsReturn = true, TextWrapping = TextWrapping.Wrap, Height = 80 };
                        var ed = await new ContentDialog { Title = "Edit Pesan", Content = editBox, PrimaryButtonText = "Simpan", SecondaryButtonText = "Batal" }.ShowAsync();
                        if (ed == ContentDialogResult.Primary)
                        {
                            string nt = (editBox.Text ?? "").Trim();
                            if (!string.IsNullOrEmpty(nt))
                            {
                                var patch = new JsonObject();
                                patch.SetNamedValue("text", JsonValue.CreateStringValue(nt));
                                patch.SetNamedValue("edited", JsonValue.CreateBooleanValue(true));
                                await RestClient.PatchAsync(FirebaseConfig.MessagesBaseUrl(_chatId) + "/" + FirebaseConfig.EncodePath(msg.Id) + ".json", patch.Stringify());
                                _lastSignature = "";
                                await LoadMessagesAsync();
                            }
                        }
                    });
                }
                AddOpt("🗑 Hapus Pesan", async () =>
                {
                    var cd = await new ContentDialog { Title = "Hapus Pesan?", Content = new TextBlock { Text = "Pesan ini akan dihapus dari obrolan." }, PrimaryButtonText = "Hapus", SecondaryButtonText = "Batal" }.ShowAsync();
                    if (cd == ContentDialogResult.Primary)
                    {
                        await RestClient.DeleteAsync(FirebaseConfig.MessagesBaseUrl(_chatId) + "/" + FirebaseConfig.EncodePath(msg.Id) + ".json");
                        _lastSignature = "";
                        await LoadMessagesAsync();
                    }
                });
            }

            dlg = new ContentDialog
            {
                Title = "Opsi Pesan",
                Content = new ScrollViewer { MaxHeight = 360, Content = stack },
                SecondaryButtonText = "Tutup"
            };
            await dlg.ShowAsync();
        }

        private void ToggleEmojiBtn_Click(object sender, RoutedEventArgs e)
        {
            bool show = BottomDrawer.Visibility != Visibility.Visible || EmojiPanel.Visibility != Visibility.Visible;
            BottomDrawer.Visibility = show ? Visibility.Visible : Visibility.Collapsed;
            EmojiPanel.Visibility = show ? Visibility.Visible : Visibility.Collapsed;
            AttachPanel.Visibility = Visibility.Collapsed;
        }

        private void ToggleAttachBtn_Click(object sender, RoutedEventArgs e)
        {
            bool show = BottomDrawer.Visibility != Visibility.Visible || AttachPanel.Visibility != Visibility.Visible;
            BottomDrawer.Visibility = show ? Visibility.Visible : Visibility.Collapsed;
            AttachPanel.Visibility = show ? Visibility.Visible : Visibility.Collapsed;
            EmojiPanel.Visibility = Visibility.Collapsed;
        }

        private void MediaTab_Click(object sender, RoutedEventArgs e)
        {
            _activeMediaTab = (sender as Button)?.Tag as string ?? "emoji";
            TabEmojiBtn.Background = new SolidColorBrush(_activeMediaTab == "emoji" ? Color.FromArgb(255, 0, 137, 201) : Color.FromArgb(255, 30, 41, 59));
            TabStickerBtn.Background = new SolidColorBrush(_activeMediaTab == "sticker" ? Color.FromArgb(255, 0, 137, 201) : Color.FromArgb(255, 30, 41, 59));
            TabGifBtn.Background = new SolidColorBrush(_activeMediaTab == "gif" ? Color.FromArgb(255, 0, 137, 201) : Color.FromArgb(255, 30, 41, 59));

            if (_activeMediaTab == "emoji")
            {
                EmojiQuickGrid.Visibility = Visibility.Visible;
                RemoteMediaGrid.Visibility = Visibility.Collapsed;
            }
            else
            {
                EmojiQuickGrid.Visibility = Visibility.Collapsed;
                RemoteMediaGrid.Visibility = Visibility.Visible;
                var items = RemoteAssetHelper.ListByFolder(_activeMediaTab)
                    .Take(40)
                    .Select(a => new RemoteAssetView { Url = a.Url, Kind = _activeMediaTab, ImageSource = MediaHelper.ToImageSource(a.Url) })
                    .ToList();
                RemoteMediaGrid.ItemsSource = items;
            }
        }

        private async void RemoteMediaGrid_ItemClick(object sender, ItemClickEventArgs e)
        {
            var av = e.ClickedItem as RemoteAssetView;
            if (av == null || string.IsNullOrEmpty(av.Url)) return;
            BottomDrawer.Visibility = Visibility.Collapsed;
            await SendMediaAsync(av.Url, av.Kind, av.Kind == "gif" ? "GIF" : "Stiker");
        }

        private async void UploadGalleryBtn_Click(object sender, RoutedEventArgs e)
        {
            BottomDrawer.Visibility = Visibility.Collapsed;
            var file = await MediaUploadHelper.PickMediaAsync();
            if (file == null) return;
            var res = await MediaUploadHelper.UploadFileAsync(file, "chat_" + SessionStore.Pin);
            if (!res.Ok)
            {
                await new ContentDialog { Title = "Gagal Upload", Content = new TextBlock { Text = res.Error, TextWrapping = TextWrapping.Wrap }, SecondaryButtonText = "Tutup" }.ShowAsync();
                return;
            }
            string kind = res.MimeType.StartsWith("video/", StringComparison.OrdinalIgnoreCase) ? "video" : (res.MimeType.StartsWith("audio/", StringComparison.OrdinalIgnoreCase) ? "audio" : "image");
            await SendMediaAsync(res.Url, kind, "");
        }

        private async Task SendMediaAsync(string url, string kind, string caption)
        {
            if (string.IsNullOrWhiteSpace(url) || string.IsNullOrWhiteSpace(_chatId)) return;
            if (_isChannel && !_isChannelAdmin) return;
            long now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
            var payload = new JsonObject();
            payload.SetNamedValue("senderPin", JsonValue.CreateStringValue(SessionStore.Pin));
            payload.SetNamedValue("senderName", JsonValue.CreateStringValue(SessionStore.Name));
            payload.SetNamedValue("type", JsonValue.CreateStringValue(kind));
            string mediaTag = kind == "video" ? "[VIDEO] " : (kind == "audio" ? "[VOICE] " : "[FOTO] ");
            string fullText = string.IsNullOrWhiteSpace(caption) ? (mediaTag + url) : (mediaTag + url + "\n" + caption);
            payload.SetNamedValue("text", JsonValue.CreateStringValue(fullText));
            payload.SetNamedValue("mediaUrl", JsonValue.CreateStringValue(url));
            if (kind == "video") payload.SetNamedValue("videoUrl", JsonValue.CreateStringValue(url));
            else if (kind == "audio") payload.SetNamedValue("audioUrl", JsonValue.CreateStringValue(url));
            else if (kind == "sticker") payload.SetNamedValue("stickerUrl", JsonValue.CreateStringValue(url));
            else if (kind == "gif") payload.SetNamedValue("gifUrl", JsonValue.CreateStringValue(url));
            else payload.SetNamedValue("imageUrl", JsonValue.CreateStringValue(url));
            payload.SetNamedValue("timestamp", JsonValue.CreateNumberValue(now));
            payload.SetNamedValue("deliveryStatus", JsonValue.CreateStringValue("sent"));

            string postUrl = _isChannel
                ? (FirebaseConfig.URL_MAIN + "/channel_posts/" + FirebaseConfig.EncodePath(_chatId) + ".json")
                : (FirebaseConfig.MessagesBaseUrl(_chatId) + ".json");
            NotificationHelper.MarkSelfSent(_chatId, now);
            await RestClient.PostAsync(postUrl, payload.Stringify());
            _lastSignature = "";
            await LoadMessagesAsync();
        }

        private void EmojiPick_Click(object sender, RoutedEventArgs e)
        {
            string emoji = (sender as Button)?.Content?.ToString() ?? "";
            if (!string.IsNullOrEmpty(emoji))
            {
                MessageBox.Text = (MessageBox.Text ?? "") + emoji;
                MessageBox.SelectionStart = MessageBox.Text.Length;
            }
        }

        private async void AttachInfo_Click(object sender, RoutedEventArgs e)
        {
            string label = (sender as Button)?.Tag as string ?? "Lampiran";
            BottomDrawer.Visibility = Visibility.Collapsed;
            await new ContentDialog
            {
                Title = label,
                Content = new TextBlock { Text = "Pengiriman " + label + " sedang disiapkan. Polling, Emoji, Reaksi, Balas, dan PING sudah aktif.", TextWrapping = TextWrapping.Wrap },
                SecondaryButtonText = "Tutup"
            }.ShowAsync();
        }

        private async void CreatePollBtn_Click(object sender, RoutedEventArgs e)
        {
            BottomDrawer.Visibility = Visibility.Collapsed;
            var panel = new StackPanel();
            var qBox = new TextBox { PlaceholderText = "Buat pertanyaan", Margin = new Thickness(0, 0, 0, 8) };
            var o1 = new TextBox { PlaceholderText = "Jawaban 1", Margin = new Thickness(0, 0, 0, 6) };
            var o2 = new TextBox { PlaceholderText = "Jawaban 2", Margin = new Thickness(0, 0, 0, 6) };
            var o3 = new TextBox { PlaceholderText = "Jawaban 3 (opsional)", Margin = new Thickness(0, 0, 0, 6) };
            var o4 = new TextBox { PlaceholderText = "Jawaban 4 (opsional)", Margin = new Thickness(0, 0, 0, 8) };
            var multiCheck = new CheckBox { Content = "Suara Ganda", IsChecked = false };
            panel.Children.Add(qBox); panel.Children.Add(o1); panel.Children.Add(o2); panel.Children.Add(o3); panel.Children.Add(o4); panel.Children.Add(multiCheck);

            var dlg = new ContentDialog { Title = "Pol Baru", Content = panel, PrimaryButtonText = "Buat", SecondaryButtonText = "Batal" };
            if (await dlg.ShowAsync() == ContentDialogResult.Primary)
            {
                string q = (qBox.Text ?? "").Trim();
                var opts = new List<string>();
                foreach (var b in new[] { o1, o2, o3, o4 })
                {
                    string v = (b.Text ?? "").Trim();
                    if (!string.IsNullOrEmpty(v)) opts.Add(v);
                }
                if (string.IsNullOrEmpty(q) || opts.Count < 2) return;

                var optArr = new JsonArray();
                foreach (var s in opts) optArr.Add(JsonValue.CreateStringValue(s));
                var pollObj = new JsonObject();
                pollObj.SetNamedValue("question", JsonValue.CreateStringValue(q));
                pollObj.SetNamedValue("options", optArr);
                pollObj.SetNamedValue("multiVote", JsonValue.CreateBooleanValue(multiCheck.IsChecked == true));
                pollObj.SetNamedValue("showVoters", JsonValue.CreateBooleanValue(true));
                pollObj.SetNamedValue("allowChange", JsonValue.CreateBooleanValue(true));

                long now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
                var payload = new JsonObject();
                payload.SetNamedValue("senderPin", JsonValue.CreateStringValue(SessionStore.Pin));
                payload.SetNamedValue("senderName", JsonValue.CreateStringValue(SessionStore.Name));
                payload.SetNamedValue("text", JsonValue.CreateStringValue("Polling: " + q));
                payload.SetNamedValue("type", JsonValue.CreateStringValue("poll"));
                payload.SetNamedValue("poll", pollObj);
                payload.SetNamedValue("timestamp", JsonValue.CreateNumberValue(now));
            payload.SetNamedValue("deliveryStatus", JsonValue.CreateStringValue("sent"));

                NotificationHelper.MarkSelfSent(_chatId, now);
                await RestClient.PostAsync(FirebaseConfig.MessagesBaseUrl(_chatId) + ".json", payload.Stringify());
                _lastSignature = "";
                await LoadMessagesAsync();
            }
        }

        private async void PollVoteBtn_Click(object sender, RoutedEventArgs e)
        {
            var opt = (sender as Button)?.Tag as PollOptionView;
            if (opt == null || string.IsNullOrEmpty(opt.MessageId)) return;

            string voteUrl = FirebaseConfig.MessagesBaseUrl(_chatId) + "/" + FirebaseConfig.EncodePath(opt.MessageId)
                + "/poll/votes/" + opt.OptionIndex + "/" + FirebaseConfig.EncodePath(SessionStore.Pin) + ".json";
            await RestClient.PutAsync(voteUrl, "true");
            _lastSignature = "";
            await LoadMessagesAsync();
        }

        private async void SendOrVnBtn_Click(object sender, RoutedEventArgs e)
        {
            if (!string.IsNullOrWhiteSpace(MessageBox.Text) && !_isRecordingVn)
            {
                await SendTextAsync(MessageBox.Text);
                return;
            }
            if (!_isRecordingVn)
            {
                try
                {
                    _mediaCapture = new MediaCapture();
                    var settings = new MediaCaptureInitializationSettings { StreamingCaptureMode = StreamingCaptureMode.Audio };
                    await _mediaCapture.InitializeAsync(settings);
                    _vnFile = await ApplicationData.Current.TemporaryFolder.CreateFileAsync("vn_" + DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() + ".m4a", CreationCollisionOption.ReplaceExisting);
                    await _mediaCapture.StartRecordToStorageFileAsync(MediaEncodingProfile.CreateM4a(AudioEncodingQuality.Low), _vnFile);
                    _isRecordingVn = true;
                    SendOrVnBtn.Background = new SolidColorBrush(Color.FromArgb(255, 220, 38, 38));
                    MessageBox.PlaceholderText = "Merekam VN... ketuk tombol merah untuk kirim";
                }
                catch
                {
                    _isRecordingVn = false;
                    await new ContentDialog
                    {
                        Title = "Pesan Suara (VN)",
                        Content = new TextBlock { Text = "Mikrofon tidak tersedia atau izin ditolak di perangkat/emulator ini. Anda tetap bisa mengirim file audio lewat menu Galeri.", TextWrapping = TextWrapping.Wrap },
                        SecondaryButtonText = "Tutup"
                    }.ShowAsync();
                }
            }
            else
            {
                _isRecordingVn = false;
                SendOrVnBtn.Background = new SolidColorBrush(Color.FromArgb(255, 0, 137, 201));
                MessageBox.PlaceholderText = "Enter a message";
                try
                {
                    await _mediaCapture.StopRecordAsync();
                    _mediaCapture.Dispose();
                    _mediaCapture = null;
                    if (_vnFile != null)
                    {
                        var res = await MediaUploadHelper.UploadFileAsync(_vnFile, "vn_" + SessionStore.Pin);
                        if (res.Ok) await SendMediaAsync(res.Url, "audio", "Pesan Suara (VN)");
                    }
                }
                catch { }
            }
        }

        private async Task LoadMessagesAsync()
        {
            if (_isLoading || string.IsNullOrWhiteSpace(_chatId)) return;
            _isLoading = true;
            try
            {
                string raw = null;
                if (_isChannel)
                {
                    raw = await RestClient.GetAsync(FirebaseConfig.URL_MAIN + "/channel_posts/" + FirebaseConfig.EncodePath(_chatId) + ".json");
                    if (string.IsNullOrWhiteSpace(raw) || raw.Trim() == "null")
                        raw = await RestClient.GetAsync(FirebaseConfig.URL_MAIN + "/channels/" + FirebaseConfig.EncodePath(_chatId) + "/posts.json");
                }
                else
                {
                    raw = await RestClient.GetAsync(FirebaseConfig.MessagesBaseUrl(_chatId) + ".json");
                }
                if (!string.IsNullOrWhiteSpace(raw) && raw.Trim() != "null")
                {
                    string sig = LocalCache.Signature(raw);
                    if (sig == _lastSignature) return;
                    _lastSignature = sig;
                    await LocalCache.WriteAsync("msg_" + _chatId, raw);
                    RenderMessagesJson(raw);
                }
            }
            catch { }
            finally { _isLoading = false; }
        }

        private void RenderMessagesJson(string raw)
        {
            try
            {
                var root = JsonObject.Parse(raw);
                var parsed = new List<MessageItem>();
                string myPin = SessionStore.Pin;

                foreach (var kv in root)
                {
                    if (kv.Value.ValueType != JsonValueType.Object) continue;
                    var o = kv.Value.GetObject();
                    string senderPin = GetStr(o, "senderPin", GetStr(o, "fromPin", ""));
                    string senderName = GetStr(o, "senderName", GetStr(o, "fromName", senderPin));
                    string msgType = GetStr(o, "type", "").ToLowerInvariant();
                    string rawText = GetStr(o, "text", GetStr(o, "message", GetStr(o, "caption", GetStr(o, "content", GetStr(o, "body", "")))));
                    var pm = MediaHelper.Parse(o, rawText);
                    long ts = GetLong(o, "timestamp", 0);

                    var item = new MessageItem
                    {
                        Id = kv.Key,
                        SenderPin = senderPin,
                        SenderName = senderName,
                        Text = pm.CleanText,
                        ImageUrl = pm.ImageUrl,
                        VideoUrl = pm.VideoUrl,
                        AudioUrl = pm.AudioUrl,
                        AutoPlayVideo = SessionStore.AutoPlayFeedVideo,
                        ImageSource = MediaHelper.ToImageSource(pm.ImageUrl),
                        Timestamp = ts,
                        IsMine = senderPin.Equals(myPin, StringComparison.OrdinalIgnoreCase),
                        ReceiptStatus = ComputeReceipt(o, kv.Key, myPin)
                    };

                    // Reply metadata
                    string rSender = GetStr(o, "replyToSender", GetStr(o, "replySender", ""));
                    string rText = GetStr(o, "replyToText", GetStr(o, "replyText", ""));
                    if (!string.IsNullOrEmpty(rText))
                        item.ReplyPreview = (string.IsNullOrEmpty(rSender) ? "" : rSender + ": ") + MediaHelper.StripRawMediaLinks(rText);

                    // Reactions
                    if (o.ContainsKey("reactions") && o["reactions"].ValueType == JsonValueType.Object)
                    {
                        var rObj = o.GetNamedObject("reactions");
                        var counts = new Dictionary<string, int>();
                        foreach (var rv in rObj)
                        {
                            if (rv.Value.ValueType != JsonValueType.String) continue;
                            string em = rv.Value.GetString();
                            counts[em] = counts.ContainsKey(em) ? counts[em] + 1 : 1;
                        }
                        if (counts.Count > 0)
                            item.ReactionsText = string.Join(" ", counts.Select(c => c.Key + (c.Value > 1 ? c.Value.ToString() : "")));
                    }

                    // Interactive Poll
                    if ((msgType == "poll" || o.ContainsKey("poll")) && o.ContainsKey("poll") && o["poll"].ValueType == JsonValueType.Object)
                    {
                        var po = o.GetNamedObject("poll");
                        item.IsPoll = true;
                        item.PollQuestion = GetStr(po, "question", pm.CleanText);
                        var votesMap = new Dictionary<int, HashSet<string>>();
                        var uniqueVoters = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

                        if (po.ContainsKey("votes") && po["votes"].ValueType == JsonValueType.Object)
                        {
                            var vRoot = po.GetNamedObject("votes");
                            foreach (var vkv in vRoot)
                            {
                                if (!int.TryParse(vkv.Key, out int idx)) continue;
                                var set = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                                if (vkv.Value.ValueType == JsonValueType.Object)
                                {
                                    foreach (var pkv in vkv.Value.GetObject())
                                    {
                                        set.Add(pkv.Key);
                                        uniqueVoters.Add(pkv.Key);
                                    }
                                }
                                votesMap[idx] = set;
                            }
                        }

                        int totalVotes = votesMap.Values.Sum(s => s.Count);
                        if (po.ContainsKey("options") && po["options"].ValueType == JsonValueType.Array)
                        {
                            var arr = po.GetNamedArray("options");
                            for (int i = 0; i < arr.Count; i++)
                            {
                                string optText = arr[i].ValueType == JsonValueType.String ? arr[i].GetString() : "";
                                var voters = votesMap.ContainsKey(i) ? votesMap[i] : new HashSet<string>();
                                int vc = voters.Count;
                                int pct = totalVotes > 0 ? (int)Math.Round(vc * 100.0 / totalVotes) : 0;
                                item.PollOptions.Add(new PollOptionView
                                {
                                    MessageId = kv.Key,
                                    OptionIndex = i,
                                    Text = optText,
                                    Votes = vc,
                                    Percent = pct,
                                    IsVotedByMe = voters.Contains(myPin)
                                });
                            }
                        }
                        item.PollFooter = uniqueVoters.Count + " pemilih ikut";
                    }

                    parsed.Add(item);
                }

                var sorted = parsed.OrderBy(m => m.Timestamp).ToList();
                var ordered = sorted.Skip(Math.Max(0, sorted.Count - 300)).ToList();
                _messages.Clear();
                foreach (var m in ordered) _messages.Add(m);
                ScrollToBottom();
                if (!_isChannel)
                {
                    foreach (var m in ordered.Where(x => !x.IsMine).Reverse().Take(5))
                    {
                        string msgBase = FirebaseConfig.MessagesBaseUrl(_chatId) + "/" + FirebaseConfig.EncodePath(m.Id);
                        _ = RestClient.PutAsync(msgBase + "/readBy/" + FirebaseConfig.EncodePath(myPin) + ".json", "true");
                        _ = RestClient.PutAsync(msgBase + "/deliveredBy/" + FirebaseConfig.EncodePath(myPin) + ".json", "true");
                        if (FirebaseConfig.IsDirectChat(_chatId)) _ = RestClient.PutAsync(msgBase + "/deliveryStatus.json", "\"read\"");
                    }
                }
            }
            catch { }
        }

        private async void OpenVideoBtn_Click(object sender, RoutedEventArgs e)
        {
            var url = (sender as Button)?.Tag as string;
            if (!string.IsNullOrWhiteSpace(url))
            {
                try { await Launcher.LaunchUriAsync(new Uri(url)); } catch { }
            }
        }

        private async void PingBtn_Click(object sender, RoutedEventArgs e) => await SendTextAsync("PING!!!");

        private async void MessageBox_KeyDown(object sender, KeyRoutedEventArgs e)
        {
            if (e.Key == VirtualKey.Enter)
            {
                e.Handled = true;
                await SendTextAsync(MessageBox.Text);
            }
        }

        private async Task SendTextAsync(string rawText)
        {
            string text = (rawText ?? "").Trim();
            if (string.IsNullOrEmpty(text) || string.IsNullOrWhiteSpace(_chatId)) return;

            string rs = _replySender, rt = _replyText, rid = _replyId;
            CancelReply_Click(null, null);
            MessageBox.Text = "";
            long now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();

            _messages.Add(new MessageItem
            {
                Id = "local_" + now,
                SenderPin = SessionStore.Pin,
                SenderName = SessionStore.Name,
                Text = text,
                ReplyPreview = string.IsNullOrEmpty(rt) ? "" : (rs + ": " + rt),
                Timestamp = now,
                IsMine = true,
                ReceiptStatus = "pending"
            });
            ScrollToBottom(true);

            var payload = new JsonObject();
            payload.SetNamedValue("senderPin", JsonValue.CreateStringValue(SessionStore.Pin));
            payload.SetNamedValue("senderName", JsonValue.CreateStringValue(SessionStore.Name));
            payload.SetNamedValue("text", JsonValue.CreateStringValue(text));
            payload.SetNamedValue("timestamp", JsonValue.CreateNumberValue(now));
            payload.SetNamedValue("deliveryStatus", JsonValue.CreateStringValue("sent"));
            payload.SetNamedValue("type", JsonValue.CreateStringValue(text.ToUpperInvariant().StartsWith("PING") ? "ping" : "text"));
            if (!string.IsNullOrEmpty(rt))
            {
                payload.SetNamedValue("replyToId", JsonValue.CreateStringValue(rid));
                payload.SetNamedValue("replyToSender", JsonValue.CreateStringValue(rs));
                payload.SetNamedValue("replyToText", JsonValue.CreateStringValue(rt));
            }

            if (_isChannel)
            {
                if (!_isChannelAdmin) return;
                await RestClient.PostAsync(FirebaseConfig.URL_MAIN + "/channel_posts/" + FirebaseConfig.EncodePath(_chatId) + ".json", payload.Stringify());
            }
            else
            {
                NotificationHelper.MarkSelfSent(_chatId, now);
                await RestClient.PostAsync(FirebaseConfig.MessagesBaseUrl(_chatId) + ".json", payload.Stringify());
                NotificationHelper.MarkSelfSent(_chatId, now);
                var chatPatch = new JsonObject();
                chatPatch.SetNamedValue("lastMessage", JsonValue.CreateStringValue(text));
                chatPatch.SetNamedValue("lastTimestamp", JsonValue.CreateNumberValue(now));
                chatPatch.SetNamedValue("lastSenderPin", JsonValue.CreateStringValue(SessionStore.Pin));
                chatPatch.SetNamedValue("lastSender", JsonValue.CreateStringValue(SessionStore.Name));
                await RestClient.PatchAsync(FirebaseConfig.URL_CHAT_GROUP + "/chats/" + FirebaseConfig.EncodePath(_chatId) + ".json", chatPatch.Stringify());
            }
            _lastSignature = "";
        }

        private void MessagesList_Loaded(object sender, RoutedEventArgs e)
        {
            if (_chatScrollViewer != null) return;
            _chatScrollViewer = FindVisualChild<ScrollViewer>(MessagesList);
            if (_chatScrollViewer != null)
            {
                _chatScrollViewer.ViewChanged += (s, args) =>
                {
                    double dist = _chatScrollViewer.ScrollableHeight - _chatScrollViewer.VerticalOffset;
                    _isNearBottom = dist < 120;
                    ScrollBottomBtn.Visibility = dist > 120 ? Visibility.Visible : Visibility.Collapsed;
                };
                if (_messages.Count > 0) ScrollToBottom(true);
            }
        }

        private static T FindVisualChild<T>(DependencyObject parent) where T : DependencyObject
        {
            int count = VisualTreeHelper.GetChildrenCount(parent);
            for (int i = 0; i < count; i++)
            {
                var child = VisualTreeHelper.GetChild(parent, i);
                if (child is T typed) return typed;
                var nested = FindVisualChild<T>(child);
                if (nested != null) return nested;
            }
            return null;
        }

        private void ScrollBottomBtn_Click(object sender, RoutedEventArgs e)
        {
            ScrollToBottom(true);
        }

        private async void ScrollToBottom(bool force = false)
        {
            if (_messages.Count == 0) return;
            bool shouldScroll = force || _forceScrollNext || _isNearBottom;
            _forceScrollNext = false;
            if (!shouldScroll) return;

            var last = _messages[_messages.Count - 1];
            await Dispatcher.RunAsync(CoreDispatcherPriority.Low, () =>
            {
                try
                {
                    MessagesList.ScrollIntoView(last);
                    if (_chatScrollViewer == null) _chatScrollViewer = FindVisualChild<ScrollViewer>(MessagesList);
                    if (_chatScrollViewer != null)
                        _chatScrollViewer.ChangeView(null, _chatScrollViewer.ScrollableHeight, null, true);
                    ScrollBottomBtn.Visibility = Visibility.Collapsed;
                    _isNearBottom = true;
                }
                catch { }
            });
        }

        private void BackBtn_Click(object sender, RoutedEventArgs e)
        {
            if (Frame.CanGoBack) Frame.GoBack();
        }

        private static string ComputeReceipt(JsonObject o, string key, string myPin)
        {
            if (key.StartsWith("local_")) return "pending";
            bool readByOther = false;
            if (o.ContainsKey("readBy") && o["readBy"].ValueType == JsonValueType.Object)
            {
                foreach (var rk in o.GetNamedObject("readBy"))
                {
                    if (!rk.Key.Equals(myPin, StringComparison.OrdinalIgnoreCase))
                    {
                        readByOther = true;
                        break;
                    }
                }
            }
            if (readByOther) return "read";
            if (o.ContainsKey("deliveryStatus") && o["deliveryStatus"].ValueType == JsonValueType.String)
            {
                string ds = o.GetNamedString("deliveryStatus").Trim().ToLowerInvariant();
                if (ds == "read" || ds == "seen") return "read";
                if (ds == "delivered") return "delivered";
            }
            string st = GetStr(o, "status", "").ToLowerInvariant();
            if (st == "read") return "read";
            if (st == "delivered") return "delivered";
            if (o.ContainsKey("deliveredBy") && o["deliveredBy"].ValueType == JsonValueType.Object)
            {
                foreach (var dk in o.GetNamedObject("deliveredBy"))
                    if (!dk.Key.Equals(myPin, StringComparison.OrdinalIgnoreCase)) return "delivered";
            }
            return "sent"; // titik kuning: terkirim menunggu dibaca
        }

        private static string GetStr(JsonObject o, string key, string def)
        {
            if (o != null && o.ContainsKey(key) && o[key].ValueType == JsonValueType.String)
                return o.GetNamedString(key);
            return def;
        }

        private static long GetLong(JsonObject o, string key, long def)
        {
            if (o != null && o.ContainsKey(key) && o[key].ValueType == JsonValueType.Number)
                return (long)o.GetNamedNumber(key);
            return def;
        }
    }
}
