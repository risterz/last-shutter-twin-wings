# Last Shutter: Twin Wings v12 | Lift 04, CCTV and loading bay

Made by Risterz

## Play

Run **Cloudflare\Play Twin Wings.cmd**. Reload both old tabs and start a new shift. Build 12 is required on both sides, so an older tab can't play with this release. This is a local preview, not a public deployment.

- **Ground floor, Service Lift 04**: look for the brushed steel leaves, dark meeting seam, sill, halo button and arrival display. During the Shopper reveal the indicator moves from 2 to 1 to G before the doors open. This is the existing reveal, not a new ride or interaction. Its indicator now ignores older arrival estimates when guest updates bunch up.
- **Security and Medan Selera**: the new 3D joystick, keypad and auxiliary screens share the existing live feeds. Look for six camera keys and the night log at Security, and separate A+B/C labels and microphones at the two food-court desks. Use E at Security and Q to cycle channels. Hold E at the assigned Selera station.
- **B1 loading bay**: the 28 articulated slats roll into deep guides above a scuffed, weighted bottom rail. Stand close to the crank and face it; hold E to wind. The left hand follows the revolving grip when within natural reach. The task can still progress from farther away without stretching the arm. The other guard can cover the stairs. The shared 20-second crank and eight-second brace limit are unchanged.

## Build and checks

- Unity 6000.7.0f1, CPU-only batch build with the Null Device. The stock build excludes the diagnostic overlay. The original solo project and previous v11 notes remain separate.
- Import checks: Lift 04 on High/Low; 6,960 / 4,016 / 3,738 triangles at the three CCTV consoles; B1 14,500 / 8,684 triangles on High/Low. The male and female grips modify only the left hand (1,277 and 883 offsets). The existing right flashlight grip is retained. Both v11 wash-station presets passed again.
- The diagnostic build passed 2,301 regression checks of pursuit behavior. This is a test count, not a count of playthroughs.
- The 63-file release passed the local preview, catalogue, all nine asset-part hashes, three gzip reassembly checks (60,310,605 bytes) and negative signature checks for the diagnostic-only code.
- Grip bench: 136,960 solved poses across both guard models at 4 to 90 frames/s at the two measured near-crank stances. The test included jitter and delayed updates. A Blender clearance check covered 480 held poses and 234 approach/release samples. These are pose tests, not full matches.
- Stock RC3, two real cloud browser windows: 29 reconnect checks, including guest, host and joint outages at 200 ms simulated round-trip latency. The keyboard quest passed 15 checks, with 141 synchronized snapshots covering the POPULAR memo, callouts, host reconnection and Watsons.
- High quality paired camera runs checked Lift 04, Security, the B1 loading bay and Selera. The stock runs passed 116 checks in total, including the network and keyboard checks above. The Security panel opened, switched feeds and closed with E, Q, E. Two earlier cold starts of that feed hit the 6.5-second pause guard in cloud software rendering; a clean retry passed. This is not a laptop GPU performance measurement.
- The separate instrumented player passed 527 checks across the following routes and visual tests.
- Separate diagnostic WebGL sessions completed both endings with the two guards in agreement: South, 123 checks and 318 mirrored states; B1, 111 checks and 328 mirrored states. The separate Watsons rescue passed 38 checks across 120 replicated states, with a 5.012-second hold. These are instrumented runs, not two unaided playthroughs of the stock player.
- The diagnostic Lift 04 reveal showed 2, 1 and G before door movement for both players. Security cycled through all six feeds and returned to the first. Both Selera desks displayed the shared feed.
- Diagnostic winch check: 184 key-held grip samples across the female and male guards, with no mid-hold drop, maximum reported contact error under 0.0022 mm and release on both traces. The right hand kept its flashlight.
- Release validation on Windows: 8 Node relay and recovery tests passed. All three compressed Unity responses matched their hashes and returned HTTP 200 for the previous version's cache tags, then 304 for the new tags. Browser rendering used the cloud, not the laptop GPU.

## Integrity

- Source and editable Blender files: Twin-Wings-v12-Sources-rc3.zip, SHA-256 `25956ad0232821c7693f5d8aad46e31a2c6a8f816c32041c0811d828c3be5b6d`.
- Stock release: Last-Shutter-Twin-Wings-v12-rc3.zip, SHA-256 `3c3e04991ca3add95df064e381eec11e852865223d1ff13512621439954c97e0`.
- Local launcher SHA-256: `e415f7069643e21519a65437c7c961407f0d8c2f1503e7e099553c66b56156b0`. Verify the complete hosted set against **Cloudflare\SHA256SUMS.txt**.
- Editable art recipes and asset notes: **ArtSources\ServiceLift04**, **ArtSources\SeriCctv**, **ArtSources\B1Mechanism**, **ArtSources\WinchGrip**.