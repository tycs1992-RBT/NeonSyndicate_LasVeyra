using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>What the light of his gloves is told: whether he fights, how far a blow is charged, and how long ago a blow went out or landed and he last moved a hand.</summary>
    public struct GloveGlow
    {
        public bool InFight;
        /// <summary>0 to 1, the share of a charged blow.</summary>
        public float Charge;
        /// <summary>Seconds since the last blow of his hands went out or landed; a large number when there was none.</summary>
        public float SinceHit;
        /// <summary>Seconds since he last fought or moved a hand; the light fades with it after a fight.</summary>
        public float SinceMove;
        /// <summary>True for the hand that does not charge: its cuff climbs with the other one, at OtherShare of its brightness.</summary>
        public bool Second;

        public GloveGlow(bool inFight, float charge, float sinceHit, float sinceMove)
        {
            InFight = inFight; Charge = charge; SinceHit = sinceHit; SinceMove = sinceMove; Second = false;
        }

        /// <summary>A glove that nobody fights with.</summary>
        public static GloveGlow AtRest { get { return new GloveGlow(false, 0f, 99f, 99f); } }
    }

    /// <summary>
    /// How strong the light of his gloves is, as a number that every glowing part is multiplied with: 0.3 at rest (a deep
    /// ember that breathes), 1 in a fight, 2 at half a charge, 4 at a full charge, 8 for the 0.15 s of a blow and back
    /// within 0.3 s. From the same number come the colour (deep family colour to nearly white), the reach of the light
    /// round the fist (0, 1.5 m, 3 m, 5 m) and the size of its halo. The light fades over 2 s after a fight. Free of the engine.
    /// </summary>
    public static class GloveGlowRules
    {
        /// <summary>The three places of the light on the arm: the finger plates, the back of the hand, the cuff up to the elbow.</summary>
        public const int Fingers = 0, Hand = 1, Cuff = 2, Zones = 3;
        /// <summary>The strength at rest, how deep it breathes and how fast (turns a second).</summary>
        public const float Rest = 0.6f, RestBreath = 0.04f, BreathTurns = 0.27f;
        /// <summary>The strength in a fight, the depth of its pulse and how fast it beats (turns a second).</summary>
        public const float Fight = 1f, Pulse = 0.08f, PulseTurns = 2.2f;
        /// <summary>The strength at a full charge, and the power of the curve that puts half a charge at 2.</summary>
        public const float Full = 4f, ChargeCurve = 1.585f;
        /// <summary>A blow: its strength, the seconds it holds, and the seconds it needs to fall back (RunSeconds is the old name).</summary>
        public const float Flare = 8f, FlareSeconds = 0.15f, BackSeconds = 0.3f, RunSeconds = BackSeconds;
        /// <summary>Seconds the light needs to fade after a fight.</summary>
        public const float FadeSeconds = 2f;
        /// <summary>How much of the open eye of the night is taken back out of the glow, and out of the light round the fist (as a power of the eye).</summary>
        public const float EyeShare = 0.35f, EyeLamp = 0.9f;
        /// <summary>
        /// How far out of the fist, away from the body, and how far below it its light stands in metres: it is there for the coat, the
        /// ground and the stones near him. The metal of the cuff stays dark metal with light in its gaps.
        /// </summary>
        public const float LampOut = 0.34f, LampDown = 0.24f;

        private static readonly float[] Place = { 0f, 0.3f, 0.75f };

        /// <summary>Where a zone lies on the arm: 0 the knuckles, 1 the elbow.</summary>
        public static float PlaceOf(int zone) { return Place[Mathf.Clamp(zone, 0, Zones - 1)]; }

        /// <summary>How awake the gloves are, 1 in a fight and while a blow is charged, falling to 0 over two seconds after it.</summary>
        public static float Awake(GloveGlow g)
        {
            if (g.InFight || g.Charge > 0f) return 1f;
            float t = Mathf.Clamp01(g.SinceMove / FadeSeconds);
            return 1f - t * t * (3f - 2f * t);
        }

        /// <summary>The share of the charge that has reached a zone, 0 to 1: the knuckles at once, the cuff a little later, all at a full charge.</summary>
        public static float Climbed(int zone, float charge)
        {
            float late = PlaceOf(zone) * 0.3f;
            return Mathf.Clamp01((Mathf.Clamp01(charge) - late) / (1f - late));
        }

        /// <summary>
        /// The strength of the light of a zone at a time (gap: the light between the plates there; all parts go together).
        /// Calm (reduced effects) has no pulse and half the flare.
        /// </summary>
        public static float Level(int zone, bool gap, GloveGlow g, float time, bool calm)
        {
            zone = Mathf.Clamp(zone, 0, Zones - 1);
            float rest = Rest + (calm ? 0f : RestBreath * Mathf.Sin(time * BreathTurns * 6.2832f));
            // In a fight never under 1; the pulse only adds and runs up the arm.
            float level = Fight + (calm ? 0f : Pulse * (0.5f + 0.5f * Mathf.Sin(time * PulseTurns * 6.2832f - Place[zone] * 2.5f)));
            float c = Climbed(zone, g.Charge);
            if (c > 0f) level = Mathf.Max(level, (Fight + (Full - Fight) * Mathf.Pow(c, ChargeCurve)) * (g.Second ? OtherShare : 1f));
            if (g.SinceHit >= 0f && g.SinceHit < FlareSeconds + BackSeconds)
            {
                float flare = Mathf.Max(level, calm ? level + (Flare - level) * 0.5f : Flare);
                float back = Mathf.Clamp01((g.SinceHit - FlareSeconds) / BackSeconds);
                level = Mathf.Lerp(flare, level, back * back * (3f - 2f * back));
            }
            return Mathf.Lerp(rest, level, Awake(g));
        }

        /// <summary>The cuff of the hand that does not charge is this bright against the charging one.</summary>
        public const float OtherShare = 0.7f;
        /// <summary>The worn edges of the plates carry a thin line of the family's light: this strong at rest, and this share of what the hand gains above rest.</summary>
        public const float EdgeRest = 0.5f, EdgeGain = 0.3f;
        /// <summary>The power of the open eye of the night that is taken out of a light at rest: twice the old rest by day, about the old rest at the darkest night (eye 3.5).</summary>
        public const float RestEye = 0.553f;

        /// <summary>The strength of the line of light on the plate edges for the strength of the hand: steady at rest, a little more with a fight and a charge, never as bright as the seams.</summary>
        public static float EdgeLevel(float hand) { return EdgeRest + Mathf.Max(0f, hand - Rest) * EdgeGain; }

        /// <summary>The cuff's seams and channels are lit in this many parts along the forearm: wrist, middle, elbow.</summary>
        public const int Thirds = 3;
        /// <summary>The seams of the cuff: nearly dark where the light has not come, the seconds a blow's white wave needs from the knuckles to the elbow, and how much brighter the running edge of a charge is.</summary>
        public const float SeamDark = 0.04f, WaveSeconds = 0.25f, EdgeMore = 1.5f;

        private static readonly float[] ThirdPlace = { 0.5f, 0.72f, 0.95f };

        /// <summary>How much of a third of the cuff (0 wrist, 1 middle, 2 elbow) a charge has filled: half a charge reaches the middle, a full one the elbow.</summary>
        public static float Filled(int third, float charge)
        {
            return Mathf.Clamp01(Mathf.Clamp01(charge) * Thirds - Mathf.Clamp(third, 0, Thirds - 1));
        }

        /// <summary>
        /// The strength of the seams and channels of one third of the cuff. At rest they are nearly dark (only the heart
        /// stone and the studs glow). In a fight the wrist third is lit. A charge fills them from the wrist to the elbow,
        /// brightest at its running edge. A blow sends a short white wave from the knuckles to the elbow.
        /// </summary>
        public static float CuffLevel(int third, GloveGlow g, float time, bool calm)
        {
            third = Mathf.Clamp(third, 0, Thirds - 1);
            float level = third == 0 ? Fight + (calm ? 0f : Pulse * Mathf.Sin(time * PulseTurns * 6.2832f)) : SeamDark;
            float fill = Filled(third, g.Charge);
            if (fill > 0f)
            {
                float full = (Fight + (Full - Fight) * Mathf.Pow(Mathf.Clamp01(g.Charge), ChargeCurve)) * (g.Second ? OtherShare : 1f);
                bool edge = fill < 1f || (third == Thirds - 1 && g.Charge >= 1f) || Filled(third + 1, g.Charge) <= 0f && third < Thirds - 1;
                level = Mathf.Max(level, Mathf.Lerp(SeamDark, full * (edge ? EdgeMore : 1f), fill));
            }
            if (g.SinceHit >= 0f && g.SinceHit < WaveSeconds * 1.6f)
            {
                float near = 1f - Mathf.Abs(g.SinceHit / WaveSeconds - ThirdPlace[third]) / 0.35f;
                if (near > 0f) level = Mathf.Max(level, Mathf.Lerp(level, calm ? Flare * 0.5f : Flare, near));
            }
            return Mathf.Lerp(SeamDark, level, Awake(g));
        }

        /// <summary>Kept for older callers: the strength is the number the light is multiplied with.</summary>
        public static float Shine(float level) { return Mathf.Max(0f, level); }

        /// <summary>The strength seen with the eye of the picture (1 by day, up to 3.5 at night): what lies above 1 is turned down, so it does not blind.</summary>
        public static float Seen(float shine, float eye)
        {
            if (eye <= 1f) return shine;
            if (shine <= 1f)
            {
                // At rest the night takes the doubled glow back; from a fight on (1) nothing is taken.
                float dimmed = shine * Mathf.Pow(eye, -RestEye);
                return Mathf.Lerp(dimmed, shine, Mathf.Clamp01((shine - Rest) / (1f - Rest)));
            }
            return 1f + (shine - 1f) * Mathf.Pow(eye, -EyeShare);
        }

        /// <summary>How far the colour has gone from the deep family colour (0, up to a fight) to nearly white (0.8 at a full charge, 0.95 in a flare).</summary>
        public static float White(float level)
        {
            if (level <= Fight) return 0f;
            if (level <= Full) return 0.8f * (level - Fight) / (Full - Fight);
            return Mathf.Lerp(0.8f, 0.95f, Mathf.Clamp01((level - Full) / (Flare - Full)));
        }

        private static float Steps(float level, float fight, float full, float flare)
        {
            if (level <= 0.45f) return 0f;
            if (level <= Fight) return fight * (level - 0.45f) / (Fight - 0.45f);
            if (level <= Full) return Mathf.Lerp(fight, full, (level - Fight) / (Full - Fight));
            return Mathf.Lerp(full, flare, Mathf.Clamp01((level - Full) / (Flare - Full)));
        }

        /// <summary>The reach in metres of the light round the fist: off at rest, 1.5 in a fight, 3 at a full charge, 5 in a flare.</summary>
        public static float Reach(float level) { return Steps(level, 1.5f, 3f, 5f); }

        /// <summary>The strength of that light: off at rest, 0.45 in a fight, 1.3 at a full charge, 2.8 in a flare; at night it goes down with the open eye.</summary>
        public static float Lamp(float level, float eye) { return Steps(level, 0.45f, 1.1f, 1.7f) * Mathf.Pow(Mathf.Max(1f, eye), -EyeLamp); }

        /// <summary>The width in metres of the halo round the fist: none at rest, small in a fight (0.22), 0.5 at a full charge, 1.1 in a flare.</summary>
        public static float Halo(float level) { return Steps(level, 0.13f, 0.36f, 0.85f); }
    }
}
