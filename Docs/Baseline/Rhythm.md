# Phase 3.4A · Rhythm and last call

**Current build** · See [Natural flow](#natural-flow) for the Phase 3.4A.1 retest. The three launchers below describe the earlier comparison only.

## Run the crew comparison

Use the same Windows development build on all three machines. Keep the same host and roles for a comparison. Play Level 1, day one in a fresh room each time. Only the host uses the trial launchers. Joiners open Kitchen.exe normally. W, A, S and V move the character. D also moves right.

1. Play **Host A** and **Host B** in either order. Reverse the order for the next crew. Avoid telling the players the timing pattern. Record each person's answers immediately after each shift.
2. Compare **Host B** with **Host C** separately. Reverse that pair for another crew. Keep the menu, role assignments and tactics comparable. If no one was blocked, leave the effect of waiting undecided.
3. In a separate stress check, let the last order tie up the window briefly. Clear the window while a seat is available. Try to serve the final guest and record the time remaining. No manual clock changes are needed.

### Ask each player independently

- At what times did the shift feel busiest? Mark them on a line from 0 to 180 seconds. What did you do when the pressure eased?
- When did you first notice last call? What did you think it meant? Did the next message change your plan?
- Which shift would you replay and why? Describe a moment when a teammate made a difference.
- **Waiter** — Did you have time to return to the window after a delivery? Could you distinguish the closing cue from the pass bell?
- **Chef** — Did you use a quiet period to prepare, restock, check a ticket or wait? Were the final orders possible without guessing?
- **Manager** — When did dispatch change your team's priorities? Did a delayed guest help or disrupt recovery?

Keep the following notes for each run.

| Trial and order | Role | Busy times | Use of lull | Last call noticed | Last dish served with time left | Score | Confusion or idle time |
| --- | --- | --- | --- | --- | --- | --- | --- |
| | | | | | | | |

## Facilitator notes · Read after the comparison

The host’s clock is authoritative. Level 1 has a 180-second day and nine admission opportunities. Levels 2 and 3 retain their configured interval. Ordinary Level 1 uses waves with one waiting reservation and the existing random guests. The comparison launchers use a matched deck for each scheduled slot. The fixed order is Lumpia, Beef Tapa, Tocino, Lumpia, Tocino, VIP Beef Tapa, Lumpia, Beef Tapa and Tocino. Missing a slot does not move its order to the next one.

| Host | Development flags | Arrival rule | Blocked slot |
| --- | --- | --- | --- |
| A | `-rhythmTrial -steadyArrivals -skipBlocked` | Every 16.75 s from 8 through 142 | Skip |
| B | `-rhythmTrial -skipBlocked` | 8, 28, 48, 60, 72, 98, 118, 130, 142 | Skip |
| C | `-rhythmTrial` | Same as B | Hold one |

The comparison keeps the endpoints, count and full-deck value equal. The first pressure cluster is 48–72 s, followed by a 26 s gap. The second cluster is 118–142 s. Check whether players notice this pattern without coaching. There is no adaptive difficulty.

The host requires an empty order window, a free seat and room under the two-ticket limit. One pending reservation can retry while blocked. Later opportunities cannot pile up behind it. At the cutoff a pending reservation expires without a spawned guest or a patience penalty. Existing orders, payment and the normal deadline still apply.

**Timing basis.** The slowest paid route in the [baseline](Service.tsv) took 16.55 s from entry to eating (59.98 to 76.53). That includes the walk to the window, order, seating, preparation and delivery, some of which overlap. Reserving another 11.44 s, the longest measured order-to-payment interval, gives 27.99 s. Round up to 30 s as a trial margin. Last call begins at 142 s (0:38 left). Admission stops at 150 s (0:30 left). This allows just under eight seconds for the last slot to clear. A payment before the deadline counts even if the guest finishes eating later.

**Quota check.** At current prices the matched deck is worth 3 × $15 + 2 × $40 + 3 × $25 + $120 = $320 on day one. The $400 target is cumulative over three days. Without penalties or bonuses, five standard $25 dishes per day would yield only $375, six per day $450. Never interpret one trial's score as campaign balance.

Development host logs use `[Rhythm]`. A slot number of zero means no admission on that update. Blocked seconds measure the union of periods from a blocked opportunity until capacity reopens or admissions close. They do not count overlapping waits twice. Compare admitted, recovered and lost slots separately from payment. Keep raw logs private and share only the relevant counts.

## Automated checks

- [Scheduler matrix](../../Checks/Verify-Rhythm.csx) runs the production scheduler in the Unity script evaluator. Apply the same three closed intervals to all four settings, from 59 to 64, 117 to 132 and 142 to 149.8 seconds. The counters measure from the affected arrival, not the start of each interval.
- [Clock and HUD](../../Checks/Verify-LastCall.csx) runs with a solo host in MainMenu Play Mode. It advances the clock deliberately to exercise boundaries and reset. Stop Play Mode when the report finishes.
- [Multiplayer route](../../Checks/Verify-Rhythm.ps1) runs three headless Windows players from a fresh development build. Supply the timestamp with `-Build`. The default FinalRoute injects an admission block for the last slot until 149.8 s. Only the automated host sees this block. The players walk and interact in real time. The Steady, Waves and Deferred variants omit the artificial block.


## Findings before crew review

![Recorded arrival-to-payment times](Rhythm-Service.svg)

[Download the 27 guest observations](Rhythm-Service.tsv). Arrival timestamps in the trace use the latest frame sample, so they may precede the scheduler log by about one frame. Waiting marks reaching the order window. The final column is cumulative team profit after payment.

| Three-player run | Paid | Score | Guest 5 window wait | Guest 9 window wait | Final payment |
| --- | ---: | ---: | ---: | ---: | ---: |
| A · Steady, skip | 9 | $320 | 0.13 s | 0.13 s | 158.23 s |
| B · Waves, skip | 9 | $320 | 2.86 s | 2.73 s | 161.11 s |
| FinalRoute · Waves, forced final hold | 9 | $320 | 2.76 s | 0.13 s | 166.13 s |

In A the next guest always entered after the previous payment. In B, slots 4, 5, 8 and 9 entered before the preceding delivery. The interval from payment 5 to arrival 6 rose from 0.59 s to 6.89 s. This is a gap between orders, not a measurement of downtime for each role. Neither A nor B encountered a blocked admission. The forced hold is a separate test of the cutoff, not a comparison of natural deferral rates. All runs used three independent headless clients, a Manager host and the same dish sequence. The clock status replicated, scores agreed, day two reopened and all clients exited cleanly.

The scheduler matrix passed 962 assertions across eight scenarios and extra boundary cases. Unblocked tests admitted nine in every configuration. The following capacity closures were simulated and do not predict player scores.

| Pattern during simulated blocks | Guests admitted | Opportunities lost | Recovered | Blocked seconds |
| --- | ---: | ---: | ---: | ---: |
| Steady, skip | 7 | 2 | 0 | 14.5 |
| Steady, hold one | 9 | 0 | 2 | 14.5 |
| Two rushes, skip | 5 | 4 | 0 | 25.8 |
| Two rushes, hold one | 8 | 1 | 3 | 25.8 |

The 130 s slot was lost while the 118 s guest was waiting. At 132 s only the older guest entered. Holding a guest recovered opportunities without shortening the actual congestion. A separate test released the window at exactly 150 s and admitted nobody.

In the three-player FinalRoute check the ninth guest was held from 142.00 until 149.81 seconds. The host observed the guest waiting to order at 154.95, ordering at 155.08, seated at 164.66 and paid at 166.13. The crew earned $320 on nine deliveries. The last payment had 13.87 seconds to spare. Players moved by the game's normal input, interaction and cooking paths. The test deliberately delayed the final admission and used a known menu. It cannot establish what an unfamiliar crew can do.

The Editor boundary test separately left the first guest at the window and advanced the host clock. One pending slot expired, the existing guest stayed, service remained available until the deadline and the next day reopened without a pending guest. The live countdown uses whole seconds rounded up so it does not display 0:30 or 0:00 prematurely.

Human decisions remain open. Retain a wave schedule only if players can identify the rushes and describe useful recovery time. Check whether holding one improves recovery or makes the next rush less manageable. Do not tune campaign targets from automated play alone.

## Phase 3.4A crew playtest

The crew found that leaving an order untaken stopped later customers from appearing. That made the rush feel avoidable. They wanted independent arrivals with natural variation rather than an obvious fixed interval. The report did not include scores, role-level timing or a preferred comparison arm. Treat the previous timing runs as technical baselines only.

## Natural flow

Level 1 now rolls eleven opportunities on the host each day. The first two arrive at 5–10 and 19–27 seconds. Two groups of four arrive at 38–71 and 107–142 seconds, with one guest at 88–97 seconds. Within each group, individual arrival windows leave at least four seconds between guests. This is a pacing experiment. Revenue and difficulty cannot be compared directly with the nine-guest trials.

Four people fit along the counter, including anyone giving an order. A full line turns away an arrival. There is no hidden reservation. The Manager sees the number still waiting, including guests on the way. Hold means the front guest needs a seat or ticket to free up. The Manager still rings manually. Only the front guest at the window can order. They keep that spot through their eight-second conversation. The next guest then steps forward.

The playtested build gave each guest 42 seconds from entry to start ordering. Moving forward preserves the remaining time. A guest who runs out walks back outside without opening a ticket. Their lost sale is the consequence. Seated patience and the two-ticket limit are unchanged. Last call still appears at 0:38, entry closes at 0:30 and guests already inside can continue until the shift ends.

### Verification · 2026-12-27

- Unity inspected Level 1 and found complete paths from the entrance to all four positions. The live [Editor check](../../Checks/Verify-LastCall.csx) exercised 1,000 seeded schedules, placed four guests at the counter without taking any orders, rejected a fifth arrival and prevented a guest from cutting in. A player-width capsule cleared the aisle from the east opening to the west table with all four guests standing. The check advanced the clock to confirm last call, closed doors, the deadline and a clean next day.
- The [three-player check](../../Checks/Verify-Queue.ps1) used the Unity CLI Windows build and a Manager host with independent Waiter and Chef clients. The first guests entered at 5.73 and 22.98 seconds. All three saw the same guest advance. A third ticket was blocked while two were open. The line reached four, a walkout replicated and the new day started empty. The driver ended the shift early after the walkout. No client exceptions or assertions were detected.
- The Windows development log still prints the old comparison flag for deferral in the closing summary. The source now logs the active schedule setting. The measured full-line test confirmed zero pending reservations. Existing warnings concern the deprecated ClientNetworkTransform component and a missing shortage warning glyph. Track both in the project cleanup and UI pass.
- The screenshot showed the same prototype guest model repeated across the line. Check visual variety, gesture readability and moving traffic with a crew. The automated checks do not establish whether the rush feels natural.

### Phase 3.4A.1 crew result

The crew found the independent arrivals more natural and enjoyable. They asked for the patience clock to start when a guest reaches their place in line. Keep the arrival pattern. Exclude the walk from the entrance, including for a guest who goes straight to the window. Preserve the countdown when advancing. Verify this adjustment automatically before the guest-choice trial. No quantitative or role-specific results were reported.

### Queue timing correction

The first occupied spot now starts the 42-second clock. The approach costs nothing even when a guest is targeting the front. A guest who has started waiting continues to spend patience while moving up. The Editor verified the first and second spots, promotion and a real walkout. See [the automated check](../../Checks/Verify-Choice.csx).

### Crew retest

Use the same build for everyone. Open Kitchen.exe directly and choose the usual three roles. Use a fresh Level 1 room for each run.

1. Play one normal shift. Each person should note when the restaurant felt busiest and whether they had time to catch up.
2. Start another shift. Leave the first guest at the counter until someone joins them. Take the first order and watch the next guest advance. Try to take a third order while two are active.
3. Let a waiting guest leave, then resume service. Carry a plate past the line to the far table. Check the last-call cues and the empty line on the next day.

Ask the Manager whether they could tell when to ring or hold. Ask the Waiter whether they could reach the tables and tell when to revisit the window. Ask the Chef whether the workload changed in waves. Ask everyone whether waiting felt fair, whether arrivals felt predictable and whether ignoring the window still helped. Record any stuck guest, blocked route or disagreement between screens with the role and time remaining.
