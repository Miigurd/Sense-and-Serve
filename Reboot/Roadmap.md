# Sense and Serve · Development roadmap

[Design baseline](Game-Design.md) · [Project guide](../README.md)

The first proof is a cook who can identify a pan, flip the meat and choose the requested egg finish by sound. A completed scene or a passing timer test alone cannot prove this.

## Release rule

Work down the table in order. Record evidence for each exit check before starting the next milestone. If a check fails, change the smallest relevant rule or implementation and rerun the same test. Keep the failing observation as well as the retest. Record human tests separately from simulations. A pending result does not count as a pass.

| Milestone | Deliverable | Exit check and evidence |
|---|---|---|
| 1A · Retire | Verify the tar and file manifest, compare live source, preserve local work and move the previous project out of active paths. | All 2,100 snapshot hashes match. No changed live source files. No legacy Assets, Packages, ProjectSettings, Builds, Docs or Checks at repository root. |
| 1B · Foundation | Independent Unity 6000.3.21f1 project, minimal built-in modules, runtime and editor separation, one practice scene and a repeatable smoke check. | Inspect package list and asset references, compile, open the scene in Unity and confirm one enabled camera, one listener and a single startup scene. Retain the editor log. |
| 2A · Stove rules | A local clock and a single pan with no scene dependencies. Use elapsed time, not frame counts. Record input times and emitted cue IDs. | Run the deterministic cases below at 30, 60 and 120 updates per second. Compare transitions and score components. No missed or doubled cue after a long frame. |
| 2B · Listening trial | One untimed practice ticket, a headset replay, heat control, one flip, release, restart, adjustable cue levels and a results readout after release. Add the second pan only after single-pan trials pass. | Meet both listening thresholds below per player. Repeat in mono. Then run two pans with speech and log wrong-pan actions. No visual timing aid during measured attempts. |
| 3A · One plate | Plain work surfaces, local role switching for debugging, private views, shared tray slots, two mains, rice and egg. No network service. | Try all eight spoken combinations and both plating layouts. No role working alone can submit a paid plate even with full recipe knowledge. A trio can catch and replace a wrong main without automatic correction. |
| 3B · Service | Two overlapping tickets, calls, expiring orders, five-minute clock, scoring, payouts and a results screen. | Pass the service fixtures below. Complete a shift from a clean start and restart with no objects, cues, earnings or deadlines left over. |
| 3C · Local crew trial | Three local input seats with separate views and headphone routing, or a supervised physical mock-up for early feedback followed by the playable local test. Prevent spillover of private calls. | Three trios play three shifts each, rotating through the stations. Check idle time, bottlenecks and player choices below. A mock-up alone cannot pass the gate. |
| 4 · Online co-op | Select transport and voice services after local gameplay passes. Authoritative inventory, station actions, scoring, private calls and reconnect. | Three separate clients agree on all fixtures under delay and duplicate inputs. Verify the role communication matrix with real microphones. No hidden order data reaches unauthorized clients. |
| 5 · Presentation | Original Filipino breakfast counter, readable food, hands and station feedback. Preserve familiar pan positions, mono support and clear sightlines. | Rerun the listening and trio tests. Reject visual leaks, blocked slots and effects that mask timing cues. Record before and after results. |
| 6 · Progression | Save shift results and unlock one new technique at a time, starting with sauces, then multi-stage dishes and banquet portions. | A new profile, reload, failed shift and replay all preserve correct unlocks and earnings. Add another dish only after voluntary replays and meaningful decisions in all roles. |

## Fixtures for the first playable

**Timing.** At medium heat, tapa flips at 6 and releases at 12 or 15. Tocino flips at 8 and releases at 16 or 19. Low, medium and high run at 0.5, 1 and 1.5 units per second. Four seconds low plus four high gives eight units. Off holds that value indefinitely. Reject a second flip. A full output blocks release and sounds a clunk. Allow turning off heat and retrying after collection. The internal burning state begins at 18 for tapa and 22 for tocino. Only the partner can trigger a warning.

**Listening.** Teach one low knock on the left and two high knocks on the right. Play the double pop, short chime, long chime and teammate warnings separately before randomization. For each player log ten randomized calls per condition, main, requested egg, selected pan, flip error, release error and repeats. Require at least eight flips and eight requested releases within two units each. Repeat without stereo or vibration. During overlapping calls confirm the cue takes priority and interrupted speech resumes. If people pick the wrong pan, change rhythm or tone before relaxing the deadline.

**First plate.** Give Cook the call for Tocilog, two rice and a firm egg. Let Finish indicate the wrong bin. Prep must be able to correct the tray before heating. Then try a sealed tray, conflicting grabs, replacing an already cooked main and an incomplete plate. Each handoff has exactly one owner. Only Prep seals, Cook heats and releases, and Finish submits. A rejected action leaves the item intact.

**Service.** First call at zero. Second at first seal or 30 seconds, whichever comes first. Replace a vacancy after ten seconds, never exceed two tickets, stop admitting at 240 seconds and close at 300. An order at 230 expires at 300. Expiry wins a simultaneous submission. A missed ticket counts as zero. Check 100/100/70/100/50 gives 87.5 rounded to 88 and ₱125. Perfect pays ₱140. Below 40 pays zero. Duplicate submission cannot pay twice. Four paid 95s and a miss average 76 and clear. Four paid 90s and a miss average 72 and fail.

**Crew trial.** Log forced idle seconds separately from voluntary planning. Flag more than 60 forced idle seconds per person in a full shift or repeated waits longer than 15 seconds. Ask each player which role they would replay and which choice rescued a dish. If Cook waits, allow prep to begin earlier. If Finish dictates every choice, test a private preparation variant. Retest the same menu before expanding.

**Online.** Simultaneous grab, full output, two alarms, reconnect during flip, duplicate submit and deadline race. Pause for up to 60 seconds after disconnect. Resume with the same ownership and pan state or end as unranked practice. Confirm Prep receives no audio, Finish transmits no voice, and only Cook gets customer speech.

## Evidence record

For each run capture milestone, revision, environment, fixture or anonymized crew ID, observed result, pass or fail, evidence location and next action. Keep raw logs and service credentials out of source control.

### 29 December 2026 verification

- 1B passed in the Unity Hub desktop session with Unity 6000.3.19f1. The editor opened Practice, checked its enabled camera, listener and build scene, and logged PASS Kitchen foundation. Final desktop verification ID 16704fb6d3c647e7bf696d79b8c9540e. The isolated batch licensing path remains unverified.
- 2A passed [the pan suite](Tests/CookingPanTests.cs) with 1,094 assertions in each of two runs, one compiled from standalone source and one against Kitchen.Runtime.dll. Both covered 30, 60 and 120 Hz, all mains and egg choices, multi-threshold frames, mixed heat, blocked output, scoring and burn transitions. See the [project guide](../README.md) for repeat commands and the provisional burn cutoff.
- 2B one-pan build passed the desktop scene check (70cc5b692a314091bb9c97adb8bff4ca), 1,314 practice checks and the Windows player check using direct rendering. Default threaded rendering produced an access violation on exit. [Human listening trial](Listening-Trial.md) pending. Keep the second pan gated.

### One-pan teammate revision

No CSV was available from the previous playtest. Player.log confirms the old executable started. The old recorder required a served dish, so failure to raise heat could leave no record. Avoid inferring timing accuracy from that absence.

The revised one-pan build passed the desktop scene check, both cooking suites (1,094 assertions each), 1,326 practice checks and Windows compilation. The automated windowed player logged all gameplay checks as passed, then exited with an access violation even after stopping audio before exit. At that point both human tests and shutdown diagnosis were pending.

### Windows shutdown regression · Phase 2B

Windows recorded exception `0xc0000005` at offset `0xb1d781` in the 6000.3.19f1 Unity player. Matching native symbols put the failure in `RuntimeStatic<PlatformAccessibilityManager,0>::StaticDestroy` during runtime cleanup. The input shutdown message and the one-pan success message could both precede the crash.

Five ordinary windowed checks exited with code zero on 6000.3.19f1 after removing a diagnostic screen-reader query. On the same build, querying the practice window with Windows UI Automation reproduced the crash after all gameplay checks passed. Changing graphics settings or removing the diagnostic alone was insufficient. The [6000.3.21f1 release notes](https://unity.com/releases/editor/whats-new/6000.3.21f1) describe the fix for this Windows shutdown case.

Use [Test-Player.ps1](Test-Player.ps1) with `-Automation` to exercise the Windows provider during practice. The check finds the test player's window by process, reads its UI Automation children and lets the game quit normally. Require successful gameplay markers, a confirmed window query and process exit code zero. Run ordinary windowed checks separately. Batch mode has no window and cannot cover this regression. A successful automation check does not demonstrate that a person can recognize the sounds.

**Retest · 29 December 2026.** The project now uses Unity 6000.3.21f1 (c02631ffc030). The built-in accessibility and audio modules are enabled. Removed the diagnostic startup query and the forced direct rendering option. Desktop scene check 8806e12e0ea44030995fbbadab4cf1ed and Windows build 8063d582ab6847b9bd2e28d572ddb751 passed. Both cooking suites passed 1,094 assertions each. The practice suite passed 1,326 checks.

| Windows player test | Clean exits |
|---|---:|
| Windowed with UI Automation | 3/3 |
| Ordinary windowed | 2/2 |
| Batch | 1/1 |

All six processes exited with code zero and the Windows application log showed no new OnePan crashes. Local test logs are under Game/Logs. The versioned teammate archive passed file-by-file verification for 143 entries. Use that archive for the [formal listening trial](Listening-Trial.md). Only the shutdown issue is closed. The listening thresholds and second pan are still pending.
