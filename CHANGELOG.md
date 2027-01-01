# Changelog — FynzBerry BBM Native W10M

## v1.4.0.0 (Terbaru)
- **Cache Internal (`LocalCache.cs`):** semua data (`profiles`, `groups`, `chats`, `feeds`, `stories`, `contacts`, `channels`, dan riwayat pesan tiap chat) disimpan ke `LocalFolder` agar tampil instan (0ms) saat dibuka ulang tanpa loading terus.
- **Tanpa Tombol Refresh:** tombol `Refresh` dihapus dan diganti indikator `● Live` dengan **auto-sync diam-diam di background** (setiap 6 detik di beranda & 2,5 detik di ruang chat).
- **Optimasi Ringan:** menggunakan perbandingan signature (`length:hash`) sehingga UI hanya di-render ulang ketika benar-benar ada pesan/data baru.
- Dokumentasi lengkap **deskripsi aplikasi, daftar perangkat yang didukung, dan changelog** di `README.md` & `CHANGELOG.md`.
