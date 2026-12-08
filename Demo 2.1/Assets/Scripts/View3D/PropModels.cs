using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// The hand-built props (Resources/Props, made in Blender with Art/Characters/propkit.py): the poker table, the chair and
/// the Turkish tea glass; plus the cigarette, built here. Every builder falls back to null when a model is missing,
/// so the callers keep their primitive versions.
/// </summary>
public static class PropModels
{
    static readonly Dictionary<string, GameObject> _cache = new Dictionary<string, GameObject>();
    static Material _glass, _tea, _cutout;
    static bool _glassLooked, _cutoutLooked;

    public static GameObject Load(string name)
    {
        GameObject g;
        if (!_cache.TryGetValue(name, out g)) { g = Resources.Load<GameObject>("Props/" + name); _cache[name] = g; }
        return g;
    }

    /// <summary>An instance of the prop under parent, its materials swapped by name from the palette (null if there is no model).</summary>
    public static GameObject Spawn(string name, Transform parent, Vector3 localPos, Quaternion localRot, Vector3 localScale, Dictionary<string, Material> palette)
    {
        GameObject prefab = Load(name);
        if (prefab == null) return null;
        GameObject inst = Object.Instantiate(prefab, parent, false);
        inst.name = name;
        inst.transform.localPosition = localPos;
        inst.transform.localRotation = localRot;
        inst.transform.localScale = localScale;
        foreach (Renderer r in inst.GetComponentsInChildren<Renderer>(true))
        {
            Material[] mats = r.sharedMaterials;
            for (int i = 0; i < mats.Length; i++)
            {
                if (mats[i] == null) continue;
                string n = mats[i].name;
                int cut = n.IndexOfAny(new[] { ' ', '.' });
                if (cut > 0) n = n.Substring(0, cut);
                Material m;
                if (palette != null && palette.TryGetValue(n, out m)) mats[i] = m;
            }
            r.sharedMaterials = mats;
        }
        return inst;
    }

    /// <summary>Clear glass (a template material in Resources keeps the transparent shader in the build).</summary>
    public static Material Glass
    {
        get
        {
            if (!_glassLooked) { _glassLooked = true; _glass = Resources.Load<Material>("Props/GlassMat"); }
            return _glass != null ? _glass : Mats.Lit(new Color(0.88f, 0.94f, 0.96f), 0.9f);
        }
    }

    /// <summary>A copy of the cut-out template (alpha clipping) with this texture, or null if the template is missing.</summary>
    public static Material Cutout(Texture tex, float smooth)
    {
        if (!_cutoutLooked) { _cutoutLooked = true; _cutout = Resources.Load<Material>("Props/CardCutout"); }
        if (_cutout == null) return null;
        var m = new Material(_cutout);
        m.SetTexture("_BaseMap", tex);
        m.mainTexture = tex;
        m.SetFloat("_Smoothness", smooth);
        return m;
    }

    /// <summary>The tea: clear red water (a template in Resources keeps the see-through shader in the build).</summary>
    static Material Tea
    {
        get
        {
            if (_tea == null) _tea = Resources.Load<Material>("Props/TeaMat");
            if (_tea == null) _tea = Mats.Lit(new Color(0.56f, 0.05f, 0.025f), 0.9f);
            return _tea;
        }
    }

    // ---- the Turkish tea glass ---------------------------------------------------------------------------

    /// <summary>How far the bottom of the glass is below the point where a hand holds it.</summary>
    public const float GlassFoot = 0.058f;

    /// <summary>
    /// A Turkish tea glass with the tea inside it; the origin is the waist, where a hand holds it. The tea is returned in
    /// liquid (SetTea fills it). Null if the model is missing.
    /// </summary>
    public static GameObject TeaGlass(Transform parent, Vector3 localPos, out Transform liquid)
    {
        liquid = null;
        var palette = new Dictionary<string, Material> { { "Glass", Glass }, { "Tea", Tea }, { "Gold", Mats.Lit(new Color(0.85f, 0.64f, 0.22f), 0.6f, 0.7f) } };
        GameObject g = Spawn("TeaGlass", parent, localPos, Quaternion.identity, Vector3.one, palette);
        if (g == null) return null;
        Transform tea = g.transform.Find("Tea");
        if (tea != null) { tea.gameObject.AddComponent<TeaLiquid>(); liquid = tea; }
        foreach (Renderer r in g.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        SetTea(liquid, 1f);
        return g;
    }

    /// <summary>The white saucer the glass stands on (its foot rests 5 mm above the saucer's bottom).</summary>
    public static GameObject Saucer(Transform parent, Vector3 localPos)
    {
        var palette = new Dictionary<string, Material>
        {
            { "Porcelain", Mats.Lit(new Color(0.90f, 0.89f, 0.86f), 0.6f) }, { "RedLine", Mats.Lit(new Color(0.60f, 0.06f, 0.07f), 0.4f) },
            { "Gold", Mats.Lit(new Color(0.85f, 0.64f, 0.22f), 0.6f, 0.7f) },
        };
        return Spawn("Saucer", parent, localPos, Quaternion.identity, Vector3.one, palette);
    }

    /// <summary>True for the tea of a model glass (its mesh follows the glass, it is not a scaled cylinder).</summary>
    public static bool IsModelTea(Transform liquid) { return liquid != null && liquid.GetComponent<TeaLiquid>() != null; }

    public static void SetTea(Transform liquid, float level)
    {
        if (liquid == null) return;
        TeaLiquid t = liquid.GetComponent<TeaLiquid>();
        if (t != null) t.SetLevel(level);
    }
}
