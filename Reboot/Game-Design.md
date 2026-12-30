# Sense and Serve

**Game design v1.0 · 29 December 2026 · Design baseline for the first playable**

Three friends run a Filipino breakfast counter. One hears the order. One portions the ingredients. One puts the plate together. When the egg starts to burn, the only person who can see it and hear the sizzle has to put down the rice and ring a bell.

## 1. What the crew plays

Three online players share one compact 3D kitchen in Unity with C#. A shift lasts five minutes. Customers call in personalized orders. The crew prepares, cooks, builds and submits each plate through a serving window. The customer grades the result and pays the crew. Players see the finished plate next to the request, then vote to repeat, rotate roles or leave.

The design starts from a blank project. The old restaurant scenes, job scripts, dispatch system, network stack, navigation and progression carry no requirements into this game. Use original art, characters, sounds, recipes and interfaces. The first milestone is a single breakfast service. No fourth player, dining floor, staff management, upgrades or campaign yet.

**Design test.** Even if Finish hears every conversation and memorizes every recipe, can they produce a paid plate alone? They must still need Prep to portion the main and Cook to finish it. Each role should also make a judgment that matters beyond unlocking the next step.

## 2. Who knows what and who does what

| Role | Private information | Exclusive action | Judgment under pressure |
|---|---|---|---|
| Deaf · Prep | Illustrated recipe cards with target portions and cooking cues | Cut, measure and seal a raw batch | Start another order or remake a questionable batch |
| Blind · Cook | Customer headset, replay, pan identity and contact cues | Control heat, flip and release a cooked batch | Hold for better browning or free the burner for a second ticket |
| Mute · Finish | Numbered plating reference showing arrangement and garnish zones | Portion sides, arrange food and send the plate | Pause plating to warn Cook or finish the waiting order |

Everyone can walk, carry one object, put it down, pass it, point, use the shared bell and return unused ingredients. Only the station owner can change its work. Nobody can wrench a held item away or discard someone else's active batch. Timers keep running when a player steps away. Roles rotate between shifts by unanimous choice.

### Communication rules

- **Cook** hears Prep and can speak to Finish. The order call plays privately. Repeat plays only to Cook and never restarts the clock. Cook gets a dark view with optional high-contrast orientation and interaction labels. No world view or visual doneness meter.
- **Prep** can speak. Game sound and incoming voice are off. Every service alert has a visible counterpart. Prep can see hands, marks and food, but gets no customer transcript.
- **Finish** sees and hears the kitchen. Outgoing voice is off. Point, nod, shake, sketch on a small shared board, show one or two fingers, or ring the bell by a pan. Sketches stay until erased. Signals express what the player chooses, even when mistaken.
- The public rail shows ticket number, matching shape, elapsed time and current location. It never fills in ingredients, quantities or modifications. The plating card reveals placement only. Players can ask for repeats or corrections. No validated relay, automatic translation or automatic dish matching.
- Provide an in-game practice panel for cue replay, independent volume and optional vibration. If voice input is unavailable, Prep or Cook can manually compose short messages delivered through their usual outgoing channels, with speech playback for Cook. Never copy the private order into those messages. External voice chat remains a house-rule issue.

## 3. Kitchen and controls

Prep stands on the left near storage. Cook stands at the middle of the back wall. Finish stands on the right beside the window. A short central counter connects them. Sightlines across the counter stay open. Keep the floor around Cook clear and disable player body blocking. No required blind traversal across the room.

Cook faces two fixed pans. Each has a raw input slot, a cooked output slot and a bell. The left pan always uses one low knock, the right two high knocks. A tap identifies the focused pan, ticket and contents, including an empty slot. A held return action reorients Cook at the stove. Pans never trade places. Prep and Finish can reach both sets of slots from the aisle.

| Input on PC | In the room | At a workstation |
|---|---|---|
| W / A / S / V and mouse | Walk and look | Aim tools or change selection |
| E | Take, place or enter | Confirm a step, tap to inspect at the stove |
| Left mouse | Point | Cut, flip or place |
| Right mouse | Open gestures | Undo an uncommitted placement or leave station focus |
| Q | Cycle active tickets | Select ticket for a new batch or plate, replay selected call with R as Cook |
| 1 / 2 | Show quantity as Finish | Select left or right pan as Cook |
| A / V at stove | — | Lower or raise heat |
| Space at stove | — | Release to the output tray |
| Hold F as Cook | Return to stove | Recenter on selected pan |

Use a close view of the actual station while working. Teammates remain visible to sighted players. Provide remapping, toggle alternatives to holds, shape plus number labels and a mono mix with distinct rhythms. Test all essential cooking decisions without stereo or vibration.

## 4. First menu and station rules

Start with **Tapsilog** (beef tapa, garlic rice and egg) and **Tocilog** (tocino, garlic rice and egg). The customer chooses the main, one or two scoops of rice, and a soft or firm egg. The plating card independently specifies which side gets the rice and where to place the egg. Eight spoken combinations keep the recipe familiar while changing the request. These are game timings, not culinary instructions.

### Prep

Select a numbered tray and a main from two labeled bins. Slice across three guides, then hold to fill a portion and release at the target. Tapa targets 100 game units, tocino 120. Add the egg to the tray. Seal it and place it into either free input. Cook hears the actual main and ticket. A wrong main stays wrong until someone deliberately replaces it. Raw trays can be reopened by Prep before heating.

### Cook

Each pan holds one batch. Each batch has a main and an egg cup operated together. Heat starts off. Low, medium and high advance the game clock at 0.5, 1 and 1.5 cooking units per second. Off pauses progress. Flip once, then release the batch. Food continues to brown past the ideal point. A full output slot blocks release with a distinct clunk, so the player can turn off the heat and call for collection.

| Main | Flip target | Soft release | Firm release |
|---|---:|---:|---:|
| Tapa | 6 | 12 | 15 |
| Tocino | 8 | 16 | 19 |

All thresholds use cumulative cooking units. A rising sizzle leads to a double pop at flip, a short chime at soft and a longer chime at firm. Burning begins three units after firm. Only another player can sound a warning. Inspect reads heat and flip status without disclosing doneness. In one-pan practice the partner watches the screen and uses J for a crackle or K for a low buzz. Either signal can be early, late or absent.

### Finish

Choose a numbered plate. Scoop rice while the batch cooks. Pick up the cooked tray, place the main and egg, position rice and adjust the arrangement. A wrong tray can be moved back to the counter before serving. The window confirms the selected ticket number only. Sending is final. A plate requires a cooked main from a sealed batch. Missing sides lose points. No raw submission.

## 5. Play one order

Ticket 3 asks for Tocilog, two rice, firm egg. Cook calls it aloud. Finish points at the tocino bin, shows two fingers and sketches a solid egg. Prep says “Tocino, firm?” and waits for a nod. Prep portions the pork and loads the right pan. Cook hears two high knocks and the tray identity. Finish places two scoops on the left as shown on the card.

At eight units Cook flips. The left pan chimes for another order. Finish sees the right pan browning and rings its bell. Cook checks the pan, remembers the firm request and waits for the longer chime. Finish takes the tray, sets the egg in its marked zone and serves. The reveal shows the actual plate, customer request, biggest deduction and payment. A team that caught a mix-up sees the saved meal.

## 6. Service and recovery

Practice has one untimed ticket, one pan, repeatable cue demonstrations and free retries. In service the first call arrives at opening. The second arrives when the first batch is sealed or after 30 seconds, whichever comes first. After that, fill a free slot after 10 seconds. Cap the rail at two customers. Queue private calls so they never overlap. Stove cues take priority over headset playback, which resumes after the cue.

At 240 seconds stop arrivals. At 300 seconds close the window. An order expires after 120 seconds or at closing. Show the earlier deadline from arrival. Expired tickets pay zero and count toward the shift average. Clear their reserved plates. Finished batches can still be used for another open order. A station owner can discard their own failed batch after confirmation. Remakes cost time only.

An accepted handoff moves exactly one object. If two people grab it at once, only one gets it. A disputed release uses the cooking time at the accepted input, independent of the animation. A ticket can pay once. Pause the entire shift on disconnect for up to 60 seconds. Restore the returning player’s station and items or end as an unranked practice run.

## 7. Customer score and shift result

All five component scores run from 0 to 100. Clamp each subscore to this range. Round the weighted total once to the nearest integer, halves up. Judge cooking against the actual main and requested egg. Judge the main choice separately.

| Component | Weight | Calculation |
|---|---:|---|
| Order | 20% | 60 for the right main, 40 for the exact rice count |
| Prep | 20% | Average of cut and portion scores. Cut starts at 100 and loses 5 per percentage point of mean absolute guide error relative to board width. Portion starts at 100 and loses 2 per percent off target. |
| Cooking | 25% | Average of flip and release scores. Each starts at 100 and loses 20 per cooking unit early or late. A missed flip scores zero for that action. A missing egg scores zero for release. |
| Presentation | 25% | 40 for rice on the correct half, 40 for egg center in the target zone, 20 for main in the center zone. Missing items earn zero for their zone. |
| Waiting | 10% | 100 through 60 seconds, then falls linearly to zero at 120 seconds |

Base meal price is ₱100 and base tip is ₱20 in the prototype. Multiply the tip by 2 at 100, 1.5 at 90–99, 1.25 at 80–89, 1 at 70–79, 0.5 at 60–69 and 0 at 40–59. Below 40 refund the meal for zero net earnings. No separate fines. A perfect plate pays ₱140.

**Worked result.** Correct order, perfect prep, flip one unit late, release two units late, perfect placement and 90 seconds elapsed give 100, 100, 70, 100 and 50. Weighted total 87.5 rounds to 88. Payment is ₱125.

Clear the first shift with at least four paid plates and an average of 75 across all admitted customers. Show earnings, best plate, largest recoverable mistake and each station’s accuracy. Never rank teammates against one another. Later restaurants can add sauces, multi-stage dishes and banquet portions once the breakfast loop holds up.

## 8. What to prove before expanding

These are proposed test thresholds. See the roadmap for prototype evidence and outstanding human trials. Keep the shared kitchen, three exclusive stations and imperfect communication fixed for the first trial. Treat timings, weights, menu size and shift targets as tuning values.

1. **Audio first.** Test ten randomized single-pan calls per player after practice. Aim for eight correct egg finishes within two cooking units and eight flips within two units without visual help. Repeat in mono, then with two active pans and speech. Record wrong-pan actions separately from timing misses. If identification fails, change cue spacing and timbre before adding time.
2. **One complete plate.** Try each role alone with the full recipe revealed. No role should earn a sale. Then have a trio complete a ticket, deliberately send the wrong main to the stove and recover before service. Confirm the game never silently fixes the mistake.
3. **Three shifts.** Run at least three trios, rotate roles each shift and log time spent with no useful action, blocked handoffs, remakes and expiries. Flag any role with more than 20% forced idle time or repeated waits longer than 15 seconds. Ask each player privately which role they would choose again and what decision saved a plate.
4. **Stress and fairness.** Check simultaneous grabs, a full output slot, overlapping alarms, reconnect during a flip, duplicate submission and a ticket expiring at the window. All clients must agree on tray ownership, scores and payout. Check that accessibility cues never disclose the answer to a private request.

**Decision after testing.** If Cook can identify cues but spends most of the shift waiting, shorten prep or allow earlier parallel batches. If Finish dictates every move, test giving Prep a private per-order preparation variant. If a role repeatedly feels like a relay, revise its cooking decision before adding another dish. Expand only after every role produces a memorable choice and crews voluntarily request another round.
