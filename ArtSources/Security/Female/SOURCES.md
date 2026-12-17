# Galeri Seri female night-shift guard

Playable adult female co-op avatar for Last Shutter: Twin Wings. Rest rig, weighted meshes, materials, one packed albedo atlas, optical markers and three presentation cameras are contained in the editable Blender file. The Unity runtime packet is emitted separately. The studio floor, cameras and lights are proof only.

## Third-party graphics (CC0 1.0)
- MakeHuman Community hm08 topology, adult Asian female macro target, and eye-position reference helpers. Only the fitted face, ears, neck, hands and joint reference data were used; the full nude basemesh is not included in the release.
  - https://github.com/makehumancommunity/makehuman/blob/master/makehuman/data/3dobjs/base.obj
  - https://github.com/makehumancommunity/makehuman/blob/master/makehuman/data/targets/macrodetails/asian-female-young.target
- MakeHuman Community system skin, middleage_asian_female (middleage_lightskinned_female_diffuse2.png). Used as a tone-graded component of our texture atlas.
  - https://static.makehumancommunity.org/assets/assetpacks/makehuman_system_assets.html
- https://creativecommons.org/publicdomain/zero/1.0/ and the accompanying MakeHuman license notice apply to the above source inputs.

## Original work
Uniform patterns and folds, cargo panels, boots, torso patch lettering and webbing trims, comms box, hair and locks, eyeball and iris surfaces, molded flashlight, hand shaping, pose setup, brush-albedo tiles and studio setup were created here. Fictional GALERI SERI labels, not commercial logos.

## Integration
Meters, floor origin. Blender +Z up, −Y front, +X anatomical right; Unity +Y up, +Z front, +X anatomical right. Rest relaxed A stance, connected bend weighting across elbows and knees, 17 bone names matched to the common player rig. TorchLens and TorchAim are real model-space points. ROLE, TRIM, LENS, and SKIN tags are consumed in the Unity avatar shader; host/guest identity is separate from body choice. The GPU renders one skinned mesh and one shared material per visible avatar, not this authoring object's individual seams and pieces.

Preview in Blender 4.3 or newer with the saved cameras. The editable atlas is packed inside the Blender file; no Python or MakeHuman installation is needed to open and edit it.
