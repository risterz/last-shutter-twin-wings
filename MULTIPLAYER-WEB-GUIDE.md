# Last Shutter: Twin Wings — 2-Player Web Multiplayer Guide

**Target:** 2-player online co-op on a website (no install)  
**Target Playtime:** 15–20 minutes per match  
**Communication:** Players talk on WhatsApp (external call) + in-game zone HUD & quick pings  
**Base Project:** `D:\Chatgpgt\Last Shutter Unity Prototype` (Unity `6000.7.0f1`, URP `17.7.0`, `WebGLSupport` installed)

---

## 1. Overview & Goals

The current solo prototype runs an optimal route in ~75–80 seconds (3–5 minutes for a new player) because it is a single-item linear chain (`Pass -> Cabinet -> Fuse -> Breaker -> 2-3-1 -> Keycard -> Exit`).

To turn **Last Shutter** into a tense **15–20 minute 2-player browser co-op game** without rebuilding the mall from scratch:
1. Keep the offline solo game intact.
2. Export the Unity project to **WebGL** (keeping all 3 decks, lighting, audio, CCTV, and Malaysian storefronts).
3. Connect two browser tabs through a lightweight **Node.js WebSocket room server** using **Host-Authoritative** sync (Player 1's browser runs the Shopper AI and quest truth; Player 2's browser sends inputs/actions and renders synced state).
4. Expand the quest into a **3-Act, 3-Fuse, Rescue + Dual-Extraction** loop designed around two friends calling out locations and codes over WhatsApp.

---

## 2. Expanded 15–20 Minute Co-op Design

### Match Structure (3 Acts)

| Act | Target Time | Core Objectives | Threat Escalation |
|---|---|---|---|
| **Act 1: Sweep & Prep** | 0–4 min | Both guards spawn at South Arcade `(0, -7)` during the closing PA. Grab **L2 Dispatch Pass**, open the **Watsons** shortcut, pick who carries the **1 Machines Super-Torch** and **1 Remote Lure Fob**, and read **3 Shift Memos** revealing tonight's fuse zones. | Shopper stays dormant (`Waiting`) until the first fuse is pulled (or a major alarm sounds). |
| **Act 2: 3-Fuse Hunt & CCTV Relay** | 4–12 min | Recover **3 Circuit Fuses** from randomized cabinets across **L2 Stores**, **G Opened Storefronts**, and **B1 Loading Bay**. Install fuses, then solve a **randomized 4-step Relay Code** shown **only on Security CCTV monitors**. | **Fuse 1:** Arms Shopper + plays Lift Reveal.<br>**Fuse 2:** Dims wing lights + sharpens Shopper hearing.<br>**Fuse 3:** Full red-lamp emergency blackout + audio mimicry begins. |
| **Act 3: Rescue & Dual Extraction** | 12–18+ min | Grab the released **Security Keycard** and escape **together** through either exit. Both guards must survive or be rescued before extraction completes. | Full aggression patrol across all 3 decks; extraction triggers loud alarms. |

### Co-op Mechanics Designed for WhatsApp Calls

1. **CCTV-Locked Relay Puzzle (No Hardcoded `2 -> 3 -> 1`)**
   - Generate a random 4-digit sequence per match seed (e.g., `3 -> 1 -> 4 -> 2`).
   - Display each digit on a live **Security CCTV** feed overlay (`SecurityCctv.cs`), not on a static paper note.
   - **Guard A** sits in Security reading camera feeds and firing the **Machines Radio Lure** (`R`) to pull the Shopper away.
   - **Guard B** runs to the Cinema Walk breaker (`-20.94, 29.78`) and enters the numbers called out over WhatsApp.

2. **Rescue Loop (Replaces Instant Game-Over)**
   - In solo play, capture ends the shift in `1.04 s`. In 2-player co-op, instant wipes cut matches too short.
   - **New rule:** When the Shopper catches a guard, she drags them into **Lift 04** or the nearest locked locker for **45 seconds** with loud double-knock audio cues and a flashing map/CCTV marker.
   - The free guard must lure the Shopper away and press `E` to unlock their partner.
   - **Defeat condition:** Both guards are trapped/down at the same time, or the 45s timer hits zero.

3. **Dual-Action Extraction (Both Guards Needed)**
   - **South `KELUAR` Route:** Guard A holds the **Security Override Switch** (triggers a 12-second alarm), unlocking the South shutter for Guard B to raise. Both guards must cross `(0, -11.8)` together.
   - **B1 Loading Bay Route:** Expand `WindingTime` in `LoadingBay.cs` from `7.0` s to `20.0` s in co-op. Guard A winds the noisy crank while Guard B watches the B1 stair door (`BreachPoint`) with torch/lure.

4. **Open 3–4 More Existing Storefronts**
   - `MallWingStores.cs` already builds 24 Malaysian storefronts, while `ShopAccess.cs` currently opens only `Watsons` and `Machines`.
   - Reuse the `ShopAccess.cs` sliding-door pattern to open 3–4 existing shops for randomized fuses, tools, and clues:
     - **`MrDiy`** — Fuse cabinet / bolt cutter spawn
     - **`FamilyMart`** — Single-use stamina drink / rescue kit
     - **`GSC`** — West wing sub-breaker / hiding loop
     - **`Popular`** — Visitor 17 lore clues & shift memo

5. **v1 Co-op Quality-of-Life & Horror Polish**
   - **Live Zone Banner on HUD:** Always display exact deck + wing + nearest shop (e.g., `G · CINEMA WALK · GSC`) so players give instant WhatsApp callouts without opening the map.
   - **Distinct Guard Avatars:** Guard 1 wears a **yellow** reflective vest; Guard 2 wears a **cyan** reflective vest. Both have visible 3D volumetric flashlight cones so partners spot each other across the dark atrium and on CCTV.
   - **2-Item Role Split (Swappable at Dispatch):**
     - **Machines Super-Torch:** Brighter beam, wider range, faster stamina recovery (`FitBattery` stats).
     - **Remote Lure Fob:** Triggers the Machines radio lure remotely once per 25s cooldown.
   - **Visitor 17 Audio Mimicry:** During Act 2/3 blackout, the Shopper occasionally plays fake Lift 04 double-knocks or distant footsteps near empty aisles so friends question each other on WhatsApp.
   - **Quick World Ping (`G` or Middle-Click):** Drops a 5-second marker (`SHOPPER`, `OBJECTIVE`, `MEET`) visible on HUD, map, and CCTV.
   - **Post-Shift Report & 1-Click Rematch:** Shows shift time, rescues, CCTV spots, Visitor 17 notes found, and starts a new randomized seed inside the same room without re-entering codes.

---

## 3. Website & Networking Architecture

### Why Host-Authoritative over WebSocket Relay?
- Browsers **cannot** open raw UDP sockets or act as TCP servers.
- Running a headless Unity physics server on the cloud is expensive and complex.
- For **2 trusted friends**, a tiny **Node.js WebSocket relay server** (~150 lines) paired with **Host-Authoritative** simulation in Player 1's WebGL browser is fast, free/cheap to host, and preserves all existing Unity physics, `PursuitGrid` A*, and line-of-sight checks.

```text
  [Player 1 Browser: HOST]                         [Player 2 Browser: GUEST]
  ┌─────────────────────────┐                      ┌─────────────────────────┐
  │ Unity WebGL Build       │                      │ Unity WebGL Build       │
  │ - Local SlicePlayer     │                      │ - Local SlicePlayer     │
  │ - Authoritative AI      │                      │ - Interpolated Ghost    │
  │   (GhostPursuit + Grid) │                      │ - Interpolated Guard 1  │
  │ - Authoritative Quests  │                      │ - Sends Pos + Actions   │
  │ - Local CCTV Render     │                      │ - Local CCTV Render     │
  └───────────┬─────────────┘                      └───────────┬─────────────┘
              │ WSS (JSON / Compact Packets, 15–20 Hz)         │
              └──────────────► [Node.js WS Server] ◄───────────┘
                               - 4-letter Room Codes
                               - Host / Guest Roles
                               - Relays & validates room membership
                               - Handles reconnect / disconnect
```

### Authority Matrix

| System | Owner | Sync Rule |
|---|---|---|
| **Local Movement & Camera** | Each Player locally | Client moves own `CharacterController`, sends `(x, y, z, yaw, pitch, flags)` at 15–20 Hz. Other browser interpolates `RemoteGuardAvatar`. |
| **Shopper AI (`GhostPursuit`)** | Host only | Host runs `PursuitGrid`, sight/hearing checks against **both** guards, and broadcasts Shopper `(x, y, z, yaw, mood, animState, targetGuard)` at 15 Hz. Guest drives `GhostRig` visually from received state. |
| **Quest Stage, Fuses, Relay, Keycard, Doors, Blackout** | Host only | Guest sends `ACTION_REQ(type, targetId)`. Host validates proximity/state once, mutates state, and broadcasts `STATE_EVENT` with monotonically increasing `rev` number. |
| **CCTV Feeds (`SecurityCctv`)** | Local per browser | **Never stream video.** Each browser renders its own 512×288 CCTV RenderTexture from replicated guard and Shopper transforms. |
| **Audio, Flashlight Toggle, Map, Pause, Comfort (`H`/`V`)** | Local per browser | Opening Map/Pause stops local player controls only — **never** pauses the shared simulation in Co-op mode. |

---

## 4. Step-by-Step Implementation Roadmap

### Phase 0 — Safety & Solo Preservation
1. Create a clean git branch (or duplicate backup folder) before modifying scripts.
2. Add a runtime mode flag `bool IsCoop` and `bool IsHost` to `SliceDemo.cs`.
3. Keep offline single-player startup (`Enter` -> Solo) completely unchanged so all existing Editor smoke tests (`FullMallSmoke.Run`, `FullMallSmoke.RunBlackout`) stay green.

---

### Phase 1 — Make the Unity Prototype WebGL-Ready

`WebGLSupport` is already installed in your Unity `6000.7.0f1` Editor (`Resources` = 33.03 MB, `StreamingAssets` = 8 MB). Complete these fixes before adding networking:

#### 1.1 Fix Direct Disk Reads (Critical WebGL Blocker)
Currently, **8 runtime scripts** call `File.OpenRead`, `File.Exists`, or `File.ReadAllBytes` against `Application.streamingAssetsPath`. On WebGL, `streamingAssetsPath` is an HTTP URL, so `System.IO.File` calls will crash startup.

Affected files:
- `Assets/Scripts/AtriumClock.cs` (line 39 — `AtriumClock.bytes`)
- `Assets/Scripts/AtriumFountain.cs` (line 38 — `AtriumFountain.bytes`)
- `Assets/Scripts/ClosingShift.cs` (line 146 — `ClosingShift.bytes`)
- `Assets/Scripts/MallFixtures.cs` (line 37 — `MallFixtures.bytes`)
- `Assets/Scripts/NightCityData.cs` (lines 42–43 — `NightCity/District.bytes`, `Petronas.bytes`, `District.png`)
- `Assets/Scripts/RealMallSurfaces.cs` (lines 325–326 — `RealMallSurfaces.bytes`)
- `Assets/Scripts/ShopAccess.cs` (lines 214–215 — `ShopAccess.bytes`)
- `Assets/Scripts/SliceDemo.cs` (lines 1707–1709 — `Lif17.png`)

**Simplest Fix (Zero Async Refactor):**
1. Create `Assets/Scripts/PacketIO.cs` with two methods: `Stream OpenPacket(string relativePath)` and `byte[] ReadBytes(string relativePath)`.
2. For WebGL builds (`#if UNITY_WEBGL && !UNITY_EDITOR`), copy the 10 files (8 MB total) into `Assets/Resources/StreamedPackets/` (keeping `.bytes` extension; rename `Lif17.png` and `District.png` to `.bytes` or load as `Texture2D`) and return `new MemoryStream(Resources.Load<TextAsset>(...).bytes)`.
3. On Windows standalone/Editor, keep reading `Application.streamingAssetsPath` as before (or use the unified `Resources` loader on all platforms to avoid duplicate copies).

#### 1.2 WebGL Browser Constraints
- **Pointer Lock & Audio Autoplay:** Browsers only grant mouse lock (`Cursor.lockState = CursorLockMode.Locked`) and WebAudio playback directly inside a user click/keypress event. Trigger cursor lock and `AudioListener` resume on the **"Enter Mall" / "Begin Shift"** click, and re-lock when clicking back on the canvas after pressing `Esc`.
- **Disable `Esc` Conflict:** Pressing `Esc` in a browser always exits pointer lock first. Bind pause to **`P`** as primary in WebGL (and handle pointer-lock loss gracefully by showing a clean "Click to Resume" overlay instead of locking up).
- **WebGL URP Tuning:** Create a WebGL quality preset or configure `PharmacyURP.asset` for WebGL:
  - Keep `Forward` rendering, `HDR` optional (test performance on integrated GPUs).
  - Lower `additionalLightsShadowmapResolution` from `2048` to `1024` for WebGL.
  - Set WebGL Compression Format to **Brotli** (fallback Gzip) and enable **Decompression Fallback** if your host does not serve `Content-Encoding: br`.

#### 1.3 Add `BuildWebGL()` to `Assets/Editor/PharmacySetup.cs`
Add a new menu item next to `BuildWindows`:
- Menu: `[MenuItem("Last Shutter/Build WebGL Prototype")]`
- Target: `BuildTarget.WebGL`
- Output folder: `Builds/WebGL`
- Scene list: `Assets/Scenes/Pharmacy.unity`
- Test locally by serving `Builds/WebGL` with a local HTTP server (e.g., `npx serve Builds/WebGL` or Python `http.server`) and confirming Solo mode plays end-to-end in Chrome/Edge before adding networking.

---

### Phase 2 — Node.js WebSocket Server & Unity WebGL JS Bridge

#### 2.1 Create the Room Server (`server/server.js`)
Create a sibling folder `server/` (outside `Assets/`) with Node.js + `ws`:

```bash
mkdir server && cd server
npm init -y
npm install ws
```

Server responsibilities:
- Maintain a `Map<roomCode, { hostWs, guestWs, seed, started }>` in memory.
- Handle 4 message types:
  1. `CREATE_ROOM` -> generates 4-letter code (e.g., `K7MP`, avoiding `O/0/I/1`), assigns sender as `host`, returns `{ type: "ROOM_CREATED", code, role: "host" }`.
  2. `JOIN_ROOM(code)` -> validates room exists and has `< 2` players, assigns sender as `guest`, notifies both `{ type: "ROOM_READY", code, seed }`.
  3. `RELAY(payload)` -> forwards gameplay packets between `hostWs` and `guestWs` without blocking.
  4. `REMATCH` -> host generates fresh `seed`, notifies both clients to reload the shift cleanly inside the same room.
- Add a 15-second ping/pong heartbeat and notify the remaining player immediately on `PEER_DISCONNECTED`.

#### 2.2 Unity WebGL WebSocket Bridge
Because `System.Net.WebSockets.ClientWebSocket` is not supported in Unity WebGL builds, use a small browser JavaScript plugin:
1. Create `Assets/Plugins/WebGL/LastShutterNet.jslib` exposing:
   - `LSNet_Connect(urlPtr)`
   - `LSNet_Send(msgPtr)`
   - `LSNet_Close()`
   - Callbacks back into Unity via `SendMessage("LastShutterNet", "OnNetOpen", "")`, `"OnNetMessage"`, `"OnNetClose"`.
2. Create `Assets/Scripts/CoopNetClient.cs`:
   - Uses `#if UNITY_WEBGL && !UNITY_EDITOR` to call `LastShutterNet.jslib`.
   - Uses standard C# `ClientWebSocket` in Unity Editor so you can test **Editor + Browser** or **2 Editor windows** locally.
3. Keep payloads tiny (compact JSON or flat delimited strings at 15–20 Hz):
   - `P` (Player Pose, 15 Hz): `x,y,z,yaw,pitch,flags` (flags = sprinting, torchOn, hidden, inCctv, downed)
   - `G` (Ghost Pose, 15 Hz, Host -> Guest): `x,y,z,yaw,mood,targetIdx,doorProgress`
   - `A` (Action Request, Guest -> Host): `actionType,targetId,extra`
   - `E` (Authoritative Event, Host -> Guest): `rev,eventType,payload` (fuse taken, relay digit, blackout start/end, locker trapped, rescued, ping placed, exit state)

---

### Phase 3 — Decouple Single-Player Assumptions in Unity

Inspect and refactor these exact scripts to support 2 guards:

1. **`Assets/Scripts/RemoteGuardAvatar.cs` (New Script)**
   - Builds a simple stylized guard mesh (capsule torso + head + high-vis vest stripe in **Yellow** for Host, **Cyan** for Guest) plus a child `Spot` flashlight and translucent volumetric light cone mesh.
   - Smoothly interpolates position/yaw/pitch from incoming `P` packets (`Vector3.Lerp` / `Quaternion.Slerp` over ~80 ms buffer).
   - Plays 3D spatialized footsteps using `SliceAudio` clips when remote velocity > `0.2 m/s`.
   - **Important:** Do **not** attach `SlicePlayer`, `Camera`, or `AudioListener` to the remote avatar.

2. **`Assets/Scripts/Escalator.cs`**
   - Currently `Start()` caches a single `SlicePlayer rider` and `LateUpdate()` pauses belt treads when `rider.Paused` is true.
   - **Change:** In Co-op mode, drive `Phase` from shared unpaused match time (never stop belts when one player opens their map/menu). `Escalator.Move(CharacterController, ...)` already works cleanly for any player's controller.

3. **`Assets/Scripts/LoadingBay.cs`**
   - Currently `InBasement` toggles `cellar.gameObject.SetActive(value)` and resets `Breached` and `stairsDoor` whenever `false`.
   - **Change:** In Co-op mode, keep `cellar` active whenever **either guard OR the Shopper** is in B1 (or keep `cellar` active for the whole co-op shift so Guard 1 on G and Guard 2 in B1 never despawn each other's floor).

4. **`Assets/Scripts/GhostPursuit.cs`**
   - Currently holds one `SlicePlayer player;` and computes `SameFloor`, `Sees`, `HearFootfall`, and `CaptureSurface` for that single reference.
   - **Change:**
     - Introduce a lightweight struct `GuardTarget { int Id; Vector3 Pos; Vector3 EyePos; bool Hidden; bool Downed; bool Sprinting; float Speed; int LockerIndex; }`.
     - Host populates `GuardTarget[2]` every frame from local `SlicePlayer` + latest `RemoteGuardAvatar` state.
     - Run `Sees()`, `HearFootfall()`, and `CaptureSurface` against all non-downed guards; prioritize closest visible target (with hysteresis so the Shopper does not oscillate between two guards).
     - On Guest, disable `GhostPursuit` AI stepping and let `GhostRig` animate directly from Host's `G` packets.

5. **`Assets/Scripts/SliceDemo.cs`**
   - Extract session rules (quest stage, fuses collected, relay progress, blackout clock, radio cooldown, rescue state) into a clean `CoopSessionState` class.
   - In Co-op mode, opening Map (`M`), Records (`J`), or Pause (`P`) locks only local movement/look while the mall simulation, Shopper, and timers keep running.
   - Synchronize lift reveal & first pursuit films: either play a brief non-blocking HUD/camera cue, or freeze both guards cleanly on Host cue with unanimous/host skip (`Space`).

6. **`Assets/Scripts/SecurityCctv.cs`**
   - No video streaming needed. Ensure both `RemoteGuardAvatar` and `GhostRig` are on visible render layers so CCTV cameras naturally show your partner's vest, flashlight cone, and the Shopper.
   - Add an overlay renderer/label on each CCTV channel to show one digit of the randomized 4-step relay code.

---

### Phase 4 — Implement the 15–20 Minute Expanded Quest

1. **Co-op Seed Generator (`CoopSeed`):**
   - Extend `NightSeed` in `SliceDemo.cs` to deterministically pick:
     - 3 Fuse Cabinet locations (1 on L2, 1 in an opened G shop, 1 in B1 or opposite wing)
     - 4-digit Relay Code (digits 1–4, shuffled)
     - Shopper patrol variant (1–3)
     - 3 Shift Memo hints pointing to the chosen fuse shops

2. **Expand Walk-In Shops (`ShopAccess.cs` + `MallWingStores.cs`):**
   - Reuse the `Watsons` / `Machines` doorway cutout and sliding-panel logic for `MrDiy`, `FamilyMart`, `GSC`, and `Popular`.
   - Call `Physics.SyncTransforms()` and `ghost.RefreshGround()` whenever a shop door finishes opening (matching the existing Watsons pattern).

3. **Rescue System (`Lift 04` / Locker Trap):**
   - Replace direct `Stage.Scare -> Stage.Caught` game-over in Co-op with `TrapGuard(guardId, trapSite)`.
   - Downed guard sees a claustrophobic trapped view + 45s countdown + "Press Space to Knock" cue (sends audio/HUD ping to partner).
   - Partner approaches trap site and holds `E` for `2.5 s` to free them (brief 3s grace invulnerability).

4. **Role Tools, Mimicry & Quick Pings:**
   - Add **Remote Lure Fob** pickup (spawns at Dispatch or Security); pressing `T` triggers the Machines radio lure remotely if off cooldown.
   - Add **Zone HUD** lookup table mapping `(deck, x, z)` bounds to readable callout strings (`L2 · STORES`, `G · CINEMA WALK · GSC`, `B1 · LOADING BAY`).
   - Add **Quick Ping** (`G` key): raycasts forward, sends `E(PING, x, y, z, label)` so both guards see a 5-second world icon + map marker.
   - Add **Audio Mimicry** timer during Act 2/3 blackout: every 35–50s, Host triggers a fake knock or footstep clip at an unoccupied aisle near one guard.

5. **Dual-Action Exits & Post-Shift Screen:**
   - **South `KELUAR`:** Require Security Override hold (12s) + gate activation + both non-downed guards within exit volume.
   - **B1 Bay:** Set co-op crank duration to `20.0 s` + both guards crossing the raised shutter.
   - Build a Co-op Summary UI showing shift duration, rescues, notes collected (3/3 unlocks Visitor 17 epilogue), and a **"New Shift (Rematch)"** button.

---

### Phase 5 — Website Lobby & Deployment

#### 5.1 Website Wrapper (`web/index.html`)
Wrap the Unity WebGL build in a clean dark-themed HTML/CSS landing page:
- **Title & Quick Lobby UI:**
  - **"Create Private Shift"** button -> opens WebSocket -> gets 4-letter code (e.g., `K7MP`) + **"Copy Invite Link"** (`https://yourdomain.com/?room=K7MP`).
  - **"Join Shift"** input -> auto-fills if opened via `?room=K7MP`.
  - Shows connection status (`Waiting for partner...` -> `2/2 Ready — Start Shift`), plus a subtle note: *"Tip: Call your friend on WhatsApp for the best experience."*
- Pass `?room=...&role=...&ws=...` directly into the Unity WebGL instance (`unityInstance.SendMessage("LastShutterNet", "InitSession", json)`).

#### 5.2 Hosting (Free / Low-Cost Setup)

| Component | Recommended Host | Notes |
|---|---|---|
| **Static Website + Unity WebGL (`Builds/WebGL`)** | **Cloudflare Pages** or **Vercel** | Serves HTTPS automatically (required for `wss://` and Pointer Lock). Configure `_headers` / `vercel.json` for `.br` / `.gz` content-encoding and `application/wasm` MIME type. |
| **Node.js WebSocket Server (`server/`)** | **Render**, **Railway**, or **Fly.io** | Gives automatic TLS (`wss://your-server.onrender.com`). Keep memory tiny (< 128 MB for dozens of 2-player rooms). Note: free tiers sleep when idle (~20s cold wake); show a "Waking server..." spinner in the lobby. |

---

## 5. Testing & Release Checklist

Run tests in this exact order before sharing the website link:

1. **Solo WebGL Smoke Test:**
   - Serve `Builds/WebGL` locally. Complete a full solo run in Chrome/Edge.
   - Verify all 10 formerly-streamed assets load cleanly (clock, fountain, PA audio, fixtures, real surfaces, shop interiors, KL skyline, `Lif17.png`).
   - Verify pointer lock, audio playback, torch, CCTV, blackout, and framerate (target ≥ 45–60 FPS on mid-range laptop).

2. **Two-Tab Local Multiplayer Test:**
   - Run `node server/server.js` locally (`ws://localhost:8080`).
   - Open two browser windows side by side (Host + Guest via room code).
   - Verify:
     - Both avatars and flashlight cones sync smoothly across G, L2, escalators, and B1.
     - One player opening Map (`M`) or Pause (`P`) does **not** freeze the other player or escalators.
     - Both players racing to click the same fuse cabinet only grant the fuse **once**.
     - Guard A sees Guard B and the Shopper moving live on Security CCTV.
     - Getting caught triggers the 45s Rescue Loop and unlocking restores the guard cleanly.
     - Disconnect/refresh by either player shows a clean return-to-lobby state (no frozen screen).

3. **Real WhatsApp Co-op Playtest (Full 15+ Min Run):**
   - Deploy static WebGL + `wss://` server.
   - Play a full match with a friend over WhatsApp from two separate networks.
   - Time the shift: tune fuse count, blackout duration, or B1 crank duration if the run finishes under 15 minutes or drags past 25 minutes.

4. **Solo Regression Check:**
   - Confirm offline Windows build still passes `LastShutter.EditorTools.FullMallSmoke.Run` and `FullMallSmoke.RunBlackout` with zero regressions.
