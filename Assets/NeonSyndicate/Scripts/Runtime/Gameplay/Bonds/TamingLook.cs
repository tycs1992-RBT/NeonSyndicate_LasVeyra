using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// What a wild animal looks like while it kneels: its crystals and a light on its chest flicker hard, a crystal heart
    /// floats out of its chest, and every beat of the feeding makes all of it calmer until it glows steadily. The crystal
    /// the player offers grows in front of his hand. Colours are values on the renderer, so nothing is rebuilt.
    /// </summary>
    public sealed class TamingLook
    {
        private static readonly int HeartId = Shader.PropertyToID("_LookHeart");
        private static readonly int StainId = Shader.PropertyToID("_LookStain");
        private const float HeartSize = 0.30f, OfferSize = 0.26f;

        private MaterialPropertyBlock _block;
        private Creature _worn;
        private GameObject _heart, _offer;
        private Mesh _heartMesh, _gemMesh;
        private Light _light;
        private WarFamily _family;
        private float _calm, _pulse, _shown, _grow;

        /// <summary>Puts the colours of its heart on a body once (one that only stands at the den). A natural heart needs none.</summary>
        public static void Paint(CompanionController body, WarFamily heart)
        {
            if (body == null || body.Rig == null || body.Rig.Renderer == null || !LookMats.On || PetHeartRules.Natural(body.Archetype) == heart) return;
            MaterialPropertyBlock block = new MaterialPropertyBlock();
            Color crystal = PetHeartRules.Crystal(heart), hide = PetHeartRules.Hide(heart);
            crystal.a = 1f;
            hide.a = PetHeartRules.HideShare(body.Archetype, heart);
            body.Rig.Renderer.GetPropertyBlock(block);
            block.SetColor(HeartId, crystal);
            block.SetColor(StainId, hide);
            body.Rig.Renderer.SetPropertyBlock(block);
        }

        /// <summary>One frame. calm runs from 0 (wild) to 1 (tame), grow is the size of the offered crystal.</summary>
        public void Tick(Creature c, WarFamily family, float calm, float grow, float dt, bool reduced)
        {
            if (c == null || c.CRig == null)
            {
                Clear();
                return;
            }
            if (c != _worn || family != _family || _heart == null)
            {
                Clear();
                _worn = c;
                _family = family;
                Build(c, family);
            }
            _calm = Mathf.MoveTowards(_calm, calm, dt * 0.8f);
            _pulse = Mathf.MoveTowards(_pulse, 0f, dt * 1.8f);
            _shown = Mathf.MoveTowards(_shown, 1f, dt * 2.5f);
            float burn = reduced ? 1f : TamingRules.Flicker(Time.time, _calm);
            Color crystal = PetHeartRules.Crystal(family);
            Wear(c, crystal, burn);
            float size = Mathf.Clamp(c.Size, 0.6f, 1.6f);
            Vector3 chest = c.ChestPosition, toEye = Vector3.up;
            Transform cam = Game.Cam != null ? Game.Cam.transform : null;
            if (cam != null) toEye = MathUtil.Flat(cam.position - chest).normalized;
            if (_heart != null)
            {
                Vector3 at = chest + toEye * (c.Radius * 0.9f + 0.12f) + Vector3.up * (0.18f + 0.02f * Mathf.Sin(Time.time * 2f));
                float beat = 1f + 0.10f * Mathf.Max(0f, Mathf.Sin(Time.time * Mathf.Lerp(9f, 3.2f, _calm))) + 0.45f * _pulse;
                _heart.transform.position = at;
                if (toEye.sqrMagnitude > 0.01f) _heart.transform.rotation = Quaternion.LookRotation(-toEye, Vector3.up);
                _heart.transform.localScale = Vector3.one * (HeartSize * size * beat * _shown);
            }
            if (_light != null)
            {
                _light.transform.position = chest + toEye * 0.6f + Vector3.up * 0.5f;
                _light.intensity = (1.1f * burn + 1.6f * _pulse) * _shown;
            }
            Offer(grow, chest, dt);
        }

        /// <summary>A beat was hit: everything flares once.</summary>
        public void Pulse(float power) { _pulse = Mathf.Max(_pulse, Mathf.Clamp01(power)); }

        /// <summary>Where the offered crystal is (for the splinters that fly over).</summary>
        public Vector3 OfferPoint { get { return _offer != null ? _offer.transform.position : (Game.Player != null ? Game.Player.ChestPosition : Vector3.zero); } }

        /// <summary>Takes everything away and gives the animal its own crystals back.</summary>
        public void Clear()
        {
            if (_worn != null && _worn.CRig != null && _worn.CRig.Renderer != null && _block != null)
            {
                Renderer r = _worn.CRig.Renderer;
                r.GetPropertyBlock(_block);
                _block.SetColor(HeartId, new Color(0f, 0f, 0f, 0f));
                r.SetPropertyBlock(_block);
            }
            _worn = null;
            if (_heart != null) Object.Destroy(_heart);
            if (_offer != null) Object.Destroy(_offer);
            if (_light != null) Object.Destroy(_light.gameObject);
            if (_heartMesh != null) Object.Destroy(_heartMesh);
            if (_gemMesh != null) Object.Destroy(_gemMesh);
            _heart = _offer = null;
            _heartMesh = _gemMesh = null;
            _light = null;
            _calm = _pulse = _shown = _grow = 0f;
        }

        private void Build(Creature c, WarFamily family)
        {
            Color crystal = PetHeartRules.Crystal(family);
            Material shine = LookMats.GearGlow(crystal, 1.5f);
            if (shine == null) shine = Mats.Glow(crystal);
            _heartMesh = Gem("Crystal heart", TamingShapes.Heart(16), 0.34f);
            _gemMesh = Gem("Offered crystal", TamingShapes.Splinter(), 0.24f);
            _heart = Shapes.MeshObject("Wild crystal heart", _heartMesh, new[] { shine }, null, false);
            _offer = Shapes.MeshObject("Offered crystal", _gemMesh, new[] { shine }, null, false);
            _offer.transform.localScale = Vector3.zero;
            _heart.transform.localScale = Vector3.zero;
            _heart.transform.position = _offer.transform.position = c.ChestPosition;
            GameObject go = new GameObject("Wild crystal light");
            _light = go.AddComponent<Light>();
            _light.type = LightType.Point;
            _light.shadows = LightShadows.None;
            _light.range = 5f;
            _light.color = crystal;
            _light.intensity = 0f;
        }

        private void Offer(float grow, Vector3 chest, float dt)
        {
            if (_offer == null) return;
            PlayerController pl = Game.Player;
            _grow = grow > 0f ? grow : Mathf.MoveTowards(_grow, 0f, dt * 6f);
            bool on = _grow > 0.01f && pl != null;
            if (_offer.activeSelf != on) _offer.SetActive(on);
            if (!on) return;
            Vector3 way = chest - pl.ChestPosition;
            Vector3 flat = MathUtil.Flat(way);
            if (flat.sqrMagnitude > 0.01f) flat.Normalize();
            _offer.transform.position = pl.ChestPosition + flat * Mathf.Min(0.75f, way.magnitude * 0.5f) - Vector3.up * 0.12f;
            _offer.transform.rotation = Quaternion.Euler(0f, Time.time * 120f, 12f);
            _offer.transform.localScale = Vector3.one * (OfferSize * Mathf.Lerp(0.25f, 1.15f, _grow));
        }

        private void Wear(Creature c, Color crystal, float burn)
        {
            Renderer r = c.CRig.Renderer;
            if (r == null || !LookMats.On) return;
            if (_block == null) _block = new MaterialPropertyBlock();
            // Read first: the rig keeps its glow and its dissolve in the same block.
            r.GetPropertyBlock(_block);
            float k = Mathf.Clamp(burn, 0.3f, 1.7f);
            _block.SetColor(HeartId, new Color(crystal.r * k, crystal.g * k, crystal.b * k, 0.9f * _shown));
            r.SetPropertyBlock(_block);
        }

        /// <summary>A cut stone from an outline: a ridge in front and behind, flat faces between them.</summary>
        private static Mesh Gem(string name, Vector2[] outline, float depth)
        {
            List<Vector3> points = new List<Vector3>();
            List<Vector3> normals = new List<Vector3>();
            TamingShapes.Cut(outline, depth, points, normals);
            int[] order = new int[points.Count];
            for (int i = 0; i < order.Length; i++) order[i] = i;
            Mesh m = new Mesh { name = name };
            m.SetVertices(points);
            m.SetNormals(normals);
            m.SetTriangles(order, 0);
            m.RecalculateBounds();
            return m;
        }
    }

    /// <summary>The outlines of the taming stones and how they are cut. Pure maths, tested offline.</summary>
    public static class TamingShapes
    {
        /// <summary>A heart, about one unit high, clockwise from the notch as seen from behind.</summary>
        public static Vector2[] Heart(int points)
        {
            int n = Mathf.Max(8, points);
            Vector2[] v = new Vector2[n];
            for (int i = 0; i < n; i++)
            {
                float t = i * Mathf.PI * 2f / n, s = Mathf.Sin(t);
                float x = 16f * s * s * s;
                float y = 13f * Mathf.Cos(t) - 5f * Mathf.Cos(2f * t) - 2f * Mathf.Cos(3f * t) - Mathf.Cos(4f * t);
                v[i] = new Vector2(x / 32f, (y + 2.5f) / 32f);
            }
            return v;
        }

        /// <summary>How much of a small square is inside the heart, 0 to 1 (the icon on the HUD). u and v run from 0 to 1.</summary>
        public static float HeartCover(float u, float v, float width)
        {
            int inside = 0;
            for (int i = 0; i < 9; i++)
            {
                float x = (u + ((i % 3) - 1) * width / 3f - 0.5f) * 2.5f, y = (v + ((i / 3) - 1) * width / 3f - 0.44f) * 2.5f;
                float k = x * x + y * y - 1f;
                if (k * k * k - x * x * y * y * y <= 0f) inside++;
            }
            return inside / 9f;
        }

        /// <summary>Places around the middle of the den to try, in rings from 3.5 metres outward.</summary>
        public static Vector2 DenOffset(int index)
        {
            int ring = Mathf.Max(0, index) / 7;
            float turn = (index % 7) * (Mathf.PI * 2f / 7f) + ring * 0.45f, r = 3.5f + ring * 1.8f;
            return new Vector2(Mathf.Sin(turn) * r, Mathf.Cos(turn) * r);
        }

        /// <summary>A pointed splinter, one unit high.</summary>
        public static Vector2[] Splinter()
        {
            return new[] { new Vector2(0f, 0.55f), new Vector2(0.17f, 0.22f), new Vector2(0.20f, -0.10f), new Vector2(0f, -0.45f), new Vector2(-0.18f, -0.14f), new Vector2(-0.15f, 0.20f) };
        }

        /// <summary>Cuts a stone: from the outline over an inner ridge to a flat face, in front and behind. Three points a face.</summary>
        public static void Cut(Vector2[] outline, float depth, List<Vector3> points, List<Vector3> normals)
        {
            int n = outline.Length;
            Vector2 mid = Vector2.zero;
            for (int i = 0; i < n; i++) mid += outline[i];
            mid /= n;
            for (int side = 0; side < 2; side++)
            {
                float z = side == 0 ? 1f : -1f;
                Vector3 tip = new Vector3(mid.x, mid.y, z * depth * 0.5f);
                for (int i = 0; i < n; i++)
                {
                    Vector2 a = outline[i], b = outline[(i + 1) % n];
                    Vector3 oa = new Vector3(a.x, a.y, 0f), ob = new Vector3(b.x, b.y, 0f);
                    Vector2 ia2 = Vector2.Lerp(a, mid, 0.42f), ib2 = Vector2.Lerp(b, mid, 0.42f);
                    Vector3 ia = new Vector3(ia2.x, ia2.y, z * depth * 0.42f), ib = new Vector3(ib2.x, ib2.y, z * depth * 0.42f);
                    Face(points, normals, oa, ob, ib, z);
                    Face(points, normals, oa, ib, ia, z);
                    Face(points, normals, ia, ib, tip, z);
                }
            }
        }

        private static void Face(List<Vector3> points, List<Vector3> normals, Vector3 a, Vector3 b, Vector3 c, float z)
        {
            Vector3 n = Vector3.Cross(b - a, c - a);
            if (n.z * z < 0f)
            {
                Vector3 swap = b;
                b = c;
                c = swap;
                n = -n;
            }
            n = n.sqrMagnitude > 1e-12f ? n.normalized : new Vector3(0f, 0f, z);
            points.Add(a);
            points.Add(b);
            points.Add(c);
            normals.Add(n);
            normals.Add(n);
            normals.Add(n);
        }
    }
}
