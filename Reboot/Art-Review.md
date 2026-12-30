# Sense and Serve · Art review guide

[Roadmap](Roadmap.md) · [Game design](Game-Design.md)

Review all production assets against the [retro style guide](Visual-Identity.md) at the actual camera angle and display size. Check the reference station in 3C.1, interactions in 3D–3G and each new family in 3H.

## Start with one breakfast

Use the same scene for reference builds and revisions. Prep is sealing a tray. Cook reaches for the right pan. Finish sets down the rice to signal Cook. A tray occupies the other output. The test order is tocino, two rice and a firm egg. Keep camera, task, character positions and lighting situation comparable.

For the selected direction produce a kitchen view, three role silhouettes, a character turnaround, the two meats through their cooking stages, a small icon sheet and a gameplay mockup. Include the private views. The review team can see the complete order on a separate reference sheet. In the game, only Cook receives the private call.

Answer four questions before approving a reference build.

1. Without a title or logo, what makes this particular breakfast counter recognizable?
2. At the gameplay camera, where does the eye go first? Can someone find the occupied tray and the warning gesture without zooming?
3. Which details tell us how this crew works together? Name one memorable choice for each role.
4. Can the team reproduce this look across a second dish, a second prop and a new animation without changing the visual rules?

Save the approved build, its improvements and rejected alternatives. Record a clear example of what would be too busy, too subtle or inconsistent.

## Define the shared visual rules

| Decision | Record in the style guide |
|---|---|
| Place and routine | Type of establishment, local context, time of day, names used on signs, how the operator stores, cooks and serves breakfast. Record reference sources and usage permissions. |
| Shape and scale | Character height and proportions, counter and stove heights, reach, hand size, handle diameter, tray dimensions, walking clearance and camera limits. Use consistent Unity units. |
| Surface and color | Palette swatches and intended use, light and dark ranges, edge treatment, material examples, texture density, highlight behavior and wear placement. |
| Sprites and interface | Drawing scale, framing, pivots, export sizes, spacing, type styles, icon stroke and fill, active and inactive states, contrast and scaling rules. |
| Movement and sound | Idle posture, gesture silhouettes, carry poses, contact frames, motion range, animation timing and the relationship between sounds and game events. |
| Production | Editable source, naming, import settings, model and texture budgets, approved exceptions and target hardware. Measure the reference scene before fixing budgets. |

## Review every asset in context

### Characters and setting

- [ ] Identify Prep, Cook and Finish from posture, silhouette and equipment in a small grayscale lineup. Check front, side, back and seated or bent poses where applicable. Give each a personal trait unrelated to their sensory restriction.
- [ ] Show competence through action. For example, a character can turn a tray handle toward the receiver. Avoid reducing a role to a disability symbol or exaggerated impairment.
- [ ] Verify that each recurring uniform detail stays on the correct side through a turn. Count straps, buttons and pockets. Follow seams and apron ties to their attachments.
- [ ] Select details from a specific Filipino breakfast setting. Verify wording, local usage and equipment against references. Remove unrelated cultural decoration. Every prominent prop should support a task, tell a story or help orientation.
- [ ] Make wear follow use. A frequently handled grip can look different from a protected underside. Keep quiet surfaces around active hands, food and warnings. Avoid filling every surface with the same scratches or speckles.

### Sprites, food icons and interface

- [ ] Put the whole set on one sheet at actual display size. Align horizon, perspective, light direction, outline rules, padding and visual weight. Inspect it against light and dark backgrounds for fringes and stray pixels.
- [ ] For pixel art, check the underlying grid, consistent pixel size, palette and purposeful clusters. For illustrated art, check line endings, curves, edge coverage and controlled detail. Apply the rules of the chosen medium.
- [ ] Overlay neighboring animation frames. Keep the planted point, eye line, prop attachment and body volume stable unless deliberately moving. Play through the loop boundary and every facing direction.
- [ ] Look for disconnected handles, fused utensils, repeated ingredients, broken negative space and shadows that point in different directions. Check hands around the prop as well as the prop itself.
- [ ] Typeset actual words, prices, counts and ticket numbers from editable text. Check the smallest supported window and large UI scale. Test the longest label, two active tickets and the final countdown together.
- [ ] Preserve shape plus number for ticket identification. Test hover, selection, disabled, occupied and urgent states in grayscale. A warning must be distinguishable from a selection or a decorative glow.

### Food and kitchen equipment

| Asset | Must read during play | Reject when |
|---|---|---|
| Beef tapa | Thin, irregular slices with recognizable edges and visible overlap | It is identical to tocino apart from hue or has become a single featureless lump. |
| Pork tocino | A distinct cut profile, glaze and caramelized edges chosen from the recipe reference | A wet highlight is the only difference or remains fixed when the meat turns. |
| Garlic rice | One and two scoops have clearly different masses and contours | A second scoop disappears behind the first, or individual grains obscure the silhouette. |
| Egg | White and yolk read as distinct forms. The visible finish changes consistently on sighted stations. | A decoration resembles an extra yolk or the appearance reveals the requested finish before the food is cooked. |
| Pan and tray | A functional rim, usable grip, stable base and space for the actual portion | A handle ends in midair, a tray cannot sit flat or a hand must pass through food to hold it. |

- [ ] Place both mains side by side at raw, cooking, cooked, overdone and plated stages. Repeat with the plate hidden so the dish itself carries the state. Then recheck on the plate and in the busiest lighting.
- [ ] Keep the same batch recognizable through the sequence. Use changes in shape, curl, edge, surface and arrangement where appropriate. Plating should preserve the cooking result.
- [ ] Verify all eight requests in both layouts with one extra deliberate mismatch. An incorrect dish must still look like the food the team prepared. Keep the request separate from the actual result.

### 3D models, materials and lighting

- [ ] Orbit the model and inspect the back, underside, interior and contact points. Check a plain untextured rendering before evaluating the painted version.
- [ ] Inspect wireframe and normals. Repair unintended holes, duplicate surfaces, floating fragments, inward faces, severe stretching and flicker. Keep intended openings and separately moving parts. Check the joint bends rather than enforcing a single polygon type.
- [ ] Verify units, orientation, pivot, grip and placement anchors, collision and pickup range. Put two copies side by side, carry one through a doorway, and set it on every supported surface.
- [ ] Follow marks across texture seams. Inspect texture density, mirrored lettering, smaller texture levels and distant silhouettes. Verify that shape and collision still agree as detail changes.
- [ ] Compare fabric, steel, glazed ceramic, wood and cooked food under neutral light, morning light and moving light. Check for painted reflections that contradict moving highlights, doubled shadows and identical sheen across materials.
- [ ] Review the reference station at the nearest and farthest permitted cameras on target hardware. Compare frame time, texture memory and visible detail before approving a more expensive version.

### Motion, effects and role perception

- [ ] Step through reach, grip, lift, carry, place and release. Check finger contact, elbow and wrist bends, shoulder reach, weight shift and cloth clearance. Hands must be able to use the object after picking it up.
- [ ] Walk, stop, reverse and turn with an empty hand and a loaded tray. Check planted feet, floor penetration and changes of speed. Repeat a handoff while both players are moving.
- [ ] Watch an accepted transfer, a rejected transfer and a contested grab on all three seats. Only one player gets the object. Confirm the sound, animation, shadow and actual ownership agree.
- [ ] Check steam origin, grease, serving effects and loops before and after removal. Keep effects clear of hands, faces, food stages and gestures. Stop sounds and particles when the corresponding action stops.
- [ ] Prep must understand shared events in silence. Cook must distinguish both pans in mono, hear interrupted speech resume and regain orientation without a visual timing aid. Finish must communicate without speech. Check that labels, reflections, captions, effects and gestures never fill in a private request automatically.

## Acceptance record

Use one entry per asset family and repeat it after any change to camera, lighting, shader or rig.

| Field | Required entry |
|---|---|
| Asset and revision | Name, owner, editable source, intended role and reference sheet |
| Test conditions | Station, camera, display size, light, motion, build and target device |
| Evidence | Actual-size capture, comparison sheet, turntable or short interaction clip as appropriate |
| Observation | Specific defect, what it obscures, where it happens and how to reproduce it |
| Decision | Accept, revise or block, with the reason and the retest result |

**Block integration** for incorrect information, privacy leaks, unreadable critical states, broken geometry or a failed physical interaction. **Revise before final approval** for inconsistent styling, unsupported decoration, texture seams, unclear personality or unexplained drift between assets. Mark missing tests as pending. A deliberate exception needs a reason and an example that still passes the gameplay checks.

At 3I, ask each player what they recognized first, what they confused, where movement felt awkward and which detail they remember without a screenshot. Record the concrete example before explaining the intended design.
