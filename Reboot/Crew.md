# Crew guide · Phase 3F.3

The goal is to find out whether three people can coordinate a five-minute breakfast shift while relying on different information. Use one Windows computer and keyboard per player, a mouse for Prep and Finish, and separate headphones for Cook and Finish. Seat players out of sight of one another's screens. The game uses each computer's default audio output. No microphone, online account or external chat is needed.

## Play an online shift

Use the same Phase 3F.3 build on all three computers. Older lobby builds use a different room version. The online game uses the same controls as LAN.

1. Extract the same Windows build on each computer. Open **Play-Crew.cmd** or press **C** at the practice menu. At the station screen, press **Tab** to switch from LAN to Online.
2. Cook presses **1**, chooses a nearby region with the left and right arrows, then presses **Enter**. Wait for the room to open. Press **C** to copy the eight-digit code and share it privately with both teammates. Anyone with the code can claim an open station.
3. Prep presses **2**. Finish presses **3**. Type the eight digits or paste with **Ctrl + V**, then press **Enter**. The code sets the region automatically. No IP address is needed.
4. Check that all three stations say **Joined**. **B** cancels setup, leaves a guest seat or closes the room for everyone if Cook presses it. If a seat is taken, press **B** to choose another. If the room is gone, ask Cook for a fresh code.
5. Once all three stations show **Joined**, Cook presses **Enter**. The room closes to new arrivals and the five-minute clock starts. Cook can pause or resume with **P**. Cook hears the order, Prep works silently and Finish sees the layout. Use the signals below.
6. At the results screen Cook can press **Enter** for a fresh shift with the same seats. During online play **Esc** leaves the shift and returns to station selection. If Prep or Finish loses connection, **keep the game open**. Once Cook detects the loss, the shift pauses for up to 60 seconds. The same game window automatically reclaims the seat. Check the ticket and your hands before repeating an interrupted action. A manual pause still needs Cook to press P.
   - The code alone cannot reclaim a seat during service. Closing a guest window or leaving with Esc gives up its key. Cook can end the wait with Esc.
   - If Cook loses the room or the wait expires, everyone returns to station selection with their last confirmed payment total. Create a new room for a fresh shift. Totals are for that shift only.
7. At station selection, **Tab** switches between Online and LAN. **Esc** exits.

## Play a shift on LAN

1. Put all three computers on the same trusted private network. Extract the same archive on each. Select headphones before launching. **Play-Crew.cmd** opens the lobby. **C** from the regular practice menu also works.
2. Cook presses **1**. Check that the suggested address is the computer's IPv4 address on the shared network. Edit with Backspace if necessary. Press **Enter** to open the room. Share the address and six-digit code privately with both teammates.
3. Prep presses **2**. Finish presses **3**. Type the host address, press **Enter**, type the code and press **Enter** again. **Tab** changes field. **B** changes setup. Each seat can join only once.
4. When both stations show ready, Cook presses **Enter**. The first order is private. Only Cook hears customer calls. Finish hears kitchen activity and warnings. Prep hears nothing from the game. Check for sound spilling from another player's headphones before counting a trial.
5. Cook presses **P** to pause or resume everyone. **Esc** quits the crew player. After a shift, agree whether to rotate, physically change seats and have Cook press **Enter** to start the next shift. Switching machines keeps the same local connections.

The room uses TCP port 38473 on the selected address. Use only a trusted local network. The room code is a join check and traffic is unencrypted. Do not expose the port to the internet. If a connection fails, check for a duplicate seat, a mistyped code or an isolated guest network. **Enter** retries and **B** returns to setup. The host pauses on detected guest loss. Rejoin the same seat within 60 seconds and have Cook press Enter to resume. After that the shift ends unranked. If Cook exits, open a new room.

## Moving around the kitchen

Everyone needs the same Phase 3F build. Earlier versions cannot share the new pan state. Use **Play-Crew.cmd** for the live shift. The G and I shortcuts in practice remain separate art studies.

- **Walk** with the arrow keys or **W A S V**. D also moves right. Prep and Finish move relative to their view. Cook's up arrow still points toward the rear wall. The striped mats are behind each counter. Players can cross paths. Tables and walls stop movement.
- **C** starts work on your own mat. Press **C** again to walk. Prep begins by the storage bins on the left, Finish by the serving hatch on the right and Cook by the rear stove. Everyone starts in walking mode, close enough to press C immediately.
- **Prep and Finish** look around with the mouse in first person. Press C at your station to look down at the worktop and free the pointer. Press C again to resume walking and mouse look. A and V operate the station while focused. Help and the sketch pad also release the pointer.
- **Cook** can press **1** or **2** anywhere to return directly to the left or right pan. Listen for one low knock or two high knocks. **Home** returns to the selected burner. **F2** hides or restores the orientation screen. Walk with arrows after leaving the stove. Q changes tickets independently of pan selection.
- **/** toggles controls. Help and walking leave the service clock, orders and burners running. Cook can pause everyone with P. Keep communicating while moving.

## Carrying and handoffs

- **Q** selects the ticket you want to handle. Its rail entry shows the carrier, station or shared bay. Changing tickets leaves your hands as they were. You can carry one item.
- **E** lifts or sets down the selected item within reach. Cook uses **G** for handling so E can still inspect the pan. The prompt changes with your position. There is no need to aim at a tiny handle.
- **B** passes your selected item directly to the nearest teammate within reach. Their hands must be empty. If a handoff fails, the item stays where it was.
- To leave an item for later, approach either half of the central counter and set it down. Select that ticket and lift it again from the indicated bay. A teammate can collect it too.
- The stove has a blue input and green output beside each pan. Approach the left or right half **as seen from the aisle facing the stove**. Check the prompt before loading. If an input is full, move to the other side or wait. Cook can use 1 or 2 to reach that pan without walking.
- A dropped connection freezes hands and trays with the rest of the shift. Rejoin the same seat. If a ticket expires, raw food clears and cooked food goes to the saved queue.

## Communication

Every message is manually selected. The game never fills in the request for you. Use **Q** to change your own ticket. Messages use that ticket's number. **1 / 2** as Cook change burners independently.

| Detail | Tapa | Tocino | One | Two | Soft | Firm | Repeat? |
|---|---|---|---|---|---|---|---|
| Number row | 3 | 4 | 5 | 6 | 7 | 8 | 9 |

- **Cook to Finish** · Press a number for each detail you want to pass on. **0** clears your selected ticket's message. You can replay the private call with **R**.
- **Finish to Prep** · Hold **Shift** while using the number row. **Shift + 0** clears the gesture message. **Y / N** nods or shakes. Hold **Tab** and draw with the left mouse on the shared pad. **Tab + Backspace** erases it. Prep holds **Tab** to look. The sketch persists across tickets until erased or a new shift begins.
- **Prep to Cook** · Use the same number row to send a spoken word. Ask for a repeat or check an ingredient. Cook hears the actual tray contents on loading and can inspect again with **E**.
- **Finish to Cook** · **J / K** give a heads-up or urgent signal on the left, **U / I** on the right. Nothing checks whether the warning is accurate.

Example for an announced tocino order with two rice and a firm egg. Cook chooses 4, 6, 8. Finish sees that message, points Prep toward tocino with Shift + 4, then prepares two rice. Prep can send 4 back to Cook as a verbal check. Try your own shorthand as the shift gets busy.

## At each station

**Prep** · At the bins press **C** to work. Click the meat bin or press **1** for tapa or **2** for tocino. **Backspace** returns unused meat at storage. Click the board or press **E** to set down the meat. Aim at each gold line in turn and click to cut. Your aim counts. Hold the mouse button on the scale, then release at the gold mark (100 for tapa, 120 for tocino). Click the egg cup and then the tray to seal and lift. You can also use **E** for those steps, aiming with the mouse for cuts. Leave with **C**, walk to a stove input and press **E** to load it. You can also pass the tray to a teammate. Only Prep can remake a raw batch with **Backspace** at the board, while holding it at Prep, or beside its loaded input before heating.

**Cook** · Verify the real main with **E**. Use **V** twice for medium, **A** to lower. **F** flips at the double pop. **Space** releases at the short bell for soft or long bell for firm. A clunk means the output is full. Turn off heat while Finish collects. **H** gives crew controls. The left pan uses one low knock, the right two high knocks.

**Finish** · Walk to the released tray at the stove, press **E** to lift, carry it back to Finish and press **E** to put it down. Use **C** at your mat. Click the rice cooker or paddle to scoop. Right-click either to remove a scoop (**V / A** also works). Rice waits on the paddle until you place it. Click the main or egg on the tray to select it. You can also choose **1** rice, **2** main or **3** egg. Point at the left, center or right of the plate and click to place. Select again to move a piece. Click the gold service bell or press **Enter** to check, then again to send. **Backspace** cancels. To return a tray, **E** lifts it from Finish and clears the main and egg placements. Carry it back to its original output and press **E** again. Only Finish can discard a cooked batch by pressing **X** twice while holding it at the focused Finish station. **G** reuses saved food on an empty ticket. **Delete** twice discards saved food.

The [service guide](Service.md) has deadlines and scoring. Its single-operator station switching applies only to the S practice mode. In a crew room each player stays at one station.

## Phase 3C playtest outcome

The crew found this prototype good enough to move forward and asked to try movement, physical interactions and visuals together. Phase 3C is provisionally accepted. Save the remaining listening and crew measurements for Phase 3I.

## Phase 3I human trial checklist

1. Use the [listening guide](Listening-Trial.md) in **Play-OnePan.cmd** for the deferred solo, mono and overlapping call blocks. Keep scores per person and listening condition. Return to the crew launcher afterward.
2. Run a warmup before scoring. Deliberately choose a wrong main, catch it before heating and remake it. Try a wrong cooked batch, then a blocked output. Confirm that Prep cannot hear the call, Finish cannot see the requested egg, and Cook gets no visual doneness cue.
3. Run three trios through three full shifts each. Rotate seats every shift so everyone tries every role. Avoid outside voice or text chat. Record the trio, player codes, station assignment and listening setup separately.
4. During a shift, **hold L only while you have no useful action available**. Release it when work becomes possible. Thinking, planning or voluntarily waiting is separate. Cook's computer saves **%USERPROFILE%\AppData\LocalLow\DefaultCompany\Sense and Serve\crew-trials.csv** after a completed shift. It includes shift totals, blocked releases, remakes, marked seconds and counts of marked stretches over 15 seconds. No audio is recorded. Flag more than 60 seconds or repeated long waits. Missing marks cannot establish that there was no forced idle time.
5. Ask privately after each rotation. Which role would you play again? What decision saved a plate? What kept you waiting? Which message, sound or visual did you miss? Was the pressure enjoyable or confusing? Would you volunteer for another shift?

In the 3D kitchen, also ask where players lost their bearings, which handoffs were hard to see or hear, and whether they could identify each food stage. Ask Cook how reliably they could return to the correct pan. Record a specific moment when movement or communication helped or hindered the team.

Keep technical failures separate from player mistakes. A successful automated run does not satisfy the human trial.
