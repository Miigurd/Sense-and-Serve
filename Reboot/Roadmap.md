# Sense and Serve · Development roadmap

[Design baseline](Game-Design.md) · [Project guide](../README.md)

**Current milestone · Phase 3F.4.** Open [Play-Crew.cmd](../Play-Crew.cmd), press Tab for [online play](Fusion.md), then join all three seats. Cook presses Enter to start the shift. LAN remains available. Use the same build on every machine. See the [crew controls](Crew.md).

## Release rule

Work down the table in order. Record evidence for each exit check before starting the next milestone. If a check fails, change the smallest relevant rule or implementation and rerun the same test. Keep the failing observation as well as the retest. Record human tests separately from simulations. A pending result does not count as a pass.

**Next human playtest · Phase 3I.** Use automated checks and developer walkthroughs through 3D–3H. Bring players back when an entire shift works in the 3D kitchen. Combine the remaining listening and crew measurements with that trial before starting Phase 4.

| Milestone | Deliverable | Exit check and evidence |
|---|---|---|
| 1A · Retire | Verify the tar and file manifest, compare live source, preserve local work and move the previous project out of active paths. | All 2,100 snapshot hashes match. No changed live source files. No legacy Assets, Packages, ProjectSettings, Builds, Docs or Checks at repository root. |
| 1B · Foundation | Independent Unity 6000.3.21f1 project, minimal built-in modules, runtime and editor separation, one practice scene and a repeatable smoke check. | Inspect package list and asset references, compile, open the scene in Unity and confirm one enabled camera, one listener and a single startup scene. Retain the editor log. |
| 2A · Stove rules | A local clock and a single pan with no scene dependencies. Use elapsed time, not frame counts. Record input times and emitted cue IDs. | Run the deterministic cases below at 30, 60 and 120 updates per second. Compare transitions and score components. No missed or doubled cue after a long frame. |
| 2B · Listening trial | One untimed practice ticket, a headset replay, heat control, one flip, release, restart, adjustable cue levels and a results readout after release. Include two-pan practice with overlapping calls. Carry outstanding listening measurements into 3I. | At 3I meet both listening thresholds below per player. Repeat in mono. Then run two pans with speech and log wrong-pan actions. No visual timing aid during measured attempts. |
| 3A · One plate | Plain work surfaces, local role switching for debugging, private views, shared tray slots, two mains, rice and egg. No network service. | Try all eight spoken combinations and both plating layouts. No role working alone can submit a paid plate even with full recipe knowledge. A trio can catch and replace a wrong main without automatic correction. |
| 3B · Service | Two overlapping tickets, calls, expiring orders, five-minute clock, scoring, payouts and a results screen. | Pass the service fixtures below. Complete a shift from a clean start and restart with no objects, cues, earnings or deadlines left over. |
| 3C · Local cooperative prototype | Three separate Windows seats, private role views and audio, manual communication and a shared shift. | Provisionally accepted after the crew playtest. Carry the remaining measurements into 3I. |
| 3C.1 · Visual identity and art direction | Apply the [retro style guide](Visual-Identity.md) to one representative breakfast station. Use the [art review guide](Art-Review.md) for acceptance. | Review a gameplay mockup and a representative 3D station together. Verify scale, camera, materials and readability in Unity before 3D. |
| 3D · Playable 3D kitchen and movement | Build a compact kitchen with Prep on the left, Cook at the rear stove, Finish by the window and a shared central counter. Add character movement, camera control, collision and station focus. | Three local players spawn in distinct positions, see consistent movement and can reach their work areas without blocking each other. Cook can return to either pan by sound and a recenter control. Restart restores all positions. |
| 3E · Physical ingredient handling | Put ingredients in bins. Let players pick up, carry, set down, exchange and return food and trays. Connect physical counters to the existing input and output slots. | Verify one held object per player, one owner per item and no loss or duplication on competing grabs, occupied slots, expiry, disconnect or restart. Preserve deliberate remakes. |
| 3F · Interactive cooking and plating | Move slicing, portioning, egg loading, sealing, heat, flipping, release, scooping and placement onto the 3D work surfaces. Show changes in food as it cooks. | Repeat all eight orders and both layouts through physical interactions. Verify both burners keep time while players move away. Match existing timing, scoring and payout fixtures. |
| 3F.1 · Photon Fusion setup | Install Fusion 2 in Game, configure a private local App ID and prepare a three-seat Host Mode configuration. Keep the LAN launcher. | Verify import, code weaving, runner startup and shutdown, cloud access and the existing Windows and LAN checks. |
| 3F.2 · Online rooms | Let Cook create an unlisted room. Prep and Finish join by code and claim one seat each. Give players a separate LAN option. | Test wrong codes, duplicate seats, capacity, region selection, cancellation and return to lobby. |
| 3F.3 · Networked kitchen | Host owns movement validation, custody, heat, service time, orders, scoring and payments. Predict movement locally, interpolate teammates and send only role-appropriate state. | Repeat all 16 plates and the handoff checks on three clients. Verify hidden information stays off unauthorized clients and duplicate commands never pay twice. |
| 3F.4 · Network resilience | Test internet connections, relay fallback, latency, jitter, packet loss, simultaneous grabs, guest reconnection and host loss. Evaluate host migration against safe shift cancellation. | Recover each guest’s seat and tray. Verify clock agreement, no duplicate spawns or lost payouts, graceful shutdown and restart. Keep LAN until Fusion passes equivalent checks. |
| 3G · Communication and role perception | Integrate Photon Voice separately with role-specific microphone and playback restrictions. Add pointing, nodding, head shakes, quantity gestures, a shared sketch board and pan bells in the kitchen. Preserve manual messages, private calls, silent Prep, non-speaking Finish and Cook’s sound-based orientation. | Check visibility and audio separately on all three seats. Signals can be mistaken. No automatic relay, order disclosure or visual doneness aid for Cook. Verify mono cues and speech resumption during simultaneous actions. |
| 3H · Full asset production | Apply the direction approved in 3C.1 across the kitchen. Produce original character models, food stages, equipment, props, lighting, animation and interface artwork. | Review one complete shift from each seat. Verify recognizable roles, consistent scale, readable raw, cooked and plated food, clear handoffs and unobstructed sightlines. |
| 3I · Integrated 3D prototype and human trial | Play a five-minute internet shift with movement, physical tasks, communication and visuals. Compare it with LAN play. Include outstanding listening checks. | Three trios each play three shifts and rotate roles. Record listening accuracy, forced waiting, navigation, handoffs, communication mistakes and replay interest. Review fixes and retest blocking issues before Phase 4. |
| 4 · Online co-op hardening | Resolve issues found in the 3I Fusion and Voice trial. Authoritative inventory, station actions, scoring, private calls and reconnect. | Three separate clients agree on all fixtures under delay and duplicate inputs. Verify the role communication matrix with real microphones. No hidden order data reaches unauthorized clients. |
| 5 · Presentation polish | Refine animation, audio, lighting, hands, food readability and station feedback across the established kitchen. Preserve familiar pan positions, mono support and clear sightlines. | Rerun the listening and trio tests. Reject visual leaks, blocked slots and effects that mask timing cues. Record before and after results. |
| 6 · Progression | Save shift results and unlock one new technique at a time, starting with sauces, then multi-stage dishes and banquet portions. | A new profile, reload, failed shift and replay all preserve correct unlocks and earnings. Add another dish only after voluntary replays and meaningful decisions in all roles. |

## Phase 3C.1 work plan

1. **Research complete.** The [art review guide](Art-Review.md) defines checks for sprites, models, animation, interfaces and in-game use. Apply these checks to each candidate and to subsequent production assets.
2. **Retro selected.** The owner compared voxel, cartoony and late-1990s low-poly treatments of the same kitchen. The concepts felt too generic for production. Preserve the retro direction and rebuild the characters, food and equipment from editable sources.
3. **Style guide complete.** [Morning Service v1.0](Visual-Identity.md) specifies the working palette, shapes, scale, production settings, camera, interaction poses, role visibility and audio character. The two visual sheets are design studies. Full turnarounds and final in-engine views remain outstanding.
4. **Reference built.** Open the practice menu and press G. The station includes a rigged Cook, two pans, a divided work area, raw tray, bell and both breakfasts. [Review the captures and measurements](Art/Station/README.md). The movement view is a fixed framing test. Verify walking clearance and transfers with actual player bodies in 3D–3E.
5. **Interface mockup built.** Press I at the practice menu to compare the three seats over the same station. The [review examples](Art/Interface/README.md) keep their clocks frozen. The crew room uses the running service clock.
6. **Carried into Phase 3D.** Proceed with the station and interface together in the playable kitchen. Revisit font choice, larger text and prompt lengths with the final action set.

This is a creative review. The next crew playtest remains 3I.

## What carries into 3D

Keep the existing cooking simulation, customer deadlines, scoring, payouts, station permissions and local cooperative connections. Preserve the practice modes as repeatable checks. Use one ticket number and one tray state across the world, the service clock and all three screens.

**Phase 3D implementation.** The host owns all three positions and station focus. Guests send movement directions. Work commands require focus at the correct counter. Crew can communicate while away, and leaving the stove keeps heat and deadlines running. Compare [the kitchen views and verification record](Art/Kitchen/README.md).

**Phase 3E implementation.** Each ticket owns its food through storage, the board, carrying, two shared bays, burner inputs and outputs, and the plating area. The host checks proximity, hands, slot capacity and role before accepting transfers. The crew protocol changed. Earlier builds and the solo practice shortcuts retain their own workflows.

**Phase 3F implementation.** Prep aims at the board and portions on the scale. Cook controls two timed pans by sound. Finish scoops rice, arranges the food on the plate and rings the bell to check and send it. The camera picks and the scoring rules share the same three cuts and three placement zones. See [captures and verification](Art/Surfaces/README.md).

**Phase 3F.1 implementation.** Fusion 2.1.2 is installed in Game. The Unity Editor and CLI verified the three-seat configuration and code generation. The standalone host connected to Photon Cloud, created an unlisted closed session and shut down. [Setup and checks](Fusion.md).

**Phase 3F.2 implementation.** Cook hosts an unlisted room. The code carries the region. Each guest requests Prep or Finish and sees the same roster. Players can leave, reclaim an open seat or switch back to LAN. [Lobby setup and verification](Fusion.md).

**Phase 3F.3 implementation.** Cook locks the full roster, runs the simulation and sends separate views to Prep and Finish. Guests predict their own movement while Cook checks every transfer against the actual positions. [Network and verification notes](Fusion.md).

**Phase 3F.4 implementation.** Cook holds the existing kitchen for 60 seconds after a guest disconnect is detected. Keep the same game open to recover the original station, position and tray. Cook resumes after both guests acknowledge their restored views. Losing Cook ends the shift with each player's last confirmed total. A guest lacks the private state required for safe host migration. See [recovery and relay checks](Fusion.md#phase-3f4-network-resilience).

**Next · 3G.** Bring the existing messages, gestures, sketch board and pan warnings into the kitchen. Check what each player sees and hears during simultaneous actions. Keep the integrated human trial in 3I.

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
- 2B one-pan build passed the desktop scene check (70cc5b692a314091bb9c97adb8bff4ca), 1,314 practice checks and the Windows player check using direct rendering. Default threaded rendering produced an access violation on exit. At the time, the [human listening trial](Listening-Trial.md) and second pan were deferred.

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

All six processes exited with code zero and the Windows application log showed no new OnePan crashes. Local test logs are under Game/Logs. The versioned teammate archive passed file-by-file verification for 143 entries. Use that archive for the [formal listening trial](Listening-Trial.md). At that point only the shutdown issue was closed.

### Assisted listening feedback and two-pan prototype

On 29 December 2026 the crew reported “We think it was good.” The four most recent assisted serves in one-pan-v2.csv between 10:41 and 10:42 UTC were as follows. Earlier practice is excluded.

| Order in sequence | Flip within two units | Release within two units |
|---|---|---|
| 1 · Tapa, soft | No | No |
| 2 · Tapa, soft | Yes | No |
| 3 · Tapa, soft | Yes | Yes |
| 4 · Tocino, firm | Yes | Yes |

Flips passed on 3/4, releases on 2/4 and both on 2/4. The last two serves met both targets and scored 93 each. All four attempts used teammate mode, with zero recorded warnings or replays. Repeated orders and partner assistance limit what we can infer about independent listening. Player identities and audio setup were unconfirmed.

**Decision** · Keep the current timing and explore two pans now. Keep 2B open. Collect the [solo and mono blocks](Listening-Trial.md) per player at 3I. Then check two active pans with speech, including coincident cues, resumed calls and reported wrong-pan actions. Review identification separately from timing.

### Two-pan practice · implemented 29 December 2026

Press T at the menu for [two-pan practice](Listening-Trial.md#two-pan-prototype). Each pan has its own ticket, heat, flip and release. One low knock identifies left and two high knocks identify right. The Cook chooses when to start each pan. Both keep cooking regardless of selection. Speech waits for stove cues. Results follow the second serve. The separate two-pan-v1.csv records per-pan actions and voluntary wrong-pan reports. It cannot infer intent.

**Verification** · The Unity Editor checked independent heat, partial service, wrong-pan attribution and all 79 loaded phrases. Unity CLI returned both flip events in one update. Both cooking suites passed 1,094 checks each. The practice suite passed 3,671 checks including all 16 ticket pairs. The desktop scene and Windows build passed. Ordinary and UI Automation windowed runs exercised both modes, simultaneous cues, resumed speech, pause, retry and clean exit. The TwoPan-Prototype-6000.3.21f1.zip archive matched all 143 source files.

**Deferred to 3I** · Human identification of overlapping cues, solo and mono accuracy, and wrong-pan reports. Use five random pairs for ten calls per two-pan condition. Compare timing and identification separately before changing the cooking windows.

### Phase 3A · Complete plate preparation

The [single-ticket prototype](Plate.md) uses B at the practice menu. F1, F2 and F3 switch local station views for development. Cook gets a spoken call, Prep gets the guides and portion targets in silence, and Finish gets one of two independent plating references. Switching stations leaves heat running. Each tray moves through one location at a time. Prep can reopen raw input until heat first starts. Finish can return a cooked tray and confirm a discard to allow a remake. Sending requires a cooked main, then a separate ticket confirmation.

This build has one active batch, with a choice of two burner positions. The waiting component is fixed at 100 for untimed practice. Phase 3B adds the second ticket, contested outputs, real deadlines, waiting scores, shift earnings and restart. Physical separation of players and private audio routing belong to 3C.

**Evidence** · Both source and Unity assembly passed 529 plate checks each across eight calls and two layouts. Coverage includes rejected station actions, raw correction, duplicate grabs, cooked replacement, missing sides and a final submission that cannot pay again. Unity CLI verified all eight Cook-only clips. The Unity Editor completed a firm tocino order with two rice for 100 points and PHP 140. Both cooking runs passed 1,094 assertions each and the practice suite passed 3,684 checks.

**Startup regression** · The first Windows check found a pan inspection sound queued ahead of the opening speech. The check timed out after the speech assertion failed. Removed the automatic empty-pan inspection on entry. The revised check listens for both the opening instructions and the first order without pressing replay.

**Retest passed** · Desktop scene e08ed2d29a6249a58f8bd7a1dc04e2b2 and Windows build db5a891478f0467e9e80ad862fc76c9d passed. The ordinary and UI Automation windowed runs both passed the two listening modes, the full plate sequence, reset and clean shutdown. All 144 packaged files matched the originals. Phase 3A automated verification is complete. The next milestone at that point was 3B.

### Phase 3B · Five-minute breakfast service

Press S to [start service](Service.md) in the local development build. Q selects an active ticket. Cook selects a physical pan independently with 1 or 2. The two orders share burner inputs and outputs. Occupied outputs block release without changing heat. The Cook-only voice queue reads numbered calls with the existing stove cue priority. Each ticket has a separate deadline and waiting score. Expired plates clear and Finish may assign saved cooked food to a fresh ticket. Reused food is judged against the new request.

The report includes earnings, missed tickets, shift average, best plate, a suggested correction based on the largest loss and station accuracy across submitted plates. A new shift starts with one call, cold burners and no carried score or reserved food.

**Rules verified** · Source and Unity assembly each passed 147 service checks, 529 plate checks and 1,094 cooking assertions. The practice suite passed 3,696 checks. A simulated full shift served 16 perfect plates for PHP 2,240. This measures the scoring and arrival rules only. Human throughput remains unknown. Other cases covered missed deadlines, rejection of late and duplicate submissions, the 230-second arrival, the 240-second cutoff, blocked releases, reuse and refunds. The Unity Editor confirmed the early second call, expiry, refill and goal boundaries. Unity CLI verified eight service calls and the independent deadlines at 30 seconds.

**Windows verification passed** · The desktop scene and Windows build passed. Ordinary and UI Automation runs exercised service entry, private audio, a paid plate, pause, refill, closing and restart using simulated elapsed time. Both exited with code zero. All 145 distribution files matched their originals.

**Handoff to 3C** · The 3B build used one operator switching stations. Separate local seats, views and audio followed in 3C.

### Phase 3C · Local cooperative prototype

Use [the crew guide](Crew.md) and Play-Crew.cmd for three Windows stations on a trusted local network. Each person uses their own keyboard, screen and computer audio output. Cook hosts one shared service clock. Each remote seat receives a filtered view and can only change work belonging to that role. The single-operator service remains available separately.

Cook alone receives the spoken order. Prep plays in silence and can send manually chosen spoken words to Cook. Cook sends manually chosen details to Finish. Finish can gesture or draw for Prep and ring either pan for Cook. This prototype uses the fallback communication controls. Microphone routing, transport for public internet play and host recovery are outside this local trial.

When a guest drops out the shift pauses for up to 60 seconds. The same seat can rejoin and Cook can resume. The host records team results, blocked releases, remakes and player-marked forced waiting locally. Rotation means exchanging physical seats between rounds by agreement. No automated role reassignment occurs.

**Automated evidence** · Source and Unity assembly each passed 576 crew checks, 147 service checks, 529 plate checks and 1,094 cooking assertions. Practice passed 3,703 checks. The Unity Editor inspected serialized station views and the sketch round trip. Unity CLI verified station restrictions, the practice scene and the 111 loaded phrases. The desktop scene and Windows build passed. The first three-process trial confirmed a single shared payout and recovery of the Finish seat.

**Final Windows checks** · Both ordinary and UI Automation runs passed the lobby and previous modes. Three local processes then relayed messages, a sketch and kitchen audio, made one sale, rejoined Finish and started clean seats. All agreed on PHP 125. A DirectX cache write failed during simultaneous shutdown on the same machine. The test now gives each process its own temporary folder. The repeat run passed without the cache error and all three agreed on PHP 110 for that run's order. All 147 distribution files matched the originals.

### Phase 3C playtest result

**Crew feedback.** The team played the local prototype and described it as “good enough.” They want to try moving around the kitchen, handling food and equipment, and seeing how the mechanics and visuals work together during service.

**Decision.** Provisionally accept 3C and establish art direction in 3C.1 before 3D. Keep the cooperative rules and test them in a shared physical kitchen. Defer further human sessions until the integrated 3I build.

**Evidence still needed.** The feedback did not include individual listening scores, headphone isolation results, rotation counts or measured wait times. Keep those checks open for 3I. The automated loopback runs above are separate from the crew’s report.
