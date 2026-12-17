# Twin Wings | Night security models

Open the .blend in the **Male** or **Female** folder with Blender 4.3 or newer. Each is a separate editable uniform, head, hands, equipment, skinning data and a packed texture atlas. The mesh reports list triangle, vertex and joint data for the actual Unity packets. The artwork shown under Renders and Male was made with Blender studio lights; the browser player renders the same geometry with URP in Galeri Seri.

## From Blender to the game

The website needs neither Blender nor an FBX importer. Two TWG2 files in Assets/Resources are compiled into the Unity data archive. Each contains one indexed mesh, artist-authored normals, UVs, calibrated roughness and metallic properties, an sRGB texture atlas, 17 bind-space joints and up to four influences per vertex. The camera sees the partner; a layer mask excludes the local body from its own first-person view but includes it on CCTV. The role is separate from the model: both guards can choose the same look.

For a custom edit, save a new copy of your Blender scene first. In Blender's scripting workspace, import guard_export.py and call its export function with the character identifier, project directory, armature object, guard mesh objects only, and the sRGB atlas PNG. Export the packed atlas to a separate PNG first if necessary. Do not include presentation furniture or cameras. The script temporarily switches the armature to REST, then restores its pose mode.

The common axes are Blender +X anatomical right, -Y front, +Z up, in metres. The two empties TorchLens and TorchAim mark the optical axis. Preserve the exact bone and material conventions documented in the exporter. Its custom UV-centre property mirrors lettered decals for the Unity view. Regenerate reports and verify with:

    python Tests/TwinGuardPackets.py
    python Tests/TwinGuardStride.py
    node --test Tests/TwinWingsClient.mjs Tests/TwinWingsPointer.mjs Tests/TwinWingsProfiles.mjs

The first command checks the binary layout, weights, anatomy, triangle winding, atlas and manifest. The second measures both guards’ foot contact on flat ground at constant velocity, walking and sprinting in 72 directions; it does not cover slopes or sharp turns. Node tests require the packaged Cloudflare folder at the project root. Rebuild Unity and repack the website after changing a packet. Do not distribute a QA export. Source provenance and license notices live alongside each .blend.
