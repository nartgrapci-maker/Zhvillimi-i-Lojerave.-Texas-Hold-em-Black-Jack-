using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// A stylised seated player built from primitives, dressed in traditional Albanian clothes only:
/// the white felt cap (plis, round in the north, conical in the south), the white shirt with wide sleeves, the
/// embroidered vest (xhamadan / jelek) with gold braid (gajtan), the wide red belt (brez), the white wool trousers (tirq)
/// or the pleated kilt (fustanella) with leather sandals (opinga, with red pompoms), and for the women the white lace
/// headscarf (shami), the red embroidered bodice, the coin necklace (gjerdan), the bell skirt (xhubleta) with an apron
/// and plaits. Every player holds a glass of tea (çaj rusi) and some of them smoke. Each avatar has a name label,
/// a stack label and a speech bubble.
/// </summary>
public class AvatarView : MonoBehaviour
{
    public enum Mood { Idle, Thinking, Win, Lose, Folded, Out }
    enum Act { None, Sip, Smoke }

    public static Transform CameraT;

    static readonly Color[] Skin =
    {
        new Color(0.96f, 0.80f, 0.66f), new Color(0.88f, 0.67f, 0.50f), new Color(0.78f, 0.56f, 0.40f), new Color(0.92f, 0.74f, 0.60f)
    };
    static readonly Color[] Hair =
    {
        new Color(0.22f, 0.13f, 0.07f), new Color(0.07f, 0.07f, 0.09f), new Color(0.38f, 0.24f, 0.11f), new Color(0.62f, 0.62f, 0.64f)
    };
    static readonly Color[] Iris =
    {
        new Color(0.30f, 0.17f, 0.08f), new Color(0.22f, 0.36f, 0.56f), new Color(0.28f, 0.38f, 0.28f), new Color(0.12f, 0.08f, 0.06f)
    };

    public Mood CurrentMood { get; private set; }
    public bool TurnOn { get; private set; }
    public bool AutoLife;                         // bots and the people at the other tables sip tea and smoke now and then
    public bool Smoker { get; private set; }
    public bool Busy { get { return _act != Act.None; } }

    Transform _rig, _label, _mouth;
    TextMesh _name, _info, _bubble;
    GameObject _ring;
    float _seed, _bubbleUntil;
    bool _ambient;
    Renderer _visR;            // the biggest part of an ambient person: when it is off screen, the person stops animating

    // arms: shoulder and elbow pivots (0 = left, 1 = right); the right hand holds a glass of tea, the left one a cigarette
    readonly Transform[] _shoulder = new Transform[2];
    readonly Transform[] _elbow = new Transform[2];
    Transform _glassPivot, _liquid, _cigPivot;
    CigaretteView _cig;
    float _tea = 1f;
    Act _act;
    float _actT, _actLen, _nextAuto, _nextPuff;
    bool _exhaled;

    // ---- head and eyes (hand-built models only) ------------------------------------------------------------
    /// <summary>The heads round the main table (0 = you) and whose turn it is (-1 = nobody): set every frame by Game3D.</summary>
    public static readonly List<Vector3> People = new List<Vector3>();
    public static int ActivePerson = -1;
    /// <summary>Screenshots only: everybody looks at FocusPoint.</summary>
    public static bool StareAtFocus;
    public static Vector3 FocusPoint = new Vector3(0f, 1.0f, 0f);
    int _gazeAt = -1;                // a person, or -1 = own cards, -2 = the middle of the table
    float _nextGaze;

    /// <summary>A player looks mostly at the cards and the table, sometimes at another player, and only now and then at you.</summary>
    Vector3 Gaze()
    {
        if (StareAtFocus) return FocusPoint;
        if (Time.time >= _nextGaze)
        {
            float r = Random.value;
            _nextGaze = Time.time + Random.Range(2.2f, 5.0f);
            if (r < 0.40f) _gazeAt = -1;
            else if (r < 0.68f) _gazeAt = -2;
            else if (r < 0.92f)
            {
                // another player, not you and not itself
                _gazeAt = -2;
                int start = Random.Range(0, 8);
                for (int k = 0; k < People.Count; k++)
                {
                    int i = (start + k) % People.Count;
                    Vector3 to = People[i] - transform.position;
                    to.y = 0f;
                    if (i > 0 && to.magnitude > 0.8f) { _gazeAt = i; break; }
                }
            }
            else
            {
                _gazeAt = ActivePerson >= 0 ? ActivePerson : -2;
                _nextGaze = Time.time + Random.Range(0.9f, 1.8f);             // a glance, not a stare
            }
        }
        if (_gazeAt >= 0 && _gazeAt < People.Count) return People[_gazeAt];
        if (_gazeAt == -2) return new Vector3(0f, 0.95f, 0.15f);
        return transform.TransformPoint(0f, 0.95f, 0.96f);
    }
    Transform _head, _eyes;
    Renderer _lowerR;
    static readonly Vector3 Hip = new Vector3(0f, 0.62f, -0.02f);      // the upper body leans about this point
    Vector3 _headLocal;
    float _nextBlink, _blinkT = 1f, _moodSince, _nextGlance;
    Vector2 _glance;                 // yaw, pitch of an ambient player's wandering look

    // resting arm pose (degrees, 0 = hanging down) and the inward turn of the arms; the hand-built models
    // sit lower and closer, with the elbows bent so the forearms rest on the table
    float _restUpper = -65f, _restFore = -65f, _armYaw = 4f;

    static Vector3 P(float x, float y, float z) { return new Vector3(x, y - 0.5f, z); }

    // ---- hand-built models (Resources/Characters, made in Blender with Art/Characters/charkit.py) ------
    static readonly Dictionary<string, GameObject> _models = new Dictionary<string, GameObject>();

    static string ModelFor(bool female, int look)
    {
        if (female) return "Woman";
        switch (look)
        {
            case 1: return "Qeleshe_Man";
            case 2: return "Young_Man";
            case 3: return "Elder";
            default: return "Plis_Man";
        }
    }

    /// <summary>The model for this kind of player, or null (the avatar is then built from primitives).</summary>
    static GameObject LoadModel(string name)
    {
        GameObject g;
        if (!_models.TryGetValue(name, out g))
        {
            g = Resources.Load<GameObject>("Characters/" + name);
            _models[name] = g;
        }
        return g;
    }

    static void Attach(Transform part, Transform parent, Vector3 localPos, float scale)
    {
        if (part == null || parent == null) return;
        part.SetParent(parent, false);
        part.localPosition = localPos;
        part.localRotation = Quaternion.identity;
        part.localScale = Vector3.one * scale;
    }

    /// <summary>Puts the model's body on the rig and its arm pieces on the shoulder and elbow pivots, with this player's colours.</summary>
    void AttachModel(GameObject prefab, Dictionary<string, Material> palette)
    {
        GameObject inst = Instantiate(prefab);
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
                if (palette.TryGetValue(n, out m)) mats[i] = m;
            }
            r.sharedMaterials = mats;
        }
        Transform lower = inst.transform.Find("Lower");        // legs, shoes, skirt: they stay on the chair
        if (lower != null)
        {
            Attach(lower, transform, Vector3.zero, 1f);
            _lowerR = lower.GetComponent<Renderer>();
        }
        Transform body = inst.transform.Find("Body");
        Transform head = inst.transform.Find("Head"), eyes = inst.transform.Find("Eyes");
        // where the neck and the eyes are, in the model's own space (the prefab stands at the origin)
        Vector3 neckAt = head != null ? head.position : Vector3.zero;
        Vector3 eyesAt = eyes != null ? eyes.position : neckAt;
        // the meshes are in metres; guard against an importer that left them in centimetres
        float scale = 1f;
        MeshFilter mf = body != null ? body.GetComponent<MeshFilter>() : null;
        if (mf != null && mf.sharedMesh != null)
        {
            Vector3 size = mf.sharedMesh.bounds.size;
            if (size.y > 20f) scale = 0.01f;
            if (size.z > size.y * 1.2f) Debug.LogWarning("Character model '" + prefab.name + "' looks rotated: check the FBX axis settings.");
        }
        Attach(body, _rig, new Vector3(0f, -0.5f, 0f), scale);
        if (head != null)
        {
            // the head turns at the neck; the eyes ride on it and close for a blink
            Attach(head, _rig, neckAt * scale + new Vector3(0f, -0.5f, 0f), scale);
            _head = head;
            _headLocal = head.localPosition;
            if (eyes != null)
            {
                eyes.SetParent(head, false);
                eyes.localPosition = eyesAt - neckAt;
                eyes.localRotation = Quaternion.identity;
                eyes.localScale = Vector3.one;
                _eyes = eyes;
            }
            Transform braids = inst.transform.Find("Braids");
            if (braids != null)
            {
                Attach(braids, _rig, new Vector3(0f, -0.5f, 0f), scale);
                braids.gameObject.AddComponent<Braids>().Follow(head, neckAt);
            }
        }
        Attach(inst.transform.Find("UpperArm_L"), _shoulder[0], Vector3.zero, scale);
        Attach(inst.transform.Find("UpperArm_R"), _shoulder[1], Vector3.zero, scale);
        Attach(inst.transform.Find("Forearm_L"), _elbow[0], Vector3.zero, scale);
        Attach(inst.transform.Find("Forearm_R"), _elbow[1], Vector3.zero, scale);
        if (Application.isPlaying) Destroy(inst); else DestroyImmediate(inst);
    }

    static GameObject Mk(Transform parent, PrimitiveType t, float x, float y, float z, float sx, float sy, float sz, Material m, string name)
    {
        return Prim.Make(t, parent, P(x, y, z), new Vector3(sx, sy, sz), m, name);
    }

    static GameObject Rot(GameObject g, float x, float y, float z) { g.transform.localRotation = Quaternion.Euler(x, y, z); return g; }

    public static AvatarView Create(Transform parent, Vector3 floorPos, float yaw, string displayName, int style)
    {
        var root = new GameObject("Avatar " + displayName);
        root.transform.SetParent(parent, false);
        root.transform.position = floorPos;
        root.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
        AvatarView av = root.AddComponent<AvatarView>();
        av._seed = style * 1.7f + displayName.Length * 0.37f;
        bool female = Sq.IsFemale(displayName);
        int look = style % 4;
        av.Smoker = !female && (style % 3 != 1);

        Color skin = Skin[(style + (female ? 1 : 0)) % Skin.Length];
        Color hair = female ? Hair[(style + 1) % 3] : Hair[look == 3 ? 3 : (style + 1) % 3];
        Material skinM = Mats.Lit(skin, 0.3f), hairM = Mats.Lit(hair, 0.2f);
        Material noseM = Mats.Lit(Color.Lerp(skin, new Color(0.75f, 0.38f, 0.32f), 0.18f), 0.3f);
        Material lipM = Mats.Lit(Color.Lerp(skin, new Color(0.7f, 0.2f, 0.2f), 0.45f), 0.3f);
        Material shirtM = Mats.Lit(Theme.Cream, 0.3f), vestM = Mats.Lit(Theme.Black, 0.25f);
        Material redM = Mats.Lit(Theme.Red, 0.35f), goldM = Mats.Lit(Theme.Gold, 0.5f, 0.3f), deepRed = Mats.Lit(Theme.DeepRed, 0.3f);
        Material white = Mats.Lit(Color.white, 0.5f), dark = Mats.Lit(new Color(0.05f, 0.05f, 0.07f), 0.2f);
        Material felt = Mats.Lit(new Color(0.96f, 0.95f, 0.92f), 0.05f);
        Material wool = Mats.Lit(new Color(0.94f, 0.92f, 0.88f), 0.05f);
        Material leather = Mats.Lit(new Color(0.34f, 0.20f, 0.12f), 0.25f);
        Material iris = Mats.Lit(Iris[(style / 2 + look) % Iris.Length], 0.5f);

        // a hand-built model if there is one for this kind of player, otherwise the primitives below
        GameObject prefab = LoadModel(ModelFor(female, look));
        bool model = prefab != null;
        if (model) { av._restUpper = -40f; av._restFore = -95f; av._armYaw = 14f; }

        // the chair (or the old stool) and the turn ring stay still
        var chairPalette = new Dictionary<string, Material>
        {
            { "Wood", Mats.Lit(new Color(0.30f, 0.17f, 0.09f), 0.35f) }, { "Gold", goldM },
            { "Cushion", Mats.Lit(female ? new Color(0.46f, 0.10f, 0.14f) : new Color(0.58f, 0.08f, 0.09f), 0.1f) },
        };
        if (PropModels.Spawn("Chair", root.transform, Vector3.zero, Quaternion.identity, Vector3.one, chairPalette) == null)
            Prim.Make(PrimitiveType.Cylinder, root.transform, new Vector3(0f, 0.25f, 0f), new Vector3(0.65f, 0.25f, 0.65f), Mats.Lit(new Color(0.25f, 0.16f, 0.10f), 0.3f), "Stool");
        av._ring = Prim.Make(PrimitiveType.Cylinder, root.transform, new Vector3(0f, 0.012f, 0f), new Vector3(1.5f, 0.01f, 1.5f), Mats.Unlit(new Color(0.9f, 0.7f, 0.2f, 0.6f)), "TurnRing");
        av._ring.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        av._ring.SetActive(false);

        // the rig is what sways and leans; its origin is the seat
        var rigGo = new GameObject("Rig");
        rigGo.transform.SetParent(root.transform, false);
        rigGo.transform.localPosition = new Vector3(0f, 0.5f, 0f);
        av._rig = rigGo.transform;
        Transform rig = av._rig;

        // ---- legs and the lower garment -------------------------------------------------------------
        bool kilt = !female && look == 1;
        Material vest = female ? redM : (look == 2 ? Mats.Lit(new Color(0.42f, 0.07f, 0.10f), 0.25f) : vestM);
        if (!model)
        {
        if (female)
        {
            // xhubleta: a black bell skirt of wool with a red-and-black striped apron (përparëse)
            Prim.Cone(rig, P(0f, 0.43f, 0.02f), new Vector3(1.15f, 0.30f, 1.15f), Mats.Lit(new Color(0.07f, 0.06f, 0.08f), 0.1f), "Xhubleta");
            Mk(rig, PrimitiveType.Cube, 0f, 0.44f, 0.47f, 0.34f, 0.56f, 0.03f, redM, "Apron");
            for (int i = -1; i <= 1; i++) Mk(rig, PrimitiveType.Cube, i * 0.10f, 0.44f, 0.485f, 0.025f, 0.56f, 0.012f, dark, "ApronStripe");
            Mk(rig, PrimitiveType.Cube, 0f, 0.17f, 0.47f, 0.36f, 0.04f, 0.035f, goldM, "ApronHem");
        }
        else if (kilt)
        {
            // fustanella: the white pleated kilt of the south, with white stockings
            Prim.Cone(rig, P(0f, 0.46f, 0.02f), new Vector3(0.95f, 0.27f, 0.95f), wool, "Fustanella");
            for (int i = -3; i <= 3; i++)
            {
                float a = i * 0.42f;
                Mk(rig, PrimitiveType.Cube, Mathf.Sin(a) * 0.40f, 0.44f, 0.02f + Mathf.Cos(a) * 0.40f, 0.012f, 0.50f, 0.03f, Mats.Lit(new Color(0.82f, 0.80f, 0.76f), 0.05f), "Pleat").transform.localRotation = Quaternion.Euler(-22f, a * Mathf.Rad2Deg, 0f);
            }
            Mk(rig, PrimitiveType.Cylinder, 0f, 0.70f, 0.02f, 0.80f, 0.03f, 0.56f, deepRed, "KiltBelt");
        }

        for (int side = -1; side <= 1; side += 2)
        {
            if (!female)
            {
                if (!kilt)
                {
                    // white wool trousers (tirq) with black braid
                    Rot(Mk(rig, PrimitiveType.Capsule, side * 0.15f, 0.64f, 0.19f, 0.20f, 0.25f, 0.20f, wool, "Thigh"), 90f, 0f, 0f);
                    Mk(rig, PrimitiveType.Cube, side * 0.15f, 0.745f, 0.19f, 0.035f, 0.012f, 0.46f, dark, "Braid");
                }
                Material shin = kilt ? wool : wool;
                Mk(rig, PrimitiveType.Capsule, side * 0.15f, 0.30f, 0.40f, 0.15f, 0.31f, 0.15f, shin, "Shin");
                if (!kilt) Mk(rig, PrimitiveType.Cube, side * 0.15f, 0.30f, 0.475f, 0.03f, 0.50f, 0.012f, dark, "ShinBraid");
                else Rot(Mk(rig, PrimitiveType.Capsule, side * 0.15f, 0.64f, 0.19f, 0.17f, 0.25f, 0.17f, wool, "Thigh"), 90f, 0f, 0f);
            }
            // leather sandals (opinga), curled up at the toe, with a red pompom (tufa) on the kilt wearers
            Mk(rig, PrimitiveType.Sphere, side * 0.15f, 0.06f, 0.47f, 0.15f, 0.09f, 0.30f, leather, "Opinga");
            Mk(rig, PrimitiveType.Sphere, side * 0.15f, 0.10f, 0.60f, 0.07f, 0.07f, 0.07f, leather, "OpingaToe");
            if (kilt) Mk(rig, PrimitiveType.Sphere, side * 0.15f, 0.12f, 0.64f, 0.07f, 0.07f, 0.07f, redM, "Tufa");
        }

        // ---- torso: white shirt, embroidered vest, belt ----------------------------------------------
        Mk(rig, PrimitiveType.Capsule, 0f, 0.95f, 0f, 0.64f, 0.45f, 0.44f, shirtM, "Torso");
        for (int side = -1; side <= 1; side += 2)
        {
            Mk(rig, PrimitiveType.Cube, side * 0.19f, 1.00f, 0.175f, 0.20f, 0.60f, 0.12f, vest, "Vest");
            Mk(rig, PrimitiveType.Cube, side * 0.095f, 1.00f, 0.238f, 0.018f, 0.58f, 0.02f, goldM, "VestTrim");
            Mk(rig, PrimitiveType.Cube, side * 0.30f, 1.00f, 0.19f, 0.018f, 0.55f, 0.04f, goldM, "VestTrim2");
            for (int k = 0; k < 3; k++) Mk(rig, PrimitiveType.Sphere, side * 0.17f, 0.88f + k * 0.14f, 0.25f, 0.035f, 0.035f, 0.03f, goldM, "VestButton");
            // gold embroidery (gajtan) in a curl on each side of the chest
            Rot(Mk(rig, PrimitiveType.Cube, side * 0.19f, 1.18f, 0.238f, 0.10f, 0.012f, 0.012f, goldM, "Gajtan"), 0f, 0f, side * 25f);
            Rot(Mk(rig, PrimitiveType.Cube, side * 0.19f, 1.10f, 0.238f, 0.10f, 0.012f, 0.012f, goldM, "Gajtan"), 0f, 0f, -side * 25f);
        }
        Mk(rig, PrimitiveType.Cylinder, 0f, 0.66f, 0f, 0.70f, 0.045f, 0.50f, female ? Mats.Lit(new Color(0.08f, 0.08f, 0.10f), 0.3f) : redM, "Brez");
        Mk(rig, PrimitiveType.Cylinder, 0f, 0.625f, 0f, 0.71f, 0.012f, 0.51f, goldM, "BrezTrim");

        // neck, collar, shoulders
        Mk(rig, PrimitiveType.Cylinder, 0f, 1.36f, 0.01f, 0.17f, 0.07f, 0.17f, skinM, "Neck");
        Mk(rig, PrimitiveType.Cylinder, 0f, 1.31f, 0.0f, 0.30f, 0.025f, 0.26f, shirtM, "Collar");
        }

        // ---- arms: wide white sleeves with a pivot at the shoulder and at the elbow -------------------
        for (int idx = 0; idx < 2; idx++)
        {
            float side = idx == 0 ? -1f : 1f;
            var sh = new GameObject("Shoulder" + idx);
            sh.transform.SetParent(rig, false);
            sh.transform.localPosition = model ? P(side * 0.29f, 1.24f, 0.02f) : P(side * 0.33f, 1.27f, 0.02f);
            sh.transform.localRotation = Quaternion.Euler(av._restUpper, 0f, 0f);
            av._shoulder[idx] = sh.transform;
            var el = new GameObject("Elbow" + idx);
            el.transform.SetParent(sh.transform, false);
            el.transform.localPosition = new Vector3(0f, -0.34f, 0f);
            av._elbow[idx] = el.transform;
            var hand = new GameObject("Hand" + idx);
            hand.transform.SetParent(el.transform, false);
            hand.transform.localPosition = new Vector3(0f, -0.38f, 0f);
            if (!model)
            {
                Prim.Make(PrimitiveType.Sphere, sh.transform, Vector3.zero, new Vector3(0.20f, 0.20f, 0.20f), shirtM, "ShoulderBall");
                Prim.Make(PrimitiveType.Capsule, sh.transform, new Vector3(0f, -0.17f, 0f), new Vector3(0.15f, 0.20f, 0.15f), shirtM, "UpperArm");
                Prim.Make(PrimitiveType.Sphere, el.transform, Vector3.zero, new Vector3(0.14f, 0.14f, 0.14f), shirtM, "ElbowBall");
                Prim.Make(PrimitiveType.Capsule, el.transform, new Vector3(0f, -0.18f, 0f), new Vector3(0.17f, 0.21f, 0.17f), shirtM, "Forearm");        // the wide sleeve
                Prim.Make(PrimitiveType.Cylinder, el.transform, new Vector3(0f, -0.335f, 0f), new Vector3(0.19f, 0.012f, 0.19f), female ? redM : goldM, "Cuff");
                Prim.Make(PrimitiveType.Sphere, hand.transform, Vector3.zero, new Vector3(0.13f, 0.14f, 0.13f), skinM, "Hand");
                Prim.Make(PrimitiveType.Sphere, hand.transform, new Vector3(side * 0.05f, 0.01f, 0.04f), new Vector3(0.06f, 0.09f, 0.06f), skinM, "Thumb");
            }

            if (idx == 1)
            {
                // the glass of tea, always in the right hand: a Turkish tea glass held at its waist (or, without the model,
                // a glass in a brass holder)
                var gp = new GameObject("TeaGlass");
                gp.transform.SetParent(hand.transform, false);
                av._glassPivot = gp.transform;
                Transform teaModel;
                if (PropModels.TeaGlass(gp.transform, Vector3.zero, out teaModel) != null)
                {
                    av._liquid = teaModel;
                    av.SetTea(1f);
                    continue;
                }
                Material amber = Mats.Lit(new Color(0.72f, 0.34f, 0.08f), 0.7f);
                Material glassRim = Mats.Lit(new Color(0.85f, 0.92f, 0.95f), 0.9f);
                Material brass = Mats.Lit(new Color(0.80f, 0.62f, 0.22f), 0.7f, 0.6f);
                Prim.Make(PrimitiveType.Cylinder, gp.transform, new Vector3(0f, 0.045f, 0f), new Vector3(0.064f, 0.045f, 0.064f), glassRim, "Glass");
                GameObject liquid = Prim.Make(PrimitiveType.Cylinder, gp.transform, new Vector3(0f, 0.04f, 0f), new Vector3(0.056f, 0.04f, 0.056f), amber, "Tea");
                av._liquid = liquid.transform;
                Prim.Make(PrimitiveType.Cylinder, gp.transform, new Vector3(0f, 0.03f, 0f), new Vector3(0.074f, 0.028f, 0.074f), brass, "Holder");
                Prim.Make(PrimitiveType.Cylinder, gp.transform, new Vector3(0f, 0.093f, 0f), new Vector3(0.070f, 0.004f, 0.070f), brass, "HolderRim");
                av.SetTea(1f);
            }
            else
            {
                // a cigarette, only seen while smoking
                av._cig = CigaretteView.Create(hand.transform, "Cigarette");
                av._cigPivot = av._cig.transform;
                av._cig.gameObject.SetActive(false);
            }
        }

        if (model)
        {
            var palette = new Dictionary<string, Material>
            {
                { "Skin", skinM }, { "Lip", lipM }, { "Hair", hairM },
                { "Pupil", Mats.Lit(new Color(0.03f, 0.03f, 0.04f), 0.9f) }, { "EyeWhite", Mats.Unlit(Color.white) },
                { "Shirt", shirtM }, { "Vest", vest }, { "Gold", goldM },
                { "Belt", female ? Mats.Lit(new Color(0.08f, 0.08f, 0.10f), 0.3f) : redM },
                { "Wool", wool }, { "Braid", dark }, { "Leather", leather },
                { "Felt", female && look % 2 == 1 ? Mats.Lit(new Color(0.96f, 0.88f, 0.70f), 0.05f) : felt },
                { "Skirt", Mats.Lit(new Color(0.07f, 0.06f, 0.08f), 0.1f) }, { "Apron", redM },
            };
            av.AttachModel(prefab, palette);
            // where the smoke is breathed out
            var mouthGo = new GameObject("Mouth");
            mouthGo.transform.SetParent(rig, false);
            mouthGo.transform.localPosition = P(0f, 1.50f, 0.17f);
            av._mouth = mouthGo.transform;
        }
        else
        {
        // ---- head -------------------------------------------------------------------------------------
        Mk(rig, PrimitiveType.Sphere, 0f, 1.62f, 0f, 0.50f, 0.54f, 0.50f, skinM, "Head");
        Mk(rig, PrimitiveType.Sphere, 0f, 1.50f, 0.07f, 0.34f, 0.26f, 0.34f, skinM, "Jaw");
        Mk(rig, PrimitiveType.Sphere, 0f, 1.58f, 0.245f, 0.075f, 0.10f, 0.10f, noseM, "Nose");
        for (int side = -1; side <= 1; side += 2)
        {
            float x = side * 0.105f;
            Mk(rig, PrimitiveType.Sphere, x, 1.665f, 0.205f, 0.125f, 0.115f, 0.07f, white, "Eye");
            Mk(rig, PrimitiveType.Sphere, x, 1.665f, 0.238f, 0.07f, 0.07f, 0.04f, iris, "Iris");
            Mk(rig, PrimitiveType.Sphere, x, 1.665f, 0.256f, 0.035f, 0.035f, 0.02f, dark, "Pupil");
            Mk(rig, PrimitiveType.Sphere, x + side * 0.018f, 1.68f, 0.262f, 0.014f, 0.014f, 0.01f, white, "Glint");
            Rot(Mk(rig, PrimitiveType.Cube, x, 1.74f, 0.21f, 0.125f, 0.024f, 0.03f, hairM, "Brow"), 0f, 0f, side * -9f);
            Mk(rig, PrimitiveType.Sphere, side * 0.25f, 1.62f, 0.0f, 0.05f, 0.10f, 0.05f, skinM, "Ear");
            Mk(rig, PrimitiveType.Sphere, side * 0.155f, 1.55f, 0.215f, 0.085f, 0.05f, 0.03f, Mats.Lit(Color.Lerp(skin, new Color(0.9f, 0.4f, 0.4f), 0.22f), 0.3f), "Cheek");
        }
        GameObject mouth = Mk(rig, PrimitiveType.Sphere, 0f, 1.485f, 0.237f, 0.105f, 0.030f, 0.035f, lipM, "Mouth");
        av._mouth = mouth.transform;

        // ---- hair and headwear ------------------------------------------------------------------------
        if (female)
        {
            // a white lace headscarf (shami) with a red border and a fringe, a coin necklace (gjerdan), earrings and two plaits
            Material shami = look % 2 == 0 ? felt : Mats.Lit(new Color(0.96f, 0.88f, 0.70f), 0.05f);
            Mk(rig, PrimitiveType.Sphere, 0f, 1.74f, -0.02f, 0.57f, 0.40f, 0.57f, shami, "Shami");
            Mk(rig, PrimitiveType.Capsule, 0f, 1.50f, -0.20f, 0.52f, 0.36f, 0.20f, shami, "ShamiDrape");
            Mk(rig, PrimitiveType.Cylinder, 0f, 1.755f, 0.01f, 0.575f, 0.012f, 0.575f, redM, "ShamiBorder");
            for (int k = -3; k <= 3; k++) Mk(rig, PrimitiveType.Sphere, k * 0.075f, 1.69f, 0.255f - Mathf.Abs(k) * 0.02f, 0.035f, 0.035f, 0.03f, goldM, "ShamiCoin");
            Mk(rig, PrimitiveType.Sphere, 0f, 1.735f, 0.15f, 0.40f, 0.10f, 0.30f, hairM, "Parting");
            for (int side = -1; side <= 1; side += 2)
            {
                Rot(Mk(rig, PrimitiveType.Capsule, side * 0.20f, 1.18f, 0.16f, 0.075f, 0.24f, 0.075f, hairM, "Plait"), 0f, 0f, side * 6f);
                Mk(rig, PrimitiveType.Sphere, side * 0.215f, 0.93f, 0.17f, 0.06f, 0.06f, 0.06f, redM, "PlaitTassel");
                Mk(rig, PrimitiveType.Sphere, side * 0.255f, 1.54f, 0.02f, 0.05f, 0.05f, 0.05f, goldM, "Earring");
            }
            Prim.Torus(rig, P(0f, 1.335f, 0.03f), 0.19f, 0.016f, goldM, "Necklace");
            for (int k = -2; k <= 2; k++) Mk(rig, PrimitiveType.Sphere, k * 0.065f, 1.265f - Mathf.Abs(k) * 0.012f, 0.205f, 0.055f, 0.055f, 0.025f, goldM, "Coin");
        }
        else
        {
            Mk(rig, PrimitiveType.Sphere, 0f, 1.76f, -0.02f, 0.53f, 0.28f, 0.53f, hairM, "Hair");
            for (int side = -1; side <= 1; side += 2) Mk(rig, PrimitiveType.Sphere, side * 0.235f, 1.60f, 0.06f, 0.05f, 0.12f, 0.09f, hairM, "Sideburn");
            // the moustache (mustaqe): two curled halves
            for (int side = -1; side <= 1; side += 2)
                Rot(Mk(rig, PrimitiveType.Capsule, side * 0.065f, 1.535f, 0.255f, 0.05f, 0.075f, 0.05f, hairM, "Moustache"), 0f, 0f, side * -82f);
            Mk(rig, PrimitiveType.Sphere, 0f, 1.548f, 0.248f, 0.07f, 0.03f, 0.03f, hairM, "MoustacheMid");
            if (look == 0 || look == 3)
            {
                // the round white felt cap of the north (plis)
                Mk(rig, PrimitiveType.Cylinder, 0f, 1.80f, 0f, 0.50f, 0.04f, 0.50f, felt, "PlisBase");
                Mk(rig, PrimitiveType.Sphere, 0f, 1.84f, 0f, 0.46f, 0.42f, 0.46f, felt, "Plis");
                Mk(rig, PrimitiveType.Cylinder, 0f, 1.805f, 0f, 0.515f, 0.012f, 0.515f, Mats.Lit(new Color(0.88f, 0.86f, 0.82f), 0.05f), "PlisBand");
            }
            else if (look == 1)
            {
                // the conical white cap of the south (qeleshe)
                Mk(rig, PrimitiveType.Cylinder, 0f, 1.79f, 0f, 0.50f, 0.03f, 0.50f, felt, "QeleshBase");
                Prim.Cone(rig, P(0f, 1.97f, 0f), new Vector3(0.47f, 0.17f, 0.47f), felt, "Qelesh");
            }
            // look 2: a young man with his head bare, dark hair and a dark red vest
        }
        }

        // billboard labels
        var labelGo = new GameObject("Label");
        labelGo.transform.SetParent(root.transform, false);
        labelGo.transform.localPosition = new Vector3(0f, av._labelY, 0f);
        av._label = labelGo.transform;
        av._name = Mats.Text(av._label, displayName, 0.20f, Color.white, new Vector3(0f, 0.20f, 0f));
        av._info = Mats.Text(av._label, "", 0.17f, new Color(1f, 0.85f, 0.4f), Vector3.zero);
        av._bubble = Mats.Text(av._label, "", 0.22f, new Color(1f, 0.93f, 0.7f), new Vector3(0f, 0.12f, 0f));
        Game3D.SetLabelLayer(labelGo);
        av._nextAuto = 4f + (av._seed * 3.1f) % 9f;
        av.InitArms();
        return av;
    }

    public void SetInfo(string text) { if (_info != null) _info.text = text; }
    public void SetTurn(bool on) { TurnOn = on; if (_ring != null) _ring.SetActive(on && !_firstPerson); }

    /// <summary>How high the name floats above the floor.</summary>
    public void SetLabelHeight(float y) { _labelY = y; }

    /// <summary>The panels of the HUD on the screen (0..1 in both directions): names stay clear of them. Set by Game3D.</summary>
    public static readonly List<Rect> Panels = new List<Rect>();
    float _labelY = 2.02f;
    Vector2 _labelShift;
    Camera _labelView;

    /// <summary>
    /// The name just above the head, facing the camera. If a panel of the HUD is in the way it moves down a little, or, when
    /// that is not enough, sideways out from under the panel. While the player says something, the words take its place.
    /// </summary>
    void PlaceLabel()
    {
        if (_labelView == null) _labelView = CameraT.GetComponent<Camera>();
        bool talking = _bubble.text.Length > 0;
        Show(_name, !talking);
        Show(_info, !talking);
        Show(_bubble, talking);

        Vector3 home = transform.TransformPoint(0f, _labelY, 0f);
        float dist = (CameraT.position - home).magnitude;
        float size = Mathf.Clamp(dist / 8f, 0.42f, 1.1f);
        _label.rotation = CameraT.rotation;
        _label.localScale = Vector3.one * size;

        var want = Vector2.zero;
        if (_labelView != null)
        {
            Vector3 vp = _labelView.WorldToViewportPoint(home);
            if (vp.z > 0.3f)
            {
                float perY = 2f * vp.z * Mathf.Tan(_labelView.fieldOfView * 0.5f * Mathf.Deg2Rad);        // metres per screen height
                float perX = perY * _labelView.aspect;
                Renderer widest = (talking ? _bubble : _info).GetComponent<Renderer>();
                float half = Mathf.Max(widest.bounds.extents.magnitude * 0.75f, talking ? 0f : _name.GetComponent<Renderer>().bounds.extents.magnitude * 0.75f) / perX;
                float top = vp.y + 0.34f * size / perY, bottom = vp.y - 0.10f * size / perY;
                float down = Mathf.Max(0f, top - 0.985f), side = 0f;
                foreach (Rect r in Panels)
                {
                    if (vp.x + half < r.xMin || vp.x - half > r.xMax || bottom > r.yMax) continue;
                    float d = top - (r.yMin - 0.006f);
                    if (d <= 0f) continue;
                    if (d * perY <= 0.30f) { down = Mathf.Max(down, d); continue; }
                    float right = r.xMax + half + 0.016f - vp.x, left = r.xMin - half - 0.016f - vp.x;      // out to the nearer side
                    if (vp.x < 0.5f) side = Mathf.Max(side, right); else side = Mathf.Min(side, left);
                }
                // a player who is in the picture keeps the whole name in the picture
                if (vp.x > -0.02f && vp.x < 1.02f) side = Mathf.Clamp(vp.x + side, half + 0.008f, 1f - half - 0.008f) - vp.x;
                want = new Vector2(side * perX, -down * perY);
            }
        }
        _labelShift = Vector2.Lerp(_labelShift, want, 1f - Mathf.Exp(-12f * Time.unscaledDeltaTime));
        _label.position = home + CameraT.right * _labelShift.x + CameraT.up * _labelShift.y;
    }

    static void Show(TextMesh t, bool on)
    {
        Renderer r = t.GetComponent<Renderer>();
        if (r.enabled != on) r.enabled = on;
    }

    bool _firstPerson;
    public bool FirstPerson { get { return _firstPerson; } }

    /// <summary>First person: the player's own body and labels are hidden (the camera is where the head would be).</summary>
    public void SetFirstPerson(bool on)
    {
        _firstPerson = on;
        // the body and the head are hidden; the arms stay, and are only there while they do something
        foreach (Renderer r in _bodyR) if (r != null) r.enabled = !on;
        _armsAtRest = false;
        ShowArms();
        if (_label != null) _label.gameObject.SetActive(!on);
        if (_ring != null) _ring.SetActive(TurnOn && !on);
    }

    /// <summary>A player at another table: no labels, no shadows, and a mood that changes now and then by itself.</summary>
    public void MakeAmbient()
    {
        _ambient = true;
        AutoLife = true;
        if (_label != null) _label.gameObject.SetActive(false);
        MeshKit.MakeLowPoly(gameObject);          // the other tables are never seen up close
        float biggest = -1f;
        foreach (Renderer r in GetComponentsInChildren<Renderer>())
        {
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            float s = r.bounds.size.sqrMagnitude;
            if (s > biggest && r.GetComponent<TextMesh>() == null) { biggest = s; _visR = r; }
        }
    }

    Mood AmbientMood(float t)
    {
        int phase = Mathf.FloorToInt(t / 3.2f);
        int h = (phase * 7919 + (int)(_seed * 97f)) & 63;
        if (h < 34) return Mood.Idle;
        if (h < 50) return Mood.Thinking;
        if (h < 56) return Mood.Win;
        if (h < 60) return Mood.Lose;
        return Mood.Folded;
    }

    public void SetMood(Mood m)
    {
        if (m != CurrentMood) _moodSince = Time.time;
        CurrentMood = m;
    }

    /// <summary>Blinks, and turns the head: toward whoever is playing, down at the cards on its own turn, with the mood.</summary>
    void UpdateHead(float t)
    {
        float dt = Time.deltaTime;
        if (_eyes != null)
        {
            if (Time.time >= _nextBlink)
            {
                _blinkT = 0f;
                float r = Mathf.Repeat(Mathf.Sin(t * 12.9898f + _seed * 78.233f) * 43758.5453f, 1f);
                _nextBlink = Time.time + 2.0f + r * 4.0f;
                if (r < 0.12f) _nextBlink = Time.time + 0.32f;          // now and then a double blink
            }
            _blinkT += dt;
            float u = _blinkT / 0.15f;
            float open = u < 1f ? 1f - 0.94f * Mathf.Sin(u * Mathf.PI) : 1f;
            _eyes.localScale = new Vector3(1f, open, 1f);
        }
        if (_head == null) return;

        float yaw = 0f, pitch = 4f, roll = 0f;
        if (_ambient)
        {
            if (Time.time >= _nextGlance)
            {
                float r = Mathf.Repeat(Mathf.Sin(t * 3.17f + _seed * 11.3f) * 9431.7f, 1f);
                _glance = new Vector2((r - 0.5f) * 60f, 2f + r * 10f);
                _nextGlance = Time.time + 2.5f + r * 4f;
            }
            yaw = _glance.x; pitch = _glance.y;
        }
        else if (TurnOn)
        {
            pitch = 16f;                                               // its own turn: looks down at its cards
            yaw = Mathf.Sin(t * 0.7f + _seed) * 6f;
        }
        else
        {
            Vector3 local = transform.InverseTransformPoint(Gaze()) - (_rig.localPosition + _headLocal);
            float flat = Mathf.Sqrt(local.x * local.x + local.z * local.z);
            yaw = Mathf.Clamp(Mathf.Atan2(local.x, local.z) * Mathf.Rad2Deg, -38f, 38f);
            pitch = Mathf.Clamp(-Mathf.Atan2(local.y, Mathf.Max(0.2f, flat)) * Mathf.Rad2Deg, -10f, 24f);
        }
        float since = Time.time - _moodSince;
        switch (CurrentMood)
        {
            case Mood.Thinking: pitch += 6f; roll = Mathf.Sin(t * 1.1f + _seed) * 7f; break;
            case Mood.Win: if (since < 1.6f) pitch += Mathf.Sin(since * 7f) * 7f; else pitch -= 6f; break;
            case Mood.Lose: if (since < 1.4f) yaw += Mathf.Sin(since * 8f) * 13f; else pitch += 14f; break;
            case Mood.Folded: pitch -= 4f; yaw *= 0.5f; break;
            case Mood.Out: pitch += 22f; roll = 6f; break;
        }
        // drinking and smoking: the face comes round to the front (the hand follows the mouth exactly, see Lips)
        float busy = 0f;
        if (_act == Act.Sip) busy = Ramp(_actT / _actLen, 0.10f, 0.26f) * (1f - Ramp(_actT / _actLen, 0.76f, 0.95f));
        else if (_act == Act.Smoke) busy = Ramp(_actT / _actLen, 0.10f, 0.24f) * (1f - Ramp(_actT / _actLen, 0.60f, 0.85f));
        if (busy > 0f)
        {
            yaw *= 1f - 0.85f * busy;
            roll *= 1f - busy;
            pitch = Mathf.Lerp(pitch, _act == Act.Sip ? -7f : 1f, busy);
        }
        yaw += Mathf.Sin(t * 0.37f + _seed) * 3f;
        pitch += Mathf.Sin(t * 0.53f + _seed * 2f) * 1.5f;
        _head.localRotation = Quaternion.Slerp(_head.localRotation, Quaternion.Euler(pitch, yaw, roll), 1f - Mathf.Exp(-3.2f * dt));
    }

    /// <summary>A pose at the mouth, given for a face that looks straight ahead, moved to where the mouth really is.</summary>
    Pose Lips(Pose p)
    {
        if (_head == null) return p;
        Quaternion q = _head.localRotation;
        p.At = _headLocal + q * (p.At - _headLocal);
        p.Axis = q * p.Axis;
        p.Held = q * p.Held;
        return p;
    }

    public void Say(string text, float seconds)
    {
        if (_bubble == null) return;
        _bubble.text = text;
        _bubbleUntil = Time.time + seconds;
    }

    // ---- tea and cigarettes -----------------------------------------------------------------------------

    /// <summary>How full the glass is, 0..1.</summary>
    public void SetTea(float level)
    {
        _tea = Mathf.Clamp01(level);
        if (_liquid == null) return;
        if (PropModels.IsModelTea(_liquid)) { PropModels.SetTea(_liquid, _tea); return; }
        float h = 0.075f * Mathf.Max(0.02f, _tea);
        _liquid.localScale = new Vector3(0.056f, h * 0.5f, 0.056f);
        _liquid.localPosition = new Vector3(0f, 0.012f + h * 0.5f, 0f);
        _liquid.gameObject.SetActive(_tea > 0.04f);
    }

    public float Tea { get { return _tea; } }

    // Every arm is posed by where its hand should be (two bones: shoulder, elbow), so the hand really meets the glass, the
    // ashtray and the mouth. An act is a list of poses in time; the hand eases from one to the next.

    /// <summary>Where a hand is (rig space): its point, which way the elbow bends, the hand's own axis (the glass stands along
    /// it, a cigarette points along it) and the axis of the thing it holds.</summary>
    struct Pose
    {
        public Vector3 At, Pole, Axis, Held;
        public Pose(Vector3 at, Vector3 pole, Vector3 axis, Vector3 held) { At = at; Pole = pole; Axis = axis; Held = held; }
        public static Pose Lerp(Pose a, Pose b, float w)
        {
            return new Pose(Vector3.Lerp(a.At, b.At, w), Vector3.Slerp(a.Pole, b.Pole, w), Vector3.Slerp(a.Axis, b.Axis, w), Vector3.Slerp(a.Held, b.Held, w));
        }
    }

    const float UpperLen = 0.34f, ForeLen = 0.38f;
    /// <summary>How much of the glass one sip takes.</summary>
    public const float SipSize = 0.25f;
    // where the cigarette sits between the fingers of the left hand (charkit.py: CIG_GRIP x 0.9)
    static readonly Vector3 CigGrip = new Vector3(0.0135f, -0.0846f, 0.0018f);

    readonly Transform[] _upperMesh = new Transform[2];
    readonly Vector3[] _upperScale = new Vector3[2];
    readonly List<Renderer> _bodyR = new List<Renderer>();
    bool _ownTable;                          // the player's glass and cigarette wait on the table between sips and drags
    Vector3 _glassSpot, _cigSpot, _cigSpotAxis;
    float _teaFrom, _burnFrom, _reach, _leanS, _tiltS;
    bool _armsAtRest;
    float _refillAt = -1f;

    /// <summary>The glass is in the hand (its place on the table is empty).</summary>
    public bool HoldsGlass { get; private set; }
    public bool HoldsCigarette { get; private set; }
    public float CigBurn { get { return _cig != null ? _cig.Burn : 0f; } }
    public float CigAsh { get { return _cig != null ? _cig.Ash : 0f; } }
    bool _tapped;

    void InitArms()
    {
        for (int i = 0; i < 2; i++)
            foreach (Transform c in _shoulder[i])
                if (c != _elbow[i] && c.GetComponent<Renderer>() != null && c.name.StartsWith("UpperArm")) { _upperMesh[i] = c; _upperScale[i] = c.localScale; }
        foreach (Renderer r in _rig.GetComponentsInChildren<Renderer>(true))
            if (!r.transform.IsChildOf(_shoulder[0]) && !r.transform.IsChildOf(_shoulder[1])) _bodyR.Add(r);
        if (_lowerR != null) _bodyR.Add(_lowerR);
        HoldsGlass = true;
        PoseRest();
    }

    void ShowArms()
    {
        bool show = !_firstPerson || _act != Act.None;
        for (int i = 0; i < 2; i++)
            if (_shoulder[i] != null && _shoulder[i].gameObject.activeSelf != show) _shoulder[i].gameObject.SetActive(show);
    }

    /// <summary>The player's own glass and cigarette: the hand fetches them from the table (world points) and puts them back.</summary>
    public void SetTableProps(Vector3 glassHold, Vector3 cigGrip, Vector3 cigAxis)
    {
        _ownTable = true;
        _glassSpot = glassHold; _cigSpot = cigGrip; _cigSpotAxis = cigAxis.normalized;
        HoldsGlass = false;
        if (_glassPivot != null) _glassPivot.gameObject.SetActive(false);
    }

    /// <summary>Takes a sip of tea. Returns false if the player is busy.</summary>
    public bool Sip()
    {
        if (_act != Act.None) return false;
        _act = Act.Sip; _actT = 0f; _actLen = _ownTable ? 6.6f : 5.4f;
        _teaFrom = _tea; _exhaled = false;
        ShowArms();
        return true;
    }

    /// <summary>Takes a drag from a cigarette; burn is how far it has burned already (0..1), ash how much ash is still on it.</summary>
    public bool Cigarette(float burn, float ash)
    {
        if (_act != Act.None) return false;
        _act = Act.Smoke; _actT = 0f; _actLen = _ownTable ? 7.4f : 5.8f;
        _burnFrom = Mathf.Clamp01(burn); _exhaled = false; _tapped = false;
        if (_cig != null) { _cig.Set(_burnFrom, ash); _cig.Glow(0f); }
        ShowArms();
        return true;
    }

    /// <summary>Stops whatever the hands are doing (a new hand, the menu).</summary>
    public void StopAct()
    {
        if (_act == Act.None) return;
        EndAct();
    }

    void EndAct()
    {
        _act = Act.None;
        _reach = 0f;
        if (_cig != null) _cig.gameObject.SetActive(false);
        HoldsCigarette = false;
        HoldsGlass = !_ownTable;
        if (_glassPivot != null) _glassPivot.gameObject.SetActive(HoldsGlass);
        _nextAuto = Time.time + 8f + (_seed * 5.3f) % 10f;
        _armsAtRest = false;
        ShowArms();
    }

    // ---- poses --------------------------------------------------------------------------------------------

    static float Smoother(float x) { x = Mathf.Clamp01(x); return x * x * x * (x * (x * 6f - 15f) + 10f); }
    static float Ramp(float u, float from, float to) { return Smoother((u - from) / (to - from)); }

    Vector3 ToRig(Vector3 world) { return _rig.InverseTransformPoint(world); }
    Vector3 DirToRig(Vector3 world) { return _rig.InverseTransformDirection(world); }

    Pose RestPose(int idx)
    {
        float side = idx == 0 ? -1f : 1f;
        if (_firstPerson)      // beside the body, out of the picture
            return new Pose(P(side * 0.40f, 0.98f, -0.16f), new Vector3(side * 0.3f, -1f, 0f), Vector3.up, Vector3.up);
        float yaw = idx == 1 ? -_armYaw : _armYaw;
        Quaternion fore = Quaternion.Euler(_restFore, yaw, 0f);
        Vector3 elbow = _shoulder[idx].localPosition + Quaternion.Euler(_restUpper, yaw, 0f) * new Vector3(0f, -UpperLen, 0f);
        Vector3 hand = elbow + fore * new Vector3(0f, -ForeLen, 0f);
        Vector3 at = idx == 0 && _act == Act.Smoke ? hand + fore * CigGrip : hand;
        return new Pose(at, Vector3.down, fore * Vector3.forward, idx == 0 ? fore * Vector3.forward : Vector3.up);
    }

    /// <summary>Bends one arm so that its hand point (or the point `grip` of the hand) is at pose.At.</summary>
    void SolveArm(int idx, Pose p, Vector3 grip)
    {
        if (_shoulder[idx] == null) return;
        Vector3 s = _shoulder[idx].localPosition, hand = p.At;
        Quaternion upper = Quaternion.identity, fore = Quaternion.identity;
        float a = UpperLen;
        for (int pass = 0; pass < (grip == Vector3.zero ? 1 : 4); pass++)
        {
            Vector3 d = hand - s;
            float dist = Mathf.Max(0.12f, d.magnitude);
            Vector3 n = d.normalized;
            a = Mathf.Max(UpperLen, dist / 0.985f - ForeLen);          // a little longer sleeve when it has to reach far
            float along = (a * a - ForeLen * ForeLen + dist * dist) / (2f * dist);
            float off = Mathf.Sqrt(Mathf.Max(0f, a * a - along * along));
            Vector3 pole = Vector3.ProjectOnPlane(p.Pole, n);
            pole = pole.sqrMagnitude > 1e-6f ? pole.normalized : Vector3.ProjectOnPlane(Vector3.down, n).normalized;
            Vector3 elbow = s + n * along + pole * off;
            Vector3 u = (elbow - s).normalized, f = (hand - elbow).normalized;
            Vector3 uz = Vector3.ProjectOnPlane(-pole, u);
            upper = Quaternion.LookRotation(uz.sqrMagnitude > 1e-6f ? uz : Vector3.forward, -u);
            Vector3 fz = Vector3.ProjectOnPlane(p.Axis, f);
            fore = Quaternion.LookRotation(fz.sqrMagnitude > 1e-6f ? fz : upper * Vector3.forward, -f);
            if (grip != Vector3.zero) hand = p.At - fore * grip;
        }
        _shoulder[idx].localRotation = upper;
        _elbow[idx].localPosition = new Vector3(0f, -a, 0f);
        _elbow[idx].localRotation = Quaternion.Inverse(upper) * fore;
        if (_upperMesh[idx] != null) _upperMesh[idx].localScale = Vector3.Scale(_upperScale[idx], new Vector3(1f, a / UpperLen, 1f));
    }

    void PoseRest()
    {
        for (int i = 0; i < 2; i++) if (_shoulder[i] != null) SolveArm(i, RestPose(i), Vector3.zero);
        if (_glassPivot != null && HoldsGlass) _glassPivot.rotation = transform.rotation;
        _armsAtRest = true;
    }

    /// <summary>The pose at time u: between two keys the hand eases out of one and into the next, in a slight arc.</summary>
    static Pose At(float u, float[] t, Pose[] k)
    {
        int i = 0;
        while (i < t.Length - 2 && u > t[i + 1]) i++;
        float w = Smoother((u - t[i]) / Mathf.Max(1e-4f, t[i + 1] - t[i]));
        Pose p = Pose.Lerp(k[i], k[i + 1], w);
        float span = (k[i + 1].At - k[i].At).magnitude;
        p.At += Vector3.up * (4f * w * (1f - w) * Mathf.Min(0.07f, span * 0.12f));
        return p;
    }

    // ---- acts ---------------------------------------------------------------------------------------------

    void UpdateAct()
    {
        if (_act == Act.None)
        {
            if (!_armsAtRest) PoseRest();
        }
        else
        {
            _actT += Time.deltaTime;
            float u = _actT / _actLen;
            _armsAtRest = false;
            if (u >= 1f) { EndAct(); PoseRest(); }
            else if (_act == Act.Sip) UpdateSip(u);
            else UpdateSmoke(u);
        }

        // an empty glass is filled again by itself after a moment (not the player's: that one costs money)
        if (!_ownTable && _act == Act.None)
        {
            if (_refillAt <= 0f && _tea < 0.05f) _refillAt = Time.time + 2.5f + Mathf.Repeat(_seed * 3.7f, 3f);
            if (_refillAt > 0f && Time.time >= _refillAt)
            {
                SetTea(_tea + 0.6f * Time.deltaTime);
                if (_tea >= 0.999f) _refillAt = -1f;
            }
        }

        // the bots and the other tables live their own lives
        if (AutoLife && _act == Act.None && !TurnOn && !_firstPerson && CurrentMood == Mood.Idle && Time.time >= _nextAuto)
        {
            bool smoke = Smoker && ((int)(Time.time * 7f + _seed * 13f)) % 5 < 2;
            if (smoke) { bool fresh = CigBurn > 0.8f; Cigarette(fresh ? 0f : CigBurn, fresh ? 0f : CigAsh); }
            else if (_tea > 0.15f && _refillAt <= 0f) Sip();
            _nextAuto = Time.time + 12f;
        }
    }

    void UpdateSip(float u)
    {
        bool fp = _firstPerson && CameraT != null;
        // when the glass is at the lips, and how far it is tipped
        float up0 = _ownTable ? 0.33f : 0.27f, down0 = _ownTable ? 0.71f : 0.74f;
        float tip = Ramp(u, up0 - 0.02f, up0 + 0.10f) * (1f - Ramp(u, down0 - 0.04f, down0 + 0.06f));
        float angle = tip * Mathf.Lerp(fp ? 20f : 34f, fp ? 50f : 64f, 1f - _tea);       // the emptier, the further it is tipped

        Pose rest = RestPose(1), lips;
        if (fp)
        {
            Vector3 at = CameraT.position + CameraT.forward * 0.46f + CameraT.up * (-0.115f + 0.015f * tip) + CameraT.right * 0.045f;
            Vector3 axis = Quaternion.AngleAxis(-angle, CameraT.right) * Vector3.up;
            lips = new Pose(ToRig(at), new Vector3(0.9f, -0.55f, 0.1f).normalized, DirToRig(axis), DirToRig(axis));
        }
        else
        {
            Vector3 axis = Quaternion.Euler(-angle, 0f, 0f) * Vector3.up;
            lips = Lips(new Pose(P(0.0f, 1.475f, 0.262f), new Vector3(0.95f, -0.32f, 0.1f).normalized, axis, axis));
        }
        Pose p;
        if (_ownTable)
        {
            Pose spot = new Pose(ToRig(_glassSpot), new Vector3(0.45f, -1f, 0f).normalized, DirToRig(Vector3.up), DirToRig(Vector3.up));
            p = At(u, new[] { 0f, 0.13f, 0.16f, up0, down0, 0.855f, 0.89f, 1f }, new[] { rest, spot, spot, lips, lips, spot, spot, rest });
            HoldsGlass = u > 0.145f && u < 0.872f;
            _reach = Ramp(u, 0f, 0.13f) * (1f - Ramp(u, 0.17f, 0.30f)) + Ramp(u, 0.73f, 0.85f) * (1f - Ramp(u, 0.89f, 1f));
            if (_glassPivot != null && _glassPivot.gameObject.activeSelf != HoldsGlass) _glassPivot.gameObject.SetActive(HoldsGlass);
        }
        else p = At(u, new[] { 0f, up0, down0, 1f }, new[] { rest, lips, lips, rest });
        SolveArm(1, p, Vector3.zero);
        SolveArm(0, RestPose(0), Vector3.zero);
        if (_glassPivot != null)
            _glassPivot.rotation = Quaternion.FromToRotation(Vector3.up, _rig.TransformDirection(p.Held)) * transform.rotation;

        // the tea goes down while the glass is tipped
        SetTea(Mathf.Max(0f, _teaFrom - SipSize * Mathf.Clamp01((u - up0 - 0.04f) / (down0 - up0 - 0.06f))));
        if (tip < 0.4f && HoldsGlass && _tea > 0.05f && Time.time >= _nextPuff && _glassPivot != null)
        {
            _nextPuff = Time.time + 0.5f;
            Smoke.Puff(_glassPivot.position + Vector3.up * 0.10f, new Vector3(0f, 0.10f, 0f), 0.03f, 1.5f, 0.95f);
        }
    }

    void UpdateSmoke(float u)
    {
        if (_cig == null) { EndAct(); return; }
        bool fp = _firstPerson && CameraT != null;
        float at0 = _ownTable ? 0.30f : 0.28f, off0 = _ownTable ? 0.50f : 0.56f;
        float drag = Ramp(u, at0, at0 + 0.05f) * (1f - Ramp(u, off0 - 0.06f, off0));

        Pose rest = RestPose(0), lips, away;
        if (fp)
        {
            Vector3 axis = (CameraT.forward + CameraT.up * 0.46f - CameraT.right * 0.06f).normalized;
            Vector3 mouth = CameraT.position + CameraT.forward * 0.37f - CameraT.up * 0.085f + CameraT.right * 0.005f;
            lips = new Pose(ToRig(mouth + axis * CigaretteView.Grip), new Vector3(-0.75f, -1f, -0.1f).normalized, DirToRig(axis), DirToRig(axis));
            Vector3 low = CameraT.position + CameraT.forward * 0.56f - CameraT.up * 0.12f - CameraT.right * 0.20f;
            Vector3 lax = (CameraT.forward * 0.6f + CameraT.up * 0.8f - CameraT.right * 0.1f).normalized;
            away = new Pose(ToRig(low), new Vector3(-0.7f, -1f, 0f).normalized, DirToRig(lax), DirToRig(lax));
        }
        else
        {
            Vector3 axis = new Vector3(-0.15f, 0.10f, 1f).normalized;
            lips = Lips(new Pose(P(0f, 1.497f, 0.172f) + axis * CigaretteView.Grip, new Vector3(-0.8f, -1f, 0.1f).normalized, axis, axis));
            Vector3 lax = new Vector3(-0.1f, 0.8f, 0.6f).normalized;
            away = new Pose(P(-0.20f, 1.24f, 0.40f), new Vector3(-0.7f, -1f, 0f).normalized, lax, lax);
        }
        Pose p;
        if (_ownTable)
        {
            Vector3 ax = DirToRig(_cigSpotAxis);
            Pose spot = new Pose(ToRig(_cigSpot), new Vector3(-0.45f, -1f, 0f).normalized, DirToRig(Vector3.up), ax);
            // long ash is tapped off over the ashtray before the cigarette is put down
            bool tap = _tapped || _cig.Ash > CigaretteView.LongAsh;
            Pose over = spot, hit = spot;
            over.At = ToRig(_cigSpot + new Vector3(0f, 0.055f, 0.05f)); hit.At = ToRig(_cigSpot + new Vector3(0f, 0.030f, 0.05f));
            p = tap
                ? At(u, new[] { 0f, 0.12f, 0.145f, at0, off0, 0.61f, 0.72f, 0.752f, 0.784f, 0.85f, 0.88f, 1f }, new[] { rest, spot, spot, lips, lips, away, over, hit, over, spot, spot, rest })
                : At(u, new[] { 0f, 0.12f, 0.145f, at0, off0, 0.61f, 0.85f, 0.88f, 1f }, new[] { rest, spot, spot, lips, lips, away, spot, spot, rest });
            if (tap && !_tapped && u > 0.755f) { _tapped = true; _cig.DropAsh(_cigSpot.y - 0.012f); }
            HoldsCigarette = u > 0.132f && u < 0.865f;
            _reach = Ramp(u, 0f, 0.12f) * (1f - Ramp(u, 0.15f, 0.27f)) + Ramp(u, 0.61f, 0.74f) * (1f - Ramp(u, 0.88f, 1f));
        }
        else
        {
            p = At(u, new[] { 0f, at0, off0, 0.70f, 1f }, new[] { rest, lips, lips, away, rest });
            HoldsCigarette = true;
            if (!_tapped && u > 0.72f && _cig.Ash > CigaretteView.LongAsh) { _tapped = true; _cig.DropAsh(transform.position.y + 0.95f); }
        }
        SolveArm(0, p, CigGrip);
        SolveArm(1, RestPose(1), Vector3.zero);
        if (_cig.gameObject.activeSelf != HoldsCigarette) _cig.gameObject.SetActive(HoldsCigarette);

        // held between the fingers; it points along Held
        Vector3 dir = _rig.TransformDirection(p.Held).normalized;
        Vector3 pinch = _elbow[0].TransformPoint(new Vector3(0f, -ForeLen, 0f) + CigGrip);
        _cigPivot.rotation = Quaternion.FromToRotation(Vector3.up, dir);
        _cigPivot.position = pinch - dir * CigaretteView.Grip;
        _cigPivot.localScale = Vector3.one * (_ownTable ? 1f : Ramp(u, 0f, 0.08f) * (1f - Ramp(u, 0.92f, 1f)) + 0.001f);

        // a drag: the ember glows and eats its way down the paper, the ash behind it gets longer
        _cig.Glow(0.15f + 0.85f * drag);
        _cig.SetBurn(_burnFrom + 0.25f * Ramp(u, at0 + 0.01f, off0 - 0.01f));
        if (HoldsCigarette && Time.time >= _nextPuff)
        {
            _nextPuff = Time.time + (drag > 0.5f ? 0.35f : 0.6f);
            Smoke.Puff(_cig.Tip, new Vector3(0f, 0.11f, 0f), 0.018f, 1.8f, 0.8f);
        }
        if (!_exhaled && u > off0 + 0.06f)
        {
            _exhaled = true;
            if (!fp && _mouth != null)
            {
                Vector3 fwd = transform.forward;
                for (int i = 0; i < 4; i++)
                    Smoke.Puff(_mouth.position + fwd * 0.12f, fwd * (0.22f + i * 0.04f) + new Vector3(0f, 0.10f, 0f), 0.10f + i * 0.02f, 2.6f);
            }
        }
    }

    /// <summary>True from the moment the smoke is breathed out (Game3D draws the cloud in first person).</summary>
    public bool Exhaled { get { return _exhaled; } }

    void Update()
    {
        // the people at the other tables only move while somebody can see them (a third of the room is behind you)
        if (_ambient && _visR != null && !_visR.isVisible) return;
        float t = Time.time + _seed;
        if (_ambient) CurrentMood = AmbientMood(t);
        // nobody leaves the chair: moods are a lean from the hips, and breathing is a hint of one
        float lean = Mathf.Sin(t * 1.5f) * 0.5f, tilt = 0f;
        switch (CurrentMood)
        {
            case Mood.Idle: lean += Mathf.Sin(t * 0.6f) * 1.0f; break;
            case Mood.Thinking: lean += 5f + Mathf.Sin(t * 1.1f) * 1.0f; tilt = Mathf.Sin(t * 0.8f) * 1.5f; break;
            case Mood.Win: lean += -5f + Mathf.Sin(t * 2.2f) * 1.5f; tilt = Mathf.Sin(t * 2.2f) * 2f; break;
            case Mood.Lose: lean += 8f; tilt = Mathf.Sin(t * 0.9f) * 1f; break;
            case Mood.Folded: lean += -5f; break;
            case Mood.Out: lean += 11f; tilt = 3f; break;
        }
        if (_firstPerson) { lean = 0f; tilt = 0f; }
        lean += 17f * _reach;             // leans in to reach the glass or the ashtray
        if (_rig != null)
        {
            _leanS = Mathf.Lerp(_leanS, lean, 1f - Mathf.Exp(-4f * Time.deltaTime));
            _tiltS = Mathf.Lerp(_tiltS, tilt, 1f - Mathf.Exp(-4f * Time.deltaTime));
            Quaternion q = Quaternion.Euler(_leanS, 0f, _tiltS);
            _rig.localRotation = q;
            _rig.localPosition = Hip + q * (new Vector3(0f, 0.5f, 0f) - Hip);
        }
        UpdateHead(t);
        if (_bubbleUntil > 0f && Time.time > _bubbleUntil)
        {
            _bubble.text = "";
            _bubbleUntil = 0f;
        }
    }

    void LateUpdate()
    {
        if (_ambient && _visR != null && !_visR.isVisible) return;
        UpdateAct();                          // after the camera has moved: in first person the hands come to it
        if (_ambient) return;                 // no label to turn
        if (CameraT != null && _label != null)
        {
            PlaceLabel();
        }
    }
}
