using System;
using Windows.Data.Json;
using Windows.UI;
using Windows.UI.Xaml;
using Windows.UI.Xaml.Controls;
using Windows.UI.Xaml.Media;
using FynzBerryW10M.Services;

namespace FynzBerryW10M.Pages
{
    public sealed partial class LoginPage : Page
    {
        private bool _isRegisterMode = false;
        private static readonly Random Rng = new Random();

        public LoginPage()
        {
            this.InitializeComponent();
            RegPinBox.Text = GenerateRandomPin();
        }

        private string GenerateRandomPin()
        {
            const string chars = "ABCDEFGHJKLMNPQRSTUVWXYZ23456789";
            char[] buf = new char[8];
            buf[0] = 'F';
            for (int i = 1; i < 8; i++) buf[i] = chars[Rng.Next(chars.Length)];
            return new string(buf);
        }

        private void RandomPinBtn_Click(object sender, RoutedEventArgs e)
        {
            RegPinBox.Text = GenerateRandomPin();
        }

        private void TabLoginBtn_Click(object sender, RoutedEventArgs e) => SetMode(false);
        private void TabRegisterBtn_Click(object sender, RoutedEventArgs e) => SetMode(true);

        private void SetMode(bool register)
        {
            _isRegisterMode = register;
            TitleText.Text = register ? "Buat FynzBerry ID" : "Masuk ke FynzBerry ID";
            LoginPanel.Visibility = register ? Visibility.Collapsed : Visibility.Visible;
            RegisterPanel.Visibility = register ? Visibility.Visible : Visibility.Collapsed;
            TabLoginBtn.Background = new SolidColorBrush(register ? Color.FromArgb(255, 30, 41, 59) : Color.FromArgb(255, 0, 137, 201));
            TabRegisterBtn.Background = new SolidColorBrush(register ? Color.FromArgb(255, 0, 137, 201) : Color.FromArgb(255, 30, 41, 59));
            StatusText.Text = "";
        }

        private void ForgotBtn_Click(object sender, RoutedEventArgs e)
        {
            Frame.Navigate(typeof(RecoveryPage), (PinBox.Text ?? "").Trim().ToUpperInvariant());
        }

        private async void SubmitBtn_Click(object sender, RoutedEventArgs e)
        {
            StatusText.Text = "";
            SubmitBtn.IsEnabled = false;
            LoadingRing.IsActive = true;
            LoadingRing.Visibility = Visibility.Visible;

            try
            {
                if (_isRegisterMode) await HandleRegisterAsync();
                else await HandleLoginAsync();
            }
            finally
            {
                LoadingRing.IsActive = false;
                LoadingRing.Visibility = Visibility.Collapsed;
                SubmitBtn.IsEnabled = true;
            }
        }

        private async System.Threading.Tasks.Task HandleLoginAsync()
        {
            string pin = (PinBox.Text ?? "").Trim().ToUpperInvariant();
            string pass = PassBox.Password ?? "";
            if (pin.Length < 4)
            {
                StatusText.Text = "Device PIN wajib diisi.";
                return;
            }

            string url = FirebaseConfig.URL_PROFILE + "/profiles/" + FirebaseConfig.EncodePath(pin) + ".json";
            string raw = await RestClient.GetAsync(url);

            if (string.IsNullOrWhiteSpace(raw) || raw.Trim() == "null")
            {
                StatusText.Text = "PIN tidak ditemukan. Silakan daftar baru.";
                return;
            }

            var obj = JsonObject.Parse(raw);
            string savedPass = obj.ContainsKey("password") && obj["password"].ValueType == JsonValueType.String ? obj.GetNamedString("password") : "";
            if (!string.IsNullOrEmpty(savedPass) && !string.IsNullOrEmpty(pass) && savedPass != pass)
            {
                StatusText.Text = "Password salah. Gunakan Lupa Sandi bila perlu.";
                return;
            }

            string resolvedName = obj.ContainsKey("name") && obj["name"].ValueType == JsonValueType.String ? obj.GetNamedString("name") : pin;
            string resolvedBio = obj.ContainsKey("bio") && obj["bio"].ValueType == JsonValueType.String ? obj.GetNamedString("bio") : "";
            string resolvedStatus = obj.ContainsKey("status") && obj["status"].ValueType == JsonValueType.String ? obj.GetNamedString("status") : "Ada";

            SessionStore.Pin = pin;
            SessionStore.Name = resolvedName;
            SessionStore.Bio = resolvedBio;
            SessionStore.Status = resolvedStatus;

            Frame.Navigate(typeof(MainPage));
        }

        private async System.Threading.Tasks.Task HandleRegisterAsync()
        {
            string name = (RegNameBox.Text ?? "").Trim();
            string pin = (RegPinBox.Text ?? "").Trim().ToUpperInvariant();
            string pass = RegPassBox.Password ?? "";
            string confirm = RegConfirmBox.Password ?? "";

            if (string.IsNullOrEmpty(name)) { StatusText.Text = "Nama wajib diisi."; return; }
            if (pin.Length != 8 || !pin.StartsWith("F")) { StatusText.Text = "Device PIN harus 8 digit diawali huruf F."; return; }
            if (pass.Length < 4) { StatusText.Text = "Password minimal 4 karakter."; return; }
            if (pass != confirm) { StatusText.Text = "Konfirmasi password tidak cocok."; return; }
            if (RegAgreeCheck.IsChecked != true) { StatusText.Text = "Centang persetujuan terlebih dahulu."; return; }

            string checkUrl = FirebaseConfig.URL_PROFILE + "/profiles/" + FirebaseConfig.EncodePath(pin) + ".json";
            string existing = await RestClient.GetAsync(checkUrl);
            if (!string.IsNullOrWhiteSpace(existing) && existing.Trim() != "null")
            {
                StatusText.Text = "PIN sudah digunakan, silakan acak PIN lain.";
                return;
            }

            var payload = new JsonObject();
            payload.SetNamedValue("pin", JsonValue.CreateStringValue(pin));
            payload.SetNamedValue("name", JsonValue.CreateStringValue(name));
            payload.SetNamedValue("password", JsonValue.CreateStringValue(pass));
            payload.SetNamedValue("bio", JsonValue.CreateStringValue(""));
            payload.SetNamedValue("status", JsonValue.CreateStringValue("Ada"));
            payload.SetNamedValue("coins", JsonValue.CreateNumberValue(100));
            payload.SetNamedValue("createdAt", JsonValue.CreateNumberValue(DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()));
            string refCode = (RegRefBox.Text ?? "").Trim().ToUpperInvariant();
            if (!string.IsNullOrEmpty(refCode))
                payload.SetNamedValue("referralCode", JsonValue.CreateStringValue(refCode));

            bool ok = await RestClient.PutAsync(checkUrl, payload.Stringify());
            if (!ok)
            {
                StatusText.Text = "Gagal mendaftar. Cek koneksi internet.";
                return;
            }

            SessionStore.Pin = pin;
            SessionStore.Name = name;
            SessionStore.Bio = "";
            SessionStore.Status = "Ada";

            Frame.Navigate(typeof(MainPage));
        }
    }
}
