using UnityEngine;

namespace NeonSyndicate
{
    // The Titan: nine parts of armour, a heart, three phases with a floor each, the strings and the race.
    public sealed partial class HeartfallBook
    {
        public readonly float[] Parts = new float[(int)TitanPart.Count];
        public readonly float[] PartFull = new float[(int)TitanPart.Count];
        public float TitanFull { get; private set; }
        public float TitanLife { get; private set; }
        /// <summary>1 to 3. Between two phases it is not struck (Shift counts down).</summary>
        public int Phase { get; private set; }
        public float Shift { get; private set; }
        /// <summary>The strings that still hold it in phase 2, as bits.</summary>
        public int Strings { get; private set; }
        /// <summary>Seconds its heart still lies open.</summary>
        public float HeartFor { get; private set; }
        /// <summary>How often it was pulled down.</summary>
        public int Falls { get; private set; }
        /// <summary>Seconds of the race that are gone. At RaceSeconds the shard is back in the Veil.</summary>
        public float Race { get; private set; }
        /// <summary>The two halves of the heart with four fighters: seconds since each one cracked, or a negative number.</summary>
        public readonly float[] Half = { -1f, -1f };

        /// <summary>The time the body needs between two phases, and until it stands at the start.</summary>
        public const float ShiftSeconds = 5f, RiseSeconds = 9f;

        private float _burst, _burstAt;

        public bool Broken(TitanPart p) { return Parts[(int)p] <= 0f; }
        public float Life01 { get { return TitanFull > 0f ? TitanLife / TitanFull : 0f; } }
        public bool HeartIsOpen { get { return Act == HeartAct.Titan && Phase == 2 && HeartFor > 0f; } }
        public int PartsBroken { get { int n = 0; for (int i = 0; i <= (int)TitanPart.KneeR; i++) if (PartFull[i] > 0f && Parts[i] <= 0f) n++; return n; } }

        private void RaiseTitan()
        {
            TitanFull = TitanLife = HeartfallRules.Titan(Tier, Fighters, Might, AnchorsLost) * (1f + HeartfallRules.WardenLeftHealth * WardensLeft);
            for (int i = 0; i <= (int)TitanPart.KneeR; i++) Parts[i] = PartFull[i] = TitanFull * HeartfallRules.PartShare((TitanPart)i);
            Phase = 1;
            Shift = RiseSeconds;
        }

        /// <summary>What a fall of a part is good for in the eyes of the phase: can this phase end now?</summary>
        private bool Done()
        {
            if (TitanLife > TitanFull * HeartfallRules.Floor(Phase) + 0.5f) return false;
            if (Phase == 1)
            {
                int left = 0;
                for (int i = 0; i <= (int)TitanPart.ShoulderR; i++) if (Parts[i] > 0f) left++;
                return left <= HeartfallRules.HighLeft;
            }
            return Phase != 2 || Broken(TitanPart.Chest);
        }

        /// <summary>
        /// Somebody struck a part of the Titan. Armour takes the blow first and lets a little through; what is broken stays open. One blow,
        /// and all blows within some seconds, count only up to a share of its life, and nothing goes below the floor of the phase, so no
        /// great attack burns a phase away. Gives back what it lost.
        /// </summary>
        public float TitanStruck(TitanPart part, float damage, int fighter, bool great, bool one = false)
        {
            float took = Through(part, damage, fighter, great, one);
            if (took > 0f && fighter >= 0 && fighter < Fighters) Who[fighter].Dealt += took;
            return took;
        }

        private float Through(TitanPart part, float damage, int fighter, bool great, bool one)
        {
            int p = (int)part;
            if (Act != HeartAct.Titan || Shift > 0f || p < 0 || p >= (int)TitanPart.Count || !(damage > 0f)) return 0f;
            if (part == TitanPart.Heart && Phase == 3 && HeartfallRules.TwinHeart(Fighters) && Broken(TitanPart.Chest))
            {
                CrackHalf(fighter);
                if (Act != HeartAct.Titan) return 1f;
            }
            if (Clock - _burstAt > HeartfallRules.BurstSeconds)
            {
                _burstAt = Clock;
                _burst = 0f;
            }
            damage = Mathf.Min(damage, TitanFull * (great ? HeartfallRules.MostBlow * 2.5f : HeartfallRules.MostBlow));
            damage = Mathf.Min(damage, Mathf.Max(0f, TitanFull * HeartfallRules.MostBurst - _burst));
            if (damage <= 0f) return 0f;
            _burst += damage;
            if (IsDown(fighter))
            {
                Who[fighter].FromGround += damage;
                if (Who[fighter].FromGround >= HeartfallRules.RiseBy(Tier)) Rise(fighter);
            }
            bool floor = TitanLife <= TitanFull * HeartfallRules.Floor(Phase) + 0.5f;
            float worth;
            if (part == TitanPart.Heart)
            {
                // Behind the plate nothing reaches it. Lying open it is the best place of all; in the race it burns through its chest.
                if (!Broken(TitanPart.Chest)) return PlateStruck(TitanPart.Chest, damage, floor);
                worth = Phase == 3 ? (one || great ? HeartfallRules.RaceOne : HeartfallRules.RaceAlone) : HeartFor <= 0f ? 0f : HeartfallRules.HeartOpen;
            }
            else if (!Broken(part)) return PlateStruck(part, damage, floor);
            else worth = Phase == 2 && HeartFor <= 0f ? HeartfallRules.ThroughArmour : HeartfallRules.OpenPart;
            return Lose(damage * worth);
        }

        private float PlateStruck(TitanPart part, float damage, bool floor)
        {
            int p = (int)part;
            // The strings hold its plates together too: in phase 2 the chest opens only while it lies on its hands.
            bool hard = part == TitanPart.Chest && (Phase == 1 || (Phase == 2 && HeartFor <= 0f));
            if (!hard)
            {
                // At the floor of a phase everything goes into the armour that the phase still asks for.
                Parts[p] -= damage * (floor ? 1.6f : 1f);
                if (Parts[p] <= 0f)
                {
                    Parts[p] = 0f;
                    Say(HeartNews.PartBroke, p);
                    if (Done()) EndPhase();
                    if (Act != HeartAct.Titan || Shift > 0f) return damage;
                }
            }
            return Lose(damage * HeartfallRules.ThroughArmour * (hard ? 0.5f : 1f));
        }

        private float Lose(float damage)
        {
            if (damage <= 0f) return 0f;
            float floor = TitanFull * HeartfallRules.Floor(Phase), before = TitanLife;
            TitanLife = Mathf.Max(floor, TitanLife - damage);
            float took = before - TitanLife;
            if (Phase == 3) Race = Mathf.Max(0f, Race - took / Mathf.Max(1f, TitanFull * HeartfallRules.Floor(2)) * HeartfallRules.RaceBack);
            if (TitanLife <= floor + 0.01f)
            {
                if (Phase == 3 && HeartfallRules.TwinHeart(Fighters) && !BothHalves) TitanLife = Mathf.Max(1f, TitanLife);
                else if (Done()) EndPhase();
            }
            return took;
        }

        // ------------------------------------------------------------------ the two halves (four fighters)

        public bool BothHalves { get { return Half[0] >= 0f && Half[1] >= 0f && Mathf.Abs(Half[0] - Half[1]) <= HeartfallRules.TwinSeconds; } }

        /// <summary>Four fighters: so little of its life is left that the two halves decide.</summary>
        public bool LastBlow { get { return Phase == 3 && TitanLife <= TitanFull * 0.06f; } }

        /// <summary>A blow on the heart near its end: the left half hears fighters 0 and 1, the right half 2 and 3.</summary>
        private void CrackHalf(int fighter)
        {
            if (!LastBlow) return;
            int side = fighter >= 2 ? 1 : 0, other = 1 - side;
            Half[side] = Clock;
            // When nobody stands who could strike the other half, one is enough.
            if (!IsUp(other * 2) && !IsUp(other * 2 + 1)) Half[other] = Clock;
            if (BothHalves && TitanLife <= 1.5f) { TitanLife = 0f; EndPhase(); }
        }

        // ------------------------------------------------------------------ phases

        private void EndPhase()
        {
            int was = Phase;
            Say(HeartNews.PhaseEnds, was);
            HeartFor = 0f;
            Strings = 0;
            _burst = 0f;
            if (was >= HeartfallRules.Phases) { Next(HeartAct.Won); return; }
            Phase = was + 1;
            Shift = ShiftSeconds;
        }

        private void PhaseStarts()
        {
            Say(HeartNews.PhaseBegins, Phase);
            EverybodyBack();
            if (Phase == 2) Strings = (1 << HeartfallRules.Strings(AnchorsLost, 0)) - 1;
            if (Phase == 3)
            {
                Race = 0f;
                int songs = SongsKept;
                TitanLife -= TitanLife * HeartfallRules.SongKept * songs;
                Say(HeartNews.RaceBegins, songs);
            }
        }

        /// <summary>A line of the Link cut a string. When the last one is gone it falls on its hands and its chest lies open.</summary>
        public bool CutString(int i, int fighter)
        {
            if (Act != HeartAct.Titan || Phase != 2 || Shift > 0f || HeartFor > 0f || i < 0 || i > 30 || (Strings & (1 << i)) == 0) return false;
            Strings &= ~(1 << i);
            Say(HeartNews.StringCut, i, fighter);
            if (Strings != 0) return true;
            Falls++;
            HeartFor = HeartfallRules.HeartOpenSeconds;
            Say(HeartNews.HeartOpens, Falls);
            return true;
        }

        private void TickTitan(float dt)
        {
            if (Shift > 0f)
            {
                Shift -= dt;
                if (Shift <= 0f) PhaseStarts();
                return;
            }
            if (Phase == 2 && HeartFor > 0f)
            {
                HeartFor -= dt;
                if (HeartFor > 0f) return;
                HeartFor = 0f;
                // It gets up, and the strings are tied again: one less each time.
                int ties = HeartfallRules.Strings(AnchorsLost, Falls);
                Strings = (1 << ties) - 1;
                Say(HeartNews.HeartShuts, ties);
            }
            if (Phase != 3) return;
            Race += dt;
            if (Race < HeartfallRules.RaceSeconds) return;
            Say(HeartNews.RaceLost, Winds);
            if (Winds <= 0) { Next(HeartAct.Lost); return; }
            Winds--;
            Race = HeartfallRules.RaceSeconds * HeartfallRules.RaceAgain;
        }
    }
}
