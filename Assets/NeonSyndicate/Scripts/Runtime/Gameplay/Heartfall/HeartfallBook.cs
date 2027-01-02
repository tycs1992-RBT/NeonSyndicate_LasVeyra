using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>What the book of a battle says has happened. Bodies, light, sound and words show it, nothing else.</summary>
    public enum HeartNews
    {
        ActBegins, SealBroke, WardFell, WaveCalled, WaveComes, WaveHeld, AnchorLost, AnchorFull, AnchorSings, PairComes, PairOpens, PairShuts,
        PairOne, PairFell, PartBroke, PhaseEnds, PhaseBegins, StringCut, HeartOpens, HeartShuts, RaceBegins, RaceLost, Down, Rose, Out, Back, Breath,
        Won, Lost, WaveTurns, WardensLeave
    }

    /// <summary>One thing the book says: what, and up to two numbers with it (an anchor, a part, a fighter).</summary>
    public struct HeartWord
    {
        public HeartNews What;
        public int A, B;
    }

    /// <summary>What a fighter of the battle is right now.</summary>
    public enum FighterState { Up, Down, Out }

    /// <summary>
    /// The book of one Heartfall: the act, its clocks, the seals, the anchors, the Wardens, the Titan, the Second Winds. It decides; whatever
    /// happens in the world comes in as a request ("fighter 2 struck this part for 120") and what it means goes out as a word
    /// (HeartWord). It knows no engine, no body and no place, and every choice comes from its own seeded dice, so the same requests give
    /// the same battle on every machine (Docs/TOGETHER.md, section 3).
    /// </summary>
    public sealed partial class HeartfallBook
    {
        public readonly int Seed, Tier, Fighters, Difficulty;
        /// <summary>How strong the gear of those who fight is (1 is a beginner). Enemy health follows it.</summary>
        public readonly float Might;

        public HeartAct Act { get; private set; }
        /// <summary>Seconds since the battle and since this act began.</summary>
        public float Clock { get; private set; }
        public float ActTime { get; private set; }
        /// <summary>The seconds each act took, by its number.</summary>
        public readonly float[] Took = new float[(int)HeartAct.Lost + 1];

        private readonly List<HeartWord> _words = new List<HeartWord>(16);
        private int _dice;

        public HeartfallBook(int seed, int tier, int fighters, int difficulty, float might)
        {
            Seed = seed;
            Tier = Mathf.Clamp(tier, 1, HeartfallRules.Tiers);
            Fighters = Mathf.Clamp(fighters, 1, HeartfallRules.MostFighters);
            Difficulty = difficulty;
            Might = Mathf.Max(0.5f, might);
            Who = new Fighter[Fighters];
            for (int i = 0; i < Fighters; i++) Who[i] = new Fighter { Share = 1f };
            Winds = HeartfallRules.SecondWinds;
            for (int i = 0; i < Seals.Length; i++) Seals[i] = SealFull = HeartfallRules.Seal(Tier, Fighters, Might);
            for (int i = 0; i < Anchors.Length; i++)
            {
                Anchors[i] = AnchorFull = HeartfallRules.Anchor(Tier, Fighters);
                _bitten[i] = -99f;
            }
        }

        // ------------------------------------------------------------------ words and dice

        /// <summary>The next word that nobody heard yet.</summary>
        public bool Hear(out HeartWord word)
        {
            word = default(HeartWord);
            if (_words.Count == 0) return false;
            word = _words[0];
            _words.RemoveAt(0);
            return true;
        }

        private void Say(HeartNews what, int a = 0, int b = 0) { _words.Add(new HeartWord { What = what, A = a, B = b }); }

        /// <summary>0 up to 1, from the seed and a counter.</summary>
        public float Roll()
        {
            unchecked
            {
                uint x = (uint)(Seed * 73856093) ^ (uint)(++_dice * 19349663);
                x ^= x >> 13;
                x *= 1274126177u;
                x ^= x >> 16;
                return (x & 0xFFFFFF) / 16777216f;
            }
        }

        public int Dice(int sides) { return Mathf.Clamp((int)(Roll() * sides), 0, Mathf.Max(0, sides - 1)); }

        // ------------------------------------------------------------------ the clock and the acts

        public bool Running { get { return Act >= HeartAct.Fall && Act <= HeartAct.Titan; } }

        public void Begin()
        {
            if (Act == HeartAct.None) Next(HeartAct.Fall);
        }

        private void Next(HeartAct act)
        {
            Took[(int)Act] = ActTime;
            Act = act;
            ActTime = 0f;
            _breathed = false;
            _lowFor = 0f;
            if (act == HeartAct.Won) Say(HeartNews.Won);
            else if (act == HeartAct.Lost) Say(HeartNews.Lost);
            else Say(HeartNews.ActBegins, (int)act);
            if (!Running) return;
            EverybodyBack();
            if (act == HeartAct.Storm) CallWave(1);
            if (act == HeartAct.Wardens) BringPair(0);
            if (act == HeartAct.Titan) RaiseTitan();
        }

        /// <summary>For the debug page and the test bot: jumps to an act.</summary>
        public void DebugAct(HeartAct act) { if (Running) Next(act); }
        /// <summary>For the debug page and the test bot: ends the Titan's phase, or cuts every string.</summary>
        public void DebugPhase() { if (Act == HeartAct.Titan && Shift <= 0f) EndPhase(); }
        public void DebugStrings() { for (int i = 0; i < 8; i++) CutString(i, 0); }

        /// <summary>Goes on by dt seconds.</summary>
        public void Tick(float dt)
        {
            if (!Running || dt <= 0f) return;
            Clock += dt;
            ActTime += dt;
            TickFighters(dt);
            if (!Running) return;
            switch (Act)
            {
                case HeartAct.Fall: TickFall(dt); break;
                case HeartAct.Storm: TickStorm(dt); break;
                case HeartAct.Wardens: TickWardens(dt); break;
                case HeartAct.Titan: TickTitan(dt); break;
            }
        }

        /// <summary>The battle is given up or nobody is left.</summary>
        public void GiveUp() { if (Running) Next(HeartAct.Lost); }

        // ------------------------------------------------------------------ act 1: the ward and its seals

        public readonly float[] Seals = new float[HeartfallRules.Seals];
        public readonly float SealFull;

        public int SealsLeft { get { int n = 0; for (int i = 0; i < Seals.Length; i++) if (Seals[i] > 0f) n++; return n; } }

        /// <summary>Somebody struck a seal. Gives back what it took.</summary>
        public float SealStruck(int i, float damage)
        {
            if (Act != HeartAct.Fall || i < 0 || i >= Seals.Length || Seals[i] <= 0f || !(damage > 0f)) return 0f;
            float took = Mathf.Min(Seals[i], Mathf.Min(damage, SealFull * 0.34f));
            Seals[i] -= took;
            if (Seals[i] <= 0.01f) BreakSeal(i);
            return took;
        }

        private void BreakSeal(int i)
        {
            Seals[i] = 0f;
            Say(HeartNews.SealBroke, i, SealsLeft);
            if (SealsLeft > 0) return;
            Say(HeartNews.WardFell);
            Next(HeartAct.Storm);
        }

        private void TickFall(float dt)
        {
            if (ActTime < HeartfallRules.FallSlow) return;
            for (int i = 0; i < Seals.Length && Act == HeartAct.Fall; i++)
            {
                if (Seals[i] <= 0f) continue;
                Seals[i] -= SealFull * dt / HeartfallRules.FallThins;
                if (Seals[i] <= 0f) BreakSeal(i);
            }
        }

        // ------------------------------------------------------------------ act 2: the anchors and the waves

        public enum WavePart { Call, Run, Breath }

        public readonly float[] Anchors = new float[HeartfallRules.Anchors];
        public readonly float AnchorFull;
        /// <summary>The wave that runs, from 1, and which part of it.</summary>
        public int Wave { get; private set; }
        public WavePart WaveIs { get; private set; }
        public float WaveTime { get; private set; }
        /// <summary>The anchors this wave goes for, as bits.</summary>
        public int WaveAims { get; private set; }
        public int WavesHeld { get; private set; }
        /// <summary>The light an anchor has gathered (1: it can sing), and how long ago it was bitten.</summary>
        public readonly float[] Charge = new float[HeartfallRules.Anchors];
        private readonly float[] _bitten = new float[HeartfallRules.Anchors];

        public bool Stands(int i) { return i >= 0 && i < Anchors.Length && Anchors[i] > 0f; }
        public int AnchorsStanding { get { int n = 0; for (int i = 0; i < Anchors.Length; i++) if (Anchors[i] > 0f) n++; return n; } }
        public int AnchorsLost { get { return Anchors.Length - AnchorsStanding; } }
        /// <summary>This anchor is full and waits for a hand.</summary>
        public bool MaySing(int i) { return Act == HeartAct.Storm && Stands(i) && Charge[i] >= 1f; }

        private void CallWave(int wave)
        {
            Wave = wave;
            WaveIs = WavePart.Call;
            WaveTime = 0f;
            WaveAims = Aims();
            Say(HeartNews.WaveCalled, wave, WaveAims);
            EverybodyBack();
        }

        /// <summary>Half of the wave has come: the rest runs at other anchors. Those that are out already stay where they are.</summary>
        public void TurnWave()
        {
            if (Act != HeartAct.Storm || WaveIs != WavePart.Run || WaveAims == 0) return;
            int next = Aims();
            if (next == 0 || next == WaveAims) return;
            _lastAims = WaveAims = next;
            Say(HeartNews.WaveTurns, Wave, WaveAims);
        }

        private int _lastAims;

        /// <summary>The anchors a wave runs at: never the same as the time before while others stand.</summary>
        private int Aims()
        {
            int bits = Draw(_lastAims);
            return _lastAims = bits;
        }

        private int Draw(int not)
        {
            int standing = AnchorsStanding;
            if (standing == 0) return 0;
            int want = HeartfallRules.IsFlood(Wave) ? standing : Mathf.Min(standing, HeartfallRules.AnchorsAtOnce(Fighters)), bits = 0;
            for (int n = 0; n < want; n++)
            {
                // First those that were left in peace the last time, then the others.
                int fresh = 0;
                for (int i = 0; i < Anchors.Length; i++) if (Stands(i) && ((bits | not) & (1 << i)) == 0) fresh++;
                int shut = fresh > 0 ? bits | not : bits, skip = Dice(fresh > 0 ? fresh : standing - n);
                for (int i = 0; i < Anchors.Length; i++)
                {
                    if (!Stands(i) || (shut & (1 << i)) != 0) continue;
                    if (skip-- > 0) continue;
                    bits |= 1 << i;
                    break;
                }
            }
            return bits;
        }

        /// <summary>Everybody of the running wave has fallen.</summary>
        public void WaveBeaten() { if (Act == HeartAct.Storm && WaveIs == WavePart.Run) EndWave(); }

        private void EndWave()
        {
            WavesHeld++;
            WaveIs = WavePart.Breath;
            WaveTime = 0f;
            Say(HeartNews.WaveHeld, Wave);
        }

        /// <summary>An enemy struck an anchor. Gives back what it took.</summary>
        public float AnchorStruck(int i, float damage)
        {
            if (Act != HeartAct.Storm || !Stands(i) || !(damage > 0f)) return 0f;
            float took = Mathf.Min(Anchors[i], Mathf.Min(damage, AnchorFull * 0.08f));
            Anchors[i] -= took;
            _bitten[i] = Clock;
            if (Anchors[i] > 0.01f) return took;
            Anchors[i] = Charge[i] = 0f;
            WaveAims &= ~(1 << i);
            Say(HeartNews.AnchorLost, i, AnchorsStanding);
            // The wave that felled it turns on the next one.
            if (WaveAims == 0) WaveAims = Aims();
            return took;
        }

        /// <summary>A fighter laid his hand on a full anchor: it sings, and mends a part of itself.</summary>
        public bool Sing(int fighter, int anchor)
        {
            if (!MaySing(anchor) || !IsUp(fighter)) return false;
            Charge[anchor] = 0f;
            Anchors[anchor] = Mathf.Min(AnchorFull, Anchors[anchor] + AnchorFull * HeartfallRules.SongHeals);
            Say(HeartNews.AnchorSings, anchor, fighter);
            return true;
        }

        /// <summary>Songs that nobody called: full anchors that still stand.</summary>
        public int SongsKept { get { int n = 0; for (int i = 0; i < Anchors.Length; i++) if (Anchors[i] > 0f && Charge[i] >= 1f) n++; return n; } }

        private void TickStorm(float dt)
        {
            WaveTime += dt;
            for (int i = 0; i < Anchors.Length; i++)
            {
                if (Anchors[i] <= 0f || Charge[i] >= 1f || Clock - _bitten[i] < HeartfallRules.BiteRests) continue;
                Charge[i] = Mathf.Min(1f, Charge[i] + dt / HeartfallRules.ChargeSeconds);
                if (Charge[i] >= 1f) Say(HeartNews.AnchorFull, i);
            }
            if (WaveIs == WavePart.Call && WaveTime >= HeartfallRules.WaveCall)
            {
                WaveIs = WavePart.Run;
                WaveTime = 0f;
                Say(HeartNews.WaveComes, Wave, WaveAims);
            }
            else if (WaveIs == WavePart.Run && WaveTime >= HeartfallRules.WaveSeconds) EndWave();
            else if (WaveIs == WavePart.Breath && WaveTime >= HeartfallRules.WaveBreath)
            {
                if (Wave >= HeartfallRules.Waves) Next(HeartAct.Wardens);
                else CallWave(Wave + 1);
            }
        }

        // ------------------------------------------------------------------ act 3: the Wardens

        public enum PairState { Away, Two, One, Fallen }

        private struct PairBook { public PairState Is; public float Open; public bool ManDown, BeastDown; public float FirstDown; }

        private readonly PairBook[] _pairs = new PairBook[3];

        public int Pairs { get { return HeartfallRules.Pairs(Fighters); } }
        public PairState PairIs(int i) { return _pairs[i].Is; }
        public bool PairOpen(int i) { return _pairs[i].Open > 0f; }
        public int PairsFallen { get { int n = 0; for (int i = 0; i < Pairs; i++) if (_pairs[i].Is == PairState.Fallen) n++; return n; } }

        public static WardenAnswer AnswerOf(int pair) { return pair == 0 ? WardenAnswer.PerfectGuard : pair == 1 ? WardenAnswer.CutTheLine : WardenAnswer.BothDown; }

        /// <summary>What a blow on a pair is worth: closed armour lets little through, an answered pair takes more.</summary>
        public float PairWorth(int i)
        {
            if (i < 0 || i >= Pairs || _pairs[i].Is == PairState.Away || _pairs[i].Is == PairState.Fallen) return 0f;
            if (_pairs[i].Open > 0f) return HeartfallRules.OpenWorth;
            return AnswerOf(i) == WardenAnswer.BothDown ? 1f : HeartfallRules.Closed;
        }

        private void BringPair(int i)
        {
            if (i >= Pairs || _pairs[i].Is != PairState.Away) return;
            _pairs[i].Is = PairState.Two;
            Say(HeartNews.PairComes, i);
        }

        /// <summary>A fighter gave a pair its answer.</summary>
        public bool AnswerPair(int i, WardenAnswer how, int fighter)
        {
            if (Act != HeartAct.Wardens || i < 0 || i >= Pairs || AnswerOf(i) != how || _pairs[i].Is == PairState.Away || _pairs[i].Is == PairState.Fallen) return false;
            bool fresh = _pairs[i].Open <= 0f;
            _pairs[i].Open = HeartfallRules.OpenSeconds;
            if (fresh) Say(HeartNews.PairOpens, i, fighter);
            return true;
        }

        /// <summary>One of the two is on the floor (0 the fighter, 1 the beast). When both are, they become one.</summary>
        public void PairDown(int i, int which)
        {
            if (Act != HeartAct.Wardens || i < 0 || i >= Pairs || _pairs[i].Is != PairState.Two) return;
            bool first = !_pairs[i].ManDown && !_pairs[i].BeastDown;
            if (which == 0) _pairs[i].ManDown = true;
            else _pairs[i].BeastDown = true;
            if (first) _pairs[i].FirstDown = ActTime;
            bool whole = _pairs[i].ManDown && _pairs[i].BeastDown;
            // The last kind of pair gets up again when the second of them does not fall in time (the body asks PairRises).
            if (whole || AnswerOf(i) != WardenAnswer.BothDown) PairMerges(i);
        }

        /// <summary>True when the one that fell first stands up again, because the other one did not fall in time.</summary>
        public bool PairRises(int i)
        {
            if (Act != HeartAct.Wardens || _pairs[i].Is != PairState.Two || (!_pairs[i].ManDown && !_pairs[i].BeastDown)) return false;
            if (ActTime - _pairs[i].FirstDown < HeartfallRules.BothSeconds) return false;
            _pairs[i].ManDown = _pairs[i].BeastDown = false;
            return true;
        }

        private void PairMerges(int i)
        {
            _pairs[i].Is = PairState.One;
            _pairs[i].Open = 0f;
            Say(HeartNews.PairOne, i);
            // With more than one fighter the next pair does not wait until this one has fallen.
            if (Fighters >= 2) BringPair(i + 1);
        }

        /// <summary>The one body of a pair has fallen.</summary>
        public void OneFell(int i)
        {
            if (Act != HeartAct.Wardens || i < 0 || i >= Pairs || _pairs[i].Is != PairState.One) return;
            _pairs[i].Is = PairState.Fallen;
            _pairs[i].Open = 0f;
            Say(HeartNews.PairFell, i);
            if (PairsFallen >= Pairs) { Next(HeartAct.Titan); return; }
            EverybodyBack();
            BringPair(i + 1);
        }

        private void TickWardens(float dt)
        {
            for (int i = 0; i < Pairs; i++)
            {
                if (_pairs[i].Open <= 0f) continue;
                _pairs[i].Open -= dt;
                if (_pairs[i].Open <= 0f) Say(HeartNews.PairShuts, i);
            }
            if (ActTime < HeartfallRules.WardenSeconds) return;
            WardensLeft = Pairs - PairsFallen;
            Say(HeartNews.WardensLeave, WardensLeft);
            Next(HeartAct.Titan);
        }

        /// <summary>Pairs that still stood when their time was over: they walked into the shard, and the Titan is tougher for each.</summary>
        public int WardensLeft { get; private set; }
    }
}
