# Twin Wings v18 RC2 — release verification

This expansion adds the optional After Hours shift roster, the rainy Car Park B2 escape, and the optional Unclaimed Bag mystery. The existing main route, two original co-op exits and Visitor File remain. The same launcher and 127.0.0.1:41278 origin keep each browser's prior local progress. The original three earned endings retain their bits; the new co-op parking route is bit 8 (four possible endings). Solo never grants a co-op bit. No public deploy.

## Exact retained builds
- Source delta: 2ca5250d1aebb689b73a6354d85377ce3b58e812d41e5411a93ee1b4749033e5 (8,985,376 B; 109 added/changed files against 1,148 verified baseline files).
- Shipping WebGL export: eca1a966c480051872b87d4324cccac07156a4ab6006aef613d5b1a3fd5a01bc (72,049,091 B; 17 files).
- Site archive: 86a2b636c75d8517f88cbd729c381ceb56c5b46cb23ff35c207289d059941c37 (73,560,369 B; 65 entries; 11 chunk files reconstruct three compressed payloads).
- Private QA WebGL: 82efad3c5e0aa95ffa23636c680424d27351f91eb525982f471f2d2bf1d9f8d9 (72,119,538 B). QA controls are absent from shipping metadata. Both Unity builds ran with the Null Device; neither laptop graphics nor a public service was used.

## Independent verification
- Exact RC2 shipping: ordinary keyboard traversal of the B1 freight lift and B2, light activation and closed ramp collision (32 checks); both players activating the optional shift and completing the Bag evidence sequence (34 checks); separate old-save, fresh-browser and relay checks. Mixed EN/BM, stock layout/shell and complete resource reconstruction tested.
- Exact RC2 private diagnostic: solo B2 reached the final Escaped state in 2,194 simulation steps, no fixture repositioning, network room or paired credit. Paired B2 passed all three opposing handovers, reconnect, independent ramp crossings, exactly one completed ending and separate saved 4/4 and 1/4 profiles after browser-process restarts. Original South/loading bay/Visitor File, v17 quests, optional legacy path and solo progression independently passed.
- The initial candidate wrongly reused the south-door proximity check at the B2 ramp. RC2 separated the validated threshold action from the ending transition and requires genuine B2 clearance including a physically open gate. The original south-door checks remain in place. In one After Hours layout the engraved tag shares a bench with the cinema canister; use the eastern end to inspect only the tag.
- Site was hash-compared to the native player on Haris-F15 before promotion. The stock smoke command is node preview.mjs --check from Cloudflare. No external-network or public-host readiness is implied.
