# Sense and Serve | 3D production and review

[Art direction](Art-Direction.md) · [Roadmap](Completion-Roadmap.md)

**Scope.** Overhaul every visible 3D object used by the game. This includes characters, customers, food at every stage, carried items, machines, furnishings, architecture, background scenery, menu and lobby previews, and any objects created only during play. Each visible instance needs a link to an approved family. Review a shared model once as a source and check it in every distinct context. Retain invisible gameplay objects, scripts and authoritative roots. A mesh replacement should not move a spawn point or change which food a table accepts.

## What the current assets tell us

This is a file and reference survey. Complete the inventory by inspecting the loaded scenes and spawned objects before starting batch production.

| Found | Implication |
|---|---|
| [Player](../Assets/Prefabs/Characters/Player.prefab) and [Lobby](../Assets/Scenes/Lobby.unity) reference the three role FBXs. [Customer](../Assets/Prefabs/Characters/Customer.prefab) references Customer1 and Customer2 Blender files. [Characters](../Assets/Characters) also contains three role Blender sources. | Compare actual skeletons, bind poses, scale and animation clips before assuming a Blender source round-trips to the current FBX. Use one approved character in the lobby and levels. Include the lobby's runtime capsule fallback in the check. |
| [Food](../Assets/Prefabs/Food) contains 12 raw or prep prefabs, six cooked, six plated, an empty plate and burnt ash. Eleven declare mesh references directly and fifteen inherit a prefab. | Trace overrides first. Plated Adobo, Pancit and Sinigang inherit from Plated Beef Tapa. Giving the base a beautiful steak model could put steak under three other meals. Separate shared plate geometry from recipe-specific contents. Preserve each network prefab's identity. |
| [Plated Lumpia](../Assets/Prefabs/Food/Plated/PlatedLumpia.prefab) has a cylinder plate and a second cylinder named CookedSteak. Its plate spans 0.7 local units. | Replace the visible pieces with recognizable rolls. Match the plate's contact point, then check parent scale, carried height and the guest's sightline. This is a prefab observation, not a claim about all runtime views. |
| Furniture OBJ files, kitchen FBXs, city pieces, Unity primitives and nested prefabs can all contribute to a frame. The project uses Unity 6000.3.19f1 with URP 17.3.0. | Check actual dependencies in MainMenu, Lobby and Levels 1–3 plus runtime spawns. Include signage, windows, skyline, cars, trees, counters, lights, floor edges and utensils when visible. Don't remodel unused pack contents. |

## Inspect geometry, lighting and motion

A convincing concept can still fail when turned around, relit, animated or handled. Inspect each model from the gameplay camera and from angles exposed during movement.

| Risk and research | Production response and rejection test |
|---|---|
| Consistency across views | Review a neutral clay render from eight angles, top and underside. Reject repeated faces, controls on the wrong side, collapsed backs, false pockets or handles that vanish when the texture is hidden. |
| Surface response to light | Move a key light from left to right in Blender and Unity. A bright streak printed on steel, fixed cast shadow under a hand or sauce that always looks illuminated fails. Allow deliberate painted variation that still works in every restaurant. |
| [UniRig](https://arxiv.org/abs/2504.12451) treats skeleton layout and mesh influence weights as separate problems. [Unity's rig settings](https://docs.unity3d.com/6000.3/Documentation/Manual/FBXImporter-Rig.html) also require the correct avatar or generic root mapping. | Verify elbows, shoulders, wrists, hips and apron weights under actual animations. Reject a sleeve that drags a counter, a jaw that pulls the collar, feet skating in place, or a tray that slips on turns. A valid import alone cannot show these. |
| [Riot's clarity guidance](https://www.leagueoflegends.com/en-us/news/dev/clarity-in-league/) emphasizes silhouette and hierarchy. | Turn off names and colors. From the gameplay camera, recognize roles, distinguish occupied stations and identify the plate. Remove competing decoration before enlarging prompts. Repeat with all visible guests and effects. |

Additional production checks apply to every mesh, however it was made. Look for floating fragments, coplanar faces that flicker, inverted normals, accidental holes, intersecting solids, impossible thickness, melted corners, missing support and moving parts fused together. Inspect wireframes and UVs. Allow purposeful open surfaces, overlapping palette UVs and stylized proportions when documented and tested. Don't demand all-quad topology for a static spoon. Give a bending wrist enough well-placed edges.

## Build one restaurant's worth of relationships

Use a shared scale sheet with the existing avatar, a hand, carrying socket, plate, pass, counter, table and chair. Record world dimensions and the walkable gaps before modeling. Compare the entire set under one camera and lighting rig. A valid asset should answer who uses it, where it touches the world and what changes when it is used.

| Family | Coherence rule | Test in motion |
|---|---|---|
| Waiter, Chef, Manager | Related head-to-body proportions, clothing construction and hand scale. Distinguish stance, apron cut, prop and gesture. Preserve expressive faces and specific work habits. | Walk, turn, idle, point, handle items and perform each supported job action. Check lobby poses, local layers, remote avatars and two people passing. |
| Customers | Share the cast's anatomy and shading. Vary gait, age cues, build, posture and waiting habits. Guest behavior and payment type should remain legible across different appearances. | Enter, order, turn toward a seat, sit or settle into the existing eating pose, eat and leave. Check seat height, utensil contact, bubble clearance and pathfinding. |
| Ingredients, cooked and plated food | Model actual preparation changes. Reuse the plate, bowl rim, portion scale and material library. Rolls, slices, noodles and broth need different outlines. | Crate to hand, board to pot or hob, ready to burnt, plate to pass, hand to table, rejection and retrieval. Check thumbnails from the same masters. |
| Equipment and supply props | One family of steel, enamel, wood and fasteners. Keep usable handles within reach. A cutting board needs work space. A lid must fit its pot. | Check the item anchor of every appliance, visible occupancy, chopping, restock, disposal, placement and empty state. Keep status effects aligned. |
| Furniture, rooms and exteriors | Reuse a consistent bevel scale, chair height, trim, sign typography and wear near contact points. Carry the same repaired bell through all three restaurants. | Test camera occlusion, queue paths, seat approaches, doorway width, lighting seams and visibility of interactables. Preserve the Waiter's learned routes. |
| Menu, lobby and occasional visuals | Render previews from the same masters. Match any animated 3D badges, ping meshes, celebration objects and scenery that appear only in special states. | Trigger late-game, error, low-stock, burn, disconnect and end-of-campaign states. Compare preview and gameplay appearances side by side. |

## From editable source to a verified Unity asset

1. **Inventory.** Walk the five scenes and dependencies, then record runtime-only renderers during all nine days and state tests. Capture source GUID, prefab variant and overrides, scene path or spawn route, material, animation, current size and owner. Count uncovered renderers per scene. Reuse the same entry for repeated instances with identical context.
2. **Construct.** Use original Blender meshes or scripts, consistent cross-sections for dishware, modular furniture and editable character topology. Check the neutral mesh before adding surface detail. Preserve independent moving parts, pivots and grips.
3. **Optimize with evidence.** Start at actual screen size. Strip tiny garnish geometry before changing the silhouette. Keep narrow identity marks if they survive the camera test. Share a material or palette across families when practical. Compare triangles, material slots, batches, skinning cost, overdraw, texture memory and worst frame times in a busy Level 3. Set budgets after profiling the agreed hardware.
4. **Integrate.** Keep editable sources apart from imported game files. Export FBX for this project, keep GLB for portable viewing. Verify axis, normals, pivot, scale, materials, animation clips and rig mapping in Unity. Bind URP materials explicitly. Replace the visual child of each prefab while retaining Fusion root, authority, serialized recipe references, interactable anchors, role layers, triggers and collision where compatible. Test inherited overrides and clean imports.
5. **Sign off.** Compare front, rear, silhouette, wireframe, relighting, animation and actual gameplay captures. Check the [three-client scenarios](Multiplayer-Verification.md) and full campaign, including first interactions after each shift. Reject invisible food, incorrect variants, clipped hands, misleading selection ranges, floating seats or a measurable performance regression outside the agreed budget. Require an approved visual treatment for every visible family and no unclassified renderers.

**Inventory row template**

| Family / asset ID | Source and rights record | Scene or spawn / variant | Scale, pivot and anchors | Materials / triangles | Rig and motion checks | In-game evidence | Status |
|---|---|---|---|---|---|---|---|
| Food / plated Lumpia | Original scripted Blender 5.1 study | Level 1 PlatedLumpia presentation | 0.70 wide, bottom center | Study export 1 / 5,456 | Rigid, carry study | Blender round-trip and Unity pass contact | Candidate |

## What we learned from the first dish study

The local study in `LocalArchive~/ArtTrial` uses a cream enamel plate with a teal rim, brass stripe, two folded rolls, cut filling and a separate dipping cup. The detailed version has 7,112 triangles and 11 material slots. A first automatic simplification damaged the stripe. The final alternate removes small surface pieces selectively and uses one 128 × 128 palette instead. Both versions reopened from FBX and GLB in Blender at approximately 0.70 × 0.70 × 0.12 units. The alternate retained one material, one UV layer and a readable palette. Level 1 now loads the game variant and palette from `Assets/Resources/Diner`. The Blender source remains in the local study folder. A clean checkout uses the exported files. See the [playable study](Reference/README.md) for Unity captures, checks and pending review.
