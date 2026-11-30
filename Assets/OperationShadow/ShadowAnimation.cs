using UnityEngine;
#if UNITY_EDITOR
using System;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
#endif

public static class ShadowAnimation
{
    private const string ResourcesPath = "Assets/OperationShadow/Resources";
    private static readonly string[] States = { "Idle", "Walk", "Run" };

    public static Animator Attach(Transform placeholder, string role)
    {
        Transform visual = placeholder;
        var costume = Resources.Load<GameObject>("Characters/" + role);
        if (costume != null)
        {
            GameObject actor;
#if UNITY_EDITOR
            if (!Application.isPlaying) actor = (GameObject)PrefabUtility.InstantiatePrefab(costume, placeholder.parent);
            else
#endif
                actor = UnityEngine.Object.Instantiate(costume, placeholder.parent);
            Transform prepared = actor.transform;
            FitHumanoid(prepared, placeholder.position.y);
            if (!actor.TryGetComponent<ShadowCostumeGrounding>(out _)) actor.AddComponent<ShadowCostumeGrounding>();
            placeholder.gameObject.SetActive(false);
            var preparedAnimator = prepared.GetComponent<Animator>();
            var controller = Resources.Load<RuntimeAnimatorController>(role + "Animator");
            if (controller != null && System.Array.Exists(controller.animationClips, clip => clip.humanMotion))
                preparedAnimator.runtimeAnimatorController = controller;
            preparedAnimator.applyRootMotion = false;
            return preparedAnimator;
        }
#if UNITY_EDITOR
        if (!Application.isPlaying)
        {
            string modelPath = $"Assets/OperationShadow/Mixamo/{role}/Character.fbx";
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(modelPath);
            if (model != null && States.All(state => FindHumanoidClip(ClipPath(role, state)) != null))
            {
                var instance = (GameObject)PrefabUtility.InstantiatePrefab(model, placeholder.parent);
                visual = instance.transform;
                var renderers = instance.GetComponentsInChildren<Renderer>();
                if (renderers.Length > 0)
                {
                    Bounds bounds = renderers[0].bounds;
                    foreach (var renderer in renderers) bounds.Encapsulate(renderer.bounds);
                    if (bounds.size.y > .01f)
                    {
                        visual.localScale *= 1.72f / bounds.size.y;
                        bounds = renderers[0].bounds;
                        foreach (var renderer in renderers) bounds.Encapsulate(renderer.bounds);
                        visual.position += Vector3.up * (placeholder.position.y - bounds.min.y);
                    }
                }
                placeholder.gameObject.SetActive(false);
            }
        }
#endif
        var animator = visual.GetComponent<Animator>();
        if (animator == null) animator = visual.gameObject.AddComponent<Animator>();
        animator.runtimeAnimatorController = Resources.Load<RuntimeAnimatorController>(role + "Animator");
        animator.applyRootMotion = false;
        return animator;
    }

    public static void FitHumanoid(Transform visual, float floorHeight)
    {
        var animator = visual.GetComponent<Animator>();
        if (animator != null && animator.isHuman)
        {
            var head = animator.GetBoneTransform(HumanBodyBones.Head);
            var left = animator.GetBoneTransform(HumanBodyBones.LeftFoot);
            var right = animator.GetBoneTransform(HumanBodyBones.RightFoot);
            if (head != null && left != null && right != null)
            {
                const float sole = .07f;
                float foot = Mathf.Min(left.position.y, right.position.y);
                float height = head.position.y - foot + .20f * Mathf.Abs(visual.lossyScale.y);
                if (height > .05f)
                {
                    float scale = 1.72f / height;
                    visual.localScale *= scale;
                    float footPlacement = floorHeight + sole - Mathf.Min(left.position.y, right.position.y);
                    float meshPlacement = floorHeight - LowestSkinnedVertex(visual);
                    visual.position += Vector3.up * Mathf.Max(footPlacement, meshPlacement);
                    return;
                }
            }
        }
        var renderers = visual.GetComponentsInChildren<Renderer>();
        if (renderers.Length == 0) return;
        Bounds bounds = renderers[0].bounds;
        foreach (var renderer in renderers) bounds.Encapsulate(renderer.bounds);
        if (bounds.size.y <= .01f) return;
        visual.localScale *= 1.72f / bounds.size.y;
        bounds = renderers[0].bounds;
        foreach (var renderer in renderers) bounds.Encapsulate(renderer.bounds);
        visual.position += Vector3.up * (floorHeight - bounds.min.y);
    }

    internal static void GroundSkinnedCostume(Transform visual, float floorHeight)
    {
        float lowest = LowestSkinnedVertex(visual);
        if (floorHeight - lowest > .075f)
            visual.position += Vector3.up * (floorHeight - lowest);
    }

    private static float LowestSkinnedVertex(Transform visual)
    {
        var buffer = new Mesh();
        float lowest = float.PositiveInfinity;
        foreach (var skin in visual.GetComponentsInChildren<SkinnedMeshRenderer>())
        {
            if (!skin.enabled || skin.sharedMesh == null) continue;
            skin.BakeMesh(buffer);
            var vertices = buffer.vertices;
            foreach (var vertex in vertices)
                lowest = Mathf.Min(lowest, skin.transform.TransformPoint(vertex).y);
        }
        if (Application.isPlaying) UnityEngine.Object.Destroy(buffer);
        else UnityEngine.Object.DestroyImmediate(buffer);
        return lowest;
    }

#if UNITY_EDITOR
    [InitializeOnLoadMethod]
    private static void QueuePreparation()
    {
        EditorApplication.delayCall += () =>
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            if (Resources.Load<RuntimeAnimatorController>("PlayerAnimator") == null ||
                Resources.Load<RuntimeAnimatorController>("EnemyAnimator") == null)
                Prepare();
        };
    }

    [MenuItem("Tools/Operation Shadow/Import Mixamo Characters and Rebuild")]
    private static void ImportMixamo()
    {
        foreach (string role in new[] { "Player", "Enemy" })
        {
            string folder = $"Assets/OperationShadow/Mixamo/{role}";
            foreach (string file in States.Prepend("Character"))
                if (!(file == "Character" && Resources.Load<GameObject>("Characters/" + role) != null) &&
                    !(AssetImporter.GetAtPath(file == "Character" ? $"{folder}/{file}.fbx" : ClipPath(role, file)) is ModelImporter))
                    throw new InvalidOperationException($"Missing {folder}/{file}.fbx.");
        }

        var processed = new System.Collections.Generic.HashSet<string>();
        foreach (string role in new[] { "Player", "Enemy" })
        {
            string folder = $"Assets/OperationShadow/Mixamo/{role}";
            var character = (ModelImporter)AssetImporter.GetAtPath(folder + "/Character.fbx");
            if (character != null)
            {
                character.animationType = ModelImporterAnimationType.Human;
                character.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
                character.SaveAndReimport();
                var avatar = AssetDatabase.LoadAllAssetsAtPath(character.assetPath).OfType<Avatar>().FirstOrDefault();
                if (avatar == null || !avatar.isValid || !avatar.isHuman)
                    throw new InvalidOperationException($"Humanoid avatar mapping failed for {character.assetPath}.");
            }

            foreach (string state in States)
            {
                string clipPath = ClipPath(role, state);
                if (!processed.Add(clipPath)) continue;
                var importer = (ModelImporter)AssetImporter.GetAtPath(clipPath);
                importer.animationType = ModelImporterAnimationType.Human;
                // Each Mixamo FBX describes its own skeleton. Humanoid retargeting drives the role avatar.
                importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
                importer.importAnimation = true;
                var clips = importer.defaultClipAnimations;
                if (clips.Length == 0) throw new InvalidOperationException($"No animation in {importer.assetPath}.");
                foreach (var clip in clips)
                {
                    clip.loopTime = true;
                    clip.lockRootRotation = true;
                    clip.lockRootHeightY = true;
                    clip.lockRootPositionXZ = true;
                }
                importer.clipAnimations = clips;
                importer.SaveAndReimport();
                if (FindHumanoidClip(importer.assetPath) == null)
                    throw new InvalidOperationException($"Imported clip is not Humanoid in {importer.assetPath}.");
            }
        }
        Prepare();
        var mission = UnityEngine.Object.FindAnyObjectByType<ShadowMission>();
        if (mission == null)
        {
            ShadowFacility.Build();
            return;
        }
        mission.player.animator = ApplyLocomotion(mission.player.animator, "Player");
        mission.player.model = mission.player.animator.transform;
        mission.enemy.animator = ApplyLocomotion(mission.enemy.animator, "Enemy");
        EditorUtility.SetDirty(mission.player);
        EditorUtility.SetDirty(mission.enemy);
        UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(mission.gameObject.scene);
        UnityEditor.SceneManagement.EditorSceneManager.SaveScene(mission.gameObject.scene);
    }

    private static Animator ApplyLocomotion(Animator animator, string role)
    {
        if (!animator.isHuman) return Attach(animator.transform, role);
        animator.runtimeAnimatorController = Resources.Load<RuntimeAnimatorController>(role + "Animator");
        animator.applyRootMotion = false;
        return animator;
    }

    private static string ClipPath(string role, string state)
    {
        string local = $"Assets/OperationShadow/Mixamo/{role}/{state}.fbx";
        return role == "Enemy" && AssetImporter.GetAtPath(local) == null
            ? $"Assets/OperationShadow/Mixamo/Player/{state}.fbx" : local;
    }

    public static void Prepare()
    {
        if (!AssetDatabase.IsValidFolder(ResourcesPath))
            AssetDatabase.CreateFolder("Assets/OperationShadow", "Resources");

        foreach (string role in new[] { "Player", "Enemy" })
        {
            string path = $"{ResourcesPath}/{role}Animator.controller";
            var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(path);
            if (controller == null)
                controller = AnimatorController.CreateAnimatorControllerAtPath(path);
            if (!controller.parameters.Any(parameter => parameter.name == "Speed"))
                controller.AddParameter("Speed", AnimatorControllerParameterType.Float);

            var machine = controller.layers[0].stateMachine;
            if (machine.states.Length == 0)
            {
                var idle = machine.AddState("Idle");
                var walk = machine.AddState("Walk");
                var run = machine.AddState("Run");
                machine.defaultState = idle;
                Transition(idle, walk, AnimatorConditionMode.Greater, .15f);
                Transition(walk, idle, AnimatorConditionMode.Less, .12f);
                Transition(walk, run, AnimatorConditionMode.Greater, 1.35f);
                Transition(run, walk, AnimatorConditionMode.Less, 1.25f);
            }

            string source = $"Assets/OperationShadow/Mixamo/{role}";
            var imported = States.Select(state => FindHumanoidClip(ClipPath(role, state))).ToArray();
            bool useMixamo = (AssetDatabase.LoadAssetAtPath<GameObject>(source + "/Character.fbx") != null ||
                Resources.Load<GameObject>("Characters/" + role) != null) &&
                imported.All(clip => clip != null);
            foreach (var child in machine.states)
            {
                int index = Array.IndexOf(States, child.state.name);
                if (index < 0) continue;
                child.state.motion = useMixamo ? imported[index] : PlaceholderClip(child.state.name, index);
                EditorUtility.SetDirty(child.state);
            }
            const string locomotionName = "Humanoid Locomotion";
            var locomotion = machine.states.FirstOrDefault(child => child.state.name == locomotionName).state;
            if (useMixamo)
            {
                if (locomotion == null) locomotion = machine.AddState(locomotionName);
                var tree = locomotion.motion as BlendTree;
                if (tree == null)
                {
                    tree = new BlendTree { name = role + " Idle Walk Run" };
                    AssetDatabase.AddObjectToAsset(tree, controller);
                    locomotion.motion = tree;
                }
                tree.blendType = BlendTreeType.Simple1D;
                tree.blendParameter = "Speed";
                tree.useAutomaticThresholds = false;
                tree.children = new[]
                {
                    new ChildMotion { motion = imported[0], threshold = 0, timeScale = 1 },
                    new ChildMotion { motion = imported[1], threshold = 1, timeScale = 1 },
                    new ChildMotion { motion = imported[2], threshold = role == "Player" ? 6.5f / 3.6f : 3.5f / 2f, timeScale = 1 }
                };
                machine.defaultState = locomotion;
                EditorUtility.SetDirty(tree);
                EditorUtility.SetDirty(locomotion);
            }
            else
            {
                machine.defaultState = machine.states.First(child => child.state.name == "Idle").state;
            }
            EditorUtility.SetDirty(machine);
            EditorUtility.SetDirty(controller);
        }
        AssetDatabase.SaveAssets();
    }

    private static AnimationClip FindHumanoidClip(string path)
    {
        if (!(AssetImporter.GetAtPath(path) is ModelImporter)) return null;
        return AssetDatabase.LoadAllAssetsAtPath(path).OfType<AnimationClip>()
            .FirstOrDefault(clip => !clip.name.StartsWith("__preview__") && clip.humanMotion);
    }

    private static AnimationClip PlaceholderClip(string state, int index)
    {
        string path = $"{ResourcesPath}/Placeholder{state}.anim";
        var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
        if (clip != null) return clip;
        clip = new AnimationClip { name = state, frameRate = 30 };
        float period = index == 2 ? .48f : index == 1 ? .8f : 1.2f;
        float angle = index == 2 ? 27f : index == 1 ? 15f : 2f;
        string[] limbs = { "Left Arm", "Right Arm", "Left Boot", "Right Boot" };
        for (int i = 0; i < limbs.Length; i++)
        {
            float amount = (i == 0 || i == 3 ? 1 : -1) * angle;
            var binding = EditorCurveBinding.FloatCurve(limbs[i], typeof(Transform), "localEulerAnglesRaw.x");
            var curve = AnimationCurve.EaseInOut(0, -amount, period / 2, amount);
            curve.AddKey(period, -amount);
            AnimationUtility.SetEditorCurve(clip, binding, curve);
        }
        var settings = AnimationUtility.GetAnimationClipSettings(clip);
        settings.loopTime = true;
        AnimationUtility.SetAnimationClipSettings(clip, settings);
        AssetDatabase.CreateAsset(clip, path);
        return clip;
    }

    private static void Transition(AnimatorState from, AnimatorState to, AnimatorConditionMode mode, float threshold)
    {
        var transition = from.AddTransition(to);
        transition.hasExitTime = false;
        transition.duration = .12f;
        transition.AddCondition(mode, threshold, "Speed");
    }
#endif
}
