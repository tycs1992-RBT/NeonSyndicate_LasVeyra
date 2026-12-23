using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>How much of each kind of rain is drawn on a graphics preset.</summary>
    public struct LookRainAmount
    {
        /// <summary>Single drops close to the eye.</summary>
        public int Near;
        /// <summary>Small groups of drops further away.</summary>
        public int Mid;
        /// <summary>Tall sheets of far rain that drift with the wind.</summary>
        public int Curtains;
        /// <summary>Splashes on the ground.</summary>
        public int Splashes;
        /// <summary>Places where water runs off a roof edge.</summary>
        public int Edges;
        /// <summary>Rays per frame that look for roofs.</summary>
        public int Rays;

        /// <summary>Quads in the one rain mesh.</summary>
        public int Quads { get { return Near + Mid + Curtains + Splashes + Edges * (LookRainRules.DropsPerEdge + 1) + LookRainRules.BoltPoints - 1; } }
    }

    /// <summary>
    /// The numbers behind the rain: how many drops, how the wind blows, how puddles fill and dry, how far a lightning
    /// strike is away and when its thunder arrives. Pure maths, tested offline.
    /// </summary>
    public static class LookRainRules
    {
        public const int DropsPerEdge = 5, MaxEdges = 48, BoltPoints = 26;
        /// <summary>The boxes of drops that travel with the camera, in metres.</summary>
        public static readonly Vector3 NearBox = new Vector3(11f, 8f, 11f), MidBox = new Vector3(34f, 18f, 34f), FarBox = new Vector3(140f, 50f, 140f);
        /// <summary>How fast sound travels, in metres per second.</summary>
        public const float SoundSpeed = 343f;
        public const float NearestStrike = 260f, FarthestStrike = 2700f;

        /// <summary>What is drawn on each preset. Low has no look shaders, so it never asks.</summary>
        public static LookRainAmount Amount(GraphicsPreset preset)
        {
            switch (preset)
            {
                case GraphicsPreset.Ultra: return new LookRainAmount { Near = 3000, Mid = 6400, Curtains = 64, Splashes = 1000, Edges = 48, Rays = 40 };
                case GraphicsPreset.High: return new LookRainAmount { Near = 2000, Mid = 4200, Curtains = 48, Splashes = 640, Edges = 36, Rays = 28 };
                default: return new LookRainAmount { Near = 1000, Mid = 2100, Curtains = 26, Splashes = 300, Edges = 18, Rays = 18 };
            }
        }

        /// <summary>The share of the drops that falls: a steady rain leaves room for a storm to be heavier.</summary>
        public static float Density(float rain, float storm)
        {
            return Mathf.Clamp01(rain) * Mathf.Lerp(0.56f, 1f, Mathf.Clamp01(storm));
        }

        /// <summary>The wind over the ground in metres per second: it turns slowly and comes in gusts, harder in a storm.</summary>
        public static Vector2 Wind(float time, float storm)
        {
            float angle = 0.7f + Mathf.Sin(time * 0.013f) * 0.9f + Mathf.Sin(time * 0.0047f + 1.3f) * 1.4f;
            float gust = 0.55f + 0.30f * Mathf.Sin(time * 0.41f) + 0.22f * Mathf.Sin(time * 1.07f + 0.8f) + 0.12f * Mathf.Sin(time * 2.3f + 2.1f);
            float speed = Mathf.Lerp(0.9f, 4.6f, Mathf.Clamp01(storm)) * Mathf.Clamp(gust, 0.15f, 1.2f);
            return new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * speed;
        }

        /// <summary>The speed of a falling drop in metres per second (near drops look right a little slower than real ones).</summary>
        public static float FallSpeed(float storm) { return Mathf.Lerp(7.6f, 9.4f, Mathf.Clamp01(storm)); }

        /// <summary>Moves a layer of drops and keeps the number small, so it stays exact after hours of play.</summary>
        public static Vector3 Drift(Vector3 moved, Vector3 velocity, Vector3 box, float dt)
        {
            moved += velocity * dt;
            return new Vector3(Mathf.Repeat(moved.x, box.x), Mathf.Repeat(moved.y, box.y), Mathf.Repeat(moved.z, box.z));
        }

        /// <summary>
        /// How full the puddles are, 0 to 1. A steady rain fills them in about a minute and a half and never to the brim, a
        /// storm is faster and floods; afterwards they dry over some minutes.
        /// </summary>
        public static float Fill(float fill, float rain, float storm, float dt)
        {
            rain = Mathf.Clamp01(rain);
            storm = Mathf.Clamp01(storm);
            float full = rain * Mathf.Lerp(0.72f, 1f, storm);
            if (full > fill) return Mathf.MoveTowards(fill, full, dt * rain / Mathf.Lerp(80f, 45f, storm));
            return Mathf.MoveTowards(fill, full, dt / 260f);
        }

        /// <summary>Water keeps running off the roofs for a while after the rain, 0 to 1.</summary>
        public static float RunOff(float run, float rain, float dt)
        {
            rain = Mathf.Clamp01(rain * 1.4f);
            return rain > run ? Mathf.MoveTowards(run, rain, dt / 5f) : Mathf.MoveTowards(run, rain, dt / 55f);
        }

        // ------------------------------------------------------------------ lightning

        /// <summary>How far away a strike lands: most are far, a few are close (roll 0 to 1).</summary>
        public static float StrikeDistance(float roll)
        {
            roll = Mathf.Clamp01(roll);
            return Mathf.Lerp(NearestStrike, FarthestStrike, Mathf.Pow(roll, 0.75f));
        }

        /// <summary>Seconds between the flash and its thunder.</summary>
        public static float ThunderDelay(float distance) { return Mathf.Max(0f, distance) / SoundSpeed; }

        /// <summary>How loud the thunder of a strike is, 0 to 1.</summary>
        public static float ThunderVolume(float distance)
        {
            return Mathf.Lerp(1f, 0.38f, Mathf.InverseLerp(NearestStrike, FarthestStrike, distance));
        }

        /// <summary>0 a crack right here, 1 a rolling blow, 2 a far rumble.</summary>
        public static int ThunderKind(float distance) { return distance < 650f ? 0 : distance < 1500f ? 1 : 2; }

        /// <summary>The light of a strike over time: a flash, a gap, and two weaker ones after it.</summary>
        public static float Flicker(float t)
        {
            if (t < 0f || t > 1.2f) return 0f;
            float a = Mathf.Exp(-t * 20f);
            float b = t > 0.09f ? 0.8f * Mathf.Exp(-(t - 0.09f) * 15f) : 0f;
            float c = t > 0.24f ? 0.5f * Mathf.Exp(-(t - 0.24f) * 8f) : 0f;
            return Mathf.Max(a, Mathf.Max(b, c));
        }

        /// <summary>
        /// The jagged line of a bolt from the clouds to the ground, with two arms. w is the brightness of the stretch that
        /// starts at a point; 0 ends an arm. side is the direction across the view.
        /// </summary>
        public static void Bolt(Vector4[] points, Vector3 foot, float height, Vector3 side, int seed)
        {
            GRand r = new GRand(seed);
            const int trunk = 14;
            Vector3 at = foot + Vector3.up * height + side * r.Range(-0.12f, 0.12f) * height, top = at;
            Vector3 armA = at, armB = at;
            for (int i = 0; i < trunk; i++)
            {
                float k = i / (trunk - 1f);
                Vector3 line = Vector3.Lerp(top, foot, k);
                float swing = Mathf.Sin(k * Mathf.PI) * height * 0.07f;
                at = i == 0 || i == trunk - 1 ? line : line + side * r.Range(-1f, 1f) * swing + Vector3.up * r.Range(-0.3f, 0.3f) * swing;
                points[i] = new Vector4(at.x, at.y, at.z, i == trunk - 1 ? 0f : 1f);
                if (i == 4) armA = at;
                if (i == 7) armB = at;
            }
            Arm(points, trunk, armA, side, height * 0.32f, r);
            Arm(points, trunk + 6, armB, -side, height * 0.24f, r);
        }

        private static void Arm(Vector4[] points, int from, Vector3 at, Vector3 side, float length, GRand r)
        {
            for (int i = 0; i < 6; i++)
            {
                points[from + i] = new Vector4(at.x, at.y, at.z, i == 5 ? 0f : 0.55f - i * 0.07f);
                at += (side * r.Range(0.25f, 1.1f) + Vector3.down * r.Range(0.5f, 1f)).normalized * (length / 5f);
            }
        }

        // ------------------------------------------------------------------ sound

        /// <summary>How loud the open rain is heard: a roof takes most of it away.</summary>
        public static float OpenSound(float roof) { return Mathf.Lerp(1f, 0.30f, Mathf.Clamp01(roof)); }

        /// <summary>How loud the drumming on the roof is.</summary>
        public static float RoofSound(float roof, float rain, float storm)
        {
            return Mathf.Clamp01(roof) * Mathf.Clamp01(rain) * Mathf.Lerp(0.42f, 0.75f, Mathf.Clamp01(storm));
        }
    }
}
