# Phase 3.4D.5 · Supplier delays and equipment malfunctions

Bistro and Banquet can now draw either disruption. Both are announced on the previous results board. They never overlap, repeat in one restaurant or run on Day 1. Diner keeps its existing two events.

| Event | Day 2 | Day 3 | Decision |
| --- | --- | --- | --- |
| Supplier delay | 10 seconds per box | 15 seconds per box | Place a $20 order before running out or risk a wait later. |
| Hob 1 fault | First 40 seconds | First 60 seconds | Work around it until the free repair or pay $15 for immediate use. |

These values are provisional. The shift clock determines delivery and automatic repairs. Both events leave order generation, guest patience, existing tips and quotas alone.

## Ordering a delayed box

1. Approach Restock with empty hands. Press Space to see the price and delay. Press Space again to pay.
2. Return to work. The shared timer shows the countdown, then announces that the box is ready. There is one outstanding order for the crew. No one has to stand at the terminal.
3. Any teammate with empty hands can use the same two-step interaction to collect the paid box. Take it to a depleted or partially used crate as usual.

A delayed order cannot be placed if the wait would consume all remaining service time. An unpaid or unaffordable order consumes nothing. Opening the terminal does not reserve funds. A stale panel cannot buy a second box after another player collects the first. An unclaimed purchase is refunded at closing before the quota check. A collected box is spent and clears with other loose items. Ordinary shifts retain immediate $20 purchases.

Example: with $45 and two portions left, the team can spend $20 to start a delivery while cooking. The crew has $25 until the next sale. Another attempt during that wait does not deduct anything. A new order becomes possible once the paid box has been collected.

## Working around a broken hob

Hob 1 is offline from opening. A marker identifies it for sighted players and the shared timer reports the remaining free repair time. Carrying an ingredient to the station leaves it in hand. The Chef can use another hob or work on a pot recipe. The Manager can decide with the crew whether the immediate capacity is worth the cost.

To expedite, use Hob 1 empty-handed, then press Space again at the hob within three seconds. Only the same player's confirmation can spend the $15. Let the prompt expire to keep waiting. A crew with no cash gets the same free repair. The event requires a uniquely identified Hob 1 and at least one other hob. Bistro retains one working hob and Banquet retains three. The only pot in each kitchen remains available.

## Verification and follow-up

[Unity checks](../../Checks/Verify-Maintenance.csx) passed 19 assertions in Banquet, including event eligibility, advertised price and delay, insufficient funds, repeated orders, paid collection, occupied hands, refund before the next day, ingredient retention, actual cooking on a second hob, failed payment and free repair. Some clock intervals are advanced by the driver. The pool check also exercises both allowed and missing equipment in each restaurant.

[Windows multiplayer checks](../../Checks/Verify-Maintenance.ps1) use a fresh Unity CLI development build. Run with the build identifier for Bistro and add `-FaultFirst` for Banquet. The batch driver starts directly in the target restaurant with the Manager hosting, supplies $40 and suppresses customer arrivals. The Chef sends remote interactions using the normal host validation. The driver advances between days but waits through the actual delivery countdown.

Both three-player runs passed on one PC. Bistro used Day 2 delivery and Day 3 repair. Banquet reversed them. All peers agreed on the event, pending payment, collected box, repair status and $5 remaining after a $20 order and $15 repair. Repeat interactions produced no extra charges. All players exited without detected exceptions or assertions. The existing ClientNetworkTransform deprecation warning remains. [Phase 3.4D.6](Event-Fairness.md) covers simultaneous confirmations, pickup by another teammate and lobby recovery.

At the combined 3.4G trial ask whether crews placed an early order, who picked it up, whether repairing or waiting changed the first orders and whether one strategy always wins. Compare fees and timing against real earnings at 3.5.
