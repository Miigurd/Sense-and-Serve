# Private kitchen playtest

Use **Play → Host Game** to create an unlisted room for three players. Copy the invite at the top of the lobby and send it privately. Teammates paste it into the Play menu and select **Join Game**. The prefix identifies the host’s Photon region. Joining never creates a replacement room. Anyone with the code can join an open seat.

Close the panel to cancel an attempt. After a failure, correct the invite or retry from the panel. Use **Leave room** in the lobby or the pause menu during service. The host closes admission when play starts. Losing a teammate ends the current run and returns the crew to the lobby for a replacement. Losing the host ends the session. A new host creates a new invite.

## Repeatable checks

Build from **SenseAndServe → Build Windows Multiplayer Check**. Use three processes from the same timestamped folder under `LocalArchive~/CrewBuild`. Normal players use the menu. For automated checks, the Windows development player also accepts `-batchmode -nographics -noaudio -crewProbe N` where N identifies a local process from 1 through 4. Use a fresh output folder per test. Optionally add `-crewLatency` to each process for Fusion's 150 ms simulated delay. The driver is excluded from release builds.

Each process polls `Checks/N/command` for one plain-text action at a time. Wait for it to consume the file and inspect `state` before the next step. The timestamped `events` file records changes. A separate temporary `invite` file passes a host code between local processes. Keep it private and remove it when finished. Never publish raw player logs or connection credentials.

| Check | Commands and expected result |
|---|---|
| Create and join | Send `host` to 1. After it reaches Lobby, send `invalid` then `join1` to 2 and `join1` to 3. A fourth join fails with no surviving runner. |
| Role race | Send `Blind` to 1 and `Deaf` to both others. Only one Chef should appear. Send `Mute` to the remaining client. All three should report three owners and three avatars. |
| Lifecycle | Send `start` to the host. Wait for Results, then send `next` on days 1 and 2. After dismissal send `return`. Use `expire` only for shortened runs. |
| Dispatch | Send `designate`, `change` and `cues` to the Manager. Check both table names on every client. Other roles cannot designate. |
| Timing | In a dedicated test room, host `stock` sets one unit and positions two avatars. Send `pickup` to both together. Host `dish` prepares a waiting guest and a plated Lumpia. The Waiter can `deliver`, or arm `deadline` before the host expires the shift. Compare score, hands, seat, stock and days across clients. |
| Recovery | Send `leave` from a client during service, rejoin from the menu, and reclaim the role. Repeat with the host departing. To end the processes send `quit`. |

## Windows verification results

Each row identifies a separate room without exposing its invite. Clients 1–3 were independent Windows processes on the same machine connected through Photon. Each group used a matching development build. The driver activated the menu buttons and supplied actions programmatically.

| Room | Clients 1 / 2 / 3 | Host | Level 1 scope | Expected and observed |
|---|---|---|---|---|
| A | Waiter / Manager / Chef | 1 | Shortened shifts 1–3 and restart | Start with two was blocked. One Chef claim won the race. All three saw the Manager change Lumpia and Tocino to an empty first table and Beef Tapa on the second. A Chef designation and non-host progression failed. All three returned after quota failure. On restart, losing client 3 ended service, the remaining two reached the lobby and 3 rejoined. Host departure returned everyone to the menu with zero runners. |
| B | Client 4 alone | 4 | Lobby during A | Joining full A failed and left zero runners. Hosting B succeeded with no claims while A continued independently. |
| C | Waiter / Chef / Manager | 2 | Shortened shift 1 | All three entered service and received the remote Manager's table changes. |
| D | Waiter / Chef / Manager | 3 | Three full 180-second shifts | Each client saw 2, 1 and 0 days remaining and a deliberate quota failure at 0/400. All three returned to the lobby. |
| E | Unassigned | 1 | Fresh lobby after D | The same processes joined a new session with one runner each and zero claims. |
| F | Waiter / Chef / Manager | 3 | Shift 1 with simulated delay | The last unit went to the Chef alone. All clients agreed on empty stock. Two prepared deliveries scored 15 each, including one sent with 0.094 seconds on the Waiter's clock. All finished at 30 with empty hands, an eating guest and two days left. Another interaction during Results left the score unchanged. |
| G | Waiter / Chef / Manager | 3 | Shortened shifts 1–3 with simulated delay | Nine prepared deliveries per shift produced 135, 270 and 405 cumulative points. All clients saw 405 at zero days and the host declared victory. The first setup immediately after day 2 started stalled at 135 with the plate still held. Preparing the guest and plate again restored delivery. |
| H | Waiter / Chef / Manager | 3 | Fresh room, repeat of G | After waiting three seconds at each shift start, all 27 deliveries succeeded without retries. All three clients agreed on 135, 270 and 405. The cause of the earlier stall remains unconfirmed. |

In F the driver supplied stock, positioned avatars, prepared the guest and dish, and shortened the clock. The deadline test measures agreement on a close call. It does not establish the exact instant the host received the request. The Chef alone spawned the emote bubble. The Waiter had the vibration layer enabled. The Manager requested microphone mute and the Chef requested speaker mute. These observations cover game state only.

Malformed input was rejected before allocating a runner, then a valid join succeeded. Initial builds logged a Photon WebSocket exception on cancellation. Closing the panel now lets the handshake finish before shutting down the runner. The final test returned to zero runners in about five seconds without that exception. The same process then hosted G. An unresponsive attempt still has a 35-second timeout.

## Human checks

**Passed.** The project owner confirmed the human playtest covered all three roles, live voice isolation and a successful three-day Level 1 run with real cooking. Keep the checklist below for regression testing, especially the first delivery after a shift change given the stall in room G.

Complete all three days again with real cooking and enough sales to reach 400. The automated full-length run exercised the failure path only. Check the first interactions immediately after each shift change.

The automated driver suppresses Vivox and rendering. With headphones and three people, check that only the Waiter hears the pings and can navigate by them, that the Chef can distinguish all six recipes and burn warnings without voice, and that the Manager can signal without transmitting speech. The Chef's current restriction mutes incoming Vivox audio. It does not mute the whole game mixer. Check that the lobby restores ordinary voice, and test two rooms with separate crews to verify speech isolation. No voice recording is needed.
