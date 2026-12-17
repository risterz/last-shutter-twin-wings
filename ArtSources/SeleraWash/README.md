# Selera wash fixtures | Twin Wings

Original fitted hardware for Galeri Seri's two existing BASUH TANGAN locations. Each copy is a 2.856 m wide double station, modeled in metres: +X player-right, −Y toward the aisle, +Z up. The finished counter top is at 0.9995 m; the near edge remains 0.0795 m behind the placement plane. The prefab supplies no colliders, lights, cameras, scripts, animation, or new interactions.

The two rounded openings actually pass through the honed stone deck. Its full-depth front edge returns below a thinner web, keeping space for the inset ceramic basins. The rear-set drains are roughly 177 mm below the worktop. Each has a rolled metal flange and separate strainer openings down to the trap. The overflow ports are cuts in the porcelain, not opaque decals. The faucets have continuous round sweeps, stepped cast bodies and escutcheons, side mixing levers, and recessed aerator screens. The same lip, slope, depth and silhouette are present on Low.

## Editing and export

Open `SeleraWashHardware.blend` in Blender 4.3.2. The `01 • Wash hardware / High` and `02 • Wash hardware / Low` collections contain editable named parts. Low is hidden initially. The installed Unity finishes are local runtime materials, not baked into either FBX. The editable file has packed preview maps from the same Selera finish set.

Run these from the project root to update both game assets after an edit:

```text
blender -b ArtSources/SeleraWash/SeleraWashHardware.blend -t 2 --python-exit-code 1 -P ArtSources/SeleraWash/ModelWash.py -- --export-edited
blender -b -t 2 --factory-startup --python-exit-code 1 -P ArtSources/SeleraWash/AuditWash.py
```

The first command replaces `Assets/Resources/SeleraWashHardware.fbx` and `Assets/Resources/SeleraWashHardwareLow.fbx`. It does not overwrite the edited source. Each FBX has one root and seven meshes named `WS_stone`, `WS_glaze`, `WS_brushed`, `WS_polished`, `WS_rubber`, `WS_cold`, and `WS_hot`. The meshes have UV0 and authored split normals. Keep the accompanying Unity import metadata. Do not rotate the modeled +X direction when placing the prefab: use `Quaternion.LookRotation(face, Vector3.up)`.

To regenerate from the deterministic original geometric definitions in a **separate working copy**:

```text
blender -b -t 2 --factory-startup --python-exit-code 1 -P ArtSources/SeleraWash/ModelWash.py
```

This replaces the Blender source as well as both FBX files. Preview swatches are optional during regeneration; if A4's installed finishes and `ArtSources/WashStation/blender_nodes.py` are available, the source generator packs them. The FBXs contain no texture file links. The witness script reimports them to check bounds, the seven mesh roles, real skin openings, drain trap and strainer hits, and drain visibility from the recorded screenshot position. It is not an in-game/WebGL verification.

The models are authored for Last Shutter; no stock geometry, external brands, or third-party textures were imported.

