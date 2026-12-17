# Arcade glass and visual checks

Last Shutter: Twin Wings · Made by Risterz

The high preset switches the three shopfront rows and four moving glass leaves to **ArcadeGlazing.shader**. It uses the same geometry and a single transparent pass per existing batch. The Arcade, Cinema and Style probes in RealMallSurfaces supply the reflected room. No additional camera, frame copy, internet request or real-time probe is used. Reflections fade with the existing blackout circuit.

**ArcadeWipe.png** is linear data, not a colour illustration. Red and green vary the local surface normal; blue holds the faint residue of cleaning arcs. The map repeats across 1.74 metres of glass. Recreate it from the project root with Python, NumPy, SciPy and Pillow:

    python -B ArtSources/Glazing/film.py

For structural checks independent of the Unity editor, run:

    python -B Tests/TwinEnvironment.py
    python -B Tests/TwinGuardPackets.py
    python -B Tests/TwinGuardStride.py

The low preset keeps the earlier lightweight clear material. High adds fast anti-aliasing to the main camera only. Compare pages with `?quality=low` and `?quality=high` at the same camera position **before** starting a shift. Software rendering defaults to low. Check the angled view of FamilyMart, passage into GSC, a torch against the glass and the blackout. Merchandise and signage should remain visible; the physical doors, collision and task order are unchanged.

For diagnostics, only a private WebGL project built with the explicit test define includes TwinArtAudit.cs. The test player emits one `TWIN_ART` line per loaded paired scene. Its frustum count is an estimate of mesh triangles, not a draw-call counter or an FPS measurement. Never distribute a diagnostic project as the playable build.

