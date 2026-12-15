using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

/// <summary>
/// The air of a map: keeps the table sharp and pushes the room back.
///  - depth of field: everything beyond the far edge of the table is softly blurred (from the seat, from above, in the menu)
///  - distance fog in the map's own colours, a seamless sky dome, soft bloom on lanterns and lit windows, a light vignette
///  - warm lights from the lanterns, and three-colour ambient light instead of a flat one
/// </summary>
public partial class Game3D
{
    Volume _volume;
    DepthOfField _dof;
    Bloom _bloom;
    Vignette _vignette;
    ColorAdjustments _grade;
    static readonly Dictionary<int, Texture2D> _domeCache = new Dictionary<int, Texture2D>();

    // Names, stacks and the pot are letters in the air: they write no depth, so the blur would take them for the scenery
    // behind them. A second camera draws them on top of the finished (blurred) picture.
    const int LabelLayer = 1;               // "TransparentFX"
    Camera _labelCam;

    public static void SetLabelLayer(GameObject go)
    {
        foreach (Transform t in go.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = LabelLayer;
    }

    void BuildLabelCamera()
    {
        var go = new GameObject("LabelCamera");
        go.transform.SetParent(_cam.transform, false);
        _labelCam = go.AddComponent<Camera>();
        _labelCam.cullingMask = 1 << LabelLayer;
        _labelCam.nearClipPlane = _cam.nearClipPlane;
        _labelCam.farClipPlane = _cam.farClipPlane;
        UniversalAdditionalCameraData over = _labelCam.GetUniversalAdditionalCameraData();
        over.renderType = CameraRenderType.Overlay;
        over.renderPostProcessing = false;
        over.renderShadows = false;
        _cam.cullingMask &= ~(1 << LabelLayer);
        _cam.GetUniversalAdditionalCameraData().cameraStack.Add(_labelCam);
    }

    static readonly Vector3 TableCentre = new Vector3(0f, TableTop, 0f);

    void BuildAtmosphere()
    {
        var go = new GameObject("PostFX");
        go.transform.SetParent(_world.transform, false);
        _volume = go.AddComponent<Volume>();
        _volume.isGlobal = true;
        _volume.priority = 10f;
        VolumeProfile profile = ScriptableObject.CreateInstance<VolumeProfile>();
        _volume.sharedProfile = profile;

        _dof = profile.Add<DepthOfField>(true);
        _dof.mode.Override(DepthOfFieldMode.Gaussian);
        _dof.gaussianStart.Override(6f);
        _dof.gaussianEnd.Override(18f);
        _dof.gaussianMaxRadius.Override(Gfx.LowEnd ? 0.8f : 1.25f);
        _dof.highQualitySampling.Override(!Gfx.LowEnd);

        _bloom = profile.Add<Bloom>(true);
        _bloom.threshold.Override(0.94f);
        _bloom.intensity.Override(Gfx.LowEnd ? 0.35f : 0.5f);
        _bloom.scatter.Override(0.62f);
        _bloom.highQualityFiltering.Override(false);

        _vignette = profile.Add<Vignette>(true);
        _vignette.intensity.Override(0.24f);
        _vignette.smoothness.Override(0.45f);

        _grade = profile.Add<ColorAdjustments>(true);
        _grade.saturation.Override(-6f);
        _grade.contrast.Override(6f);
        BuildLabelCamera();
    }

    /// <summary>Every frame: the blur starts just beyond the far edge of the table, wherever the camera is.</summary>
    void UpdateAtmosphere()
    {
        if (_labelCam != null && _cam != null) _labelCam.fieldOfView = _cam.fieldOfView;
        if (_dof == null || _cam == null) return;
        float d = Vector3.Distance(_cam.transform.position, TableCentre);
        bool menu = _mode == Mode.Menu;
        // the opponents sit 2 m from the centre: keep them and their name labels sharp, soften what lies beyond
        float start = d + (menu ? 6f : 3.2f);
        float end = start + (menu ? 30f : 13f);
        float radius = (Gfx.LowEnd ? 0.8f : 1.25f) * (menu ? 0.45f : 1f);
        float k = Mathf.Clamp01(Time.unscaledDeltaTime * 3f);
        if (_devShot) k = 1f;
        _dof.gaussianStart.value = Mathf.Lerp(_dof.gaussianStart.value, start, k);
        _dof.gaussianEnd.value = Mathf.Lerp(_dof.gaussianEnd.value, end, k);
        _dof.gaussianMaxRadius.value = Mathf.Lerp(_dof.gaussianMaxRadius.value, radius, k);
    }

    /// <summary>Fog, ambient light and the sky dome of a map (called by SetCity).</summary>
    void ApplyMapAir(Transform back, Theme.CityLook L)
    {
        bool indoors = L.Style == 0;
        Color horizon = indoors ? new Color(0.28f, 0.20f, 0.16f) : L.Sky;
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.Linear;
        RenderSettings.fogColor = indoors ? horizon : Color.Lerp(L.Sky, L.SkyTop, 0.25f);
        RenderSettings.fogStartDistance = indoors ? 7f : 11f;
        RenderSettings.fogEndDistance = indoors ? 48f : 85f;

        // three-colour ambient light: a little light from above, the room's colour around, darker from the floor
        Color mid = indoors ? new Color(0.40f, 0.34f, 0.32f) : Color.Lerp(new Color(0.34f, 0.32f, 0.38f), L.Sky, 0.25f);
        RenderSettings.ambientMode = AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = Color.Lerp(mid, indoors ? new Color(0.62f, 0.52f, 0.42f) : L.SkyTop, 0.35f) * 1.15f;
        RenderSettings.ambientEquatorColor = mid;
        RenderSettings.ambientGroundColor = mid * 0.55f;

        if (indoors) return;
        // one seamless sky all round (the four flat sky panels left corners and seams when you looked around)
        Texture2D tex;
        if (!_domeCache.TryGetValue(L.Style, out tex) || tex == null)
        {
            tex = new Texture2D(4, 256, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, name = "SkyDome" };
            var px = new Color[4 * 256];
            for (int y = 0; y < 256; y++)
            {
                float v = y / 255f;                                    // 0 = straight down, 0.5 = horizon, 1 = straight up
                float up = Mathf.Clamp01((v - 0.5f) * 2f);
                Color c = v < 0.5f ? L.Sky * 0.9f : Color.Lerp(L.Sky, L.SkyTop, Mathf.Pow(up, 0.6f));
                c.a = 1f;
                for (int x = 0; x < 4; x++) px[y * 4 + x] = c;
            }
            tex.SetPixels(px);
            tex.Apply();
            _domeCache[L.Style] = tex;
        }
        GameObject dome = Prim.Make(PrimitiveType.Sphere, back, new Vector3(0f, 2f, 0f), Vector3.one * 190f, Mats.Unlit(Color.white, tex), "SkyDome");
        Renderer r = dome.GetComponent<Renderer>();
        r.shadowCastingMode = ShadowCastingMode.Off;
        r.receiveShadows = false;
        r.sortingOrder = -100;
    }

    /// <summary>Warm light from the lantern wires: two lights per side of the room.</summary>
    void AddLanternLights(Transform face, float wireY, bool indoors)
    {
        if (Gfx.LowEnd && _face % 2 == 1) return;          // small GPUs: lights on two sides only
        for (int s = -1; s <= 1; s += 2)
        {
            var go = new GameObject("LanternLight");
            go.transform.SetParent(face, false);
            go.transform.localPosition = new Vector3(s * 5.8f, wireY - 1.4f, 7.2f);
            Light l = go.AddComponent<Light>();
            l.type = LightType.Point;
            l.range = indoors ? 8f : 9f;
            l.intensity = indoors ? 1.6f : 1.9f;
            l.color = new Color(1f, 0.74f, 0.42f);
            l.shadows = LightShadows.None;
            l.renderMode = LightRenderMode.ForcePixel;
        }
    }
}
