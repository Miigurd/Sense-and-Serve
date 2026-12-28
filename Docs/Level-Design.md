# Release map design · Phase 3.4G

The current Diner, Bistro and Banquet are playtest maps. Preserve them for comparison. The design question for release is whether teammates can make better decisions by learning a room together. A crew should be able to describe each restaurant by what they did there.

## Current-room baseline

The [3.4G.1 route survey](Baseline/Room-Routes.md) defines a repeatable task for each room. Use the [interactive atlas](Baseline/Route-Atlas.html) to compare the same trip with an empty room, four guests in line and occupied seats. The existing maps remain the controls. The first candidate pass should address Diner's single east return, Bistro's narrow window channel and Banquet's queue crossing and Waiter spawn overlap.

## Where this fits

| Phase | Work | Decision |
|---|---|---|
| 3.4B–E | Keep the test rooms stable. Record trips, waits and collisions during changes to orders, tips and supplies. | Which delays come from a decision and which come from geometry? |
| 3.4F and 3.4G.1 | Establish the three coordination tasks, measure the existing paths and identify obstacles. | Which route should change first? |
| 3.4G.1a | [Research and floor planning](Restaurant-Planning.md) with [six dimensioned alternatives](Restaurant-Plans.html). | Can guests enter, order, sit and leave while the crew works? |
| 3.4G.2 | Build two playable greyboxes per restaurant with real movement, cameras, sound, customers and interactions. | Does the proposed coordination challenge survive a different floor plan? |
| **3.4G · Release layouts** | Compare candidates with the test room, revise the strongest layout and run it with new and returning crews. | Approve routes, station placement, sightlines, acoustic landmarks, guest paths and camera bounds for each restaurant. |
| 3.5 | Measure the nine-day campaign on approved layouts. | Set quotas, event timing, burn margins and feasible bonuses using actual trip times. |
| 3.6 and 4 | Dress the rooms, retest with final lighting and audio, then teach the routes in the same spaces. | Does the finished room still read and play as well as its simple version? |

One art pass can change a sightline, a collision or the audibility of a bell. Any change that alters a timed route reopens the affected balance check.

## What comparable games establish

[Can We Cook?](https://store.steampowered.com/app/5586390/Can_We_Cook/) and [No Sense Kitchen](https://sifesdv.itch.io/no-sense-kitchen) describe a blind Cook, deaf Chef and mute Waiter. The latter explicitly separates the dining room, middle station and kitchen. [Cat Chefs](https://store.steampowered.com/app/4685010/Cat_Chefs/) divides recipe knowledge, timer observation and station work among three chefs. These descriptions establish related premises. They cannot establish who invented the idea, whether the designs work well or how long players stay engaged.

Sense and Serve puts the person navigating with limited vision on the longest recurring service trip. The Waiter hears the order, returns for food, selects a destination and can recover from a wrong delivery. The Manager can steer attention without speaking. The Chef must be able to notice a request while looking at the food. Build the dining room and the kitchen as two halves of that exchange.

## Research translated into design tests

| Evidence | What to try here | What would count against it |
|---|---|---|
| [Ghost Town Games on prototyping Overcooked](https://www.gamedeveloper.com/design/game-design-deep-dive-building-truly-cooperative-play-in-i-overcooked-i-) describes testing a long trip around a divider against a faster handoff. The team also observed players settling into routines. | Put a real decision at the pass. A Chef can finish the current plate or help recover a changed order while the Manager directs the next trip. | The same sequence always wins, or the only challenge is walking farther. |
| [Harris, University of Waterloo](https://uwspace.uwaterloo.ca/items/3aa63daa-5ba1-4ed7-ba64-813857472cbb) studied social engagement in asymmetric cooperative play. | Give each role information that changes another player's decision. Show the effect of the Manager's dispatch and leave the Waiter in control of movement. | One role can be ignored, spends long periods waiting or has to direct every step. |
| [Merabet and colleagues](https://pubmed.ncbi.nlm.nih.gov/23028703/) studied learning an unfamiliar building through audio-based gameplay. This was a navigation study, not a restaurant game or a test of simulated blindness. | Offer an untimed errand before service. Then ask for a return trip from an unfamiliar starting point. | A player can replay memorized turns but cannot recover after a detour. |
| [Naughty Dog's navigation and listening tools](https://www.naughtydog.com/blog/the_last_of_us_part_ii_accessibility_features_detailed) separate guidance toward a goal from finding nearby objects. | Retain the existing Q focus. Distinguish the selected destination from nearby interaction feedback. Compare one focused cue with ambient landmarks during voice chat. | A player mistakes a bell for a destination, misses speech or needs constant pings. |
| [Xbox Accessibility Guideline 103](https://learn.microsoft.com/en-us/xbox/accessibility/xbox-accessibility-guidelines/103) recommends multiple channels and cues that survive color vision differences. | Within each role's permitted information, pair a lamp with a shape or label and a directional sound with an optional pulse or accessible equivalent. | A Chef misses an event without audio or color. An alternate cue reveals a private order. |
| [The Level Design Book on blockouts](https://book.leveldesignbook.com/process/blockout) and [movement](https://book.leveldesignbook.com/process/layout/flow) explains how to test spatial ideas cheaply and where awkward movement can serve a purpose. | Test with plain counters at final height, real colliders, plate-in-hand movement and actual camera limits. | Removing an obstacle saves time for everyone without removing a decision. Remove it. |

A role restriction is a game rule. Real accessibility needs vary. Include players with relevant lived experience before making accessibility claims.

## Three candidate restaurants

The [station inventory](Baseline/Stations.tsv) provides starting positions and counts. It predates the queue changes. The sketches show connections. Use the [scaled plans](Restaurant-Plans.html) for dimensions, seating, support rooms and service routes. Each pass is a single shared handoff point. W means order window and P means plate pass. Keep a clear return path to both.

### Diner · a neighborhood carinderia

The current three tables form a row, but a divider sends deliveries around the east end. Test whether a first-time Waiter can orient at the counter and make the first delivery after a single dispatch.

    cold shelf  →  cooking line  →  plates
                                     P
    street → queue → W ── home ──────┘
                           │
               T1 ─────── T2 ─────── T3
             shutters    center     fan

- **A** · A short straight aisle with a central return to the counter. The queue runs along the storefront in its own recess. The central table sits beside the aisle, clear of the junction.
- **B** · A shallow horseshoe around the same pass. Compare the easier return against the extra turns. Keep the same three recipes and guest sequence.
- **Signature moment** · A bell sounds while the Waiter is delivering to the far end. The Waiter can finish the trip and find home independently. The Manager decides whether to ring again.
- **Room identity** · An enamel counter, serving pans and an open street edge. Use the shutter and fan as optional, localized orientation cues. Check that players can still hear the team with both active.

### Bistro · an open prep kitchen

The current four tables form a grid. The kitchen drops from four hobs to two and adds prep demands. Find out whether work sequencing is interesting before adding capacity.

    stock ── board ── two hobs ── plating
      └──────── pot / prep ───────── P
    queue → W ─────── return ────────┘
                    /        \
              T1 · T2        T3 · T4
               tile           courtyard

- **A** · Two short dining bays and one shared prep island. Keep restock accessible from the outside of the kitchen. Give the Chef a visible signal from the board, pot and both hobs.
- **B** · Keep the dining bays fixed. Move the same prep stations to a wall. Measure whether the island created useful sequencing or simply trapped the Chef.
- **Signature moment** · A request changes while both hobs are occupied. The Manager chooses whether to accept, the Chef judges what can be reused and the Waiter chooses which bay to visit next.
- **Room identity** · A tiled counter and a quieter courtyard give the two bays different identities. Keep the pass sound consistent with the Diner.

### Banquet · a Filipino celebration hall

The current layout has four corner tables and a fifth near the middle. A central destination deserves special attention because it can obstruct every cross-room journey.

    staging ─── P ─── W ← waiting alcove
                │
        T1 ─── fork ─── T3
        T2      │       T4
                T5
             head table

- **A** · A central aisle with two side bays and a recessed head table. Pair adjacent tables for the first timed party. Leave space for turning at the head table.
- **B** · Keep the same seats and pass. Add a perimeter return behind the bays. Retain it only if crews can recover from a diversion without confusing the two directions.
- **Signature moment** · The Waiter delivers the first plate while the Chef finishes the second. The Manager decides when to start the pair. Measure the return to the pass, pickup and second trip before setting the bonus window. Pay both valid deliveries independently.
- **Room identity** · Grouped linen tables and a decorated focal wall frame the celebration. Keep hanging decorations outside the camera's view of plates, guests and signals.

## How to choose a winner

1. Copy the playtest rooms into separate prototypes. Replace fixed coordinates in test drivers and room dressing with named landmarks. Define queue spots per room. The current [window](../Assets/Scripts/Mechanics/OrderWindow.cs) assumes the line extends in one world direction. Rebuild walking paths and verify spawns, table approaches, the exit, the pass and interaction reach on every version.
2. Keep the current patience rule consistent across rooms. Start the timer at the first reached queue spot, including the front. Preserve time during advancement and pause queue patience during the guided Diner handoff. Count entry travel separately. Confirm full lines, abandonment, order acceptance and day resets.
3. Test every table with a full queue, a guest leaving, a guest approaching a seat and a plate being carried. Check the return trip and wrong-table recovery. Sweep using actual player dimensions, then walk the routes with the real controls. Measure the moving crowd separately from static clearance.
4. Run the current room and both candidates with the same menu, guest timing, role assignments and events. Reverse the order for the next crew. Include a free-play shift with natural arrivals on the winner. Keep observations for new and returning players separate.
5. Record median and slowest trips in small samples. With enough observations, track the 90th percentile. Separate walking time, blocked seconds, wrong turns, repeated pings, missed signals, idle time by role, deliveries, walkouts and score. Record the cause of delays at the moment they happen.
6. Ask each player privately what they used to find their way, which decision they changed because of a teammate and where they felt stuck. Ask them to describe the room from memory. A fast room that makes the Manager irrelevant needs another iteration.

**Release layout gate** · Reject any layout with an unreachable station, permanent obstruction, ambiguous interaction that costs a plate, private information leak or essential cue unavailable to a role. Among viable alternatives, favor the one crews can learn, recover in and describe as a distinct teamwork challenge. Keep rejected layouts available as comparisons until the campaign passes.
