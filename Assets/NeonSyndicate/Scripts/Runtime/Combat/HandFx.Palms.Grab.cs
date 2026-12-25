using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// The giant hand: it grows out of a crack in the air behind the enemy, closes round him, holds him, flings him, opens and
    /// breaks. The hand itself is an echo hand of crystal light (HandLight.Lead); where that draws nothing, a plain claw of the
    /// table stands in. Ember is coal and magma, Storm crystal with arcs, Void night with stones round it, Glass holds him in ice.
    /// </summary>
    public static partial class HandFx
    {
        private sealed class PalmGrab : GiantHand
        {
            private HandTone _tone;
            private int _seed, _phase;
            private EchoHand _echo;
            private Transform _body;
            private Vector3 _crack, _target, _at, _look, _vel;
            private Quaternion _facing = Quaternion.identity;
            private float _age, _phaseAge, _reach, _bodyHigh, _unfed, _size;
            private bool _calm;

            /// <summary>True while it reaches, holds or breaks.</summary>
            public bool Busy { get { return _phase != 0; } }
            public float Age { get { return _age; } }

            public void Begin(HandTone tone, int seed)
            {
                _tone = tone; _seed = seed; _phase = 0; _age = 0f; _echo = null; _body = null; _calm = PCalm; _size = HandPalmRules.GiantSize;
            }

            public override void Reach(Vector3 from, Transform body, float bodyHeight, float seconds)
            {
                _body = body;
                ReachAt(from, body != null ? body.position + Vector3.up * (bodyHeight * 0.5f) : from, bodyHeight, seconds);
            }

            /// <summary>
            /// How the hand lies round a body that stands: the palm looks at the player, the thumb is up, the fingers come round
            /// him from the side, as a hand holds a bottle. So the head and the legs stay in sight.
            /// </summary>
            private static Quaternion Round(Vector3 look)
            {
                Vector3 flat = Norm(new Vector3(look.x, 0f, look.z), Vector3.back);
                return Facing(flat, Vector3.Cross(Vector3.up, flat));
            }

            /// <summary>The same with a place instead of a body.</summary>
            public void ReachAt(Vector3 from, Vector3 target, float bodyHeight, float seconds)
            {
                Vector3 dir = Norm(new Vector3(target.x - from.x, 0f, target.z - from.z), Vector3.forward);
                _target = target; _bodyHigh = Mathf.Max(1f, bodyHeight);
                _size = HandPalmRules.GiantFor(_bodyHigh);
                _crack = target + dir * (_size * 0.56f) + Vector3.up * (_size * 0.2f);
                _look = -dir; _at = _crack;
                _reach = Mathf.Max(0.05f, seconds);
                _phase = 1; _phaseAge = 0f; _age = 0f; _unfed = 0f;
                if (_pOffline) return;
                _facing = Round(_look);
                _echo = HandLight.Lead(HandShape.Claw, false, _tone);
                PalmVoice(HandSound.Grab, _tone.Family, _crack, 1f);
            }

            public override void Hold(Vector3 at, Quaternion facing)
            {
                if (_phase == 0 || _phase == 3) return;
                if (_phase == 1)
                {
                    _phase = 2; _phaseAge = 0f;
                    if (_echo != null) _echo.Shape(HandShape.Grip, HandPalmRules.GripSeconds);
                    PalmVoice(HandSound.Crush, _tone.Family, at, 0.9f);
                }
                _at = at; _unfed = 0f;
                if (_pOffline) return;
                // The caller says where the player looks (the way of the throw): the palm looks back at him and turns with him.
                _look = -(facing * Vector3.forward);
                _facing = Quaternion.RotateTowards(_facing, Round(_look), 720f * Time.deltaTime);
            }

            /// <summary>For pictures made without the engine: holds without a turn.</summary>
            public void HoldAt(Vector3 at, Vector3 look)
            {
                if (_phase == 1) { _phase = 2; _phaseAge = 0f; }
                _at = at; _look = look; _unfed = 0f;
            }

            public override void Throw(Vector3 velocity)
            {
                if (_phase == 0 || _phase == 3) return;
                End(velocity, _size * 0.47f);
                PalmVoice(HandSound.Fling, _tone.Family, _at, 1f);
            }

            public override void Drop()
            {
                if (_phase == 0 || _phase == 3) return;
                End(Vector3.down * 2f, _size * 0.3f);
            }

            private void End(Vector3 push, float size)
            {
                _phase = 3; _phaseAge = 0f; _vel = push;
                if (_echo != null) { _echo.Shape(HandShape.Claw, 0.06f); _echo.Break(push); _echo = null; }
                PalmBurst(_tone.Family, _tone.Rarity, _at, push, size);
            }

            /// <summary>One frame; false when there is nothing to draw.</summary>
            public bool Step(float dt)
            {
                if (_phase == 0) return false;
                _age += dt; _phaseAge += dt; _unfed += dt;
                WarFamily f = _tone.Family;
                _hard = f == WarFamily.Glass;
                float size = _size;
                if (_phase == 1)
                {
                    float g = Mathf.Clamp01(_phaseAge / _reach);
                    if (_body != null) _target = _body.position + Vector3.up * (_bodyHigh * 0.5f);
                    _at = Vector3.Lerp(_crack, _target, g * g);
                    Crack(Mathf.Clamp01(_phaseAge / (_reach * 0.4f)), 1f);
                    Show(size * Mathf.Lerp(0.25f, 1f, g), g, 0f);
                    if (_phaseAge > _reach + 0.8f) Drop();
                    return true;
                }
                if (_phase == 2)
                {
                    float close = Mathf.Clamp01(_phaseAge / HandPalmRules.GripSeconds);
                    if (_phaseAge < 0.35f) Crack(1f, 1f - _phaseAge / 0.35f);
                    Show(size, 1f, close);
                    Dress(size, close);
                    // The hard frame when it shuts.
                    if (_phaseAge >= HandPalmRules.GripSeconds && _phaseAge < HandPalmRules.GripSeconds + 0.12f)
                        Star(_at, size * 0.45f, 8, _seed, Al(Core(f), 1f - (_phaseAge - HandPalmRules.GripSeconds) / 0.12f));
                    if (_unfed > 1f) Drop();
                    return true;
                }
                if (_phaseAge > 0.5f) { _phase = 0; _body = null; return false; }
                // It opens while it breaks, and the thrown body drags the family behind it.
                float kk = HandPalmRules.Fall(_phaseAge, 0.2f);
                if (kk > 0.01f) Claw(size * (1f + _phaseAge), 0f, kk);
                if (_body != null && _vel.sqrMagnitude > 9f)
                {
                    float k = HandPalmRules.Fall(_phaseAge, 0.5f);
                    Vector3 p = _body.position + Vector3.up * (_bodyHigh * 0.5f), back = -_vel.normalized;
                    for (int i = 0; i < 6; i++)
                    {
                        Vector3 d = Norm(back + new Vector3(PH(_seed, i) - 0.5f, PH(_seed, i + 9) - 0.3f, PH(_seed, i + 18) - 0.5f) * 0.7f, back);
                        Sliver(true, p, d, 1.3f, 0.3f, Al(Dusk(f), k * 0.7f), Al(Dusk(f), 0f));
                        Sliver(false, p, d, 1.1f, 0.16f, Al(Core(f), k), Al(Body(f), k * 0.2f));
                    }
                }
                return true;
            }

            private void Show(float size, float shown, float close)
            {
                if (_echo != null)
                {
                    _echo.Set(_at, _facing, size, shown);
                    if (_echo.Live) return;
                }
                Claw(size, close, shown);
            }

            /// <summary>The crack in the air it comes out of: jagged, in the family's way.</summary>
            private void Crack(float grown, float k)
            {
                WarFamily f = _tone.Family;
                float high = _size * 0.95f * grown;
                Vector3 low = _crack - Vector3.up * (high * 0.5f), side = Norm(Vector3.Cross(Vector3.up, _look), Vector3.right);
                if (f == WarFamily.Storm) { Fork(f, low, low + Vector3.up * high, 0.07f, 0.45f, _seed, 8, Al(Core(f), k)); return; }
                Vector3 last = low;
                for (int i = 1; i <= 7; i++)
                {
                    float jag = f == WarFamily.Glass ? (i % 2 == 0 ? 0.22f : -0.22f) : (PH(_seed, i) - 0.5f) * 0.8f;
                    Vector3 p = low + Vector3.up * (high * i / 7f) + side * (i == 7 ? 0f : jag);
                    float w = 0.34f * Mathf.Sin(i / 7f * 3.1416f) + 0.06f;
                    PLine(true, last, p, w, w, Al(Dusk(f), k * 0.96f), Al(Dusk(f), k * 0.96f));
                    PLine(false, last, p, 0.05f, 0.05f, Al(Body(f), k), Al(Core(f), k));
                    if (f == WarFamily.Ember && i % 2 == 0) Sliver(false, p, Vector3.up, 0.5f, 0.14f, Al(Body(f), k), Al(Core(f), k));
                    last = p;
                }
            }

            /// <summary>A plain claw of dark crystal with lit edges: a palm, four fingers of three joints and a thumb, shutting with close.</summary>
            private void Claw(float size, float close, float shown)
            {
                WarFamily f = _tone.Family;
                Vector3 look = Norm(_look, Vector3.forward), right = Norm(Vector3.Cross(Vector3.up, look), Vector3.right), up = Vector3.Cross(look, right);
                Vector3 pc = _at - look * (size * 0.20f) - up * (size * 0.12f);
                Color dk = Al(Dusk(f), 0.95f * shown), body = Al(Body(f), shown), core = Al(Core(f), shown);
                float hw = size * 0.20f, hh = size * 0.20f, fw = size * 0.085f;
                Vector3 a = pc - right * hw * 0.85f - up * hh, b = pc + right * hw * 0.85f - up * hh, c = pc + right * hw + up * hh, d = pc - right * hw + up * hh;
                PQuad(true, a, b, c, d, dk, dk, dk, dk);
                PLine(false, a, b, 0.05f, 0.05f, body, body); PLine(false, b, c, 0.05f, 0.05f, body, core);
                PLine(false, c, d, 0.05f, 0.05f, core, core); PLine(false, d, a, 0.05f, 0.05f, core, body);
                if (f == WarFamily.Glass) PQuad(false, a, b, c, d, Al(Body(f), 0.25f * shown), Al(Body(f), 0.25f * shown), Al(Body(f), 0.1f * shown), Al(Body(f), 0.25f * shown));
                for (int k = 0; k < 5; k++)
                {
                    bool thumb = k == 4;
                    Vector3 at = thumb ? pc - right * hw - up * (hh * 0.3f) : pc + right * ((k - 1.5f) * hw * 0.52f) + up * hh;
                    Vector3 grow = thumb ? Norm(-right + up * 0.5f, up) : Norm(up + right * ((k - 1.5f) * 0.16f * (1f - close)), up);
                    float bend = (thumb ? 0.5f : 0.25f) + close * 0.75f;
                    float len = size * (thumb ? 0.22f : k == 0 || k == 3 ? 0.27f : 0.31f);
                    for (int j = 0; j < 3; j++)
                    {
                        Vector3 dir = Norm(grow * Mathf.Cos(bend) + look * Mathf.Sin(bend), grow);
                        Vector3 to = at + dir * len;
                        float w0 = fw * (1f - j * 0.2f), w1 = j == 2 ? fw * 0.12f : fw * (0.8f - j * 0.2f);
                        PLine(true, at, to, w0 * 2f, w1 * 2f, dk, dk);
                        PLine(false, at, to, w0 * 0.35f, w1 * 0.35f, body, j == 2 ? core : body);
                        if (f == WarFamily.Ember && j == 0) Chunk(at, fw * 1.1f, _seed + k, dk, Al(Core(f), shown * (0.6f + 0.4f * Mathf.Sin(_pClock * 9f + k))));
                        at = to; len *= 0.78f; bend += 0.42f + close * 0.55f;
                    }
                }
            }

            /// <summary>What the family adds while it holds him.</summary>
            private void Dress(float size, float close)
            {
                WarFamily f = _tone.Family;
                Color body = Body(f), core = Core(f), dk = Dusk(f);
                Vector3 look = Norm(_look, Vector3.forward), right = Norm(Vector3.Cross(Vector3.up, look), Vector3.right);
                int tick = _seed + (int)(_pClock * 20f) * 3;
                switch (f)
                {
                    case WarFamily.Ember:
                    {
                        int n = HandPalmRules.Amount(10, _calm);
                        for (int i = 0; i < n; i++)
                        {
                            float s = HandPalmRules.Loop(PH(_seed, i) + _pClock * 1.9f);
                            Vector3 p = _at + right * ((PH(_seed, i + 20) - 0.5f) * size * 0.5f) + Vector3.up * (size * 0.2f - s * s * size * 0.6f) - look * (size * 0.1f);
                            Sliver(false, p, Vector3.down, 0.2f + 0.3f * s, 0.09f, Al(core, 1f), Al(body, 1f - s));
                        }
                        break;
                    }
                    case WarFamily.Storm:
                    {
                        int n = HandPalmRules.Amount(4, _calm);
                        for (int i = 0; i < n; i++)
                        {
                            float a0 = PH(tick, i) * 6.2832f, a1 = a0 + 1.2f + PH(tick, i + 5);
                            Vector3 p0 = _at + (right * Mathf.Cos(a0) + Vector3.up * Mathf.Sin(a0)) * (size * 0.36f);
                            Vector3 p1 = _at + (right * Mathf.Cos(a1) + Vector3.up * Mathf.Sin(a1)) * (size * 0.36f) + look * (size * 0.15f);
                            Fork(f, p0, p1, 0.04f, 0.25f, _seed + i * 5, 5, Al(i == 0 ? core : body, 1f));
                        }
                        break;
                    }
                    case WarFamily.Void:
                    {
                        int n = HandPalmRules.Amount(8, _calm);
                        for (int i = 0; i < n; i++)
                        {
                            float an = i * 6.2832f / n + _pClock * (1.4f + close);
                            Vector3 p = _at + (right * Mathf.Cos(an) + look * Mathf.Sin(an)) * (size * (0.55f - 0.12f * close)) + Vector3.up * (Mathf.Sin(an * 2f + i) * size * 0.14f);
                            Chunk(p, 0.12f + 0.08f * PH(_seed, i), _seed + i * 3, Al(dk, 0.96f), Al(body, 1f));
                        }
                        Arcs(_at, size * 0.34f * (1.2f - 0.2f * close), 0.10f, 4, -_pClock * 3f, Al(body, close));
                        break;
                    }
                    default:
                    {
                        // He stands in a block of clear ice: six edges, two faces, the top cut slanted.
                        float r = 0.34f * _bodyHigh, h = _bodyHigh + 0.5f;
                        Vector3 low = _at - Vector3.up * (h * 0.5f);
                        Vector3 last = low + right * r, lastTop = last + Vector3.up * (h * 0.9f);
                        for (int i = 1; i <= 6; i++)
                        {
                            float an = i * 1.0472f;
                            Vector3 p = low + (right * Mathf.Cos(an) + look * Mathf.Sin(an)) * r, top = p + Vector3.up * (h * (i % 2 == 0 ? 0.9f : 1.05f));
                            PEdged(f, p, top, 0.03f, Al(core, close), Al(core, close));
                            PLine(false, last, p, 0.03f, 0.03f, Al(body, close), Al(body, close));
                            PLine(false, lastTop, top, 0.03f, 0.03f, Al(core, close), Al(core, close));
                            if (i % 3 == 1) PQuad(false, last, p, top, lastTop, Al(body, 0.2f * close), Al(body, 0.2f * close), Al(body, 0.08f * close), Al(body, 0.2f * close));
                            last = p; lastTop = top;
                        }
                        break;
                    }
                }
                if (HandPalmRules.Rim(_tone.Rarity)) Cut(_at, size * 0.42f, 0.07f, _pClock * 0.8f, Al(Rare(_tone.Rarity), close));
            }
        }
    }
}
