# Twin Wings | Cetakan dunia permainan

These are editable **Bahasa Malaysia** alternatives, not replacements for the English artwork. Players select language in the lobby before the scene is constructed. The resource selector does not travel over the network. The original game packets, English materials, numbered sockets, authored UV coordinates and 3D interactions remain unchanged.

- `nightworks_ms.py` builds `Assets/Resources/NightWorks/SurfacesBM.png` and emits the 43 original UV regions in `uv.json`. Its solo three-switch note is intentionally unused in multiplayer. Do not change the order on the solo note unless the puzzle is also changed.
- `shoplabels_ms.py` builds `Assets/Resources/ShopLabelsBM.bytes` as a **plain PNG**. It keeps the 41 ordered finish swatches of the v12 shop-access mesh. The BM decal sheet replaces only the decoded labels, not the geometry or recorded UVs.
- `BreakerWayfindingBM.svg` and `CardWayfindingBM.svg` are the two editable G/02 and G/03 face plates. Render each to a 768 by 160 px PNG of the same base name in `Assets/Resources`. Never mirror the decal: the mesh already has an upright UV island.

## Rebuilding the print sheets

Use Python 3 with Pillow and NumPy. Set NIGHT_FONTS to the local font directory containing
`barlow-condensed/BarlowCondensed_700Bold.ttf`, `inter/Inter_700Bold.ttf`, `dm-mono/DMMono_400Regular.ttf`, and `caveat/Caveat_700Bold.ttf`. Install Inter on the computer rendering the SVGs. Fonts are not needed in-game.

From the Unity project root, with the editor closed:

```sh
python3 ArtSources/BahasaMalaysia/nightworks_ms.py
python3 ArtSources/BahasaMalaysia/shoplabels_ms.py
inkscape ArtSources/BahasaMalaysia/BreakerWayfindingBM.svg --export-type=png --export-filename=Assets/Resources/BreakerWayfindingBM.png
inkscape ArtSources/BahasaMalaysia/CardWayfindingBM.svg --export-type=png --export-filename=Assets/Resources/CardWayfindingBM.png
```

Check both languages in separate browser tabs. At the Dispatch pass stand, verify “PAS PENYELENGGARAAN” and “MAINTENANCE PASS”. Inspect “PINTAS” / “BYPASS” at the Cinema Walk lever and “TAHAN E” / “HOLD E” at the B1 crank. Compare tools, positions, codes and order in each tab. The controls and room must remain identical.

## Text not intended for translation

Cinema Walk, Style & Tech, Dispatch, Night Works, retail names, product packaging and film-poster titles are proper names. Existing bilingual public signs, CCTV hardware legends, visitor records and the KELUAR arrows remain as printed in Galeri Seri. Hardware codes (G, L2, B1, A/B/C, AC, AHU, CCTV), serials and controls are not translated. UI text, captions, PA audio, room controls and mission narration are managed separately.
