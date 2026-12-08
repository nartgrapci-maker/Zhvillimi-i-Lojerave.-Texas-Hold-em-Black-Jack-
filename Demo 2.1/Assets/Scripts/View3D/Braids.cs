using UnityEngine;

/// <summary>
/// The woman's braids (a mesh in the model's own space). Their top comes out from under the headscarf, so it turns with the
/// head; the lower part lies on the chest and stays there; in between they bend smoothly.
/// </summary>
public class Braids : MonoBehaviour
{
    const float FreeBelow = 1.34f, HeadAbove = 1.54f;       // heights in the model: below = body, above = head

    Mesh _mesh;
    Vector3[] _v0, _n0, _v, _n;
    float[] _w;
    Transform _head;
    Vector3 _neck;
    Quaternion _shown = Quaternion.identity;

    /// <summary>neck is the point the head turns about, in the mesh's own space.</summary>
    public void Follow(Transform head, Vector3 neck)
    {
        MeshFilter mf = GetComponent<MeshFilter>();
        if (mf == null || mf.sharedMesh == null || !mf.sharedMesh.isReadable) return;
        _mesh = mf.mesh;
        _mesh.MarkDynamic();
        _v0 = _mesh.vertices; _n0 = _mesh.normals;
        _v = (Vector3[])_v0.Clone(); _n = (Vector3[])_n0.Clone();
        _w = new float[_v0.Length];
        for (int i = 0; i < _w.Length; i++) _w[i] = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(FreeBelow, HeadAbove, _v0[i].y));
        _head = head;
        _neck = neck;
    }

    void LateUpdate()
    {
        if (_head == null || _mesh == null) return;
        Quaternion q = _head.localRotation;                 // the head and the braids hang on the same rig
        if (Quaternion.Angle(q, _shown) < 0.15f) return;
        _shown = q;
        for (int i = 0; i < _v.Length; i++)
        {
            float w = _w[i];
            if (w <= 0f) continue;
            Quaternion r = Quaternion.Slerp(Quaternion.identity, q, w);
            _v[i] = _neck + r * (_v0[i] - _neck);
            _n[i] = r * _n0[i];
        }
        _mesh.vertices = _v;
        _mesh.normals = _n;
        _mesh.RecalculateBounds();
    }

    void OnDestroy() { if (_mesh != null) Destroy(_mesh); }
}
