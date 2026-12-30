# Cue & Chaos

Game biliar arkade 3D *indoor* di satu gedung dengan tiga duel melawan AI, sistem sabotase `[Q]`, lima interaksi `[E]`, audio 4 bus, dan Hall of Fame. Mode latihan bebas dan duel uji 2 pihak di Kafe Klasik tetap tersedia langsung dari Menu Utama.

## Alur Turnamen Indoor (`scenes/ClubMain.tscn`)

1. **Menu Utama** — Pilih **Mulai Turnamen** untuk masuk ke Lobi Utara, atau **Latihan Bebas & Duel Uji** untuk membuka ruang latihan Kafe Klasik (`scenes/Main.tscn`, termasuk pengukuran `F3`/`F4` dan duel uji 2 pihak `3`/`4`).
2. **Lobi & Lorong Tengah** — Dari Lobi Utara menghadap Selatan, lihat **Papan Turnamen** dan 4 pintu lorong: **P1 · Kafe Klasik** dan **P2 · Aula Turnamen** di sisi barat (kanan), **P3 · VIP Final** dan **PE · Hall of Fame** di sisi timur (kiri).
3. **P1 · Kafe Klasik** *(lantai parket)* — Tutorial 4 bola objek (`1, 2, 3, 9`) + bola putih, tanpa timer, melawan AI pemula tanpa skill. Pemain dapat mengambil **Kapur Buram** atau **Bola Putih Kotak** dari dispenser `[E]` dan menekan `[Q]`. Menang membuka **P2**.
4. **P2 · Aula Turnamen** *(lantai ubin)* — 9-ball WPA penuh melawan AI menengah dengan batas waktu **25 detik** per pukulan dan 3 skill termasuk **Bola Berat**. Menang membuka **P3**.
5. **P3 · VIP Final** *(lantai karpet)* — 9-ball WPA penuh melawan AI juara bertahan, batas waktu **15 detik**, dispenser isi ulang **10 detik**. Menang membuka **PE** (indikator emas).
6. **PE · Hall of Fame** *(lantai karpet)* — Dekati podium Piala Juara (`A-05`) dan tekan `[E]` untuk sorotan emas **5 detik** dan layar **Juara Cue & Chaos (3/3)**, lalu **Main Lagi** untuk kembali ke lobi dengan progres `0/3`.

## Lima Interaksi `[E]` & Sabotase `[Q]`

- **Meja Biliar (3,0 m)** — `[E]` masuk bidik pada giliranmu; menampilkan `"Menunggu lawan"` saat giliran AI.
- **Dispenser Skill (2,5 m, `A-04`)** — `[E]` mengambil 1 skill acak ke slot `[Q]` (atau `"Slot penuh"`).
- **Saklar Lampu (2,5 m)** — `[E]` meredupkan atau menerangkan `SpotLight3D` meja.
- **Pintu Koridor (2,5 m)** — `[E]` membuka pintu aktif (`P1 → P2 → P3 → PE`) atau menampilkan pesan terkunci.
- **Podium Piala (2,5 m, `A-05`)** — `[E]` mengklaim Piala Juara setelah 3/3 kemenangan.
- **Sabotase `[Q]`** — Mengantrekan 1 efek untuk pukulan biasa lawan berikutnya (melewati *lag*, *break*, dan *push out*): **Kapur Buram** (kabut maks. 5 detik, HUD tetap tajam, AI makin meleset), **Bola Putih Kotak** (ubah mesh/gerak saat ruang bebas, ditunda tanpa menggeser bola jika sempit), dan **Bola Berat** (massa & redaman naik, laju awal turun ~45%). Semua efek pulih otomatis sesudah pukulan, timeout, atau ulang level.

## Mulai bermain

- **Windows** · Klik dua kali **Mainkan.cmd**. Tunggu kompilasi dan impor selesai. Peluncur memakai Godot 4.7.2 .NET portabel di `%USERPROFILE%\Documents\Codex\Tools\Godot_v4.7.2-stable_mono_win64`. Untuk lokasi lain, arahkan variabel `GODOT_EXE` ke executable konsol Godot .NET.
- **Editor** · Buka `BukaEditor.cmd` atau impor `project.godot` menggunakan Godot 4.7.2 **.NET**. Klik Build dan tekan F5.
- Diperlukan .NET SDK dengan dukungan target `net8.0` dan runtime .NET 8. Kompilasi pertama dapat memerlukan internet untuk memulihkan paket NuGet. Kedua model GLB sudah ada di repo.

## Jelajahi Kafe Klasik

Gunakan **WASD** atau **tombol panah** untuk berjalan dan **mouse** untuk menoleh. Tahan **Shift** untuk berlari atau tekan **Spasi** untuk melompat. Pintu koridor masih tertutup.

Saat berdiri dalam jangkauan 3 meter, arahkan titik tengah layar ke meja sampai lingkaran emas dan petunjuk tombol muncul. **E** langsung masuk ke bidikan. **Tab** membuka tampak atas untuk mengamati susunan. Tombol **1** dan **2** di dekat meja juga bisa langsung membuka susunan baru.

Tekan **F** untuk kembali berjalan dari posisi semula. Daya yang masih diisi akan dibatalkan. Pukulan yang sudah dilepas tetap berjalan. Saat kembali dengan **E**, kamu bisa mengamati pukulan yang sedang berlangsung, memasang putih yang masuk lubang, atau membidik lagi sesuai keadaan meja. Posisi bola dan jumlah pukulan bertahan selama sesi yang sama.

## Percobaan pertama

1. Dari posisi awal, arahkan titik ke meja dan tekan **E**, diamkan mouse dan tahan klik kiri sampai indikator mendekati 50%. Lepaskan. Bola putih harus menyentuh bola 1. Saat semua bola berhenti, periksa kontak pertama dan penghitung pukulan.
2. Tekan **R**, lalu **Tab** dan **E**. Di tampak atas, arahkan kursor ke lubang kiri atas. Tahan klik kiri kira-kira setengah daya dan lepas. Jika putih masuk, geser bayangannya. Merah berarti posisi tidak sah. Klik saat hijau untuk memasang ulang tanpa langsung memukul.
3. Tekan **2**. Periksa sembilan bola objek dalam susunan berlian dengan 1 di depan, 9 di tengah dan 2–8 acak. Tekan **E**, biarkan arah awal ke bola 1, tahan hingga 100% dan lepaskan untuk memecah susunan.

| Kontrol di meja | Fungsi |
| --- | --- |
| E | Ambil bidikan ke nomor terendah atau batalkan bidikan |
| Mouse mendatar | Putar stik dari kamera belakang bola. Tahan Shift untuk gerak halus |
| Tab | Tukar perspektif dan tampak atas. Di tampak atas arahkan mouse ke titik tujuan |
| A / D atau ← / → | Koreksi sudut. Shift memperhalus gerak |
| Tahan dan lepas klik kiri | Isi daya hingga penuh dalam 1,15 detik, lalu pukul. Arah dikunci selama pengisian |
| Klik kanan | Batalkan bidikan, termasuk ketika mengisi daya |
| F | Tinggalkan meja dan lanjutkan jelajah |
| 1 / 2 / R | Latihan tutorial, latihan 9-ball, atau ulangi susunan/duel aktif |
| 3 / 4 | Mulai duel uji 2 pihak: tutorial 4 bola (tanpa waktu) atau 9-ball WPA (25 detik) |
| P | Umumkan Push out saat tersedia sesudah break sah pada duel 9-ball |
| Enter / Backspace | Ambil/terima meja atau kembalikan giliran pada pilihan pasca-break/push out |
| Esc | Jeda atau lanjut. Saat jeda geser sensitivitas, tekan R untuk mengulang atau Q untuk keluar |
| F3 | Tampilkan atau sembunyikan pengukuran pukulan (khusus mode latihan) |
| F4 | Saat F3 aktif di latihan dan susunan masih baru, jalankan pukulan lurus 50% di tutorial atau 100% di 9-ball |

Lingkaran putih menandai perkiraan kontak. Garis pendek emas menunjukkan arah awal bola objek. Garis bidik berubah jingga bila bola pertama yang diprediksi berbeda dari target (kecuali saat Push out aktif). Saat bola bergerak, pukulan berikutnya diblokir. Mode latihan (`1`/`2`) berakhir saat seluruh bola objek masuk. Mode duel uji 2 pihak (`3`/`4`) menerapkan keputusan wasit 9-ball (`NineBallRules`): kemenangan sah lewat bola 9 (termasuk kombinasi dan break), foul beserta *ball-in-hand*, pemasangan ulang bola 9 di *foot spot*, syarat 4 bantalan break, aturan 3 bola pasca-break, *push out*, peringatan dan kalah 3 foul beruntun, serta jam pukulan 25 detik. AI rival, perpindahan antarruang, sabotase, dan menu turnamen disiapkan pada tahap berikutnya.

## Mengatur bidikan dan mengukur gerak bola

Tekan **Esc** saat menjelajah untuk mengatur kecepatan menoleh atau di meja untuk mengatur sensitivitas bidikan. Kedua nilai disimpan terpisah. Geser pengatur sensitivitas atau gunakan **← / →** untuk mengubahnya antara 25% dan 200% per 5 poin. **Home** mengembalikan 100%. Nilai tersimpan di `user://controls.cfg` saat slider dilepas, jeda selesai atau game ditutup. Sensitivitas bidikan berlaku untuk gerak mendatar mouse di kamera stik dan koreksi sudut lewat tombol. Di tampak atas, titik yang ditunjuk mouse tetap menentukan arah secara langsung.

Dari posisi awal, arahkan titik ke meja lalu tekan **1**, **F3**, dan **F4**. Tidak perlu menahan klik. Pada pukulan uji 50%, laju awal putih sekitar 2,255 m/s. Bola putih menempuh sekitar 0,73 m dan seluruh meja berhenti sekitar 4,69 detik sesudah kontak stik. Ulangi lewat **R** lalu **F4**, atau tekan **2** lalu **F4** untuk break 9-ball. F3 juga mengukur pukulan manual. Lihat [hasil sebelum dan sesudah beserta model fisika](docs/fisika.md).

## Implementasi dan pengujian

- [Walker.cs](scripts/Walker.cs) mengendalikan CharacterBody3D dengan tinggi mata 1,60 m, kecepatan jalan 4 m/s dan lari 6,5 m/s. RayCast3D memeriksa arah pandang terhadap meja dan area persis di atas permukaannya. Dinding, perabot dan meja memiliki bentuk tabrakan terpisah dari simulasi bola.
- [Model 3D Python Blender](assets_py/PROSES.md): 6 aset buatan sendiri (`A-01 meja_biliar`, `A-02 stik_cue`, `A-03 lampu_gantung`, `A-04 dispenser_skill`, `A-05 piala_juara`, `A-06 karakter_rival`) divalidasi oleh `assets_py/cek_aset.py` dan diekspor dengan Blender 5.2.
- [Kredit Aset](CREDITS.md): 12 aset eksternal CC0 (audio Kenney), jauh di bawah batas maksimum `3 × 6 = 18`. Audio menggunakan 4 bus (`Master`, `Ambient`, `SFX`, `UI`) dengan 3 jenis lantai langkah (`Parquet`, `Tile`, `Carpet`).
- Simulasi berjalan di bidang XZ pada 480 langkah per detik dengan tumbukan peka massa, kalibrasi break duel `1,22×` (`6,53 m/s`), serta fisika sabotase **Bola Berat** (~45,1% penurunan laju awal) dan **Bola Putih Kotak** (gerak terguling tersendat dengan belokan acak tiap hantaman sisi, pantulan sudut tidak menentu, lalu jatuh rata & selip berhenti cepat).
- `NineBallRules.cs`, `MatchSession.cs`, `SabotageSystem.cs`, `BilliardAi.cs`, `RivalAvatar.cs`, `ClubBuilding.cs`, `ClubController.cs`, dan `ClubHud.cs` memisahkan aturan, giliran, progres turnamen, AI, dan tampilan secara bersih.

Dari PowerShell di folder proyek, jalankan `python -B assets_py\cek_aset.py` lalu `.\BukaEditor.cmd --check`. Periksa penanda **Impor A-01 A-02 OK**, **Impor A-03 A-04 A-05 A-06 OK**, **Fisika OK**, **Audit Fisika OK**, **Pengukuran OK**, **Aturan 9-ball OK**, **Kontrol OK**, **Duel 2 pihak OK**, **Jelajah OK**, **Klub Penuh OK**, dan **Main siap**.

Untuk bukti visual, buka `tests/CheckViews.tscn` dengan F6 pada editor yang sudah dikompilasi. Empat belas PNG disimpan di `user://preview` atau direktori `CNC_PREVIEW_DIR`. [GitHub Actions](.github/workflows/aset.yml) menguji ulang ekspor Blender dan scene, lalu menyimpan gambar mode Compatibility dan hasil ekspor selama tujuh hari. Proyek utama memakai Forward+.
