using System.Collections;
using System.IO;
using UnityEngine;
using PokerDemo.Core;

/// <summary>
/// Developer screenshots: started only with the command-line flag  -devshots &lt;folder&gt;.
/// For every map it captures the menu view, the seat view (straight, left, right) and the view from above,
/// then quits. Used to check the art of the maps without playing through them. Off in normal play.
/// </summary>
public partial class Game3D
{
    bool _devShot;
    Vector3 _devPos, _devLook;
    float _devFov;

    static string DevShotDir()
    {
        string[] args = System.Environment.GetCommandLineArgs();
        for (int i = 0; i < args.Length - 1; i++)
            if (args[i] == "-devshots") return args[i + 1];
        return null;
    }

    /// <summary>Runs the shots on its own object: starting a game calls StopAllCoroutines on Game3D.</summary>
    class DevShotHost : MonoBehaviour { }

    void MaybeStartDevShots()
    {
        string dir = DevShotDir();
        if (string.IsNullOrEmpty(dir)) return;
        var host = new GameObject("DevShots").AddComponent<DevShotHost>();
        host.StartCoroutine(RunDevShots(dir));
    }

    /// <summary>While a developer shot is set up, the camera sits exactly here (Update skips its own camera moves).</summary>
    bool DevShotCamera()
    {
        if (!_devShot || _cam == null) return false;
        _cam.transform.position = _devPos;
        _cam.transform.LookAt(_devLook);
        _cam.fieldOfView = _devFov;
        return true;
    }

    IEnumerator Shot(string dir, string name, Vector3 pos, Vector3 look, float fov)
    {
        _devShot = true; _devPos = pos; _devLook = look; _devFov = fov;
        DevShotCamera();
        for (int i = 0; i < 6; i++) yield return null;
        ScreenCapture.CaptureScreenshot(Path.Combine(dir, name + ".png"));
        yield return null;
        yield return null;
    }

    IEnumerator RunDevShots(string dir)
    {
        Directory.CreateDirectory(dir);
        string only = null;
        string[] args = System.Environment.GetCommandLineArgs();
        for (int i = 0; i < args.Length - 1; i++) if (args[i] == "-devmap") only = args[i + 1];
        yield return new WaitForSeconds(1.5f);
        for (int i = 0; i < args.Length; i++) if (args[i] == "-devhabits") { yield return RunHabitShots(dir); yield break; }
        for (int i = 0; i < args.Length; i++) if (args[i] == "-devhud") { yield return RunHudShots(dir); yield break; }
        if (_hudRoot != null) _hudRoot.SetActive(false);
        float seatFov = FpFovNow;
        for (int map = -1; map < Theme.MapCount - 1; map++)
        {
            if (only != null && only != map.ToString()) continue;
            _map = map;
            SetCity(map);
            yield return new WaitForSeconds(0.5f);
            string tag = "map" + (map + 1);
            yield return Shot(dir, tag + "_menu", MenuCamPos, MenuCamTarget, MenuFov);
            if (_mode == Mode.Menu)
            {
                StartFreePlay();
                if (_hudRoot != null) _hudRoot.SetActive(false);
                yield return new WaitForSeconds(2.5f);
            }
            if (_avatars.Count > 0) _avatars[0].SetFirstPerson(true);     // the seat view: the player's own body is hidden
            yield return Shot(dir, tag + "_seat", FpPos, FpTarget, seatFov);
            Vector3 fwd = FpTarget - FpPos;
            yield return Shot(dir, tag + "_left", FpPos, FpPos + Quaternion.Euler(0f, -75f, 0f) * fwd + Vector3.up * 0.6f, seatFov);
            yield return Shot(dir, tag + "_right", FpPos, FpPos + Quaternion.Euler(0f, 75f, 0f) * fwd + Vector3.up * 0.6f, seatFov);
            if (_avatars.Count > 0) _avatars[0].SetFirstPerson(false);
            yield return Shot(dir, tag + "_above", CamBase, CamTarget, CamFov);
            yield return Shot(dir, tag + "_close", new Vector3(0.7f, 1.45f, -0.9f), new Vector3(-0.1f, 1.05f, 1.1f), 50f);
        }
        _devShot = false;
        yield return new WaitForSeconds(0.5f);
        Application.Quit();
    }

    /// <summary>-devhabits: a free game in first person, then a sip, two drags and a sip from above, a picture every 0.3 s.</summary>
    IEnumerator RunHabitShots(string dir)
    {
        StartFreePlay();
        _fpv = true;
        yield return new WaitForSeconds(4f);
        // the names: every view angle, with and without a board, speaking, with the hint panel, looking aside, from above
        for (int f = 0; f < FovChoices.Length; f++) { _fovIdx = f; yield return new WaitForSeconds(1.6f); yield return Film(dir, "q_fov" + (int)FovChoices[f], 0.2f); }
        _fovIdx = 0;
        _avatars[1].Say("Ngre në 40\nE provoj fatin.", 2.5f); _avatars[3].Say("Heq dorë\nE lë për ty.", 2.5f);
        yield return new WaitForSeconds(1.5f);
        yield return Film(dir, "q_say", 0.2f);
        yield return new WaitForSeconds(1.5f);
        _hintOn = true; RefreshHud();
        yield return new WaitForSeconds(1f);
        yield return Film(dir, "q_hint", 0.2f);
        _hintOn = false; RefreshHud();
        _boardShown = 3; RefreshHud();
        yield return new WaitForSeconds(1f);
        yield return Film(dir, "q_strip", 0.2f);
        _boardShown = 0; RefreshHud();
        Look(-35f, 0f);
        yield return new WaitForSeconds(1.5f);
        yield return Film(dir, "q_left", 0.2f);
        CenterLook();
        _fpv = false;
        yield return new WaitForSeconds(3f);
        yield return Film(dir, "q_above", 0.2f);
        _fpv = true;
        if (System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-namesonly") >= 0) { Application.Quit(); yield break; }
        yield return new WaitForSeconds(2f);
        yield return Film(dir, "a_idle", 0.4f);
        for (int i = 0; i < 5; i++)         // what a full board looks like on the smaller table
        {
            CardView cv = CardView.Create(_tableRoot.transform, new Card(i == 0 ? 14 : 8 + i, (CardSuit)(i % 4)), BoardPos(i), CardView.FaceUp(0f));
            Destroy(cv.gameObject, 1.5f);
        }
        yield return Film(dir, "aa_board", 0.7f);
        yield return new WaitForSeconds(1.2f);
        OnTea();
        yield return Film(dir, "b_sip", 6.8f, true);
        _teaLevel = 0f; SetTeaLevels(); RefreshHud();
        yield return Film(dir, "n_empty", 0.4f);
        Debug.Log("[pay] before refill " + _hand.Seats[0].Stack);
        OnTea();
        yield return Film(dir, "n_refill", 1.8f);
        Debug.Log("[pay] after refill " + _hand.Seats[0].Stack + " tea " + _teaLevel);
        _teaLevel = 0.5f; SetTeaLevels();
        OnTea();
        yield return Film(dir, "c_half", 6.8f);
        OnCig();
        yield return Film(dir, "d_drag1", 7.5f);
        OnCig();
        yield return Film(dir, "e_drag2", 7.5f);
        OnCig();
        yield return Film(dir, "f_drag3", 7.5f);
        OnCig();
        yield return Film(dir, "fb_drag4", 7.5f);
        Debug.Log("[pay] before new cigarette " + _hand.Seats[0].Stack + " label " + _bCig.T.text);
        OnCig();
        yield return null;
        Debug.Log("[pay] after new cigarette " + _hand.Seats[0].Stack);
        yield return new WaitForSeconds(8f);
        _hand.Seats[0].Stack = 5;                       // not enough left
        _teaLevel = 0f; SetTeaLevels();
        OnTea();
        Debug.Log("[pay] with 5 left: stack " + _hand.Seats[0].Stack + " started " + (_habit != Habit.None) + " log: " + _log[_log.Count - 1]);
        _hand.Seats[0].Stack = 180;
        _avatars[2].SetTea(0f);
        Debug.Log("[pay] bot empty " + _avatars[2].Tea);
        yield return new WaitForSeconds(9f);
        Debug.Log("[pay] bot later " + _avatars[2].Tea);
        _fpv = false;
        yield return new WaitForSeconds(2.5f);
        OnTea();
        yield return Film(dir, "g_above", 6.8f);
        // the other players, close up: make them drink and smoke
        _devShot = true; _devPos = new Vector3(0.45f, 1.45f, 0.05f); _devLook = new Vector3(0f, 1.28f, 2.08f); _devFov = 42f;
        for (int i = 1; i < _avatars.Count; i++) { _avatars[i].AutoLife = false; _avatars[i].StopAct(); if (i % 2 == 0) _avatars[i].Sip(); else _avatars[i].Cigarette(0.2f, 0.012f); }
        yield return Film(dir, "h_bots", 4.2f);
        yield return new WaitForSeconds(2f);
        if (_hudRoot != null) _hudRoot.SetActive(false);
        _devPos = new Vector3(-0.55f, 1.5f, 0.0f); _devLook = new Vector3(-1.95f, 1.32f, 0.71f); _devFov = 46f;
        _avatars[1].Cigarette(0.2f, 0.012f);
        yield return Film(dir, "i_botsmoke", 5.8f);
        // sitting: from the side, while winning and while losing
        _devPos = new Vector3(0.35f, 0.95f, 0.10f); _devLook = new Vector3(-1.95f, 0.75f, 0.71f); _devFov = 50f;
        _devPos = new Vector3(-1.75f, 0.85f, -0.75f);
        _avatars[1].SetMood(AvatarView.Mood.Win);
        yield return Film(dir, "l_win", 2.2f);
        _avatars[1].SetMood(AvatarView.Mood.Lose);
        yield return new WaitForSeconds(1f);
        yield return Film(dir, "l_xlose", 0.4f);
        // the woman looks from side to side: do the braids follow?
        _devPos = new Vector3(0.25f, 1.5f, 0.75f); _devLook = new Vector3(0f, 1.38f, 2.08f);
        AvatarView.StareAtFocus = true;
        AvatarView.FocusPoint = new Vector3(-4f, 1.4f, 0.5f);
        yield return new WaitForSeconds(1.2f);
        yield return Film(dir, "k_turn", 0.4f);
        AvatarView.FocusPoint = new Vector3(4f, 1.4f, 0.5f);
        yield return Film(dir, "k_turn2", 1.8f);
        _avatars[2].Sip();                        // drinking while she was looking away
        yield return Film(dir, "m_sipaway", 4.6f);
        AvatarView.StareAtFocus = false;
        _devShot = false; _fpv = true;
        if (_hudRoot != null) _hudRoot.SetActive(true);
        StartBjFree();
        yield return new WaitForSeconds(6f);
        OnBfDeal();
        yield return new WaitForSeconds(4.5f);
        yield return Film(dir, "j_blackjack", 0.7f);
        Application.Quit();
    }

    /// <summary>
    /// -devhud: the HUD as a player sees it, one picture per screen, named by the window size (for before/after checks of
    /// the layout). Real-time waits: the pause card stops game time.
    /// </summary>
    IEnumerator RunHudShots(string dir)
    {
        string res = Screen.width + "x" + Screen.height + "_";
        yield return new WaitForSecondsRealtime(1f);
        yield return Snap(dir, res + "1_menu");
        StartFreePlay();
        yield return WaitMyTurn();
        yield return Snap(dir, res + "2_hand");
        yield return HudShotsBetPanel(dir, res);
        SetPaused(true);
        yield return Snap(dir, res + "4_pause");
        SetPaused(false);
        _fpv = false;
        RefreshHud();
        yield return new WaitForSecondsRealtime(2.5f);
        yield return Snap(dir, res + "5_above");
        _fpv = true;
        ClearTour();
        StartTournament();
        yield return new WaitForSecondsRealtime(2f);
        yield return Snap(dir, res + "6_tour_card");
        yield return HudShotsTour(dir, res);
        StartBjFree();
        yield return new WaitForSecondsRealtime(3f);
        yield return Snap(dir, res + "8_bj_bet");
        OnBfDeal();
        yield return new WaitForSecondsRealtime(4f);
        yield return Snap(dir, res + "9_bj_play");
        StartBjGame(0);
        yield return new WaitForSecondsRealtime(3f);
        yield return Snap(dir, res + "10_bj_tour");
        ShowMenu();
        AskBlackjackKind();
        yield return new WaitForSecondsRealtime(2f);
        yield return Snap(dir, res + "11_bj_choice");
        AnswerAsk(_askOnB);                       // "Kundër botëve"
        yield return new WaitForSecondsRealtime(2f);
        yield return Snap(dir, res + "12_bj_bots_wheel");
        PlayWheel(0);
        yield return new WaitForSecondsRealtime(3f);
        yield return Snap(dir, res + "13_bj_bots_bet");
        for (int round = 0; round < 3; round++)
        {
            OnBfDeal();
            yield return new WaitForSecondsRealtime(3.8f);
            yield return Snap(dir, res + "14_bj_bots_turn" + round);
            while (_bjBusy) yield return null;
            yield return Snap(dir, res + "15_bj_bots_mine" + round);
            OnBfStand();
            yield return null;
            while (_bjBusy) yield return null;
            yield return new WaitForSecondsRealtime(0.8f);
            yield return Snap(dir, res + "16_bj_bots_result" + round);
        }
        // the longest hand there can be in practice: the cards must stay clear of the chips
        for (int i = 0; i < 2; i++)
            while (_hole[i + 2].Count < 8) { _bt.Bots[i].Cards.Add(new Card(2, CardSuit.Hearts)); BjBotCard(i, _hole[i + 2].Count); }
        yield return new WaitForSecondsRealtime(1.5f);
        yield return Snap(dir, res + "17_bj_bots_long");
        Application.Quit();
    }

    /// <summary>Until it is the human's turn in the current hold'em hand (at most 25 s).</summary>
    IEnumerator WaitMyTurn()
    {
        float end = Time.realtimeSinceStartup + 25f;
        while (Time.realtimeSinceStartup < end &&
               !(_hand != null && !_hand.IsComplete && !_botsActing && !_handOver && _hand.Seats[_hand.Actor].IsHuman))
            yield return null;
        yield return new WaitForSecondsRealtime(1f);
    }

    IEnumerator Snap(string dir, string name)
    {
        yield return null;
        ScreenCapture.CaptureScreenshot(Path.Combine(dir, name + ".png"));
        yield return null;
        yield return null;
    }

    IEnumerator HudShotsBetPanel(string dir, string res)
    {
        ToggleBetPanel();
        yield return new WaitForSecondsRealtime(0.3f);
        yield return Snap(dir, res + "3_bet_panel");
        ToggleBetPanel();
    }

    /// <summary>The tour: HUD objective, the Turi section of the Menu card, a restart question, and the resume card.
    /// Note: it writes the tour save of this Windows build (the browser's save is separate).</summary>
    IEnumerator HudShotsTour(string dir, string res)
    {
        OnCityStart();
        yield return WaitMyTurn();
        yield return Snap(dir, res + "7a_tour_hand");
        SetPaused(true);
        yield return Snap(dir, res + "7b_tour_pause");
        AskRestartMap();
        yield return Snap(dir, res + "7c_ask_restart");
        CloseAsk();
        SetPaused(false);
        ShowMenu();
        StartTournament();                        // a save exists now: the resume card
        yield return Snap(dir, res + "7d_resume");
        AnswerAsk(_askOnA);
        yield return new WaitForSecondsRealtime(1.5f);
        yield return Snap(dir, res + "7e_resumed_card");
    }

    IEnumerator Film(string dir, string name, float seconds, bool logTea = false)
    {
        float end = Time.time + seconds;
        int n = 0;
        while (Time.time < end)
        {
            ScreenCapture.CaptureScreenshot(Path.Combine(dir, name + "_" + n.ToString("00") + ".png"));
            n++;
            float next = Time.time + 0.3f;
            while (Time.time < next)
            {
                yield return null;
                if (logTea && Me != null) Debug.Log("[tea] " + Time.time.ToString("0.000") + " " + Me.Tea.ToString("0.0000") + " held " + Me.HoldsGlass);
            }
        }
    }
}
