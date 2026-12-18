# Night shift case masters

- Guard: the two photographed-in-game v16 shop plates, five independently rendered poses, and composer produce the two archived 5-frame strips. Run `python build_archive.py` in this folder with Pillow/numpy; the original compressed contact sheets retain the existing Unity GUIDs.
- Screening: two original cinema renders, Blender auditorium generator, compositor and PCM motor synthesizer. Run `python build_media.py` in this folder with Pillow, NumPy and DejaVu Mono fonts to regenerate the atlas and motor loop.
- Projector: open `CSG-K35-assets.blend` in Blender to edit the original projector, reel tins and small evidence props. The .blend file is not required for play. `model.py`, `atlas.py` and `package.py` are original reference build scripts.
- The tests and authoring source files in the Guard/Screening authoring folders are not built into the player's Unity assembly. No objects alter the saved ending count.
