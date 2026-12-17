# Last Shutter: Twin Wings v9 | Closing rounds

Made by Risterz

## Play

Open **Cloudflare\Play Twin Wings.cmd** and select **Create Private Shift**. Open the invite in a second browser window on the same computer and select **Join Shift**. Once both players are ready, the host selects **Start Shift**. A stale tab from an earlier version must reload before creating, joining or resuming. The launcher serves this computer only. The multiplayer update does not publish a public website or alter the original single-player project.

## After the Security card

1. Ground floor, Style & Tech: both new entrances lead to the Food Court. Keep **E** held at CCTV 1 while the other guard taps **E** at A (Nasi Lemak), then B (Mi Kari). Wait for the shutter at each stall to open before stamping.
2. Trade jobs: the guard who stamped B must hold **E** at CCTV 2, freeing the first operator to collect stamp C at Kopi Tarik.
3. Take Lift 04 to the B1 Plant. Press **E** at the clipboard and check the three gauges in the order shown on the map and HUD. Checking an unread gauge out of order rings an alarm. Correct readings stay saved for the shift.
4. Hold **E** together, one guard at each of panels A and B, for five uninterrupted seconds. Agree on the south shutter or B1 loading bay. **Q** changes your own route marker, not your partner's. Both guards still have to get out through the same exit.

Press **M** for the floor plan and check **Cloudflare\START-HERE.md** for the full route. The new assignment is for two guards. Play Solo keeps the original route.

## Build and checks

- Built from the multiplayer copy with Unity 6000.7.0f1, WebGL, headless Null Device. No test console in shipping.
- The two wings have four entrances, 1,059.6 m² of new floor area including fixtures, patrol extensions, two live shutter controls, three stall stamps, one clipboard, three gauges and two balance panels. The lift note and its interaction point move together to make room for the west entrance.
- The room protocol now rejects earlier lobby or game versions before play. Existing room codes and previous browser tabs are not save files.
- Automated checks: 338,449 C# rules assertions over 1,500 sessions and all six gauge orders; 2,301 Unity pursuit checks in the instrumented build; nine JS client tests and eight server tests. Both guard models retain the v8 flashlight artwork.
- Private browser QA: 492 checks across seven signed-off runs in the instrumented build. Covered the four doorways, all eleven stations, both exits, rematch, both new chase loops and the solo route. In the two escape checks, travel from Security through the new work totalled 262 m and 270 m across both players. These are sample routes, not promised playtimes.
- The shipping build differs from the instrumented one in two places beyond removing test controls: it remounts the Lift 04 record on the panel beside the Food Court entrance and closes a small seam on the B1 door frame.
- Private local Node.js and Worker checks passed. Both relays preserved 36 gameplay samples, including the new task state. Seven download pieces reassembled to the same Unity player files, with fresh responses for stale v8 checksums. All ten streamed packets matched.
- A separate three-minute transport check on each local server delivered all 9,540 messages in order per type, without losing or changing one. These were local tests, not public internet latency measurements.
- Shipping archive SHA-256: `7aa2dcf85e90a39a1412071ad98e8f5315c7d335698f1dda06e5cfc48aa889b3`.
- Shipping preview, unmodified controls: 36 keyboard checks and 14 visual checks covered both escalators, both lift trips, all four doorways, early-access task locks and the remounted Lift 04 record. Both guards could read and close the journal independently. Solo loaded without a room. Five additional solo checks and eleven paired checks passed on the shipping version.
