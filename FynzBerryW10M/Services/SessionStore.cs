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

        public static bool AutoPlayFeedVideo
        {
            get
            {
                if (Settings.Values.ContainsKey("autoplay_feed_video"))
                    return (bool)Settings.Values["autoplay_feed_video"];
                return true;
            }
            set => Settings.Values["autoplay_feed_video"] = value;
        }

        public static bool AutoPlayStoryVideo
        {
            get
            {
                if (Settings.Values.ContainsKey("autoplay_story_video"))
                    return (bool)Settings.Values["autoplay_story_video"];
                return true;
            }
            set => Settings.Values["autoplay_story_video"] = value;
        }

        // --- BBM Shop synced state ---
        public static int Coins
        {
            get => Settings.Values.ContainsKey("coins") ? (int)Settings.Values["coins"] : 0;
            set => Settings.Values["coins"] = value;
        }

        public static long LastCoinClaimAt
        {
            get => Settings.Values.ContainsKey("lastCoinClaimAt") ? (long)Settings.Values["lastCoinClaimAt"] : 0L;
            set => Settings.Values["lastCoinClaimAt"] = value;
        }

        public static bool CoinClaimedOnce
        {
            get => Settings.Values.ContainsKey("coinClaimedOnce") && (bool)Settings.Values["coinClaimedOnce"];
            set => Settings.Values["coinClaimedOnce"] = value;
        }

        public static int CoinClaimedAmount
        {
            get => Settings.Values.ContainsKey("coinClaimedAmount") ? (int)Settings.Values["coinClaimedAmount"] : 0;
            set => Settings.Values["coinClaimedAmount"] = value;
        }

        public static string OwnedThemes
        {
            get => (Settings.Values["ownedThemes"] as string) ?? "Default";
            set => Settings.Values["ownedThemes"] = string.IsNullOrWhiteSpace(value) ? "Default" : value;
        }

        public static string OwnedBubbles
        {
            get => (Settings.Values["ownedBubbles"] as string) ?? "Default";
            set => Settings.Values["ownedBubbles"] = string.IsNullOrWhiteSpace(value) ? "Default" : value;
        }

        public static string OwnedBadges
        {
            get => (Settings.Values["ownedBadges"] as string) ?? "";
            set => Settings.Values["ownedBadges"] = value ?? "";
        }

        public static string SelectedTheme
        {
            get => (Settings.Values["selectedTheme"] as string) ?? "Default";
            set => Settings.Values["selectedTheme"] = string.IsNullOrWhiteSpace(value) ? "Default" : value;
        }

        public static string SelectedBubble
        {
            get => (Settings.Values["selectedBubble"] as string) ?? "Default";
            set => Settings.Values["selectedBubble"] = string.IsNullOrWhiteSpace(value) ? "Default" : value;
        }

        public static string BadgeType
        {
            get => (Settings.Values["badgeType"] as string) ?? "none";
            set => Settings.Values["badgeType"] = string.IsNullOrWhiteSpace(value) ? "none" : value;
        }

        public static string BadgeColor
        {
            get => (Settings.Values["badgeColor"] as string) ?? "blue";
            set => Settings.Values["badgeColor"] = string.IsNullOrWhiteSpace(value) ? "blue" : value;
        }

        public static string ReferralCode
        {
            get => (Settings.Values["referralCode"] as string) ?? "";
            set => Settings.Values["referralCode"] = value ?? "";
        }

        public static string GeminiApiKey
        {
            get => (Settings.Values["gemini_api_key"] as string) ?? "";
            set => Settings.Values["gemini_api_key"] = (value ?? "").Trim();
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
