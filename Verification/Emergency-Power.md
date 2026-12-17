# Twin Wings · Emergency Power

This record covers the multiplayer update, not the separate solo Unity project. Made by Risterz.

## What changed

- The host chooses the Shopper’s target from visible and credible evidence. Missed network samples cannot cause grabs. The Shopper keeps track of last sight, follows escalator transitions, checks witnessed locker entries and becomes less interested in repeated radio lures.
- After three fuses, the Security guard reads four camera contacts. The first two switches require a live spotter. Following the outage the guards must work together at Cinema Walk. Keep the bypass charged on the left while the other player closes the last two contacts on the right. A wrong switch draws attention without discarding completed contacts.
- The trapped player can knock or silently invite a rescue. Choose a fast, loud latch or a longer, quiet staff release. The South shutter has a six-second override. The basement crank retains progress and its partner-operated stair brace buys up to eight seconds.
- G or the middle mouse button places a marker. X warns of the Shopper. B tells a partner to wait. The link hold preserves a running two-player shift for up to 30 seconds after a short network interruption, not after refresh, room exit or a server restart.

[Play and controls](../Cloudflare/START-HERE.md) · [Hosting and room behavior](../Cloudflare/ROOMS.md) · [Reducer checks](../Tests/TwinWings/README.md)

## Checks

- Unity 6000.7.0f1 ran in batch mode with a null renderer. The editor pursuit proof used real physics bodies and the production escalator: 2,301 checks across 1,188 ticks. It covered a low counter, solid wall, witnessed vs. hidden locker use, two stair directions, missing stair samples, stale contacts, radio adaptation and passive guest simulation.
- The .NET cooperative reducer suite ran 202,641 assertions across 1,500 seeded runs, all 24 contact permutations and 72 distinct location/patrol combinations.
- The Unity export verified the ten imported packets (8,389,882 bytes) against their authored source. The shipping WebGL archive embeds the new gameplay metadata but excludes both developer startup hooks and editor pursuit proof.
- Local WebSocket and browser-adapter tests: 15 passed. Cloudflare Worker tests used local emulation only. A separate two-minute loopback test sent and received 5,820 packets with 14 successful heartbeats and a clean host departure. These figures measure local transport, not internet latency.
- Real Unity WebGL in Chromium, automated local QA: solo escape; two-player South and B1 escapes; single-guard exit rejection; rematch reset; live CCTV and manual bypass; quiet staff rescue; witnessed locker entry and escalator pursuit. The B1 run retained 6.466 seconds of winding and accepted 5.497 seconds of bracing. The unmodified production package passed 18 local Worker/Durable Object checks with two Unity clients and 200 ms added round-trip latency. After separate 3.5-second host and guest network drops, both clients resumed the same shift without restarting it. Test controls are absent from this package.
- The compressed assets were independently reconstructed from the delivery chunks and matched Unity’s own bytes. The package manifest covers all 59 files except itself.
- Pre-change verification matched the original 597-file multiplayer backup and the 475-file solo inventory. The original backup remains separate. The release bundle contains the game and relay, not saved room data.

## Build fingerprints

- Original backup SHA-256: 18aebdd8e5f224b4447ab6fc3831e8f36344bf9dc2232bcb5693626dc89291dd
- Delivery manifest SHA-256: 1efbb2bfcc9d72809c30f35b9ad5b524bfcbcd4acc46a184a1baad1e995bd6b4
- Private release ZIP SHA-256: 5a0c6a156aff5b2aca4cd468a16e6ccecb5beb3bc29707195bc4914373c2a55e
- WebGL.data.gz: 7a9b6c38d0d8227172d7158979cc16b1882dcac4895e47686aa918f5a4b87925
- WebGL.framework.js.gz: 4bb9c7d34889580b898539e5901e3d8545297067518d8ae79af7a9c7fa8bc442
- WebGL.loader.js: e9b4b5b116c878a73621340909fae956ab4effd1dc3b50e3f6c8c3d2039df74a
- WebGL.wasm.gz: 283f3abcc64b1aa037205ae9e44dddbbdbb6a6ea88a9bc7b535e6472a04b8eda

## Reproduce

1. Build the Web target with the Unity command in the shift guide. For a private developer test export, append the -twinQA flag only to an isolated batch project. This runs the physics proof and enables local test inputs. Never distribute that build.
2. Run the shared reducer tests in Tests/TwinWings. Run the server tests from the Cloudflare directory with npm test. From the project root run node --test Tests/TwinWingsClient.mjs Tests/TwinWingsPointer.mjs Tests/TwinWingsProfiles.mjs.
3. Use node preview.mjs --check from Cloudflare for a local-only health check. A successful preview alone does not establish multiplayer gameplay or public hosting.

No public deployment or remote human playtest was performed.
