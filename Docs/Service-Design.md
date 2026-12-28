# Sense and Serve | The next service

**Design proposal for Phase 3.** Keep the three-person kitchen. Give every player a decision the other two have good reason to trust. The test of a good shift is whether each player can tell a different story about the same close call.

[Roadmap](Completion-Roadmap.md) · [Visual direction](Art-Direction.md) · [Existing multiplayer evidence](Multiplayer-Verification.md)

## Core design principle

**Easy to understand, difficult to coordinate, satisfying to master.**

Keep controls simple. Let the work of remembering orders, reading the room, negotiating priorities and recovering together create the challenge. Players can enjoy feeling stretched even when they lose a sale. Mastery means a crew can spot a problem earlier, adapt its plan and explain how someone helped.

Use a close call to diagnose the difficulty. Ask the players separately what they knew, what they were trying to do and what changed their plan.

| What happened | Design response |
|---|---|
| The Waiter knew where the plate belonged, then a teammate made a case for serving another guest first. | Preserve the choice. Check whether both plans can work in different situations. |
| The Waiter missed a silent destination change or the Chef could not tell which ticket was selected. | Repair the feedback and repeat the same challenge before reducing pressure. |
| Everyone understood the tradeoff but one role could only watch. | Give that player useful information or a way to influence the outcome through an existing action. |
| A mistake left no way back, even when the crew recognized it immediately. | Test a recovery that costs time or a missed opportunity. Make the consequence understandable. |

Measure mental effort, enjoyment and clarity separately. A demanding shift can be a success. A high score alone cannot tell us whether the decisions were interesting. Teach the ordinary handoff first, add one source of pressure at a time, then combine familiar demands.

## The moment to build first

A plate of Lumpia is ready for table 2. The Waiter hears the pass, but also knows there's a new guest at the window. The Manager sees that table 2 still has time and marks the window first. The Waiter takes the order and calls “Tapa, ticket four.” The Chef sees the new slip, taps “Next” and lifts a pan just before it burns.

The new guest asks to switch to Lumpia. The Manager can offer them the plate already on the pass. The Chef signals that the next batch will be late. The Waiter knows how long it takes to cross the room. Do they honor the original plan or switch? The team gets one short conversation, two clear options and a consequence they can trace. Either way, the plate stays usable.

Start with the first paragraph. Add the switch only after crews understand the ordinary handoff. The combined scene is a target for playtesting, not a scripted cutscene.

## What the current build tells us

The [multiplayer trials](Multiplayer-Verification.md) and the project owner's playtest establish that a crew can finish. They don't measure how often one person waits, which role people would pick again, or how legible failure feels. The following are design risks to test.

| Keep | Change | Reason from the project |
|---|---|---|
| Blind Waiter takes the order and speaks it to the Manager | Let the Waiter recall a heard order and choose a destination independently | The [order bubble](../Assets/Scripts/Mechanics/Customer.cs) lasts eight seconds, then the table is assigned. The [window bell](../Assets/Scripts/Mechanics/OrderWindow.cs) relies on manual dispatch. A missed cue can leave the Waiter dependent on another ping. |
| Mute Manager has the overview and directs attention | Combine a dish designation and its Chef signal in one action. Add a response back. | The [monitor](../Assets/Scripts/UI/ManagerMonitorUI.cs) handles these separately. [Kitchen lights](../Assets/Scripts/Mechanics/SignalReceiver.cs) flash for one second in all three scenes. Two quick orders compete for the same channel. |
| Deaf Chef handles real ingredients, heat, plating and a physical pass | Let the Chef choose work order, call out a shortage silently and report readiness through station actions | The [hob](../Assets/Scripts/Mechanics/Hob.cs) already has a burn window and progress. Looking away for a color flash competes with doing the job well. |
| Correctly plated food, real seat assignment, shared cash and three-day runs | Keep wrong plates recoverable. Give a specific rejection cue and a quick way to redirect the plate. | [Table](../Assets/Scripts/Mechanics/Table.cs) leaves an unmatched plate placed. A placement sound alone offers little guidance. Preserve the [host checks](../Assets/Scripts/Player/PlayerInteract.cs). |
| Three restaurants and six Filipino dishes | Make each restaurant teach a coordination problem before increasing load | The [audit](Gameplay-Audit.md) counted four hobs in the diner, two in the bistro and four in the banquet. Confirm those counts in the current scenes. Measure queue time before deciding whether the bistro needs more hobs. |

## Why this direction

- [Harris and Hancock's CHI experiments](https://uwaterloo.ca/touchlab/references/asymmetry-and-beyond-improving-social-connectedness) found that timing and direction of dependence mattered for connection in their cooperative prototype. Here the Waiter has news for the Manager, the Manager prioritizes for the Chef, and the Chef's answer changes the Waiter's route. Test this loop with three people. Their experiment does not establish that every extra dependency helps.
- [Keep Talking and Nobody Explodes](https://keeptalkinggame.com/presskit/sheet.php) gives different players different evidence. Preserve the need to describe the order. A universal exact order list would let an experienced Manager play all three roles by instruction.
- [Ghost Town's Overcooked interview](https://www.gamedeveloper.com/design/road-to-the-igf-ghost-town-games-i-overcooked-i-) describes designing around cooperation. Borrow the pressure of conflicting jobs. Moving floors would invalidate the Waiter's learned distances, so start with stable landmarks and changing priorities.
- [PlateUp!](https://store.steampowered.com/app/1599600/PlateUp/) lets a team plan its restaurant between services. Try one reversible choice between days only if the crew wants more strategy. Avoid an equipment economy until the existing spending decisions are interesting.
- [Valve's cooperative pacing talk](https://cdn.akamai.steamstatic.com/apps/valve/2009/GDC2009_ReplayableCooperativeGameDesign_Left4Dead.pdf#page=37) alternates tension with recovery. Test authored rushes against the current evenly spaced arrivals before building an adaptive system.

## Rules for the first playable experiment

| Role | Private knowledge | Decision and feedback | Guardrail |
|---|---|---|---|
| Blind Waiter | Guest's actual request, own carried dish, nearby landmarks | Call the order and choose window, pass or assigned table. Tap focus to repeat a single directional cue. Holding a plate defaults focus to its marked destination. | Keep the dark view and existing vibration layer. No global floor plan, automatic steering or repeated bell spam. |
| Deaf Chef | Live queues at workstations, estimated readiness, local supplies | Pick which ticket to cook first. One tap tells the Manager “Next” or “Out”. Placing the correct plate at the pass signals ready against the selected ticket. | No essential audio. Keep incoming voice off. Give heat and burn distinct visual shapes and motion. Don't require a confirmation click at every ingredient. |
| Mute Manager | All tables' patience, current designations, availability at the pass | Hear the call, post a ticket, choose the next urgent destination, request a repeat or redirect a plate. See the Chef's response. | Microphone stays off. No access to the correct answer through an autofilled ticket. No authority to take control of a teammate. |

### Give every order a stable identity

1. The host issues a short ticket number when the Waiter accepts the guest. The number survives seating. Bind the table later. This handles the existing eight-second delay without guessing the future table. At most two open calls appear in the first exercise.
2. The Waiter hears or reads the request within their role view and can replay it. They speak to the Manager. For voice failure or accessible play, the Waiter can manually send the same dish and ticket through a small selector. The Manager can ask for a repeat. No automatic forwarding.
3. The Manager selects the ticket and dish together. The Chef gets a persistent card with dish shape, short name, number and priority mark. The flash becomes an optional local accent. A second card never erases the first. The Chef can acknowledge, skip to another job or ask for stock.
4. The pass reports the actual plated recipe to the crew in role-appropriate form. A dish tied to an outdated designation can be reassigned. A wrong delivery scores nothing and leaves food recoverable. Give the Waiter a double crockery knock and a short “Still on table” cue. A successful service clears exactly one ticket and pays once.
5. Keep the true recipe and the Manager's proposed recipe separate. Use host-owned order ID, shift, revision, guest, assigned seat, requested recipe, designation and status. Ignore stale acknowledgments after a change, departure, table reuse or new day. Resolve pickup and serving on the host. Replicate current state for each role and use transient messages for animation and sound. Check that default UI and alternate inputs never reveal another role's private information.

**Avoid a new bottleneck.** Acknowledgments are advisory. The Chef can start early, and the Waiter can deliver a correct plate even if the Manager missed a click. Don't add a generic combo meter. Let the team hear the pass bell answered by a successful delivery, see the ticket come down and get a shared tip for an optional request.

### Make the Waiter's world learnable

Use short distinct sounds rooted in the room. Try a counter tap for the window, the existing brass bell for the pass and a ceramic clink for the selected table. Use spatial direction and pulse spacing for distance, with a capped repeat rate. Lower ambience briefly under a focused cue. Allow only one tracked cue at a time. Leave one-shot danger and service feedback audible. Add a near-wall footstep change and a simple way to reorient toward the counter before considering a scanning ability.

Offer the same limited information as a directional arc with a symbol, optional haptics where supported, mono-friendly left/right prompts and adjustable cue levels. Test with stereo, mono, sound off, reduced motion, no voice and no color. Use [Xbox Accessibility Guideline 103](https://learn.microsoft.com/en-us/xbox/accessibility/xbox-accessibility-guidelines/103) and [Game Accessibility Guidelines on distinct sounds](https://gameaccessibilityguidelines.com/use-distinct-sound-music-design-for-all-objects-and-events/). Each alternative has to preserve the same uncertainty.

Keep the cast skilled and expressive. Use Waiter, Chef and Manager as the prominent job titles, and explain the sensory rules at selection. The Chef currently mutes incoming Vivox, while some effects are separately role-filtered. Make the entire job playable in silence and offer an explicit silent mix. Describe these as game rules. [Disability simulation research](https://pubmed.ncbi.nlm.nih.gov/28287757/) found risks of reinforcing helplessness in educational activities, a different setting from this game. Invite blind, Deaf and nonspeaking players to review controls and portrayal. Never score vocal fluency or use disability as the punchline.

## Pressure, recovery and money

**Current prototype.** The Diner has [variable arrival windows](Baseline/Rhythm.md#natural-flow). Guests can [request a switch](Baseline/Guest-Choice.md), and the [third admitted guest](Baseline/Earned-Tips.md) offers a time-sensitive team tip. The two types of tip apply to different guests. Unused stock carries over. A $20 box refills one crate. [Restaurant events](Baseline/Events.md) can favor a dish or bring a [lunch crowd](Baseline/Lunch.md) followed by a pause. Standard guests reaching the line during lunch have less queue time. Seated patience stays unchanged. Bistro and Banquet can instead require [ordering supplies ahead or working around a broken hob](Baseline/Maintenance.md). Keep base service valuable. Ask about priorities during the combined 3.4G trial and verify campaign affordability in 3.5.

**Historical comparison.** The original [CustomerManager](../Assets/Scripts/Mechanics/CustomerManager.cs) schedules every 15 seconds, skips blocked opportunities and rolls 25% changing guests and 15% VIPs. [Customer](../Assets/Scripts/Mechanics/Customer.cs) changes a difficult guest's request at half patience, adds $20 on success or takes $30 at timeout, and pays triple for VIPs. [GameManager](../Assets/Scripts/Mechanics/GameManager.cs) previously used a 35% shortage roll after day one. The [recipe assets](../Assets/Resources/Recipes) and current payouts expose two useful stress tests.

- One Level 1 VIP Tapa pays $120, equal to eight standard Lumpia or 30% of the $400 target. At Level 1 Tapa is the only dish meeting the VIP price threshold. A $30 penalty removes two standard Lumpia sales when funds allow. Compare two equally skilled runs with different guest mixes before raising quotas.
- A 180-second day starts the first arrival timer at 15 seconds. Only 11 scheduled ticks occur strictly before closing. The last at 165 leaves 15 seconds for walking, the eight-second order, seating and service. At a hypothetical $35 net per delivery, Level 3 needs 32 of 33 such slots across three days from zero surplus. This is a sensitivity check, not an observed win rate. A blocked window costs a whole interval.

| Experiment, in order | Proposed starting values | Keep it if… |
|---|---|---|
| A. Rhythm | Keep 180 seconds. Compare equal counts of guests in a steady schedule and a wave. Try arrivals at 8, 28, 48, 60, 72, 98, 118, 130 and 142 seconds. Hold one deferred arrival until a seat and window free up. Mark last call. | Players recognize two rushes and can use the lull. No new guest arrives too late to finish a normal route. Set final cutoff from measured service times. |
| B. Guest choice | Replace the forced “Karen” switch with a guest who asks once before plating. Manager can keep the original or accept a different dish for a visible bonus. Silence keeps the original. On acceptance refresh enough patience to finish. No double penalty. | The group sometimes says yes and sometimes no, can explain the decision and can redirect existing food. |
| C. Earned tips | Compare the old VIP draw against one reservation per day. Deliver in the first 30 seconds after seating for $20 extra. A later correct delivery still earns base price. | Results track service quality more closely than the random draw. A missed bonus still leaves a viable day. |
| D. Restaurant events | Announce one change before service. Let the crew anticipate demand and manage real stock. | Players can explain how the event influenced preparation, spending and coordination. |
| E. Between days | Test a choice between one extra portion of a named ingredient and a longer warning before the first burn. Expire it after one day. | Players discuss a real tradeoff. Drop it if one option always wins or it slows replay. |

Change one rule at a time. Freeze the guest mix, starting stock and restaurant events for comparisons. Keep $400/$750/$1,100 and surplus as the reference settings. Recheck that the full planned deck actually supports each target after changing payouts or arrival counts. Reject mathematically impossible schedules before playtesting. Use expected feasible sales after walking, blocked tables, mistakes and supply cost for final targets.

**[Restaurant progression](Baseline/Restaurant-Coordination.md).** Diner guides one ticket before unlocking two. Bistro opens with parallel pot and hob work, then tests two orders sharing the pot. Banquet introduces Pork Sinigang on Day 1, an event on Day 2 and a pair on Day 3. Each successful delivery pays immediately. A second delivery within 15 seconds adds a shared $20 tip. Recheck the timer with a Waiter carrying one plate at a time on the release layout.

## How to decide what survives

Start with a captured current-build baseline. Compare against a Level 1 prototype with the same three recipes, layout, arrivals and customer mix. Switch which version goes first across crews. Keep roles steady within each comparison, then rotate. Include a new crew and a returning crew in the first round and expand before making balance claims. Use ordinary play with all three clients, no prepared food.

| Observe | Record without voice | Decision |
|---|---|---|
| Each person's agency | After each shift privately ask “Which decision changed the outcome?”, “When were you waiting on someone?” and “Which job would you pick again?” | Revise a role if players consistently describe it as waiting, copying or following instructions. |
| Lost information | Time from call to posted dish, repeats, corrections, missed cards, wrong destinations, time from ready to pickup | Keep the ticket if it reduces lost orders without making conversation unnecessary. Remove the acknowledgment if it is busywork. |
| Pressure | Longest span with no available task by role, blocked-window seconds, burn and recovery time, time per dish, perceived tension marked on a 180-second timeline | Compare a fixed rush against steady arrivals. Remove extra effects first if players miss critical cues. |
| Fairness | Offered revenue, base sales, bonuses, spending, remaining quota, plate redirects and first interaction after restart | Compare identical and different seeds. Investigate the earlier day-two delivery stall. Show a shared receipt explaining the result without a personal blame ranking. |

**First gate.** A fresh trio finishes two overlapping tickets, corrects one mistaken designation without losing the plate, serves the right tables and can describe each job's contribution. Repeat without voice and without color. Verify at simulated latency and after a new shift. Prefer the smaller design if players find the current version clearer and equally exciting.
