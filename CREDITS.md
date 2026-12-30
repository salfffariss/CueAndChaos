# Kredit Aset · Cue & Chaos (Tim CNC)

Daftar aset prosedural Blender Python, aset eksternal CC0, dan rujukan desain untuk proyek **Cue & Chaos**.

## 1. Aset Python Blender (6 Model — Buatan Sendiri)

| ID | Skrip Python | Hasil Ekspor GLB | Penggunaan |
| --- | --- | --- | --- |
| A-01 | `assets_py/meja_biliar.py` | `assets/models/meja_biliar.glb` | Meja biliar di P1, P2, P3 |
| A-02 | `assets_py/stik_cue.py` | `assets/models/stik_cue.glb` | Stik pemain, rival, dan pajangan rak |
| A-03 | `assets_py/lampu_gantung.py` | `assets/models/lampu_gantung.glb` | Lampu gantung tiga kap di P1, P2, P3 |
| A-04 | `assets_py/dispenser_skill.py` | `assets/models/dispenser_skill.glb` | Dispenser skill sabotase di P1, P2, P3 |
| A-05 | `assets_py/piala_juara.py` | `assets/models/piala_juara.glb` | Piala Juara pada podium PE (Hall of Fame) |
| A-06 | `assets_py/karakter_rival.py` | `assets/models/karakter_rival.glb` | Karakter rival manusia dewasa (1,76 m) di P1, P2, P3 |

## 2. Aset Eksternal (12 dari batas maksimum 18 = 3 × 6)

Seluruh aset pihak ketiga berikut berlisensi **Creative Commons Zero 1.0 (CC0)**.

| ID | Berkas di Proyek | Sumber & Pembuat | Penggunaan |
| --- | --- | --- | --- |
| E-01 | `assets/audio/footsteps/footstep_wood_000.ogg` | Kenney Impact Sounds (Kenney Vleugels, https://kenney.nl/assets/impact-sounds) | Langkah lantai parket (P1 Kafe Klasik) A |
| E-02 | `assets/audio/footsteps/footstep_wood_001.ogg` | Kenney Impact Sounds | Langkah lantai parket (P1 Kafe Klasik) B |
| E-03 | `assets/audio/footsteps/footstep_concrete_000.ogg` | Kenney Impact Sounds | Langkah lantai ubin (Lobi, Lorong, P2 Aula) A |
| E-04 | `assets/audio/footsteps/footstep_concrete_001.ogg` | Kenney Impact Sounds | Langkah lantai ubin (Lobi, Lorong, P2 Aula) B |
| E-05 | `assets/audio/footsteps/footstep_grass_000.ogg` | Kenney Impact Sounds | Langkah lantai karpet diredam (P3 VIP, PE) A |
| E-06 | `assets/audio/footsteps/footstep_grass_001.ogg` | Kenney Impact Sounds | Langkah lantai karpet diredam (P3 VIP, PE) B |
| E-07 | `assets/audio/sfx/impactWood_medium_000.ogg` | Kenney Impact Sounds | Ketukan stik dan pantulan rel |
| E-08 | `assets/audio/sfx/impactGeneric_light_000.ogg` | Kenney Impact Sounds | Benturan bola dan jatuh ke lubang |
| E-09 | `assets/audio/sfx/doorOpen_1.ogg` | Kenney RPG Audio (https://kenney.nl/assets/rpg-audio) | Pembukaan pintu koridor P1–PE |
| E-10 | `assets/audio/sfx/handleCoins.ogg` | Kenney RPG Audio | Ambil skill, aktivasi sabotase, dan sorotan piala |
| E-11 | `assets/audio/ui/click1.ogg` | Kenney UI Audio (https://kenney.nl/assets/ui-audio) | Klik menu dan detak 5 detik terakhir |
| E-12 | `assets/audio/ui/switch3.ogg` | Kenney UI Audio | Saklar lampu dan nada peringatan foul |

Catatan: Karakter rival awalnya direncanakan memakai model mini Kenney (`E-13`/`E-15`), lalu ditingkatkan menjadi model buatan sendiri `A-06 karakter_rival.py` agar proporsinya setinggi manusia dewasa (1,76 m) dan selaras dengan tema biliar retro. Suasana latar kafe (`Ambient`) disintesis secara prosedural di `TableSound.cs`. Total aset eksternal kini **12 berkas audio CC0**, jauh di bawah batas maksimum `3 × 6 = 18`.

## 3. Inspirasi & Rujukan

- **WPA Rules of Play & Rule Regulations** — acuan aturan 9-ball (kontak pertama, bantalan setelah kontak, break 4 bantalan, aturan 3 bola, push out, 3 foul beruntun).
- **Super Battle Golf** (Brimstone) & **Golf It!** (Perfuse Entertainment) — inspirasi mekanik sabotase `[Q]` dan pengisian daya pukul kasual.
- **Starter Hutan Senja** — pola kontrol FPS, RayCast3D interaksi, struktur audio bus, dan paket aset Kenney CC0.
