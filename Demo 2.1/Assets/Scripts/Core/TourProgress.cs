using System;

namespace PokerDemo.Core
{
    public enum TourState { Playing, Passed, Failed }

    /// <summary>What is saved between visits: the map (0-based), the stack the map started with, the stack after the last finished hand.</summary>
    public struct TourSave
    {
        public int Stage;
        public int StageStartStack;
        public int Stack;
    }

    /// <summary>
    /// The rules of "Turi i plotë": the player's chips carry over from map to map, the bots get fresh stacks from
    /// Tournament.Stages, and each map is passed when the player's stack reaches its target.
    /// </summary>
    public static class TourProgress
    {
        public const int StartStack = FreePlaySession.StartStack;

        // Tune here. Each target must be above the previous one (so it is never reached on arrival)
        // and below previous target + 3 bot stacks (so it is reachable). Simulated 2000 tours with SmartBot in the player's seat:
        // 55-81% of attempts pass a map, 9-21 hands per attempt, 5-11% of maps start already at the target (a big carried stack).
        static readonly int[] Targets = { 300, 600, 900, 1250, 1600, 2000, 2500 };

        public static int StageCount { get { return Tournament.Stages.Length; } }

        public static int TargetFor(int stage) { return Targets[stage]; }

        public static FreePlaySession StartStage(int stage, int playerStack, int seed)
        {
            FreePlaySession fp = Tournament.StartStage(stage, seed);
            fp.Players[0].Stack = playerStack;
            return fp;
        }

        /// <summary>Checked after each finished hand. Busting all bots also passes: habit purchases can leave the table short of the target.</summary>
        public static TourState StateOf(FreePlaySession fp, int stage)
        {
            if (fp.HumanIsOut) return TourState.Failed;
            if (fp.Players[0].Stack >= TargetFor(stage) || fp.BotsAllOut) return TourState.Passed;
            return TourState.Playing;
        }

        const string Version = "v1";

        public static string Encode(TourSave s)
        {
            return Version + "|" + s.Stage + "|" + s.StageStartStack + "|" + s.Stack;
        }

        /// <summary>Reads a saved string; anything malformed or out of range is rejected, so a bad save just means "no save".</summary>
        public static bool TryDecode(string text, out TourSave save)
        {
            save = default(TourSave);
            if (string.IsNullOrEmpty(text)) return false;
            string[] p = text.Split('|');
            if (p.Length != 4 || p[0] != Version) return false;
            int stage, start, stack;
            if (!int.TryParse(p[1], out stage) || !int.TryParse(p[2], out start) || !int.TryParse(p[3], out stack)) return false;
            if (stage < 0 || stage >= StageCount || start <= 0 || stack <= 0) return false;
            save = new TourSave { Stage = stage, StageStartStack = start, Stack = stack };
            return true;
        }
    }
}
