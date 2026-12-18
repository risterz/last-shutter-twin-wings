# Release checklist: Last Shutter / Twin Wings

This folder is a private build handoff, not a grant of publishing rights. The project retains **Made by Risterz** on both the site and in the mall. The source handoff flags no project-wide redistribution license. Confirm authority to publish the game before making the endpoint public.

| Material | Inventory and next check |
| --- | --- |
| Unity project and artwork | The WebGL build contains the mall, Shopper character and animations, signage, stock, films, textures, skyline, audio and other assets from the Unity project. Confirm permission for public use. The package does not include Blender or Unity project source. |
| Fictional shop identities | The 24 mall tenants have original parody names and storefront artwork. The [shop directory](START-HERE.md#direktori-kedai--shop-directory) lists the current names. Historical names may remain in non-display Unity resource paths and object IDs for compatibility; those are not public shop labels. Review the shipped artwork and other assets before public release. This change does not grant publication rights or imply endorsement. |
| Sound | [Audio credits](public/AUDIO-CREDITS.txt) list 35 edited game clips from 29 recordings credited as CC0. This statement is limited to those recordings. The project also includes film tracks, announcements and game effects. |
| Guard models | [Guard asset notice](public/GUARD-CREDITS.txt). Selected MakeHuman Community graphics and texture components are credited as CC0. New custom meshes, edit files, studio images and runtime code are separate from the CC0 sources. The authoring files and per-model provenance are in the Unity project under ArtSources/Security, not in the website. |
| Game engine | [Unity notices](public/UNITY-NOTICES.txt) retain license and notice files found in the resolved game packages. Check the license terms for the account and Unity version used to publish. |
| Local WebSocket preview | The bundled ws package includes its [license](node_modules/ws/LICENSE). The hosted Worker uses the built-in WebSocket API. Wrangler is a build tool and is not bundled. |

## Before sharing
- A four-character code pairs two trusted players; it does not make the website private. Do not post private invites publicly.
- Check the target Cloudflare account, the Worker name, public access settings and any plan limits. Use only a separately authorized destination. Read [ROOMS.md](ROOMS.md) for the deployment and validation commands.
- Only static assets in public/ and the bundled Worker are needed at the endpoint. Never upload the Unity source, local test logs, QA builds, credentials or this entire archive as a static Pages directory.
- Verify a real game on two different networks before relying on internet latency, broad browser compatibility or match duration. Browser QA scripts do not measure how long two friends will need to solve the game.

