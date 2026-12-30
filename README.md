# Sense and Serve

On a fresh checkout, [restore the Photon Fusion SDK](Reboot/Fusion.md) before launching the editor. Open **Game** in Unity 6000.3.21f1. The repository root is retired as a Unity project. The reboot starts with a single practice scene for sound-based cooking. Launch Play-OnePan.cmd from this folder after building, or open Assets/Kitchen/Scenes/Practice.unity and press Play. See [controls and listening trial](Reboot/Listening-Trial.md).

[Game design](Reboot/Game-Design.md) | [Milestones and test cases](Reboot/Roadmap.md)

## Phase 1 verification

- **1A passed.** On 29 December 2026 the archive digest and all 2,100 snapshot files matched. No differences were found in the six live project directories before retirement. The original project source, build and supporting files are in the private local archive. A locked old cache remains outside Game.
- **1B passed.** Unity Hub opened Game with the licensed 6000.3.19f1 desktop editor. The editor loaded Practice additively and verified the single startup scene, camera and listener. The previous sandboxed batch run stalled on licensing and compiler IPC. Use the desktop editor here. Its incomplete batch cache was moved to LocalArchive~/IncompleteImport-0242.
- **2A passed.** The same 1,094 checks passed on standalone source and the Unity-built runtime assembly at 30, 60 and 120 Hz on 29 December 2026. The one-pan Phase 2B simulation passed automated testing. The [Windows shutdown regression](Reboot/Roadmap.md#windows-shutdown-regression--phase-2b) passed all six runs on 6000.3.21f1. The assisted listening trial received positive feedback. Solo and mono measurements remain open.

## Repeat verification

From the repository root in PowerShell, run the first two commands without launching Unity. For the last two, open Game through Unity Hub, let compilation finish and stay out of Play Mode.

~~~powershell
.\Reboot\Verify-Foundation.ps1
.\Reboot\Test-Cooking.ps1
.\Reboot\Verify-Foundation.ps1 -RunningEditor
.\Reboot\Test-Cooking.ps1 -UnityAssembly
~~~

The desktop check uses a single-use request ID in the local Library folder. The editor can only run the fixed scene check. Alternatively choose **Kitchen > Verify Foundation** in Unity. A successful run logs **PASS Kitchen foundation**. The separate -OpenUnity switch is for environments with working batch licensing and a closed project.

## Local cooperative prototype

Open **Play-Crew.cmd** or press **C** at the practice menu. Use the same Windows build on each computer. The default LAN option runs full shifts on a trusted local network. Press **Tab** for an [online lobby](Reboot/Fusion.md) with an eight-digit code and reserved roles. Once the three stations are filled, Cook presses Enter to start the online shift. If a guest loses connection, keep the game open for automatic recovery. Cook holds the kitchen for up to 60 seconds. If Cook disconnects, start a new room. Cook hosts and navigates by sound. Prep plays silently and Finish hears the kitchen. The [first-person kitchen](Reboot/Art/Kitchen/README.md) includes [physical tray handoffs](Reboot/Art/Handoffs/README.md), [interactive cooking and plating](Reboot/Art/Surfaces/README.md), player-chosen messages, gestures, pan warnings and a sketch pad. See the [crew setup and controls](Reboot/Crew.md), [visual identity](Reboot/Visual-Identity.md) and [review checklist](Reboot/Art-Review.md). The next human playtest is Phase 3I.

## Five-minute breakfast service

Press **S** for a shift with two overlapping tickets. **Q** switches the selected ticket and **1 / 2** select burners as Cook. Use **F1 / F2 / F3** to switch stations on one computer. See the [service guide](Reboot/Service.md) for deadlines, scoring, leftovers and verification.

## Complete breakfast plate

Press **B** at the menu for one untimed order. Switch between Prep, Cook and Finish with **F1 / F2 / F3**. See the [station guide](Reboot/Plate.md). The single-computer view switch is for development.

## Two-pan prototype

Launch Play-OnePan.cmd and press **T** at the menu, then **Enter**. Both orders begin cold. **1** selects the left pan (one low knock) and **2** selects the right (two high knocks). Each keeps cooking independently. Use **Backspace** to report a wrong-pan action. See the [two-pan guide](Reboot/Listening-Trial.md#two-pan-prototype) for teammate keys and trial logs.

## One pan with a teammate

Heat is A / V. Press Tab on the menu for shared-keyboard practice. The Cook plays by ear while a second person watches and signals with J or K. The pan keeps its timing sounds, but the Cook gets no automated danger signal or spoken stage during service. Results still report what happened.

The original desktop run was confirmed in Player.log. No one-pan.csv was found for that run. Only the old heat-up key could start cooking, and the old recorder required a served plate. The revision records starts, exits and serves in one-pan-v2.csv. See the listening trial for details.

## Practice build

Run Reboot/Test-Practice.ps1 for the standalone session and sound suite. With the desktop editor open and refreshed, run `./Reboot/Test-Player.ps1 -Build -Automation -Runs 3` to build and test the Windows player with a UI Automation client attached to the practice window. Without -Build it checks the existing executable. The automated player checks previews, sizzling, order playback, speech resumption, a perfect attempt and retry. It never records a listening trial. Use Play-OnePan.cmd for normal play. The windowed regression requires a successful UI Automation query and a clean process exit. Use `./Reboot/Test-Player.ps1` for an ordinary windowed check and `-Batch` for a separate run without a window. The voice clips are prebuilt with Microsoft Zira. Reboot/Make-Voice.ps1 regenerates them on Windows.

## Cooking model

[CookingPan](Game/Assets/Kitchen/Runtime/CookingPan.cs) is pure C#. Create one instance per batch. SetHeat changes the rate, Advance takes elapsed ticks and TryFlip accepts one flip after heating begins. TryRelease accepts the output occupancy flag. A blocked attempt leaves heat unchanged. A successful release freezes timing and enables Score. The caller owns tray handoff and the presence of an egg.

One second equals 120,000 ticks. Convert cumulative time to whole ticks and pass the difference since the last update to avoid rounding each frame independently. Read Events from the previous count onward for the ordered cue IDs, tick timestamps and cooking units. A cue records the first tick reaching its threshold. Process elapsed time before an action at the same timestamp.

| Main | Flip | Soft | Firm | Burning stage | Burnt |
|---|---:|---:|---:|---:|---:|
| Tapa | 6 | 12 | 15 | 18 | 20 |
| Tocino | 8 | 16 | 19 | 22 | 24 |

The new burnt cutoff is five units after firm, where the firm release earns zero. The flip score remains independent. Early release after any positive heating is allowed and penalized by timing. There is no audio playback, rendering, input binding or networking in this model.

## Recovery

LocalArchive~/PreReboot-2026-12-29 is excluded from Git. Legacy.tar contains the former source, local settings, documentation, checks and Windows executable. Verify its SHA-256 against Legacy.sha256 and extract into an empty folder outside Game. Snapshot.sha256 records file hashes. Revision.txt and Status.txt preserve the old Git baseline. Never publish the archive or local service configuration.
