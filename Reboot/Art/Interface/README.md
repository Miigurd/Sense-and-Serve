# Morning Service · Ticket and interaction study

[Run the preview](../../Station.md) · [Compare the unadorned station](../Station/README.md) · [Visual guide](../../Visual-Identity.md)

![Finish with two tickets and a placement-only card](Finish-1280.png)

The practice menu opens this study with **I**. The clocks stay at 00:42 and 01:16 for repeatable comparisons. The selection uses a double edge, a light paper fill and reversed text. Circle 07 and square 08 retain their positions. Only the immediate action appears beside the rail. Tab is a preview shortcut for changing roles. In the live session it still opens the sketch pad.

## What to inspect

| Prep choosing a main on 08 | Finish checking a mismatch on 07 |
|---|---|
| ![Prep choosing a main](Second.png) | ![Spoken tocino, actual tapa](Mismatch.png) |

The [second plate](Rice.png) has one scoop because the reviewer added one. Mirroring the placement card changes the diagram independently of food on the plate. The mismatch pairs Cook's manually selected word with a deliberately different main. Finish has to notice it. A message stays with its ticket. Switching cancels the send confirmation.

![Cook orientation](Cook-1080.png)

Cook sees orientation and controls. **H** leaves a [black frame](Dark.png). **R** plays the sample call, **E** names what is in the selected pan, and **Q** changes tickets without moving the pan selection. No timing meter, incoming text or food image appears here. Prep has no incoming sound. The [key guide](Help.png) lists manual choices. It has no access to the requested meal.

## Size comparison

| Camera | 1080 × 640 | 1280 × 720 | 1920 × 1080 |
|---|---|---|---|
| Prep | [Small](Prep-1080.png) | [HD](Prep-1280.png) | [Full HD](Prep-1920.png) |
| Cook | [Small](Cook-1080.png) | [HD](Cook-1280.png) | [Full HD](Cook-1920.png) |
| Finish | [Small](Finish-1080.png) | [HD](Finish-1280.png) | [Full HD](Finish-1920.png) |

At the original station distance the lower edge of the tray ran into the ticket strip and the plate touched the prompt. Only the sighted interface cameras move back 0.15 m and toward the front by 0.026 m. Compare [Finish before](../Station/Finish.png) and [after](Finish-1280.png). The pan, grip, tray and rim remain visible at the smallest size.

The study uses the game's Ink, Sun, Mint and Porcelain swatches. Live glyphs use Unity's built-in LegacyRuntime at 18 and 22 pixels on the base canvas. Production typefaces, adjustable text size, localization, the full cooking loop and network integration are outside this mockup. The local review actions do not score or send a real order.

## Reproduce

In the Game project, with Practice open on its own, run **Kitchen → Inspect breakfast station**, then **Kitchen → Render ticket interface**. The [editor check](../../../Game/Assets/Kitchen/Editor/Station/InterfaceCheck.cs) saves 14 frames under Game/Builds/Interface-Views and verifies ticket isolation, confirmation reset, food visibility, ink, lettering and the hidden Cook frame. The [camera overlay, state and controls](../../../Game/Assets/Kitchen/Runtime/Station) share the same rendering path with the Windows preview. Review the images before replacing this set.
