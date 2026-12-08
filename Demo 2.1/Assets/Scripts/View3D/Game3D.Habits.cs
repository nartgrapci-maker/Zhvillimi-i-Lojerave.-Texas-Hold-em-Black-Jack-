using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// A little ritual at the table: a glass of tea and a cigarette. Two buttons next to the log. Your own player does it with
/// its own arms, in first person and from above: the hand takes the glass from its saucer (or the cigarette from the
/// ashtray), brings it to the mouth and puts it back. The tea goes down, the cigarette burns down. The bots and the people at the other tables do it too, now and then.
/// </summary>
public partial class Game3D
{
    enum Habit { None, Tea, Cig, Pour }

    // table props (always there) and the props that sit in front of the camera
    static readonly Vector3 TeaSpot = new Vector3(0.57f, TableTop + 0.001f, -1.21f);
    static readonly Vector3 AshSpot = new Vector3(-0.57f, TableTop + 0.001f, -1.21f);
    // the cigarette lies on the rim of the ashtray: its filter end, and the way it points
    static readonly Vector3 CigRest = AshSpot + new Vector3(0.036f, 0.036f, -0.110f);
    static readonly Vector3 CigRestAxis = new Vector3(-0.28f, 0.10f, 1f).normalized;
    GameObject _tableTea;
    Transform _tableTeaLiquid, _ashPile;
    CigaretteView _ashCig;
    readonly List<GameObject> _butts = new List<GameObject>();

    Habit _habit;
    float _habitT, _nextWisp;
    bool _habitMark;
    float _teaLevel = 1f;                // how full the glass is (0..1); one sip is 0.2
    int _cigDrags;                       // drags left in the cigarette that is lit (0 = none lit)
    float _cigBurn, _cigAsh;             // how far it has burned (0..1) and how much ash hangs on it
    int _cigsSmoked;

    const float PourTime = 1.3f;
    /// <summary>A refill, or a new cigarette. The first glass and the first cigarette are on the house.</summary>
    const int HabitPrice = 5;
    bool _firstCig = true;

    bool NeedsRefill { get { return _teaLevel < 0.15f; } }
    bool NeedsNewCig { get { return _cigDrags <= 0; } }

    /// <summary>Only where there is money to play for; the lessons have scripted stacks, so there it is free.</summary>
    bool HabitsCost
    {
        get { return ((_mode == Mode.FreePlay || _mode == Mode.Tournament) && _fp != null) || (_mode == Mode.BjFree && _bt != null); }
    }

    /// <summary>Pays for a refill or a cigarette. False (and a line in the log) when there are not enough lekë.</summary>
    bool PayHabit(string what, Vector3 to)
    {
        if (!HabitsCost) return true;
        bool ok;
        Vector3 from;
        if (_mode == Mode.BjFree)
        {
            from = new Vector3(-0.78f, TableTop + 0.05f, -0.72f);
            ok = _bt.Pay(HabitPrice);
        }
        else
        {
            from = StackPos(0) + Vector3.up * 0.05f;
            // after a showdown the chips that were won are still on their way: they cannot be spent yet
            bool arriving = _hand != null && _hand.IsComplete && !_tableSettled && _hand.Seats[0].IsHuman && DisplayStack(0) <= HabitPrice;
            ok = !arriving && _fp.HumanPay(HabitPrice);
        }
        if (!ok)
        {
            AddLog("S'ke lekë të mjaftueshme për " + what + " (" + HabitPrice + " " + Sq.Currency + ").");
            Play(Sfx.Click, 0.6f);
            RefreshHud();
            return false;
        }
        AddLog(what + ": -" + HabitPrice + " " + Sq.Currency);
        Play(Sfx.Chip, 0.6f);
        if (_mode == Mode.BjFree) BfRefreshChips();
        else { RefreshChips(); UpdateAvatars(); }
        if (_tableRoot != null)
        {
            GameObject chip = ChipPile.Build(_tableRoot.transform, HabitPrice, from, false);
            chip.GetComponent<Tweener>().Go(to, Quaternion.identity, 0.55f, 0f, 0.22f);
            Destroy(chip, 0.9f);
        }
        return true;
    }

    // ------------------------------------------------------------------------------------------
    // building
    // ------------------------------------------------------------------------------------------

    /// <summary>A glass of tea, origin at the point where a hand holds it: the Turkish glass, or (without the model) a glass in a brass holder.</summary>
    static GameObject BuildTeaGlass(Transform parent, Vector3 localPos, out Transform liquid)
    {
        GameObject model = PropModels.TeaGlass(parent, localPos, out liquid);
        if (model != null) return model;
        const float scale = 1.2f;
        var g = new GameObject("TeaGlass");
        g.transform.SetParent(parent, false);
        g.transform.localPosition = localPos + Vector3.down * PropModels.GlassFoot;
        g.transform.localScale = Vector3.one * scale;
        Material amber = Mats.Lit(new Color(0.72f, 0.32f, 0.07f), 0.8f);
        Material glass = Mats.Lit(new Color(0.88f, 0.94f, 0.96f), 0.9f);
        Material brass = Mats.Lit(new Color(0.82f, 0.64f, 0.24f), 0.7f, 0.6f);
        Prim.Make(PrimitiveType.Cylinder, g.transform, new Vector3(0f, 0.05f, 0.0f), new Vector3(0.066f, 0.045f, 0.066f), glass, "Glass");
        GameObject l = Prim.Make(PrimitiveType.Cylinder, g.transform, new Vector3(0f, 0.045f, 0f), new Vector3(0.058f, 0.04f, 0.058f), amber, "Tea");
        liquid = l.transform;
        Prim.Make(PrimitiveType.Cylinder, g.transform, new Vector3(0f, 0.024f, 0f), new Vector3(0.076f, 0.022f, 0.076f), brass, "Holder");
        Prim.Make(PrimitiveType.Cylinder, g.transform, new Vector3(0f, 0.099f, 0f), new Vector3(0.072f, 0.004f, 0.072f), brass, "HolderRim");
        for (int i = 0; i < 4; i++)
        {
            float a = i * 90f * Mathf.Deg2Rad;
            Prim.Make(PrimitiveType.Cube, g.transform, new Vector3(Mathf.Cos(a) * 0.036f, 0.07f, Mathf.Sin(a) * 0.036f), new Vector3(0.005f, 0.06f, 0.005f), brass, "Bar");
        }
        Prim.Make(PrimitiveType.Cube, g.transform, new Vector3(0.062f, 0.055f, 0f), new Vector3(0.022f, 0.006f, 0.012f), brass, "HandleTop");
        Prim.Make(PrimitiveType.Cube, g.transform, new Vector3(0.072f, 0.04f, 0f), new Vector3(0.006f, 0.04f, 0.012f), brass, "Handle");
        SetLiquid(liquid, 1f);
        return g;
    }

    static void SetLiquid(Transform liquid, float level)
    {
        if (liquid == null) return;
        if (PropModels.IsModelTea(liquid)) { PropModels.SetTea(liquid, level); return; }
        float h = 0.078f * Mathf.Max(0.02f, level);
        liquid.localScale = new Vector3(0.058f, h * 0.5f, 0.058f);
        liquid.localPosition = new Vector3(0f, 0.012f + h * 0.5f, 0f);
        liquid.gameObject.SetActive(level > 0.04f);
    }

    static void NoShadows(GameObject go)
    {
        foreach (Renderer r in go.GetComponentsInChildren<Renderer>())
        {
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
        }
    }

    /// <summary>The glass of tea and the ashtray on the table in front of the player.</summary>
    void BuildHabitProps(Transform w)
    {
        PropModels.Saucer(w, TeaSpot);
        _tableTea = BuildTeaGlass(w, GlassHold, out _tableTeaLiquid);

        // the ashtray: a dark glazed dish with a notch for the cigarette
        Material glaze = Mats.Lit(new Color(0.16f, 0.14f, 0.16f), 0.6f);
        Material inner = Mats.Lit(new Color(0.07f, 0.06f, 0.07f), 0.5f);
        var ash = new GameObject("Ashtray");
        ash.transform.SetParent(w, false);
        ash.transform.localPosition = AshSpot;
        ash.transform.localScale = new Vector3(0.75f, 1f, 0.75f);
        Prim.Make(PrimitiveType.Cylinder, ash.transform, new Vector3(0f, 0.014f, 0f), new Vector3(0.24f, 0.014f, 0.24f), glaze, "Dish");
        Prim.Make(PrimitiveType.Cylinder, ash.transform, new Vector3(0f, 0.0285f, 0f), new Vector3(0.20f, 0.002f, 0.20f), inner, "Hollow");
        for (int i = 0; i < 6; i++)
        {
            GameObject b = Prim.Make(PrimitiveType.Cylinder, ash.transform, new Vector3(-0.05f + (i % 3) * 0.045f, 0.036f, -0.03f + (i / 3) * 0.07f), new Vector3(0.012f, 0.014f, 0.012f), Mats.Lit(new Color(0.85f, 0.8f, 0.7f), 0.2f), "Butt");
            b.transform.localRotation = Quaternion.Euler(80f, i * 50f, 0f);
            b.SetActive(false);
            _butts.Add(b);
        }
        _ashPile = Prim.Make(PrimitiveType.Sphere, ash.transform, new Vector3(-0.005f, 0.030f, 0.005f), Vector3.one * 0.001f, Mats.Lit(new Color(0.50f, 0.49f, 0.47f), 0.05f), "AshPile").transform;
        // the lit cigarette resting on the rim
        _ashCig = CigaretteView.Create(w, "RestingCigarette");
        _ashCig.transform.localPosition = CigRest;
        _ashCig.transform.localRotation = Quaternion.FromToRotation(Vector3.up, CigRestAxis);
        _ashCig.gameObject.SetActive(false);
        NoShadows(_tableTea);
        NoShadows(ash);
    }

    /// <summary>The point of the standing glass that a hand takes.</summary>
    static Vector3 GlassHold { get { return TeaSpot + new Vector3(0f, 0.0045f + PropModels.GlassFoot, 0f); } }

    // ------------------------------------------------------------------------------------------
    // the buttons
    // ------------------------------------------------------------------------------------------

    void OnTea()
    {
        if (_habit != Habit.None) return;
        StartHabit(NeedsRefill ? Habit.Pour : Habit.Tea);
    }

    void OnCig()
    {
        if (_habit != Habit.None) return;
        StartHabit(Habit.Cig);
    }

    AvatarView Me { get { return _avatars.Count > 0 ? _avatars[0] : null; } }

    void StartHabit(Habit h)
    {
        AvatarView me = Me;
        if (me == null || me.Busy) return;
        if (h == Habit.Pour && !PayHabit("çaj i ri", TeaSpot + new Vector3(0f, 0.02f, 0.14f))) return;
        if (h == Habit.Cig && NeedsNewCig)
        {
            if (!_firstCig && !PayHabit("cigare e re", AshSpot + new Vector3(0f, 0.03f, 0.16f))) return;
            _firstCig = false;
        }
        _habitT = 0f;
        _habitMark = false;
        me.SetTableProps(GlassHold, CigRest + CigRestAxis * CigaretteView.Grip, CigRestAxis);
        if (h == Habit.Pour) Play(Sfx.Chip, 0.4f);
        if (h == Habit.Tea) { me.SetTea(_teaLevel); me.Sip(); }
        if (h == Habit.Cig)
        {
            if (_cigDrags <= 0) { _cigDrags = 4; _cigBurn = _cigAsh = 0f; Play(Sfx.Flick, 0.8f); }
            me.Cigarette(_cigBurn, _cigAsh);
        }
        _habit = h;
        RefreshHud();
    }

    /// <summary>Texts of the two buttons.</summary>
    void RefreshHabitButtons()
    {
        if (_bTea == null) return;
        string price = HabitsCost ? " (" + HabitPrice + ")" : "";
        _bTea.T.text = NeedsRefill ? "Mbushe" + price : Sq.Tea;
        _bCig.T.text = !NeedsNewCig ? "Thith" : _firstCig ? "Cigare" : "Cigare" + price;
        _bTea.T.text = _bTea.T.text.ToUpperInvariant();
        _bCig.T.text = _bCig.T.text.ToUpperInvariant();
        _bTea.B.interactable = _habit == Habit.None;
        _bCig.B.interactable = _habit == Habit.None;
    }

    void SetTeaLevels()
    {
        SetLiquid(_tableTeaLiquid, _teaLevel);
        AvatarView me = Me;
        if (me == null) return;
        me.SetTableProps(GlassHold, CigRest + CigRestAxis * CigaretteView.Grip, CigRestAxis);
        if (!me.Busy) me.SetTea(_teaLevel);
    }

    void ResetHabits()
    {
        if (_habit == Habit.Pour) { _teaLevel = 1f; SetTeaLevels(); }        // it was paid for
        _habit = Habit.None;
        if (Me != null) Me.StopAct();
        if (_tableTea != null) _tableTea.SetActive(true);
        RefreshHabitButtons();
    }

    // ------------------------------------------------------------------------------------------
    // the ritual, once a frame (after the arms have moved)
    // ------------------------------------------------------------------------------------------

    void UpdateHabits()
    {
        if (_mode == Mode.Menu) { if (_habit != Habit.None) ResetHabits(); return; }
        AvatarView me = Me;

        // a lit cigarette waits on the ashtray between drags and smoulders
        bool inHand = _habit == Habit.Cig && me != null && me.HoldsCigarette;
        bool resting = _cigDrags > 0 && !inHand;
        if (_ashCig != null)
        {
            if (_ashCig.gameObject.activeSelf != resting) _ashCig.gameObject.SetActive(resting);
            if (resting)
            {
                _ashCig.Set(_cigBurn, _cigAsh);
                _ashCig.Glow(0.2f + 0.15f * Mathf.Sin(Time.time * 3f));
                if (Time.time >= _nextWisp)
                {
                    _nextWisp = Time.time + 0.6f;
                    Smoke.Puff(_ashCig.Tip, new Vector3(0f, 0.10f, 0f), 0.02f, 2.4f, 0.8f);
                }
            }
        }
        for (int i = 0; i < _butts.Count; i++) _butts[i].SetActive(i < _cigsSmoked);
        if (_ashPile != null)
        {
            float pile = Mathf.Min(1f, (_cigsSmoked + (_cigDrags > 0 ? _cigBurn : 0f)) * 0.3f);
            _ashPile.localScale = new Vector3(0.07f * pile + 0.001f, 0.018f * pile + 0.0005f, 0.07f * pile + 0.001f);
        }
        if (_habit == Habit.None) return;

        _habitT += Time.deltaTime;
        if (_habit == Habit.Pour)
        {
            _teaLevel = Mathf.SmoothStep(0f, 1f, _habitT / PourTime);
            SetTeaLevels();
            if (_habitT >= PourTime) { _teaLevel = 1f; SetTeaLevels(); EndHabit(); }
            return;
        }
        if (me == null || !me.Busy) { EndHabit(); return; }

        if (_habit == Habit.Tea)
        {
            if (_tableTea.activeSelf == me.HoldsGlass) _tableTea.SetActive(!me.HoldsGlass);
            if (!_habitMark && me.Tea < _teaLevel - 0.04f) { _habitMark = true; Play(Sfx.Sip, 0.8f); }
            SetLiquid(_tableTeaLiquid, me.Tea);
            return;
        }

        if (me.HoldsCigarette) { _cigBurn = me.CigBurn; _cigAsh = me.CigAsh; }      // it goes back to the ashtray as it is
        if (!_habitMark && me.Exhaled)
        {
            // breathe the smoke out: a cloud that drifts across the view
            _habitMark = true;
            if (FirstPersonNow)
            {
                Transform cam = _cam.transform;
                Vector3 fwd = cam.forward;
                fwd.y = 0f;
                fwd = fwd.magnitude < 0.1f ? Vector3.forward : fwd.normalized;
                for (int i = 0; i < 6; i++)
                    Smoke.Puff(cam.position + fwd * (0.45f + i * 0.07f) - cam.up * 0.14f, fwd * (0.30f + i * 0.05f) + new Vector3((i - 2.5f) * 0.03f, 0.08f, 0f), 0.07f + i * 0.02f, 3.0f, 0.88f);
            }
        }
    }

    void EndHabit()
    {
        AvatarView me = Me;
        if (_habit == Habit.Tea && me != null) _teaLevel = me.Tea < 0.03f ? 0f : me.Tea;
        if (_habit == Habit.Cig)
        {
            _cigDrags--;
            if (_cigDrags <= 0) { _cigsSmoked = Mathf.Min(6, _cigsSmoked + 1); _cigBurn = 0f; }
        }
        _habit = Habit.None;
        if (_tableTea != null) _tableTea.SetActive(true);
        SetTeaLevels();
        RefreshHud();
    }
}
