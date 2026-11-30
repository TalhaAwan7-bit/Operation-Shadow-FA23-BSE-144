# Phase 2 development and testing report

## Development log

1. Backed up Assets, Packages, ProjectSettings and README in `Backups/BeforePremiumPhase2/`. Confirmed project and editor version 6000.6.8f1 and URP 17.6.0. Reviewed the sample scene, both facility bootstrap scenes, gameplay and assembly scripts, local render profiles, animation controllers, asset resources and package settings. The project and Downloads scan returned no character or Mixamo FBXs.
2. Preserved the third-person controller, mission flow, and sentinel detection and navigation logic. The sentinel now skips state updates while the game is paused. Storage mesh replacements keep the previous obstacle footprints. Ceiling lights and vent fans are decorative. The older navigation fallback can still bake against native Unity colliders when the official AI Navigation package is unavailable.
3. Imported three CC0 Quaternius meshes and one CC0 Poly Haven concrete floor set. The scene assembler applies the new art to storage, back walls, ceilings and the main deck. Kept the existing Kenney props, glass and Poly Haven walls and metal.
4. Added Esc pause/resume, restart and Low/Medium selection. Medium uses the native render scale, URP screen-space AO with downsampling, and the existing 4x MSAA setting. Low uses 0.8 render scale and 22-unit shadow distance. The room grade adds subtle bloom, neutral tonemapping and restrained contrast, with post-processing enabled in Medium. The generated editable scene sets batching flags and adds four 128px baked reflection probes.
5. Added **Tools > Operation Shadow** commands for assembly and navigation baking, environmental lighting baking, capture, and validation. The animation importer uses separate Humanoid avatars and speed-driven blend trees for genuine locomotion clips when those files are provided.

## Tests actually performed

| Check | Result |
| --- | --- |
| PowerShell and C# compilation | Passed against installed Unity 6000.6.8f1, URP assemblies and Unity .NET Standard 2.1 for player and editor code. |
| Mesh and texture files | OBJ triangle indices and MTL pairs validated. All twelve PBR image files decoded at 1024 x 1024. |
| AI behavior source preservation | Compared with backup. The sole logical change is the pause guard. |
| Unity automated capture and scene validation | Attempted via `ShadowCaptureBatch.Run`. Licensing IPC was refused and initialization timed out. The run did not reach the scene validator or write a screenshot. See `Logs/ShadowPhase2Batch.log`. |
| Windows laptop performance | Unmeasured. Presets configured for profiling on the target hardware. |

The runtime facility bootstrap remains the saved scene entry point. The fully populated editor scene, Unity navigation rebake, GI and reflection bake, gameplay visual review, and Mixamo retargeting have not run in this session. No official AI Navigation package was present in the manifest at audit time.

## Licensed editor validation

1. Open `Assets/Scenes/IndoorAIDemo.unity` in Unity Hub. Run **Tools > Operation Shadow > Install AI Navigation** if the package is missing, then **Build Facility Scene** for the populated scene. Run **Bake Environmental Lighting** to generate baked-indirect lighting and room reflections.
2. Enter Play Mode, start the mission, and run **Validate Running Scene**. It checks references, missing scripts, the six waypoints, four mission locations and instantiated imported meshes.
3. Walk and run along the doors and walls. Check collision, camera pull-in and right-mouse orbit. Approach the sentinel within 6 units with a clear line of sight, then retreat beyond 9 units. Verify patrol, detection, chase around cover and return to patrol in the Console. Check Esc pause freezes the world, resume preserves the current mission state, and R reloads a fresh mission.
4. Complete the character import in [ASSET-MANIFEST.md](ASSET-MANIFEST.md). Observe Idle, Walk and Run with no root motion and inspect patrol and chase animation.
5. Use **Capture Game View** to record the rooms, HUD, and a pursuit. Compare Low and Medium on the 8 GB laptop at the same screen resolution using the Profiler. Record frame time and memory in a Windows build, with the editor closed during each measurement.
