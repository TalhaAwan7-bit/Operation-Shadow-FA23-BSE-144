using System;
using System.Linq;
using System.Collections.Generic;
#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
#endif
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

public sealed partial class ShadowFacility : MonoBehaviour
{
    private const string Folder = "Assets/OperationShadow";
    private const string ScenePath = "Assets/Scenes/IndoorAIDemo.unity";
    private static Material floor, deckConcrete, metal, concrete, trim, teal, amber, violet, red, white;
    private static Transform facility;

    private Material[] runtimeMaterials;
    private NavMeshData runtimeNavigation;
    private NavMeshDataInstance runtimeInstance;

    private void Awake() => Assemble(this);

    private void OnDestroy()
    {
        if (runtimeInstance.valid) runtimeInstance.Remove();
        if (runtimeNavigation != null) Destroy(runtimeNavigation);
        ReleaseLighting();
        if (runtimeMaterials != null)
            foreach (var material in runtimeMaterials) Destroy(material);
    }

#if UNITY_EDITOR
    private static UnityEditor.PackageManager.Requests.AddRequest navigationInstall;

    [MenuItem("Tools/Operation Shadow/Install AI Navigation")]
    private static void InstallNavigation()
    {
        if (navigationInstall != null) return;
        navigationInstall = UnityEditor.PackageManager.Client.Add("com.unity.ai.navigation@2.0.17");
        EditorApplication.update += ReportNavigationInstall;
    }

    private static void ReportNavigationInstall()
    {
        if (!navigationInstall.IsCompleted) return;
        EditorApplication.update -= ReportNavigationInstall;
        if (navigationInstall.Status == UnityEditor.PackageManager.StatusCode.Success)
            Debug.Log("AI Navigation installed. The facility can now be baked in the editor.");
        else
            Debug.LogError(navigationInstall.Error.message);
        navigationInstall = null;
    }

    [MenuItem("Tools/Operation Shadow/Build Facility Scene")]
    public static void Build()
    {
        if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        ShadowAnimation.Prepare();
        Assemble(null);
        if (!EditorSceneManager.SaveScene(scene, ScenePath))
            throw new InvalidOperationException("Could not save " + ScenePath);
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true),
            new EditorBuildSettingsScene("Assets/Scenes/Operation Shadow.unity", true) };
        PlayerSettings.productName = "Operation Shadow";
        AssetDatabase.SaveAssets();
    }
#endif

    private static void Assemble(ShadowFacility initializer)
    {
        floor = Paint("Deck", 0x263448);
        deckConcrete = Paint("Worn Concrete Deck", 0x747880);
        metal = Paint("Gunmetal", 0x344960);
        concrete = Paint("Wall Concrete", 0x596775);
        trim = Paint("Ceramic", 0x8ca6b9);
        teal = Paint("Ion Cyan", 0x38ddd0, true);
        amber = Paint("Safety Amber", 0xffbb52, true);
        violet = Paint("Lab Violet", 0xa986ff, true);
        red = Paint("Sentinel Red", 0xff544c, true);
        white = Paint("Operative Armor", 0xe8f5fc);
        if (initializer != null) initializer.runtimeMaterials = new[] { floor, deckConcrete, metal, concrete, trim, teal, amber, violet, red, white };
        ApplyFacilityTextures();
        facility = new GameObject("Research Facility").transform;
        Box("Foundation", 0, -.2f, 0, 41, .4f, 37, deckConcrete, facility);
        Wall(0, -18.5f, 41, .4f);
        Wall(0, 18.5f, 41, .4f);
        Wall(-20.5f, 0, .4f, 37);
        Wall(20.5f, 0, .4f, 37);

        var mission = new GameObject("Operation Shadow").AddComponent<ShadowMission>();
        mission.terminals = new Transform[3];
        Room(-12, -11, "RECEPTION", teal, 0, mission);
        Room(-12, 11, "EXPERIMENTAL LABORATORY", violet, 1, mission);
        Room(12, 11, "SECURITY CONTROL ROOM", red, 2, mission);
        Room(12, -11, "EQUIPMENT STORAGE", amber, 3, mission);

        for (int i = -17; i <= 17; i += 2)
        {
            Box("Transit dash", 0, .012f, i, .13f, .02f, .8f, trim, facility, false);
            Box("Crossing dash", i, .012f, 0, .8f, .02f, .13f, trim, facility, false);
        }

        DressFacility();
        Physics.SyncTransforms();
        NavMeshDataInstance validationMesh = default;
        var surfaceType = Type.GetType("Unity.AI.Navigation.NavMeshSurface, Unity.AI.Navigation");
        if (surfaceType != null)
        {
            var surface = facility.gameObject.AddComponent(surfaceType);
            var collection = surfaceType.GetProperty("collectObjects");
            collection.SetValue(surface, Enum.Parse(collection.PropertyType, "Children"));
            surfaceType.GetProperty("layerMask").SetValue(surface, (LayerMask)(1 << 8));
            surfaceType.GetProperty("useGeometry").SetValue(surface, NavMeshCollectGeometry.PhysicsColliders);
            surfaceType.GetMethod("BuildNavMesh").Invoke(surface, null);
            var dataProperty = surfaceType.GetProperty("navMeshData");
            var data = (NavMeshData)dataProperty.GetValue(surface);
            if (data == null) throw new InvalidOperationException("NavMesh bake failed.");
#if UNITY_EDITOR
            if (initializer == null)
            {
                string navPath = Folder + "/Facility Navigation.asset";
                var existing = AssetDatabase.LoadAssetAtPath<NavMeshData>(navPath);
                if (existing == null) AssetDatabase.CreateAsset(data, navPath);
                else
                {
                    EditorUtility.CopySerialized(data, existing);
                    surfaceType.GetMethod("RemoveData").Invoke(surface, null);
                    dataProperty.SetValue(surface, existing);
                    surfaceType.GetMethod("AddData").Invoke(surface, null);
                    DestroyImmediate(data);
                }
            }
            else
#endif
            if (initializer != null) initializer.runtimeNavigation = data;
        }
        else
        {
            var sources = new List<NavMeshBuildSource>();
            foreach (var collider in facility.GetComponentsInChildren<BoxCollider>())
            {
                if (collider.gameObject.layer != 8) continue;
                sources.Add(new NavMeshBuildSource
                {
                    shape = NavMeshBuildSourceShape.Box,
                    transform = collider.transform.localToWorldMatrix,
                    size = collider.size,
                    component = collider
                });
            }
            var data = NavMeshBuilder.BuildNavMeshData(NavMesh.GetSettingsByIndex(0),
                sources, new Bounds(Vector3.zero, new Vector3(44, 8, 40)), Vector3.zero, Quaternion.identity);
            if (data == null) throw new InvalidOperationException("NavMesh bake failed.");
#if UNITY_EDITOR
            if (initializer == null)
            {
                const string path = Folder + "/Fallback Facility Navigation.asset";
                var saved = AssetDatabase.LoadAssetAtPath<NavMeshData>(path);
                if (saved == null) AssetDatabase.CreateAsset(data, path);
                else
                {
                    EditorUtility.CopySerialized(data, saved);
                    DestroyImmediate(data);
                    data = saved;
                }
                var baked = facility.gameObject.AddComponent<ShadowBakedNavigation>();
                baked.data = data;
                // Register temporarily for the edit-time connectivity check.
                validationMesh = NavMesh.AddNavMeshData(data);
            }
            else
#endif
            {
                initializer.runtimeNavigation = data;
                initializer.runtimeInstance = NavMesh.AddNavMeshData(data);
            }
        }

        var operative = new GameObject("Shadow operative");
        operative.transform.position = new Vector3(-12, .06f, -13);
        var controller = operative.AddComponent<CharacterController>();
        controller.center = new Vector3(0, .9f, 0);
        controller.height = 1.8f;
        controller.radius = .35f;
        mission.player = operative.AddComponent<IndoorPlayerController>();
        mission.player.model = Actor(operative.transform, white, teal);
        mission.player.animator = ShadowAnimation.Attach(mission.player.model, "Player");
        mission.player.model = mission.player.animator.transform;

        var sentinel = new GameObject("Security sentinel");
        sentinel.transform.position = new Vector3(0, 0, 13);
        var agent = sentinel.AddComponent<NavMeshAgent>();
        agent.radius = .42f;
        agent.height = 1.8f;
        agent.stoppingDistance = .25f;
        agent.acceleration = 14;
        agent.angularSpeed = 480;
        agent.speed = EnemyPatrolChase.PatrolSpeed;
        Transform sentinelModel = Actor(sentinel.transform, metal, red);
        mission.enemy = sentinel.AddComponent<EnemyPatrolChase>();
        mission.enemy.target = operative.transform;
        mission.enemy.animator = ShadowAnimation.Attach(sentinelModel, "Enemy");

        var patrolPositions = new[] { new Vector3(0, 0, 5), new Vector3(-12, 0, 7),
            new Vector3(12, 0, 7), new Vector3(12, 0, -7), new Vector3(0, 0, -12),
            new Vector3(-12, 0, -7) };
        mission.enemy.waypoints = new Transform[patrolPositions.Length];
        var route = new GameObject("Sentinel patrol route").transform;
        for (int i = 0; i < patrolPositions.Length; i++)
        {
            var waypoint = new GameObject($"Waypoint {i + 1}").transform;
            waypoint.SetParent(route, false);
            waypoint.position = patrolPositions[i];
            mission.enemy.waypoints[i] = waypoint;
        }

        var camera = new GameObject("Follow camera").AddComponent<Camera>();
        camera.gameObject.tag = "MainCamera";
        camera.gameObject.AddComponent<AudioListener>();
        camera.transform.SetPositionAndRotation(new Vector3(-11.45f, 2.65f, -17.5f), Quaternion.Euler(15, 0, 0));
        camera.orthographic = false;
        camera.fieldOfView = 64;
        camera.allowMSAA = true;
        camera.nearClipPlane = .07f;
        camera.farClipPlane = 62;
        camera.clearFlags = CameraClearFlags.SolidColor;
        camera.backgroundColor = new Color(.015f, .025f, .045f);
        camera.gameObject.AddComponent<IndoorFollowCamera>().target = operative.transform;
        mission.player.view = camera.GetComponent<IndoorFollowCamera>();

        var sun = new GameObject("Overhead lighting").AddComponent<Light>();
        sun.type = LightType.Directional;
        sun.intensity = 1.05f;
        sun.color = new Color(.78f, .88f, 1f);
        sun.shadows = LightShadows.Soft;
        sun.shadowStrength = .64f;
        sun.transform.rotation = Quaternion.Euler(56, -35, 0);
        RenderSettings.ambientMode = AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(.47f, .53f, .63f);
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.Linear;
        RenderSettings.fogColor = new Color(.08f, .12f, .17f);
        RenderSettings.fogStartDistance = 13;
        RenderSettings.fogEndDistance = 46;
        ConfigureLighting(camera, initializer);

        try
        {
            foreach (var target in patrolPositions.Concat(mission.terminals.Select(t => t.position))
                         .Append(mission.extraction.position).Append(mission.player.transform.position))
            {
                var path = new NavMeshPath();
                if (!NavMesh.SamplePosition(target, out var hit, 2f, NavMesh.AllAreas) ||
                    !NavMesh.CalculatePath(sentinel.transform.position, hit.position, NavMesh.AllAreas, path) || path.status != NavMeshPathStatus.PathComplete)
                    throw new InvalidOperationException("Unreachable facility position " + target);
            }

        }
        finally
        {
            if (validationMesh.valid) validationMesh.Remove();
        }
        Debug.Log("Operation Shadow generated. All six patrol waypoints, four room targets, and player spawn have complete NavMesh paths from the sentinel spawn.");
    }

    private static void Room(float x, float z, string name, Material accent, int index, ShadowMission mission)
    {
        var room = new GameObject(name).transform;
        room.SetParent(facility, false);
        float side = Mathf.Sign(z);
        float entry = z - 8 * side;
        Wall(x - 8, z, .35f, 16);
        Wall(x + 8, z, .35f, 16);
        Wall(x - 4.9f, entry, 6.2f, .35f);
        Wall(x + 4.9f, entry, 6.2f, .35f);
        Box("Doorway left jamb", x - 1.85f, 1.1f, entry, .25f, 2.2f, .65f, accent, room, false);
        Box("Doorway right jamb", x + 1.85f, 1.1f, entry, .25f, 2.2f, .65f, accent, room, false);
        Box("Threshold", x, .018f, entry, 3.3f, .03f, .34f, accent, room, false);
        for (int i = 0; i < 8; i++)
        {
            Box("Deck seam", x, .01f, z - 7 + i * 2, 14.9f, .016f, .028f, trim, room, false);
            Box("Edge lighting", x - 7.55f, .07f, z - 7 + i * 2, .09f, .08f, 1.25f, accent, room, false);
            Box("Edge lighting", x + 7.55f, .07f, z - 7 + i * 2, .09f, .08f, 1.25f, accent, room, false);
        }
        for (int i = 0; i < 6; i++)
        {
            float propX = x + (i % 2 == 0 ? -5.4f : 5.4f);
            float propZ = z + (i / 2 - 1) * 4;
            Furnish(propX, propZ, index, i, accent, room);
        }
        var fixture = new GameObject(name + " task lighting").AddComponent<Light>();
        fixture.transform.SetParent(room, false);
        fixture.transform.position = new Vector3(x, 3.15f, z);
        fixture.type = LightType.Point;
        fixture.range = 12;
        fixture.intensity = 2.4f;
        fixture.color = Color.Lerp(Color.white, index % 2 == 0 ? teal.color : amber.color, .34f);
        fixture.shadows = LightShadows.None;

        var marker = Box(index == 0 ? "Extraction pad" : "Research intel", x, .045f, z + side * 3,
            1.8f, .08f, 1.8f, accent, room, false);
        Label(index == 0 ? "EXFIL" : "INTEL " + index, x, .09f, z + side * 3, room, .24f).SetParent(marker, true);
        Box("Intel beacon", x, .40f, z + side * 3, .24f, .72f, .24f, accent, room, false)
            .SetParent(marker, true);
        if (index == 0) mission.extraction = marker;
        else mission.terminals[index - 1] = marker;
    }

    private static void Furnish(float x, float z, int roomIndex, int i, Material accent, Transform parent)
    {
        if (FurnishFromModels(x, z, roomIndex, i, parent)) return;
        if (roomIndex == 3)
        {
            if (i % 2 == 0)
            {
                Box("Storage rack footprint", x, .18f, z, 2.6f, .36f, 1.35f, metal, parent);
                for (int level = 1; level <= 3; level++)
                {
                    Box("Rack shelf", x, level * .59f, z, 2.6f, .10f, 1.35f, trim, parent, false);
                    Box("Supply case", x - .4f, level * .59f + .23f, z, 1.1f, .36f, .86f, metal, parent, false);
                }
                for (int post = -1; post <= 1; post += 2)
                    Box("Rack upright", x + post * 1.25f, 1.02f, z, .12f, 2.04f, 1.3f, metal, parent);
            }
            else
            {
                Box("Cargo crate", x, .52f, z, 2.1f, 1.04f, 1.45f, metal, parent);
                for (int strap = -1; strap <= 1; strap += 2)
                    Box("Crate reinforcement", x + strap * .75f, .53f, z, .14f, 1.08f, 1.49f, accent, parent, false);
            }
            return;
        }
        if (roomIndex == 0 && i >= 4)
        {
            Box("Security barrier", x, .51f, z, 2.5f, 1.02f, .58f, metal, parent);
            for (int stripe = -4; stripe <= 4; stripe++)
                Box("Hazard stripe", x + stripe * .24f, 1.04f, z, .10f, .03f, .58f, amber, parent, false);
            return;
        }
        Box(roomIndex == 1 ? "Lab bench" : "Console desk", x, .53f, z, 2.5f, 1.06f, 1.3f, metal, parent);
        Box("Work surface", x, 1.07f, z, 2.68f, .12f, 1.42f, trim, parent, false);
        if (roomIndex == 1)
        {
            for (int vial = -1; vial <= 1; vial++)
            {
                Box("Specimen chamber", x + vial * .68f, 1.44f, z, .46f, .64f, .55f, metal, parent, false);
                Box("Specimen viewport", x + vial * .68f, 1.48f, z - .29f, .31f, .36f, .04f, accent, parent, false);
            }
            return;
        }
        Box("Computer chassis", x + .87f, 1.38f, z, .48f, .50f, .85f, metal, parent, false);
        Box("Monitor stand", x - .3f, 1.28f, z, .2f, .35f, .2f, metal, parent, false);
        Box("Monitor housing", x - .3f, 1.63f, z, 1.25f, .68f, .19f, metal, parent, false);
        Box("Monitor display", x - .3f, 1.63f, z - .107f, 1.09f, .51f, .025f, accent, parent, false);
        Box("Keyboard", x - .3f, 1.15f, z - .43f, .72f, .045f, .27f, floor, parent, false);
    }

    private static Transform Actor(Transform actor, Material armor, Material visor)
    {
        var model = new GameObject("Armor").transform;
        model.SetParent(actor, false);
        Box("Torso", 0, .92f, 0, .62f, .69f, .45f, armor, model, false);
        Box("Helmet", 0, 1.48f, .04f, .48f, .42f, .43f, armor, model, false);
        Box("Visor", 0, 1.5f, .267f, .40f, .13f, .04f, visor, model, false);
        Box("Pack", 0, .99f, -.31f, .46f, .41f, .21f, visor, model, false);
        for (int side = -1; side <= 1; side += 2)
        {
            Box(side < 0 ? "Left Arm" : "Right Arm", side * .38f, .98f, 0, .19f, .50f, .28f, armor, model, false);
            Box(side < 0 ? "Left Boot" : "Right Boot", side * .17f, .28f, .055f, .24f, .56f, .40f, metal, model, false);
        }
        return model;
    }

    private static void Wall(float x, float z, float w, float d)
    {
        Box("Structural wall", x, 1.05f, z, w, 2.1f, d, concrete, facility);
        Box("Wall coping", x, 2.1f, z, w + .07f, .12f, d + .07f, trim, facility, false);
    }

    private static Transform Label(string value, float x, float y, float z, Transform parent, float size)
    {
        var label = new GameObject(value).AddComponent<TextMesh>();
        label.transform.SetParent(parent);
        label.transform.SetPositionAndRotation(new Vector3(x, y, z), Quaternion.Euler(90, 0, 0));
        label.transform.localScale = Vector3.one;
        label.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        label.GetComponent<MeshRenderer>().sharedMaterial = label.font.material;
        label.text = value;
        label.anchor = TextAnchor.MiddleCenter;
        label.alignment = TextAlignment.Center;
        label.fontSize = 64;
        label.characterSize = size * .32f;
        label.color = Color.white;
        label.gameObject.AddComponent<ShadowWorldLabel>();
        return label.transform;
    }

    private static Transform Box(string name, float x, float y, float z, float w, float h, float d,
        Material material, Transform parent, bool solid = true)
    {
        var box = GameObject.CreatePrimitive(PrimitiveType.Cube);
        box.name = name;
        box.transform.SetParent(parent);
        box.transform.position = parent.IsChildOf(facility) || parent == facility
            ? new Vector3(x, y, z) : parent.TransformPoint(new Vector3(x, y, z));
        box.transform.localScale = new Vector3(w, h, d);
        box.GetComponent<Renderer>().sharedMaterial = material;
        if (solid) box.layer = 8;
        else UnityEngine.Object.DestroyImmediate(box.GetComponent<Collider>());
        return box.transform;
    }

    private static Material Paint(string name, int rgb, bool emissive = false)
    {
#if UNITY_EDITOR
        string path = Folder + "/" + name + ".mat";
        var material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material != null && !Application.isPlaying) return material;
#else
        Material material;
#endif
        material = new Material(GraphicsSettings.currentRenderPipeline.defaultMaterial.shader);
        material.color = new Color32((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb, 255);
        material.SetFloat("_Smoothness", emissive ? .22f : .42f);
        material.SetFloat("_Metallic", emissive ? 0 : .23f);
        material.enableInstancing = true;
        if (emissive)
        {
            material.EnableKeyword("_EMISSION");
            material.SetColor("_EmissionColor", material.color * .65f);
        }
#if UNITY_EDITOR
        if (!Application.isPlaying) AssetDatabase.CreateAsset(material, path);
#endif
        return material;
    }
}
