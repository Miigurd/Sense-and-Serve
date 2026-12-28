# Phase 3.4B · Guest choice and plate redirection

## Service rules

A guest who previously forced a change can ask once, three seconds after the Waiter takes the order. An offer lasts up to 12 seconds. No offer starts with less than 32 seconds left in the shift. The final 20 seconds are reserved for finishing service. These are trial values.

The guest prefers a different eligible plate already at the pass. Otherwise the host chooses a different menu item. A finished plate matching the original anywhere in the room suppresses or closes the offer, including one in the Chef's hands. This conservative rule can suppress a request when two tickets share a dish. The host rechecks on acceptance.

| Decision | Result |
|---|---|
| Keep or let the timer expire | Preserve the order, posting and food patience. A correct plate earns base price. |
| Accept | Keep the ticket number, issue a new request to the Waiter, clear the previous posting, route and replies, and restore at least 65 seconds of food patience. The shift clock still applies. |
| Deliver the replacement | Pay the dish price and a shared $20 tip once. No reward at acceptance. |
| Guest times out | Lose the sale. No additional $30 deduction. |

The Manager sees the proposed alternative, not the private original. Acceptance never posts a recipe automatically. The Waiter can speak or relay again. The Manager posts the new dish and may redirect a matching plate. Routes are advisory. A changed ticket does not destroy a plate, move a player or override the actual serving check.

## Crew guide

Use the [host guide](../Playtests/3.4B/Host.txt) and distribute one sheet per player. [Waiter](../Playtests/3.4B/Waiter.txt) · [Chef](../Playtests/3.4B/Chef.txt) · [Manager](../Playtests/3.4B/Manager.txt).

Compare one staged shift per launcher in randomized order. Follow with ordinary service before rehearsing any missed branches. Record each role's effort, enjoyment and clarity independently. Ask what changed the team's plan and how players recovered. Keep prompted decisions separate from voluntary decisions.

**Human results deferred to 3.4G.** Use this guide for targeted follow-up after the combined free-play round. Record the reason for each decision, plate destination, payout, wasted food and any missed cues. If an option never appears or the crew always makes the same choice, report that directly. The earlier design discussion identified cognitive load as a potential source of fun. Use this trial to find out which decisions each player values.

## Reproduction

Use [the Editor check](../../Checks/Verify-Choice.csx) in a fresh MainMenu Play session. It advances the arrival clock and exercises the queue with live agents. The [three-player check](../../Checks/Verify-GuestChoice.ps1) uses development players with simulated network delay, a Chef host and a remote Manager. Use a fresh Windows check build for each run. Pass -Forced for the older behavior. The staged tests use real orders, network requests and delivery validation with prepared food.

## Automated results · 2026-12-27

Unity ran the live Editor check. Both the front guest and follower kept the full 42 seconds on approach. Both counted down after reaching a spot. The follower advanced without a reset and a later guest walked out. The Manager saw the proposed alternative in Dispatch. Silence preserved the original through half patience. Timeout left the test balance unchanged.

Unity CLI built the Windows players. Two separate three-player Photon sessions ran the same opening orders with the Chef hosting and a remote Manager. The forced comparison changed Beef Tapa to Lumpia at half food patience and kept the pass plate. In the optional run the host's attempt to approve as Chef failed, the Late reply arrived, the Manager accepted, and a replayed posting failed. The original plate remained routable on the pass and in the Waiter's hands. Repeating delivery earned $35 once ($15 sale and $20 tip). Keeping Tocino brought the balance to $60. Plating the fourth guest's original closed the offer, and timeout left $60. Both sessions reopened cleanly and exited without detected exceptions or assertions. The old ClientNetworkTransform deprecation warning remains.

These checks used staged orders and simulated network delay on one PC. They do not establish that both choices are attractive in ordinary service. The crew comparison remains open.
