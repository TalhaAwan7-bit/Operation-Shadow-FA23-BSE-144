using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering;

[InitializeOnLoad]
public static class ShadowSubmissionAutomation
{
    private const string CommandFile = "Library/OperationShadow.SubmissionCommand";
    private const string ClipSource = "Assets/OperationShadow/UniversalAnimationLibrary.fbx";
    private const string EvidenceFolder = "Screenshots";
    private static double nextPoll;

    static ShadowSubmissionAutomation() => EditorApplication.update += Poll;

    private static void Poll()
    {
        if (EditorApplication.timeSinceStartup < nextPoll) return;
        nextPoll = EditorApplication.timeSinceStartup + 1;
        if (EditorApplication.isCompiling || EditorApplication.isUpdating || !File.Exists(CommandFile)) return;
        string action = File.ReadAllText(CommandFile).Trim();
        if (action == "stop")
        {
            File.Delete(CommandFile);
            if (EditorApplication.isPlayingOrWillChangePlaymode) EditorApplication.isPlaying = false;
            return;
        }
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;
        File.Delete(CommandFile);
        try
        {
            switch (action)
            {
                case "integrate": IntegrateAnimations(); break;
                case "capture": ShadowCaptureBatch.Run(); break;
                case "smoke": ShadowCaptureBatch.RunSmokeTest(); break;
                case "map": CreateMapEvidence(false, false); break;
                case "navmesh": CreateMapEvidence(true, false); break;
                case "patrol": CreateMapEvidence(false, true); break;
                case "animator": OpenAnimatorEvidence(); break;
                default: throw new InvalidOperationException("Unknown submission command: " + action);
            }
            Debug.Log("Operation Shadow submission command completed: " + action);
        }
        catch (Exception e) { Debug.LogException(e); }
    }

    [MenuItem("Tools/Operation Shadow/Integrate CC0 Humanoid Animations")]
    public static void IntegrateAnimations()
    {
        if (!(AssetImporter.GetAtPath(ClipSource) is ModelImporter importer))
            throw new FileNotFoundException("Quaternius Universal Animation Library FBX is not imported.", ClipSource);
        importer.animationType = ModelImporterAnimationType.Human;
        importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
        importer.importAnimation = true;
        var takes = importer.defaultClipAnimations;
        if (takes.Length == 0) throw new InvalidOperationException("The animation FBX has no animation takes.");
        foreach (var take in takes)
        {
            take.loopTime = true;
            take.lockRootRotation = true;
            take.lockRootHeightY = true;
            take.lockRootPositionXZ = true;
        }
        importer.clipAnimations = takes;
        importer.SaveAndReimport();

        var avatar = AssetDatabase.LoadAllAssetsAtPath(ClipSource).OfType<Avatar>()
            .FirstOrDefault(a => a != null && a.isValid && a.isHuman);
        if (avatar == null) throw new InvalidOperationException("Unity could not create a valid Humanoid avatar from the Quaternius source rig.");
        var clips = AssetDatabase.LoadAllAssetsAtPath(ClipSource).OfType<AnimationClip>()
            .Where(c => c != null && c.humanMotion && !c.name.StartsWith("__preview__", StringComparison.OrdinalIgnoreCase)).ToArray();
        File.WriteAllLines("Submission/Animation-Clips-Imported.txt", clips.Select(c => c.name).OrderBy(n => n));
        AnimationClip idle = Pick(clips, "idle");
        AnimationClip walk = Pick(clips, "walk");
        AnimationClip run = Pick(clips, "run");
        // The CC0 Standard pack calls its faster forward locomotion Sprint_Loop; use that as the run-speed blend.
        if (run == null) run = Pick(clips, "sprint");
        if (run == null) run = Pick(clips, "jog");
        if (idle == null || walk == null || run == null)
            throw new InvalidOperationException("Expected a humanoid Idle, Walk and Run clip. Imported clips: " + string.Join(", ", clips.Select(c => c.name)));

        var mission = UnityEngine.Object.FindAnyObjectByType<ShadowMission>();
        if (mission == null) { EditorSceneManager.OpenScene("Assets/Scenes/IndoorAIDemo.unity"); mission = UnityEngine.Object.FindAnyObjectByType<ShadowMission>(); }
        if (mission == null || mission.player == null || mission.enemy == null) throw new InvalidOperationException("Populated Operation Shadow mission was not found.");
        AssetDatabase.SaveAssets();
        foreach (string role in new[] { "Player", "Enemy" })
        {
            string path = $"Assets/OperationShadow/Resources/{role}Animator.controller";
            var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(path);
            if (controller == null) controller = AnimatorController.CreateAnimatorControllerAtPath(path);
            if (!controller.parameters.Any(p => p.name == "Speed")) controller.AddParameter("Speed", AnimatorControllerParameterType.Float);
            var machine = controller.layers[0].stateMachine;
            foreach (var child in machine.states) machine.RemoveState(child.state);
            foreach (var child in machine.stateMachines) machine.RemoveStateMachine(child.stateMachine);
            foreach (var oldTree in AssetDatabase.LoadAllAssetsAtPath(path).OfType<BlendTree>().ToArray())
                UnityEngine.Object.DestroyImmediate(oldTree, true);
            var tree = new BlendTree
            {
                name = role + " CC0 Idle Walk Run",
                blendType = BlendTreeType.Simple1D,
                blendParameter = "Speed",
                useAutomaticThresholds = false
            };
            tree.children = new[]
            {
                new ChildMotion { motion = idle, threshold = 0f, timeScale = 1f },
                new ChildMotion { motion = walk, threshold = 1f, timeScale = 1f },
                new ChildMotion { motion = run, threshold = role == "Player" ? 1.8f : 1.75f, timeScale = 1f }
            };
            AssetDatabase.AddObjectToAsset(tree, controller);
            var locomotion = machine.AddState("Locomotion");
            locomotion.motion = tree;
            machine.defaultState = locomotion;
            EditorUtility.SetDirty(tree); EditorUtility.SetDirty(machine); EditorUtility.SetDirty(controller);
            var animator = role == "Player" ? mission.player.animator : mission.enemy.animator;
            if (animator == null || animator.avatar == null || !animator.avatar.isHuman || !animator.avatar.isValid)
                throw new InvalidOperationException(role + " does not have a valid Humanoid avatar.");
            animator.runtimeAnimatorController = controller;
            animator.applyRootMotion = false;
            animator.updateMode = AnimatorUpdateMode.Normal;
            if (role == "Player") mission.player.animator = animator;
            else mission.enemy.animator = animator;
            EditorUtility.SetDirty(animator);
        }
        EditorUtility.SetDirty(mission.player); EditorUtility.SetDirty(mission.enemy);
        EditorSceneManager.MarkSceneDirty(mission.gameObject.scene);
        EditorSceneManager.SaveScene(mission.gameObject.scene);
        AssetDatabase.SaveAssets();
        Debug.Log($"CC0 humanoid locomotion integrated on both characters: {idle.name}, {walk.name}, {run.name}; {clips.Length} humanoid clips available.");
    }

    private static AnimationClip Pick(AnimationClip[] clips, string token)
    {
        var matches = clips.Where(c => c.name.IndexOf(token, StringComparison.OrdinalIgnoreCase) >= 0).ToArray();
        if (token == "walk") matches = matches.Where(c => !ContainsAny(c.name, "back", "left", "right", "strafe", "crouch", "crawl")).ToArray();
        if (token == "run") matches = matches.Where(c => !ContainsAny(c.name, "back", "left", "right", "strafe", "crouch", "crawl")).ToArray();
        return matches.OrderBy(c => c.name.Length).FirstOrDefault();
    }

    private static bool ContainsAny(string value, params string[] terms) => terms.Any(t => value.IndexOf(t, StringComparison.OrdinalIgnoreCase) >= 0);

    [MenuItem("Tools/Operation Shadow/Prepare Animator Screenshot")]
    private static void OpenAnimatorEvidence()
    {
        var mission = UnityEngine.Object.FindAnyObjectByType<ShadowMission>();
        if (mission == null) throw new InvalidOperationException("Open the populated scene before preparing Animator evidence.");
        Selection.activeObject = mission.player.animator.runtimeAnimatorController;
        EditorApplication.ExecuteMenuItem("Window/Animation/Animator");
        Debug.Log("Animator evidence prepared with the player's real CC0 Humanoid Locomotion blend tree selected.");
    }

    [MenuItem("Tools/Operation Shadow/Capture Top-View Map")]
    private static void MenuMap() => CreateMapEvidence(false, false);
    [MenuItem("Tools/Operation Shadow/Capture NavMesh Evidence")]
    private static void MenuNav() => CreateMapEvidence(true, false);
    [MenuItem("Tools/Operation Shadow/Capture Patrol Waypoint Evidence")]
    private static void MenuPatrol() => CreateMapEvidence(false, true);

    private static void CreateMapEvidence(bool showNavmesh, bool showPatrol)
    {
        if (EditorApplication.isPlaying) throw new InvalidOperationException("Exit Play Mode before rendering submission evidence.");
        var scene = EditorSceneManager.OpenScene("Assets/Scenes/IndoorAIDemo.unity");
        var mission = UnityEngine.Object.FindAnyObjectByType<ShadowMission>();
        if (mission == null) throw new InvalidOperationException("IndoorAIDemo scene has no mission references.");
        Directory.CreateDirectory(EvidenceFolder);
        var temporaries = new System.Collections.Generic.List<GameObject>();
        var temporaryMaterials = new System.Collections.Generic.List<Material>();
        var rendererStates = new System.Collections.Generic.Dictionary<Renderer, bool>();
        Camera camera = null;
        Mesh navMesh = null;
        Material overlay = null;
        try
        {
            var go = new GameObject("__SubmissionEvidenceCamera") { hideFlags = HideFlags.HideAndDontSave };
            temporaries.Add(go);
            camera = go.AddComponent<Camera>();
            camera.orthographic = true; camera.orthographicSize = 23f; camera.aspect = 1.35f;
            camera.transform.SetPositionAndRotation(new Vector3(0, 43, 1), Quaternion.Euler(90, 0, 0));
            camera.clearFlags = CameraClearFlags.SolidColor; camera.backgroundColor = new Color(.025f, .04f, .065f);
            camera.allowHDR = false; camera.allowMSAA = false; camera.farClipPlane = 80f;
            // Evidence/map view exposes the walkable floor plan; gameplay geometry remains untouched in the saved scene.
            foreach (var renderer in UnityEngine.Object.FindObjectsByType<Renderer>())
            {
                rendererStates[renderer] = renderer.enabled;
                if (renderer.bounds.center.y > .45f || renderer.GetComponentInParent<TextMesh>() != null || renderer.GetComponentInChildren<TextMesh>() != null)
                    renderer.enabled = false;
            }
            foreach (var label in UnityEngine.Object.FindObjectsByType<TextMesh>())
                if (label.TryGetComponent<Renderer>(out var labelRenderer)) labelRenderer.enabled = false;
            if (showNavmesh)
            {
                var data = NavMesh.CalculateTriangulation();
                navMesh = new Mesh { name = "Evidence NavMesh Triangulation" };
                navMesh.indexFormat = data.vertices.Length > 65535 ? IndexFormat.UInt32 : IndexFormat.UInt16;
                var verts = data.vertices.Select(v => v + Vector3.up * .07f).ToArray();
                navMesh.vertices = verts; navMesh.triangles = data.indices; navMesh.RecalculateNormals();
                var meshObj = new GameObject("__ActualBakedNavMesh") { hideFlags = HideFlags.HideAndDontSave };
                temporaries.Add(meshObj); meshObj.AddComponent<MeshFilter>().sharedMesh = navMesh;
                var mr = meshObj.AddComponent<MeshRenderer>();
                overlay = new Material(Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Unlit/Color"));
                overlay.SetFloat("_Surface", 1f); overlay.SetFloat("_Blend", 0f);
                overlay.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha); overlay.SetInt("_DstBlend", (int)BlendMode.OneMinusSrcAlpha);
                overlay.SetInt("_ZWrite", 0); overlay.EnableKeyword("_SURFACE_TYPE_TRANSPARENT"); overlay.renderQueue = 3000;
                overlay.color = new Color(.03f, .65f, .88f, .46f); mr.sharedMaterial = overlay;
            }
            AddMapMarker(temporaries, temporaryMaterials, mission.player.transform.position, new Color(.2f, 1f, .64f));
            AddMapMarker(temporaries, temporaryMaterials, mission.enemy.transform.position, new Color(1f, .25f, .22f));
            if (showPatrol)
            {
                var waypoints = mission.enemy.waypoints;
                var coordinates = new System.Collections.Generic.List<string> { "id,x,z" };
                coordinates.AddRange(waypoints.Select((p, i) => $"P{i + 1},{p.position.x:F3},{p.position.z:F3}"));
                coordinates.Add($"PLAYER,{mission.player.transform.position.x:F3},{mission.player.transform.position.z:F3}");
                coordinates.Add($"SENTINEL,{mission.enemy.transform.position.x:F3},{mission.enemy.transform.position.z:F3}");
                for (int i = 0; i < waypoints.Length; i++)
                {
                    var marker = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                    UnityEngine.Object.DestroyImmediate(marker.GetComponent<Collider>());
                    marker.name = "__Evidence Patrol Waypoint " + (i + 1); marker.hideFlags = HideFlags.HideAndDontSave;
                    marker.transform.position = waypoints[i].position + Vector3.up * .22f; marker.transform.localScale = Vector3.one * .58f;
                    temporaries.Add(marker);
                    var mr = marker.GetComponent<Renderer>();
                    var mat = new Material(Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Unlit/Color")); mat.color = new Color(1f, .68f, .12f); mr.sharedMaterial = mat; temporaryMaterials.Add(mat);
                }
                var agent = mission.enemy.GetComponent<NavMeshAgent>();
                var routeMat = new Material(Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Unlit/Color")); routeMat.color = new Color(1f, .68f, .12f); temporaryMaterials.Add(routeMat);
                for (int i = 0; i < waypoints.Length; i++)
                {
                    var path = new NavMeshPath();
                    Vector3 start = waypoints[i].position;
                    Vector3 end = waypoints[(i + 1) % waypoints.Length].position;
                    if (!NavMesh.SamplePosition(start, out var from, 1f, agent.areaMask) ||
                        !NavMesh.SamplePosition(end, out var to, 1f, agent.areaMask) ||
                        !NavMesh.CalculatePath(from.position, to.position, agent.areaMask, path) || path.status != NavMeshPathStatus.PathComplete) continue;
                    coordinates.AddRange(path.corners.Select((p, j) => $"PATH{i + 1},{p.x:F3},{p.z:F3}"));
                    var line = new GameObject("__Evidence Patrol Route " + (i + 1)) { hideFlags = HideFlags.HideAndDontSave };
                    temporaries.Add(line); var lr = line.AddComponent<LineRenderer>(); lr.positionCount = path.corners.Length;
                    lr.SetPositions(path.corners.Select(p => p + Vector3.up * .35f).ToArray()); lr.startWidth = .15f; lr.endWidth = .15f; lr.sharedMaterial = routeMat;
                }
                File.WriteAllLines("Submission/MapCoordinates.csv", coordinates);
            }
            var rt = new RenderTexture(1800, 1330, 24, RenderTextureFormat.ARGB32);
            var old = RenderTexture.active;
            try
            {
                camera.targetTexture = rt; camera.Render(); RenderTexture.active = rt;
                var image = new Texture2D(rt.width, rt.height, TextureFormat.RGB24, false);
                image.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0); image.Apply();
                string suffix = showNavmesh ? "NavMesh" : showPatrol ? "Patrol-Waypoints" : "Top-View-Map";
                File.WriteAllBytes(EvidenceFolder + "/OperationShadow-" + suffix + ".png", image.EncodeToPNG());
                UnityEngine.Object.DestroyImmediate(image);
            }
            finally { RenderTexture.active = old; camera.targetTexture = null; rt.Release(); UnityEngine.Object.DestroyImmediate(rt); }
            Debug.Log("Rendered scene evidence from actual IndoorAIDemo geometry: " + (showNavmesh ? "baked NavMesh" : showPatrol ? "patrol route" : "top view map") + ".");
        }
        finally
        {
            if (overlay != null) UnityEngine.Object.DestroyImmediate(overlay);
            if (navMesh != null) UnityEngine.Object.DestroyImmediate(navMesh);
            foreach (var item in temporaries) if (item != null) UnityEngine.Object.DestroyImmediate(item);
            foreach (var pair in rendererStates) if (pair.Key != null) pair.Key.enabled = pair.Value;
            foreach (var material in temporaryMaterials) if (material != null) UnityEngine.Object.DestroyImmediate(material);
        }
    }

    private static void AddMapMarker(System.Collections.Generic.List<GameObject> list,
        System.Collections.Generic.List<Material> materials, Vector3 at, Color color)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        UnityEngine.Object.DestroyImmediate(go.GetComponent<Collider>());
        go.name = "__Evidence Actor Marker"; go.hideFlags = HideFlags.HideAndDontSave;
        go.transform.position = at + Vector3.up * .28f; go.transform.localScale = Vector3.one * .72f; list.Add(go);
        var material = new Material(Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Unlit/Color"));
        material.color = color; go.GetComponent<Renderer>().sharedMaterial = material; materials.Add(material);
    }
}
