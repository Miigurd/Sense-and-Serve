# Test room routes · Phase 3.4G.1

[Explore the route atlas](Route-Atlas.html) · [All planned trips](Route-Times.tsv) · [Play Mode samples](Route-Play.tsv) · [Candidate sketches](../Level-Design.md)

The three current rooms are the controls for the layout comparison. Keep the same menu, shift length, event, station count, carrying limit, signals and walking speed when changing the floor plan. The initial comparison changes one spatial decision per restaurant.

## What each restaurant should teach

### Diner · find home after a handoff

The Waiter takes a call, the Manager confirms the mark, the Chef delivers to the pass and the Waiter finds the correct table and returns. On the second call, interrupt a Table 1 trip with the window bell. Record whether the Waiter can finish the delivery and return without extra directions. A repeat request is a communication decision. Walking into the divider while following the sound is a navigation error.

The counter leaves less than a player width at the west wall. Table 1 is 5.77 units away in a straight line from the pass approach but the eastern detour takes 12.28 units. The full queue adds no distance on these static delivery paths. The sampled window and pass positions are only 0.25 units apart. Test accidental interactions when turning in place, particularly on return from the east.

**Compare next** · Central return aisle versus a shallow horseshoe. Keep three table landmarks, the pass sound and the queue side consistent. Prefer the room where players can recover after a diversion and distinguish the two counter actions.

### Bistro · choose which station to clear

Use Chicken Adobo alongside a starter, then Pancit and Adobo together. Compare one person handling prep with parallel prep. Time the board, pot and both hobs separately. A cook waiting for the pot to empty has a sequencing problem. A teammate stuck behind the baffle while carrying plates has a layout problem.

The board-to-pot trip takes only 0.30 seconds in the model. Pot to plates takes 1.26 seconds. The east baffle forces a longer route from the kitchen to Restock. Restock to beef alone takes 1.98 seconds. The Waiter’s channel between the window and divider is about 1.17 units wide for a 1.00-unit capsule. A full line adds 0.52 seconds to the Table 1 delivery. Test the corner and queue tail before increasing station capacity.

**Compare next** · Prep island versus wall prep with the same two dining bays and two hobs. Keep the Manager's signals visible to the cook and let a teammate reach Restock without crossing the prep position.

### Banquet · stage a second plate

First serve a nearby pair. Repeat with Tables 1 and 3, one plate per trip. The Chef decides when to stage the second dish, the Manager identifies the pair and the Waiter chooses when to commit the first plate. Separate the first delivery, return, pickup, second delivery and any time spent waiting for the plate.

Table 1 is the largest queue detour. The full line adds 0.84 seconds where the line and the north-center furniture constrain the crossover. The slowest two distinct pass legs in the full-line model are Tables 3 and 1. Together they take 4.39 seconds before pickup, orientation or coordination. The earlier [5.5-second estimate](Restaurant-Coordination.md) used customer navigation paths to table areas. These measurements use the player capsule and fixed interaction approaches. Neither figure establishes an appropriate human deadline. Retain 15 seconds for comparison.

**Spawn defect** · The Waiter marker at X −2.41, Z 2.33 places the capsule 0.07 units inside the window. Play Mode resolved the overlap to Z 2.40. The planned spawn route starts at the closest sampled clear point. Give the new marker positive clearance and check all three network players before accepting the room.

**Compare next** · A central fork with a recessed head table versus the same fork with a perimeter return. Keep the pass, five tables and queue alcove consistent. Compare recovery after a wrong turn, then repeat with arriving guests and an occupied head table.

## Comparable delivery estimates

Seconds from the dining side of the pass to a fixed work point. The values exclude interaction time. Rows list tables in numerical order.

| Room | Empty | Four waiting |
| --- | --- | --- |
| Diner | 2.46 / 1.78 / 1.69 | 2.46 / 1.78 / 1.69 |
| Bistro | 1.02 / 0.65 / 1.44 / 1.42 | 1.54 / 0.67 / 1.65 / 1.42 |
| Banquet | 1.28 / 0.68 / 1.80 / 1.20 / 0.82 | 2.12 / 0.68 / 2.27 / 1.20 / 1.04 |

The Manager can open dispatch in place. Manager trips model optional support. The worst added delay from including seated customers as well as the full line was 0.19 seconds between Banquet Tables 3 and 4. Actual moving guests, collisions between teammates and wrong-target actions require separate trials.

## Controller measurements

The warmed-up Play Mode run reached all 81 destinations across 27 trips repeated three times. These are median / slowest times in seconds for an empty room. The atlas contains the other trips. The Banquet window-to-pass trip was slower than most of its deliveries, so check that return path before changing the tip window.

| Trip | Diner | Bistro | Banquet |
| --- | --- | --- | --- |
| Waiter · Window to pass | 0.03 / 0.03 | 0.84 / 0.84 | 1.86 / 1.89 |
| Waiter · Pass to Table 1 | 2.58 / 2.58 | 1.02 / 1.02 | 1.28 / 1.28 |
| Chef · Pot to pass | 0.31 / 0.31 | 1.17 / 1.20 | 0.83 / 0.84 |
| Manager · Spawn to Restock | 1.42 / 1.42 | 1.89 / 1.91 | 1.09 / 1.11 |

## Reproduce the baseline

1. Start at a clean MainMenu in Edit Mode. Evaluate [Measure-Layouts.csx](../../Checks/Measure-Layouts.csx) with Unity CLI `script eval` using its contents as inline code. It opens each existing map additively, scans it, closes it without saving and writes a local snapshot under `LocalArchive~`. Repeated scans produced the same file hash.
2. Run `node Checks/Report-Layouts.cjs` from the project root to compute paths and prepare the drive list. The [generator](../../Checks/Report-Layouts.cjs) uses only Node built-ins. The atlas is a self-contained HTML file. Its survey block is regenerated in place.
3. Start Play Mode at MainMenu and evaluate [Drive-Layouts.csx](../../Checks/Drive-Layouts.csx). Wait for `[Routes] COMPLETE` in the Editor log, then stop Play Mode. Run `node Checks/Report-Layouts.cjs --publish` to include the measured samples. This command checks that all planned runs were recorded.
4. When making a future comparison, preserve these control files. Add named anchors for candidate rooms and check floor extents, guest spots, station names and spawn markers before comparing routes.

### What the numbers mean

- The Unity sweep samples a 0.125-unit grid within the current rooms. The standing player capsule has radius 0.5 and height 2. The scan lifts it 0.01 above the floor, checks overlap and sweeps each edge. Paths minimize travel distance over eight movement directions. A grid turn can be a small correction.
- Each approach faces the target and uses the existing interaction sphere and nearest-object rule. A candidate must beat competing station distances by at least 0.05 units. The same point is used for each scenario. Spawns are snapped to the nearest clear grid point. A zero trip means the work point and sampled spawn coincide.
- Queue and seated scenarios add stationary guest footprints at the four authored queue destinations and seat markers. The seated scenario includes the queue. These are stress cases. They do not simulate navigation, actual seating offsets or another person's reactions.
- The 218 directed trips cover handoffs, wrong-table recovery, station transfers, ingredients and restocking. All had a path in all three conditions. Empty-room Play Mode checks drive selected routes using Fusion movement input, without customers, plates or interaction presses. The player is placed at the start of each trial, then driven to within 0.14 units of each waypoint. Time is measured on the shift clock. This tolerance matters most on the very short Diner counter trip.
- The initial cold run stalled once on that counter trip and had one unusually slow Table 1 run. The published comparison waits for shader compilation and scene warmup. It measures repeatable walking after load. Cold-start behavior and the effect of an immediate first input should be rechecked in a standalone build.
