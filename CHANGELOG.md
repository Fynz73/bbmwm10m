## v1.6.0.91
- **Hotfix Build** (`Screenshot_20270102-091216.jpg`):
  - Menambahkan `RestClient.DeleteAsync(string url)` di `Services/RestClient.cs`.
  - Menambahkan `AudioUrl`, `HasAudio`, dan `AudioSourceUri` langsung ke class `MessageItem` di `Models/Models.cs`.
  - Mengganti `_isGroup` yang belum dideklarasikan di `ChatPage.xaml.cs` menjadi `FirebaseConfig.IsDirectChat(_chatId)`.
- **Suara Ping & Notifikasi Sama dengan Aplikasi Utama**:
  - `NotificationHelper.cs` sekarang memutar **`sound/ping.mp3`** (untuk PING/panggilan) dan **`sound/notif.mp3`** (untuk pesan biasa) dari server aset melalui `RemoteAssetHelper.ResolveUrl()`, sesuai `SoundHelper.kt` di aplikasi utama.

## v1.6.0.84
- Menyempurnakan status **R / D / Titik Kuning / Titik Hitam**: menambahkan `deliveryStatus: "sent"` saat mengirim pesan, menandai `deliveredBy/{myPin}: true` + `readBy/{myPin}: true` (dan `deliveryStatus: "read"` pada DM) saat membuka chat, serta membaca status `read`/`seen`/`delivered` di `ComputeReceipt()`.
- Menambahkan **Badge Count di Start Screen** (`BadgeUpdateManager.CreateBadgeUpdaterForApplication()`) yang otomatis bertambah saat pesan baru masuk dan berkurang/bersih saat chat dibuka.
- Menambahkan tombol **▶ Putar Voice Note (VN)** inline di bubble chat (`VnPlayer` `MediaElement` + fallback pemutar eksternal).

## v1.6.0.77
- Memperbaiki **force close** saat membuka halaman Buat Story/Status (`StatusPostPage`), **BBM Shop** (`ShopPage`), dan dialog API **FynzAI** dengan menghapus seluruh atribut `StackPanel.Spacing` (tidak didukung pada Windows 10 Mobile build 14393/15254).
- Menambahkan tombol fallback **▶ Buka / Putar Video** yang selalu tersedia di bawah video chat dan mencegah dialog error berulang saat `MediaFailed`.
- Menaikkan batas pesan chat yang dimuat dari **80** menjadi **300** pesan terbaru agar riwayat obrolan terbaca lebih lengkap.
- Menambahkan **Image Viewer Zoom + Unduh** (`FileSavePicker`) saat mengetuk gambar di dalam chat.
- Memperluas menu **Opsi Pesan** (Balas, Salin Teks, Beri Reaksi, Lihat/Unduh Gambar, Putar Video, Teruskan, Tandai Bintang, Edit Pesan, dan Hapus Pesan).

## v1.6.0.70
- Memperbaiki upload Voice Note (VN) di `MediaUploadHelper.cs` agar menggunakan field `"base64"` dan membaca `"fileId"` sesuai `DriveBridgeClient.kt` serta menghapus fallback `data:audio/...;base64,...` agar kode base64 tidak pernah muncul di chat.
- Menambahkan parsing & penyembunyian `data:audio/...;base64,...` di `MediaHelper.cs` untuk pesan VN lama.
- Menambahkan halaman **StatusPostPage** fullscreen untuk buat **Story** & **Feed** (latar warna, tombol `Warna`, `Foto`, `Video`, `Suara`, tombol kirim hijau) lengkap dengan pratinjau sebelum posting (`Putar 90°`, `Balik`, `Tambahkan caption...`, dan tombol hapus media merah).

## v1.6.0.63
- Memperbaiki upload media pada **Story/Status** dan **Feed** agar selalu menyertakan tag `[FOTO] <url>`, `[VIDEO] <url>`, atau `[AUDIO] <url>` di dalam field `caption` / `content` sesuai format `StatusPostActivity.kt` di aplikasi utama (plus `timeText` dan `deviceName`).
- Memperbaiki resolusi tag `[asset:...]` (emoji/sticker/gif) agar memakai `RemoteAssetHelper.ResolveUrl()` dari manifest server aset.
- Memfilter tab **Grup** dan daftar chat grup agar hanya menampilkan grup yang memiliki PIN pengguna di daftar `members`/`participants`/`admins`/`ownerPin`.

## v1.6.0.56
- Memperkecil proporsi logo aplikasi dengan padding transparan yang lebih rapi pada `Square44x44Logo.png`, `StoreLogo.png`, `Square150x150Logo.png`, `SplashScreen.png`, serta ukuran ikon header di `MainPage.xaml` dan `LoginPage.xaml`.

## v1.6.0.49
- Menambahkan halaman **FynzAI** (`FynzAiPage` & `FynzAiHelper`) yang diakses lewat ikon bintang di header utama, mendukung Gemini API Key pribadi maupun fallback otomatis ke server gratis `text.pollinations.ai`.
- Memperbaiki `MediaHelper.Parse()` untuk mengenali tag `[asset:...]` (seperti `[asset:emoji/file_10.webp]`), menyembunyikan teks tag mentah di bubble chat, dan mengonversinya menjadi URL langsung `https://fynz-assets.farensme6.workers.dev/...`.

## v1.6.0.42
- Memperbaiki notifikasi agar pesan yang kita kirim sendiri tidak lagi memunculkan toast notifikasi (`lastSenderPin`, `ActiveChatId`, `MarkSelfSent`, dan fallback cek pesan terakhir).
- Menambahkan background polling + `ExtendedExecutionSession` saat `EnteredBackground` agar notifikasi pesan dan panggilan tetap muncul ketika aplikasi berada di Recent Apps.
- Menambahkan halaman **BBM Shop** tersinkron dengan aplikasi utama (`coins`, `lastCoinClaimAt`, `ownedThemes`, `ownedBubbles`, `ownedBadges`, `selectedTheme`, `selectedBubble`, `badgeType`, `badgeColor`, `referralCode`): 24 Tema, 24 Bubble, Badge (Centang/Joystick/Crown/VIP × 7 warna), Sticker Shop (Coming Soon), dan tab Fitur.

# Changelog — FynzBerry BBM Native W10M

## v1.6.0.35 (2027-01-01)
- **Fix Media Upload Tampil di Aplikasi Utama (`67904.jpg`)**: `SendMediaAsync()` kini menyertakan tag **`[FOTO] <url>`**, **`[VIDEO] <url>`**, **`[VOICE] <url>`** di field `text` plus `mediaUrl` sehingga langsung terbaca dan tampil normal di aplikasi Android utama.
- **Online / Offline Presence Live**: Menambahkan heartbeat `{ "online": true, "lastSeen": ... }` ke `/profiles/{pin}` saat aplikasi aktif, set `"online": false` saat keluar akun, dan menampilkan status **Online / Terakhir dilihat** di header chat DM.
- **Indikator R / D, Titik Kuning & Titik Hitam**: Bubble pesan keluar sekarang menampilkan **`R`** (biru, sudah dibaca di `readBy`), **`D`** (abu-abu, delivered), **titik kuning `●`** (terkirim menunggu dibaca), dan **titik hitam `●`** (pending lokal). Pesan masuk otomatis ditandai `readBy/{myPin}: true`.

## v1.6.0.28 (2027-01-01)
- **Fix Auto-Scroll Chat & Grup ke Bawah**: Menambahkan `ItemsStackPanel ItemsUpdatingScrollMode="KeepLastItemInView"` dan `ScrollViewer.ChangeView` di `ChatPage` sehingga setiap membuka obrolan langsung tampil di pesan terbaru (bukan dari paling atas).
- **Tombol Panah Kembali ke Bawah (`↓`)**: Tombol melayang SVG di pojok kanan bawah ruang chat otomatis muncul saat pengguna scroll ke atas (> 120 px) dan otomatis hilang saat sudah di bawah.
- **Anti-Loncat Saat Baca Pesan Lama**: Refresh background hanya ikut auto-scroll ke bawah jika posisi layar memang sedang berada di dekat pesan terbaru.

## v1.6.0.21 (2027-01-01)
- **Logo Transparan**: Ikon aplikasi (`Square44x44Logo`, `Square150x150Logo`, `StoreLogo`) dibuat berlatar transparan dengan `BackgroundColor="transparent"` pada manifest.
- **Profil Sesuai Aplikasi Utama (`67783.jpg`)**: Menambahkan foto **Banner/Cover**, avatar bulat bertumpuk, upload foto profil & banner, **Status Ketersediaan**, baris **PIN BBM** dengan ikon SVG **Salin / QR Code / Share**, **Lokasi**, **Link/Bio**, serta sub-tab **Feed** & **Archive Story**.
- **Tab Grup & Channel Terpisah**: Memisahkan `Grup` dan `Channel` menjadi dua tab mandiri di halaman utama.
- **Fix Asset Server (Semua Aset Terbaca)**: `RemoteAssetHelper.cs` diperbaiki mengikuti `RemoteAssetManager.kt` (`baseUrl` + `assets.{folder}[]`), sehingga tidak lagi hanya membaca 1 aset.
- **Sticker, GIF, Emoji Server di Chat**: Drawer bawah Chat kini memiliki 3 tab (*Emoji*, *Sticker*, *GIF*) yang memuat aset langsung dari server FynzBerry dan bisa dikirim ke obrolan.
- **Upload Media Nyata (`MediaUploadHelper.cs`)**: Memakai `FileOpenPicker` + `DriveBridge` Apps Script endpoint aplikasi utama (dengan fallback Base64 untuk file kecil) di Profil, Feed, Story, dan Chat.
- **Voice Note (VN) Nyata**: Tombol Mic merekam audio `.m4a` menggunakan `MediaCapture` (dengan izin `microphone` di manifest).
- **Notifikasi Toast & Call Signaling**: Menambahkan `NotificationHelper.cs` untuk toast pesan baru, `PING!!!`, dan panggilan masuk (memantau node `/calls`), serta pencatatan panggilan Voice/Video ke `/calls/{callId}`.

## v1.6.0.14 (2027-01-01)
- **Fix Force Close Story Viewer**: Menghapus properti `Button.CornerRadius` di `StoryViewerPage.xaml` (tidak didukung Windows 10 Mobile 14393/15254) dan membungkusnya dalam `<Border CornerRadius="...">`.
- **Fix Video Tidak Bisa Diputar**: Memisahkan `NormalizeVideoUrl` (`drive.google.com/uc?export=download&id=...`) dari `NormalizeDirectUrl` (`thumbnail?sz=w800`) agar `<MediaElement>` menerima stream video MP4 asli, bukan gambar thumbnail JPEG. Dilengkapi fallback `Buka Video` eksternal jika format tidak didukung.
- **Header Chat Baru**: Memindahkan tombol `PING!` ke dalam menu titik tiga (`⋮`: *Cari pesan*, *PING!!!*, *Mute*, *Pesan Berbintang*, *Chat Background*) dan menambahkan tombol **Call SVG** untuk opsi *Panggilan Suara* / *Panggilan Video*.
- **Menu Titik Tiga di Profil Grup & Profil Channel**: Menambahkan menu `⋮` lengkap di dialog Profil Grup dan Profil Channel sesuai aplikasi utama.
- **Perbaikan Data Channel & Hak Akses Admin**: Channel kini membaca & memposting ke node **`/channel_posts/{channelId}`** (bukan chat biasa), dan kolom tulis pesan otomatis disembunyikan untuk non-admin (*"Hanya admin channel yang dapat memposting."*).

## v1.6.0.7 (2027-01-01)
- **Fix Build Error (CS1061)**: Mengganti `FontWeight.Bold` menjadi `FontWeights.Bold` di `ChatPage.xaml.cs`.
- **Channel Bisa Dibuka**: Mengetuk Channel di tab Grup sekarang langsung membuka ruang Channel di `ChatPage` (memuat `/channels/{id}/posts`, `/messages`, dan fallback chat).
- **Perbaikan Media di Chat**: `MediaHelper.cs` kini membaca lebih banyak format URL/key media (`image`, `photo`, `gif`, `sticker`, `thumbnailUrl`, `fileUrl`, `downloadUrl`, dan URL langsung `.jpg/.png/.webp/.gif/.mp4`), plus inline `<MediaElement>` untuk video di bubble chat yang mengikuti pengaturan auto-play.
- **Aturan Versi Baru**: Kenaikan versi W10M Native diubah menjadi **+0.0.0.7** per pembaruan.

## v1.6.0.0 (2027-01-01)
- **Preview Story**: Kartu story di strip Kabar/Feed kini selalu menampilkan preview foto, thumbnail/avatar fallback, atau kartu warna.
- **Fullscreen Story Viewer**: Story dibuka layar penuh (`StoryViewerPage`) lengkap dengan progress bar multi-slide, tap kiri/kanan, balas story langsung ke DM, tombol suka, dan putar video langsung (`MediaElement`).
- **Auto-play Video Status/Feed**: Status yang memiliki video langsung diputar otomatis di dalam kartu Feed dan bisa dimatikan dari Pengaturan.
- **Menu Pengaturan (`SettingsPage`)**: Akses lewat ikon gerigi di header — berisi toggle auto-play video Feed & Story, info versi, hapus cache lokal, dan panel **Pembaruan Aplikasi**.
- **In-App Update**: Cek versi terbaru otomatis dari Firebase RTDB (`app_update_w10m`) dan fallback ke GitHub Releases (`Fynz73/bbmwm10m`), lengkap dengan tombol **Unduh & Pasang Update**.

## v1.5.0.0
- Perbaikan foto profil Google Drive (`thumbnail?id=<ID>&sz=w800`) dan inisial fallback selalu terlihat.
- Ikon SVG vektor di seluruh Station & ChatPage.
- Header chat menampilkan foto profil & bisa diklik untuk info profil/grup.
- Gestur bubble chat: swipe kanan Balas, swipe kiri Opsi, klik Reaksi cepat.
- Sembunyikan label `Live` di header, perbaikan Asset Server downloader & preview media bubble.
