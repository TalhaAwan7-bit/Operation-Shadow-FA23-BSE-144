using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
#endif

public sealed partial class ShadowFacility
{
    private VolumeProfile transientGrade;

    internal static void ApplyCameraQuality(Camera camera)
    {
        if (camera == null) return;
        bool medium = QualitySettings.GetQualityLevel() > 0;
        camera.GetUniversalAdditionalCameraData().renderPostProcessing = medium;
        camera.allowHDR = medium;
    }

    private static void ConfigureLighting(Camera camera, ShadowFacility initializer)
    {
        ApplyCameraQuality(camera);
        var volume = new GameObject("Facility color grade").AddComponent<Volume>();
        volume.transform.SetParent(facility, false);
        volume.isGlobal = true;
        volume.priority = 1;
#if UNITY_EDITOR
        if (initializer == null)
        {
            const string path = Folder + "/Resources/FacilityGrade.asset";
            VolumeProfile asset = AssetDatabase.LoadAssetAtPath<VolumeProfile>(path);
            if (asset == null)
            {
                asset = MakeGrade();
                AssetDatabase.CreateAsset(asset, path);
                foreach (var component in asset.components) AssetDatabase.AddObjectToAsset(component, asset);
                EditorUtility.SetDirty(asset);
            }
            volume.sharedProfile = asset;
            ConfigureBakedScene();
            return;
        }
#endif
        if (initializer != null)
        {
            initializer.transientGrade = MakeGrade();
            volume.sharedProfile = initializer.transientGrade;
        }
    }

    private static VolumeProfile MakeGrade()
    {
        var profile = ScriptableObject.CreateInstance<VolumeProfile>();
        var bloom = profile.Add<Bloom>();
        bloom.threshold.Override(1.30f);
        bloom.intensity.Override(.13f);
        bloom.scatter.Override(.60f);
        var color = profile.Add<ColorAdjustments>();
        color.postExposure.Override(.08f);
        color.contrast.Override(6f);
        color.saturation.Override(-7f);
        profile.Add<Tonemapping>().mode.Override(TonemappingMode.Neutral);
        return profile;
    }

    private void ReleaseLighting()
    {
        if (transientGrade == null) return;
        foreach (var component in transientGrade.components) Destroy(component);
        Destroy(transientGrade);
    }

#if UNITY_EDITOR
    private static void ConfigureBakedScene()
    {
        foreach (var renderer in facility.GetComponentsInChildren<MeshRenderer>())
        {
            if (renderer.GetComponent<TextMesh>() != null || IsIntelMarker(renderer.transform)) continue;
            GameObject mesh = renderer.gameObject;
            var flags = GameObjectUtility.GetStaticEditorFlags(mesh) | StaticEditorFlags.BatchingStatic;
            if (renderer.shadowCastingMode != ShadowCastingMode.Off)
            {
                flags |= StaticEditorFlags.ContributeGI;
                renderer.receiveGI = ReceiveGI.Lightmaps;
            }
            GameObjectUtility.SetStaticEditorFlags(mesh, flags);
        }
        foreach (float x in new[] { -12f, 12f })
        foreach (float z in new[] { -11f, 11f })
        {
            var probe = new GameObject("Room reflection probe").AddComponent<ReflectionProbe>();
            probe.transform.SetParent(facility, false);
            probe.transform.position = new Vector3(x, 1.7f, z);
            probe.size = new Vector3(15.5f, 3.6f, 15.5f);
            probe.mode = ReflectionProbeMode.Baked;
            probe.resolution = 128;
            probe.boxProjection = true;
        }
    }

    private static bool IsIntelMarker(Transform item)
    {
        for (Transform ancestor = item; ancestor != null && ancestor != facility; ancestor = ancestor.parent)
            if (ancestor.name == "Research intel" || ancestor.name == "Extraction pad") return true;
        return false;
    }

    [MenuItem("Tools/Operation Shadow/Bake Environmental Lighting")]
    private static void BakeEnvironmentalLighting()
    {
        Scene active = SceneManager.GetActiveScene();
        if (active.path != ScenePath || Object.FindAnyObjectByType<ShadowFacility>() != null)
        {
            Debug.LogError("Generate and open IndoorAIDemo before baking its lighting.");
            return;
        }
        const string path = Folder + "/FacilityLighting.lighting";
        var settings = AssetDatabase.LoadAssetAtPath<LightingSettings>(path);
        if (settings == null)
        {
            settings = new LightingSettings();
            AssetDatabase.CreateAsset(settings, path);
        }
        Lightmapping.lightingSettings = settings;
        settings.bakedGI = true;
        settings.mixedBakeMode = MixedLightingMode.IndirectOnly;
        settings.lightmapResolution = 16;
        settings.lightmapMaxSize = 1024;
        settings.lightmapper = LightingSettings.Lightmapper.UnityComputeGPU;
        settings.directSampleCount = 16;
        settings.indirectSampleCount = 64;
        settings.environmentSampleCount = 32;
        settings.maxBounces = 2;
        foreach (var light in Object.FindObjectsByType<Light>())
            light.lightmapBakeType = LightmapBakeType.Mixed;
        EditorUtility.SetDirty(settings);
        if (Lightmapping.Bake())
        {
            AssetDatabase.SaveAssets();
            EditorSceneManager.SaveScene(active);
            Debug.Log($"Operation Shadow lighting bake completed with {LightmapSettings.lightmaps.Length} lightmaps.");
        }
        else Debug.LogError("Lighting bake did not complete. Check the Lighting window and Console.");
    }
#endif
}
