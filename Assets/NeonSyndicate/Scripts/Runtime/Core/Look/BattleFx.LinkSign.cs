using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// The signs of a link between two hand moves. A ribbon of light runs from the place where the first move ended into the hand
    /// that does the next one, the hand flashes twice, one enemy glows and wears a ring that closes in on him as the time runs
    /// out, the seeds of a clap glow in the ground, and the pet's part is drawn here too. Everything is
    /// written as plain coloured triangles into two meshes, light over dark, so it costs two draw calls while something lives
    /// and none at all otherwise. No texture, no light, nothing made per frame.
    /// </summary>
    public static partial class LinkSign
    {
        private const int LightQuads = 1100, DarkQuads = 520;
        private const int Strip = 0, BladeKind = 2, Face = 4;
        private const float Gain = 2f;

        private struct Mark
        {
            public bool On, Used, Repeats;
            public WarFamily F;
            public CharacterBase Who;
            public PlayerController P;
            public float Begins, Until, Window, Went;
            public Vector3 Last, First;
        }

        private struct SeedLight
        {
            public bool On;
            public WarFamily F;
            public Vector3 At, Up;
            public float Begins, Until, Bursts, Turn;
        }

        private static readonly Mark[] _marks = new Mark[LinkRules.Count];
        private static readonly SeedLight[] _seeds = new SeedLight[LinkRules.SeedMost];
        private static int _seedNext;
        private static Vector3[] _lv, _dv;
        private static Color[] _lc, _dc;
        private static Vector2[] _lu, _du;
        private static int[] _index;
        private static int _ln, _dn;
        private static Mesh _lightMesh, _darkMesh;
        private static MeshRenderer _lightRend, _darkRend;
        private static LinkSignRunner _runner;
        private static PowerFx _crystal;
        private static Vector3 _cam, _right = Vector3.right, _up = Vector3.up;
        private static float _now;
        private static bool _offline;

        /// <summary>The player asked for calmer effects: everything is halved.</summary>
        private static bool Calm { get { return !_offline && BattleFx.Calm; } }

        /// <summary>How many triangles the signs of the links held in the last frame.</summary>
        public static int Triangles { get { return (_ln + _dn) / 2; } }

        /// <summary>Clears everything (called with the other statics of the hands).</summary>
        public static void ResetStatics()
        {
            _lightMesh = null; _darkMesh = null; _lightRend = null; _darkRend = null; _runner = null; _crystal = null;
            _ln = _dn = _seedNext = 0;
            _offline = false;
            for (int i = 0; i < _marks.Length; i++) _marks[i] = new Mark();
            for (int i = 0; i < _seeds.Length; i++) _seeds[i] = new SeedLight();
            ResetParts();
            ResetRibbon();
            ResetStreak();
        }

        // ================================================================== what the links tell it

        /// <summary>A link has opened: the hand flashes twice, the target gets its ring (after the wait, when the blow is there).</summary>
        internal static void Open(int link, WarFamily f, PlayerController p, CharacterBase who, float wait)
        {
            if (link < 0 || link >= _marks.Length || !Ready()) return;
            _marks[link] = new Mark { On = true, F = f, Who = who, P = p, Begins = Time.time + wait, Until = Time.time + wait + LinkRules.Window(link), Window = LinkRules.Window(link), Went = -1f, Last = who != null ? who.ChestPosition : Vector3.zero, First = who != null ? who.ChestPosition : Vector3.zero };
            Wake();
            Vector3 hand = ArmWeapons.HandPoint(p, false);
            BattleSounds.Play(BattleSounds.Clip.WardUp, f, hand, 0.35f, 1.5f);
        }

        /// <summary>The link is over: used up (the ring closes on him) or run out (it is just gone).</summary>
        internal static void Close(int link, bool used)
        {
            if (link < 0 || link >= _marks.Length || !_marks[link].On || _marks[link].Went >= 0f) return;
            _marks[link].Went = Time.time;
            _marks[link].Used = used;
            if (used) StartStreak(ref _marks[link], link);
        }

        internal static void ClearSeeds()
        {
            for (int i = 0; i < _seeds.Length; i++) _seeds[i].On = false;
            _seedNext = 0;
        }

        /// <summary>One seed: a small crystal that stands up out of the ground when the wave has passed, and glows there.</summary>
        internal static void Sow(Vector3 at, Vector3 up, WarFamily f, float wait, float seconds)
        {
            if (!Ready() || _seedNext >= _seeds.Length) return;
            _seeds[_seedNext++] = new SeedLight { On = true, F = f, At = at, Up = up, Begins = Time.time + wait, Until = Time.time + wait + seconds, Bursts = -1f, Turn = Rnd(at.x * 3.1f + at.z) * 6.28f };
            Vector3 lean = up + new Vector3(Rnd(at.x) - 0.5f, 0f, Rnd(at.z) - 0.5f) * 0.7f;
            BattleFx.Grow(f, at, lean, 0.42f, wait, seconds);
            Wake();
        }

        /// <summary>He has jumped: the seeds that lie there wait for him.</summary>
        internal static void HoldSeeds(float seconds)
        {
            for (int i = 0; i < _seeds.Length; i++) if (_seeds[i].On && _seeds[i].Bursts < 0f) _seeds[i].Until = Mathf.Max(_seeds[i].Until, Time.time + seconds);
        }

        /// <summary>Keeps an open sign for longer, and the hand goes on flashing (captures).</summary>
        internal static void Hold(int link, float seconds)
        {
            if (link < 0 || link >= _marks.Length || !_marks[link].On) return;
            _marks[link].Window = seconds;
            _marks[link].Until = Time.time + seconds;
            _marks[link].Repeats = true;
            if (link == LinkRules.Pound) HoldSeeds(seconds);
        }

        /// <summary>The pound is down: every seed within its reach bursts when its ring gets there, the others go out.</summary>
        internal static void BurstSeeds(Vector3 from, float speed, float reach)
        {
            for (int i = 0; i < _seeds.Length; i++)
            {
                if (!_seeds[i].On) continue;
                Vector3 to = _seeds[i].At - from;
                to.y = 0f;
                if (to.magnitude > reach + 0.5f) _seeds[i].Until = Mathf.Min(_seeds[i].Until, Time.time + 0.25f);
                else _seeds[i].Bursts = Time.time + to.magnitude / Mathf.Max(1f, speed);
            }
        }

        // ================================================================== once a frame

        internal static void Tick()
        {
            _ln = _dn = 0;
            _now = Time.time;
            Camera cam = Game.Cam != null ? Game.Cam.Cam : Camera.main;
            bool lives = false;
            if (cam != null)
            {
                _cam = cam.transform.position;
                _right = cam.transform.right;
                _up = cam.transform.up;
            }
            for (int i = 0; i < _marks.Length; i++)
            {
                _opens[i] = _marks[i].On && _marks[i].Went < 0f && _now >= _marks[i].Begins;
                _aims[i] = _opens[i] && _marks[i].Who != null;
                _since[i] = _marks[i].Begins;
            }
            int newest = LinkRules.Shown(_opens, _since), shown = LinkRules.Shown(_aims, _since);
            // The glow lies furthest back, so it is painted first.
            if (shown >= 0) DrawGlow(_marks[shown].F, _marks[shown].Who, Mathf.Clamp01((_now - _since[shown]) / 0.12f), _now - _since[shown]);
            for (int i = 0; i < _marks.Length; i++) if (_marks[i].On) { DrawMark(ref _marks[i], i, i == newest, i == shown); lives |= _marks[i].On; }
            for (int i = 0; i < _seeds.Length; i++) if (_seeds[i].On) { DrawSeed(ref _seeds[i]); lives |= _seeds[i].On; }
            lives |= DrawParts();
            lives |= DrawPet();
            // Last, so it lies over every other sign.
            lives |= DrawStreak();
            Write(_lightMesh, _lightRend, _lv, _lc, _lu, _ln);
            Write(_darkMesh, _darkRend, _dv, _dc, _du, _dn);
            if (!lives && _runner != null) _runner.enabled = false;
        }

        /// <summary>Which links are open now, which of them have a target, and since when.</summary>
        private static readonly bool[] _opens = new bool[LinkRules.Count], _aims = new bool[LinkRules.Count];
        private static readonly float[] _since = new float[LinkRules.Count];

        /// <summary>One link: the newest one has the ribbon, and the one with the best target has the ring.</summary>
        private static void DrawMark(ref Mark m, int link, bool newest, bool shown)
        {
            float age = _now - m.Begins, gone = m.Went >= 0f ? _now - m.Went : -1f;
            if (m.Who != null) m.Last = m.Who.ChestPosition;
            else if (link == LinkRules.Pound && gone < 0f) m.Last = SeedsMiddle(m.Last);
            if (gone > LinkRules.RibbonGoes) { m.On = false; return; }
            if (gone >= 0f && !m.Used)
            {
                // Run out: it only fades.
                float fade = 1f - gone / 0.16f;
                if (fade <= 0f) { m.On = false; return; }
                if (m.P != null) DrawRibbon(m.F, m.Last, ArmWeapons.HandPoint(m.P, false), 0f, 1f, fade, age);
                if (m.Who != null) DrawRing(m.F, m.Last, Wide(m.Who), 1f, fade, age, 1f);
                return;
            }
            if (age < 0f) return;
            if (m.P != null)
            {
                Vector3 hand = ArmWeapons.HandPoint(m.P, false);
                float tail, head;
                LinkRules.Ribbon(age, gone, out tail, out head);
                if (newest || gone >= 0f) DrawRibbon(m.F, m.Last, hand, tail, head, 1f, age);
                // Two flashes when it opens; when the second move takes the light, the hand blazes once more.
                float beat = m.Repeats ? age % 0.9f : age;
                if (gone < 0f) DrawHand(m.F, hand, LinkRules.HandFlash(beat), beat);
                else DrawHand(m.F, hand, Mathf.Clamp01(gone / LinkRules.RibbonGoes) * 1.25f, 0f);
            }
            if (link == LinkRules.Pound || m.Who == null) return;
            if (gone >= 0f)
            {
                // Used: the ring shuts on him.
                float shut = gone / 0.16f;
                if (shut < 1f) DrawRing(m.F, m.Last, Wide(m.Who) * (1f - 0.7f * shut), 1f, 1f - shut, age, 2.2f);
                return;
            }
            if (!shown) return;
            float left = LinkRules.RingLeft(age, m.Window), snap = Mathf.Clamp01(age / 0.12f);
            DrawRing(m.F, m.Last, Wide(m.Who) * LinkRules.RingWide(left), 1f, snap, age, 1.35f);
        }

        /// <summary>The middle of the seeds that glow in the ground.</summary>
        private static Vector3 SeedsMiddle(Vector3 last)
        {
            Vector3 sum = Vector3.zero;
            int n = 0;
            for (int i = 0; i < _seeds.Length; i++) if (_seeds[i].On && _seeds[i].Bursts < 0f) { sum += _seeds[i].At + _seeds[i].Up * 0.35f; n++; }
            return n > 0 ? sum / n : last;
        }

        private static float Wide(CharacterBase c) { return c != null ? Mathf.Max(0.45f, c.BodyRadius) + 0.34f : 0.8f; }

        // ================================================================== the table

        private static bool Ready()
        {
            if (_lightRend != null && _darkRend != null && _runner != null) return true;
            Transform root = BattleFx.Root;
            if (root == null) return false;
            Tables();
            _darkMesh = new Mesh { name = "Link sign dark" };
            _darkMesh.MarkDynamic();
            _lightMesh = new Mesh { name = "Link sign light" };
            _lightMesh.MarkDynamic();
            _darkRend = BattleFx.Part("Link sign dark", root, _darkMesh, TableMat("Link sign dark", 1f, true));
            _lightRend = BattleFx.Part("Link sign light", root, _lightMesh, TableMat("Link sign light", Gain, false));
            _darkRend.sortingOrder = 2;
            _lightRend.sortingOrder = 3;
            _darkRend.enabled = _lightRend.enabled = false;
            _runner = _lightRend.gameObject.AddComponent<LinkSignRunner>();
            return true;
        }

        private static void Tables()
        {
            if (_lv != null) return;
            _lv = new Vector3[LightQuads * 4]; _lc = new Color[LightQuads * 4]; _lu = new Vector2[LightQuads * 4];
            _dv = new Vector3[DarkQuads * 4]; _dc = new Color[DarkQuads * 4]; _du = new Vector2[DarkQuads * 4];
            _index = new int[LightQuads * 6];
            for (int q = 0, k = 0; q < LightQuads; q++)
            {
                int v = q * 4;
                _index[k++] = v; _index[k++] = v + 1; _index[k++] = v + 2; _index[k++] = v; _index[k++] = v + 2; _index[k++] = v + 3;
            }
        }

        /// <summary>For pictures made without the engine: the table alone, with an eye given by hand.</summary>
        internal static void Offline(Vector3 eye, Vector3 right, Vector3 up, float now)
        {
            _offline = true;
            Tables();
            _cam = eye; _right = right; _up = up; _now = now;
            _ln = _dn = 0;
        }

        /// <summary>Light that is laid over the picture instead of added to it, so an orange stays an orange on bright stone.</summary>
        private static Material TableMat(string name, float gain, bool dark)
        {
            Material m = BattleFx.LightMat(name, Color.white, null);
            if (dark && (m == null || !m.HasProperty("_Flame"))) m = Mats.SpriteMat(name + " plain", Color.white, null);
            if (m == null) return null;
            if (m.HasProperty("_Flame")) m.SetFloat("_Flame", 1f);
            if (m.HasProperty("_DstBlend") && (!dark || m.HasProperty("_Flame")))
            {
                m.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
                m.color = new Color(gain, gain, gain, 1f);
            }
            if (m.HasProperty("_Cull")) m.SetFloat("_Cull", 0f);
            return m;
        }

        private static void Wake() { if (_runner != null) _runner.enabled = true; }

        /// <summary>The crystals that grow out of the ground, from a pool of their own.</summary>
        private static PowerFx Crystal
        {
            get
            {
                if (_crystal == null && BattleFx.Root != null) _crystal = PowerFx.Create(BattleFx.Root);
                return _crystal;
            }
        }

        private static void Write(Mesh mesh, MeshRenderer rend, Vector3[] v, Color[] c, Vector2[] u, int n)
        {
            if (mesh == null || rend == null) return;
            if (n == 0)
            {
                if (rend.enabled) rend.enabled = false;
                return;
            }
            mesh.Clear();
            mesh.SetVertices(v, 0, n);
            mesh.SetColors(c, 0, n);
            mesh.SetUVs(0, u, 0, n);
            mesh.SetIndices(_index, 0, n / 4 * 6, MeshTopology.Triangles, 0, false);
            mesh.bounds = new Bounds(_cam, Vector3.one * 200f);
            rend.enabled = true;
        }

        private static void Quad(bool dark, Vector3 a, Vector3 b, Vector3 c, Vector3 d, Color ca, Color cb, Color cc, Color cd, float kind)
        {
            Vector3[] v = dark ? _dv : _lv;
            Color[] col = dark ? _dc : _lc;
            Vector2[] uv = dark ? _du : _lu;
            int n = dark ? _dn : _ln;
            if (v == null || n + 4 > v.Length) return;
            v[n] = a; v[n + 1] = b; v[n + 2] = c; v[n + 3] = d;
            col[n] = ca; col[n + 1] = cb; col[n + 2] = cc; col[n + 3] = cd;
            uv[n] = new Vector2(kind, kind); uv[n + 1] = new Vector2(kind + 1f, kind); uv[n + 2] = new Vector2(kind + 1f, kind + 1f); uv[n + 3] = new Vector2(kind, kind + 1f);
            if (dark) _dn = n + 4; else _ln = n + 4;
        }

        /// <summary>A line of a width that always turns its flat side to the camera.</summary>
        private static void Line(bool dark, Vector3 a, Vector3 b, float wa, float wb, Color ca, Color cb, bool hard)
        {
            Vector3 side = Vector3.Cross(b - a, (a + b) * 0.5f - _cam);
            if (side.sqrMagnitude < 1e-8f) return;
            side = side.normalized * (hard ? 0.5f : 0.72f);
            Quad(dark, a - side * wa, a + side * wa, b + side * wb, b - side * wb, ca, ca, cb, cb, hard ? Face : Strip);
        }

        /// <summary>A spike: thin at its foot, widest a third up, to a point.</summary>
        private static void Spike(bool dark, Vector3 root, Vector3 tip, float width, Color foot, Color end, bool hard)
        {
            Vector3 mid = Vector3.Lerp(root, tip, 0.32f), side = Vector3.Cross(tip - root, mid - _cam);
            if (side.sqrMagnitude < 1e-8f) return;
            side = side.normalized * (width * (hard ? 0.5f : 0.72f));
            Quad(dark, root, mid - side, tip, mid + side, foot, end, end, end, hard ? Face : BladeKind);
        }

        private static Color Fade(Color c, float a) { return new Color(c.r, c.g, c.b, Mathf.Clamp01(a)); }

        /// <summary>A number from 0 to 1 that only depends on the seed.</summary>
        private static float Rnd(float seed)
        {
            float s = Mathf.Sin(seed * 12.9898f + 4.137f) * 43758.5453f;
            return s - Mathf.Floor(s);
        }
    }

    /// <summary>Draws the signs of the links once a frame, only while there is one.</summary>
    [DefaultExecutionOrder(500)]
    public sealed class LinkSignRunner : MonoBehaviour
    {
        private void LateUpdate() { LinkSign.Tick(); }
    }
}
