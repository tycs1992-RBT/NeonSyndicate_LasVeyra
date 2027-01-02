using System;
using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// What stands on the field of a Heartfall: the shard in its crater, the three anchors of the Veyari, and the seals of the
    /// ward. It only shows and holds bodies; what they are worth is in the book.
    /// </summary>
    public sealed class HeartField : MonoBehaviour
    {
        /// <summary>One anchor: the obelisk, its rings that climb as it fills, the crystal in its tip, and the body enemies strike.</summary>
        public sealed class Anchor
        {
            public int Index;
            public Vector3 At;
            public Transform Root;
            public HearthPost Body;
            public Interactable Hand;
            internal Renderer Shaft, Tip;
            internal readonly Transform[] Rings = new Transform[3];
            internal readonly Renderer[] RingSkins = new Renderer[3];
            internal Light Light;
            internal GameObject Ruin;
            internal CapsuleCollider Wall;
            internal float Up, Turn, Hurt, Fill, Flash;
            public bool Standing = true;
            /// <summary>Where its light sits.</summary>
            public Vector3 TipAt { get { return At + Vector3.up * 8.35f; } }
        }

        private sealed class Flying { public Transform T; public Vector3 Speed, Spin; public float Age, Lasts; }

        private static readonly float[] RingTop = { 6.1f, 6.8f, 7.4f }, RingSize = { 1f, 0.86f, 0.72f };

        private HeartRun _run;
        private GameObject _crater;
        private readonly List<Renderer> _shard = new List<Renderer>();
        private CapsuleCollider _shardWall;
        private Light _shardLight;
        private float _beat, _lift, _liftFrom, _liftTo, _liftT, _liftFor, _turn;
        private readonly List<Flying> _flying = new List<Flying>();
        public readonly List<Anchor> Anchors = new List<Anchor>(3);
        public bool Landed { get; private set; }
        /// <summary>How hard the shard's heart beats, 0 to 1.</summary>
        public float Beat;

        public static HeartField Make(HeartRun run)
        {
            GameObject go = new GameObject("Heartfall field");
            go.transform.SetParent(run.Home, false);
            HeartField f = go.AddComponent<HeartField>();
            f._run = run;
            return f;
        }

        // ------------------------------------------------------------------ the shard

        /// <summary>The shard stands in the ground, in a ring of thrown earth.</summary>
        public void Land()
        {
            if (Landed) return;
            Landed = true;
            Vector3 c = _run.Site.Centre;
            Quaternion lean = Quaternion.Euler(0f, _run.Site.Facing + 60f, 0f);
            _crater = HeartParts.Make("heart_crater", transform, "heart", HeartParts.Gold, true);
            _crater.transform.SetPositionAndRotation(c, lean);
            MeshFilter mf = _crater.GetComponent<MeshFilter>();
            if (mf != null)
            {
                _crater.layer = Layers.World;
                MeshCollider ground = _crater.AddComponent<MeshCollider>();
                ground.sharedMesh = mf.sharedMesh;
            }
            for (int i = 1; i <= 7; i++)
            {
                GameObject piece = HeartParts.Make("heart_shard_" + i, transform, "heart", HeartParts.White, true);
                piece.transform.SetPositionAndRotation(c, lean);
                _shard.Add(piece.GetComponent<Renderer>());
                if (i == 1) _run.Shard = piece.transform;
            }
            GameObject wall = new GameObject("Shard wall") { layer = Layers.World };
            wall.transform.SetParent(transform, false);
            wall.transform.SetPositionAndRotation(c, lean);
            _shardWall = wall.AddComponent<CapsuleCollider>();
            _shardWall.radius = 4.8f;
            _shardWall.height = 26f;
            _shardWall.center = new Vector3(1.5f, 11f, 0f);
            _shardLight = Lamp(transform, c + Vector3.up * 7f, HeartParts.Gold, 46f, 60f);
        }

        private static Light Lamp(Transform parent, Vector3 at, Color c, float range, float power)
        {
            GameObject go = new GameObject("Light");
            go.transform.SetParent(parent, false);
            go.transform.position = at;
            Light l = go.AddComponent<Light>();
            l.type = LightType.Point;
            l.color = c;
            l.range = range;
            l.intensity = power;
            l.shadows = LightShadows.None;
            return l;
        }

        /// <summary>The shard tears itself out of the ground and hangs over the field (or falls back, when high is 0), so the ground under it is free.</summary>
        public void Lift(float high, float seconds)
        {
            if (!Landed || _shard.Count == 0) return;
            _liftFrom = _lift;
            _liftTo = high;
            _liftT = 0f;
            _liftFor = Mathf.Max(0.05f, seconds);
            // While it falls nobody under it may be caught in its wall.
            if (_shardWall != null) _shardWall.enabled = high > 0f;
        }

        private void TickLift(float dt)
        {
            if (_liftFor <= 0f && _lift <= 0f) return;
            if (_liftT < _liftFor)
            {
                _liftT = Mathf.Min(_liftFor, _liftT + dt);
                float u = _liftT / _liftFor;
                // Up like something heavy, down like a stone.
                _lift = Mathf.Lerp(_liftFrom, _liftTo, _liftTo > _liftFrom ? u * u * (3f - 2f * u) : u * u);
            }
            if (_lift > 0.5f) _turn += dt * 5f;
            Vector3 at = _run.Site.Centre + Vector3.up * (_lift + (_liftTo > 1f ? 0.35f * Mathf.Sin(_beat * 0.9f) * Mathf.Clamp01(_lift / 6f) : 0f));
            Quaternion way = Quaternion.Euler(0f, _run.Site.Facing + 60f + _turn, 0f);
            for (int i = 0; i < _shard.Count; i++) if (_shard[i] != null) _shard[i].transform.SetPositionAndRotation(at, way);
            if (_shardWall != null) _shardWall.transform.SetPositionAndRotation(at, way);
            if (_shardLight != null) _shardLight.transform.position = at + Vector3.up * Mathf.Lerp(7f, -4.5f, Mathf.Clamp01(_lift / 8f));
        }

        /// <summary>The shard breaks along its cracks and is thrown outward: something stands up in it.</summary>
        public void Split(float power)
        {
            if (_shardWall != null) Destroy(_shardWall.gameObject);
            _shardWall = null;
            Vector3 c = _run.Site.Centre;
            for (int i = 0; i < _shard.Count; i++)
            {
                if (_shard[i] == null) continue;
                Vector3 mid = _shard[i].bounds.center;
                Vector3 way = MathUtil.Flat(mid - c);
                way = way.sqrMagnitude > 0.5f ? way.normalized : MathUtil.DirFromYaw(i * 51f);
                _flying.Add(new Flying { T = _shard[i].transform, Speed = (way * (7f + 1.5f * (i % 3)) + Vector3.up * (5f + 0.35f * mid.y)) * power, Spin = new Vector3(14f + 7f * i, 9f * (i % 2 == 0 ? 1f : -1f), 11f), Lasts = 4.5f });
            }
            _shard.Clear();
            if (_shardLight != null) _shardLight.intensity *= 2f;
        }

        // ------------------------------------------------------------------ the anchors

        /// <summary>The three anchors rise out of the ground.</summary>
        public void RaiseAnchors(Action<int, float, CharacterBase> struck, Func<int, bool> maySing, Action<int> sing)
        {
            for (int i = 0; i < HeartfallRules.Anchors; i++)
            {
                int index = i;
                Vector3 at = _run.Site.At(HeartfallRules.AnchorAngle(i), HeartfallRules.AnchorRing);
                Anchor a = new Anchor { Index = i, At = at };
                GameObject root = new GameObject("Anchor " + i);
                root.transform.SetParent(transform, false);
                root.transform.position = at - Vector3.up * 9.4f;
                root.transform.rotation = Quaternion.Euler(0f, _run.Site.Facing + HeartfallRules.AnchorAngle(i), 0f);
                a.Root = root.transform;
                a.Shaft = HeartParts.Make("heart_anchor", a.Root, "glass", HeartParts.White, true).GetComponent<Renderer>();
                a.Tip = HeartParts.Make("heart_anchor_tip", a.Root, "glass", HeartParts.White, false).GetComponent<Renderer>();
                a.Tip.transform.localPosition = Vector3.up * 8.35f;
                for (int k = 0; k < 3; k++)
                {
                    GameObject ring = HeartParts.Make("heart_anchor_ring", a.Root, "glass", HeartParts.White, false);
                    ring.transform.localScale = Vector3.one * (RingSize[k] * 1.25f);
                    a.Rings[k] = ring.transform;
                    a.RingSkins[k] = ring.GetComponent<Renderer>();
                }
                a.Light = Lamp(a.Root, at, HeartParts.White, 26f, 0f);
                a.Light.transform.localPosition = Vector3.up * 8.6f;
                GameObject wall = new GameObject("Wall") { layer = Layers.World };
                wall.transform.SetParent(a.Root, false);
                a.Wall = wall.AddComponent<CapsuleCollider>();
                // As wide as the rings that hang round it at first, so that the camera stays out of them.
                a.Wall.radius = 1.95f;
                a.Wall.height = 9f;
                a.Wall.center = Vector3.up * 4.5f;
                a.Body = HearthPost.Create(transform, HearthPostKind.Core, i, at, 1.3f, 1.5f);
                a.Body.DisplayName = "Anchor";
                a.Body.Struck = (HearthPost post, float damage, CharacterBase by) => { a.Hurt = 1f; struck(index, damage, by); };
                for (int f = 0; f < _run.Party.Count; f++) a.Body.LetThrough(_run.Party[f].Body as PlayerController);
                a.Hand = Interactable.Create("Anchor song " + i, at + Vector3.up * 0.2f, HeartfallRules.SongReach, "Press E to let the anchor sing", () => sing(index), transform);
                a.Hand.Priority = 12;
                a.Hand.HeightTolerance = 9f;
                a.Hand.Condition = () => maySing(index);
                Anchors.Add(a);
            }
        }

        /// <summary>An anchor breaks: its stump stays.</summary>
        public void AnchorDies(int i)
        {
            Anchor a = Anchors[i];
            if (!a.Standing) return;
            a.Standing = false;
            a.Body.Standing = false;
            a.Root.gameObject.SetActive(false);
            a.Ruin = HeartParts.Make("heart_anchor_ruin", transform, "glass", HeartParts.White, true);
            a.Ruin.transform.SetPositionAndRotation(a.At, a.Root.rotation);
            if (a.Hand != null) a.Hand.gameObject.SetActive(false);
        }

        /// <summary>How one of them looks now: charge from 0 to 1, and a jump of light when it sings.</summary>
        public void Show(int i, float charge) { Anchors[i].Fill = charge; }
        public void Flash(int i) { Anchors[i].Flash = 1f; }

        private void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f || _run == null) return;
            _beat += dt * (1f + Beat * 1.6f);
            float throb = HeartFxRules.Beat(_beat);
            TickLift(dt);
            for (int i = 0; i < _shard.Count; i++) HeartParts.Glow(_shard[i], HeartParts.White, 0.55f + (0.5f + Beat) * throb);
            if (_shardLight != null && _shard.Count > 0) _shardLight.intensity = (34f + (30f + 50f * Beat) * throb) * Mathf.Lerp(1f, 0.42f, Mathf.Clamp01(_lift / 8f));
            else if (_shardLight != null) _shardLight.intensity = Mathf.MoveTowards(_shardLight.intensity, 0f, dt * 60f);
            for (int i = 0; i < Anchors.Count; i++) if (Anchors[i].Standing) Live(Anchors[i], dt);
            for (int i = _flying.Count - 1; i >= 0; i--)
            {
                Flying f = _flying[i];
                f.Age += dt;
                if (f.T == null || f.Age > f.Lasts)
                {
                    if (f.T != null) Destroy(f.T.gameObject);
                    _flying.RemoveAt(i);
                    continue;
                }
                f.Speed += Vector3.down * 14f * dt;
                f.T.position += f.Speed * dt;
                f.T.Rotate(f.Spin * dt, Space.World);
                if (f.Age > f.Lasts - 0.8f) f.T.localScale = Vector3.one * Mathf.Clamp01((f.Lasts - f.Age) / 0.8f);
            }
        }

        private void Live(Anchor a, float dt)
        {
            a.Up = Mathf.MoveTowards(a.Up, 1f, dt / 1.5f);
            float rise = 1f - (1f - a.Up) * (1f - a.Up);
            a.Root.position = a.At - Vector3.up * (9.4f * (1f - rise));
            a.Hurt = Mathf.MoveTowards(a.Hurt, 0f, dt * 2.5f);
            a.Flash = Mathf.MoveTowards(a.Flash, 0f, dt * 0.7f);
            bool full = a.Fill >= 1f;
            a.Turn += dt * (18f + 70f * a.Fill + (full ? 90f : 0f) + 400f * a.Flash);
            for (int k = 0; k < 3; k++)
            {
                // The rings climb from the foot to their place at the top: how full it is can be read from across the field.
                float y = Mathf.Lerp(0.9f + 0.45f * k, RingTop[k], Mathf.SmoothStep(0f, 1f, a.Fill));
                a.Rings[k].localPosition = Vector3.up * y;
                a.Rings[k].localRotation = Quaternion.Euler(full ? 9f * Mathf.Sin(Time.time * 3f + k) : 0f, a.Turn * (k == 1 ? -1f : 1f) * (1f + 0.3f * k), 0f);
                HeartParts.Glow(a.RingSkins[k], HeartParts.White, 0.35f + 1.3f * a.Fill + 3f * a.Flash);
            }
            Color tint = Color.Lerp(HeartParts.White, new Color(1f, 0.25f, 0.2f), a.Hurt * 0.8f);
            float pulse = full ? 0.75f + 0.25f * Mathf.Sin(Time.time * 5f) : 1f;
            HeartParts.Glow(a.Shaft, tint, (0.25f + 1.5f * a.Fill) * pulse + 4f * a.Flash);
            HeartParts.Glow(a.Tip, tint, (0.3f + 2f * a.Fill) * pulse + 4f * a.Flash);
            a.Light.color = tint;
            a.Light.intensity = (6f + 46f * a.Fill) * pulse * rise + 160f * a.Flash;
        }
    }
}
