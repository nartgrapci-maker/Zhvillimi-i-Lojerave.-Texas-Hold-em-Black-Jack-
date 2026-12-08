using UnityEngine;
using UnityEngine.UI;
using PokerDemo.Core;

/// <summary>
/// Two pieces of the in-game HUD:
///  - the habit buttons bottom left (cigarette, Turkish tea, the log), round with a drawn icon and a label under it;
///  - the goal bar top left in both tours: the lekë you have against the target of this level, refilled for each new level.
/// </summary>
public partial class Game3D
{
    GameObject _habitBar, _goalPanel;
    RectTransform _goalFill;
    Image _goalFillImg;
    Text _goalT, _goalNumT;

    static Texture2D _icoCig, _icoTea, _icoLog;

    // ---- the habit buttons -------------------------------------------------------------------

    void BuildHabitButtons(Transform h)
    {
        _habitBar = Group(h, "Habits");
        _bCig = HabitButton(_habitBar.transform, Sq.Cig, 0.042f, IconCig(), new Color(0.17f, 0.21f, 0.35f), new Color(0.38f, 0.46f, 0.68f), new Color(0.72f, 0.77f, 0.97f), delegate { OnCig(); });
        _bTea = HabitButton(_habitBar.transform, Sq.Tea, 0.107f, IconTea(), new Color(0.05f, 0.36f, 0.33f), new Color(0.17f, 0.80f, 0.71f), new Color(0.55f, 0.93f, 0.85f), delegate { OnTea(); });
        _bLog = HabitButton(_habitBar.transform, Sq.Log, 0.172f, IconLog(), new Color(0.86f, 0.62f, 0.15f), new Color(1f, 0.85f, 0.30f), new Color(1f, 0.86f, 0.45f), delegate { _logOpen = !_logOpen; RefreshHud(); });
    }

    /// <summary>A filled circle with a coloured ring and an icon; the label (caps) sits under it. 62 px, 70 with the ring.</summary>
    UiBtn HabitButton(Transform parent, string label, float fx, Texture2D icon, Color fill, Color ring, Color text, UnityEngine.Events.UnityAction onClick)
    {
        RectTransform g = At(parent, "Habit " + label, fx, 0.0f, 80f, 100f);
        g.pivot = new Vector2(0.5f, 0f);
        g.anchoredPosition = new Vector2(0f, 6f);
        Image shadow = CircleImg(g, "Shadow", 70f, new Color(0f, 0f, 0f, 0.45f));
        ((RectTransform)shadow.transform).anchoredPosition = new Vector2(0f, 9f);
        Image disc = CircleImg(g, "Fill", 70f, ring);                 // the ring is the disc's own edge, the fill sits inside it
        ((RectTransform)disc.transform).anchoredPosition = new Vector2(0f, 13f);
        disc.raycastTarget = true;
        Image inner = CircleImg(disc.transform, "Inner", 60f, fill);
        RawImage ico = NewRaw(inner.transform, "Icon", V(0.1f, 0.1f), V(0.9f, 0.9f), icon, Color.white, new Rect(0, 0, 1, 1));
        ico.raycastTarget = false;
        Text t = NewLabel(g, "Label", V(0f, 0f), V(1f, 0.22f), 12, TextAnchor.MiddleCenter);
        t.rectTransform.offsetMin = new Vector2(-14f, 0f);           // a little wider than the button: "MBUSHE (5)" fits
        t.rectTransform.offsetMax = new Vector2(14f, 0f);
        t.fontStyle = FontStyle.Bold;
        t.color = text;
        t.text = label.ToUpperInvariant();
        var sh = t.gameObject.AddComponent<Shadow>();
        sh.effectColor = new Color(0f, 0f, 0f, 0.8f);
        sh.effectDistance = new Vector2(1f, -1f);

        Button b = g.gameObject.AddComponent<Button>();
        b.targetGraphic = disc;
        ColorBlock cb = b.colors;
        cb.colorMultiplier = 1.25f;
        cb.normalColor = new Color(0.8f, 0.8f, 0.8f, 1f);
        cb.highlightedColor = Color.white;
        cb.selectedColor = new Color(0.9f, 0.9f, 0.9f, 1f);
        cb.pressedColor = new Color(0.6f, 0.6f, 0.6f, 1f);
        cb.disabledColor = new Color(0.55f, 0.55f, 0.55f, 1f);
        cb.fadeDuration = 0.08f;
        b.colors = cb;
        g.gameObject.AddComponent<CanvasGroup>();
        g.gameObject.AddComponent<DimWhenDisabled>().B = b;
        b.onClick.AddListener(onClick);
        b.onClick.AddListener(delegate { Play(Sfx.Click, 0.6f); });
        return new UiBtn { Go = g.gameObject, B = b, T = t };
    }

    // ---- the icons, drawn once (2x2 supersampled, white background-free) ----

    delegate bool Shape(float x, float y);

    static Texture2D NewIcon() { var t = new Texture2D(128, 128, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear }; t.SetPixels32(new Color32[128 * 128]); return t; }

    /// <summary>Paints the shape (x, y in 0..1, y up) over what is there, with soft edges.</summary>
    static void Paint(Texture2D t, Shape s, Color c)
    {
        Color32[] px = t.GetPixels32();
        for (int y = 0; y < 128; y++)
            for (int x = 0; x < 128; x++)
            {
                int hit = 0;
                for (int k = 0; k < 4; k++)
                    if (s((x + 0.25f + 0.5f * (k & 1)) / 128f, (y + 0.25f + 0.5f * (k >> 1)) / 128f)) hit++;
                if (hit == 0) continue;
                float a = c.a * hit / 4f;
                Color u = px[y * 128 + x];
                float oa = a + u.a * (1f - a);                                   // "over" compositing
                Color o = (c * a + u * (u.a * (1f - a))) / oa;
                o.a = oa;
                px[y * 128 + x] = o;
            }
        t.SetPixels32(px);
    }

    static bool Box(float x, float y, float x0, float y0, float x1, float y1) { return x >= x0 && x <= x1 && y >= y0 && y <= y1; }
    static bool Wave(float x, float y, float cx, float y0, float y1, float amp, float freq, float w) { return y >= y0 && y <= y1 && Mathf.Abs(x - (cx + amp * Mathf.Sin((y - y0) * freq))) < w; }

    static readonly Color Outline = new Color(0.12f, 0.06f, 0.07f), Steam = new Color(0.86f, 0.88f, 0.92f);

    static Texture2D IconCig()
    {
        if (_icoCig != null) return _icoCig;
        Texture2D t = NewIcon();
        Paint(t, (x, y) => Box(x, y, 0.11f, 0.40f, 0.86f, 0.53f), Outline);
        Paint(t, (x, y) => Box(x, y, 0.13f, 0.42f, 0.33f, 0.51f), new Color(0.88f, 0.50f, 0.18f));                     // filter
        Paint(t, (x, y) => Box(x, y, 0.17f, 0.465f, 0.21f, 0.48f) || Box(x, y, 0.25f, 0.445f, 0.29f, 0.46f), new Color(0.55f, 0.27f, 0.08f));
        Paint(t, (x, y) => Box(x, y, 0.345f, 0.42f, 0.73f, 0.51f), Color.white);                                    // paper
        Paint(t, (x, y) => Box(x, y, 0.74f, 0.42f, 0.78f, 0.51f), new Color(0.6f, 0.6f, 0.62f));                      // ash
        Paint(t, (x, y) => Box(x, y, 0.79f, 0.42f, 0.84f, 0.51f), new Color(0.90f, 0.18f, 0.12f));                    // ember
        Paint(t, (x, y) => Box(x, y, 0.80f, 0.45f, 0.83f, 0.48f), new Color(1f, 0.82f, 0.25f));
        Paint(t, (x, y) => Wave(x, y, 0.79f, 0.58f, 0.92f, 0.03f, 22f, 0.016f), Steam);                              // smoke
        Paint(t, (x, y) => Wave(x, y, 0.87f, 0.58f, 0.80f, 0.02f, 26f, 0.013f), Steam);
        t.Apply(false, true);
        return _icoCig = t;
    }

    /// <summary>Half-width of the tulip glass (armudu) at height y.</summary>
    static float Tulip(float y)
    {
        if (y > 0.56f) { float k = (y - 0.56f) / 0.22f; return 0.055f + 0.10f * k * k; }
        float j = (0.56f - y) / 0.24f; return 0.055f + 0.075f * Mathf.Sin(j * Mathf.PI * 0.75f);
    }

    static Texture2D IconTea()
    {
        if (_icoTea != null) return _icoTea;
        Texture2D t = NewIcon();
        Paint(t, (x, y) => y >= 0.32f && y <= 0.78f && Mathf.Abs(x - 0.5f) <= Tulip(y) + 0.022f, Color.white);        // the glass
        Paint(t, (x, y) => y >= 0.345f && y <= 0.66f && Mathf.Abs(x - 0.5f) <= Tulip(y) - 0.012f, new Color(0.72f, 0.24f, 0.06f));   // tea
        Paint(t, (x, y) => y > 0.66f && y <= 0.76f && Mathf.Abs(x - 0.5f) <= Tulip(y) - 0.012f, new Color(0.06f, 0.36f, 0.33f));     // empty top
        Paint(t, (x, y) => { float dx = (x - 0.5f) / 0.33f, dy = (y - 0.29f) / 0.045f; return dx * dx + dy * dy <= 1f && y <= 0.30f; }, new Color(0.80f, 0.12f, 0.15f));   // saucer
        Paint(t, (x, y) => Box(x, y, 0.17f, 0.29f, 0.83f, 0.315f), Color.white);
        Paint(t, (x, y) => Box(x, y, 0.36f, 0.205f, 0.64f, 0.23f), Color.white);
        for (int i = 0; i < 3; i++)
        {
            float cx = 0.43f + 0.07f * i;
            Paint(t, (x, y) => Wave(x, y, cx, 0.83f, 0.95f, 0.015f, 34f, 0.011f), Steam);                          // steam
        }
        t.Apply(false, true);
        return _icoTea = t;
    }

    static Texture2D IconLog()
    {
        if (_icoLog != null) return _icoLog;
        Texture2D t = NewIcon();
        Color purple = new Color(0.50f, 0.20f, 0.86f), dark = new Color(0.30f, 0.10f, 0.55f);
        Paint(t, (x, y) => Box(x, y, 0.27f, 0.19f, 0.72f, 0.83f), dark);                                              // outline
        Paint(t, (x, y) => Box(x, y, 0.645f, 0.23f, 0.70f, 0.79f), new Color(0.96f, 0.93f, 0.86f));                  // pages
        Paint(t, (x, y) => Box(x, y, 0.29f, 0.21f, 0.64f, 0.81f), purple);                                            // cover
        Paint(t, (x, y) => Box(x, y, 0.29f, 0.21f, 0.34f, 0.81f), dark);                                              // spine
        Paint(t, (x, y) => Box(x, y, 0.53f, 0.62f, 0.60f, 0.90f) && !(y < 0.67f && Mathf.Abs(x - 0.565f) < 0.67f - y), new Color(0.85f, 0.12f, 0.15f));   // bookmark
        Paint(t, (x, y) => Box(x, y, 0.39f, 0.43f, 0.59f, 0.56f), dark);
        Paint(t, (x, y) => Box(x, y, 0.40f, 0.44f, 0.58f, 0.55f), new Color(1f, 0.88f, 0.45f));                       // label
        Paint(t, (x, y) => Box(x, y, 0.42f, 0.505f, 0.56f, 0.52f) || Box(x, y, 0.42f, 0.47f, 0.51f, 0.485f), dark);
        Paint(t, (x, y) => Box(x, y, 0.70f, 0.44f, 0.76f, 0.56f), dark);
        Paint(t, (x, y) => Box(x, y, 0.71f, 0.45f, 0.75f, 0.55f), new Color(0.98f, 0.55f, 0.78f));                    // clasp
        t.Apply(false, true);
        return _icoLog = t;
    }

    // ---- the goal bar -------------------------------------------------------------------------

    void BuildGoalBar(Transform h)
    {
        Image p = NewPanel(h, "Goal", V(0.005f, 0.905f), V(0.235f, 0.995f), new Color(0.04f, 0.01f, 0.03f, 0.72f));
        _goalPanel = p.gameObject;
        Transform g = p.transform;
        _goalT = NewLabel(g, "Title", V(0f, 0.48f), V(0.35f, 1f), 13, TextAnchor.MiddleLeft);
        _goalT.color = new Color(0.95f, 0.78f, 0.35f);
        _goalNumT = NewLabel(g, "Numbers", V(0.30f, 0.48f), V(1f, 1f), 13, TextAnchor.MiddleRight);
        NewPanel(g, "Back", V(0.035f, 0.16f), V(0.965f, 0.46f), new Color(1f, 1f, 1f, 0.14f));
        _goalFillImg = NewPanel(g, "Fill", V(0.035f, 0.16f), V(0.5f, 0.46f), new Color(0.95f, 0.72f, 0.22f));
        _goalFill = (RectTransform)_goalFillImg.transform;
        _goalPanel.SetActive(false);
    }

    /// <summary>The lekë against this level's target: the poker tour after each finished hand, the blackjack tour after each round.
    /// Returns false (and hides the bar) outside the tours.</summary>
    bool RefreshGoalBar(bool menu, bool card)
    {
        int have = 0, need = 0, level = 0, levels = 0;
        if (!menu && !card && _mode == Mode.Tournament && _fp != null)
        {
            have = _fp.Players[0].Stack;
            need = TourProgress.TargetFor(_stage);
            level = _stage;
            levels = TourProgress.StageCount;
        }
        else if (!menu && _mode == Mode.BjFree && _bjStage >= 0 && _bt != null)
        {
            have = _bt.Chips;
            need = BjTourGoal[_bjStage];
            level = _bjStage;
            levels = BjTourGoal.Length;
        }
        bool on = need > 0;
        _goalPanel.SetActive(on);
        if (!on) return false;
        float k = Mathf.Clamp01(have / (float)need);
        _goalT.text = "<b>Harta " + (level + 1) + "/" + levels + "</b>";
        _goalNumT.text = "<b>" + have + "</b> / " + need + " " + Sq.Currency + "  · " + Mathf.FloorToInt(k * 100f) + "%";
        _goalFill.anchorMax = V(0.035f + 0.93f * k, 0.46f);
        _goalFillImg.color = k >= 1f ? new Color(0.35f, 0.80f, 0.40f) : new Color(0.95f, 0.72f, 0.22f);
        return true;
    }
}
