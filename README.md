# MyCity Roleplay Launcher

Launcher desktop untuk server FiveM Roleplay dengan tema neon futuristik dan tema alternatif modern tech. Dibangun menggunakan .NET 8 dan Windows Presentation Foundation (WPF).

## Fitur Utama
- **Tema Ganda**: Cyber City (neon biru–ungu) dan Modern Tech (biru–abu elegan) yang bisa diubah secara dinamis.
- **Status Server Real-time**: Menarik data langsung dari server FiveM lokal (`http://127.0.0.1:30120`) untuk menampilkan jumlah pemain dan ping.
- **Tombol Aksi**: Join server, clear cache (dummy), refresh status, dan membuka Discord server.
- **UI Compact 1200x600**: Window fixed-size, tanpa border standar Windows, dengan tombol minimize dan close kustom.
- **Pengumuman & Info Server**: Bar berita dan footer berisi IP, uptime, serta last restart.

<img width="1536" height="1024" alt="image" src="https://github.com/user-attachments/assets/e10fd3f4-2811-4bb1-ac34-ec3a1ed14252" />


## Persyaratan
- Windows 10/11
- .NET 8 SDK atau runtime
- FiveM server lokal berjalan pada `127.0.0.1:30120` agar status server tampil

## Struktur Proyek
```
MyCityLauncher/
├── MyCityLauncher.csproj
├── App.xaml
├── App.xaml.cs
├── MainWindow.xaml
├── MainWindow.xaml.cs
├── Themes/
│   ├── ThemeCyberCity.xaml
│   └── ThemeModernTech.xaml
└── Assets/
    ├── bg-city.jpg
    └── logo.png
```

## Cara Menjalankan di Mesin Lokal
1. Pastikan berada di direktori proyek.
2. Jalankan `dotnet run` untuk menjalankan launcher langsung.

```
powershell
dotnet run
```

## Cara Build Menjadi File EXE
```
powershell
dotnet publish -c Release -r win-x64 -p:PublishSingleFile=true --self-contained false
```
- Hasil build berada di `bin\Release\net8.0-windows\win-x64\publish\MyCityLauncher.exe`
- Ubah `--self-contained` ke `true` jika ingin menyertakan runtime .NET sekaligus (ukuran file jadi lebih besar).

## Konfigurasi Server FiveM (Contoh)
Pastikan file `server.cfg` Anda memiliki endpoint default FiveM sehingga launcher bisa membaca statusnya:
```
endpoint_add_tcp "0.0.0.0:30120"
endpoint_add_udp "0.0.0.0:30120"
```
Jika server tidak berjalan di localhost, ubah base address pada `MainWindow.xaml.cs` (`HttpClient.BaseAddress`) dan `FiveMConnectUri` agar sesuai.

## Catatan Pengembangan
- Tombol `Clear Cache` dan teks pengumuman masih dummy. Silakan sesuaikan dengan script/URL produksi Anda.
- Ganti `https://discord.gg/example` dengan link Discord komunitas Anda.
- Gunakan aset logo dan background resmi tim Anda dengan mengganti file di folder `Assets/`.

## Lisensi
Sesuaikan dengan kebutuhan proyek Anda. Saat ini repositori tidak menyertakan lisensi spesifik.
