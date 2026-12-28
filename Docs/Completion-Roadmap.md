# Sense and Serve — roadmap to a three-player release

**Current milestone — Phase 3.** The first 3.2d crew appeared to enjoy the game and flagged inconsistent gameplay UI. The 3.3 crew accepted the prototype direction for testing and reported missing kitchen signals and unclear food stages. The 3.3a retest accepted food stages. The 3.3b crew reported no major issues. Phase 3.4A exposed a window bottleneck. The 3.4A.1 crew found independent arrivals more natural and enjoyable. The test map survey and [six floor studies](Restaurant-Plans.html) are complete through 3.4G.1a. Next build both alternatives per restaurant in 3.4G.2. The next human trial combines 3.4B–G after the release layouts are playable. The present maps are test environments. Approve release layouts in 3.4G. Phase 2 passed the human and network checks. The [original audit](Gameplay-Audit.md) is a historical baseline.

[Gameplay research and proposed rules](Service-Design.md) · [Art direction and production guide](Art-Direction.md) · [Multiplayer verification](Multiplayer-Verification.md)

The proposed release scope is the existing three restaurants and six recipes on Windows, with three cooperating players and a private way to join. Confirm additional platforms, public matchmaking and campaign saves separately. Each milestone ends with a playable check. Priorities reflect impact and dependencies, not estimates of development time.

## Core design principle

[**Easy to understand, difficult to coordinate, satisfying to master.**](Service-Design.md#core-design-principle) Keep controls simple as decisions become more demanding. At every gameplay review, record effort, enjoyment and clarity separately for each role. Preserve pressure that rewards teamwork. Fix confusing cues, awkward inputs and blocked recovery before tuning the challenge down.

## Milestone-based human playtesting

Run automated Unity Editor and multiplayer checks after each implementation. Record the results and carry forward unanswered human questions. Earlier open crew checks feed the relevant milestone below. They do not require separate sessions or block the intervening subphases.

| When | Human session | Decision |
|---|---|---|
| After 3.4G | Combined gameplay and layout trial across 3.4B–G. Include unresolved 3.2 handoff and navigation questions. | Assess order changes, tips, restaurant events, between-day choices and role workload together. Approve routes and coordination challenges before balance and final art. |
| 3.5 | Full nine-day campaign with fresh and returning crews. | Check quota feasibility, optional earnings, pacing, recovery and difficulty across restaurants. |
| Phase 4 | Pre-release trial with 3.6 visuals, training and accessibility options. | Verify independent onboarding, readability, navigation, alternate cues and recovery with the finished presentation. |
| Phase 5 | Final acceptance on a packaged release candidate. | Confirm the end-to-end campaign, reconnect and replay experience on the intended machines. |

Use free play first, then targeted scenarios for missing evidence. Treat the [3.4B guide](Playtests/3.4B/Host.txt) as optional comparison material. Keep old builds isolated from milestone builds. Never count an automated pass as human feedback.

## 1 · P0 — Make a shift reliable

| Order | Work | Acceptance test |
|---|---|---|
| 1.1 | **Guard voice readiness (A1).** Separate initializing, joining, joined, leaving and failed states. Await join before setting success, check actual channel membership, bound retries and cancel stale work on leave. Apply role audio settings again on successful join. | Start without voice, delay initialization, fail one join and retry. No repeated errors, no stale channel, no stuck UI. Leaving during initialization cannot join later. |
| 1.2 | **Protect the service rules (A5, A6).** Validate occupied table, waiting state, plated state and exact recipe identity together. Consume and pay once. Add networked bins with interaction targets to each kitchen. | Correct plated Lumpia pays $15 once. Unplated, wrong, burnt, early, empty and duplicate deliveries pay $0 and remain recoverable. Discard ash, keep a clean plate and resume service. Repeat for every recipe. |
| 1.3 | **Own the shift lifecycle (A3, A4).** Make the host publish a phase and shift number. Stop accepting actions, spawns, cooking and customer changes at the deadline. Cancel old routines, reset station state and start exactly one new shift. | End a shift with an occupied table, pending order, held plate, half-chopped item, loaded pot and hot hob. Wait 30 seconds on results. Nothing advances. Next day has a fresh 180 seconds, clean stations, no stale designations and only intended money and stock carryover. Two simultaneous clicks advance once. |
| 1.4 | **Make roles authoritative (A2).** Keep one roster for the session, confirm changes only after acknowledgment, cap the crew at three and gate start on three unique connected owners. On lobby return, either retain all claims or clear both claims and avatars together. | Two players race for Chef. Exactly one wins and the other can retry. Solo and two-person starts fail in production. A fourth client receives a clear explanation. Re-enter the lobby without duplicate players. Keep a separate development-only offline test route. |
| 1.5 | **Validate remote actions.** Map the sender to its player on the host. Validate transitions, interaction range, station state and role-specific commands. Decide which ordinary tasks teammates can share before imposing role locks. | A late, duplicate or out-of-range command changes nothing. Only the host advances or exits a shift. Two players attempting the last item produce exactly one pickup. |

### Phase 1.5 playtest rules

**Historical rules for Phase 1.5.** The [Phase 3.2 prototype](Baseline/Overlapping-Orders.md) now reserves multiplayer window acceptance and manual order relay for the Waiter. Compare shared and dedicated order taking during the role playtest.

Under the earlier rules, all teammates could take orders, pick up ingredients, prep, cook, plate, serve, discard food and buy supplies within interaction range. The Mute Manager could designate dishes, ping dispatch targets, send kitchen signals and trigger emotes. Only the host could advance the day, load the next restaurant or return the crew to the lobby.

The host rejects kitchen requests older than one second, requests from a different shift or restaurant, and repeats of a processed request. Physical interactions must still be in reach and match the expected item and station state. Check the one-second threshold under latency before release.

Run **SenseAndServe → Verify Service Rules (Play Mode)** from a fresh MainMenu Play session to exercise [remote action checks](../Assets/Editor/RemoteActionChecks.cs) in all three kitchens. The offline last-item test switches one Fusion player ID between two avatars. Repeat with two independent clients in Phase 2 to check replication and timing.

## 2 · P0 — Prove the multiplayer loop

**Phase 2 complete.** Independent Windows players completed the network checks, a full-length quota failure and a shortened quota victory with prepared dishes. The project owner confirmed that the human gameplay and voice checks passed. See the [private kitchen instructions and test results](Multiplayer-Verification.md).

Use a private session identifier for both Fusion and Vivox. Give Host and Join distinct behavior, remove the fixed room and region assumptions, and provide retry, cancel and leave states. Close the room once play starts unless reconnect is supported. Define a minimum failure policy. A safe initial choice is an explained return to the lobby for a missing role and an explained return to the menu if the host leaves. Seamless host migration can wait.

Run three independent clients using the same build. Record client, role, host, session, shift number, expected outcome and actual result without recording voice or credentials.

| Trial | Action | Pass condition |
|---|---|---|
| Role rotation | Run three shifts, rotating host between Waiter, Chef and Manager. | Each machine controls one avatar. Role-specific views, controls and audio survive loading. Lobby audio restrictions reset. |
| Blind Waiter | Receive order, pass and table pings. Follow them to deliver the requested dish. | Intended cues are visible or audible to the waiter. The normal room and manager-only order UI stay hidden. No outside directions are needed. |
| Deaf Chef | Cook from a manager signal, respond to an order change and plate a dish with audio unavailable. | The chef distinguishes all six dishes and burn states visually. Verify the design's intended boundary between muted voice and game audio. |
| Mute Manager | Designate two tables, clear one, change the other, ping the pass and send an emote. | No microphone transmission during gameplay. Each recipient sees only the intended cue. One table's update never changes the other. |
| Isolation and failure | Run two distinct room IDs. Exercise invalid code, full room, delayed voice, client departure, host departure and immediate rejoin. | No cross-room speech or game state, stranded loading screens, duplicate runners, orphaned avatars or stale voice membership. |
| Timing | Repeat one delivery at shift expiry and one simultaneous pickup under added latency. | All three clients agree on score, stock, held item, table state and remaining days. Each transaction resolves once. |

**Exit gate:** complete a three-day Level 1 run from the real menu with all three roles, then fail a quota deliberately and start a clean session. Keep the host and client logs for every failure.

## 3 · P1 — Redesign service and establish the visual identity

The following are experiments. Keep the current build available for comparison. Preserve the three roles, private multiplayer, host validation, physical kitchen, Filipino menu and three-day structure. Use the [service design](Service-Design.md) for the proposed rules and test protocol.

**How to use the gameplay checklist.** A checked prototype has technical evidence. Human acceptance is tracked separately. For each experiment, record the build, comparison, result and a decision to keep, revise or drop it. Link that record here before closing the experiment. A rejected idea can be closed with a reason.

**Keep throughout Phase 3.** Preserve the Blind Waiter's dark view and vibration layer, the Deaf Chef's hands-on cooking and muted incoming voice, and the Mute Manager's overview and disabled microphone. Keep real ingredients, heat, plating, a physical pass, assigned seats, shared money and three-day runs. Change what needs attention while keeping landmarks and travel distances stable. Give every job information worth sharing and decisions that can change someone else's plan.

### 3.1 · Measure the current game

See the [baseline report, frames and data](Baseline/README.md). The visible and background trials differed at spawn. Use the working run for technical service timings and the visible run for diagnosing the wrong-side start.

- [x] Capture three synchronized role views across a full-length scripted Level 1 shift without voice or invite codes. Record blocked arrivals and repeat the first delivery after a shift change.
- [x] Record layouts, station timers, available recipe routes, starting stock and menu prices. Implement a repeatable guest sequence and verify all three starter dishes in a real-time network run.
- [x] Inventory five scenes, project prefabs, inherited variants, materials, sprites, animation controllers, UI construction sites and sampled Level 1 runtime renderers. Compare GUIDs, importer settings, scene dependencies and runtime lookups for the 21 identical UI file pairs. Preserve both folders.
- [x] **Reliability follow-up.** Place persistent players through Fusion physics, queue a single lobby return after departures and update Fusion to 2.1.2. [Three-peer checks](Baseline/Spawn-Recovery.md) verified each role on the host and both clients. Keep a rendered, multi-machine check on the playtest list.
- [ ] Compare new and returning human crews with consent on the same first-day sequence. Record missed calls, idle periods, mistakes, recovery times and role preferences. Capture ordinary human service without voice or invites. The earlier human pass did not measure these.
- [ ] Cross-check the remaining runtime-only visuals in Levels 2–3, rare effects and role previews against the [3D production guide](3D-Production.md). Confirm physical preparation routes for the remaining dishes in multiplayer.

#### 3.1a · Set up comparable playtests

- [x] Confirm the [station inventory](Baseline/Stations.tsv) lists four hobs in the Diner, two in the Bistro and four in the Banquet. Measure the effect of that difference in 3.5.
- [ ] Preserve a playable 3.1 reference build. Compare it with the prototype on the same Level 1 layout, three recipes, arrival times, guest mix and supply events. Use three independent players cooking from scratch. Keep staged dishes for technical checks only.
- [ ] Start with a new crew and a returning crew. Alternate which build goes first, keep roles fixed within each comparison, then rotate. Expand the sample before drawing balance conclusions.
- [ ] Use the same observation sheet on both builds. Record events and times without voice, credentials or invite codes. Ask each player privately after each shift which decision changed the outcome, when they waited for a teammate and which job they would choose again.
- [ ] Measure the time from call to posting and from ready to pickup. Count repeated calls, corrections, missed cards, wrong destinations and redirected plates. Track the first sign of a mistake and the time to the next correct action.
- [ ] Record each role's longest stretch without a task, blocked-window seconds, service time by dish, burns and recovery time. Have each player mark peaks and lulls on a 180-second timeline. Use the money and restart measures in 3.5 on both builds.

### 3.2 · Prototype two overlapping orders

- [x] Give the Waiter a focus and repeat control with distinct spatial cues for the window, pass and destination. Preserve the dark view. Include a directional alternative and a manual way to relay a call when voice fails.
- [x] Assign a ticket before seating. Keep the true recipe separate from the Manager's designation. Combine marking and signaling. Give the Chef persistent numbered tickets and optional replies. Make ready and wrong-table outcomes clear to all relevant roles.
- [x] Verify ownership, order revisions, simultaneous dishes, changed orders, table reuse, stale signals and late delivery with three independent players. Keep plating and payout authoritative. See the [controls and regression results](Baseline/Overlapping-Orders.md).
- [ ] Retest with a new crew, reduced motion, no voice and a grayscale display. Verify the Waiter can navigate by ear, check readability and complete the playtest gate below.

#### 3.2a · Complete the role handoff

[Controls, authority audit and three-player results](Baseline/Overlapping-Orders.md)

- [x] Limit the first exercise to two accepted calls. Issue a short number when the Waiter accepts the guest, keep it through the eight-second ordering period and bind a seat only when assigned. Show the Waiter the true request, the carried dish and nearby directions. Default a marked plate to its destination and allow a manual override.
- [x] Test recall after the bubble disappears. The Waiter can reread or replay the selected request, speak it or deliberately send its number and dish. Verify the Manager can request a repeat, including after voice failure. Never forward an answer automatically.
- [x] Show the Manager all tables' patience, marks, pass availability and Chef responses together. Let the Manager prioritize the window, pass or a specific table, change a mark and redirect a plate without moving another player or seeing an autofilled answer.
- [x] Give the Chef a local view of station queues, estimated readiness and remaining supplies. Let them start early, choose the next job, skip a ticket or request stock silently. Keep Next and Out optional. Avoid extra confirmations during prep.
- [x] Test two plates of the same recipe against different tickets. Show which ticket the pass matched, allow reassignment after a correction and keep the actual plated recipe visible to the crew in each role's cues. Verify a correct delivery works without a mark or reply.
- [x] Pair the pass bell with the existing delivery sound and remove exactly one paid slip. Trigger a double knock and “Plate still on table” on rejection. Verify zero payout, pickup and redelivery without recooking.
- [x] Audit host ownership of the ticket number, shift, revision, guest, assigned seat, true recipe, designation and status. Verify pickup and service on the host. Reconstruct role views from current replicated state, using transient events for effects and sound. Check alternate controls and the legacy monitor for leaks of private information.
- [ ] Have the Waiter distinguish the bell, success sound and double knock during live service, including a mid-shift voice failure. The regression used audio-disabled clients.
- [x] Replay delayed actions after a revision, guest departure, teammate disconnect, table reuse and day change. Test stale acknowledgments, duplicate payment, simultaneous pickup and late delivery under latency and again on a fresh shift.

#### 3.2b · Make the Waiter's routes learnable

- [x] Prototype selectable classic and room cues, distance pulses, single-source focus, an optional ambience input, brighter steps near walls, counter refocus (now on **Q**), a directional arc, text and opt-in gamepad vibration. See the [comparison procedure](Baseline/Overlapping-Orders.md).

- [ ] Compare the prototype tones with a counter tap at the window, the existing brass bell at the pass and a ceramic clink at the selected table. Anchor cues to their sources, convey direction and try distance through pulse spacing. Track one destination at a time and cap repeats.
- [x] Verify the optional ambience source dips and restores on focus, and that Level 1 detects the divider and perimeter while leaving open floor clear.
- [ ] Listen for danger and service feedback during a focused cue. Check that a missed cue can be repeated without another Manager ping. Repeat with the final room ambience when available.
- [ ] Try a footstep change near walls and a quick way to reorient toward the counter. Measure wrong turns around the divider before considering a scan. Preserve uncertainty by excluding a global floor plan and automatic steering.
- [ ] Compare the current direction text with a directional arc and symbol, mono-friendly left/right prompts and optional haptics on supported devices. Each alternative should reveal only the same destination information. Carry the successful options into Phase 4.

#### 3.2c · Decide whether the prototype improves cooperation

- [x] Stage a ready Lumpia for table 2, a Tapa guest at the window and a hot pan using the opt-in development host flag `-crewHandoff`.
- [ ] Let the Manager weigh patience against the window, the Waiter choose the route and call a numbered Tapa, and the Chef choose between responding and rescuing a hot pan. Observe real choices without scripting the outcome. Save the guest switch for 3.4B.
- [ ] Check that the Waiter's news changes the Manager's priorities, the Chef can change the plan and the answer affects the Waiter's route. Revise any role consistently described as waiting, copying or following instructions. Watch for one player directing every decision from a shared answer list.
- [ ] Compare lost calls and conversation with 3.1. Keep slips if they reduce confusion while preserving communication. Remove acknowledgments if they become busywork. Cut distracting effects first when players miss essential cues.

**Playtest gate at 3.4G.** A new trio corrects a wrong designation without losing the plate and delivers both overlapping orders to the right tables. Each player can explain a decision that changed a teammate's plan. Repeat without voice and without color, under latency and after a day change. Prefer the simpler version if crews find it clearer and equally exciting.

#### 3.2d · Simplify controls before the 3.2c human trial

- [x] Keep WASD, Space and Esc consistent. Block world actions during pause and dispatch. Use right mouse for Manager emotes outside the monitor.
- [x] Give the Waiter automatic request and plate focus, Q to override, tap E to replay and hold E to relay deliberately. Keep private slips available before seating.
- [x] Give the Chef Q for posted jobs and optional tap/hold E for Next / Out of stock. Announce ready plates automatically.
- [x] Put posting, repeat, priority and both redirects on the Manager's Tab monitor. Preserve floor tools, independent dish choice and server validation.
- [x] Show contextual prompts and hold progress. Offer clickable alternatives and local room cue and vibration options in pause.
- [x] Verify input, role views, shift changes, privacy and overlapping deliveries in the Unity Editor and three standalone players. [Phase 3.2d results](Baseline/Overlapping-Orders.md#phase-32d-verification) cover 22 input checks, 15 preflight checks and 16 multiplayer checks.
- [x] Record the [first 3.2d human session](Baseline/Overlapping-Orders.md#phase-32d-human-playtest). The organizer reported no major gameplay complaints. The players noticed inconsistent UI.
- [ ] Run the remaining 3.2c checks with a fresh trio. Collect individual answers on missed prompts, accidental holds, menu friction and decisions that changed a teammate's plan. Verify wrong-order recovery, silent service and both cue modes. Include the remaining questions in the 3.4G milestone.

### 3.3 · Establish one playable art reference

**Playable candidate · Level 1** — [Open the reference sheet](Reference/index.html) locally or [review the captures and test procedure](Reference/README.md). Keep the simplified controls. Use this reference for pacing tests and keep final art approval separate.

- [x] Bring the gameplay slips, dispatch, floor boards, station flags, route and action prompts, score, clock and pause options into the same palette and type system. Capture all three perspectives on the same shift.
- [x] Give both Chef slips a plate symbol, short name, number and priority mark. Keep the flash secondary to the written order. Provide motion and static flags for heating, ready and burn risk.
- [x] Place the Lumpia study beside three articulated roles, a regular, two other starting dishes, working stations, pass and tables. Record contact dimensions, four clay angles, lighting, carry pose, materials and icon rules.
- [x] Exercise normal service, overlapping orders and an incorrect delivery at 1080p. Check the Waiter mask, plate alignment, pickup, wrong-table retention, recovery and unchanged collision geometry.
- [ ] Have three players identify the next action unprompted. Check both slips under rapid updates, grayscale recognition, quiet station cues, route landmarks, UI overlap and sensory alternatives at their actual resolutions.
- [ ] Review gestures for skill and intent, seating and hand contact in motion, test collision along real routes and profile sustained multiplayer performance. Record failures and corrections, then approve the model, material, light, icon and typography sheet before expanding the set.

**Visual gate.** Follow the [art guide](Art-Direction.md). The crew can distinguish each role, starter dish and cooking state without relying on color. The new view preserves navigation and interaction. Agree on one direction before replacing other rooms.

### 3.3a · Visual and communication corrections

[Playtest report and retest](Reference/README.md#phase-33-crew-playtest) · Direction provisionally accepted for testing. Resolve both reported issues before pressure tests.

- [x] Restore visible Manager signals on the kitchen lights and verify repeated signals, dispatch and delivery to a remote Chef.
- [x] Distinguish raw, cooked, plated and burnt stages for Lumpia, Beef Tapa and Tocino by shape and arrangement. [Compare the stages](Reference/Stages.png).
- [ ] Confirm recognition from the live gameplay camera and in grayscale with the crew. Verify visibility of repeated lights, both tickets and adjacent stove indicators.
- [x] [Crew retest](Reference/README.md#phase-33a-crew-retest) accepted food stages and flagged signal lighting and role recognition.

### 3.3b · Environmental lighting and character identity

- [x] Keep the accepted food stages.
- [x] Replace the surface tint with three visible, dish-marked lamps, localized illumination, emission and a fading pulse. Preserve the written cue and dispatch behavior.
- [x] Differentiate the crew through headwear, accessories, stance, idle gestures and movement while preserving carry poses and sensory restrictions.
- [x] Verify signals across clients, inspect gameplay views and sample rendering performance. [3.3b evidence and retest](Reference/README.md#phase-33b--service-lamps-and-role-recognition) · 20 rendered checks and 17 multiplayer checkpoints passed.
- [x] Complete the [3.3b crew playtest](Reference/README.md#phase-33b-crew-playtest). No major issues were reported.
- [ ] During follow-up sessions, ask players to match the three roles without labels, identify each lit fixture in grayscale and judge how the light falls on the kitchen. Record clipping, distraction and performance before approval.

### 3.4 · Test pressure, recovery and progression

Run A–E in order after ordinary service works. Change one rule at a time and hold the other guest and restaurant events fixed. The numbers below are starting values for comparisons. Use automated feasibility checks during implementation. Reserve human feedback for the combined 3.4G trial and campaign balance for 3.5.

#### 3.4A · Rhythm and last call

[Trial guide, timing basis and measurements](Baseline/Rhythm.md) · Level 1 only. The original comparison runs shared a 180-second clock, nine opportunities and the existing quotas.

- [x] Implement the steady comparison (8 to 142 seconds at 16.75-second intervals) and the two rushes (8, 28, 48, 60, 72, 98, 118, 130 and 142 seconds). Compare with the same guests before considering adaptive pacing.
- [x] Compare skipped arrivals with one deferred guest under identical capacity blocks. Count blocked seconds and lost opportunities. Require a free window, available seat and ticket capacity. Expire any reservation at the cutoff.
- [x] Announce last call at 0:38 and close admissions at 0:30 using the measured service budget. Verify the final deferred guest can still be served and the next day starts empty. The [baseline](Baseline/README.md) left about 0.37 seconds after seating.
- [x] [Crew feedback](Baseline/Rhythm.md#phase-34a-crew-playtest) identified that an unattended order prevents a visible rush. No preference between the fixed schedules was established.

#### 3.4A.1 · Natural customer flow and waiting queues

[Natural flow and crew retest](Baseline/Rhythm.md#natural-flow) · Level 1 only. Eleven opportunities, four counter spots and 42 seconds of waiting patience are provisional tuning values.

- [x] Vary arrivals within two rushes and a lull. Decouple entry from order taking. Show a bounded physical line that advances in order.
- [x] Add visible waiting behavior, patience and abandonment. Keep the two-ticket limit, 180-second shift and last-call cutoff.
- [x] Verify blocked-window pressure, route clearance, synchronized advancement, expiry, capacity and day reset.
- [x] [Crew retest](Baseline/Rhythm.md#phase-34a1-crew-result) found the rush more natural and enjoyable. Keep the independent arrivals.
- [x] Start patience at the first reached spot. Verify approach, promotion and expiry automatically.

#### 3.4B · Guest choice and plate redirection

[Rules, comparison procedure and feedback questions](Baseline/Guest-Choice.md)

- [x] Compare the forced mid-patience change with a single request before plating. Let the Manager keep the original or accept a new dish for a visible shared bonus. Silence keeps the original. On acceptance, renew enough patience to finish, revise the ticket and prevent a double penalty.
- [x] Revisit the 3.2c situation with a guest asking to switch from Tapa to Lumpia. Let the Chef signal a late batch, the Waiter estimate travel and the Manager decide whether to redirect the ready plate. Keep the food usable either way.
- [ ] At 3.4G, compare with a crew in paired shifts and free play. Check crews sometimes accept and sometimes decline, can explain their choice and can reuse food already made. Reward an optional success with a shared tip. Avoid a generic combo meter.

- [ ] At 3.4G, collect [Waiter](Playtests/3.4B/Waiter.txt), [Chef](Playtests/3.4B/Chef.txt) and [Manager](Playtests/3.4B/Manager.txt) responses independently. Identify one choice that changed the plan and any time lost to unclear information. Separate rehearsed actions from voluntary decisions.

#### 3.4C · Earned tips

[Reservation rules, verification and quota sensitivity](Baseline/Earned-Tips.md)

- [ ] At 3.4G, observe when a crew willingly gives up a tip to protect another order. Check that everyone understands what remains payable.

- [x] Replace random triple-pay VIPs with one announced reservation for the third admission each day. Deliver within 30 seconds of seating for a $20 team tip. Preserve base pay after expiry.
- [x] Compare matched deliveries across guest draws. On-time Tapa paid $60 in both runs and late Tapa paid $40. Duplicate delivery paid nothing extra.
- [ ] At 3.5, verify that missed tips leave a viable campaign in all three restaurants.

#### 3.4D · Restaurant events and stock management

The [original shortage trial](Baseline/Shortages.md) is retired. A crew with cash could pay away the scripted setback immediately. Give crews a reason to anticipate demand, communicate and rearrange work.

- [x] **3.4D.1 · Ordinary stock.** Remove forced shortages, forecasts and free emergency portions. Keep real consumption, waste, returns, carryover and the $20 box. Verify empty and partial crates, insufficient cash and purchase across clients. See [verification and financial risk](Baseline/Stock.md).
- [x] **3.4D.2 · Daily event framework.** The host announces one shared event before service, including its effect and duration. Day 1 stays normal, Day 2 introduces moderate pressure and Day 3 raises it. Vary eligible events between runs without repeating within a restaurant. Support fixed test sequences and a normal fallback. [Rules and verification](Baseline/Events.md).
- [x] **3.4D.3 · Dish of the Day.** Choose a stocked recipe, show crate coverage and cap consecutive featured standard orders at two. [Compare demand, variety, advance prep waste and sales](Baseline/Dish-of-the-Day.md) across all three menus. At 3.4G ask if crews changed prep or restock decisions and if Banquet retained enough variety.
- [x] **3.4D.4 · Lunch Break Crowd.** [Schedule and verification](Baseline/Lunch.md). Five or six irregular opportunities, 37s or 34s of standard queue patience from first arrival and at least 25s without new admissions. Verified full lines with two open tickets, last call and service resumption. Check pace and clarity at 3.4G.
- [x] **3.4D.5 · Supplier delays and equipment faults.** [Rules and verification](Baseline/Maintenance.md). Delay $20 restocks by 10s or 15s. Return unclaimed payments before quota evaluation. On a separate day, keep Hob 1 offline for 40s or 60s with a confirmed $15 immediate repair. Keep another hob and the pot available. Revisit timing and fees with crew data.
- [x] **3.4D.6 · Fairness and multiplayer.** [Verification and limitations](Baseline/Event-Fairness.md). Checked all 28 featured menu and day combinations, single-event timing, role cues, concurrent purchases, teammate pickup, lobby recovery, guest choices, tips and day transitions. At 3.4G ask how each role adapted and whether the crew could anticipate the cost.

| Restaurant (all three days) | Eligible pool after Day 1 |
| --- | --- |
| Diner / Carinderia | Dish of the Day, Lunch Break Crowd |
| Bistro and Banquet | Both Diner events, supplier delay, equipment fault |

All four events are implemented. Diner keeps its two guest events. Only standard guests receive the featured draw or shorter lunch budget. A delay needs a working terminal and a fault needs a spare hob. The host skips unavailable events.

Defer price changes until balance data warrants them. Revisit large catering orders for Banquet and rain-related takeaway demand after the core pool works. An [exhausted kitchen at $19](Baseline/Stock.md) cannot earn its way back. At 3.5 measure how often crews lose every affordable route to a sale, including through missing shared ingredients. Consider limited supplier credit only if ordinary play reproduces the problem.

#### 3.4E · One between-day choice

- [ ] At 3.4G ask what the crew expects to do differently tomorrow. Record time spent choosing, skips and whether the plan changed.

- [x] [Optional between-day prototype and verification](Baseline/Between-Days.md). The host can select, change, undo or skip one shared benefit on the results screen. Offer one named portion or three extra seconds before the first freshly cooked dish burns. Benefits expire at closing. Repeated starts cannot stack them.
- [ ] Keep the choice only if crews discuss a real tradeoff. Drop it if one option dominates or it slows replay. Defer an equipment economy until existing spending decisions are interesting.

#### 3.4F · Give each restaurant a coordination challenge

- [x] Verify the Waiter's relay, the Manager's repeat and mark, the Chef's acknowledgement, and the one-plate handoff. See [restaurant rules and checks](Baseline/Restaurant-Coordination.md).
- [ ] At 3.4G compare how returning crews recover from a missed call, measure station waits and delivery times, and ask if they want to play again.

- [x] **Diner.** Guide one ticket on Day 1. Keep arrivals moving and hold queue patience while learning. Release the second call after the first sale or missed ticket. Keep the three starter recipes and stable landmarks.
- [x] **Bistro.** Open with pot and hob work, then give two orders that need the shared pot. Keep two hobs and measure the first opportunity to clear a full station. Compare split prep with sequential prep at 3.4G.
- [x] **Banquet.** Mark two opening tickets on Day 3. Pay each successful delivery separately. Start a provisional 15-second timer on the first paid plate and award one $20 tip for a timely second plate. Retest the interval on release routes.
- [x] Introduce new recipes on Day 1, the first event on Day 2 and the first party on Banquet Day 3. Keep only changes that players can explain and enjoy.

### 3.4G · Release level design and map overhaul

- [ ] Distinguish time spent deciding which trip matters most from time lost to navigation errors. Retest missed cues and obstructed paths with the same workload.

Follow the [layout research and comparison plan](Level-Design.md). Keep the existing maps for playtesting and regression checks. Use the floor studies to build the first prototypes.

- [x] **3.4G.1** Defined the Diner handoff, Bistro prep split and Banquet paired delivery. Recorded [timings and obstacles](Baseline/Room-Routes.md) and an [interactive route atlas](Baseline/Route-Atlas.html). Keep all three test maps as controls.
- [x] **3.4G.1a** Completed [architectural research and restaurant floor planning](Restaurant-Planning.md). Drew [two alternatives per restaurant](Restaurant-Plans.html) and checked static clearances with a full queue and occupied seats. Verify moving traffic and interactions in 3.4G.2–3.
- [ ] **3.4G.2** Build two playable greyboxes per restaurant with named landmarks, room-specific queue spots and real cameras, movement and interactions.
- [ ] **3.4G.3** Verify nonvisual return routes, alternate cues, signal visibility, order privacy, moving lines, seat access, network spawns and recovery from a wrong turn.
- [ ] **3.4G.4** Run the combined 3.4B–G human milestone. Compare with current rooms using matched shifts, reversed test order and new and returning crews. Measure delays and missed signals. Ask which decisions changed because of a teammate.
- [ ] **3.4G.5** Approve release geometry, stations, acoustic landmarks, lighting positions and camera bounds before 3.5. Retest after the 3.6 art pass and teach the approved layouts in Phase 4.

### 3.5 · Stabilize content and balance

- [ ] Review team scores alongside each role’s effort, enjoyment and clarity. Investigate any role that is routinely overwhelmed or idle even on successful shifts.

- [ ] Replace item-name substring decisions with recipe IDs. Preserve the prototype's separation of the guest's true request and the Manager's mark through the recipe ID migration. Drive the menu, chef guide, station combinations and HUD from the same data.
- [ ] Define each restaurant's scene, quota, menu and event pool in one place. Verify every unlocked dish has reachable ingredients, a valid preparation chain and a plate. Test both input orders for combinations wherever the recipe permits them.
- [ ] Cover all six dishes, a burnt pot, a wrong delivery, changing customer orders, earned and expired reservation tips, the $20 restock, depleted crates with insufficient funds and a final-day loss. Ensure a crew cannot become permanently stuck without a possible order or affordable recovery.
- [ ] Measure attempted and completed orders, blocked-window time, order-to-serve time, waste, stockouts, net revenue and remaining quota per shift. Compare novice and returning crews. Test a fixed event sequence before tuning randomness.
- [ ] Run the full nine-day campaign at normal speed without injected scores. Confirm $400, $750 and $1,100 targets, surplus transfer, dismissal, victory and a second run with no leaked state.

#### 3.5a · Check fairness before adjusting quotas

- [ ] Keep the $400, $750 and $1,100 quotas and surplus rules as the reference. Retain the original 15-second arrivals, 25% changing guests, 15% VIPs, $20 change reward, $30 fine and 35% shortage roll as historical controls. Test the current game with and without optional tip earnings. Compare matching seeds first, then vary guest draws and restaurant events independently.
- [ ] Check the revenue ceiling of every planned guest sequence after changing arrivals or payouts. At 180 seconds the original clock offers 11 slots strictly before close. At a hypothetical $35 net per delivery and zero surplus, Level 3 needs 32 of 33 slots. Reject impossible schedules before testing and tune against achievable sales after movement, blocked tables, mistakes and restocks.
- [ ] Stress-test dependence on luck. In the earlier rules a $120 VIP Tapa represented 30% of the Diner quota. Verify that missing a $20 reservation tip still leaves a viable path in every restaurant. Compare similar crews across draws before raising targets.
- [ ] Record offered revenue, base sales, bonuses, penalties, spending, surplus and quota remaining. Reconcile these figures with the shared receipt in Phase 4. Compare Bistro station queues, Banquet throughput and time lost to single-plate trips.
- [ ] Time the first interaction and first successful delivery after each restart. The earlier day-two stall did not recur in the scripted control. Repeat with real crews and investigate any recurrence using role, station and shift state.

**Balance gate.** Every recipe has a verified service route and at least one independent crew clears each restaurant without debug controls. Review the Level 2 hob reduction and Level 3 throughput against recorded results.

### 3.6 · Bring the rest of the game into the same visual style

- [ ] Overhaul every visible 3D family. Cover all three role models, every customer, all 26 food prefabs and their variants, dishware, handheld items, kitchen stations, furniture, building interiors, exterior scenery, previews and runtime-only objects. Preserve gameplay roots and verify every inherited food variant.
- [ ] Extend the approved style to animations, effects, logo, menus, lobby, HUD and results. Derive UI variants and food sprites from the approved 3D masters.
- [ ] Reconcile every scene and runtime renderer with the inventory. Require zero unclassified visible objects. Compare rig deformation, material count, occlusion and frame times in a crowded Level 3 against the baseline.
- [ ] Compare all three restaurants side by side. Verify role-specific views, audio cues, accessibility, camera occlusion, rigging, networking, asset references and performance in a packaged multiplayer run. Repeat the campaign checks after asset changes.

**Phase 3 exit.** The combined gameplay and balance trials pass. Verify 3.6 visuals automatically and carry the human visual review into Phase 4. Every shipped asset family has a recorded source, review status and intended use. No unresolved placeholder, confusing dish pair or gameplay regression remains.

## 4 · P1 — Teach the game and make it recoverable

- [ ] Add a short role-specific practice flow. Teach taking an order, conveying the dish, cooking, plating, finding the pass, locating the table and recovering from a burn. Offer replayable controls from the lobby and pause menu.
- [ ] Pair signal colors with distinct icons or patterns. Provide visible voice status, independent audio controls, readable contrast and text scaling. Make essential feedback usable without paid services or working voice.
- [ ] Consolidate input handling. Escape closes the foreground modal before opening pause. Prevent movement, interaction, pings and emotes from leaking through overlays. Clarify that the shift continues while a player views local settings.
- [ ] Supply connection errors, role contention feedback, a shift breakdown and clear next-day, retry or lobby actions. Decide whether to save settings only or add a host-owned checkpoint between restaurants.

### 4.1 · Make role selection and training accessible

- [ ] Lead with Waiter, Chef and Manager as job titles. Explain each sensory and communication rule at selection. Practice a missed call, an optional reply, a redirected plate, a wrong table and a safe recovery with a full crew.
- [ ] Provide adjustable cue and ambience levels, optional supported haptics and a silent mix for the Chef. Check the entire role can be played without sound. Keep incoming Chef voice and the Manager microphone off through joins, reconnects and role changes.
- [ ] Run routes with stereo, mono, sound off, reduced motion, voice unavailable and grayscale. Check combinations, small screens, enlarged text and alternate inputs. Verify the same limited knowledge, readable directions, ticket selection, heat warnings and success or rejection feedback in each case.
- [ ] Invite blind, Deaf and nonspeaking players to review controls and portrayal. Record concerns and retest revisions. Treat restrictions as game rules, keep the characters capable, avoid disability jokes and never score vocal fluency.
- [ ] Show a shared end-of-shift receipt with base sales, tips, penalties, restocks, net change, carryover and remaining quota. Explain missed bonuses and available recovery actions without ranking teammates by blame.

**Exit gate:** a new crew completes its first service cycle without developer instructions. Each player can explain what went wrong after a bad delivery and how to recover.

## 5 · P1 — Make releases repeatable

Begin the safeguards in this section alongside milestone 1. Finish the release checks after content stabilizes.

- [ ] Guard scene restoration against empty backups and preserve all five build scenes. Replace automatic scene rewrites with explicit editor commands. Recheck the Photon import patch after SDK upgrades.
- [ ] Convert the 15 editor checks into machine-readable tests with a failing exit status. Add Play Mode regressions for A1–A6 and a separate three-client smoke suite. Exercise clean imports both with and without local service files.
- [ ] Generate the Windows player from a clean checkout. Check the scene list, local service setup, Unity version and commit identifier. Keep credentials, local editor configuration and builds out of Git.
- [ ] Profile a busy Level 3 on target hardware. Record frame times, allocations, network traffic and memory over three consecutive sessions. Investigate repeated object searches, UI construction and voice logging where measurements justify it. Agree on minimum hardware and performance targets before sign-off.
- [ ] Verify clean-machine launch, controls, focus loss, supported resolutions, microphone permission denial, session teardown and restart. Document third-party credits, support steps and known limitations.

- [ ] Audit all included visuals and store media against the asset records. Remove unapproved candidates, check permissions and credits, and complete applicable storefront disclosures.

- [ ] Repeat the [three-player order regression](../Checks/Verify-OverlappingOrders.ps1) on a fresh Windows build. Follow with rendered play on separate machines under latency, packet loss and a day transition. Check role privacy, disconnect recovery, persistent slips, single payouts and all Phase 4 sensory alternatives after content or input changes.

**Release gate:** no unresolved P0 failures, no repeated exceptions, all automated checks green, and a complete three-client campaign on the packaged build. Record the build, machine specs, results and remaining accepted risks.

## P2 — After the core release

Consider additional restaurants, recipes, cosmetics, matchmaking, host migration and platform expansion only after playtests show where they would help. Keep any feature that becomes essential to the agreed release scope in the earlier milestones.
