using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using Windows.System;
using Windows.UI.Xaml;
using Windows.UI.Xaml.Controls;
using Windows.UI.Xaml.Input;
using FynzBerryW10M.Services;

namespace FynzBerryW10M.Pages
{
    public sealed partial class FynzAiPage : Page
    {
        private readonly ObservableCollection<FynzAiMessage> _messages = new ObservableCollection<FynzAiMessage>();
        private bool _sending;

        public FynzAiPage()
        {
            this.InitializeComponent();
            AiList.ItemsSource = _messages;
            AddWelcome();
        }

        private void AddWelcome()
        {
            _messages.Add(new FynzAiMessage
            {
                IsUser = false,
                Text = "Halo! Saya FynzAI, asisten resmi FynzBerry BBM. Tanyakan apa saja tentang aplikasi atau hal lain. Ketuk ikon kunci di kanan atas jika ingin memakai Gemini API Key pribadi.",
                TimeText = DateTime.Now.ToString("HH:mm")
            });
        }

        private void BackBtn_Click(object sender, RoutedEventArgs e)
        {
            if (Frame.CanGoBack) Frame.GoBack();
        }

        private void ClearBtn_Click(object sender, RoutedEventArgs e)
        {
            _messages.Clear();
            AddWelcome();
        }

        private async void ApiKeyBtn_Click(object sender, RoutedEventArgs e)
        {
            var box = new TextBox
            {
                PlaceholderText = "Kosongkan untuk server gratis otomatis",
                Text = SessionStore.GeminiApiKey ?? ""
            };
            var res = await new ContentDialog
            {
                Title = "Pengaturan Gemini API",
                Content = new StackPanel
                {
                    Spacing = 8,
                    Children =
                    {
                        new TextBlock
                        {
                            Text = "Masukkan Gemini API Key gratis dari Google AI Studio (disimpan lokal di perangkat). Kosongkan untuk memakai server gratis otomatis.",
                            TextWrapping = TextWrapping.Wrap,
                            FontSize = 12
                        },
                        box
                    }
                },
                PrimaryButtonText = "Simpan",
                CloseButtonText = "Batal"
            }.ShowAsync();

            if (res == ContentDialogResult.Primary)
            {
                SessionStore.GeminiApiKey = (box.Text ?? "").Trim();
            }
        }

        private void PromptBox_KeyDown(object sender, KeyRoutedEventArgs e)
        {
            if (e.Key == VirtualKey.Enter)
            {
                e.Handled = true;
                SendPromptAsync();
            }
        }

        private void SendBtn_Click(object sender, RoutedEventArgs e)
        {
            SendPromptAsync();
        }

        private async void SendPromptAsync()
        {
            if (_sending) return;
            string q = (PromptBox.Text ?? "").Trim();
            if (string.IsNullOrEmpty(q)) return;

            _sending = true;
            PromptBox.Text = "";
            SendBtn.IsEnabled = false;

            var historySnapshot = _messages.ToList();
            _messages.Add(new FynzAiMessage
            {
                IsUser = true,
                Text = q,
                TimeText = DateTime.Now.ToString("HH:mm")
            });

            var thinking = new FynzAiMessage
            {
                IsUser = false,
                Text = "Sedang berpikir...",
                TimeText = DateTime.Now.ToString("HH:mm")
            };
            _messages.Add(thinking);

            try
            {
                string reply = await FynzAiHelper.AskAsync(q, historySnapshot);
                int idx = _messages.IndexOf(thinking);
                if (idx >= 0)
                {
                    _messages[idx] = new FynzAiMessage
                    {
                        IsUser = false,
                        Text = reply,
                        TimeText = DateTime.Now.ToString("HH:mm")
                    };
                }
            }
            finally
            {
                _sending = false;
                SendBtn.IsEnabled = true;
            }
        }
    }
}
