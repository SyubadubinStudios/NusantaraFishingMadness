# Release validation / Validasi rilis

Created by Ariana Mischa Fadhila, Syubadubin Studios.

## Reproducible package

```powershell
python tools/audit-assets.py
powershell -NoProfile -File tools/publish.ps1 -Runtime win-x64
powershell -NoProfile -File tools/verify-package.ps1 -Package artifacts/packages/<package-directory>
```

The script publishes self-contained desktop and server binaries, assets and third-party notices, creates a SHA-256 manifest and ZIP, and leaves previous packages intact. Install from the extracted directory with `powershell -NoProfile -File install.ps1`. Installation defaults to `%LOCALAPPDATA%/Programs/SyubadubinStudios/NusantaraFishingMadness`, creates a Start Menu shortcut and registers current-user uninstall. No administrator access is needed. Close the game before uninstalling/upgrading.

`uninstall.ps1` removes only manifest-recorded application files. User saves live separately under `%LOCALAPPDATA%/SyubadubinStudios/NusantaraFishingMadness` and are preserved. The verifier installs into a unique temporary directory without shell/registry integration and checks unknown-file preservation. Checksums detect accidental modification; authenticity requires a trusted signature.

`publish.ps1 -Runtime linux-x64`, `osx-arm64` or `osx-x64` builds target-specific self-contained payloads. The `Build and release installers` GitHub Actions workflow wraps these as a Windows Setup EXE, Debian/Ubuntu DEB and Apple Silicon/Intel macOS PKGs, then validates installation on each runner before publishing a prerelease. Run it manually with a version tag matching `Directory.Build.props`.

Cross-published Linux x64 and macOS ARM64 portable packages were generated locally. When extracting a Windows-created ZIP on Unix, restore executable permissions with `chmod +x NusantaraFishing.Desktop server/NusantaraFishing.Server` before launching from a terminal. This is not a substitute for OS-specific installer validation.

## Android

```powershell
powershell -NoProfile -File tools/publish-android.ps1 -VersionCode <next-code>
```

It builds the Play bundle (AAB: arm64 + x86_64) and an arm64 side-load APK in `artifacts/packages/android-<code>-<time>/`, with the store graphics and a SHA-256 manifest. The upload key comes from `NFM_ANDROID_KEYSTORE`, `NFM_ANDROID_KEY_ALIAS`, `NFM_ANDROID_STORE_PASS` and `NFM_ANDROID_KEY_PASS`, and the keystore must live outside the repository. The full procedure, the Play Console checklist and the listing text are in the [Android guide](en/android.md) / [panduan Android](id/android.md) and `assets/store/play/listing.md`.

## Signing

Windows builds are unsigned unless a real trusted code-signing certificate is supplied:

```powershell
powershell -NoProfile -File tools/publish.ps1 -CertificateThumbprint <installed-certificate-thumbprint>
```

The hook uses Windows SDK signtool, SHA-256 and RFC3161 timestamping, then verifies both first-party executables. Public release must verify the certificate chain on a clean target system. No signing certificate has been supplied. This repository does not fabricate a trusted identity or claim unsigned packages are signed.

## Validation status

- [x] Windows Release build and deterministic gameplay/save/network tests.
- [x] Four HTTP clients with 100 ms injected delay: shared boss, reconnect, restart and one reward per participant.
- [x] Native four-player scene, keyboard and virtual controller input.
- [x] Fourteen-region GPU tour and morning/noon/sunset/night captures.
- [x] Original audio mixing, English settings screen and water/environment GPU smoke.
- [x] Single-adapter performance captures and asset/dependency inventory.
- [ ] Linux and macOS native rendering, audio, input and packaged-host runtime tests.
- [x] Android release AAB/APK build and signing pipeline; release APK installed and played on one Mali tablet (touch, fishing, pause/resume).
- [ ] Android: real upload key, Play Console internal test and pre-launch report, phone layouts, playable frame rate on entry-level GPUs.
- [ ] Broader hardware, physical controllers, long sessions and independent balance/usability playtests.
- [ ] Trusted Windows signing; macOS bundle signing/notarization; clean-machine installation.
- [ ] Owner confirmation of Rodin redistribution terms and repository-wide license selection.

GitHub Actions runs build, unit and HTTP acceptance checks on Windows/Linux/macOS when this repository is pushed to an enabled GitHub project. The manual release workflow also builds and verifies native installer formats on the corresponding runners. GPU validation requires a real graphics session and is deliberately not reported as covered by headless CI.

**ID:** Paket lokal siap diperiksa, tetapi rilis publik belum dinyatakan selesai. Sertifikat, mesin uji OS lain, dan persetujuan hak distribusi dari pemilik diperlukan untuk menyelesaikan checklist eksternal. Hasil uji otomatis tidak menggantikan playtest manusia.
