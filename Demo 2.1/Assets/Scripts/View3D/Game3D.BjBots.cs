using System.Collections;
using System.Collections.Generic;
using System.Text;
using UnityEngine;
using PokerDemo.Core;

/// <summary>
/// Blackjack with two bots at the table (rules in Core: BlackjackBot). Slots: 0 you, 1 the dealer (as when you play alone),
/// 2 and 3 the bots, left and right. The bots play before you; the dealer plays last.
/// </summary>
public partial class Game3D
{
    static readonly float[] BjBotAngles = { 270f, 90f, 160f, 20f };

    /// <summary>The first question after "Blackjack" on the menu; then the city wheel.</summary>
    void AskBlackjackKind()
    {
        Ask(Sq.BjChoiceTitle, Sq.BjChoiceBody, Sq.BjSolo, Btn.Primary, delegate { _bjBots = false; OpenWheel(false); },
            Sq.BjVsBots, delegate { _bjBots = true; OpenWheel(false); });
    }

    /// <summary>In the tour the first two opponents of that city (the same people as in poker).</summary>
    string[] BjBotNames()
    {
        if (!_bjBots) return new string[0];
        if (_bjStage < 0) return new[] { "Agim", "Elira" };
        string[] city = Tournament.Stages[_bjStage].BotNames;
        return new[] { city[0], city[1] };
    }

    void BuildBjSeats()
    {
        var names = new List<string> { "Ti", "Krupieri" };
        foreach (BlackjackBot b in _bt.Bots) names.Add(b.Name);
        BuildSeats(names.ToArray(), _bt.Bots.Count > 0 ? BjBotAngles : null);
    }

    /// <summary>The bots' chips and labels. settled: the round is over, so the bet is no longer on the table.</summary>
    void RefreshBjBots(bool settled)
    {
        for (int i = 0; i < _bt.Bots.Count; i++)
        {
            BlackjackBot b = _bt.Bots[i];
            int slot = i + 2, bet = settled ? 0 : b.Bet;
            SetPile(ref _betPile[slot], ref _betShown[slot], bet, BetPos(slot));
            SetPile(ref _stackPile[slot], ref _stackShown[slot], b.Chips - bet, Polar(i == 0 ? 132f : 48f, StackR, TableTop + 0.003f));
            string info = b.Chips + " " + Sq.Currency;
            if (b.InRound && _hole[slot].Count > 0) info = "Totali " + b.Total + "  ·  " + info;
            else if (b.Chips < BlackjackTable.MinBet) info = "pa lekë";
            _avatars[slot].SetInfo(info);
            if (!b.InRound && b.Chips < BlackjackTable.MinBet) _avatars[slot].SetMood(AvatarView.Mood.Out);
        }
    }

    void BjBotCard(int bot, int k)
    {
        int slot = bot + 2;
        float a = _angles[slot] * Mathf.Deg2Rad, yaw = YawToCenter(_angles[slot]);
        var along = new Vector3(Mathf.Sin(a), 0f, -Mathf.Cos(a));                        // to the right as this player sees it
        float gap = Mathf.Min(0.15f, 0.42f / Mathf.Max(1, k));                           // a long hand overlaps more: in a straight line it ran into the bot's chips
        CardView cv = CardView.Create(_tableRoot.transform, _bt.Bots[bot].Cards[k], DeckPos + Vector3.up * 0.02f, CardView.FaceDown(0f));
        _hole[slot].Add(cv);
        for (int i = k < 3 ? k : 0; i <= k; i++)          // from the fourth card on the others move closer together
        {
            Vector3 at = Polar(_angles[slot], CardR, CardY + i * 0.004f) + along * (i * gap - 0.15f);
            _hole[slot][i].Tween.Go(at, CardView.FaceUp(yaw), i == k ? 0.45f : 0.25f, 0f, i == k ? 0.5f : 0f);
        }
        Play(Sfx.Card, 0.7f);
    }

    /// <summary>Deals the bots their two cards, then each plays its hand.</summary>
    IEnumerator BjBotsPlay()
    {
        for (int k = 0; k < 2; k++)
            for (int i = 0; i < _bt.Bots.Count; i++)
            {
                if (!_bt.Bots[i].InRound) continue;
                BjBotCard(i, k);
                yield return Wait(0.2f);
            }
        RefreshBjBots(false);
        for (int i = 0; i < _bt.Bots.Count; i++)
        {
            BlackjackBot b = _bt.Bots[i];
            if (!b.InRound) continue;
            AvatarView av = _avatars[i + 2];
            if (b.IsNatural) { av.Say("Blackjack!", 2.5f); continue; }
            if (b.Done) continue;                       // the dealer has 21: nobody plays
            av.SetTurn(true);
            av.SetMood(AvatarView.Mood.Thinking);
            while (true)
            {
                yield return Wait(0.6f + (float)_fxRng.NextDouble() * 0.5f);
                BlackjackAdvice? act = _bt.BotStep(b);
                if (act == null) break;
                av.Say(act == BlackjackAdvice.Stand ? "Qëndroj" : act == BlackjackAdvice.Double ? "Dyfishoj!" : "Letër", 1.6f);
                if (act != BlackjackAdvice.Stand) BjBotCard(i, b.Cards.Count - 1);
                if (act == BlackjackAdvice.Double) Play(Sfx.Chip, 0.7f);
                RefreshBjBots(false);
                if (b.Done) break;
            }
            yield return Wait(0.5f);
            av.SetTurn(false);
            av.SetMood(b.Total > 21 ? AvatarView.Mood.Folded : AvatarView.Mood.Idle);
            if (b.Total > 21) av.Say("Mbi 21!", 2f);
            AddLog(b.Name + ": " + (b.Total > 21 ? "kaloi 21 me " : "qëndron me ") + b.Total + ".");
        }
    }

    void BjBotMoods()
    {
        for (int i = 0; i < _bt.Bots.Count; i++)
        {
            BlackjackBot b = _bt.Bots[i];
            if (!b.InRound) continue;
            AvatarView av = _avatars[i + 2];
            av.SetMood(b.Net > 0 ? AvatarView.Mood.Win : b.Net < 0 ? AvatarView.Mood.Lose : AvatarView.Mood.Idle);
            av.Say(b.Net > 0 ? "+" + b.Net : b.Net < 0 ? b.Net.ToString() : "Barazim", 3f);
            AddLog(b.Name + ": " + (b.Net > 0 ? "+" : "") + b.Net + " " + Sq.Currency + ".");
        }
    }

    /// <summary>Everybody at the table by lekë, most first.</summary>
    string BjRanking()
    {
        var all = new List<KeyValuePair<string, int>> { new KeyValuePair<string, int>("Ti", _bt.Chips) };
        foreach (BlackjackBot b in _bt.Bots)
        {
            int at = all.Count;
            while (at > 0 && all[at - 1].Value < b.Chips) at--;
            all.Insert(at, new KeyValuePair<string, int>(b.Name, b.Chips));
        }
        var sb = new StringBuilder("<b>" + Sq.Ranking + "</b>");
        for (int i = 0; i < all.Count; i++)
            sb.Append("\n" + (i + 1) + ". " + (all[i].Key == "Ti" ? "<b><color=#ffd76a>Ti</color></b>" : all[i].Key) + "  " + all[i].Value);
        return sb.ToString();
    }
}
