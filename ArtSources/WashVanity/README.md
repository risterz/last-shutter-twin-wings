# Galeri Seri | wash station furniture

Designed for the two existing Medan Selera alcoves in Last Shutter: Twin Wings.
The countertop, inset basins, drains and tap assemblies belong to the sibling
SeleraWashHardware model. The surrounding work is in SeleraWashVanity.fbx.

**Editing.** SeleraWashVanity.blend (Blender 4.3.2) has 13 finished, joined
material groups. The 322 constituent pieces remain closed mesh islands. Use
Select Linked in edit mode to select an individual piece. The Blender preview
materials are for orientation. For the actual preview swatches use the
blender_nodes.py helper in the sibling WashStation source directory; Unity
assigns the runtime finishes by WS_ slot, not the imported material names.
The mirror uses the room's environment probe, not a second rendered camera.

**Parametric rebuild.** From the project root, use a separate output folder:
```
blender -b --factory-startup --python-exit-code 1 -P ArtSources/WashVanity/author_station.py -- --out Temp/Vanity --proof Temp/Vanity --blend Temp/Vanity/Edited.blend
```
The Python builder recreates all pieces without external art. Keep the original
Unity FBX .meta and its GUID when intentionally replacing the model. Substituting
hand-edited geometry for this script requires retaining metre units, root origin,
mesh names, one material per mesh, authored split normals, UVs, no lights or
colliders, and the FBX −Z-forward/Y-up settings. No render components are
included apart from the 13 surface meshes.

**Placement.** Blender X goes across the wall, +Y is into the wall and +Z is up.
The Unity station faces +Z and is placed by SeleraWashSet at the two existing
local anchors. Both service openings remain clear down to 0.740 m; the lower
frame is hollow, with the plumbing hidden behind the access doors. The wash
sign is lettering owned by the game, not baked into the FBX. The two light
strips are low-emission opal solids, not added realtime light sources. The
station's nearest feature stays 82 mm back from the origin. The asset uses
12,048 triangles across both hardware quality tiers, with no LOD silhouette
change to nearby furniture. Local UVs use metres except each ceramic tile's
front, which spans its own 0-1 UV island.
