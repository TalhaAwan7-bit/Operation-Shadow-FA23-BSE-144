# Operation Shadow — Project Status

**Student:** Talha Sarfraz · **Registration:** FA23-BSE-144  
**COMSATS University Islamabad, Abbottabad Campus**  
**Course:** CSC495 Game Development · **Lab:** 09 — Intelligent Enemy AI

## Verified implementation

- Unity 6.6 editor: **6000.6.8f1**, project render pipeline: URP 17.6.0, official AI Navigation 2.0.17.
- The existing `Assets/Scenes/IndoorAIDemo.unity`, baked facility lighting, NavMesh, mission objects, player controller, follow camera, and patrol/chase logic were preserved. A pre-Phase-4 copy of the working scene is in `Submission/Backups/`.
- The licensed Unity Editor opened this project and resolved Unity Personal entitlements. No licensing/security bypass was used.
- Official Unity-chan Humanoid models: Kohaku player and Yuji enemy. Actual animation clips from Quaternius Universal Animation Library Standard were downloaded from its official itch.io page and imported as a Humanoid FBX.
- Both Animator controllers use the `Speed` float and an Idle/Walk/Run locomotion blend tree. The faster motion is the pack's source-named `Sprint_Loop`; it is disclosed as a run-speed substitute, not Mixamo.
- Editor Play Mode smoke test after animation integration passed: CharacterController motion and wall collision, third-person framing, patrol movement, detection at 4 m, Detection → Chase, and return after moving beyond the 9 m lose radius. Six waypoint and mission paths were validated complete by the scene validator in the previous licensed-editor run; the submission evidence also renders the baked NavMesh and route points from this scene.
- Current screenshots are generated from actual scene rendering or captured from the Unity Editor. The annotated map is a top-down camera render of the actual floor geometry; patrol route annotations are derived from Unity NavMesh paths.

## Remaining limitations

- Adobe Mixamo Idle/Walk/Run FBXs were not present locally and require Adobe sign-in. No Mixamo assets are claimed. The installed clips are CC0 Quaternius clips: `Armature|Idle_Loop`, `Armature|Walk_Loop`, and `Armature|Sprint_Loop`.
- The Play Mode smoke test drives CharacterController motion directly; it does not automate physical WASD/Shift keypresses. A build-target performance/FPS benchmark was not run. The 8 GB target is supported by the existing Low/Medium quality settings and modest imported animation pack, but not benchmark-certified.
- A separate gameplay video was not recorded because no screen-recording utility (FFmpeg/OBS/VLC) is installed. Capture from Unity's Game view using Windows Game Bar or another recorder if a video is required.
- After downloading and opening the project on another machine, let Unity import assets, open `Assets/Scenes/IndoorAIDemo.unity`, and enter Play Mode. Mixamo integration is optional; if required by the course, download genuine clips using the instructions in `ASSET-MANIFEST.md` and then use `Tools > Operation Shadow > Import Mixamo Characters and Rebuild`.

## Submission contents

See `Submission/Operation-Shadow-FA23-BSE-144.pdf`, the evidence images, the project ZIP, and the project/asset references. `Submission/Testing-Report.md` distinguishes measured Play Mode checks from behaviors not automated.

## Final package

- PDF report: Submission/Operation-Shadow-FA23-BSE-144.pdf (5 report sections; exported from the accompanying HTML).
- Unity project ZIP: Submission/Operation-Shadow-FA23-BSE-144.zip (Assets, Packages, ProjectSettings, ThirdParty and project documentation; checked 465 entries, no Library/Temp/Logs/obj/UserSettings).
- Nine evidence images are in Submission/Screenshots/, including actual Unity scene renders, NavMesh, patrol waypoints, facility map and Editor Animator capture.
- Report and detailed testing scope: Submission/Testing-Report.md.
