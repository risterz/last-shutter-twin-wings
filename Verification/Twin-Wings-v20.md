# Twin Wings v20: smoother phone play
Release candidate: rc1. Verified 18 December 2026. Same game, local launcher and browser save origin as v19. Nothing was published.

## Changes and tradeoffs
* Camera turns keep the whole swipe, even when frames are slow. The joystick updates its graphic once per browser frame without delaying input to the game; button order is retained after closing Notes.
* The phone's 3D render resolution backs off in busy views, not the HUD, text or touch interface. A hardware renderer may target 60 frames/s and fall back to 30; neither is a promised frame rate. Distant fine detail may soften temporarily. Desktop quality settings and controls are untouched.
* The phone camera skips whole objects only when the relevant enclosed room hides them. The fullscreen CCTV interface also stops drawing the unseen main world while keeping the separate camera feed live.

## Matched measurements
Unmodified shipping build versus v19, after warmup, using a phone viewport and software WebGL in cloud browsers. Lower frame time is better. These are not measurements of an Android or iPhone GPU.
* Main scene on Chromium: median 228 to 149 ms, p95 391 to 235 ms.
* Main scene on WebKit: median 144 to 124 ms, p95 173 to 148 ms. Around 20% fewer draw submissions per frame in the main scene.
* B2: p95 43.7 to 36.9 ms; p99 81.1 to 45.2 ms.
* Separate diagnostic CCTV comparison: hidden main-world draws 152 to 0, while the 512x288 feed kept refreshing; median 98 to 23.6 ms, p95 158.2 to 89.4 ms.
* Isolated input trace: 240 touch events in 30 frames; joystick graphic writes 242 to 31 with all 30 input samples current. This measures browser work, not physical touch latency.

## Verification
* 189 shipping browser checks, eight server tests, and 46 separate diagnostic checks. A further rotation repeat confirmed a real 844x390 game canvas after returning from portrait at device pixel ratio 3 (not included in those counts).
* Covered mobile touch, rotation and audio, desktop keyboard/mouse and settings, retained progress, mixed desktop/phone pairing, app background and same-tab reconnect. B2's lifts, four motion-light groups, closed gate and safe return passed 32 checks.
* Five diagnostic camera poses compared. No physical handset, cellular WAN or public-host test is claimed.
* QA and shipping WebGL exports were compiled headless with the Null graphics device. The exact shipping site has 73 files; the original Unity WebGL export contains 17.

## Local play
Run `Cloudflare/Play Twin Wings.cmd` as before for desktop. For phone, run `Cloudflare/Play Twin Wings on Wi-Fi.cmd` on the hosting PC and use the address it prints on the same trusted Wi-Fi. Both devices should reload the same v20 host. This release doesn't change Wi-Fi, router or browser settings.

## Release digests (SHA-256)
* Exact shipping ZIP: 798298458955b28d153ba822dd958ddd9304689b54854b140805d192368051fd
* Unity stock export: f89ad6e472423555de9492656486972200ae2518b7757f75448d536ba1e5cbb3
* Frozen source overlay: d58905ed92029a7c14ecd3867806c3821f7f318417bc1ccabfa760b4922390b2
