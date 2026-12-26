# Pengukuran gerak bola di Kafe Klasik

Pada laju 0,50 m/s, bola yang sudah menggelinding kini menempuh **1,00 m dalam 4,00 detik**. Di [versi sebelumnya](https://github.com/salfffariss/CueAndChaos/commit/e9839939551feeba1dbb887ef767b7394b20c1b5) bola yang sama berhenti setelah 0,31 m dalam 1,26 detik. Selisih ini paling terasa menjelang akhir pukulan.

Angka di bawah berasal dari simulasi Godot 4.7.2 .NET di meja latihan 2,20 × 1,10 m. Parameter mengacu pada literatur. Belum ada pengukuran langsung pada kain, bantalan, atau bola di meja fisik tertentu.

## Coba langsung

1. Saat menjelajah, dekati dan arahkan titik tengah layar ke meja. Tekan **1** untuk menyiapkan tutorial. **Tab** memudahkan pengamatan dari atas.
2. Aktifkan **F3**, lalu tekan **F4** saat penghitung pukulan masih nol. Game memukul lurus pada 50%. Tunggu sampai semua angka berhenti berubah.
3. Tekan **R** lalu **F4** untuk mengulang. Untuk menguji break 100%, tekan **2** lalu **F4**. Nomor selain 1 dan 9 bisa bertukar tempat. Semua bola memiliki massa dan radius yang sama.
4. Biarkan F3 aktif saat bermain biasa untuk membandingkan pukulan manual. Tekan F3 lagi untuk menyembunyikan data.

**Laju awal** diambil saat stik menyentuh bola. **Laju putih** adalah laju saat ini. **Jarak putih** menjumlahkan perpindahan pusat bola di atas kain tiap 1/480 detik, sehingga belokan di tengah satu langkah hanya terukur secara pendekatan. **Waktu putih** dihitung sampai perpindahan terakhir putih, termasuk bila sempat diam lalu terdorong lagi. **Total meja** dihitung sampai seluruh bola berhenti dan animasi kantong selesai. Jeda dan pengisian daya tidak dihitung.

## Hasil perbandingan

Setiap pasangan menggunakan posisi, arah dan laju awal yang sama. Kolom durasi menunjukkan total waktu meja dalam detik simulasi. Jarak menunjukkan lintasan bola putih. Pada tiga uji pertama bola putih sudah menggelinding tanpa selip dan tidak menyentuh bantalan. Pada empat uji berikutnya bola putih dipukul di tengah dari posisi awal tanpa bola objek. Dua uji terakhir memakai susunan permainan.

| Skenario | Laju awal (m/s) | Jarak lama (m) | Jarak baru (m) | Durasi lama (s) | Durasi baru (s) |
| --- | ---: | ---: | ---: | ---: | ---: |
| Gelinding bebas | 0,250 | 0,085 | 0,250 | 0,65 | 2,00 |
| Gelinding bebas | 0,500 | 0,312 | 1,000 | 1,26 | 4,00 |
| Gelinding bebas | 0,700 | 0,576 | 1,960 | 1,70 | 5,60 |
| Meja kosong, 25% | 1,1875 | 1,450 | 2,082 | 2,64 | 4,72 |
| Meja kosong, 50% | 2,255 | 3,354 | 3,959 | 3,68 | 6,18 |
| Meja kosong, 75% | 3,6425 | 5,644 | 5,206 | 4,44 | 6,85 |
| Meja kosong, 100% | 5,350 | 7,961 | 6,927 | 4,96 | 6,97 |
| Tutorial, 50% | 2,255 | 0,383 | 0,729 | 2,96 | 4,69 |
| Break 9-ball, 100% | 5,350 | 1,297 | 1,745 | 3,30 | 5,95 |

Di tutorial, putih bergerak sampai detik 2,60. Bola lain masih bergerak sampai detik 4,69. Pada pukulan kuat di meja kosong, bantalan dan selip mengambil lebih banyak energi di awal. Meski total lintasan bisa lebih pendek, gerakan pelan di akhir bertahan lebih lama.

## Cara menghitungnya

- **Pukulan.** Untuk daya `p` dari 0 sampai 1, laju awal tetap `0,44 + 2,35p + 2,56p²` m/s. Dengan begitu perbandingan mengisolasi perubahan fisika. Batas 5,35 m/s dipilih untuk latihan. Sebagai pembanding, [Dr. Dave mencatat rentang kecepatan pukulan](https://drdavepoolinfo.com/faq/speed/typical/) dengan break sangat kuat mencapai 11–13 m/s.
- **Selip.** Pukulan tepat di pusat memulai gerak tanpa putaran. Dengan koefisien gesek 0,20, perlambatan translasi saat selip sebesar 1,962 m/s². Gesekan juga memutar bola. Untuk bola pejal dengan momen inersia ⅖ mR², laju saat mulai menggelinding mencapai 5/7 laju awal jika belum ada tumbukan. Model memakai diameter 57,15 mm dan koefisien restitusi antarbola 0,961. [Rentang parameter bola dan kain pool](https://drdavepoolinfo.com/faq/physics/physical-properties/) dan [perhitungan selip Dr. Dave](https://drdavepoolinfo.com/technical_proofs/new/TP_B-6.pdf) menjadi acuan.
- **Gelinding.** Model lama menerapkan perlambatan `0,335 + 0,20v` m/s² dan berhenti pada ambang 0,014 m/s. Pada 0,50 m/s, nilai awalnya mencapai 0,435 m/s². Model baru memakai 0,125 m/s² saat gelinding murni dan menghitung sisa waktu sampai berhenti. Rasio perlambatan terhadap gravitasi sekitar 0,0127, dalam [rentang pool 0,005–0,015](https://drdavepoolinfo.com/faq/physics/physical-properties/). Sebagai pembanding lintas jenis meja, [Mathavan, Jackson dan Parkin, hlm. 790](https://drdavepoolinfo.com/physics_articles/ajp_09_hsv_article.pdf#page=3) mengukur 0,124–0,126 m/s² pada **snooker**.
- **Tumbukan.** Impuls antarbola bekerja sepanjang garis antarpusat. Putaran yang tersisa memungkinkan putih terus maju setelah kontak. Saat mengenai bantalan, komponen laju tegak lurus berbalik dengan faktor 0,70 dan komponen putaran terkait dihilangkan. Setelah selip, uji tegak lurus menghasilkan 0,463 m/s dari 0,926 m/s, sesuai [perkiraan kehilangan sekitar separuh laju](https://drdavepoolinfo.com/faq/speed/cushion-change/). Pantulan miring tetap pendekatan. Deformasi karet, gesekan tangensial antarbola, spin samping dan lompatan belum dimodelkan.

### Mengapa 0,50 m/s bisa memberi dua hasil?

Bila bola sudah menggelinding, waktu berhenti mengikuti `t = v/a` dan jarak `s = v²/(2a)`. Lajunya melewati 0,375, 0,250 dan 0,125 m/s pada detik 1, 2 dan 3. Bila bola baru dipukul tepat di tengah pada 0,50 m/s, ia selip sekitar 0,073 detik, lalu mulai menggelinding pada 0,357 m/s. Godot mengukur total **2,93 detik dan 0,54 m** untuk kasus kedua.

## Mengulang uji otomatis

Dari direktori proyek di PowerShell, jalankan `.\BukaEditor.cmd --check`. Untuk menyimpan data CSV ke folder sementara, jalankan perintah berikut.

```powershell
$env:CNC_MEASURE_CSV = Join-Path $env:TEMP "CueAndChaos-ukur.csv"
.\BukaEditor.cmd --check
Import-Csv -LiteralPath $env:CNC_MEASURE_CSV | Format-Table
Remove-Item Env:CNC_MEASURE_CSV
```

[MeasureRoll.cs](../tests/MeasureRoll.cs) menghitung 12 skenario serta satu uji bantalan. Uji bebas memeriksa jarak dan laju terhadap persamaan dengan toleransi 0,5 mm dan 0,5 mm/s serta waktu dalam dua langkah simulasi (4,17 ms). Uji juga mencocokkan angka F3 dengan catatan posisi tiap langkah. [CheckPhysics.cs](../tests/CheckPhysics.cs) memeriksa agar energi kinetik translasi dan rotasi tidak meningkat selama gerak. [CheckPlay.cs](../tests/CheckPlay.cs) menguji tombol, kontrol sensitivitas, jeda, dan kedua pukulan F4.
