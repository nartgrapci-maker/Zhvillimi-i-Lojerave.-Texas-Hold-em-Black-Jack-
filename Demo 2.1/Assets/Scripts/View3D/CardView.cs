using UnityEngine;
using PokerDemo.Core;

/// <summary>A playing card: a thin rounded slab with a painted face (pips laid out like a real deck, framed court cards,
/// the rank in two corners) and a painted red-and-gold back with the eagle (CardArt).</summary>
public class CardView : MonoBehaviour
{
    public const float W = 0.5f, H = 0.7f, T = 0.018f;       // the drawing's own units
    /// <summary>The size of a card on the table (0.20 x 0.28 m: about twice a player's hand).</summary>
    public const float Scale = 0.4f;

    public Card Card { get; private set; }
    public Tweener Tween { get; private set; }

    public static Quaternion FaceUp(float yaw) { return Quaternion.Euler(0f, yaw, 0f); }
    public static Quaternion FaceDown(float yaw) { return Quaternion.Euler(0f, yaw, 180f); }

    public static CardView Create(Transform parent, Card card, Vector3 worldPos, Quaternion worldRot)
    {
        var root = new GameObject("Card " + card);
        root.transform.SetParent(parent, false);
        root.transform.position = worldPos;
        root.transform.rotation = worldRot;
        root.transform.localScale = Vector3.one * Scale;

        CardView cv = root.AddComponent<CardView>();
        cv.Card = card;
        cv.Tween = root.AddComponent<Tweener>();

        // a thin rounded slab, a painted face on top and a painted back underneath (CardArt)
        var body = new GameObject("Body");
        body.transform.SetParent(root.transform, false);
        body.AddComponent<MeshFilter>().sharedMesh = CardArt.Body;
        body.AddComponent<MeshRenderer>().sharedMaterial = CardArt.BodyMat();

        Color ink = card.IsRed ? new Color(0.78f, 0.07f, 0.10f) : new Color(0.07f, 0.07f, 0.11f);
        float y = T * 0.5f + 0.0008f;
        GameObject face = Prim.Make(PrimitiveType.Quad, root.transform, new Vector3(0f, y, 0f), new Vector3(W, H, 1f), CardArt.Face(card), "Face");
        face.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
        face.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        GameObject back = Prim.Make(PrimitiveType.Quad, root.transform, new Vector3(0f, -y, 0f), new Vector3(W, H, 1f), CardArt.Back(), "Back");
        back.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f);
        back.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        Prim.FlatQuad(root.transform, new Vector3(0f, -y - 0.0008f, 0f), 0.22f, 0.22f, Theme.Black, Theme.Eagle, false);   // the eagle in the medallion

        // the rank in two corners (the second one upside down, as on a real card), and a big letter on the court cards
        string label = Card.RankLabel(card.Rank);
        float ty = y + 0.0008f;
        float size = label.Length > 1 ? 0.125f : 0.16f;          // a jumbo index: the cards are small
        TextMesh tl = Mats.Text(root.transform, label, size, ink, new Vector3(-0.180f, ty, 0.258f));
        tl.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
        TextMesh br = Mats.Text(root.transform, label, size, ink, new Vector3(0.180f, ty, -0.258f));
        br.transform.localRotation = Quaternion.Euler(90f, 180f, 0f);
        if (card.Rank >= 11 && card.Rank <= 13)
        {
            TextMesh big = Mats.Text(root.transform, label, 0.20f, ink, new Vector3(0f, ty, -0.035f));
            big.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
        }
        cv._letters = root.GetComponentsInChildren<TextMesh>();
        foreach (TextMesh t in cv._letters)
        {
            Renderer tr = t.GetComponent<Renderer>();
            tr.sharedMaterial = CardArt.TextMat();
            tr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }
        return cv;
    }

    TextMesh[] _letters;
    bool _lettersOn = true;

    // a hidden card never shows its letters, whatever the text shader does
    void LateUpdate()
    {
        if (_letters == null || AvatarView.CameraT == null) return;
        bool on = Vector3.Dot(transform.up, AvatarView.CameraT.position - transform.position) > 0f;
        if (on == _lettersOn) return;
        _lettersOn = on;
        foreach (TextMesh t in _letters) if (t != null) t.gameObject.SetActive(on);
    }
}
