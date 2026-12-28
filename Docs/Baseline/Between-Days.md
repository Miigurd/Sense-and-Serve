# One between-day choice

## What the crew does

After Day 1 or 2, read tomorrow's event and discuss one question. What would we do differently tomorrow? The host can select a benefit, switch to the other one, click the selected button to undo, or start immediately without choosing. The selection is visible to everyone. Starting the next day locks it in. There is no fee, vote, extra screen or required input.

| Option | When it might help | Limit |
| --- | --- | --- |
| Extra stock | A special is likely to drain a crate before a delivery arrives. | One portion of the named ingredient, even on a full shelf. It cannot supply the other ingredients in a recipe. |
| More time | The Chef expects to be busy elsewhere when the first dish finishes. | The first dish to finish cooking on any hob or pot gets three extra seconds before burning. Taking it off immediately spends the benefit. |

The host offers the scarcest ingredient in the featured recipe, or the scarcest ingredient on the menu on other days. Ties use prefab name order for a stable result. The preview describes ordinary carryover before the optional portion. The live stock count includes the portion. It is taken first and stays temporary if returned. A paid refill replenishes ordinary capacity. Unused benefits expire before the next forecast. Day 1 and the final results have no selection to apply.

The first completed dish consumes the shared warning extension. Cooking speed stays the same. The countdown and red progress bar use the longer burn window. Putting cooked food back on a hob does not claim another extension.

## Automated verification

- [Unity Play Mode check](../../Checks/Verify-Prep.csx) ran twice from MainMenu in Banquet, once with a hob finishing first and once with `potFirst=true` for Chicken Adobo. Both passed. The results text fit the available space. Undo, stale choices, duplicate starts, temporary stock, return and expiry passed. The first dish remained edible beyond the usual window, then burned. The second dish received no extension.
- [Three-player check](../../Checks/Verify-Prep.ps1) used a fresh Unity CLI Windows development build with simulated delay and a Manager host. Both clients were unable to change the decision. Everyone saw the same host selections and undo. Beef Strips went from eight to nine, then to eight when the remote Chef took one and back to nine on return. The extra portion expired at closing. The Day 3 warning benefit expired unused with no further offer.
- [Event regression](../../Checks/Verify-Events.ps1) passed with `-LunchFirst` and both choices skipped. Normal stock carryover, ticket privacy, the $40 featured sale, final results and host accounting passed.

The network checks run on one PC with hidden players and invoke button actions directly. They cannot establish whether real crews notice the buttons, enjoy the decision or prefer one option.

## Combined 3.4G trial

Before starting, ask what the team plans to change. Record the event, choice or skip, time spent deciding and which role proposed it. After service, ask what actually changed, whether the portion was used or the extra seconds helped, and which alternative they would take next time. Compare different events and crews. Remove the choice if one answer dominates, crews routinely ignore it or it slows replay without prompting a useful discussion. The three-second value is provisional.
