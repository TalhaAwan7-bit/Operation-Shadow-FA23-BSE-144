using System.Collections.Generic;
using UnityEngine;

public sealed partial class ShadowFacility
{
    private static readonly Dictionary<string, GameObject> FacilityModels = new Dictionary<string, GameObject>();

    private static bool HasModel(string name) => !string.IsNullOrEmpty(name) && GetModel(name) != null;

    private static GameObject GetModel(string name)
    {
        if (!FacilityModels.TryGetValue(name, out var model) || model == null)
            FacilityModels[name] = model = Resources.Load<GameObject>("FacilityModels/" + name);
        return model;
    }

    private static bool FurnishFromModels(float x, float z, int room, int index, Transform parent)
    {
        Vector3 origin = new Vector3(x, 0, z);
        if (room == 3)
        {
            bool shelf = index % 2 == 0;
            string model = StorageModel(index);
            Vector3 size = shelf ? new Vector3(2.6f, 2.05f, 1.30f) : new Vector3(2.10f, 1.04f, 1.45f);
            if (!PlaceModel(model, origin, size, parent, stretch: true)) return false;
            if (shelf)
            {
                PreserveFootprint(origin, new Vector3(2.6f, .36f, 1.35f), parent);
                for (int side = -1; side <= 1; side += 2)
                    PreserveFootprint(origin + Vector3.right * (side * 1.25f), new Vector3(.12f, 2.04f, 1.3f), parent);
            }
            else PreserveFootprint(origin, size, parent);
            return true;
        }

        if (room == 0 && index >= 4)
        {
            var size = new Vector3(2.5f, 1.02f, .58f);
            if (!PlaceModel("machine-wirelesscable", origin, size, parent, stretch: true)) return false;
            PreserveFootprint(origin, size, parent);
            return true;
        }
        if (!PlaceModel("desk", origin, new Vector3(2.5f, 1.06f, 1.30f), parent, stretch: true)) return false;
        PreserveFootprint(origin, new Vector3(2.5f, 1.06f, 1.30f), parent);
        if (room == 1)
        {
            PlaceModel("machine-barrel", origin + new Vector3(-.60f, 1.06f, 0), new Vector3(.62f, .78f, .80f), parent);
            PlaceModel("machine-wirelesscable", origin + new Vector3(.60f, 1.06f, 0), new Vector3(.95f, .65f, .85f), parent);
            if (index < 4) PlaceModel("wallwindow", origin + new Vector3(0, 1.06f, .51f),
                new Vector3(2.48f, 1.14f, .18f), parent, stretch: true);
        }
        else
        {
            PlaceModel(room == 2 ? "desk-computer" : "computerscreen", origin + new Vector3(-.35f, 1.06f, .12f),
                new Vector3(1.25f, .74f, .55f), parent);
            PlaceModel("chairdesk", origin + new Vector3(.75f, 0, .28f), new Vector3(.44f, .90f, .48f), parent);
            PlaceModel("computerkeyboard", origin + new Vector3(-.35f, 1.06f, -.37f), new Vector3(.72f, .10f, .33f), parent);
            if (room == 2)
                PlaceModel("computerscreen", origin + new Vector3(.63f, 1.06f, .10f), new Vector3(.73f, .57f, .42f), parent);
        }
        return true;
    }

    private static string StorageModel(int index)
    {
        if (index % 2 == 0) return "bookcasecloseddoors";
        return index != 5 && HasModel("Prop_Crate3") ? "Prop_Crate3" : "machine-generator";
    }

    private static void PreserveFootprint(Vector3 origin, Vector3 size, Transform parent)
    {
        var proxy = new GameObject("Furniture collision");
        proxy.layer = 8;
        proxy.transform.SetParent(parent, false);
        proxy.transform.position = origin + Vector3.up * (size.y * .5f);
        proxy.AddComponent<BoxCollider>().size = size;
    }

    private static bool PlaceModel(string name, Vector3 origin, Vector3 envelope, Transform parent, bool stretch = false)
    {
        var asset = GetModel(name);
        if (asset == null) return false;

        var instance = Instantiate(asset, parent);
        instance.name = name;
        var renderers = instance.GetComponentsInChildren<MeshRenderer>();
        if (renderers.Length == 0)
        {
            DestroyImmediate(instance);
            return false;
        }

        Bounds bounds = renderers[0].bounds;
        foreach (var renderer in renderers)
        {
            bounds.Encapsulate(renderer.bounds);
            var materials = renderer.sharedMaterials;
            for (int i = 0; i < materials.Length; i++)
                if (materials[i] == null || materials[i].shader.name == "Standard")
                    materials[i] = metal;
            renderer.sharedMaterials = materials;
        }

        Vector3 size = bounds.size;
        Vector3 scale = new Vector3(envelope.x / Mathf.Max(.001f, size.x),
            envelope.y / Mathf.Max(.001f, size.y), envelope.z / Mathf.Max(.001f, size.z));
        if (!stretch) scale = Vector3.one * Mathf.Min(scale.x, scale.y, scale.z);
        instance.transform.localScale = Vector3.Scale(instance.transform.localScale, scale);
        bounds = renderers[0].bounds;
        foreach (var renderer in renderers) bounds.Encapsulate(renderer.bounds);
        instance.transform.position += origin - new Vector3(bounds.center.x, bounds.min.y, bounds.center.z);
        return true;
    }

    private static void ApplyFacilityTextures()
    {
        ApplySurface(deckConcrete, "concrete_floor_worn_001", new Vector2(14, 13), 0f, .30f);
        ApplySurface(floor, "metal_plate", new Vector2(23, 21), .64f, .60f);
        ApplySurface(concrete, "concrete_wall_003", new Vector2(5, 2), 0f, .26f);
        ApplySurface(metal, "blue_metal_plate", new Vector2(2, 1), .63f, .44f);
        ApplySurface(trim, "blue_metal_plate", new Vector2(2, 1), .63f, .44f);
    }

    private static void ApplySurface(Material material, string assetName, Vector2 tiles, float metallic, float smoothness)
    {
        string folder = "FacilityTextures/" + assetName + "/";
        var color = Resources.Load<Texture2D>(folder + "diff");
        var normal = Resources.Load<Texture2D>(folder + "nor");
        var packed = Resources.Load<Texture2D>(folder + "metallic_smoothness");
        if (color == null) return;
        material.SetColor("_BaseColor", new Color(.82f, .86f, .90f));
        material.SetTexture("_BaseMap", color);
        material.SetTextureScale("_BaseMap", tiles);
        material.SetFloat("_Metallic", metallic);
        material.SetFloat("_Smoothness", smoothness);
        if (normal != null)
        {
            material.SetTexture("_BumpMap", normal);
            material.SetFloat("_BumpScale", .75f);
            material.EnableKeyword("_NORMALMAP");
        }
        if (packed != null)
        {
            material.SetTexture("_MetallicGlossMap", packed);
            material.SetFloat("_Smoothness", 1f);
            material.EnableKeyword("_METALLICSPECGLOSSMAP");
        }
    }
}
