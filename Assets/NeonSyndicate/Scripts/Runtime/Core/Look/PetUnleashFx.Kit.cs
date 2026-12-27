using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// The pooled pieces of the big pet effects (the rite, the sire, the unleashed attacks). Every pair of mesh and
    /// material is one field that draws all its pieces in one call (a particle system that is only used as a drawer:
    /// the places, sizes and turns are written by hand each frame). A piece has a start, a way to arrive, a time to
    /// stand and a way to leave. Small things (shards, motes, rings, arcs) are asked for by timed cues.
    /// </summary>
    internal static class BigKit
    {
        internal const int Fall = 0, Rise = 1, Fly = 2, Arc = 3, Stay = 4;
        internal const int Shrink = 0, Thin = 1, Hide = 2, Sink = 3, Scatter = 4, Drop = 5, Swell = 6, Fade = 7;
        internal const int CueShards = 0, CueMotes = 1, CueRing = 2, CueArc = 3, CueInward = 4, CueGlint = 5, CueCall = 6;
        private const int PieceCap = 200, CueCap = 360, FieldCap = 160;

        private struct Piece
        {
            public bool On, SpinStops;
            public int Owner, Mode, Exit, Seed;
            public float T0, Move, Hold, Out, Flick, SpinRate;
            public Vector3 A, B, C, Size0, Size, Axis;
            public Quaternion Rot;
            public Color Col;
        }

        private sealed class Field
        {
            public ParticleSystem Ps;
            public ParticleSystem.Particle[] Buf;
            public Piece[] P;
            public int Live, High;
            public Mesh Mesh;
            public Material Mat;
        }

        private struct Cue
        {
            public bool On;
            public int Owner, Kind, N;
            public float T, S;
            public WarFamily F;
            public Vector3 P, D;
            public System.Action Call;
        }

        private static readonly List<Field> _fields = new List<Field>();
        private static Cue[] _cues;
        private static int _cueHigh, _cueLive, _frame = -1, _seed;
        private static float _now;
        private static Field _lastField;
        private static int _lastPiece = -1;
        private static Transform _root;
        private static bool _lens;
        private static Vector3 _lensAt, _lensWay;
        private static float _lensHero;

        /// <summary>Who the next pieces and cues belong to: 1 the rite, 2 Unleash. Clear takes them away by this number.</summary>
        internal static int Owner;

        /// <summary>The kit's own clock in seconds; it only runs while Step is called.</summary>
        internal static float Now { get { return _now; } }

        /// <summary>True while anything of this owner still lives.</summary>
        internal static bool Busy(int owner)
        {
            for (int f = 0; f < _fields.Count; f++)
            {
                Field fd = _fields[f];
                if (fd.Live <= 0) continue;
                for (int i = 0; i < fd.High; i++) if (fd.P[i].On && fd.P[i].Owner == owner) return true;
            }
            if (_cues != null) for (int i = 0; i < _cueHigh; i++) if (_cues[i].On && _cues[i].Owner == owner) return true;
            return false;
        }

        /// <summary>Destroys every field and forgets everything.</summary>
        internal static void ResetStatics()
        {
            for (int f = 0; f < _fields.Count; f++)
                if (_fields[f].Ps != null) Object.Destroy(_fields[f].Ps.gameObject);
            _fields.Clear();
            _cues = null;
            _cueHigh = 0;
            _cueLive = 0;
            _frame = -1;
            _now = 0f;
            _seed = 0;
            _lastField = null;
            _lastPiece = -1;
            _root = null;
            _lens = false;
            Owner = 0;
        }

        /// <summary>Takes away every piece and cue of one owner at once.</summary>
        internal static void Clear(int owner)
        {
            for (int f = 0; f < _fields.Count; f++)
            {
                Field fd = _fields[f];
                for (int i = 0; i < fd.High; i++)
                    if (fd.P[i].On && fd.P[i].Owner == owner) { fd.P[i].On = false; fd.Live--; }
                if (fd.Live <= 0) { fd.Live = 0; fd.High = 0; if (fd.Ps != null) fd.Ps.SetParticles(fd.Buf, 0); }
            }
            if (_cues == null) return;
            for (int i = 0; i < _cueHigh; i++)
                if (_cues[i].On && _cues[i].Owner == owner) { _cues[i].On = false; _cues[i].Call = null; _cueLive--; }
        }

        /// <summary>A number from 0 to 1 that is always the same for the same i.</summary>
        internal static float Rnd(int i)
        {
            float s = Mathf.Sin(i * 12.9898f + 4.137f) * 43758.547f;
            return s - Mathf.Floor(s);
        }

        /// <summary>The ground under a point.</summary>
        internal static Vector3 G(Vector3 p)
        {
            Vector3 n;
            return BattleFx.Ground(p, out n);
        }

        /// <summary>A turn that points the y axis of a mesh along a direction.</summary>
        internal static Quaternion Along(Vector3 dir)
        {
            if (dir.sqrMagnitude < 1e-8f) return Quaternion.identity;
            return Quaternion.FromToRotation(Vector3.up, dir.normalized);
        }

        /// <summary>The light of a family at a strength, for the light meshes.</summary>
        internal static Color Light(WarFamily f, float strength, bool hot)
        {
            Color c = hot ? BattleFx.Hot(f) : BattleFx.Tint(f);
            return new Color(c.r, c.g, c.b, strength);
        }

        private static Field FieldOf(Mesh mesh, Material mat)
        {
            Transform root = BattleFx.Root;
            if (root == null) return null;
            if (_root != root) { _fields.Clear(); _root = root; }
            for (int f = 0; f < _fields.Count; f++)
                if (_fields[f].Mesh == mesh && _fields[f].Mat == mat && _fields[f].Ps != null) return _fields[f];
            if (_fields.Count >= FieldCap) return null;
            GameObject go = new GameObject("Big pieces " + mesh.name);
            go.transform.SetParent(root, false);
            ParticleSystem ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            ParticleSystem.MainModule main = ps.main;
            main.loop = true;
            main.playOnAwake = false;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = PieceCap;
            main.gravityModifier = 0f;
            main.startLifetime = 1000f;
            main.startSpeed = 0f;
            main.startSize3D = true;
            main.startRotation3D = true;
            ParticleSystem.EmissionModule emission = ps.emission;
            emission.enabled = false;
            ParticleSystem.ShapeModule shape = ps.shape;
            shape.enabled = false;
            ParticleSystemRenderer r = go.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            r.renderMode = ParticleSystemRenderMode.Mesh;
            r.mesh = mesh;
            r.alignment = ParticleSystemRenderSpace.World;
            ps.Play();
            Field fd = new Field();
            fd.Ps = ps;
            fd.Buf = new ParticleSystem.Particle[PieceCap];
            fd.P = new Piece[PieceCap];
            fd.Mesh = mesh;
            fd.Mat = mat;
            _fields.Add(fd);
            return fd;
        }

        /// <summary>
        /// One piece. It shows after delay, arrives from a to b in move seconds (by mode), stands for hold seconds and
        /// leaves in outT seconds (by exit). Size is in metres for a mesh of one unit. The colour only counts for light.
        /// </summary>
        internal static void Add(Mesh mesh, Material mat, float delay, int mode, Vector3 a, Vector3 b, float move, float hold, float outT, int exit, Vector3 size, Quaternion rot, Color col)
        {
            _lastField = null;
            _lastPiece = -1;
            if (mesh == null || mat == null) return;
            Field fd = FieldOf(mesh, mat);
            if (fd == null) return;
            int slot = -1;
            for (int i = 0; i < PieceCap && slot < 0; i++) if (!fd.P[i].On) slot = i;
            if (slot < 0) return;
            Piece p = default(Piece);
            p.On = true;
            p.Owner = Owner;
            p.Mode = mode;
            p.Exit = exit;
            p.Seed = ++_seed;
            p.T0 = _now + Mathf.Max(0f, delay);
            p.Move = Mathf.Max(0.001f, move);
            p.Hold = Mathf.Max(0f, hold);
            p.Out = Mathf.Max(0.001f, outT);
            p.A = a;
            p.B = b;
            p.C = (a + b) * 0.5f;
            p.Size0 = size;
            p.Size = size;
            p.Rot = rot;
            p.Col = col;
            p.Axis = Vector3.up;
            fd.P[slot] = p;
            fd.Live++;
            if (slot >= fd.High) fd.High = slot + 1;
            _lastField = fd;
            _lastPiece = slot;
        }

        /// <summary>The last piece grows from this size to its own while it arrives.</summary>
        internal static void From(Vector3 size0) { if (_lastField != null) _lastField.P[_lastPiece].Size0 = size0; }

        /// <summary>The last piece: the middle point of an Arc, or the speed it is thrown with by Scatter.</summary>
        internal static void Via(Vector3 c) { if (_lastField != null) _lastField.P[_lastPiece].C = c; }

        /// <summary>The last piece turns about an axis of its own, in degrees a second.</summary>
        internal static void Spin(Vector3 axis, float rate)
        {
            if (_lastField == null) return;
            _lastField.P[_lastPiece].Axis = axis.sqrMagnitude < 1e-6f ? Vector3.up : axis.normalized;
            _lastField.P[_lastPiece].SpinRate = rate;
        }

        /// <summary>The last piece makes this many whole turns about an axis of its own while it arrives, then lies still as it was given.</summary>
        internal static void Tumble(Vector3 axis, float turns)
        {
            if (_lastField == null) return;
            Spin(axis, turns * 360f / _lastField.P[_lastPiece].Move);
            _lastField.P[_lastPiece].SpinStops = true;
        }

        /// <summary>The last piece flickers by this share (light: brightness and length).</summary>
        internal static void Flicker(float share) { if (_lastField != null) _lastField.P[_lastPiece].Flick = share; }

        /// <summary>
        /// A small thing at a time from now. Shards and Motes: d is direction times speed, s the size in metres, n the
        /// count. Ring: d the facing, s the radius, n 1 hot, 2 closing. Arc: from p to d for s seconds. Inward: s the
        /// radius. Glint: n the power, s the range.
        /// </summary>
        internal static void At(float delay, int kind, WarFamily f, Vector3 p, Vector3 d, float s, int n)
        {
            AddCue(delay, kind, f, p, d, s, n, null);
        }

        /// <summary>Calls back at a time from now (the body swap of the rite, its end).</summary>
        internal static void Call(float delay, System.Action call)
        {
            if (call != null) AddCue(delay, CueCall, WarFamily.Ember, Vector3.zero, Vector3.zero, 0f, 0, call);
        }

        private static void AddCue(float delay, int kind, WarFamily f, Vector3 p, Vector3 d, float s, int n, System.Action call)
        {
            if (_cues == null) _cues = new Cue[CueCap];
            int slot = -1;
            for (int i = 0; i < CueCap && slot < 0; i++) if (!_cues[i].On) slot = i;
            if (slot < 0) { if (call != null) call(); return; }
            Cue c = default(Cue);
            c.On = true;
            c.Owner = Owner;
            c.Kind = kind;
            c.N = n;
            c.T = _now + Mathf.Max(0f, delay);
            c.S = s;
            c.F = f;
            c.P = p;
            c.D = d;
            c.Call = call;
            _cues[slot] = c;
            _cueLive++;
            if (slot >= _cueHigh) _cueHigh = slot + 1;
        }

        private static void Fire(ref Cue c)
        {
            switch (c.Kind)
            {
                case CueShards: BattleFx.Shards(c.F, c.P, c.D.normalized, c.D.magnitude, 0.6f, c.S, 1.1f, c.N); break;
                case CueMotes: BattleFx.Motes(c.F, c.P, c.D.normalized, c.D.magnitude, 0.9f, c.S, 1.2f, c.N); break;
                case CueRing:
                    if (c.N == 2) BattleFx.Ring(c.F, c.P, c.D, c.S, c.S * 0.08f, Mathf.Max(0.10f, c.S * 0.03f), 0.4f, false);
                    else BattleFx.Ring(c.F, c.P, c.D, c.S * 0.15f, c.S, Mathf.Max(0.10f, c.S * 0.03f), 0.45f, c.N == 1);
                    break;
                case CueArc: LookPetArcs.Play(c.P, c.D, Mathf.Max(0.05f, c.S)); break;
                case CueInward: BattleFx.Inward(c.F, c.P, c.S, BattleFx.Calm ? (c.N + 1) / 2 : c.N, 0.10f); break;
                case CueGlint: BattleFx.Glint(c.P, c.F, c.N, c.S, 0.45f); break;
                default: if (c.Call != null) c.Call(); break;
            }
        }

        /// <summary>One frame. Safe to call from several classes: only the first call of a frame counts.</summary>
        internal static void Step(float dt)
        {
            if (_frame == Time.frameCount) return;
            _frame = Time.frameCount;
            _now += Mathf.Max(0f, dt);
            if (_cueLive > 0 && _cues != null)
            {
                int high = 0;
                for (int i = 0; i < _cueHigh; i++)
                {
                    if (!_cues[i].On) continue;
                    if (_cues[i].T <= _now)
                    {
                        _cues[i].On = false;
                        _cueLive--;
                        Cue c = _cues[i];
                        _cues[i].Call = null;
                        try { Fire(ref c); } catch (System.Exception e) { Log.Warn("Big pet effects: a cue failed: " + e.Message); }
                    }
                    else high = i + 1;
                }
                _cueHigh = high;
            }
            TakeLens();
            for (int f = 0; f < _fields.Count; f++)
            {
                Field fd = _fields[f];
                if (fd.Live <= 0 || fd.Ps == null) continue;
                StepField(fd);
            }
        }

        /// <summary>Where the camera stands and how far away he is: great pieces of an Unleash make room between the two.</summary>
        private static void TakeLens()
        {
            _lens = false;
            PlayerCamera cam = Game.Cam;
            PlayerController pl = Game.Player;
            if (cam == null || pl == null || cam.InCinematic) return;
            _lensAt = cam.transform.position;
            Vector3 way = MathUtil.Flat(pl.transform.position - _lensAt);
            _lensHero = way.magnitude;
            if (_lensHero < 1f || _lensHero > 24f) return;
            _lensWay = way / _lensHero;
            _lens = true;
        }

        /// <summary>What is left of a piece where it stands now (PetUnleashRules.LensShare). Cracks on the ground hide nobody.</summary>
        private static float LensShare(Vector3 pos, Vector3 size)
        {
            if (size.y < 1.05f) return 1f;
            float x = pos.x - _lensAt.x, z = pos.z - _lensAt.z;
            return PetUnleashRules.LensShare(x * _lensWay.x + z * _lensWay.z, x * _lensWay.z - z * _lensWay.x, _lensHero, size.y, 0.35f * Mathf.Max(Mathf.Abs(size.x), Mathf.Abs(size.z)));
        }

        private static float Over(float u)
        {
            float v = u - 1f;
            return 1f + 2.4f * v * v * v + 1.4f * v * v;
        }

        private static void StepField(Field fd)
        {
            int n = 0, high = 0;
            float tick = Mathf.Floor(_now * 24f);
            for (int i = 0; i < fd.High; i++)
            {
                if (!fd.P[i].On) continue;
                Piece p = fd.P[i];
                float age = _now - p.T0;
                if (age >= p.Move + p.Hold + p.Out) { fd.P[i].On = false; fd.Live--; continue; }
                high = i + 1;
                if (age < 0f) continue;
                Vector3 pos = p.B, size = p.Size;
                float alpha = Mathf.Clamp01(age / 0.05f), spinT = age;
                if (age < p.Move)
                {
                    float u = age / p.Move, e = 1f - (1f - u) * (1f - u);
                    switch (p.Mode)
                    {
                        case Fall: pos = Vector3.Lerp(p.A, p.B, u * u); break;
                        case Rise: e = Over(u); pos = Vector3.LerpUnclamped(p.A, p.B, e); break;
                        case Fly: pos = Vector3.Lerp(p.A, p.B, u); break;
                        case Arc:
                            float w = 1f - u;
                            pos = p.A * (w * w) + p.C * (2f * w * u) + p.B * (u * u);
                            break;
                        default: break;
                    }
                    size = Vector3.LerpUnclamped(p.Size0, p.Size, e);
                    if (p.Exit == Scatter) spinT = 0f;
                }
                else if (age > p.Move + p.Hold)
                {
                    float t = age - p.Move - p.Hold, x = t / p.Out;
                    switch (p.Exit)
                    {
                        case Shrink: size *= 1f - x; break;
                        case Thin: size.x *= 1f - x; size.z *= 1f - x; alpha *= 1f - x; break;
                        case Sink: pos += Vector3.down * (Mathf.Abs(p.Size.y) * 1.05f * x * x); break;
                        case Scatter:
                            pos += p.C * t + Vector3.down * (7f * t * t);
                            if (x > 0.7f) size *= (1f - x) / 0.3f;
                            spinT = t;
                            break;
                        case Drop: pos = Vector3.Lerp(p.B, p.A, x * x); break;
                        case Swell: size *= 1f + 0.7f * x; alpha *= (1f - x) * (1f - x); break;
                        case Fade: alpha *= 1f - x; break;
                        default: size = Vector3.zero; break;
                    }
                }
                else if (p.Exit == Scatter) spinT = 0f;
                if (p.Flick > 0f)
                {
                    float h = Rnd(p.Seed * 7 + (int)tick), h2 = Rnd(p.Seed * 13 + (int)tick + 5);
                    alpha *= 1f - p.Flick * h;
                    size.y *= 1f + 0.3f * p.Flick * (h2 - 0.5f);
                }
                if (_lens && p.Owner == 2)
                {
                    float room = LensShare(pos, size);
                    if (room < 0.03f) continue;
                    if (room < 0.999f) size *= room;
                }
                Quaternion rot = p.Rot;
                if (p.SpinStops) spinT = Mathf.Min(age, p.Move);
                if (p.SpinRate != 0f) rot = rot * Quaternion.AngleAxis(p.SpinRate * spinT, p.Axis);
                Color c = p.Col;
                c.a = Mathf.Clamp01(c.a * alpha);
                fd.Buf[n].position = pos;
                fd.Buf[n].velocity = Vector3.zero;
                fd.Buf[n].startSize3D = size;
                fd.Buf[n].rotation3D = rot.eulerAngles;
                fd.Buf[n].angularVelocity3D = Vector3.zero;
                fd.Buf[n].startColor = c;
                fd.Buf[n].startLifetime = 1000f;
                fd.Buf[n].remainingLifetime = 500f;
                fd.Buf[n].randomSeed = (uint)p.Seed;
                n++;
            }
            fd.High = high;
            if (fd.Live < 0) fd.Live = 0;
            fd.Ps.SetParticles(fd.Buf, n);
        }
    }
}
