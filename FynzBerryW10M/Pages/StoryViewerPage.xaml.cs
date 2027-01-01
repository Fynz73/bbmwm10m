using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Windows.Data.Json;
using Windows.System;
using Windows.UI;
using Windows.UI.Xaml;
using Windows.UI.Xaml.Controls;
using Windows.UI.Xaml.Input;
using Windows.UI.Xaml.Media;
using Windows.UI.Xaml.Navigation;
using FynzBerryW10M.Models;
using FynzBerryW10M.Services;

namespace FynzBerryW10M.Pages
{
    public sealed partial class StoryViewerPage : Page
    {
        public static List<StorySlide> PendingSlides = new List<StorySlide>();

        private List<StorySlide> _slides = new List<StorySlide>();
        private int _index = 0;
        private DispatcherTimer _autoTimer;
        private bool _liked = false;
        private bool _paused = false;

        public StoryViewerPage()
        {
            this.InitializeComponent();
        }

        protected override void OnNavigatedTo(NavigationEventArgs e)
        {
            base.OnNavigatedTo(e);
            _slides = PendingSlides ?? new List<StorySlide>();
            _index = 0;
            if (_slides.Count == 0)
            {
                if (Frame.CanGoBack) Frame.GoBack();
                return;
            }
            BuildProgressBars();
            ShowSlide(0);
        }

        protected override void OnNavigatedFrom(NavigationEventArgs e)
        {
            StopTimer();
            try { StoryVideo.Stop(); } catch { }
            base.OnNavigatedFrom(e);
        }

        private void BuildProgressBars()
        {
            ProgressBarsGrid.Children.Clear();
            ProgressBarsGrid.ColumnDefinitions.Clear();
            for (int i = 0; i < _slides.Count; i++)
            {
                ProgressBarsGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                var track = new Border
                {
                    Background = new SolidColorBrush(Color.FromArgb(100, 255, 255, 255)),
                    CornerRadius = new CornerRadius(1.5),
                    Margin = new Thickness(i == 0 ? 0 : 2, 0, i == _slides.Count - 1 ? 0 : 2, 0)
                };
                var fill = new Border
                {
                    Background = new SolidColorBrush(Colors.White),
                    CornerRadius = new CornerRadius(1.5),
                    Opacity = 0
                };
                track.Child = fill;
                Grid.SetColumn(track, i);
                ProgressBarsGrid.Children.Add(track);
            }
        }

        private void UpdateProgressVisual(int activeIdx)
        {
            for (int i = 0; i < ProgressBarsGrid.Children.Count; i++)
            {
                var track = ProgressBarsGrid.Children[i] as Border;
                var fill = track?.Child as Border;
                if (fill != null)
                {
                    fill.Opacity = i <= activeIdx ? 1.0 : 0.0;
                }
            }
        }

        private void ShowSlide(int idx)
        {
            if (idx < 0 || idx >= _slides.Count)
            {
                if (Frame.CanGoBack) Frame.GoBack();
                return;
            }

            StopTimer();
            try { StoryVideo.Stop(); } catch { }
            StoryVideo.Source = null;

            _index = idx;
            _liked = false;
            UpdateHeartVisual();
            UpdateProgressVisual(idx);

            var s = _slides[idx];
            AuthorNameText.Text = string.IsNullOrEmpty(s.AuthorName) ? s.AuthorPin : s.AuthorName;
            AuthorInitialText.Text = string.IsNullOrEmpty(AuthorNameText.Text) ? "F" : AuthorNameText.Text.Substring(0, 1).ToUpperInvariant();
            StoryTimeText.Text = string.IsNullOrEmpty(s.TimeText) ? "Baru saja" : s.TimeText;
            AuthorAvatarImg.Source = MediaHelper.ToImageSource(s.AvatarUrl);

            TextStoryBg.Visibility = Visibility.Collapsed;
            StoryImage.Visibility = Visibility.Collapsed;
            StoryVideo.Visibility = Visibility.Collapsed;
            ManualPlayBtn.Visibility = Visibility.Collapsed;
            MediaCaptionBar.Visibility = Visibility.Collapsed;

            bool hasVideo = !string.IsNullOrWhiteSpace(s.VideoUrl);
            bool hasImage = !string.IsNullOrWhiteSpace(s.ImageUrl);

            if (hasVideo)
            {
                StoryVideo.Visibility = Visibility.Visible;
                try
                {
                    StoryVideo.AutoPlay = SessionStore.AutoPlayStoryVideo;
                    string vUrl = MediaHelper.NormalizeVideoUrl(s.VideoUrl);
                    if (!string.IsNullOrEmpty(vUrl)) StoryVideo.Source = new Uri(vUrl);
                    if (!SessionStore.AutoPlayStoryVideo)
                        ManualPlayBtn.Visibility = Visibility.Visible;
                }
                catch { }

                if (!string.IsNullOrWhiteSpace(s.Caption) && s.Caption != "Video")
                {
                    MediaCaptionText.Text = s.Caption;
                    MediaCaptionBar.Visibility = Visibility.Visible;
                }
            }
            else if (hasImage)
            {
                StoryImage.Visibility = Visibility.Visible;
                StoryImage.Source = MediaHelper.ToImageSource(s.ImageUrl);
                if (!string.IsNullOrWhiteSpace(s.Caption) && s.Caption != "Foto")
                {
                    MediaCaptionText.Text = s.Caption;
                    MediaCaptionBar.Visibility = Visibility.Visible;
                }
                StartAutoTimer(6);
            }
            else
            {
                TextStoryBg.Visibility = Visibility.Visible;
                TextStoryBg.Background = s.CardBackground ?? new SolidColorBrush(Color.FromArgb(255, 124, 58, 237));
                TextStoryBody.Text = s.Caption ?? "";
                StartAutoTimer(6);
            }
        }

        private void StartAutoTimer(int seconds)
        {
            StopTimer();
            _autoTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(seconds) };
            _autoTimer.Tick += (s, args) =>
            {
                if (_paused) return;
                StopTimer();
                if (_index + 1 < _slides.Count) ShowSlide(_index + 1);
                else if (Frame.CanGoBack) Frame.GoBack();
            };
            _autoTimer.Start();
        }

        private void StopTimer()
        {
            if (_autoTimer != null)
            {
                _autoTimer.Stop();
                _autoTimer = null;
            }
        }

        private void StoryCanvas_Tapped(object sender, TappedRoutedEventArgs e)
        {
            var pt = e.GetPosition(this);
            double w = this.ActualWidth > 0 ? this.ActualWidth : 360;
            if (pt.X < w * 0.35)
            {
                if (_index > 0) ShowSlide(_index - 1);
                else ShowSlide(0);
            }
            else
            {
                if (_index + 1 < _slides.Count) ShowSlide(_index + 1);
                else if (Frame.CanGoBack) Frame.GoBack();
            }
        }

        private void ManualPlayBtn_Click(object sender, RoutedEventArgs e)
        {
            ManualPlayBtn.Visibility = Visibility.Collapsed;
            try { StoryVideo.Play(); } catch { }
        }

        private void StoryVideo_MediaEnded(object sender, RoutedEventArgs e)
        {
            if (_index + 1 < _slides.Count) ShowSlide(_index + 1);
            else if (Frame.CanGoBack) Frame.GoBack();
        }

        private void StoryVideo_MediaFailed(object sender, ExceptionRoutedEventArgs e)
        {
            ShowToast("Video tidak dapat diputar langsung.");
            StartAutoTimer(5);
        }

        private void ReplyBox_GotFocus(object sender, RoutedEventArgs e) { _paused = true; }
        private void ReplyBox_LostFocus(object sender, RoutedEventArgs e) { _paused = false; }

        private async void SendReplyBtn_Click(object sender, RoutedEventArgs e)
        {
            string txt = (ReplyBox.Text ?? "").Trim();
            if (string.IsNullOrEmpty(txt) || _index < 0 || _index >= _slides.Count) return;

            var s = _slides[_index];
            string targetPin = (s.AuthorPin ?? "").Trim().ToUpperInvariant();
            if (string.IsNullOrEmpty(targetPin) || targetPin == SessionStore.Pin)
            {
                ShowToast("Tidak bisa membalas story sendiri.");
                return;
            }

            ReplyBox.Text = "";
            string cid = FirebaseConfig.MakeDmChatId(SessionStore.Pin, targetPin);
            long now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
            string msgId = "m_" + now + "_" + SessionStore.Pin;
            string preview = string.IsNullOrWhiteSpace(s.Caption) ? "Story" : s.Caption;
            if (preview.Length > 40) preview = preview.Substring(0, 40) + "...";

            var msg = new JsonObject();
            msg.SetNamedValue("senderPin", JsonValue.CreateStringValue(SessionStore.Pin));
            msg.SetNamedValue("senderName", JsonValue.CreateStringValue(SessionStore.Name));
            msg.SetNamedValue("text", JsonValue.CreateStringValue(txt));
            msg.SetNamedValue("replyToSender", JsonValue.CreateStringValue(s.AuthorName ?? targetPin));
            msg.SetNamedValue("replyToText", JsonValue.CreateStringValue("Story: " + preview));
            msg.SetNamedValue("timestamp", JsonValue.CreateNumberValue(now));

            string baseUrl = FirebaseConfig.URL_CHAT_GROUP + "/chats/" + FirebaseConfig.EncodePath(cid);
            await RestClient.PutAsync(baseUrl + "/messages/" + msgId + ".json", msg.Stringify());

            var meta = new JsonObject();
            meta.SetNamedValue("lastMessage", JsonValue.CreateStringValue(txt));
            meta.SetNamedValue("lastTimestamp", JsonValue.CreateNumberValue(now));
            await RestClient.PatchAsync(baseUrl + ".json", meta.Stringify());

            ShowToast("Balasan terkirim ke " + (s.AuthorName ?? targetPin));
        }

        private async void LikeStoryBtn_Click(object sender, RoutedEventArgs e)
        {
            _liked = !_liked;
            UpdateHeartVisual();
            if (_index < 0 || _index >= _slides.Count) return;
            var s = _slides[_index];
            if (!string.IsNullOrEmpty(s.Id))
            {
                string val = _liked ? "true" : "false";
                await RestClient.PutAsync(FirebaseConfig.URL_STATUS + "/stories/" + FirebaseConfig.EncodePath(s.Id) + "/likes/" + FirebaseConfig.EncodePath(SessionStore.Pin) + ".json", val);
            }
            if (_liked) ShowToast("Menyukai story");
        }

        private void UpdateHeartVisual()
        {
            if (_liked)
            {
                HeartPath.Fill = new SolidColorBrush(Color.FromArgb(255, 244, 63, 94));
                HeartPath.Stroke = new SolidColorBrush(Color.FromArgb(255, 244, 63, 94));
            }
            else
            {
                HeartPath.Fill = new SolidColorBrush(Colors.Transparent);
                HeartPath.Stroke = new SolidColorBrush(Colors.White);
            }
        }

        private async void ShareStoryBtn_Click(object sender, RoutedEventArgs e)
        {
            if (_index < 0 || _index >= _slides.Count) return;
            var s = _slides[_index];
            string link = !string.IsNullOrEmpty(s.VideoUrl) ? s.VideoUrl : (!string.IsNullOrEmpty(s.ImageUrl) ? s.ImageUrl : "");
            if (!string.IsNullOrEmpty(link))
            {
                try { await Launcher.LaunchUriAsync(new Uri(link)); } catch { }
            }
            else
            {
                ShowToast("Story teks: " + (s.AuthorName ?? ""));
            }
        }

        private void CloseBtn_Click(object sender, RoutedEventArgs e)
        {
            if (Frame.CanGoBack) Frame.GoBack();
        }

        private async void ShowToast(string msg)
        {
            ToastText.Text = msg;
            ToastBar.Visibility = Visibility.Visible;
            await Task.Delay(2200);
            ToastBar.Visibility = Visibility.Collapsed;
        }
    }
}
