# FynzBerry BBM Native — Windows 10 Mobile (v1.4.0.0)

**FynzBerry BBM Native** adalah aplikasi pesan bergaya BlackBerry Messenger yang dibangun **100% Native UWP (C# / XAML)** untuk **Windows 10 Mobile**, terhubung langsung ke backend Firebase RTDB dan asset server FynzBerry tanpa WebView/PWA. Ringan, hemat RAM, dan tetap responsif di perangkat Lumia lawas.

## Perangkat yang Didukung
- **Windows 10 Mobile (ARM / 32-bit)** versi **1607 (10.0.14393)**, **1703 (10.0.15063)**, dan **1709 (10.0.15254)** — seperti Nokia/Microsoft Lumia 435, 535, 550, 640, 640 XL, 650, 730, 830, 930, 950, 950 XL, dan HP Windows 10 Mobile lain yang mendukung Developer Mode / sideload `.appxbundle`.
- **Emulator / Container Android:** **WinDroid** (`10.0.15254` ARM64 dengan dukungan sideload paket ARM32).

## Fitur Utama
- Login (`Masuk ke FynzBerry ID`), Daftar (`Buat FynzBerry ID` + Acak PIN), dan Pemulihan Akun (`Verifikasi Keamanan Akun`).
- 6 Tab Native Pivot: **Chats**, **Feed + Story**, **Kontak (3 kolom)**, **Grup & Channel**, **Profil**, dan **Fynzberry Station (4 kolom)**.
- Chatroom real-time instan tanpa delay, tombol **PING!**, panel **Emoji Cepat**, **Lampiran**, **Buat Polling (`Pol Baru`)**, **Bubble Polling Interaktif** (live vote + persentase), serta tombol pintar **Switch Kirim / Mic VN**.
- **Cache internal offline-first (`LocalCache`)** dan **auto-sync otomatis di background** tanpa tombol Refresh manual.
- Filter otomatis yang menyembunyikan link Google Drive / tag `[FOTO]`/`[VIDEO]`/`[AUDIO]` mentah di seluruh layar.


## Cara Merilis Update Langsung ke Aplikasi (In-App Update)

1. Build versi baru di GitHub Actions (otomatis menghasilkan artifact `.appx` ARM).
2. Unggah file `.appx` ke **GitHub Releases** di repo `Fynz73/bbmwm10m` dengan tag versi (misalnya `v1.7.0.0`).
3. Tambahkan atau perbarui node `app_update_w10m` di Firebase RTDB utama (`https://fynzberry-default-rtdb.asia-southeast1.firebasedatabase.app`):
```json
{
  "versionName": "1.7.0.0",
  "downloadUrl": "https://github.com/Fynz73/bbmwm10m/releases/download/v1.7.0.0/FynzBerryW10M_ARM.appx",
  "changelog": "• Perbaikan bug dan fitur baru",
  "forceUpdate": false
}
```
4. Saat pengguna membuka aplikasi atau menekan **Cek Pembaruan** di menu Pengaturan, aplikasi otomatis mendeteksi versi baru, menampilkan changelog, dan membuka link `.appx` untuk pemasangan update.
