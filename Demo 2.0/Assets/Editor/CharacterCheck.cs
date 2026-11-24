using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// Spawns one avatar of each kind with AvatarView.Create and renders them to Art/Characters/unity_check.png,
/// so the hand-built models can be checked without opening the game. Menu: Tools/Character Check,
/// or batch mode: Unity -batchmode -projectPath . -executeMethod CharacterCheck.RunAndExit
/// </summary>
public static class CharacterCheck
{
    [MenuItem("Tools/Character Check")]
    public static void Run()
    {
        AssetDatabase.Refresh();
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        var sun = new GameObject("Sun").AddComponent<Light>();
        sun.type = LightType.Directional; sun.intensity = 1.3f;
        sun.transform.rotation = Quaternion.Euler(35f, 150f, 0f);
        RenderSettings.ambientMode = AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(0.55f, 0.55f, 0.6f);

        var root = new GameObject("Avatars");
        string[] names = { "Arben", "Besnik", "Dardan", "Gjergj", "Drita" };
        int[] styles = { 0, 1, 2, 3, 0 };          // look = style % 4; Drita is a woman
        for (int i = 0; i < names.Length; i++)
        {
            AvatarView av = AvatarView.Create(root.transform, new Vector3((i - 2) * 1.25f, 0f, 0f), 180f, names[i], styles[i]);
            Transform body = FindDeep(av.transform, "Body");
            if (body == null) { Debug.LogWarning("[CharacterCheck] " + names[i] + ": no model, primitives used"); continue; }
            Bounds b = body.GetComponent<Renderer>().bounds;
            Debug.Log("[CharacterCheck] " + names[i] + " body bounds centre " + b.center + " size " + b.size
                      + " arms: " + (FindDeep(av.transform, "Forearm_R") != null));
            var sb = new System.Text.StringBuilder("[CharacterCheck]   materials:");
            foreach (Material m in body.GetComponent<Renderer>().sharedMaterials)
            {
                Color c = m != null && m.HasProperty("_BaseColor") ? m.GetColor("_BaseColor") : Color.magenta;
                sb.Append(" ").Append(m != null ? m.name : "null").Append("=").Append(ColorUtility.ToHtmlStringRGB(c));
            }
            Debug.Log(sb.ToString());
        }

        var camGo = new GameObject("CheckCam");
        var cam = camGo.AddComponent<Camera>();
        cam.transform.position = new Vector3(0f, 1.15f, -6.2f);
        cam.transform.rotation = Quaternion.Euler(4f, 0f, 0f);
        cam.fieldOfView = 32f;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.55f, 0.57f, 0.6f);
        var rt = new RenderTexture(2000, 900, 24);
        cam.targetTexture = rt;
        bool batching = GraphicsSettings.useScriptableRenderPipelineBatching;
        GraphicsSettings.useScriptableRenderPipelineBatching = false;     // one-off render of runtime-made materials
        cam.Render();
        GraphicsSettings.useScriptableRenderPipelineBatching = batching;
        RenderTexture.active = rt;
        var tex = new Texture2D(rt.width, rt.height, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
        tex.Apply();
        RenderTexture.active = null;
        string path = Path.Combine(Path.GetDirectoryName(Application.dataPath), "Art", "Characters", "unity_check.png");
        File.WriteAllBytes(path, tex.EncodeToPNG());
        Debug.Log("[CharacterCheck] wrote " + path);
    }

    public static void RunAndExit()
    {
        int code = 0;
        try { Run(); }
        catch (System.Exception e) { Debug.LogException(e); code = 1; }
        EditorApplication.Exit(code);
    }

    static Transform FindDeep(Transform t, string name)
    {
        if (t.name == name) return t;
        foreach (Transform c in t)
        {
            Transform r = FindDeep(c, name);
            if (r != null) return r;
        }
        return null;
    }
}
