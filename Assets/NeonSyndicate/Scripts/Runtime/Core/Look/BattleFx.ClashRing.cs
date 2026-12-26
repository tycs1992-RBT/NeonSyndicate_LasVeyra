using UnityEngine;

namespace NeonSyndicate
{
    public sealed partial class ClashLook
    {
        /// <summary>Starts the picture fresh. Beam: two beams meet in the knot (instead of two rows of crystal from two fists).</summary>
        public void Kind(bool beam) { if (Body != null) Body.Fresh(beam); }

        /// <summary>The timing sign: seconds until the ring touches the knot (99 = no ring), and how wide the good moment is.</summary>
        public void Ring(float beatIn, float window) { if (Body != null) { Body.BeatIn = beatIn; Body.Window = window; } }

        /// <summary>A beat was decided: the knot jumps, the ring bursts or breaks.</summary>
        public void Beat(ClashBeat b) { if (Body != null) Body.Beat(b); }
    }

    public static partial class BattleFx
    {
        /// <summary>
        /// The timing sign of a clash, painted on the clash's own sheet (no new draw call): a small still ring at the knot in
        /// the enemy's colour, and a big ring in HIS colour that closes on it once for each beat, with four dark edged
        /// teeth that point at the knot. Both face the camera and stand a little in front of the crystals, so nothing hides
        /// them. A good beat throws a ring outwards, a wrong one crosses the knot out in the enemy's colour.
        /// </summary>
        private static Material _clashLight;

        /// <summary>A sheet that ADDS its light to the picture (heart, needles, the timing circle). Null when the battle has no root yet.</summary>
        internal static MomentSheet LightSheet()
        {
            if (Root == null) return null;
            if (_clashLight == null) _clashLight = Mats.Additive("Clash light", Color.white, null);
            MomentSheet sheet = new MomentSheet(Root);
            if (_clashLight != null) sheet.Render.sharedMaterial = _clashLight;
            return sheet;
        }

        /// <summary>Forgets the light material (it went with the scene). Called from ResetClashRows.</summary>
        private static void ResetClashLight() { _clashLight = null; }

        private static Color32 Lit(Color c, float alpha) { return new Color(c.r, c.g, c.b, Mathf.Clamp01(alpha)); }

        /// <summary>One thin full circle of light, facing the camera.</summary>
        internal static void Circle(MomentSheet sheet, Vector3 c, float radius, float half, Color tint, float alpha)
        {
            const int steps = 28;
            Color32 ink = Lit(tint, alpha);
            Vector3 was = c + sheet.Right * radius;
            for (int i = 1; i <= steps; i++)
            {
                float a = i * (6.2832f / steps);
                Vector3 p = c + (sheet.Right * Mathf.Cos(a) + sheet.Up * Mathf.Sin(a)) * radius;
                sheet.Line(was, p, half, half, ink, ink);
                was = p;
            }
        }

        /// <summary>
        /// The light of a clash, all of it added to the picture: a white hot ball with a soft glow that fades to nothing, and
        /// needles of light of uneven length that flicker about ten times a second, bright at the root and gone at the tip.
        /// A needle that points at the enemy's side wears HIS colour, one that points at him the enemy's. With chins set no
        /// needle rises higher than the chins, so both heads stay free. The strength is above 1 by day (for the bloom on
        /// bright sand) and goes down as the eye of the picture opens at night.
        /// </summary>
        internal static void ClashLight(MomentSheet sheet, Vector3 c, Vector3 way, WarFamily mine, WarFamily theirs, float heart, float big, float age, float alpha, bool chins)
        {
            if (_clashLight != null)
            {
                float k = ClashCoreRules.Strength(Shader.GetGlobalFloat("_LookEye"));
                _clashLight.color = new Color(k, k, k, 1f);
            }
            float toEnemy = Vector3.Dot(way, sheet.Right), toEnemyUp = Vector3.Dot(way, sheet.Up);
            int flick = Mathf.FloorToInt(age * ClashCoreRules.Flicker);
            for (int k = 0; k < ClashCoreRules.Needles; k++)
            {
                float a = (k + 0.7f * Hash(k, 91)) * (6.2832f / ClashCoreRules.Needles), cs = Mathf.Cos(a), sn = Mathf.Sin(a);
                Vector3 d = sheet.Right * cs + sheet.Up * sn;
                float reach = ClashCoreRules.Needle(Hash(k, 17 + flick), sn, chins) * big;
                float half = (0.005f + 0.01f * Hash(k, 53)) * Mathf.Min(big, 1.6f);
                Color tint = Color.Lerp(Tint(cs * toEnemy + sn * toEnemyUp >= 0f ? mine : theirs), Hot(cs * toEnemy + sn * toEnemyUp >= 0f ? mine : theirs), 0.5f);
                Vector3 root = c + d * (heart * 0.6f);
                sheet.Line(root, root + d * reach, half, half * 0.3f, Lit(Color.Lerp(Color.white, tint, 0.55f), alpha), Lit(tint, 0f));
            }
            // The ball: white in the middle, its rim and the glow round it in his colour on the enemy's half and in the enemy's
            // colour on his (no edge anywhere, and no white disc that hides the two fists).
            const int steps = 14;
            float glow = ClashCoreRules.Glow * big;
            Color32 white = Lit(Color.white, alpha);
            Vector3 was = sheet.Right;
            for (int i = 1; i <= steps; i++)
            {
                float a = i * (6.2832f / steps);
                Vector3 dir = sheet.Right * Mathf.Cos(a) + sheet.Up * Mathf.Sin(a);
                float b = (i - 0.5f) * (6.2832f / steps);
                WarFamily side = Mathf.Cos(b) * toEnemy + Mathf.Sin(b) * toEnemyUp >= 0f ? mine : theirs;
                Color tone = Tint(side);
                Color32 rim = Lit(Color.Lerp(tone, Hot(side), 0.5f), 0.42f * alpha), soft = Lit(tone, 0.2f * alpha), none = Lit(tone, 0f);
                sheet.Quad(c, c, c + dir * heart, c + was * heart, white, white, rim, rim);
                sheet.Quad(c + was * heart, c + dir * heart, c + dir * glow, c + was * glow, soft, soft, none, none);
                was = dir;
            }
        }

        internal sealed partial class ClashBody
        {
            public bool BeamKind;
            public float BeatIn = 99f, Window = 0.13f;

            private ClashBeat _last;
            private float _since = 9f, _spark;
            private int _goods;

            public void Fresh(bool beam)
            {
                BeamKind = beam;
                BeatIn = 99f;
                _last = ClashBeat.Open;
                _since = 9f;
                _spark = 0f;
                _goods = 0;
                if (_lights != null && _lights.Render != null) _lights.Hide();
            }

            private MomentSheet _lights;

            private void HideLights() { if (_lights != null && _lights.Render != null) _lights.Hide(); }

            /// <summary>The heart and its needles, on a sheet of added light (no black, nothing opaque): see BattleFx.ClashLight.</summary>
            private void Core(Vector3 c, Vector3 way)
            {
                if (_lights == null || _lights.Render == null) _lights = LightSheet();
                if (_lights == null) return;
                _lights.Begin(c);
                float big = ClashCoreRules.Bigger(_goods, BeamKind), calm = Calm ? 0.75f : 1f;
                ClashLight(_lights, c, way, _mine, _theirs, ClashCoreRules.Heart(_kick) * big * calm, big * calm, _age, 1f, !BeamKind);
                // The timing sign: ONE thin bright full circle that closes on the heart.
                if (BeatIn < 90f && BeatIn > -Window)
                {
                    bool now = Mathf.Abs(BeatIn) <= Window;
                    float shown = Mathf.Clamp01((ClashRules.BeatGap - BeatIn) / 0.08f);
                    Circle(_lights, c, ClashRules.Ring(BeatIn) * big, now ? 0.016f : 0.01f, Color.Lerp(Color.white, Hot(_mine), 0.25f), shown);
                }
                if (_since < 0.24f && _last != ClashBeat.Open)
                {
                    // The answer to his press: a circle of his light runs out, or a small one of the enemy's.
                    float u = _since / 0.24f;
                    bool good = _last == ClashBeat.Good;
                    Circle(_lights, c, (ClashRules.RingNear + (good ? 0.5f : 0.18f) * u) * big, 0.012f, good ? Color.Lerp(Color.white, Hot(_mine), 0.4f) : Hot(_theirs), 1f - u);
                }
                _lights.End();
            }

            /// <summary>Sparks of the stronger crystal are pushed at the one who is losing, all the while.</summary>
            private void Sparks(Vector3 way, float dt)
            {
                _spark -= dt;
                if (_spark > 0f) return;
                _spark = Calm ? 0.16f : 0.07f;
                bool mine = _balance >= 0f;
                WarFamily f = mine ? _mine : _theirs;
                Vector3 push = (mine ? way : -way) + Vector3.up * 0.18f;
                Motes(f, _meet, push, 7f + 3f * Mathf.Abs(_balance), 0.3f, 0.06f, 0.35f, Calm ? 1 : 3);
            }

            /// <summary>A good beat: a shock ring runs over the ground from under the knot, bigger each time, and lifts stones and dust.</summary>
            private void Shock()
            {
                Vector3 normal, ground = Ground(_meet, out normal);
                if (_meet.y - ground.y > 2.5f || ground.y > _meet.y + 0.3f) return;
                float wide = ClashCoreRules.Shock(_goods, Calm);
                BattleFx.Ring(_mine, ground + Vector3.up * 0.06f, Vector3.up, 0.3f, wide, 0.1f + 0.04f * _goods, 0.42f, true);
                BattleFx.Ring(_theirs, ground + Vector3.up * 0.05f, Vector3.up, 0.15f, wide * 0.7f, 0.06f, 0.36f, false);
                int stones = Calm ? 2 + _goods : 4 + 2 * _goods;
                Shards(_theirs, ground + Vector3.up * 0.1f, Vector3.up, 3.2f + 0.6f * _goods, 1.4f, 0.07f, 0.8f, stones);
                Motes(_mine, ground + Vector3.up * 0.1f, Vector3.up, 2.2f, 1.6f, 0.05f, 0.6f, stones);
            }

            public void Beat(ClashBeat b)
            {
                if (!_set || b == ClashBeat.Open) return;
                _last = b;
                _since = 0f;
                Vector3 way = _to - _from;
                way = way.sqrMagnitude < 1e-5f ? Vector3.forward : way.normalized;
                int n = Calm ? 3 : 6;
                if (b == ClashBeat.Good)
                {
                    _kick = 1f;
                    _goods++;
                    Shock();
                    // His push: splinters of the enemy's crystal fly at the enemy, and a ring of his colour leaves the knot.
                    // Real splinters of both crystals burst toward the loser and fall.
                    Shards(_theirs, _meet, way + Vector3.up * 0.45f, 5f, 0.6f, 0.055f, 1.1f, Calm ? 2 : 5);
                    Shards(_mine, _meet, way + Vector3.up * 0.3f, 6f, 0.7f, 0.04f, 1.1f, Calm ? 2 : 4);
                    return;
                }
                Shards(_mine, _meet, -way + Vector3.up * 0.35f, b == ClashBeat.Wrong ? 5f : 3f, 0.7f, 0.08f, 0.5f, b == ClashBeat.Wrong ? n : n / 2);
            }

            /// <summary>Paints beams, target and closing ring. Called between Begin and End of the sheet.</summary>
            private void Beats(float dt)
            {
                _since += dt;
                if (BeamKind)
                {
                    // Two beams lock in the knot: each a bar of its family with a dark body, thicker where they meet.
                    float throb = 1f + 0.25f * _kick + 0.3f * _goods;
                    _sheet.Bar(_mine, _from, _meet, 0.07f, 0.13f * throb, 1f, 0.95f, 1f);
                    _sheet.Bar(_theirs, _to, _meet, 0.07f, 0.13f * throb, 1f, 0.95f, 1f);
                }
                Vector3 toEye = _sheet.Eye - _meet;
                toEye = toEye.sqrMagnitude < 1e-6f ? Vector3.up : toEye.normalized;
                Vector3 c = _meet + toEye * 0.35f, line = _to - _from;
                line = line.sqrMagnitude < 1e-5f ? Vector3.forward : line.normalized;
                Core(_meet + toEye * 0.3f, line);
                Sparks(line, dt);
            }
        }
    }
}
