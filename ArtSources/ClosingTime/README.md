# Closing Time · Galeri Seri

**Artwork and procedural materials for Last Shutter: Twin Wings.** Original authored textures, illumination fields, analytic room reflections and night-air lookup. They do not use photographs, external HDRIs, scans, third-party texture packs or online services. They reuse the existing project's architecture, body of fixture meshes, shop signs and moving tread artwork.

## Rebuild

From the Unity project directory, using Python 3.12 with NumPy, SciPy and Pillow (BCn encoding enabled):

```text
python -B ArtSources/ClosingTime/author.py
python -B ArtSources/ClosingTime/clouds.py
python -B ArtSources/ClosingTime/check.py
```

The deterministic release used Python 3.12.16, NumPy 2.3.5, SciPy 1.17.0, Pillow 13.0.0 and zlib 1.4. Libraries and compressors can change exact bytes. The last command independently reads every encoded mip, checks the footprints, linear map channels, projected HDR levels, finite half values, baseline colours and PNG continuity. Add an output JSON path to save measurements. Use author.py --proof <directory> to inspect the source light field, angular panoramas and decoded BC1 colours. Do not put preview files into Assets.

## Rendering contract

- Assets/StreamingAssets/RealMallSurfaces.bytes, gzip RMS2. Little-endian. Nine original seamless PBR families: polished chamfered terrazzo, vein-cut limestone panels, brushed alloy (also tinted for brass), rolled shutters, honed retail slate, trowelled wall finish, meranti, travertine and powder coat. Each binds opaque sRGB BC1 albedo, linear BC3 A/G normal and linear BC3 R/A metal/polish maps with full mips (10,486,360 BCn bytes). Legacy non-BC WebGL paths decode to RGBA32. World-phased G/G04 and L2 pavement uses four 800 mm courses within 3.2 m. Roll links are 100 mm on 1.6 m. Static escalator edge metal gets metre UVs and a tangent basis. Its physics and moving tread vertices are unchanged.
- Two linear RGBA8 ground fields (4,063,232 bytes) register walls, terraces, escalators, low seating, three locker banks, showroom light, fountain, timber dais, gallery windows and store shelving. Contact occlusion is alpha, secondary diffuse energy is RGB. These are proxies for the authored architecture, not ground truth from a GI solver. Dynamic shadows and the lamp list are evaluated at runtime.
- Ten baked, box-projected RGBAHalf room maps (8,126,304 bytes, 462 face/mip records). Arcade, Concourse, Cinema, Style, Fountain, Balcony, Gallery, Selera, Dock, Plant. Original angularly filtered static radiance; it does not contain players or the ghost and is not a live mirror. Registered fixtures provide the glints. The first seven maps are 128-square faces, the other three 64-square. Devices without RGBAHalf support use clipped LDR. The three former on-awake reflection probes now use custom maps, avoiding those scene captures; the seven remaining zones are also purely static.
- ClosingTimeFloor.shader is one opaque forward material replacing the floor's Lit slot. It reads explicit AG normals, clear-coat polish, room lighting, visibility and the original URP additional light lists, shadowing and fog. No scene colour copy or second lighting camera. The projected room uniform contract is shared with shopfront glazing via RealMallSurfaces.BindRadiance(). BlackoutLighting.Apply updates _CS_Brownout on transitions only; stair belts, CCTV, route triggers and timing remain independent.
- ClosingTimeSky.shader and ClosingTimeClouds.bytes (a 1536×640 PNG radiance LUT) shade the same 75 m exterior hemisphere without applying the mall's short indoor fog range. The ground-floor skyline gate, live physical city meshes, view distance and culling are unchanged. If either asset fails, the earlier analytic atmosphere remains in place.

## Release checks

Look for the runtime line beginning CLOSING_TIME ART / PBR with Ground radiance=True, zero unsupported shaders, and no material pack or sky fallback warning. Check both quality presets, spawn torch off/on, grazing tile highlights, lockers and pharmacy trim, atrium stair treads, balcony rail, KL skyline, both wings and blackout fade. The load path logs counts; frustum material slots are a visible-work estimate, not a GPU draw-call or frame-rate measurement.

