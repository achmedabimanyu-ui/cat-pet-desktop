# Cat Pet Desktop

![Cat Pet Desktop](docs/banner.png)

Kucing hitam pemalas yang tinggal di desktop Windows 10/11 — berjalan ringan sebagai aplikasi C# native tanpa Electron (~214 KB, ~25–35 MB RAM). Dia jalan-jalan, tidur, main bola, naik ke jendela aktif, mengingatkan minum & istirahat, sekaligus menjadi asisten desktop untuk membuka aplikasi, mencatat jadwal, dan memasang timer.

---

## Pakai

Unduh [`dist/CatPet.exe`](dist/CatPet.exe), lalu klik dua kali. Tidak perlu instalasi tambahan.

- **Suruh / buka chat:** klik kucingnya, atau tekan `Ctrl+Alt+M`
- **Elus:** gerakkan kursor bolak-balik di kepalanya
- **Gendong / lempar:** tahan klik kiri lalu geser
- **Menu & pengaturan:** klik kanan kucingnya, atau klik ikon di system tray (ajak main, atur pengingat, ukuran Mini–Besar, *Nyala bareng Windows*)
- **Bola:** bisa diambil dan dilempar juga

![Pose kucing](docs/poses.png)

---

## Asisten & Widget

![Chat dan widget](docs/asisten.png)

Ketik pakai bahasa sehari-hari. Semua perintah di bawah berjalan lokal di PC tanpa AI (kecuali pencarian/pembukaan web lewat browser):

| Contoh perintah | Hasil |
| --- | --- |
| `buka chrome dan spotify` | Membuka aplikasi di Start menu, atau situs terkenal |
| `hari ini ada jadwal apa aja` | Daftar jadwal; bisa juga `besok`, `jumat`, `minggu ini` |
| `ingetin rapat besok jam 10` | Diingatkan 10 menit sebelumnya dan tepat waktu |
| `tiap senin jam 8 olahraga` | Jadwal berulang (harian, hari kerja, mingguan) |
| `hapus jadwal rapat`, `balikin` | Hapus jadwal, lalu batalkan hapus |
| `timer 25 menit` | Timer hitung mundur |
| `cari resep nasi goreng di youtube` | Pencarian langsung di browser |
| `kecilin volume`, `pause`, `kunci laptop` | Kontrol PC |

- **Widget jadwal** menampilkan agenda minggu ini di desktop (di bawah jendela lain). Geser dari bagian atasnya, atau matikan lewat menu > *Atur*.
- **Pengingat jadwal** hanya aktif selama aplikasi berjalan — aktifkan *Nyala bareng Windows* di menu > *Atur* agar selalu siap.
- **AI opsional (Google Gemini):** klik ikon bintang di chat lalu tempel API key dari [Google AI Studio](https://aistudio.google.com/apikey) untuk obrolan bebas atau perintah kompleks. Bawaannya `gemini-3.8-flash` (bisa diganti ke `gemini-3.5-flash-lite` yang lebih hemat). AI hanya dapat membuka aplikasi/halaman web, mengatur jadwal, dan menggerakkan kucing — tidak bisa membaca file atau menjalankan perintah sistem.

---

## Suara & Dikte

- **Suara neural Bahasa Indonesia (opsional, butuh internet):** jika [`edge-tts`](https://github.com/rany2/edge-tts) terpasang di `PATH` atau direktori Python `Scripts`, kucing otomatis memakai suara cowok neural **`id-ID-ArdiNeural`** secara asinkron (tidak menghambat animasi UI) dan diputar via Windows MCI.
- **Fallback offline (Windows SAPI):** saat sedang offline atau `edge-tts` tidak tersedia, suara otomatis beralih ke voice pack bawaan Windows (mengutamakan suara Indonesia jika terpasang, atau suara cowok English sebagai cadangan). Untuk memasang suara Indonesia bawaan Windows: *Settings > Time & language > Speech > Add voices*.
- **Kustomisasi di `%APPDATA%\CatPet\settings.ini`:**
  ```ini
  voiceName=id-ID-ArdiNeural
  voiceRate=+0%
  voicePitch=+0Hz
  ```
- **Dikte suara:** ikon mikrofon di kotak chat membuka dikte bawaan Windows (`Win+H`).

---

## Pengingat Otomatis

| Pengingat | Interval bawaan |
| --- | --- |
| Minum air | Tiap 45 menit |
| Istirahatkan mata (20 detik) | Tiap 30 menit |
| Istirahat & stretching | Tiap 60 menit |
| Kelamaan di satu aplikasi | 90 menit |
| Waktunya tidur | Jam 23.00–04.00, tiap 40 menit |

Kucing akan mendatangi aplikasi yang sedang dipakai (naik ke tepi atas jendela jika muat, atau muncul dari bawah layar saat jendela *maximize*). Antar pengingat minimal berjarak 8 menit, reset otomatis bila kamu AFK selama 5 menit, dan sembunyi otomatis saat ada aplikasi layar penuh (game, film, presentasi).

---

## Performa & Privasi

- **Ringan:** 1 file C# native (~214 KB), RAM ~25–35 MB, prioritas proses *Below Normal* agar pekerjaanmu tetap diprioritaskan.
- **Frame rate adaptif:** 60 fps saat bergerak, 30 fps saat melirik, 8–20 fps saat diam/tidur, 0 fps saat sembunyi.
- **Privasi:** tanpa AI & `edge-tts`, aplikasi tidak mengirim data ke mana pun. Aplikasi hanya membaca *kapan* terakhir ada input (bukan isinya) dan nama jendela aktif tanpa menyimpannya. Data lokal disimpan di `%APPDATA%\CatPet\`:
  - `jadwal.tsv` — daftar jadwal
  - `settings.ini` — pengaturan (termasuk nama kucing, mis. `name=Miko`)
  - `ai.key` — API key Gemini terenkripsi oleh Windows DPAPI

---

## Build dari Source

Memakai compiler C# bawaan Windows (`csc.exe` .NET Framework 4.x), tanpa perlu instal Visual Studio:

```powershell
powershell -ExecutionPolicy Bypass -File build.ps1
```

| File | Peran |
| --- | --- |
| `src/Rig.cs`, `src/RigDraw.cs` | Pose, pegas, siklus jalan, ekor, rendering kucing & partikel |
| `src/Cat.cs`, `src/Ball.cs` | Perilaku, fisika, interaksi mouse, bola |
| `src/Reminders.cs` | Jadwal dan pengingat kesehatan |
| `src/Helper.cs`, `src/Agenda.cs`, `src/Apps.cs` | Parser perintah lokal, agenda, peluncur aplikasi |
| `src/Chat.cs`, `src/Widget.cs`, `src/Voice.cs` | Kotak chat, widget desktop, TTS (`edge-tts` + SAPI) |
| `src/Ai.cs` | Integrasi opsional Google Gemini |
| `src/CatPanel.cs`, `src/Ui.cs`, `src/Bubble.cs` | Panel kontrol, ikon, bayangan, balon bicara |
| `src/Program.cs`, `src/Settings.cs` | Loop utama, menu, system tray, konfigurasi |
