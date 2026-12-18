# Galeri Seri: the midnight tenants

Twenty-four fictional shops for Last Shutter: Twin Wings. The old shop keys are kept only for Unity paths, mesh names and game-state compatibility, not as the characters displayed to players. The game needs no external fonts or downloads for these designs.

- `roster.json` links every outlined vector sign master to its Unity resource and enamel frame colour. Render each SVG to **1200 x 256** and retain the adjacent, original Unity .meta; do not rename a resource.
- `*/tiles/` and `tiles.json` are the final shelf labels, product labels and exact material swatches on 5 existing UV atlases. After refreshing an atlas from a historic model source, run `python ArtSources/ParodyBrands/restore_tiles.py` (Pillow) to re-apply these fictional labels and pigments. The script makes no changes to UVs or geometry and does not require fonts or Blender.
- `style/model-src/` contains the fitted EastOuter Blender master/exporter and EastNorth packet builder. Its generated stock solids are already imported into the game. Do not overwrite the other tenant atlas regions.
- `ArtSources/ParodyDirectory/refresh_legacy_panels.py` rebuilds only the eight occupied tenant tiles in Corridor/Signs.png from the current storefront masters.

All route, language, owner-credit, progress and exit identifiers remain in place.
