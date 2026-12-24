# Spawn and disconnect verification

The [original Level 1 baseline](README.md) recorded the Chef at the lobby's Z coordinate on the wrong side of the divider. The old scene callback searched every loaded scene by name and moved only the transform. Both the lobby and kitchen contain a DeafSpawn. The avatar uses a networked rigidbody and survives the scene change.

The destination manager now places the crew on the host when Fusion registers the scene. Kitchen markers must be scene roots named BlindSpawn, MuteSpawn and DeafSpawn. The lobby uses its serialized markers. Place the capsule center one unit above the floor, clear motion and call NetworkRigidbody.Teleport so physics and replicated state agree. Day resets use the same path.

The host records departures during Fusion callbacks and waits until LateUpdate with an idle scene manager before returning to the lobby. Multiple departures share one pending return. Clients wait until the next frame after unexpected shutdown before opening the menu.

[Photon's 2.1.2 release notes](https://doc.photonengine.com/fusion/v2/getting-started/release-notes/release-notes-2-1) document a separate invalid tick acknowledgment assertion and an interpolated rigidbody spawn bug. The project uses stable build 2279 and keeps its batch import fix for Photon settings. The original disconnect's network cause remains unknown.

## Repeat the checks

1. Start Play Mode from MainMenu and run **SenseAndServe → Verify Lobby Roles (Play Mode)**. The check compares the rigidbody and transform to the marker after physics steps on initial selection, role switch, Level 1 entry and lobby return.
2. Build **SenseAndServe → Build Windows Multiplayer Check**. Run three independent players with separate probe slots and logs, using `-batchmode -nographics -noaudio -crewLatency -crewProbe N`. Use a fresh build directory. Send each command through the corresponding `Checks/N/command` file and wait for its state file to update. Keep invites and raw logs local.
3. Host on slot 3, use `join3` on slots 1 and 2, then claim Blind, Deaf and Mute on slots 1, 2 and 3 respectively. Send `start` on slot 3 as soon as all report ready. Compare all three positions on each peer to [Stations.tsv](Stations.tsv) after 1.8 seconds. Allow 0.45 units per horizontal axis and 0.2 vertically around Y = 1. Repeat with host commands `expire` and `next`, waiting for Results between commands.
4. Send `leave` to one client or both together. Check that survivors have one runner in Lobby, one avatar per remaining owner and no stale claims. Rejoin and reclaim roles. Repeat at Results and immediately after the host enters service. Finally have the host leave, check all three peers reach MainMenu with zero runners, then send `quit` and inspect all logs.

## Windows results on 2026-12-21

Three local processes ran with 150 ms configured delay and no injected loss. Six complete Level 1 starts and two day resets passed placement checks on all three peers. A seventh start tested immediate departure before sampling. The first complete start put Blind at (0, 1, 3.16), Deaf at (0, 1, 5.5) and Mute at (5.5, 1, 2) on every peer.

Four paired departures and two single departures, including one at Results, returned survivors to the lobby. All six replacement rounds started again. Host shutdown returned every process to MainMenu with zero runners. The three player logs contained no assertions or exceptions. This run measured replicated poses in headless players. Rendered load on separate machines and extreme packet loss remain untested.
