# Phase 3.4D.4 · Lunch Break Crowd

## What happens

Lunch takes the place of that day's featured dish. The host announces it before service. During the shift, the timer counts down to lunch, shows the queue adjustment and then reminds the crew to clear the line. There is no new button or extra reward.

| Shift clock | Normal Diner | Day 2 lunch | Day 3 lunch |
| --- | ---: | ---: | ---: |
| Opening until 2:25 | 2 | 2 | 2 |
| 2:25 to 1:45 remaining | 4 | 5 | 6 |
| 1:45 to 1:20 remaining | 1 | 0 | 0 |
| From 1:20 to close | 4 | 4 | 4 |
| Total opportunities | 11 | 11 | 12 |
| Standard queue time at lunch | 42s | 37s | 34s |

The host randomizes each arrival within its own window, keeping at least four seconds between attempts. On Day 2 one later opportunity moves into lunch. On Day 3 lunch gets one more. New arrivals pause for at least 25 seconds after lunch. Guests already walking can still reach the counter during that pause. The first post-lunch attempt occurs with 1:20 to 1:15 left. Last call appears at 0:38, doors close at 0:30 and service ends at zero.

All three restaurants use this schedule and a physical four-person line on lunch days. The Diner retains its usual natural schedule on other days. Bistro and Banquet retain their previous single-window pacing on other days. The queue extends left in Diner, right in Bistro and diagonally into Banquet's dining area to keep the tail on walkable ground.

## Patience and teamwork

A standard guest receives the lunch queue time only if they reach their first waiting spot during lunch. Walking in costs nothing. A guest already waiting at 2:25 keeps their budget, and someone walking in before 1:45 who reaches the line after lunch gets the ordinary 42 seconds. Moving forward never resets the clock. Reservations, changing guests and VIPs retain normal queue time. Standard guests still get 65 seconds for seated service.

- The Waiter can take the next order when a ticket and a table are available. A third open ticket is still blocked.
- The Manager can use the queue count, hold message and dispatch signals to decide when to prioritize a delivery over the window.
- The Chef can finish outstanding plates during the pause. Cooking, burning and all guest clocks keep running.

A full line loses the arrival. There is no invisible waiting list and no batch of delayed guests at the end of lunch. A person ordering still occupies a physical spot until they start walking to their table.

## Verification

[Clock checks](../../Checks/Compare-Lunch.csx) ran 1,000 seeded schedules per condition through Unity. The normal, moderate and strong cases had four, five and six lunch opportunities. Observed minimum gaps were 4.20, 4.06 and 4.04 seconds. The check also covered skipped arrivals, same-tick retries, the quiet interval and cutoff.

[Editor checks](../../Checks/Verify-Events.csx) used Banquet. Compressing all spawn gaps initially stranded one guest behind the others. With normal arrival spacing all four reached their assigned places. The test confirmed the protected reservation, free approach, queue budget, promotion, unchanged seated patience, skipped overflow, service resumption, last call and closing. The clock is advanced between test stages. All three layouts were checked for navigation paths, but only Banquet and Diner had live queue trials.

Unity confirmed complete navigation paths to all 12 queue positions. The final Banquet run passed 61 event assertions. Unity CLI built the Windows development players. Run [Verify-Queue.ps1](../../Checks/Verify-Queue.ps1) with a fresh build for each of `-Lunch` and `-LunchOnDayThree`. These Diner trials use standard guests plus the third-admission reservation, with live arrival timing and no staged dishes. The Manager hosts. The Waiter takes two tickets and attempts a third while both are open. The driver skips unrelated days and advances to results after service resumes.

Both three-player runs on one PC passed. All peers agreed on the two-ticket hold, four-person line, reduced queue budgets, walkouts and resumed admissions. The full line skipped one opportunity on Day 2 and two on Day 3. The next guests entered at 100.89 and 100.59 seconds respectively. Day 2 also reopened with an empty line on Day 3. No exceptions or assertions were detected in the players. The existing ClientNetworkTransform deprecation warning remains.

At 3.4G ask whether the pause allows a useful decision, whether any waiting guest seems stuck and whether the crew can distinguish a full line from two occupied tickets. Revisit timing by restaurant in 3.5. These tests do not establish player difficulty or earnings.
