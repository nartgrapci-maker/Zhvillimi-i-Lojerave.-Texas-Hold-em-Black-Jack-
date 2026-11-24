using UnityEngine;

/// <summary>
/// A cigarette standing on its origin along +Y: cork filter, gold band, paper, a glowing ember and a column of ash.
/// SetBurn moves the ember down towards the filter: the paper gets shorter and the ash behind it longer. When the ash gets
/// too long it is tapped off (or drops by itself) and the cigarette is that much shorter.
/// </summary>
public class CigaretteView : MonoBehaviour
{
    public const float Grip = 0.034f;          // where the fingers hold it, metres from the filter end
    const float Length = 0.115f, Radius = 0.0074f, Filter = 0.030f;

    Transform _paper, _char, _ember, _ash, _ashTip;
    Renderer _emberR;
    float _burn = -1f, _ashLen = Stub;
    const float Stub = 0.003f, AshPerBurn = 0.60f;
    /// <summary>Ash longer than this gets tapped off at the ashtray; longer than TooLong drops by itself.</summary>
    public const float LongAsh = 0.017f;
    const float TooLong = 0.030f;

    public float Burn { get { return Mathf.Max(0f, _burn); } }
    public float Ash { get { return _ashLen; } }
    /// <summary>The lit end, in the world.</summary>
    public Vector3 Tip { get { return _ashTip.position; } }

    public static CigaretteView Create(Transform parent, string name)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        CigaretteView c = go.AddComponent<CigaretteView>();
        Material cork = Mats.Lit(new Color(0.80f, 0.52f, 0.24f), 0.25f), gold = Mats.Lit(new Color(0.85f, 0.64f, 0.22f), 0.5f, 0.6f);
        c.Cyl("Filter", cork, 0f, Filter, 1f);
        c.Cyl("Band", gold, Filter - 0.003f, 0.0025f, 1.03f);
        c._paper = c.Cyl("Paper", Mats.Lit(new Color(0.97f, 0.96f, 0.93f), 0.2f), Filter, 0.02f, 1f);
        c._char = c.Cyl("Char", Mats.Lit(new Color(0.16f, 0.12f, 0.10f), 0.1f), Filter, 0.002f, 1.015f);
        c._ember = c.Cyl("Ember", Mats.Unlit(new Color(1f, 0.45f, 0.1f)), Filter, 0.003f, 1.0f);
        c._ash = c.Cyl("Ash", Mats.Lit(new Color(0.56f, 0.55f, 0.53f), 0.05f), Filter, 0.004f, 0.96f);
        c._ashTip = Prim.Make(PrimitiveType.Sphere, go.transform, Vector3.zero, Vector3.one * Radius * 1.8f, Mats.Lit(new Color(0.47f, 0.46f, 0.45f), 0.05f), "AshTip").transform;
        c._emberR = c._ember.GetComponent<Renderer>();
        foreach (Renderer r in go.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        c.SetBurn(0f);
        return c;
    }

    Transform Cyl(string name, Material m, float y, float h, float wide)
    {
        Transform t = Prim.Make(PrimitiveType.Cylinder, transform, Vector3.zero, Vector3.one, m, name).transform;
        Put(t, y, h, wide);
        return t;
    }

    static void Put(Transform t, float y, float h, float wide)
    {
        t.localPosition = new Vector3(0f, y + h * 0.5f, 0f);
        t.localScale = new Vector3(Radius * 2f * wide, h * 0.5f, Radius * 2f * wide);
    }

    /// <summary>How it was left: burned this far, with this much ash on it.</summary>
    public void Set(float burn, float ash)
    {
        _burn = Mathf.Clamp01(burn);
        _ashLen = Mathf.Max(Stub, ash);
        Layout();
    }

    /// <summary>0 = just lit, 1 = smoked down to the filter. What burns turns into ash.</summary>
    public void SetBurn(float b)
    {
        b = Mathf.Clamp01(b);
        if (Mathf.Abs(b - _burn) < 0.0005f) return;
        if (_burn < 0f || b < _burn) _ashLen = Stub;                            // a fresh cigarette
        else _ashLen += (b - _burn) * (Length - Filter) * 0.86f * AshPerBurn;
        _burn = b;
        if (_ashLen > TooLong) DropAsh(transform.position.y - 0.6f);
        Layout();
    }

    /// <summary>The ash falls off, down to this height; only a stub stays.</summary>
    public void DropAsh(float floorY)
    {
        if (_ashLen <= Stub * 1.5f) return;
        if (gameObject.activeInHierarchy) AshFall.Drop(_ash.position, transform.rotation, Radius * 1.8f, _ashLen, floorY);
        _ashLen = Stub;
        Layout();
    }

    void Layout()
    {
        float full = Length - Filter, paper = full - full * 0.86f * Burn;
        float y = Filter;
        Put(_paper, y, paper, 1f); y += paper;
        Put(_char, y, 0.0024f, 1.015f); y += 0.0024f;
        Put(_ember, y, 0.0048f, 1.03f); y += 0.0048f;
        Put(_ash, y, _ashLen, 0.95f); y += _ashLen;
        _ashTip.localPosition = new Vector3(0f, y, 0f);
        _ashTip.localScale = new Vector3(Radius * 1.86f, Radius * 1.1f, Radius * 1.86f);
    }

    /// <summary>How hard the ember glows, 0 (smouldering) to 1 (a drag).</summary>
    public void Glow(float g)
    {
        int step = Mathf.RoundToInt(Mathf.Clamp01(g) * 12f);
        _emberR.sharedMaterial = Mats.Unlit(Color.Lerp(new Color(0.85f, 0.20f, 0.03f), new Color(1f, 0.62f, 0.16f), step / 12f));
    }
}

/// <summary>A bit of ash that falls off a cigarette, crumbles where it lands and is gone.</summary>
public class AshFall : MonoBehaviour
{
    float _v, _floor, _landed = -1f;
    Vector3 _size;

    public static void Drop(Vector3 pos, Quaternion rot, float wide, float length, float floorY)
    {
        GameObject go = Prim.Make(PrimitiveType.Cylinder, null, pos, new Vector3(wide, length * 0.5f, wide), Mats.Lit(new Color(0.54f, 0.53f, 0.51f), 0.05f), "AshFall");
        go.transform.rotation = rot;
        go.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        AshFall f = go.AddComponent<AshFall>();
        f._floor = floorY;
        f._size = go.transform.localScale;
    }

    void Update()
    {
        float dt = Time.deltaTime;
        if (_landed < 0f)
        {
            _v += 4.5f * dt;                                  // ash is light: it falls slowly
            Vector3 p = transform.position + Vector3.down * (_v * dt);
            transform.Rotate(60f * dt, 0f, 150f * dt, Space.Self);
            if (p.y <= _floor) { p.y = _floor; _landed = 0f; }
            transform.position = p;
            return;
        }
        _landed += dt;
        float k = Mathf.Clamp01(1f - (_landed - 0.5f) / 0.7f);      // lies there a moment, then crumbles into the pile
        transform.localScale = _size * Mathf.Max(0.001f, k);
        if (k <= 0f) Destroy(gameObject);
    }
}
