# Google Play listing / Listing Google Play

Prepared for Nusantara Fishing Madness by Ariana Mischa Fadhila, Syubadubin Studios.
Character limits are Play Console limits; the counts were checked when this file was written.

## Graphics / Grafik

| Slot | File |
|---|---|
| App icon (512 × 512, 32-bit PNG) | `icon-512.png` |
| Feature graphic (1024 × 500) | `feature-graphic-1024x500.png` |
| Phone screenshots (16:9, 1920 × 1080) | `screenshots/phone-01…06-*.png` |
| 7" and 10" tablet screenshots (1920 × 1158) | `screenshots/tablet-01…06-*.png` |

All screenshots are real captures from the Android build on a 10" tablet. Regenerate the icon, the feature graphic and the phone crops with `python tools/android/make-store-assets.py`.

## Indonesian (id-ID, default language)

**Nama aplikasi** (max 30): `Nusantara Fishing Madness`

**Deskripsi singkat** (max 80):
`Mancing seru keliling Nusantara: 14 perairan, boss regional, dan co-op LAN.`

**Deskripsi lengkap** (max 4000):

```
Satu lemparan. Seribu kemungkinan.

Nusantara Fishing Madness adalah petualangan memancing 3D keliling perairan Indonesia. Kemudikan jukung dari dermaga Pantai Selatan, lempar kail, jaga tegangan tali, lalu bawa pulang tangkapan untuk dijual, dipamerkan, atau ditukar.

• 14 perairan dengan suasana berbeda: pantai selatan, karst Raja Ampat, Danau Toba, sungai, kota, gua, kawah, hingga perairan legendaris.
• Lebih dari 40 jenis tangkapan dan 14 boss regional yang menunggu pemancing paling sabar.
• 11 karakter dengan kemampuan unik: Pak Ujang sang nelayan, Mba Rina, Profesor Bambang, Pak Tono, Ojan dan lainnya.
• Upgrade joran, perahu, dan bangunan; selesaikan misi; bangun museum dan akuarium sendiri.
• Dunia yang hidup: siang-malam, badai, perahu warga, burung, lumba-lumba, monyet, dan air terjun.
• Musik daerah orisinal dan suasana pesisir.
• Kontrol sentuh: joystick, tombol lempar/tarik, lompat, naik/turun perahu.
• Co-op hingga 4 pemain lewat server di PC atau jaringan LAN Anda (opsional).

Progres disimpan di perangkat. Tidak ada iklan, tidak ada pembelian dalam aplikasi, dan tidak ada akun wajib.

Catatan: game ini membutuhkan GPU dengan dukungan Vulkan. Pada perangkat kelas pemula, permainan dapat berjalan dengan frame rate rendah.

Dibuat oleh Ariana Mischa Fadhila, Syubadubin Studios.
```

**Catatan rilis** (max 500):

```
Rilis Android pertama (preview): kontrol sentuh, panel ekspedisi yang bisa dilipat, penyimpanan otomatis saat aplikasi ditutup, dan pengaturan grafis hemat daya untuk perangkat seluler.
```

## English (en-US)

**App name** (max 30): `Nusantara Fishing Madness`

**Short description** (max 80):
`Fish across Indonesia: 14 waters, regional bosses and LAN co-op adventures.`

**Full description** (max 4000):

```
One cast. A thousand possibilities.

Nusantara Fishing Madness is a 3D fishing adventure across the waters of Indonesia. Steer a jukung out of the South Coast harbor, cast your line, keep the tension in check and bring your catch home to sell, exhibit or trade.

• 14 waters, each with its own mood: the south coast, the karst towers of Raja Ampat, Lake Toba, rivers, a city harbor, caves, volcanic craters and legendary seas.
• More than 40 catches and 14 regional bosses for the most patient anglers.
• 11 characters with unique abilities, from fisherman Pak Ujang to Mba Rina, Professor Bambang, Pak Tono and Ojan.
• Upgrade rods, boats and buildings; complete quests; build your own museum and aquarium.
• A living world: day and night, storms, village boats, birds, dolphins, macaques and waterfalls.
• Original regional music and coastal ambience.
• Touch controls: joystick, cast/reel button, jump, board and leave the boat.
• Optional co-op for up to 4 players through a server on your PC or local network.

Progress is saved on your device. No ads, no in-app purchases and no required account.

Note: a GPU with Vulkan support is required. Entry-level devices may run at a low frame rate.

Created by Ariana Mischa Fadhila, Syubadubin Studios.
```

**Release notes** (max 500):

```
First Android release (preview): touch controls, a collapsible expedition panel, automatic saving when the app is closed, and power-saving graphics defaults for mobile devices.
```

## Data safety answers / Jawaban keamanan data

Based on the code as of this release (`GameView`, `SaveStore`, `CoopClient`, `CrashReporter`):

| Question | Answer |
|---|---|
| Does the app collect or share any required user data types? | **Yes, optional only.** Nothing leaves the device unless the player joins a co-op server. |
| Data sent when joining co-op | **App activity → Other user-generated content / In-app actions**: the chosen player name, character, position and game actions, plus a resume token. They go only to the server address the player types in, which the developer does not operate. |
| Is it collected (sent off device)? | Yes, when co-op is used. **Optional**, purpose **App functionality**. Not shared with third parties by the developer. |
| Encrypted in transit? | **No** for LAN servers addressed with `http://`. HTTPS is used when the player gives an `https://` address. |
| Can users request deletion? | Saves are local (`files/save`); uninstalling or clearing app data deletes them. Co-op profiles live on the player's own server. |
| Ads, analytics, crash reporting SDKs | **None.** Crash reports are written as local files only and never uploaded. |
| Location, contacts, photos, microphone, identifiers | **Not accessed.** The only permission is `INTERNET`. |

**Ads:** no ads. **In-app purchases:** none. **Target audience:** 13+ (the game has no age gate and supports free-text player names in online co-op). Choosing an under-13 audience requires Families policy compliance. **News app:** no.

## Content rating questionnaire (IARC) notes

- Category: **Game**, casual/simulation.
- Violence: none against humans. Fishing and spearfishing (snorkelling) of animals, with no blood or gore.
- Fear, sexuality, language, drugs, gambling: none. Tournaments and leaderboards award in-game coins only. There is no real-money gambling or simulated casino.
- User interaction: **yes**. Players can choose display names visible to others on the same co-op server. There is no chat. Servers are private and set up by the players.
- Shares location: no. Digital purchases: no.
