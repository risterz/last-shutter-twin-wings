<div align="center">

<img src="Cloudflare/public/lift-04.png" alt="Last Shutter: Twin Wings at Service Lift 04 in Galeri Seri" width="100%" />

# LAST SHUTTER: TWIN WINGS

**Two night guards. One locked Kuala Lumpur mall. Get out together.**

Made by **Risterz** · Galeri Seri, Kuala Lumpur

[![Unity 6000.7.0f1](https://img.shields.io/badge/Unity-6000.7.0f1%20URP-11181c?style=for-the-badge&logo=unity&logoColor=white)](ProjectSettings/ProjectVersion.txt)
[![WebGL 2](https://img.shields.io/badge/Target-WebGL%202%20(Desktop%20%2B%20Mobile)-1b3a4b?style=for-the-badge&logo=webgl&logoColor=white)](Cloudflare/START-HERE.md)
[![Cloudflare Workers](https://img.shields.io/badge/Relay-Cloudflare%20Workers%20%2B%20DO-f38020?style=for-the-badge&logo=cloudflare&logoColor=white)](Cloudflare/wrangler.jsonc)
[![Languages](https://img.shields.io/badge/UI-Bahasa%20Malaysia%20%C2%B7%20English-c9a227?style=for-the-badge)](Cloudflare/public/index.html)
[![Build v23](https://img.shields.io/badge/Twin%20Wings-v23%20(Wire%2022)-7cdde4?style=for-the-badge)](Verification/Twin-Wings-v23.md)
[![Live Demo](https://img.shields.io/badge/Play%20Live-workers.dev-2ea44f?style=for-the-badge&logo=cloudflare&logoColor=white)](https://last-shutter-twin-wings.harisharraz02.workers.dev)

[Play Live](https://last-shutter-twin-wings.harisharraz02.workers.dev) · [Play Locally](#play-locally) · [Screenshots](#inside-galeri-seri) · [How the Shift Works](#how-the-shift-works) · [Controls](#controls) · [Architecture](#architecture) · [Deploy Live](#deploy-to-cloudflare-workers) · [Tests](#verification)

</div>

---

Closing time hits **Galeri Seri**, a Malaysian shopping mall spanning **L2 Stores**, **Ground Arcade**, **B1 Loading Bay & Plant**, and **Car Park B2**. The south shutter drops, the lights cut out, and the Shopper steps out of **Service Lift 04**.

**Last Shutter: Twin Wings** runs straight in a desktop or mobile browser with no install and no accounts. Play solo, or open a private 4-character room code for 2-player online co-op over voice call or in-game quick pings. Player 1's browser hosts the Unity WebGL 2 physics, Shopper pursuit AI, and quest truth; a Cloudflare Workers Durable Object pairs both seats, relays packets over `wss://`, and holds interrupted shifts for up to 30 seconds.

---

## Inside Galeri Seri

<table>
  <tr>
    <td width="50%" align="center">
      <img src="docs/media/pursuit.png" alt="The Shopper stalking down the Ground Arcade in Galeri Seri" width="100%" /><br />
      <sub><strong>Ground Arcade Pursuit</strong> · The Shopper tracks line of sight, footsteps, and witnessed locker entries across all three decks.</sub>
    </td>
    <td width="50%" align="center">
      <img src="docs/media/security-room.png" alt="Bilik Kawalan CRT CCTV desk and keycard lock" width="100%" /><br />
      <sub><strong>Bilik Kawalan (Security)</strong> · Live CRT feeds across CCTV 01 to 04, radio distraction, and the keycard lock.</sub>
    </td>
  </tr>
  <tr>
    <td width="50%" align="center">
      <img src="docs/media/relay-panel.png" alt="Cinema Walk power breaker and fuse relay" width="100%" /><br />
      <sub><strong>Cinema Walk Breaker</strong> · Three fuse slots, live camera codes, and a two-person bypass once the feed cuts.</sub>
    </td>
    <td width="50%" align="center">
      <img src="docs/media/b1-shutter.png" alt="B1 Loading Bay exit crank and raised shutter" width="100%" /><br />
      <sub><strong>B1 Loading Bay Exit</strong> · A 20-second cumulative handwheel crank while your partner braces the stairwell door.</sub>
    </td>
  </tr>
</table>

---

## Pick Your Guard

Before the host starts the shift, both players pick a display name (up to 24 characters), select **Male** or **Female** independently (both can pick the same model), and set **Bahasa Malaysia** or **English** per browser tab. Each browser remembers its own choices and tracks unlocked co-op endings from `0/4` to `4/4` (South exit, B1 Loading Bay, Car Park B2, plus the all-records epilogue).

<table>
  <tr>
    <td width="50%" align="center">
      <img src="ArtSources/Security/Male/Male-Guard-Patrol.png" alt="Male night security guard wearing yellow Guard 01 reflective trim" height="320" /><br />
      <strong>Guard 01 · Host (Gold Trim)</strong><br />
      <sub>1.771 m · 42,566 triangles · 17 joints · Handheld lens aim</sub>
    </td>
    <td width="50%" align="center">
      <img src="ArtSources/Security/Renders/Female-Guard-Full.png" alt="Female night security guard wearing cyan Guard 02 reflective trim" height="320" /><br />
      <strong>Guard 02 · Guest (Cyan Trim)</strong><br />
      <sub>1.612 m · 33,847 triangles · 17 joints · Independent character pick</sub>
    </td>
  </tr>
</table>

Editable Blender source kits and provenance live in [ArtSources/Security/README.md](ArtSources/Security/README.md).

---

## How the Shift Works

Every co-op match rolls a fresh seed for fuse cabinets, contact order, gauge sequence, and patrol route.

1. **Sweep and Split Gear:** Grab the L2 Dispatch pass, release the **Dr. Aduh** staff passage, read three shift memos across the mall's 24 fictional Malaysian parody stores, and split the **ManjaTek Super-Torch** and **Remote Lure Fob** (`T`).
2. **Three Fuses and Blackout:** Recover one fuse on L2, one in an opened ground-floor shop, and one via Service Lift 04 in B1. Pulling the first fuse wakes the Shopper; pulling the third drops the mall into emergency blackout.
3. **CCTV Contacts and Manual Bypass:** Install the fuses at Cinema Walk. One guard scans **CCTV 01 to 04** in Security and sends readings (`Space`) while the other closes the first two contacts. When the camera feed cuts, both regroup at Cinema Walk: one holds the left bypass charged while the partner closes contacts 3 and 4.
4. **Food Court and B1 Plant:** Collect the Security keycard, coordinate stall shutters and stamps across Nasi Lemak, Mi Kari, and Kopi Tarik (swapping CCTV operator midway), then head to the **B1 Plant** for the seeded 3-gauge sequence and a 5-second simultaneous hold on Panels A and B.
5. **45-Second Rescue Loop:** Capture does not end the match instantly. A trapped guard can knock loudly (`Space`) or send a silent all-clear (`R`). The free partner forces the latch in 2.5 seconds (`E`) or uses the quieter 5-second staff release behind **Dr. Aduh** (`Q` for route). Both down or a zero timer ends the shift.
6. **Three Dual-Guard Exits:** Both living guards must leave together.
   - **South `KELUAR`:** Hold the Security override for 6 seconds while your partner raises the south shutter.
   - **B1 Loading Bay:** Wind the crank for 20 cumulative seconds while your partner braces the B1 stairwell for up to 8 seconds (`E`).
   - **Car Park B2 (v18):** Take the freight panel beside the B1 return lift after clearing the main shift. One guard dispatches the lane sequence over CCTV while the partner confirms at the B2 call posts before crossing the open ramp together.

> **Optional Side Mysteries & Solo Shift (v17–v23):** Press `I` to open the field notebook or investigate optional cases: **Missing Guard** (Security archive), **Last Screening** (CSG's dented film reel), **After Hours** (south entrance brass shift roster remix), and the **Unclaimed Bag** mystery. In **Solo** mode, answer the emergency intercom near Lift 04 for **Last Call** (inspect the clock-out and maintenance slips, then file the case), and toggle **Field notes** on the map (`M`) for optional route hints. Service Lift 04 steel reflections, CCTV-only Shopper premonitions, and side-bay locker rattles fire once per shift without stealing camera control. Sound (`V`) and reduced motion (`H`) toggle independently.

---

## Controls

Opening Map (`M`), Records (`J`), or Pause (`P`) in co-op locks only your own movement. Match time, escalators, and the Shopper keep running.

| Key | Action |
| :--- | :--- |
| `W A S D` · `Shift` · Mouse | Move, sprint, and look |
| `E` | Interact, hold switches, rescue, wind crank, or brace stairs |
| `F` | Toggle flashlight |
| `Q` | Cycle CCTV camera, switch rescue route, or change exit marker |
| `G` or Middle Click | Drop a 5-second world and map pin |
| `X` · `B` | Silent team calls: "Ghost here" (`X`) or "Don't come yet" (`B`) |
| `R` · `T` | Security radio lure / silent rescue ping (`R`), Remote Lure Fob (`T`) |
| `Space` | Send CCTV reading, knock while trapped, or skip intro |
| `M` · `J` · `P` | Mall map, record book, local pause menu |
| `I` · `Tab` | Open field notebook / investigate clues (`I`), turn pages (`Tab`) |
| `[` · `]` | Cycle claim-register descriptions (Unclaimed Bag mystery) |
| `V` · `H` | Mute audio (`V`), toggle reduced motion and flash comfort (`H`) |

**Mobile & tablet touch play (v19–v22):** Landscape recommended. Use the left thumb stick (anchored on tablets) to walk, swipe right to look, and tap nearby visible objects to use or inspect them (hold for continuous mechanisms). Tap **Mark Ghost** while aiming at the Shopper for a fixed marker or to warn your partner at your location, and open **Tools / Alat** for map, casebook, and CCTV. Choose **Smooth / Balanced / Detail** (`Lancar / Seimbang / Terperinci`) in the lobby or Pause settings without restarting.

Running on integrated graphics or two windows on one PC? Append `?quality=low` to the lobby URL (or `&quality=low` to an invite link) before loading.

---

## Play Locally

Requires **Node.js 22.19+** and a desktop browser with **WebGL 2** (Chrome or Edge recommended). Do not open `index.html` directly from the file explorer.

### Windows (Desktop or Home Wi-Fi)

- **Desktop:** Double-click **[Cloudflare/Play Twin Wings.cmd](Cloudflare/Play%20Twin%20Wings.cmd)** and keep its terminal window open (`http://127.0.0.1:41278/`).
- **Phone on the same trusted Private home Wi-Fi:** Double-click **[Cloudflare/Play Twin Wings on Wi-Fi.cmd](Cloudflare/Play%20Twin%20Wings%20on%20Wi-Fi.cmd)**, pick your Private wireless adapter, open the printed Phone URL on your phone, and enter the 8-digit pairing code (see [Cloudflare/PHONE-WIFI.md](Cloudflare/PHONE-WIFI.md)). Press `Ctrl+C` when finished.

### macOS / Linux / PowerShell

```bash
cd Cloudflare
npm ci
npm start
```

Open `http://127.0.0.1:8080/` in two visible browser windows on the same PC:

1. Click **Create Private Shift** in window 1 and copy the invite link or 4-character room code.
2. Open the invite in window 2 (or enter the code and click **Join Shift**).
3. Click **Start Shift** from the host window once both guards show `2/2 Ready`.

Loopback links work only on the same computer. To play across two networks, deploy the Cloudflare Worker below.

---

## Architecture

Unity WebGL exports (`WebGL.data.gz` is 62.86 MB) exceed Cloudflare Workers' 25 MiB per-asset limit. `Cloudflare/server/pack.js` slices precompressed Unity payloads into verified `<= 8 MiB` chunks under `public/__packs/` with a SHA-256 manifest (`server/packs.json`), and `server/worker.js` streams them back at Unity's original URLs with `encodeBody: 'manual'` and `ETag` `304` revalidation.

```mermaid
flowchart LR
    H["Host Browser · Guard 01 (Unity WebGL 2, AI & Quest)"]
    G["Guest Browser · Guard 02 (Unity WebGL 2, Actions)"]
    W["Cloudflare Worker (server/worker.js + Static Assets)"]
    P["public/__packs/*.bin (8 MiB chunks + packs.json)"]
    DO["GuardPosts Durable Object (server/relay.js · Build 22)"]

    H -- "HTTPS GET /Build/WebGL.*.gz" --> W
    G -- "HTTPS GET /Build/WebGL.*.gz" --> W
    W -- "Stream precompressed gzip + ETag" --> P
    H <-- "WSS /ws · P/G/E packets (15 Hz)" --> DO
    G <-- "WSS /ws · P/A packets (15 Hz)" --> DO
```

- **Host-Authoritative Simulation:** Guard 01 runs `PursuitGrid` A*, line-of-sight checks, Shopper state (`G`), and authoritative quest snapshots (`E`). Guard 02 sends pose (`P`) and bounded action requests (`A`).
- **Local CCTV Rendering:** No video or audio streams cross the relay. Both browsers render local 512x288 CCTV RenderTextures from replicated guard and Shopper transforms.
- **Strict Wire Guard (`ROOM_BUILD = 22`):** `CoopNetClient.cs`, `public/lobby.js`, and `server/relay.js` reject mismatched cached tabs with `BUILD_MISMATCH` before assigning a seat.
- **30-Second Reconnect Hold:** Each running shift issues private 128-bit in-memory seat tickets (never logged or placed in URLs). Short network drops pause the shift and rescue timer and resync both tabs before unfreezing.
- **Private Playtest Scope:** One Durable Object holds up to 12 rooms (24 concurrent players) in memory with no database. Redeploys clear active rooms.

---

## Deploy to Cloudflare Workers

> [!IMPORTANT]
> Deploy the **`Cloudflare/`** directory as a **Cloudflare Worker with Static Assets and a SQLite Durable Object** (`wrangler.jsonc`). Uploading only `Cloudflare/public/` to Cloudflare Pages, Vercel, or Netlify breaks both `/ws` multiplayer and `/Build/WebGL.*.gz` chunk streaming.

### CLI Deploy

```bash
cd Cloudflare
npm ci
npm run check:worker    # Dry-run bundle + binding validation
npx wrangler login
npx wrangler whoami     # Confirm account & Durable Objects allowance
npx wrangler deploy
```

After deployment, verify `/api/health` on your live HTTPS URL, create a room, and test with a partner on a second network.

### Cloudflare Workers Git Integration

Connect this repository under **Workers & Pages -> Create -> Import a repository**:

- **Root directory:** `Cloudflare`
- **Build command:** `npm ci`
- **Deploy command:** `npx wrangler deploy`

See [Cloudflare/ROOMS.md](Cloudflare/ROOMS.md) for Durable Objects configuration, standalone Node proxy setup (`PUBLIC_ORIGIN`), and repacking steps after exporting a fresh Unity WebGL build.

---

## Project Layout

```text
Last Shutter Multiplayer/
├── Assets/                 # Unity 6000.7.0f1 scene (Pharmacy.unity), C# gameplay, WebGL .jslib plugin, audio & textures
├── ArtSources/             # Editable Blender models and texture scripts (Guard models, mall props, B1 plant)
├── Cloudflare/             # Complete deployable Cloudflare Worker + local Node preview
│   ├── public/             # Bilingual lobby (BM/EN), security _headers, loader, and 8 MiB __packs/ chunks
│   ├── server/             # worker.js (Durable Object + chunk streamer), relay.js, server.js, pack.js, tests
│   └── wrangler.jsonc      # Worker bindings (ASSETS + SQLite Durable Object GuardPosts)
├── Tests/                  # Browser adapter tests (*.mjs) and standalone .NET 8 reducer proof (TwinWings/)
├── Verification/           # Release records, v7-v23 changelogs, and original SHA-256 inventory
└── docs/media/             # Curated gameplay screenshots
```

Rebuilding the WebGL export requires **Unity 6000.7.0f1** with Web build support (`Last Shutter -> Build WebGL Prototype` in the Editor, then `node server/pack.js` on a copy inside `Cloudflare/`). Never publish a build compiled with `-twinQA` / `TWINS_QA`.

---

## Verification

<details>
<summary>Run all automated test suites locally (click to expand)</summary>

```bash
# 1. Local HTTP + chunk header check
cd Cloudflare
node preview.mjs --check

# 2. Node WebSocket relay, profiles, build guard, recovery, and 30s heartbeat (8 tests)
npm test

# 3. Cloudflare Worker dry-run and live local workerd + Durable Object E2E
npm run check:worker
# Terminal 1: npm run dev
# Terminal 2: npm run test:worker

# 4. Browser lobby, .jslib plugin, pointer-lock guard, endings, and BM/EN localization (16 tests)
cd ..
node --test Tests/TwinWingsClient.mjs Tests/TwinWingsPointer.mjs Tests/TwinWingsProfiles.mjs Tests/TwinWingsEndings.mjs Tests/TwinWingsLanguage.mjs

# 5. Standalone .NET 8 cooperative state reducer proof (338,449 assertions + 402,434 B2 assertions)
dotnet run --project Tests/TwinWings/TwinWingsProof.csproj --configuration Release
dotnet run --project Tests/TwinWings/TwinWingsProof.csproj --configuration Release --no-incremental -p:StartupObject=B2ReducerProof
```

</details>

### Further Reading

- [Player guide, controls, and shift walkthrough (BM + EN)](Cloudflare/START-HERE.md)
- [Phone play on trusted home Wi-Fi](Cloudflare/PHONE-WIFI.md)
- [Cloudflare Worker, WebSocket protocol, and repacking guide](Cloudflare/ROOMS.md)
- [v23 Solo Last Call and Field notes record](Verification/Twin-Wings-v23.md)
- [v22 mobile graphics quality record](Verification/Twin-Wings-v22.md)
- [v21 touch controls and mark-ghost record](Verification/Twin-Wings-v21.md)
- [v20 mobile smoothness release record](Verification/Twin-Wings-v20.md)
- [v18 After Hours and Car Park B2 record](Verification/Twin-Wings-v18.md)
- [v16 fictional tenant rebrand record](Verification/Twin-Wings-v16.md)
- [Emergency Power build and test record](Verification/Emergency-Power.md)
- [Guard profiles and custom character models](Verification/Guard-Profiles.md)
- [Co-op reducer proof coverage](Tests/TwinWings/README.md)
- [Original solo prototype notes](SOLO-README.md)

---

## Publishing Rights and Notices

Before distributing a live public endpoint beyond private playtests, review **[Cloudflare/RELEASE-RIGHTS.md](Cloudflare/RELEASE-RIGHTS.md)**.

- **Fictional Storefront Identities:** In v16+, all 24 mall tenants use original Malaysian parody names and artwork with no affiliation or endorsement implied. Historical technical names in non-display Unity resource paths remain only for compatibility. Review shipped artwork and assets before public release.
- **Audio & Guard Assets:** CC0 source attributions are bundled in [AUDIO-CREDITS.txt](Cloudflare/public/AUDIO-CREDITS.txt) and [GUARD-CREDITS.txt](Cloudflare/public/GUARD-CREDITS.txt).
- **Engine Notices:** Unity package notices live in [UNITY-NOTICES.txt](Cloudflare/public/UNITY-NOTICES.txt).
