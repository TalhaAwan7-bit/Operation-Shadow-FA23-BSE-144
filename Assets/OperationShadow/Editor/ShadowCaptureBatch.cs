using System;
using System.IO;
using System.Collections;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.AI;

[InitializeOnLoad]
public static class ShadowCaptureBatch
{
    private const string Running = "OperationShadow.CaptureRunning";
    private const string Smoke = "OperationShadow.SmokeRunning";

    static ShadowCaptureBatch()
    {
        EditorApplication.playModeStateChanged += OnPlayModeChanged;
    }

    [MenuItem("Tools/Operation Shadow/Capture Game View")]
    private static void CaptureGameView()
    {
        if (!EditorApplication.isPlaying)
        {
            Debug.LogWarning("Enter Play Mode and frame the game before capturing.");
            return;
        }
        string folder = Path.Combine(Directory.GetCurrentDirectory(), "Screenshots");
        Directory.CreateDirectory(folder);
        string path = Path.Combine(folder, $"OperationShadow-{DateTime.Now:yyyyMMdd-HHmmss}.png");
        ScreenCapture.CaptureScreenshot(path);
        Debug.Log("Requested Game view capture at " + path);
    }

    [MenuItem("Tools/Operation Shadow/Validate Running Scene")]
    private static void ValidateRunningScene()
    {
        if (!EditorApplication.isPlaying)
        {
            Debug.LogWarning("Enter Play Mode before validating the assembled facility.");
            return;
        }
        try
        {
            int meshCount = ValidateScene();
            Debug.Log($"Validated 6 patrol waypoints, 4 mission locations, controller and camera references, and {meshCount} imported mesh instances.");
        }
        catch (Exception exception) { Debug.LogException(exception); }
    }

    private static int ValidateScene()
    {
        var mission = UnityEngine.Object.FindAnyObjectByType<ShadowMission>();
        if (mission == null || mission.player == null || mission.enemy == null || mission.extraction == null ||
            mission.terminals == null || mission.terminals.Length != 3)
            throw new InvalidOperationException("Required mission references are missing.");
        if (mission.player.GetComponent<CharacterController>() == null || mission.player.view == null ||
            mission.player.view.target != mission.player.transform || mission.enemy.target != mission.player.transform)
            throw new InvalidOperationException("Player controller, camera, or sentinel target is missing.");
        var agent = mission.enemy.GetComponent<NavMeshAgent>();
        if (agent == null || !agent.isOnNavMesh || mission.enemy.waypoints == null || mission.enemy.waypoints.Length != 6)
            throw new InvalidOperationException("Sentinel is off the navigation mesh or its patrol is incomplete.");

        foreach (var waypoint in mission.enemy.waypoints) ValidatePath(agent, waypoint);
        foreach (var terminal in mission.terminals) ValidatePath(agent, terminal);
        ValidatePath(agent, mission.extraction);

        foreach (var item in UnityEngine.Object.FindObjectsByType<Transform>(FindObjectsInactive.Include))
            if (GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(item.gameObject) != 0)
                throw new InvalidOperationException("Missing script on " + item.name);

        int count = 0;
        foreach (var mesh in UnityEngine.Object.FindObjectsByType<MeshFilter>())
            if (mesh.sharedMesh != null &&
                AssetDatabase.GetAssetPath(mesh.sharedMesh).Contains("/FacilityModels/")) count++;
        if (count == 0) throw new InvalidOperationException("No imported environment meshes were instantiated.");
        return count;
    }

    private static void ValidatePath(NavMeshAgent agent, Transform target)
    {
        var path = new NavMeshPath();
        if (target == null || !NavMesh.SamplePosition(target.position, out var sample, 1f, agent.areaMask) ||
            !agent.CalculatePath(sample.position, path) || path.status != NavMeshPathStatus.PathComplete)
            throw new InvalidOperationException("A patrol or mission point is unreachable.");
    }

    [MenuItem("Tools/Operation Shadow/Run Gameplay Smoke Test")]
    public static void RunSmokeTest()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;
        SessionState.SetBool(Smoke, true);
        Run();
    }

    public static void Run()
    {
        SessionState.SetBool(Running, true);
        EditorSceneManager.OpenScene("Assets/Scenes/IndoorAIDemo.unity");
        EditorApplication.isPlaying = true;
    }

    private static void OnPlayModeChanged(PlayModeStateChange state)
    {
        if (!SessionState.GetBool(Running, false) || state != PlayModeStateChange.EnteredPlayMode) return;
        EditorApplication.delayCall += SessionState.GetBool(Smoke, false) ? StartSmokeTest : Capture;
    }

    private static void StartSmokeTest()
    {
        var mission = UnityEngine.Object.FindAnyObjectByType<ShadowMission>();
        mission.StartCoroutine(GameplaySmokeTest(mission));
    }

    private static IEnumerator GameplaySmokeTest(ShadowMission mission)
    {
        try
        {
            ValidateScene();
            mission.SendMessage("Begin");
            var controller = mission.player.GetComponent<CharacterController>();
            var playerStart = controller.transform.position;
            controller.Move(Vector3.right * .6f);
            if (Vector3.Distance(controller.transform.position, playerStart) < .45f)
                throw new InvalidOperationException("CharacterController did not move in clear space.");

            Teleport(controller, new Vector3(-19.67f, .06f, -13));
            var hit = controller.Move(Vector3.left * 2f);
            if ((hit & CollisionFlags.Sides) == 0 || controller.transform.position.x < -20.3f)
                throw new InvalidOperationException("CharacterController did not stop at the perimeter wall.");
            Teleport(controller, playerStart);
            yield return new WaitForSeconds(.55f);
            var camera = Camera.main;
            Vector3 view = playerStart + Vector3.up * 1.25f - camera.transform.position;
            if (view.magnitude > 6f || Vector3.Dot(camera.transform.forward, view.normalized) < .82f)
                throw new InvalidOperationException("Third-person camera did not frame the operative.");

            var sentinel = mission.enemy;
            var beforePatrol = sentinel.transform.position;
            yield return new WaitForSeconds(.65f);
            if (sentinel.State != EnemyPatrolChase.BehaviourState.Patrol ||
                Vector3.Distance(beforePatrol, sentinel.transform.position) < .25f)
                throw new InvalidOperationException("Sentinel did not move along patrol.");

            Teleport(controller, sentinel.transform.position + new Vector3(0, .06f, -4f));
            yield return new WaitForSeconds(.16f);
            if (sentinel.State != EnemyPatrolChase.BehaviourState.Detection)
                throw new InvalidOperationException("Sentinel did not detect a clear target at 4 units.");
            yield return new WaitForSeconds(.35f);
            if (sentinel.State != EnemyPatrolChase.BehaviourState.Chase)
                throw new InvalidOperationException("Sentinel did not enter chase.");
            Teleport(controller, playerStart);
            yield return new WaitForSeconds(.20f);
            if (sentinel.State != EnemyPatrolChase.BehaviourState.ReturnToPatrol &&
                sentinel.State != EnemyPatrolChase.BehaviourState.Patrol)
                throw new InvalidOperationException("Sentinel did not resume patrol after losing the target.");
            Debug.Log("Phase 3 smoke passed: movement, wall collision, camera, patrol, detection, chase and return.");
        }
        finally
        {
            SessionState.SetBool(Running, false);
            SessionState.SetBool(Smoke, false);
            EditorApplication.isPlaying = false;
        }
    }

    private static void Teleport(CharacterController controller, Vector3 position)
    {
        controller.enabled = false;
        controller.transform.position = position;
        controller.enabled = true;
        Physics.SyncTransforms();
    }

    private static void Capture()
    {
        var mission = UnityEngine.Object.FindAnyObjectByType<ShadowMission>();
        if (mission == null) throw new InvalidOperationException("Generated mission was not found.");
        mission.StartCoroutine(CaptureSequence(mission));
    }

    private static IEnumerator CaptureSequence(ShadowMission mission)
    {
        int status = 1;
        try
        {
            mission.SendMessage("Begin");
            var camera = Camera.main;
            if (camera == null) throw new InvalidOperationException("Generated camera was not found.");
            int count = ValidateScene();
            Directory.CreateDirectory("Screenshots");
            yield return null;
            SaveCamera(camera, "Screenshots/Phase3-Reception.png");

            mission.player.enabled = false;
            mission.player.view.enabled = false;
            mission.enemy.enabled = false;
            var controller = mission.player.GetComponent<CharacterController>();
            string[] roomNames = { "Laboratory", "Security", "Storage" };
            for (int i = 0; i < roomNames.Length; i++)
            {
                var point = mission.terminals[i].position;
                Vector3 forward = i == 2 ? Vector3.back : Vector3.forward;
                Vector3 position = point - forward * 3f;
                position.y = .06f;
                Teleport(controller, position);
                mission.player.model.rotation = Quaternion.LookRotation(forward);
                Vector3 anchor = position + Vector3.up * 1.25f;
                Vector3 shoulder = Vector3.Cross(Vector3.up, forward);
                Vector3 cameraPosition = anchor - forward * 3.4f + shoulder * .88f + Vector3.up * .54f;
                camera.transform.SetPositionAndRotation(cameraPosition,
                    Quaternion.LookRotation(anchor + shoulder * .45f - cameraPosition));
                yield return null;
                SaveCamera(camera, "Screenshots/Phase3-" + roomNames[i] + ".png");
            }
            Teleport(controller, new Vector3(0, .06f, 7f));
            mission.player.model.rotation = Quaternion.identity;
            var sentry = mission.enemy.GetComponent<NavMeshAgent>();
            if (sentry.Warp(new Vector3(0, 0, 10.2f)))
            {
                sentry.transform.rotation = Quaternion.LookRotation(Vector3.back);
                Vector3 encounterCamera = new Vector3(.92f, 1.95f, 3.7f);
                camera.transform.SetPositionAndRotation(encounterCamera,
                    Quaternion.LookRotation(new Vector3(.5f, 1.15f, 8.9f) - encounterCamera));
                yield return null;
                var visual = mission.enemy.animator.transform;
                var skin = new Mesh();
                foreach (var renderer in visual.GetComponentsInChildren<SkinnedMeshRenderer>())
                {
                    if (renderer.sharedMesh == null)
                    {
                        Debug.LogWarning("Enemy wardrobe mesh missing: " + renderer.name);
                        continue;
                    }
                    if (renderer.name != "Pants" && renderer.name != "Shoes") continue;
                    renderer.BakeMesh(skin);
                    float min = float.PositiveInfinity, max = float.NegativeInfinity;
                    foreach (var vertex in skin.vertices)
                    {
                        float y = renderer.transform.TransformPoint(vertex).y;
                        min = Mathf.Min(min, y);
                        max = Mathf.Max(max, y);
                    }
                    Debug.Log($"Enemy outfit {renderer.name}: {min:F2} to {max:F2}m, root {mission.enemy.transform.position.y:F2}m.");
                }
                UnityEngine.Object.Destroy(skin);
                SaveCamera(camera, "Screenshots/Phase3-Encounter.png");
            }
            Debug.Log($"Shadow gameplay camera rendered with {count} imported mesh instances.");
            status = 0;
        }
        finally
        {
            SessionState.SetBool(Running, false);
            if (Application.isBatchMode) EditorApplication.Exit(status);
            else EditorApplication.isPlaying = false;
        }
    }

    private static void SaveCamera(Camera camera, string path)
    {
        var target = new RenderTexture(1600, 900, 24, RenderTextureFormat.ARGB32);
        var shot = new Texture2D(1600, 900, TextureFormat.RGB24, false);
        RenderTexture previous = RenderTexture.active;
        try
        {
            var request = new RenderPipeline.StandardRequest { destination = target };
            RenderPipeline.SubmitRenderRequest(camera, request);
            RenderTexture.active = target;
            shot.ReadPixels(new Rect(0, 0, 1600, 900), 0, 0);
            shot.Apply();
            File.WriteAllBytes(path, shot.EncodeToPNG());
        }
        finally
        {
            RenderTexture.active = previous;
            UnityEngine.Object.DestroyImmediate(shot);
            UnityEngine.Object.DestroyImmediate(target);
        }
    }
}