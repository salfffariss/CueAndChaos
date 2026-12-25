# Cue & Chaos · A-01 dan A-02

Sumber model prosedural untuk Godot 4.7.2 .NET. Semua ukuran dalam meter. Jalankan perintah dari direktori yang memuat project.godot.

- A-01 memakai titik asal di lantai, panjang 2,50, lebar 1,40 dan tinggi 0,85. Tinggi kain 0,795. Pusat lubang sudut di X ±1,126 dan Z ±0,576 di Godot. Lubang samping di X 0 dan Z ±0,576.
- A-02 panjang 1,47, diameter maksimum 0,032. Pivot di ujung kapur menghadap +X. TableView mengatur posisi stik dan mengangkat ujung belakang ketika mendekati rel.

## Proses Blender

Gunakan PowerShell. Pastikan Blender 5.2 terpasang di lokasi berikut atau sesuaikan variabelnya.

    python .\assets_py\cek_aset.py
    $blender = 'C:\Program Files\Blender Foundation\Blender 5.2\blender.exe'
    & $blender --background --factory-startup --python-exit-code 1 --python .\assets_py\meja_biliar.py -- --blend
    & $blender --background --factory-startup --python-exit-code 1 --python .\assets_py\stik_cue.py -- --blend

Kedua skrip menggunakan geometri.py. Ekspor GLB menuju assets/models/. Opsi --blend juga menyimpan sumber Blender di assets_py/ yang dikecualikan dari impor Godot. Regenerasi memperbarui file hasil ekspor bernama sama. Simpan salinan bila pernah mengedit hasil ekspor secara manual.

## Integrasi

Ruang latihan memuat satu instance `scenes/BilliardSet.tscn` pada `TableAnchor` dengan posisi lokal nol dan skala 1. Blok acuan ScaleBlock disembunyikan. Skrip TableView memasang bola dan menampilkan stik ketika membidik.

Pusat dan ketinggian bidang kain mengikuti geometri Blender. Pada bidang XZ Godot, enam bantalan memiliki sisi dalam di X ±1,10 dan Z ±0,55. Periksa juga bagian serong di dekat mulut lubang ketika mengubah profil. Jangan menutup bagian tengah gelang kantong saat mengekspor ulang. Tes Python memeriksa ruang jatuh sampai ketinggian 0,60 m.

## Verifikasi impor

Jalankan Godot .NET dari folder proyek dengan argumen `--headless --path . --build-solutions --quit` lalu `--headless --path . res://tests/CheckModels.tscn --quit-after 90`. Tes memeriksa aset hasil impor di ruang latihan, material, visibilitas dan dimensi lokal kedua model, termasuk posisi pivot dalam toleransi 1 mm. Cari pesan `CNC | Impor A-01 A-02 OK`. Tes tidak menguji tumbukan atau jalannya pertandingan.
