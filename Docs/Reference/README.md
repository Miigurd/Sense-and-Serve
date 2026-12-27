# Level 1 · The enamel counter

Open [the interactive sheet](index.html) from a local copy of this folder. Keep the PNG files beside it. The buttons switch role, service moment, color, grayscale and character angle. Open any game frame at full resolution.

![Chef with both orders posted](ChefRush.png)

| View | One order | Two orders | Wrong table |
| --- | --- | --- | --- |
| Chef | [Normal](ChefNormal.png) | [Rush](ChefRush.png) | [Recovery](ChefMistake.png) |
| Manager | [Normal](ManagerNormal.png) | [Rush](ManagerRush.png) | [Recovery](ManagerMistake.png) |
| Waiter | [Normal](WaiterNormal.png) | [Rush](WaiterRush.png) | [Recovery](WaiterMistake.png) |

## Crew review

1. Use the same Windows build for all three players. The host can launch with `-crewHandoff` for a staged first day, or use the standard executable for ordinary service. Start Level 1 together. Keep the reference pictures hidden until the end.
2. Ask each player to name their next action without coaching. Ask the Chef to identify the selected dish, the other ticket and the stove state with motion off. Ask the Manager to point out the waiting guest and dispatch. Ask the Waiter to describe the route and any unexpected visual information.
3. Deliver to the wrong table, retrieve the dish and finish the order. Watch wrist contact, seating, collisions, clipping and whether the correction is clear. Record any hesitation before giving hints.
4. Compare the stills in grayscale. Record role, resolution, missed cue, expected action, actual action and any slowdown. Compare the clay outlines and flag any characters or foods that need color to be recognized.

## Source and verification

The original Blender Lumpia game study supplies one FBX and a 128 × 128 palette in `Assets/Resources/Diner`. The remaining models use the project’s `DinerRig`, `DinerSet` and `PaintedMesh` geometry, with the Painted shader and existing Bistro type. Small dish marks are drawn from the plate shapes. The reference uses rigid articulated parts and a single regular customer appearance. Detailed preparation gestures and a broader cast remain future work.

Only the rendered Level 1 scene replaces visuals. The original network objects, colliders, item anchors and role restrictions remain authoritative. Batch players skip the set. The new camera framing and wall cutaway need review from actual player routes.

For repeatable captures, start Play Mode in MainMenu with no runner, then submit [Verify-Diner.csx](../../Checks/Verify-Diner.csx) to the Unity Editor script evaluator. Wait for `[Diner] COMPLETE`. The gameplay captures go to `LocalArchive~/ArtChecks`. In the same Level 1 session run [Render-Diner.csx](../../Checks/Render-Diner.csx) for the studio views, then exit Play Mode. Review the new frames before replacing these examples.

The original 3.3 run changed roles on one host. All nine checks passed, including plate width and pass contact, no new set colliders, Waiter camera exclusion, simultaneous postings, second seating, pickup, no wrong-table payment and successful redelivery. The Editor sampled 333 frames over 5.14 seconds at 1920 × 1080. This short sample includes capture work. Sustained frame time, three simultaneous rendered perspectives, route clearance and player recognition still need review.

### Original 3.3 regression and contrast results

- Unity Editor passed 15 preflight checks and 22 control checks during development. The final staged run passed all nine presentation and service checks. The existing Photon ClientNetworkTransform deprecation warning remains.
- The Windows development build passed all 16 reported checkpoints in [the overlapping-orders regression](../../Checks/Verify-OverlappingOrders.ps1), including expired delivery, day reset, identical plates, contested pickup, replacement and clean exit. These three clients ran without graphics.
- Calculated relative luminance contrast for opaque HUD swatches was 12.76:1 for cream on ink, 5.94:1 for cream on action teal (#1D6760), 6.83:1 for cream on alert red and 7.96:1 for selection gold (#F1B84E) on ink. These figures exclude disabled states, anti-aliasing and background compositing. Check symbol recognition separately.

## Phase 3.3 crew playtest

The crew reported that the Manager's light signals had stopped working. Lumpia was the only dish whose stages looked different. Beef Tapa and Tocino appeared unchanged from raw to cooked, with a plate added at service. The crew considered the visuals adequate for testing. Final art approval remains open.

For the 3.3a retest, have the Manager send each dish from the signal panel and post an order from dispatch. Repeat a color, change dishes quickly and confirm the Chef sees the latest cue and both slips. Ask the Chef to name the dish and stage at each hob, on the pass and after burning, including in grayscale. Record any missed cue and whether the Manager or Chef was hosting.

## Phase 3.3a corrections (superseded lighting)

The painted surfaces originally sampled only the main directional light. The two ceiling lights could change color without illuminating the new kitchen. The 3.3a diner used the two lamp positions and the receiver's current signal to tint the work area, including the Lumpia atlas. Each burst restores the two lamps individually to their pre-signal values. Repeating a light extends the cue without editing the ticket. Both sighted roles see the dish name and symbol when the signal arrives.

[Compare all twelve models](Stages.png) by row. The columns are raw, cooked, plated and burnt.

| Recipe | Raw | Cooked | Plated | Burnt |
| --- | --- | --- | --- | --- |
| Lumpia | Minced filling | Two rolls | Rolls with dipping cup | Charred rolls and loose ash |
| Beef Tapa | Three long ribbons with fat seams | Five short seared strips | Fanned strips and rice | Blackened strips and loose ash |
| Tocino | Two overlapping cuts | Three scored slices | Slices with cucumber | Scorched slices and loose ash |

All burnt items still behave as disposable ash. A replicated shape value preserves the source silhouette. Use the same 3.3a build on every machine because this changes the networked item layout.

The first simultaneous Editor and multiplayer runs stopped at the pass alignment check and an out-of-stock reply timeout respectively. The checks now wait for rendered frames after spawn and for the Chef to receive the relevant ticket revision before replying.

The separate reruns passed 18 Editor checks at 1920 × 1080 and 17 network checkpoints in the Windows build. The Editor exercised the signal panel for all three dishes, repeated Tocino, verified lamp restoration and followed three real hobs through cooking and burning. Compare [the Manager's panel](ManagerLight.png), [the Chef's signal](ChefLight.png) and [adjacent stove labels](ChefCooked.png). The three headless clients confirmed repeated red signals, coral and gold postings, service recovery and player replacement with the Manager hosting. Human recognition, actual mouse use, a different host role and grayscale play remain open.

## Phase 3.3a crew retest

The crew accepted the revised food stages. They reported that the signal resembled a translucent color over the game instead of light from a visible source. They also asked for the character models to communicate their different sensory roles. Keep the food shapes. Check lighting and role recognition separately in 3.3b. No grayscale result was reported.

## Phase 3.3b · Service lamps and role recognition

Open the [shuffled lineup](index.html#crew) before sharing answers. Ask each player to match the four figures, explain the first cue they noticed and mark uncertain answers. Reveal the roles after the guesses. Repeat in grayscale, then compare the moving characters from a teammate’s view. The accessories describe these individual characters. They do not establish a universal appearance for a disability.

- The Waiter wears dark glasses with a brass bridge, turns toward the room and leads with a free hand. Movement speed and the dark first-person view stay the same.
- The Chef wears a tall toque and behind-the-ear hearing aids. The Chef scans the counter and lifts their head on a signal. The hearing aids are a visual detail and do not change audio access.
- The Manager wears a red scarf and holds a message pad and pen. One hand gestures while idle. The pad disappears during pickup so both hands can carry the plate.

The three glass fixtures sit on a rail above the pass. Each uses a single realtime spotlight, a mesh symbol and an emissive lens. Only the selected fixture lights. It rises over the first 12% of the one-second cue and fades over the last 48%. The two room lights remain at their normal settings. The shader samples Unity’s light direction, surface normals, range and cone attenuation. Additional spot shadows are off. The main light still casts shadows.

| Chef view | Dish | Mark |
| --- | --- | --- |
| [Left](LampBeefTapa.png) | Beef Tapa | Five strips |
| [Center](LampLumpia.png) | Lumpia | Two rolls |
| [Right](LampTocino.png) | Tocino | Three slices |

Test each lamp from the signal panel, then repeat a dispatch and switch dishes before the first pulse fades. Ask the Chef where the light came from, which dish it represents and whether the counter, plates and hands remain readable. Ask the Waiter whether scenery appeared. Check for obstruction while crossing the pass and record role, resolution, missed cues and any slowdown.

For reproduction run [Verify-Diner](../../Checks/Verify-Diner.csx) from MainMenu Play Mode. After completion run [Verify-Lamps](../../Checks/Verify-Lamps.csx) and [Render-Diner](../../Checks/Render-Diner.csx) in the same session. The lamp test renders the pass from below the fixtures with each spotlight enabled separately. It counts pixels brightening by more than eight summed RGB levels within 0.57 horizontal units of the lamp and beyond 1.85 units. The studio test checks the actual idle and walk joint changes and that the Manager stows the pad while carrying.

### 3.3b results

The Windows build passed 17 multiplayer checkpoints with three headless players, including repeated red signals, coral and gold ticket changes and clean exit. The separate Unity Editor run passed 20 checks at 1920 × 1080, including selection of the correct fixture, repeated Tocino, fade and reset, unobstructed service contacts and Waiter scenery exclusion. The rig checks passed for all three roles. The existing Photon ClientNetworkTransform deprecation warning remains.

On a 384 × 64 counter view, Tapa increased brightness above threshold in 3,293 nearby pixels, Lumpia in 6,259 and Tocino in 5,572. Each measured zero distant pixels above threshold. These counts verify localized light, not perceived brightness.

Short Editor samples recorded 316 frames in 4.515 seconds idle and 412 in 4.533 seconds with repeated signals. Workload and frame pacing varied. These figures cannot establish a performance change or a sustained frame rate in the Windows player. Sustained performance with three rendered clients remains unmeasured.

### Phase 3.3b crew playtest

The crew completed the playtest and reported no major issues. Keep the current Level 1 visuals for the Phase 3.4A pacing comparison. No separate results were reported for unlabelled role identification, grayscale signal recognition or visual comfort. Collect those observations during future crew sessions before final art approval.
