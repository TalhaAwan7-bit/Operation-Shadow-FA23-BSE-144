using UnityEditor;
using UnityEngine;

public sealed class FacilityAssetImporter : AssetPostprocessor
{
    private const string Root = "Assets/OperationShadow/Resources/";

    private void OnPreprocessTexture()
    {
        if (!assetPath.StartsWith(Root + "FacilityTextures/")) return;
        var texture = (TextureImporter)assetImporter;
        texture.maxTextureSize = 1024;
        texture.mipmapEnabled = true;
        texture.anisoLevel = 8;
        texture.filterMode = FilterMode.Trilinear;
        texture.wrapMode = TextureWrapMode.Repeat;
        texture.textureCompression = TextureImporterCompression.Compressed;
        if (assetPath.EndsWith("/nor.jpg")) texture.textureType = TextureImporterType.NormalMap;
        if (assetPath.EndsWith("/metallic_smoothness.png")) texture.sRGBTexture = false;
    }

    private void OnPreprocessModel()
    {
        if (!assetPath.StartsWith(Root + "FacilityModels/")) return;
        var model = (ModelImporter)assetImporter;
        model.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
        model.addCollider = false;
    }

    private void OnPostprocessMaterial(Material material)
    {
        if (!assetPath.StartsWith(Root + "FacilityModels/")) return;
        var shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null) return;
        Color color = material.HasProperty("_BaseColor") ? material.GetColor("_BaseColor") : material.color;
        material.shader = shader;
        material.SetColor("_BaseColor", color);
        material.SetFloat("_Smoothness", .32f);
        material.enableInstancing = true;
        if (material.name.EndsWith("_M_Light"))
        {
            material.EnableKeyword("_EMISSION");
            material.SetColor("_EmissionColor", new Color(.68f, .82f, .9f) * 1.7f);
            material.globalIlluminationFlags = MaterialGlobalIlluminationFlags.BakedEmissive;
        }
        if (!material.name.EndsWith("_glass")) return;
        material.SetColor("_BaseColor", new Color(.70f, .83f, .82f, .24f));
        material.SetFloat("_Surface", 1f);
        material.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
        material.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
        material.SetFloat("_SrcBlendAlpha", (float)UnityEngine.Rendering.BlendMode.One);
        material.SetFloat("_DstBlendAlpha", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
        material.SetFloat("_Cull", (float)UnityEngine.Rendering.CullMode.Off);
        material.SetFloat("_ZWrite", 0f);
        material.SetOverrideTag("RenderType", "Transparent");
        material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        material.SetShaderPassEnabled("ShadowCaster", false);
        material.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
    }
}
