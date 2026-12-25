using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// The twin beam of both palms. Ember is a stream of fire that widens, Storm three braided forks with a burst at their end,
    /// Void no line at all: a dark ball that hangs at the end with threads to both palms and matter falling into it, Glass one
    /// thin cutting ray that splits in three behind the first body. Nothing in it stands still.
    /// </summary>
    public static partial class HandFx
    {
        private sealed class PalmBeam : HandBeam
        {
            private HandTone _tone;
            private int _seed, _idle;
            private Vector3 _r, _l, _e, _fr, _fe;
            private bool _struck, _on, _fed, _ending, _calm;
            private float _power, _age, _endAge, _loopAt;
            private EchoHand _palmR, _palmL;

            /// <summary>True while it burns or fades.</summary>
            public bool Busy { get { return _on || _ending; } }
            public float Age { get { return _age; } }

            public void Begin(HandTone tone, int seed)
            {
                _tone = tone; _seed = seed; _on = false; _ending = false; _fed = false; _age = 0f; _endAge = 0f; _idle = 0; _power = 0f;
            }

            public override void Set(Vector3 right, Vector3 left, Vector3 end, bool struck, float power)
            {
                if (_ending) return;
                if (!_on)
                {
                    _on = true; _age = 0f; _calm = PCalm;
                    _palmR = _pOffline ? null : HandLight.Lead(HandShape.Palm, false, _tone);
                    _palmL = _pOffline ? null : HandLight.Lead(HandShape.Palm, true, _tone);
                    PalmVoice(HandSound.BeamStart, _tone.Family, (right + left) * 0.5f, 0.9f);
                    _loopAt = HandSounds.Seconds(HandSound.BeamStart) * 0.6f;
                }
                _r = right; _l = left; _e = end; _struck = struck; _power = Mathf.Clamp01(power); _fed = true;
                Vector3 n;
                _fr = BattleFx.Ground((right + left) * 0.5f, out n) + n * 0.05f;
                _fe = BattleFx.Ground(end, out n) + n * 0.05f;
            }

            /// <summary>Its light on the floor. Seen from behind the beam itself is short, the streak shows how far it reaches.</summary>
            private void Streak(WarFamily f, float w, float k)
            {
                if (_fr.y > _r.y - 0.4f) return;
                bool hard = _hard;
                _hard = false;
                float flick = 0.86f + 0.14f * Mathf.Sin(_pClock * 31f);
                // It fades at both ends: cut off straight it looked like a carpet.
                bool dark = f == WarFamily.Void;
                Vector3 run = (_fe - _fr) * 0.18f, mid = Vector3.Lerp(_fr, _fe, 0.7f), far = _fe + run;
                Color none = Al(dark ? Dusk(f) : Body(f), 0f), full = Al(none, k * (dark ? 0.8f : 0.42f * flick));
                PFlat(dark, _fr, mid, 0.4f + w, 1.2f + w * 1.6f, none, full);
                PFlat(dark, mid, far, 1.2f + w * 1.6f, 0.7f + w, full, none);
                _hard = hard;
            }

            /// <summary>Two hands of crystal light stand before his palms and press the beam out between them, as long as it burns.</summary>
            private void Palms(Vector3 mid, Vector3 dir, float k)
            {
                if (_palmR == null || _palmL == null) return;
                Vector3 side = Norm(Vector3.Cross(Vector3.up, dir), Vector3.right), up = Norm(Vector3.Cross(dir, side), Vector3.up);
                float size = (0.62f + 0.28f * _power) * Wide, grown = Mathf.Clamp01(_age / 0.1f) * k;
                float beat = 1f + 0.03f * Mathf.Sin(_pClock * 23f);
                Vector3 at = mid + dir * (0.42f * Wide);
                Quaternion look = Facing(dir, up);
                _palmR.Set(at + side * (size * 0.42f), look, size * beat, grown);
                _palmL.Set(at - side * (size * 0.42f), look, size * beat, grown);
            }

            public override void Off(bool burst)
            {
                if (!_on) return;
                _on = false; _ending = true; _endAge = 0f;
                Vector3 push = Norm(_e - (_r + _l) * 0.5f, Vector3.forward) * 4f;
                if (_palmR != null) _palmR.Break(push);
                if (_palmL != null) _palmL.Break(push);
                _palmR = null; _palmL = null;
                if (burst)
                {
                    PalmBurst(_tone.Family, _tone.Rarity, _e, _e - (_r + _l) * 0.5f, _tone.Family == WarFamily.Void ? HandPalmRules.VoidBurst * 0.5f * Wide : 1f);
                }
                PalmVoice(HandSound.BeamEnd, _tone.Family, _e, burst ? 1f : 0.6f);
            }

            private float Wide { get { return HandPalmRules.Wide(_tone.Crowd); } }

            /// <summary>One frame; false when there is nothing to draw.</summary>
            public bool Step(float dt)
            {
                if (!_on && !_ending) return false;
                _age += dt;
                if (_on)
                {
                    // Nobody led it for a few frames: it ends by itself instead of hanging in the air.
                    if (_fed) _idle = 0; else if (++_idle > 4) Off(false);
                    _fed = false;
                    // The holding sound is one second long and is started again as it ends.
                    if (_on && _age >= _loopAt)
                    {
                        PalmVoice(HandSound.BeamLoop, _tone.Family, (_r + _l) * 0.5f, 0.55f + 0.3f * _power);
                        _loopAt = _age + Mathf.Max(0.3f, HandSounds.Seconds(HandSound.BeamLoop) * 0.92f);
                    }
                }
                float k = Mathf.Clamp01(_age / 0.08f);
                if (_ending)
                {
                    _endAge += dt;
                    if (_endAge >= 0.25f) { _ending = false; return false; }
                    k = HandPalmRules.Fall(_endAge, 0.25f);
                }
                Vector3 mid = (_r + _l) * 0.5f, dir = _e - mid;
                float len = dir.magnitude;
                if (len < 0.3f) return true;
                dir /= len;
                WarFamily f = _tone.Family;
                _hard = f == WarFamily.Glass;
                float w = HandPalmRules.BeamWidth(_power) * Wide;
                // The start: both palms flare, the hard frame of the beam.
                if (_age < 0.12f)
                {
                    Star(_r, 0.5f, 5, _seed, Al(Core(f), 1f - _age / 0.12f));
                    Star(_l, 0.5f, 5, _seed + 1, Al(Core(f), 1f - _age / 0.12f));
                }
                Streak(f, w, k);
                Palms(mid, dir, k);
                if (f != WarFamily.Void)
                {
                    // Both palms burn as long as it lasts.
                    int burn = _seed + (int)(_pClock * 24f);
                    Star(_r, 0.2f + w * 0.5f, 6, burn, Al(Core(f), k * 0.9f));
                    Star(_l, 0.2f + w * 0.5f, 6, burn + 9, Al(Core(f), k * 0.9f));
                }
                Vector3 mouth = mid + dir * Mathf.Min(0.7f, len * 0.3f);
                switch (f)
                {
                    case WarFamily.Ember: Ember(mouth, dir, len, w, k); break;
                    case WarFamily.Storm: Storm(mouth, dir, w, k); break;
                    case WarFamily.Void: Dark(k); break;
                    default: Glass(mouth, dir, w, k); break;
                }
                if (HandPalmRules.Rim(_tone.Rarity))
                {
                    Vector3 at = f == WarFamily.Void ? _e : mouth;
                    float rr = f == WarFamily.Void ? HandPalmRules.VoidRadius(_power) * Wide + 0.14f : w * 0.9f + 0.1f;
                    Cut(at, rr, 0.05f, _pClock * 0.8f, Al(Rare(_tone.Rarity), k));
                    int ring = HandPalmRules.RingShards(_tone.Rarity);
                    Vector3 s1 = Across(at, dir), s2 = Vector3.Cross(dir, s1);
                    for (int n = 0; n < ring; n++)
                    {
                        float an = n * 6.2832f / ring - _pClock * 2.5f;
                        Vector3 d = s1 * Mathf.Cos(an) + s2 * Mathf.Sin(an);
                        Sliver(false, at + d * (rr + 0.12f), d, 0.2f, 0.06f, Al(Rare(_tone.Rarity), k), Al(Core(f), k));
                    }
                }
                return true;
            }

            /// <summary>A stream of fire: tongues race along it, coal between them; it is as wide as it burns (0.35 m to 1.6 m half width).</summary>
            private void Ember(Vector3 mouth, Vector3 dir, float len, float w, float k)
            {
                WarFamily f = WarFamily.Ember;
                Color body = Body(f), core = Core(f), dk = Dusk(f);
                Vector3 s1 = Across(mouth, dir), s2 = Vector3.Cross(dir, s1);
                float grow = 0.45f + 0.55f * _power;
                float end = HandPalmRules.EmberHalf(len) * Wide * grow, start = HandPalmRules.EmberHalf(0f) * Wide * grow;
                Sliver(false, _r, Norm(mouth - _r, dir), (mouth - _r).magnitude * 1.3f, w * 0.8f, Al(core, k), Al(body, k));
                Sliver(false, _l, Norm(mouth - _l, dir), (mouth - _l).magnitude * 1.3f, w * 0.8f, Al(core, k), Al(body, k));
                // The body of the stream: a dark smoky cone, the fire in it, a hot heart. Its edge is torn by the tongues.
                PLine(true, mouth, _e, start * 2.3f, end * 2.2f, Al(dk, k * 0.6f), Al(dk, k * 0.3f));
                PLine(false, mouth, _e, start * 1.5f, end * 1.5f, Al(body, k * 0.8f), Al(body, k * 0.45f));
                PLine(false, mouth, Vector3.Lerp(mouth, _e, 0.8f), start * 0.7f, end * 0.25f, Al(core, k), Al(core, k * 0.5f));
                int n = HandPalmRules.Amount(44, _calm);
                for (int i = 0; i < n; i++)
                {
                    float s = HandPalmRules.Loop(PH(_seed, i) + _pClock * 2.4f);
                    float half = Mathf.Lerp(start, end, s);
                    float an = PH(_seed, i + 50) * 6.2832f, rad = half * (0.25f + 0.7f * PH(_seed, i + 100));
                    Vector3 p = Vector3.Lerp(mouth, _e, s) + (s1 * Mathf.Cos(an) + s2 * Mathf.Sin(an)) * rad + Vector3.up * (s * s * 0.3f);
                    if (i % 5 == 4) { Chunk(p, 0.09f + 0.09f * s, _seed + i, Al(dk, k), Al(core, k)); continue; }
                    Vector3 d = Norm(dir + Vector3.up * (0.15f + 0.3f * s), dir);
                    float l = (0.9f + 1.2f * PH(_seed, i + 150)) * (0.5f + s) * (0.6f + half);
                    Sliver(true, p - d * 0.08f, d, l * 1.1f, (0.22f + 0.5f * s) * (0.6f + half), Al(dk, k * 0.7f), Al(dk, k * 0.3f));
                    Sliver(false, p, d, l, (0.14f + 0.34f * s) * (0.6f + half), Al(i % 4 == 0 ? core : body, k * 0.85f), Al(body, k * 0.8f));
                }
                if (!_struck) return;
                int flick = _seed + (int)(_pClock * 20f);
                for (int i = 0; i < 5; i++)
                {
                    Vector3 d = Norm(Vector3.up + s1 * (PH(flick, i) - 0.5f) * 1.6f - dir * 0.3f, Vector3.up);
                    Sliver(false, _e, d, 0.8f + 0.9f * PH(flick, i + 9), 0.3f, Al(body, k), Al(core, k));
                }
            }

            /// <summary>Three braided forks that turn round each other, and a burst where they end (the jumps are drawn by the rules).</summary>
            private void Storm(Vector3 mouth, Vector3 dir, float w, float k)
            {
                WarFamily f = WarFamily.Storm;
                Color body = Body(f), core = Core(f), dk = Dusk(f);
                Vector3 s1 = Across(mouth, dir), s2 = Vector3.Cross(dir, s1);
                Fork(f, _r, mouth, 0.04f, 0.08f, _seed + 3, 3, Al(core, k));
                Fork(f, _l, mouth, 0.04f, 0.08f, _seed + 5, 3, Al(core, k));
                int segs = _calm ? 12 : 20, tick = _seed + (int)(_pClock * 30f) * 13;
                float length = (_e - mouth).magnitude;
                // The body: a river of light that the braids run round. Without it the beam is a knot of wire from behind.
                PLine(true, mouth, _e, w * 2.8f, w * 2.2f, Al(dk, k * 0.4f), Al(dk, k * 0.4f));
                PLine(false, mouth, _e, w * 1.7f, w * 1.3f, Al(body, k * 0.75f), Al(body, k * 0.6f));
                PLine(false, mouth, _e, w * 0.5f, w * 0.4f, Al(core, k), Al(core, k));
                for (int j = 0; j < 3; j++)
                {
                    Vector3 last = mouth;
                    for (int i = 1; i <= segs; i++)
                    {
                        float u = i / (float)segs, env = Mathf.Sin(u * 3.1416f), ph = u * length * 1.3f + j * 2.094f - _pClock * 22f;
                        Vector3 p = Vector3.Lerp(mouth, _e, u) + (s1 * Mathf.Cos(ph) + s2 * Mathf.Sin(ph)) * ((0.12f + w * 0.9f) * env)
                            + (s1 * (PH(tick, i + j * 20) - 0.5f) + s2 * (PH(tick, i + j * 20 + 60) - 0.5f)) * (w * 0.7f * env);
                        PLine(true, last, p, 0.06f + w * 0.16f, 0.06f + w * 0.16f, Al(dk, k * 0.45f), Al(dk, k * 0.45f));
                        PLine(false, last, p, 0.03f + w * 0.07f, 0.03f + w * 0.07f, Al(j == 0 ? core : body, k), Al(j == 0 ? core : body, k));
                        last = p;
                    }
                }
                if (!_struck) return;
                Star(_e, 0.7f + w, 6, tick, Al(core, k));
                for (int i = 0; i < 4; i++)
                {
                    Vector3 d = Norm(s1 * (PH(tick, i + 200) - 0.5f) + s2 * (PH(tick, i + 210) - 0.5f) - dir * 0.2f, s1);
                    Fork(f, _e, _e + d * (0.7f + w), 0.03f, 0.2f, tick + i, 3, Al(body, k));
                }
            }

            /// <summary>The Void: a dark ball at the end that grows with the power, two threads to the palms, matter within 5 m falling in.</summary>
            private void Dark(float k)
            {
                WarFamily f = WarFamily.Void;
                Color rim = Body(f), hot = Core(f), dk = Dusk(f);
                Vector3 c = _e;
                float r = HandPalmRules.VoidRadius(_power) * Wide * (0.4f + 0.6f * k) * (1f + 0.03f * Mathf.Sin(_pClock * 17f));
                for (int h = 0; h < 2; h++)
                {
                    Vector3 from = h == 0 ? _r : _l, last = from;
                    for (int i = 1; i <= 5; i++)
                    {
                        float u = i / 5f;
                        Vector3 p = Vector3.Lerp(from, c, u) + Vector3.up * (Mathf.Sin(u * 3.1416f) * 0.25f * Mathf.Sin(_pClock * 6f + h * 2f + u * 4f));
                        PLine(true, last, p, 0.10f, 0.10f, Al(dk, k * 0.96f), Al(dk, k * 0.96f));
                        PLine(false, last, p, 0.03f, 0.03f, Al(rim, k), Al(hot, k));
                        last = p;
                    }
                }
                Disc(true, c, r * 1.1f, _seed, Al(dk, 0.97f));
                Ring(false, c, r * 0.98f, 0.13f, 14, -_pClock * 4f, Al(rim, k));
                Arcs(c, r * 0.80f, 0.09f, 3, _pClock * 2f, Al(rim, k * 0.75f));
                Arcs(c, r * 0.55f, 0.07f, 2, -_pClock * 6f, Al(hot, k * 0.7f));
                Vector3 s1 = Across(c, Vector3.up), s2 = Norm(Vector3.Cross(_pEye - c, s1), Vector3.up);
                float reach = Mathf.Max(0.5f, HandPalmRules.VoidPull * Wide - r);
                int n = HandPalmRules.Amount(26, _calm);
                for (int i = 0; i < n; i++)
                {
                    // s runs from far out (0) into the rim (1): matter falls in, four times a second each.
                    float s = HandPalmRules.Loop(PH(_seed, i) + _pClock * 4f);
                    float an = PH(_seed, i + 40) * 6.2832f + s * 1.2f, rad = r * 1.05f + (1f - s) * (1f - s) * reach * (0.4f + 0.6f * PH(_seed, i + 70));
                    Vector3 d = s1 * Mathf.Cos(an) + s2 * Mathf.Sin(an), p = c + d * rad;
                    if (p.y < c.y - r - 0.6f) p.y = c.y - r - 0.6f;
                    if (i % 3 == 0) Chunk(p, 0.07f + 0.10f * (1f - s), _seed + i, Al(dk, 0.96f * k), Al(rim, k));
                    else PLine(false, p + d * (0.5f * (1f - s) + 0.1f), p, 0.012f, 0.05f, Al(rim, k * 0.5f), Al(hot, k));
                }
            }

            /// <summary>A lens: one thin cutting ray with glints that race along it; behind the first body it splits in three (8 m, 0 and 14 degrees to each side).</summary>
            private void Glass(Vector3 mouth, Vector3 dir, float w, float k)
            {
                WarFamily f = WarFamily.Glass;
                Color body = Body(f), core = Core(f), dk = Dusk(f);
                PEdged(f, _r, mouth, 0.03f, Al(core, k), Al(core, k));
                PEdged(f, _l, mouth, 0.03f, Al(core, k), Al(core, k));
                float t = w * 0.4f;
                PLine(true, mouth, _e, t * 2.3f, t * 2.3f, Al(dk, k * 0.85f), Al(dk, k * 0.85f));
                PLine(false, mouth, _e, t, t, Al(body, k), Al(body, k));
                PLine(false, mouth, _e, t * 0.35f, t * 0.35f, Al(core, k), Al(core, k));
                int n = HandPalmRules.Amount(14, _calm);
                for (int i = 0; i < n; i++)
                {
                    float s = HandPalmRules.Loop(PH(_seed, i) + _pClock * 7f);
                    Sliver(false, Vector3.Lerp(mouth, _e, s), dir, 0.5f, t * 2.6f, Al(core, k), Al(body, k * 0.2f));
                }
                Vector3 flat = Norm(new Vector3(dir.x, 0f, dir.z), dir), side = Norm(Vector3.Cross(Vector3.up, flat), Vector3.right);
                if (!_struck) return;
                for (int j = -1; j <= 1; j++)
                {
                    Vector3 d = Norm(flat + side * (j * HandPalmRules.SplitTan), flat);
                    Vector3 far = _e + d * HandPalmRules.SplitRays;
                    PLine(true, _e, far, t * 1.8f, t * 0.9f, Al(dk, k * 0.8f), Al(dk, k * 0.3f));
                    PLine(false, _e, far, t * 0.75f, t * 0.25f, Al(core, k), Al(body, k * 0.5f));
                    for (int g = 0; g < 2; g++)
                    {
                        float s = HandPalmRules.Loop(PH(_seed, j + 5 + g * 7) + _pClock * 5f);
                        Sliver(false, Vector3.Lerp(_e, far, s), d, 0.45f, t * 1.9f, Al(core, k), Al(body, 0f));
                    }
                }
                Star(_e, 0.45f + w, 4, _seed + (int)(_pClock * 15f), Al(core, k));
            }
        }
    }
}
