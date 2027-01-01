using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Windows.Data.Json;
using Windows.UI.Xaml;
using Windows.UI.Xaml.Controls;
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
            await Task.WhenAll(LoadChatsAsync(), LoadFeedAsync(), LoadContactsAsync());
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
                    bool belongs = isGroup && cid.Contains(myPin) || (!isGroup && cid.ToUpperInvariant().Contains(myPin));

                    if (!belongs && o.ContainsKey("members") && o["members"].ValueType == JsonValueType.Object)
                        belongs = o.GetNamedObject("members").ContainsKey(myPin);
                    if (!belongs && o.ContainsKey("participants") && o["participants"].ValueType == JsonValueType.Object)
                        belongs = o.GetNamedObject("participants").ContainsKey(myPin);

                    if (!belongs) continue;

                    string title = GetStr(o, "title", GetStr(o, "name", cid));
                    string lastMsg = GetStr(o, "lastMessage", "");
                    long ts = GetLong(o, "lastTimestamp", GetLong(o, "timestamp", 0));

                    string peerPin = "";
                    if (!isGroup)
                    {
                        var parts = cid.Split('_');
                        if (parts.Length >= 3)
                            peerPin = parts[1].Equals(myPin, StringComparison.OrdinalIgnoreCase) ? parts[2] : parts[1];
                        if (string.IsNullOrWhiteSpace(title) || title == cid)
                            title = peerPin;
                    }

                    list.Add(new ChatItem
                    {
                        ChatId = cid,
                        Title = title,
                        LastMessage = lastMsg,
                        PeerPin = peerPin,
                        IsGroup = isGroup,
                        Timestamp = ts
                    });
                }
            }
            catch { }

            ChatsList.ItemsSource = list.OrderByDescending(x => x.Timestamp).ToList();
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
                    list.Add(new FeedItem
                    {
                        Id = kv.Key,
                        AuthorName = GetStr(o, "authorName", GetStr(o, "name", GetStr(o, "authorPin", "User"))),
                        AuthorPin = GetStr(o, "authorPin", GetStr(o, "pin", "")),
                        Text = GetStr(o, "text", GetStr(o, "caption", "")),
                        Likes = (int)GetLong(o, "likes", 0),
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
                    string name = pin;
                    string st = "";
                    if (kv.Value.ValueType == JsonValueType.Object)
                    {
                        var o = kv.Value.GetObject();
                        name = GetStr(o, "name", GetStr(o, "displayName", pin));
                        st = GetStr(o, "status", "");
                    }
                    list.Add(new ContactItem { Pin = pin, Name = name, Status = st });
                }
            }
            catch { }

            ContactsList.ItemsSource = list.OrderBy(x => x.Name).ToList();
        }

        private void ChatsList_ItemClick(object sender, ItemClickEventArgs e)
        {
            var item = e.ClickedItem as ChatItem;
            if (item == null) return;
            Frame.Navigate(typeof(ChatPage), item.ChatId + "|" + item.Title);
        }

        private void ContactsList_ItemClick(object sender, ItemClickEventArgs e)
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
