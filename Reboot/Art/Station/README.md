# Morning Service · Unity reference captures

![Cook at the counter in morning light](Morning.png)

[Player controls](../../Station.md) · [Visual guide](../../Visual-Identity.md) · [Neutral light](Neutral.png) · [Approach](Approach.png)

These are direct camera renders in Unity 6000.3.21f1. The review question is whether the player can identify the person, the pan in use and the plated main without a label. They are candidates for approval.

| Prep | Finish with tocino | Finish with tapa |
|---|---|---|
| ![Tray and left burner](Prep.png) | ![Broad cuts](Finish.png) | ![Folded strips and depressed bell](Tapa.png) |

| Grip | Lift | Release |
|---|---|---|
| ![Both handles held](Grip.png) | ![Right pan raised](Lift.png) | ![Both hands clear](Release.png) |

![Prep, Cook and Finish in silhouette](Crew.png)

The tallest silhouette occupies about 96 pixels. Prep and Finish are shape studies. Cook has separate shoulder, forearm, hand, index, middle and paired finger transforms. The [Cook camera](Cook.png) is intentionally black. The render check reads back every pixel before the optional controls are drawn. The existing crew session retains its own role permissions.

## Measurements and exceptions

The counter is 0.88 m high and 0.65 m deep. The burner centers are 0.52 m apart. Each 0.30 m skillet has a separate grip, centered 0.052 m inside the working edge. The rig checks both handles and wrist connections within 1 mm at rest, half lift and peak lift. The bell button travels 11 mm. Food follows the pan during this pose study.

The station camera uses 36° vertical field of view and 50° pitch. Moving back from 1.10 to 1.14 m and aiming 68 mm toward the Cook keeps the hands in view when released. The approach study uses 42°, 34° and 3.2 m. The counter portrait uses 29° to leave room above the headset. Review captures are 1280 × 720 except the small silhouette test.

| Imported geometry | Triangles | Guide ceiling |
|---|---:|---:|
| Prep / Cook / Finish | 1,072 / 1,240 / 1,072 | 4,000 each |
| Counter and griddle | 1,820 | 2,500 |
| Empty pan | 196 | 400 |
| Tray including both raw samples | 384 | 400 for the tool |
| Bell and button | 188 | 400 |
| Plate including both alternative mains | 952 | 1,200 |

The room, board, rice cooker and loose props are separate from the counter count. One shared shader uses flat vertex colors and a 35° window light with cool fill. Shadows project onto the counter plane only. No image textures or postprocessing are required. Frame time, other aspect ratios, movement clearance, transfers, gestures and simultaneous crew activity still need their own tests.

## Reproduce

Open the **Game** project. Inspect [Morning.unity](../../../Game/Assets/Kitchen/Scenes/Morning.unity) on its own. For a menu round trip start Practice instead. The imported [Morning.counter](../../../Game/Assets/Kitchen/Resources/Morning.counter) prefab builds from [mesh and assembly sources](../../../Game/Assets/Kitchen/Editor/Station), the [material shader](../../../Game/Assets/Kitchen/Station/Breakfast.shader) and [pose controller](../../../Game/Assets/Kitchen/Runtime/Station/StationPreview.cs). The design sources are [Morning Service](../Morning-Service.svg) and [Kitchen Details](../Kitchen-Details.svg).

After editing the model code, use **Kitchen → Inspect breakfast station** to force reimport. In Edit mode with only Practice open, use **Kitchen → Render breakfast station** to validate and write fresh images under **Game/Builds/Station-Views**. Compare them to this folder before replacing a reference. Avoid capturing with a second copy of the room open.
