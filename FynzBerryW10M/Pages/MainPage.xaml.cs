using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Windows.ApplicationModel.DataTransfer;
using Windows.Data.Json;
using Windows.System;
using Windows.UI;
using Windows.UI.Xaml;
using Windows.UI.Xaml.Controls;
using Windows.UI.Xaml.Media;
using Windows.UI.Xaml.Navigation;
using FynzBerryW10M.Models;
using FynzBerryW10M.Services;

namespace FynzBerryW10M.Pages
{
    public sealed partial class MainPage : Page
    {
        private DispatcherTimer _syncTimer;
        private bool _syncing = false;
        private bool _updatingProfileUi = false;
        private string _sigChats = "";
        private string _sigStories = "";
        private string _sigFeeds = "";
        private string _sigContacts = "";
        private string _sigChannels = "";
        private static bool _updateCheckedOnce = false;
        private static long _lastNotifChatTs = 0;
        private static string _lastNotifCallId = "";

        private List<FeedItem> _allFeeds = new List<FeedItem>();
        private List<StoryItem> _allStories = new List<StoryItem>();

        public MainPage()
        {
            this.InitializeComponent();
        }

        protected override async void OnNavigatedTo(NavigationEventArgs e)
        {
            base.OnNavigatedTo(e);
            PopulateStation();
            await ProfileCache.LoadFromDiskAsync();
            UpdateMyProfileUi();
            await LoadAllFromCacheAsync();
            await SyncAllQuietAsync();

            if (_syncTimer == null)
            {
                _syncTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(6) };
                _syncTimer.Tick += async (s, args) => await SyncAllQuietAsync();
            }
            _syncTimer.Start();
        }

        protected override void OnNavigatedFrom(NavigationEventArgs e)
        {
            if (_syncTimer != null) _syncTimer.Stop();
            base.OnNavigatedFrom(e);
        }

        private async Task LoadAllFromCacheAsync()
        {
            string cAsset = await LocalCache.ReadAsync("assets_manifest");
            if (!string.IsNullOrEmpty(cAsset))
            {
                int cnt = RemoteAssetHelper.ParseManifest(cAsset);
                AssetStatusText.Text = "Asset server: Cache lokal (" + cnt + " aset)";
            }
            string cChats = await LocalCache.ReadAsync("chats");
            if (!string.IsNullOrEmpty(cChats)) { _sigChats = LocalCache.Signature(cChats); RenderChats(cChats, false); }
            string cStories = await LocalCache.ReadAsync("stories");
            if (!string.IsNullOrEmpty(cStories)) { _sigStories = LocalCache.Signature(cStories); RenderStories(cStories); }
            string cFeeds = await LocalCache.ReadAsync("feeds");
            if (!string.IsNullOrEmpty(cFeeds)) { _sigFeeds = LocalCache.Signature(cFeeds); RenderFeeds(cFeeds); }
            string cContacts = await LocalCache.ReadAsync("contacts_" + SessionStore.Pin);
            if (!string.IsNullOrEmpty(cContacts)) { _sigContacts = LocalCache.Signature(cContacts); RenderContacts(cContacts); }
            string cChannels = await LocalCache.ReadAsync("channels");
            if (!string.IsNullOrEmpty(cChannels)) { _sigChannels = LocalCache.Signature(cChannels); RenderGroupsAndChannels(cChannels); }
        }

        private async Task SyncAllQuietAsync()
        {
            if (_syncing) return;
            _syncing = true;
            try
            {
                bool profChanged = await ProfileCache.SyncRemoteAsync();
                if (profChanged) UpdateMyProfileUi();

                if (RemoteAssetHelper.TotalAssets <= 1)
                {
                    await RemoteAssetHelper.SyncManifestAsync();
                    AssetStatusText.Text = "Asset server: " + RemoteAssetHelper.LastStatus;
                }

                await Task.WhenAll(LoadChatsAsync(), LoadStoriesAsync(), LoadFeedAsync(), LoadContactsAsync(), LoadGroupsAndChannelsAsync(), CheckIncomingCallsAsync());
                _ = RestClient.PatchAsync(FirebaseConfig.URL_PROFILE + "/profiles/" + FirebaseConfig.EncodePath(SessionStore.Pin) + ".json",
                    "{\"online\":true,\"lastSeen\":" + DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() + "}");

                if (!_updateCheckedOnce)
                {
                    _updateCheckedOnce = true;
                    var uInfo = await UpdateHelper.CheckUpdateAsync();
                    if (uInfo.HasUpdate)
                    {
                        UpdateBannerBtn.Content = "Update v" + uInfo.LatestVersion + " tersedia — Ketuk untuk pasang";
                        UpdateBannerBtn.Visibility = Visibility.Visible;
                    }
                }
            }
            finally { _syncing = false; }
        }

        private async Task CheckIncomingCallsAsync()
        {
            try
            {
                string raw = await RestClient.GetAsync(FirebaseConfig.URL_MAIN + "/calls.json");
                if (string.IsNullOrWhiteSpace(raw) || raw.Trim() == "null") return;
                var root = JsonObject.Parse(raw);
                long cutoff = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() - 60000;
                foreach (var kv in root)
                {
                    if (kv.Value.ValueType != JsonValueType.Object) continue;
                    var o = kv.Value.GetObject();
                    string receiver = GetStr(o, "receiverPin", GetStr(o, "targetPin", "")).Trim().ToUpperInvariant();
                    string status = GetStr(o, "status", "").ToLowerInvariant();
                    long ts = GetLong(o, "timestamp", 0);
                    if (receiver == SessionStore.Pin && status == "ringing" && ts >= cutoff && kv.Key != _lastNotifCallId)
                    {
                        _lastNotifCallId = kv.Key;
                        string callerName = GetStr(o, "callerName", GetStr(o, "callerPin", "Teman"));
                        string callType = GetStr(o, "type", "voice");
                        NotificationHelper.ShowCallNotif(callerName, callType);
                        var res = await new ContentDialog
                        {
                            Title = (callType.Contains("video") ? "Panggilan Video Masuk" : "Panggilan Suara Masuk"),
                            Content = new TextBlock { Text = "Dari: " + callerName, TextWrapping = TextWrapping.Wrap },
                            PrimaryButtonText = "Terima",
                            SecondaryButtonText = "Tolak"
                        }.ShowAsync();
                        string nextStatus = res == ContentDialogResult.Primary ? "accepted" : "rejected";
                        await RestClient.PatchAsync(FirebaseConfig.URL_MAIN + "/calls/" + FirebaseConfig.EncodePath(kv.Key) + ".json", "{\"status\":\"" + nextStatus + "\"}");
                        break;
                    }
                }
            }
            catch { }
        }

        private void UpdateMyProfileUi()
        {
            _updatingProfileUi = true;
            try
            {
                var me = ProfileCache.Get(SessionStore.Pin);
                string name = me != null && !string.IsNullOrEmpty(me.Name) ? me.Name : SessionStore.Name;
                SessionStore.Name = name;
                HeaderSub.Text = name + " • PIN: " + SessionStore.Pin;
                ProfileNameText.Text = name;
                ProfilePinText.Text = "PIN: " + SessionStore.Pin;
                MyInitialText.Text = string.IsNullOrEmpty(name) ? "F" : name.Substring(0, 1).ToUpperInvariant();
                ProfileCoinsText.Text = "Koin: " + (me != null ? me.Coins.ToString("N0") : "0");
                BioBox.Text = me != null && !string.IsNullOrEmpty(me.Bio) ? me.Bio : SessionStore.Bio;

                string st = me != null && !string.IsNullOrEmpty(me.Status) ? me.Status : SessionStore.Status;
                for (int i = 0; i < StatusCombo.Items.Count; i++)
                {
                    if (string.Equals(StatusCombo.Items[i]?.ToString(), st, StringComparison.OrdinalIgnoreCase))
                    {
                        StatusCombo.SelectedIndex = i;
                        break;
                    }
                }

                if (me != null && !string.IsNullOrEmpty(me.PhotoUrl))
                {
                    var img = MediaHelper.ToImageSource(me.PhotoUrl);
                    MyAvatarBrush.ImageSource = img;
                    MyInitialText.Visibility = img == null ? Visibility.Visible : Visibility.Collapsed;
                }
            }
            finally { _updatingProfileUi = false; }

            // Muat coverUrl & location dari node profil lengkap
            _ = LoadMyExtraProfileAsync();
        }

        private async Task LoadMyExtraProfileAsync()
        {
            try
            {
                string raw = await RestClient.GetAsync(FirebaseConfig.URL_PROFILE + "/profiles/" + FirebaseConfig.EncodePath(SessionStore.Pin) + ".json");
                if (string.IsNullOrWhiteSpace(raw) || raw.Trim() == "null") return;
                var o = JsonObject.Parse(raw);
                string cover = GetStr(o, "coverUrl", GetStr(o, "bannerUrl", ""));
                if (!string.IsNullOrEmpty(cover))
                    MyCoverImage.Source = MediaHelper.ToImageSource(cover);
                string loc = GetStr(o, "location", GetStr(o, "city", ""));
                if (!string.IsNullOrEmpty(loc))
                    ProfileLocationText.Text = loc;
            }
            catch { }
        }

        private async void UploadAvatarBtn_Click(object sender, RoutedEventArgs e)
        {
            var file = await MediaUploadHelper.PickImageAsync();
            if (file == null) return;
            ProfileStatusText.Text = "Mengunggah foto profil...";
            var res = await MediaUploadHelper.UploadFileAsync(file, "avatar_" + SessionStore.Pin);
            if (!res.Ok) { ProfileStatusText.Text = res.Error; return; }
            var obj = new JsonObject();
            obj.SetNamedValue("photoUrl", JsonValue.CreateStringValue(res.Url));
            await RestClient.PatchAsync(FirebaseConfig.URL_PROFILE + "/profiles/" + FirebaseConfig.EncodePath(SessionStore.Pin) + ".json", obj.Stringify());
            MyAvatarBrush.ImageSource = MediaHelper.ToImageSource(res.Url);
            MyInitialText.Visibility = Visibility.Collapsed;
            ProfileStatusText.Text = "Foto profil berhasil diperbarui.";
        }

        private async void UploadCoverBtn_Click(object sender, RoutedEventArgs e)
        {
            var file = await MediaUploadHelper.PickImageAsync();
            if (file == null) return;
            ProfileStatusText.Text = "Mengunggah banner profil...";
            var res = await MediaUploadHelper.UploadFileAsync(file, "cover_" + SessionStore.Pin);
            if (!res.Ok) { ProfileStatusText.Text = res.Error; return; }
            var obj = new JsonObject();
            obj.SetNamedValue("coverUrl", JsonValue.CreateStringValue(res.Url));
            await RestClient.PatchAsync(FirebaseConfig.URL_PROFILE + "/profiles/" + FirebaseConfig.EncodePath(SessionStore.Pin) + ".json", obj.Stringify());
            MyCoverImage.Source = MediaHelper.ToImageSource(res.Url);
            ProfileStatusText.Text = "Banner profil berhasil diperbarui.";
        }

        private async void StatusCombo_Changed(object sender, SelectionChangedEventArgs e)
        {
            if (_updatingProfileUi) return;
            string status = StatusCombo.SelectedItem?.ToString() ?? "Ada";
            SessionStore.Status = status;
            var obj = new JsonObject();
            obj.SetNamedValue("status", JsonValue.CreateStringValue(status));
            await RestClient.PatchAsync(FirebaseConfig.URL_PROFILE + "/profiles/" + FirebaseConfig.EncodePath(SessionStore.Pin) + ".json", obj.Stringify());
        }

        private void CopyPinBtn_Click(object sender, RoutedEventArgs e)
        {
            var dp = new DataPackage();
            dp.SetText(SessionStore.Pin);
            Clipboard.SetContent(dp);
            ProfileStatusText.Text = "PIN " + SessionStore.Pin + " disalin.";
        }

        private async void QrPinBtn_Click(object sender, RoutedEventArgs e)
        {
            string qrUrl = "https://api.qrserver.com/v1/create-qr-code/?size=220x220&data=" + Uri.EscapeDataString("fynzberry://pin/" + SessionStore.Pin);
            var panel = new StackPanel { HorizontalAlignment = HorizontalAlignment.Center };
            panel.Children.Add(new Image { Source = MediaHelper.ToImageSource(qrUrl), Width = 200, Height = 200, Margin = new Thickness(0, 0, 0, 10) });
            panel.Children.Add(new TextBlock { Text = "PIN BBM: " + SessionStore.Pin, FontWeight = Windows.UI.Text.FontWeights.Bold, HorizontalAlignment = HorizontalAlignment.Center, FontSize = 15 });
            panel.Children.Add(new TextBlock { Text = "Pindai QR ini dari aplikasi FynzBerry untuk menambah teman.", TextWrapping = TextWrapping.Wrap, TextAlignment = TextAlignment.Center, FontSize = 11.5, Margin = new Thickness(0, 4, 0, 0) });
            await new ContentDialog { Title = "QR Code PIN", Content = panel, SecondaryButtonText = "Tutup" }.ShowAsync();
        }

        private void SharePinBtn_Click(object sender, RoutedEventArgs e)
        {
            string shareText = "Tambahkan PIN FynzBerry BBM saya: " + SessionStore.Pin + " (" + SessionStore.Name + ")";
            var dp = new DataPackage();
            dp.SetText(shareText);
            Clipboard.SetContent(dp);
            ProfileStatusText.Text = "Teks bagikan PIN disalin ke papan klip.";
        }

        private void ProfTab_Click(object sender, RoutedEventArgs e)
        {
            string tag = (sender as Button)?.Tag as string ?? "feed";
            bool isFeed = tag == "feed";
            MyProfileFeedList.Visibility = isFeed ? Visibility.Visible : Visibility.Collapsed;
            MyArchiveStoryGrid.Visibility = isFeed ? Visibility.Collapsed : Visibility.Visible;
            ProfFeedTabBtn.Foreground = new SolidColorBrush(isFeed ? Color.FromArgb(255, 56, 189, 248) : Color.FromArgb(255, 148, 163, 184));
            ProfArchiveTabBtn.Foreground = new SolidColorBrush(!isFeed ? Color.FromArgb(255, 56, 189, 248) : Color.FromArgb(255, 148, 163, 184));
        }

        private void ArchiveStory_ItemClick(object sender, ItemClickEventArgs e)
        {
            var story = e.ClickedItem as StoryItem;
            if (story == null) return;
            StoryViewerPage.PendingSlides = story.Slides != null && story.Slides.Count > 0 ? story.Slides : new List<StorySlide>();
            if (StoryViewerPage.PendingSlides.Count > 0)
                Frame.Navigate(typeof(StoryViewerPage));
        }

        private void ContactsGrid_SizeChanged(object sender, SizeChangedEventArgs e)
        {
            var panel = ContactsGrid.ItemsPanelRoot as ItemsWrapGrid;
            if (panel != null && e.NewSize.Width > 120)
            {
                panel.ItemWidth = Math.Floor((e.NewSize.Width - 10) / 3.0);
                panel.ItemHeight = 112;
            }
        }

        private async Task LoadChatsAsync()
        {
            string raw = await RestClient.GetAsync(FirebaseConfig.URL_CHAT_GROUP + "/chats.json");
            if (string.IsNullOrWhiteSpace(raw) || raw.Trim() == "null") return;
            string sig = LocalCache.Signature(raw);
            if (sig == _sigChats) return;
            bool isRefresh = !string.IsNullOrEmpty(_sigChats);
            _sigChats = sig;
            await LocalCache.WriteAsync("chats", raw);
            RenderChats(raw, isRefresh);
        }

        private async void RenderChats(string raw, bool notifyNew)
        {
            string myPin = SessionStore.Pin;
            var list = new List<ChatItem>();
            try
            {
                var root = JsonObject.Parse(raw);
                foreach (var kv in root)
                {
                    if (kv.Value.ValueType != JsonValueType.Object) continue;
                    var o = kv.Value.GetObject();
                    string cid = kv.Key;
                    bool isGroup = !FirebaseConfig.IsDirectChat(cid);
                    bool belongs = cid.ToUpperInvariant().Contains(myPin);
                    if (!belongs && o.ContainsKey("members") && o["members"].ValueType == JsonValueType.Object)
                        belongs = o.GetNamedObject("members").ContainsKey(myPin);
                    if (!belongs && o.ContainsKey("participants") && o["participants"].ValueType == JsonValueType.Object)
                        belongs = o.GetNamedObject("participants").ContainsKey(myPin);
                    if (!belongs) continue;

                    string title = GetStr(o, "title", GetStr(o, "name", cid));
                    string lastMsg = MediaHelper.StripRawMediaLinks(GetStr(o, "lastMessage", ""));
                    long ts = GetLong(o, "lastTimestamp", GetLong(o, "timestamp", 0));
                    string lastSenderPin = GetStr(o, "lastSenderPin", GetStr(o, "senderPin", GetStr(o, "fromPin", GetStr(o, "lastSender", ""))));
                    string peerPin = "";
                    string avatarUrl = GetStr(o, "photoUrl", GetStr(o, "avatar", GetStr(o, "icon", "")));

                    if (!isGroup)
                    {
                        var parts = cid.Split('_');
                        if (parts.Length >= 3)
                            peerPin = parts[1].Equals(myPin, StringComparison.OrdinalIgnoreCase) ? parts[2] : parts[1];
                        var prof = ProfileCache.Get(peerPin);
                        if (prof != null)
                        {
                            if (string.IsNullOrWhiteSpace(title) || title == cid) title = prof.Name;
                            if (string.IsNullOrEmpty(avatarUrl)) avatarUrl = prof.PhotoUrl;
                        }
                        if (string.IsNullOrWhiteSpace(title)) title = peerPin;
                    }
                    else
                    {
                        var grp = ProfileCache.GetGroup(cid);
                        if (grp != null)
                        {
                            if (string.IsNullOrWhiteSpace(title) || title == cid) title = grp.Name;
                            if (string.IsNullOrEmpty(avatarUrl)) avatarUrl = grp.PhotoUrl;
                        }
                    }

                    list.Add(new ChatItem
                    {
                        ChatId = cid,
                        Title = title,
                        LastMessage = lastMsg,
                        PeerPin = peerPin,
                        IsGroup = isGroup,
                        Timestamp = ts,
                        AvatarSource = MediaHelper.ToImageSource(avatarUrl)
                    });
                }
            }
            catch { }

            var ordered = list.OrderByDescending(x => x.Timestamp).ToList();
            ChatsList.ItemsSource = ordered;

            if (ordered.Count > 0)
            {
                var top = ordered[0];
                string topSender = "";
                try
                {
                    var root2 = JsonObject.Parse(raw);
                    if (root2.ContainsKey(top.ChatId) && root2[top.ChatId].ValueType == JsonValueType.Object)
                    {
                        var topObj = root2.GetNamedObject(top.ChatId);
                        topSender = GetStr(topObj, "lastSenderPin", GetStr(topObj, "senderPin", GetStr(topObj, "fromPin", GetStr(topObj, "lastSender", ""))));
                    }
                }
                catch { }
                if (notifyNew && _lastNotifChatTs > 0 && top.Timestamp > _lastNotifChatTs)
                {
                    bool suppress = NotificationHelper.ShouldSuppressChatNotification(top.ChatId, topSender, top.Timestamp);
                    if (!suppress && string.IsNullOrEmpty(topSender))
                        suppress = await NotificationHelper.IsLatestMessageFromMeAsync(top.ChatId);
                    if (!suppress)
                        NotificationHelper.ShowMessageNotif(top.Title, top.LastMessage);
                }
                if (top.Timestamp > _lastNotifChatTs) _lastNotifChatTs = top.Timestamp;
                if (top.Timestamp > NotificationHelper.LastNotifChatTs) NotificationHelper.LastNotifChatTs = top.Timestamp;
            }
        }

        private async Task LoadStoriesAsync()
        {
            string raw = await RestClient.GetAsync(FirebaseConfig.URL_STATUS + "/stories.json");
            if (string.IsNullOrWhiteSpace(raw) || raw.Trim() == "null") return;
            string sig = LocalCache.Signature(raw);
            if (sig == _sigStories) return;
            _sigStories = sig;
            await LocalCache.WriteAsync("stories", raw);
            RenderStories(raw);
        }

        private void RenderStories(string raw)
        {
            var rawItems = new List<KeyValuePair<string, JsonObject>>();
            try
            {
                var root = JsonObject.Parse(raw);
                long cutoff = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() - (24L * 60L * 60L * 1000L);
                foreach (var kv in root)
                {
                    if (kv.Value.ValueType != JsonValueType.Object) continue;
                    var o = kv.Value.GetObject();
                    long ts = GetLong(o, "timestamp", 0);
                    if (ts >= cutoff || rawItems.Count < 8)
                        rawItems.Add(new KeyValuePair<string, JsonObject>(kv.Key, o));
                }

                rawItems = rawItems.OrderByDescending(x => GetLong(x.Value, "timestamp", 0)).ToList();

                var grouped = new Dictionary<string, List<KeyValuePair<string, JsonObject>>>(StringComparer.OrdinalIgnoreCase);
                foreach (var st in rawItems)
                {
                    string aPin = GetStr(st.Value, "authorPin", GetStr(st.Value, "authorName", "USER")).Trim().ToUpperInvariant();
                    if (!grouped.ContainsKey(aPin)) grouped[aPin] = new List<KeyValuePair<string, JsonObject>>();
                    grouped[aPin].Add(st);
                }

                var cards = new List<StoryItem>();
                var myArchive = new List<StoryItem>();
                foreach (var entry in grouped.Take(20))
                {
                    var prof = ProfileCache.Get(entry.Key);
                    string avUrl = prof != null ? prof.PhotoUrl : "";
                    var slides = new List<StorySlide>();
                    foreach (var pair in entry.Value.OrderBy(x => GetLong(x.Value, "timestamp", 0)))
                    {
                        var so = pair.Value;
                        string sAuthor = GetStr(so, "authorName", prof != null ? prof.Name : entry.Key);
                        string sCap = GetStr(so, "caption", GetStr(so, "content", GetStr(so, "text", "")));
                        Brush sBg = new SolidColorBrush(Color.FromArgb(255, 124, 58, 237));
                        if (sCap.StartsWith("[BG:") && sCap.IndexOf(']') > 4)
                        {
                            string hex = sCap.Substring(4, sCap.IndexOf(']') - 4).Trim();
                            sBg = MediaHelper.ParseHexBrush(hex, Color.FromArgb(255, 124, 58, 237));
                            sCap = sCap.Substring(sCap.IndexOf(']') + 1).Trim();
                        }
                        var spm = MediaHelper.Parse(so, sCap);
                        slides.Add(new StorySlide
                        {
                            Id = pair.Key,
                            AuthorPin = entry.Key,
                            AuthorName = sAuthor,
                            AvatarUrl = string.IsNullOrEmpty(avUrl) ? GetStr(so, "photoUrl", "") : avUrl,
                            Caption = string.IsNullOrEmpty(spm.CleanText) ? (string.IsNullOrEmpty(spm.VideoUrl) ? "Foto" : "Video") : spm.CleanText,
                            ImageUrl = spm.ImageUrl,
                            VideoUrl = spm.VideoUrl,
                            CardBackground = sBg,
                            Timestamp = GetLong(so, "timestamp", 0)
                        });
                    }

                    var latestSlide = slides[slides.Count - 1];
                    var si = new StoryItem
                    {
                        StoryId = latestSlide.Id,
                        AuthorPin = entry.Key,
                        AuthorName = latestSlide.AuthorName,
                        DisplayTitle = slides.Count > 1 ? latestSlide.AuthorName + " (" + slides.Count + ")" : latestSlide.AuthorName,
                        Caption = latestSlide.Caption,
                        MediaUrl = latestSlide.ImageUrl,
                        VideoUrl = latestSlide.VideoUrl,
                        Timestamp = latestSlide.Timestamp,
                        CardBackground = latestSlide.CardBackground,
                        PreviewImage = MediaHelper.ToImageSource(latestSlide.ImageUrl),
                        AvatarSource = MediaHelper.ToImageSource(latestSlide.AvatarUrl),
                        Slides = slides
                    };
                    cards.Add(si);
                    if (entry.Key.Equals(SessionStore.Pin, StringComparison.OrdinalIgnoreCase))
                        myArchive.Add(si);
                }

                _allStories = cards;
                StoriesList.ItemsSource = cards;
                MyArchiveStoryGrid.ItemsSource = myArchive;
            }
            catch { }
        }

        private async Task LoadFeedAsync()
        {
            string raw = await RestClient.GetAsync(FirebaseConfig.URL_STATUS + "/feeds.json");
            if (string.IsNullOrWhiteSpace(raw) || raw.Trim() == "null") return;
            string sig = LocalCache.Signature(raw);
            if (sig == _sigFeeds) return;
            _sigFeeds = sig;
            await LocalCache.WriteAsync("feeds", raw);
            RenderFeeds(raw);
        }

        private void RenderFeeds(string raw)
        {
            var list = new List<FeedItem>();
            try
            {
                var root = JsonObject.Parse(raw);
                foreach (var kv in root)
                {
                    if (kv.Value.ValueType != JsonValueType.Object) continue;
                    var o = kv.Value.GetObject();
                    string authorPin = GetStr(o, "authorPin", GetStr(o, "pin", ""));
                    var prof = ProfileCache.Get(authorPin);
                    string authorName = GetStr(o, "authorName", prof != null ? prof.Name : GetStr(o, "name", authorPin));
                    string avUrl = prof != null && !string.IsNullOrEmpty(prof.PhotoUrl) ? prof.PhotoUrl : GetStr(o, "photoUrl", "");

                    string rawText = GetStr(o, "text", GetStr(o, "content", GetStr(o, "caption", "")));
                    var pm = MediaHelper.Parse(o, rawText);

                    int likes = (int)GetLong(o, "likes", 0);
                    if (o.ContainsKey("likedBy") && o["likedBy"].ValueType == JsonValueType.Object)
                        likes = Math.Max(likes, o.GetNamedObject("likedBy").Count);

                    int comments = (int)GetLong(o, "comments", GetLong(o, "commentCount", 0));
                    if (o.ContainsKey("commentsList") && o["commentsList"].ValueType == JsonValueType.Object)
                        comments = Math.Max(comments, o.GetNamedObject("commentsList").Count);

                    list.Add(new FeedItem
                    {
                        Id = kv.Key,
                        AuthorName = authorName,
                        AuthorPin = authorPin,
                        Text = pm.CleanText,
                        ImageUrl = pm.ImageUrl,
                        VideoUrl = pm.VideoUrl,
                        AutoPlayVideo = SessionStore.AutoPlayFeedVideo,
                        AvatarSource = MediaHelper.ToImageSource(avUrl),
                        MediaSource = MediaHelper.ToImageSource(pm.ImageUrl),
                        Likes = likes,
                        Comments = comments,
                        Timestamp = GetLong(o, "timestamp", 0)
                    });
                }
            }
            catch { }

            _allFeeds = list.OrderByDescending(x => x.Timestamp).ToList();
            StatFeeds.Text = _allFeeds.Count.ToString();
            FeedList.ItemsSource = _allFeeds.Take(40).ToList();
            MyProfileFeedList.ItemsSource = _allFeeds.Where(f => f.AuthorPin.Equals(SessionStore.Pin, StringComparison.OrdinalIgnoreCase)).Take(20).ToList();
        }

        private async Task LoadContactsAsync()
        {
            string raw = await RestClient.GetAsync(FirebaseConfig.URL_USER_CONTACT + "/contacts/" + FirebaseConfig.EncodePath(SessionStore.Pin) + ".json");
            if (string.IsNullOrWhiteSpace(raw) || raw.Trim() == "null") return;
            string sig = LocalCache.Signature(raw);
            if (sig == _sigContacts) return;
            _sigContacts = sig;
            await LocalCache.WriteAsync("contacts_" + SessionStore.Pin, raw);
            RenderContacts(raw);
        }

        private void RenderContacts(string raw)
        {
            var list = new List<ContactItem>();
            try
            {
                var root = JsonObject.Parse(raw);
                foreach (var kv in root)
                {
                    string pin = kv.Key;
                    var prof = ProfileCache.Get(pin);
                    string name = prof != null ? prof.Name : pin;
                    string avatar = prof != null ? prof.PhotoUrl : "";
                    string st = prof != null ? prof.Status : "";
                    if (kv.Value.ValueType == JsonValueType.Object)
                    {
                        var o = kv.Value.GetObject();
                        string cn = GetStr(o, "name", GetStr(o, "displayName", ""));
                        if (!string.IsNullOrEmpty(cn)) name = cn;
                        if (string.IsNullOrEmpty(avatar)) avatar = GetStr(o, "photoUrl", "");
                        string cs = GetStr(o, "status", "");
                        if (!string.IsNullOrEmpty(cs)) st = cs;
                    }
                    list.Add(new ContactItem { Pin = pin, Name = name, Status = st, AvatarSource = MediaHelper.ToImageSource(avatar) });
                }
            }
            catch { }

            StatContacts.Text = list.Count.ToString();
            ContactsGrid.ItemsSource = list.OrderBy(x => x.Name).ToList();
        }

        private async Task LoadGroupsAndChannelsAsync()
        {
            string rawCh = await RestClient.GetAsync(FirebaseConfig.URL_MAIN + "/channels.json");
            if (string.IsNullOrWhiteSpace(rawCh) || rawCh.Trim() == "null") return;
            string sig = LocalCache.Signature(rawCh);
            if (sig == _sigChannels) return;
            _sigChannels = sig;
            await LocalCache.WriteAsync("channels", rawCh);
            RenderGroupsAndChannels(rawCh);
        }

        private void RenderGroupsAndChannels(string rawCh)
        {
            var groups = new List<GroupChannelItem>();
            foreach (var g in ProfileCache.AllGroups)
            {
                groups.Add(new GroupChannelItem
                {
                    Id = g.GroupId,
                    Name = g.Name,
                    Description = string.IsNullOrEmpty(g.Description) ? "Grup FynzBerry" : g.Description,
                    IsChannel = false,
                    AvatarSource = MediaHelper.ToImageSource(g.PhotoUrl)
                });
            }

            var channels = new List<GroupChannelItem>();
            if (!string.IsNullOrWhiteSpace(rawCh) && rawCh.Trim() != "null")
            {
                try
                {
                    var root = JsonObject.Parse(rawCh);
                    foreach (var kv in root)
                    {
                        if (kv.Value.ValueType != JsonValueType.Object) continue;
                        var o = kv.Value.GetObject();
                        channels.Add(new GroupChannelItem
                        {
                            Id = kv.Key,
                            Name = GetStr(o, "name", GetStr(o, "title", kv.Key)),
                            Description = MediaHelper.StripRawMediaLinks(GetStr(o, "description", GetStr(o, "desc", "Channel FynzBerry"))),
                            IsChannel = true,
                            AvatarSource = MediaHelper.ToImageSource(GetStr(o, "photoUrl", GetStr(o, "avatar", GetStr(o, "icon", ""))))
                        });
                    }
                }
                catch { }
            }

            StatGroups.Text = groups.Count.ToString();
            GroupsList.ItemsSource = groups;
            ChannelsList.ItemsSource = channels;
        }

        private async void CreateFeedBtn_Click(object sender, RoutedEventArgs e)
        {
            string uploadedUrl = "";
            string uploadedMime = "";
            var panel = new StackPanel();
            var input = new TextBox { PlaceholderText = "Apa yang kamu pikirkan?", AcceptsReturn = true, Height = 90, Margin = new Thickness(0, 0, 0, 8) };
            var mediaStatus = new TextBlock { Text = "Belum ada media dipilih", FontSize = 11.5, Foreground = new SolidColorBrush(Colors.Gray), Margin = new Thickness(0, 4, 0, 0) };
            var pickBtn = new Button { Content = "Pilih Foto / Video", HorizontalAlignment = HorizontalAlignment.Stretch };
            pickBtn.Click += async (s, args) =>
            {
                var file = await MediaUploadHelper.PickMediaAsync();
                if (file == null) return;
                mediaStatus.Text = "Mengunggah " + file.Name + "...";
                var res = await MediaUploadHelper.UploadFileAsync(file, "feed_" + SessionStore.Pin);
                if (res.Ok) { uploadedUrl = res.Url; uploadedMime = res.MimeType; mediaStatus.Text = "Terunggah: " + file.Name; }
                else { mediaStatus.Text = res.Error; }
            };
            panel.Children.Add(input);
            panel.Children.Add(pickBtn);
            panel.Children.Add(mediaStatus);

            var dlg = new ContentDialog { Title = "Buat Status Baru", Content = panel, PrimaryButtonText = "Posting", SecondaryButtonText = "Batal" };
            if (await dlg.ShowAsync() == ContentDialogResult.Primary)
            {
                string txt = (input.Text ?? "").Trim();
                if (string.IsNullOrEmpty(txt) && string.IsNullOrEmpty(uploadedUrl)) return;
                long now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
                var payload = new JsonObject();
                payload.SetNamedValue("authorPin", JsonValue.CreateStringValue(SessionStore.Pin));
                payload.SetNamedValue("authorName", JsonValue.CreateStringValue(SessionStore.Name));
                payload.SetNamedValue("content", JsonValue.CreateStringValue(txt));
                payload.SetNamedValue("text", JsonValue.CreateStringValue(txt));
                if (!string.IsNullOrEmpty(uploadedUrl))
                {
                    if (uploadedMime.StartsWith("video/", StringComparison.OrdinalIgnoreCase))
                        payload.SetNamedValue("videoUrl", JsonValue.CreateStringValue(uploadedUrl));
                    else
                        payload.SetNamedValue("imageUrl", JsonValue.CreateStringValue(uploadedUrl));
                }
                payload.SetNamedValue("timestamp", JsonValue.CreateNumberValue(now));
                payload.SetNamedValue("likes", JsonValue.CreateNumberValue(0));
                payload.SetNamedValue("comments", JsonValue.CreateNumberValue(0));
                await RestClient.PostAsync(FirebaseConfig.URL_STATUS + "/feeds.json", payload.Stringify());
                await LoadFeedAsync();
            }
        }

        private async void CreateStoryBtn_Click(object sender, RoutedEventArgs e)
        {
            string uploadedUrl = "";
            string uploadedMime = "";
            var panel = new StackPanel();
            var input = new TextBox { PlaceholderText = "Tulis teks story...", AcceptsReturn = true, Height = 70, Margin = new Thickness(0, 0, 0, 8) };
            var colorBox = new ComboBox { HorizontalAlignment = HorizontalAlignment.Stretch, Margin = new Thickness(0, 0, 0, 8) };
            colorBox.Items.Add("#7C3AED (Ungu)");
            colorBox.Items.Add("#0089C9 (Biru BBM)");
            colorBox.Items.Add("#0D9488 (Toska)");
            colorBox.Items.Add("#DC2626 (Merah)");
            colorBox.Items.Add("#D97706 (Amber)");
            colorBox.SelectedIndex = 0;
            var mediaStatus = new TextBlock { Text = "Opsional: pilih foto/video", FontSize = 11.5, Foreground = new SolidColorBrush(Colors.Gray), Margin = new Thickness(0, 4, 0, 0) };
            var pickBtn = new Button { Content = "Pilih Foto / Video Story", HorizontalAlignment = HorizontalAlignment.Stretch };
            pickBtn.Click += async (s, args) =>
            {
                var file = await MediaUploadHelper.PickMediaAsync();
                if (file == null) return;
                mediaStatus.Text = "Mengunggah " + file.Name + "...";
                var res = await MediaUploadHelper.UploadFileAsync(file, "story_" + SessionStore.Pin);
                if (res.Ok) { uploadedUrl = res.Url; uploadedMime = res.MimeType; mediaStatus.Text = "Terunggah: " + file.Name; }
                else { mediaStatus.Text = res.Error; }
            };
            panel.Children.Add(input);
            panel.Children.Add(colorBox);
            panel.Children.Add(pickBtn);
            panel.Children.Add(mediaStatus);

            var dlg = new ContentDialog { Title = "Buat Story Baru", Content = panel, PrimaryButtonText = "Bagikan", SecondaryButtonText = "Batal" };
            if (await dlg.ShowAsync() == ContentDialogResult.Primary)
            {
                string txt = (input.Text ?? "").Trim();
                if (string.IsNullOrEmpty(txt) && string.IsNullOrEmpty(uploadedUrl)) return;
                string hex = (colorBox.SelectedItem?.ToString() ?? "#7C3AED").Split(' ')[0];
                long now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
                var payload = new JsonObject();
                payload.SetNamedValue("authorPin", JsonValue.CreateStringValue(SessionStore.Pin));
                payload.SetNamedValue("authorName", JsonValue.CreateStringValue(SessionStore.Name));
                payload.SetNamedValue("caption", JsonValue.CreateStringValue(string.IsNullOrEmpty(uploadedUrl) ? ("[BG:" + hex + "] " + txt) : txt));
                if (!string.IsNullOrEmpty(uploadedUrl))
                {
                    if (uploadedMime.StartsWith("video/", StringComparison.OrdinalIgnoreCase))
                        payload.SetNamedValue("videoUrl", JsonValue.CreateStringValue(uploadedUrl));
                    else
                        payload.SetNamedValue("imageUrl", JsonValue.CreateStringValue(uploadedUrl));
                }
                payload.SetNamedValue("timestamp", JsonValue.CreateNumberValue(now));
                await RestClient.PostAsync(FirebaseConfig.URL_STATUS + "/stories.json", payload.Stringify());
                await LoadStoriesAsync();
            }
        }

        private async void CommentFeedBtn_Click(object sender, RoutedEventArgs e)
        {
            var feed = (sender as Button)?.Tag as FeedItem;
            if (feed == null || string.IsNullOrWhiteSpace(feed.Id)) return;

            var listPanel = new StackPanel();
            var scroll = new ScrollViewer { Content = listPanel, MaxHeight = 260, Margin = new Thickness(0, 0, 0, 8) };
            var input = new TextBox { PlaceholderText = "Tulis komentar..." };
            var rootPanel = new StackPanel();
            rootPanel.Children.Add(scroll);
            rootPanel.Children.Add(input);

            string raw = await RestClient.GetAsync(FirebaseConfig.URL_STATUS + "/feeds/" + FirebaseConfig.EncodePath(feed.Id) + "/commentsList.json");
            if (!string.IsNullOrWhiteSpace(raw) && raw.Trim() != "null")
            {
                try
                {
                    var obj = JsonObject.Parse(raw);
                    foreach (var kv in obj)
                    {
                        if (kv.Value.ValueType != JsonValueType.Object) continue;
                        var co = kv.Value.GetObject();
                        string cn = GetStr(co, "authorName", GetStr(co, "name", "User"));
                        string ct = MediaHelper.StripRawMediaLinks(GetStr(co, "text", GetStr(co, "content", "")));
                        listPanel.Children.Add(new TextBlock { Text = cn + ": " + ct, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 6) });
                    }
                }
                catch { }
            }
            if (listPanel.Children.Count == 0)
                listPanel.Children.Add(new TextBlock { Text = "Belum ada komentar.", Foreground = new SolidColorBrush(Colors.Gray) });

            var dlg = new ContentDialog { Title = "Komentar • " + feed.AuthorName, Content = rootPanel, PrimaryButtonText = "Kirim", SecondaryButtonText = "Tutup" };
            if (await dlg.ShowAsync() == ContentDialogResult.Primary)
            {
                string txt = (input.Text ?? "").Trim();
                if (string.IsNullOrEmpty(txt)) return;
                long now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
                string key = "c_" + now + "_" + SessionStore.Pin;
                var payload = new JsonObject();
                payload.SetNamedValue("authorPin", JsonValue.CreateStringValue(SessionStore.Pin));
                payload.SetNamedValue("authorName", JsonValue.CreateStringValue(SessionStore.Name));
                payload.SetNamedValue("text", JsonValue.CreateStringValue(txt));
                payload.SetNamedValue("timestamp", JsonValue.CreateNumberValue(now));
                await RestClient.PutAsync(FirebaseConfig.URL_STATUS + "/feeds/" + FirebaseConfig.EncodePath(feed.Id) + "/commentsList/" + key + ".json", payload.Stringify());
                var patch = new JsonObject();
                patch.SetNamedValue("comments", JsonValue.CreateNumberValue(feed.Comments + 1));
                await RestClient.PatchAsync(FirebaseConfig.URL_STATUS + "/feeds/" + FirebaseConfig.EncodePath(feed.Id) + ".json", patch.Stringify());
                await LoadFeedAsync();
            }
        }

        private void StoryCard_Click(object sender, RoutedEventArgs e)
        {
            var story = (sender as Button)?.Tag as StoryItem;
            if (story == null) return;
            StoryViewerPage.PendingSlides = story.Slides != null && story.Slides.Count > 0 ? story.Slides : new List<StorySlide>();
            if (StoryViewerPage.PendingSlides.Count > 0)
                Frame.Navigate(typeof(StoryViewerPage));
        }

        private void FynzAiBtn_Click(object sender, RoutedEventArgs e)
        {
            Frame.Navigate(typeof(FynzAiPage));
        }

        private void ShopBtn_Click(object sender, RoutedEventArgs e)
        {
            Frame.Navigate(typeof(ShopPage));
        }

        private void SettingsBtn_Click(object sender, RoutedEventArgs e) => Frame.Navigate(typeof(SettingsPage));

        private async void OpenVideoBtn_Click(object sender, RoutedEventArgs e)
        {
            var url = (sender as Button)?.Tag as string;
            if (!string.IsNullOrWhiteSpace(url))
            {
                try { await Launcher.LaunchUriAsync(new Uri(url)); } catch { }
            }
        }

        private async void LikeFeedBtn_Click(object sender, RoutedEventArgs e)
        {
            var fid = (sender as Button)?.Tag as string;
            if (string.IsNullOrWhiteSpace(fid)) return;
            await RestClient.PutAsync(FirebaseConfig.URL_STATUS + "/feeds/" + FirebaseConfig.EncodePath(fid) + "/likedBy/" + FirebaseConfig.EncodePath(SessionStore.Pin) + ".json", "true");
            await LoadFeedAsync();
        }

        private void ChatsList_ItemClick(object sender, ItemClickEventArgs e)
        {
            var item = e.ClickedItem as ChatItem;
            if (item == null) return;
            Frame.Navigate(typeof(ChatPage), item.ChatId + "|" + item.Title + "|" + (item.PeerPin ?? ""));
        }

        private void ContactsGrid_ItemClick(object sender, ItemClickEventArgs e)
        {
            var item = e.ClickedItem as ContactItem;
            if (item == null) return;
            string cid = FirebaseConfig.MakeDmChatId(SessionStore.Pin, item.Pin);
            Frame.Navigate(typeof(ChatPage), cid + "|" + item.Name + "|" + item.Pin);
        }

        private void GroupsList_ItemClick(object sender, ItemClickEventArgs e)
        {
            var item = e.ClickedItem as GroupChannelItem;
            if (item == null) return;
            Frame.Navigate(typeof(ChatPage), item.Id + "|" + item.Name + "|");
        }

        private void ChannelsList_ItemClick(object sender, ItemClickEventArgs e)
        {
            var item = e.ClickedItem as GroupChannelItem;
            if (item == null) return;
            Frame.Navigate(typeof(ChatPage), item.Id + "|" + item.Name + "|CHANNEL");
        }

        private void StartDmBtn_Click(object sender, RoutedEventArgs e)
        {
            string target = (AddPinBox.Text ?? "").Trim().ToUpperInvariant();
            if (target.Length < 4) return;
            string cid = FirebaseConfig.MakeDmChatId(SessionStore.Pin, target);
            Frame.Navigate(typeof(ChatPage), cid + "|" + target + "|" + target);
        }

        private async void SaveBioBtn_Click(object sender, RoutedEventArgs e)
        {
            string bio = (BioBox.Text ?? "").Trim();
            string status = StatusCombo.SelectedItem?.ToString() ?? "Ada";
            var obj = new JsonObject();
            obj.SetNamedValue("bio", JsonValue.CreateStringValue(bio));
            obj.SetNamedValue("status", JsonValue.CreateStringValue(status));
            bool ok = await RestClient.PatchAsync(FirebaseConfig.URL_PROFILE + "/profiles/" + FirebaseConfig.EncodePath(SessionStore.Pin) + ".json", obj.Stringify());
            SessionStore.Bio = bio;
            SessionStore.Status = status;
            ProfileStatusText.Text = ok ? "Profil & bio tersimpan." : "Gagal menyimpan profil.";
        }

        private async void LogoutBtn_Click(object sender, RoutedEventArgs e)
        {
            await RestClient.PatchAsync(FirebaseConfig.URL_PROFILE + "/profiles/" + FirebaseConfig.EncodePath(SessionStore.Pin) + ".json",
                "{\"online\":false,\"lastSeen\":" + DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() + "}");
            SessionStore.Clear();
            Frame.Navigate(typeof(LoginPage));
        }

        private void PopulateStation()
        {
            var tiles = new List<StationTile>
            {
                new StationTile { Label = "Video DL", SvgData = "M12,3 L12,15 M7,10 L12,15 L17,10 M5,19 L19,19", CircleColor = new SolidColorBrush(Color.FromArgb(255, 14, 165, 233)), ActionKey = "videodl" },
                new StationTile { Label = "BBMWorld", SvgData = "M12,2 A10,10 0 1,0 12,22 A10,10 0 1,0 12,2 Z M2,12 L22,12", CircleColor = new SolidColorBrush(Color.FromArgb(255, 2, 132, 199)), ActionKey = "world" },
                new StationTile { Label = "FynzTube", SvgData = "M8,5 L19,12 L8,19 Z", CircleColor = new SolidColorBrush(Color.FromArgb(255, 220, 38, 38)), ActionKey = "tube" },
                new StationTile { Label = "Chatroom", SvgData = "M4,4 L20,4 L20,16 L8,16 L4,20 Z", CircleColor = new SolidColorBrush(Color.FromArgb(255, 3, 105, 161)), ActionKey = "chatroom" },
                new StationTile { Label = "Hiburan", SvgData = "M6,8 L18,8 A4,4 0 0,1 22,12 A4,4 0 0,1 18,16 L15,16 L12,14 L9,16 L6,16 A4,4 0 0,1 2,12 A4,4 0 0,1 6,8 Z", CircleColor = new SolidColorBrush(Color.FromArgb(255, 124, 58, 237)), ActionKey = "hiburan" },
                new StationTile { Label = "Reel", SvgData = "M4,5 L20,5 L20,19 L4,19 Z M4,9 L20,9 M9,12 L15,15 L9,18 Z", CircleColor = new SolidColorBrush(Color.FromArgb(255, 219, 39, 119)), ActionKey = "reel" },
                new StationTile { Label = "BBMSite", SvgData = "M12,2 A7,7 0 0,1 19,9 C19,14 12,22 12,22 C12,22 5,14 5,9 A7,7 0 0,1 12,2 Z", CircleColor = new SolidColorBrush(Color.FromArgb(255, 5, 150, 105)), ActionKey = "site" },
                new StationTile { Label = "BBMoment", SvgData = "M12,2 L15,9 L22,12 L15,15 L12,22 L9,15 L2,12 L9,9 Z", CircleColor = new SolidColorBrush(Color.FromArgb(255, 13, 148, 136)), ActionKey = "moment" },
                new StationTile { Label = "BBMnow", SvgData = "M4,12 A8,8 0 0,1 18,6 L20,4 L20,10 L14,10 L16,8 A6,6 0 0,0 6,12 Z", CircleColor = new SolidColorBrush(Color.FromArgb(255, 234, 88, 12)), ActionKey = "now" },
                new StationTile { Label = "BBMNews", SvgData = "M4,5 L20,5 L20,19 L4,19 Z M7,9 L17,9 M7,13 L17,13 M7,16 L13,16", CircleColor = new SolidColorBrush(Color.FromArgb(255, 15, 118, 110)), ActionKey = "news" },
                new StationTile { Label = "Live", SvgData = "M12,3 A3,3 0 0,1 15,6 L15,12 A3,3 0 0,1 9,12 L9,6 A3,3 0 0,1 12,3 Z M6,12 A6,6 0 0,0 18,12 M12,18 L12,21", CircleColor = new SolidColorBrush(Color.FromArgb(255, 225, 29, 72)), ActionKey = "live" },
                new StationTile { Label = "HD Foto", SvgData = "M3,5 L21,5 L21,19 L3,19 Z M6,16 L10,11 L13,15 L16,12 L19,16 Z", CircleColor = new SolidColorBrush(Color.FromArgb(255, 147, 51, 234)), ActionKey = "hd" },
                new StationTile { Label = "Keamanan", SvgData = "M7,10 L7,7 A5,5 0 0,1 17,7 L17,10 M5,10 L19,10 L19,20 L5,20 Z", CircleColor = new SolidColorBrush(Color.FromArgb(255, 2, 132, 199)), ActionKey = "security" },
                new StationTile { Label = "BBM Shop", SvgData = "M5,8 L19,8 L18,20 L6,20 Z M9,8 A3,3 0 0,1 15,8", CircleColor = new SolidColorBrush(Color.FromArgb(255, 3, 105, 161)), ActionKey = "shop" },
                new StationTile { Label = "Jadwal Sholat", SvgData = "M12,3 A8,8 0 1,0 20,16 A6,6 0 1,1 12,3 Z", CircleColor = new SolidColorBrush(Color.FromArgb(255, 5, 150, 105)), ActionKey = "sholat" },
                new StationTile { Label = "Kurs Uang", SvgData = "M12,2 A10,10 0 1,0 12,22 A10,10 0 1,0 12,2 Z M12,7 L12,17 M9,10 L15,10 M9,14 L15,14", CircleColor = new SolidColorBrush(Color.FromArgb(255, 217, 119, 6)), ActionKey = "kurs" },
                new StationTile { Label = "My Diary", SvgData = "M5,3 L19,3 L19,21 L5,21 Z M9,7 L15,7 M9,11 L15,11 M9,15 L13,15", CircleColor = new SolidColorBrush(Color.FromArgb(255, 99, 102, 241)), ActionKey = "diary" },
                new StationTile { Label = "Score Bola", SvgData = "M12,2 A10,10 0 1,0 12,22 A10,10 0 1,0 12,2 Z M12,7 L16,10 L14,15 L10,15 L8,10 Z", CircleColor = new SolidColorBrush(Color.FromArgb(255, 22, 163, 74)), ActionKey = "bola" },
                new StationTile { Label = "Sticker", SvgData = "M12,2 A10,10 0 1,0 12,22 A10,10 0 1,0 12,2 Z M8,14 C9,17 15,17 16,14", CircleColor = new SolidColorBrush(Color.FromArgb(255, 219, 39, 119)), ActionKey = "sticker" },
                new StationTile { Label = "Radio Digital", SvgData = "M3,8 L21,8 L21,20 L3,20 Z M6,8 L18,3", CircleColor = new SolidColorBrush(Color.FromArgb(255, 14, 165, 233)), ActionKey = "radio" },
                new StationTile { Label = "Kompas", SvgData = "M12,2 A10,10 0 1,0 12,22 A10,10 0 1,0 12,2 Z M12,6 L15,12 L12,18 L9,12 Z", CircleColor = new SolidColorBrush(Color.FromArgb(255, 3, 105, 161)), ActionKey = "kompas" }
            };
            StationGrid.ItemsSource = tiles;
        }

        private void StationGrid_SizeChanged(object sender, SizeChangedEventArgs e)
        {
            var panel = StationGrid.ItemsPanelRoot as ItemsWrapGrid;
            if (panel != null && e.NewSize.Width > 160)
            {
                panel.ItemWidth = Math.Floor((e.NewSize.Width - 8) / 4.0);
                panel.ItemHeight = 92;
            }
        }

        private async void StationGrid_ItemClick(object sender, ItemClickEventArgs e)
        {
            var tile = e.ClickedItem as StationTile;
            if (tile == null) return;
            if (tile.ActionKey == "security") { Frame.Navigate(typeof(RecoveryPage), SessionStore.Pin); return; }
            if (tile.ActionKey == "world" || tile.ActionKey == "now" || tile.ActionKey == "site")
            {
                await Launcher.LaunchUriAsync(new Uri("https://bbm.zauksk.my.id"));
                return;
            }
            await new ContentDialog
            {
                Title = tile.Label,
                Content = new TextBlock { Text = "Fitur " + tile.Label + " sedang disiapkan di klien Windows 10 Mobile.", TextWrapping = TextWrapping.Wrap },
                SecondaryButtonText = "Tutup"
            }.ShowAsync();
        }

        private static string GetStr(JsonObject o, string key, string def) =>
            (o != null && o.ContainsKey(key) && o[key].ValueType == JsonValueType.String) ? o.GetNamedString(key) : def;

        private static long GetLong(JsonObject o, string key, long def) =>
            (o != null && o.ContainsKey(key) && o[key].ValueType == JsonValueType.Number) ? (long)o.GetNamedNumber(key) : def;
    }
}
