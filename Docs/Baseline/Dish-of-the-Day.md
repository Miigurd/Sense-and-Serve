# Phase 3.4D.3 · Dish of the Day

## Playing the shift

The results board names tomorrow's special, describes the demand and shows how many portions the remaining crates can cover. The timer repeats the name during service. The Chef sees a running crate count and a low warning at two or fewer. One portion of Chicken Adobo needs both chicken and garlic. With eight chicken and two garlic in stock the board shows two. Pancit needs noodles and carrot, and Pork Sinigang needs pork chunks and tomato.

- **Chef** can prepare a small batch, hold room for other dishes and signal when the limiting ingredient runs low. The count excludes anything already withdrawn, including food in progress.
- **Waiter** still confirms each private order. The special describes demand and reveals no guest's request.
- **Manager** can coordinate a $20 refill, weigh the cost against the quota and keep posting actual requests. No new input or price bonus applies.

A recipe needs at least one portion in the crates at selection. If all are empty the host skips this event, using another eligible event or normal service. Ordinary orders can still run out of ingredients. Once service begins, depletion does not reroll the special or grant food.

## Selection and variety

The initial prototype overrode an ordinary roll 25% or 40% of the time. This made the Day 3 special appear on 60% of standard Diner tickets but 50% in Banquet. The host now draws from a single weighted menu for each standard guest. The special starts at 50% on Day 2 or 62% on Day 3. After two consecutive featured standard orders the next standard guest must order something else. Other menu choices divide the remaining probability equally. Reservations, changing guests and VIPs neither consume nor reset this streak. The streak resets each shift. The public forecast never identifies a specific guest or promises a fixed order count.

## Matched comparison

[Compare-FeaturedDemand.csx](../../Checks/Compare-FeaturedDemand.csx) uses Unity's actual recipe prices and the live selection code. Each cell covers 3,000 eight-standard-guest shifts. The comparison rotates the reference dish equally and replays the same random inputs across conditions. Normal service tracks the same dish without a demand boost. Both event strengths are tested separately for each menu.

| Restaurant | Condition | Reference dish share | Distinct dishes per shift | Unsold of three prepared | Potential base sales |
| --- | --- | ---: | ---: | ---: | ---: |
| Diner | Normal | 33.10% | 2.88 | 0.72 | $213.21 |
| Diner | Day 2 feature | 44.24% | 2.89 | 0.20 | $213.77 |
| Diner | Day 3 feature | 52.22% | 2.83 | 0.06 | $213.45 |
| Bistro | Normal | 20.07% | 4.18 | 1.46 | $263.51 |
| Bistro | Day 2 feature | 44.23% | 3.84 | 0.20 | $264.38 |
| Bistro | Day 3 feature | 52.31% | 3.63 | 0.05 | $264.44 |
| Banquet | Normal | 16.78% | 4.62 | 1.69 | $300.05 |
| Banquet | Day 2 feature | 44.45% | 4.09 | 0.20 | $300.48 |
| Banquet | Day 3 feature | 52.67% | 3.81 | 0.04 | $300.13 |

These 27,000 simulated shifts assume every order is served, with no burns, timeouts, tips or purchases. Unsold portions equal the positive difference between three advance portions and actual requests for that dish. Preparation is more predictable but menu variety drops most in Banquet. Rotating every recipe equally keeps average potential sales close to normal. A shift featuring $15 Lumpia can still pay much less than one featuring $60 Pork Sinigang. Compare by dish at 3.5 before changing prices or quotas.

## Live checks and follow-up

[Unity Play Mode checks](../../Checks/Verify-Events.csx) passed 48 assertions. They cover repeated draws, timing, protected guests, both stock inputs, depleted ingredients, normal fallback and promotion of the results preview into service.

Host development logs emit a `[Demand]` line at closing. Featured counts cover standard admissions. Guests, sold dishes and menu-price sales cover all types. Unsold units count net raw withdrawals less ingredients in paid dishes, including burns, discarded items and unfinished food lost at closing. One pot dish consumes two units. Tests that inject plates without raw withdrawals cannot measure kitchen waste with this counter. Use ordinary shifts for the combined 3.4G trial. Ask whether the crew used the forecast, whether it caused overproduction and whether enough other orders still appeared.

Unity CLI built the Windows players. The [three-player check](../../Checks/Verify-Events.ps1) passed in both event orders on one PC. Each run withdrew one beef portion before a standard guest's request on the normal and featured days. The normal fixture requested Lumpia and the portion went unsold. The featured fixture used a fixed low roll to request Beef Tapa. The Waiter received the private slip, the Manager posted it and the crew completed the handoff. Repeating the delivery paid $40 exactly once. The forecast showed seven portions before the featured shift and all peers saw six after withdrawal. The host counted one unsold raw unit on the normal day and zero on the featured day.

The test stages a plated meal after withdrawing raw food. It checks accounting and delivery, not cooking speed or player profit. Initial timing and position checks timed out at the dining table. The driver now waits for both peers to reach the dining area before requesting delivery. Gameplay validation is unchanged. The successful runs exited without detected exceptions or assertions.
