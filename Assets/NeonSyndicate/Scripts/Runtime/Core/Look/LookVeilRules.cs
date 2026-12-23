using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// The rules of the richer Inner World as plain maths: how much of it each graphics preset gets, where the drifting
    /// islands hang, how crystals beat with the drain, which places the streams of light lead to, how echoes come and go and
    /// when a whisper is heard.
    /// </summary>
    public static class LookVeilRules
    {
        /// <summary>How many of each thing may exist at once.</summary>
        public struct Amount
        {
            public int Islands, WallCrystals, Echoes, Streams;
        }

        /// <summary>preset: 0 Low, 1 Medium, 2 High, 3 and up Ultra. calm is the reduced effects setting.</summary>
        public static Amount For(int preset, bool calm)
        {
            Amount a = new Amount
            {
                Islands = preset <= 0 ? 2 : preset == 1 ? 4 : preset == 2 ? 6 : 8,
                WallCrystals = preset <= 0 ? 6 : preset == 1 ? 14 : preset == 2 ? 24 : 32,
                Echoes = preset <= 0 ? 1 : preset == 1 ? 1 : 2,
                Streams = preset <= 0 ? 1 : 2
            };
            if (calm) { a.Echoes = Mathf.Min(a.Echoes, 1); a.WallCrystals /= 2; }
            return a;
        }

        // ------------------------------------------------------------------ drifting islands

        /// <summary>The islands hang in a fixed grid over the whole world; a cell is this wide.</summary>
        public const float IslandCell = 74f;
        /// <summary>No island hangs lower than this above the ground, so no fight, jump or view of a door is disturbed.</summary>
        public const float IslandLow = 27f, IslandHigh = 62f, IslandNear = 215f, IslandGone = 260f;

        public struct Island
        {
            public Vector3 Home;
            public float Width, Yaw, Turn, Drift, Phase;
            public int Kind;
        }

        /// <summary>The island of a cell; false for an empty cell. The answer never changes.</summary>
        public static bool IslandAt(int cx, int cz, out Island island)
        {
            island = new Island();
            if (Hash(cx, cz, 1) > 0.62f) return false;
            island.Width = Mathf.Lerp(5.5f, 13f, Hash(cx, cz, 2) * Hash(cx, cz, 3) + 0.15f);
            float room = IslandCell * 0.5f - island.Width - 6f;
            island.Home = new Vector3((cx + 0.5f) * IslandCell + (Hash(cx, cz, 4) * 2f - 1f) * room, Mathf.Lerp(IslandLow + 6f, IslandHigh, Hash(cx, cz, 5)), (cz + 0.5f) * IslandCell + (Hash(cx, cz, 6) * 2f - 1f) * room);
            island.Yaw = Hash(cx, cz, 7) * 360f;
            island.Turn = (Hash(cx, cz, 8) < 0.5f ? -1f : 1f) * Mathf.Lerp(0.5f, 1.6f, Hash(cx, cz, 9));
            island.Drift = Mathf.Lerp(2f, 5f, Hash(cx, cz, 10));
            island.Phase = Hash(cx, cz, 11) * 60f;
            island.Kind = (int)(Hash(cx, cz, 12) * 2.999f);
            return true;
        }

        /// <summary>Where an island is at a time: a slow wide drift and a slower rise and fall.</summary>
        public static Vector3 IslandPlace(Island i, float t)
        {
            float a = (t + i.Phase) * 0.045f;
            return i.Home + new Vector3(Mathf.Sin(a) * i.Drift, Mathf.Sin(a * 1.7f + i.Phase) * 1.6f, Mathf.Cos(a * 0.8f) * i.Drift);
        }

        /// <summary>How deep an island reaches below its top, in widths.</summary>
        public const float IslandDeep = 1.28f;

        /// <summary>Metres an island must rise to clear a roof (height above the street) by 3 metres; below 0 when it would end up too high.</summary>
        public static float Lift(Island i, float roof)
        {
            float low = i.Home.y - i.Width * IslandDeep - 1.6f, need = roof + 3f - low;
            if (need <= 0f) return 0f;
            return i.Home.y + need <= IslandHigh + 26f ? need : -1f;
        }

        // ------------------------------------------------------------------ the beat

        /// <summary>Beats per second for a drain in energy per second: a slow breath when nothing drains, faster the more it costs.</summary>
        public static float Beats(float drain) { return Mathf.Clamp(0.22f + drain * 0.26f, 0.22f, 1.9f); }

        /// <summary>Light of a beat over its phase from 0 to 1: a strong knock, a weaker one after it, then rest.</summary>
        public static float Beat(float phase)
        {
            phase = Mathf.Repeat(phase, 1f);
            float a = phase / 0.07f, b = (phase - 0.24f) / 0.06f;
            float one = phase < 0.07f ? a * a * (3f - 2f * a) : Mathf.Exp(-(phase - 0.07f) * 11f);
            float two = b < 0f ? 0f : b < 1f ? b * b * (3f - 2f * b) : Mathf.Exp(-(phase - 0.30f) * 8f);
            return Mathf.Clamp01(Mathf.Max(one, two * 0.62f));
        }

        /// <summary>How bright the crystals burn: a low glow, the beat, and more of both when the energy runs out.</summary>
        public static float Glow(float beat, float energy)
        {
            float need = 1f - Mathf.Clamp01(energy);
            return 0.55f + 0.25f * need + beat * (0.75f + 0.85f * need * need);
        }

        /// <summary>Ground mist of the Veil: x density per metre, y how fast it thins with height.</summary>
        public static Vector2 Mist(float blend) { return new Vector2(0.022f * Mathf.Clamp01(blend), 0.62f); }

        // ------------------------------------------------------------------ streams of light

        public enum Goal { Rift, Quest, Chest }

        public struct Lead
        {
            public Goal Kind;
            public Vector3 At;
        }

        /// <summary>A stream starts to fade when the player is this near to its goal, and never leads further than this.</summary>
        public const float GoalNear = 13f, RiftFar = 420f, ChestFar = 150f, StreamLong = 88f;

        /// <summary>The goals worth a stream now: the quest place first, then the nearest open rifts, never two at one place.</summary>
        public static void Leads(Vector3 from, bool hasQuest, Vector3 quest, IList<Vector3> rifts, int most, List<Lead> into)
        {
            into.Clear();
            if (hasQuest && most > 0 && Flat(from, quest) > GoalNear * 0.5f) into.Add(new Lead { Kind = Goal.Quest, At = quest });
            while (into.Count < most && rifts != null)
            {
                float near = RiftFar;
                int best = -1;
                for (int i = 0; i < rifts.Count; i++)
                {
                    float d = Flat(from, rifts[i]);
                    if (d >= near || d < GoalNear * 0.5f) continue;
                    bool taken = false;
                    for (int k = 0; k < into.Count; k++) if (Flat(into[k].At, rifts[i]) < 14f) taken = true;
                    if (taken) continue;
                    near = d;
                    best = i;
                }
                if (best < 0) break;
                into.Add(new Lead { Kind = Goal.Rift, At = rifts[best] });
            }
        }

        /// <summary>Strength of a stream for the way that is left (nothing right at the goal).</summary>
        public static float LeadFade(float left) { return Mathf.SmoothStep(0f, 1f, (left - GoalNear * 0.5f) / GoalNear); }

        /// <summary>
        /// Eight points at equal steps along a way of corners, from the player on, for at most StreamLong metres. The corners
        /// before the one nearest to the player are left out. line is working space. Returns the length that was used.
        /// </summary>
        public static float Points(Vector3 from, IList<Vector3> way, Vector3 goal, List<Vector3> line, Vector3[] eight, out float left)
        {
            line.Clear();
            line.Add(from);
            if (way != null && way.Count > 1)
            {
                int start = 0;
                float near = float.MaxValue;
                for (int i = 0; i + 1 < way.Count && i < 40; i++)
                {
                    float d = SegmentDistance(from, way[i], way[i + 1]);
                    if (d >= near - 0.01f) continue;
                    near = d;
                    start = i + 1;
                }
                // A route that does not pass near the player is an old one: go straight instead.
                if (near < 45f) for (int i = start; i < way.Count && line.Count < 40; i++) if (Flat(line[line.Count - 1], way[i]) > 1.5f) line.Add(way[i]);
            }
            if (Flat(line[line.Count - 1], goal) > 1.5f) line.Add(goal);
            float all = 0f;
            for (int i = 1; i < line.Count; i++) all += Flat(line[i - 1], line[i]);
            float length = Mathf.Min(all, StreamLong), step = length / (eight.Length - 1);
            left = all - length;
            int seg = 1;
            float before = 0f;
            for (int k = 0; k < eight.Length; k++)
            {
                float want = step * k;
                while (seg < line.Count - 1 && before + Flat(line[seg - 1], line[seg]) < want) { before += Flat(line[seg - 1], line[seg]); seg++; }
                if (line.Count < 2) { eight[k] = from; continue; }
                float part = Flat(line[seg - 1], line[seg]);
                eight[k] = Vector3.Lerp(line[seg - 1], line[seg], part > 0.001f ? (want - before) / part : 1f);
            }
            return length;
        }

        // ------------------------------------------------------------------ echoes and whispers

        public enum EchoKind { Walk, Talk, Dance, Rest, Call }

        /// <summary>Seconds one echo lasts, and how near the player may come before it fades.</summary>
        public static float EchoLife(EchoKind k) { return k == EchoKind.Walk ? 8.5f : k == EchoKind.Call ? 8f : 11f; }
        public const float EchoClose = 6.5f;

        /// <summary>Strength of an echo: it comes in over 1.6 seconds, goes over 2, and at once when it was disturbed.</summary>
        public static float EchoFade(float age, float life, float disturbed)
        {
            float k = Mathf.Min(Mathf.Clamp01(age / 1.6f), Mathf.Clamp01((life - age) / 2f));
            return disturbed >= 0f ? Mathf.Min(k, 1f - Mathf.Clamp01(disturbed / 0.9f)) : k;
        }

        /// <summary>The lines the Veil whispers.</summary>
        public static readonly string[] Whispers =
        {
            "We are still walking home.", "Every crystal keeps a name.", "Count the doors. One of them breathes.",
            "The moon broke the night you were born.", "Do not hold the light so tight.", "It hears the beat. So do we."
        };

        public const float WhisperSeconds = 5.5f;

        /// <summary>Seconds until the next whisper: the first comes soon, the others are rare (roll from 0 to 1).</summary>
        public static float WhisperWait(int heard, float roll) { return heard == 0 ? Mathf.Lerp(6f, 10f, roll) : Mathf.Lerp(26f, 48f, roll); }

        public static float WhisperAlpha(float age)
        {
            if (age <= 0f || age >= WhisperSeconds) return 0f;
            return Mathf.SmoothStep(0f, 1f, Mathf.Min(age / 1.1f, (WhisperSeconds - age) / 1.6f));
        }

        /// <summary>The next line: not one that was heard in this visit while others are left (heard is a bit per line).</summary>
        public static int NextWhisper(int heard, float roll)
        {
            int left = 0;
            for (int i = 0; i < Whispers.Length; i++) if ((heard & (1 << i)) == 0) left++;
            if (left == 0) return Mathf.Min(Whispers.Length - 1, (int)(roll * Whispers.Length));
            int pick = Mathf.Min(left - 1, (int)(roll * left));
            for (int i = 0; i < Whispers.Length; i++) if ((heard & (1 << i)) == 0 && pick-- == 0) return i;
            return 0;
        }

        // ------------------------------------------------------------------ helpers

        /// <summary>True when a crystal may grow on what a ray hit: a wall, not a floor or a roof, at a height that can be seen.</summary>
        public static bool Wall(Vector3 normal, float height, float distance) { return Mathf.Abs(normal.y) < 0.35f && height > 0.4f && height < 14f && distance > 2.5f; }

        private static float Flat(Vector3 a, Vector3 b) { float x = a.x - b.x, z = a.z - b.z; return Mathf.Sqrt(x * x + z * z); }

        private static float SegmentDistance(Vector3 p, Vector3 a, Vector3 b)
        {
            float x = b.x - a.x, z = b.z - a.z, l = x * x + z * z, k = l > 1e-6f ? Mathf.Clamp01(((p.x - a.x) * x + (p.z - a.z) * z) / l) : 0f;
            return Flat(p, new Vector3(a.x + x * k, 0f, a.z + z * k));
        }

        private static float Hash(int x, int z, int n)
        {
            unchecked
            {
                uint h = (uint)(x * 374761393 + z * 668265263 + n * 1274126177 + 977);
                h = (h ^ (h >> 13)) * 1274126177u;
                h = (h ^ (h >> 15)) * 2246822519u;
                h ^= h >> 16;
                return (h & 0xffffff) / 16777216f;
            }
        }
    }
}
