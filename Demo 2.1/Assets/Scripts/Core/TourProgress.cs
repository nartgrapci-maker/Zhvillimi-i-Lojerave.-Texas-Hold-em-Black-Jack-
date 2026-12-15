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
        const int MaxStack = 1000000;       // far above anything the tour can give: only an edited save has more, and it could overflow the pot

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
            if (stage < 0 || stage >= StageCount || start <= 0 || stack <= 0 || start > MaxStack || stack > MaxStack) return false;
            save = new TourSave { Stage = stage, StageStartStack = start, Stack = stack };
            return true;
        }

        /// <summary>The Blackjack tour: "b1|city|your chips", then the chips of each bot at the table.</summary>
        public static string EncodeBj(int stage, int chips, params int[] bots)
        {
            string s = BjVersion + "|" + stage + "|" + chips;
            foreach (int b in bots) s += "|" + b;
            return s;
        }

        const string BjVersion = "b1";

        /// <summary>As strict as TryDecode. A bot may be out of chips, the player not.</summary>
        public static bool TryDecodeBj(string text, int botCount, out int stage, out int chips, out int[] bots)
        {
            stage = chips = 0;
            bots = new int[botCount];
            if (string.IsNullOrEmpty(text)) return false;
            string[] p = text.Split('|');
            if (p.Length != 3 + botCount || p[0] != BjVersion) return false;
            if (!int.TryParse(p[1], out stage) || !int.TryParse(p[2], out chips)) return false;
            if (stage < 0 || stage >= StageCount || chips < BlackjackTable.MinBet || chips > MaxStack) return false;
            for (int i = 0; i < botCount; i++)
                if (!int.TryParse(p[3 + i], out bots[i]) || bots[i] < 0 || bots[i] > MaxStack) return false;
            return true;
        }
    }
}
