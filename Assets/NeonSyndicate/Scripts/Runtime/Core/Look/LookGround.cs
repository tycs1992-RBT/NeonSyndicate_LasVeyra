using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// The living ground around the camera: lawn, meadow clumps, ferns, flowers, dry tufts, pebbles and small stones, grown
    /// where the ground surface shows grass or earth and never on roads, floors or paving. Cells are filled a few per frame
    /// and dropped behind the player. Only for the eye: nothing here can be touched or saved.
    /// </summary>
    [DefaultExecutionOrder(30990)]
    public sealed class LookGround : MonoBehaviour
    {
        private const float Near = 7f, Far = 14f;
        private readonly Dictionary<long, LookField.Cell> _near = new Dictionary<long, LookField.Cell>(), _far = new Dictionary<long, LookField.Cell>();
        private readonly List<long> _drop = new List<long>();
        private LookField _field;
        private LookField.Kind[] _lawn, _meadow, _tuft, _fern, _flower, _shrub, _pebble, _rock, _bush;
        private LookField.Kind _lawnFar;
        private Vector3 _last;
        private int _rockStyle = -1;

        public static void Ensure()
        {
            LookField f = LookKit.On ? LookField.Instance : null;
            if (f != null && f.GetComponent<LookGround>() == null) f.gameObject.AddComponent<LookGround>();
        }

        /// <summary>Round floors that were built on open ground: middle x, middle z, radius squared.</summary>
        private static readonly List<Vector3> Floors = new List<Vector3>();

        /// <summary>Forgets every built floor (a new game or Enter Play Mode without a domain reload).</summary>
        public static void ResetStatics() { Floors.Clear(); }

        /// <summary>
        /// Keeps a round floor free of plants and stones for good and lets the rest grow anew. A floor that lies flat on the desert
        /// looks like desert to the ray that seeks the ground, so whoever builds one tells it here.
        /// </summary>
        public static void Bare(Vector3 middle, float radius)
        {
            Vector3 floor = new Vector3(middle.x, middle.z, radius * radius);
            if (!Floors.Contains(floor)) Floors.Add(floor);
            Regrow();
        }

        /// <summary>True on a floor that was told to stay bare.</summary>
        public static bool IsBare(float x, float z)
        {
            for (int i = 0; i < Floors.Count; i++)
            {
                float dx = x - Floors[i].x, dz = z - Floors[i].y;
                if (dx * dx + dz * dz < Floors[i].z) return true;
            }
            return false;
        }

        /// <summary>Lets every plant near the camera grow anew (something was built on the ground after they came up).</summary>
        public static void Regrow()
        {
            LookGround g = LookField.Instance != null ? LookField.Instance.GetComponent<LookGround>() : null;
            if (g == null) return;
            foreach (KeyValuePair<long, LookField.Cell> c in g._near) g._field.Hide(c.Value);
            foreach (KeyValuePair<long, LookField.Cell> c in g._far) g._field.Hide(c.Value);
            g._near.Clear();
            g._far.Clear();
            g._last = new Vector3(0f, -9999f, 0f);
        }

        private LookField.Kind[] Kinds(string style, params string[] parts)
        {
            List<LookField.Kind> k = new List<LookField.Kind>();
            foreach (string p in parts) { LookField.Kind one = _field.Of(p, style); if (one != null) k.Add(one); }
            return k.ToArray();
        }

        private void Awake()
        {
            _field = GetComponent<LookField>();
            _lawn = Kinds("", "grass_1", "grass_2", "grass_3");
            _meadow = Kinds("", "meadow_1", "meadow_2", "meadow_3");
            _tuft = Kinds("", "tuft_1", "tuft_2");
            _lawnFar = _field.Of("grassfar", "");
            bool leaves = LookKit.HasLeaves;
            _fern = leaves ? Kinds("", "fern_1", "fern_2") : new LookField.Kind[0];
            _flower = leaves ? Kinds("", "celandine_1", "periwinkle_1", "weed_1", "nettle_1") : new LookField.Kind[0];
            _shrub = leaves ? Kinds("", "shrub_1", "shrub_2") : new LookField.Kind[0];
            _bush = leaves ? Kinds("", "bush_1", "bush_2") : new LookField.Kind[0];
        }

        private void Stones(Vector3 at)
        {
            string style = LookBuild.Rock(at);
            int id = style.GetHashCode();
            if (id == _rockStyle) return;
            _rockStyle = id;
            _pebble = Kinds(style, "pebbles_1", "pebbles_2");
            _rock = Kinds(style, "rock_1", "rock_4", "rock_5", "rock_7", "rock_8");
        }

        private void LateUpdate()
        {
            Camera cam = Game.Cam != null ? Game.Cam.Cam : null;
            if (cam == null || Game.Layout == null || !LookKit.On) return;
            Vector3 eye = cam.transform.position;
            if (eye.y > 130f || eye.y < -20f) return;
            float q = Settings.Graphics == GraphicsPreset.Ultra ? 1.2f : Settings.Graphics == GraphicsPreset.High ? 1f : 0.7f;
            int budget = (eye - _last).sqrMagnitude > 400f ? 90 : 3;
            _last = eye;
            Fill(_near, Near, 35f * q, eye, ref budget, true);
            Fill(_far, Far, 84f * q, eye, ref budget, false);
        }

        private void Fill(Dictionary<long, LookField.Cell> cells, float size, float reach, Vector3 eye, ref int budget, bool near)
        {
            int cx = Mathf.FloorToInt(eye.x / size), cz = Mathf.FloorToInt(eye.z / size), n = Mathf.CeilToInt(reach / size);
            for (int ring = 0; ring <= n && budget > 0; ring++)
                for (int x = -ring; x <= ring && budget > 0; x++)
                    for (int z = -ring; z <= ring && budget > 0; z++)
                    {
                        if (Mathf.Max(Mathf.Abs(x), Mathf.Abs(z)) != ring) continue;
                        float dx = (cx + x + 0.5f) * size - eye.x, dz = (cz + z + 0.5f) * size - eye.z;
                        if (dx * dx + dz * dz > reach * reach) continue;
                        long key = ((long)(cx + x) << 32) ^ (uint)(cz + z);
                        if (cells.ContainsKey(key)) continue;
                        LookField.Cell cell = near ? Grow(cx + x, cz + z) : GrowFar(cx + x, cz + z);
                        cells.Add(key, cell);
                        if (cell.Count > 0) _field.Show(cell);
                        budget--;
                    }
            if (cells.Count < 40) return;
            _drop.Clear();
            float far = (reach + size * 2f) * (reach + size * 2f);
            foreach (KeyValuePair<long, LookField.Cell> c in cells)
            {
                float dx = ((int)(c.Key >> 32) + 0.5f) * size - eye.x, dz = ((int)(c.Key & 0xffffffff) + 0.5f) * size - eye.z;
                if (dx * dx + dz * dz > far) _drop.Add(c.Key);
            }
            foreach (long key in _drop) { _field.Hide(cells[key]); cells.Remove(key); }
        }

        /// <summary>How much grass the ground surface shows here (the same sum as the Look Surface shader), 0 on anything built.</summary>
        private static float Green(float x, float z, bool city, out Color region, out GroundKind kind)
        {
            region = LookWorld.RegionAt(x, z);
            kind = SkyGround.Classify(Game.Layout, x, z);
            // The layout calls whole city blocks built ground; what lies between their paths and houses is open earth.
            if (city && (kind == GroundKind.Concrete || kind == GroundKind.Pavers || kind == GroundKind.Asphalt) && !Game.Layout.IsOnRoadOrIntersection(new Vector3(x, 0f, z))) kind = GroundKind.Sand;
            if (kind != GroundKind.Grass && kind != GroundKind.Sand && kind != GroundKind.Snow) return 0f;
            Color n = LookWorld.NoiseAt(new Vector3(x / 56f, z / 56f, 0.77f));
            float s = (n.r * 2f - 1f) * 0.62f + (n.g * 2f - 1f) * 0.34f + 0.5f;
            if (kind == GroundKind.Grass) return Mathf.Clamp01(Mathf.InverseLerp(0.05f, 0.35f, s + 0.3f));
            if (kind == GroundKind.Snow) return 0f;
            return Mathf.Clamp01(Mathf.InverseLerp(0.30f, 0.62f, s + region.r * 1.5f - 0.95f));
        }

        /// <summary>The natural ground under a point: false on roofs, floors, steep rock and anything raised. paved marks a low walk.</summary>
        private static bool Ground(float x, float z, bool city, out Vector3 at, out Vector3 up, out bool paved)
        {
            paved = false;
            at = new Vector3(x, 0f, z);
            up = Vector3.up;
            if (RingPlace.Covers(x, z) || IsBare(x, z)) return false;
            float from = city ? 7f : 45f;
            RaycastHit h;
            // The nearest surface, so nothing grows through a paved walk that lies on the open ground.
            if (!Physics.Raycast(new Vector3(x, from, z), Vector3.down, out h, from + 4f, 1 << Layers.World, QueryTriggerInteraction.Ignore)) return false;
            at = h.point;
            up = h.normal;
            if (h.normal.y < 0.82f) return false;
            if (!city) return h.collider.name.StartsWith("Collision", System.StringComparison.Ordinal) ? h.normal.y > 0.93f : h.point.y < 0.12f;
            if (h.point.y < 0.10f) return h.point.y > -0.6f;
            if (h.point.y < 0.26f) { paved = true; return true; }
            foreach (WildPatch04OC patch in Game.Layout.WildPatches04OC)
                if (patch.Region == 1 && patch.Area.Contains(at)) return Mathf.Abs(h.point.y - 0.018f - Game.Layout.WildHeight04OC(patch, at)) < 0.25f;
            return false;
        }

        private static Matrix4x4 On(Vector3 at, Vector3 up, float yaw, float scale, float tall = 1f)
        {
            return LookStandIn.Frame(at, QMath.FromTo(Vector3.up, up) * QMath.AY(yaw), new Vector3(scale, scale * tall, scale));
        }

        private LookField.Cell Grow(int cx, int cz)
        {
            LookField.Cell cell = new LookField.Cell();
            GRand r = new GRand(cx * 73856093 ^ cz * 19349663 | 1);
            bool city = Mathf.Abs(cx * Near) < CityLayout.CoreHalf && Mathf.Abs(cz * Near) < CityLayout.CoreHalf;
            Vector3 at, up;
            Color region;
            GroundKind kind;
            bool paved;
            const int side = 7;
            for (int i = 0; i < side; i++)
                for (int j = 0; j < side; j++)
                {
                    float x = (cx + (i + r.Range(0.1f, 0.9f)) / side) * Near, z = (cz + (j + r.Range(0.1f, 0.9f)) / side) * Near;
                    float roll = r.Range(0f, 1f), yaw = r.Range(0f, 360f), size = r.Range(0.85f, 1.25f), pick = r.Range(0f, 1f);
                    float g = Green(x, z, city, out region, out kind);
                    bool dry = kind == GroundKind.Sand && g < 0.35f, snow = kind == GroundKind.Snow;
                    if (g < 0.12f && !dry && !snow) continue;
                    if (g < 0.12f && roll > (snow ? 0.02f : 0.05f + 0.10f * region.b)) continue;
                    if (!Ground(x, z, city, out at, out up, out paved)) continue;
                    if (paved)
                    {
                        // Tufts and a few weeds in the joints between the paving stones.
                        if (roll < 0.05f + 0.22f * g) cell.Add(_lawn[(int)(pick * 2.99f)], On(at, up, yaw, size * r.Range(0.35f, 0.6f), 0.7f));
                        else if (_flower.Length > 0 && roll > 0.985f && g > 0.3f) cell.Add(_flower[(int)(pick * (_flower.Length - 0.01f))], On(at, up, yaw, size * 0.6f));
                        continue;
                    }
                    if (g >= 0.12f && roll < g * 1.15f) cell.Add(_lawn[(int)(pick * 2.99f)], On(at, up, yaw, size * 1.12f, 0.75f + 0.6f * g));
                    Color n = LookWorld.NoiseAt(new Vector3(x / 23f, 0.31f, z / 23f));
                    float wild = n.b, spot = r.Range(0f, 1f);
                    if (g > 0.4f)
                    {
                        if (wild > 0.52f && spot < (wild - 0.5f) * 2.2f) cell.Add(_meadow[(int)(pick * 2.99f)], On(at, up, yaw * 1.7f, size * 0.95f, r.Range(0.6f, 1.1f)));
                        if (_flower.Length > 0 && spot > 0.965f - wild * 0.03f) cell.Add(_flower[(int)(pick * (_flower.Length - 0.01f))], On(at, up, yaw, size * 0.95f));
                        else if (_fern.Length > 0 && spot > 0.94f && n.r < 0.45f) cell.Add(_fern[(int)(pick * 1.99f)], On(at, up, yaw, size * 1.05f));
                        else if (_shrub.Length > 0 && spot > 0.926f && n.g > 0.55f) cell.Add(_shrub[(int)(pick * 1.99f)], On(at, up, yaw, size * 0.8f));
                    }
                    else if (spot < (snow ? 0.5f : 0.45f)) cell.Add(_tuft[(int)(pick * 1.99f)], On(at, up, yaw, size * r.Range(0.5f, 0.95f)));
                    if (spot > 0.5f && spot < (g > 0.4f ? 0.508f : 0.62f))
                    {
                        Stones(at);
                        if (_pebble.Length > 0 && pick < 0.7f) cell.Add(_pebble[pick < 0.35f ? 0 : _pebble.Length - 1], On(at, up, yaw, size * 1.3f));
                        else if (_rock.Length > 0) { float k = r.Range(0.12f, 0.42f); cell.Add(_rock[(int)(r.Range(0f, 0.999f) * _rock.Length)], LookStandIn.Frame(at - up * k * 0.2f, yaw, new Vector3(k * 1.3f, k * 0.8f, k))); }
                    }
                }
            return cell;
        }

        private LookField.Cell GrowFar(int cx, int cz)
        {
            LookField.Cell cell = new LookField.Cell();
            GRand r = new GRand(cx * 83492791 ^ cz * 29349663 | 1);
            bool city = Mathf.Abs(cx * Far) < CityLayout.CoreHalf && Mathf.Abs(cz * Far) < CityLayout.CoreHalf;
            Vector3 at, up;
            Color region;
            GroundKind kind;
            bool paved;
            const int side = 5;
            for (int i = 0; i < side; i++)
                for (int j = 0; j < side; j++)
                {
                    float x = (cx + (i + r.Range(0.2f, 0.8f)) / side) * Far, z = (cz + (j + r.Range(0.2f, 0.8f)) / side) * Far, yaw = r.Range(0f, 360f), roll = r.Range(0f, 1f);
                    float g = Green(x, z, city, out region, out kind);
                    bool grass = g > 0.3f && _lawnFar != null, stone = !grass && kind != GroundKind.Asphalt && kind != GroundKind.Concrete && kind != GroundKind.Pavers && kind != GroundKind.Water && roll < (city ? 0.03f : 0.10f);
                    if (!grass && !stone) continue;
                    if (!Ground(x, z, city, out at, out up, out paved) || paved) continue;
                    if (grass) cell.Add(_lawnFar, On(at, up, yaw, r.Range(0.95f, 1.15f), 0.6f + 0.35f * g));
                    if (grass && _bush.Length > 0 && roll > 0.985f) cell.Add(_bush[roll > 0.9925f ? 1 : 0], On(at, up, yaw, r.Range(0.6f, 1.1f)));
                    if (stone || roll < 0.012f)
                    {
                        Stones(at);
                        float k = r.Range(0.3f, 1.0f) * (roll < 0.01f ? 1.5f : 1f);
                        if (_rock.Length > 0) cell.Add(_rock[(int)(r.Range(0f, 0.999f) * _rock.Length)], LookStandIn.Frame(at - up * k * 0.22f, yaw, new Vector3(k * 1.3f, k * 0.8f, k)));
                    }
                }
            return cell;
        }
    }
}
