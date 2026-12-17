# Galeri Seri / G + L2 conservation kit

This is editable, offline geometry and material source for the **original** arcade, Cinema Walk, Style & Tech, clock court, balcony and upper gallery in Last Shutter: Twin Wings. It is additive. Store branding, primary product displays, working doors, lift, clock, fountain, quests, navigation, player and AI retain their own original owners. Neither this kit nor the Blender preview changes network state, quest triggers, collision, light counts or moving transforms.

## What is actually modelled

- All 24 original shops gain stepped metal lintels, finished jambs and fittings. Eighteen permanently closed windows gain side-wall joinery, a rear-set physical display plinth and category-specific merchandise. Six accessible or mode-dependent bays (Watsons, Machines, MR.DIY, FamilyMart, GSC, POPULAR) instead gain shallow display pockets on a fixed room side; no new floor obstacle or permanent closure.
- Entrance: ribbed meranti fascia, stepped pilasters, inlaid stone edge courses, relief screens, alarm and PA housings, pharmacy sign hardware and south shutter cap.
- Concourse and wings: three passenger-lift surrounds with door skins, indicator panels and sills; modest external trim only on operating Lift 04. Two planted vessels with folded individual leaves. Four main pylons, eight existing bench frames, poster lamps, four gate surrounds, two directory casings and three locker crowns.
- Clock court: stepped clock mount, bronze joinery and stone surround on the existing fountain. Four escalator-end covers, safety plates, comb access plates, handrail rolls and side reveals. The moving treads, water and hands are not replaced.
- Upstairs: balcony fittings, administrative letter trays, punched grille ceiling collars, the eight arched interleaf panels of the Bunga lantern, three bench and 18 window-bay treatments, three service-shutter trims, racking, cartons, electrical-riser frame and overhead utility trunks.

## Rebuild and validate

Use Python 3.12 (reference packages NumPy 2.3.5, SciPy 1.17.0 and Pillow 13.0.0). DejaVu Sans/Serif regular and bold faces are read at build time only. Set GS_FONT_DIR to their directory outside a standard Linux setup; no font files are loaded by the game. Run from this folder:

    python -B build.py --proof proof
    python -B clearance.py
    blender --background -t 1 --python-exit-code 1 -P preview.py -- proof

The first command writes the binary into Assets/Resources, emits maps and stats to proof, and reads back every packed corner. For an isolated trial, add --out trial and use python -B clearance.py trial/MallCraft.bytes. Blender 4.3.2 is optional and renders the shipped kit asset, not a replacement game scene. Its product studies intentionally exclude older backing geometry. Check full placement and exposure in WebGL, not from isolated studio renders.

## Runtime contract and budgets

SliceDemo calls MallCraft.Build(transform) once, after RealMallSurfaces.Apply. The single shared URP/Lit material uses a retained shader variant, three 1024×1024 mipmapped maps (sRGB paint, linear metallic red / smoothness alpha, linear tangent-space relief), and no transparent passes. The texture atlas is a physical set of 8×8 finish regions with edge gutters. Low selects only structural faces and skips small hardware; High retains the close detailing. There is no per-frame mesh generation.

- Packet SHA-256: 28efac4a6ffadfeca8347fb466a36dd310fbb2710c2f8e4ce20b2349c89cf413. Gzip, 1,364,914 bytes. No external runtime dependencies.
- Packet format GSM1: three length-prefixed PNGs, area count, then ASCII-labelled batches with a three-axis whole-metre pivot, ushort structural and detail counts. Each face has a finish index in bits 0–5, triangle flag at 6 and detail at 7. Corners are signed 16-bit offsets in half-millimetres. All maps share face UVs; normals and tangents are calculated once before upload.
- Expected player logs: GS_CRAFT areas=16 triangles=111281 preset=high or GS_CRAFT areas=16 triangles=62075 preset=low. Sixteen spatial renderers, not one renderer per prop. Actual draw counts depend on visibility, shadows and cameras.
- Engineering checks reject degenerate or reversed face splits, exact duplicate faces, overlapping like-facing axis-aligned dressing rectangles, budget overflow, and packed readback mismatches. The separate 404-volume audit includes 342 flight stations plus door, brand, shutter, equipment and objective envelopes. These checks cover new geometry, not arbitrary pre-existing surfaces and not network play. Inspect the matched cameras after rebuilding.
