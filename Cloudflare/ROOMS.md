# Twin Wings: web host and private shifts

Open the game through a server. Opening `public/index.html` from the file manager skips the relay and prevents the browser from loading the Unity build correctly.

## Play on one computer

Use Node.js 22.19 or newer. From the `Cloudflare` folder:

```sh
npm ci
npm start
```

Open [the local lobby](http://127.0.0.1:8080/) in two browser windows. Create a private shift in the first. Join with the four-character code in the second. Start as the host once both guards are present. Use the rematch button for a new randomized shift in the same room.

This address works only on the local computer. For the Unity Editor, use `ws://127.0.0.1:8080/ws`. Stop the local server with Ctrl+C. For Node-only testing, `npm ci --omit=dev` installs just the WebSocket dependency. The Cloudflare commands need a full `npm ci`.

## Check the Cloudflare version locally

The release targets **Cloudflare Workers with Static Assets and a Durable Object**. Uploading only `public/` to Pages would omit both the WebSocket room service and Unity file assembly.

1. Run `npm test` to check the Node adapter. The heartbeat check takes about 30 seconds.
2. Run `npm run check:worker` to bundle and validate locally without deploying.
3. Start `npm run dev` and open [the Wrangler lobby](http://127.0.0.1:8787/).
4. In a second terminal in the same folder, run `npm run test:worker`. This checks the active local Worker, including all packed bytes and the WebSocket room lifecycle. If Wrangler selected a different port, set `TEST_ORIGIN` to its loopback HTTP address.
5. Optional: `npm run test:soak -- 900` runs a 15-minute local transport check with two clients, 15 Hz guard and Shopper poses, repeated state snapshots and actions. It measures local packet delivery, not Unity frame rate, playtime or a real internet match.

## Publish only when ready

Check the account, available [Durable Objects allowance and pricing](https://developers.cloudflare.com/durable-objects/platform/pricing/), and Worker name `last-shutter-twin-wings` in `wrangler.jsonc`. Use a new Worker name if another project already owns it. Standard WebSockets keep one object active while players are connected. This deployment needs no separate Node host or database provisioning.

To publish intentionally, sign in using `npx wrangler login`, confirm the destination with `npx wrangler whoami`, then run `npx wrangler deploy` from this folder. The last command publishes the website and room server together. No account ID, API key, service token or remote WebSocket URL belongs in the game files.

Open the resulting HTTPS address, check `/api/health`, then create a private room and send the invite link to a friend. The game uses `wss://` on that same origin. Never share a loopback link as an internet invite. A two-network match is still the right test for latency and real completion time.

## Rebuild the web package

The prepared release has already been packed. When replacing a Unity build, start with a clean website **copy** under `public/`, keeping the custom lobby. From `Cloudflare/` run `node server/pack.js` before starting either server or bundling the Worker.

The packer replaces the website copy of each `.gz`, `.br` and file larger than 24 MiB with verified chunks up to 8 MiB under `public/__packs/`. Never point this step at the source Unity project. Keep the matching `server/packs.json` manifest with the chunks. Node and the Worker stream them at the original URLs with Unity's MIME types and compression headers. A content hash lets repeat visitors revalidate unchanged downloads without downloading them again. Do not put extra Content-Encoding rules on the raw chunks.

Reasons: [Cloudflare limits individual static files to 25 MiB](https://developers.cloudflare.com/workers/platform/limits/); the Worker [serves precompressed responses without a second compression pass](https://developers.cloudflare.com/workers/runtime-apis/response/). [Worker routing](https://developers.cloudflare.com/workers/static-assets/routing/worker-script/) sends `/ws` and `/api/*` directly to the script. Static files load normally and packed paths resolve via the Worker on an asset miss.

## Connection rules

- **Compatibility:** On every new or returning socket, the browser checks the relay revision before sending a name, invite or recovery ticket. The relay also requires matching numeric `build` (Unity) and `lobbyBuild` (web page) on CREATE_ROOM, JOIN_ROOM and RESUME_SHIFT. It rejects older or unstamped copies with BUILD_MISMATCH, without consuming either seat. Reload both browsers after an update and create a new room. Do not reload to recover a normal brief outage.
- On incompatible releases, update RoomBuild in CoopNetClient.cs, lobbyBuild in public/lobby.js and ROOM_BUILD in server/relay.js together, rebuild both exports and run both browser and relay tests. Room codes and private tickets are separate from this compatibility check.

- The host creates a room. The relay generates a four-character code without I, O, 0 or 1. The first valid guest occupies the other seat. An invite code is for trusted friends, not an authenticated account or strong password.
- Before starting, choose a character and enter a display name. Both choices are independent of who hosts. Names are shared only with the other guard in the room (up to 24 Unicode characters; unsupported characters are removed). No account, email address or real name is needed. A blank name shows Guard 1 or Guard 2. The server keeps profiles only for the active connection and carries them into rematches. The browser saves your choices for this website address.
- Both clients acknowledge the same positive seed before the host can start. An early start waits for the slower client. A rematch rotates the seed and resets the readiness barrier, sequence counters and revision counters.
- Only the paired peer receives packets. Both send guard poses (`P`), only the host sends Shopper poses (`G`) and quest snapshots (`E`), and only the guest sends action requests (`A`). The host's Unity simulation validates reach, collisions and quest changes. The relay validates shape, direction, size and packet order. No CCTV video, microphone audio or WhatsApp content is transmitted.
- Only an already-started shift between two current browser clients supports recovery. Keep both original tabs open. A drop reserves both guards for up to 30 seconds. Their live Unity instances hold the player, Shopper, cutscene, quest, rescue clock and both exit paths. A second dropout during recovery does not extend this window. After a brief outage, fresh poses from both guards and a full authoritative host snapshot cross the same relay before play resumes. A held switch or lever may need to be pressed again; pre-drop actions are not replayed.
- Protocol: both check-ins opt in with `resume:true`. Each private `START_SHIFT` carries a distinct 128-bit seat ticket scoped to its seed. Tickets are held only in tab memory. Never log tickets, put them in URLs, store them in a browser profile or share them with a partner. A temporary `SHIFT_HOLD` is followed by `RESUME_SHIFT` (code, seed, ticket and both build stamps on a new socket), `SHIFT_SYNC`, fresh data, two `SYNC_READY` acknowledgements with matching generation, and `SHIFT_RESUMED`. Wrong or expired tickets cannot claim a seat. No host migration.
- Ordinary JSON heartbeat: 15 seconds. Active recoverable tabs send a two-second heartbeat too; a silent link can take roughly seven seconds to detect. Other unresponsive connections expire after 75 seconds, lobbies after ten minutes and shifts after two hours. Leaving, refreshing, closing a tab, a relay restart or the end of the reconnect window requires a new shift. Lobby and Unity Editor sessions do not resume.
- The [WebSocket Durable Object](https://developers.cloudflare.com/durable-objects/best-practices/websockets/) keeps up to 12 two-person rooms in memory. The local Node process allows 48. Room data is not written to storage. A restart or deployment can end active sessions. This is a private playtest design, not a public matchmaking service.
- The local server defaults to loopback and rejects unrelated browser origins. Production uses the same HTTPS origin as the website. The optional standalone Node adapter requires an exact HTTPS `PUBLIC_ORIGIN` when binding to a non-loopback interface behind a TLS proxy.
