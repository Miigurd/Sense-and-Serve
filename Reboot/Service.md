# Five-minute breakfast service

Open **Play-OnePan.cmd** from the extracted Windows folder and press **S**. In Unity, open the Practice scene in Game and press Play. **B** still starts one untimed plate. The [station guide](Plate.md) covers cutting, measuring, cooking and placement.

This build uses one local operator switching between workstations. The clock and both burners keep running while you change roles. Use [local crew mode](Crew.md) for separate stations and audio outputs. The next human trial is the integrated 3D prototype in Phase 3I.

## Working two tickets

1. Hear the first order as Cook. **Q** changes the selected ticket. **R** queues its private order again. A spoken ticket number always comes before the main, rice count and egg finish.
2. **F1** opens silent Prep. Choose a bin with **1 / 2**, click the three guides, hold and release **E** to measure and press **E** again to add the egg. **1 / 2** seals the selected ticket into a free left or right pan. The second call arrives at the first seal or 30 seconds after opening, whichever comes first.
3. **F2** returns to Cook and queues the selected order followed by the other open order. The selected ticket and the burner are independent. Use **1 / 2** for the left or right pan, **E** to check its actual contents and **A / V** to change heat. Flip with **F** at the double pop. Release with **Space** at the requested bell. A clunk means the output is occupied. Lower the heat and have Finish collect the previous batch, then try again.
4. **F3** opens Finish. Use **Q** to select the right plate, **A / V** to remove or add rice and **E** to collect or return the cooked tray. Choose rice, main or egg with **1 / 2 / 3** and click a plate zone. Check the ticket number and press **Enter** twice to send. **Backspace** cancels confirmation. Switching tickets or roles also cancels confirmation.
5. A replacement arrives ten seconds after a submission or expiry while arrivals are open. When a ticket expires its reserved plate clears. Cooked food moves to a shared queue. On a ticket with no active batch, Finish can press **G** to use the oldest saved batch. The kitchen never checks that it matches. The new customer judges the actual meat and egg timing against their request. Press **Delete** twice to discard a saved batch or **Backspace** to cancel.

The rail uses a circle and square to mark the two slots. It shows ticket number, time spent waiting, time left and location. A replacement always gets a new number. Each order has at most two minutes. New calls stop at 4:00 elapsed, with one minute left. Service closes at 5:00 elapsed. Expiry wins a tie with submission.

## Results

The first minute of waiting gets full credit. Waiting points fall to zero over the next minute. A miss earns nothing and counts as zero in the average. Clear the shift with at least four paid plates and an average of 75 or better. The report shows earnings, best plate, misses, the largest deduction and station averages for submitted plates.

**P** pauses both pans and the service clock. Losing focus pauses the game. **Esc** returns to the menu. After closing, **N** or **Enter** starts a fresh shift.

## Automated verification

Run `./Reboot/Test-Service.ps1` against source and repeat with `-UnityAssembly` after refreshing Game. The Windows check in `Reboot/Test-Player.ps1` drives the actual station handlers with simulated elapsed time. It verifies the private headset, a paid plate, pause, replacement, closing and restart. These checks do not measure human coordination or perceived difficulty.
