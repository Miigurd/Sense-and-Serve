# Phase 3D · Live kitchen

[Crew setup and controls](../../Crew.md) · [Roadmap](../../Roadmap.md) · [Reference station](../Station/README.md)

![First-person view from Prep](Live-Walk.png)

The crew launcher starts the network game. The [Windows launcher capture](Windows-Lobby.png) comes from the packaged player's lobby path. The [editor lobby](Live-Lobby.png) and station images use the same cameras and renderer with a deterministic service fixture. They illustrate the views available to each seat.

| Prep | Finish | Cook |
|---|---|---|
| [Storage and board](Live-Prep.png) · [Cutting](Live-Cut.png) | [Pass and placement](Live-Finish.png) | [Orientation](Live-Cook.png) · [Hidden](Live-Dark.png) |

## Behavior

The host advances three independent bodies and sends positions, facing and work focus with the ticket snapshots. Movement packets contain a heading and direction. The host rotates each input into kitchen coordinates. The host normalizes diagonal travel and stops a held direction after 320 ms without renewal. Solid bounds include 0.30 m clearance. Other players do not block the route. The station mat snaps the local player into a work stance. Mouse pitch and the selected ticket stay local. The sighted cameras stay at eye height in both walking and work modes.

The controls retain the Phase 3C permissions. Remote work commands require the correct role and focus. Switching to walking cancels a pending send. Cook can return to either pan with 1 or 2 or use Home for the current pan. Prep stays silent. Finish receives the zones and manually sent words. The two shared tray indicators follow the ticket slots. Cutting, measuring and placement use screen controls over the 3D view. The detailed food progression, physical grip, transfer and placement belong to 3E and 3F.

## Verification record

Windows, Unity 6000.3.21f1, working tree before Phase 3E. All entries below are automated.

- **Editor** · The Unity Editor and CLI ran the [route and camera check](../../../Game/Assets/Kitchen/Editor/Station/KitchenCheck.cs). The walk from Prep reached the shared counter and Finish. Solid bounds, remote focus rejection, both stove returns, stop on stale input and reset passed. First-person checks cover view-relative movement, strafing, pitch limits, hidden local heads and both eye heights. The first eye-level capture revealed a projected shadow over the aisle. The shader now clips these shadows to the four counters. The hidden Cook frame is black.
- **Build** · The project foundation and Windows build passed. Two practice runs, including the Windows automation query, passed. The legacy cooking, plate, service, crew and practice suites passed. With SENSE_SERVE_LOBBY_CHECK set to 1 for the test process, Play-Crew.cmd opened the lobby in batch mode, rendered the camera and exited. Normal launches stay interactive.
- **Multiplayer** · [Three standalone players](../../Test-CrewPlayer.ps1) on one PC used loopback. Both guests sent an invalid work attempt before focus, moved and entered their stations. The three seats agreed on focus and a PHP 110 payment in the first-person run. The Finish client reconnected and the next shift restored spawn positions and cleared prior work. This checks the protocol on one machine. Separate hardware, keyboard feel, sound navigation by ear and legibility during a busy shift still need the 3I crew trial.
