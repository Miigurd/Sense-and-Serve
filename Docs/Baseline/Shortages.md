# Phase 3.4D · Shortages and recovery

> Historical trial, superseded by [Phase 3.4D.1](../Completion-Roadmap.md#34d--restaurant-events-and-stock-management). The checks now cover ordinary stock and paid refills.

## What changes during a shift

Day one starts with supplies. On the first two results screens the host rolls tomorrow's 35% shortage chance once and announces the affected ingredient or a clear forecast. The draw uses only finite crates in the current restaurant. The forecast does not remove food from the completed day. Starting the next day consumes that forecast. Other stock carries over. A depleted shortage crate receives a shipment when the shortage ends.

| Team situation | Available action |
|---|---|
| At least $20 | With empty hands, use the Restock terminal and confirm. Take the box to a depleted or partially used ingredient crate. Confirm to refill it to its maximum of eight. |
| Below $20 with a stranded order | Open the matching empty ingredient crate with Space, then press Space again to collect. Stay within reach with free hands for four seconds. One portion goes directly into the player's hands. |
| A portion or box is already available | Use it first. A matching raw ingredient, prepared vegetable, partially filled pot, cooked dish or plate can cover that need. Burnt food does not count. |
| No open order needs the item | There is no emergency supply. Use existing inventory or make a bulk purchase when funds allow. |

A single portion does not refill the shelf or end the supplier shortage. A player can return it under the ordinary return rule, which moves that one item back to stock. The next pickup consumes that unit. The shelf cannot issue another emergency portion while a usable one exists. For a two-ingredient recipe a missing second ingredient is assessed separately.

One player can work at a crate at a time. Walking away, filling the player's hands, revising or closing the actual order, reaching $20, replenishing the crate or ending the shift cancels collection. Correcting the Manager's posting alone does not change the guest's actual request. The host checks eligibility at the start and again before giving out food. Recovery never automatically posts a dish or credits a sale.

## Timing and economy

At four seconds per portion, replacing eight units through recovery would require at least 32 seconds of station time and eight separate eligible needs. A box costs $20 and can refill all eight units at once. Teams with enough money must use the paid route. A cheap sale may leave the team below $20, so another genuine need can still qualify. The four-second wait is provisional.

## Verification

- [Editor scenario](../../Checks/Verify-Supplies.csx) uses the Banquet for all six recipes. It stages a known forecast to test stock carryover and recovery in a reproducible way.
- [Three-player scenario](../../Checks/Verify-Supplies.ps1) uses a fresh Windows development build with a Manager host, remote Chef and Waiter, simulated delay and a deterministic second-day shortage. The fixture moves the Chef into reach, revises a ticket and supplies a known balance. Players send normal interaction requests.
- At **3.4G**, observe a low-cash shift and one with a restock budget. Ask which cost shaped the plan and what happened to food in progress during a switch. Record time lost looking for controls separately from intentional waiting.
- At **3.5**, measure emergency attempts, cancellations, purchases, time to resume service and remaining quota. Check whether teams deliberately keep balances low and whether stock planning still matters.

## Automated results · 2026-12-27

Unity inspected the three restaurants and confirmed a $20 terminal in each. The live Banquet scenario covered nine finite shelves and all six dishes. The host recognized matching raw, prepared, cooked and plated items and individual ingredients already inside a pot. The test used a staged Beef Strips forecast. Other stock stayed at three units while the affected crate went from eight to zero and back to eight when the shortage ended.

A plated meal blocked recovery. Raising the balance to exactly $20 canceled collection and prevented another attempt. Two valid collections took 4.00 and 4.03 seconds in the final run. An extra press did not speed up either attempt. A loose portion prevented another grant. The test removed the first item to simulate waste before timing the second. The shift deadline canceled the final attempt.

Unity CLI built the Windows development players. All three peers saw the same forecast, shortage and inventory changes. Empty or unrelated orders failed eligibility. Changing the request and leaving the shelf each canceled collection. An empty-handed Chef collected one portion without increasing crate stock. Returning and withdrawing it preserved quantity. Attempting to buy with full hands preserved the balance. An empty-handed purchase deducted $20 once. Delivering that box restored eight units, cleared the warning and carried the stock into day three. The players exited without detected exceptions or assertions. The existing ClientNetworkTransform deprecation warning remains.

The three clients ran on one PC. This verifies the rules and synchronization under the staged conditions. The practical cost of repeated recovery during ordinary service remains a milestone question.
