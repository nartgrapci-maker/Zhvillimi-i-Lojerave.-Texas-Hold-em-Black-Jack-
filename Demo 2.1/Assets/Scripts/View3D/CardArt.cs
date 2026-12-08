using System.Collections.Generic;
using UnityEngine;
using PokerDemo.Core;

/// <summary>
/// Card art painted in code: a face texture per card (paper, frame, pips laid out like a real deck, framed court cards)
/// and one back texture (red field, gold border, a kilim-like lattice), both with rounded corners; and a rounded card body.
/// The ranks themselves stay crisp TextMesh letters on top (CardView).
/// </summary>
public static class CardArt
{
    // card units: the card is W x H (CardView.W, CardView.H) with its centre at 0
    const int TexW = 256, TexH = 358, SS = 2;
    const float Corner = 0.035f;

    static readonly Dictionary<int, Texture2D> _faces = new Dictionary<int, Texture2D>();
    static readonly Dictionary<int, Material> _faceMats = new Dictionary<int, Material>();
    static Texture2D _back;
    static Material _backMat, _bodyMat;
    static Mesh _body;
    static Shader _lit;

    public static readonly Color Paper = new Color(0.97f, 0.96f, 0.92f);

    // ---- layouts ---------------------------------------------------------------------------------------

    /// <summary>Pip centres (card units) for 2..10; the lower half is drawn upside down.</summary>
    public static Vector2[] Pips(int rank)
    {
        const float c = 0.070f, r = 0.225f;
        switch (rank)
        {
            case 2: return new[] { V(0, r), V(0, -r) };
            case 3: return new[] { V(0, r), V(0, 0), V(0, -r) };
            case 4: return new[] { V(-c, r), V(c, r), V(-c, -r), V(c, -r) };
            case 5: return new[] { V(-c, r), V(c, r), V(0, 0), V(-c, -r), V(c, -r) };
            case 6: return new[] { V(-c, r), V(c, r), V(-c, 0), V(c, 0), V(-c, -r), V(c, -r) };
            case 7: return new[] { V(-c, r), V(c, r), V(0, r * 0.5f), V(-c, 0), V(c, 0), V(-c, -r), V(c, -r) };
            case 8: return new[] { V(-c, r), V(c, r), V(0, r * 0.5f), V(-c, 0), V(c, 0), V(0, -r * 0.5f), V(-c, -r), V(c, -r) };
            case 9: return new[] { V(-c, r), V(c, r), V(-c, r / 3f), V(c, r / 3f), V(0, 0), V(-c, -r / 3f), V(c, -r / 3f), V(-c, -r), V(c, -r) };
            case 10: return new[] { V(-c, r), V(c, r), V(0, r * 0.66f), V(-c, r / 3f), V(c, r / 3f), V(-c, -r / 3f), V(c, -r / 3f), V(0, -r * 0.66f), V(-c, -r), V(c, -r) };
            default: return new Vector2[0];
        }
    }

    static Vector2 V(float x, float y) { return new Vector2(x, y); }

    // ---- painting ---------------------------------------------------------------------------------------

    static float RoundRectSdf(float x, float y, float hw, float hh, float rad)
    {
        float qx = Mathf.Abs(x) - (hw - rad), qy = Mathf.Abs(y) - (hh - rad);
        float ox = Mathf.Max(qx, 0f), oy = Mathf.Max(qy, 0f);
        return Mathf.Sqrt(ox * ox + oy * oy) + Mathf.Min(Mathf.Max(qx, qy), 0f) - rad;
    }

    static bool Suit(CardSuit s, float x, float y, Vector2 c, float size, bool flip)
    {
        float u = (x - c.x) / (size * 0.5f), v = (y - c.y) / (size * 0.5f);
        if (flip) { u = -u; v = -v; }
        return Mathf.Abs(u) <= 1f && Mathf.Abs(v) <= 1f && SuitTextures.Contains(s, u, v);
    }

    /// <summary>The colour of one point of a card face (alpha 0 outside the rounded corners).</summary>
    static Color FacePoint(Card card, float x, float y)
    {
        float hw = CardView.W * 0.5f, hh = CardView.H * 0.5f;
        if (RoundRectSdf(x, y, hw, hh, Corner) > 0f) return new Color(0, 0, 0, 0);
        Color ink = card.IsRed ? new Color(0.78f, 0.07f, 0.10f) : new Color(0.07f, 0.07f, 0.11f);
        // a thin frame line inside the edge
        float frame = RoundRectSdf(x, y, hw - 0.022f, hh - 0.022f, Corner * 0.6f);
        if (Mathf.Abs(frame) < 0.0022f) return new Color(0.82f, 0.78f, 0.70f);
        // small suit under each corner index
        if (Suit(card.Suit, x, y, new Vector2(-0.180f, 0.142f), 0.092f, false)) return ink;
        if (Suit(card.Suit, x, y, new Vector2(0.180f, -0.142f), 0.092f, true)) return ink;

        int rank = card.Rank;
        if (rank == 14)
        {
            if (Suit(card.Suit, x, y, Vector2.zero, 0.26f, false)) return ink;
            float ring = Mathf.Abs(Mathf.Sqrt(x * x + y * y) - 0.165f);
            if (ring < 0.003f) return Color.Lerp(Paper, ink, 0.35f);
            return Paper;
        }
        if (rank >= 11)
        {
            // court card: a gold-framed panel, tinted, with a pale suit behind the letter and a headdress drawn above it
            float panel = RoundRectSdf(x, y, 0.112f, 0.255f, 0.02f);
            if (panel > 0f) return Paper;
            if (panel > -0.010f) return new Color(0.80f, 0.62f, 0.22f);
            Color fill = card.IsRed ? new Color(0.99f, 0.91f, 0.87f) : new Color(0.89f, 0.91f, 0.97f);
            if (Suit(card.Suit, x, y, new Vector2(-0.072f, 0.205f), 0.045f, false)) return ink;
            if (Suit(card.Suit, x, y, new Vector2(0.072f, -0.205f), 0.045f, true)) return ink;
            // headdress above the letter: a crown (K), a tiara (Q), a plis (J)
            float hx = x, hy = y - 0.115f;
            Color gold = new Color(0.85f, 0.64f, 0.18f);
            if (rank == 13)
            {
                if (hy > -0.03f && hy < 0.0f && Mathf.Abs(hx) < 0.07f) return gold;
                for (int k = -1; k <= 1; k++)
                {
                    float px = k * 0.05f;
                    if (hy >= 0f && hy < 0.045f - Mathf.Abs(hx - px) * 1.8f) return gold;
                }
            }
            else if (rank == 12)
            {
                if (hy > -0.02f && hy < 0.005f && Mathf.Abs(hx) < 0.06f) return gold;
                if (Mathf.Sqrt(hx * hx + (hy - 0.02f) * (hy - 0.02f)) < 0.018f) return ink;
                for (int k = -1; k <= 1; k += 2)
                    if (Mathf.Sqrt((hx - k * 0.04f) * (hx - k * 0.04f) + (hy - 0.012f) * (hy - 0.012f)) < 0.011f) return gold;
            }
            else
            {
                float d = (hx * hx) / (0.06f * 0.06f) + (hy + 0.01f) * (hy + 0.01f) / (0.045f * 0.045f);
                if (d < 1f && hy > -0.01f) return new Color(0.97f, 0.97f, 0.95f);
                if (d < 1.25f && hy > -0.012f) return new Color(0.55f, 0.50f, 0.45f);
            }
            if (Suit(card.Suit, x, y, new Vector2(0f, -0.04f), 0.22f, false)) return Color.Lerp(fill, ink, 0.14f);
            return fill;
        }
        Vector2[] pips = Pips(rank);
        for (int i = 0; i < pips.Length; i++)
            if (Suit(card.Suit, x, y, pips[i], 0.080f, pips[i].y < -0.001f)) return ink;
        return Paper;
    }

    static Color BackPoint(float x, float y)
    {
        float hw = CardView.W * 0.5f, hh = CardView.H * 0.5f;
        if (RoundRectSdf(x, y, hw, hh, Corner) > 0f) return new Color(0, 0, 0, 0);
        Color gold = new Color(0.80f, 0.60f, 0.22f), red = new Color(0.62f, 0.06f, 0.09f), deep = new Color(0.46f, 0.04f, 0.07f);
        float edge = RoundRectSdf(x, y, hw - 0.018f, hh - 0.018f, Corner * 0.7f);
        if (edge > 0f) return Paper;
        if (edge > -0.012f) return gold;
        float inner = RoundRectSdf(x, y, hw - 0.04f, hh - 0.04f, Corner * 0.5f);
        if (Mathf.Abs(inner) < 0.0025f) return gold;
        // a diamond lattice like a kilim, a medallion in the middle for the eagle
        float r = Mathf.Sqrt(x * x + y * y * 0.8f);
        if (r < 0.13f) return r > 0.122f ? gold : red;
        float a = (x + y) / 0.05f, b = (x - y) / 0.05f;
        float fa = Mathf.Abs(a - Mathf.Round(a)), fb = Mathf.Abs(b - Mathf.Round(b));
        if (fa < 0.08f || fb < 0.08f) return deep;
        bool cell = ((int)Mathf.Floor(a) + (int)Mathf.Floor(b)) % 2 == 0;
        return cell ? red : Color.Lerp(red, deep, 0.35f);
    }

    static Texture2D Paint(System.Func<float, float, Color> f, string name)
    {
        var tex = new Texture2D(TexW, TexH, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Trilinear, anisoLevel = 8, name = name };
        var px = new Color32[TexW * TexH];
        float w = CardView.W, h = CardView.H;
        for (int j = 0; j < TexH; j++)
            for (int i = 0; i < TexW; i++)
            {
                Color acc = Color.clear;
                for (int sy = 0; sy < SS; sy++)
                    for (int sx = 0; sx < SS; sx++)
                    {
                        float x = ((i + (sx + 0.5f) / SS) / TexW - 0.5f) * w;
                        float y = ((j + (sy + 0.5f) / SS) / TexH - 0.5f) * h;
                        Color c = f(x, y);
                        acc += new Color(c.r * c.a, c.g * c.a, c.b * c.a, c.a);
                    }
                acc /= SS * SS;
                if (acc.a > 0.001f) { acc.r /= acc.a; acc.g /= acc.a; acc.b /= acc.a; }
                px[j * TexW + i] = acc;
            }
        tex.SetPixels32(px);
        tex.Apply(true, true);
        return tex;
    }

    // ---- materials and mesh -----------------------------------------------------------------------------

    /// <summary>A lit material with the texture's alpha cut out, so the rounded corners show the table underneath.</summary>
    static Material CutoutLit(Texture tex, float smooth)
    {
        Material fromTemplate = PropModels.Cutout(tex, smooth);     // keeps the alpha-clip shader variant in builds
        if (fromTemplate != null) return fromTemplate;
        if (_lit == null) _lit = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
        var m = new Material(_lit);
        if (m.HasProperty("_BaseMap")) m.SetTexture("_BaseMap", tex);
        m.mainTexture = tex;
        if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", Color.white);
        if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", smooth);
        if (m.HasProperty("_AlphaClip")) m.SetFloat("_AlphaClip", 1f);
        if (m.HasProperty("_Cutoff")) m.SetFloat("_Cutoff", 0.5f);
        m.EnableKeyword("_ALPHATEST_ON");
        m.renderQueue = (int)UnityEngine.Rendering.RenderQueue.AlphaTest;
        return m;
    }

    public static Material Face(Card card)
    {
        int key = card.Rank * 4 + (int)card.Suit;
        Material m;
        if (_faceMats.TryGetValue(key, out m) && m != null) return m;
        Texture2D tex;
        if (!_faces.TryGetValue(key, out tex) || tex == null)
        {
            tex = Paint((x, y) => FacePoint(card, x, y), "Face " + card);
            _faces[key] = tex;
        }
        m = CutoutLit(tex, 0.35f);
        _faceMats[key] = m;
        return m;
    }

    public static Material Back()
    {
        if (_backMat != null) return _backMat;
        if (_back == null) _back = Paint(BackPoint, "CardBack");
        _backMat = CutoutLit(_back, 0.3f);
        return _backMat;
    }

    static Material _textMat;

    /// <summary>The font on cards: hidden by whatever is in front of it (the normal text shader draws over everything).</summary>
    public static Material TextMat()
    {
        if (_textMat != null) return _textMat;
        Shader sh = Resources.Load<Shader>("Props/CardText");
        if (sh == null) return Mats.Font.material;
        _textMat = new Material(sh) { mainTexture = Mats.Font.material.mainTexture, color = Color.white };
        return _textMat;
    }

    public static Material BodyMat()
    {
        if (_bodyMat == null) _bodyMat = Mats.Lit(new Color(0.93f, 0.92f, 0.88f), 0.3f);
        return _bodyMat;
    }

    /// <summary>The card body: a thin rounded slab (its top and bottom are covered by the face and back).</summary>
    public static Mesh Body
    {
        get
        {
            if (_body != null) return _body;
            float hw = CardView.W * 0.5f - 0.002f, hh = CardView.H * 0.5f - 0.002f, ht = CardView.T * 0.5f, rad = Corner;
            var ring = new List<Vector2>();
            for (int c = 0; c < 4; c++)
            {
                float cx = (c == 0 || c == 3) ? hw - rad : -(hw - rad);
                float cz = (c < 2) ? hh - rad : -(hh - rad);
                for (int k = 0; k <= 5; k++)
                {
                    float a = (c * 90f + k * 18f) * Mathf.Deg2Rad;
                    ring.Add(new Vector2(cx + Mathf.Cos(a) * rad, cz + Mathf.Sin(a) * rad));
                }
            }
            int n = ring.Count;
            var v = new List<Vector3>(); var t = new List<int>();
            v.Add(new Vector3(0, ht, 0)); v.Add(new Vector3(0, -ht, 0));
            for (int i = 0; i < n; i++) { v.Add(new Vector3(ring[i].x, ht, ring[i].y)); v.Add(new Vector3(ring[i].x, -ht, ring[i].y)); }
            for (int i = 0; i < n; i++)
            {
                int a = 2 + i * 2, b = 2 + ((i + 1) % n) * 2;
                t.AddRange(new[] { 0, b, a });                 // top
                t.AddRange(new[] { 1, a + 1, b + 1 });         // bottom
                t.AddRange(new[] { a, b, b + 1, a, b + 1, a + 1 });   // side
            }
            _body = new Mesh { name = "CardBody" };
            _body.SetVertices(v); _body.SetTriangles(t, 0); _body.RecalculateNormals(); _body.RecalculateBounds();
            return _body;
        }
    }
}
