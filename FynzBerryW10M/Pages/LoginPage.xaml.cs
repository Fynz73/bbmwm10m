using System;
using Windows.Data.Json;
using Windows.UI.Xaml;
using Windows.UI.Xaml.Controls;
using FynzBerryW10M.Services;

namespace FynzBerryW10M.Pages
{
    public sealed partial class LoginPage : Page
    {
        public LoginPage()
        {
            this.InitializeComponent();
        }

        private async void LoginBtn_Click(object sender, RoutedEventArgs e)
        {
            string pin = (PinBox.Text ?? "").Trim().ToUpperInvariant();
            if (pin.Length < 4)
            {
                StatusText.Text = "Masukkan PIN minimal 4 karakter.";
                return;
            }

            LoginBtn.IsEnabled = false;
            LoadingRing.IsActive = true;
            LoadingRing.Visibility = Visibility.Visible;
            StatusText.Text = "";

            string url = FirebaseConfig.URL_PROFILE + "/profiles/" + FirebaseConfig.EncodePath(pin) + ".json";
            string raw = await RestClient.GetAsync(url);

            string resolvedName = (NameBox.Text ?? "").Trim();
            string resolvedBio = "";
            string resolvedStatus = "Ada";

            if (!string.IsNullOrWhiteSpace(raw) && raw.Trim() != "null")
            {
                try
                {
                    var obj = JsonObject.Parse(raw);
                    if (obj.ContainsKey("name") && obj["name"].ValueType == JsonValueType.String)
                        resolvedName = obj.GetNamedString("name");
                    if (string.IsNullOrWhiteSpace(resolvedName) && obj.ContainsKey("displayName") && obj["displayName"].ValueType == JsonValueType.String)
                        resolvedName = obj.GetNamedString("displayName");
                    if (obj.ContainsKey("bio") && obj["bio"].ValueType == JsonValueType.String)
                        resolvedBio = obj.GetNamedString("bio");
                    if (obj.ContainsKey("status") && obj["status"].ValueType == JsonValueType.String)
                        resolvedStatus = obj.GetNamedString("status");
                }
                catch { }
            }

            if (string.IsNullOrWhiteSpace(resolvedName))
                resolvedName = pin;

            SessionStore.Pin = pin;
            SessionStore.Name = resolvedName;
            SessionStore.Bio = resolvedBio;
            SessionStore.Status = resolvedStatus;

            LoadingRing.IsActive = false;
            LoadingRing.Visibility = Visibility.Collapsed;
            LoginBtn.IsEnabled = true;

            Frame.Navigate(typeof(MainPage));
        }
    }
}
