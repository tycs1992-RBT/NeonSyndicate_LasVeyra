using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// The marks shots leave: a pit with broken lips in stone, a dent with a glowing rim in metal, cracks in glass, splinters
    /// in wood, holes in soil, sand and snow, rings on water, chips in crystal and soot under blasts. Decides which surface
    /// was hit, picks the picture (LookGunRules) and hands it to a fixed pool of fading marks.
    /// </summary>
    public static class GunMarks
    {
        private static readonly Dictionary<int, ImpactSurface> _known = new Dictionary<int, ImpactSurface>();
        private static readonly List<Material> _mats = new List<Material>();

        /// <summary>Clears everything (chained from LookGunFx.ResetStatics).</summary>
        public static void ResetStatics()
        {
            _known.Clear();
            _mats.Clear();
        }

        // ------------------------------------------------------------------ what was hit

        /// <summary>
        /// The surface of something that is no person, creature, car or loose prop: water in the canal, bare ground in the
        /// wilderness, or what the material's name says. Crystal shots only know the collider, so this looks at it once.
        /// </summary>
        public static ImpactSurface SurfaceAt(Collider col, Vector3 point)
        {
            if (InCanal(point)) return ImpactSurface.Water;
            // The same rule as WeaponController.SurfaceOf: the flat land out there is bare ground, and snow is reported as water.
            if (point.y < 0.3f && CityLayout.IsWilderness(CityLayout.DistrictAt(point)))
                return CityLayout.IsSnowGround(point.x, point.z) ? ImpactSurface.Water : ImpactSurface.Dirt;
            if (col == null) return ImpactSurface.Concrete;
            int id = col.GetInstanceID();
            ImpactSurface s;
            if (_known.TryGetValue(id, out s)) return s;
            s = LookGunRules.SurfaceByName(NameOf(col));
            if (_known.Count > 600) _known.Clear();
            _known[id] = s;
            return s;
        }

        /// <summary>The low hills of the wilds: a face of the land's mesh that looks up is ground, a steep one is rock.</summary>
        private static bool Hillside(Vector3 point, Vector3 normal, Transform on)
        {
            return normal.y > 0.72f && CityLayout.IsWilderness(CityLayout.DistrictAt(point)) && on.GetComponent<MeshCollider>() != null;
        }

        private static string NameOf(Collider col)
        {
            MeshRenderer r = col.GetComponent<MeshRenderer>();
            if (r == null) r = col.GetComponentInChildren<MeshRenderer>();
            if (r == null) return col.name;
            // One material speaks for the whole thing; a wall made of many stays stone unless the object's own name says more.
            r.GetSharedMaterials(_mats);
            string name = _mats.Count == 1 && _mats[0] != null ? _mats[0].name : col.name;
            _mats.Clear();
            return name;
        }

        private static bool InCanal(Vector3 p)
        {
            return p.y < -3f && p.y > -7.5f && Mathf.Abs(p.z - CityLayout.CanalZ) < CityLayout.CanalHalfWidth;
        }

        // ------------------------------------------------------------------ leaving a mark

        /// <summary>
        /// A shot struck the world. Returns true when it is dealt with here (then the old dark dot is not drawn), false while
        /// the look library is off.
        /// </summary>
        public static bool OnImpact(Vector3 point, Vector3 normal, ImpactSurface surface, Transform on)
        {
            if (!LookMats.On) return false;
            LookGunFx fx = LookGunFx.Get();
            if (fx == null) return false;
            try { Leave(fx, point, normal, surface, on); }
            catch (System.Exception e) { LookGunFx.Failed("a mark", e); }
            return true;
        }

        private static void Leave(LookGunFx fx, Vector3 point, Vector3 normal, ImpactSurface surface, Transform on)
        {
            if (on == null || on.gameObject.layer != Layers.World || on.GetComponentInParent<Rigidbody>() != null) return;
            if (surface == ImpactSurface.Concrete && Hillside(point, normal, on)) surface = ImpactSurface.Dirt;
            GunMark m = LookGunRules.MarkOf(surface, InCanal(point), CityLayout.IsSnowGround(point.x, point.z), CityLayout.DistrictAt(point) == District.QuartzBadlands);
            if (m == GunMark.None) return;
            fx.Marks.Place(m, point, normal, LookGunRules.MarkSize(m, Random.value));
            Extra(m, point, normal);
        }

        /// <summary>What the shared impact burst does not throw up yet: splashes, snow, sand, splinters, glass and crystal bits.</summary>
        private static void Extra(GunMark m, Vector3 p, Vector3 n)
        {
            if (Game.Fx == null || LookGunFx.Reduced || (Game.Cam != null && (Game.Cam.transform.position - p).sqrMagnitude > 2500f)) return;
            switch (m)
            {
                case GunMark.Water: Game.Fx.Splash(p, 0.45f); break;
                case GunMark.Snow: Game.Fx.SnowBurst(p, 0.35f, 5); break;
                case GunMark.Sand: Game.Fx.SandBurst(p, 0.35f, 5); break;
                case GunMark.Wood: Game.Fx.GunBits(p + n * 0.03f, n * 2.4f + Vector3.up * 1.1f, new Color(0.78f, 0.58f, 0.36f), 5, 0.05f); break;
                case GunMark.Stone: Game.Fx.GunBits(p + n * 0.03f, n * 2.6f + Vector3.up * 1.3f, new Color(0.66f, 0.63f, 0.58f), 4, 0.045f); break;
                case GunMark.Glass: Game.Fx.GlassBurst(p + n * 0.05f, new Color(0.82f, 0.92f, 1f), 5); break;
                case GunMark.Crystal: Game.Fx.CrystalBurst(p + n * 0.05f, new Color(0.72f, 0.9f, 1f), 5, 0.25f); break;
            }
        }

        /// <summary>Soot under a blast at a known spot. False while the look library is off.</summary>
        public static bool Blast(Vector3 point, Vector3 normal, float radius)
        {
            if (!LookMats.On) return false;
            LookGunFx fx = LookGunFx.Get();
            if (fx == null) return false;
            fx.Marks.Place(GunMark.Scorch, point, normal, Mathf.Clamp(radius * 1.05f, 0.5f, 5f));
            return true;
        }

        /// <summary>Soot on the ground below a blast in the air or on a body, when the ground is close enough.</summary>
        public static void BlastBelow(Vector3 center, float radius)
        {
            RaycastHit hit;
            if (!LookMats.On || !Physics.Raycast(center + Vector3.up * 0.3f, Vector3.down, out hit, Mathf.Max(0.8f, radius * 0.8f), Layers.WorldMask, QueryTriggerInteraction.Ignore)) return;
            if (InCanal(hit.point) || hit.collider.attachedRigidbody != null) return;
            Blast(hit.point, hit.normal, Mathf.Min(radius, 2.4f));
        }

        /// <summary>Puts all ten marks side by side on the wall (or the ground) the camera looks at, for a picture.</summary>
        public static void DebugRow()
        {
            LookGunFx fx = LookGunFx.Get();
            if (fx == null || Game.Cam == null) return;
            Transform cam = Game.Cam.transform;
            RaycastHit hit;
            if (!Physics.Raycast(cam.position + cam.forward * 1.5f, cam.forward, out hit, 30f, Layers.WorldMask, QueryTriggerInteraction.Ignore)
                && !Physics.Raycast(cam.position + cam.forward * 4f, Vector3.down, out hit, 30f, Layers.WorldMask, QueryTriggerInteraction.Ignore)) return;
            Vector3 right = Vector3.ProjectOnPlane(cam.right, hit.normal).normalized, up = Vector3.Cross(hit.normal, right).normalized;
            if (Vector3.Dot(up, hit.normal.y > 0.7f ? cam.forward : Vector3.up) < 0f) up = -up;
            for (int i = 0; i < 10; i++)
            {
                GunMark m = (GunMark)(i + 1);
                Vector3 at = hit.point + right * ((i % 5 - 2) * 0.62f) + up * (i < 5 ? 0.32f : -0.32f);
                fx.Marks.Place(m, at, hit.normal, m == GunMark.Scorch || m == GunMark.Water ? 0.55f : LookGunRules.MarkSize(m, 1f));
            }
        }
    }

    /// <summary>The fixed pool of marks and of the hot rims around fresh metal marks. Marks fade out at the end of their life.</summary>
    public sealed class LookMarkPool
    {
        private struct Mark
        {
            public GameObject Go;
            public Transform T;
            public MeshRenderer R;
            public GunMark Kind;
            public float Size;
            public float Age;
            public float Shown;
            public bool Live;
        }

        private readonly Mark[] _marks = new Mark[LookGunRules.MarkPool];
        private readonly Mark[] _rims = new Mark[LookGunRules.RimPool];
        private readonly Material[] _mats = new Material[11];
        private readonly MaterialPropertyBlock _block = new MaterialPropertyBlock();
        private readonly int _base, _color, _tintId;
        private int _next, _nextRim;

        private const float RimLife = 1.3f;
        private static readonly Color Hot = new Color(1f, 0.46f, 0.12f);

        /// <summary>Marks on surfaces right now.</summary>
        public int Live { get; private set; }

        /// <summary>Builds the pool, the pictures and their materials.</summary>
        public LookMarkPool(Transform parent)
        {
            _base = Shader.PropertyToID("_BaseColor");
            _color = Shader.PropertyToID("_Color");
            _tintId = Shader.PropertyToID("_TintColor");
            for (int i = 1; i < _mats.Length; i++) _mats[i] = MaterialOf((GunMark)i);
            for (int i = 0; i < _marks.Length; i++) _marks[i] = Make(parent, "Mark " + i, _mats[1], i, true);
            Material rim = LookGunFx.Glow(Hot, 2, Tex.LookGunRim());
            for (int i = 0; i < _rims.Length; i++) _rims[i] = Make(parent, "Hot Rim " + i, rim, LookGunRules.MarkPool + i, false);
        }

        private static Material MaterialOf(GunMark m)
        {
            float smooth = m == GunMark.Metal ? 0.62f : (m == GunMark.Glass || m == GunMark.Crystal ? 0.85f : (m == GunMark.Water ? 0.9f : 0.12f));
            Material mat = Mats.Textured("Look Gun Mark " + m, Tex.LookGunMark(m), Color.white, smooth, m == GunMark.Metal ? 0.55f : 0f, Tex.LookGunRelief(m), 1f);
            Mats.MakeTransparent(mat, true);
            return mat;
        }

        private static Mark Make(Transform parent, string name, Material mat, int order, bool lit)
        {
            GameObject go = Shapes.MeshObject(name, Shapes.QuadMesh, new[] { mat }, parent, false);
            MeshRenderer r = go.GetComponent<MeshRenderer>();
            r.receiveShadows = lit;
            // A fixed drawing order, so overlapping marks never swap places.
            r.sortingOrder = order;
            go.SetActive(false);
            return new Mark { Go = go, T = go.transform, R = r };
        }

        /// <summary>Leaves one mark; the oldest gives way when the pool is full.</summary>
        public void Place(GunMark kind, Vector3 point, Vector3 normal, float size)
        {
            if (kind == GunMark.None) return;
            Vector3 n = normal.sqrMagnitude > 0.0001f ? normal.normalized : Vector3.up;
            int i = _next;
            _next = (_next + 1) % _marks.Length;
            Set(ref _marks[i], kind, point + n * LookGunRules.MarkLift(i), n, size);
            if (_marks[i].R != null) _marks[i].R.sharedMaterial = _mats[(int)kind];
            if (kind != GunMark.Metal) return;
            int k = _nextRim;
            _nextRim = (_nextRim + 1) % _rims.Length;
            Set(ref _rims[k], kind, point + n * (LookGunRules.MarkLift(i) + 0.002f), n, size * 1.15f);
        }

        private void Set(ref Mark m, GunMark kind, Vector3 at, Vector3 n, float size)
        {
            if (m.Go == null) return;
            m.Kind = kind;
            m.Size = size;
            m.Age = 0f;
            m.Shown = 1f;
            m.Live = true;
            m.T.SetPositionAndRotation(at, Quaternion.LookRotation(-n) * Quaternion.Euler(0f, 0f, kind == GunMark.Wood ? Random.Range(-14f, 14f) : Random.Range(0f, 360f)));
            m.T.localScale = new Vector3(size, size, 1f);
            m.R.SetPropertyBlock(null);
            m.Go.SetActive(true);
        }

        /// <summary>Ages every mark; only fading ones cost anything.</summary>
        public void Tick(float dt)
        {
            Live = 0;
            for (int i = 0; i < _marks.Length; i++)
            {
                if (!_marks[i].Live) continue;
                if (_marks[i].Go == null)
                {
                    _marks[i].Live = false;
                    continue;
                }
                _marks[i].Age += dt;
                float a = LookGunRules.MarkAlpha(_marks[i].Kind, _marks[i].Age);
                if (a <= 0f)
                {
                    _marks[i].Live = false;
                    _marks[i].Go.SetActive(false);
                    continue;
                }
                Live++;
                if (_marks[i].Kind == GunMark.Water)
                {
                    float s = _marks[i].Size * Mathf.Lerp(0.18f, 1f, LookGunRules.EaseOut(_marks[i].Age / LookGunRules.WaterLife));
                    _marks[i].T.localScale = new Vector3(s, s, 1f);
                }
                if (Mathf.Abs(a - _marks[i].Shown) < 0.02f) continue;
                _marks[i].Shown = a;
                Paint(_marks[i].R, new Color(1f, 1f, 1f, a));
            }
            for (int i = 0; i < _rims.Length; i++)
            {
                if (!_rims[i].Live) continue;
                if (_rims[i].Go == null)
                {
                    _rims[i].Live = false;
                    continue;
                }
                _rims[i].Age += dt;
                float left = 1f - _rims[i].Age / RimLife;
                if (left <= 0f)
                {
                    _rims[i].Live = false;
                    _rims[i].Go.SetActive(false);
                    continue;
                }
                float k = left * left;
                Paint(_rims[i].R, new Color(Hot.r * k * 1.6f, Hot.g * k * k * 1.6f, Hot.b * k * k, 1f));
            }
        }

        private void Paint(MeshRenderer r, Color c)
        {
            if (r == null) return;
            _block.SetColor(_base, c);
            _block.SetColor(_color, c);
            _block.SetColor(_tintId, c);
            r.SetPropertyBlock(_block);
        }
    }
}
