# Two overlapping orders · Phase 3.2

The first exercise allows two accepted orders at once. The host assigns a number at the window. A guest takes eight seconds to finish ordering before looking for a seat. The ticket follows the guest, even when the table changes between visits. Numbering continues into the next day at the same restaurant.

## Play a round

Everyone uses **WASD** to move, **Space** to interact and **Esc** for local options. Other players and the shift clock keep going. **>** marks the selection and **!** marks priority.

| Role | Phase 3.2d controls | What to try |
| --- | --- | --- |
| Blind Waiter | **Q** cycles window, pass and each numbered request. Tap **E** for the cue. Hold **E** for 0.45 seconds on a request and release to relay it. | Speak the number and dish or relay manually. New orders and matched pickups or redirects focus the ticket. Before seating the cue points to the window. The straight-line directions do not account for dividers. |
| Mute Manager | **Tab** opens dispatch. Select a ticket, then click a dish to post or correct it and signal the kitchen. Use the buttons to clear, ask for a repeat or prioritize. | Check the call against your choice, timing and the actual plates. Floor & signals opens the existing monitor. Hold right mouse outside the monitor for emotes. |
| Deaf Chef | **Q** cycles posted jobs. Tap **E** for Next or hold for 0.45 seconds and release for Out of stock. | Replies are optional. Cook in either order. A plated dish on the pass signals readiness automatically. |

Click the labeled actions on the Waiter and Chef slips to skip timed presses. Wait for the hold bar to fill before releasing E for a long action. Switching targets cancels the press.

The pass reports the actual plated recipe. The host keeps existing matches when a plate moves into the Waiter's hands. For new matches the Chef's Next reply takes precedence, then priority, then ticket number. Each ticket gets at most one tracked plate. The host checks the real recipe and plate prefab at delivery. A mark or acknowledgment is never required for payment.

### Handoff controls

- **Manager** — Click a priority twice to clear it. Select a ticket and choose Route pass plate here or Route held plate here. Its posted dish must match the plate. Identical dishes can swap tickets. A redirect advises the Waiter and leaves movement under their control.
- **Waiter** — Reread the selected slip after the bubble closes. A lost private message is requested again. Only a deliberate relay forwards the request to the Manager without speech. A new destination focuses that ticket. **Q** overrides it. A double knock and message mean the plate is still on the table.
- **Chef** — Check hob and pot countdowns, board progress and finite stock below the slips. Start early or switch jobs without acknowledging a ticket.

### Compare Waiter navigation

Cycle **Q** to the order counter. Open **Esc** and use Waiter accessibility to switch between classic tones and room cues. Compare both on the same route, reversing the order for the next crew. Room cues use a counter tap, the service bell and a ceramic tone. The second pulse arrives later for more distant targets. An arc, side label and movement keys show straight-line direction. Listen for brighter footsteps near walls and dividers. On a supported controller, the Vibration button toggles directional vibration for room cues.

If a room gets a looping ambience source, assign it to GameManager's Room Ambience field. Only that source dips under a focused cue. The current rooms have no ambience bed.

### Stage the decision trial

Launch the host's development player with `Kitchen.exe -crewHandoff`. Join normally from two matching players. Start Level 1 and leave the pass, table 2 and hob 2 free until the first arrival. The host stages a waiting table, a ready plate, a new guest and a live cooking timer. Omit the flag for ordinary play. The fixture uses prepared food and is unsuitable for measuring normal throughput.

Avoid coaching the crew. Let them weigh the window against table 2 while the Chef watches the pan. Save the optional switch for Phase 3.4B. Record observations with consent, without recording voice or invite codes.

| Observation | Classic cues | Room cues |
| --- | --- | --- |
| Wrong turns, repeats and time to pickup | | |
| Missed requests, corrections and time from call to post | | |
| First priority, Chef response and resulting route | | |
| Burn, lost plate or recovery time | | |
| Time each role spent without a useful action | | |

Ask each player privately which decision changed someone else's plan, when they waited and which role they would choose again. Compare ordinary shifts against the [baseline](README.md) separately. Remove extra replies if they only add work.

On a wrong delivery the plate stays on the table. Pick it up with empty hands, correct the mark if needed, then serve the intended guest. If the guest changes their request, the previous relay, mark, priority and reply clear. The Waiter must communicate the change.

## Verification

Use **SenseAndServe → Build Windows Multiplayer Check** from a clean, stopped MainMenu. Run the following from the repository root with the new build folder name.

```powershell
./Checks/Verify-OverlappingOrders.ps1 -Build <yyyyMMdd-HHmmss>
```

The script uses three independent local Windows processes, a private Photon session, 150 ms configured delay, no audio, and no graphics. It stages guests, player positions and plated prefabs through an opt-in development fixture. Window acceptance, ticket actions, pickup, placement and payment use the normal network paths. Keep the invite files and raw logs local. Use a fresh build directory on each run.

The exercise deliberately posts Tocino for a Lumpia request, corrects the mark, sends an outdated Chef reply, changes the second request, and puts two dishes in circulation. It tests a wrong delivery, both payouts, reuse of a previously occupied table, a late delivery and the next day. The separate Play Mode service checks exercise accepted and rejected food across all three kitchens.

The 2026-12-22 Windows run passed. Ticket 1 used table 3 and ticket 2 used table 2. The wrong-table drop paid zero. Recovery and delivery paid 15 then 25. Ticket 3 reused table 3 without an inherited mark. The Waiter sent a valid plate with 78 ms left. The host observed it after close, kept the score at 40 and cleared the tickets on the next day. No player log contained an assertion, exception or probe error.

### Phase 3.2a follow-up

The extended three-player check ran with 150 ms configured latency and audio disabled. It verified both landmark priorities, recall after seating, an explicit repeat, correction of a wrong mark, a rejected stale reply, a wrong drop and recovery. The host saw the late plate after closing and retained 40. On day two, the host gave the two Lumpia plates separate destinations, swapped them on request, cleared an obsolete match and matched it again after correction. The unmarked delivery paid once even when submitted twice. Two pickup attempts yielded one owner. Both second-day deliveries paid 15 each for a cumulative 70.

The script saved Manager requests and replayed them against a replacement guest, after a new day and after a disconnect, replacement and restaurant reload. It refreshed the sequence and timestamp while preserving the old game, shift and guest identifiers. The host rejected the obsolete commands. All three processes exited without assertions, exceptions or probe errors.

**Authority and privacy.** The host owns the active game and shift, guest, ticket number, revisions, seat, requested dish, designation and payment. Physical actions validate reach, owner, item and station state. The pass and Waiter's hands are matched by network object identity and the public mark. Payment checks the assigned guest and actual plated prefab independently of routing.

Only the Waiter receives the private recipe through a targeted message. The Waiter can request a missing copy while the ticket remains open. The explicit relay, public mark, reply and route are replicated separately. The Manager's legacy modal checks the occupant and revision before submitting. The Chef's slips omit the relay. This is role-view separation in a host-authoritative game. It does not hide simulation state from the machine hosting the session.

**Rendered checks.** The editor practice setup showed table 2 waiting for Lumpia, a guest at the window, a real plate on the pass and a pan that burned when left unattended. The Chef saw stock and hob state. The Manager saw patience, priority, the pass, window and Chef reply together. The Waiter's camera retained its dark view. The three room sources resolved to separate positions and clips. A temporary ambience source dipped from 0.8 to 0.28 and returned to 0.8. These checks do not establish what a player hears or feels.

### Phase 3.2d verification

Build `20261222-024324` passed all 15 Unity CLI preflight checks and the 16 reported checks from [Verify-OverlappingOrders.ps1](../../Checks/Verify-OverlappingOrders.ps1). The three Windows clients ran with simulated latency and no graphics or audio. They tested replicated state, including correction, wrong-table recovery, identical plates, redirects, day change and replacement of a disconnected player. They send commands directly.

Use [Verify-Controls.csx](../../Checks/Verify-Controls.csx) as the code argument to the Unity Pipeline `script_eval` command in a fresh MainMenu Play session at 1920 × 1080. Leave the Game view focused. It creates one temporary local session and switches the same avatar through all three roles with virtual devices. Check the Console for the summary and stop Play Mode. The mouse coordinates are specific to this layout.

The final run passed all 22 input checks. We inspected all three role views and moved the floor return button and accessibility panel clear of the profit display. The Editor reported no Console errors and reduced shadow resolution to fit the existing light atlas. Physical vibration, audio localization and how the 0.45-second hold feels under pressure still need human feedback.

## Phase 3.2d human playtest

On 22 December 2026 the organizer reported that the players appeared to enjoy the session and raised no major gameplay complaints. Their only reported concern was that the in-game UI looked inconsistent. The organizer explained that the interfaces were temporary playtest versions.

**Decision.** Keep the current control scheme for the next prototype. In 3.3, compare the ticket slips, dispatch panel, floor monitor and action prompts at gameplay size. Check that the same priority, selection and warning states look consistent across all three views while preserving each role's information limits.

**Evidence limits.** This is a group-level account. We received no individual questionnaires, timings, scores or round-by-round results. Independent navigation, role balance, recovery without voice and the cue comparison remain open.

### Follow-up trial

Play with a new crew. Start with a normal shift, repeat without voice using only the printed indicators, then run practice twice to compare navigation. Include reduced motion and a grayscale display in follow-up runs. Try the route with the dark view, checking that the window, pass and table cues can be located by ear. Give the Manager one deliberate miscall. Record time to first service, recoveries, missed guests and whether each role made a decision that changed a teammate's plan. Ask about accidental holds, missed prompts and dispatch interruptions before comparing notes. Compare with the [Phase 3.1 baseline](README.md). The scripted trial cannot measure route difficulty, audibility or player comprehension.
