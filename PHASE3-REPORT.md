# Phase 3 assembly and validation

## Scene and licensing

Unity Hub’s installed Windows app is `UnityTechnologies.UnityHub_2vrhnee42bhxm!UnityHub`. The project was opened with `C:/Program Files/Unity/Hub/Editor/6000.6.8f1/Editor/Unity.exe` while Hub's licensing client was running. The editor connected to the client and resolved entitlements. Prior standalone batch runs failed to establish that IPC connection. No licensing or Windows security settings were changed.

The licensed editor saved `Assets/Scenes/IndoorAIDemo.unity` as the populated facility. Official AI Navigation 2.0.9 produced obsolete-API compile errors on this editor, so the project now resolves the official registry release 2.0.17. The NavMeshSurface baked its asset and returned complete paths to six waypoints, four mission points, and the player spawn.

The environmental lighting bake completed with four lightmaps and baked room reflection textures. The facility retained the existing material assignments, overlays, cover footprints, player controller and camera, and sentinel AI. Existing Low and Medium presets remain available for the 8 GB laptop. The editor used Intel Iris Xe graphics under Direct3D 11. There was no standalone FPS or memory benchmark.

## Characters and verification

The two official Battle Costume archives fully downloaded. Kohaku and Yuji were imported as independently verified Unity Humanoid avatars on the existing player and enemy. Scene instances use URP Lit materials and have root motion disabled. The legacy skins shifted after their first animation evaluation. Grounding now runs once after that evaluation. The final Play Mode capture measured the Yuji footwear at NavMesh root height and shows both full silhouettes. The official license archive and character sources are listed in [ASSET-MANIFEST.md](ASSET-MANIFEST.md).

Genuine Mixamo FBXs are pending Adobe sign-in. Both models currently hold rest poses. The in-place importer is ready to attach downloaded motion without regenerating the populated facility or discarding its bakes.

The Unity Play Mode validator found 110 instantiated environment meshes, valid mission and camera references and complete routes to all patrol and mission points. The gameplay smoke test passed again after both costumes were installed. It verified CharacterController translation and wall collision, third-person framing, patrol movement, detection at a clear 4-unit separation, chase, and return after the operative moved beyond the lose radius. Keyboard-input simulation, extended traversal, authenticated animation retargeting, and performance benchmarking were outside that smoke test.

The 1600 x 900 PNGs in `Screenshots/` were rendered from the live game camera in Play Mode. They include Reception, Laboratory, Security, Storage, and a staged corridor encounter. These camera captures show the 3D game view without the IMGUI overlay.
