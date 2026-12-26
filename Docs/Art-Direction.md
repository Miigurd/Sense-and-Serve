# Sense and Serve | Art direction and production guide

**Proposed direction for the first playable scene.** A Filipino neighborhood eatery that grows into a banquet business. Build it like a small painted set. Give it an enamel counter, a brass service bell, paper orders and a few objects the staff have kept through all three moves. Aim for the warmth of a place that feeds its regulars every day.

[Roadmap](Completion-Roadmap.md) · [Service design](Service-Design.md) · [3D modeling, research and acceptance checks](3D-Production.md)

**3D scope.** Every visible model in the game is part of the overhaul, including runtime variants and background objects. Start with a shared scale and material reference. Check the form from all sides, then verify movement, lighting and interaction in Unity using the 3D guide.

## What to change when a frame feels generic


| Symptom | Correction |
|---|---|
| Everything has orange rim light, a soft glow and a wet finish | Turn off bloom and inspect the unlit colors. Restore highlights only where a material or light source justifies them. The paper receipt should never shine like the steel lid. |
| Every surface has equally sharp detail but nothing draws the eye | Squint at a small screenshot. Remove secondary patterns until the carried dish, current task and critical warning read in that order during quiet play. A warning takes priority during danger. |
| The set looks freshly assembled for a catalogue | Put wear where the staff touch things. Show a thumb-polished bell, a repaired stool or a worn path beside the pass. Pick one or two per view. Random scratches everywhere create the same problem. |
| Faces share the same grin, pose and proportions | Sketch what each person does when a dish is late. Give the regular a fidget, the Chef a sidelong check and the Manager a measured pause. Review a silent clip without dialogue. |
| A character, object or icon subtly changes between shots | Overlay adjacent poses. Follow the towel knot, apron pocket, grip, rim thickness and light direction. Correct the master rig or shape. Derive all other states again. |
| Posters, dialogue and menu notes could belong to any café | Write short copy tied to a specific dish, regular or shift. A note about the last two portions can change a decision. Cut filler and decorative fake text. Check any Filipino wording with a fluent speaker. |

## Starting point in this project

- [Cooked Lumpia](../Assets/Sprites/Lumpia/Lumpia_Cooked.png) and [Tocino](../Assets/Sprites/Tocino/Cooked_Tocino.png) already share a useful plate angle and bold food shapes. Preserve that comparison. Both recipe assets reference them. The blocky edges sit beside a [smooth shaded wood button](../Assets/Resources/CustomUI/Button_Medium_Normal.png). Choose one edge treatment before expanding either family.
- [Cooking Tapa](../Assets/Sprites/Beef_Tapa/Cooking_Tapa.png) shows a finished plate inside a pan. No direct serialized GUID reference appeared in the scan. Treat this as an example in the library, not a confirmed live bug. The cooking state should show strips in the pan. Rice, egg and crockery arrive only at plating if the recipe calls for them.
- A file scan outside Photon and TextMesh Pro counted 45 FBX, 3 OBJ, 109 PNG, 32 material and 84 prefab files. These are workload clues, not 273 replacement tasks. Some prefabs share assets. Start with the visible and reachable objects.
- Twenty-one matching PNG names in [Sprites/CustomUI](../Assets/Sprites/CustomUI) and [Resources/CustomUI](../Assets/Resources/CustomUI) have identical file hashes. Unity references can still differ. Check GUIDs, import settings, slicing and runtime string loads such as [CookingProgressBar](../Assets/Scripts/UI/CookingProgressBar.cs) before consolidation. Never delete a folder based on names or hashes alone.
- Review [role models](../Assets/Characters), [food and station prefabs](../Assets/Prefabs), scene dressing, existing furniture and environment packs together in Unity. Folder names alone cannot establish visual quality. Keep rigs, animations, colliders, interaction positions and suitable meshes wherever possible. Classify visible assets as keep, recolor, remodel or retire after frame review.

## Art direction to test

**A recognizable place.** Take inspiration from the point-and-choose counter described in the [Los Angeles Times account of Filipino turo-turo](https://www.latimes.com/food/story/2020-02-28/turo-turo-filipino). Borrow the steel lids, the pointing gesture and the display rhythm. Our restaurant still cooks to order. Collect real references for the chosen dishes and ask Filipino players which details feel familiar or misplaced. Avoid stuffing every wall with national symbols.

**One physical motif.** A scalloped cream ticket with two punched holes clips to the pass. The same cut shape appears on the Manager's priority marker and the Chef's queue. The Waiter hears the clip snap. The receipt at shift end tears off along that edge. This is a way to teach the handoff through sight, sound and motion. Reserve that outline for service information.

| Element | Starting specification | Reject when |
|---|---|---|
| 3D forms | Stylized solid shapes, gently bevelled contact edges, broad matte color areas, restrained painted shadow. Use the current gameplay camera and avatar height as scale references. | Props read well only in close-up, all surfaces look equally glossy, or small bevels and grooves produce shimmer. |
| Light | One clear warm key, cooler soft fill, soft contact beneath feet and plates. Use realtime scene lighting for changing shadows. | Baked highlights fight the room, food floats, or a full-screen tint makes a heat cue unreadable. |
| Surfaces | Restrict each object to one dominant material and one accent where possible. Give steel a broad reflection, enamel a narrow rim and paper a flat face. | Wood grain covers buttons, counters and tickets alike. Noise or decorative edge wear appears everywhere. |
| Sprites | Use the approved food model or its exact shape sheet as the master. Render from one fixed three-quarter camera with a shared plate, light, crop and transparent padding. Simplify by hand or vector paths for small sizes. | A thumbnail invents an ingredient or changes portion, angle, outline or vessel between screens. |
| Type and UI | Use the existing Bistro family if its glyphs and numerals pass testing. Use actual TMP text, simple vector shapes and sliced backgrounds. One outline weight per size class. | Unreadable lettering, pseudo-labels, baked shadows behind dynamic text, tiny recipe names, or shifting buttons across hover and press states. |
| Motion and VFX | A quick lift, clear contact and a short settle. Steam marks cooking, a single lid pop signals readiness, a broken outline and smoke warn of burning. | Success sparkles compete with a burn, effects cover the plate, or icon state depends on continuous movement. Provide reduced motion. |

**Palette trial.** Ink `#252B32`, paper `#FFF1D2`, enamel `#26746C`, terracotta `#B94F37`, brass `#DEA340`, urgent red `#A52A37`. Use ink on paper for tickets. Use red sparingly with a warning shape and a readable label. Food retains natural colors. Test actual composites for contrast under game lighting, color-vision simulations and grayscale. Never use two hues as the sole distinction. These are candidate swatches, not a certified contrast scheme.

### Character and restaurant continuity

| Subject | Signature in silhouette or motion | What carries forward |
|---|---|---|
| Waiter | Short apron, tucked towel, balanced tray arm, angles toward a sound | A stable grip and foot rhythm. Keep the player's own dark view usable. |
| Chef | Squared apron, rolled sleeves, tied head covering, checks a pan by tilting it | Strong elbow and utensil poses visible from the gameplay camera. |
| Manager | Long apron, side ticket pouch, decisive pointing and open-palm “hold” | Gestures read with voice off. Don't cover the face or rely on an oversized prop. |
| Customers | Distinct posture and arrival rhythm, polite request changes and recognizable regulars | A regular who folds the receipt into a tiny fan reappears at the banquet. Keep personality separate from pricing and patience rules. |
| Diner → Bistro → Banquet | Enamel counter and local stools → tiled prep line and steel → grouped tables and linen | The same repaired service bell, plate rim and staff appear in all three. Replace the surroundings incrementally. Keep landmarks acoustically identifiable. |

Make each person recognizable by occupation and mannerisms. Avoid blindfolds, crossed-out mouths, exaggerated ears and stock expressions. Run a black silhouette check from front, back, both sides and actual overhead camera with a carried plate. Test hand placement in every carry, cut, take, place and idle transition.

### Dish shape sheet

These are candidate illustrated signatures. Verify references and match the actual recipe before approval. Garnishes are never new required ingredients unless the rules change.

| Dish | Shape at a glance | Common confusion to test |
|---|---|---|
| Lumpia | Parallel golden rolls with clearly cut ends | Two brown bars merging into generic fried food |
| Beef Tapa | Narrow, irregular dark strips fanned beside rice | Looking like red slices when desaturated |
| Tocino | Broad glazed overlapping slices | Looking like Tapa with the hue changed |
| Chicken Adobo | Large jointed pieces in a shallow dark sauce | Reading as a deep broth |
| Pancit | Low tangled nest with a few long vegetable cuts | Turning into visual noise or a rice mound |
| Pork Sinigang | Deep bowl, visible broth edge, leafy mass and distinct pork chunks | Losing the bowl rim or reading as Adobo |

For every recipe show only valid states from raw through prepared, cooking, ready, plated and ruined. Keep the food's silhouette stable where the process allows. Show the difference between cooked and served with the vessel. Show burn danger through a separate warning, then visibly change the food once ruined. Test thumbnails at 32, 48 and 64 pixels and in each actual UI slot.

## Asset production and integration

1. **Write a brief.** Write down gameplay function, intended size, viewing angle, constraints, one story detail and one specific failure to avoid. Collect original or permitted references. Sketch three different outline options for the first family before rendering. Choose the strongest with the crew.
2. **Prove a small set.** Build one counter corner with the three role silhouettes, one regular, hob, one pass, one table, plates and the three starting dishes. Include a ticket, progress warning, route cue and end receipt. Capture normal, rush and failure states in the actual game. Evaluate the Waiter's view separately. Approve one reference sheet with front, side, back, scale, light, colors and UI sizes.
3. **Use the approved set.** Match the scale, silhouettes and palette. Keep meshes, materials and sockets editable. Render dish icons from their models and typeset labels in Unity.
4. **Correct the work.** Inspect transparency on dark and light panels, perspective, mirrored text, counts, occlusion, back faces, seams, normals, collisions, UVs, skin weights, foot sliding and grip poses. Rebuild defects at the source. Avoid painting over a structural mistake in a single view. Record rejected versions and why they failed.
5. **Import safely.** Work in an isolated review scene or branch. Keep sources and rejected candidates outside runtime Resources and release builds. Preserve GUIDs and network roots where appropriate. Verify pivots, scale, rig bindings, animation events, interaction range, layers, occlusion, draw calls and frame time against the original. Check menu, lobby, all kitchens, pause, results and reconnect. Run existing verification and a three-player smoke test.
6. **Scale in families.** Approve all starter dishes together, then stations, characters, customers, rooms, remaining food, menus, effects and store visuals. Reuse the same camera rig and material library. At each batch compare to the first approved scene and previous family. Rework anything that looks imported from another game.
7. **Record sources and permissions.** Keep the production records and applicable terms for each shipped family. Complete all required storefront disclosures accurately and keep private inputs out of the build.

### Example first asset brief

> One clean shallow enamel plate with two crisp Lumpia rolls on a diagonal. Show the folded ends and a small, separate dipping cup. Match the approved camera, scale, rim and light. At 32 pixels the two rolls must stay distinct. The cup must sit on the plate. No lettering, invented garnish, steam, plated utensils or background. Deliver one editable master that can also sit on the pass.

**Record per asset family** — ID and owner, purpose, source paths, references and permissions, production tool/version and date, brief and revision, modifications, approved master, Unity path/GUID, imported size and material, usage locations, tested views, reviewer, status and disclosure notes. Status progresses from candidate to corrected to reviewed to approved. An unresolved source or broken state blocks shipping.

## Review the work as players see it

- First show comparable current and proposed clips in varying order without telling testers which one is preferred. Ask “What's about to burn?”, “Where would you pick up?”, “Which two dishes did you confuse?”, “What did you notice about the people who work here?” and “Which object looks out of place?” Then discuss production methods openly and ask about trust and perceived effort separately.
- In a second pass, show unlabelled silhouettes and grayscale thumbnails. Log errors by pair, state and display size. Provisional pilot goal: at least 9 correct identifications in 10 mixed trials for each dish at its real HUD size. Repeated confusion between any pair triggers a redraw. Inspect every missed critical burn or directional cue. These are internal gates, not population estimates.
- Compare a busy room with effects on and off. Important warnings should win attention, followed by the selected order, then the background. If the team describes the lighting before it can identify the endangered pan, change the composition.
- A batch fails if it has broken anatomy, impossible contact, inconsistent branding, wrong food states, meaningless marks, a missing view, an unreviewed placeholder or a blocked interaction. A technically clean batch still needs revision if nobody can name a detail particular to this kitchen. Preserve older assets that already pass.
