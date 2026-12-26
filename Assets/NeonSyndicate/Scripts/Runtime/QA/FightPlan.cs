using System;

namespace NeonSyndicate
{
    /// <summary>What the test player sees in the moment he chooses his next hand move.</summary>
    public struct FightSight
    {
        /// <summary>Metres to the one he turns to, and how many enemies stand within four metres.</summary>
        public float Distance;
        public int Close;
        /// <summary>His crystal energy.</summary>
        public float Energy;
        /// <summary>The move the enemies know now (the plate on their arms), or minus 1.</summary>
        public int Known;
        /// <summary>The move he did last, how often in a row, or minus 1.</summary>
        public int Last, Again;
    }

    /// <summary>
    /// Which of the ten hand moves the test player does next: like a person who knows them all. Far moves from far away, a dash
    /// to come near, a clap or a pound when he is surrounded, never the move the enemies already know, and never one move three
    /// times in a row. Engine-free, tested by FightPlanTests.
    /// </summary>
    public static class FightPlan
    {
        /// <summary>Nearer than this his fists reach, and farther than this only what flies does (metres).</summary>
        public const float Near = 2.9f, Far = 6.5f;

        /// <summary>How much he likes a move in this moment; 0 = it makes no sense now.</summary>
        public static float Weight(HandMove m, FightSight s)
        {
            if ((int)m == s.Known || ((int)m == s.Last && s.Again >= 2)) return 0f;
            float w;
            bool near = s.Distance <= Near, far = s.Distance > Far;
            switch (m)
            {
                case HandMove.Fists: w = near ? 4f : 0f; break;
                case HandMove.UpperSlam: w = near ? 2.5f : 0f; break;
                case HandMove.Charged: w = near ? 1.5f : 0f; break;
                case HandMove.Clap: w = s.Energy < HandMoveRules.ClapCost ? 0f : s.Close >= 2 ? 3f : near ? 1f : 0f; break;
                case HandMove.Pound: w = s.Close >= 2 ? 2.5f : near ? 0.8f : 0f; break;
                case HandMove.Dash: w = near ? 0.5f : far ? 1.5f : 4f; break;
                case HandMove.Palm: w = near || s.Distance > HandMoveRules.PalmReach || s.Energy < HandMoveRules.PalmCost ? 0f : 3f; break;
                case HandMove.Volley: w = near || s.Distance > HandMoveRules.VolleyReach || s.Energy < HandMoveRules.VolleyCost ? 0f : 2f; break;
                case HandMove.Beam: w = near || s.Distance > HandMoveRules.BeamReach || s.Energy < HandMoveRules.BeamCost * 1.5f ? 0f : 1.5f; break;
                // The giant hand has its own moment: an enemy who sways.
                default: return 0f;
            }
            return (int)m == s.Last ? w * 0.4f : w;
        }

        /// <summary>The next move for a roll of 0 to 1, or minus 1 when he should walk nearer first.</summary>
        public static int Next(FightSight s, float roll)
        {
            float sum = 0f;
            for (int i = 0; i < HandMoveRules.Moves; i++) sum += Weight((HandMove)i, s);
            if (sum <= 0f) return -1;
            float at = Math.Max(0f, Math.Min(0.9999f, roll)) * sum;
            for (int i = 0; i < HandMoveRules.Moves; i++)
            {
                float w = Weight((HandMove)i, s);
                if (w <= 0f) continue;
                if (at < w) return i;
                at -= w;
            }
            return -1;
        }

        /// <summary>The move that follows this one when a link opens: uppercut into the giant hand, clap into the pound, palm blast into the dash punch. Minus 1 for the others.</summary>
        public static int LinkOf(int move)
        {
            switch ((HandMove)move)
            {
                case HandMove.UpperSlam: return (int)HandMove.GiantHand;
                case HandMove.Clap: return (int)HandMove.Pound;
                case HandMove.Palm: return (int)HandMove.Dash;
                default: return -1;
            }
        }
    }
}
