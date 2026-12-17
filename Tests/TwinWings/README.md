# Twin Wings: shift rules regression

From the duplicated Unity project root, with the .NET 8 SDK:

```sh
dotnet run --project Tests/TwinWings/TwinWingsProof.csproj --configuration Release
```

The test compiles the game's actual `Assets/Scripts/CoopSessionState.cs`, `EmergencyPowerState.cs`, `CoopRescueRules.cs` and `ShiftSealState.cs` alongside a standalone C# runner. No Unity, websocket service, NuGet packages, credentials or game saves are required. A failed invariant stops the process and prints its name.

Expected: `PASS: 338449 assertions, 1500 sessions, 24 contact permutations, 6 gauge orders, 72 site/patrol assignments, both roles and both exits.` The final field reports the largest projected snapshot among these test cases, not a theoretical maximum.

Coverage:

* Seed repeatability and coverage, role changes, concurrent-use duplicates, trap and locker exclusion, timed rescue, expiry, immunity, 25-second remote lure cooldown, and restarted assignments.
* Independent locker doors: either guard leaving a different locker during the Shopper’s pull, preserving exact forced-door progress over the wire; leaving the attacked locker itself clears the opening.
* Emergency Power: live CCTV handoff, silent readout, wrong-switch retention, camera cutoff, timed two-person bypass, loss of support on capture, and role swap.
* Rescue: knock and all-clear cooldowns, movement between direct and staff routes, 2.5-second and 5-second holds, immunity and timed loss.
* Food Court: shutter travel, operator handoff, capture and locker interruption, duplicate/stale presses, forced CCTV 2 role reversal after stamp B and simultaneous progression.
* B1 Plant: seeded gauge order after the clipboard, wrong-order recovery, duplicate readings, both panels held by distinct guards for five uninterrupted seconds, stale holds, captures, rematch, reconnect and invalid snapshots.
* Both-guard escape: 6-second noisy override with different opener and 20-second ratcheting dock gate. Only a partner can extend stair cover, and the eight-second allowance is shared across swaps.
* Twenty minutes of simulated host time at 14 rates from 3 to 300 Hz, interrupted holds, suspended frame handling, and a public-field JSON round trip checked against the relay's character budget.

These are deterministic rules tests, not a substitute for a two-browser Unity run. Geometry, movement, actual Unity JsonUtility packets, visuals, CCTV, audio, and disconnection require the browser or Editor checks.
