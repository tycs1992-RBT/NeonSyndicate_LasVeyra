using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// The seal of a Seal Keeper as a thing one sees: a large disc in the colour of its stone turning behind the head. It
    /// carries the hand sign in its middle and three rings round it; each right hand move breaks the outermost ring off.
    /// Looks only: no collider, no light. Its meshes belong to it and go with it.
    /// </summary>
    public sealed class SealDisc : MonoBehaviour
    {
        private readonly List<Transform> _rings = new List<Transform>();
        private WarFamily _family;
        private readonly List<Renderer> _faces = new List<Renderer>();
        private Material _cold, _hot;
        private Transform _sign;
        private float _signSize = 1f, _flashAt = -9f;
        private bool _lit;

        /// <summary>Rings that are still whole.</summary>
        public int Rings { get { return _rings.Count; } }

        /// <summary>Builds the disc on a body: its middle in the space of the body, its radius, colour and the hand it shows.</summary>
        public static SealDisc Put(Transform owner, Vector3 localPos, float radius, WarFamily family, KeeperKind kind)
        {
            GameObject go = new GameObject("Seal disc");
            go.transform.SetParent(owner, false);
            go.transform.localPosition = localPos;
            SealDisc d = go.AddComponent<SealDisc>();
            d._family = family;
            Color c = BattleFx.Tint(family);
            Material glow = StoryHands.Glow(c, 1.6f), iron = StoryHands.Iron();
            d.Ring("Seal plate", radius * 0.50f, radius * 0.60f, 1, 1f, iron);
            for (int i = 0; i < StoryHandRules.SealRings; i++)
            {
                float inner = radius * (0.64f + 0.125f * i);
                d._rings.Add(d.Ring("Seal ring " + i, inner, inner + radius * 0.085f, 5 + 2 * i, 0.82f, glow).transform);
            }
            // The picture of the move that hurts it, the same picture the learned plates of a crew show, big enough to read from ten metres.
            HandMove shown = StoryHandRules.Shown(kind);
            ReadShape shape = ReadRules.Shape((int)shown);
            ReadSignShapes.Faces faces = ReadSignShapes.Sign(shape);
            Mesh picture = faces != null && faces.Points != null && faces.Points.Count > 0 ? BattleFx.Kept("read sign " + shape, () => BattleFx.Bake(faces.Points, faces.Normals, faces.Tris)) : null;
            d._cold = StoryHands.Glow(c, 1.9f);
            d._hot = StoryHands.Glow(Color.Lerp(c, Color.white, 0.55f), 3.4f);
            if (picture != null)
            {
                float wide = Mathf.Max(0.05f, Mathf.Max(picture.bounds.size.x, picture.bounds.size.y));
                GameObject holder = new GameObject("Seal sign");
                holder.transform.SetParent(go.transform, false);
                d._sign = holder.transform;
                d._signSize = radius * 0.95f / wide;
                holder.transform.localScale = Vector3.one * d._signSize;
                // Twice, back to back, so it is read from before and from behind the Keeper.
                for (int side = 0; side < 2; side++)
                {
                    GameObject face = Shapes.MeshObject("Seal sign face", picture, new[] { d._cold }, holder.transform, false);
                    face.transform.localRotation = Quaternion.Euler(0f, side * 180f, 0f);
                    face.transform.localPosition = -(face.transform.localRotation * picture.bounds.center) + new Vector3(0f, 0f, side == 0 ? 0.02f : -0.02f);
                    d._faces.Add(face.GetComponent<Renderer>());
                }
            }
            else
            {
                HandShape hand = StoryHandRules.Shape(shown);
                StoryHands.Sign(go.transform, hand, Vector3.zero, Vector3.up, Vector3.forward, radius * 0.8f, c);
            }
            return d;
        }

        /// <summary>A flat ring that stands upright and is seen from both sides, cut into arcs so that its turning shows.</summary>
        private GameObject Ring(string name, float inner, float outer, int arcs, float filled, Material mat)
        {
            const int Steps = 6;
            List<Vector3> p = new List<Vector3>(), n = new List<Vector3>();
            List<int> t = new List<int>();
            for (int a = 0; a < arcs; a++)
            {
                float from = a * Mathf.PI * 2f / arcs, span = Mathf.PI * 2f / arcs * filled;
                for (int s = 0; s <= Steps; s++)
                {
                    float w = from + span * s / Steps;
                    Vector3 dir = new Vector3(Mathf.Cos(w), Mathf.Sin(w), 0f);
                    p.Add(dir * inner); p.Add(dir * outer);
                    n.Add(Vector3.forward); n.Add(Vector3.forward);
                    if (s == 0) continue;
                    int i = p.Count - 4;
                    t.Add(i); t.Add(i + 1); t.Add(i + 3); t.Add(i); t.Add(i + 3); t.Add(i + 2);
                    t.Add(i); t.Add(i + 3); t.Add(i + 1); t.Add(i); t.Add(i + 2); t.Add(i + 3);
                }
            }
            Mesh mesh = new Mesh { name = name, hideFlags = HideFlags.DontSave };
            mesh.SetVertices(p);
            mesh.SetNormals(n);
            mesh.SetTriangles(t, 0);
            mesh.RecalculateBounds();
            return Shapes.MeshObject(name, OwnedMeshes.Track(gameObject, mesh), new[] { mat }, transform, false);
        }

        /// <summary>The right move landed: the sign flashes hot and swells for a quarter of a second.</summary>
        public void Flash() { _flashAt = Time.time; }

        private void Update()
        {
            float since = Time.time - _flashAt;
            bool lit = since < 0.28f;
            if (lit != _lit)
            {
                _lit = lit;
                for (int i = 0; i < _faces.Count; i++) if (_faces[i] != null) _faces[i].sharedMaterial = lit ? _hot : _cold;
            }
            if (_sign != null) _sign.localScale = Vector3.one * (_signSize * (lit ? 1f + 0.3f * (1f - since / 0.28f) : 1f));
            for (int i = 0; i < _rings.Count; i++)
                if (_rings[i] != null) _rings[i].Rotate(0f, 0f, ((i & 1) == 0 ? 1f : -1f) * (18f + 9f * i) * Time.deltaTime, Space.Self);
        }

        /// <summary>A right hand move: the outermost ring breaks off and falls. True when one was left to break.</summary>
        public bool BreakRing()
        {
            if (_rings.Count == 0) return false;
            Transform ring = _rings[_rings.Count - 1];
            _rings.RemoveAt(_rings.Count - 1);
            if (ring == null) return true;
            // The ring keeps its mesh alive while it lies there: it leaves the disc but not the body that owns the mesh.
            Vector3 at = ring.position;
            ring.SetParent(transform.parent != null ? transform.parent.parent : null, true);
            TornPiece.Throw(ring.gameObject, transform.right * (_rings.Count % 2 == 0 ? 1f : -1f), 6f, 90f, _rings.Count);
            BattleFx.Impact(at + Vector3.up * 0.4f, Vector3.up, _family, 0.9f);
            return true;
        }

        /// <summary>The seal is gone: every ring that is left breaks off, the disc goes.</summary>
        public void Burst()
        {
            while (BreakRing()) { }
            Renderer[] all = GetComponentsInChildren<Renderer>();
            for (int i = 0; i < all.Length; i++) all[i].enabled = false;
        }
    }

    /// <summary>The ways the three Seal Keepers fall: a crack through the ground, a rain of shards, two slabs that slam shut.</summary>
    public static class KeeperFalls
    {
        /// <summary>The stone one splits: a dark crack with fire in it runs through the ground under it and stays for a while.</summary>
        public static void Crack(Vector3 at, Vector3 along, Transform parent)
        {
            Vector3 ground = PedManager.Ground(at);
            Vector3 dir = MathUtil.Flat(along).sqrMagnitude > 0.01f ? MathUtil.Flat(along).normalized : Vector3.forward;
            GameObject root = new GameObject("Keeper crack");
            root.transform.SetParent(parent, true);
            root.transform.position = ground + Vector3.up * 0.03f;
            Material dark = Mats.Solid(new Color(0.02f, 0.015f, 0.015f), 0.1f), fire = StoryHands.Glow(BattleFx.Tint(WarFamily.Ember), 1.8f);
            for (int side = -1; side <= 1; side += 2)
            {
                Vector3 p = Vector3.zero;
                float yaw = Mathf.Atan2(dir.x, dir.z) * Mathf.Rad2Deg + (side < 0 ? 180f : 0f);
                for (int i = 0; i < 4; i++)
                {
                    float turn = yaw + ((i & 1) == 0 ? 24f : -20f) * side;
                    Quaternion q = Quaternion.Euler(0f, turn, 0f);
                    float len = 1.5f - 0.15f * i, wide = 0.46f - 0.09f * i;
                    Vector3 mid = p + q * Vector3.forward * (len * 0.5f);
                    GameObject seg = Shapes.Box("Crack", root.transform, mid, new Vector3(wide, 0.04f, len + 0.1f), dark, false);
                    seg.transform.localRotation = q;
                    GameObject glow = Shapes.Box("Crack fire", root.transform, mid + Vector3.up * 0.015f, new Vector3(wide * 0.3f, 0.04f, len), fire, false);
                    glow.transform.localRotation = q;
                    p += q * Vector3.forward * len;
                }
            }
            BattleFx.Impact(ground, Vector3.up, WarFamily.Ember, 1.8f);
            Object.Destroy(root, 14f);
        }

        /// <summary>The drifting one falls as rain: long shards come down round the place it hung.</summary>
        public static void Rain(Vector3 at, Transform parent, int n)
        {
            for (int i = 0; i < n; i++)
            {
                float a = i * 2.4f, r = 0.4f + 0.22f * i;
                Vector3 side = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                Vector3 from = at + side * r + Vector3.up * (3f + (i % 4) * 0.9f);
                GameObject go = StoryHands.Kit(parent, "solo_" + (1 + i % 9), "storm", parent != null ? parent.InverseTransformPoint(from) : from, i * 71f, 0.9f + 0.1f * (i % 3), true);
                if (go == null) continue;
                go.transform.localScale = Vector3.Scale(go.transform.localScale, new Vector3(0.55f, 1f, 0.55f));
                TornPiece.Throw(go, side, 9f + (i % 3), 72f, i);
            }
            BattleFx.Impact(at + Vector3.up * 2.5f, Vector3.down, WarFamily.Storm, 1.4f);
        }

        /// <summary>The glass one shatters between two slabs that slam shut on it.</summary>
        public static void Slam(Vector3 at, Vector3 right, float tall, Transform parent)
        {
            GameObject root = new GameObject("Keeper slabs");
            root.transform.SetParent(parent, true);
            root.transform.position = PedManager.Ground(at);
            Vector3 r = MathUtil.Flat(right).sqrMagnitude > 0.01f ? MathUtil.Flat(right).normalized : Vector3.right;
            root.transform.rotation = Quaternion.LookRotation(Vector3.Cross(r, Vector3.up), Vector3.up);
            KeeperSlabs s = root.AddComponent<KeeperSlabs>();
            Material glass = Mats.Solid(new Color(0.42f, 0.66f, 0.84f), 0.92f), edge = StoryHands.Glow(BattleFx.Tint(WarFamily.Glass), 1.5f);
            for (int i = 0; i < 2; i++)
            {
                GameObject slab = Shapes.Box("Slab", root.transform, new Vector3((i == 0 ? -1f : 1f) * KeeperSlabs.Open, tall * 0.5f, 0f), new Vector3(0.14f, tall, tall * 0.62f), glass, false);
                Shapes.Box("Slab edge", slab.transform, new Vector3(0f, 0.5f, 0f), new Vector3(1.2f, 0.03f, 1.02f), edge, false);
                Shapes.Box("Slab edge", slab.transform, new Vector3(0f, -0.5f, 0f), new Vector3(1.2f, 0.03f, 1.02f), edge, false);
                if (i == 0) s.Left = slab.transform; else s.Right = slab.transform;
            }
        }
    }

    /// <summary>Two slabs of glass that slam shut, stand a breath, then fall apart and lie there.</summary>
    public sealed class KeeperSlabs : MonoBehaviour
    {
        /// <summary>Metres each slab starts from the middle, seconds until they meet, seconds they stand closed.</summary>
        public const float Open = 1.9f, Shut = 0.16f, Stand = 0.5f;
        public Transform Left, Right;
        private float _t;
        private bool _met;

        private void Update()
        {
            _t += Time.deltaTime;
            float k = Mathf.Clamp01(_t / Shut);
            float x = Mathf.Lerp(Open, 0.08f, k * k);
            if (Left != null) Left.localPosition = new Vector3(-x, Left.localPosition.y, 0f);
            if (Right != null) Right.localPosition = new Vector3(x, Right.localPosition.y, 0f);
            if (!_met && k >= 1f)
            {
                _met = true;
                bool calm = Game.CrystalCombat != null && Game.CrystalCombat.ReducedEffects;
                Vector3 at = transform.position + Vector3.up * 1.4f;
                BattleFx.Impact(at, Vector3.up, WarFamily.Glass, 1.7f);
                BattleSounds.Play(BattleSounds.Clip.WardBreak, WarFamily.Glass, at, 1f, 0.8f);
                if (Game.Cam != null) Game.Cam.Shake(calm ? 0.15f : 0.4f);
            }
            if (_t < Shut + Stand) return;
            if (Left != null) { Left.SetParent(transform.parent, true); TornPiece.Throw(Left.gameObject, -transform.right, 9f, 90f, 0); }
            if (Right != null) { Right.SetParent(transform.parent, true); TornPiece.Throw(Right.gameObject, transform.right, 9f, 90f, 1); }
            Destroy(gameObject);
        }
    }
}
