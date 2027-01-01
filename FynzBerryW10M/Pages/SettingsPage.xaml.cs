using System;
using Windows.Storage;
using Windows.UI.Xaml;
using Windows.UI.Xaml.Controls;
using Windows.UI.Xaml.Navigation;
using FynzBerryW10M.Services;

namespace FynzBerryW10M.Pages
{
    public sealed partial class SettingsPage : Page
    {
        private bool _loading = true;
        private string _downloadUrl = "";

        public SettingsPage()
        {
            this.InitializeComponent();
        }

        protected override void OnNavigatedTo(NavigationEventArgs e)
        {
            base.OnNavigatedTo(e);
            _loading = true;
            FeedVideoToggle.IsOn = SessionStore.AutoPlayFeedVideo;
            StoryVideoToggle.IsOn = SessionStore.AutoPlayStoryVideo;
            VersionSubText.Text = "FynzBerry BBM v" + UpdateHelper.CURRENT_VERSION;
            CurrentVerText.Text = "Versi terpasang: v" + UpdateHelper.CURRENT_VERSION + " (ARM)";
            ChangelogText.Text = UpdateHelper.CURRENT_CHANGELOG;
            _loading = false;
        }

        private void BackBtn_Click(object sender, RoutedEventArgs e)
        {
            if (Frame.CanGoBack) Frame.GoBack();
        }

        private void FeedVideoToggle_Toggled(object sender, RoutedEventArgs e)
        {
            if (_loading) return;
            SessionStore.AutoPlayFeedVideo = FeedVideoToggle.IsOn;
        }

        private void StoryVideoToggle_Toggled(object sender, RoutedEventArgs e)
        {
            if (_loading) return;
            SessionStore.AutoPlayStoryVideo = StoryVideoToggle.IsOn;
        }

        private async void CheckUpdateBtn_Click(object sender, RoutedEventArgs e)
        {
            CheckUpdateBtn.IsEnabled = false;
            UpdateStatusText.Text = "Memeriksa pembaruan di server...";
            UpdateReadyCard.Visibility = Visibility.Collapsed;

            var info = await UpdateHelper.CheckUpdateAsync();
            CheckUpdateBtn.IsEnabled = true;

            if (info.HasUpdate)
            {
                _downloadUrl = info.DownloadUrl;
                UpdateStatusText.Text = "Pembaruan ditemukan dari " + info.Source + ".";
                NewVerTitle.Text = "Versi v" + info.LatestVersion + " tersedia!";
                NewVerChangelog.Text = info.Changelog;
                UpdateReadyCard.Visibility = Visibility.Visible;
            }
            else if (!string.IsNullOrEmpty(info.ErrorMessage))
            {
                UpdateStatusText.Text = info.ErrorMessage;
            }
            else
            {
                UpdateStatusText.Text = "Aplikasi sudah versi terbaru (v" + UpdateHelper.CURRENT_VERSION + ").";
            }
        }

        private async void InstallUpdateBtn_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(_downloadUrl))
            {
                UpdateStatusText.Text = "Tautan unduhan update belum diatur.";
                return;
            }
            bool ok = await UpdateHelper.LaunchUpdateAsync(_downloadUrl);
            UpdateStatusText.Text = ok
                ? "Membuka pemasang pembaruan (.appx)..."
                : "Gagal membuka tautan pembaruan.";
        }

        private async void ClearCacheBtn_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                var files = await ApplicationData.Current.LocalFolder.GetFilesAsync();
                int removed = 0;
                foreach (var f in files)
                {
                    if (f.Name.EndsWith(".json", StringComparison.OrdinalIgnoreCase))
                    {
                        await f.DeleteAsync();
                        removed++;
                    }
                }
                CacheStatusText.Text = "Cache lokal dibersihkan (" + removed + " file).";
            }
            catch
            {
                CacheStatusText.Text = "Gagal membersihkan cache.";
            }
        }
    }
}
