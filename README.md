# Cue & Chaos

Prototipe biliar 3D untuk Godot .NET. Di ruang latihan Kafe Klasik, periksa meja enam lubang dan stik dari kamera perspektif atau dari atas. Kisi lantai memiliki jarak satu meter.

| Tombol | Fungsi |
| --- | --- |
| Tab | Tukar kamera dan tampilkan kisi saat melihat dari atas |
| Esc | Keluar dari pratinjau |

## Menjalankan proyek

1. Pasang Godot 4.7.2 edisi **.NET**, .NET SDK dengan dukungan target `net8.0`, serta runtime .NET 8.
2. Impor `project.godot`. Tunggu sampai kedua model selesai diimpor.
3. Pilih **Build**, lalu tekan **F5**. Untuk Windows tersedia `BukaEditor.cmd` jika lokasi editor sesuai atau variabel lingkungan `GODOT_EXE` sudah disetel.

Proyek menyertakan dua GLB pratinjau sehingga Blender tidak diperlukan untuk membuka scene. Keduanya dibuat dari perhitungan geometri yang sama dengan skrip Python melalui penulis GLB terpisah. Untuk membuat ulang model beserta sumber `.blend` dengan Blender, ikuti [prosedur ekspor](assets_py/PROSES.md).

## Aset

| Sumber | Ukuran dan titik asal |
| --- | --- |
| [A-01 · Meja biliar](assets_py/meja_biliar.py) | 2,50 × 1,40 × 0,85 m. Titik asal di tengah alas pada lantai. |
| [A-02 · Stik cue](assets_py/stik_cue.py) | Panjang 1,47 m. Titik asal di ujung kapur, arah pukulan +X. |

`scenes/BilliardSet.tscn` menyatukan kedua GLB di `TrainingRoom/TableAnchor`. Blok acuan `ScaleBlock` tetap tersembunyi. Posisi stik untuk pemeriksaan skala. Fisika, bola, aturan pertandingan dan multiplayer belum diimplementasikan.

## Pengujian

Jalankan `python assets_py/cek_aset.py` untuk memeriksa ukuran, bentuk segitiga, jumlah bantalan dan jalur jatuh vertikal di enam lubang. Pengujian ini hanya memakai pustaka standar Python.

Sesudah build, jalankan `res://tests/CheckModels.tscn` dengan **F6** dari editor atau gunakan `BukaEditor.cmd --check` di Windows. Tes C# mengukur model yang diimpor, memeriksa material, titik asal dan visibilitas. Periksa keluaran `CNC | Impor A-01 A-02 OK`.

Jalankan `res://tests/CheckViews.tscn` dengan **F6** untuk menguji pergantian kedua kamera dan menyimpan gambar ke `user://preview`. Tes ini memerlukan renderer aktif. [Alur pengujian GitHub Actions](.github/workflows/aset.yml) menyimpan hasil ekspor Blender serta gambar kedua kamera selama tujuh hari. Render di runner menggunakan mode Compatibility. Buka proyek secara lokal untuk memeriksa pencahayaan Forward+.
