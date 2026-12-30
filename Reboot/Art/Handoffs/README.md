# Phase 3E · Physical ingredient handling

[Crew controls](../../Crew.md) · [Roadmap](../../Roadmap.md) · [Kitchen layout](../Kitchen/README.md)

![Prep holds a sealed tray of tapa with an egg cup](Carry-Packed.png)

Prep can return loose meat at storage or place it on the board. Sealing puts the tray into Prep's hands and can admit the second ticket. Cook receives the actual contents announcement only when someone loads a free input. Picking up an unheated tray frees that slot. Once heat starts, only Cook can release the food.

| Leave a tray for another player | Collect the cooked batch |
|---|---|
| ![Shared bay A](Carry-Pass.png) | ![Finish carrying the cooked tray](Carry-Cooked.png) |

| Set the tray beside the plate | Place the main and leave the egg |
|---|---|
| ![Both items on tray](Carry-SetDown.png) | ![Meat on plate and egg on tray](Carry-Placing.png) |

## Ownership and scope

The shift tracks one batch per ticket. Its current holder or bay is part of the ticket state. A second grab fails after the first changes that state. A full hand, occupied bay, occupied input or blocked output leaves the original item in place. The host checks the role, ticket, reach and state before changing ownership. Players can pass an item directly within 1.16 m or use either bay on the central counter.

Unheated batches can be remade by Prep. Finish can lift a plated tray, return it to the original output if free, or confirm a discard at Finish. A cooked batch that expires in someone's hands goes into the existing saved queue. The old ticket cannot collect it again.

The pictures are Unity editor camera captures from the [handoff fixture](../../../Game/Assets/Kitchen/Editor/Station/HandlingCheck.cs). It deliberately releases food early to test competing outputs. Placement still uses three screen zones and the food meshes show raw and released examples. Matching geometry to every heat stage and translating physical tool gestures into scoring belong to 3F.

## Repeatable checks

**Windows verification · Unity 6000.3.21f1.** The handoff fixture passed through the Unity Editor and CLI. Both Windows practice runs passed. Three standalone players on one PC completed the handoff and reconnect test with PHP 130 recorded on every seat, followed by a clean restart. Separate computers and human handling feedback remain for Phase 3I.

- In Game, run **Kitchen → Verify physical handoffs**. The fixture exercises reach, unused returns, occupied hands, two grabs of one tray, direct exchange, occupied counters, raw remakes, both sides of the stove handoff, plate return, expiry, reuse and reset. An early test assumed Cook would reload the left input from the center. The revised check recenters Cook at the requested pan.
- The [three-player Windows test](../../Test-CrewPlayer.ps1) runs a local host and two clients. Prep must walk to the right input with a tray. Finish must collect the output, disconnect while holding it, rejoin and complete the plate. The test checks matching payout, duplicate submission protection and restart.
