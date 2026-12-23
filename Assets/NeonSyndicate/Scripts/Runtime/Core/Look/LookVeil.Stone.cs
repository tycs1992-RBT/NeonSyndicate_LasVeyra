using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace NeonSyndicate
{
    /// <summary>
    /// The solid looking parts of the richer Veil: islands that drift above the streets and crystals that grow out of walls.
    /// They are kit parts without objects of their own: every part is drawn once for all its copies, so the whole of it is
    /// about thirty draw calls. Nothing has collision and nothing casts a shadow.
    /// </summary>
    public sealed partial class LookVeil
    {
        /// <summary>One kit part and all its copies of this frame.</summary>
        private sealed class Batch
        {
            public string Key;
            public Mesh Mesh;
            public Bounds Bounds;
            public Material[] Mats;
            public readonly Matrix4x4[] At = new Matrix4x4[96];
            public int Count;

            public void Add(Matrix4x4 m) { if (Count < At.Length) At[Count++] = m; }
        }

        /// <summary>A part at its place on an island that is 1 wide.</summary>
        private struct Piece
        {
            public Batch Part;
            public Matrix4x4 Local;
        }

        private sealed class Isle
        {
            public LookVeilRules.Island Plan;
            public int Cx, Cz;
            public float Grow;
            public bool Leaving;
        }

        private sealed class Growth
        {
            public Batch Part;
            public Vector3 At;
            public Quaternion Turn;
            public float Size, Grow;
            public bool Leaving;
        }

        private static readonly string[] WallParts = { "cluster_1", "cluster_3", "cluster_6", "cluster_8", "cluster_9" };
        /// <summary>Every kit part that is used here, read one per frame before the first island is made.</summary>
        private static readonly string[] KitParts =
        {
            "rock_1", "rock_2", "rock_3", "rock_4", "rock_5", "rock_7", "rock_8", "broken_apse", "dead_1", "cluster_1", "cluster_3", "cluster_6", "cluster_7", "cluster_8", "cluster_9"
        };
        private readonly List<Batch> _batches = new List<Batch>();
        private readonly List<Isle> _islands = new List<Isle>(), _spareIslands = new List<Isle>();
        private readonly List<Growth> _walls = new List<Growth>(), _spareWalls = new List<Growth>();
        private readonly HashSet<long> _blocked = new HashSet<long>();
        private List<Piece>[] _kinds;
        private int _detail = -1;
        private float _isleNext, _wallNext;
        private Material _crystal;
        private Color _heartFull, _hotFull, _glowFull;

        // ------------------------------------------------------------------ kit parts

        private Batch Part(string name, string style)
        {
            string key = name + "/" + style;
            for (int i = 0; i < _batches.Count; i++) if (_batches[i].Key == key) return _batches[i];
            LookPart part = LookKit.Get(name);
            if (part == null || part.Levels == null || part.Levels.Length == 0) return null;
            int level = Mathf.Min(_detail, part.Levels.Length - 1);
            string[] slots = part.Slots[level];
            Batch b = new Batch { Key = key, Mesh = part.Levels[level], Bounds = part.Bounds, Mats = new Material[slots.Length] };
            for (int i = 0; i < slots.Length; i++) b.Mats[i] = slots[i] == "crystal" && style == "veil" ? Beating : LookKit.Surface(name, slots[i], style);
            _batches.Add(b);
            return b;
        }

        /// <summary>The one crystal material that beats with the drain.</summary>
        private Material Beating
        {
            get
            {
                if (_crystal != null) return _crystal;
                _crystal = LookMats.FamilyCrystal("veil");
                if (_crystal == null) return null;
                _crystal.name = "Look veil crystal beating";
                _crystal.enableInstancing = true;
                if (_crystal.HasProperty("_Kit")) _crystal.SetFloat("_Kit", 1f);
                _heartFull = _crystal.GetColor(IdHeart);
                _hotFull = _crystal.GetColor(IdHot);
                _glowFull = _crystal.GetColor(IdGlow);
                return _crystal;
            }
        }

        private void DrawParts(Vector3 middle)
        {
            Bounds bounds = new Bounds(middle + Vector3.up * 40f, new Vector3(LookVeilRules.IslandGone * 2.2f, 260f, LookVeilRules.IslandGone * 2.2f));
            for (int i = 0; i < _batches.Count; i++)
            {
                Batch b = _batches[i];
                if (b.Count == 0) continue;
                for (int s = 0; s < b.Mats.Length; s++)
                {
                    if (b.Mats[s] == null) continue;
                    RenderParams rp = new RenderParams(b.Mats[s])
                    {
                        layer = Layers.World,
                        worldBounds = bounds,
                        shadowCastingMode = ShadowCastingMode.Off,
                        receiveShadows = true,
                        lightProbeUsage = LightProbeUsage.Off,
                        motionVectorMode = MotionVectorGenerationMode.Camera
                    };
                    Graphics.RenderMeshInstanced(rp, b.Mesh, s, b.At, b.Count, 0);
                }
                b.Count = 0;
            }
        }

        // ------------------------------------------------------------------ islands

        private void TickIslands(Vector3 player, float blend, float dt)
        {
            if (!LookKit.On) return;
            int detail = Settings.Graphics >= GraphicsPreset.High ? 1 : 2;
            if (_kinds == null || detail != _detail) MakeKinds(detail);
            if (Time.time > _isleNext)
            {
                _isleNext = Time.time + 0.3f;
                ScanIslands(player);
            }
            float t = Time.time;
            for (int i = _islands.Count - 1; i >= 0; i--)
            {
                Isle s = _islands[i];
                s.Grow = Mathf.MoveTowards(s.Grow, s.Leaving ? 0f : 1f, dt / (s.Leaving ? 1.2f : 2.6f));
                if (s.Leaving && s.Grow <= 0f)
                {
                    _spareIslands.Add(s);
                    _islands.RemoveAt(i);
                    continue;
                }
                float k = Mathf.SmoothStep(0f, 1f, s.Grow) * blend;
                if (k < 0.004f) continue;
                // They sink into place out of the haze above the roofs.
                Vector3 at = LookVeilRules.IslandPlace(s.Plan, t);
                at.y += _ground + (1f - k) * 24f;
                Quaternion turn = Quaternion.Euler(Mathf.Sin(t * 0.11f + s.Plan.Phase) * 2.2f, s.Plan.Yaw + t * s.Plan.Turn, Mathf.Cos(t * 0.09f + s.Plan.Phase) * 2.2f);
                Matrix4x4 root = Matrix4x4.TRS(at, turn, Vector3.one * (s.Plan.Width * k));
                List<Piece> parts = _kinds[s.Plan.Kind];
                for (int p = 0; p < parts.Count; p++) parts[p].Part.Add(root * parts[p].Local);
            }
        }

        private void ScanIslands(Vector3 player)
        {
            for (int i = 0; i < _islands.Count; i++) if (MathUtil.FlatDistance(_islands[i].Plan.Home, player) > LookVeilRules.IslandGone) _islands[i].Leaving = true;
            if (_islands.Count >= _amount.Islands) return;
            int cx = Mathf.FloorToInt(player.x / LookVeilRules.IslandCell), cz = Mathf.FloorToInt(player.z / LookVeilRules.IslandCell);
            const int reach = 3;
            LookVeilRules.Island best = new LookVeilRules.Island(), plan;
            int bx = 0, bz = 0;
            float near = LookVeilRules.IslandNear;
            for (int x = cx - reach; x <= cx + reach; x++)
                for (int z = cz - reach; z <= cz + reach; z++)
                {
                    if (_blocked.Contains(Cell(x, z)) || !LookVeilRules.IslandAt(x, z, out plan)) continue;
                    float d = MathUtil.FlatDistance(plan.Home, player);
                    if (d >= near || Has(x, z)) continue;
                    near = d;
                    best = plan;
                    bx = x;
                    bz = z;
                }
            if (near >= LookVeilRules.IslandNear) return;
            if (!Fits(ref best))
            {
                _blocked.Add(Cell(bx, bz));
                _isleNext = Time.time + 0.03f;
                return;
            }
            Isle isle;
            if (_spareIslands.Count > 0)
            {
                isle = _spareIslands[_spareIslands.Count - 1];
                _spareIslands.RemoveAt(_spareIslands.Count - 1);
            }
            else isle = new Isle();
            isle.Plan = best;
            isle.Cx = bx;
            isle.Cz = bz;
            isle.Grow = 0f;
            isle.Leaving = false;
            _islands.Add(isle);
        }

        private static long Cell(int x, int z) { return ((long)x << 32) ^ (uint)z; }

        private bool Has(int x, int z)
        {
            for (int i = 0; i < _islands.Count; i++) if (_islands[i].Cx == x && _islands[i].Cz == z) return true;
            return false;
        }

        /// <summary>Raises an island above the roofs under it; false when a tower stands in its place.</summary>
        private bool Fits(ref LookVeilRules.Island island)
        {
            float r = island.Width * 0.6f + island.Drift, roof = 0f;
            for (int k = 0; k < 5; k++)
            {
                Vector3 p = island.Home + new Vector3(k == 1 ? r : k == 2 ? -r : 0f, 0f, k == 3 ? r : k == 4 ? -r : 0f);
                RaycastHit hit;
                if (Physics.Raycast(new Vector3(p.x, _ground + 160f, p.z), Vector3.down, out hit, 170f, Layers.WorldMask, QueryTriggerInteraction.Ignore)) roof = Mathf.Max(roof, hit.point.y - _ground);
            }
            float lift = LookVeilRules.Lift(island, roof);
            if (lift < 0f) return false;
            island.Home.y += lift;
            return true;
        }

        private void ClearIslands()
        {
            _spareIslands.AddRange(_islands);
            _islands.Clear();
            _blocked.Clear();
        }

        /// <summary>The three islands: a chapel wall, a dead tree and a crown of crystal, each on a rock that tapers to a point.</summary>
        private void MakeKinds(int detail)
        {
            _detail = detail;
            _batches.Clear();
            for (int i = 0; i < _walls.Count; i++) _walls[i].Leaving = true;
            _spareWalls.Clear();
            _kinds = new List<Piece>[3];
            for (int kind = 0; kind < 3; kind++)
            {
                List<Piece> p = new List<Piece>();
                _kinds[kind] = p;
                float yaw = kind == 0 ? 0f : kind == 1 ? 115f : 235f;
                Stand(p, "rock_1", "veil", new Vector3(0f, -0.27f, 0f), 1f, 0.34f, yaw);
                Hang(p, "rock_4", new Vector3(0f, -0.08f, 0f), 0.80f, 0.62f, yaw + 40f);
                Hang(p, "rock_1", new Vector3(0.05f, -0.30f, 0.04f), 0.50f, 0.72f, yaw + 80f);
                Hang(p, "rock_8", new Vector3(0.02f, -0.62f, 0.02f), 0.24f, 0.62f, yaw + 30f);
                Hang(p, "rock_7", new Vector3(-0.31f, -0.06f, 0.13f), 0.44f, 0.50f, yaw + 10f);
                Hang(p, "rock_5", new Vector3(0.29f, -0.08f, -0.17f), 0.38f, 0.58f, yaw + 200f);
                // Stones that came loose and stayed near.
                Stand(p, "rock_2", "veil", new Vector3(0.66f, -0.22f, 0.12f), 0.11f, 0f, yaw);
                Stand(p, "rock_3", "veil", new Vector3(-0.62f, -0.42f, -0.22f), 0.08f, 0f, yaw);
                Stand(p, "rock_2", "veil", new Vector3(0.46f, -0.66f, -0.30f), 0.065f, 0f, yaw + 60f);
                if (kind == 0)
                {
                    Stand(p, "broken_apse", "dark", new Vector3(0f, -0.03f, 0.08f), 0.86f, 0f, 0f);
                    Stand(p, "cluster_6", "veil", new Vector3(-0.22f, 0f, -0.16f), 0f, 0.26f, 0f);
                    Stand(p, "cluster_9", "veil", new Vector3(0.26f, 0f, -0.12f), 0f, 0.17f, 90f);
                }
                else if (kind == 1)
                {
                    Stand(p, "dead_1", "", new Vector3(-0.02f, -0.01f, 0.03f), 0f, 0.95f, 80f);
                    Stand(p, "cluster_8", "veil", new Vector3(0.26f, -0.02f, 0.10f), 0f, 0.36f, 140f);
                    Stand(p, "cluster_1", "veil", new Vector3(-0.28f, -0.03f, -0.16f), 0f, 0.26f, 20f);
                }
                else
                {
                    Stand(p, "cluster_8", "veil", new Vector3(0.02f, -0.06f, 0f), 0f, 0.82f, 10f);
                    Stand(p, "cluster_6", "veil", new Vector3(0.27f, -0.05f, -0.12f), 0f, 0.46f, 60f);
                    Stand(p, "cluster_7", "veil", new Vector3(-0.26f, -0.05f, 0.10f), 0f, 0.38f, 200f);
                }
                // Crystals hang from the underside.
                Batch hang = Part("cluster_9", "veil");
                float size = kind == 0 ? 0.42f : kind == 1 ? 0.36f : 0.62f;
                if (hang != null) p.Add(new Piece { Part = hang, Local = Matrix4x4.TRS(new Vector3(-0.10f, -0.52f, -0.06f), Quaternion.Euler(172f, 30f, 8f), Vector3.one * size) });
            }
        }

        /// <summary>An upright part whose foot stands on a point, centred on its own middle. Give its width, its height or both (0 is free).</summary>
        private void Stand(List<Piece> into, string name, string style, Vector3 at, float wide, float high, float yaw)
        {
            Batch b = Part(name, style);
            if (b == null) return;
            Vector3 s = b.Bounds.size;
            float k = wide > 0f ? wide / Mathf.Max(0.05f, Mathf.Max(s.x, s.z)) : high / Mathf.Max(0.05f, s.y), y = high > 0f ? high / Mathf.Max(0.05f, s.y) : k;
            Vector3 foot = new Vector3(b.Bounds.center.x, b.Bounds.min.y, b.Bounds.center.z);
            into.Add(new Piece { Part = b, Local = Matrix4x4.TRS(at, Quaternion.Euler(0f, yaw, 0f), new Vector3(k, y, k)) * Matrix4x4.Translate(-foot) });
        }

        /// <summary>A rock turned upside down that hangs from a point: wide at the top, deep metres down.</summary>
        private void Hang(List<Piece> into, string name, Vector3 at, float wide, float deep, float yaw)
        {
            Batch b = Part(name, "veil");
            if (b == null) return;
            Vector3 s = b.Bounds.size;
            float k = wide / Mathf.Max(0.05f, Mathf.Max(s.x, s.z)), y = deep / Mathf.Max(0.05f, s.y);
            into.Add(new Piece { Part = b, Local = Matrix4x4.TRS(at + Vector3.up * (b.Bounds.min.y * y), Quaternion.Euler(180f, yaw, 0f), new Vector3(k, y, k)) });
        }

        // ------------------------------------------------------------------ crystals on walls

        private void TickWalls(Vector3 player, float blend, float dt, float energy)
        {
            if (_crystal != null)
            {
                float k = LookVeilRules.Glow(_beat, energy);
                Color heart = _heartFull * k, hot = _hotFull * k, glow = _glowFull * k;
                // Close to empty the light turns from violet to red.
                float need = Mathf.Clamp01(1f - energy * 2.6f);
                heart = Color.Lerp(heart, new Color(heart.r * 1.25f, heart.g * 0.6f, heart.b * 0.30f, 1f), need);
                hot = Color.Lerp(hot, new Color(hot.r, hot.g * 0.5f, hot.b * 0.35f, 1f), need);
                heart.a = _heartFull.a;
                hot.a = _hotFull.a;
                glow.a = _glowFull.a;
                _crystal.SetColor(IdHeart, heart);
                _crystal.SetColor(IdHot, hot);
                _crystal.SetColor(IdGlow, glow);
            }
            if (_kinds == null) return;
            if (Time.time > _wallNext && Game.Inner.IsInner)
            {
                _wallNext = Time.time + 0.07f;
                TryWall(player);
            }
            for (int i = _walls.Count - 1; i >= 0; i--)
            {
                Growth w = _walls[i];
                if (!w.Leaving && MathUtil.FlatSqrDistance(w.At, player) > 62f * 62f) w.Leaving = true;
                w.Grow = Mathf.MoveTowards(w.Grow, w.Leaving ? 0f : 1f, dt / (w.Leaving ? 0.5f : 0.9f));
                if (w.Leaving && w.Grow <= 0f)
                {
                    _spareWalls.Add(w);
                    _walls.RemoveAt(i);
                    continue;
                }
                // A short overshoot while it breaks out, then a breath with the beat.
                float u = w.Grow - 1f, k = 1f + 2.4f * u * u * u + 1.4f * u * u;
                float size = w.Size * k * blend * (1f + 0.02f * _beat);
                if (size > 0.004f) w.Part.Add(Matrix4x4.TRS(w.At, w.Turn, Vector3.one * size));
            }
        }

        private void TryWall(Vector3 player)
        {
            if (_walls.Count >= _amount.WallCrystals) return;
            float a = Roll() * Mathf.PI * 2f, r = Roll() * 24f, high = 0.7f + Roll() * Roll() * 9f, b = Roll() * Mathf.PI * 2f;
            RaycastHit hit;
            if (!Physics.Raycast(player + new Vector3(Mathf.Cos(a) * r, high, Mathf.Sin(a) * r), new Vector3(Mathf.Cos(b), 0f, Mathf.Sin(b)), out hit, 26f, Layers.WorldMask, QueryTriggerInteraction.Ignore)) return;
            if (!LookVeilRules.Wall(hit.normal, hit.point.y - _ground, MathUtil.FlatDistance(hit.point, player))) return;
            for (int i = 0; i < _walls.Count; i++) if ((_walls[i].At - hit.point).sqrMagnitude < 3.4f * 3.4f) return;
            // Doors, givers and chests keep their wall free.
            for (int i = 0; i < Interactable.All.Count; i++)
            {
                Interactable it = Interactable.All[i];
                if (it != null && (it.transform.position - hit.point).sqrMagnitude < 9f) return;
            }
            Batch part = Part(WallParts[_random.Next(WallParts.Length)], "veil");
            if (part == null) { _wallNext = Time.time + 5f; return; }
            Growth w;
            if (_spareWalls.Count > 0)
            {
                w = _spareWalls[_spareWalls.Count - 1];
                _spareWalls.RemoveAt(_spareWalls.Count - 1);
            }
            else w = new Growth();
            w.Part = part;
            w.Size = 0.55f + 1.05f * Roll() * Roll() + 0.35f * Roll();
            w.Grow = 0f;
            w.Leaving = false;
            // It grows out of the wall and bends a little upward.
            Vector3 way = (hit.normal + Vector3.up * (0.25f + 0.35f * Roll())).normalized;
            w.At = hit.point - hit.normal * 0.06f;
            w.Turn = Quaternion.FromToRotation(Vector3.up, way) * Quaternion.Euler(0f, Roll() * 360f, 0f);
            _walls.Add(w);
        }

        private float Roll() { return (float)_random.NextDouble(); }

        private void ClearWalls()
        {
            _spareWalls.AddRange(_walls);
            _walls.Clear();
        }
    }
}
