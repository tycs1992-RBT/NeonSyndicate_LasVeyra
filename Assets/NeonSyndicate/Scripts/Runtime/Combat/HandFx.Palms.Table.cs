using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// The drawing table of the open hand moves: every flame, fork, pane, needle, dark ball and hand print is written as plain
    /// coloured triangles into two meshes, one of light that is laid over the picture and one that covers (coal, the dark of the
    /// Void, the dark edge beside every light). Two draw calls for everything, no textures, so every edge is hard.
    /// </summary>
    public static partial class HandFx
    {
        private const int PLightQuads = 3072, PDarkQuads = 1280;
        private const float PalmGain = 2f;

        private static Vector3[] _pv, _qv;
        private static Color[] _pc, _qc;
        private static int[] _pIdx;
        private static int _pn, _qn, _pDropped;
        private static Mesh _pMesh, _qMesh;
        private static MeshRenderer _pRend, _qRend;
        private static Transform _pRoot;
        private static Vector3 _pEye = new Vector3(0f, 2f, -4f);
        private static bool _pOffline;
        private static float _pFloor, _pClock;
        private static readonly Vector3[] _hex = new Vector3[8];

        /// <summary>How many triangles the open hand moves drew in the last frame.</summary>
        public static int PalmTriangles { get { return (_pn + _qn) / 2; } }

        /// <summary>How many pieces were left out since the start because the table was full.</summary>
        public static int PalmDropped { get { return _pDropped; } }

        private static void PTables()
        {
            if (_pv != null) return;
            _pv = new Vector3[PLightQuads * 4]; _pc = new Color[PLightQuads * 4];
            _qv = new Vector3[PDarkQuads * 4]; _qc = new Color[PDarkQuads * 4];
            _pIdx = new int[PLightQuads * 6];
            for (int q = 0, k = 0; q < PLightQuads; q++)
            {
                int v = q * 4;
                _pIdx[k++] = v; _pIdx[k++] = v + 1; _pIdx[k++] = v + 2; _pIdx[k++] = v; _pIdx[k++] = v + 2; _pIdx[k++] = v + 3;
            }
        }

        /// <summary>Builds the two meshes and the object that moves them once.</summary>
        private static bool PalmsReady()
        {
            if (_pOffline) { PTables(); return true; }
            if (_pRend != null && _qRend != null && _pRoot != null) return true;
            PTables();
            GameObject go = new GameObject("Hand palm effects");
            go.AddComponent<HandPalmRunner>();
            _pRoot = go.transform;
            // Laid over the picture instead of added to it: an added orange turns cream against a bright sky.
            Material light = BattleFx.LightMat("Hand palm light", Color.white, null);
            if (light != null && light.HasProperty("_DstBlend"))
            {
                light.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
                light.color = new Color(PalmGain, PalmGain, PalmGain, 1f);
            }
            Material dark = Mats.SpriteMat("Hand palm dark", Color.white, null);
            if (light != null && light.HasProperty("_Cull")) light.SetFloat("_Cull", 0f);
            if (dark != null && dark.HasProperty("_Cull")) dark.SetFloat("_Cull", 0f);
            _qMesh = new Mesh { name = "Hand palm dark" };
            _qMesh.MarkDynamic();
            _pMesh = new Mesh { name = "Hand palm light" };
            _pMesh.MarkDynamic();
            _qRend = BattleFx.Part("Palm dark", _pRoot, _qMesh, dark);
            _pRend = BattleFx.Part("Palm light", _pRoot, _pMesh, light);
            _qRend.sortingOrder = 0;
            _pRend.sortingOrder = 1;
            _qRend.enabled = false;
            _pRend.enabled = false;
            return true;
        }

        /// <summary>For pictures made without the engine: the table alone, a camera given by hand and a flat floor.</summary>
        internal static void PalmsOffline(Vector3 eye, float floor)
        {
            _pOffline = true;
            _pFloor = floor;
            _pEye = eye;
            PTables();
        }

        /// <summary>For pictures made without the engine: draws everything that lives at this moment and gives the table out.</summary>
        internal static void PalmsOfflineFrame(float dt, out Vector3[] light, out Color[] lightColors, out int lightCount, out Vector3[] dark, out Color[] darkColors, out int darkCount)
        {
            StepPalms(dt);
            light = _pv; lightColors = _pc; lightCount = _pn; dark = _qv; darkColors = _qc; darkCount = _qn;
        }

        private static void PBegin()
        {
            _pn = 0;
            _qn = 0;
            if (_pOffline) return;
            Transform cam = Game.Cam != null ? Game.Cam.transform : null;
            if (cam != null) _pEye = cam.position;
        }

        private static void PEnd()
        {
            if (_pOffline) return;
            Bounds all = new Bounds(_pEye, new Vector3(600f, 600f, 600f));
            PUpload(_pMesh, _pRend, _pv, _pc, _pn, all);
            PUpload(_qMesh, _qRend, _qv, _qc, _qn, all);
        }

        private static void PUpload(Mesh mesh, MeshRenderer rend, Vector3[] v, Color[] c, int n, Bounds all)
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
            mesh.SetIndices(_pIdx, 0, n / 4 * 6, MeshTopology.Triangles, 0, false, 0);
            mesh.bounds = all;
            if (!rend.enabled) rend.enabled = true;
        }

        /// <summary>The floor under a point (the flat floor of the offline preview without the engine).</summary>
        private static Vector3 PFloorUnder(Vector3 at)
        {
            if (_pOffline) return new Vector3(at.x, _pFloor, at.z);
            Vector3 normal;
            Vector3 g = BattleFx.Ground(at, out normal);
            return new Vector3(g.x, g.y + 0.04f, g.z);
        }

        // ------------------------------------------------------------------ small helpers

        private static float PH(int seed, int n) { return HandPalmRules.Hash(seed, n); }

        private static Color Al(Color c, float a) { return new Color(c.r, c.g, c.b, Mathf.Clamp01(a)); }

        /// <summary>The dark body or edge that stands beside the light of a family.</summary>
        private static Color Dusk(WarFamily f)
        {
            switch (f)
            {
                case WarFamily.Ember: return new Color(0.11f, 0.05f, 0.035f);
                case WarFamily.Storm: return new Color(0.02f, 0.11f, 0.13f);
                case WarFamily.Void: return new Color(0.035f, 0.012f, 0.07f);
                default: return new Color(0.04f, 0.13f, 0.30f);
            }
        }

        /// <summary>The body colour of a family's light: saturated, never white.</summary>
        private static Color Body(WarFamily f)
        {
            switch (f)
            {
                case WarFamily.Ember: return new Color(1f, 0.15f, 0.015f);
                case WarFamily.Storm: return new Color(0.05f, 0.62f, 0.50f);
                case WarFamily.Void: return new Color(0.27f, 0.06f, 0.82f);
                default: return new Color(0.14f, 0.42f, 0.92f);
            }
        }

        /// <summary>The hottest light of a family, still in its colour.</summary>
        private static Color Core(WarFamily f)
        {
            switch (f)
            {
                case WarFamily.Ember: return new Color(1f, 0.33f, 0.045f);
                case WarFamily.Storm: return new Color(0.28f, 1f, 0.82f);
                case WarFamily.Void: return new Color(0.44f, 0.20f, 1f);
                default: return new Color(0.42f, 0.74f, 1f);
            }
        }

        private static Color Rare(int rarity)
        {
            if (_pOffline)
            {
                switch (rarity)
                {
                    case 2: return new Color(0.25f, 0.55f, 1f);
                    case 3: return new Color(0.70f, 0.30f, 1f);
                    case 4: return new Color(1f, 0.62f, 0.10f);
                    case 5: return new Color(1f, 0.25f, 0.35f);
                    default: return new Color(0.8f, 0.8f, 0.8f);
                }
            }
            return GearSystem.RarityColor((Rarity)Mathf.Clamp(rarity, 0, 5));
        }

        private static Vector3 Norm(Vector3 v, Vector3 or)
        {
            float m = v.magnitude;
            return m < 1e-5f ? or : v / m;
        }

        /// <summary>A direction across the view at a point, at right angles to dir.</summary>
        private static Vector3 Across(Vector3 at, Vector3 dir)
        {
            Vector3 s = Vector3.Cross(dir, _pEye - at);
            float m = s.magnitude;
            if (m < 1e-5f) { s = Vector3.Cross(dir, Vector3.up); m = s.magnitude; if (m < 1e-5f) return Vector3.right; }
            return s / m;
        }

        // ------------------------------------------------------------------ writing triangles

        private static void PQuad(bool dark, Vector3 a, Vector3 b, Vector3 c, Vector3 d, Color ca, Color cb, Color cc, Color cd)
        {
            if (dark)
            {
                if (_qn + 4 > _qv.Length) { _pDropped++; return; }
                _qv[_qn] = a; _qv[_qn + 1] = b; _qv[_qn + 2] = c; _qv[_qn + 3] = d;
                _qc[_qn] = ca; _qc[_qn + 1] = cb; _qc[_qn + 2] = cc; _qc[_qn + 3] = cd;
                _qn += 4;
                return;
            }
            if (_pn + 4 > _pv.Length) { _pDropped++; return; }
            _pv[_pn] = a; _pv[_pn + 1] = b; _pv[_pn + 2] = c; _pv[_pn + 3] = d;
            _pc[_pn] = ca; _pc[_pn + 1] = cb; _pc[_pn + 2] = cc; _pc[_pn + 3] = cd;
            _pn += 4;
        }

        /// <summary>A hard thin line that turns its flat side to the camera.</summary>
        private static void PLine(bool dark, Vector3 a, Vector3 b, float wa, float wb, Color ca, Color cb)
        {
            Vector3 side = Vector3.Cross(b - a, _pEye - (a + b) * 0.5f);
            float m = side.magnitude;
            if (m < 1e-6f) return;
            side /= m;
            PQuad(dark, a - side * (wa * 0.5f), a + side * (wa * 0.5f), b + side * (wb * 0.5f), b - side * (wb * 0.5f), ca, ca, cb, cb);
        }

        /// <summary>A light line with its dark edge beside it: the light stays readable against bright stone.</summary>
        private static void PEdged(WarFamily f, Vector3 a, Vector3 b, float w, Color ca, Color cb)
        {
            Color d = Al(Dusk(f), Mathf.Max(ca.a, cb.a) * 0.85f);
            PLine(true, a, b, w * 2.4f, w * 2.4f, d, d);
            PLine(false, a, b, w, w, ca, cb);
        }

        /// <summary>A hard thin line that lies flat on the floor.</summary>
        private static void PFlat(bool dark, Vector3 a, Vector3 b, float wa, float wb, Color ca, Color cb)
        {
            Vector3 side = Vector3.Cross(Vector3.up, b - a);
            float m = side.magnitude;
            if (m < 1e-6f) return;
            side /= m;
            PQuad(dark, a - side * (wa * 0.5f), a + side * (wa * 0.5f), b + side * (wb * 0.5f), b - side * (wb * 0.5f), ca, ca, cb, cb);
        }

        /// <summary>A blade with a point: broad a third of the way, sharp at its tip.</summary>
        private static void Sliver(bool dark, Vector3 at, Vector3 dir, float len, float wid, Color tail, Color tip)
        {
            Vector3 side = Across(at, dir) * (wid * 0.5f);
            Vector3 mid = at + dir * (len * 0.3f);
            PQuad(dark, at, mid - side, at + dir * len, mid + side, tail, tip, tip, tip);
        }

        /// <summary>A rough lump of stone with a lit crack across it.</summary>
        private static void Chunk(Vector3 at, float size, int seed, Color stone, Color crack)
        {
            Vector3 r = Across(at, Vector3.up);
            Vector3 u = Norm(Vector3.Cross(_pEye - at, r), Vector3.up);
            for (int k = 0; k < 6; k++)
            {
                float a = (k + PH(seed, k) * 0.6f) * 1.0472f, rad = size * (0.55f + 0.5f * PH(seed, k + 7));
                _hex[k] = at + r * (Mathf.Cos(a) * rad) + u * (Mathf.Sin(a) * rad);
            }
            PQuad(true, _hex[0], _hex[1], _hex[2], _hex[3], stone, stone, stone, stone);
            PQuad(true, _hex[0], _hex[3], _hex[4], _hex[5], stone, stone, stone, stone);
            if (crack.a > 0.01f) PLine(false, Vector3.Lerp(_hex[1], at, 0.25f), Vector3.Lerp(_hex[4], at, 0.25f), size * 0.20f, size * 0.07f, crack, crack);
        }

        /// <summary>A forked line of lightning from a to b, new every thirtieth of a second, with a dark line under it.</summary>
        private static void Fork(WarFamily f, Vector3 a, Vector3 b, float width, float wild, int seed, int segs, Color c)
        {
            Vector3 dir = b - a;
            float len = dir.magnitude;
            if (len < 0.02f) return;
            dir /= len;
            Vector3 s1 = Across(a, dir), s2 = Vector3.Cross(dir, s1);
            int tick = seed + (int)(_pClock * 30f) * 31;
            Vector3 last = a;
            Color d = Al(Dusk(f), c.a * 0.8f);
            for (int k = 1; k <= segs; k++)
            {
                float u = k / (float)segs, taper = Mathf.Sin(u * 3.1416f);
                Vector3 p = a + dir * (len * u) + (s1 * (PH(tick, k) - 0.5f) + s2 * (PH(tick, k + 40) - 0.5f)) * (2f * wild * taper);
                PLine(true, last, p, width * 2.6f, width * 2.6f, d, d);
                PLine(false, last, p, width, width, c, c);
                if (k == segs / 2 && wild > 0.05f)
                {
                    Vector3 q = p + (dir * 0.5f + s1 * (PH(tick, 90) - 0.5f) * 2f + s2 * (PH(tick, 91) - 0.5f) * 2f) * (len * 0.16f);
                    PLine(false, p, q, width * 0.7f, width * 0.2f, c, c);
                }
                last = p;
            }
        }

        /// <summary>A flat many-sided disc that faces the camera: the hard dark heart of something Void.</summary>
        private static void Disc(bool dark, Vector3 at, float radius, int seed, Color c)
        {
            Vector3 r = Across(at, Vector3.up);
            Vector3 u = Norm(Vector3.Cross(_pEye - at, r), Vector3.up);
            for (int k = 0; k < 8; k++)
            {
                float a = k * 0.7854f + seed * 0.37f, rad = radius * (0.92f + 0.12f * PH(seed, k));
                _hex[k] = at + r * (Mathf.Cos(a) * rad) + u * (Mathf.Sin(a) * rad);
            }
            PQuad(dark, _hex[0], _hex[1], _hex[2], _hex[3], c, c, c, c);
            PQuad(dark, _hex[0], _hex[3], _hex[4], _hex[5], c, c, c, c);
            PQuad(dark, _hex[0], _hex[5], _hex[6], _hex[7], c, c, c, c);
        }

        /// <summary>A hard thin ring that faces the camera, with a turn so that it never stands still.</summary>
        private static void Ring(bool dark, Vector3 at, float radius, float width, int n, float turn, Color c)
        {
            Vector3 r = Across(at, Vector3.up);
            Vector3 u = Norm(Vector3.Cross(_pEye - at, r), Vector3.up);
            float step = 6.2832f / n;
            Vector3 last = at + r * (Mathf.Cos(turn) * radius) + u * (Mathf.Sin(turn) * radius);
            for (int k = 1; k <= n; k++)
            {
                float a = turn + k * step;
                Vector3 p = at + r * (Mathf.Cos(a) * radius) + u * (Mathf.Sin(a) * radius);
                Vector3 o = (p - at) * (width / Mathf.Max(0.01f, radius));
                Vector3 lo = (last - at) * (width / Mathf.Max(0.01f, radius));
                PQuad(dark, last, last + lo, p + o, p, c, c, c, c);
                last = p;
            }
        }

        /// <summary>The mark of a rare gauntlet: the four corners of a cut gem. Never a closed ring, because closed rings are what enemies draw.</summary>
        private static void Cut(Vector3 at, float radius, float width, float turn, Color c)
        {
            Vector3 r = Across(at, Vector3.up);
            Vector3 u = Norm(Vector3.Cross(_pEye - at, r), Vector3.up);
            Color end = new Color(c.r, c.g, c.b, 0f);
            for (int k = 0; k < 4; k++)
            {
                float a = turn + k * 1.5708f;
                Vector3 d = r * Mathf.Cos(a) + u * Mathf.Sin(a), s = u * Mathf.Cos(a) - r * Mathf.Sin(a);
                Vector3 tip = at + d * (radius * 1.12f), back = tip - d * (radius * 0.34f);
                PLine(false, tip, back + s * (radius * 0.42f), width * 1.6f, width * 0.4f, c, end);
                PLine(false, tip, back - s * (radius * 0.42f), width * 1.6f, width * 0.4f, c, end);
            }
        }

        /// <summary>Broken arcs with pointed ends that turn round something dark. Never a closed ring.</summary>
        private static void Arcs(Vector3 at, float radius, float width, int count, float turn, Color c)
        {
            Vector3 r = Across(at, Vector3.up);
            Vector3 u = Norm(Vector3.Cross(_pEye - at, r), Vector3.up);
            float step = 6.2832f / count, half = step * 0.29f;
            for (int k = 0; k < count; k++)
            {
                Vector3 last = Vector3.zero;
                for (int i = 0; i <= 4; i++)
                {
                    float a = turn + k * step + half * (i - 2) * 0.5f;
                    Vector3 p = at + r * (Mathf.Cos(a) * radius) + u * (Mathf.Sin(a) * radius);
                    if (i > 0) PLine(false, last, p, width * Swell(i - 1), width * Swell(i), c, c);
                    last = p;
                }
            }
        }

        private static float Swell(int i) { return i == 2 ? 1f : i == 1 || i == 3 ? 0.7f : 0.08f; }

        /// <summary>A pane of glass: a thin clear fill, hard lit edges, one glint across it and a dark frame round it.</summary>
        private static void Pane(WarFamily f, Vector3 mid, Vector3 right, Vector3 up, float w, float h, float fill, float edge)
        {
            Vector3 x = right * (w * 0.5f), y = up * (h * 0.5f);
            Vector3 a = mid - x - y, b = mid + x - y, c = mid + x + y * 0.82f, d = mid - x * 0.55f + y, e = mid - x + y * 0.7f;
            Color body = Al(Body(f), fill), hot = Al(Core(f), edge), dk = Al(Dusk(f), edge * 0.9f);
            PQuad(false, a, b, c, d, body, body, Al(Body(f), fill * 0.5f), body);
            PQuad(false, a, d, e, e, body, body, body, body);
            float t = 0.035f + w * 0.012f;
            PLine(true, a, b, t * 2.6f, t * 2.6f, dk, dk); PLine(true, b, c, t * 2.6f, t * 2.6f, dk, dk); PLine(true, c, d, t * 2.6f, t * 2.6f, dk, dk);
            PLine(true, d, e, t * 2.6f, t * 2.6f, dk, dk); PLine(true, e, a, t * 2.6f, t * 2.6f, dk, dk);
            PLine(false, a, b, t, t, hot, hot); PLine(false, b, c, t, t, hot, hot); PLine(false, c, d, t, t, hot, hot);
            PLine(false, d, e, t, t, hot, hot); PLine(false, e, a, t, t, hot, hot);
            PLine(false, Vector3.Lerp(a, e, 0.3f), Vector3.Lerp(b, c, 0.75f), t * 0.6f, t * 0.6f, Al(Core(f), edge * 0.55f), Al(Core(f), 0f));
        }

        /// <summary>A star of blades in the view: the flare of a hand.</summary>
        private static void Star(Vector3 at, float size, int n, int seed, Color c)
        {
            Vector3 r = Across(at, Vector3.up);
            Vector3 u = Norm(Vector3.Cross(_pEye - at, r), Vector3.up);
            for (int k = 0; k < n; k++)
            {
                float a = (k + PH(seed, k) * 0.5f) * 6.2832f / n;
                Vector3 d = r * Mathf.Cos(a) + u * Mathf.Sin(a);
                Sliver(false, at + d * (size * 0.12f), d, size * (0.6f + 0.4f * PH(seed, k + 20)), size * 0.16f, c, Al(c, c.a * 0.3f));
            }
        }

        /// <summary>
        /// The print of an open hand, flat in the plane of right and up: a palm, four fingers and a thumb. Spread 0 holds the
        /// fingers together, 1 splays them. Close 0 to 1 bends the fingers down (a grab that shuts).
        /// </summary>
        private static void HandGlyph(bool dark, Vector3 mid, Vector3 right, Vector3 up, float size, float spread, float close, bool left, Color c)
        {
            if (left) right = -right;
            float pw = size * 0.42f, ph = size * 0.40f;
            Vector3 low = mid - up * (size * 0.5f);
            PQuad(dark, low - right * (pw * 0.42f), low + right * (pw * 0.42f), low + right * (pw * 0.5f) + up * ph, low - right * (pw * 0.5f) + up * ph, c, c, c, c);
            for (int k = 0; k < 4; k++)
            {
                float x = (k - 1.5f) / 4f * pw * 1.02f, fan = (k - 1.5f) * (0.05f + 0.20f * spread);
                float len = size * (k == 0 ? 0.40f : k == 1 ? 0.50f : k == 2 ? 0.52f : 0.44f) * (1f - 0.45f * close);
                Vector3 baseAt = low + right * x + up * (ph + size * 0.02f);
                Vector3 d = up * Mathf.Cos(fan) + right * Mathf.Sin(fan);
                Vector3 s = (right * Mathf.Cos(fan) - up * Mathf.Sin(fan)) * (pw * 0.105f);
                PQuad(dark, baseAt - s, baseAt + s, baseAt + d * len + s * 0.7f, baseAt + d * len - s * 0.7f, c, c, c, c);
            }
            float ta = -0.9f - 0.3f * spread;
            Vector3 tb = low - right * (pw * 0.46f) + up * (ph * 0.35f);
            Vector3 td = up * Mathf.Cos(ta) + right * Mathf.Sin(ta);
            Vector3 ts = (right * Mathf.Cos(ta) - up * Mathf.Sin(ta)) * (pw * 0.13f);
            float tl = size * 0.30f * (1f - 0.3f * close);
            PQuad(dark, tb - ts, tb + ts, tb + td * tl + ts * 0.7f, tb + td * tl - ts * 0.7f, c, c, c, c);
        }

        /// <summary>The hand print with its dark body under the light: reads by day and by night.</summary>
        private static void HandPrint(WarFamily f, Vector3 mid, Vector3 right, Vector3 up, float size, float spread, float close, bool left, float light)
        {
            HandGlyph(true, mid, right, up, size * 1.12f, spread, close, left, Al(Dusk(f), light * 0.9f));
            HandGlyph(false, mid, right, up, size, spread, close, left, Al(Body(f), light));
            HandGlyph(false, mid + up * (size * 0.02f), right, up, size * 0.62f, spread, close, left, Al(Core(f), light * 0.8f));
        }
    }

    /// <summary>The one object that moves the open hand effects along, once a frame, after everybody has moved.</summary>
    public sealed class HandPalmRunner : MonoBehaviour
    {
        private void LateUpdate() { HandFx.StepPalms(Time.deltaTime); }
    }
}
