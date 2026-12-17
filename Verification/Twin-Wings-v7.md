# Last Shutter: Twin Wings v7 | Hotfix verification

Made by Risterz

## What changed

- The lobby, player and relay must use compatible builds. Old tabs cannot create, join or resume a shift that would put guards on incompatible versions. If prompted, reload both tabs and start a fresh shift. A very old tab may show the message without a reload button.
- The Shopper keeps opening the witnessed locker if the other guard enters or exits a different locker. The owner can still leave their own locker. Other guards' activity no longer resets the pulled door.

## What was tested

- Unity 6000.7.0f1 built both the instrumented and shipping WebGL players in headless mode without a graphics device. Cloud browsers handled gameplay checks.
- The pre-fix browser pair reproduced the interrupted pull. In the updated instrumented pair, both seat orders preserved the hinge and hand target on the witnessed door, with only that guard caught. A deliberate exit from the targeted locker still cleared the pull. The three paired checks covered 408 common revisions and 84 active hinge readings.
- Already open v5/v6 tabs did not reserve seats with the new relay. The new lobby declined older relays and preserved a saved nickname. These are compatibility checks, not a public deployment.
- The production build excludes the hinge observer and gameplay test controls. Its 60-entry file catalog plus the catalog file, seven packed segments, and 17 Unity export files were verified independently of the QA player.
- The uninstrumented shipping ZIP independently passed its file catalog, Node relay tests (8/8), solo smoke checks (5/5) and paired local Cloudflare Worker checks (27/27). The production files were tested on a private, local server, not across public networks.
- The game build and the lobby/relay all use room version 7. The locker change is limited to the targeted door's ownership, not a change to the pursuit rules.

- In the actual production browsers, already-open v5 and v6 tabs were refused and could reload, retain their profiles and join the new room. The guest clock continued past the X warning's expiry. Matching builds restored the same shift after host, guest and simultaneous outages under added latency.

## Build identity

- Shipping archive: Last-Shutter-Twin-Wings-v7.zip
- Size: 45,367,850 bytes
- SHA-256: bf582f124f50a0617d6624e236ea364ee7ff9b98133e066e9775f97d82386695
- Website catalog SHA-256: f96a24c205f26e4ca190f0999a8ba9ee9bf24e33743412b52190306318c54f4a
- Previous playable v6 archive SHA-256: 5a0c6a156aff5b2aca4cd468a16e6ccecb5beb3bc29707195bc4914373c2a55e
- Previous script/test archive: Twin-Wings-Source-v6.zip, SHA-256 67062c2812b6097639c70f2cd0038d9708b343818c28b81af7bd1468977bac87

## Start locally

Open Cloudflare\Play Twin Wings.cmd and use a fresh browser tab. The local preview serves this computer only. No hosted Worker was deployed. A normal browser reload during an active round ends that shift; the automatic reconnect window is for a transient connection drop, not a reload.
