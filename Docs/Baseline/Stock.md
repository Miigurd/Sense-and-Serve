# Phase 3.4D.1 · Stock and paid restocking

The [earlier shortage experiment](Shortages.md) ended because an established crew could resolve the scripted event with one routine purchase. The [next prototypes](../Completion-Roadmap.md#34d--restaurant-events-and-stock-management) will change what guests order or when they arrive.

## During service

Each restaurant starts with eight portions per finite crate and unlimited plates. Taking raw food spends one portion. Putting it back restores one. Waste stays spent. If a team uses five beef portions on Day 1 and returns one unused, it opens Day 2 with four. An empty crate stays empty. Results explain carryover and the price of refilling.

- **Chef** checks stock, signals unavailable dishes and can return unused raw ingredients. Waiting at a crate never produces food.
- **Waiter** can prioritize another available order while the team restocks.
- **Manager** can weigh the cost against the quota and coordinate the refill. Anyone with empty hands can buy a box at Restock for $20 and deliver it to one depleted or partially used ingredient crate. A box fills the crate to eight. Use it before closing because loose and held items clear between days.

## Financial risk

One empty crate need not prevent a sale. A different recipe, a usable dish or an existing box may still be available. A deliberately exhausted Banquet kitchen with no food or box and $19 could neither cook nor buy. The shift clock still runs. Starting a new day in the same restaurant preserves the problem.

For 3.5, record cash, usable items, outstanding orders, recipes still possible and time until the next sale. Distinguish temporary waits from a kitchen with no way to earn. Test ordinary crews and high-waste runs separately. Only consider limited supplier credit if normal play also strands teams. No loan or automatic refill is active.

## Verification

Unity inspected the three restaurant scenes. The Diner, Bistro and Banquet have three, seven and nine finite crates respectively, unlimited plates and a $20 terminal with a box prefab.

Run [the Editor check](../../Checks/Verify-Supplies.csx) via Unity from MainMenu in Play Mode. The Banquet check passed all eight assertions covering initial inventory, both day transitions, waiting with an open Beef Tapa order, the $19 rejection, the $20 purchase, the selected refill and a raw return. The test sets inventory and cash to reach boundary cases.

Unity CLI built Windows development players. [Three-player verification](../../Checks/Verify-Supplies.ps1) passed on one PC with the Manager hosting. The Chef withdrew eight beef portions and the test host discarded them to simulate waste. All peers saw zero on Day 2. An open Beef Tapa order and a five-second wait produced nothing. The terminal refused a purchase at zero. The test supplied $20, the Chef bought one box and refilled to eight. A second staged $20 remained intact when the Chef tried to buy with occupied hands. Day 3 opened with seven portions and $20 on all peers. All three players exited without detected exceptions or assertions.

These staged checks establish the rules and replication. They do not measure the likelihood of bankruptcy or cover separate machines. The existing ClientNetworkTransform deprecation warning remains in Play Mode.
