# Event fairness and multiplayer

## What the crew sees

The price, ETA and pickup prompt at Restock now also appear on the player's service board. Any teammate can open the panel and confirm with Space. A paid box belongs to the team. A different player with empty hands can collect it. When that player opens a crate the board indicates whether it needs a refill. Walking away, opening another panel or changing days closes the old confirmation.

Confirmations refer to the shift and the current transaction. If two players act on the same offer, the first successful purchase changes the transaction number. A late confirmation for an earlier offer cannot buy another box. This applies to instant orders too. Unclaimed deliveries refund at closing before the quota check. A departure ends the run and clears its pending order. Players can regroup in the lobby and start over.

All roles have the timer reminder. The Waiter and Manager also hear short sounds for the briefing, pressure starting, payment and readiness. A ready sound marks the end of lunch, a delivered box or a working hob. The Chef uses the on-screen information. The countdown does not beep every second. Hob 1 shows a four-second ready notice after either repair path. No event cue identifies a guest's private order.

## Editor checks

Run each script via Unity from MainMenu in its own Play session. Stop Play Mode between checks.

- [Maintenance](../../Checks/Verify-Maintenance.csx) exercises 28 featured picks across the three menus and two event days using Banquet's live stock. It checks alternatives after two matches, eligibility and repeat protection, cue routing, price, transit, late orders, refunds, full hands, alternate cooking and free recovery.
- [Events](../../Checks/Verify-Events.csx) checks queue timing, protected guests, ingredient limits, announcement and promotion, recovery, last call and final results.

## Three-player Windows checks

Unity CLI built the development player. The runs use three hidden Photon players on one PC with simulated network delay. The driver positions players and supplies test orders. These checks exercise replicated state and validated actions. They do not measure audibility, navigation or how easily people notice a prompt.

| Check | Result |
| --- | --- |
| [Bistro purchases](../../Checks/Verify-Fairness.ps1) | Both remote players opened and confirmed the same $20 order. The Waiter paid, the Chef collected one box, and a stale pickup caused no further charge. The balance went from $60 to $40. |
| Departure during the next delivery | Chef and Manager kept their roles in the lobby. The Waiter rejoined and reclaimed the vacant role. All three saw a normal Day 1 with $0, no pending payment, no box and no stale prompt. |
| [Guest choice](../../Checks/Verify-GuestChoice.ps1) with `-DuringSpecial` | The Manager accepted a change during Dish of the Day. The redirected plate paid $15 plus one $20 tip. Keeping the next order paid base price. Plating closed the last offer. |
| [Reservations](../../Checks/Verify-Tips.ps1) | Normal and featured service each paid $40 plus a $20 tip. A deliberately late lunch-day delivery paid $40. Duplicate deliveries did not change the $160 total. An earlier run stopped after the Day 2 timer expired. The repeat used the same build and deadlines. |
| [Banquet maintenance](../../Checks/Verify-Maintenance.ps1) with `-FaultFirst` | All three peers reported the fault, paid repair, four-second recovery notice clearing and Day 3 delivery readiness. A $15 repair and one $20 box left $5. Full hands blocked another purchase. |

## Milestone questions

At 3.4G, ask each role independently what changed, what the team could spend, who adjusted first and what they would do differently. Can the Waiter find the terminal, can the Chef notice recovery during cooking, and can the Manager tell whether the box has been paid for? Record missed cues and duplicate trips. Compare repair and waiting decisions against the crew's earnings before adjusting prices.
