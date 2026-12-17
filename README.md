# Last Shutter: Twin Wings
Made by Risterz · Galeri Seri, Kuala Lumpur

This is the **separate multiplayer Unity project**. The original solo project and offline Windows game stay in the neighbouring **Last Shutter Unity Prototype** folder. The copied design guide and developer handoff describe that earlier baseline. Use this page for the new build.

## Emergency Power · co-op update

One guard reads the Security cameras while the other works the Cinema Walk relay. When the feed cuts, regroup and finish the sequence together. The [shift guide](Cloudflare/START-HERE.md) covers silent warnings, a second rescue route, revised escapes and reconnecting after a short network interruption. Keep both original tabs open.

[Build and test record](Verification/Emergency-Power.md)

## Pick your guard and username

Enter your display name and choose **Male** or **Female** in the lobby. You and your partner can see both names and change your picks before starting. You can pick the same model. Guard 01 wears gold; Guard 02 wears cyan. The browser remembers your profile when storage is available and the same local address is reused. A private window is useful for testing the other player with a separate profile.

[Editable Blender models](ArtSources/Security/README.md) · [Release verification](Verification/Guard-Profiles.md)

## Play on this PC
Double-click **[Play Twin Wings.cmd](Cloudflare/Play%20Twin%20Wings.cmd)**. Keep the command window open. The preview uses the local Node.js runtime and opens the game in your browser. Choose **Play Solo**, or **Create Private Shift** and open the invite in another window on this computer. Click **Join Shift**, then start from the host window. Stop the preview with Ctrl+C in its command window.

To play together from different computers you need the hosted HTTPS address. Local preview links work only on this PC. The game uses desktop WebGL 2, keyboard and mouse. Keep the host window in view so the browser does not throttle it.

- [Controls, co-op guide and Unity export](Cloudflare/START-HERE.md)
- [Cloudflare Worker, WebSockets and release checks](Cloudflare/ROOMS.md)
- [Publishing rights and included notices](Cloudflare/RELEASE-RIGHTS.md)
- [Original solo instructions](SOLO-README.md)
- [Two-guard state tests](Tests/TwinWings/README.md)

## What to open
**Cloudflare** is the complete website and private room service. Do not upload only its public folder. **Builds/WebGL** is the underlying Unity export, not the multiplayer lobby. **Assets/Scenes/Pharmacy.unity** is the editable scene in Unity 6000.7.0f1. The editor build action is **Last Shutter → Build WebGL Prototype** with Web selected.

The pre-change file inventory lives in **Verification/Original-SHA256.txt**. Release ZIP contents are listed in **Cloudflare/SHA256SUMS.txt**. The automated player fixtures compile only in developer Web builds explicitly exported with the QA flag. Never publish a QA build.
