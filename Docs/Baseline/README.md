# Phase 3.1 | Current game baseline

[Roadmap](../Completion-Roadmap.md) · [Prior verification](../Multiplayer-Verification.md) · [Design experiments](../Service-Design.md)

The reference is the working tree based on `f5c12f3`, including the local Phase 1.4–2 work, in Unity 6000.3.19f1 with URP 17.3.0. The base commit alone does not reproduce these results. This is the control for the next design experiments. No new artwork, service rules, prices or scene edits belong in it.

## Two complete Level 1 trials

The [service timeline](Service.tsv) contains host observations in seconds from the start of each day. Each trial used three independent Windows players from the same development build, the same roles and the same guest sequence. Both ran for 180 seconds without teleporting players, injecting plates, changing stock or forcing the clock. Sampling was approximately every 0.1 seconds. Dashes indicate observations that did not occur within the measured interval or were inapplicable.

| Day one | Visible, 960 × 540 | Background control |
|---|---:|---:|
| Scheduled opportunities | 11 | 11 |
| Guests admitted / blocked by full tables | 6 / 5 | 11 / 0 |
| Orders taken / paid | 6 / 0 | 11 / 10 |
| Score on all clients | $0 | $335 |
| Ground meat remaining | 8 | 4 |
| Remaining days | 2 | 2 |

**Spawn finding.** The visible Chef was near (0.23, 1.00, 0.00) at 1.34 seconds. The background Chef was near (−0.20, 1.00, 5.50). The Unity Editor confirmed the scene spawn at (0, 0, 5.50) and a solid divider centered at (−1.68, 0.45, 2.00) with half-width 4.5. The visible Chef's scripted route pressed against the divider, and no ingredient was collected. The first three customers timed out. The scheduler skipped 60, 75, 90, 150 and 165 seconds. This shows a wrong-side start and a limitation of the scripted path. It does not establish that a human could never walk around it. The control waited an extra five seconds in the lobby and used no graphics. Neither factor is a proven cause. Check scene-load ordering, player positions on host and peers, and simultaneous role claims before tuning difficulty.

**Control finding.** Correctly positioned players completed ten deliveries with a median of 11.17 seconds from acceptance to Eating, spanning 10.67–11.44 seconds. The VIP accounted for $120 of $335. The final guest arrived at 164.98, ordered at 170.08 and became ready to receive food at 179.63. All clients closed with the Waiter holding Plated Tocino. That guest had about 0.37 seconds of seated service time available. Compare an earlier last call before raising the quota. The first day-two order paid at 31.25 seconds, bringing the shared score to $350. The earlier day-two stall did not recur on that delivery.

**Capture coverage.** The full visible trial yielded 35 matched sets, or 105 PNGs. Requested shift times matched across clients to the logged hundredth of a second. The local viewer and ZIP are in `LocalArchive~/Baseline`. Each role reported 367 distinct renderer signatures in that shift and 375 in the working control. Roles have different visibility masks despite sharing objects. These runs establish technical observations only. The automated scores cannot stand in for human balance, preference or cue comprehension.

The Unity CLI development build and 15 editor harness checks passed. The Unity Editor separately confirmed menu sizes, Level 1 configuration and the return to a clean MainMenu. No exceptions were found in the final two sets of player logs. Earlier failures remain documented below.

## Gameplay configuration

| Restaurant | Days × seconds | Quota | Dining tables + passes | Finite crates + plates | Hobs | Menu |
|---|---|---:|---|---|---:|---|
| Cozy Diner | 3 × 180 | $400 | 3 + 1 | 3 + 1 | 4 | Tapa, Lumpia, Tocino |
| Modern Bistro | 3 × 180 | $750 | 4 + 1 | 7 + 1 | 2 | Adds Adobo and Pancit |
| Grand Banquet | 3 × 180 | $1,100 | 5 + 1 | 9 + 1 | 4 | Adds Sinigang |

[Station coordinates and stock](Stations.tsv) include the window, seat tables, pass, customer and role spawns, ingredient supply, hobs, cutting board, pot and restock in each level. Each finite crate starts with eight units on day one, plates are unlimited and restocking costs $20. Later shifts can have a shortage. Coordinates use Unity world axes. A station's origin can differ from the hand or interaction point.

| Dish | First level | Base sale | Available preparation route | Recipe data, cook / burn seconds | Station, cook / burn seconds |
|---|---:|---:|---|---|---|
| Lumpia | 1 | $15 | Ground meat → hob | 4 / 4 | 5 / 5 |
| Beef Tapa | 1 | $40 | Beef strips → hob | 5 / 5 | 5 / 5 |
| Tocino | 1 | $25 | Pork slices → hob | 5 / 5 | 5 / 5 |
| Chicken Adobo | 2 | $50 | Chicken + garlic → pot | 6 / 5 | 6 / 8 |
| Pancit | 2 | $35 | Noodles + carrot → pot | 5 / 4 | 6 / 8 |
| Pork Sinigang | 3 | $60 | Pork chunks + tomato → pot | 7 / 5 | 6 / 8 |

All routes require a correct plated dish for service. The [recipe cards](../../Assets/Resources/Recipes) differ from the [hob](../../Assets/Scripts/Mechanics/Hob.cs) and [pot](../../Assets/Scripts/Mechanics/CookingPot.cs) timers for four dishes. The board takes the item's chop count, default three. The pot matches substrings and can accept raw vegetables. The Sinigang check looks for “pork” and “tomato” without distinguishing cuts. These are code and supply checks. They don't prove every interaction is physically reachable in multiplayer.

[Arrivals](../../Assets/Scripts/Mechanics/CustomerManager.cs) are attempted at 15-second intervals, beginning after 15 seconds. An occupied window or no available table loses that attempt. There are 11 attempts strictly before closing. The [customer](../../Assets/Scripts/Mechanics/Customer.cs) order display takes eight seconds before seating. Seated patience is 65 seconds for regulars, 75 for VIPs and 38 for changing guests. The production mix is 60%, 15% and 25% respectively. VIPs prefer dishes worth at least $35 and pay triple. Changing guests switch halfway through patience and pay an extra $20 or cost $30 on timeout.

## Visual reference

| Waiter | Chef | Manager |
|---|---|---|
| [![Waiter at order time](Waiter.png)](Waiter.png) | [![Chef at order time](Chef.png)](Chef.png) | [![Manager at order time](Manager.png)](Manager.png) |

The first guest's order, 20.06 seconds into the 1280 × 720 visual trial. These are direct Unity game frames from three clients, synchronized by countdown to the same hundredth at request time. The clients reported different local Fusion ticks. Treat them as comparable moments rather than identical simulation frames. The Waiter can see the order bubble and gold ring. The Chef sees the light and three-color legend. The Manager sees a wider, rotated room and a collapsed dispatch tab. The small order text, bright highlights over the kitchen and unused foreground below the Manager's room are visual design targets to compare at the same resolution.

| Scene | Mesh renderers | Skinned renderers | UI graphics | Built-in mesh references | Mesh triangles |
|---|---:|---:|---:|---:|---:|
| MainMenu | 0 | 0 | 49 | 0 | 0 |
| Lobby | 239 | 73 | 40 | 0 | 39,519 |
| Level 1 | 272 | 0 | 142 | 20 | 49,629 |
| Level 2 | 287 | 0 | 185 | 31 | 46,093 |
| Level 3 | 403 | 0 | 210 | 152 | 57,677 |

The editor scan includes inactive variants and repeated placements. It counts mesh triangles at authoring time. It excludes later spawns and runtime UI construction. These numbers cannot be used as frame cost, unique assets, active draw calls or an optimization budget. A separate player prefab contains 73 skinned renderers across three roles, and a customer prefab contains 46 across its variants. Inspect visible pieces in motion before deciding what to combine.

- [Visual counts](VisualCounts.tsv) covers scenes and project prefabs. [Usage](VisualUsage.tsv) groups 273 referenced sources by context. There were 2,319 renderer, UI and animator entries. Runtime-only graphics, package effects and other asset pack prefabs need separate observation when triggered.
- [Duplicate UI references](UIPairs.tsv) records 21 exact file pairs. Import metadata matched apart from GUIDs. Nineteen Sprite copies and five Resources copies appear in scene dependency sets. Ten Resources paths appear literally in gameplay scripts. These sets overlap. Constructed paths can escape a literal scan. Keep both folders pending reference migration and packaged testing.
- Run **SenseAndServe → Export Baseline Inventory** with one clean saved scene in Edit Mode. The full per-object paths, materials, components, layer IDs, station positions and serialized dependencies are written under `LocalArchive~/Baseline`. Preview scenes close without saving. No original art or credentials are needed in this report.
- [Dependencies](Dependencies.tsv) covers 200 visual and prefab candidates. [Runtime construction](RuntimeUI.tsv) flags 96 source sites to review, including dynamic UI and sprite loads. These are candidates, not evidence each one appeared. Each role's controller references idle and walk motions. The project customer prefab exposes no Animator. Confirm action poses, short-lived effects and Level 2–3 runtime variants separately in the art pass.
- From the project root, run `node Docs/Baseline/Summarize.cjs` to create comparison tables in `LocalArchive~/Baseline/summary`. Compare those with the six inventory TSVs here. Keep the original files frozen when evaluating changes.

## Repeatable automated trial

Build the [development player](../Multiplayer-Verification.md) into a fresh directory. Use three independent instances with `-crewProbe N -crewBaseline -noaudio`, with N equal to 1, 2 and 3. The visible automated mode disables Vivox. Give each process a separate log. Use the existing file commands to host on 3, join from 1 and 2, claim Blind, Deaf and Mute respectively, then start on 3. Keep the Manager as host. The driver uses the Level 1 layout. End service normally, leave on 3, then quit each process. For graphics-free regression runs only, add `-batchmode -nographics`.

The first five admitted guests are regulars requesting Lumpia, Beef Tapa, Tocino, Lumpia and Tocino. The sixth is a VIP requesting Beef Tapa, then the list repeats. A blocked attempt does not advance the list. This exercise deliberately excludes changing orders. The first day's supply, 15-second scheduler, customer navigation, assignment, timers and payout checks use the game code. Visual customer choice and network timing can vary.

The automated players inject motion through the avatar input and directly select interaction targets subject to host checks. They use knowledge of the sequence and game state. They do not exercise keyboard targeting, hearing, role comprehension, ordinary player reaction times or the full dispatch interface. Do not use these scores to set quotas.

Each process writes a local trace in `Checks/N/trace.tsv` and requests a game frame every five seconds from 5 through 175. Compare the three logs with `node Docs/Baseline/CompareShift.cjs "<build folder>/Checks"`. Use a fresh folder per run. Count matched times and inspect frame contents separately because a hidden window can save a blank PNG. The renderer list records enabled components found at samples, including layers hidden from the camera. Short-lived effects can fall between samples.

### Discarded attempts

The first hidden-window trial saved black frames and stalled before the Chef's first interaction. Fusion logged a scene-manager assertion on player departure. The first visible trial produced 19 matched sets through 95 seconds before the Waiter dropped out. Fusion logged two tick acknowledgment assertions on that client. The cause of the disconnect is unconfirmed. Retest departures under load separately.

The visible trial also exposed a driver mistake. Its Chef sent an empty plate to the pass because the existing plate helper includes empty plates. Its Waiter attempted to cross a solid divider. The corrected driver checks for food and uses the eastern opening. Retain the early captures for visual reference only. One valid timing observation from the Chef's trace was ground meat on the hob at 21.55 seconds, cooked Lumpia at 26.53 and ash at 31.48, consistent with the station's two five-second timers.

## Human comparison

Use a private, consented trio. In a Windows development player each person who opts in launches with `-recordBaseline`. This writes game frames and state logs under the player's local persistent data folder in `Baselines`. Files contain no audio track. Normal voice communication is still available for this manual run. Use the flags only with agreement from everyone. Keep captures local and inspect them for identifiers before sharing. For a matched guest sequence the host also supplies `-fixedGuests`. Omit that flag for ordinary random service.

Use a fresh session for each first-day comparison. Compare an unfamiliar trio and a returning trio on identical day-one arrivals. Assign each person one role across matched rounds, then rotate. Record the roster with anonymous codes. Video-call recordings, voice and invite codes are unnecessary.

| Measure | Collection rule |
|---|---|
| Blocked arrivals | Count skipped scheduler attempts by window or table. Do not infer continuous blocked time from these counts. |
| Missed calls | Observer marks a call the recipient reports missing or that must be repeated, with the shift time and intended target. Confirm after service. |
| Idle time | For each job mark start and end of periods with no useful task. Separate deliberate waiting, planning, navigation difficulty and disconnection. |
| Mistake and recovery | Describe the first visible error, time until the next correct action, plate disposition, score change and whether the crew could explain it. Include the first day-two delivery. |
| Preference | Ask each person privately which role they would choose again, which decision mattered and when they felt stuck. Record the answers separately from automated timings. |

Phase 2 confirmed human completion. No timestamped new-versus-returning human comparison can be inferred from that sign-off.
