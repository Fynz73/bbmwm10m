using System;

namespace FynzBerryW10M.Services
{
    public static class FirebaseConfig
    {
        public const string URL_USER_CONTACT = "https://fynz-user-contac-default-rtdb.asia-southeast1.firebasedatabase.app";
        public const string URL_STATUS       = "https://fynz-status-default-rtdb.asia-southeast1.firebasedatabase.app";
        public const string URL_CHAT_GROUP   = "https://fynz-chat-grub-default-rtdb.asia-southeast1.firebasedatabase.app";
        public const string URL_PROFILE      = "https://fynz-profile-default-rtdb.asia-southeast1.firebasedatabase.app";
        public const string URL_STORE        = "https://fynzberry-store-default-rtdb.asia-southeast1.firebasedatabase.app";
        public const string URL_MAIN         = "https://fynzberry-default-rtdb.asia-southeast1.firebasedatabase.app";
        public const string URL_CHAT1        = "https://fynzberry-chat1-default-rtdb.asia-southeast1.firebasedatabase.app";
        public const string URL_AVATAR       = "https://fynz-avatar-default-rtdb.asia-southeast1.firebasedatabase.app";
        public const string URL_COMMUNITY    = "https://fir-bbm-fynz-default-rtdb.asia-southeast1.firebasedatabase.app";
        public const string URL_DATA_FILE    = "https://fynzberry-data-file-default-rtdb.asia-southeast1.firebasedatabase.app";
        public const string URL_CHAT_BOT     = "https://fynz-chat-bot-default-rtdb.asia-southeast1.firebasedatabase.app";

        public const string DEV_PIN = "FYNZDEVV";

        public static bool IsDirectChat(string chatId)
        {
            return !string.IsNullOrEmpty(chatId) && chatId.Trim().ToLowerInvariant().StartsWith("dm_");
        }

        public static string MessagesBaseUrl(string chatId)
        {
            if (IsDirectChat(chatId))
                return URL_CHAT1 + "/messages/" + EncodePath(chatId);
            return URL_CHAT_GROUP + "/messages/" + EncodePath(chatId);
        }

        public static string MakeDmChatId(string pinA, string pinB)
        {
            string a = (pinA ?? "").Trim().ToUpperInvariant();
            string b = (pinB ?? "").Trim().ToUpperInvariant();
            return string.CompareOrdinal(a, b) <= 0 ? "dm_" + a + "_" + b : "dm_" + b + "_" + a;
        }

        public static string EncodePath(string s)
        {
            if (string.IsNullOrEmpty(s)) return "";
            return Uri.EscapeDataString(s);
        }
    }
}
