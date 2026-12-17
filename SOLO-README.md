# LAST SHUTTER: Twin Wings

A first-person horror game set in the mall and loading bay of Galeri Seri,
Kuala Lumpur.
The Windows player runs offline without the Unity editor.

## Start a shift

Open `Builds\Windows\Last Shutter.exe` from this folder. Keep the other files
and the Last Shutter_Data folder beside it. Press Enter or click to begin.

You can move as soon as the shift starts. The shutter and closing announcement
play while you walk. Follow the lights to the west escalator and step on to
ride up to Dispatch on Level 2. The east escalator brings you back down. When the fuse trips
the lights, keep your torch on and follow the steady red emergency lamps.
Restore power, recover your security keycard
and choose your escape: the south exit marked KELUAR or the B1 loading bay.

Press **M** to pause the chase and see your current floor. The map guides you
to the next objective or the escalator you need. It also saves the Dispatch
note once you collect it.

## Case notes

The cream notices marked 17 are optional. Face one at close range
and press **E** to read it. **J** opens your records and the arrow keys
turn the pages. Reading stops the chase. Close the record with E, J
or Esc. Find all three in one shift and make it out for another ending.
**Space** skips the closing scene. Press **J** at the end to watch
it again. A restart or a Dispatch practice run clears your notes.

## Night Shift

Escape through either exit in a full game to unlock **Night Shift**.
Back at the title, press **N** or click Night Shift to play the new route.
The locked fuse cabinet moves between three Level 2 locations and the
shopper changes her patrol. Take the pass at Dispatch, then press **M**
to check your assignment. **Enter** still starts the original route.
The unlock is saved on this PC. Dispatch practice keeps the same
layout, but a practice escape won't unlock Night Shift.

## Shops, security and B1

- **Watsons and Machines:** Walk inside and press **E** at a prompt to interact.
- **Security:** Press **E** at the monitor. Switch between six live cameras
  with **Q**, the left/right arrows or the mouse wheel. Press **R** to
  switch the radio lure on or off when ready. **E** or **Esc** leaves CCTV.
  The chase continues while you watch.
- **B1:** With your keycard, press **E** at the staff lift. Hold **E** at
  the crank to raise the loading shutter. You can also take the lift back up.

## Controls

| Key | Action |
| --- | --- |
| Enter / N at title | Begin Shift / Night Shift once unlocked |
| WASD | Move |
| Mouse or arrow keys | Look around |
| Shift | Sprint while stamina lasts |
| E | Use a nearby item, enter a locker or step out |
| 1, 2, 3 (or numpad) | Select a feed at the relay panel. Press E there to reread the Dispatch note. |
| J / arrows | Read your records / change page |
| F | Switch the flashlight |
| M | Open or close the floor plan; Esc also closes it |
| Esc or P | Pause or resume gameplay or a scene |
| Space | Skip the current scene |
| V | Mute or unmute |
| H | Toggle reduced motion |
| F3 / F4 | Frame-time monitor / hide the gameplay HUD |
| C after capture | Practice from Dispatch if you collected the pass |
| R, Enter or click Full restart on an ending | Return to the title for a new shift |
| R while practice is paused | Leave practice and return to the title |

Practice keeps only the pass and its note. The cabinet is still locked,
so you must recover the fuse and finish the remaining objectives yourself.
Practice has no shift time. A full restart or quitting clears the checkpoint.

Each scene plays at most once per shift. Press **H** to reduce camera movement
or **Space** to skip a scene.

Switching to another window pauses gameplay. Sound and
motion preferences persist between runs. There is a sudden capture animation
with a loud sound. Reduced motion removes camera bob, the capture lunge and
several screen effects; use V as well if you prefer to play quietly.

## Getting away

A low counter slows the shopper down but does not hide your head. A solid wall
breaks her sight; change direction before she checks your last position.
She may stop to listen and check nearby aisles. Running and restoring power
can give you away. There is one usable locker bank
in the arcade and one in each wing. If she sees you enter, listen for the
handle and get out with E before she pulls the door open.

## Developer notes

- Use Unity 6000.7.0f1 with URP. In Unity Hub add this folder from disk.
- The original folder and scene names remain for compatibility. Open
  Assets/Scenes/Pharmacy.unity; it now creates the entire mall during Play.
- The Last Shutter editor menu prepares rendering assets and builds the
  Windows player in Builds/Windows. First import may require package downloads.
- The project includes the Blender ghost, fuse, breaker, keycard, exit reader
  and hinged lockers. Shop signs are local assets. Galeri Seri and the events
  in this game are fictional; brand owners do not endorse the game.
- The audio checksums cover the original release. The two new scene tracks
  are separate from the original audio files.
- The separate browser game is not required to run this Windows version.
