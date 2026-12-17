# Last Shutter: Twin Wings v8 | Flashlight grip

Made by Risterz

## Opening the update

Use the multiplayer folder's Cloudflare\Play Twin Wings.cmd. Start with two fresh tabs. If the old console is still open, stop it with Ctrl+C and relaunch. A tab running an earlier copy cannot play with the updated lobby. Finish any active shift before reloading it. This is a local update, not an internet deployment.

## What changed

Both Blender guards now have a right hand shaped around the flashlight. The index finger is nearest the lens, the little finger is nearest the tail cap, and the thumb rests at the switch. The shortened tail clears the cuff. The four fingers are modeled in a closed grip, not animated individually.

Previously the glove and sleeve twisted independently. GuardBody now moves the torch with the hand, bends the elbow to aim and shares roll across the wrist. A low carry follows the right knee to keep the flashlight away from the thigh. The lens and beam share the same orientation. The first-person camera, movement inputs, ghost, quests and rescue rules are unchanged.

Keep the male and female TwinGuard packets, their Blender sources, the mesh reports and GuardBody.cs together. An old player paired with new art will not reproduce this pose. Unity's RoomBuild, the browser lobby and the relay now agree on version 8. The version gate and locker fixes from v7 remain in place.

## Verification

- Blender: reopening both editable models with packed textures reproduced their exported game packets exactly. The previous normal aim folded 26 of 360 cuff faces. The new cuff had no inverted faces in 2,568 sampled poses per guard. These are sampled geometry checks, not a guarantee about every pose.
- Game tests: both packet validations, 69,696 steady walk/sprint foot-contact samples, 203,421 deterministic state assertions, 2,301 Unity pursuit checks, nine client/profile/pointer tests and eight relay tests passed.
- Unity 6000.7.0f1: separate QA and shipping WebGL builds used batch mode with a Null Device graphics backend. The shipping build contains no QA observers or test shortcuts. Both the QA and shipping players were independently unpacked and checked for the exact new guard packets and all ten unchanged stream assets.
- Shipping website: 60 catalog entries, seven content-addressed segments and 17 raw Unity export files. The local preview, relay and local Cloudflare Worker checks passed without deploying a public service. For all three compressed assets, cached v7 tags were rejected as stale (HTTP 200 on the metadata check); matching v8 tags revalidated with HTTP 304.
- Two independent WebGL clients produced 145 QA appearance samples of the rendered rigs. At the reproduced angle the forearm-to-palm bend fell from 40.96 degrees in v7 to 3.63 degrees in v8. The sampled wrist sections had no gaps, and both lights followed their mapped lens.
- Uninstrumented paired browsers loaded the shipping files and reproduced the original viewing angle. The observer and guard positions, headings and pitch matched the pre-update capture. Each browser received the four verified Unity files.

## Release fingerprints (SHA-256)

- Last-Shutter-Twin-Wings-v8.zip: 7342b76c4e15b82030e6ca23ee368dde78b206d2ebd0e0940fee8897198a2bd0
- Cloudflare\SHA256SUMS.txt: 880bad69d919d4d1bb99c4971141c1d0ea35a07a74c57d75b67aca88d6cccb40
- Assets\Scripts\GuardBody.cs: 7c11a1fa25a30e74ca592a57dc4677e91c2e04fdb072b3194101f0020c612417
- Assets\Resources\TwinGuardMale.bytes: f6cc588e2692c16584824a2f50c7e8ef0e0c9654e87dfe4fab46522bc2aea62e
- Assets\Resources\TwinGuardFemale.bytes: 01ba4072cd542499f056fc7f61a9ee905567f608db10c410a13d5500ae5b73c5
- Previous website: Last-Shutter-Twin-Wings-v7.zip, bf582f124f50a0617d6624e236ea364ee7ff9b98133e066e9775f97d82386695
- Previous editable inputs: Twin-Wings-Sources-Before-Grip-v7.zip, 92391cbe6fc4720f7fe593f92d58317f0e2bff64f7b991b283ed398bde087e8a
