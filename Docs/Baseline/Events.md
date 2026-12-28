# Phase 3.4D.2 · Daily restaurant events

## Reading the shift

Day 1 runs normally. The first two results screens announce tomorrow's event, timing and effect beside profit and the stock reminder. Only the host starts the next day. The timer repeats the featured dish or counts down to lunch and its end. At last call the closing reminder takes priority. No new controls or advance knowledge of a particular ticket are needed.

| Standard guests only | Day 2 | Day 3 |
| --- | --- | --- |
| [Dish of the Day](Dish-of-the-Day.md), entire shift | 50% starting weight | 62% starting weight |
| [Lunch Break Crowd](Lunch.md), 2:25 to 1:45 remaining | Five opportunities, 37 seconds in line | Six opportunities, 34 seconds in line |

After two consecutive featured standard orders, the next standard order uses another recipe. The Chef can prepare ahead, but the Waiter still has to confirm the ticket and the Manager still has to coordinate the handoff.

Lunch uses the time a standard guest first reaches a counter spot. Walking in costs no patience. The queue reduction never carries into seated service. The host schedules a quieter interval from 1:45 to 1:20 remaining. Existing customers, change requests, reservations and VIPs keep their rules.

## Scheduling

The host selects from the current restaurant menu at results. Day 3 excludes Day 2's event. A featured dish requires multiple choices with plated prefabs. An unavailable menu, exhausted pool or invalid forced choice falls back to normal service. The host replicates the plan and promotes it unchanged at the next valid restart. Current and next plans include the day and dish. Timing comes from the existing shift clock. Final results never propose a fourth day.

All three restaurants can draw either of the two guest events. The numbers above are starting values. Phase 3.4D.3 compared featured demand and modeled waste against normal service. Phase 3.4D.4 introduced irregular lunch arrivals and a quieter interval. Bistro and Banquet can also draw [supplier delays and equipment faults](Maintenance.md). They require a usable terminal or a spare working hob respectively. The stronger Day 3 setting increases each event's own effect. Comparing difficulty across different events still needs crew data.

## Verification

Run [the Unity check](../../Checks/Verify-Events.csx) from an idle MainMenu Play session and stop after the completion message. The original Banquet run passed 25 assertions including 100 seeded schedules for each restaurant, both strength settings, menu eligibility, fallback, guest exemptions, reminder expiry, results text height, duplicate advance requests and final-day cleanup. The simulated draws exercise the rules directly. They do not measure actual orders served.

Run [the Windows check](../../Checks/Verify-Events.ps1) with a fresh Unity CLI multiplayer build and repeat with `-LunchFirst` to reverse the order. Development hosts can use `-dishFirst` or `-lunchFirst` to fix both days. Fixed dish trials select the first stocked eligible recipe. The clients request the opposite order to check authority. The test advances the clock and checks the replicated plan and HUD text. It does not assess readability on different monitors or whether the crew had time to read the announcement. Include those questions in the 3.4G milestone.

Both Windows sequences passed with three local Photon players and the Manager hosting. The Diner featured Beef Tapa before lunch in the first run and after lunch in the second. All peers agreed on results and live reminders. The Chef could not advance the day. Final results cleared the forecast. Both runs exited cleanly with no detected exceptions or assertions. The existing ClientNetworkTransform deprecation warning remains.
