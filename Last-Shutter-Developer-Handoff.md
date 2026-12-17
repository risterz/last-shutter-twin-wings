# Last Shutter: Twin Wings | Developer handoff

**Made by Risterz** · Galeri Seri, Kuala Lumpur · Windows x64 · 14 December 2026

Last Shutter is an offline, single-player, first-person horror game. A night guard needs a maintenance pass, a replacement fuse and a security card to escape a locked mall. Removing the fuse releases the Last Shopper and starts a temporary blackout. The player can leave through the south shutter or the basement loading bay. Three optional records change the ending.

**Start in `Assets/Scenes/Pharmacy.unity`.** The name is historical. The scene intentionally contains one active root. `LastShutter.SliceDemo.Awake` builds the mall, player and pursuer when Play starts. Look in `Assets/Scripts` before trying to move a shop or change a quest in the Scene view.

This guide describes the Windows Unity project with Visitor 17, Night Shift and emergency lighting. It includes puzzle and ending spoilers. It does not contain the project or the game binary. The browser prototype is separate. Online play appears only in the [proposal](#proposed-two-player-co-op).

## Contents

1. [Open the project](#open-the-project)
2. [Find the right file](#find-the-right-file)
3. [Runtime and input ownership](#runtime-and-input-ownership)
4. [Mall layout and objectives](#mall-layout-and-objectives)
5. [Movement and pursuit](#movement-and-pursuit)
6. [Shops and surveillance](#shops-and-surveillance)
7. [Films and emergency lighting](#films-and-emergency-lighting)
8. [Story, replay and persistence](#story-replay-and-persistence)
9. [Art, rendering and sound](#art-rendering-and-sound)
10. [Build and regression tests](#build-and-regression-tests)
11. [Change guide and troubleshooting](#change-guide-and-troubleshooting)
12. [Proposed two-player co-op](#proposed-two-player-co-op)

## Open the project

Paths are relative to the Unity project root, the folder containing `Assets`, `Packages` and `ProjectSettings`. File names without a directory refer to `Assets/Scripts` or, for tests and build tools, `Assets/Editor`.

| Goal | What to use |
|---|---|
| Play the existing build | Run `Builds/Windows/Last Shutter.exe` with the rest of its player folder intact. Unity and a network connection are not required. |
| Edit or rebuild | Get `Assets/` **including all .meta files**, `Packages/` including both JSON files, and `ProjectSettings/` from the same revision. A player folder alone is insufficient. |
| Edit the source art | Get `ArtSources/Stock/` and any separate authoring files needed for the specific asset. Only some editable Blender sources are in the project. |
| Prepare a source handoff | Keep `README.md`, `AUDIO-CREDITS.md` and the audio baseline files. Exclude generated `Library/`, `Logs/`, `UserSettings/`, builds and private QA logs. Share only reviewed assets and selected evidence. |

### First launch

1. Use Unity **6000.7.0f1** (revision `ea2b73bb28cf`) with Windows Build Support. Add the project folder in Unity Hub. Allow package resolution on first import.
2. Keep **URP 17.7.0** and **uGUI 2.7.0** from `Packages/manifest.json` and `Packages/packages-lock.json`. The older 17.3 wording in `PharmacySetup.cs` is stale. Use legacy `UnityEngine.Input`, including the `Mouse X` and `Mouse Y` axes.
3. Open `Assets/Scenes/Pharmacy.unity`. Outside Play mode, use **Last Shutter → Prepare Pharmacy Prototype** to configure the renderer, material references and build scene. This writes project settings. Work on a clean checkout and review the diff. Keep the `Level` layer at index **8**.
4. Press Play. Expect the live mall, the title credit **Made by Risterz** and a **Begin Shift** action. Press Enter. You can walk during the closing announcement. Press M and confirm the map guides you to the west escalator. The Shopper must not be stalking the starting aisle.
5. Set breakpoints at `SliceDemo.Interact`, `GhostPursuit.SetArmed` and `EmergencyBlackout.Trigger`. The two cabinet interactions are distinct: unlocking the door does not arm the threat; taking the cartridge does.

### Snapshot identity

The serialized product is `Last Shutter - Pharmacy`, version `0.1.0`. Use these fingerprints to distinguish snapshots with the same product version.

| Reference | SHA-256 |
|---|---|
| Installed `Builds/Windows/Last Shutter_Data/Managed/Assembly-CSharp.dll` | `7f2e361bf762ac70979716f6358fa8d3da594ba0dd499836ded742fa6eeda3fe` |
| Ordered manifest of 42 runtime + 15 Editor C# files | `a9dd1104c07f1e0c778c225e58aef9ad1b304b77eb54d8940b69299c1511a404` |

The second hash covers script paths and file bytes, not assets or settings. A line-ending conversion changes it. A new build need not produce a byte-identical DLL. To compare an unmodified source drop, run this read-only PowerShell block at its root:

```powershell
$root = (Get-Location).Path
$files = [string[]]@(Get-ChildItem Assets/Scripts,Assets/Editor -File -Recurse -Filter *.cs |
    ForEach-Object { $_.FullName.Substring($root.Length+1).Replace('\','/') })
[Array]::Sort($files,[StringComparer]::Ordinal)
$rows = foreach ($f in $files) {
    (Get-FileHash -LiteralPath $f -Algorithm SHA256).Hash.ToLowerInvariant() + '  ' + $f
}
$bytes = [Text.Encoding]::UTF8.GetBytes(($rows -join [char]10) + [char]10)
$sha = [Security.Cryptography.SHA256]::Create()
try { [BitConverter]::ToString($sha.ComputeHash($bytes)).Replace('-','').ToLowerInvariant() }
finally { $sha.Dispose() }
```

## Find the right file

There is one enabled scene, no prefab library and no custom assembly definitions under `Assets`. Game code uses `LastShutter`; the Editor tools use `LastShutter.EditorTools`.

| Concern | Runtime files and responsibilities |
|---|---|
| Session and rules | `SliceDemo.cs` owns startup, stages, interactions, objectives, endings and cleanup. `DispatchCheckpoint.cs` passes a retry across a scene reload. |
| Player and props | `SlicePlayer.cs` handles camera, movement, sprint and torch. `SliceProps.cs` places fixtures and drives doors, switches and pickups. `LastShutterQuestProps.cs` reads the NightWorks models. |
| Threat | `GhostPursuit.cs` decides what the Shopper knows and does. `PursuitGrid.cs` handles walkability, route and sound queries. `GhostRig.cs` animates the FBX parts. |
| World and traversal | `CorridorArt.cs` builds the starting arcade and pharmacy. `MallExpansion.cs` adds the ground-floor wings. `UpperMall.cs` builds L2. `Escalator.cs` connects the decks. `LoadingBay.cs` owns B1. |
| Shops | `MallWingStores.cs` places the outer bays. `ShopStockCatalog.cs` dispatches the stock builders. `PharmacyStock.cs` handles the pharmacy. `ShopAccess.cs` implements walk-in shops, prompts and moving parts. |
| Surveillance and sound | `SecurityCctv.cs` owns the console, channels and render target. `SliceAudio.cs` handles music, footsteps, props and threat cues. The director owns radio timing. |
| Opening and films | `ClosingShift.cs` handles the opening. `GhostCutscenes.cs` defines `ShopperFilm`. `GhostServiceAlcove.cs` defines `ShopperAlcove`. |
| Lighting | `MallFixtures.cs` builds fittings. `RealMallSurfaces.cs` applies material maps. `LastShutterLighting.cs` tunes lights. `EmergencyBlackout.cs` owns time; `BlackoutLighting.cs` owns the affected objects. |
| Atrium and skyline | `AtriumClock.cs` and `AtriumFountain.cs` animate the atrium. `NightCityData.cs`, `PetronasLandmark.cs` and `KualaLumpurDistrict.cs` draw the L2 exterior. |
| Interface | `TitleScreen.cs`, `PauseScreen.cs` and the records panel use camera-facing UI. `SliceDisplay.cs` and `MallDirectory.cs` share the partial HUD class. `SliceDemo.OnGUI` chooses HUD, map, film, CCTV or result. |

The six retail builders are `ShopStockCentralEast.cs`, `ShopStockCentralWest.cs`, `ShopStockEastNorth.cs`, `ShopStockEastOuter.cs`, `ShopStockWestNorth.cs` and `ShopStockWestOuter.cs`. Check the matching builder before changing a product packet.

**Navigation inside `SliceDemo.cs`:** search by symbol when line numbers drift. In this snapshot, startup begins at line 74, input at 382, optional mechanisms at 500, proximity and interactions at 678, films around 925, late presentation at 1025 and cleanup at 1226. The same file continues with Night Shift near 1258, `VisitorLedger` near 1360, the record reader and epilogue near 1396, additional HUD code near 2104 and the blackout adapter near 2144.

## Runtime and input ownership

### Scene construction

```text
Pharmacy.unity → Last Shutter - Pharmacy → SliceDemo.Awake
  1  Consume any same-scene retry and load the Night Shift unlock.
  2  Build fixtures, atrium, arcade, wings, upper deck, escalators and shops.
  3  Place quest props and opening sequence. Create one player, camera,
     AudioListener, torch and global post-processing volume.
  4  Build shop interiors, B1, lift alcove and CCTV. Apply materials and
     normal lighting before binding the emergency circuit. Place records.
  5  Attach the rig, add GhostPursuit, synchronize physics, configure AI.
  6  Bind films, sound and preferences. Show title or start practice.
```

The order is functional. A grid sampled before the walls exist can route through them. An emergency circuit bound before the final lighting pass restores the wrong brightness. Startup exceptions lead to `Stage.Fault`, clear the retry and stop the actors. Some visual loaders instead warn and use a fallback.

### Frame sequence

| Order | Owner | Contract |
|---|---|---|
| Update, default | `SlicePlayer` | Read look and movement, update torch and move the capsule. |
| Update, +20 | `SliceDemo` | Resolve modal input, advance active timers and validate interactions. |
| Update, +40 | `GhostPursuit` | Use the resulting pose and events, including locker entry on this frame. |
| LateUpdate | World helpers, then `SliceDemo` at +20 | Update the vista and treads, then direct the film, capture, ending or live props, camera and audio. |
| LateUpdate, +60 | `GhostRig` | Align the hand after the locker door moves. |

Movement and ordinary game timers cap each step at **0.0667 s**. The PA, films and result transitions have separate clock handling. Pausing is coordinated through state flags, not a single global time-scale change.

| Context | Keys and behavior |
|---|---|
| Title | Enter or Begin Shift starts normal play. N or Night Shift starts an unlocked variant. |
| Live play | WASD moves, mouse or arrows look, either Shift sprints, F toggles the torch. E acts on the current prompt. |
| Map and records | M opens the current floor plan. J recalls found notes. Arrows or wheel turn pages. E, J or Esc closes the reader. Both views stop the chase and game clock. |
| Pause and focus | P or Esc pauses or resumes play and films. Esc first closes the active map, reader or monitor. Losing focus pauses play. Enter or Resume returns from pause. |
| CCTV | Movement stops, but the world keeps running. E or Esc leaves the console. P leaves it and pauses. |
| Films and results | Space skips the current scene. C retries after eligible capture. R, Enter or Full restart returns to title from results. R also exits paused practice. J replays a completed secret epilogue. |
| Preferences and diagnostics | V toggles sound. H toggles reduced motion at title or during play. F3 shows timing and threat diagnostics. F4 hides the gameplay HUD. |

While a film holds the camera, the player and ghost stop. When leaving menus or a monitor, restore cursor state, input and the previous positions used for footstep calculations. Otherwise a camera handoff can cause a jump or a phantom step.

## Mall layout and objectives

Coordinates below are **(x, z)** in Unity metres. North is +z, east is +x. Values mark fixtures or access points, not safe teleport locations.

```text
L2  y=+4    West gallery ── Dispatch ── Stores / spare fuse
                         ↑ west    ↓ east
G   y= 0    Cinema Walk ── Atrium ── Security ── Machines
              ↑              │          │
          Watsons ── Starting arcade   Staff lift
                             │          ↕
                      South shutter     │
B1  y=−6                           Loading bay ── Crank ── Street
```

The sketch shows connections, not distances. From spawn **(0, −7)** walk north. The west escalator starts at **(−5, 20.5)**. The east return starts on L2 at **(5, 29)**.

### Seven playable stages

| Stage | Player action | State change |
|---|---|---|
| 1. `Pass` | Approach L2 Dispatch from the south. E at the pass (−3, 35.63) or diagram (−4.65, 35.73). | Earn the pass, map clue and Dispatch retry. |
| 2. `Cabinet` | Approach the front of the locked Stores cabinet. The regular interaction point is (11.5, 54.69). Press E. | Unlock the cabinet. The cartridge stays in place. |
| 3. `Fuse` | E again at the open cabinet. | Remove the cartridge, arm the Shopper, sound the Security alarm, queue the blackout and start the lift reveal. |
| 4. `Breaker` | Descend to G. Face the Cinema Walk breaker near (−22, 30) from the south and press E. | Seat the fuse and start the relay. The installed fuse stays in place. |
| 5. `Sequence` | At the relay (−20.94, 29.78), enter **2 → 3 → 1** on the number row or keypad. E recalls the clue. | A wrong digit resets the contacts and makes noise. Walking away preserves partial progress. Success powers the feeds, starts lighting recovery if needed and briefly dazes the Shopper. |
| 6. `Keycard` | E at the Security desk (22, 30). | Take the released card. Both exit routes become available. |
| 7. `Exit` | E at KELUAR (0, −11.8), or use the east lift and complete B1. | Both routes enter `Escaping` and then `Escaped` after 0.79 s. |

`Stage.Title` precedes the route. Capture goes through `Scare` to `Caught` in 1.04 s. `Leg` is the integer difference between the current stage and `Stage.Pass`, so reordering the seven stages also changes HUD and map indexing.

`Nearby` chooses an action. `Within` checks horizontal reach, target height relative to feet (−0.10 to 2.08 m) and a clear camera-to-target line on layer 8. Some actions also require the correct side or viewing direction. `Interact` recomputes the action and checks the identity of shop and record targets. `EnterRelay` checks proximity again. A displayed prompt alone is never authorization to advance the quest.

### Basement route

After the card, E at the east lift **(11, 12.87)** transfers the player to B1. Hold E near the crank **(−2.83, 31.25)** for **7 cumulative seconds**. Releasing E or taking the lift back does not erase winding progress. Cross the fully raised shutter and press E near **(0, 33.5)**. The return lift **(0, 12.25)** keeps the card valid for the south exit. On G the map still points to the south exit.

First winding starts a **5.4 s** alarm. The stair door warns with 2 s left. If the Shopper is on L2, she must first reach G. `EnterBay` then places the same actor at the basement stair landing. The stairs are scenery, not another player route. `ReturnToMall` restores the ground-floor actor when the player returns. Do not model this transfer as a continuous staircase or allow contact through the floor.

## Movement and pursuit

### Player and escalators

`SlicePlayer.Configure` sets a 1.81 m tall `CharacterController` with a 0.30 m radius, 0.13 m step offset and 1.62 m eye height. Look pitch is clamped to ±83°. Mouse axes are deltas; arrow keys are rotation rates. Do not multiply mouse deltas by frame time.

- Normalized input targets 3.05 m/s walking or 5.65 m/s sprinting. Acceleration and braking are 29 and 36 m/s².
- A full sprint lasts about 4.8 s. Recovery starts after 0.7 s at 20% per second, or 32% while hiding. Exhaustion clears at 22%. Sprint cost and bob depend on actual movement.
- `Escalator.Move` combines foot travel with belt motion. The west and east lanes run in opposite directions at 1.16 horizontal m/s across z = 20.5 to 29 and a 4 m rise. Each has 24 animated treads. Collision uses a continuous profile, not those individual meshes. Standing still on the belt should cost no stamina and produce no walking sounds. The blackout does not stop it.

### What the Shopper knows

There is one persistent pursuer per attempt, not a wave spawner. Her initial `Waiting` state ends at the cartridge pickup. The first alarm reports **G Security (22, 29)**, not the player's L2 position. `Mood` also includes `Patrol`, `Chase`, `Investigate`, `Search`, `Locker`, `Opening` and `Caught`. `DAZED` is a 2.1 s power-surge effect rather than a ninth mood.

| Evidence or action | Implementation |
|---|---|
| Sight | `Sees` tests up to 25 m from eye height 1.87 m. A clear ray to the face or either shoulder is enough, with wider attention while chasing or investigating. A low desk can block walking but leave sight clear. Darkness and torch state do not change this test. |
| Pursuit | Chase speeds are 3.74 m/s on G and B1, 3.43 on L2. Motion prediction leads by at most 0.28 s. Sight memory uses `max(5.6, distance / 3.2 + 0.55)` seconds. Losing sight does not reveal the player's next position. |
| Hearing | Footfall probes sample walking at 4.15 m / 0.75 s and sprinting at 14.2 m / 0.45 s, subject to movement, deck and grace checks. A wall can move the perceived source to a reachable corner. Fixed alarms and the radio use their real locations. |
| Search | At a lost sighting, the Shopper can stop to listen and check up to two nearby openings within 3.1 m over a 4.2 s search. A fixed alarm uses a separate sweep. |
| Contact | Normal capture needs legal same-level or matching-lane access, clear body travel and close reach (≤0.96 m). First-film and grace checks prevent an immediate grab. Do not substitute raw distance. |

### Navigation and hiding

`PursuitGrid` uses a separate 179 × 132 array of 0.4 m cells for each deck. It samples layer-8 solids with a 0.285 m body radius and 0.055 m scan margin. It tries a clear segment first, then A* without diagonal corner cuts. Map and sound queries use a separate buffer so they cannot steer the active chase.

L2 routes require continuous support from enabled boxes named **`L2 / load-bearing floor`**. A clear line across the atrium does not make a floor. `GhostPursuit` approaches the correct lane opening, follows `Escalator.Profile` and changes grids at the landing. A rider can be caught only on the same lane or its matching approach, with no more than 0.43 m vertical separation and clear contact. At dismount there is a short grab delay. Check both directions after editing a rail, landing or slab.

Three G locker banks sit at (5, −3.5), (−27, 25) and (27, 25). `NotifyLockerEnter` must sample the last exposed pose **before** `Hidden` disables the capsule and lamp. Unseen entry gives no new clue. After witnessed entry the Shopper approaches that latch, rattles it for 0.26 s and pulls for 0.83 s. Remaining inside can lead to capture. E exits onto the clear approach before the controller is re-enabled.

## Shops and surveillance

The central arcade has eight branded bays. Cinema Walk and Style & Tech add eight each. The stock test counts **24 storefronts plus the pharmacy**, not 24 walk-in interiors. Two shop interiors have playable side interactions:

- **Watsons:** operate the inside release near (−9.14, 4.45). The panel slides for 0.72 s. Only after the opening clears does `ShopAccess.Tick` disable the blocker and synchronize transforms. `SliceDemo.TickExtras` refreshes the ground grid once. Follow the green stripe to Cinema Walk. The latch cannot be released from behind.
- **Machines:** dock A (circle) is empty. Select dock B (double diamond), wait 0.29 s, then take the cell near (35.85, 24.43). `FitBattery` refills stamina, multiplies recovery by 1.28, lamp intensity by 1.45 and range by 1.32. The regular torch never runs out.

**CCTV.** E at Security (23.58, 29.62) opens one switched URP camera and a reusable 512 × 288 render target. The sampling interval is 0.125 s. Q or right advances, left goes back, and the mouse wheel works both ways. The channels are Security, Machines, Fountain, Cinema Walk, South exit and L2 Dispatch. Closing the monitor stops sampling. The feed checks actual visibility; it is not a global enemy tracker.

**Radio lure.** R at CCTV or E at the Machines unit (33.98, 22.34) starts or silences the same appliance. It broadcasts for up to 11 s and starts a 20 s cooldown on activation. It sends an immediate pulse and repeats every 1.45 s. `HearRadio` checks a reachable same-deck path within 86 m. An audible pulse masks quieter footsteps for 1.65 s, but cannot erase a witnessed locker entry or visible target. The guard can still be caught at the monitor.

## Films and emergency lighting

The opening shutter and PA last 8.5 s and allow movement. Practice skips this opening. Two later in-engine scenes temporarily borrow the main camera and play at most once each per attempt:

1. **Lift reveal, 5.8 s.** The cartridge interaction arms the Shopper and starts three shots of her emergence at the staff lift.
2. **First pursuit, 2.7 s.** The callback waits for confirmed sight and a stable same-floor opportunity outside hiding and escalator travel. A chase can already be underway before these two shots. The return to gameplay includes a reorientation window.

Space skips a scene. Pause or a loss of focus must not double-trigger it. On return, check camera parent, field of view, torch, audio, input and ghost state. Capture is a separate result sequence. Reduced motion suppresses the lunge and camera bob without disabling capture; V independently controls sound.

### Blackout contract

```text
Cartridge → Trigger once → reveal holds time → gameplay resumes
           0.55 s dim → 20.00 s hold → 1.25 s recovery
Relay solved early → RestoreSoon from current darkness
Capture / escape → restore under the opaque fade
```

`EmergencyBlackout` is a per-attempt timer. `BlackoutLighting` binds the normal fixture emission, selected mains lights and reflection probes, then adds ten steady emergency lamps and route markings. It guides the player back through the east escalator to Cinema Walk. The original torch is independent. No global exposure override, AI vision penalty or belt-power change is required.

**Power and light are distinct.** Natural recovery after 21.8 active seconds does not solve the relay or release the card. Correct feeds can shorten the blackout. Map, journal, pause and films freeze the timer; live CCTV does not. `EndBlackout` and disposal restore the baseline on transitions and scene teardown. Lighting adapter failure should warn without blocking quest progression.

## Story, replay and persistence

### Visitor 17

Read the cream notices with E while facing their fronts. Any order works. `VisitorLedger` stores three bits, so a reread cannot duplicate progress. The documents describe a shift on 4 September 1998.

| Time | Location (x, z) | Discovery |
|---|---|---|
| 01:58 | L2 Dispatch (−5.64, 36.465) | Mariam received visitor pass 17 to collect a blue baju kurung for her daughter Ina. |
| 02:17 | G staff lift (13.75, 12.5) | Lift 04 stopped between G and B1. The call ended after two knocks. |
| 02:26 | G north service passage (0, 37.8235) | Staff were counted out, but the visitor was missed. This is not the Watsons shortcut. |

`SecretEnding` requires `Escaped` and all three records in the same attempt. Either exit qualifies, including in practice if the records were collected again. A 9.2 s epilogue shows the empty lift and Mariam signed out. The knocks are automatic. This is an ending variation, not a third escape route.

### Normal, Night Shift and practice

- **Normal:** Enter starts the fixed route. A full non-practice escape via either exit earns Night Shift on reaching `Escaped`, not when the exit animation begins. It requires the pass, reveal and solved contacts. Records are not required.
- **Night Shift:** N at the unlocked title selects one of three L2 cabinet sites and one of three patrol patterns. The west gallery (−14.10, 38.95) faces north; the Stores entrance (8.55, 48.35) and east aisle (13.60, 55) face south. These are base coordinates. `ApplyNightShift` offsets the interaction point 1.22 m up and 0.31 m forward, relocates sound and resynchronizes physics.
- **Practice:** after a capture with the pass, C queues a single same-scene retry at L2 Dispatch (−3.78, 34.20). It retains the pass, clue and night assignment only. The cabinet, fuse, shops, notes, films, pursuit and blackout reset. There is no ranked time or new Night Shift unlock. A full restart or quit clears the ticket.

For nonnegative seed `s`, the cabinet index is `s % 3` and the patrol is `1 + ((s % 3 + (s / 3) % 3) % 3)` using integer division. Seeds 0–8 cover all nine pairs. `FreshNightSeed` avoids repeating either previous component. `SetNightPatrol` reverses cloned route segments without changing speed or sight. Normal play uses −1.

| Storage | Contents |
|---|---|
| `PlayerPrefs` | `LastShutter.AudioMuted` and `LastShutter.ReducedMotion` persist V and H. |
| Night profile | `LastShutter.NightShift.v1` stores the unlock. `LastShutter.NightSeed.v1` stores the last draw, not a saved game. Editor or batch runs use `LastShutter.QA.` as the prefix for these two keys only. |
| Memory only | Active objectives, inventory, records, timers, shortcuts, ghost state and the pending Dispatch ticket. There is no disk resume for an unfinished shift. |

The project can enter Play without a domain reload. `DispatchCheckpoint.ResetSession` clears its static owner at subsystem registration. Clearing it in the old director's `OnDestroy` would erase the ticket before the new scene can consume it.

## Art, rendering and sound

### Render path

The Windows player uses Mono, linear color, a resizable 1440 × 810 default window and URP Forward. `Assets/PharmacySettings/PharmacyURP.asset` references `PharmacyRenderer.asset`. Setup enables HDR, 2× MSAA, up to eight additional lights per object, soft shadows and a 30 m shadow distance. The main camera uses a 66° field of view, 0.022 m near plane, 110 m far plane, ACES and subtle bloom. Shortening the far plane can clip the skyline.

The L2 windows look onto 3D district meshes, Menara KL and the Petronas towers. The exterior is scenery, not an explorable city. The atrium clock starts at 02:17 and advances in active game time. Pause and map stop both clock and fountain. Reduced motion settles the water but lets the clock continue.

### Runtime assets

`Resources.Load` uses extensionless keys under `Assets/Resources/`. Other loaders open actual files beneath `Application.streamingAssetsPath`. Preserve filenames, case, format versions, importer settings and GUIDs.

| Under `Assets/Resources/` | Reader or purpose |
|---|---|
| `LastShopper.fbx`, `LastShopperPaint.png` | `GhostRig.Attach` needs the rig, expected parts and eye line. A missing rig can fail startup. |
| `InteractionProps.bytes`, `SecurityCard.bytes` | Gzip `LSP1` packets used by the interactive props. |
| `NightWorks/` | Four `NWP1` packets for Cabinet, Component, Console and Diagram plus `Surfaces.png`. |
| `ShopStock/`, `StorefrontBrands/`, `WingStores/`, `Corridor/` | Stock meshes and atlases, local signs and surface maps. The stock packets use different formats; do not apply one importer to every region. |
| `LastShutterTitle.bytes` | Raw PNG data for the wordmark, not a compressed geometry packet. |
| `PharmacyShaders/`, `AtriumFountainFlow.shader` | Retained PlainLit, GlowLit, StoneLit, GlowStoneLit and Flat materials plus the custom water shader. Removing apparently unused materials can strip runtime variants. |

All **10** non-meta files in `Assets/StreamingAssets/` matched the inspected player's `Last Shutter_Data/StreamingAssets/` by SHA-256. The packet labels below are the decoded four-byte headers after gzip decompression.

| File | Header | Purpose |
|---|---|---|
| `AtriumClock.bytes` | LAC1 | Clock case, dial and hands |
| `AtriumFountain.bytes` | AFT1 | Basin and water geometry |
| `ClosingShift.bytes` | G04A | 24 kHz mono shutter and PA audio |
| `MallFixtures.bytes` | LSF1 | Architectural fittings |
| `RealMallSurfaces.bytes` | RMS1 | Material maps |
| `ShopAccess.bytes` | SAP1 | Interior models and atlas |
| `NightCity/District.bytes` | KLD1 | District mesh groups |
| `NightCity/Petronas.bytes` | KLC1 | Twin Towers and bridge |
| `NightCity/District.png` | PNG | District atlas |
| `Lif17.png` | PNG | Three notes plus the signed slip. The filename is **Lif17**, without a t. |

Direct file reads are a Windows implementation assumption. A future port must handle platforms where streamed files cannot be opened as ordinary local paths.

### Audio and attribution

`Assets/Resources/LastShutterAudio/` contains **35 PCM WAVs at 48 kHz, 16 bit**: three ambience stems, nine actions, five ghost cues and eighteen footsteps. The 29 s mall bed runs against two 24 s threat loops. `SliceAudio.Tick` mixes by threat and actual stride. `ShopperArrival.wav` and `ShopperPursuit.wav` sit separately at the Resources root and match the 5.8 s and 2.7 s films. Opening audio comes from the streamed packet. The radio and epilogue also synthesize cues at runtime.

Retain `AUDIO-CREDITS.md`, the embedded `LastShutterAudio/Credits.txt` and the player sidecar `AUDIO-CREDITS.txt`. The project credits identify 29 Freesound recordings by 27 contributors as CC0 1.0. That notice covers those recordings only. `AUDIO-SHA256SUMS.txt` is historical: all 35 original WAVs match, but the listed versions of `SliceAudio.cs` and `SliceDemo.cs` have changed. Do not treat it as the current package manifest.

Keep the **Made by Risterz** credit. No project-wide license was identified in the inspected root. Confirm permission for source, models, artwork and recognisable brand signs before redistribution. Review the licenses and third-party notices for the resolved packages. In-game brands do not imply endorsement.

## Build and regression tests

### Build in the Editor

Save changes and exit Play mode. Choose **Last Shutter → Build Windows Prototype**. `PharmacySetup.BuildWindows` configures URP and builds only `Assets/Scenes/Pharmacy.unity` for `StandaloneWindows64` with `BuildOptions.None`. The output path is fixed. A build writes into `Builds/Windows/`, so use a separate working checkout if you need to preserve an existing player.

### Repeatable batch runs

Close the interactive Editor for this checkout. Use PowerShell at the project root on a machine with the matching licensed Editor, Windows support and real graphics. Adjust `$unity` if Hub uses a custom install folder. The following block runs the two main tests sequentially, not the build.

```powershell
$ErrorActionPreference = 'Stop'
$root = (Get-Location).Path
$unity = Join-Path $env:ProgramFiles 'Unity\Hub\Editor\6000.7.0f1\Editor\Unity.exe'
if (!(Test-Path $unity) -or !(Test-Path 'Assets\Scenes\Pharmacy.unity')) {
    throw 'Check the Unity editor path and the project root.'
}
$qa = Join-Path $root 'QA'
New-Item -ItemType Directory -Path $qa -Force | Out-Null
function Invoke-Shift([string]$Method, [string]$Marker, [switch]$Sync) {
    $log = Join-Path $qa ($Method + '-' + (Get-Date -Format 'yyyyMMdd-HHmmssfff') + '.log')
    $cmd = '-batchmode -projectPath "{0}" -executeMethod LastShutter.EditorTools.{1} -logFile "{2}"' -f $root,$Method,$log
    if ($Sync) { $cmd += ' -quit' }
    $p = Start-Process -FilePath $unity -ArgumentList $cmd -Wait -PassThru
    if ($p.ExitCode -ne 0 -or !(Select-String -LiteralPath $log -SimpleMatch $Marker -Quiet)) {
        throw "Check $log (process exit $($p.ExitCode))"
    }
    Write-Host "Passed: $Method"
}
Invoke-Shift 'FullMallSmoke.Run' 'FULL_MALL_SMOKE PASS'
Invoke-Shift 'FullMallSmoke.RunBlackout' 'BLACKOUT_QA PASS'
```

After those pass, build in the same PowerShell session. This also copies the audio credit sidecar, which the Editor build method does not create on a clean output.

```powershell
Invoke-Shift 'PharmacySetup.BuildWindows' 'Last Shutter: built' -Sync
$exe = 'Builds\Windows\Last Shutter.exe'
if (!(Test-Path $exe)) { throw 'Player is missing.' }
Copy-Item 'Assets\Resources\LastShutterAudio\Credits.txt' 'Builds\Windows\AUDIO-CREDITS.txt'
Get-FileHash 'Builds\Windows\Last Shutter_Data\Managed\Assembly-CSharp.dll'
```

**Do not add `-quit` or `-nographics` to Play Mode tests.** They enter Play, render frames and exit themselves. Use `-Sync` only for synchronous methods such as `PharmacySetup.Prepare`, `PharmacySetup.BuildWindows` or `AudioSmoke.Run`. Require exit code 0 **and** the expected terminal message. Inspect the first failing assertion and its stage in `QA/`. Preserve any needed screenshots before another run reuses their names.

### Test selection

All entries below use the `LastShutter.EditorTools.` prefix supplied by `Invoke-Shift`.

| Method | Expected marker | What it checks |
|---|---|---|
| `FullMallSmoke.Run` | `FULL_MALL_SMOKE PASS` | Real controller movement, collision, quests, films, pursuit, both exits and retry |
| `FullMallSmoke.RunBlackout` | `BLACKOUT_QA PASS` | Four cabinet locations, lighting, torch, pause, restoration and retry |
| `FullMallSmoke.RunEscalatorProof` | `ESCALATOR_SMOKE PASS` | Cross-floor pursuit, landing continuity, occlusion and capture |
| `FullMallSmoke.RunStoryReplay` | `STORY_REPLAY PASS` | Notes, endings, Night Shift and retry in one process |
| `FullMallSmoke.RunStoryUnlock` | `STORY_UNLOCK PASS` | First half of the cold-restart test; use the next row immediately |
| `FullMallSmoke.RunStoryReplaySaved` | `STORY_REPLAY PASS` | Second Unity process, same checkout, preserved QA profile and `Library/` |
| `TitleSmoke.Run` / `PauseSmoke.Run` | `TITLE_SMOKE PASS` / `PAUSE_SMOKE PASS` | Responsive UI, click paths, pause, practice and preferences |
| `StockSmoke.Run` | `STOCK_SMOKE PASS` | Physical shop placement and visible stock |
| `AudioSmoke.Run` with `-Sync` | `AUDIO_SMOKE PASS` | Imported sound, dispatch and loop bindings, not speaker output |

`FullMallSmoke.cs` shares its partial class with `AtriumChecks.cs`, `BlackoutChecks.cs`, `EscapeChecks.cs`, `FilmChecks.cs`, `RealismChecks.cs`, `ShiftChecks.cs`, `StoryReplayChecks.cs` and `SurfaceSweep.cs`. Call the class methods above, not the filenames. Other entry points live in `PharmacySetup.cs`, `AudioSmoke.cs`, `TitleSmoke.cs`, `PauseSmoke.cs` and `StockSmoke.cs`. Treat `PharmacySmoke.cs` as an older diagnostic: it expects URP-prefixed shader names, whereas the fountain uses `LastShutter/Atrium Water`.

### Reference results and release checks

These are **existing run records**, not a new build or benchmark. The native smoke log confirms startup; the route tests use the real controller and scripted interactions inside Unity, not physical keyboard input.

| Existing evidence under `QA/` | Recorded result |
|---|---|
| `Mall-BLbed4b5f5a.log` | Full mall pass: eight escalator trips, 143/143 visible stock meshes, south route 75.63 game seconds, B1 route 80.11. |
| `Blackout-BLbed4b5f5a.log` | All four cabinet locations, normal south and secret Night Shift B1 routes, torch contrast, capture, retry and reset passed. |
| `Title-BLbed4b5f5a.log` and `Pause-BLbed4b5f5a.log` | Title credit and controls passed at three sizes. Pause also covered 1920 × 720. |
| `BuildWindows-BLbed4b5f5a.log` and `Native-BLbed4b5f5a.log` | Build exited 0. Windows startup on a GTX 1650 reached “Last Shutter ready: live title, creator credit and mall loaded.” |
| Earlier `StoryUnlock-NSb1f767a7e2r.log` and `StoryReplay-NSb1f767a7e2r.log` | Unlock survived a cold restart. The fixture exercised all nine Night Shift pairs. |

Before delivering a new build:

- [ ] Launch the packaged EXE outside the Editor. Check mouse capture, sound, M/J, focus loss, resume, controls and both exits.
- [ ] Try an invalid relay order, an unseen and a witnessed locker entry, a chase across both landings, a CCTV capture, then a Dispatch retry. Check that the next full run starts clean.
- [ ] Compare the same camera before and after graphics changes. Pan across Cinema Walk, Watsons, L2, B1 and the clock. Check for flickering surfaces, unreadable signs, pink materials and clipped skyline. Compare normal, emergency and restored lighting with the torch both off and on.
- [ ] Keep the player EXE, `Last Shutter_Data/`, `MonoBleedingEdge/`, `D3D12/`, support DLLs, crash handler and credits together. Check all ten streamed files against the source revision. Exclude `Last Shutter_BackUpThisFolder_ButDontShipItWithYourGame/` and private logs. Do not distribute just the EXE or a replacement DLL.

## Change guide and troubleshooting

| If you change or observe this | Check these dependencies first |
|---|---|
| No mall in the Scene view | Expected before Play. If Play also fails, check the enabled `SliceDemo` on the root, matching scene and script GUIDs, package versions, layer 8 and the first Console exception. |
| Add a room or move a wall | Update visual geometry, physical blockers, `PursuitGrid` bounds and support, map drawing, navigation targets, camera framing and QA routes. Synchronize transforms before building the affected grid. Never bridge an atrium void with a clear ray. |
| A door looks open but the Shopper will not pass | Check collider state at the end of the animation. Follow the Watsons `RefreshGround` or B1 `RefreshBasement` pattern. Rebuilding every frame is unnecessary. |
| Change the relay code | Update `Circuit`, `RelayHint`, the physical NightWorks diagram, HUD and map copy, `EnterRelay` and tests that inspect the order. Test wrong first, middle and last digits. |
| Change a quest object or add a stage | Update `Stage`, `Playing`, `ActionPoint`, `Nearby`, `Interact`, `Goal`, `Leg`, prompts, pause objective, sound and reset rules together. Check all Night Shift sites and practice entry. |
| Correct a ghost or locker animation | Keep rig part names and the eye anchor. Check hand contact after the door moves. Re-test first sight, skip, comfort, forced opening, capture and camera restoration. |
| Lighting silently stops affecting one zone | Check exact hierarchy, material and lamp names, including spaces and literal slashes. Surface and blackout bindings use names. Check the normal-light pass runs first and the streamed packet is present. |
| White patches flash while turning | Inspect overlapping coplanar faces and redundant caps at the same camera position. Repair or separate the surfaces. Dimming the torch hides the symptom and changes unrelated scenes. |
| An asset exists in Editor but not in the player | Check extensionless Resources keys, import metadata, retained shader variants, binary format and the deployed StreamingAssets copy. Changing a source script or a Resources file requires a player rebuild. |
| A refactor breaks only QA | Several Editor checks use reflection on private names such as `stage`, `Nearby` and `MovePlayer`. Update the fixture alongside the production rename. Keep the underlying reach, collision and result assertions. |

## Proposed two-player co-op

**Design proposal only.** The current build has no lobby, transport, matchmaking, server or second-player runtime. `ProjectSettings/MultiplayerManager.asset` is not a network implementation. Keep the offline campaign independent of any online sign-in.

A useful first milestone is one private room code, one host, one guest and the regular south exit. Let one guard watch CCTV and trigger the Machines radio while the other retrieves the fuse. Require both guards at KELUAR with the shared keycard. For this first prototype, either capture ends the run.

| Proposed owner | Responsibility |
|---|---|
| Host, shared | Run one Shopper and one quest state. Commit each pickup once. Replicate relay contacts, doors, blockers, radio cooldown, blackout phase, target and outcome. |
| Host, per guard | Validate movement, floor, reach, line of sight, stamina, battery recipient, locker occupancy and exit readiness. Keep evidence of sightings and hiding separate for each guard. |
| Owning client | Send numbered inputs. Predict local movement, reconcile to the host and interpolate the remote body. Only the local guard owns controls, a camera and a listener. |
| Local presentation | Render CCTV from replicated actors rather than sending video. Keep sound, comfort and channel selection local. A personal map or menu stops only that guard's input. |

Extract run rules from `SliceDemo` before adding a second avatar. `Escalator` and `UpperMall` currently resolve one player. Drive belt phase from shared gameplay time. Defer B1 until `LoadingBay.InBasement` and `Transfer` no longer deactivate the entire dock or return the ghost to G when just one guard leaves.

Use a versioned snapshot at start and resync. Order changes by run ID and revision and ignore duplicates. Freeze both guards for shared films and resume on a host cue or unanimous skip. Synchronize blackout time and early restoration, not every lamp. Never overwrite solo checkpoints or unlocks.

**Acceptance test:** connect two matching builds by code. Under latency, race the same pickup and locker, separate across floors, watch CCTV during the reveal and restore power early. Verify one result per action and no win with only one guard present. Handle disconnects without awarding a win. Re-run solo regression before expanding to B1, Night Shift, late joins or matchmaking.
