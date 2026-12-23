using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>What goes on in a land: nothing, a push that was announced, or a push that runs.</summary>
    public enum TurfPhase { Quiet = 0, Warned = 1, Pushed = 2 }

    /// <summary>What happened in the book.</summary>
    public enum TurfEventKind { Warned, PushStarted, PushBroken, Taken }

    /// <summary>One thing that happened to one land.</summary>
    public struct TurfEvent
    {
        /// <summary>What happened.</summary>
        public TurfEventKind Kind;
        /// <summary>The land it happened to.</summary>
        public int Land;
        /// <summary>The syndicate that pushed, or the new owner of a taken land.</summary>
        public int By;
        /// <summary>Who held the land before.</summary>
        public int From;
        /// <summary>True when the player's own hands decided it.</summary>
        public bool ByPlayer;
    }

    /// <summary>One land's present.</summary>
    public sealed class TurfState
    {
        /// <summary>A Gangs id, TurfRules.Player or TurfRules.Nobody.</summary>
        public int Owner = TurfRules.Nobody;
        /// <summary>0 to 100. At 0 it falls.</summary>
        public float Strength;
        /// <summary>Quiet, warned or pushed.</summary>
        public TurfPhase Phase;
        /// <summary>Who is coming, or -1.</summary>
        public int Pusher = TurfRules.Nobody;
        /// <summary>Hours left of the warning or the push; how hard the push hits; hours of peace left.</summary>
        public float Left, Force, Rest;
    }

    /// <summary>
    /// The book of who holds which street. It moves only by in-game hours that the game hands it, so it stands still in a
    /// story mission. Seeded: the same seed and the same hours give the same city. The player's land is never touched
    /// without a warning two hours ahead, and losing it takes no money he already earned. Engine-free, tested offline.
    /// </summary>
    public sealed partial class TurfBook
    {
        /// <summary>How many news lines are kept.</summary>
        public const int NewsLines = 8;
        private const float Step = 0.25f;

        private readonly int _seed;
        private readonly TurfState[] _states = new TurfState[TurfMap.All.Length];
        private readonly List<int> _who = new List<int>(), _where = new List<int>();
        private readonly List<float> _weights = new List<float>();
        private readonly int[] _rivals;
        private int _serial;
        private float _wait, _peace;

        /// <summary>Money that waits for the player.</summary>
        public float Pot { get; private set; }
        /// <summary>Lands the player ever took.</summary>
        public int Won { get; private set; }
        /// <summary>The newest lines first.</summary>
        public readonly List<string> News = new List<string>();
        /// <summary>In-game hours of the news lines.</summary>
        public readonly List<float> NewsHours = new List<float>();
        /// <summary>The in-game hour that new news lines carry.</summary>
        public float Hour;

        /// <summary>A fresh city. Rivals: for each syndicate the one it hates (or -1); may be null.</summary>
        public TurfBook(int seed, int[] rivals)
        {
            _seed = seed;
            _rivals = rivals;
            for (int i = 0; i < _states.Length; i++) _states[i] = new TurfState();
            Reset();
        }

        /// <summary>Everybody at home again (new game).</summary>
        public void Reset()
        {
            for (int i = 0; i < _states.Length; i++)
            {
                TurfState s = _states[i];
                s.Owner = TurfMap.All[i].Home;
                s.Phase = TurfPhase.Quiet;
                s.Pusher = TurfRules.Nobody;
                s.Left = s.Force = s.Rest = 0f;
            }
            for (int i = 0; i < _states.Length; i++)
            {
                WarRandom dice = WarRandom.For(_seed, 9810, i);
                _states[i].Strength = TurfRules.HoldCap(_states[i].Owner, LandsOf(_states[i].Owner)) - (_states[i].Owner >= 0 ? 14f * dice.Value() : 0f);
            }
            _serial = 0;
            _wait = 1.5f;
            _peace = 0f;
            Pot = 0f;
            Won = 0;
            News.Clear();
            NewsHours.Clear();
        }

        /// <summary>How many lands there are.</summary>
        public int Count { get { return _states.Length; } }

        /// <summary>One land's present; null for -1.</summary>
        public TurfState State(int land) { return land >= 0 && land < _states.Length ? _states[land] : null; }

        /// <summary>Who holds a land; nobody on neutral ground.</summary>
        public int Owner(int land) { return land >= 0 && land < _states.Length ? _states[land].Owner : TurfRules.Nobody; }

        /// <summary>How many lands somebody holds.</summary>
        public int LandsOf(int owner)
        {
            int n = 0;
            for (int i = 0; i < _states.Length; i++) if (_states[i].Owner == owner) n++;
            return n;
        }

        /// <summary>The most lands one syndicate or the player holds.</summary>
        public int Most()
        {
            int most = 0;
            for (int o = 0; o <= TurfRules.Player; o++) most = Mathf.Max(most, LandsOf(o));
            return most;
        }

        /// <summary>What the player's streets pay on one game day, with the cap.</summary>
        public int DayIncome()
        {
            float sum = 0f;
            for (int i = 0; i < _states.Length; i++) if (_states[i].Owner == TurfRules.Player) sum += TurfRules.DayIncome(TurfMap.All[i].Income, _states[i].Strength);
            return Mathf.RoundToInt(Mathf.Min(TurfRules.DayCap, sum));
        }

        /// <summary>Takes the waiting money out of the pot.</summary>
        public int Collect()
        {
            int all = Mathf.FloorToInt(Pot);
            Pot -= all;
            return all;
        }

        // ================================================================== the clock

        /// <summary>
        /// Lets some in-game hours pass. A long jump (sleeping) moves the syndicates but never the player's land: a warning
        /// he slept through would be none.
        /// </summary>
        public void Advance(float hours, List<TurfEvent> events)
        {
            bool jump = hours > 1f;
            float left = Mathf.Min(hours, 48f);
            while (left > 0.0001f)
            {
                float dt = Mathf.Min(Step, left);
                left -= dt;
                Tick(dt, jump, events);
            }
        }

        private void Tick(float dt, bool holdPlayer, List<TurfEvent> events)
        {
            Pot = Mathf.Max(Pot, Mathf.Min(TurfRules.PotCap, Pot + DayIncome() * dt / 24f));
            if (!holdPlayer) _peace = Mathf.Max(0f, _peace - dt);
            int running = 0;
            for (int i = 0; i < _states.Length; i++)
            {
                TurfState s = _states[i];
                bool held = holdPlayer && s.Owner == TurfRules.Player;
                s.Rest = Mathf.Max(0f, s.Rest - dt);
                if (s.Phase == TurfPhase.Quiet || held)
                {
                    s.Strength = TurfRules.Settle(s.Strength, TurfRules.HoldCap(s.Owner, LandsOf(s.Owner)), dt);
                    if (s.Phase != TurfPhase.Quiet) running++;
                    continue;
                }
                running++;
                s.Left -= dt;
                if (s.Phase == TurfPhase.Warned)
                {
                    if (s.Left <= 0f) Begin(i, events);
                    continue;
                }
                s.Strength = Mathf.Max(0f, s.Strength - s.Force * dt);
                if (s.Strength <= 0f) Take(i, s.Pusher, false, events);
                else if (s.Left <= 0f) Break(i, false, events);
            }
            _wait -= dt;
            if (_wait > 0f || running >= TurfRules.MaxPushes) return;
            WarRandom dice = Dice();
            _wait = dice.Range(TurfRules.WaitMin, TurfRules.WaitMax);
            Pick(dice, holdPlayer, events);
        }

        private WarRandom Dice() { return WarRandom.For(_seed, 9811, _serial++); }

        /// <summary>Picks who goes where. A syndicate without a street comes back for its home.</summary>
        private void Pick(WarRandom dice, bool holdPlayer, List<TurfEvent> events)
        {
            int most = Most();
            _who.Clear();
            for (int g = 0; g < TurfRules.Gangs; g++) _who.Add(g);
            while (_who.Count > 0)
            {
                _weights.Clear();
                for (int k = 0; k < _who.Count; k++)
                {
                    int lands = LandsOf(_who[k]);
                    _weights.Add(TurfRules.PusherWeight(lands, lands == most));
                }
                int pick = Weighted(dice);
                if (pick < 0) return;
                int gang = _who[pick];
                _who.RemoveAt(pick);
                Targets(gang, holdPlayer);
                int at = Weighted(dice);
                if (at < 0) continue;
                Send(gang, _where[at], dice, events);
                return;
            }
        }

        private void Targets(int gang, bool holdPlayer)
        {
            _where.Clear();
            _weights.Clear();
            bool homeless = LandsOf(gang) == 0;
            for (int i = 0; i < _states.Length; i++)
            {
                if (!CanPush(gang, i, homeless) || (holdPlayer && _states[i].Owner == TurfRules.Player)) continue;
                _where.Add(i);
                int owner = _states[i].Owner;
                _weights.Add(TurfRules.TargetWeight(_states[i].Strength, owner, owner == TurfRules.Nobody ? 0 : LandsOf(owner), IsRival(gang, owner)));
            }
        }

        private bool IsRival(int gang, int owner)
        {
            return _rivals != null && gang >= 0 && gang < _rivals.Length && owner >= 0 && _rivals[gang] == owner;
        }

        /// <summary>True when this syndicate may push this land now: a quiet neighbour, never somebody's last street, the player's land only after its peace.</summary>
        private bool CanPush(int gang, int land, bool homeless)
        {
            TurfState s = _states[land];
            if (s.Owner == gang || s.Phase != TurfPhase.Quiet || s.Rest > 0f) return false;
            if (s.Owner == TurfRules.Player) { if (_peace > 0f) return false; }
            else if (s.Owner != TurfRules.Nobody && LandsOf(s.Owner) <= 1) return false;
            if (homeless) return TurfMap.All[land].Home == gang;
            List<int> next = TurfMap.All[land].Neighbours;
            for (int k = 0; k < next.Count; k++) if (_states[next[k]].Owner == gang) return true;
            return false;
        }

        private void Send(int gang, int land, WarRandom dice, List<TurfEvent> events)
        {
            TurfState s = _states[land];
            s.Pusher = gang;
            s.Force = TurfRules.PushForce(dice.Value(), LandsOf(gang));
            if (s.Owner != TurfRules.Player)
            {
                Begin(land, events);
                return;
            }
            s.Phase = TurfPhase.Warned;
            s.Left = TurfRules.WarnHours;
            _peace = TurfRules.PlayerPeace;
            Tell(Name(gang) + " come for your " + TurfMap.All[land].Name + ".");
            Say(events, TurfEventKind.Warned, land, gang, s.Owner, false);
        }

        private void Begin(int land, List<TurfEvent> events)
        {
            TurfState s = _states[land];
            s.Phase = TurfPhase.Pushed;
            s.Left = TurfRules.PushHours;
            Say(events, TurfEventKind.PushStarted, land, s.Pusher, s.Owner, false);
        }

        private void Calm(TurfState s, float rest)
        {
            s.Phase = TurfPhase.Quiet;
            s.Pusher = TurfRules.Nobody;
            s.Left = s.Force = 0f;
            s.Rest = rest;
        }

        private void Break(int land, bool byPlayer, List<TurfEvent> events)
        {
            TurfState s = _states[land];
            int pusher = s.Pusher;
            Calm(s, TurfRules.RestHeld);
            s.Strength = Mathf.Min(100f, s.Strength + (byPlayer ? 20f : 8f));
            Tell(byPlayer ? "You stopped " + Name(pusher) + " at " + TurfMap.All[land].Name + "." : Name(pusher) + " failed at " + TurfMap.All[land].Name + ".");
            Say(events, TurfEventKind.PushBroken, land, pusher, s.Owner, byPlayer);
        }

        private void Take(int land, int owner, bool byPlayer, List<TurfEvent> events)
        {
            TurfState s = _states[land];
            int from = s.Owner;
            Calm(s, TurfRules.RestTaken);
            s.Owner = owner;
            s.Strength = owner == TurfRules.Player ? TurfRules.PlayerTakes : TurfRules.TakenStrength;
            string name = TurfMap.All[land].Name;
            if (owner == TurfRules.Player)
            {
                Won++;
                _peace = Mathf.Max(_peace, TurfRules.PlayerPeace * 0.5f);
                Tell("You took " + name + (from >= 0 ? " from " + Name(from) : "") + ".");
            }
            else Tell(Name(owner) + " took " + name + (from == TurfRules.Player ? " from you" : from >= 0 ? " from " + Name(from) : "") + ".");
            Say(events, TurfEventKind.Taken, land, owner, from, byPlayer);
        }

        // ================================================================== the player's part

        /// <summary>
        /// The player beat somebody's person in a land. People of the owner cost the land strength, and at zero it is his.
        /// People of the pushing syndicate cost the push its force, and at zero it breaks.
        /// </summary>
        public bool Kill(int land, int gang, int weight, List<TurfEvent> events)
        {
            TurfState s = State(land);
            if (s == null || gang < 0 || gang >= TurfRules.Gangs || weight <= 0) return false;
            if (s.Phase == TurfPhase.Pushed && s.Pusher == gang)
            {
                s.Force -= TurfRules.KillPusher * weight;
                s.Strength = Mathf.Min(100f, s.Strength + TurfRules.KillPusher * weight);
                if (s.Force <= 0f) Break(land, true, events);
                return true;
            }
            if (s.Owner != gang) return false;
            s.Strength = Mathf.Max(0f, s.Strength - TurfRules.KillOwner * weight);
            if (s.Strength <= 0f) Take(land, TurfRules.Player, true, events);
            return true;
        }

        /// <summary>
        /// A street fight near the player needs a reason: the push that already runs in this land, or a new one by a
        /// neighbour. Defender is the owner; on empty land it is a second syndicate that wants it too. False when nobody can.
        /// The player's own land is only fought over when its announced push has begun.
        /// </summary>
        public bool Stage(int land, out int pusher, out int defender, List<TurfEvent> events)
        {
            pusher = defender = TurfRules.Nobody;
            TurfState s = State(land);
            if (s == null || s.Phase == TurfPhase.Warned) return false;
            WarRandom dice = Dice();
            if (s.Phase == TurfPhase.Quiet)
            {
                if (s.Owner == TurfRules.Player || s.Rest > 0f) return false;
                _who.Clear();
                _weights.Clear();
                for (int g = 0; g < TurfRules.Gangs; g++)
                {
                    if (!CanPush(g, land, LandsOf(g) == 0)) continue;
                    _who.Add(g);
                    _weights.Add((IsRival(g, s.Owner) ? 2f : 1f) / (1f + LandsOf(g)));
                }
                int pick = Weighted(dice);
                if (pick < 0) return false;
                Send(_who[pick], land, dice, events);
            }
            pusher = s.Pusher;
            defender = s.Owner;
            if (defender == TurfRules.Nobody)
            {
                _who.Clear();
                _weights.Clear();
                for (int g = 0; g < TurfRules.Gangs; g++)
                {
                    if (g == pusher) continue;
                    _who.Add(g);
                    _weights.Add((IsRival(pusher, g) ? 3f : 1f) * (CanPushFrom(g, land) ? 4f : 1f));
                }
                defender = _who[Weighted(dice)];
            }
            return pusher >= 0 && pusher != defender;
        }

        private bool CanPushFrom(int gang, int land)
        {
            List<int> next = TurfMap.All[land].Neighbours;
            for (int k = 0; k < next.Count; k++) if (_states[next[k]].Owner == gang) return true;
            return false;
        }

        /// <summary>A street fight ended: winner takes the land, or the push breaks when the owner won. ByPlayer: he decided it.</summary>
        public void Settle(int land, int winner, bool byPlayer, List<TurfEvent> events)
        {
            TurfState s = State(land);
            // The player's land never falls in a street fight, only to an announced push that runs its time.
            if (s == null || winner < 0 || (s.Owner == TurfRules.Player && winner != TurfRules.Player)) return;
            if (winner != s.Owner)
            {
                Take(land, winner, byPlayer, events);
                s.Strength = Mathf.Max(s.Strength, 40f);
            }
            else if (s.Phase == TurfPhase.Pushed) Break(land, byPlayer, events);
        }

        /// <summary>While people really fight in the street, the clock does not decide this land.</summary>
        public void KeepOpen(int land)
        {
            TurfState s = State(land);
            if (s == null || s.Phase != TurfPhase.Pushed) return;
            s.Left = Mathf.Max(s.Left, 0.4f);
            s.Strength = Mathf.Max(s.Strength, 6f);
        }

        /// <summary>Debug: an announced push begins now; a quiet land of the player's is pushed by a neighbour first.</summary>
        public void Rush(int land, List<TurfEvent> events)
        {
            TurfState s = State(land);
            if (s == null) return;
            for (int g = 0; g < TurfRules.Gangs && s.Phase == TurfPhase.Quiet; g++) if (CanPushFrom(g, land)) Force(land, g, null);
            if (s.Phase == TurfPhase.Warned) Begin(land, events);
        }

        /// <summary>Debug and tests: hands a land over at once.</summary>
        public void Give(int land, int owner, float strength)
        {
            TurfState s = State(land);
            if (s == null) return;
            Calm(s, 0f);
            s.Owner = owner;
            s.Strength = Mathf.Clamp(strength, 0f, 100f);
        }

        /// <summary>Debug and tests: a syndicate comes for a land now (the player's land is warned first).</summary>
        public bool Force(int land, int gang, List<TurfEvent> events)
        {
            TurfState s = State(land);
            if (s == null || s.Phase != TurfPhase.Quiet || s.Owner == gang || gang < 0 || gang >= TurfRules.Gangs) return false;
            Send(gang, land, Dice(), events);
            return true;
        }

        // ================================================================== helpers

        private int Weighted(WarRandom dice)
        {
            float sum = 0f;
            for (int i = 0; i < _weights.Count; i++) sum += _weights[i];
            if (sum <= 0f) return -1;
            float at = dice.Value() * sum;
            for (int i = 0; i < _weights.Count; i++)
            {
                at -= _weights[i];
                if (at < 0f && _weights[i] > 0f) return i;
            }
            for (int i = _weights.Count - 1; i >= 0; i--) if (_weights[i] > 0f) return i;
            return -1;
        }

        private static void Say(List<TurfEvent> events, TurfEventKind kind, int land, int by, int from, bool byPlayer)
        {
            if (events != null) events.Add(new TurfEvent { Kind = kind, Land = land, By = by, From = from, ByPlayer = byPlayer });
        }

        /// <summary>The name of an owner as the player reads it.</summary>
        public static string Name(int owner)
        {
            if (owner == TurfRules.Player) return "You";
            GangDef g = Gangs.Get(owner);
            return g != null ? g.Name : "Nobody";
        }

        private void Tell(string line)
        {
            News.Insert(0, line);
            NewsHours.Insert(0, Hour);
            while (News.Count > NewsLines)
            {
                News.RemoveAt(News.Count - 1);
                NewsHours.RemoveAt(NewsHours.Count - 1);
            }
        }
    }
}
