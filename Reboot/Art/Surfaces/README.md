# Phase 3F · Interactive cooking and plating

[Crew controls](../../Crew.md) · [Roadmap](../../Roadmap.md) · [Physical handoffs](../Handoffs/README.md)

These are captures of the live crew renderer with repeatable ticket states. The solo practice modes still use their original controls.

## Prep

| Aim the knife | Release at the target | Load the egg |
|---|---|---|
| ![Second cut on tapa](Surface-Cut.png) | ![Tocino at 120 units](Surface-Scale.png) | ![Egg cup beside the meat](Surface-Egg.png) |

A cut outside the meat does nothing. A cut on the meat but away from the gold line counts against accuracy. The scale advances at 48 units per second. Changing tickets or leaving the station cancels an unfinished pour. Seal the tray to carry it to the stove.

## Cook

| Eight seconds | Seventeen seconds | Thirty-three seconds |
|---|---|---|
| ![Two heated pans](Surface-Stove-0.png) | ![Different heat levels](Surface-Stove-9.png) | ![Firm egg and burnt food](Surface-Stove-16.png) |

These views are from Prep looking at the stove. Cook has a dark camera and uses the selected pan's sounds. Flame height follows the heat setting. The flip animates after the host accepts it. Release moves food to the output tray and preserves the actual doneness. A blocked output leaves the food in the pan.

## Finish

| Tapa, one rice, soft egg | Tocino, two rice, firm egg |
|---|---|
| ![Rice on the right in a 4:3 view](Surface-Plate-Tapa.png) | ![Rice on the left in a 16:9 view](Surface-Plate-Tocino.png) |

The three blue marks indicate left, center and right. The gold ring follows the targeted zone. The reference stays visible even if a player chooses the wrong arrangement. Check the tray, rice count and placement before ringing twice.

## Verification

Run **Kitchen → Verify cooking surfaces** in the Game editor. The first version of the check tried to read internal pan audio data from the editor assembly and failed to compile. The revised check uses the progress sent to Finish.

- The Unity Editor and CLI passed the camera and gameplay checks. Projected world points went through the same hit tests used by mouse input. The fixture sends actions to the game rules and positions players at the relevant counters. It does not simulate human aim or network latency.
- All eight calls in both layouts scored 100 and paid PHP 140 each. A repeated send did not pay again. The checks include off-board and off-plate misses, a misplaced scoop and correction, and separation of the two egg targets.
- With Cook away, low and medium heat accumulated four and eight units respectively in eight seconds. Cook's camera rendered no kitchen layers.
- Cooking, practice, plate, service and crew regression suites passed. The three-player Windows check uses scripted commands. Human feedback on aiming, timing and readability is due in 3I.
- Windows build and two standalone runs passed with exit code 0. Three local processes agreed on PHP 130 for their scripted service, retained the carried tray on reconnect and restarted cleanly. The separate perfect-order fixtures scored PHP 140. The packaged build verified all 148 files.
