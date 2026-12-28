# Phase 3.4C · Earned tips

## Daily rule

Each restaurant announces one reservation at the start of each shift. The third customer admitted receives it. A skipped arrival does not count. This gives the crew two ordinary arrivals to organize service. A guest who abandons the line or leaves hungry takes the opportunity with them.

The reserved guest draws from the normal menu and has 65 seconds of seated patience. The first 30 seconds offer a $20 team tip. Travel to the window, waiting in line, ordering and walking to the seat cost none of that time. At exactly 35 seconds of patience remaining the tip has expired. A correct plate still earns its full menu price before the guest leaves or service ends.

The shared display announces the reservation, identifies the ticket once taken and shows the seconds left to earn the tip. Dispatch carries the same information. The notice never names the dish. The existing call, post and delivery rules still apply. No new input is required. A reservation cannot also receive a switch bonus.

Only the host validates the guest, table, dish, clock and payment. The host credits the sale and any tip together. A wrong plate cannot consume the offer. Repeating a successful interaction cannot earn a second payment.

## Verification method

- [Live Editor check](../../Checks/Verify-Tips.csx) uses natural arrivals in the Diner, advances the arrival clock and lets actual agents walk and wait. It checks both sides of the patience boundary, queue abandonment, subsequent admissions and day reset.
- [Three-player comparison](../../Checks/Verify-Tips.ps1) uses Windows development players with simulated delay. Run with a fresh check build and repeat with -Legacy. The Chef hosts. The fixture controls guest draws, prepares plates, moves players into reach and advances patience for the final delivery. The clients use the usual order, posting, pickup and delivery requests. Keep the same three recipes and timing in both runs.
- **Isolated draw comparison.** Across 1,000 seeds, hold eleven completed sales fixed by cycling $15, $25 and $40. Change only the guest rolls. The old 15% VIP multiplier generated $0–$340 in additional sales. The new on-time reservation generated $20 for every seed. This model isolates the multiplier and omits the old preference for expensive dishes, switch tips, stock costs and incomplete orders. It does not estimate real player earnings.

## Automated results · 2026-12-27

Unity ran the live Diner check. The announcement appeared before the reserved guest entered. The third admission alone received the reservation and retained all 30 seconds while queued. A walkout paid nothing and the next admission received no replacement. Day two reopened with a fresh announcement. The cutoff check awarded $20 at 35.01 seconds of patience and $0 at 35.00 and 34.99.

Unity CLI built the Windows players. Two three-player Photon sessions on one PC used the same staged orders. The first two guests were deliberately aged out each day to isolate the third guest's Beef Tapa. The values below are individual sale amounts, not normal shift totals.

| Day | Prior draw | Delivery | Old payout | Earned payout |
|---|---|---|---:|---:|
| 1 | VIP | On time | $120 | $60 |
| 2 | Standard | On time | $40 | $60 |
| 3 | VIP | After bonus expired | $120 | $40 |

All three peers agreed on each payout. Repeating the delivery produced no extra income. The new notice kept the dish private until posting. Both runs exited without detected exceptions or assertions. Existing warnings concerned the deprecated ClientNetworkTransform and a missing shortage icon glyph.

The staged comparison isolates the bonus. It cannot establish a human win rate, difficulty or the value of chasing a tip during a rush.

## Balance follow-up

Repricing the nine completed sales in each [historical timing run](Rhythm-Service.tsv) at menu price gives $240 per run before expenses. The old $320 total included one triple-pay Tapa. These runs used the older schedule, a fixed menu and automated routes.

At the Diner, two Tapa, two Tocino and one Lumpia per day yield $145 before spending. Three such days yield $435 against a $400 quota even without tips, leaving $35 for expenses. This is a feasibility example. The later restaurants have tighter margins. For example, at $35 net per delivery the $1,100 Banquet quota takes 32 deliveries without surplus or bonuses. Its existing 15-second schedule allows 33 opportunities across three days, and its last slot each day leaves only 15 seconds to finish.

Keep the current quotas for comparison. At **3.4G**, record when crews chase a reservation or let it expire to protect another order. Ask independently what remained payable. At **3.5**, compare matched full campaigns with and without earned tips, recording completed sales, carryover, shortages, spending and missed bonuses before adjusting quotas.
