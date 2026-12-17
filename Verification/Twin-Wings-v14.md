# Last Shutter: Twin Wings v14 | Rekod penamat berdua

Karya Risterz

Buka **Cloudflare\\Play Twin Wings.cmd**. Pada menu mod berdua, lihat **Pengakhiran** (English: **Endings**). Lobi menunjukkan kiraan setiap pemain, daripada 0/3 hingga 3/3.

- Dua laluan keluar dan satu pengakhiran rahsia dikira. Mengulangi pengakhiran yang sama, kalah atau bermain solo tidak menambah kiraan.
- Rekod disimpan dalam profil pelayar pada alamat permainan yang sama. Nama samaran yang sama dalam profil pelayar lain tidak membawa rekod. Mod peribadi dan pelayar yang tidak membenarkan storan mungkin tidak menyimpan rekod selepas ditutup.
- Permainan mula merekodkan pengakhiran dalam v14. Tiada rekod lama dibuat-buat daripada v13.
- Jika tab lama masih terbuka, muat semula kedua-dua tab, kemudian cipta atau sertai bilik baharu. Dalam syif yang sedang berjalan, biarkan tab terbuka jika sambungan terputus sebentar.
- Panduan penuh: **Cloudflare\\START-HERE.md**. Versi asal pemain tunggal berada di folder berasingan dan tidak diubah.

## Binaan dan pemeriksaan

- Unity 6000.7.0f1, WebGL. Binaan pada CPU dengan grafik dimatikan dan Unity Null Device. Semua ujian visual menggunakan pelayar di cloud.
- Pengiraan hasil co-op dibuat selepas keputusan sebenar disahkan oleh permainan. Pemain menyimpan rekod masing-masing, manakala lobi hanya berkongsi nombor 0–3 dengan pasangannya.
- Binaan keluaran sebenar lulus 276 semakan dalam dua pelayar, termasuk 0/3 untuk profil baharu, 1/3 berbanding 3/3 bagi dua profil berasingan, pilihan BM/EN dan sesi bersambung semula. Penilaian 1/3 berbanding 3/3 menggunakan rekod simulasi bagi mengasingkan ujian paparan.
- Dalam binaan QA daripada kod sumber yang sama, dua pelayar mencatat urutan sebenar **0/3 → 1/3 → 1/3 → 3/3** selepas kedua-dua pemain melepasi laluan pertama, mengulanginya dan kemudian melepasi laluan kedua dengan pengakhiran rahsia. 701 keadaan dua pemain sepadan. Rekod kekal selepas keluar, muat semula dan masuk ke bilik baharu. Satu langkah tambahan pada pelayar ujian ketiga tamat masa apabila skrip membaca kod bilik lama yang tersembunyi; ia tidak membatalkan kemenangan, kiraan atau penyertaan semula yang sudah disemak.
- 71 semakan kekalahan sebenar dan 5 semakan tamat solo tidak menambah kiraan. Ujian pakej merangkumi 16 semakan pelayar/plugin, 8 semakan relay Node dan laluan Cloudflare Worker setempat. Kawalan bantu pergerakan hanya ada dalam binaan QA, bukan dalam permainan yang dipasang.
- Semakan pemasangan meliputi semua 884 fail berpakej, 64 fail laman dan 17 fail WebGL. Tetapan grafik dan laluan pelancar 127.0.0.1:41278 kekal sama apabila port tersedia.
- Tiada penerbitan awam. Versi sebelum kemas kini dilindungi di salinan pemulihan yang telah disemak.

## SHA-256

- Pakej permainan: 35de3b7b5fcd6eb097288a4c8e5dc07d796c94def32ebd84efcefe3694028f0e
- Pakej kod v14 RC2: ece99cbfb26218e0912c4a3352dffa19761ebe8d49731e1e3b6595951d8462ff
- Pakej sebelumnya v13: 70709a3bf0d8d8d02752e5377716f6bac55a842e0098eed40388117bf1ea8bd5
- Pakej pemulihan sumber: ca436929e28f0c2de59c258e446ec38909cbf534c70b8a6753de2c51c455d8bc
