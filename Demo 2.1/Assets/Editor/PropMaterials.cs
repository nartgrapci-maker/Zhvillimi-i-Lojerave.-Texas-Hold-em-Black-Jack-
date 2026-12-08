using UnityEditor;
using UnityEngine;

/// <summary>
/// Two template materials the game copies at runtime: clear glass (URP Lit, transparent) and a cut-out card face
/// (URP Lit, alpha clipping). They live in Resources/Props so the build keeps those shader variants; a material made
/// only in code would lose them to shader stripping. Created when the editor loads if they are missing.
/// </summary>
[InitializeOnLoad]
public static class PropMaterials
{
    const string Folder = "Assets/Resources/Props";

    static PropMaterials() { EditorApplication.delayCall += Ensure; }

    [MenuItem("Demo/Create prop materials")]
    public static void Ensure()
    {
        Shader lit = Shader.Find("Universal Render Pipeline/Lit");
        if (lit == null) return;
        if (!AssetDatabase.IsValidFolder(Folder))
        {
            if (!AssetDatabase.IsValidFolder("Assets/Resources")) AssetDatabase.CreateFolder("Assets", "Resources");
            AssetDatabase.CreateFolder("Assets/Resources", "Props");
        }
        Material glass = AssetDatabase.LoadAssetAtPath<Material>(Folder + "/GlassMat.mat");
        if (glass == null)
        {
            glass = new Material(lit) { name = "GlassMat" };
            AssetDatabase.CreateAsset(glass, Folder + "/GlassMat.mat");
        }
        // clear glass that keeps its bright highlights (premultiplied alpha)
        glass.SetFloat("_Surface", 1f);
        glass.SetFloat("_Blend", 0f);
        glass.SetFloat("_BlendModePreserveSpecular", 1f);
        glass.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.One);
        glass.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
        glass.SetFloat("_SrcBlendAlpha", (float)UnityEngine.Rendering.BlendMode.One);
        glass.SetFloat("_DstBlendAlpha", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
        glass.SetFloat("_ZWrite", 0f);
        glass.SetFloat("_Smoothness", 0.96f);
        glass.SetColor("_BaseColor", new Color(0.30f, 0.36f, 0.40f, 0.07f));
        glass.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        glass.EnableKeyword("_ALPHAPREMULTIPLY_ON");
        glass.SetOverrideTag("RenderType", "Transparent");
        glass.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
        EditorUtility.SetDirty(glass);

        // red tea: water you can see through, drawn before the glass around it
        Material tea = AssetDatabase.LoadAssetAtPath<Material>(Folder + "/TeaMat.mat");
        if (tea == null)
        {
            tea = new Material(lit) { name = "TeaMat" };
            AssetDatabase.CreateAsset(tea, Folder + "/TeaMat.mat");
        }
        tea.CopyPropertiesFromMaterial(glass);
        tea.SetFloat("_ZWrite", 1f);
        tea.SetFloat("_Smoothness", 0.97f);
        tea.SetColor("_BaseColor", new Color(0.52f, 0.016f, 0.008f, 0.86f));
        tea.SetOverrideTag("RenderType", "Transparent");
        tea.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent - 10;
        EditorUtility.SetDirty(tea);
        if (AssetDatabase.LoadAssetAtPath<Material>(Folder + "/CardCutout.mat") == null)
        {
            var m = new Material(lit) { name = "CardCutout" };
            m.SetFloat("_AlphaClip", 1f);
            m.SetFloat("_Cutoff", 0.5f);
            m.SetFloat("_Smoothness", 0.35f);
            m.EnableKeyword("_ALPHATEST_ON");
            m.SetOverrideTag("RenderType", "TransparentCutout");
            m.renderQueue = (int)UnityEngine.Rendering.RenderQueue.AlphaTest;
            AssetDatabase.CreateAsset(m, Folder + "/CardCutout.mat");
        }
        AssetDatabase.SaveAssets();
    }
}
