using System.Collections.Generic;
using UnityEngine;

/// <summary>Soft puffs of smoke and steam: a few translucent discs that face the camera, drift up, grow and fade.</summary>
public static class Smoke
{
    static readonly List<GameObject> Live = new List<GameObject>();

    /// <summary>One puff at a world position. size is the starting diameter, life in seconds, grey 0..1 (steam is lighter).</summary>
    public static void Puff(Vector3 pos, Vector3 velocity, float size, float life, float grey = 0.85f)
    {
        for (int i = Live.Count - 1; i >= 0; i--) if (Live[i] == null) Live.RemoveAt(i);
        if (Live.Count > 90) return;                       // never flood the scene
        GameObject go = GameObject.CreatePrimitive(PrimitiveType.Quad);
        Collider col = go.GetComponent<Collider>();
        if (col != null) Object.Destroy(col);
        go.name = "Smoke";
        go.transform.position = pos;
        go.transform.localScale = Vector3.one * size;
        Renderer r = go.GetComponent<Renderer>();
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        r.receiveShadows = false;
        r.enabled = false;                                  // until its first Update gives it a material
        SmokePuff sp = go.AddComponent<SmokePuff>();
        sp.Velocity = velocity;
        sp.Size = size;
        sp.Life = Mathf.Max(0.3f, life);
        sp.Grey = grey;
        Live.Add(go);
    }

    static Texture2D _soft;

    /// <summary>A round, soft-edged puff.</summary>
    public static Texture2D Soft
    {
        get
        {
            if (_soft != null) return _soft;
            const int N = 64;
            _soft = new Texture2D(N, N, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Clamp, name = "SmokeSoft" };
            var px = new Color[N * N];
            for (int y = 0; y < N; y++)
                for (int x = 0; x < N; x++)
                {
                    float u = (x + 0.5f) / N * 2f - 1f, v = (y + 0.5f) / N * 2f - 1f;
                    float k = Mathf.Clamp01(1f - Mathf.Sqrt(u * u + v * v));
                    px[y * N + x] = new Color(1f, 1f, 1f, k * k * (3f - 2f * k));
                }
            _soft.SetPixels(px);
            _soft.Apply();
            return _soft;
        }
    }

    public static void Clear()
    {
        for (int i = 0; i < Live.Count; i++) if (Live[i] != null) Object.Destroy(Live[i]);
        Live.Clear();
    }
}

public class SmokePuff : MonoBehaviour
{
    public Vector3 Velocity;
    public float Size, Life, Grey;
    float _age;
    Renderer _r;
    int _step = -1;

    void Update()
    {
        _age += Time.deltaTime;
        float p = _age / Life;
        if (p >= 1f) { Destroy(gameObject); return; }
        Velocity.y += 0.06f * Time.deltaTime;                     // warm air rises
        Velocity *= Mathf.Clamp01(1f - 0.7f * Time.deltaTime);    // and slows down
        transform.position += Velocity * Time.deltaTime;
        transform.localScale = Vector3.one * Size * (1.2f + 3.4f * p);
        if (AvatarView.CameraT != null) transform.rotation = AvatarView.CameraT.rotation;
        float fade = p < 0.15f ? p / 0.15f : 1f - (p - 0.15f) / 0.85f;
        int step = Mathf.Clamp(Mathf.RoundToInt(fade * 7f), 0, 7);
        if (step == _step) return;                                 // the material only changes 8 times in a puff's life
        _step = step;
        if (_r == null) _r = GetComponent<Renderer>();
        float a = step / 7f * 0.34f;
        _r.sharedMaterial = Mats.Unlit(new Color(Grey, Grey, Grey * 0.97f, a), Smoke.Soft);
        _r.enabled = true;
    }
}
