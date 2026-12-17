# Last Shutter: Twin Wings / Guard profiles

## What changed

The old block-built guards have been replaced with two custom uniformed character models: a 1.771 m male guard (42,566 triangles) and a 1.612 m female guard (33,847 triangles). Each is animated by 17 joints and uses a 1,024 x 1,024 atlas. Pocket radio, garment panels and the handheld torch are modeled geometry. The game uses the modeled handheld lens and aim positions for its light. Choice is independent of the room role: yellow remains Guard 01 and cyan remains Guard 02. Both players may choose the same model.

Use the lobby to set a display name and change your guard before starting. The server sends the approved names and models to both sides. Browser storage can remember your selection at the same address; private sessions, clearing storage, or a new address can start fresh. This does not create a user account. Names are shared with the other player in the room. Use a nickname, not personal information.

## Acceptance

- Browser: Both browser profiles showed Aina 01 (female host) and Rafi 02 (male guest). Each saved its own choice. The profile QA export passed 153 assertions across male/female, female/male, male/male and female/female pairs, including live display-name edits, independent selection, roster refresh, CCTV and torch identity.
- In-game capture: Both characters were captured in the production WebGL player with high graphics settings. A private, local-only fixture placed partners facing each other for the photographs, without modifying the Unity player. Blender previews are separate studio renders.
- Gameplay and co-op: The instrumented WebGL build completed both paired exits (South and B1 after rematch): 103 checks, 10,297 physical moves with navigation fixtures, one player alone rejected. The single-player route passed 1,746 collision moves without repositioning. The production guard stride reference separately passed 69,696 constant-speed flat-floor samples. The release build excludes route-test drivers and uses the final planted stride and softened face shadow reception.
- Windows: On this PC, two isolated Chrome windows on Intel UHD Graphics (D3D11), requested 960 x 540 windows. 12.5-second initial paired samples measured 34.9 and 35.0 fps at high, both 63.9 fps at low. These figures are for the initial view with two copies running, not an all-scenes or full-screen benchmark. No personal browser profiles were used.
- Build: Unity 6000.7.0f1 WebGL production, QA=False and exit 0; 58/58 package entries verified, including 57 pinned files and their manifest. All 10 environment packets and both new guard packets are present byte-for-byte once. Max public asset 8 MiB. Node launcher, local Cloudflare Worker/room relay, and seven client checks passed. The original 2,858-byte focus guard is unchanged.
- Local launcher: preferred loopback port 41278; a busy port creates a different local origin. No LAN bind, public deployment, DNS, billing or account change.
- Package SHA-256: ff7993a01caf5e361eba4db7d0601ea409315c28606583ab9d96bcb9eed8ba01
- Unity source-transfer archive SHA-256: 65f1292f7c5019efbaf26b6b531aa9b7b84abe2d645fbcc26e38845569ce59ff
- Local test portability: profile3-transfer-SHA256.txt preserves the transfer inventory. The installed profile3-SHA256.txt includes one later test-only fix. Tests/TwinWingsProfiles.mjs now verifies the exact prior 2,858-byte focus block by SHA-256 rather than expecting a second checkout. This is not a change to player or website code.
- To rerun the isolated test, go to Verification/GuardPlaytest and run node run.mjs with Chrome installed. It uses temporary profiles to check an unmodified Unity player with local, test-only page instrumentation. No personal browser or saved game profiles are used.
- Editable guard kit SHA-256: 0c54f22d4d03f0fd7d76320d15d04304eae6a71f89b103519ebe37acbc25aa9a
- Unity log: profile3-Unity.log
- Browser test: profile3c-browser.log and profile3low-browser.log. One earlier test client reported a Chrome graphics-process interruption. On clean restart both strict paired tests passed, including graphics failure checks and lobby return. If a browser loses its graphics context, close the test windows, then relaunch the game. To reduce rendering demand, append ?quality=low to the address before loading it, or &quality=low to an invitation.
- Original solo source: 475 of 475 baseline SHA-256 entries unchanged. Both source and compiled player retained their original 10 streamed environment packets. The character art is additional content in the multiplayer copy.

## Files

- Play: [Play Twin Wings.cmd](../Cloudflare/Play%20Twin%20Wings.cmd).
- Mesh sources: [Blender folders and license notes](../ArtSources/Security/README.md).
- Player: [Unity scene](../Assets/Scenes/Pharmacy.unity).
- Web assets: [SHA-256 manifest](../Cloudflare/SHA256SUMS.txt).
- Local and private-hosting instructions: [START-HERE.md](../Cloudflare/START-HERE.md).
- Existing brand, audio and publication notes: [RELEASE-RIGHTS.md](../Cloudflare/RELEASE-RIGHTS.md).

The private local launcher is ready to use. No public site was deployed.
