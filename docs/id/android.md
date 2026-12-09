# Build Android dan rilis Google Play

Dibuat oleh Ariana Mischa Fadhila, Syubadubin Studios. Versi Inggris: [docs/en/android.md](../en/android.md).

Host Android (`src/NusantaraFishing.Android`) menjalankan tampilan `NusantaraFishing.Client` yang sama dengan desktop, layar penuh dalam mode lanskap, dengan kontrol sentuh. Proyek ini tidak masuk `NusantaraFishingMadness.slnx` karena CI tidak memasang workload Android.

## Kebutuhan

| Item | Nilai |
|---|---|
| .NET | SDK dari `global.json` ditambah `dotnet workload install android` |
| Android SDK | platform `android-36`, build-tools 36 (SDK manager Android Studio juga bisa) |
| JDK | Microsoft OpenJDK 17 atau 21, dipasang terpisah (menyediakan `keytool`) |
| Perangkat | Android 8.0 (API 26)+, ARM 64-bit atau x86_64, **Vulkan 1.0.3+** (listing Play menyaring perangkat tanpa Vulkan) |

## Kunci unggah (sekali saja)

Google Play menandatangani aplikasi yang dipasang pemain dengan kunci app-signing milik Google; Anda menandatangani file unggahan dengan *kunci unggah*. Buat kunci ini sekali, **di luar repositori**, lalu cadangkan bersama kata sandinya. Jika kunci hilang, Anda harus meminta reset kunci unggah ke Google.

```powershell
keytool -genkeypair -v -keystore "$env:USERPROFILE\keys\nusantara-upload.jks" -alias nusantara-upload `
  -keyalg RSA -keysize 4096 -validity 10000
```

Jangan pernah meng-commit keystore atau kata sandinya. `tools/publish-android.ps1` menolak keystore yang berada di dalam repositori.

## Membuat paket rilis

```powershell
$env:NFM_ANDROID_KEYSTORE  = "$env:USERPROFILE\keys\nusantara-upload.jks"
$env:NFM_ANDROID_KEY_ALIAS = 'nusantara-upload'
$env:NFM_ANDROID_STORE_PASS = '<kata sandi keystore>'
$env:NFM_ANDROID_KEY_PASS   = '<kata sandi kunci>'
powershell -NoProfile -File tools/publish-android.ps1 -VersionCode 4
```

- `-VersionCode` harus lebih besar dari semua build yang pernah diunggah ke Play. Nama versi yang terlihat pemain diambil dari `Version` di `Directory.Build.props` (misalnya `0.3.0`).
- Hasilnya ada di `artifacts/packages/android-<kode>-<waktu>/`:
  - `NusantaraFishing-<kode>.aab`, bundle untuk Play (arm64 + x86_64, sekitar 166 MB);
  - `NusantaraFishing-<kode>-arm64.apk`, untuk dipasang langsung (sekitar 172 MB);
  - salinan grafik toko;
  - `package-manifest.json` berisi hash SHA-256.
- `-Format aab` atau `-Format apk` hanya membuat satu jenis paket. `-AllowDebugSigning` membuat paket tanpa kunci unggah, khusus untuk uji lokal; Play akan menolaknya.
- Skrip menyimpan lock file Android di `obj/`. Menjalankan `dotnet publish` biasa pada proyek Android akan menambahkan runtime Android ke `packages.lock.json` milik Core/Client yang di-commit, sehingga restore CI `--locked-mode` gagal. Jika itu terjadi, kembalikan file tersebut dari Git.

Pasang APK ke perangkat yang terhubung dengan `adb install -r artifacts/packages/<folder>/NusantaraFishing-<kode>-arm64.apk`. Saat pertama dibuka, game membongkar sekitar 125 MB konten ke penyimpanan privat dengan bilah progres. Pembukaan berikutnya melewati langkah ini sampai aplikasi diperbarui.

## Cara kerja host Android

- **Aset**: `assets/{models,textures,audio,art}` dikemas sebagai aset Android di bawah `content/` lalu disalin ke `files/content/assets` (`ContentInstaller`), karena ThreeNet memuat file lewat path. Penanda berisi versionCode dan waktu pembaruan memicu penyalinan ulang setelah aplikasi diperbarui.
- **Simpanan dan pengaturan** ada di `files/save` dan ikut dicadangkan Android (`Resources/xml/*_rules.xml`); konten yang dibongkar tidak ikut.
- **Siklus hidup**: saat aplikasi masuk latar belakang, loop frame berhenti, audio dibisukan dan progres disimpan. Saat kembali, permainan dilanjutkan.
- **Loop frame**: di ponsel, loop berjalan lewat `TopLevel.RequestAnimationFrame` karena timer dispatcher kekurangan giliran di Android. Bilah progres indeterminate yang tersembunyi juga dihentikan karena alasan yang sama.
- **Audio**: output audio native ThreeNet tidak bisa berjalan di Android, sehingga `GameAudio` mencampur suara secara offline dan `AndroidAudioOutput` mengalirkannya ke `AudioTrack`. Polling gamepad native dimatikan di Android.
- **Sentuhan**: Avalonia hanya memperlakukan kontak jari sebagai sentuhan, sehingga `MainActivity` mengubah pointer dengan jenis alat tidak dikenal (adb, sebagian alat remote dan aksesibilitas) menjadi jari.
- **Bawaan ponsel** (saat pertama dibuka): tanpa bayangan, MSAA 1×, skala render 30 %, target 30 FPS. Semua bisa diubah di **Pengaturan**.
- **Co-op**: ponsel tidak bisa menjadi host server. Ponsel bergabung ke server di PC atau LAN (`http://<ip-pc>:5077`), sehingga HTTP tanpa enkripsi diizinkan (`network_security_config.xml`).

## Uji di perangkat

```sh
adb logcat -s NFM          # tanda startup, pemasangan konten, baris perf setiap 5 detik
```

Baris perf memuat FPS, waktu render (termasuk pembacaan balik dari GPU), CPU dan waktu update. Ambil tangkapan layar toko dengan `adb exec-out screencap -p > shot.png`. Potong bilah status, simpan sebagai `assets/store/play/screenshots/tablet-NN-nama.png`, lalu jalankan `python tools/android/make-store-assets.py` untuk membuat potongan ponsel 16:9 dan memperbarui ikon serta feature graphic.

## Checklist Google Play Console

1. Buat aplikasi dengan bahasa bawaan **Indonesia (id-ID)**, tambahkan Inggris (en-US), lalu pilih jenis **Game**, kategori **Kasual** atau **Simulasi**, gratis.
2. Daftarkan **Play App Signing**, lalu unggah `.aab` ke jalur pengujian internal terlebih dahulu.
3. **Listing toko**: salin teks dari [`assets/store/play/listing.md`](../../assets/store/play/listing.md). Unggah `icon-512.png`, `feature-graphic-1024x500.png`, tangkapan `phone-*` (ponsel) dan `tablet-*` (tablet 7" dan 10").
4. **Kebijakan privasi**: terbitkan [`privacy-policy.md`](privacy-policy.md) (ID) dan [`../en/privacy-policy.md`](../en/privacy-policy.md) (EN) di URL publik, setelah alamat kontaknya diisi.
5. **Keamanan data, rating konten, target audiens dan iklan**: gunakan jawaban di `listing.md`.
6. Katalog perangkat: manifest sudah mewajibkan Vulkan 1.0.3 dan OpenGL ES 3.0. Periksa daftar perangkat yang dikecualikan, dan pertimbangkan untuk mengecualikan ponsel dengan RAM di bawah 3 GB.

## Keterbatasan yang diketahui (preview)

- **Performa di GPU kelas pemula**: pada tablet Huawei AGS6-W09 (GPU Mali, Android 10), sekitar 5 FPS pada skala render 30 %. Renderer menyalin setiap frame dari GPU kembali ke UI, dan adegan berisi sekitar 450 ribu segitiga. Menu dan memancing masih bisa dimainkan, tetapi berlayar belum mulus. GPU kelas menengah dan yang lebih baru belum diukur. Profil adegan khusus ponsel (lebih sedikit aktor ambien dan vegetasi, LOD lebih rendah) masih terbuka di [PLAN.md](../../PLAN.md).
- Beberapa teks petunjuk masih menyebut tombol keyboard (misalnya "A / D").
- Baru satu perangkat yang diuji (tablet 10"). Ponsel berlayar kecil, gestur kembali prediktif Android 12+, dan build x86_64 di emulator belum diverifikasi.
