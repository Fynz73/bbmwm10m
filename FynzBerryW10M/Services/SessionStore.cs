using Windows.Storage;

namespace FynzBerryW10M.Services
{
    public static class SessionStore
    {
        private static ApplicationDataContainer Settings => ApplicationData.Current.LocalSettings;

        public static string Pin
        {
            get => (Settings.Values["pin"] as string) ?? "";
            set => Settings.Values["pin"] = (value ?? "").Trim().ToUpperInvariant();
        }

        public static string Name
        {
            get => (Settings.Values["name"] as string) ?? Pin;
            set => Settings.Values["name"] = value ?? "";
        }

        public static string Bio
        {
            get => (Settings.Values["bio"] as string) ?? "";
            set => Settings.Values["bio"] = value ?? "";
        }

        public static string Status
        {
            get => (Settings.Values["status"] as string) ?? "Ada";
            set => Settings.Values["status"] = value ?? "Ada";
        }

        public static bool IsLoggedIn() => !string.IsNullOrWhiteSpace(Pin);

        public static void Clear()
        {
            Settings.Values.Remove("pin");
            Settings.Values.Remove("name");
            Settings.Values.Remove("bio");
            Settings.Values.Remove("status");
        }
    }
}
