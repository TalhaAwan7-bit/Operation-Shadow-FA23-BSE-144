using UnityEngine;
#if UNITY_EDITOR
using UnityEditor;
#endif

[ExecuteAlways, RequireComponent(typeof(TextMesh), typeof(MeshRenderer))]
public sealed class ShadowWorldLabel : MonoBehaviour
{
    private static Material transientMaterial;
    private TextMesh label;
    private MeshRenderer surface;
    private MaterialPropertyBlock atlas;

    private void OnEnable()
    {
        label = GetComponent<TextMesh>();
        surface = GetComponent<MeshRenderer>();
        Font.textureRebuilt += RefreshAtlas;
        Configure();
    }

    private void OnDisable() => Font.textureRebuilt -= RefreshAtlas;

    public void Configure()
    {
        var shader = Resources.Load<Shader>("WorldText");
        if (shader == null || label.font == null) return;
#if UNITY_EDITOR
        if (!Application.isPlaying)
        {
            const string path = "Assets/OperationShadow/Resources/WorldText.mat";
            var asset = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (asset == null)
            {
                asset = new Material(shader);
                AssetDatabase.CreateAsset(asset, path);
            }
            surface.sharedMaterial = asset;
        }
        else
#endif
        if (surface.sharedMaterial == null || surface.sharedMaterial.shader != shader)
        {
            if (transientMaterial == null) transientMaterial = new Material(shader);
            surface.sharedMaterial = transientMaterial;
        }
        label.font.RequestCharactersInTexture(label.text, label.fontSize, label.fontStyle);
        RefreshAtlas(label.font);
    }

    private void RefreshAtlas(Font font)
    {
        if (label == null || label.font != font) return;
        atlas ??= new MaterialPropertyBlock();
        atlas.SetTexture("_MainTex", font.material.mainTexture);
        surface.SetPropertyBlock(atlas);
    }
}
