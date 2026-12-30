# Phase 3A · One breakfast plate

This is an untimed station prototype for development. The three roles share one computer and switch views. A single operator can debug the whole sequence, but each action requires its station. Use the [local crew mode](Crew.md) for separate seats, audio outputs and manual communication.

## Open the counter

Extract the whole Windows archive. Open **Play-OnePan.cmd** and press **B** at the menu. The same launcher still has the one-pan and two-pan drills. For source builds open Game in Unity and run the Practice scene.

Use **F1** for Prep, **F2** for Cook and **F3** for Finish. Cooking continues across switches. **P** pauses all stations. Losing focus pauses the prototype. **Esc** abandons the ticket and returns to the menu.

## One ticket from call to window

1. **Cook** hears the request first. Listen for the main, rice count and egg finish. Press **R** for a repeat. The request stays off the other screens. In this debug build, remember the request as you change roles.
2. **Prep · F1** chooses **1** for beef tapa or **2** for pork tocino. Move the mouse to each gold guide and click three times in total. Hold **E** to fill, then release at 100 units for tapa or 120 for tocino. Press **E** again to add the egg. Press **1** or **2** to seal and load the left or right input. **Backspace** returns the raw batch for a fresh start until the heat first goes on.
3. **Cook · F2** starts focused on the loaded pan. **1 / 2** select left or right. **E** reads the actual contents and heat. **R** repeats the request. A mismatch needs a deliberate remake. **V** twice brings the pan to medium. **A** lowers heat. Flip once with **F** at the double pop. Release with **Space** at the short bell for soft or the long bell for firm. The heat can be turned off while you switch stations.
4. **Finish · F3** can scoop rice before the tray arrives. **V** adds a scoop and **A** removes one. **E** takes the cooked tray or returns it to the output. Press **1** for rice, **2** for the main or **3** for the egg, then click the left, center or right zone on the plate. Repeat to reposition. Follow the placement reference. It does not reveal the requested rice count or egg.
5. Press **Enter** to select ticket 01 at the window and **Enter** again to send. **Backspace** cancels confirmation. A plated cooked main is required. Missing sides cost points. The result shows the request, actual plate, score components and payout. **N** draws another order and clears all food and scores.

To replace a cooked batch, return it to the output with **E** if held. At the output press **X** twice to discard, or **Backspace** to cancel. Switch to Prep to start again. Placed rice stays on the plate. A mistaken main never corrects itself.

## Development checks

Run `./Reboot/Test-Plate.ps1` and repeat with `-UnityAssembly` after refreshing the editor. The tests cover eight calls, two layouts, station restrictions, single ownership, corrections, partial plates and duplicate submission. The Windows player check drives the station handlers without desktop input. It uses a fixed order, verifies private playback, checks silence on Prep, cooks during role switches, pauses, plates, cancels confirmation, sends and resets.

The single ticket has one active batch and one output at a time, assigned to either burner. Waiting is fixed at full marks until Phase 3B adds timed service. The payout is feedback for this ticket only.
