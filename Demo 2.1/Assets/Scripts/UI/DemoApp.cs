using System.Collections;
using UnityEngine;

/// <summary>
/// Starts the game in any scene (even an empty one): it opens the 3D table, whose main menu is the only menu.
/// The rules live in PokerDemo.Core; everything on screen is built at runtime by Game3D.
/// A session is one Game3D: "Seancë e re" closes it and this opens a fresh one, so no state of the old session is kept.
/// </summary>
public class DemoApp : MonoBehaviour
{
    static DemoApp _instance;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot()
    {
        if (_instance != null) return;
        var go = new GameObject("PokerDemo");
        _instance = go.AddComponent<DemoApp>();
    }

    void Start() { OpenGame(); }

    void OpenGame()
    {
        var go = new GameObject("Game3D");
        go.AddComponent<Game3D>().Open(Quit, NewSession);
    }

    void NewSession() { StartCoroutine(OpenNextFrame()); }

    IEnumerator OpenNextFrame()
    {
        yield return null;          // the old Game3D (and a camera it made) is destroyed at the end of the frame it closed in
        yield return Resources.UnloadUnusedAssets();      // its meshes, materials and textures are not freed with it: they piled up with every new session
        OpenGame();
    }

    static void Quit()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
}
