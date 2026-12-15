using System.Collections;
using UnityEngine;
using UnityEngine.Profiling;
using PokerDemo.Core;

/// <summary>
/// The soak test: plays hands by itself, then restarts the session ("Seancë e re") again and again, and logs how many Unity
/// objects and how much memory are left each time. Off in normal play. How to run it: tools/soak-web.mjs (browser), or
///   "Builds/Dev/Poker dhe Blackjack.exe" -devsoak -screen-fullscreen 0 -logFile soak.txt      (then read the [soak] lines)
/// It plays free poker and free Blackjack only, so it never touches a saved tour.
/// It never calls Resources.UnloadUnusedAssets itself: what the game does not free piles up here as it does for a player.
/// </summary>
public partial class Game3D
{
    static bool SoakRequested()
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        return Debug.isDebugBuild && Application.absoluteURL.Contains("devsoak");      // never in the public build
#else
        return System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-devsoak") >= 0;
#endif
    }

    void MaybeStartSoak()
    {
        if (SoakHost.Current != null) { SoakHost.Current.G = this; return; }           // a new session of a running test
        if (!SoakRequested()) return;
        var host = new GameObject("DevSoak").AddComponent<SoakHost>();
        host.G = this;
        host.StartCoroutine(host.Run());
    }

    /// <summary>Lives outside Game3D, so it survives the restarts it is testing.</summary>
    class SoakHost : MonoBehaviour
    {
        // the 7 maps are visited once to fill the caches (blocks 0-6), then twice more; growth is measured over the last round
        const int Blocks = 21, HandsPerBlock = 10, Restarts = 25, WarmRestarts = 5;
        const float Speed = 8f, StuckAfter = 90f;

        public static SoakHost Current;
        public Game3D G;
        readonly System.Random _rng = new System.Random(1);
        int _hands, _errors;
        bool _failed, _stuck;

        struct Sample { public int Tex, Mesh, Mat, Go; public float Mb, GcMb; }

        void Awake()
        {
            Current = this;
            Application.logMessageReceived += OnLog;
        }

        void OnLog(string text, string stack, LogType type)
        {
            if (type != LogType.Exception && type != LogType.Error && type != LogType.Assert) return;
            // known and harmless in the browser: the physics classes are not in the build (Prim removes the colliders anyway), the strict
            // check of the diagnostic build lists shader variants the normal build replaces, and the sound channels run out (8x speed, and a browser starts sound only after a click)
            if (text.Contains("Collider' doesn't exist") || (text.StartsWith("Shader ") && text.Contains(" not found.")) || text.Contains("FMOD_ERR_CHANNEL_ALLOC")) return;
            if (_errors++ < 5) Debug.Log("[soak] ERROR " + text.Split('\n')[0]);
        }

        public IEnumerator Run()
        {
            yield return new WaitForSecondsRealtime(2f);
            Debug.Log("[soak] START " + Application.platform + " " + SystemInfo.graphicsDeviceName);
            Time.timeScale = Speed;
            var b = new Sample[Blocks];
            for (int i = 0; i < Blocks && !_stuck; i++)
            {
                G._map = i % Theme.MapCount - 1;
                yield return PlayHands(i % 2 == 0, HandsPerBlock);
                G.ShowMenu();
                yield return Measure("hands", i, s => b[i] = s);
            }
            if (!_stuck) Judge("hands", b[Blocks - 1 - Theme.MapCount], b[Blocks - 1], Theme.MapCount * HandsPerBlock + " hands on the same 7 maps");

            var r = new Sample[Restarts];
            for (int i = 0; i < Restarts && !_stuck; i++)
            {
                yield return PlayHands(i % 2 == 0, 1);
                if (_stuck) break;
                G.ShowMenu();
                G.OpenWheel(i % 2 == 0);          // the wheel draws seven large textures per session
                yield return new WaitForSecondsRealtime(0.5f);
                Game3D old = G;
                G.SetPaused(true);                // the way a player gets there: Menu card, then "Seancë e re"
                G.ShowSessionEnd(true);
                G.NewSession();
                float end = Time.realtimeSinceStartup + StuckAfter;
                while (G == old && Time.realtimeSinceStartup < end) yield return null;
                if (G == old) { _stuck = true; Fail("the new session did not open"); break; }
                Time.timeScale = Speed;
                yield return Measure("restart", i, s => r[i] = s);
            }
            if (!_stuck) Judge("restarts", r[WarmRestarts - 1], r[Restarts - 1], (Restarts - WarmRestarts) + " restarts");
            if (_errors > 0) Fail(_errors + " errors or exceptions in the log");
            Time.timeScale = 1f;
            Debug.Log("[soak] DONE " + (_failed ? "FAIL" : "PASS") + " hands " + _hands + ", game minutes " + (Time.time / 60f).ToString("0"));
#if !UNITY_WEBGL
            Application.Quit(_failed ? 1 : 0);
#endif
        }

        void Fail(string why) { _failed = true; Debug.Log("[soak] FAIL " + why); }

        IEnumerator PlayHands(bool poker, int count)
        {
            G._bjBots = _rng.Next(2) == 0;
            if (poker) G.StartFreePlay(); else G.StartBjFree();
            int target = Done + count, seen = Done;
            float alive = Time.realtimeSinceStartup;
            while (Done < target)
            {
                if (Done != seen) { seen = Done; _hands++; alive = Time.realtimeSinceStartup; if (_hands % 2 == 0) G.OnTea(); else G.OnCig(); }
                if (Time.realtimeSinceStartup - alive > StuckAfter) { _stuck = true; Fail("no hand finished for " + StuckAfter + " s"); yield break; }
                if (poker) PokerStep(); else BlackjackStep();
                yield return null;
            }
            _hands++;
            yield return new WaitForSeconds(4f);        // the payout, the confetti and the smoke run out
        }

        int Done { get { return G._sessPoker + G._sessBj; } }

        void PokerStep()
        {
            if (G._handOver) { if (G._fp.IsOver) G.StartFreePlay(); else G.NextFreePlayHand(); return; }
            HoldemHand h = G._hand;
            if (h == null || h.IsComplete || G._botsActing || !h.Seats[h.Actor].IsHuman) return;
            G.Act(SmartBot.Decide(h, h.Actor, _rng));
        }

        void BlackjackStep()
        {
            if (G._bjBusy) return;
            if (G._bt.IsBroke) { G.OnBfRestart(); return; }
            if (G._bt.CanDeal) { G.OnBfDeal(); return; }
            BlackjackAdvice a = G._br.Suggest();
            if (a == BlackjackAdvice.Double && G._br.CanDouble) G.OnBfDouble();
            else if (a == BlackjackAdvice.Stand) G.OnBfStand();
            else G.OnBfHit();
        }

        IEnumerator Measure(string phase, int i, System.Action<Sample> store)
        {
            yield return new WaitForSecondsRealtime(0.5f);      // Destroy works at the end of the frame
            System.GC.Collect();
            yield return null;
            var s = new Sample
            {
                Tex = Resources.FindObjectsOfTypeAll<Texture>().Length,
                Mesh = Resources.FindObjectsOfTypeAll<Mesh>().Length,
                Mat = Resources.FindObjectsOfTypeAll<Material>().Length,
                Go = Resources.FindObjectsOfTypeAll<GameObject>().Length,
                Mb = Profiler.GetTotalAllocatedMemoryLong() / 1048576f,
                GcMb = Profiler.GetMonoUsedSizeLong() / 1048576f
            };
            store(s);
            Debug.Log("[soak] " + phase + " " + i + " tex " + s.Tex + " mesh " + s.Mesh + " mat " + s.Mat + " go " + s.Go +
                      " mem " + s.Mb.ToString("0.0") + " MB gc " + s.GcMb.ToString("0.0") + " MB hands " + _hands);
        }

        /// <summary>After the warm-up nothing may keep piling up: a handful of late cache entries is fine, one per restart is not.</summary>
        void Judge(string phase, Sample a, Sample z, string over)
        {
            int tex = z.Tex - a.Tex, mesh = z.Mesh - a.Mesh, mat = z.Mat - a.Mat, go = z.Go - a.Go;
            float mb = z.Mb - a.Mb;
            string d = phase + ": over " + over + " tex " + tex.ToString("+0;-0;0") + " mesh " + mesh.ToString("+0;-0;0") + " mat " + mat.ToString("+0;-0;0") +
                       " go " + go.ToString("+0;-0;0") + " mem " + mb.ToString("+0.0;-0.0;0") + " MB";
            // Windows: the graphics driver's share goes up and down by up to 80 MB with nothing left behind, so only the browser is judged on memory
            bool tooMuch = Application.platform == RuntimePlatform.WebGLPlayer && mb > 10f;
            if (tex > 8 || mesh > 8 || mat > 8 || go > 50 || tooMuch) Fail(d);
            else Debug.Log("[soak] OK " + d);
        }
    }
}
