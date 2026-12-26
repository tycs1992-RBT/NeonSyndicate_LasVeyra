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
        internal sealed partial class ClashBody
        {
            public bool BeamKind;
            public float BeatIn = 99f, Window = 0.13f;

            private ClashBeat _last;
            private float _since = 9f;

            public void Fresh(bool beam)
            {
                BeamKind = beam;
                BeatIn = 99f;
                _last = ClashBeat.Open;
                _since = 9f;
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
                    // His push: splinters of the enemy's crystal fly at the enemy, and a ring of his colour leaves the knot.
                    Shards(_theirs, _meet, way + Vector3.up * 0.35f, 6f, 0.7f, 0.09f, 0.6f, n);
                    BattleFx.Ring(_mine, _meet, -way, 0.2f, Calm ? 0.8f : 1.3f, 0.07f, 0.28f, true);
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
                    float throb = 1f + 0.25f * _kick;
                    _sheet.Bar(_mine, _from, _meet, 0.07f, 0.13f * throb, 1f, 0.95f, 1f);
                    _sheet.Bar(_theirs, _to, _meet, 0.07f, 0.13f * throb, 1f, 0.95f, 1f);
                }
                Vector3 toEye = _sheet.Eye - _meet;
                toEye = toEye.sqrMagnitude < 1e-6f ? Vector3.up : toEye.normalized;
                Vector3 c = _meet + toEye * 0.35f;
                const float quarter = 1.5708f;
                if (BeatIn < 90f)
                {
                    bool now = Mathf.Abs(BeatIn) <= Window;
                    float near = ClashRules.RingNear;
                    // The still ring: where the closing ring has to be when he presses.
                    for (int k = 0; k < 4; k++) _sheet.Arc(_theirs, c, near, k * quarter + 0.12f, (k + 1) * quarter - 0.12f, now ? 0.04f : 0.026f, now ? 1.4f : 1f, 1f, 3);
                    if (BeatIn > -Window)
                    {
                        float r = ClashRules.Ring(BeatIn), shown = Mathf.Clamp01((ClashRules.BeatGap - BeatIn) / 0.08f);
                        float turn = BeatIn * 1.1f;
                        for (int k = 0; k < 4; k++)
                        {
                            float a0 = k * quarter + turn + 0.1f, a1 = (k + 1) * quarter + turn - 0.1f, mid = (a0 + a1) * 0.5f;
                            _sheet.Arc(_mine, c, r, a0, a1, 0.055f, now ? 1.4f : 1f, shown, 6);
                            // A tooth at the middle of each quarter, pointing at the knot: dark under, his colour over.
                            Vector3 d = _sheet.Right * Mathf.Cos(mid) + _sheet.Up * Mathf.Sin(mid);
                            Color32 dark = _sheet.Dark(0.8f * shown), ink = _sheet.Ink(Tint(_mine), now ? 1.4f : 1f, shown);
                            float tooth = Mathf.Min(0.15f, r * 0.45f);
                            _sheet.Kite(c + d * (r + 0.03f), -d, tooth + 0.05f, 0.11f, dark, dark);
                            _sheet.Kite(c + d * r, -d, tooth, 0.06f, ink, ink);
                        }
                    }
                }
                if (_since >= 0.24f || _last == ClashBeat.Open) return;
                float u = _since / 0.24f, fade = 1f - u;
                if (_last == ClashBeat.Good)
                {
                    float r = ClashRules.RingNear + 0.75f * u;
                    for (int k = 0; k < 4; k++) _sheet.Arc(_mine, c, r, k * quarter + 0.05f, (k + 1) * quarter - 0.05f, 0.07f * fade + 0.01f, 1.4f, fade, 4);
                    return;
                }
                // Lost beat: the knot is crossed out in the enemy's colour (a missed one smaller than a wrong press).
                float arm = _last == ClashBeat.Wrong ? 0.34f : 0.22f;
                Vector3 p = (_sheet.Right + _sheet.Up) * (arm * 0.7071f), q = (_sheet.Right - _sheet.Up) * (arm * 0.7071f);
                _sheet.Hard(c - p, c + p, 0.03f, Tint(_theirs), 1.2f, fade);
                _sheet.Hard(c - q, c + q, 0.03f, Tint(_theirs), 1.2f, fade);
            }
        }
    }
}
