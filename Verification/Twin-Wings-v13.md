# Last Shutter: Twin Wings v13 | Bahasa Malaysia
Made by Risterz • Karya Risterz

## Mula bermain
1. Buka **Cloudflare/Play Twin Wings.cmd**. Biarkan tetingkap arahan terbuka semasa bermain. Jangan buka fail HTML terus.
2. Pilih **Bahasa Malaysia** atau **English** di lobi. Pelayar baharu memaparkan Bahasa Malaysia. Jika anda pernah memilih English, pelayar akan mengingati pilihan itu sekiranya storan dibenarkan.
3. Pilih **Main solo** atau **Cipta bilik peribadi**. Untuk bermain berdua pada komputer ini, buka pautan jemputan dalam tetingkap kedua. Pemain kedua boleh menggunakan bahasa lain tanpa mengubah bahasa pemain pertama.
4. Untuk menukar bahasa selepas menyertai bilik, kembali ke lobi dahulu. Permainan akan memuat semula paparan supaya tulisan pada papan tanda sepadan dengan bahasa pilihan. Jika tab versi terdahulu masih dibuka, muat semula kedua-dua tab sebelum mencipta bilik baharu.
5. Untuk panduan lengkap, buka **Cloudflare/START-HERE.md**. Petunjuk penyelesaian tugasan ada di bawah bahagian kawalan.

Pautan tempatan 127.0.0.1 hanya untuk komputer ini. Tiada penerbitan awam. Versi asal untuk seorang pemain kekal dalam folder berasingan.

## Apa yang diterjemahkan
Lobi, menu utama dan jeda, kawalan, panduan misi, petunjuk interaksi, rekod, peta, mesej rakan, paparan CCTV, teks adegan, keputusan dan pengumuman penutupan. Papan petunjuk serta cetakan tugasan menggunakan aset BM yang berasingan apabila diperlukan. Nama kedai, kod lokasi dan nombor teka-teki dikekalkan.

## Release verification | RC2
- Existing multiplayer project updated in place. Original solo project and historical backup verified separately. No network deployment or change to gameplay authority.
- Local user-facing entry: Cloudflare/Play Twin Wings.cmd. The raw Unity WebGL export is not the multiplayer launcher.
- Unity 6000.7.0f1; CPU-only batch builds with graphics disabled and Null Device. Browser rendering and multiplayer verification performed in the cloud. The diagnostic export is not installed.
- Client, lobby and relay all identify build 13; mixed old and new windows must reload. The language is local and is not sent as part of room state.
- Exact shipping content: 64 website files, 3 WebGL bodies in 10 verified pieces, 17 Unity export files, 52 non-site source updates. Restored all ten QA-only source slots to production values before release compilation.
- Browser gate: 90 lobby/layout checks including English and BM at widths 320, 390, 1280 and 1440; real keyboard gameplay was tested separately on desktop browsers. The narrow-width lobby checks are not a claim of mobile gameplay support.
- Exact stock: 30 paired checks with a BM host and English guest (158 replicated states), including the west escalator, Dispatch pass and journal. Another 38 with the languages reversed (122 replicated states), including the POPULAR memo, a deliberate host disconnect, full rejoin and further progress at Watsons. Both language selections and the shift seed persisted.
- Private QA build from the same source: separate controlled paths verified the south exit (154 checks), B1 exit (131), CCTV relay (69) and Lift 04 (44). The paired traces agreed on all 791 replicated states in those runs. The solo caption tests verified the seven timed cues of the closing announcement in order in both languages. These diagnostic paths are not full unaided playthroughs of the shipping game.
- The original 83-field gameplay state carries no language preference. Individual seats loaded the matching English or Malay announcement packet. Node and a local-only Worker independently retained 36 reference game-rule snapshots, tested stale-build rejection, held seats and rejoin.
- Known pre-existing map detail: the locker marker can cover part of the MACHINES label, as in v12. In the English solo directory, the final letter of DIRECTORY can be clipped. Neither issue was introduced by the language change.
- Verification scope is finite; this is not a claim that every hardware, browser or gameplay combination was tested.

## SHA-256
- Shipping ZIP: 70709a3bf0d8d8d02752e5377716f6bac55a842e0098eed40388117bf1ea8bd5
- Authoring patch: 8912e7129f37727a47e8261b736402f7b4f56a6aa549a17fd2b46802e3699dbe
- Prior v12 release: 3c3e04991ca3add95df064e381eec11e852865223d1ff13512621439954c97e0
- Launcher: de0522e15adb30ed837c405e33a9e81f237d6a9128068f1aa75daf81aaf0eacd
