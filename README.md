# Cue & Chaos

Prototipe biliar 3D di Kafe Klasik. Pemain mulai dengan kamera orang pertama di dekat meja. Latihan dimulai dengan bola putih serta bola 1, 2, 3 dan 9. Susunan 9-ball penuh tersedia di meja yang sama. Tujuan latihan adalah membiasakan diri dengan arah, tenaga pukulan dan pantulan.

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
| 1 / 2 / R | Susunan tutorial, susunan 9-ball, atau ulangi susunan aktif |
| Esc | Jeda atau lanjut. Saat jeda geser sensitivitas, tekan R untuk mengulang atau Q untuk keluar |
| F3 | Tampilkan atau sembunyikan pengukuran pukulan |
| F4 | Saat F3 aktif dan susunan masih baru, jalankan pukulan lurus 50% di tutorial atau 100% di 9-ball |

Lingkaran putih menandai perkiraan kontak. Garis pendek emas menunjukkan arah awal bola objek. Garis bidik berubah jingga bila bola pertama yang diprediksi berbeda dari target. Saat bola bergerak, pukulan berikutnya diblokir. Latihan selesai saat seluruh bola objek masuk. Ini belum menerapkan keputusan wasit pertandingan seperti kemenangan sah lewat bola 9, tiga foul, push out atau pergantian giliran. Rival, multiplayer, perpindahan antarruang dan sabotase juga belum tersedia.

## Mengatur bidikan dan mengukur gerak bola

Tekan **Esc** saat menjelajah untuk mengatur kecepatan menoleh atau di meja untuk mengatur sensitivitas bidikan. Kedua nilai disimpan terpisah. Geser pengatur sensitivitas atau gunakan **← / →** untuk mengubahnya antara 25% dan 200% per 5 poin. **Home** mengembalikan 100%. Nilai tersimpan di `user://controls.cfg` saat slider dilepas, jeda selesai atau game ditutup. Sensitivitas bidikan berlaku untuk gerak mendatar mouse di kamera stik dan koreksi sudut lewat tombol. Di tampak atas, titik yang ditunjuk mouse tetap menentukan arah secara langsung.

Dari posisi awal, arahkan titik ke meja lalu tekan **1**, **F3**, dan **F4**. Tidak perlu menahan klik. Pada pukulan uji 50%, laju awal putih sekitar 2,255 m/s. Bola putih menempuh sekitar 0,73 m dan seluruh meja berhenti sekitar 4,69 detik sesudah kontak stik. Ulangi lewat **R** lalu **F4**, atau tekan **2** lalu **F4** untuk break 9-ball. F3 juga mengukur pukulan manual. Lihat [hasil sebelum dan sesudah beserta model fisika](docs/fisika.md).

## Implementasi dan pengujian

- [Walker.cs](scripts/Walker.cs) mengendalikan CharacterBody3D dengan tinggi mata 1,60 m, kecepatan jalan 4 m/s dan lari 6,5 m/s. RayCast3D memeriksa arah pandang terhadap meja dan area persis di atas permukaannya. Dinding, perabot dan meja memiliki bentuk tabrakan terpisah dari simulasi bola.
- [Model meja dan stik](assets_py/PROSES.md) dibuat dengan skrip Python Blender. Enam mulut lubang dipasangkan dengan profil rel di [TablePhysics.cs](scripts/TablePhysics.cs).
- Simulasi berjalan di bidang XZ pada 480 langkah per detik. Perhitungan kontak memperhitungkan waktu benturan dalam sublangkah. Putaran dan jatuh ke kantong digambar dalam 3D. Gesekan saat selip dan saat menggelinding dihitung terpisah. Pukulan masih mengenai pusat bola, tanpa pilihan spin samping, pukulan bawah atau lompatan.
- `TablePhysics.Shot` memisahkan target awal, kontak pertama, pantulan, bola masuk dan lintasan garis kepala dari keputusan aturan pertandingan. Nomor di atas bola membantu pembacaan saat berhenti.
- Bunyi langkah, stik, tumbukan bola, bantalan dan kantong disintesis oleh `TableSound.cs`. Material, perabot dan shader dibuat dalam proyek.

Dari PowerShell di folder proyek, jalankan `python -B assets_py\cek_aset.py` lalu `.\BukaEditor.cmd --check`. Periksa penanda **Impor A-01 A-02 OK**, **Fisika OK**, **Pengukuran OK**, **Kontrol OK**, **Jelajah OK** dan **Main siap**. Tes memeriksa satu putaran jalan keliling meja, lari, lompatan, tabrakan dengan perabot, keluar dan kembali ke meja, semua lubang, benturan, 64 pukulan kuat, jarak dan durasi gelinding, penyimpanan sensitivitas, perpindahan kamera, batal, pot serong, jeda, penempatan dan break.

Untuk bukti visual, buka `tests/CheckViews.tscn` dengan F6 pada editor yang sudah dikompilasi. Empat belas PNG disimpan di `user://preview` atau direktori `CNC_PREVIEW_DIR`. [GitHub Actions](.github/workflows/aset.yml) menguji ulang ekspor Blender dan scene, lalu menyimpan gambar mode Compatibility dan hasil ekspor selama tujuh hari. Proyek utama memakai Forward+.
