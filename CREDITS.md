# Kredit Aset · Cue & Chaos (Tim CNC)

Daftar aset prosedural Blender Python, aset eksternal CC0, dan rujukan desain untuk proyek **Cue & Chaos**.

## 1. Aset Python Blender (5 Model — Buatan Sendiri)

| ID | Skrip Python | Hasil Ekspor GLB | Penggunaan |
| --- | --- | --- | --- |
| A-01 | `assets_py/meja_biliar.py` | `assets/models/meja_biliar.glb` | Meja biliar di P1, P2, P3 |
| A-02 | `assets_py/stik_cue.py` | `assets/models/stik_cue.glb` | Stik pemain, rival, dan pajangan rak |
| A-03 | `assets_py/lampu_gantung.py` | `assets/models/lampu_gantung.glb` | Lampu gantung tiga kap di P1, P2, P3 |
| A-04 | `assets_py/dispenser_skill.py` | `assets/models/dispenser_skill.glb` | Dispenser skill sabotase di P1, P2, P3 |
| A-05 | `assets_py/piala_juara.py` | `assets/models/piala_juara.glb` | Piala Juara pada podium PE (Hall of Fame) |

## 2. Aset Eksternal (14 dari batas maksimum 15 = 3 × 5)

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
| E-13 | `assets/models/characters/character-female-a.glb` | Kenney Mini Characters 2.0 (https://kenney.nl/assets/mini-characters-1) | Model karakter rival AI di P1, P2, P3 |
| E-15 | `assets/models/characters/Textures/colormap.png` | Kenney Mini Characters 2.0 | Tekstur warna model karakter rival E-13 |

Catatan: Suasana latar kafe (`Ambient`) disintesis secara prosedural di kode (`TableSound.cs`) sehingga total aset eksternal adalah **14 berkas** (12 audio + 1 model + 1 tekstur), di bawah batas maksimum 15.

## 3. Inspirasi & Rujukan

- **WPA Rules of Play & Rule Regulations** — acuan aturan 9-ball (kontak pertama, bantalan setelah kontak, break 4 bantalan, aturan 3 bola, push out, 3 foul beruntun).
- **Super Battle Golf** (Brimstone) & **Golf It!** (Perfuse Entertainment) — inspirasi mekanik sabotase `[Q]` dan pengisian daya pukul kasual.
- **Starter Hutan Senja** — pola kontrol FPS, RayCast3D interaksi, struktur audio bus, dan paket aset Kenney CC0.
