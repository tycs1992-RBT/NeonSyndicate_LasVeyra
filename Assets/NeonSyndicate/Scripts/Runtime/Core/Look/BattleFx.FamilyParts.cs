using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// The drawing table of the four languages: every ribbon, wedge, needle, block, pane, splinter and ground mark of
    /// BattleFx.Family is written as plain coloured triangles into two meshes, one that glows and one that covers (the
    /// black of the Void and the burns). Two draw calls for everything, no textures, so every edge is hard.
    /// </summary>
    public static partial class BattleFx
    {
        private const int FLightQuads = 2048, FDarkQuads = 768, FPartCap = 384, FBoltCap = 64, FMarkCap = 12;
        private const int KShard = 0, KPane = 1, KStreak = 2, KWedge = 3, KBlock = 4, KFloat = 5, KDust = 6, KPull = 7, KStand = 8, KSpike = 9, KCore = 10, KHole = 11;

        private struct FPart
        {
            public Vector3 P, V, U, W, Om, Home;
            public float Age, Life, Grav, Drag, Floor, Su, Sw, H;
            public Color C0, C1;
            public int Kind;
            public bool Dark, Live;
            public WarFamily F;
        }

        private struct FBolt
        {
            public Vector3 A, B;
            public float Age, Life, Delay, Width, Wild;
            public int Seed, Segs;
            public WarFamily F;
            public bool Live, Fixed;
        }

        private struct FMark
        {
            public WarFamily F;
            public Vector3 At, X, Z;
            public float Age, Life, Size;
            public int Seed, N;
            public bool Live;
        }

        private static Vector3[] _fv, _gv;
        private static Color[] _fc, _gc;
        private static int[] _fIdx;
        private static int _fn, _gn, _fDropped;
        private static Mesh _fMesh, _gMesh;
        private static MeshRenderer _fRend, _gRend;
        private static Material _fLight, _fDark;
        private static Vector3 _camPos, _camRight = Vector3.right, _camUp = Vector3.up, _camFwd = Vector3.forward;
        private static uint _fSeed = 2463534242u;
        private static int _fFrame;
        private static bool _famAwake, _offline;
        private static int _spikeLive;
        private static float _famEye = 1f, _offlineEye = 1f;
        private static int _famEyeId;
        private static bool _famEyeKnown;
        private static float _offlineFloor;

        private static readonly FPart[] _fp = new FPart[FPartCap];
        private static readonly FBolt[] _fb = new FBolt[FBoltCap];
        private static readonly FMark[] _fm = new FMark[FMarkCap];
        private static readonly Vector2[] _mkA = new Vector2[FMarkCap * BattleFxFamilyRules.TraceSegments], _mkB = new Vector2[FMarkCap * BattleFxFamilyRules.TraceSegments];
        private static readonly float[] _mkW = new float[FMarkCap * BattleFxFamilyRules.TraceSegments];
        private static readonly Vector2[] _tmpA = new Vector2[BattleFxFamilyRules.TraceSegments], _tmpB = new Vector2[BattleFxFamilyRules.TraceSegments];
        private static readonly float[] _tmpW = new float[BattleFxFamilyRules.TraceSegments];
        private static int _fpNext, _fbNext, _fmNext, _fpLive, _fbLive, _fmLive;

        /// <summary>How many triangles the two meshes of the family effects held in the last frame (glowing, covering).</summary>
        public static int FamilyTriangles { get { return (_fn + _gn) / 2; } }

        /// <summary>How many pieces were left out since the start because the table was full.</summary>
        public static int FamilyDropped { get { return _fDropped; } }

        private static void ResetParts()
        {
            _fMesh = null; _gMesh = null; _fRend = null; _gRend = null; _fLight = null; _fDark = null;
            _famAwake = false;
            _offline = false;
            _spikeLive = 0; _famEye = 1f; _offlineEye = 1f;
            _fn = 0; _gn = 0; _fDropped = 0; _fpNext = 0; _fbNext = 0; _fmNext = 0; _fpLive = 0; _fbLive = 0; _fmLive = 0;
            for (int i = 0; i < FPartCap; i++) _fp[i].Live = false;
            for (int i = 0; i < FBoltCap; i++) _fb[i].Live = false;
            for (int i = 0; i < FMarkCap; i++) _fm[i].Live = false;
        }

        /// <summary>How much brighter than a white wall the light of a swing or a hit is (above 1 it blooms).</summary>
        private const float FamilyGain = 2f;

        /// <summary>Builds the two meshes once.</summary>
        private static bool PartsReady()
        {
            if (_fRend != null && _gRend != null) return true;
            Transform root = Root;
            if (root == null) return false;
            Tables();
            // Laid over the picture instead of added to it: an added orange turns cream against a bright sky, a laid one stays
            // orange by day and still glows at night.
            _fLight = LightMat("Battle family light", Color.white, null);
            if (_fLight.HasProperty("_DstBlend"))
            {
                _fLight.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
                _fLight.color = new Color(FamilyGain, FamilyGain, FamilyGain, 1f);
            }
            _fDark = Mats.SpriteMat("Battle family dark", Color.white, null);
            if (_fLight.HasProperty("_Cull")) _fLight.SetFloat("_Cull", 0f);
            if (_fDark.HasProperty("_Cull")) _fDark.SetFloat("_Cull", 0f);
            _gMesh = new Mesh { name = "Battle family dark" };
            _gMesh.MarkDynamic();
            _fMesh = new Mesh { name = "Battle family light" };
            _fMesh.MarkDynamic();
            _gRend = Part("Family dark", root, _gMesh, _fDark);
            _fRend = Part("Family light", root, _fMesh, _fLight);
            _gRend.sortingOrder = 0;
            _fRend.sortingOrder = 1;
            _gRend.enabled = false;
            _fRend.enabled = false;
            return true;
        }

        /// <summary>
        /// For pictures made without the engine (the offline preview of the family looks): the drawing table alone, a
        /// camera given by hand and a flat floor. Nothing of the scene is touched, and no light is ever added.
        /// </summary>
        internal static void FamilyOffline(Vector3 eye, Vector3 right, Vector3 up, Vector3 forward, float floor)
        {
            _offline = true;
            _offlineFloor = floor;
            _camPos = eye; _camRight = right; _camUp = up; _camFwd = forward;
            Tables();
        }

        /// <summary>For the offline preview: how far the eye of the picture is open (1 day, 3.5 full night).</summary>
        internal static void FamilyOfflineEye(float eye) { _offlineEye = Mathf.Max(1f, eye); }

        /// <summary>True with reduced effects. The offline preview always shows the full look.</summary>
        private static bool FCalm { get { return !_offline && Calm; } }

        /// <summary>The floor under a point (the flat floor of the offline preview without the engine).</summary>
        private static Vector3 FloorUnder(Vector3 at)
        {
            if (_offline) return new Vector3(at.x, _offlineFloor, at.z);
            Vector3 normal;
            return Ground(at, out normal);
        }

        private static void Tables()
        {
            if (_fv != null) return;
            _fv = new Vector3[FLightQuads * 4]; _fc = new Color[FLightQuads * 4];
            _gv = new Vector3[FDarkQuads * 4]; _gc = new Color[FDarkQuads * 4];
            _fIdx = new int[FLightQuads * 6];
            for (int q = 0, k = 0; q < FLightQuads; q++)
            {
                int v = q * 4;
                _fIdx[k++] = v; _fIdx[k++] = v + 1; _fIdx[k++] = v + 2; _fIdx[k++] = v; _fIdx[k++] = v + 2; _fIdx[k++] = v + 3;
            }
        }

        // ------------------------------------------------------------------ chance, without garbage

        private static float FRnd()
        {
            _fSeed ^= _fSeed << 13; _fSeed ^= _fSeed >> 17; _fSeed ^= _fSeed << 5;
            return (_fSeed & 0xFFFFFF) / 16777216f;
        }

        private static float FRnd(float a, float b) { return a + (b - a) * FRnd(); }

        private static Vector3 FDir()
        {
            float z = FRnd() * 2f - 1f, a = FRnd() * 6.2832f, r = Mathf.Sqrt(Mathf.Max(0f, 1f - z * z));
            return new Vector3(r * Mathf.Cos(a), z, r * Mathf.Sin(a));
        }

        private static Color Tone(Color c, float a) { return new Color(c.r, c.g, c.b, Mathf.Clamp01(a)); }

        // ------------------------------------------------------------------ writing triangles

        private static void FQuad(bool dark, Vector3 a, Vector3 b, Vector3 c, Vector3 d, Color ca, Color cb, Color cc, Color cd)
        {
            if (dark)
            {
                if (_gn + 4 > _gv.Length) { _fDropped++; return; }
                _gv[_gn] = a; _gv[_gn + 1] = b; _gv[_gn + 2] = c; _gv[_gn + 3] = d;
                _gc[_gn] = ca; _gc[_gn + 1] = cb; _gc[_gn + 2] = cc; _gc[_gn + 3] = cd;
                _gn += 4;
                return;
            }
            if (_fn + 4 > _fv.Length) { _fDropped++; return; }
            _fv[_fn] = a; _fv[_fn + 1] = b; _fv[_fn + 2] = c; _fv[_fn + 3] = d;
            _fc[_fn] = ca; _fc[_fn + 1] = cb; _fc[_fn + 2] = cc; _fc[_fn + 3] = cd;
            _fn += 4;
        }

        private static void FTri(bool dark, Vector3 a, Vector3 b, Vector3 c, Color ca, Color cb, Color cc) { FQuad(dark, a, b, c, c, ca, cb, cc, cc); }

        /// <summary>A hard thin line that turns its flat side to the camera.</summary>
        private static void FLine(bool dark, Vector3 a, Vector3 b, float wa, float wb, Color ca, Color cb)
        {
            Vector3 side = Vector3.Cross(b - a, _camPos - (a + b) * 0.5f);
            float m = side.magnitude;
            if (m < 1e-6f) return;
            side /= m;
            FQuad(dark, a - side * (wa * 0.5f), a + side * (wa * 0.5f), b + side * (wb * 0.5f), b - side * (wb * 0.5f), ca, ca, cb, cb);
        }

        /// <summary>A hard thin line that lies flat on the floor.</summary>
        private static void FFlat(bool dark, Vector3 a, Vector3 b, float wa, float wb, Color ca, Color cb)
        {
            Vector3 side = Vector3.Cross(Vector3.up, b - a);
            float m = side.magnitude;
            if (m < 1e-6f) return;
            side /= m;
            FQuad(dark, a - side * (wa * 0.5f), a + side * (wa * 0.5f), b + side * (wb * 0.5f), b - side * (wb * 0.5f), ca, ca, cb, cb);
        }

        private static void PartsBegin()
        {
            _fn = 0;
            _gn = 0;
            _fFrame++;
            CamNow();
        }

        /// <summary>Where the camera looks from now: thin lines turn their flat side to it.</summary>
        private static void CamNow()
        {
            if (_offline) return;
            Transform cam = Game.Cam != null ? Game.Cam.transform : null;
            if (cam == null) return;
            _camPos = cam.position; _camRight = cam.right; _camUp = cam.up; _camFwd = cam.forward;
        }

        private static void PartsEnd()
        {
            if (_offline) return;
            Bounds all = new Bounds(_camPos, new Vector3(600f, 600f, 600f));
            Upload(_fMesh, _fRend, _fv, _fc, _fn, all);
            Upload(_gMesh, _gRend, _gv, _gc, _gn, all);
        }

        private static void Upload(Mesh mesh, MeshRenderer rend, Vector3[] v, Color[] c, int n, Bounds all)
        {
            if (mesh == null || rend == null) return;
            if (n <= 0)
            {
                if (rend.enabled) rend.enabled = false;
                return;
            }
            mesh.Clear(true);
            mesh.SetVertices(v, 0, n);
            mesh.SetColors(c, 0, n);
            mesh.SetIndices(_fIdx, 0, n / 4 * 6, MeshTopology.Triangles, 0, false, 0);
            mesh.bounds = all;
            if (!rend.enabled) rend.enabled = true;
        }

        // ------------------------------------------------------------------ loose pieces

        /// <summary>A free place for a piece, or -1 when the table is full (then the piece is left out).</summary>
        private static int NewPart()
        {
            for (int k = 0; k < FPartCap; k++)
            {
                int i = (_fpNext + k) % FPartCap;
                if (_fp[i].Live) continue;
                _fpNext = (i + 1) % FPartCap;
                _fp[i] = new FPart { Live = true, Floor = float.NegativeInfinity };
                _famAwake = true;
                return i;
            }
            _fDropped++;
            return -1;
        }

        private static void NewBolt(WarFamily f, Vector3 a, Vector3 b, float width, float wild, float life, float delay, int segs, bool still)
        {
            for (int k = 0; k < FBoltCap; k++)
            {
                int i = (_fbNext + k) % FBoltCap;
                if (_fb[i].Live) continue;
                _fbNext = (i + 1) % FBoltCap;
                _fb[i] = new FBolt { Live = true, F = f, A = a, B = b, Width = width, Wild = wild, Life = Mathf.Max(0.02f, life), Delay = delay, Segs = Mathf.Clamp(segs, 1, 8), Fixed = still, Seed = (int)(FRnd() * 100000f) };
                _famAwake = true;
                return;
            }
            _fDropped++;
        }

        private static void StepPieces(float dt)
        {
            _fpLive = 0;
            _spikeLive = 0;
            if (_offline) _famEye = _offlineEye;
            else
            {
                // How far the eye of the picture is open (1 by day, up to 3.5 at night): bodies of crystal are dimmed by it.
                if (!_famEyeKnown) { _famEyeId = Shader.PropertyToID("_LookEye"); _famEyeKnown = true; }
                _famEye = Mathf.Max(1f, Shader.GetGlobalFloat(_famEyeId));
            }
            float share = VoidGlow;
            for (int i = 0; i < FPartCap; i++)
            {
                if (!_fp[i].Live) continue;
                FPart p = _fp[i];
                p.Age += dt;
                if (p.Age >= p.Life) { _fp[i].Live = false; continue; }
                _fpLive++;
                float t = p.Age / p.Life;
                if (p.Kind == KFloat)
                {
                    float high = BattleFxFamilyRules.Float(p.Age, p.H);
                    p.P = p.Home + Vector3.up * (high + p.Su);
                    if (high <= 0f && p.Age > 1f) p.Om = Vector3.zero;
                }
                if (p.Kind == KSpike) { _spikeLive++; StepSpike(ref p, dt); _fp[i] = p; DrawSpike(ref p); continue; }
                if (p.Kind == KCore || p.Kind == KHole) { _fp[i] = p; DrawCore(ref p, t); continue; }
                if (p.Kind == KFloat) { }
                else if (p.Kind != KWedge && p.Kind != KPull && p.Kind != KStand)
                {
                    p.V.y -= p.Grav * dt;
                    p.V *= Mathf.Max(0f, 1f - p.Drag * dt);
                    p.P += p.V * dt;
                    if (p.P.y < p.Floor) { p.P.y = p.Floor; p.V = Vector3.zero; p.Om = Vector3.zero; }
                }
                if (p.Om.sqrMagnitude > 0.0001f)
                {
                    p.U = (p.U + Vector3.Cross(p.Om, p.U) * dt).normalized * p.Su;
                    p.W = (p.W + Vector3.Cross(p.Om, p.W) * dt).normalized * p.Sw;
                }
                _fp[i] = p;
                float glow = p.F == WarFamily.Void && !p.Dark ? share : 1f;
                Color c = Color.Lerp(p.C0, p.C1, t);
                switch (p.Kind)
                {
                    case KShard:
                    {
                        Color k = Tone(c, c.a * (1f - t * t) * glow);
                        FTri(p.Dark, p.P + p.U, p.P - p.U * 0.6f + p.W, p.P - p.U * 0.6f - p.W, k, Tone(k, k.a * 0.55f), Tone(k, k.a * 0.8f));
                        break;
                    }
                    case KPane:
                    {
                        Color k = Tone(c, c.a * (1f - t * t) * glow);
                        FQuad(p.Dark, p.P - p.U - p.W, p.P + p.U - p.W, p.P + p.U + p.W, p.P - p.U + p.W, k, Tone(k, k.a * 0.6f), k, Tone(k, k.a * 0.6f));
                        break;
                    }
                    case KStreak:
                    {
                        float speed = p.V.magnitude;
                        Vector3 dir = speed > 0.05f ? p.V / speed : p.U.normalized;
                        Color k = Tone(c, c.a * (1f - t) * glow);
                        FLine(p.Dark, p.P - dir * (p.Su * (0.5f + speed * 0.06f)), p.P, 0f, p.Sw, Tone(k, 0f), k);
                        break;
                    }
                    case KWedge:
                    {
                        float g = Mathf.Clamp01(p.Age / 0.12f);
                        g = g * (2f - g);
                        float a = BattleFxFamilyRules.Bright(WarFamily.Ember, p.Age * (0.72f / p.Life), false);
                        Vector3 tip = p.Home + p.U * g, w = p.W * (0.45f + 0.55f * g);
                        Color root = Tone(p.C0, p.C0.a * a), end = Tone(p.C1, p.C1.a * a);
                        FTri(false, p.Home - w, p.Home + p.U * (0.12f * g), tip, root, root, end);
                        FTri(false, p.Home + p.U * (0.12f * g), p.Home + w, tip, Tone(root, root.a * 0.5f), Tone(root, root.a * 0.5f), Tone(end, end.a * 0.5f));
                        break;
                    }
                    case KBlock:
                    case KFloat:
                    {
                        float a = t > 0.75f ? 1f - (t - 0.75f) / 0.25f : 1f;
                        StoneBlock(p.P, p.U, p.W, p.Su, Tone(p.C0, p.C0.a * a), Tone(p.C1, p.C1.a * a * glow * share));
                        break;
                    }
                    case KDust:
                    {
                        float s = p.Su * (0.6f + 0.6f * t);
                        Color k = Tone(c, c.a * (1f - t) * glow);
                        FQuad(p.Dark, p.P - _camRight * s, p.P + _camUp * s, p.P + _camRight * s, p.P - _camUp * s, k, k, k, k);
                        break;
                    }
                    case KPull:
                    {
                        float r = Mathf.Lerp(p.Su, 0.04f, Mathf.Pow(t, 0.7f));
                        Vector3 head = p.Home + p.U * r, tail = p.Home + p.U * (r + p.Sw * (1f - 0.5f * t));
                        FLine(true, tail, head, 0f, 0.055f, Tone(p.C0, 0.2f), Tone(p.C0, p.C0.a));
                        FLine(false, tail, head, 0f, 0.014f, Tone(p.C1, 0f), Tone(p.C1, p.C1.a * 0.6f * t * share));
                        break;
                    }
                    default:
                    {
                        float glint = Mathf.Clamp01(1f - Mathf.Abs(p.Age - p.H) * 6f), a = (0.35f + 0.65f * glint) * (t < 0.1f ? t / 0.1f : t > 0.7f ? 1f - (t - 0.7f) / 0.3f : 1f);
                        Color k = Tone(c, c.a * a);
                        FTri(false, p.Home - p.W, p.Home + p.W, p.Home + p.U, Tone(k, k.a * 0.35f), Tone(k, k.a * 0.6f), k);
                        break;
                    }
                }
            }
        }

        /// <summary>A block of black stone with one cracked face that shows violet.</summary>
        private static void StoneBlock(Vector3 at, Vector3 u, Vector3 w, float half, Color stone, Color crack)
        {
            Vector3 x = u.normalized * half, y = w.normalized * half, z = Vector3.Cross(x, y).normalized * half;
            Color a = stone, b = new Color(stone.r * 2.2f + 0.02f, stone.g * 2.2f + 0.015f, stone.b * 2.2f + 0.03f, stone.a), c = new Color(stone.r * 3.6f + 0.04f, stone.g * 3.6f + 0.03f, stone.b * 3.6f + 0.06f, stone.a);
            FQuad(true, at + x - y - z, at + x + y - z, at + x + y + z, at + x - y + z, b, b, b, b);
            FQuad(true, at - x - y - z, at - x + y - z, at - x + y + z, at - x - y + z, a, a, a, a);
            FQuad(true, at + y - x - z, at + y + x - z, at + y + x + z, at + y - x + z, c, c, c, c);
            FQuad(true, at - y - x - z, at - y + x - z, at - y + x + z, at - y - x + z, a, a, a, a);
            FQuad(true, at + z - x - y, at + z + x - y, at + z + x + y, at + z - x + y, b, b, c, c);
            FQuad(true, at - z - x - y, at - z + x - y, at - z + x + y, at - z - x + y, a, a, b, b);
            if (crack.a <= 0.01f) return;
            Vector3 f = at + y * 1.02f;
            FQuad(false, f - x * 0.75f - z * 0.1f, f - x * 0.1f + z * 0.16f, f + x * 0.7f + z * 0.05f, f + x * 0.05f - z * 0.14f, crack, crack, crack, crack);
        }

        // ------------------------------------------------------------------ needles and cracks in the air

        private static void StepNeedles(float dt, bool calm)
        {
            _fbLive = 0;
            for (int i = 0; i < FBoltCap; i++)
            {
                if (!_fb[i].Live) continue;
                FBolt b = _fb[i];
                if (b.Delay > 0f) { b.Delay -= dt; _fb[i] = b; _fbLive++; continue; }
                b.Age += dt;
                if (b.Age >= b.Life) { _fb[i].Live = false; continue; }
                _fb[i] = b;
                _fbLive++;
                float t = b.Age / b.Life, bright;
                if (b.Fixed) bright = t < 0.7f ? 1f : 1f - (t - 0.7f) / 0.3f;
                else bright = BattleFxFamilyRules.Bright(WarFamily.Storm, t * 0.15f, calm);
                if (bright <= 0.01f) continue;
                int seed = b.Fixed || calm ? b.Seed : b.Seed + _fFrame * 131;
                Vector3 along = b.B - b.A;
                float len = along.magnitude;
                if (len < 0.001f) continue;
                Vector3 p1 = Vector3.Cross(along, _camFwd);
                if (p1.sqrMagnitude < 1e-6f) p1 = Vector3.Cross(along, Vector3.up);
                p1.Normalize();
                Vector3 p2 = Vector3.Cross(along / len, p1), last = b.A;
                // The crack star of Glass is the cut edge of ice with a dark line under it, so it reads against a bright wall.
                bool ice = b.F == WarFamily.Glass;
                Color core = ice ? BattleFxFamilyRules.IceEdge : BattleFxFamilyRules.Core(b.F), deep = ice ? BattleFxFamilyRules.IceDeep : BattleFxFamilyRules.Deep(b.F);
                for (int s = 1; s <= b.Segs; s++)
                {
                    float u = s / (float)b.Segs;
                    Vector3 to = b.A + along * u + (p1 * BattleFxFamilyRules.Jag(seed, s, b.Segs) + p2 * (0.6f * BattleFxFamilyRules.Jag(seed + 17, s, b.Segs))) * b.Wild;
                    float w0 = b.Width * (1f - 0.6f * (u - 1f / b.Segs)), w1 = b.Width * (1f - 0.6f * u), k = bright;
                    // The one glint of Glass runs from the middle of the star to its points.
                    if (b.Fixed) k *= 0.55f + 0.9f * Mathf.Clamp01(1f - Mathf.Abs(u - t * 3f) * 2.5f);
                    if (!b.Fixed) FLine(false, last, to, w0 * 3.4f, w1 * 3.4f, Tone(deep, 0.30f * k), Tone(deep, 0.22f * k));
                    else if (ice) FLine(true, last, to, w0 * 2.6f, w1 * 2.6f, Tone(deep, 0.55f * bright), Tone(deep, 0.40f * bright));
                    FLine(false, last, to, w0, w1, Tone(core, k), Tone(core, k * 0.85f));
                    last = to;
                }
            }
        }

        // ------------------------------------------------------------------ what stays on the ground

        private static void NewMark(WarFamily f, Vector3 ground, Vector3 along, float size)
        {
            int i = _fmNext;
            float oldest = -1f;
            for (int k = 0; k < FMarkCap; k++)
            {
                if (!_fm[k].Live) { i = k; oldest = float.MaxValue; break; }
                float left = _fm[k].Age / _fm[k].Life;
                if (left > oldest) { oldest = left; i = k; }
            }
            Vector3 z = new Vector3(along.x, 0f, along.z);
            if (z.sqrMagnitude < 1e-4f) z = Vector3.forward;
            z.Normalize();
            int seed = (int)(FRnd() * 100000f);
            int n = BattleFxFamilyRules.Trace(f, seed, size, _tmpA, _tmpB, _tmpW);
            int at = i * BattleFxFamilyRules.TraceSegments;
            for (int k = 0; k < n; k++) { _mkA[at + k] = _tmpA[k]; _mkB[at + k] = _tmpB[k]; _mkW[at + k] = _tmpW[k]; }
            _fm[i] = new FMark { Live = true, F = f, At = ground + Vector3.up * 0.03f, X = new Vector3(z.z, 0f, -z.x), Z = z, Size = Mathf.Max(0.2f, size), Seed = seed, N = n, Life = BattleFxFamilyRules.TraceSeconds(f) };
            _famAwake = true;
        }

        private static void StepTraces(float dt, bool calm)
        {
            _fmLive = 0;
            float share = VoidGlow;
            for (int i = 0; i < FMarkCap; i++)
            {
                if (!_fm[i].Live) continue;
                FMark m = _fm[i];
                m.Age += dt;
                if (m.Age >= m.Life) { _fm[i].Live = false; continue; }
                _fm[i] = m;
                _fmLive++;
                float t = m.Age / m.Life, gone = 1f - Mathf.Clamp01((t - 0.8f) / 0.2f);
                int at = i * BattleFxFamilyRules.TraceSegments;
                if (m.F == WarFamily.Void || m.F == WarFamily.Glass)
                {
                    // The dent, or the frost: an uneven patch, longer along the move than across it.
                    int corners = m.F == WarFamily.Glass ? 14 : 6;
                    Color fill = m.F == WarFamily.Glass ? BattleFxFamilyRules.IceTone(0.42f, 0.15f * (t < 0.08f ? t / 0.08f : 1f - Mathf.Clamp01((t - 0.5f) / 0.5f))) : Tone(new Color(0.012f, 0.008f, 0.02f), 0.62f * Mathf.Clamp01(m.Age / 0.2f) * gone);
                    Color rim = m.F == WarFamily.Glass ? Tone(fill, fill.a * 0.35f) : Tone(fill, fill.a * 0.75f);
                    Vector2 first = BattleFxFamilyRules.Patch(m.F, m.Seed, m.Size, 0, corners), prev = first;
                    for (int k = 1; k <= corners; k++)
                    {
                        Vector2 next = k == corners ? first : BattleFxFamilyRules.Patch(m.F, m.Seed, m.Size, k, corners);
                        FTri(m.F == WarFamily.Void, m.At, m.At + m.X * prev.x + m.Z * prev.y, m.At + m.X * next.x + m.Z * next.y, fill, rim, rim);
                        prev = next;
                    }
                }
                for (int k = 0; k < m.N; k++)
                {
                    Vector2 a2 = _mkA[at + k], b2 = _mkB[at + k];
                    Vector3 a = m.At + m.X * a2.x + m.Z * a2.y, b = m.At + m.X * b2.x + m.Z * b2.y;
                    float w = _mkW[at + k];
                    switch (m.F)
                    {
                        case WarFamily.Ember:
                        {
                            float ha = BattleFxFamilyRules.Heat(t, a2.magnitude / (m.Size * 1.1f)), hb = BattleFxFamilyRules.Heat(t, b2.magnitude / (m.Size * 1.1f));
                            FFlat(true, a, b, w * 2.6f, w * 2.6f, Tone(new Color(0.02f, 0.008f, 0.004f), 0.7f * gone), Tone(new Color(0.02f, 0.008f, 0.004f), 0.7f * gone));
                            if (ha > 0.01f || hb > 0.01f) FFlat(false, a + Vector3.up * 0.004f, b + Vector3.up * 0.004f, w * (0.45f + 0.55f * ha), w * (0.45f + 0.55f * hb), Cool(ha), Cool(hb));
                            break;
                        }
                        case WarFamily.Storm:
                        {
                            float flick = calm ? 0.8f : BattleFxFamilyRules.Hash(_fFrame / 2, m.Seed + k) > 0.4f ? 1f : 0.2f, bright = Mathf.Pow(1f - t, 1.2f) * flick;
                            FFlat(true, a, b, w * 2f, w * 2f, Tone(new Color(0.01f, 0.03f, 0.03f), 0.55f * gone), Tone(new Color(0.01f, 0.03f, 0.03f), 0.55f * gone));
                            FFlat(false, a + Vector3.up * 0.004f, b + Vector3.up * 0.004f, w, w * 0.8f, Tone(BattleFxFamilyRules.Core(WarFamily.Storm), bright), Tone(BattleFxFamilyRules.Deep(WarFamily.Storm), bright));
                            break;
                        }
                        case WarFamily.Void:
                        {
                            float show = Mathf.Clamp01(m.Age / 0.15f) * gone;
                            FFlat(true, a, b, w, 0f, Tone(new Color(0.012f, 0.008f, 0.02f), 0.8f * show), Tone(new Color(0.012f, 0.008f, 0.02f), 0.5f * show));
                            FFlat(false, a + Vector3.up * 0.004f, b + Vector3.up * 0.004f, w * 0.22f, 0f, Tone(BattleFxFamilyRules.Deep(WarFamily.Void), 0.55f * show * share * (1f - t)), Tone(BattleFxFamilyRules.Deep(WarFamily.Void), 0f));
                            break;
                        }
                        default:
                        {
                            float show = t < 0.06f ? t / 0.06f : 1f - Mathf.Clamp01((t - 0.55f) / 0.45f);
                            FFlat(true, a + Vector3.up * 0.002f, b + Vector3.up * 0.002f, w * 2.4f, 0f, Tone(BattleFxFamilyRules.IceDeep, 0.45f * show), Tone(BattleFxFamilyRules.IceDeep, 0.2f * show));
                            FFlat(false, a + Vector3.up * 0.004f, b + Vector3.up * 0.004f, w, 0f, BattleFxFamilyRules.IceTone(1f, 0.8f * show), BattleFxFamilyRules.IceTone(0.6f, 0.5f * show));
                            break;
                        }
                    }
                }
            }
        }

        /// <summary>The colour of a crack of Ember as it cools: orange, deep red, black. Never yellow.</summary>
        private static Color Cool(float heat)
        {
            Color c = heat > 0.6f ? Color.Lerp(new Color(1f, 0.25f, 0.04f), new Color(1f, 0.42f, 0.08f), (heat - 0.6f) / 0.4f) : Color.Lerp(new Color(0.55f, 0.03f, 0.01f), new Color(1f, 0.25f, 0.04f), heat / 0.6f);
            return Tone(c, Mathf.Clamp01(heat * 1.6f) * 0.55f);
        }
    }
}
