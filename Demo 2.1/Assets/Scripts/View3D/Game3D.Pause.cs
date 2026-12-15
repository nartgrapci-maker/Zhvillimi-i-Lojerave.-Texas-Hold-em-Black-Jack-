using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;
using PokerDemo.Core;

/// <summary>
/// Esc (or the Menu button) opens the Menu card, in sections: Loja (continue, a new session, back to the main menu, quit to the
/// desktop), Tavolina (music, speed, camera, view angle, centre, map), Zakonet (tea, cigarette, the log) and Turi (restart the map
/// or the whole tour, each confirmed on an in-game card). Over the main menu there is no "back to the menu"; in the browser there
/// is no "quit": a web page cannot close itself. "Seancë e re" first shows a short summary of the session, then starts over with a
/// fresh Game3D (see DemoApp). While the card is open the game stands still (Time.timeScale 0).
/// </summary>
public partial class Game3D
{
    GameObject _pausePanel, _pauseCard, _sessCard, _askPanel;
    bool _paused;
    float _timeScale0 = 1f;
    UiBtn _pauseContinue, _pauseNew, _pauseMenu, _pauseQuit, _sessGo, _sessBack, _pRestartMap, _pRestartTour, _askA, _askB, _askX;
    Text _sessText, _pTourText, _askTitle, _askText;
    UnityAction _askOnA, _askOnB;

    bool AskOpen { get { return _askPanel != null && _askPanel.activeSelf; } }

    bool EscPressed()
    {
#if ENABLE_LEGACY_INPUT_MANAGER
        return Input.GetKeyDown(KeyCode.Escape);
#elif ENABLE_INPUT_SYSTEM
        var kb = UnityEngine.InputSystem.Keyboard.current;
        return kb != null && kb.escapeKey.wasPressedThisFrame;
#else
        return false;
#endif
    }

    void TogglePause() { SetPaused(!_paused); }

    void SetPaused(bool on)
    {
        if (on == _paused) return;
        _paused = on;
        if (on) _timeScale0 = Time.timeScale > 0f ? Time.timeScale : 1f;
        Time.timeScale = on ? 0f : _timeScale0;
        if (_pausePanel == null) return;
        _pausePanel.SetActive(on);
        ShowSessionEnd(false);
        RefreshHud();
        if (!on) return;
        // over the main menu there is no menu to go back to; in the browser there is nothing to quit to
        _pauseMenu.Go.SetActive(_mode != Mode.Menu);
#if UNITY_WEBGL && !UNITY_EDITOR
        _pauseQuit.Go.SetActive(false);
#endif
        float y = R1;                     // the visible game buttons stack down from under their heading
        foreach (UiBtn b in new[] { _pauseContinue, _pauseNew, _pauseMenu, _pauseQuit })
        {
            if (!b.Go.activeSelf) continue;
            var rt = (RectTransform)b.Go.transform;
            rt.anchorMin = V(0.04f, y);
            rt.anchorMax = V(0.36f, y + RowH);
            y -= RowStep;
        }
    }

    /// <summary>Swaps the pause card for the end-of-session summary (or back).</summary>
    void ShowSessionEnd(bool on)
    {
        _pauseCard.SetActive(!on);
        _sessCard.SetActive(on);
        if (on) _sessText.text = Sq.SessionSummary(_sessPoker, _sessBj, _sessNet);
        ClearSelection();                 // Tab starts fresh on the card; closing it leaves nothing selected behind
    }

    /// <summary>Ends this session: Close() puts the scene back, then DemoApp opens a new Game3D, so nothing of this one survives.</summary>
    void NewSession()
    {
        _onExit = _onNewSession;
        Close();
    }

    void QuitApp()
    {
        SetPaused(false);
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    // rows of the Menu card (fractions of the card): 58 px buttons, 72 px apart
    const float RowH = 0.144f, RowStep = 0.179f, R1 = 0.65f;

    void BuildPausePanel(Transform h)
    {
        // a dark layer over everything (it also stops clicks reaching the buttons below), with a card in the middle
        Image dim = NewPanel(h, "Pause", V(0f, 0f), V(1f, 1f), new Color(0f, 0f, 0f, 0.85f));
        dim.raycastTarget = true;
        _pausePanel = dim.gameObject;
        const Btn P = Btn.Primary, S = Btn.Secondary, D = Btn.Danger;

        Transform c = PauseCard(_pausePanel.transform, "PauseCard", "<b>" + Sq.PauseTitle + "</b>", V(0.20f, 0.22f), V(0.80f, 0.78f), out _pauseCard);
        float r2 = R1 - RowStep, r4 = R1 - 3f * RowStep;
        // Loja (the rows are placed again in SetPaused, without the buttons that are hidden)
        Heading(c, Sq.SecGame, V(0.04f, 0.80f), V(0.36f, 0.875f));
        _pauseContinue = NewButton(c, Sq.Continue, V(0.04f, R1), V(0.36f, R1 + RowH), delegate { SetPaused(false); }, P, 18);
        _pauseNew = NewButton(c, Sq.NewSession, V(0.04f, r2), V(0.36f, r2 + RowH), delegate { ShowSessionEnd(true); }, S, 17);
        _pauseMenu = NewButton(c, Sq.ToMainMenu, V(0.04f, r2 - RowStep), V(0.36f, r2 - RowStep + RowH), delegate { SetPaused(false); ShowMenu(); }, S, 17);
        _pauseQuit = NewButton(c, Sq.QuitApp, V(0.04f, r4), V(0.36f, r4 + RowH), delegate { QuitApp(); }, D, 17);

        // Tavolina: a 3 x 2 grid
        Heading(c, Sq.SecTable, V(0.40f, 0.80f), V(0.96f, 0.875f));
        float[] x = { 0.40f, 0.591f, 0.782f };
        const float w = 0.178f;
        _topMusic = NewButton(c, "Muzika", V(x[0], R1), V(x[0] + w, R1 + RowH), delegate { ToggleMusic(); }, S, 15);
        _topSpeed = NewButton(c, Sq.Speed, V(x[1], R1), V(x[1] + w, R1 + RowH), delegate { ToggleSpeed(); }, S, 15);
        _topView = NewButton(c, Sq.Camera, V(x[2], R1), V(x[2] + w, R1 + RowH), delegate { ToggleView(); }, S, 15);
        _topFov = NewButton(c, "Pamja", V(x[0], r2), V(x[0] + w, r2 + RowH), delegate { CycleFov(); }, S, 15);
        _topCenter = NewButton(c, Sq.CenterView, V(x[1], r2), V(x[1] + w, r2 + RowH), delegate { CenterLook(); }, S, 15);
        _topMap = NewButton(c, Sq.MapBtn, V(x[2], r2), V(x[2] + w, r2 + RowH), delegate { StepMap(1); }, S, 15);

        // Turi (the habits and the log are on the game screen, bottom left)
        Heading(c, Sq.SecTour, V(0.40f, 0.37f), V(0.96f, 0.445f));
        _pTourText = NewLabel(c, "TourText", V(0.40f, 0.29f), V(0.96f, 0.375f), 14, TextAnchor.MiddleLeft);
        _pTourText.color = new Color(0.96f, 0.9f, 0.78f);
        _pRestartMap = NewButton(c, Sq.RestartMap, V(0.40f, r4), V(0.67f, r4 + RowH), delegate { AskRestartMap(); }, S, 16);
        _pRestartTour = NewButton(c, Sq.RestartTour, V(0.69f, r4), V(0.96f, r4 + RowH), delegate { AskRestartTour(); }, D, 16);

        Transform s = PauseCard(_pausePanel.transform, "SessionCard", "<b>" + Sq.SessionOverTitle + "</b>", V(0.33f, 0.22f), V(0.67f, 0.78f), out _sessCard);
        _sessText = NewLabel(s, "Summary", V(0.06f, 0.42f), V(0.94f, 0.80f), 17, TextAnchor.MiddleCenter);
        _sessText.color = new Color(0.96f, 0.9f, 0.78f);
        _sessGo = NewButton(s, Sq.StartNewSession, V(0.08f, 0.22f), V(0.92f, 0.36f), delegate { NewSession(); }, P, 18);
        _sessBack = NewButton(s, Sq.Back, V(0.08f, 0.05f), V(0.92f, 0.19f), delegate { ShowSessionEnd(false); }, S, 18);
        _sessCard.SetActive(false);
        _pausePanel.SetActive(false);

        // the question card (resume the tour, restart a map...): over everything, also over the pause card
        Image askDim = NewPanel(h, "Ask", V(0f, 0f), V(1f, 1f), new Color(0f, 0f, 0f, 0.85f));
        askDim.raycastTarget = true;
        _askPanel = askDim.gameObject;
        GameObject askCard;
        Transform a = PauseCard(_askPanel.transform, "AskCard", "", V(0.31f, 0.22f), V(0.69f, 0.78f), out askCard);
        _askTitle = a.Find("Title").GetComponent<Text>();
        _askText = NewLabel(a, "Body", V(0.06f, 0.40f), V(0.94f, 0.80f), 17, TextAnchor.MiddleCenter);
        _askText.color = new Color(0.96f, 0.9f, 0.78f);
        _askA = NewButton(a, "A", V(0.08f, 0.22f), V(0.92f, 0.36f), delegate { AnswerAsk(_askOnA); }, P, 18);
        _askB = NewButton(a, "B", V(0.08f, 0.05f), V(0.92f, 0.19f), delegate { AnswerAsk(_askOnB); }, S, 18);
        _askX = NewButton(a, "×", V(0.895f, 0.885f), V(0.98f, 0.98f), delegate { CloseAsk(); }, S, 16);      // like Esc: back to whatever was open
        _askPanel.SetActive(false);
    }

    /// <summary>A question on an in-game card (no OS dialog). onB null = the second button only closes the card.</summary>
    void Ask(string title, string body, string a, Btn aKind, UnityAction onA, string b, UnityAction onB)
    {
        if (_askPanel == null) { if (onA != null) onA(); return; }
        _askTitle.text = "<b>" + title + "</b>";
        _askText.text = body;
        _askA.T.text = a;
        _askB.T.text = b;
        // the first answer's colour says what it is: gold = go on, red = something is lost
        _askA.Go.GetComponent<Image>().color = aKind == Btn.Danger ? RedBtn : GoldBtn;
        _askA.T.color = aKind == Btn.Danger ? new Color(0.98f, 0.93f, 0.82f) : new Color(0.16f, 0.06f, 0.03f);
        _askOnA = onA;
        _askOnB = onB;
        _askPanel.SetActive(true);
        ClearSelection();
    }

    void AnswerAsk(UnityAction then)
    {
        CloseAsk();
        if (then == null) return;          // "Kthehu": back to whatever was open
        SetPaused(false);
        then();
    }

    void CloseAsk()
    {
        if (_askPanel != null) _askPanel.SetActive(false);
        ClearSelection();
    }

    /// <summary>The Turi section of the Menu card: only active during the tour.</summary>
    void RefreshPauseTour()
    {
        if (_pRestartMap == null) return;
        bool tour = _mode == Mode.Tournament && _fp != null;
        _pRestartMap.B.interactable = tour;
        _pRestartTour.B.interactable = tour;
        _pTourText.text = tour
            ? "Harta " + (_stage + 1) + " nga " + TourProgress.StageCount + ": " + Sq.Cities[_stage].Name
            : "Vetëm gjatë turit të plotë të pokerit.";
    }

    /// <summary>The dark card with a gold frame and a title, shared by the pause card, the session summary and the questions.</summary>
    Transform PauseCard(Transform parent, string name, string titleText, Vector2 aMin, Vector2 aMax, out GameObject go)
    {
        Image card = NewPanel(parent, name, aMin, aMax, new Color(0.06f, 0.025f, 0.035f, 1f));
        card.raycastTarget = true;
        Transform c = card.transform;
        Gold(c, V(0f, 0f), V(1f, 0.006f)); Gold(c, V(0f, 0.994f), V(1f, 1f)); Gold(c, V(0f, 0f), V(0.004f, 1f)); Gold(c, V(0.996f, 0f), V(1f, 1f));
        Text title = NewLabel(c, "Title", V(0.05f, 0.87f), V(0.95f, 0.98f), 26, TextAnchor.MiddleCenter);
        title.text = titleText;
        title.color = new Color(0.95f, 0.78f, 0.35f);
        go = card.gameObject;
        return c;
    }
}
