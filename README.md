# Cat Pet Desktop

Kucing hitam pemalas yang tinggal di desktop Windows. Dia jalan-jalan, tidur, main bola, naik ke jendela yang sedang kamu buka, dan mengingatkan kamu buat minum dan istirahat. Dia juga bisa disuruh: buka aplikasi, pegang jadwal, dan pasang timer.

![Pose](docs/poses.png)

## Pakai

Unduh `dist/CatPet.exe`, lalu klik dua kali. Tidak perlu instal apa pun (Windows 10/11).

- **Suruh**: klik kucingnya, atau tekan Ctrl+Alt+M
- **Elus**: gerakkan kursor bolak-balik di kepalanya
- **Gendong / lempar**: tahan klik kiri lalu geser
- **Menu**: klik kanan kucingnya, atau klik ikonnya di tray. Isinya ajak main, atur pengingat, dan ukuran (Mini sampai Besar)
- **Bola**: bisa kamu ambil dan lempar juga

## Asisten

![Chat dan widget](docs/asisten.png)

Ketik pakai bahasa sehari-hari. Semua ini jalan di PC sendiri, tanpa AI (mencari dan membuka situs tentu lewat browser):

| Contoh | Hasil |
| --- | --- |
| `buka chrome dan spotify` | Membuka aplikasi di Start menu, atau situs terkenal |
| `hari ini ada jadwal apa aja` | Daftar jadwal; bisa juga `besok`, `jumat`, `minggu ini` |
| `ingetin rapat besok jam 10` | Diingatkan 10 menit sebelumnya dan tepat waktu |
| `tiap senin jam 8 olahraga` | Jadwal berulang (harian, hari kerja, mingguan) |
| `hapus jadwal rapat`, `balikin` | Hapus, lalu batalkan hapus |
| `timer 25 menit` | Timer |
| `cari resep nasi goreng di youtube` | Pencarian di browser |
| `kecilin volume`, `pause`, `kunci laptop` | Kontrol PC |

Pengingat jadwal hanya muncul selama aplikasinya jalan, jadi nyalakan "Nyala bareng Windows" di menu > Atur.

**Widget** menampilkan jadwal minggu ini di desktop, di bawah jendela lain. Geser lewat bagian atasnya, matikan dari menu > Atur.

**Suara** memakai suara bawaan Windows. Supaya logatnya Indonesia, pasang dulu lewat Pengaturan > Waktu & bahasa > Ucapan > Tambah suara. Ikon mikrofon membuka dikte Windows (Win+H).

**AI (opsional)** untuk ngobrol bebas dan perintah yang rumit, memakai Google Gemini. Klik ikon bintang di chat, lalu tempel API key dari [Google AI Studio](https://aistudio.google.com/apikey). Ada jatah gratis dengan batas pemakaian. Bawaannya `gemini-3.8-flash`, bisa diganti ke `gemini-3.5-flash-lite` yang lebih hemat. AI hanya bisa membuka aplikasi dan halaman web, mengatur jadwal, dan menyuruh kucingnya beraksi; tidak bisa membaca file atau menjalankan perintah.

## Pengingat

| Pengingat | Bawaan |
| --- | --- |
| Minum air | tiap 45 menit |
| Istirahatkan mata (20 detik) | tiap 30 menit |
| Istirahat & stretching | tiap 60 menit |
| Kelamaan di satu aplikasi | 90 menit |
| Waktunya tidur | jam 23.00–04.00, tiap 40 menit |

Dia datang ke aplikasi yang sedang dipakai: naik ke tepi atas jendelanya kalau muat, atau muncul dari bawah layar kalau jendelanya maximize. Semua interval bisa diubah atau dimatikan dari menu. Antar pengingat minimal berjarak 8 menit. Kalau kamu pergi 5 menit, hitungan istirahat mulai lagi dari nol. Saat ada aplikasi layar penuh (game, film, presentasi), dia sembunyi.

## Kenapa ringan

- C# native tanpa Electron atau browser: satu file sekitar 210 KB, RAM sekitar 25–35 MB
- Frame rate mengikuti gerakan: 60 fps saat bergerak, 30 saat cuma melirik, 8–20 saat diam atau tidur, 0 saat sembunyi
- Prioritas proses di bawah normal, jadi pekerjaanmu selalu didahulukan

## Privasi

Tanpa AI, aplikasi ini tidak mengirim data ke mana pun. Kalau AI dipasang, yang dikirim ke Google adalah pesan yang tidak dipahami secara lokal, beberapa obrolan terakhir (termasuk jawaban jadwal), dan jadwal kalau AI perlu melihatnya. Di jatah gratis, Google dapat memakai data itu untuk meningkatkan produknya; di paket berbayar tidak. API key disimpan terenkripsi oleh Windows di `%APPDATA%\CatPet\ai.key`.

Aplikasi hanya membaca *kapan* terakhir ada input (bukan isinya) dan nama aplikasi yang aktif, dan keduanya tidak disimpan. Jadwal ada di `%APPDATA%\CatPet\jadwal.tsv`. Pengaturan ada di `%APPDATA%\CatPet\settings.ini`; nama kucing bisa diganti di sana, misalnya `name=Miko`.

## Build

```powershell
powershell -ExecutionPolicy Bypass -File build.ps1
```

Memakai compiler C# bawaan Windows, jadi tidak perlu Visual Studio.

| File | Isi |
| --- | --- |
| `src/Rig.cs` | Pose, pegas, siklus jalan, ekor |
| `src/RigDraw.cs` | Gambar kucing, properti, partikel |
| `src/Cat.cs` | Perilaku, fisika, interaksi mouse |
| `src/Reminders.cs` | Jadwal dan kalimat pengingat |
| `src/Helper.cs`, `src/Agenda.cs`, `src/Apps.cs` | Pemahaman perintah, jadwal, pembuka aplikasi |
| `src/Chat.cs`, `src/Widget.cs`, `src/Voice.cs` | Kotak chat, widget desktop, suara |
| `src/Ai.cs` | Koneksi Google Gemini opsional |
| `src/CatPanel.cs`, `src/Ui.cs` | Panel kontrol, ikon, bayangan |
| `src/Bubble.cs`, `src/Ball.cs` | Balon bicara, bola |
| `src/Program.cs` | Loop utama, menu, tray |
