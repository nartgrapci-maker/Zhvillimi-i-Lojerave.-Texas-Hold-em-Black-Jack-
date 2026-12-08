using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// The tea inside a glass (the "Tea" mesh modelled in Blender, in the glass's own space). It fills the glass up to a level,
/// follows the inner wall exactly, and its surface stays horizontal when the glass is tipped. It sloshes when the glass moves
/// and ripples until it is calm again. Equal sips take equal volumes.
/// </summary>
public class TeaLiquid : MonoBehaviour
{
    Mesh _mesh;
    Renderer _r;
    Vector3[] _base, _v;
    int[] _seg;
    bool[] _top;
    float[] _f, _y, _rad, _vol;
    float _full, _level = 1f, _shown = -1f;
    Vector3 _upShown;
    bool _ready;
    const int Segs = 48;
    readonly Vector3[] _cross = new Vector3[Segs];

    public float Level { get { return _level; } }

    void Awake() { Init(); }

    void Init()
    {
        if (_ready) return;
        MeshFilter mf = GetComponent<MeshFilter>();
        _r = GetComponent<Renderer>();
        if (mf == null || mf.sharedMesh == null || !mf.sharedMesh.isReadable) return;
        _mesh = mf.mesh;                                    // this glass's own copy
        _mesh.MarkDynamic();
        _base = _mesh.vertices;
        _v = (Vector3[])_base.Clone();
        _full = float.MinValue;
        foreach (Vector3 p in _base) _full = Mathf.Max(_full, p.y);

        // the wall's profile: the largest radius at every height
        var prof = new SortedDictionary<int, float>();
        foreach (Vector3 p in _base)
        {
            int k = Mathf.RoundToInt(p.y * 100000f);
            float r = new Vector2(p.x, p.z).magnitude, old;
            if (!prof.TryGetValue(k, out old) || r > old) prof[k] = r;
        }
        _y = new float[prof.Count]; _rad = new float[prof.Count]; _vol = new float[prof.Count];
        int i = 0;
        foreach (var kv in prof) { _y[i] = kv.Key / 100000f; _rad[i] = kv.Value; i++; }
        for (i = 1; i < _y.Length; i++)
        {
            float r = (_rad[i] + _rad[i - 1]) * 0.5f;
            _vol[i] = _vol[i - 1] + r * r * (_y[i] - _y[i - 1]);
        }
        float rFull = _rad[_rad.Length - 1];
        _seg = new int[_base.Length]; _top = new bool[_base.Length]; _f = new float[_base.Length];
        for (i = 0; i < _base.Length; i++)
        {
            Vector3 p = _base[i];
            _seg[i] = ((Mathf.RoundToInt(Mathf.Atan2(p.z, p.x) / (2f * Mathf.PI) * Segs) % Segs) + Segs) % Segs;
            _top[i] = p.y > _full - 1e-4f;
            _f[i] = new Vector2(p.x, p.z).magnitude / Mathf.Max(1e-5f, rFull);
        }
        _ready = true;
    }

    public void SetLevel(float level) { Init(); _level = Mathf.Clamp01(level); Refresh(); }

    // sloshing: the surface is a little pendulum pushed by the glass's movement
    Vector3 _posWas, _velWas;
    Vector2 _slosh, _sloshV;
    float _ripple, _rippleT;
    bool _moved;

    void LateUpdate()
    {
        float dt = Mathf.Min(Time.deltaTime, 0.033f);
        if (dt > 0f && _ready)
        {
            Vector3 pos = transform.position;
            Vector3 vel = _moved ? (pos - _posWas) / dt : Vector3.zero;
            Vector3 acc = _moved ? Vector3.ClampMagnitude((vel - _velWas) / dt, 14f) : Vector3.zero;
            if (!_moved || vel.magnitude > 8f) { vel = acc = Vector3.zero; }      // just appeared, or jumped
            _posWas = pos; _velWas = vel; _moved = true;
            var push = new Vector2(acc.x, acc.z) * 1.1f;
            _sloshV += (-_slosh * 150f - _sloshV * 3.2f - push) * dt;             // springs back, dies out in about a second
            _slosh = Vector2.ClampMagnitude(_slosh + _sloshV * dt, 0.30f);
            _ripple = Mathf.Max(_ripple * Mathf.Exp(-2.2f * dt), Mathf.Min(1f, acc.magnitude * 0.06f));
            _rippleT += dt;
        }
        Refresh();
    }

    void OnEnable() { _moved = false; }

    void Refresh()
    {
        if (!_ready) return;
        bool some = _level > 0.015f;
        if (_r != null && _r.enabled != some) _r.enabled = some;
        if (!some) return;
        Vector3 up = transform.InverseTransformDirection(new Vector3(_slosh.x, 1f, _slosh.y)).normalized;
        if (up.y < 0.3f) up = Vector3.Slerp(up, Vector3.up, 0.5f).normalized;
        if (Mathf.Abs(_level - _shown) < 0.0005f && Vector3.Dot(up, _upShown) > 0.999995f && _ripple < 0.02f) return;
        _shown = _level; _upShown = up;

        float want = _vol[_vol.Length - 1] * _level;
        int k = 1;
        while (k < _vol.Length - 1 && _vol[k] < want) k++;
        float h = Mathf.Lerp(_y[k - 1], _y[k], Mathf.InverseLerp(_vol[k - 1], _vol[k], want));
        var c = new Vector3(0f, h, 0f);
        for (int s = 0; s < Segs; s++)
        {
            float a = s * 2f * Mathf.PI / Segs, ca = Mathf.Cos(a), sa = Mathf.Sin(a);
            int last = _y.Length - 1;
            Vector3 prev = new Vector3(ca * _rad[0], _y[0], sa * _rad[0]);
            float dPrev = Vector3.Dot(up, prev - c);
            _cross[s] = dPrev > 0f ? prev : new Vector3(ca * _rad[last], _y[last], sa * _rad[last]);
            for (int j = 1; dPrev <= 0f && j <= last; j++)
            {
                var p = new Vector3(ca * _rad[j], _y[j], sa * _rad[j]);
                float d = Vector3.Dot(up, p - c);
                if (d > 0f) { _cross[s] = Vector3.Lerp(prev, p, dPrev / (dPrev - d)); break; }
                prev = p; dPrev = d;
            }
        }
        for (int i = 0; i < _base.Length; i++)
        {
            Vector3 x = _cross[_seg[i]];
            if (_top[i])
            {
                _v[i] = Vector3.Lerp(c, x, _f[i]);
                float wave = Mathf.Sin(_f[i] * 9f - _rippleT * 13f) * 0.55f + Mathf.Sin(_seg[i] * (2f * Mathf.PI / Segs) * 2f + _rippleT * 8f) * 0.45f * _f[i];
                _v[i] += up * (wave * _ripple * 0.0016f * (1f - _f[i] * _f[i]));
            }
            else _v[i] = _base[i].y > x.y ? x : _base[i];
        }
        _mesh.vertices = _v;
        _mesh.RecalculateNormals();
        _mesh.RecalculateBounds();
    }

    void OnDestroy() { if (_mesh != null) Destroy(_mesh); }
}
