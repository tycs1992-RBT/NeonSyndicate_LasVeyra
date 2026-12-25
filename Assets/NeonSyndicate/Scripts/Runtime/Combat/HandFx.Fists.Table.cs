using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// The drawing table of the fist moves: every chip, streak, bolt, ground wave, crack, pane and flame is written as plain
    /// coloured triangles into two meshes, one of light that is laid over the picture and one that covers (dark stone, the
    /// black of the Void). Two draw calls for everything the fists throw, no texture, no light, nothing made per frame.
    /// </summary>
    public static partial class HandFx
    {
        private const int FistLightQuads = 1792, FistDarkQuads = 640, FistPieces = 448, FistLaters = 48;
        private const int KChip = 0, KStreak = 1, KIn = 2, KLine = 3, KBolt = 4, KWave = 5, KCrack = 6, KDisc = 7, KFloat = 8, KPane = 9, KFlare = 10, KFlame = 11;
        private const float FistGain = 2f, Reseed = 0.045f;

        private struct FistPiece
        {
            public Vector3 P, V, U, W, Home;
            public float Age, Life, Delay, Grav, Drag, Floor, A, B, C;
            public Color C0, C1;
            public int Kind, Seed;
            public bool Dark, Live;
            public WarFamily F;
        }

        /// <summary>Something that happens a moment later: a crystal that rises when the wave reaches it.</summary>
        private struct FistLater
        {
            public Vector3 At, Lean;
            public float Delay, Height, Hold;
            public WarFamily F;
            public bool Live, Cluster, Fire;
        }

        private static readonly FistPiece[] _fist = new FistPiece[FistPieces];
        private static readonly FistLater[] _fistLater = new FistLater[FistLaters];
        private static Vector3[] _flv, _fdv;
        private static Color[] _flc, _fdc;
        private static Vector2[] _flu, _fdu;
        private static int[] _fistIdx;
        private static int _fln, _fdn, _fistNext, _fistLive, _fistLaterLive, _fistDropped;
        private static Mesh _fistLightMesh, _fistDarkMesh;
        private static MeshRenderer _fistLightRend, _fistDarkRend;
        private static HandFistRunner _fistRunner;
        private static PowerFx _fistCrystal;
        private static Vector3 _fistCam, _fistCamRight = Vector3.right, _fistCamUp = Vector3.up;
        private static uint _fistSeed = 2463534242u;
        private static bool _fistAwake;

        /// <summary>How many triangles the two meshes of the fist effects held in the last frame.</summary>
        public static int FistTriangles { get { return (_fln + _fdn) / 2; } }

        /// <summary>How many pieces were left out since the start because the table was full.</summary>
        public static int FistDropped { get { return _fistDropped; } }

        static partial void ResetFists()
        {
            _fistLightMesh = null; _fistDarkMesh = null; _fistLightRend = null; _fistDarkRend = null; _fistRunner = null; _fistCrystal = null;
            _fln = 0; _fdn = 0; _fistNext = 0; _fistLive = 0; _fistLaterLive = 0; _fistDropped = 0;
            _fistAwake = false;
            for (int i = 0; i < FistPieces; i++) _fist[i].Live = false;
            for (int i = 0; i < FistLaters; i++) _fistLater[i].Live = false;
            ResetFistMoves();
            HandSounds.ResetStatics();
        }

        /// <summary>Builds the two meshes and the runner once. False when the scene has no place for them yet.</summary>
        private static bool FistReady()
        {
            if (_fistLightRend != null && _fistDarkRend != null && _fistRunner != null) return true;
            Transform root = BattleFx.Root;
            if (root == null) return false;
            if (_flv == null)
            {
                _flv = new Vector3[FistLightQuads * 4]; _flc = new Color[FistLightQuads * 4]; _flu = new Vector2[FistLightQuads * 4];
                _fdv = new Vector3[FistDarkQuads * 4]; _fdc = new Color[FistDarkQuads * 4]; _fdu = new Vector2[FistDarkQuads * 4];
                _fistIdx = new int[FistLightQuads * 6];
                for (int q = 0, k = 0; q < FistLightQuads; q++)
                {
                    int v = q * 4;
                    _fistIdx[k++] = v; _fistIdx[k++] = v + 1; _fistIdx[k++] = v + 2; _fistIdx[k++] = v; _fistIdx[k++] = v + 2; _fistIdx[k++] = v + 3;
                }
            }
            Material light = TableMat("Hand fist light", FistGain, false), dark = TableMat("Hand fist dark", 1f, true);
            _fistDarkMesh = new Mesh { name = "Hand fist dark" };
            _fistDarkMesh.MarkDynamic();
            _fistLightMesh = new Mesh { name = "Hand fist light" };
            _fistLightMesh.MarkDynamic();
            _fistDarkRend = BattleFx.Part("Hand fist dark", root, _fistDarkMesh, dark);
            _fistLightRend = BattleFx.Part("Hand fist light", root, _fistLightMesh, light);
            _fistDarkRend.sortingOrder = 2;
            _fistLightRend.sortingOrder = 3;
            _fistDarkRend.enabled = false;
            _fistLightRend.enabled = false;
            _fistRunner = _fistLightRend.gameObject.AddComponent<HandFistRunner>();
            return true;
        }

        /// <summary>The crystals that grow out of the ground (the parts of the family), from a pool of their own.</summary>
        private static PowerFx FistCrystal
        {
            get
            {
                if (_fistCrystal == null && BattleFx.Root != null) _fistCrystal = PowerFx.Create(BattleFx.Root);
                return _fistCrystal;
            }
        }

        // ------------------------------------------------------------------ chance, without garbage

        private static float FistRnd()
        {
            _fistSeed ^= _fistSeed << 13; _fistSeed ^= _fistSeed >> 17; _fistSeed ^= _fistSeed << 5;
            return (_fistSeed & 0xFFFFFF) / 16777216f;
        }

        private static float FistRnd(float a, float b) { return a + (b - a) * FistRnd(); }

        private static Vector3 FistDir()
        {
            float z = FistRnd() * 2f - 1f, a = FistRnd() * 6.2832f, r = Mathf.Sqrt(Mathf.Max(0f, 1f - z * z));
            return new Vector3(r * Mathf.Cos(a), z, r * Mathf.Sin(a));
        }

        private static Color FsFade(Color c, float a) { return new Color(c.r, c.g, c.b, Mathf.Clamp01(a)); }

        // ------------------------------------------------------------------ the pool

        /// <summary>A free place for a piece, or -1 when the table is full (then the piece is left out).</summary>
        private static int NewFistPiece(int kind, WarFamily f, float life, float delay)
        {
            for (int k = 0; k < FistPieces; k++)
            {
                int i = (_fistNext + k) % FistPieces;
                if (_fist[i].Live) continue;
                _fistNext = (i + 1) % FistPieces;
                _fist[i] = new FistPiece { Live = true, Kind = kind, F = f, Life = Mathf.Max(0.02f, life), Delay = delay, Floor = float.NegativeInfinity, Seed = (int)(FistRnd() * 100000f) };
                _fistAwake = true;
                return i;
            }
            _fistDropped++;
            return -1;
        }

        private static void FistSoon(WarFamily f, Vector3 at, Vector3 lean, float height, float delay, float hold, bool cluster, bool fire)
        {
            for (int i = 0; i < FistLaters; i++)
            {
                if (_fistLater[i].Live) continue;
                _fistLater[i] = new FistLater { Live = true, F = f, At = at, Lean = lean, Height = height, Delay = delay, Hold = hold, Cluster = cluster, Fire = fire };
                _fistAwake = true;
                return;
            }
            _fistDropped++;
        }

        // ------------------------------------------------------------------ writing triangles

        private static void FistQuad(bool dark, Vector3 a, Vector3 b, Vector3 c, Vector3 d, Color ca, Color cb, Color cc, Color cd, float kind = Face)
        {
            if (dark)
            {
                if (_fdn + 4 > _fdv.Length) { _fistDropped++; return; }
                _fdv[_fdn] = a; _fdv[_fdn + 1] = b; _fdv[_fdn + 2] = c; _fdv[_fdn + 3] = d;
                _fdc[_fdn] = ca; _fdc[_fdn + 1] = cb; _fdc[_fdn + 2] = cc; _fdc[_fdn + 3] = cd;
                Corners(_fdu, _fdn, kind);
                _fdn += 4;
                return;
            }
            if (_fln + 4 > _flv.Length) { _fistDropped++; return; }
            _flv[_fln] = a; _flv[_fln + 1] = b; _flv[_fln + 2] = c; _flv[_fln + 3] = d;
            _flc[_fln] = ca; _flc[_fln + 1] = cb; _flc[_fln + 2] = cc; _flc[_fln + 3] = cd;
            Corners(_flu, _fln, kind);
            _fln += 4;
        }

        private static void FistTri(bool dark, Vector3 a, Vector3 b, Vector3 c, Color ca, Color cb, Color cc) { FistQuad(dark, a, b, c, c, ca, cb, cc, cc); }

        /// <summary>A tongue of fire or a ray: a blade that turns its flat side to the camera, broadest a third of the way up.</summary>
        private static void FistBlade(bool dark, Vector3 root, Vector3 rise, float wide, Color foot, Color tip)
        {
            Vector3 side = Vector3.Cross(rise, _fistCam - root);
            float m = side.magnitude;
            if (m < 1e-6f) return;
            side *= wide * (_hard ? 0.5f : 0.5f * Softer) / m;
            Vector3 mid = root + rise * 0.3f;
            FistQuad(dark, root, mid - side, root + rise, mid + side, foot, tip, tip, tip, _hard ? Face : Blade);
        }

        /// <summary>A thin line that turns its flat side to the camera.</summary>
        private static void FistLine(bool dark, Vector3 a, Vector3 b, float wa, float wb, Color ca, Color cb)
        {
            Vector3 side = Vector3.Cross(b - a, _fistCam - (a + b) * 0.5f);
            float m = side.magnitude;
            if (m < 1e-6f) return;
            side *= (_hard ? 1f : Softer) / m;
            FistQuad(dark, a - side * (wa * 0.5f), a + side * (wa * 0.5f), b + side * (wb * 0.5f), b - side * (wb * 0.5f), ca, ca, cb, cb, _hard ? Face : Strip);
        }

        /// <summary>A line that lies flat in a plane with this normal (the ground).</summary>
        private static void FistFlat(bool dark, Vector3 a, Vector3 b, Vector3 normal, float wa, float wb, Color ca, Color cb)
        {
            Vector3 side = Vector3.Cross(normal, b - a);
            float m = side.magnitude;
            if (m < 1e-6f) return;
            side *= (_hard ? 1f : Softer) / m;
            FistQuad(dark, a - side * (wa * 0.5f), a + side * (wa * 0.5f), b + side * (wb * 0.5f), b - side * (wb * 0.5f), ca, ca, cb, cb, _hard ? Face : Strip);
        }

        /// <summary>A jagged line between two points; the same seed gives the same line.</summary>
        private static void FistJag(Vector3 a, Vector3 b, float width, float wild, int seed, int segs, Color c0, Color c1)
        {
            Vector3 prev = a, bend = Vector3.zero;
            segs *= 2;
            for (int k = 1; k <= segs; k++)
            {
                float u = k / (float)segs;
                Vector3 p = Vector3.Lerp(a, b, u);
                if (k < segs)
                {
                    // Big kinks at every second place, small ones between them: a real bolt, not a bent wire.
                    Vector3 next = k + 1 < segs ? Kink(seed, (k + 1) / 2) : Vector3.zero, now = (k & 1) == 0 ? Kink(seed, k / 2) : (bend + next) * 0.5f + Kink(seed, k + 60) * 0.55f;
                    p += now * (2f * wild);
                    if ((k & 1) == 0) bend = now;
                }
                FistLine(false, prev, p, width, width * (k == segs ? 0.3f : 1f), Color.Lerp(c0, c1, (k - 1) / (float)segs), Color.Lerp(c0, c1, u));
                prev = p;
            }
        }

        private static Vector3 Kink(int seed, int k) { return new Vector3(BattleSounds.Jit(seed, k * 3) - 0.5f, BattleSounds.Jit(seed, k * 3 + 1) - 0.5f, BattleSounds.Jit(seed, k * 3 + 2) - 0.5f); }

        private static void FistUpload(Mesh mesh, MeshRenderer rend, Vector3[] v, Color[] c, Vector2[] u, int n, Bounds all)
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
            mesh.SetUVs(0, u, 0, n);
            mesh.SetIndices(_fistIdx, 0, n / 4 * 6, MeshTopology.Triangles, 0, false, 0);
            mesh.bounds = all;
            if (!rend.enabled) rend.enabled = true;
        }

        // ------------------------------------------------------------------ one frame

        /// <summary>One frame of everything the fists threw. Sleeps (no mesh work at all) while nothing lives.</summary>
        internal static void StepFists(float dt)
        {
            if (!_fistAwake || _fistLightRend == null) return;
            Transform cam = Game.Cam != null ? Game.Cam.transform : null;
            if (cam != null) { _fistCam = cam.position; _fistCamRight = cam.right; _fistCamUp = cam.up; }
            _fln = 0; _fdn = 0;
            StepFistLaters(dt);
            bool moves = StepFistMoves(dt);
            _fistLive = 0;
            for (int i = 0; i < FistPieces; i++)
            {
                if (!_fist[i].Live) continue;
                if (_fist[i].Delay > 0f) { _fist[i].Delay -= dt; _fistLive++; continue; }
                _fist[i].Age += dt;
                if (_fist[i].Age >= _fist[i].Life) { _fist[i].Live = false; continue; }
                _fistLive++;
                _hard = _fist[i].F == WarFamily.Glass;
                DrawFistPiece(ref _fist[i], dt);
            }
            Bounds all = new Bounds(_fistCam, new Vector3(600f, 600f, 600f));
            FistUpload(_fistLightMesh, _fistLightRend, _flv, _flc, _flu, _fln, all);
            FistUpload(_fistDarkMesh, _fistDarkRend, _fdv, _fdc, _fdu, _fdn, all);
            if (_fistLive == 0 && _fistLaterLive == 0 && !moves) _fistAwake = false;
        }

        private static void StepFistLaters(float dt)
        {
            _fistLaterLive = 0;
            for (int i = 0; i < FistLaters; i++)
            {
                if (!_fistLater[i].Live) continue;
                _fistLater[i].Delay -= dt;
                if (_fistLater[i].Delay > 0f) { _fistLaterLive++; continue; }
                _fistLater[i].Live = false;
                FistLater l = _fistLater[i];
                PowerFx crystal = FistCrystal;
                Vector3 lean = (Vector3.up + l.Lean).normalized;
                if (crystal != null) crystal.Grow(l.F, l.Cluster, l.At, Quaternion.FromToRotation(Vector3.up, lean) * Quaternion.AngleAxis(FistRnd() * 360f, Vector3.up), l.Height, 0.07f, l.Hold, 0.22f);
                FsErupt(l.F, l.At, lean, l.Height, l.Fire);
            }
        }
    }

    /// <summary>The one object that moves the fist effects along, once a frame, after everybody has moved.</summary>
    public sealed class HandFistRunner : MonoBehaviour
    {
        private void LateUpdate()
        {
            try { HandFx.StepFists(Time.deltaTime); }
            catch (System.Exception e)
            {
                _faults++;
                if (_faults <= 3) Log.Exception("Hand fist effects", e);
            }
        }

        private int _faults;
    }
}
