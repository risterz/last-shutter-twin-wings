# Twin Wings B1 crank grip authoring

This pack adds a sparse left-hand power-grip shape to the two existing security models.
It does not rebuild either model or edit its skeleton, textures, free-arm bind, right
flashlight hold, lens, receiver, first-person torch control, locomotion or root collider.

From any installation of the exact matching v12 Unity project, run:

```sh
python3 ArtSources/WinchGrip/build_grip.py
```

The only nonstandard dependency is NumPy. The two original editable guard Blender files,
their baked object lists under `ArtSources/Security`, and the corresponding
`TwinGuardMale.bytes` and `TwinGuardFemale.bytes` are required. Keep these asset
pairs fixed while calibrating or regenerate the left-hand profiles against a new matched
bake. Leave B1 setup and transforms in the regular scene/world source. That crank's
independently spinning free sleeve supplies the world centre and axis each frame.

The generator reconstructs the bind-space left hand and opposing thumb, closes the
four pads around the 62 mm sleeve, preserves original UVs and welded seams, and
reconstructs corner normals through the small deformation. No other vertices are
repacked. In the exact source mesh, the hand top is unchanged for 35 mm after the
wrist: the only deformation is usable skin beyond the cuff. The generated shapes
can be inspected or adjusted artistically against either original Blender rig.

The little-endian files use a CRG2 header (original vertex count, changed vertex
count, three float coordinates of the centre of the held sleeve in hand bind
space, exact original binary SHA-256). Each subsequent record includes its
ordered 32-bit vertex index, three 16-bit position deltas in 0.1mm units, and
three 16-bit normal deltas in 1/16000 units. The Unity editor gate checks the
original binary fingerprint and sparse bounds, and ensures only left hand
vertices beyond the cuff can move. It reports `GS_WINCH_GRIP_IMPORT_OK` for each
avatar. The numeric coordinate frame here is from the baked Unity model, not a
new scene axis.

At runtime each player's existing winding assignment governs the visual request.
It neither sends network traffic nor changes who may wind or exits. The free
left arm is shown to the operator from first person only during the winding
presentation; the normal full model is used by the other guard and CCTV. The
ordinary input acceptance radius is deliberately unchanged. From standing
positions outside biomechanical reach, the winding task can still progress but
there is no stretched, detached or impossible grip.
