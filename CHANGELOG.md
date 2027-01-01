# Changelog — FynzBerry BBM Native W10M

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
