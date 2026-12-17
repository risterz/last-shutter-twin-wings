# Twin Wings 10 | Night patrol and the shop-window figure

The source of truth for the guards is each packed Blender scene below, not the older studio pictures or their counts. The Shopper has both a packed scene and a deterministic scene-building script. The four game files retain their original paths, GUIDs, material names, controls, contacts and animation contracts. This is a shared geometry pass, not separate downloads for each quality setting.

## What ships

| Actor | Export | Vertices / triangles | Runtime contract |
|---|---|---|---|
| Male | TwinGuardMale.bytes | 50,173 / 82,932 | One skinned draw mesh, 17 joints, 1,024² atlas |
| Female | TwinGuardFemale.bytes | 52,652 / 77,649 | One skinned draw mesh, 17 joints, 1,024² atlas |
| No. 04 | LastShopper.fbx + LastShopperPaint.png | 94,085 triangles | 51 finish batches, 22 pivots plus 4 locators, 1,024² pigment atlas |

The guards have a fitted swept groom with fine tips and irregular hairlines, raised brows, lash lines, lids and iris flecks, local facial undertones, garment cavity shading, knee and ankle folds, piped sleeve panels, stitched duty crests, collar studs, and scuffed welted boots. The male guard's left thumb now grows from the previously open rim; the left hand is not the one holding the torch. The v8/v9 right glove, beam axis, flashlight and cuff contact are unchanged. The new components are named **V10 /** in Blender and share the existing deformation rig. No extra skinning pass, alpha hair cards, extra lights or additional material draws are required.

No. 04 keeps the original articulated porcelain mannequin, dealer's tag, glints and broken uniform. Added detail includes layered fine locks tied to the original pivots, brass eye inserts and pins, crazing and repairs in the porcelain, stitched lapels, ID hardware, uneven coat-tail fibres, tailored pockets, bronze knuckle rings, and worn shoe trim. The FBX contains no presentation room, camera, lamp or baked action. The original script rotates the joints at runtime. Scene lighting and high-frequency Blender node effects are preview-only; the game uses the actual exported geometry, its graded pigment atlas and the existing Unity finishes.

## Re-export an edited character

Run in the multiplayer project root with Blender 4.3.2. These commands **replace the corresponding game assets**. Save custom changes to each source scene first. The portrait set is deliberately excluded.

```text
blender -b ArtSources/Security/Male/Twin-Wings-Guard-Male.blend -t 2 --python-exit-code 1 -P ArtSources/Security/ExportPatrol.py -- male
blender -b ArtSources/Security/Female/TwinWings-Female.blend -t 2 --python-exit-code 1 -P ArtSources/Security/ExportPatrol.py -- female
blender -b ArtSources/Shopper/No04-Oxblood.blend -t 2 --python-exit-code 1 -P ArtSources/Shopper/ExportShopper.py
```

Keep `ArtSources/Security/guard_export.py` in place. The patrol tool selects only meshes with vertex groups, temporarily switches to REST, extracts the original packed PNG to temporary storage and writes the TWG2 and the matching JSON. The correct hands remain attached to hand.L and hand.R; the role colours are session properties, not baked into the models. Preserve `TorchLens` and `TorchAim`.

Shopper's `ExportShopper.py` recreates the 51 named finish batches, repacks three-corner pigments into padded 8 px tiles and reimports the result. It pins the current triangle count: if intentionally changing topology, review and update this authoring assertion only after checking the new budget. Keep the existing .meta settings (notably, no mipmaps on LastShopperPaint). FBX author metadata can change with file location; compare the imported structure and values instead of file byte identity across machines.

To regenerate the original No. 04 source, not just re-export it, run the following **only in a clean copy**. This overwrites manual edits to No04-Oxblood.blend.

```text
blender -b -t 2 --factory-startup --python-exit-code 1 -P ArtSources/Shopper/BuildDisplay.py
```

## Checks

```text
python Tests/TwinGuardPackets.py
python Tests/TwinGuardStride.py
blender -b -t 2 --factory-startup --python-exit-code 1 -P ArtSources/Shopper/ExportShopper.py -- --check-only
```

Verify a newly built Unity player separately: raised and lowered flashlight at the second player's upper angle; left-hand profile; standing, walk and sprint on both guards; partner number and tape in both roles; moving locks, name tag and jaw during reveal, chase and capture. Blender checks cannot prove browser performance or the final in-game lighting.

## Sources

No new third-party content was imported in this pass. The existing MakeHuman Community CC0 anatomy and atlas credits remain in `Male/README.md` and `Female/SOURCES.md` with the accompanying notices. Both guard refinements and the articulated No. 04 generator and its additional geometry are original to Last Shutter.

