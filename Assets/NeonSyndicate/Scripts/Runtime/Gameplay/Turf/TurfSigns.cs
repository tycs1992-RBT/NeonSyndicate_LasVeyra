using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace NeonSyndicate
{
    /// <summary>
    /// Whose street this is, seen from the walk: a few cloth banners on the lamp posts near the player in the owner's
    /// colour, with his glowing sign on both sides. At most eight, moved to the nearest posts, twice a second. Only with the
    /// Look Revamp on. The player's own streets carry a cyan crystal.
    /// </summary>
    public sealed class TurfSigns
    {
        private const int Most = 8;
        private const float Near = 9f, Far = 88f, Apart = 27f, Every = 0.5f, Hang = 5.1f;

        private sealed class Sign
        {
            public GameObject Root;
            public MeshRenderer Cloth, Bar;
            public MeshFilter Sigil;
            public MeshRenderer SigilSkin;
            public int Spot = -1, Owner = -2;
        }

        private struct Post
        {
            public Vector3 At;
            public float Yaw;
        }

        private static readonly KeepSigil[] Sigils = { KeepSigil.Flame, KeepSigil.Crown, KeepSigil.Lotus, KeepSigil.Anchor, KeepSigil.Bolt, KeepSigil.Tide, KeepSigil.Scales, KeepSigil.Mask };

        private readonly GameObject _root;
        private readonly List<Sign> _signs = new List<Sign>();
        private readonly List<Post> _posts = new List<Post>();
        private float[] _askAgain;
        private readonly List<int> _wanted = new List<int>();
        private readonly Dictionary<int, Material> _cloth = new Dictionary<int, Material>();
        private readonly Dictionary<int, Mesh> _sigils = new Dictionary<int, Mesh>();
        private readonly List<Object> _own = new List<Object>();
        private Mesh _clothMesh, _barMesh;
        private Material _barSkin;
        private float _next;

        /// <summary>A pool under the turf system.</summary>
        public TurfSigns(Transform parent)
        {
            _root = new GameObject("Turf banners");
            _root.transform.SetParent(parent, false);
        }

        /// <summary>Moves the banners. Null means no street here: they go away.</summary>
        public void Tick(TurfBook book, float dt)
        {
            _next -= dt;
            if (_next > 0f) return;
            _next = Every;
            if (book == null || !Ready())
            {
                Clear();
                return;
            }
            Pick(book);
            for (int i = 0; i < _signs.Count; i++) if (_signs[i].Spot >= 0 && !_wanted.Contains(_signs[i].Spot)) Put(_signs[i], -1, -2);
            for (int k = 0; k < _wanted.Count; k++)
            {
                int spot = _wanted[k], owner = book.Owner(TurfMap.LandAt(_posts[spot].At));
                Sign s = Find(spot) ?? Free();
                if (s != null && (s.Spot != spot || s.Owner != owner)) Put(s, spot, owner);
            }
        }

        /// <summary>All banners away (new game, load, underground).</summary>
        public void Clear()
        {
            for (int i = 0; i < _signs.Count; i++) if (_signs[i].Spot >= 0) Put(_signs[i], -1, -2);
        }

        /// <summary>Gives back the meshes and materials made here.</summary>
        public void Dispose()
        {
            for (int i = 0; i < _own.Count; i++) if (_own[i] != null) Object.Destroy(_own[i]);
            _own.Clear();
            if (_root != null) Object.Destroy(_root);
        }

        // ================================================================== where

        private bool Ready()
        {
            if (_clothMesh != null) return true;
            CityLayout city = Game.Layout;
            if (city == null) return false;
            for (int i = 0; i < city.Props.Count; i++)
            {
                PropSpot p = city.Props[i];
                if (p.Kind != PropKind.StreetLamp || TurfMap.LandAt(p.Pos) < 0) continue;
                _posts.Add(new Post { At = city.Stand(p.Pos), Yaw = p.Yaw });
            }
            _askAgain = new float[_posts.Count];
            BuildMeshes();
            return true;
        }

        /// <summary>The nearest posts of somebody's land, not two beside each other. Those that already carry a banner win ties, so nothing hops.</summary>
        private void Pick(TurfBook book)
        {
            _wanted.Clear();
            Vector3 p = Game.PlayerPosition;
            for (int tries = 0; tries < 30 && _wanted.Count < Most; tries++)
            {
                int best = -1;
                float near = Far;
                for (int i = 0; i < _posts.Count; i++)
                {
                    Vector3 at = _posts[i].At;
                    float dx = at.x - p.x, dz = at.z - p.z;
                    if (dx > Far || dx < -Far || dz > Far || dz < -Far || at.y - p.y > 14f || p.y - at.y > 40f) continue;
                    bool hangs = Find(i) != null;
                    float d = Mathf.Sqrt(dx * dx + dz * dz);
                    if (!hangs && (d < Near || _askAgain[i] > Time.time)) continue;
                    if (hangs) d -= 7f;
                    if (d >= near || _wanted.Contains(i) || book.Owner(TurfMap.LandAt(at)) == TurfRules.Nobody || Crowded(at)) continue;
                    near = d;
                    best = i;
                }
                if (best < 0) return;
                if (Find(best) == null && !Fits(_posts[best])) _askAgain[best] = Time.time + 12f;
                else _wanted.Add(best);
            }
        }

        /// <summary>True when the lamp post really stands there (its thin body is solid) and no wall is where the cloth would hang.</summary>
        private static bool Fits(Post post)
        {
            Vector3 cloth = post.At - MathUtil.DirFromYaw(post.Yaw) * 0.75f + Vector3.up * (Hang - 1f);
            return Physics.CheckSphere(post.At + Vector3.up * 3.6f, 0.3f, Layers.WorldMask, QueryTriggerInteraction.Ignore) &&
                   !Physics.CheckSphere(cloth, 0.42f, Layers.WorldMask, QueryTriggerInteraction.Ignore);
        }

        private bool Crowded(Vector3 at)
        {
            for (int k = 0; k < _wanted.Count; k++) if (MathUtil.FlatSqrDistance(_posts[_wanted[k]].At, at) < Apart * Apart) return true;
            return false;
        }

        private Sign Find(int spot)
        {
            for (int i = 0; i < _signs.Count; i++) if (_signs[i].Spot == spot) return _signs[i];
            return null;
        }

        private Sign Free()
        {
            for (int i = 0; i < _signs.Count; i++) if (_signs[i].Spot < 0) return _signs[i];
            return _signs.Count < Most ? Make() : null;
        }

        // ================================================================== what

        private void Put(Sign s, int spot, int owner)
        {
            s.Spot = spot;
            s.Owner = owner;
            bool on = spot >= 0;
            if (s.Root.activeSelf != on) s.Root.SetActive(on);
            if (!on) return;
            Post post = _posts[spot];
            s.Root.transform.SetPositionAndRotation(post.At, Quaternion.Euler(0f, post.Yaw + 90f, 0f));
            s.Cloth.sharedMaterial = Cloth(owner);
            s.Sigil.sharedMesh = SigilMesh(owner);
            s.SigilSkin.sharedMaterial = Mats.Emissive(Color.Lerp(TurfSystem.ColorOf(owner), Color.white, 0.25f), 1.6f);
        }

        /// <summary>A banner beside a post: an arm over the sidewalk and a cloth under it that faces along the street, so who walks or drives there reads it.</summary>
        private Sign Make()
        {
            Sign s = new Sign { Root = new GameObject("Turf banner") };
            s.Root.transform.SetParent(_root.transform, false);
            s.Bar = Part(s.Root.transform, "Arm", _barMesh, _barSkin, Vector3.zero, Vector3.one);
            s.Cloth = Part(s.Root.transform, "Cloth", _clothMesh, null, Vector3.zero, Vector3.one);
            MeshRenderer sigil = Part(s.Root.transform, "Sign", null, null, new Vector3(0.62f, Hang - 0.85f, 0f), new Vector3(0.36f, 0.36f, 0.6f));
            s.SigilSkin = sigil;
            s.Sigil = sigil.GetComponent<MeshFilter>();
            s.Root.SetActive(false);
            _signs.Add(s);
            return s;
        }

        private static MeshRenderer Part(Transform parent, string name, Mesh mesh, Material skin, Vector3 at, Vector3 size)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = at;
            go.transform.localScale = size;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            MeshRenderer r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = skin;
            r.shadowCastingMode = ShadowCastingMode.Off;
            return r;
        }

        /// <summary>The arm reaches 1.2 m from the post, the cloth hangs under it (3 to 5 m above the ground) and ends in a point.</summary>
        private void BuildMeshes()
        {
            MeshBuilder bar = new MeshBuilder(1);
            bar.Box(0, new Vector3(0.6f, Hang, 0f), new Vector3(1.3f, 0.07f, 0.07f), UVMode.World);
            bar.Box(0, new Vector3(1.24f, Hang, 0f), new Vector3(0.12f, 0.12f, 0.12f), UVMode.World);
            _barMesh = Own(bar.ToMesh("Turf banner arm"));
            MeshBuilder c = new MeshBuilder(1);
            const float x0 = 0.2f, x1 = 1.04f, bottom = Hang - 1.62f, tip = Hang - 1.98f;
            const int folds = 6;
            for (int side = -1; side <= 1; side += 2)
                for (int i = 0; i < folds; i++)
                {
                    float a = i / (float)folds, b = (i + 1) / (float)folds;
                    float xa = Mathf.Lerp(x0, x1, a), xb = Mathf.Lerp(x0, x1, b);
                    // Soft folds: the cloth swings a little out of its plane.
                    float za = 0.035f * Mathf.Sin(a * 9f) + side * 0.008f, zb = 0.035f * Mathf.Sin(b * 9f) + side * 0.008f;
                    float ya = Mathf.Lerp(tip, bottom, Mathf.Abs(a * 2f - 1f)), yb = Mathf.Lerp(tip, bottom, Mathf.Abs(b * 2f - 1f));
                    Vector3 n = new Vector3(-(zb - za) / (xb - xa) * side, 0f, side).normalized;
                    Vector3 ta = new Vector3(xa, Hang, za), tb = new Vector3(xb, Hang, zb), da = new Vector3(xa, ya, za), db = new Vector3(xb, yb, zb);
                    if (side < 0) c.Quad(0, da, ta, tb, db, n, new Vector2(a, 0f), new Vector2(a, 2f), new Vector2(b, 2f), new Vector2(b, 0f));
                    else c.Quad(0, db, tb, ta, da, n, new Vector2(b, 0f), new Vector2(b, 2f), new Vector2(a, 2f), new Vector2(a, 0f));
                }
            _clothMesh = Own(c.ToMesh("Turf banner cloth"));
            _barSkin = LookMats.BankTo("c_trim", new Color(0.25f, 0.22f, 0.2f));
            if (_barSkin != null) Own(_barSkin);
            else _barSkin = Mats.Solid(new Color(0.2f, 0.18f, 0.17f), 0.4f);
        }

        private T Own<T>(T made) where T : Object
        {
            _own.Add(made);
            return made;
        }

        private Material Cloth(int owner)
        {
            Material m;
            if (_cloth.TryGetValue(owner, out m) && m != null) return m;
            Color c = TurfSystem.ColorOf(owner);
            // Dyed linen, not a lamp: darker and a little duller than the map colour.
            float grey = c.r * 0.3f + c.g * 0.6f + c.b * 0.1f;
            c = Color.Lerp(c, new Color(grey, grey, grey), 0.25f) * 0.5f;
            m = LookMats.BankTo("c_cloth", new Color(c.r, c.g, c.b, 1f));
            if (m != null) Own(m);
            else m = Mats.Solid(new Color(c.r, c.g, c.b, 1f), 0.1f);
            _cloth[owner] = m;
            return m;
        }

        private Mesh SigilMesh(int owner)
        {
            Mesh mesh;
            if (_sigils.TryGetValue(owner, out mesh) && mesh != null) return mesh;
            MeshBuilder m = new MeshBuilder(1);
            if (owner >= 0 && owner < Sigils.Length) KeepGeometry.BuildSigil(m, Sigils[owner]);
            else Crystal(m);
            mesh = Own(m.ToMesh("Turf sign " + owner));
            _sigils[owner] = mesh;
            return mesh;
        }

        /// <summary>Malik's sign: one tall crystal with two small ones beside it.</summary>
        private static void Crystal(MeshBuilder m)
        {
            Shard(m, 0f, 0.95f, -0.85f, 0.3f);
            Shard(m, -0.55f, 0.25f, -0.75f, 0.17f);
            Shard(m, 0.55f, 0.4f, -0.75f, 0.17f);
        }

        private static void Shard(MeshBuilder m, float x, float top, float foot, float half)
        {
            const float deep = 0.12f;
            float shoulder = Mathf.Lerp(foot, top, 0.68f);
            Vector3 t = new Vector3(x, top, 0f), l = new Vector3(x - half, shoulder, 0f), r = new Vector3(x + half, shoulder, 0f), f = new Vector3(x, foot, 0f);
            for (int side = -1; side <= 1; side += 2)
            {
                Vector3 ridge = new Vector3(x + half * 0.15f, shoulder, deep * side);
                Face(m, l, t, ridge, side);
                Face(m, t, r, ridge, side);
                Face(m, r, f, ridge, side);
                Face(m, f, l, ridge, side);
            }
        }

        private static void Face(MeshBuilder m, Vector3 a, Vector3 b, Vector3 c, int side)
        {
            Vector3 n = Vector3.Cross(b - a, c - a).normalized;
            if (n.z * side < 0f)
            {
                Vector3 swap = b;
                b = c;
                c = swap;
                n = -n;
            }
            m.Triangle(0, a, b, c, n, Vector2.zero, Vector2.up, Vector2.right);
        }
    }
}
