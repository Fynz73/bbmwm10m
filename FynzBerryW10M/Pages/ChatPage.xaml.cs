using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using Windows.Data.Json;
using Windows.System;
using Windows.UI.Xaml;
using Windows.UI.Xaml.Controls;
using Windows.UI.Xaml.Input;
using Windows.UI.Xaml.Navigation;
using FynzBerryW10M.Models;
using FynzBerryW10M.Services;

namespace FynzBerryW10M.Pages
{
    public sealed partial class ChatPage : Page
    {
        private string _chatId = "";
        private string _title = "";
        private readonly ObservableCollection<MessageItem> _messages = new ObservableCollection<MessageItem>();
        private DispatcherTimer _pollTimer;
        private bool _isLoading = false;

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

            ChatTitleText.Text = _title;
            ChatIdText.Text = FirebaseConfig.IsDirectChat(_chatId) ? "Obrolan Pribadi" : "Grup";

            await LoadMessagesAsync();

            _pollTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(2500) };
            _pollTimer.Tick += async (s, args) => await LoadMessagesAsync();
            _pollTimer.Start();
        }

        protected override void OnNavigatedFrom(NavigationEventArgs e)
        {
            if (_pollTimer != null)
            {
                _pollTimer.Stop();
                _pollTimer = null;
            }
            base.OnNavigatedFrom(e);
        }

        private async Task LoadMessagesAsync()
        {
            if (_isLoading || string.IsNullOrWhiteSpace(_chatId)) return;
            _isLoading = true;
            try
            {
                string url = FirebaseConfig.MessagesBaseUrl(_chatId) + ".json";
                string raw = await RestClient.GetAsync(url);
                if (!string.IsNullOrWhiteSpace(raw) && raw.Trim() != "null")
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
                        string rawText = GetStr(o, "text", GetStr(o, "message", ""));
                        var pm = MediaHelper.Parse(o, rawText);
                        long ts = GetLong(o, "timestamp", 0);

                        parsed.Add(new MessageItem
                        {
                            Id = kv.Key,
                            SenderPin = senderPin,
                            SenderName = senderName,
                            Text = pm.CleanText,
                            ImageUrl = pm.ImageUrl,
                            VideoUrl = pm.VideoUrl,
                            ImageSource = MediaHelper.ToImageSource(pm.ImageUrl),
                            Timestamp = ts,
                            IsMine = senderPin.Equals(myPin, StringComparison.OrdinalIgnoreCase)
                        });
                    }

                    var sorted = parsed.OrderBy(m => m.Timestamp).ToList();
                    var ordered = sorted.Skip(Math.Max(0, sorted.Count - 80)).ToList();
                    if (ordered.Count != _messages.Count || (ordered.Count > 0 && _messages.Count > 0 && ordered.Last().Id != _messages.Last().Id))
                    {
                        _messages.Clear();
                        foreach (var m in ordered) _messages.Add(m);
                        ScrollToBottom();
                    }
                }
            }
            catch { }
            finally { _isLoading = false; }
        }

        private async void OpenVideoBtn_Click(object sender, RoutedEventArgs e)
        {
            var url = (sender as Button)?.Tag as string;
            if (!string.IsNullOrWhiteSpace(url))
            {
                try { await Launcher.LaunchUriAsync(new Uri(url)); } catch { }
            }
        }

        private async void SendBtn_Click(object sender, RoutedEventArgs e) => await SendTextAsync(MessageBox.Text);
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

            MessageBox.Text = "";
            long now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();

            _messages.Add(new MessageItem
            {
                Id = "local_" + now,
                SenderPin = SessionStore.Pin,
                SenderName = SessionStore.Name,
                Text = text,
                Timestamp = now,
                IsMine = true
            });
            ScrollToBottom();

            var payload = new JsonObject();
            payload.SetNamedValue("senderPin", JsonValue.CreateStringValue(SessionStore.Pin));
            payload.SetNamedValue("senderName", JsonValue.CreateStringValue(SessionStore.Name));
            payload.SetNamedValue("text", JsonValue.CreateStringValue(text));
            payload.SetNamedValue("timestamp", JsonValue.CreateNumberValue(now));
            payload.SetNamedValue("type", JsonValue.CreateStringValue(text.ToUpperInvariant().StartsWith("PING") ? "ping" : "text"));

            await RestClient.PostAsync(FirebaseConfig.MessagesBaseUrl(_chatId) + ".json", payload.Stringify());

            var chatPatch = new JsonObject();
            chatPatch.SetNamedValue("lastMessage", JsonValue.CreateStringValue(text));
            chatPatch.SetNamedValue("lastTimestamp", JsonValue.CreateNumberValue(now));
            await RestClient.PatchAsync(FirebaseConfig.URL_CHAT_GROUP + "/chats/" + FirebaseConfig.EncodePath(_chatId) + ".json", chatPatch.Stringify());
        }

        private void ScrollToBottom()
        {
            if (_messages.Count > 0)
                MessagesList.ScrollIntoView(_messages[_messages.Count - 1]);
        }

        private void BackBtn_Click(object sender, RoutedEventArgs e)
        {
            if (Frame.CanGoBack) Frame.GoBack();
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
