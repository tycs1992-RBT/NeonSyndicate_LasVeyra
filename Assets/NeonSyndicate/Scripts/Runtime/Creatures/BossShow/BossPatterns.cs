using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>One strike of an extra boss attack: a circle or a lane on the ground, announced and then hit.</summary>
    public struct BossStrike
    {
        /// <summary>True for a lane, false for a circle.</summary>
        public bool Lane;
        /// <summary>The middle of the circle or the start of the lane.</summary>
        public Vector3 At;
        /// <summary>The flat direction of the lane.</summary>
        public Vector3 Dir;
        /// <summary>The radius of the circle or half the width of the lane.</summary>
        public float Size;
        /// <summary>The length of the lane.</summary>
        public float Length;
        /// <summary>Seconds until its mark appears.</summary>
        public float Delay;
        /// <summary>Seconds the mark fills before it hits.</summary>
        public float Fill;
        /// <summary>Its share of the boss's strike damage.</summary>
        public float Damage;

        /// <summary>True when a point on the ground lies in it.</summary>
        public bool Covers(Vector3 p)
        {
            Vector3 d = p - At;
            d.y = 0f;
            if (!Lane) return d.sqrMagnitude <= Size * Size;
            float along = d.x * Dir.x + d.z * Dir.z;
            if (along < 0f || along > Length) return false;
            return Mathf.Abs(d.x * Dir.z - d.z * Dir.x) <= Size;
        }
    }

    /// <summary>
    /// Lays the extra boss attacks on the ground out of circles and lanes. Every one leaves a place that can be reached at a
    /// jog after the marks appear (LookBossTests walks out of every one of them). Engine-free, tested offline.
    /// </summary>
    public static class BossPatterns
    {
        /// <summary>Seconds a mark of an extra attack fills at normal difficulty, by attack.</summary>
        public static float FillOf(BossMove m)
        {
            switch (m)
            {
                case BossMove.Fan:
                case BossMove.WideFan: return 1.3f;
                case BossMove.CloseFar: return 1.45f;
                case BossMove.Walk: return 1f;
                default: return 1.2f;
            }
        }

        /// <summary>
        /// Fills into with the strikes of an attack from boss to player. body is the boss's radius, seed varies the falling
        /// crystals, windup is the difficulty's wind-up scale. The list is cleared first.
        /// </summary>
        public static void Build(BossMove m, Vector3 boss, Vector3 player, float body, int seed, float windup, List<BossStrike> into)
        {
            into.Clear();
            Vector3 to = player - boss;
            to.y = 0f;
            Vector3 dir = to.sqrMagnitude > 0.04f ? to.normalized : Vector3.forward;
            float fill = BossShowRules.Warning(FillOf(m), windup);
            switch (m)
            {
                case BossMove.Fan: Fan(boss, dir, body, 3, 34f, 1.05f, 24f, fill, into); break;
                case BossMove.WideFan: Fan(boss, dir, body, 5, 30f, 0.95f, 26f, fill, into); break;
                case BossMove.Cross: Cross(player, dir, fill, into); break;
                case BossMove.CloseFar: CloseFar(boss, body, fill, into); break;
                case BossMove.Rain: Rain(player, seed, fill, into); break;
                case BossMove.Walk: Walk(boss, dir, body, fill, into); break;
            }
        }

        /// <summary>The seconds from the first mark to the last hit.</summary>
        public static float Lasts(List<BossStrike> strikes)
        {
            float end = 0f;
            for (int i = 0; i < strikes.Count; i++) end = Mathf.Max(end, strikes[i].Delay + strikes[i].Fill);
            return end;
        }

        /// <summary>Turns a flat direction by degrees to the right.</summary>
        public static Vector3 Turn(Vector3 v, float degrees)
        {
            float a = degrees * Mathf.Deg2Rad, c = Mathf.Cos(a), s = Mathf.Sin(a);
            return new Vector3(v.x * c + v.z * s, 0f, v.z * c - v.x * s);
        }

        // Lanes that spread from a circle around the boss. Close to the boss there is no lane: running in is safe too.
        private static void Fan(Vector3 boss, Vector3 dir, float body, int lanes, float step, float half, float length, float fill, List<BossStrike> into)
        {
            float start = body + 2.6f;
            for (int i = 0; i < lanes; i++)
            {
                Vector3 d = Turn(dir, (i - (lanes - 1) * 0.5f) * step);
                into.Add(new BossStrike { Lane = true, At = boss + d * start, Dir = d, Size = half, Length = length, Fill = fill, Damage = 1f });
            }
        }

        // A plus on the player, then the same turned by 45 degrees: the corner that was safe first is not safe after.
        private static void Cross(Vector3 player, Vector3 dir, float fill, List<BossStrike> into)
        {
            for (int wave = 0; wave < 2; wave++)
                for (int i = 0; i < 2; i++)
                {
                    Vector3 d = Turn(dir, wave * 45f + i * 90f);
                    into.Add(new BossStrike { Lane = true, At = player - d * 9f, Dir = d, Size = 0.95f, Length = 18f, Delay = wave * 1.1f, Fill = fill, Damage = 0.9f });
                }
        }

        // The ground around the boss, then a ring of circles further out.
        private static void CloseFar(Vector3 boss, float body, float fill, List<BossStrike> into)
        {
            float near = body + 4f, away = near + 3f;
            into.Add(new BossStrike { At = boss, Size = near, Fill = fill, Damage = 1.1f });
            for (int i = 0; i < 9; i++)
                into.Add(new BossStrike { At = boss + Turn(Vector3.forward, i * 40f) * away, Size = 2.7f, Delay = 1.15f, Fill = fill, Damage = 0.9f });
        }

        // The first circle on the player, the others around: standing still is the only mistake.
        private static void Rain(Vector3 player, int seed, float fill, List<BossStrike> into)
        {
            System.Random r = new System.Random(seed);
            float turn = (float)r.NextDouble() * 360f;
            for (int wave = 0; wave < 2; wave++)
                for (int i = 0; i < 5; i++)
                {
                    float away = i == 0 ? 0f : 3.6f + 3.2f * (float)r.NextDouble();
                    Vector3 d = Turn(Vector3.forward, turn + wave * 45f + i * 90f + 24f * ((float)r.NextDouble() - 0.5f));
                    into.Add(new BossStrike { At = player + d * away, Size = 1.75f, Delay = wave * 1.5f + i * 0.12f, Fill = fill, Damage = 0.8f });
                }
        }

        // Three rows of circles that walk away from the boss, one of them over the player.
        private static void Walk(Vector3 boss, Vector3 dir, float body, float fill, List<BossStrike> into)
        {
            for (int row = 0; row < 3; row++)
            {
                Vector3 d = Turn(dir, (row - 1) * 38f);
                for (int i = 0; i < 6; i++)
                    into.Add(new BossStrike { At = boss + d * (body + 3.2f + i * 2.9f), Size = 1.6f, Delay = i * 0.26f, Fill = fill, Damage = 0.8f });
            }
        }
    }
}
