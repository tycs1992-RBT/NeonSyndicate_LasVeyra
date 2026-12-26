using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// The light of a heart shard: a warm white heart that breaks through the violet shell, a soft violet halo that beats
    /// slowly, and a ribbon of light behind it once it is free. No real light, no collider; it owns its two materials and
    /// gives them back when the shard goes.
    /// </summary>
    public sealed class ShardLight : MonoBehaviour
    {
        private Transform _heart, _halo;
        private TrailRenderer _trail;
        private Material _haloMat;
        private float _size, _phase;

        /// <summary>Violet of the shell and warm white of the heart.</summary>
        public static readonly Color Shell = new Color(0.66f, 0.3f, 1f), Warm = new Color(1f, 0.9f, 0.74f);

        /// <summary>Gives a shard its light. Size is the height of the shard in metres (world space).</summary>
        public static ShardLight Put(GameObject shard, float size, int seed)
        {
            if (shard == null) return null;
            ShardLight l = shard.GetComponent<ShardLight>();
            if (l != null) return l;
            l = shard.AddComponent<ShardLight>();
            l.Build(size, seed);
            return l;
        }

        private void Build(float size, int seed)
        {
            bool calm = Game.CrystalCombat != null && Game.CrystalCombat.ReducedEffects;
            _size = Mathf.Max(0.1f, size);
            _phase = (Mathf.Abs(seed) % 16) * 0.39f;
            GameObject holder = new GameObject("Shard light");
            holder.transform.SetParent(transform, false);
            // The holder undoes the scale of the kit crystal, so the light is in metres.
            Vector3 s = transform.lossyScale;
            holder.transform.localScale = new Vector3(1f / Mathf.Max(0.001f, s.x), 1f / Mathf.Max(0.001f, s.y), 1f / Mathf.Max(0.001f, s.z));
            holder.transform.position = Middle();
            MeshBuilder b = new MeshBuilder(1);
            b.FixedUV = new Vector2(0.5f, 0.5f);
            b.Sphere(0, Vector3.zero, new Vector3(_size * 0.24f, _size * 0.46f, _size * 0.24f), 3, 8, Quaternion.identity);
            GameObject heart = Shapes.MeshObject("Heart", OwnedMeshes.Track(holder, b.ToMesh("Shard heart")), new[] { Mats.Emissive(Warm, 3.2f) }, holder.transform, false);
            _heart = heart.transform;
            _haloMat = new Material(BattleFx.DotMat) { name = "Shard halo", hideFlags = HideFlags.DontSave };
            Color tint = new Color(Shell.r * 1.5f, Shell.g * 1.5f, Shell.b * 1.5f, calm ? 0.45f : 0.85f);
            if (_haloMat.HasProperty("_Color")) _haloMat.SetColor("_Color", tint);
            if (_haloMat.HasProperty("_TintColor")) _haloMat.SetColor("_TintColor", tint);
            if (_haloMat.HasProperty("_BaseColor")) _haloMat.SetColor("_BaseColor", tint);
            GameObject halo = Shapes.MeshObject("Halo", HandLight.GlintMesh(), new[] { _haloMat }, holder.transform, false);
            halo.AddComponent<BattleFace>();
            _halo = halo.transform;
            GameObject tail = new GameObject("Ribbon");
            tail.transform.SetParent(holder.transform, false);
            _trail = tail.AddComponent<TrailRenderer>();
            _trail.sharedMaterial = BattleFx.LineMat;
            _trail.time = 0.5f;
            _trail.minVertexDistance = 0.15f;
            _trail.startWidth = Mathf.Clamp(_size * 0.45f, 0.1f, 0.4f);
            _trail.endWidth = 0f;
            _trail.startColor = new Color(1f, 0.82f, 0.95f, 0.95f);
            _trail.endColor = new Color(Shell.r, Shell.g, Shell.b, 0f);
            _trail.numCornerVertices = 2;
            _trail.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            _trail.receiveShadows = false;
            _trail.emitting = false;
            Beat();
        }

        private Vector3 Middle()
        {
            Renderer r = GetComponentInChildren<Renderer>();
            return r != null ? r.bounds.center : transform.position + Vector3.up * (_size * 0.5f);
        }

        /// <summary>Starts the ribbon of light behind the shard; it is this many seconds long.</summary>
        public void Ribbon(float seconds)
        {
            if (_trail == null) return;
            bool calm = Game.CrystalCombat != null && Game.CrystalCombat.ReducedEffects;
            _trail.Clear();
            _trail.time = seconds * (calm ? 0.5f : 1f);
            _trail.emitting = true;
        }

        private void Update() { Beat(); }

        private void Beat()
        {
            if (_heart == null || _halo == null) return;
            // A slow beat: two soft pushes, then a rest, like a heart.
            float t = Mathf.Repeat(Time.time * 0.8f + _phase, 1f);
            float push = Mathf.Exp(-t * 9f) + 0.6f * Mathf.Exp(-Mathf.Abs(t - 0.28f) * 14f);
            _heart.localScale = Vector3.one * (1f + 0.22f * push);
            _halo.localScale = Vector3.one * (_size * (1.5f + 0.7f * push));
        }

        private void OnDestroy()
        {
            if (_haloMat != null) Destroy(_haloMat);
        }
    }

    /// <summary>
    /// A freed heart shard on its way home: it shoots out of the cage, circles once round Malik at shoulder height, then
    /// streams up and away over the roofs toward the Manor. It destroys itself.
    /// </summary>
    public sealed class FreedShard : MonoBehaviour
    {
        public Vector3 Home;
        public float Wait;
        /// <summary>False: it does not circle him first (the shard that leaves his shoulder at the forge).</summary>
        public bool Circle = true;
        private float _t, _angle;
        private Vector3 _from;
        private bool _started;

        private void Update()
        {
            _t += Time.deltaTime;
            if (_t < Wait) return;
            if (!_started)
            {
                _started = true;
                _from = transform.position;
                Vector3 off = MathUtil.Flat(_from - Centre());
                _angle = Mathf.Atan2(off.z, off.x);
                ShardLight l = ShardLight.Put(gameObject, 0.6f, 0);
                if (l != null) l.Ribbon(StoryHandRules.ShardRibbon);
                BattleFx.Impact(_from, Vector3.up, StoryHands.Mine(), 0.35f);
            }
            float t = _t - Wait;
            transform.Rotate(0f, 300f * Time.deltaTime, 0f, Space.World);
            if (!Circle)
            {
                // Home is here (the forge): it sinks into it and the fire takes it.
                transform.position = Vector3.Lerp(_from, Home, QMath.Smooth01(t / 1.2f));
                if (t >= 1.2f)
                {
                    BattleFx.Impact(Home, Vector3.up, StoryHands.Mine(), 0.9f);
                    Destroy(gameObject);
                }
                return;
            }
            float outT = StoryHandRules.ShardOut, roundT = StoryHandRules.ShardCircle;
            if (t < outT)
            {
                transform.position = Vector3.Lerp(_from, Ring(0f), QMath.Smooth01(t / outT));
                return;
            }
            if (t < outT + roundT)
            {
                transform.position = Ring((t - outT) / roundT);
                return;
            }
            float s = t - outT - roundT;
            Vector3 flat = MathUtil.Flat(Home - transform.position);
            Vector3 way = flat.sqrMagnitude > 1f ? flat.normalized : Vector3.forward;
            float speed = Mathf.Lerp(5f, StoryHandRules.ShardSpeed, Mathf.Clamp01(s / 2.2f));
            float climb = Mathf.Lerp(9f, 2.5f, Mathf.Clamp01(s / 3f));
            transform.position += (way * speed + Vector3.up * climb) * Time.deltaTime;
            if (s > StoryHandRules.ShardStream) Destroy(gameObject);
        }

        private static Vector3 Centre()
        {
            return Game.Player != null ? Game.Player.transform.position + Vector3.up * 1.45f : Game.PlayerPosition + Vector3.up * 1.45f;
        }

        /// <summary>A point of the one round he is given, 0 to 1; it climbs a little at the end, ready to leave.</summary>
        private Vector3 Ring(float k)
        {
            float a = _angle + k * Mathf.PI * 2f;
            return Centre() + new Vector3(Mathf.Cos(a), 0.5f * k * k, Mathf.Sin(a)) * StoryHandRules.ShardRadius;
        }
    }

    /// <summary>
    /// A piece torn off by his hands (a lock plate, a cage bar, a slab of crystal): it tumbles sideways and up, always away
    /// from the camera, lands, lies on the ground for some seconds and is gone.
    /// </summary>
    public sealed class TornPiece : MonoBehaviour
    {
        private Vector3 _v, _spin;
        private float _ground, _t, _lie, _tip;
        private bool _down;

        /// <summary>Throws a piece. Side is the way it should go; tip is how far it is tipped over when it lies (90 for a plate or a bar that stood upright, 0 for a roof).</summary>
        public static void Throw(GameObject go, Vector3 side, float lie, float tip, int n)
        {
            if (go == null || go.GetComponent<TornPiece>() != null) return;
            TornPiece p = go.AddComponent<TornPiece>();
            Vector3 at = go.transform.position;
            Camera cam = Camera.main;
            Vector3 away = cam != null ? MathUtil.Flat(at - cam.transform.position) : MathUtil.Flat(side);
            away = away.sqrMagnitude > 0.01f ? away.normalized : Vector3.forward;
            Vector3 s = MathUtil.Flat(side);
            s = s.sqrMagnitude > 0.01f ? s.normalized : Vector3.Cross(Vector3.up, away) * ((n & 1) == 0 ? 1f : -1f);
            // Never toward the camera: what points at it is turned sideways.
            float toward = Vector3.Dot(s, away);
            if (toward < 0f) s = (s - away * toward).normalized;
            if (s.sqrMagnitude < 0.01f) s = Vector3.Cross(Vector3.up, away);
            Vector3 dir = (away * 0.75f + s * 0.65f).normalized;
            p._v = dir * (4.5f + (n % 3) * 0.9f) + Vector3.up * (4.5f + (n % 2) * 1.2f);
            p._spin = new Vector3(260f + 40f * (n % 4), 120f, 70f * (n % 3));
            p._lie = lie;
            p._tip = tip;
            p._ground = PedManager.Ground(at + dir * 3.5f).y;
            if (p._ground > at.y) p._ground = PedManager.Ground(at).y;
        }

        private void Update()
        {
            _t += Time.deltaTime;
            if (_down)
            {
                if (_t > _lie - 0.5f) transform.localScale *= Mathf.Max(0f, 1f - 5f * Time.deltaTime);
                if (_t > _lie) Destroy(gameObject);
                return;
            }
            _v += Vector3.down * (15f * Time.deltaTime);
            transform.position += _v * Time.deltaTime;
            transform.Rotate(_spin * Time.deltaTime, Space.Self);
            if ((_v.y < 0f && transform.position.y <= _ground + 0.12f) || _t > 4f)
            {
                _down = true;
                _t = 0f;
                Vector3 at = transform.position;
                at.y = _ground + 0.08f;
                transform.position = at;
                float yaw = transform.eulerAngles.y;
                transform.rotation = Quaternion.Euler(_tip, yaw, _tip > 1f && _tip < 89f ? 18f : 0f);
                if (Game.Fx != null) Game.Fx.Sparks(at, Vector3.up * 2f, 3);
            }
        }
    }
}
