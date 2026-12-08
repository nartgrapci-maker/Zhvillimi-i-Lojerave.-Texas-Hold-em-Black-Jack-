using UnityEngine;
using PokerDemo.Core;

/// <summary>
/// "Turi i plotë": the player's chips carry over from map to map (rules and the save string in Core: TourProgress).
/// Here only the PlayerPrefs side: the tour is saved when a map starts and after every hand, and offered back on the next visit.
/// </summary>
public partial class Game3D
{
    const string TourKey = "turi_i_plote";      // value: TourProgress.Encode, e.g. "v1|2|640|715"

    int _tourStart;                             // the stack the player brought to the current map
    TourState _tourState;

    static void SaveTour(int stage, int startStack, int stack)
    {
        PlayerPrefs.SetString(TourKey, TourProgress.Encode(new TourSave { Stage = stage, StageStartStack = startStack, Stack = stack }));
        PlayerPrefs.Save();                     // WebGL: writes to the browser's IndexedDB now, not only when the page closes
    }

    static void ClearTour()
    {
        PlayerPrefs.DeleteKey(TourKey);
        PlayerPrefs.Save();
    }

    static bool LoadTour(out TourSave save) { return TourProgress.TryDecode(PlayerPrefs.GetString(TourKey, ""), out save); }

    /// <summary>"Turi i plotë" on the wheel: with a saved tour, ask first.</summary>
    void StartTournament()
    {
        TourSave s;
        if (!LoadTour(out s)) { NewTour(); return; }
        Ask(Sq.TourTitle, Sq.ResumeTourBody(s.Stage, s.Stack, TourProgress.TargetFor(s.Stage)),
            Sq.ResumeTour(s.Stage, s.Stack), Btn.Primary, delegate { StartStage(s.Stage, s.StageStartStack, s.Stack); },
            Sq.NewTour, delegate { NewTour(); });
    }

    void NewTour() { StartStage(0, TourProgress.StartStack, TourProgress.StartStack); }

    void RestartMap() { StartStage(_stage, _tourStart, _tourStart); }

    /// <summary>After each finished hand: passed, failed or still playing, and the save follows.</summary>
    void AfterTourHand()
    {
        _tourState = TourProgress.StateOf(_fp, _stage);
        int stack = _fp.Players[0].Stack;
        if (_tourState == TourState.Playing) SaveTour(_stage, _tourStart, stack);
        else if (_tourState == TourState.Failed) SaveTour(_stage, _tourStart, _tourStart);     // coming back means trying this map again
        else if (_stage >= TourProgress.StageCount - 1) ClearTour();                          // champion: nothing left to resume
        else SaveTour(_stage + 1, stack, stack);
    }

    void AskRestartMap()
    {
        Ask(Sq.RestartMap, Sq.RestartMapBody(_stage, _tourStart, TourProgress.TargetFor(_stage)),
            Sq.Yes, Btn.Danger, delegate { RestartMap(); }, Sq.Back, null);
    }

    void AskRestartTour()
    {
        Ask(Sq.RestartTour, Sq.RestartTourBody(TourProgress.StartStack, TourProgress.TargetFor(0)),
            Sq.Yes, Btn.Danger, delegate { NewTour(); }, Sq.Back, null);
    }
}
