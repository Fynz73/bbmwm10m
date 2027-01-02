using Windows.Media.Playback;
using Windows.Media.Core;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Windows.Data.Json;
using Windows.Data.Xml.Dom;
using Windows.System.Threading;
using Windows.UI.Notifications;

namespace FynzBerryW10M.Services
{
    public static class NotificationHelper
    {
        public static string ActiveChatId { get; set; } = "";
        public static long LastNotifChatTs { get; set; } = 0;

        private static readonly object _lock = new object();
        private static readonly Dictionary<string, long> _selfSentTs = new Dictionary<string, long>(StringComparer.OrdinalIgnoreCase);
        private static readonly HashSet<string> _notifiedCallIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        private static readonly Dictionary<string, long> _lastReadTs = new Dictionary<string, long>(StringComparer.OrdinalIgnoreCase);
        private static readonly HashSet<string> _unreadChatIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        private static ThreadPoolTimer _bgTimer;
        private static bool _bgBusy;
        private static MediaPlayer _soundPlayer;

        public static void UpdateStartTileBadge(int count)
        {
            try
            {
                var updater = BadgeUpdateManager.CreateBadgeUpdaterForApplication();
                if (count <= 0)
                {
                    updater.Clear();
                    return;
                }
                string xml = "<badge value='" + count + "'/>";
                var doc = new XmlDocument();
                doc.LoadXml(xml);
                updater.Update(new BadgeNotification(doc));
            }
            catch { }
        }

        public static void MarkChatRead(string chatId, long ts)
        {
            if (string.IsNullOrEmpty(chatId)) return;
            int unreadCount;
            lock (_lock)
            {
                _lastReadTs[chatId] = ts;
                _unreadChatIds.Remove(chatId);
                unreadCount = _unreadChatIds.Count;
            }
            UpdateStartTileBadge(unreadCount);
        }

        public static void RecordUnreadChat(string chatId, long msgTs, string senderPin)
        {
            if (string.IsNullOrEmpty(chatId)) return;
            string myPin = SessionStore.Pin ?? "";
            if (!string.IsNullOrEmpty(senderPin) && senderPin.Equals(myPin, StringComparison.OrdinalIgnoreCase)) return;
            if (!string.IsNullOrEmpty(ActiveChatId) && ActiveChatId.Equals(chatId, StringComparison.OrdinalIgnoreCase)) return;
            if (IsSelfSent(chatId, msgTs)) return;
            int unreadCount;
            lock (_lock)
            {
                if (_lastReadTs.TryGetValue(chatId, out long readTs) && msgTs <= readTs) return;
                _unreadChatIds.Add(chatId);
                unreadCount = _unreadChatIds.Count;
            }
            UpdateStartTileBadge(unreadCount);
        }

        public static void MarkSelfSent(string chatId, long timestamp)
        {
            if (string.IsNullOrEmpty(chatId)) return;
            lock (_lock)
            {
                _selfSentTs[chatId] = timestamp;
                if (timestamp > LastNotifChatTs) LastNotifChatTs = timestamp;
            }
        }

        public static bool IsSelfSent(string chatId, long timestamp)
        {
            if (string.IsNullOrEmpty(chatId)) return false;
            lock (_lock)
            {
                if (_selfSentTs.TryGetValue(chatId, out long sentTs))
                {
                    if (Math.Abs(timestamp - sentTs) <= 15000 || timestamp <= sentTs)
                        return true;
                }
            }
            return false;
        }

        public static bool ShouldSuppressChatNotification(string chatId, string lastSenderPin, long timestamp)
        {
            string myPin = SessionStore.Pin ?? "";
            if (!string.IsNullOrEmpty(ActiveChatId) && ActiveChatId.Equals(chatId, StringComparison.OrdinalIgnoreCase))
                return true;
            if (!string.IsNullOrEmpty(lastSenderPin) && lastSenderPin.Equals(myPin, StringComparison.OrdinalIgnoreCase))
                return true;
            if (IsSelfSent(chatId, timestamp))
                return true;
            return false;
        }

        public static async Task<bool> IsLatestMessageFromMeAsync(string chatId)
        {
            try
            {
                string myPin = SessionStore.Pin ?? "";
                if (string.IsNullOrEmpty(chatId) || string.IsNullOrEmpty(myPin)) return false;
                string url = FirebaseConfig.MessagesBaseUrl(chatId) + ".json?orderBy=\"%24key\"&limitToLast=1";
                string raw = await RestClient.GetAsync(url);
                if (string.IsNullOrWhiteSpace(raw) || raw.Trim() == "null") return false;
                var obj = JsonObject.Parse(raw);
                foreach (var kv in obj)
                {
                    if (kv.Value.ValueType != JsonValueType.Object) continue;
                    var msg = kv.Value.GetObject();
                    string sp = GetStr(msg, "senderPin", GetStr(msg, "sender", GetStr(msg, "fromPin", "")));
                    if (!string.IsNullOrEmpty(sp) && sp.Equals(myPin, StringComparison.OrdinalIgnoreCase))
                        return true;
                }
            }
            catch { }
            return false;
        }

        public static void StartBackgroundPoll()
        {
            try
            {
                if (_bgTimer != null) return;
                _bgTimer = ThreadPoolTimer.CreatePeriodicTimer(async (t) =>
                {
                    await PollBackgroundOnceAsync();
                }, TimeSpan.FromSeconds(8));
            }
            catch { }
        }

        public static void StopBackgroundPoll()
        {
            try
            {
                if (_bgTimer != null)
                {
                    _bgTimer.Cancel();
                    _bgTimer = null;
                }
            }
            catch { }
        }

        private static async Task PollBackgroundOnceAsync()
        {
            if (_bgBusy || !SessionStore.IsLoggedIn()) return;
            _bgBusy = true;
            try
            {
                string myPin = SessionStore.Pin;

                // Check incoming calls
                string callsRaw = await RestClient.GetAsync(FirebaseConfig.URL_MAIN + "/calls.json");
                if (!string.IsNullOrWhiteSpace(callsRaw) && callsRaw.Trim() != "null")
                {
                    var callsObj = JsonObject.Parse(callsRaw);
                    foreach (var kv in callsObj)
                    {
                        if (kv.Value.ValueType != JsonValueType.Object) continue;
                        var o = kv.Value.GetObject();
                        string toPin = GetStr(o, "calleePin", GetStr(o, "toPin", "")).ToUpperInvariant();
                        string status = GetStr(o, "status", "").ToLowerInvariant();
                        if (toPin == myPin && (status == "ringing" || status == "calling"))
                        {
                            bool shouldNotify;
                            lock (_lock) { shouldNotify = _notifiedCallIds.Add(kv.Key); }
                            if (shouldNotify)
                            {
                                string callerName = GetStr(o, "callerName", GetStr(o, "callerPin", "Teman"));
                                string callType = GetStr(o, "type", "voice");
                                ShowCallNotif(callerName, callType);
                            }
                        }
                    }
                }

                // Check incoming chats
                string chatsRaw = await RestClient.GetAsync(FirebaseConfig.URL_CHAT_GROUP + "/chats.json");
                if (!string.IsNullOrWhiteSpace(chatsRaw) && chatsRaw.Trim() != "null")
                {
                    var root = JsonObject.Parse(chatsRaw);
                    string topId = "";
                    string topTitle = "";
                    string topMsg = "";
                    string topSender = "";
                    long topTs = 0;

                    foreach (var kv in root)
                    {
                        if (kv.Value.ValueType != JsonValueType.Object) continue;
                        var o = kv.Value.GetObject();
                        string cid = kv.Key;
                        bool belongs = cid.ToUpperInvariant().Contains(myPin);
                        if (!belongs && o.ContainsKey("members") && o["members"].ValueType == JsonValueType.Object)
                            belongs = o.GetNamedObject("members").ContainsKey(myPin);
                        if (!belongs && o.ContainsKey("participants") && o["participants"].ValueType == JsonValueType.Object)
                            belongs = o.GetNamedObject("participants").ContainsKey(myPin);
                        if (!belongs) continue;

                        long ts = GetLong(o, "lastTimestamp", GetLong(o, "timestamp", 0));
                        if (ts > topTs)
                        {
                            topTs = ts;
                            topId = cid;
                            topTitle = GetStr(o, "title", GetStr(o, "name", cid));
                            topMsg = MediaHelper.StripRawMediaLinks(GetStr(o, "lastMessage", ""));
                            topSender = GetStr(o, "lastSenderPin", GetStr(o, "senderPin", GetStr(o, "fromPin", "")));
                        }
                    }

                    if (!string.IsNullOrEmpty(topId) && LastNotifChatTs > 0 && topTs > LastNotifChatTs)
                    {
                        bool suppress = ShouldSuppressChatNotification(topId, topSender, topTs);
                        if (!suppress && string.IsNullOrEmpty(topSender))
                        {
                            suppress = await IsLatestMessageFromMeAsync(topId);
                        }
                        if (!suppress)
                        {
                            RecordUnreadChat(topId, topTs, topSender);
                            ShowMessageNotif(topTitle, topMsg);
                        }
                    }
                    if (topTs > LastNotifChatTs) LastNotifChatTs = topTs;
                }
            }
            catch { }
            finally { _bgBusy = false; }
        }

        private static string GetStr(JsonObject o, string k, string fallback = "")
        {
            if (o != null && o.ContainsKey(k) && o[k].ValueType == JsonValueType.String)
                return o.GetNamedString(k);
            return fallback;
        }

        private static long GetLong(JsonObject o, string k, long fallback = 0)
        {
            if (o != null && o.ContainsKey(k) && o[k].ValueType == JsonValueType.Number)
                return (long)o.GetNamedNumber(k);
            return fallback;
        }

        private static string EscapeXml(string s)
        {
            if (string.IsNullOrEmpty(s)) return "";
            return s.Replace("&", "&amp;")
                    .Replace("<", "&lt;")
                    .Replace(">", "&gt;")
                    .Replace("\"", "&quot;")
                    .Replace("'", "&apos;");
        }

        public static void PlayCustomSound(string relAssetPath)
        {
            try
            {
                string url = RemoteAssetHelper.ResolveUrl(relAssetPath);
                if (string.IsNullOrWhiteSpace(url)) return;
                if (_soundPlayer == null)
                    _soundPlayer = new MediaPlayer();
                _soundPlayer.Pause();
                _soundPlayer.Source = MediaSource.CreateFromUri(new Uri(url));
                _soundPlayer.Play();
            }
            catch { }
        }

        public static void ShowToast(string title, string message, bool silent = false)
        {
            try
            {
                string t = EscapeXml(title ?? "FynzBerry BBM");
                string m = EscapeXml(message ?? "");
                string xml =
                    "<toast>" +
                    "  <visual>" +
                    "    <binding template='ToastGeneric'>" +
                    "      <text>" + t + "</text>" +
                    "      <text>" + m + "</text>" +
                    "    </binding>" +
                    "  </visual>" +
                    (silent ? "  <audio silent=\'true\'/>" : "") +
                    "</toast>";
                var doc = new XmlDocument();
                doc.LoadXml(xml);
                var toast = new ToastNotification(doc)
                {
                    ExpirationTime = DateTimeOffset.UtcNow.AddMinutes(5)
                };
                ToastNotificationManager.CreateToastNotifier().Show(toast);
            }
            catch { }
        }

        public static void ShowMessageNotif(string senderName, string text)
        {
            if ((text ?? "").Trim().ToUpperInvariant().StartsWith("PING"))
            {
                PlayCustomSound("sound/ping.mp3");
                ShowToast("PING!!! dari " + senderName, "Ketuk untuk membalas segera!", true);
            }
            else
            {
                PlayCustomSound("sound/notif.mp3");
                ShowToast(senderName, text, true);
            }
        }

        public static void ShowCallNotif(string callerName, string callType)
        {
            string label = (callType ?? "").ToLowerInvariant().Contains("video") ? "Panggilan Video Masuk" : "Panggilan Suara Masuk";
            PlayCustomSound("sound/ping.mp3");
            ShowToast(label, "Dari " + callerName, true);
        }
    }
}
