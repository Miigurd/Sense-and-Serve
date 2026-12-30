# Sense and Serve · Visual identity v1.0

**Morning Service** is the working name of the visual direction. The game title remains **Sense and Serve**. The selected direction is late-1990s low-poly 3D set in a Filipino silogan at the start of the working day.

[Roadmap](Roadmap.md) · [Art review checklist](Art-Review.md) · [Editable reference sheet](Art/Morning-Service.svg) · [Food and interface sheet](Art/Kitchen-Details.svg) · [Importable palette](Art/Morning-Service.gpl)

![Crew shape studies, tocino breakfast and 24 master colors](Art/Morning-Service.svg)

## What the player should recognize

Warm sunlight cuts across a cool green counter. A chipped blue enamel rim frames two scoops of rice. A striped towel swings as Cook reaches for the second pan. Finish has already put the paddle down to ring the bell. Those are the details that should identify this game in a small screenshot.

The retro concept established the direction. It is a composition study. Rebuild the forms from measurements and actual kitchen references. Do not project its pixels onto models, trace its anatomy, or sample its surface noise. The illustration's front-facing lineup, glittering pork, uniform speckle, sharp elbow bends and shout-like expression for Finish all need revision. In play, people look toward a teammate, a tool or their work. Finish signals with gaze, hands, posture and the bell.

**Decision boundary.** The project owner selected retro. This document sets the production defaults for that choice. The diagrams are drawn studies. Compare dimensions, budgets and camera settings with the [first Unity build](Art/Station/README.md). Record any change with a comparison at gameplay distance.

## 1 · A particular place

Set the first kitchen in a small, frequently used neighborhood breakfast counter. The opening shift has just begun. The crew has cleaned the work surfaces, stacked bowls beside the rice cooker and put vinegar and chili near the serving hatch. The room has a past, but the food and food-contact surfaces look cared for.

| Landmark | Use and appearance |
|---|---|
| Prep, left | Long wooden board with three replaceable guide marks. Slatted window on the left. Store the two ingredient bins separately so their lids and profiles remain visible from the approach. |
| Cook, rear | Dark double burner below a shallow metal hood. Two separate landing areas. A short and a double raised mark echo the left and right knocks. Keep every handle clear of the other burner. |
| Finish, right | Blue-rimmed plates, broad white rice paddle, sauce shelf and a scalloped red awning at the hatch. Bell sits inside the reachable edge. Keep the arm path clear of the plate. |
| Center | Low shared counter with green tile on the customer-facing side and a quiet worktop. Leave open space behind hands and trays. |
| Background | Use grouped shapes for louvers, distant foliage and roof edges. One personal detail per station in the first pass. No blanket grime, decorative flags, arbitrary writing or wall-to-wall props. |

Use a **double enamel line** as the repeating visual motif. A broad dark rim and a fine inner stripe appear on crockery, the counter trim and selected ticket borders. Reserve the circle and square for the two ticket slots. Avoid repeating those symbols as background decoration near the rail.

Before modeling a new real object, collect a front or side reference and a second view that explains how it opens, rests or is held. Record the object's purpose and the reference source. Check local words and spelling before lettering signs. Use original artwork and editable text.

## 2 · Palette and light

The [24-color palette](Art/Morning-Service.gpl) contains the exact sRGB swatches. Use it for base paint, icons and UI. Lighting may create in-between values. Skin tones may expand beyond this palette. Never reuse a food material on skin.

| Family | Paint sequence, dark to light | Job |
|---|---|---|
| Cool neutrals | Ink #172535 · Indigo #293F60 · Enamel #365E87 · Steel #84999D · Mist #C0D0C6 | Shadows, apron, dish rim, worktop, secondary text |
| Kitchen | Pine #164947 · Teal #19756E · Jade #54A58C · Mint #A5CEAA | Quiet walls, tile, Finish, accessible secondary labels |
| Creams | Rice #E7D098 · Paper #F4E8C8 · Porcelain #FFF5D9 · Steam #FFFEF1 | Rice shadow, menus, plates and tiny highlights |
| Browning | Espresso #402732 · Sear #733D32 · Tapa #A56641 · Crust #CF8D4D | Hair, caramelization, folded meat and wood |
| Red | Wine #7E303A · Glaze #B33D32 · Coral #E46146 · Peach #FF9970 | Glazed pork, Prep and the hatch awning |
| Signals | Yolk #F4B83F · Sun #FFDD80 · Flame #67CDE2 | Cook, selection and burner flame |

Use three main values on a small prop and up to five on a face or hero food. Group details into patches. Allow a large plane to remain a single color. Keep the strongest light–dark boundary at the active hand, food or signal. If the wall competes, simplify the wall first.

**Lighting recipe.** Begin with one broad directional key entering through the left window at 35° elevation. Start with #FFE0AF light and a muted #91A7AC sky fill. Compare a neutral-light render alongside the morning render. Keep shadowed aprons distinct from black pans. Use baked lighting for fixed walls where useful, dynamic contact shadows under movable items and a small flame response at the burner. Do not bake a movable prop's shadow into the counter. No full-screen orange tint, heavy bloom, chromatic fringing, film dirt or lens blur.

## 3 · Crew model sheets

Build recognizable adults with simplified features, broadly planar hair, large working hands and expressive shoulders. Maintain a common hand scale for shared tools. Anchor height at the floor and measure to the skull, excluding the bun, cap and headphones.

| Role | Height and proportion | Identity in silhouette | Acting direction |
|---|---|---|---|
| Prep | 1.56 m, 4.5 heads | Compact stance, high bun, tied coral kerchief, short sleeves and light apron with a red pocket welt | Lines up the tray edges with two deliberate taps. Looks at the coworker before pointing to a questionable batch. |
| Cook | 1.76 m, 5 heads | Taller, broad headset band, swept hair, mustard shirt and indigo apron. A tucked towel with a double red stripe stays on the right shoulder. | Turns toward a knock, locates the grip, then flips with a short wrist-led movement. Keeps the towel clear of the flame. |
| Finish | 1.66 m, 4.75 heads | Backward teal cap, rear brim visible in profile, cream apron with a dark pocket and white pencil | Checks the recipient's gaze, sets down the paddle, opens the hand and points. Nod and shake have distinct holds. |

The headset, glasses and clothing are individual design choices. Avoid turning a sensory restriction into a caricature. All three people should look capable and comfortable at work. Give each an idle, a concentration pose, a mistake reaction and a recovery action. Keep the handedness of tools, wardrobe details and hair part stable between views.

**Turnaround requirement.** Draw front, profile, back and three-quarter at the same floor line. Include an open palm, one finger, two fingers, grip, nod, shake and carry. Review the three characters as solid silhouettes at 96 pixels high. A cap and bun should remain different when color is removed. Use a distinct thumb and separately poseable index and middle fingers. Group the remaining fingers if the grip stays plausible.

## 4 · Scale, camera and interactions

One Unity unit equals one meter. Use Y up, local +Z forward and unit scale on exported roots. These are virtual gameplay dimensions.

| Element | First build target |
|---|---|
| Counter | 0.88 m high, 0.65 m deep. Place primary grips within 0.45 m of the working edge. |
| Travel | 1.50 m clear main aisle, 1.20 m secondary approach, 0.30 m character controller radius. Ignore player-to-player body blocking. |
| Stove | Pan centers 0.52 m apart, cooking surface 0.90 m high. Check both wrists at each handle. |
| Equipment | Pan bowl Ø 0.30 m, handle 0.19 m, grip Ø 0.035 m. Tray 0.38 × 0.28 m. Plate Ø 0.28 m. Bell Ø 0.11 m. |
| Food | Rice mound Ø 0.085 m, egg about 0.11 m across. Two portions must fit separately alongside the meat. |
| Sighted movement | First-person mouse look with a 74° vertical field of view. Eye heights are 1.37 m for Prep and 1.47 m for Finish. Hide the local body. Keep the horizon steady during the stride. |
| Sighted station | Keep the same eye height. Aim down 34° for Prep or 38° for Finish at 68° vertical field of view. Free the pointer for station actions. Reserve external cameras for the lobby and art studies. |
| Cook | Dark private view with optional high-contrast orientation and controls. No see-through world, preview image or visual food-stage meter. Maintain independent pan selection and recentering. |

Use explicit grip, receive, place and pivot anchors. Put resting pivots at the center of the actual footprint. Keep handle sockets separate from the mesh origin. Only one handoff can own a tray at any time. The shift clock and authoritative cooking state govern the animation. A late animation must never make an on-time flip score late.

## 5 · Modeling and texture rules

**Model the silhouette first.** Use 8–12 sides for a pan or bell and 12–16 for a plate viewed close up. Spend polygons on the rim, grip and negative spaces. Make hair from three to five large masses. Use flat shading for hard planes, controlled smoothing for cheeks and bent joints. Save an explicit triangulation before export. No blanket faceting of every surface.

| Asset | Initial triangle ceiling | Texture allocation |
|---|---:|---|
| Crew member, including worn props | 4,000 | One 256 × 256 atlas each, including expression tiles |
| Main station | 2,500 | One 256 × 256 shared station atlas |
| Pan, tray or held tool | 400 each | A 64 × 64 region each on a shared atlas |
| Complete plate with food | 1,200 | One 128 × 128 shared food atlas |
| Small background prop | 200 each | 32 × 32 or 64 × 64 shared regions |

Count triangles after import. Start at 64 texels per meter on the room and 128 on close work surfaces. Reserve focused areas for faces, hands and food. Provide four texels of edge dilation around atlas islands, more if mip tests show bleeding. Inspect the actual mips at the farthest camera. Favor shared materials. Measure cost on the target PC before expanding these ceilings.

**Texture treatment.** Paint deliberate blocks and cluster highlights. A two-pixel garlic chip or a short enamel chip has a location and a reason. Use small ordered dither patches only to bridge a difficult ramp. No global grain pass, photo overlay, random edge wear, texture swimming or simulated vertex jitter.

**Unity defaults.** Start with the current built-in renderer and project color space. Author color textures in sRGB and data masks as linear. Use point sampling on indexed-looking artwork, mipmaps for world textures and a stable camera. Use nearest visible mip as the starting point. If distant tiles shimmer, simplify high-frequency marks before relaxing filtering on that material. Clamp atlases, repeat only seamless materials. Keep reference textures uncompressed until compared with the target build. Leave normal maps off by default.

**Screen treatment.** Keep geometry and live UI at display resolution. The retro character comes from low-resolution paint, limited values, polygon edges and animation poses. No full-screen pixelation, CRT overlay or artificial frame-rate cap. Check the current 1080 × 640 window and 1920 × 1080 output. Test 1280 × 720 as a smaller widescreen case.

| Material | Response under moving light |
|---|---|
| Steel | One long, cool highlight that follows the light. Keep the center of worktops quiet. |
| Enamel | Cream body, double blue rim, short hard reflection. Dark underside separates plate from counter. |
| Cotton | Broad matte planes, folds where cloth bends or carries weight. Avoid glossy cloth. |
| Glazed pork | A small bright patch on raised edges. Keep the darkest caramelization at the fold. |
| Rice and egg | Rice reads as a pale mass with a few garlic clusters. Egg white is flatter and brighter. Keep the yolk distinct from the burner flame. |

## 6 · Food, sprites and interface

![Shape progression for tapa and tocino with two station interface studies](Art/Kitchen-Details.svg)

The sheet shows simplified examples at three checkpoints. Build the full progression below. The current simulation supplies the transitions. Never infer quality from a customer's request.

| Stage | Tapa | Tocino | Egg and plate |
|---|---|---|---|
| Raw | Long thin strips with uneven ends | Broader cuts with a light fat band | Egg cup stays separate. No cooked garnish. |
| Heating and flip | Edges curl and the strip folds at one end | Cuts contract in depth and the first glaze patch appears | White begins setting around the edge. The turner remains under the food during lift. |
| Soft and firm | Browned ridge and darker underside | Glaze collects toward the raised fold | Soft yolk is domed and glossy. Firm is lower with a smaller highlight and paler top. Only the visible actual state changes. |
| Burning and burnt | Narrowing profile, broken edge, char spreads along the fold | Dark end caps spread inward, shiny patch recedes | Reduce shine, deepen the edge and use a brief source-local wisp. Keep the existing teammate-only warning rule. |
| Plated | Retain the folds and actual browning | Retain the cut profile and actual glaze | Preserve the egg finish. One scoop has one contour, two have two clear peaks. Nothing silently corrects a mistake. |

**Sprite specifications.** Draw prop icons on 24 × 24 grids with a two-pixel inset. Use 32 × 32 for ingredients and 64 × 64 for portraits. Start with a one-pixel dark outside edge where separation is needed, no double halo, and a maximum of five main values per object. Use a shared view roughly 30° above the counter. Center static icons, bottom-center grounded sprites, anchor held effects to their grip. Export transparent PNGs at source size, point filter, clamp, no mipmaps for fixed UI. Use integer enlargement where possible. Check transparent edges on both Ink and Paper. No baked lettering or quantities.

**Interface.** Use flat ticket strips, square corners and a double edge for selection. Keep one primary action per prompt. Use a circle and a square plus the ticket number. A selected edge and text must survive grayscale. The placement card can say Rice, Main and Egg and indicate a zone. It cannot show a specific meat, count or requested egg finish. Finish may see details a teammate deliberately chooses to send.

| Type | Specification at 1080 × 640 |
|---|---|
| Title | Heavy rounded grotesque, 44 px, mixed case. First production candidate is Archivo Black. Keep the game name as real text until the wordmark is approved. |
| Action and instructions | Atkinson Hyperlegible Bold 22 px and Regular 18 px. Short sentence case labels. Essential text never below 18 display pixels. |
| Time and ticket | Tabular figures, 22 px bold. Reserve width for 00:00 and two-digit ticket numbers. |
| Spacing | Four-pixel base, 8 px within a group, 16 px panel padding, 24 px between groups. Keep controls inside a 4% safe margin. |

The diagrams use system fonts for portability. Font files are not included. Confirm distribution rights, glyphs for ₱ and local names, and regular/bold metrics before importing fonts. Scale the UI independently of the world. Test long prompts and larger text by reflowing the layout.

**Text pairings** on a solid Ink background are Porcelain (14.28:1), Sun (11.76:1), Mist (9.67:1) and Mint (8.88:1). These are calculated swatch ratios. Check rendered text over the brightest actual background. Target at least 4.5:1 for normal text and 3:1 for essential large symbols. Reserve Coral for accents.

## 7 · Motion, sound and communication

Use distinct held poses and fast, legible transitions. Keep camera movement, input and physics responsive even if a facial pose is held for emphasis. Aim for a 60 fps Windows presentation. The following timings are animation targets, never input locks.

| Action | Staging |
|---|---|
| Carry and transfer | Plant the foot before a heavy lift. Let the receiver establish contact before the giver lets go. No second tray, sliding grip or snap to origin. |
| Flip | Immediate response. Use about 0.10 s of wrist preparation, 0.16 s of turn and 0.12 s of settle. Align contact effects with the visible action. |
| Point, one or two fingers | 0.15 s raise, 0.55 s clear hold, 0.15 s lower. Keep the hand against a plain contrasting area. |
| Nod or shake | Use a clear vertical dip or lateral sweep, about 0.50 s. Do not let an idle motion resemble a signal. |
| Bell | Free the hand, strike and rebound. Show physical movement to sighted roles. Retain the current manual signal and pan identity for Cook. |

**Audio direction.** The room sounds like a small working counter. Keep distant street activity and a low fan behind close, dry utensil sounds. A plate touches enamel, a lid clicks against steel and the bell has a short decay. Reserve the existing one-low and two-high knock rhythms, double pop and soft and firm bells for their stove meanings. No matching chimes in ambience. Protect the existing stove priority and speech resumption. Preserve mono identification. Give Prep visual feedback for permitted shared events without incoming sound. Preserve Finish's silent outgoing channel and manual gesture choices.

## 8 · Production approval

A concept image alone cannot approve an asset. For each asset family keep an editable source, dimensions, reference notes, a clean turntable or sprite sheet, and a capture of its actual use. Save a reproducible example of every exception. Follow the [review checklist](Art-Review.md) before integration.

| Step | Required evidence |
|---|---|
| Reference station, 3C.1 | One rigged crew member, pan, tray, finished dish, enamel counter and working bell. Include both meats for comparison. Capture neutral and morning light, grip and release, a silhouette lineup and role views. |
| Movement and handling, 3D–3E | Show approach, reach and handoff from both sides. Verify dimensions, anchors, body clearance and tray ownership. |
| Mechanics and perception, 3F–3G | Check the eight requests in two arrangements, including a deliberate mismatch. Verify actual food state, occluded gestures, no private visual leak, mono audio and reset. |
| Production, 3H | Compare every new family against the reference station. Check actual frame time, peak texture memory, screen occupancy and readable size before scaling up. |
| Crew trial, 3I | Ask what was misread, which object or gesture stood out and when someone had to stop playing to understand the screen. Record observations before explaining the design. |

**Block release** if a required action cannot be read, an item changes identity between views, a grip fails, a private answer leaks, or a stage depends only on hue. A reviewer should be able to point to a visible or audible example. Avoid blanket fixes such as extra texture noise, artificial aging or more glow.

**Status.** Direction selected. The [station](Station.md) and [interface mockup](Art/Interface/README.md) are ready for visual review. The final wordmark, font integration, full turnarounds and measured performance remain pending. The next crew playtest remains Phase 3I.
