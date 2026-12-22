# Sense and Serve — roadmap to a three-player release

**First milestone:** three players can complete one fair Level 1 shift, handle a mistake, and start the next day together without a restart or a Console error. See the [audit](Gameplay-Audit.md) for evidence and reproduction steps.

The proposed release scope is the existing three restaurants and six recipes on Windows, with three cooperating players and a private way to join. Confirm additional platforms, public matchmaking and campaign saves separately. Each milestone ends with a playable check. Priorities reflect impact and dependencies, not estimates of development time.

## 1 · P0 — Make a shift reliable

| Order | Work | Acceptance test |
|---|---|---|
| 1.1 | **Guard voice readiness (A1).** Separate initializing, joining, joined, leaving and failed states. Await join before setting success, check actual channel membership, bound retries and cancel stale work on leave. Apply role audio settings again on successful join. | Start without voice, delay initialization, fail one join and retry. No repeated errors, no stale channel, no stuck UI. Leaving during initialization cannot join later. |
| 1.2 | **Protect the service rules (A5, A6).** Validate occupied table, waiting state, plated state and exact recipe identity together. Consume and pay once. Add networked bins with interaction targets to each kitchen. | Correct plated Lumpia pays $15 once. Unplated, wrong, burnt, early, empty and duplicate deliveries pay $0 and remain recoverable. Discard ash, keep a clean plate and resume service. Repeat for every recipe. |
| 1.3 | **Own the shift lifecycle (A3, A4).** Make the host publish a phase and shift number. Stop accepting actions, spawns, cooking and customer changes at the deadline. Cancel old routines, reset station state and start exactly one new shift. | End a shift with an occupied table, pending order, held plate, half-chopped item, loaded pot and hot hob. Wait 30 seconds on results. Nothing advances. Next day has a fresh 180 seconds, clean stations, no stale designations and only intended money and stock carryover. Two simultaneous clicks advance once. |
| 1.4 | **Make roles authoritative (A2).** Keep one roster for the session, confirm changes only after acknowledgment, cap the crew at three and gate start on three unique connected owners. On lobby return, either retain all claims or clear both claims and avatars together. | Two players race for Chef. Exactly one wins and the other can retry. Solo and two-person starts fail in production. A fourth client receives a clear explanation. Re-enter the lobby without duplicate players. Keep a separate development-only offline test route. |
| 1.5 | **Validate remote actions.** Map the sender to its player on the host. Validate transitions, interaction range, station state and role-specific commands. Decide which ordinary tasks teammates can share before imposing role locks. | A late, duplicate or out-of-range command changes nothing. Only the host advances or exits a shift. Two players attempting the last item produce exactly one pickup. |

**Start with 1.1 and 1.2.** Turn the failing examples into tests before changing behavior. These fixes are small enough to review separately and make the next playtest easier to diagnose.

## 2 · P0 — Prove the multiplayer loop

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

## 3 · P1 — Stabilize content and balance

- [ ] Replace item-name substring decisions with recipe IDs. Separate the authoritative customer order from the manager's designation. Drive the menu, chef guide, station combinations and HUD from the same data.
- [ ] Define each restaurant's scene, quota, menu and event pool in one place. Verify every unlocked dish has reachable ingredients, a valid preparation chain and a plate. Test both input orders for combinations wherever the recipe permits them.
- [ ] Cover all six dishes, a burnt pot, a wrong delivery, changing customer orders, VIP payouts, the $20 restock, shortages with insufficient funds and a final-day loss. Ensure a crew cannot become permanently stuck without a possible order or affordable recovery.
- [ ] Measure attempted and completed orders, blocked-window time, order-to-serve time, waste, stockouts, net revenue and remaining quota per shift. Compare novice and returning crews. Test a fixed event sequence before tuning randomness.
- [ ] Run the full nine-day campaign at normal speed without injected scores. Confirm $400, $750 and $1,100 targets, surplus transfer, dismissal, victory and a second run with no leaked state.

**Exit gate:** every recipe has a verified service route, and at least one independent crew clears each restaurant without debug controls. Review the Level 2 hob reduction and Level 3 throughput against recorded results.

## 4 · P1 — Teach the game and make it recoverable

- [ ] Add a short role-specific practice flow. Teach taking an order, conveying the dish, cooking, plating, finding the pass, locating the table and recovering from a burn. Offer replayable controls from the lobby and pause menu.
- [ ] Pair signal colors with distinct icons or patterns. Provide visible voice status, independent audio controls, readable contrast and text scaling. Make essential feedback usable without paid services or working voice.
- [ ] Consolidate input handling. Escape closes the foreground modal before opening pause. Prevent movement, interaction, pings and emotes from leaking through overlays. Clarify that the shift continues while a player views local settings.
- [ ] Supply connection errors, role contention feedback, a shift breakdown and clear next-day, retry or lobby actions. Decide whether to save settings only or add a host-owned checkpoint between restaurants.

**Exit gate:** a new crew completes its first service cycle without developer instructions. Each player can explain what went wrong after a bad delivery and how to recover.

## 5 · P1 — Make releases repeatable

Begin the safeguards in this section alongside milestone 1. Finish the release checks after content stabilizes.

- [ ] Guard scene restoration against empty backups and preserve all five build scenes. Replace automatic scene rewrites with explicit editor commands. Recheck the Photon import patch after SDK upgrades.
- [ ] Convert the 15 editor checks into machine-readable tests with a failing exit status. Add Play Mode regressions for A1–A6 and a separate three-client smoke suite. Exercise clean imports both with and without local service files.
- [ ] Generate the Windows player from a clean checkout. Check the scene list, local service setup, Unity version and commit identifier. Keep credentials, local editor configuration and builds out of Git.
- [ ] Profile a busy Level 3 on target hardware. Record frame times, allocations, network traffic and memory over three consecutive sessions. Investigate repeated object searches, UI construction and voice logging where measurements justify it. Agree on minimum hardware and performance targets before sign-off.
- [ ] Verify clean-machine launch, controls, focus loss, supported resolutions, microphone permission denial, session teardown and restart. Document third-party credits, support steps and known limitations.

**Release gate:** no unresolved P0 failures, no repeated exceptions, all automated checks green, and a complete three-client campaign on the packaged build. Record the build, machine specs, results and remaining accepted risks.

## P2 — After the core release

Consider additional restaurants, recipes, cosmetics, matchmaking, host migration and platform expansion only after playtests show where they would help. Keep any feature that becomes essential to the agreed release scope in the earlier milestones.
