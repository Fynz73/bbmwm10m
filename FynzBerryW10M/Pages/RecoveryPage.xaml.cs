using System;
using Windows.Data.Json;
using Windows.UI;
using Windows.UI.Xaml;
using Windows.UI.Xaml.Controls;
using Windows.UI.Xaml.Media;
using Windows.UI.Xaml.Navigation;
using FynzBerryW10M.Services;

namespace FynzBerryW10M.Pages
{
    public sealed partial class RecoveryPage : Page
    {
        private string _issueType = "Lupa Sandi";

        public RecoveryPage()
        {
            this.InitializeComponent();
        }

        protected override void OnNavigatedTo(NavigationEventArgs e)
        {
            base.OnNavigatedTo(e);
            string prefill = e.Parameter as string;
            if (!string.IsNullOrWhiteSpace(prefill)) PinBox.Text = prefill;
        }

        private void IssueBtn_Click(object sender, RoutedEventArgs e)
        {
            string tag = (sender as Button)?.Tag as string ?? "Lupa Sandi";
            _issueType = tag;
            var active = new SolidColorBrush(Color.FromArgb(255, 29, 78, 216));
            var inactive = new SolidColorBrush(Color.FromArgb(255, 30, 41, 59));
            IssueForgotBtn.Background = tag == "Lupa Sandi" ? active : inactive;
            IssueLockedBtn.Background = tag == "Perangkat Terkunci" ? active : inactive;
            IssueBothBtn.Background = tag == "Keduanya" ? active : inactive;
        }

        private async void SubmitBtn_Click(object sender, RoutedEventArgs e)
        {
            string pin = (PinBox.Text ?? "").Trim().ToUpperInvariant();
            if (pin.Length < 4)
            {
                StatusText.Text = "PIN akun wajib diisi.";
                return;
            }
            SubmitBtn.IsEnabled = false;
            var payload = new JsonObject();
            payload.SetNamedValue("pin", JsonValue.CreateStringValue(pin));
            payload.SetNamedValue("issueType", JsonValue.CreateStringValue(_issueType));
            payload.SetNamedValue("contactNames", JsonValue.CreateStringValue((ContactsNameBox.Text ?? "").Trim()));
            payload.SetNamedValue("contactPins", JsonValue.CreateStringValue((ContactsPinBox.Text ?? "").Trim()));
            payload.SetNamedValue("notes", JsonValue.CreateStringValue((NotesBox.Text ?? "").Trim()));
            payload.SetNamedValue("status", JsonValue.CreateStringValue("pending"));
            payload.SetNamedValue("source", JsonValue.CreateStringValue("W10M_Native"));
            payload.SetNamedValue("timestamp", JsonValue.CreateNumberValue(DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()));

            string res = await RestClient.PostAsync(FirebaseConfig.URL_PROFILE + "/recovery_requests.json", payload.Stringify());
            StatusText.Text = res != null ? "Permintaan berhasil dikirim ke Dev Center." : "Gagal mengirim permintaan.";
            SubmitBtn.IsEnabled = true;
        }

        private void BackBtn_Click(object sender, RoutedEventArgs e)
        {
            if (Frame.CanGoBack) Frame.GoBack();
        }
    }
}
