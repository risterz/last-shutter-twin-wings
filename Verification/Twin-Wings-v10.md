# Last Shutter: Twin Wings v10 | Closing time

Made by Risterz

## Play

Open **Cloudflare\Play Twin Wings.cmd**, choose **Create Private Shift** and open the invite in a second browser window on the same PC. Use a new room and reload both windows after the update. The guest chooses **Join Shift** and the host chooses **Start Shift**. Keep both windows visible and the command window open during play. This local launch does not publish anything online.

On hardware-accelerated browsers the default is High. If needed, add `?quality=low` before starting, or `&quality=low` to a link with a room code. One guard can use Low while the other stays on High. Detected software renderers default to Low. Forcing High on Mesa llvmpipe uses the detailed meshes and shadows without HDR post-processing.

## What to look for

- **Concourse (High).** Check the glass obliquely from a shop threshold. Look for subtle edge reflections and wipe marks. Reflections use baked room captures, not live mirrors. Look for shelf rails, fittings and stock in the six walk-in shops and at the remaining windows. The night sky and tiled floors now have separate lighting treatments.
- **Food Court.** Compare the opened counters, food trays and valances. The plated meals and register details are decorative. Use CCTV to lift each shutter before stamping. The live CCTV positions and stamp order have not moved.
- **Plant and dock.** Follow the labelled buffers and valves to the gauges, then inspect the storage racks, service truck, pallet markings and exit hardware. The extra equipment does not add new collision stops. For B1, hold the stair brace until its meter runs out while your partner turns the crank: an active distraction can delay the start of that meter.
- **Cast.** Both guard models have revised surfaces and clothing detail around the existing hand and torch anchors. The Shopper keeps her original movement rig and cue timing.

The gameplay route is unchanged from **Verification\Twin-Wings-v9.md**; see **Cloudflare\START-HERE.md** for the complete round. This update doesn't add a new quest or expand the map.

## Build and verification

- Unity 6000.7.0f1, WebGL, batch mode, Null Device. The release excludes the diagnostic bridge and scene audit.
- 16 spatial shop batches, 111,281 High / 62,075 Low triangles; nine PBR material sets, two contact maps, ten baked reflection zones. High adds 27,618 food-court, 51,096 plant and 25,996 receiving-hall triangles relative to the v9 geometry. Counts are scene totals, not simultaneous draws.
- 17 joints and the flashlight anchor retained per guard. All 78 parent links retained on the Shopper. Packet tests cover 69,696 gait samples across the two guards.
- Three compressed Unity bodies total 56,213,029 bytes (+12,221,491 vs v9), split across nine static pieces. Each is at most 8 MiB.
- Source checks: 338,449 game-rule assertions, 1,500 seeded rounds. Guard rig anchors, cover, station locations and the quest route were retained. No new control bindings.
- Local Node and local Worker: 9,540 / 9,540 play packets over 180 s on each backend. All 36 captured controller payloads survived each relay. Delayed admission now starts both heartbeat clocks together, so waiting in a lobby no longer uses the in-game grace period. Verified with host or guest ready first, on fresh rounds and rematches.
- Software compatibility: a named Mesa llvmpipe WebGL2 game context skips anisotropy, preventing a driver bug on constant texture coordinates. Matching 768 x 432 Low frames: the 27 x 16 glove crop went from 432 pure-black pixels to none. The 96 x 37 shelf crop went from nine pixels over 233 in every RGB channel to none. No extension override on the SwiftShader control.
- Actual paired browsers: The uninstrumented release passed 14 paired Low checks at 768 x 432 and its 11-check two-guard close-up using normal controls at 1598 x 898. The 29-check network run retained the same shift across three interruptions at a simulated 200 ms round trip. Windows launcher checks and browser rendering were separate; the browsers ran in the cloud.
- Separate diagnostic player: The five-view High scene check passed 14/14 with no reconnect. The first-chase scenario passed 22/22 in Low and 22/22 in High with the Mesa fallback, including both films and return to control. The pressure-panel interruption scenario passed 101 checks; all 217 delivered updates matched the host, completed seals survived reconnection, and both guards retried the continuous hold. South: 117 checks, 278 shared snapshots. B1: 102 checks, 282 shared snapshots. Every delivered state matched the host, with both guards needed to escape. The diagnostic driver used early setup placements and accelerated movement. From the keycard through both wings and out the doors it took 5,453 controller steps across these runs with no positioning shortcuts. These were not keyboard-only speedruns.
- On Windows, Node 24.22.1 passed all eight bundled server tests. The local release server returned a fresh body for every stale v9 entity tag and 304 for all three current compressed bodies. HTML, lobby code, Unity loader and all three payload hashes verified over loopback.

No public release or laptop frame-rate test. On overloaded software rendering, forcing High can make startup or diagnostic frame grabs stall long enough to reconnect. The default software setting is Low. The original solo game is separate.

## Integrity

- Release ZIP SHA-256: `8ec6635005814270a3d7f6a6be3757804862ca25907f56d4fd0569f6b9073a5d`
- Source overlay SHA-256: `dd092662d6fc2b47cab6591558cbfa153948ff989e6109898222788c7cf8f119`
- Verify the local installation from the Cloudflare directory with `node preview.mjs --check`. The local hash list is in `SHA256SUMS.txt`.
