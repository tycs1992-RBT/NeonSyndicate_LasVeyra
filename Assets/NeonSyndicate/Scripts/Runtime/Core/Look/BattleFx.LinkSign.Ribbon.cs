using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// What ties the parts of a link together: the ribbon of light from the place where the first move ended to the hand that does
    /// the second one, the glow round the one enemy it is about, and the thread from his hand to the pet with the trail it leaves.
    /// </summary>
    public static partial class LinkSign
    {
        private const int RibbonParts = 20, TrailMost = 11;
        private const float ThreadSeconds = 0.95f, TrailSeconds = 1.5f, TrailStep = 0.055f;

        private static PlayerController _threadFrom;
        private static CompanionController _threadTo;
        private static WarFamily _threadForm;
        private static float _threadAt = -9f, _trailNext;
        private static readonly Vector3[] _trail = new Vector3[TrailMost + 1];
        private static int _trailCount;
        private static readonly Material[] _petSkin = new Material[4], _petEdge = new Material[4];
        private static bool _petPlain;

        private static void ResetRibbon()
        {
            _threadFrom = null;
            _threadTo = null;
            _threadAt = -9f;
            _trailNext = 0f;
            _trailCount = 0;
            for (int i = 0; i < _petSkin.Length; i++) _petSkin[i] = _petEdge[i] = null;
            _petPlain = false;
        }

        /// <summary>
        /// The ribbon: it leaves the place of the first blow, swings out to the side of the hand and goes into it. Tail and head are the
        /// part of it that is there. Bright drops run along it towards the hand, so one sees which way the light goes.
        /// </summary>
        private static void DrawRibbon(WarFamily f, Vector3 from, Vector3 hand, float tail, float head, float power, float age)
        {
            if (power <= 0.01f || head - tail < 0.02f) return;
            // A little nearer to the camera than the hand is, or his own back hides the end of it.
            hand += (_cam - hand).normalized * 0.35f;
            float far = (hand - from).magnitude;
            Vector3 swing = (_right * 0.62f + Vector3.up * 0.22f) * Mathf.Clamp(far, 1.3f, 3.4f);
            for (int i = 0; i <= RibbonParts; i++)
            {
                float u = Mathf.Lerp(tail, head, i / (float)RibbonParts);
                _path[i] = OnRibbon(f, from, swing, hand, u, age);
            }
            Color hot = HandFistRules.Edge(f), full = HandFistRules.Light(f), dark = HandFistRules.Body(f);
            // Reduced Effects: thinner, and it does not beat.
            float calm = Calm ? 0.6f : 1f, beat = calm * (Calm ? 1f : 1f + 0.12f * Mathf.Sin(age * 22f));
            Ribbon(true, RibbonParts, 0.30f * calm, 0.26f * calm, Fade(dark, power), Fade(dark, power));
            Ribbon(false, RibbonParts, 0.17f * beat, 0.15f * beat, Fade(full, power), Fade(full, power));
            Ribbon(false, RibbonParts, 0.05f * calm, 0.06f * calm, Fade(hot, power), Fade(hot, power));
            int drops = Calm ? 2 : 4;
            for (int i = 0; i < drops; i++)
            {
                float u = Mathf.Repeat(age * 1.9f + i / (float)drops, 1f), on = Mathf.Lerp(tail, head, u), next = Mathf.Min(1f, on + 0.5f / Mathf.Max(1f, far));
                Thorn(f, OnRibbon(f, from, swing, hand, on, age), OnRibbon(f, from, swing, hand, next, age), 0.20f, power * Mathf.Clamp01(Mathf.Min(u, 1f - u) * 6f));
            }
        }

        /// <summary>A point of the ribbon. Every family runs in its own way: ember in waves, storm in jumps, void in a slow twist, glass from corner to corner.</summary>
        private static Vector3 OnRibbon(WarFamily f, Vector3 from, Vector3 swing, Vector3 hand, float u, float age)
        {
            if (f == WarFamily.Glass) u = Mathf.Lerp(u, Mathf.Round(u * 4f) / 4f, 0.55f);
            float v = 1f - u, free = Mathf.Sin(u * Mathf.PI) * Mathf.Clamp((hand - from).magnitude / 4f, 0.35f, 1f);
            Vector3 mid = (from + hand) * 0.5f + swing, at = from * (v * v) + mid * (2f * u * v) + hand * (u * u);
            if (f == WarFamily.Storm) return at + (_right * (Rnd(Mathf.Floor(age * 18f) + u * 31f) - 0.5f) + _up * (Rnd(Mathf.Floor(age * 18f) + u * 57f + 3f) - 0.5f)) * (0.26f * free);
            if (f == WarFamily.Void) return at + (_right * Mathf.Cos(u * 9f - age * 7f) + _up * Mathf.Sin(u * 9f - age * 7f)) * (0.13f * free);
            if (f == WarFamily.Ember) return at + _up * (Mathf.Sin(u * 13f - age * 15f) * 0.08f * free);
            return at;
        }

        /// <summary>
        /// The one enemy the link is about glows: light in the colour of the family stands behind him, so that his whole outline burns,
        /// and it beats faster than a heart. It is laid behind his body and never hides him.
        /// </summary>
        private static void DrawGlow(WarFamily f, CharacterBase who, float power, float age)
        {
            float body = Mathf.Max(0.42f, who.BodyRadius);
            // Upright round him while he stands, a round cloud while he hangs or lies.
            DrawCloud(f, who.ChestPosition - Vector3.up * 0.12f, body + 0.12f, body + 0.30f, who.IsRagdolled ? (body + 0.30f) * 1.25f : body + 0.70f, power, age);
        }

        /// <summary>The light itself: so far behind this place, so wide and so high to each side.</summary>
        private static void DrawCloud(WarFamily f, Vector3 at, float behind, float wide, float high, float power, float age)
        {
            const int n = 14;
            float beat = Calm ? 0.3f : 0.5f + 0.5f * Mathf.Sin(age * 14f);
            if (Calm) power *= 0.6f;
            at += (at - _cam).normalized * behind;
            wide *= 1f + 0.07f * beat;
            high *= 1f + 0.05f * beat;
            // A wide patch of light: at the strength of the thin signs it would bloom to white, so it burns at about half of it.
            Color full = HandFistRules.Light(f) * 0.55f, hot = Color.Lerp(HandFistRules.Light(f), HandFistRules.Edge(f), 0.25f + 0.35f * beat) * 0.62f, none = Fade(full, 0f), ink = Fade(HandFistRules.Body(f), 0.7f * power), dry = Fade(ink, 0f);
            for (int i = 0; i < n; i++)
            {
                float a0 = i * 6.2832f / n, a1 = (i + 1) * 6.2832f / n, r0 = Ragged(f, i, n), r1 = Ragged(f, i + 1, n);
                Vector3 o0 = _right * (Mathf.Cos(a0) * wide) + _up * (Mathf.Sin(a0) * high), o1 = _right * (Mathf.Cos(a1) * wide) + _up * (Mathf.Sin(a1) * high);
                Color inner = Fade(hot, 0.95f * power), mid = Fade(full, 0.90f * power);
                // A dark hem under it: on pale stone by day light alone would be lost.
                Quad(true, at + o0 * 0.6f, at + o0 * (r0 + 0.30f), at + o1 * (r1 + 0.30f), at + o1 * 0.6f, ink, dry, dry, ink, Face);
                Quad(false, at, at + o0 * 0.62f, at + o1 * 0.62f, at, inner, mid, mid, inner, Face);
                Quad(false, at + o0 * 0.62f, at + o0 * r0, at + o1 * r1, at + o1 * 0.62f, mid, none, none, mid, Face);
            }
        }

        /// <summary>How far the glow reaches at one of its corners. It flickers like the crystal of its family, and stands still with Reduced Effects.</summary>
        private static float Ragged(WarFamily f, int i, int n) { return 1.10f + 0.36f * Rnd((i % n) * 2.3f + (int)f + (Calm ? 0f : Mathf.Floor(_now * (f == WarFamily.Storm ? 14f : 7f)))); }

        // ------------------------------------------------------------------ the pet

        /// <summary>The light of a family that lies over the whole body of the pet while it takes part in a link, as strong as asked (0 to 1). One for each family.</summary>
        internal static Material PetSkin(WarFamily f, float light)
        {
            int i = (int)f & 3;
            if (_petPlain) return null;
            if (_petSkin[i] == null)
            {
                Material m = PowerFx.Laid(BattleFx.LightMat("Pet link " + f, Color.white, null));
                // Only the painted light can lie over a body. Without its shader the pet keeps its own skin and the light of a struck body.
                _petPlain = m == null || !m.HasProperty("_EyeShare");
                if (_petPlain) return null;
                _petSkin[i] = m;
            }
            // A whole body is a wide patch: at the strength of the thin signs it would burn out to white.
            Color c = Color.Lerp(HandFistRules.Light(f), HandFistRules.Edge(f), 0.18f) * 1.4f;
            _petSkin[i].color = new Color(c.r, c.g, c.b, (Calm ? 0.4f : 0.62f) * Mathf.Clamp01(light));
            return _petSkin[i];
        }

        /// <summary>The same light along the edges of a great body, whose own skin stays to be seen. Null without its shader.</summary>
        internal static Material PetEdge(WarFamily f, float light)
        {
            int i = (int)f & 3;
            if (_petEdge[i] == null) _petEdge[i] = PetUnleashFx.Edge("Pet link edge " + f, HandFistRules.Light(f) * 1.1f, 0.12f, 2.2f);
            if (_petEdge[i] != null) _petEdge[i].SetFloat("_Fade", (Calm ? 0.5f : 1f) * Mathf.Clamp01(light));
            return _petEdge[i];
        }

        /// <summary>A thread from his hand to the pet; from here on the pet draws a trail behind it, that begins where it was.</summary>
        internal static void PetThread(PlayerController p, CompanionController pet, WarFamily f, Vector3 was)
        {
            if (p == null || pet == null || !Ready()) return;
            _threadFrom = p;
            _threadTo = pet;
            _threadForm = f;
            _threadAt = Time.time;
            _trailNext = 0f;
            _trailCount = 1;
            _trail[0] = was;
            Wake();
        }

        private static bool DrawPet()
        {
            float age = _now - _threadAt;
            if (age < 0f || age >= TrailSeconds || _threadTo == null || _threadFrom == null || _threadTo.Hidden) return false;
            WarFamily f = _threadForm;
            Vector3 pet = _threadTo.ChestPosition;
            // It burns as a whole while its part lasts: the same light behind it as behind the enemy a link is about.
            float burns = _threadTo.LinkLight;
            if (burns > 0.01f) DrawCloud(f, pet, 0.55f * burns, 0.95f, 0.85f, burns, age);
            Color hot = HandFistRules.Edge(f), full = HandFistRules.Light(f), dark = HandFistRules.Body(f);
            // The trail: the last places it was at, thin at the far end.
            if (_now >= _trailNext)
            {
                _trailNext = _now + TrailStep;
                if (_trailCount <= TrailMost - 1) _trailCount++;
                else for (int i = 1; i < _trailCount; i++) _trail[i - 1] = _trail[i];
            }
            _trail[_trailCount - 1] = pet;
            float length = 0f, fade = Mathf.Clamp01((TrailSeconds - age) / 0.35f);
            for (int i = 1; i < _trailCount; i++) length += (_trail[i] - _trail[i - 1]).magnitude;
            if (length > 0.35f)
            {
                for (int i = 1; i < _trailCount; i++)
                {
                    float k0 = (i - 1) / (float)(_trailCount - 1), k1 = i / (float)(_trailCount - 1);
                    Line(true, _trail[i - 1], _trail[i], 0.5f * k0, 0.5f * k1, Fade(dark, fade * k0), Fade(dark, fade * k1), false);
                    Line(false, _trail[i - 1], _trail[i], 0.34f * k0, 0.34f * k1, Fade(full, fade * k0), Fade(full, fade * k1), false);
                    Line(false, _trail[i - 1], _trail[i], 0.10f * k0, 0.10f * k1, Fade(hot, fade * k0), Fade(hot, fade * k1), false);
                }
            }
            if (age >= ThreadSeconds) return true;
            // The thread: it shoots to the pet, stands, and its tail follows.
            float head = Mathf.Clamp01(age / 0.14f), tail = Mathf.Clamp01((age - 0.62f) / (ThreadSeconds - 0.62f));
            DrawRibbon(f, ArmWeapons.HandPoint(_threadFrom, false), pet, tail * tail, head, 1f, age);
            return true;
        }
    }
}
