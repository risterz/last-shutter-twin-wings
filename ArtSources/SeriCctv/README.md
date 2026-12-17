# Galeri Seri / CCTV operator stations

Original modular CCTV art for Last Shutter: Twin Wings. A gasketed joystick
with a rubber bellows, knurled grip and separate thumb pushbutton sits beside
six raised, screen-printed camera keys at Security. An original local night-log
booklet with thick leaves, wire binding and a pencil replaces the old stack of
rectangles. Each Medan Selera relay gets only the authored station's assigned
A+B or C labels, a pad-mounted microphone, and a small auxiliary display.

The [Axis TU9001 control board](https://www.axis.com/products/axis-tu9001-control-board)
was used as a reference for plausible industrial modularity (separate joystick,
keypad and display), not as a model, texture, label or logo source. All product
geometry, print plates, log and finishes in this directory are original.

## Physically built and drive-only

At startup the existing Security and Medan Selera directors construct a
no-collider auxiliary switcher model anchored to their existing desktops.
The petite display lamps and label self-illumination do not add any realtime
lights. The new LCD in each unit reuses the **same Material** and therefore
the exact active RenderTexture as its original in-world screen. The screen and
LCD tally use the same exclusion layer as the old screen. No new camera,
RenderTexture, capture cadence, request, object interaction or quest state
is created. The display has an independent physically printed standby cue
and numbered status strip. Old-screen and control behavior stays as before:
E to view/leave Security, Q or Right for next, Left for previous, scroll
to cycle, R for radio; hold E on the authorized Selera desk only.

## Authoring

The three .blend files have metre-scale meshes with layered solid housings,
fully modeled bevels and approved slot names. Open from their original path
to resolve the procedural art textures at `../../Assets/Resources`. The LCD
in the Blender file is a stock appearance, not a baked in-game camera
frame. Unity assigns existing material templates by `SC_Shell`, `SC_Lcd`
and `SC_Digits`; no materials are imported from the prefab, so these three
mesh names and 1 submesh per slot are required. Low and High share authored
silhouette topology without a quality-dependent placement change.

To produce new candidate files without replacing the checked-in assets:
```
python ArtSources/SeriCctv/atlas.py --meta Assets/Resources/Corridor --out Temp/Cctv
blender -b --factory-startup --python-exit-code 1 -P ArtSources/SeriCctv/model.py -- --out Temp/Cctv --proof Temp/Cctv --blend Temp/Cctv/Edited
```
Texture generation requires Python Pillow, NumPy and SciPy plus DejaVu Sans
and Sans Mono installed at standard system font paths. FBXs export in metres
with `-Z` forward, `Y` up, Blender raw `+Y` into the rear of the console,
`+Z` up. Keep the installed Unity .meta GUIDs when replacing assets. Do not
add mesh colliders, extra monitors sampling independently, lights or input
bindings to these art files.

Runtime uses baked main material maps with modest print emissivity and one
separate tightly scoped digit strip; no post processing or shader passes
are added. Main build imports are verified by `SeriCctvControl.VerifyForBuild`.
