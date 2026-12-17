# Galeri Seri B1 shutter and handwheel

Original Blender fabrication for the basement receiving gate. The curved
pressed slats are full mesh geometry, including their thin S-rolled hems.
Fitted deep C-shaped guides, bolted wall plates and a weighted bevelled
bottom rail provide a plausible industrial silhouette. The round
powder-coated cast wheel has four curved spokes and a separate matte
polyamide sleeve on a fixed axle. The sleeve's position orbits with the
wheel but its rotation is independent, so a guard's hand needn't twist
with the wheel. The yellow-and-charcoal stripe is original worn trim.

The pack does not use vendor CAD, artwork, photographs, logos or lifted
geometry. Visual references checked:
- [Star Rolling Shutter Malaysia, Security Roller Shutter](https://www.shutter.my/product/security-roller-shutter), for formed interlocking metal, guide channels and the reinforced bottom bar.
- [Ganter, Spoked Handwheels GN 324](https://www.ganternorm.com/en/products/1.3-Adjusting-with-handwheels-and-cranks/Spoked-handwheels/GN-324-Spoked-Handwheels-Aluminum-Powder-Coated-Black), for a structural contrast between the cast body and a separately revolving grip.

## Reproduce

Use the original Unity project root. Generate finishes first so the
editable Blender source packs the same textures:

    python ArtSources/B1Mechanism/surfaces.py
    blender -b -t 2 -noaudio --python-exit-code 1 --python ArtSources/B1Mechanism/author.py

The recipe makes two metre-scale geometry packets and one editable .blend
with visible High and optional Low collections. Python requires NumPy,
SciPy and Pillow for materials; Blender 4.3.2 was used for all geometry
and the packed editable source. No network is required. The small GZip
packet retains original mesh positions, smooth normals, material groups
and UVs, in explicit Unity axes. This avoids importer axis ambiguity
on the synchronized sleeve. Unity rotates the same authored slat as
one batched 28-row curtain, without making 28 draw calls.

## Integration contract

The fixture is render-only; its source has no colliders, lights or
additional cameras. It reuses the existing B1 probes, amber/green
interlock, night lighting and torch. Gate travel, collision positions,
the legacy clearance envelope and all authoritative play semantics stay
with LoadingBay. The art accepts a display wheel phase and a real
shutter height. No timers, input, noise, footholds, or pass/fail state.

TryGrip returns the actual render sleeve center in world space (not a
mocked hand contact), the aisle-facing axial direction and the orbit
tangent. At phase zero, center in mall space is (-2.571, -4.78, 31.20).
The exposed grip is approximately 124 mm long and 62 mm across; the
reference wheel centre stays (-2.83, -4.78, 31.312). This is fictional game art,
not a specification for physical load-bearing equipment.

Source verification uses original mesh data, normal/UV checks, swept
bounds through all legal heights and a same-angle studio preview. Shipping
proof must come from the real WebGL game. The former fallback remains
available only if the import/variant genuinely fails, and is logged.
