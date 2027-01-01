using System;
using Windows.Data.Xml.Dom;
using Windows.UI.Notifications;

namespace FynzBerryW10M.Services
{
    public static class NotificationHelper
    {
        private static string EscapeXml(string s)
        {
            if (string.IsNullOrEmpty(s)) return "";
            return s.Replace("&", "&amp;")
                    .Replace("<", "&lt;")
                    .Replace(">", "&gt;")
                    .Replace("\"", "&quot;")
                    .Replace("'", "&apos;");
        }

        public static void ShowToast(string title, string message)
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
                ShowToast("PING!!! dari " + senderName, "Ketuk untuk membalas segera!");
            else
                ShowToast(senderName, text);
        }

        public static void ShowCallNotif(string callerName, string callType)
        {
            string label = (callType ?? "").ToLowerInvariant().Contains("video") ? "Panggilan Video Masuk" : "Panggilan Suara Masuk";
            ShowToast(label, "Dari " + callerName);
        }
    }
}
