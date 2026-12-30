# Photon Fusion · Phase 3F.4

[Roadmap](Roadmap.md) · [Crew controls](Crew.md)

The Windows kitchen has a separate Kitchen.Network assembly for Fusion Host Mode. A host counts as one of the three players. Play-Crew.cmd opens on LAN. Tab at station selection switches to the online lobby. Practice stays offline.

## Restoring a checkout on Windows

1. Close the Game editor. Obtain Photon Fusion 2.1.2 Stable build 2279 from the [Photon downloads page](https://doc.photonengine.com/fusion/v2/getting-started/sdk-download) or the original local download. The SDK and sample packages are excluded from Git.
2. From the repository root, run `./Reboot/Install-Fusion.ps1`. Pass `-Package "C:\path\to\file.unitypackage"` if the download is elsewhere. The installer verifies the pinned archive, restores Fusion, PhotonRealtime and PhotonLibs with their metadata, and leaves the project configuration and local settings intact.
3. Open **Game** in Unity 6000.3.21f1 with Windows x64 selected. Keep Force Text serialization. Unity resolves the UI, animation, 2D physics, web request and Mono.Cecil dependencies. Fusion processes the Kitchen.Network assembly using NetworkProjectConfig.fusion.
4. On a new machine enter a Fusion application ID from the [Photon dashboard](https://dashboard.photonengine.com/) in the Fusion settings. Set the App Version to `kitchen-3f1` and leave Fixed Region empty for this check. Keep PhotonAppSettings.asset local. The ID is included in the built player, so it cannot serve as a password or authorize a role. Never store a dashboard secret in the player.
5. Use `./Reboot/Verify-Foundation.ps1 -RunningEditor` and `./Reboot/Test-Player.ps1 -Build -Automation` with the editor open. Run `./Reboot/Test-Fusion.ps1` after building. The latter needs internet access and uses one temporary connection on the configured Photon application. Run `./Reboot/Test-CrewPlayer.ps1` for the independent three-process LAN regression.

## Scope

The host check validates the SDK settings, generated seat structure, cloud session, host authority, room capacity, closed and unlisted flags, shutdown and player exit. It uses a new random session name on each run. The playable lobby uses a separate application version for compatible builds. The leading digit selects Singapore, Tokyo, Europe, US East, US West or Australia. The other seven digits are random. Cook creates an unlisted Host Mode session. Guests can only join existing rooms. The host checks each role at request and arrival, then broadcasts numbered seat updates so delayed messages cannot reset the roster. Treat the room code as an invitation. It does not authenticate the player. With all three seats claimed, Cook presses Enter to begin. After the shift starts only the original guests can reclaim interrupted seats.

Keep customer calls and private role cues separate from public seat occupancy. For 3G, use the matching Realtime 5 version of Photon Voice. Cook can speak and listen, Prep can speak but cannot receive audio, and Finish can listen but cannot transmit. Keep manual signals and fallback messages available.

## Phase 3F.1 verification record

- The Unity Editor and CLI both passed FusionCheck.Inspect in the Game editor. Fusion enabled the standalone scripting symbols and Unity’s unsafe code compiler option for the SDK.
- A separate restore reproduced all 540 SDK and configuration files checked, without an App ID. No App ID match appeared in the 295 Git-visible project and documentation text files checked.
- Foundation, scene, cooking surfaces and both Windows practice runs passed. The standalone Fusion check connected to Photon Cloud, verified a closed, unlisted three-seat host and exited cleanly.
- Three separate LAN players agreed on PHP 100, restored the carried tray on reconnect and restarted the shift. This verifies the existing LAN path. Online guest admission and gameplay remain open.

## Phase 3F.2 lobby checks

| Choose a role | Create a room | Join by code |
|---|---|---|
| ![Choose online](Art/Lobby/Lobby-Stations.png) | ![Select region](Art/Lobby/Lobby-Create.png) | ![Enter room code](Art/Lobby/Lobby-Join.png) |

| Waiting for Finish | Crew ready | Code rejected |
|---|---|---|
| ![One free seat](Art/Lobby/Lobby-Waiting.png) | ![Three seats joined](Art/Lobby/Lobby-Ready.png) | ![Retry an expired code](Art/Lobby/Lobby-Retry.png) |

The screenshots use an example code. Run **Kitchen / Verify online lobby** in the editor to repeat the region and format checks and render these screens. The Unity CLI and editor runs exercised all six prefixes. Only Singapore was used for the live Photon test.

Run `./Reboot/Test-OnlineLobby.ps1` after building. It launches separate Windows processes on one computer and uses an internet connection to Photon Cloud. Each attempt uses the same lobby input handler as the game. The driver supplies the guest digits directly and signals when to leave with a local file. The test excludes manual typing, clipboard use, cross-household connectivity and gameplay synchronization.

The first test driver treated expected Photon refusal, full-room and cancellation messages as failures and looked for the leave signal in the wrong directory. The corrected driver checks the specific expected outcomes, verifies a clean return to LAN and still fails on unexpected exceptions.

The final Windows build passed creation, joining by code, duplicate seat rejection, agreement on all three stations, capacity rejection, seat release and reuse, host closure, expired code rejection, cancellation and return to LAN. Both standalone player checks and the separate closed host test also passed. The crew rules passed 576 assertions on source and again on the Unity assembly.
The LAN regression completed a shift with matching PHP 120 payouts on Cook, Prep and Finish. The lobby archive verified all 164 files.

## Phase 3F.3 online service

![Cook starts the full crew from a ready room](Art/Lobby/Lobby-Start.png)

Cook runs the same movement, custody, cooking and payment rules as LAN. Guests send numbered actions. The host maps each connection to a seat and applies each action in sequence. The round and ticket number protect new work from late inputs. A guest can predict a walk on screen, but only the host can approve a pickup or work action.

Each guest receives a separate view. Prep gets cut and portion feedback. Finish gets the arrangement and manual orders from Cook. The customer call stays on Cook’s machine. Only Finish receives pan sound events. Newer views replace older ones and the host permits four outstanding views per guest. The previous lobby version uses a different app version.

Use **Kitchen / Verify online service** for ordering, replay, local movement correction, collision and privacy checks. Run `./Reboot/Test-OnlineService.ps1` against a Windows build for three separate players on Photon Cloud. The driver uses an isolated application version, a host-selected ticket per round and the normal guest commands. Only the test advances cooking and closing time in large steps. The driver checks one perfect plate per fixture, including duplicate submissions, then verifies the results on all three seats before restarting.

The first run stalled at the second stove pickup. The test had advanced walking alongside cooking and sent pickup without waiting for the stop acknowledgement. The revised driver advances only service time for the pan steps, waits for the host to confirm movement and checks pickup range before lifting. The production reach rules are unchanged.

### Final verification

- The Unity Editor and CLI passed the ordered input, replay, movement correction, collision and role filtering checks, including 256 projected guest views.
- Three Windows processes on one computer connected through Photon Cloud in Singapore. All three agreed on 16 perfect plates across eight calls and two layouts. Each paid PHP 140 once, for PHP 2,240 across the independent fixtures. The run covered shared pause and resume, a direct tray exchange, both transfer bays, repeated commands, both burners and restarting from results.
- The online room checks, closed host check and both standalone runs passed. The separate LAN regression reported PHP 110 on all three players. The packaged Windows build verified 164 files.
- No cross-household or human latency trial was performed. See 3F.4 below for the separate relay trial. The integrated human trial remains in 3I.


## Phase 3F.4 network resilience

Use matching builds. Protocol 4 separates normal rooms, automated service and impaired relay trials. LAN remains available.

### Guest interruption

When Fusion reports a guest departure, Cook stops movement, order deadlines, pan heat and service time. The 60 second wait uses elapsed time, even during a manual pause. A disconnected client retries with a new Fusion runner, the same role and its original random credential. This credential lives only in memory. A new player with the same room code cannot replace a missing guest. Closing the window forfeits recovery.

Cook keeps the current kitchen in memory. A roster change starts new command, view and sound sequences. Old packets and unconfirmed actions are discarded. Both guests acknowledge the new roster, receive their filtered frozen views and acknowledge those views before Cook continues. Any pause set with P stays in effect. Check the current ticket before repeating a click.

### Host loss

Cancel the shift if Cook loses the room or a reservation expires. A guest has only a filtered view. Neither guest holds all the private orders, pan timing and payment history needed to rebuild the host simulation. Migrating from those views could leak calls or pay a ticket twice. Revisit migration only with a complete host checkpoint and a way to reconcile later payments. The lobby shows the last confirmed total on each computer. It is a summary, not a saved wallet. A payment that never reached a guest before host loss may be absent there.

### Checks

- Run `Kitchen.Editor.ResilienceCheck.Run()` in the editor for both orders of two grabs on a single tray, repeated grabs and reserved seat admission.
- Run `./Reboot/Test-OnlineService.ps1` for the normal connection and add `-Resilience` for the isolated relay trial. The latter disables direct punching, checks the guest connection type and configures Fusion simulation with 25 ms delay, up to 15 ms extra jitter and 2% loss. These are settings, not measured round trips. Production settings are unchanged.


The first relay driver timed out on a handoff while steering from delayed positions. It now waits for the host to acknowledge a stride and for its movement lease to expire before steering again. On a subsequent run all 16 plates finished, but the original log scanner rejected Photon’s expected missing-room response during the final retry. The scanner now recognizes that specific response only for guests after the final plate. It still requires the confirmed receipt and a clean return to station selection.

### Verification on Windows

Unity CLI and the editor passed the reservation and simultaneous grab checks. Cooking, plate, service and crew checks passed on source and on the Unity assembly. Both standalone practice runs, the closed cloud host and the separate lobby suite passed.

Three Windows processes on the same machine used Photon Cloud in Singapore. Both guests reported relay connections in the impaired trial. The driver shut down Prep’s runner with a packed tray on plate 4 and Finish’s runner with cooked food on plate 5. Each returned to the same coordinates with ticket 1 and the same tray state and owner. Cook and both guests agreed on frozen service times of 1.289 s and 17.928 s respectively. The relay run exercises a forced route and controlled client shutdowns. Separate households, automatic fallback across different routers, an outage lasting the full minute and human latency tolerance remain unverified.


Both normal and impaired runs passed 16 fixtures, including both shared bays, direct handoff, pause, duplicate commands and 15 shift restarts. Each seat recorded one payment of PHP 140 per fixture for PHP 2,240 per run. On the last fixture Cook shut down after both guests confirmed payment while service was still active. Both returned to station selection with PHP 140 and no active runner. Three LAN players independently agreed on PHP 110. The Windows package verified 164 files.
