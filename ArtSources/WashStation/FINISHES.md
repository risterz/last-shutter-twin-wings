# Medan Selera twin wash station finishes

Original, deterministic albedo, tangent normal, and metallic-smoothness
maps. Recipe geometry, fresh profile and UV0 are in the neighboring Blender
sources. The bowl, drain and overflow are real geometry. A low-cost diffuse self-
occlusion bake comes directly from that geometry so the recess reads in
Unity's shadowless preset. It contains no painted geometry or fake water
and no point-of-view reflections. Both wash stations use the same swatches but
continue to sample the existing Selera baked room probe and actual local
scene/flashlight lights. No new capture camera, probe, light, shader or pass.
The frosted opal light inserts use the project's existing retained GlowLit
shader variant and modest lens emission; they do not cast extra scene light.

To reproduce from the folder holding the Unity Assets directory:

    python ArtSources/WashStation/finish_maps.py

Dependencies: Python 3, NumPy, SciPy, Pillow. No external data. The worktop
represents dark honed quartz composite; glazed china uses warm, mostly smooth
fired dielectric; scrub marks on the satin metal follow the V (axial) direction
and do not turn the chrome fittings into flat gray stripes. The mirror is
silvered safety glass with a slight static roughness variation and the existing
room cubemap; it does not show the viewer, remote guards or moving gameplay.

Metric UV0 is used for counter/cabinet/frame; the fired tile swatch expects
one UV repeat per mesh tile. The metal and porcelain are both intentionally
below perfectly smooth; high-frequency highlights otherwise sparkle on
software WebGL. PNG mips are trilinear at anisotropy 1 in both presets.

For an optional exact local material preview in Blender (4.x), run from the
project root. Use a new editable output path:

    blender -b wash-scene.blend --python ArtSources/WashStation/blender_nodes.py -- Assets/Scripts/WashStationFinish.cs Assets/Resources/WashFinishes wash-shaded-preview.blend

The companion reads the canonical C# recipes, maps URP smoothness to Blender
roughness, and packs all images. It touches only recognized material-role
names. The room and flashlight response still depend on Unity lighting.

The glaze cavity bake is reproducible from the actual hero FBX (ring
surfaces and surrounding counter), using Blender's BVH and cosine-
weighted hemisphere rays. It has a finite radius and leaves the rim
open to sky instead of painting generic bands. Generate the immutable
input and then rebuild the Unity maps:

    blender -b -t 2 --python-exit-code 1 --python ArtSources/WashStation/bake_glaze.py -- Assets/Resources/SeleraWashHardware.fbx ArtSources/WashStation/GlazeCavity.pgm
    python ArtSources/WashStation/finish_maps.py

UV0 stays in metres. A shared material transform maps the two exact bowl
centres into the same texture phase. Ceramic tint shifts down moderately
and the rougher glaze lobe gives a broader, lower torch highlight. No
global torch change, new runtime lights, shaders or passes.
