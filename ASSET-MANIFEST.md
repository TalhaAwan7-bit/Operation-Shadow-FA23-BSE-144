# Operation Shadow asset manifest

## Files present

| Asset | Publisher and source | License | Unity destination and use |
| --- | --- | --- | --- |
| Desk, desk chair, computer screen, keyboard, open doorway, bookcase, framed window | [Kenney Furniture Kit](https://kenney.nl/assets/furniture-kit) | CC0 1.0 | `Assets/OperationShadow/Resources/FacilityModels/` as OBJ and MTL |
| Desk computer, generator, barrel, straight pipe, elbow pipe, cabled machine | [Kenney Space Kit](https://kenney.nl/assets/space-kit) | CC0 1.0 | Same folder, imported for consoles, machinery and overhead conduits |
| Prop_Crate3, Prop_Fan_Small, Prop_Light_Wide | [Quaternius Modular Sci-Fi Megakit, Standard](https://quaternius.com/packs/modularscifimegakit.html) | CC0 1.0 | Same folder, imported for supply crates, ventilation, and wide light fixtures |
| Concrete Floor Worn 001 | [Poly Haven](https://polyhaven.com/a/concrete_floor_worn_001) | CC0 1.0 | `Assets/OperationShadow/Resources/FacilityTextures/concrete_floor_worn_001/`, worn deck |
| Concrete Wall 003 | [Poly Haven](https://polyhaven.com/a/concrete_wall_003) | CC0 1.0 | Same texture root, `concrete_wall_003/`, structural walls |
| Metal Plate | [Poly Haven](https://polyhaven.com/a/metal_plate) | CC0 1.0 | Same texture root, `metal_plate/`, industrial panels |
| Blue Metal Plate | [Poly Haven](https://polyhaven.com/a/blue_metal_plate) | CC0 1.0 | Same texture root, `blue_metal_plate/`, metal trim |

The Kenney meshes were converted from the [CC0 GLB mirror](https://github.com/Hidencod/tge-assets). The Quaternius meshes were converted from the [Standard-pack glTF mirror](https://github.com/agentkaerf/FreeModels/tree/main/Modular%20SciFi%20MegaKit%5BStandard%5D/glTF/Props). The fan is a static mesh. The source trim texture files could not be obtained, so the three Quaternius assets use project material colors and an emissive fixture slot. The Poly Haven maps came from the [CC0 Game Forge mirror](https://github.com/npmiaman/game-forge/blob/main/assets/LICENSES.md). Source roughness was packed into smoothness alpha for URP Lit with a per-material metalness value.

## Official Humanoid costumes integrated in Phase 3

| Role | Official source | Installed files |
| --- | --- | --- |
| Player | [Battle Costume Unity-chan, Kohaku](https://unity3d.jp/unity-chan_contents/download.php?id=TPK-Hmnd-Kohaku_A&v=1.1) | Source body, head, textures and prefab under `Assets/UnityChanTPK/Models/01_kohaku_A/`. Game prefab is `Assets/OperationShadow/Resources/Characters/Player.prefab`. |
| Enemy | [Battle Costume Yuji Otori](https://unity3d.jp/unity-chan_contents/download.php?id=TPK-Hmnd-Yuji&v=1.0) | Source body, head, textures and prefab under `Assets/UnityChanTPK/Models/04_yuji/`. Game prefab is `Assets/OperationShadow/Resources/Characters/Enemy.prefab`. |

Both official Unity packages were fully downloaded and extracted. The editor verified each Humanoid avatar, converted the costume materials to URP Lit and assigned the models to the existing actors. Local adaptations retain the [Unity-chan License](https://unity3d.jp/unity-chan_contents/guideline.php?lang=en). The official archive is in [ThirdParty](ThirdParty/Unity-Chan-License-3.0.zip).

© Unity Technologies Japan/UCL.

## Optional Adobe Mixamo replacement clips

Mixamo clips are not included; Adobe authentication is required. If the course specifically requires Mixamo, sign in at [Adobe Mixamo](https://www.mixamo.com/) and select **X Bot** as the clip export source. Search for **Idle**, **Walking**, and **Running**. Use **FBX for Unity**, **Without Skin**, **30 fps**, and **In Place** for Walking and Running where offered. Save as `Idle.fbx`, `Walk.fbx`, and `Run.fbx` in `Assets/OperationShadow/Mixamo/Player/`. Unity retargets these to both verified avatars and only uses the `Enemy/` equivalents when supplied. Do not upload the costume files to Mixamo just to obtain the clips.

With the generated IndoorAIDemo open in the licensed editor, run **Tools > Operation Shadow > Import Mixamo Characters and Rebuild**. The tool imports the motion files and applies the Humanoid blend trees to the populated scene while keeping the existing lighting and navigation bake. The installed CC0 locomotion clips remain active until replaced. [Adobe Mixamo FAQ](https://helpx.adobe.com/creative-cloud/faq/mixamo-faq.html)

## Imported CC0 humanoid locomotion (Phase 4)

| Asset | Publisher/source | License | Project use |
| --- | --- | --- | --- |
| Universal Animation Library Standard v3.0 FBX | [Quaternius official itch.io download](https://quaternius.itch.io/universal-animation-library) · official pack page: [quaternius.com](https://quaternius.com/packs/universalanimationlibrary.html) | CC0 1.0 | FBX at `Assets/OperationShadow/UniversalAnimationLibrary.fbx`; original archive and license at `ThirdParty/Quaternius-UAL-CC0.zip` and `ThirdParty/Quaternius-UAL-License.txt`. |

The archive is a free, no-account download from the publisher. Unity imported a valid Humanoid avatar and 43 Humanoid clips. The controllers use `Armature|Idle_Loop`, `Armature|Walk_Loop`, and `Armature|Sprint_Loop`; the sprint clip occupies the run-speed blend point. These are genuine Quaternius animations, **not Mixamo**. The blend tree uses `Speed`, 0/1/1.8 thresholds (player) and 0/1/1.75 (enemy), with root motion disabled. The original `README.txt` and `License.txt` are retained under `ThirdParty/`.
