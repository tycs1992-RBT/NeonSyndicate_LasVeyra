using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>What the light of his gloves is told: whether he fights, how far a blow is charged, and how long ago a blow went out and he last moved a hand.</summary>
    public struct GloveGlow
    {
        public bool InFight;
        /// <summary>0 to 1, the share of a charged blow.</summary>
        public float Charge;
        /// <summary>Seconds since the last blow of his hands went out; a large number when there was none.</summary>
        public float SinceHit;
        /// <summary>Seconds since he last fought or moved a hand; the light fades with it after a fight.</summary>
        public float SinceMove;

        public GloveGlow(bool inFight, float charge, float sinceHit, float sinceMove)
        {
            InFight = inFight; Charge = charge; SinceHit = sinceHit; SinceMove = sinceMove;
        }

        /// <summary>A glove that nobody fights with.</summary>
        public static GloveGlow AtRest { get { return new GloveGlow(false, 0f, 99f, 99f); } }
    }

    /// <summary>
    /// How bright the light of his gloves is. At rest a faint breath. In a fight the fingers (knuckles and fingertips) and the
    /// gaps between the plates glow at about half, with a quick pulse that runs up the arm. A charge climbs from the knuckles
    /// to the elbow and brightens to full. A blow flares for 0.15 s and then runs back up the arm in 0.25 s. The hand is never
    /// dark between two moves of a fight, and the light fades over 2 s after it. Free of the engine.
    /// </summary>
    public static class GloveGlowRules
    {
        /// <summary>The three places of the light on the arm: the finger plates, the back of the hand, the cuff up to the elbow.</summary>
        public const int Fingers = 0, Hand = 1, Cuff = 2, Zones = 3;
        /// <summary>The level at rest, how deep it breathes and how fast (turns a second).</summary>
        public const float Rest = 0.12f, RestBreath = 0.04f, BreathTurns = 0.27f;
        /// <summary>The level in a fight, the depth of its pulse and how fast it beats (turns a second).</summary>
        public const float Fight = 0.5f, Pulse = 0.09f, PulseTurns = 2.2f;
        /// <summary>A blow: seconds of the flare, seconds of the run up the arm, the level of the flare and of the running wave.</summary>
        public const float FlareSeconds = 0.15f, RunSeconds = 0.25f, Flare = 1.25f, Run = 0.45f;
        /// <summary>Seconds the light needs to fade after a fight.</summary>
        public const float FadeSeconds = 2f;
        /// <summary>The brightness of the light is Dark plus Bright times the level: about 1 at rest, 2.2 in a fight, 3.7 at full charge.</summary>
        public const float Dark = 0.7f, Bright = 3.0f;
        /// <summary>How much of the open eye of the night is taken back out of the light (as a power of the eye).</summary>
        public const float EyeShare = 0.35f;

        private static readonly float[] Place = { 0f, 0.3f, 0.75f };
        private static readonly float[] InFight = { 1f, 0.8f, 0.45f };

        /// <summary>Where a zone lies on the arm: 0 the knuckles, 1 the elbow.</summary>
        public static float PlaceOf(int zone) { return Place[Mathf.Clamp(zone, 0, Zones - 1)]; }

        /// <summary>How awake the gloves are, 1 in a fight and while a blow is charged, falling to 0 over two seconds after it.</summary>
        public static float Awake(GloveGlow g)
        {
            if (g.InFight || g.Charge > 0f) return 1f;
            float t = Mathf.Clamp01(g.SinceMove / FadeSeconds);
            return 1f - t * t * (3f - 2f * t);
        }

        /// <summary>How far the charge has climbed over a zone, 0 to 1: the knuckles at once, the elbow at a full charge.</summary>
        public static float Climbed(int zone, float charge)
        {
            float place = PlaceOf(zone), c = Mathf.Clamp01(charge);
            if (c <= 0f) return 0f;
            float t = Mathf.Clamp01((c - place + 0.3f) / 0.3f);
            return t * t * (3f - 2f * t);
        }

        /// <summary>
        /// The level of the light of a zone (gap: the light between the plates there) at a time, 0 dark, 1 full, above 1 for
        /// the flare of a blow. Calm (reduced effects) has no pulse and half the flare.
        /// </summary>
        public static float Level(int zone, bool gap, GloveGlow g, float time, bool calm)
        {
            zone = Mathf.Clamp(zone, 0, Zones - 1);
            float place = Place[zone], share = gap ? Mathf.Max(InFight[zone], 0.9f) : InFight[zone];
            float rest = Rest + (calm ? 0f : RestBreath * Mathf.Sin(time * BreathTurns * 6.2832f));
            // In a fight: never under the fight level of the zone, the pulse only adds.
            float beat = calm ? 0f : Pulse * (0.5f + 0.5f * Mathf.Sin(time * PulseTurns * 6.2832f - place * 2.5f));
            float level = (Fight + beat) * share;
            // The charge climbs over the zone and brightens it to full.
            float c = Mathf.Clamp01(g.Charge);
            level = Mathf.Max(level, Climbed(zone, c) * Mathf.Lerp(Fight, 1f, c));
            // A blow: the flare on the hand, then a wave that runs from the knuckles to the elbow.
            if (g.SinceHit >= 0f && g.SinceHit < FlareSeconds + RunSeconds)
            {
                float much = calm ? 0.5f : 1f;
                if (g.SinceHit < FlareSeconds)
                {
                    float flare = Mathf.Lerp(Flare, 1f, g.SinceHit / FlareSeconds) * (zone == Cuff ? 0.6f : 1f);
                    level = Mathf.Max(level, Mathf.Lerp(level, flare, much));
                }
                else
                {
                    float at = (g.SinceHit - FlareSeconds) / RunSeconds;
                    level += Run * much * Mathf.Max(0f, 1f - Mathf.Abs(place - at) / 0.4f);
                }
            }
            return Mathf.Lerp(rest, level, Awake(g));
        }

        /// <summary>How many times the light of the material shines at a level.</summary>
        public static float Shine(float level) { return Dark + Bright * Mathf.Max(0f, level); }

        /// <summary>The same seen with the eye of the picture (1 by day, up to 3.5 at night): what lies above 1 is turned down, so it keeps its colour.</summary>
        public static float Seen(float shine, float eye)
        {
            if (shine <= 1f || eye <= 1f) return shine;
            return 1f + (shine - 1f) * Mathf.Pow(eye, -EyeShare);
        }
    }
}
