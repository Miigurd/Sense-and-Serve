# Sense and Serve — gameplay and architecture audit

**Release assessment — playable prototype.** The host simulation can take an order, cook, plate, serve, pay and progress across three restaurants. A crew can also skip plating, interact after closing and start without teammates. Fix the rules governing a shift and prove the three-client experience before expanding the menu or levels.

[Implementation roadmap and release checks](Completion-Roadmap.md)

## Evidence and limits

Audited Git revision `70b1423` with local Unity Pipeline 1.2.0 changes, Unity 6000.3.19f1. The editor reported one main instance. I read all five hierarchies, ran the existing verification harness, then exercised a temporary Fusion `GameMode.Single` runner in Play Mode. The runner bypassed public matchmaking and the normal voice join. I invoked button events and interaction methods directly, bypassing some input, collision and distance checks.

I shortened timers, set end-of-level scores and extended one hob's burn window to isolate transitions. The first Lumpia sale used the generated order and normal payout. The second used a forced matching order. These probes establish state transitions and rule failures. They do not establish natural difficulty, physical kitchen reachability, network replication or voice quality. I stopped Play Mode and verified MainMenu was active and clean. No changes to gameplay were saved.

## Working behavior

| Area | Evidence | Confidence boundary |
|---|---|---|
| Startup | Play opened the connection modal and Close hid it. Vivox initialization completed. | No remote join or audio exchange. |
| Roles | A Deaf role request spawned a player. Confirming Blind changed that player. Blind persisted into all three levels. A later Deaf selection started another run. | The manager's live signals and each recipient's view still need a three-person trial. |
| Service | A standard Lumpia customer moved through Ordering and WaitingForFood. GroundMeat cooked in five seconds. The plate produced Plated Lumpia, table 3 entered service, the customer began Eating and the score rose from $0 to $15. | One recipe via scripted station calls. The other five need end-to-end tests. |
| Progression | Level 1 ended at $421 and Level 2 started with $21. A $760 finish yielded $10 in Level 3. $1,110 triggered final victory and returning to Lobby cleared surplus. A separate $30 final-day result triggered dismissal. | Scores and time were controlled. Both outcomes were observed. |
| Existing checks | 15/15 passed through the editor menu, including recipe references, 11 Fusion prefabs, three navigation checks, three component checks, progression math, customer events, signals, order windows, UI and table isolation. | [The harness](../Assets/Editor/RuntimeVerificationHarness.cs) includes configuration and simulated checks. A pass is compatible with the runtime defects below. |

### Content and pacing

| Restaurant | Dishes | Dining tables | Crates | Hobs | Three-day quota | Average daily revenue needed from zero |
|---|---:|---:|---:|---:|---:|---:|
| Cozy Diner | 3 | 3 | 4 | 4 | $400 | $133.33 |
| Modern Bistro | 5 | 4 | 8 | 2 | $750 | $250 |
| Grand Banquet | 6 | 5 | 10 | 4 | $1,100 | $366.67 |

Each level also has a serving table, one order window, cutting board, cooking pot and restock station. Table counts exclude the pass. The [recipe database](../Assets/Scripts/Mechanics/RecipeDatabase.cs) starts with Beef Tapa, Lumpia and Tocino, adds Chicken Adobo and Pancit, then Pork Sinigang.

The 180-second day and 15-second spawn interval allow roughly 12 opportunities per day before blocked windows, occupied tables and closing time. At a hypothetical $35 net per completed order, a fresh crew needs 12, 22 and 32 sales respectively across three days. At Level 3, missing five of 36 opportunities would already put that crew short. This is a sensitivity check, not a measured win rate. Prices span $15–$60, VIPs multiply revenue, difficult customers can change orders, and shortages and restocks change the result. Measure the real distribution before changing quotas. Check why Level 2 loses two hobs as its menu expands.

## Reproduced failures

| ID | Reproduction and observed result | Cause and player impact |
|---|---|---|
| A1 | Start an offline runner, spawn a player with Vivox initialized but no joined channel. Play Mode repeatedly produced `Set3DPosition` exceptions. | [NetworkPlayerController](../Assets/Scripts/Player/NetworkPlayerController.cs#L215) updates every frame. [VivoxManager](../Assets/Scripts/Network/VivoxManager.cs#L98) checks initialization alone for positioning, sets joined before awaiting success and leaves it true on failure. Initialization failure can leave the join loop waiting indefinitely. A failed or delayed channel can flood logs and block retry. Successful online voice remains untested. |
| A2 | With one claimed role, the enabled Start button loaded Level 1. After victory the persistent player still had Blind while the new lobby reported Blind unclaimed. | [LobbyUI](../Assets/Scripts/UI/LobbyUI.cs#L412) advances locally before acknowledgment and only checks host status to start. [RoleManager](../Assets/Scripts/Game/RoleManager.cs#L110) is scene-bound while players persist. A crew can start incomplete or see conflicting availability. |
| A3 | Set the clock near zero and wait for the day panel. With time at zero and two days remaining, invoking the waiting customer's interaction changed it to Ordering. It reached WaitingForFood, patience fell, and a second customer appeared. | [GameManager](../Assets/Scripts/Mechanics/GameManager.cs#L148) stops scoring and time. [CustomerManager](../Assets/Scripts/Mechanics/CustomerManager.cs#L26), customer routines, appliances and player interactions have no shared closed-phase gate. Players can consume time and resources behind the results panel. |
| A4 | Put GroundMeat into an empty pot, expire the day and request the next shift. The pot still reported GroundMeat after restart. | [Restart](../Assets/Scripts/Mechanics/GameManager.cs#L241) despawns loose items and customers but misses [pot state](../Assets/Scripts/Mechanics/CookingPot.cs#L263). Explicitly distinguish intentional stock carryover from transient prep. Check table designations, hands, cutting progress, burners and pending routines too. |
| A5 | Compare two waiting Lumpia orders. Plated Lumpia earned $15. Direct delivery of CookedLumpia with `IsPlatedDish == false` also entered Eating and moved $15 to $30. | [Table.OnItemPlaced](../Assets/Scripts/Mechanics/Table.cs#L189) uses a name substring to accept a dish. The plating flag only affects audio. [ReceiveFood](../Assets/Scripts/Mechanics/Customer.cs#L472) checks customer state after the table has decided to consume the item. Invalid dishes can pay or disappear. |
| A6 | All three runtime level probes found zero active TrashCan components. The editor hierarchy showed decorative bin meshes. | [Discard behavior](../Assets/Scripts/Mechanics/TrashCan.cs) exists but is not wired to a usable station. Burnt and wrong items can occupy hands or work surfaces. Verify a recovery route in each layout. |

## Architecture and multiplayer risks

These are source findings or test gaps. The online outcomes have not been reproduced with three clients.

| Area | Finding | Design direction |
|---|---|---|
| Session creation | [NetworkManagerUI](../Assets/Scripts/Network/NetworkManagerUI.cs#L34) uses a fixed US region, RestaurantRoom and AutoHostOrClient for Host. [Fusion configuration](../Assets/Photon/Fusion/Resources/NetworkProjectConfig.fusion) defaults to 10 players. Voice uses KitchenChannel. Failure hides the menu before the result and depends on shutdown callbacks for recovery. | Use a unique session ID shared by matchmaking and voice, explicit host/join behavior, a three-seat cap and visible recovery. Keep the existing menu while changing the flow. |
| Authority | Role requests accept a supplied player reference. [Appliance](../Assets/Scripts/Mechanics/Appliance.cs#L41) accepts a supplied interactor, and [OrderWindow](../Assets/Scripts/Mechanics/OrderWindow.cs) accepts a take-order RPC without a player argument. [Day transitions](../Assets/Scripts/Mechanics/GameManager.cs#L209) accept requests from all peers. | Resolve callers from Fusion metadata. Check phase, ownership, permitted action, proximity and current item on the authority. Allow only the agreed transition owner to advance. Reject repeats for the same shift. |
| Identity and state | [Customer](../Assets/Scripts/Mechanics/Customer.cs#L56) stores the actual order as a string. [Table](../Assets/Scripts/Mechanics/Table.cs) tracks a separate designation. Some views rely on RPCs and local fallback fields. Empty catches can obscure invalid network state. | Keep the true order and manager guess distinct. Use stable recipe and order IDs, replicate durable state to the right roles and reconstruct views on reconnect. Use one-shot messages for effects. |
| Role experience | Camera layers, microphone and output controls, chef guide, manager monitor, sonar and emotes are present. [ManagerMonitorUI](../Assets/Scripts/UI/ManagerMonitorUI.cs#L212) defaults to visible without a local player. Dish signals transmit color. | Verify the intended information boundaries on every client, including before assignment and on scene change. Pair color with a shape or icon. Keep meaningful non-voice coordination when voice is unavailable. |
| Input and UI | [PlayerInteract](../Assets/Scripts/Player/PlayerInteract.cs#L15) reads Space without the pause guard used by movement and pings. [PauseMenuUI](../Assets/Scripts/UI/PauseMenuUI.cs) and the manager monitor both consume Escape. Legacy and new input APIs coexist. | Route actions through one input context. Close the top modal first, block world actions while menus have focus and explain that a local menu does not pause the team. |
| Data and maintenance | Level identity uses scene names and indices in multiple scripts. Recipe matching and level filtering are repeated across the database and UI. Managers mix simulation, UI construction and scene searches. | Put per-level scene, menu, quota, stock and event settings in one asset. Retain the existing recipes and prefabs. Separate simulation from views incrementally. Profile lookups before optimizing. |
| Editor safety | [SceneOrganizer](../Assets/Scripts/Editor/SceneOrganizer.cs#L100) writes a three-scene build list even when no backup is found. [Level1Fixes](../Assets/Editor/Level1Fixes.cs#L7) and [MasterLevelPolisher](../Assets/Editor/MasterLevelPolisher.cs#L16) can edit scenes on first load. The Photon fix edits vendor code. | Protect all five scenes, make destructive builders explicit and test clean imports on SDK updates. Never run the old restore command on the only copy of a level. |

## What remains unproven

The largest unknown is whether three people can understand one another and finish a real shift. No live room, spoken audio, remote input, real latency, reconnect, keyboard-only full run or packaged-build performance was tested. The manager was inspected in the editor and code, not played with teammates. The project has no dedicated game test assembly in Assets. The test list was unavailable, so the editor harness is the known baseline. No campaign checkpoint system was found. Decide whether a full run must be completed in one sitting before adding persistence.
