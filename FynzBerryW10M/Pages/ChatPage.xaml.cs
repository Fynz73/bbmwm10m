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
        private string _lastSignature = "";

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

        protected override void OnNavigatedFrom(NavigationEventArgs e)
        {
            if (_pollTimer != null) { _pollTimer.Stop(); _pollTimer = null; }
            base.OnNavigatedFrom(e);
        }

        private void MessageBox_TextChanged(object sender, TextChangedEventArgs e)
        {
            bool hasText = !string.IsNullOrWhiteSpace(MessageBox.Text);
            SendOrVnBtn.Content = hasText ? "➤" : "🎤";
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
            var dlg = new ContentDialog
            {
                Title = label,
                Content = new TextBlock { Text = "Pengiriman " + label + " akan ditambahkan pada update berikutnya. Polling, Emoji, Foto/Video baca, dan PING sudah aktif.", TextWrapping = TextWrapping.Wrap },
                SecondaryButtonText = "Tutup"
            };
            await dlg.ShowAsync();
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
            panel.Children.Add(qBox);
            panel.Children.Add(o1);
            panel.Children.Add(o2);
            panel.Children.Add(o3);
            panel.Children.Add(o4);
            panel.Children.Add(multiCheck);

            var dlg = new ContentDialog
            {
                Title = "Pol Baru",
                Content = panel,
                PrimaryButtonText = "Buat",
                SecondaryButtonText = "Batal"
            };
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
                payload.SetNamedValue("text", JsonValue.CreateStringValue("📊 Polling: " + q));
                payload.SetNamedValue("type", JsonValue.CreateStringValue("poll"));
                payload.SetNamedValue("poll", pollObj);
                payload.SetNamedValue("timestamp", JsonValue.CreateNumberValue(now));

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
            if (!string.IsNullOrWhiteSpace(MessageBox.Text))
            {
                await SendTextAsync(MessageBox.Text);
            }
            else
            {
                var dlg = new ContentDialog
                {
                    Title = "Pesan Suara (VN)",
                    Content = new TextBlock { Text = "Perekaman VN langsung di W10M sedang disiapkan. Ketik teks untuk mengirim pesan.", TextWrapping = TextWrapping.Wrap },
                    SecondaryButtonText = "Tutup"
                };
                await dlg.ShowAsync();
            }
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
                        string rawText = GetStr(o, "text", GetStr(o, "message", ""));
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
                            ImageSource = MediaHelper.ToImageSource(pm.ImageUrl),
                            Timestamp = ts,
                            IsMine = senderPin.Equals(myPin, StringComparison.OrdinalIgnoreCase)
                        };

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
                    var ordered = sorted.Skip(Math.Max(0, sorted.Count - 80)).ToList();
                    _messages.Clear();
                    foreach (var m in ordered) _messages.Add(m);
                    ScrollToBottom();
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
            _lastSignature = "";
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
