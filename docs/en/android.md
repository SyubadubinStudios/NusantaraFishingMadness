# Android build and Google Play release

Created by Ariana Mischa Fadhila, Syubadubin Studios. Indonesian version: [docs/id/android.md](../id/android.md).

The Android host (`src/NusantaraFishing.Android`) runs the same `NusantaraFishing.Client` view as the desktop, full screen in landscape, with touch controls. It is not part of `NusantaraFishingMadness.slnx` because CI does not install the Android workload.

## Requirements

| Item | Value |
|---|---|
| .NET | SDK from `global.json` plus `dotnet workload install android` |
| Android SDK | platform `android-36`, build-tools 36 (Android Studio's SDK manager is fine) |
| JDK | Microsoft OpenJDK 17 or 21, installed separately (provides `keytool`) |
| Device | Android 8.0 (API 26)+, 64-bit ARM or x86_64, **Vulkan 1.0.3+** (the Play listing filters out devices without it) |

## Upload key (once)

Google Play signs the installed app with its own app-signing key; you sign uploads with an *upload key*. Create it once, **outside the repository**, and back it up together with its passwords. Losing it means asking Google for an upload key reset.

```powershell
keytool -genkeypair -v -keystore "$env:USERPROFILE\keys\nusantara-upload.jks" -alias nusantara-upload `
  -keyalg RSA -keysize 4096 -validity 10000
```

Never commit a keystore or its passwords. `tools/publish-android.ps1` refuses a keystore located inside the repository.

## Build the release packages

```powershell
$env:NFM_ANDROID_KEYSTORE  = "$env:USERPROFILE\keys\nusantara-upload.jks"
$env:NFM_ANDROID_KEY_ALIAS = 'nusantara-upload'
$env:NFM_ANDROID_STORE_PASS = '<keystore password>'
$env:NFM_ANDROID_KEY_PASS   = '<key password>'
powershell -NoProfile -File tools/publish-android.ps1 -VersionCode 4
```

- `-VersionCode` must be higher than every build ever uploaded to Play. The visible version name comes from `Version` in `Directory.Build.props` (for example `0.3.0`).
- Output goes to `artifacts/packages/android-<code>-<time>/`:
  - `NusantaraFishing-<code>.aab`, the Play bundle (arm64 + x86_64, about 166 MB);
  - `NusantaraFishing-<code>-arm64.apk`, for side-loading (about 172 MB);
  - a copy of the store graphics;
  - `package-manifest.json` with SHA-256 hashes.
- `-Format aab` or `-Format apk` builds only one package. `-AllowDebugSigning` builds without the upload key, for local testing only; Play rejects those packages.
- The script keeps Android lock files under `obj/`. Running a plain `dotnet publish` on the Android project adds Android runtimes to the committed Core/Client `packages.lock.json` files and breaks the CI `--locked-mode` restore. If that happens, restore those files from Git.

Install the APK on a connected device with `adb install -r artifacts/packages/<folder>/NusantaraFishing-<code>-arm64.apk`. On the first launch the game unpacks about 125 MB of content into private storage, which shows a progress bar. Later launches skip this until the app is updated.

## How the Android host works

- **Assets**: `assets/{models,textures,audio,art}` are packed as Android assets under `content/` and copied to `files/content/assets` (`ContentInstaller`), because ThreeNet loads files by path. A stamp of the version code and update time triggers a re-copy after an update.
- **Saves and settings** live in `files/save` and take part in Android backup (`Resources/xml/*_rules.xml`); unpacked content does not.
- **Lifecycle**: going to the background stops the frame loop, silences audio and saves. Returning resumes.
- **Frame loop**: on mobile it runs from `TopLevel.RequestAnimationFrame`, because the dispatcher timer starves on Android. Hidden indeterminate progress bars are stopped for the same reason.
- **Audio**: ThreeNet's native audio output cannot start on Android, so `GameAudio` mixes offline and `AndroidAudioOutput` streams to an `AudioTrack`. Native gamepad polling is disabled on Android.
- **Touch**: Avalonia only treats finger contacts as touch, so `MainActivity` relabels pointers with an unknown tool type (adb, some remote and accessibility tools) as fingers.
- **Mobile defaults** (first run): no shadows, 1× MSAA, 30 % render scale, 30 FPS target. These can be changed in **Pengaturan / Settings**.
- **Co-op**: a phone cannot host a server. It joins a server running on a PC or LAN (`http://<pc-ip>:5077`), so cleartext HTTP is allowed (`network_security_config.xml`).

## Testing on a device

```sh
adb logcat -s NFM          # startup marks, content install, perf line every 5 s
```

The perf line reports FPS, render time (including the GPU readback), CPU and update time. A store screenshot is `adb exec-out screencap -p > shot.png`. Crop off the status strip, store it as `assets/store/play/screenshots/tablet-NN-name.png`, then run `python tools/android/make-store-assets.py` to derive the 16:9 phone crops and refresh the icons and feature graphic.

## Google Play Console checklist

1. Create the app with the default language **Indonesian (id-ID)**, add English (en-US), and choose type **Game**, category **Casual** or **Simulation**, free.
2. Enrol in **Play App Signing** and upload the `.aab` to an internal testing track first.
3. **Store listing**: copy the text from [`assets/store/play/listing.md`](../../assets/store/play/listing.md). Upload `icon-512.png`, `feature-graphic-1024x500.png`, the `phone-*` screenshots (phone) and the `tablet-*` screenshots (7" and 10" tablet).
4. **Privacy policy**: host [`privacy-policy.md`](privacy-policy.md) (EN) and [`../id/privacy-policy.md`](../id/privacy-policy.md) (ID) at a public URL and fill in the contact address first.
5. **Data safety, content rating, target audience and ads**: use the answers in `listing.md`.
6. Device catalogue: the manifest already requires Vulkan 1.0.3 and OpenGL ES 3.0. Review the excluded-device list, and consider excluding low-RAM phones (< 3 GB).

## Known limitations (preview)

- **Performance on entry-level GPUs**: on a Huawei AGS6-W09 tablet (Mali GPU, Android 10), about 5 FPS at 30 % render scale. The renderer copies every frame from the GPU back into the UI, and the scene has about 450k triangles. The game is playable for menus and fishing but not smooth for sailing. Mid-range and newer GPUs have not been measured yet. A mobile scene profile (fewer ambient actors and less vegetation, lower LOD) is open in [PLAN.md](../../PLAN.md).
- Some hint texts still name keyboard keys (for example "A / D").
- Only one device (a 10" tablet) has been tested. Phones with small screens, Android 12+ predictive back, and the x86_64 build on emulators are unverified.
