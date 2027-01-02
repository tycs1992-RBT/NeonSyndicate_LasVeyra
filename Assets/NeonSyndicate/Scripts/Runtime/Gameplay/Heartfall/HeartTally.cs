using System;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>What the end page tells: for each fighter the kills, the harm, the best moment, and the closest call. Plain numbers.</summary>
    public sealed class HeartTally
    {
        public readonly int[] Kills = new int[HeartfallRules.MostFighters];
        public readonly float[] Harm = new float[HeartfallRules.MostFighters];
        public readonly string[] Moment = new string[HeartfallRules.MostFighters];
        private readonly float[] _worth = new float[HeartfallRules.MostFighters];
        /// <summary>The lowest share of health he stood at and lived.</summary>
        public float Lowest = 1f;
        public string Closest = "";
        public int Anchors;

        public void Begin(int fighters)
        {
            Array.Clear(Kills, 0, Kills.Length);
            Array.Clear(Harm, 0, Harm.Length);
            Array.Clear(_worth, 0, _worth.Length);
            for (int i = 0; i < Moment.Length; i++) Moment[i] = "";
            Lowest = 1f;
            Closest = "";
            Anchors = HeartfallRules.Anchors;
        }

        /// <summary>A moment of a fighter: the one with the most worth is told at the end.</summary>
        public void Best(int fighter, float worth, string what)
        {
            if (fighter < 0 || fighter >= _worth.Length || worth <= _worth[fighter]) return;
            _worth[fighter] = worth;
            Moment[fighter] = what;
        }

        public void Dealt(int fighter, float harm) { if (fighter >= 0 && fighter < Harm.Length) Harm[fighter] += harm; }

        /// <summary>His health every frame, for the closest call.</summary>
        public void Health(float share, string where)
        {
            if (share <= 0f || share >= Lowest) return;
            Lowest = share;
            Closest = Mathf.Max(1, Mathf.RoundToInt(share * 100f)) + " percent health, " + where;
        }

        public void Hear(HeartWord w, HeartRun r)
        {
            switch (w.What)
            {
                case HeartNews.AnchorLost: Anchors = w.B; break;
                case HeartNews.Rose: Best(w.A, 36f, "rose from the ground with a kill"); break;
                case HeartNews.StringCut: Best(w.B, 20f, "cut a string of the Titan"); break;
                case HeartNews.PairOpens: if (w.B >= 0) Best(w.B, 26f, "broke the guard of the Wardens"); break;
            }
        }

        /// <summary>Minutes and seconds.</summary>
        public static string Time(float seconds)
        {
            int s = Mathf.Max(0, Mathf.RoundToInt(seconds));
            return (s / 60) + ":" + (s % 60).ToString("00");
        }
    }
}
