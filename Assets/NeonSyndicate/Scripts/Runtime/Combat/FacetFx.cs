using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// What stays in the world while a facet works: shards and moons that circle, a hanging sun, a dome, a dark door, rings on
    /// the ground, ropes of lightning and the Roc itself. The code of the facets moves these pieces every frame; PowerFx keeps
    /// making everything that is only seen for a moment. Fixed pools, no colliders, nothing here deals damage.
    /// </summary>
    public sealed class FacetFx : MonoBehaviour
    {
        /// <summary>What a piece looks like. Glow is only the soft light around it.</summary>
        public enum Look { Glow, Dark, Splinter, Sun, Dome }

        /// <summary>One body with its light.</summary>
        public sealed class Piece
        {
            internal bool Live, Solid;
            internal Transform Body, Halo;
            internal MeshFilter Filter;
            internal MeshRenderer Skin, HaloSkin;
        }

        /// <summary>A ring on the ground with a faint light inside it.</summary>
        public sealed class Ring
        {
            internal bool Live;
            internal LineRenderer Edge;
            internal Transform Floor;
            internal MeshRenderer FloorSkin;
            internal readonly Vector3[] Points = new Vector3[RingPoints];
        }

        /// <summary>A rope of light through a row of points; a wild one shakes like lightning.</summary>
        public sealed class Rope
        {
            internal bool Live;
            internal LineRenderer View;
            internal float Wild, ShakeIn;
            internal int Count;
            internal readonly Vector3[] Rest = new Vector3[RopePoints], Shaken = new Vector3[RopePoints];
        }

        private const int Pieces = 28, Rings = 6, Ropes = 6, RingPoints = 40, RopePoints = 24;

        private readonly Piece[] _pieces = new Piece[Pieces];
        private readonly Ring[] _rings = new Ring[Rings];
        private readonly Rope[] _ropes = new Rope[Ropes];
        private PowerFx _fx;
        private Transform _bird, _wingL, _wingR, _birdHalo;
        private Mesh _birdMesh, _wingMeshL, _wingMeshR;
        private float _flap;

        /// <summary>Makes the pools under the powers. They use the materials of the usual power effects.</summary>
        public static FacetFx Create(Transform parent, PowerFx fx)
        {
            GameObject go = new GameObject("Facet effects");
            go.transform.SetParent(parent, false);
            FacetFx f = go.AddComponent<FacetFx>();
            f._fx = fx;
            for (int i = 0; i < Pieces; i++) f._pieces[i] = f.MakePiece();
            for (int i = 0; i < Rings; i++) f._rings[i] = f.MakeRing();
            for (int i = 0; i < Ropes; i++) f._ropes[i] = new Rope { View = f.Wire("Facet rope", 2, false) };
            return f;
        }

        private void OnDestroy()
        {
            if (_birdMesh != null) Destroy(_birdMesh);
            if (_wingMeshL != null) Destroy(_wingMeshL);
            if (_wingMeshR != null) Destroy(_wingMeshR);
        }

        private MeshRenderer Quiet(GameObject go)
        {
            MeshRenderer r = go.GetComponent<MeshRenderer>();
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            return r;
        }

        private Piece MakePiece()
        {
            GameObject body = Shapes.MeshObject("Facet piece", Shapes.SphereMesh, new Material[1], transform, false);
            GameObject halo = Shapes.MeshObject("Facet light", Shapes.QuadMesh, new Material[1], transform, false);
            Piece p = new Piece { Body = body.transform, Filter = body.GetComponent<MeshFilter>(), Skin = Quiet(body), Halo = halo.transform, HaloSkin = Quiet(halo) };
            body.SetActive(false);
            halo.SetActive(false);
            return p;
        }

        private Ring MakeRing()
        {
            GameObject floor = Shapes.MeshObject("Facet floor", Shapes.QuadMesh, new Material[1], transform, false);
            Ring r = new Ring { Edge = Wire("Facet ring", RingPoints, true), Floor = floor.transform, FloorSkin = Quiet(floor) };
            floor.SetActive(false);
            return r;
        }

        private LineRenderer Wire(string name, int points, bool loop)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(transform, false);
            LineRenderer lr = go.AddComponent<LineRenderer>();
            lr.useWorldSpace = true;
            lr.positionCount = points;
            lr.loop = loop;
            lr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            lr.receiveShadows = false;
            lr.enabled = false;
            return lr;
        }

        // ================================================================== pieces

        /// <summary>Takes a piece out of the pool, or null when all are in use.</summary>
        public Piece Take(Look look, WarFamily f)
        {
            for (int i = 0; i < Pieces; i++)
            {
                Piece p = _pieces[i];
                if (p.Live) continue;
                p.Live = true;
                p.Solid = look != Look.Glow;
                if (p.Solid)
                {
                    p.Filter.sharedMesh = look == Look.Splinter ? _fx.Needle : Shapes.SphereMesh;
                    p.Skin.sharedMaterial = Surface(look, f);
                }
                p.HaloSkin.sharedMaterial = _fx.Soft(f);
                return p;
            }
            return null;
        }

        private Material Surface(Look look, WarFamily f)
        {
            Color c = PowerFx.LightOf(f);
            switch (look)
            {
                case Look.Dark: return _fx.Dark;
                case Look.Sun: return Mats.Emissive(new Color(1f, 0.62f, 0.22f), 3f);
                case Look.Dome: return Mats.Marker(new Color(c.r, c.g, c.b, 0.16f));
                default: return _fx.Shine(f);
            }
        }

        /// <summary>Puts a piece somewhere: its size along each axis and the size of the light around it (0 for none).</summary>
        public void Put(Piece p, Vector3 at, Quaternion turn, Vector3 size, float halo)
        {
            if (p == null || !p.Live) return;
            if (p.Solid)
            {
                p.Body.SetPositionAndRotation(at, turn);
                p.Body.localScale = size;
                if (!p.Body.gameObject.activeSelf) p.Body.gameObject.SetActive(true);
            }
            bool lit = halo > 0.01f;
            if (p.Halo.gameObject.activeSelf != lit) p.Halo.gameObject.SetActive(lit);
            if (!lit) return;
            p.Halo.position = at;
            p.Halo.localScale = Vector3.one * halo;
            if (Game.Cam != null) p.Halo.rotation = Game.Cam.transform.rotation;
        }

        /// <summary>Gives a piece back.</summary>
        public void Drop(ref Piece p)
        {
            if (p == null) return;
            p.Live = false;
            p.Body.gameObject.SetActive(false);
            p.Halo.gameObject.SetActive(false);
            p = null;
        }

        // ================================================================== rings on the ground

        /// <summary>A ring that hugs the ground around a point and stays until it is given back. Null when all are in use.</summary>
        public Ring Ground(WarFamily f, Vector3 centre, float radius, float width)
        {
            Ring r = Begin(f, width);
            if (r == null) return null;
            for (int k = 0; k < RingPoints; k++)
            {
                float a = k * Mathf.PI * 2f / RingPoints;
                Vector3 p = centre + new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a)) * radius;
                RaycastHit hit;
                if (Physics.Raycast(p + Vector3.up * 2.5f, Vector3.down, out hit, 6f, Layers.WorldMask, QueryTriggerInteraction.Ignore)) p.y = hit.point.y;
                r.Points[k] = p + Vector3.up * 0.06f;
            }
            r.Edge.SetPositions(r.Points);
            Light(r, centre, radius);
            return r;
        }

        /// <summary>A level ring that the caller widens frame by frame (Spread).</summary>
        public Ring Wave(WarFamily f, float width)
        {
            return Begin(f, width);
        }

        /// <summary>Gives a wave its place and size for this frame.</summary>
        public void Spread(Ring r, Vector3 centre, float radius)
        {
            if (r == null || !r.Live) return;
            for (int k = 0; k < RingPoints; k++)
            {
                float a = k * Mathf.PI * 2f / RingPoints;
                r.Points[k] = centre + new Vector3(Mathf.Sin(a) * radius, 0.12f * Mathf.Sin(a * 5f), Mathf.Cos(a) * radius);
            }
            r.Edge.SetPositions(r.Points);
            Light(r, centre, radius);
        }

        private Ring Begin(WarFamily f, float width)
        {
            for (int i = 0; i < Rings; i++)
            {
                Ring r = _rings[i];
                if (r.Live) continue;
                r.Live = true;
                r.Edge.sharedMaterial = _fx.Beam(f);
                r.Edge.widthMultiplier = width;
                r.Edge.enabled = true;
                Color c = PowerFx.LightOf(f);
                r.FloorSkin.sharedMaterial = Mats.Glow(new Color(c.r, c.g, c.b, PowerFx.Calm ? 0.12f : 0.24f));
                r.Floor.gameObject.SetActive(true);
                return r;
            }
            return null;
        }

        private static void Light(Ring r, Vector3 centre, float radius)
        {
            r.Floor.SetPositionAndRotation(centre + Vector3.up * 0.09f, Quaternion.Euler(90f, 0f, 0f));
            r.Floor.localScale = new Vector3(radius * 2.3f, radius * 2.3f, 1f);
        }

        /// <summary>Gives a ring back.</summary>
        public void Drop(ref Ring r)
        {
            if (r == null) return;
            r.Live = false;
            r.Edge.enabled = false;
            r.Floor.gameObject.SetActive(false);
            r = null;
        }

        // ================================================================== ropes

        /// <summary>Takes a rope. Wild is how far it shakes from side to side (0 for a calm line). Null when all are in use.</summary>
        public Rope Take(WarFamily f, float width, float wild)
        {
            for (int i = 0; i < Ropes; i++)
            {
                Rope r = _ropes[i];
                if (r.Live) continue;
                r.Live = true;
                r.Count = 0;
                r.Wild = wild;
                r.ShakeIn = 0f;
                r.View.sharedMaterial = _fx.Beam(f);
                r.View.widthMultiplier = width;
                return r;
            }
            return null;
        }

        /// <summary>Lays a rope through points (at most 24 are used), a little above them.</summary>
        public void Lay(Rope r, IList<Vector3> points, int count, float lift)
        {
            if (r == null || !r.Live || points == null) return;
            count = Mathf.Min(count, RopePoints);
            for (int i = 0; i < count; i++) r.Rest[i] = r.Shaken[i] = points[i] + Vector3.up * lift;
            Show(r, count);
        }

        /// <summary>Lays a rope between two points.</summary>
        public void Lay(Rope r, Vector3 a, Vector3 b)
        {
            if (r == null || !r.Live) return;
            r.Rest[0] = r.Shaken[0] = a;
            r.Rest[1] = r.Shaken[1] = b;
            Show(r, 2);
        }

        private static void Show(Rope r, int count)
        {
            bool other = count != r.Count;
            if (other) r.View.positionCount = count;
            r.Count = count;
            r.View.enabled = count > 1;
            // A wild one is set again with every shake; new points must not wait for that.
            if (count > 1 && (other || r.Wild <= 0f)) r.View.SetPositions(r.Rest);
        }

        /// <summary>Gives a rope back.</summary>
        public void Drop(ref Rope r)
        {
            if (r == null) return;
            r.Live = false;
            r.View.enabled = false;
            r = null;
        }

        private void LateUpdate()
        {
            for (int i = 0; i < Ropes; i++)
            {
                Rope r = _ropes[i];
                if (!r.Live || r.Wild <= 0f || r.Count < 2) continue;
                r.ShakeIn -= Time.deltaTime;
                if (r.ShakeIn > 0f) continue;
                r.ShakeIn = PowerFx.Calm ? 0.12f : 0.05f;
                for (int k = 0; k < r.Count; k++) r.Shaken[k] = r.Rest[k] + Random.insideUnitSphere * (k == 0 || k == r.Count - 1 ? r.Wild * 0.3f : r.Wild);
                r.View.SetPositions(r.Shaken);
            }
        }

        // ================================================================== the Roc

        /// <summary>Shows the Roc in the air, flying a way. Hurry makes its wings beat faster; 0 folds them for a dive.</summary>
        public void Fly(Vector3 at, Vector3 way, float hurry, float size)
        {
            if (_bird == null) MakeBird();
            if (!_bird.gameObject.activeSelf) _bird.gameObject.SetActive(true);
            _flap += Time.deltaTime * (4f + 7f * hurry);
            float up = hurry <= 0f ? 38f : Mathf.Sin(_flap) * 30f + 8f;
            _wingR.localRotation = Quaternion.Euler(0f, hurry <= 0f ? 38f : 0f, up);
            _wingL.localRotation = Quaternion.Euler(0f, hurry <= 0f ? -38f : 0f, -up);
            _bird.position = at;
            _bird.localScale = Vector3.one * size;
            if (way.sqrMagnitude > 0.0001f) _bird.rotation = Quaternion.Slerp(_bird.rotation, Quaternion.LookRotation(way.normalized), 1f - Mathf.Exp(-14f * Time.deltaTime));
            if (Game.Cam != null) _birdHalo.rotation = Game.Cam.transform.rotation;
        }

        /// <summary>The Roc is gone.</summary>
        public void HideBird()
        {
            if (_bird != null && _bird.gameObject.activeSelf) _bird.gameObject.SetActive(false);
        }

        /// <summary>
        /// The Roc is made of crystals: a long one for the body, a short one for the head, three for the tail and six for each
        /// wing, about four and a half metres from tip to tip.
        /// </summary>
        private void MakeBird()
        {
            GameObject root = new GameObject("Roc");
            root.transform.SetParent(transform, false);
            _bird = root.transform;
            Material skin = _fx.Shine(WarFamily.Storm);
            _birdMesh = Feathers("Roc body", new[]
            {
                new Vector3(0f, 0f, -0.55f), new Vector3(0f, 0.04f, 1f), new Vector3(0.24f, 1.75f, 0f),
                new Vector3(0f, 0.02f, 0.1f), new Vector3(0f, -0.1f, -1f), new Vector3(0.2f, 1.05f, 0f),
                new Vector3(0f, 0.08f, 0.95f), new Vector3(0f, -0.25f, 1f), new Vector3(0.12f, 0.75f, 0f),
                new Vector3(0f, 0.15f, 0.95f), new Vector3(0f, 0.75f, -1f), new Vector3(0.06f, 0.6f, 0f),
                new Vector3(0f, 0f, -0.7f), new Vector3(0f, 0.05f, -1f), new Vector3(0.1f, 1.7f, 0f),
                new Vector3(0.05f, 0f, -0.7f), new Vector3(0.32f, 0.05f, -1f), new Vector3(0.09f, 1.45f, 0f),
                new Vector3(-0.05f, 0f, -0.7f), new Vector3(-0.32f, 0.05f, -1f), new Vector3(0.09f, 1.45f, 0f)
            });
            _wingMeshR = Feathers("Roc wing right", Wing(1f));
            _wingMeshL = Feathers("Roc wing left", Wing(-1f));
            Quiet(Shapes.MeshObject("Body", _birdMesh, new[] { skin }, _bird, false));
            GameObject r = Shapes.MeshObject("Wing right", _wingMeshR, new[] { skin }, _bird, false), l = Shapes.MeshObject("Wing left", _wingMeshL, new[] { skin }, _bird, false);
            Quiet(r);
            Quiet(l);
            _wingR = r.transform;
            _wingL = l.transform;
            _wingR.localPosition = new Vector3(0.16f, 0.08f, 0.25f);
            _wingL.localPosition = new Vector3(-0.16f, 0.08f, 0.25f);
            GameObject halo = Shapes.MeshObject("Roc light", Shapes.QuadMesh, new[] { _fx.Soft(WarFamily.Storm) }, _bird, false);
            Quiet(halo);
            _birdHalo = halo.transform;
            _birdHalo.localScale = Vector3.one * 3.4f;
        }

        /// <summary>The crystals of one wing: the arm and five long feathers that fan out behind it.</summary>
        private static Vector3[] Wing(float side)
        {
            Vector3[] w = new Vector3[18];
            w[0] = Vector3.zero;
            w[1] = new Vector3(side, 0.12f, 0.12f);
            w[2] = new Vector3(0.11f, 1.5f, 0f);
            for (int i = 0; i < 5; i++)
            {
                float k = i / 4f;
                w[3 + i * 3] = new Vector3(side * Mathf.Lerp(0.3f, 1.35f, k), Mathf.Lerp(0.03f, 0.14f, k), 0.05f);
                w[4 + i * 3] = new Vector3(side * Mathf.Lerp(0.25f, 1.5f, k), 0.02f, -1f);
                w[5 + i * 3] = new Vector3(0.1f, Mathf.Lerp(0.85f, 1.35f, k), 0f);
            }
            return w;
        }

        /// <summary>One mesh of crystals. Each takes three entries: where it starts, which way it points, and (thickness, length).</summary>
        private static Mesh Feathers(string name, Vector3[] parts)
        {
            List<Vector3> p = new List<Vector3>(), n = new List<Vector3>();
            List<int> t = new List<int>();
            for (int i = 0; i + 2 < parts.Length; i += 3) LookGear.Shard(p, n, t, parts[i], parts[i + 1].normalized, parts[i + 2].x, parts[i + 2].y, 0.3f);
            Mesh m = new Mesh { name = name };
            m.SetVertices(p);
            m.SetNormals(n);
            m.SetTriangles(t, 0);
            m.RecalculateBounds();
            return m;
        }
    }
}
