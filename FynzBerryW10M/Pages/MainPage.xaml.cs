using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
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
        public MainPage()
        {
            this.InitializeComponent();
        }

        protected override async void OnNavigatedTo(NavigationEventArgs e)
        {
            base.OnNavigatedTo(e);
            HeaderSub.Text = SessionStore.Name + " • PIN: " + SessionStore.Pin;
            ProfileNameText.Text = SessionStore.Name;
            ProfilePinText.Text = "PIN: " + SessionStore.Pin;
            BioBox.Text = SessionStore.Bio;
            await RefreshAllAsync();
        }

        private async void RefreshBtn_Click(object sender, RoutedEventArgs e)
        {
            await RefreshAllAsync();
        }

        private async Task RefreshAllAsync()
        {
            await ProfileCache.LoadAllAsync();
            await Task.WhenAll(LoadChatsAsync(), LoadStoriesAsync(), LoadFeedAsync(), LoadContactsAsync());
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
            string myPin = SessionStore.Pin;
            string raw = await RestClient.GetAsync(FirebaseConfig.URL_CHAT_GROUP + "/chats.json");
            if (string.IsNullOrWhiteSpace(raw) || raw.Trim() == "null") return;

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
                    string lastMsg = GetStr(o, "lastMessage", "");
                    long ts = GetLong(o, "lastTimestamp", GetLong(o, "timestamp", 0));
                    string peerPin = "";
                    string avatarUrl = GetStr(o, "photoUrl", "");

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

            ChatsList.ItemsSource = list.OrderByDescending(x => x.Timestamp).ToList();
        }

        private async Task LoadStoriesAsync()
        {
            string raw = await RestClient.GetAsync(FirebaseConfig.URL_STATUS + "/stories.json");
            if (string.IsNullOrWhiteSpace(raw) || raw.Trim() == "null") return;

            var list = new List<JsonObject>();
            try
            {
                var root = JsonObject.Parse(raw);
                long cutoff = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() - (24L * 60L * 60L * 1000L);
                foreach (var kv in root)
                {
                    if (kv.Value.ValueType != JsonValueType.Object) continue;
                    var o = kv.Value.GetObject();
                    long ts = GetLong(o, "timestamp", 0);
                    if (ts >= cutoff || list.Count < 8) list.Add(o);
                }

                list = list.OrderByDescending(o => GetLong(o, "timestamp", 0)).ToList();

                var grouped = new Dictionary<string, List<JsonObject>>(StringComparer.OrdinalIgnoreCase);
                foreach (var st in list)
                {
                    string aPin = GetStr(st, "authorPin", GetStr(st, "authorName", "USER")).Trim().ToUpperInvariant();
                    if (!grouped.ContainsKey(aPin)) grouped[aPin] = new List<JsonObject>();
                    grouped[aPin].Add(st);
                }

                var cards = new List<StoryItem>();
                foreach (var entry in grouped.Take(20))
                {
                    var latest = entry.Value[0];
                    var prof = ProfileCache.Get(entry.Key);
                    string author = GetStr(latest, "authorName", prof != null ? prof.Name : entry.Key);
                    string rawCap = GetStr(latest, "caption", GetStr(latest, "content", GetStr(latest, "text", "")));
                    Brush bgBrush = new SolidColorBrush(Color.FromArgb(255, 124, 58, 237));
                    if (rawCap.StartsWith("[BG:") && rawCap.IndexOf(']') > 4)
                    {
                        string hex = rawCap.Substring(4, rawCap.IndexOf(']') - 4).Trim();
                        bgBrush = MediaHelper.ParseHexBrush(hex, Color.FromArgb(255, 124, 58, 237));
                        rawCap = rawCap.Substring(rawCap.IndexOf(']') + 1).Trim();
                    }
                    var pm = MediaHelper.Parse(latest, rawCap);
                    string displayTitle = entry.Value.Count > 1 ? author + " (" + entry.Value.Count + ")" : author;
                    cards.Add(new StoryItem
                    {
                        AuthorPin = entry.Key,
                        AuthorName = author,
                        DisplayTitle = displayTitle,
                        Caption = string.IsNullOrEmpty(pm.CleanText) ? "Story" : pm.CleanText,
                        MediaUrl = pm.ImageUrl,
                        VideoUrl = pm.VideoUrl,
                        Count = entry.Value.Count,
                        CardBackground = bgBrush,
                        PreviewImage = MediaHelper.ToImageSource(pm.ImageUrl)
                    });
                }

                StoriesList.ItemsSource = cards;
            }
            catch { }
        }

        private async Task LoadFeedAsync()
        {
            string raw = await RestClient.GetAsync(FirebaseConfig.URL_STATUS + "/feeds.json");
            if (string.IsNullOrWhiteSpace(raw) || raw.Trim() == "null") return;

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
                        AvatarSource = MediaHelper.ToImageSource(avUrl),
                        MediaSource = MediaHelper.ToImageSource(pm.ImageUrl),
                        Likes = likes,
                        Comments = comments,
                        Timestamp = GetLong(o, "timestamp", 0)
                    });
                }
            }
            catch { }

            FeedList.ItemsSource = list.OrderByDescending(x => x.Timestamp).Take(40).ToList();
        }

        private async Task LoadContactsAsync()
        {
            string raw = await RestClient.GetAsync(FirebaseConfig.URL_USER_CONTACT + "/contacts/" + FirebaseConfig.EncodePath(SessionStore.Pin) + ".json");
            if (string.IsNullOrWhiteSpace(raw) || raw.Trim() == "null") return;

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
                        string ca = GetStr(o, "photoUrl", "");
                        if (string.IsNullOrEmpty(avatar)) avatar = ca;
                        string cs = GetStr(o, "status", "");
                        if (!string.IsNullOrEmpty(cs)) st = cs;
                    }

                    list.Add(new ContactItem
                    {
                        Pin = pin,
                        Name = name,
                        Status = st,
                        AvatarSource = MediaHelper.ToImageSource(avatar)
                    });
                }
            }
            catch { }

            ContactsGrid.ItemsSource = list.OrderBy(x => x.Name).ToList();
        }

        private async void StoryCard_Click(object sender, RoutedEventArgs e)
        {
            var btn = sender as Button;
            var story = btn?.Tag as StoryItem;
            if (story == null) return;

            var panel = new StackPanel();
            if (story.PreviewImage != null)
            {
                panel.Children.Add(new Image { Source = story.PreviewImage, Stretch = Stretch.Uniform, MaxHeight = 340, Margin = new Thickness(0, 0, 0, 10) });
            }
            panel.Children.Add(new TextBlock { Text = story.Caption, TextWrapping = TextWrapping.Wrap, Foreground = new SolidColorBrush(Colors.White) });

            var dlg = new ContentDialog
            {
                Title = story.AuthorName,
                Content = panel,
                SecondaryButtonText = "Tutup"
            };
            if (!string.IsNullOrEmpty(story.VideoUrl))
            {
                dlg.PrimaryButtonText = "Putar Video";
                dlg.PrimaryButtonClick += async (s, args) => await Launcher.LaunchUriAsync(new Uri(story.VideoUrl));
            }
            await dlg.ShowAsync();
        }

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
            Frame.Navigate(typeof(ChatPage), item.ChatId + "|" + item.Title);
        }

        private void ContactsGrid_ItemClick(object sender, ItemClickEventArgs e)
        {
            var item = e.ClickedItem as ContactItem;
            if (item == null) return;
            string cid = FirebaseConfig.MakeDmChatId(SessionStore.Pin, item.Pin);
            Frame.Navigate(typeof(ChatPage), cid + "|" + item.Name);
        }

        private void StartDmBtn_Click(object sender, RoutedEventArgs e)
        {
            string target = (AddPinBox.Text ?? "").Trim().ToUpperInvariant();
            if (target.Length < 4) return;
            string cid = FirebaseConfig.MakeDmChatId(SessionStore.Pin, target);
            Frame.Navigate(typeof(ChatPage), cid + "|" + target);
        }

        private async void SaveBioBtn_Click(object sender, RoutedEventArgs e)
        {
            string bio = (BioBox.Text ?? "").Trim();
            var obj = new JsonObject();
            obj.SetNamedValue("bio", JsonValue.CreateStringValue(bio));
            bool ok = await RestClient.PatchAsync(FirebaseConfig.URL_PROFILE + "/profiles/" + FirebaseConfig.EncodePath(SessionStore.Pin) + ".json", obj.Stringify());
            if (ok)
            {
                SessionStore.Bio = bio;
                ProfileStatusText.Text = "Bio tersimpan.";
            }
            else
            {
                ProfileStatusText.Text = "Gagal menyimpan bio.";
            }
        }

        private void LogoutBtn_Click(object sender, RoutedEventArgs e)
        {
            SessionStore.Clear();
            Frame.Navigate(typeof(LoginPage));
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
