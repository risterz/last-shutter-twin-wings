# Galeri Seri • Service Lift 04

Dimensioned original 3D parts for the ground-level (G) face of the service lift. These replace the old painted facsimiles on the same four leaves. The badge reader is still on the East leading leaf at the same bank and the hall badge interaction stays the old one. Nothing changes B1’s quest or the separate return lift.

## What was modeled

- Four 62 mm folded-and-rebated door leaves with tinted steel backs. The real staggered meeting seam has a dark brush strip; engraved identification, removable kick plates, machine screws and vent lips provide scale.
- Dull-steel machined sill and guides; removable black-glass arrival indicator, raised radial call button, turn-cut retaining ring and red call halo.
- Hairline brushing, asymmetric caster-height scuffs, anodized edging and wear, all authored as original base/metal-smooth/normal atlases. No manufacturer's logos, type artwork or textures were copied.
- Reference for material choice and control layout: [Schindler Linea 100 modernization fixtures](https://au.schindler.com/en/elevators/modernisation/renew/schindler-3300-package.html). The Galeri Seri dimensions, label design, fabrication and colors are fiction.

## Runtime

The model attaches to ShopperAlcove's existing transform parents. Original rail/drift motion, collider guard, call coordinate, journal, cabin, chase, light fade, film shots, replay and control/data paths stay untouched. Only the indicator sees the already-authored absolute film time: idle G, 2 until .142 s, 1 until .284 s, then G. The original door motion begins at .42 s. The halo lights during the two in-transit states and has no scene light or flashing effect. Returning to an older time recomputes the displayed state. The art introduces no Update, collider, trigger, camera, audio or new network fields.

Both quality levels use 9 spatial meshes (four leaves, one fixed landing, three mutually exclusive display digits, one call halo), two shared materials, and three 1K maps. High has 9,559 triangles and Low 4,897 including the hidden display variants. Both render the dimensional seam and raised button. Old material paths remain a runtime fallback only; native preflight requires the installed art packet to be valid in both quality levels.

## Rebuild, edit and check

Python 3.12, NumPy, Pillow and SciPy. The optional raster inscription uses DejaVu Sans Mono Bold at bake time. Override its containing directory via GS_FONT_DIR; no runtime font file is loaded.

    python -B bake.py --proof /tmp/gs-l04
    python -B check.py ../../Assets/Resources/ServiceLift04/ServiceLift04.bytes
    blender -b -t 1 -P blender_preview.py -- --proof /tmp/gs-l04

The editable ServiceLift04.blend contains labeled model groups for both presets, their packed atlases, and an isolated neutral set for comparing details. The studio environment is not shipped, and studio frames do not demonstrate Unity gameplay. The check.py command optionally accepts --ray-library PATH to sample film positions with a local deterministic ray tracer. The actual Unity editor preflight is LastShutter.ServiceLiftArt.VerifyForBuild(), and actual browsers emit GS_SERVICE_LIFT at load. QA builds only add event lines for the visible floor changes and for the opening fraction crossing zero.

Packet SL41: three signed int32 PNG payload lengths, followed by Low and High tier tables, each with nine ASCII labeled meshes. Every triangle is explicit little-endian float32 XYZ UV. Single shader variant per tracked material family; source generator rejects duplicates, degenerate faces, invalid atlas slots and budget overflow. Unity checks dimensions again before uploading. The three 1K mipmapped RGBA allocations are bounded to roughly 16 MiB total.

