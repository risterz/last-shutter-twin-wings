"""Repack a finished patrol .blend as a single skinned Unity TWG2 and its report.
Project root:
    blender -b ArtSources/Security/Male/Twin-Wings-Guard-Male.blend -t 2 --python-exit-code 1 -P ArtSources/Security/ExportPatrol.py -- male
    blender -b ArtSources/Security/Female/TwinWings-Female.blend -t 2 --python-exit-code 1 -P ArtSources/Security/ExportPatrol.py -- female
Kept deliberately independent of the art-building macros. Edits made to this
Blender scene are exported, not replaced by a fresh procedural character.
"""
import sys
from pathlib import Path
from tempfile import TemporaryDirectory

import bpy

HERE = Path(__file__).resolve().parent
ROOT = HERE.parents[1]
sys.dont_write_bytecode = True
sys.path.insert(0, str(HERE))
from guard_export import export


def pack(kind):
    atlas_name = {"male": "Guard-Male-Atlas.png", "female": "female_atlas.png"}[kind]
    image = bpy.data.images.get(atlas_name)
    if image is None or image.packed_file is None:
        raise ValueError("Open the correct patrol character .blend with its packed atlas.")
    scene = bpy.context.scene
    rigs = [o for o in scene.objects if o.type == 'ARMATURE']
    if len(rigs) != 1:
        raise ValueError(f"Expected one 17-bone patrol armature, got {len(rigs)}.")
    meshes = [o for o in scene.objects if o.type == 'MESH' and len(o.vertex_groups)]
    if not any(o.name.startswith('V10 / ') for o in meshes):
        raise ValueError("No tailored patrol meshes: use the v10 character .blend.")
    with TemporaryDirectory() as folder:
        atlas = Path(folder) / atlas_name
        atlas.write_bytes(image.packed_file.data)
        result = export(kind, ROOT, rigs[0], meshes, atlas)
    if result['vertices'] >= 65536 or result['triangles'] >= 100000:
        raise ValueError("Patrol WebGL geometry budget exceeded.")
    print("Packed", kind, "using", len(meshes), "skinned components.")


if __name__ == "__main__":
    if len(sys.argv) < 2 or sys.argv[-2] != '--' or sys.argv[-1] not in ('male','female'):
        raise ValueError('Pass -- male or -- female at the end of the command.')
    pack(sys.argv[-1])

