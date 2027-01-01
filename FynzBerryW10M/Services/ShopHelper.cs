using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using Windows.Data.Json;
using Windows.UI;
using Windows.UI.Xaml.Media;

namespace FynzBerryW10M.Services
{
    public class ShopThemeItem
    {
        public string Name { get; set; }
        public int Price { get; set; }
        public string Hex { get; set; }
        public string Description { get; set; }
        public SolidColorBrush PreviewBrush => ShopHelper.HexBrush(Hex);
        public bool IsOwned { get; set; }
        public bool IsActive { get; set; }
        public string ButtonText => IsActive ? "Dipakai ✓" : (IsOwned ? "Pasang" : ShopHelper.FormatCoins(Price));
        public SolidColorBrush ButtonBg => IsActive ? ShopHelper.HexBrush("#1E293B") : ShopHelper.HexBrush("#0D5BB5");
        public SolidColorBrush ButtonFg => IsActive ? ShopHelper.HexBrush("#38BDF8") : ShopHelper.HexBrush("#FFFFFF");
    }

    public class ShopBubbleItem
    {
        public string Id { get; set; }
        public string Name { get; set; }
        public int Price { get; set; }
        public string InHex { get; set; }
        public string OutHex { get; set; }
        public SolidColorBrush InBrush => ShopHelper.HexBrush(InHex);
        public SolidColorBrush OutBrush => ShopHelper.HexBrush(OutHex);
        public bool IsOwned { get; set; }
        public bool IsActive { get; set; }
        public string ButtonText => IsActive ? "Dipakai ✓" : (IsOwned ? "Pakai" : ShopHelper.FormatCoins(Price));
        public SolidColorBrush ButtonBg => IsActive ? ShopHelper.HexBrush("#1E293B") : ShopHelper.HexBrush("#0D5BB5");
        public SolidColorBrush ButtonFg => IsActive ? ShopHelper.HexBrush("#38BDF8") : ShopHelper.HexBrush("#FFFFFF");
    }

    public class ShopBadgeItem
    {
        public string Id { get; set; }
        public string Type { get; set; }
        public string ColorKey { get; set; }
        public string Title { get; set; }
        public int Price { get; set; }
        public string Hex { get; set; }
        public SolidColorBrush BadgeBrush => ShopHelper.HexBrush(Hex);
        public string SymbolGlyph => Type == "check" ? "✓" : (Type == "joystick" ? "🎮" : (Type == "crown" ? "♛" : "★"));
        public bool IsOwned { get; set; }
        public bool IsActive { get; set; }
        public string ButtonText => IsActive ? "Dipakai" : (IsOwned ? "Pakai" : ShopHelper.FormatCoins(Price));
        public SolidColorBrush ButtonBg => IsActive ? ShopHelper.HexBrush("#1E293B") : ShopHelper.HexBrush("#0D5BB5");
        public SolidColorBrush ButtonFg => IsActive ? ShopHelper.HexBrush("#38BDF8") : ShopHelper.HexBrush("#FFFFFF");
    }

    public class ShopStickerPackItem
    {
        public string Id { get; set; }
        public string Name { get; set; }
        public string Description { get; set; }
        public string Hex { get; set; }
        public SolidColorBrush AccentBrush => ShopHelper.HexBrush(Hex);
    }

    public static class ShopHelper
    {
        public const int MIN_CLAIM = 50;
        public const int MAX_CLAIM = 350;

        public static bool IsDeveloper =>
            string.Equals(SessionStore.Pin, "FYNZDEVV", StringComparison.OrdinalIgnoreCase);

        private static int Up360(int b)
        {
            if (b == 0) return 0;
            int prev = (int)Math.Round(b * 4.6);
            int prev2 = (int)Math.Round(prev * 4.2);
            int prev3 = (int)Math.Round(prev2 * 1.89);
            int prev4 = (int)Math.Round(prev3 * 1.92);
            return prev4 * 2;
        }

        public static string FormatCoins(int amount)
        {
            return amount.ToString("#,##0", CultureInfo.InvariantCulture).Replace(",", ".") + " Koin";
        }

        public static SolidColorBrush HexBrush(string hex)
        {
            try
            {
                string h = (hex ?? "#0190CA").Trim().TrimStart('#');
                if (h.Length == 6)
                {
                    byte r = Convert.ToByte(h.Substring(0, 2), 16);
                    byte g = Convert.ToByte(h.Substring(2, 2), 16);
                    byte b = Convert.ToByte(h.Substring(4, 2), 16);
                    return new SolidColorBrush(Color.FromArgb(255, r, g, b));
                }
            }
            catch { }
            return new SolidColorBrush(Color.FromArgb(255, 1, 144, 202));
        }

        public static readonly List<ShopThemeItem> Themes = new List<ShopThemeItem>
        {
            new ShopThemeItem { Name = "Default", Price = 0, Hex = "#0190CA", Description = "Biru klasik BBM" },
            new ShopThemeItem { Name = "Dark", Price = Up360(100), Hex = "#1E242B", Description = "Mode gelap elegan" },
            new ShopThemeItem { Name = "Emerald", Price = Up360(80), Hex = "#00796B", Description = "Hijau segar" },
            new ShopThemeItem { Name = "Berry", Price = Up360(80), Hex = "#8E24AA", Description = "Ungu berry" },
            new ShopThemeItem { Name = "Amber", Price = Up360(80), Hex = "#EF6C00", Description = "Oranye hangat" },
            new ShopThemeItem { Name = "Crimson", Price = Up360(90), Hex = "#C62828", Description = "Merah tegas" },
            new ShopThemeItem { Name = "Midnight", Price = Up360(110), Hex = "#283593", Description = "Biru malam gelap" },
            new ShopThemeItem { Name = "Rose", Price = Up360(85), Hex = "#D81B60", Description = "Merah muda elegan" },
            new ShopThemeItem { Name = "Oceanic", Price = Up360(85), Hex = "#00838F", Description = "Toska samudra" },
            new ShopThemeItem { Name = "Mint", Price = Up360(80), Hex = "#2E7D32", Description = "Hijau daun sejuk" },
            new ShopThemeItem { Name = "Indigo", Price = Up360(90), Hex = "#3F51B5", Description = "Indigo modern" },
            new ShopThemeItem { Name = "Slate", Price = Up360(75), Hex = "#455A64", Description = "Abu-abu minimalis" },
            new ShopThemeItem { Name = "Obsidian", Price = Up360(115), Hex = "#18181B", Description = "Hitam pekat modern" },
            new ShopThemeItem { Name = "Carbon Blue", Price = Up360(110), Hex = "#0C4A6E", Description = "Biru gelap karbon" },
            new ShopThemeItem { Name = "Deep Forest", Price = Up360(105), Hex = "#14532D", Description = "Hijau rimba gelap" },
            new ShopThemeItem { Name = "Plum Night", Price = Up360(110), Hex = "#581C87", Description = "Ungu malam elegan" },
            new ShopThemeItem { Name = "Blood Moon", Price = Up360(110), Hex = "#7F1D1D", Description = "Merah gelap tegas" },
            new ShopThemeItem { Name = "Nordic Teal", Price = Up360(105), Hex = "#115E59", Description = "Toska nordik gelap" },
            new ShopThemeItem { Name = "Espresso", Price = Up360(100), Hex = "#5C3D2E", Description = "Cokelat kopi hangat" },
            new ShopThemeItem { Name = "Gunmetal", Price = Up360(100), Hex = "#334155", Description = "Abu metalik gelap" },
            new ShopThemeItem { Name = "Copper Dark", Price = Up360(105), Hex = "#9A3412", Description = "Tembaga gelap" },
            new ShopThemeItem { Name = "Cyber Neon", Price = Up360(125), Hex = "#1E1B4B", Description = "Indigo neon gelap" },
            new ShopThemeItem { Name = "Velvet Rose", Price = Up360(110), Hex = "#881337", Description = "Mawar beludru gelap" },
            new ShopThemeItem { Name = "Aurora Gold", Price = Up360(120), Hex = "#854D0E", Description = "Emas malam mewah" }
        };

        public static readonly List<ShopBubbleItem> Bubbles = new List<ShopBubbleItem>
        {
            new ShopBubbleItem { Id = "Default", Name = "Default", Price = 0, InHex = "#ECEFF1", OutHex = "#DCF2FC" },
            new ShopBubbleItem { Id = "Ocean", Name = "Ocean", Price = Up360(60), InHex = "#E3F2FD", OutHex = "#0288D1" },
            new ShopBubbleItem { Id = "Sakura", Name = "Sakura", Price = Up360(60), InHex = "#FCE4EC", OutHex = "#EC407A" },
            new ShopBubbleItem { Id = "Neon", Name = "Neon", Price = Up360(80), InHex = "#1B263B", OutHex = "#00C853" },
            new ShopBubbleItem { Id = "Forest", Name = "Forest", Price = Up360(60), InHex = "#E8F5E9", OutHex = "#2E7D32" },
            new ShopBubbleItem { Id = "Sunset", Name = "Sunset", Price = Up360(70), InHex = "#FFF3E0", OutHex = "#F57C00" },
            new ShopBubbleItem { Id = "Midnight", Name = "Midnight", Price = Up360(90), InHex = "#1E1E2E", OutHex = "#6C5CE7" },
            new ShopBubbleItem { Id = "Ruby", Name = "Ruby", Price = Up360(75), InHex = "#FFEBEE", OutHex = "#D32F2F" },
            new ShopBubbleItem { Id = "Gold", Name = "Gold", Price = Up360(95), InHex = "#FFF8E1", OutHex = "#F9A825" },
            new ShopBubbleItem { Id = "Aqua", Name = "Aqua", Price = Up360(65), InHex = "#E0F7FA", OutHex = "#00ACC1" },
            new ShopBubbleItem { Id = "Lavender", Name = "Lavender", Price = Up360(70), InHex = "#F3E5F5", OutHex = "#8E24AA" },
            new ShopBubbleItem { Id = "Graphite", Name = "Graphite", Price = Up360(85), InHex = "#263238", OutHex = "#546E7A" },
            new ShopBubbleItem { Id = "Obsidian", Name = "Obsidian", Price = Up360(95), InHex = "#18181B", OutHex = "#3F3F46" },
            new ShopBubbleItem { Id = "Cyber", Name = "Cyber", Price = Up360(105), InHex = "#0F172A", OutHex = "#0284C7" },
            new ShopBubbleItem { Id = "EmeraldDark", Name = "Emerald Dark", Price = Up360(90), InHex = "#0D1F17", OutHex = "#15803D" },
            new ShopBubbleItem { Id = "Plum", Name = "Plum", Price = Up360(90), InHex = "#241536", OutHex = "#7E22CE" },
            new ShopBubbleItem { Id = "CrimsonDark", Name = "Crimson Dark", Price = Up360(95), InHex = "#2A1616", OutHex = "#B91C1C" },
            new ShopBubbleItem { Id = "Copper", Name = "Copper", Price = Up360(90), InHex = "#2A1B14", OutHex = "#C2410C" },
            new ShopBubbleItem { Id = "Espresso", Name = "Espresso", Price = Up360(85), InHex = "#291F1B", OutHex = "#795548" },
            new ShopBubbleItem { Id = "TealNight", Name = "Teal Night", Price = Up360(90), InHex = "#152A2A", OutHex = "#0F766E" },
            new ShopBubbleItem { Id = "RoseVelvet", Name = "Rose Velvet", Price = Up360(95), InHex = "#2B1720", OutHex = "#BE123C" },
            new ShopBubbleItem { Id = "Aurora", Name = "Aurora", Price = Up360(110), InHex = "#262010", OutHex = "#B45309" },
            new ShopBubbleItem { Id = "Steel", Name = "Steel", Price = Up360(85), InHex = "#1E293B", OutHex = "#475569" },
            new ShopBubbleItem { Id = "IceBlue", Name = "Ice Blue", Price = Up360(80), InHex = "#E0F2FE", OutHex = "#0369A1" }
        };

        public static readonly List<ShopStickerPackItem> StickerPacks = new List<ShopStickerPackItem>
        {
            new ShopStickerPackItem { Id = "pack_bbm_classic", Name = "BBM Classic Pack", Description = "Stiker klasik ekspresif", Hex = "#0190CA" },
            new ShopStickerPackItem { Id = "pack_kawai_cat", Name = "Kawaii Cat", Description = "Stiker kucing lucu animasi", Hex = "#EC407A" },
            new ShopStickerPackItem { Id = "pack_indo_slang", Name = "Indo Daily", Description = "Stiker bahasa gaul harian", Hex = "#F57C00" },
            new ShopStickerPackItem { Id = "pack_retro_pixel", Name = "Retro Pixel", Description = "Stiker pixel art unik", Hex = "#6C5CE7" },
            new ShopStickerPackItem { Id = "pack_gaming_pro", Name = "Gaming Mode", Description = "Stiker khusus gamer", Hex = "#2E7D32" },
            new ShopStickerPackItem { Id = "pack_love_vibe", Name = "Love & Mood", Description = "Stiker romantis & mood", Hex = "#D32F2F" }
        };

        private static readonly Tuple<string, string, string>[] BadgeColors =
        {
            Tuple.Create("blue", "Biru", "#107CFA"),
            Tuple.Create("red", "Merah", "#E53935"),
            Tuple.Create("green", "Hijau", "#2E7D32"),
            Tuple.Create("gold", "Emas", "#FBC02D"),
            Tuple.Create("purple", "Ungu", "#8E24AA"),
            Tuple.Create("orange", "Oranye", "#FB8C00"),
            Tuple.Create("dark", "Hitam", "#212121")
        };

        public static List<ShopBadgeItem> BuildBadgeCatalog()
        {
            var list = new List<ShopBadgeItem>();
            foreach (var c in BadgeColors)
                list.Add(new ShopBadgeItem { Id = "check:" + c.Item1, Type = "check", ColorKey = c.Item1, Title = "Centang " + c.Item2, Price = Up360(50), Hex = c.Item3 });
            foreach (var c in BadgeColors)
                list.Add(new ShopBadgeItem { Id = "joystick:" + c.Item1, Type = "joystick", ColorKey = c.Item1, Title = "Joystick " + c.Item2, Price = Up360(80), Hex = c.Item3 });
            foreach (var c in BadgeColors)
                list.Add(new ShopBadgeItem { Id = "crown:" + c.Item1, Type = "crown", ColorKey = c.Item1, Title = "Crown " + c.Item2, Price = Up360(120), Hex = c.Item3 });
            foreach (var c in BadgeColors)
                list.Add(new ShopBadgeItem { Id = "vip:" + c.Item1, Type = "vip", ColorKey = c.Item1, Title = "VIP " + c.Item2, Price = 50000, Hex = c.Item3 });
            return list;
        }

        public static HashSet<string> ParseSet(string csv)
        {
            var set = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            if (!string.IsNullOrWhiteSpace(csv))
            {
                foreach (var p in csv.Split(','))
                {
                    var t = p.Trim();
                    if (!string.IsNullOrEmpty(t)) set.Add(t);
                }
            }
            return set;
        }

        public static bool CanClaimCoins()
        {
            if (SessionStore.LastCoinClaimAt <= 0) return true;
            var last = DateTimeOffset.FromUnixTimeMilliseconds(SessionStore.LastCoinClaimAt).ToLocalTime().Date;
            return last != DateTime.Now.Date;
        }

        public static string ClaimSubtitleText()
        {
            if (CanClaimCoins())
                return "Klaim harian tersedia (1x/hari) • Hadiah acak 50–350 koin";
            if (SessionStore.CoinClaimedAmount > 0)
                return "Sudah klaim hari ini (+" + SessionStore.CoinClaimedAmount + " koin) • Bisa klaim lagi besok";
            return "Sudah klaim hari ini • Coba lagi besok";
        }

        public static async Task<int> ClaimDailyCoinsAsync()
        {
            if (!CanClaimCoins()) return 0;
            int reward = new Random().Next(MIN_CLAIM, MAX_CLAIM + 1);
            SessionStore.CoinClaimedOnce = false;
            SessionStore.CoinClaimedAmount = reward;
            SessionStore.Coins += reward;
            SessionStore.LastCoinClaimAt = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
            await SyncToFirebaseAsync();
            return reward;
        }

        public static async Task SyncFromFirebaseAsync()
        {
            try
            {
                string pin = SessionStore.Pin;
                if (string.IsNullOrEmpty(pin)) return;
                string raw = await RestClient.GetAsync(FirebaseConfig.URL_PROFILE + "/profiles/" + FirebaseConfig.EncodePath(pin) + ".json");
                if (string.IsNullOrWhiteSpace(raw) || raw.Trim() == "null") return;
                var o = JsonObject.Parse(raw);
                if (o.ContainsKey("coins") && o["coins"].ValueType == JsonValueType.Number)
                    SessionStore.Coins = (int)o.GetNamedNumber("coins");
                if (o.ContainsKey("lastCoinClaimAt") && o["lastCoinClaimAt"].ValueType == JsonValueType.Number)
                    SessionStore.LastCoinClaimAt = (long)o.GetNamedNumber("lastCoinClaimAt");
                if (o.ContainsKey("coinClaimedOnce") && o["coinClaimedOnce"].ValueType == JsonValueType.Boolean)
                    SessionStore.CoinClaimedOnce = o.GetNamedBoolean("coinClaimedOnce");
                if (o.ContainsKey("coinClaimedAmount") && o["coinClaimedAmount"].ValueType == JsonValueType.Number)
                    SessionStore.CoinClaimedAmount = (int)o.GetNamedNumber("coinClaimedAmount");
                if (o.ContainsKey("ownedThemes") && o["ownedThemes"].ValueType == JsonValueType.String)
                    SessionStore.OwnedThemes = o.GetNamedString("ownedThemes");
                if (o.ContainsKey("ownedBubbles") && o["ownedBubbles"].ValueType == JsonValueType.String)
                    SessionStore.OwnedBubbles = o.GetNamedString("ownedBubbles");
                if (o.ContainsKey("ownedBadges") && o["ownedBadges"].ValueType == JsonValueType.String)
                    SessionStore.OwnedBadges = o.GetNamedString("ownedBadges");
                if (o.ContainsKey("selectedTheme") && o["selectedTheme"].ValueType == JsonValueType.String)
                    SessionStore.SelectedTheme = o.GetNamedString("selectedTheme");
                if (o.ContainsKey("selectedBubble") && o["selectedBubble"].ValueType == JsonValueType.String)
                    SessionStore.SelectedBubble = o.GetNamedString("selectedBubble");
                if (o.ContainsKey("badgeType") && o["badgeType"].ValueType == JsonValueType.String)
                    SessionStore.BadgeType = o.GetNamedString("badgeType");
                if (o.ContainsKey("badgeColor") && o["badgeColor"].ValueType == JsonValueType.String)
                    SessionStore.BadgeColor = o.GetNamedString("badgeColor");
                if (o.ContainsKey("referralCode") && o["referralCode"].ValueType == JsonValueType.String)
                    SessionStore.ReferralCode = o.GetNamedString("referralCode");
            }
            catch { }
        }

        public static async Task SyncToFirebaseAsync()
        {
            try
            {
                string pin = SessionStore.Pin;
                if (string.IsNullOrEmpty(pin)) return;
                var patch = new JsonObject();
                patch.SetNamedValue("coins", JsonValue.CreateNumberValue(SessionStore.Coins));
                patch.SetNamedValue("lastCoinClaimAt", JsonValue.CreateNumberValue(SessionStore.LastCoinClaimAt));
                patch.SetNamedValue("coinClaimedOnce", JsonValue.CreateBooleanValue(SessionStore.CoinClaimedOnce));
                patch.SetNamedValue("coinClaimedAmount", JsonValue.CreateNumberValue(SessionStore.CoinClaimedAmount));
                patch.SetNamedValue("ownedThemes", JsonValue.CreateStringValue(SessionStore.OwnedThemes));
                patch.SetNamedValue("ownedBubbles", JsonValue.CreateStringValue(SessionStore.OwnedBubbles));
                patch.SetNamedValue("ownedBadges", JsonValue.CreateStringValue(SessionStore.OwnedBadges));
                patch.SetNamedValue("selectedTheme", JsonValue.CreateStringValue(SessionStore.SelectedTheme));
                patch.SetNamedValue("selectedBubble", JsonValue.CreateStringValue(SessionStore.SelectedBubble));
                patch.SetNamedValue("badgeType", JsonValue.CreateStringValue(SessionStore.BadgeType));
                patch.SetNamedValue("badgeColor", JsonValue.CreateStringValue(SessionStore.BadgeColor));
                await RestClient.PatchAsync(FirebaseConfig.URL_PROFILE + "/profiles/" + FirebaseConfig.EncodePath(pin) + ".json", patch.Stringify());
            }
            catch { }
        }
    }
}
