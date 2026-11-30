# Operation Shadow

**Student:** Talha Sarfraz  
**Registration:** FA23-BSE-144  
**COMSATS University Islamabad, Abbottabad Campus**  
**Course:** CSC495 Game Development · **Lab 09:** Intelligent Enemy AI

## Open and play

Open this project with Unity Hub and load `Assets/Scenes/IndoorAIDemo.unity`. Allow package and asset import to complete, then press Play and select **Begin operation** (or Enter). Recover three intel caches in the Experimental Laboratory, Security Control Room, and Equipment Storage; return to Reception extraction.

| Input | Action |
| --- | --- |
| WASD / arrow keys | Move relative to camera heading |
| Left Shift | Run |
| Right mouse drag | Orbit follow camera |
| E | Interact with nearby intel or extraction |
| R | Restart after starting |
| Esc | Pause/resume and graphics settings |
| Enter | Begin from title screen |

## Intelligent Enemy AI

`EnemyPatrolChase.cs` uses a NavMeshAgent and six cross-room patrol points. Patrol speed is 2 m/s; chase speed is 3.5 m/s. A visible player within 6 m starts Detection; after 0.35 s of continuous visibility, Chase begins. The sentinel pursues until distance exceeds 9 m, then returns to its patrol route. It logs state transitions in Console and draws yellow detection/red lose gizmos when selected.

The saved `IndoorAIDemo` scene has a baked NavMeshSurface and baked environmental lighting. It retains the mission systems, player CharacterController, third-person follow camera, doors, and four-room facility.

## Characters and animation provenance

The player uses the official Unity-chan Battle Costume Kohaku Humanoid; the enemy uses the distinct Yuji Otori Humanoid. The Animator controllers are separate, use a float parameter named `Speed`, and disable Apply Root Motion.

Idle/Walk/Run blending uses genuine CC0 clips from Quaternius Universal Animation Library Standard: `Armature|Idle_Loop`, `Armature|Walk_Loop`, and `Armature|Sprint_Loop` (the sprint clip is the faster run-speed blend). **These are Quaternius clips, not Mixamo.** No Mixamo clips were found locally or imported. For Adobe-authenticated Mixamo replacements, follow `ASSET-MANIFEST.md`.

## Assets and licenses

See `ASSET-MANIFEST.md` for the full mesh/texture list, official sources, import locations, and license notes. The project includes CC0 Kenney models, Quaternius props/animations, Poly Haven CC0 PBR textures, and official Unity-chan characters with the Unity-chan license archive.

## Verification record

The licensed Unity Editor opened the saved scene, imported the real animation FBX, and accepted valid Humanoid assets. The Play Mode smoke test after integration passed direct CharacterController movement, wall collision, camera framing, patrol movement, detection at 4 m, Detection → Chase, and return after moving beyond 9 m. Scene validation checks six patrol waypoints, mission/camera references, the active NavMeshAgent, and complete navigation routes.

Keyboard keypress automation, full keyboard-driven mission completion, exact 6 m boundary behavior, long-form live chase around all furniture, standalone build, and FPS/RAM benchmarking were not completed. See `Submission/Testing-Report.md` and `PROJECT-STATUS.md` for the verified scope and remaining limits.

## Editor tools

Open **Tools > Operation Shadow**. Use **Validate Running Scene**, **Run Gameplay Smoke Test**, **Capture Game View**, **Capture Top-View Map**, **Capture NavMesh Evidence**, and **Capture Patrol Waypoint Evidence** for repeatable checks/captures. Do not run **Build Facility Scene** unless intentionally regenerating the environment.

## Submission

Deliverables are in `Submission/`: a labelled map, evidence screenshots, testing report, 5-page PDF, and a project ZIP containing `Assets`, `Packages`, `ProjectSettings`, license/source files, and documentation. The ZIP omits generated `Library`, `Temp`, `Logs`, and `obj` folders. No gameplay video was recorded because no desktop recording utility was installed.

Unity Editor 6000.6.8f1 · URP 17.6.0 · AI Navigation 2.0.17
