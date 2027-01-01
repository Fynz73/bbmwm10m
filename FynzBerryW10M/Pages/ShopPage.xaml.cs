using System;
using System.Collections.Generic;
using System.Linq;
using Windows.ApplicationModel.DataTransfer;
using Windows.UI.Xaml;
using Windows.UI.Xaml.Controls;
using Windows.UI.Xaml.Navigation;
using FynzBerryW10M.Services;

namespace FynzBerryW10M.Pages
{
    public sealed partial class ShopPage : Page
    {
        public ShopPage()
        {
            this.InitializeComponent();
        }

        protected override async void OnNavigatedTo(NavigationEventArgs e)
        {
            base.OnNavigatedTo(e);
            RenderAll();
            await ShopHelper.SyncFromFirebaseAsync();
            RenderAll();
        }

        private void RenderAll()
        {
            bool isDev = ShopHelper.IsDeveloper;
            CoinsText.Text = isDev ? "UNLIMITED" : SessionStore.Coins.ToString("#,##0").Replace(",", ".");
            ClaimSubText.Text = ShopHelper.ClaimSubtitleText();
            ClaimBtn.IsEnabled = ShopHelper.CanClaimCoins();
            ClaimBtn.Content = ShopHelper.CanClaimCoins() ? "Klaim 50-350" : "Sudah Klaim";

            string refCode = string.IsNullOrWhiteSpace(SessionStore.ReferralCode) ? ("FYNZ" + SessionStore.Pin) : SessionStore.ReferralCode;
            ReferralText.Text = refCode;

            var ownedThemes = ShopHelper.ParseSet(SessionStore.OwnedThemes);
            ownedThemes.Add("Default");
            var themeList = new List<ShopThemeItem>();
            foreach (var t in ShopHelper.Themes)
            {
                bool owned = isDev || t.Price == 0 || ownedThemes.Contains(t.Name);
                bool active = string.Equals(SessionStore.SelectedTheme, t.Name, StringComparison.OrdinalIgnoreCase);
                themeList.Add(new ShopThemeItem
                {
                    Name = t.Name, Price = t.Price, Hex = t.Hex, Description = t.Description,
                    IsOwned = owned, IsActive = active
                });
            }
            ThemesList.ItemsSource = themeList;

            var ownedBubbles = ShopHelper.ParseSet(SessionStore.OwnedBubbles);
            ownedBubbles.Add("Default");
            var bubbleList = new List<ShopBubbleItem>();
            foreach (var b in ShopHelper.Bubbles)
            {
                bool owned = isDev || b.Price == 0 || ownedBubbles.Contains(b.Id);
                bool active = string.Equals(SessionStore.SelectedBubble, b.Id, StringComparison.OrdinalIgnoreCase);
                bubbleList.Add(new ShopBubbleItem
                {
                    Id = b.Id, Name = b.Name, Price = b.Price, InHex = b.InHex, OutHex = b.OutHex,
                    IsOwned = owned, IsActive = active
                });
            }
            BubblesList.ItemsSource = bubbleList;

            var ownedBadges = ShopHelper.ParseSet(SessionStore.OwnedBadges);
            var activeTypes = (SessionStore.BadgeType ?? "").Split(',').Select(x => x.Trim().ToLowerInvariant()).ToList();
            var activeColors = (SessionStore.BadgeColor ?? "").Split(',').Select(x => x.Trim().ToLowerInvariant()).ToList();
            var badgeList = new List<ShopBadgeItem>();
            foreach (var bg in ShopHelper.BuildBadgeCatalog())
            {
                bool owned = isDev || ownedBadges.Contains(bg.Id);
                bool active = false;
                for (int i = 0; i < activeTypes.Count; i++)
                {
                    string c = i < activeColors.Count ? activeColors[i] : (activeColors.LastOrDefault() ?? "blue");
                    if (activeTypes[i] == bg.Type && c == bg.ColorKey) active = true;
                }
                badgeList.Add(new ShopBadgeItem
                {
                    Id = bg.Id, Type = bg.Type, ColorKey = bg.ColorKey, Title = bg.Title,
                    Price = bg.Price, Hex = bg.Hex, IsOwned = owned, IsActive = active
                });
            }
            BadgesList.ItemsSource = badgeList;

            StickersList.ItemsSource = ShopHelper.StickerPacks;

            PinFeatureDesc.Text = isDev
                ? "PIN saat ini: " + SessionStore.Pin + "\nGratis khusus Developer (FYNZDEVV)."
                : "PIN saat ini: " + SessionStore.Pin;
            ChangePinBtn.Content = isDev ? "Ganti PIN (Gratis)" : "Buka di Aplikasi Utama";
            GifAvatarStatus.Text = isDev ? "Sudah Terbuka ✓" : "Aktifkan di Aplikasi Utama";
            BannerStatus.Text = isDev ? "Sudah Dibuka ✓" : "Tersedia di Profil";
            StickerFeatureStatus.Text = isDev ? "Sudah Dibuka ✓" : "Tersedia di Station";
        }

        private void BackBtn_Click(object sender, RoutedEventArgs e)
        {
            if (Frame.CanGoBack) Frame.GoBack();
        }

        private async void ClaimBtn_Click(object sender, RoutedEventArgs e)
        {
            int reward = await ShopHelper.ClaimDailyCoinsAsync();
            if (reward > 0)
            {
                await ShowInfo("Klaim Berhasil", "Kamu mendapat +" + reward + " koin harian!");
                RenderAll();
            }
            else
            {
                await ShowInfo("Sudah Klaim", "Kamu sudah klaim koin hari ini. Coba lagi besok.");
            }
        }

        private async void CopyReferral_Click(object sender, RoutedEventArgs e)
        {
            var dp = new DataPackage();
            dp.SetText(ReferralText.Text ?? "");
            Clipboard.SetContent(dp);
            await ShowInfo("Disalin", "Kode referral " + ReferralText.Text + " berhasil disalin.");
        }

        private async void ThemeItem_Click(object sender, RoutedEventArgs e)
        {
            string name = (sender as Button)?.Tag as string;
            var item = ShopHelper.Themes.FirstOrDefault(x => x.Name == name);
            if (item == null) return;

            var owned = ShopHelper.ParseSet(SessionStore.OwnedThemes);
            owned.Add("Default");
            bool isOwned = ShopHelper.IsDeveloper || item.Price == 0 || owned.Contains(item.Name);

            if (!isOwned)
            {
                if (SessionStore.Coins < item.Price)
                {
                    await ShowInfo("Koin Kurang", "Butuh " + ShopHelper.FormatCoins(item.Price) + " untuk membeli tema " + item.Name + ".");
                    return;
                }
                SessionStore.Coins -= item.Price;
                owned.Add(item.Name);
                SessionStore.OwnedThemes = string.Join(",", owned);
            }

            SessionStore.SelectedTheme = item.Name;
            await ShopHelper.SyncToFirebaseAsync();
            RenderAll();
        }

        private async void BubbleItem_Click(object sender, RoutedEventArgs e)
        {
            string id = (sender as Button)?.Tag as string;
            var item = ShopHelper.Bubbles.FirstOrDefault(x => x.Id == id);
            if (item == null) return;

            var owned = ShopHelper.ParseSet(SessionStore.OwnedBubbles);
            owned.Add("Default");
            bool isOwned = ShopHelper.IsDeveloper || item.Price == 0 || owned.Contains(item.Id);

            if (!isOwned)
            {
                if (SessionStore.Coins < item.Price)
                {
                    await ShowInfo("Koin Kurang", "Butuh " + ShopHelper.FormatCoins(item.Price) + " untuk membeli bubble " + item.Name + ".");
                    return;
                }
                SessionStore.Coins -= item.Price;
                owned.Add(item.Id);
                SessionStore.OwnedBubbles = string.Join(",", owned);
            }

            SessionStore.SelectedBubble = item.Id;
            await ShopHelper.SyncToFirebaseAsync();
            RenderAll();
        }

        private async void BadgeItem_Click(object sender, RoutedEventArgs e)
        {
            string id = (sender as Button)?.Tag as string;
            var item = ShopHelper.BuildBadgeCatalog().FirstOrDefault(x => x.Id == id);
            if (item == null) return;

            var owned = ShopHelper.ParseSet(SessionStore.OwnedBadges);
            bool isOwned = ShopHelper.IsDeveloper || owned.Contains(item.Id);

            if (!isOwned)
            {
                if (SessionStore.Coins < item.Price)
                {
                    await ShowInfo("Koin Kurang", "Butuh " + ShopHelper.FormatCoins(item.Price) + " untuk membeli badge " + item.Title + ".");
                    return;
                }
                SessionStore.Coins -= item.Price;
                owned.Add(item.Id);
                SessionStore.OwnedBadges = string.Join(",", owned);
            }

            // Toggle badge matching BadgeManager.kt
            var types = (SessionStore.BadgeType ?? "").Split(',').Select(x => x.Trim().ToLowerInvariant()).Where(x => !string.IsNullOrEmpty(x) && x != "none").ToList();
            var colors = (SessionStore.BadgeColor ?? "").Split(',').Select(x => x.Trim().ToLowerInvariant()).Where(x => !string.IsNullOrEmpty(x)).ToList();
            var pairs = new List<Tuple<string, string>>();
            for (int i = 0; i < types.Count; i++)
            {
                string c = i < colors.Count ? colors[i] : (colors.LastOrDefault() ?? "blue");
                if (!pairs.Any(p => p.Item1 == types[i]))
                    pairs.Add(Tuple.Create(types[i], c));
            }
            int idx = pairs.FindIndex(p => p.Item1 == item.Type);
            if (idx >= 0)
            {
                if (pairs[idx].Item2 == item.ColorKey) pairs.RemoveAt(idx);
                else pairs[idx] = Tuple.Create(item.Type, item.ColorKey);
            }
            else
            {
                pairs.Add(Tuple.Create(item.Type, item.ColorKey));
            }

            SessionStore.BadgeType = pairs.Count == 0 ? "none" : string.Join(",", pairs.Select(p => p.Item1));
            SessionStore.BadgeColor = pairs.Count == 0 ? "blue" : string.Join(",", pairs.Select(p => p.Item2));
            await ShopHelper.SyncToFirebaseAsync();
            RenderAll();
        }

        private async void FeatureInfo_Click(object sender, RoutedEventArgs e)
        {
            string msg = (sender as Button)?.Tag as string ?? "Tersedia di aplikasi utama.";
            await ShowInfo("Fitur BBM Shop", msg);
        }

        private async System.Threading.Tasks.Task ShowInfo(string title, string msg)
        {
            await new ContentDialog
            {
                Title = title,
                Content = new TextBlock { Text = msg, TextWrapping = TextWrapping.Wrap },
                CloseButtonText = "OK"
            }.ShowAsync();
        }
    }
}
