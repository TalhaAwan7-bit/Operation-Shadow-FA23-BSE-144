using System;
using System.IO;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;

internal static class ShadowCostumes
{
    private const string Destination = "Assets/OperationShadow/Resources/Characters";
    private const string Vendor = "Assets/UnityChanTPK/Models";

    [MenuItem("Tools/Operation Shadow/Apply Downloaded Costumes")]
    public static void ApplyToScene()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;
        var mission = UnityEngine.Object.FindAnyObjectByType<ShadowMission>();
        if (mission == null) throw new InvalidOperationException("Open the generated IndoorAIDemo scene.");
        Directory.CreateDirectory(Destination);
        AssetDatabase.Refresh();
        Setup(mission, "Player", "01_kohaku_A");
        Setup(mission, "Enemy", "04_yuji");
        EditorUtility.SetDirty(mission.player);
        EditorUtility.SetDirty(mission.enemy);
        EditorSceneManager.MarkSceneDirty(mission.gameObject.scene);
        EditorSceneManager.SaveScene(mission.gameObject.scene);
        AssetDatabase.SaveAssets();
    }

    private static void Setup(ShadowMission mission, string role, string folder)
    {
        string sourceFolder = Vendor + "/" + folder;
        if (!AssetDatabase.IsValidFolder(sourceFolder)) return;
        string[] prefabs = AssetDatabase.FindAssets("t:Prefab", new[] { sourceFolder });
        if (prefabs.Length != 1) throw new InvalidOperationException($"Expected one official prefab for {role}.");
        string path = Destination + "/" + role + ".prefab";
        GameObject costume = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        if (costume == null)
        {
            var source = AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath(prefabs[0]));
            var working = (GameObject)PrefabUtility.InstantiatePrefab(source);
            try
            {
                PrefabUtility.UnpackPrefabInstance(working, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
                foreach (var part in working.GetComponentsInChildren<Transform>(true))
                    GameObjectUtility.RemoveMonoBehavioursWithMissingScript(part.gameObject);
                var animator = working.GetComponent<Animator>();
                if (animator == null || animator.avatar == null || !animator.avatar.isValid || !animator.avatar.isHuman)
                    throw new InvalidOperationException($"The official {role} prefab did not resolve its Humanoid avatar.");

                working.name = role + " Costume";
                foreach (var mesh in working.GetComponentsInChildren<Renderer>(true))
                {
                    var materials = mesh.sharedMaterials;
                    for (int i = 0; i < materials.Length; i++)
                        if (materials[i] != null) materials[i] = ConvertMaterial(materials[i], role);
                    mesh.sharedMaterials = materials;
                }
                animator.applyRootMotion = false;
                animator.runtimeAnimatorController = PreviewController();
                costume = PrefabUtility.SaveAsPrefabAsset(working, path);
            }
            finally { UnityEngine.Object.DestroyImmediate(working); }
        }

        bool player = role == "Player";
        Transform prior = player ? mission.player.model : mission.enemy.animator.transform;
        if (PrefabUtility.GetCorrespondingObjectFromSource(prior.gameObject) == costume)
        {
            Transform owner = player ? mission.player.transform : mission.enemy.transform;
            ShadowAnimation.FitHumanoid(prior, owner.position.y);
            if (!prior.TryGetComponent<ShadowCostumeGrounding>(out _)) prior.gameObject.AddComponent<ShadowCostumeGrounding>();
            return;
        }
        Animator replacement = ShadowAnimation.Attach(prior, role);
        if (replacement.transform == prior) throw new InvalidOperationException("Failed to apply " + role + " costume.");
        if (player)
        {
            mission.player.model = replacement.transform;
            mission.player.animator = replacement;
        }
        else mission.enemy.animator = replacement;
        Debug.Log("Applied verified Humanoid costume for " + role);
    }

    private static AnimatorController PreviewController()
    {
        const string path = Destination + "/CostumePreview.controller";
        var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(path);
        if (controller != null) return controller;
        controller = AnimatorController.CreateAnimatorControllerAtPath(path);
        controller.AddParameter("Speed", AnimatorControllerParameterType.Float);
        controller.layers[0].stateMachine.AddState("Rest Pose");
        return controller;
    }

    private static Material ConvertMaterial(Material source, string role)
    {
        string guid = AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(source));
        string path = $"{Destination}/{role}-{source.name}-{guid.Substring(0, Math.Min(8, guid.Length))}.mat";
        var material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material != null) return material;
        var shader = Shader.Find("Universal Render Pipeline/Lit");
        material = new Material(shader);
        Texture color = ReadTexture(source, "_MainTex") ?? ReadTexture(source, "_BaseMap");
        Texture normal = ReadTexture(source, "_NormalMap") ?? ReadTexture(source, "_BumpMap");
        if (color != null) material.SetTexture("_BaseMap", color);
        if (normal != null)
        {
            material.SetTexture("_BumpMap", normal);
            material.EnableKeyword("_NORMALMAP");
        }
        material.SetFloat("_Smoothness", .28f);
        material.SetFloat("_Cull", 0f);
        if (source.name.IndexOf("hair", StringComparison.OrdinalIgnoreCase) >= 0)
        {
            material.SetFloat("_AlphaClip", 1);
            material.SetFloat("_Cutoff", .36f);
            material.EnableKeyword("_ALPHATEST_ON");
            material.renderQueue = (int)UnityEngine.Rendering.RenderQueue.AlphaTest;
        }
        AssetDatabase.CreateAsset(material, path);
        return material;
    }

    private static Texture ReadTexture(Material source, string key)
    {
        string path = AssetDatabase.GetAssetPath(source);
        if (source.HasProperty(key) && source.GetTexture(key) != null) return source.GetTexture(key);
        if (!path.EndsWith(".mat") || !File.Exists(path)) return null;
        Match link = Regex.Match(File.ReadAllText(path), @"- " + Regex.Escape(key) +
            @":\s+m_Texture: \{[^}]*guid: ([a-f0-9]{32})");
        return link.Success ? AssetDatabase.LoadAssetAtPath<Texture>(AssetDatabase.GUIDToAssetPath(link.Groups[1].Value)) : null;
    }
}
