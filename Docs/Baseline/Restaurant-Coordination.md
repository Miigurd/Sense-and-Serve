# Restaurant coordination

## What changes for the crew

**Diner, Day 1.** Keep the three starter dishes and the existing routes. The first customer makes a standard request. One shared prompt follows the call from the Waiter through dispatch to plating and delivery. The Manager can request a repeat. Once the crew accepts that first ticket, arrivals continue and the line holds its patience while the second call is locked. The first seated guest's food patience still runs. A sale or a missed first ticket releases the second call. The lesson does not repeat on Day 2. The third admitted guest still has the reservation.

**Bistro, Day 1.** The first order is Chicken Adobo. The next is a starter dish, so one person can gather ingredients for the pot while another works a hob. After the third guest's reservation, Pancit and Chicken Adobo compete for the same pot. The second and fifth arrivals get an earlier opportunity after 8–10 seconds, subject to the window, table and ticket limits. The shared prompts describe station capacity without announcing private dishes. The restaurant still has one board, one pot and two hobs. Later days use the usual menu and event rules.

**Banquet.** The first customer asks for Pork Sinigang on a normal day. Day 2 introduces the first restaurant event. Day 3 opens with a pair under the regular Day 3 event. The line uses variable arrival windows, including a 4–6 second gap between the pair. This is a ticket rule, so it does not draw a second event. The third guest remains a separate reservation.

The results screen announces the pair before Day 3. Both tickets carry a Pair label. The team can serve either first. Stage the second plate at the pass before the Waiter makes the first trip. The first correct delivery pays immediately and starts a shared 15-second timer. The second successful delivery before the deadline adds one $20 team tip. Missing the deadline or losing a guest ends only the bonus opportunity. Each successful sale still pays. A wrong plate cannot start the clock. Service ends at closing even if the timer has time left.

## Why 15 seconds is provisional

Unity measured navigation paths from Banquet's pass to the five table areas of 11.4, 7.7, 15.4, 12.0 and 11.8 Unity units. The two longest distinct legs total 27.4 units. At the player prefab's speed of 5 units per second that is about 5.5 seconds of uninterrupted movement. The 15-second window allows about 9.5 more seconds for turning, orientation, waiting for a clear route and interacting. These are navigation mesh estimates. A Waiter using sound cues and carrying one plate needs a human route trial before the window is final.

## Automated checks

- [Unity Play Mode](../../Checks/Verify-Coordination.csx) uses the scene's arrival system, order window, tables and scoring. The test supplies plated dishes directly at tables. The Diner check covers a missed relay, a repeat, marking and kitchen acknowledgement before opening two calls. Bistro tests the initial split, a reservation and overlapping calls for the same pot. With a raw dish on each hob at once, both were ready after 5.06–5.09 seconds. A third job still needs a player to clear a hob. This is a controlled capacity check. Human queue times remain unmeasured. In Banquet the live pair arrived 5.72 seconds apart. Serving the second ticket first and the other after the deadline preserved both sales.
- [Windows multiplayer](../../Checks/Verify-Coordination.ps1) uses three hidden Photon players on one PC with simulated latency. Run once normally and once with `-Late`. The driver supplies tickets, plates and player positions. The Waiter relays the private order, the Manager requests a repeat and posts it, and the Chef acknowledges. Both plates travel through the pass, one at a time. Both runs submit duplicate deliveries. The first sale pays $15. The on-time run finishes at $75 and the late run at $55. All three peers agree through results. The automated positions do not measure human walking speed.
- [Diner queue](../../Checks/Verify-Queue.ps1) uses real arrivals and an unattended first ticket. The queue filled without a walkout during the first ticket. After the missed order, two calls opened, the third was blocked, ordinary walkouts resumed and Day 2 reopened with an empty line.

## Combined 3.4G trial

- In Diner, compare the first successful handoff with a missed call. Which role noticed and how did the crew recover? Can they explain when the second ticket opens?
- In Bistro, compare one person doing all prep with a crew splitting it. Record time waiting for the pot, board and hobs separately, along with burnt dishes and completed orders. Do not add a station solely because a synthetic queue formed.
- In Banquet, record both table numbers and the time between deliveries. Ask each player what started the clock, why a bonus was paid or missed and whether they wanted another attempt. Recheck route times on the release layout.
