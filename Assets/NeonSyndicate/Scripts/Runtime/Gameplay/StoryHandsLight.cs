using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// The light round a heart shard: a soft violet halo that beats slowly like a heart, and a thin ribbon of light behind
    /// it once it is free. The white heart itself burns inside the stone (BattleFx.HeartStone). No real light, no collider;
    /// it owns its material and gives it back when the shard goes.
    /// </summary>
    public sealed class ShardLight : MonoBehaviour
    {
        private Transform _halo;
        private TrailRenderer _trail, _core;
        private Material _haloMat;
        private float _size, _phase;

        /// <summary>Violet of the shell.</summary>
        public static readonly Color Shell = new Color(0.55f, 0.20f, 1f);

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
            _haloMat = new Material(BattleFx.DotMat) { name = "Shard halo", hideFlags = HideFlags.DontSave };
            Color tint = new Color(Shell.r, Shell.g, Shell.b, calm ? 0.3f : 0.55f);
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
            _trail.startWidth = 1f;
            _trail.widthMultiplier = StoryHandRules.TrailNear;
            _trail.endWidth = 0f;
            _trail.startColor = new Color(0.80f, 0.42f, 1f, 0.95f);
            _trail.endColor = new Color(Shell.r, Shell.g, Shell.b, 0f);
            _trail.numCornerVertices = 2;
            _trail.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            _trail.receiveShadows = false;
            _trail.emitting = false;
            // The bright core inside the coloured trail: a thin warm line, so the trail reads as light and not as a band.
            GameObject heart = new GameObject("Ribbon core");
            heart.transform.SetParent(holder.transform, false);
            _core = heart.AddComponent<TrailRenderer>();
            _core.sharedMaterial = BattleFx.LineMat;
            _core.time = 0.5f;
            _core.minVertexDistance = 0.15f;
            _core.startWidth = 1f;
            _core.widthMultiplier = StoryHandRules.TrailNear * StoryHandRules.TrailCore;
            _core.endWidth = 0f;
            _core.startColor = new Color(1f, 0.88f, 1f, 1f);
            _core.endColor = new Color(0.85f, 0.55f, 1f, 0f);
            _core.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            _core.receiveShadows = false;
            _core.emitting = false;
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
            if (_core == null) return;
            _core.Clear();
            _core.time = _trail.time * 0.8f;
            _core.emitting = true;
        }

        /// <summary>Sets the width of the ribbon in metres (the freed shards ask for it by their distance from the camera).</summary>
        public void Width(float metres)
        {
            if (_trail != null) _trail.widthMultiplier = metres;
            if (_core != null) _core.widthMultiplier = metres * StoryHandRules.TrailCore;
        }

        private void Update() { Beat(); }

        private void Beat()
        {
            if (_halo == null) return;
            // A slow beat: two soft pushes, then a rest, like a heart.
            float t = Mathf.Repeat(Time.time * 0.8f + _phase, 1f);
            float push = Mathf.Exp(-t * 9f) + 0.6f * Mathf.Exp(-Mathf.Abs(t - 0.28f) * 14f);
            _halo.localScale = Vector3.one * (_size * (1.35f + 0.55f * push));
        }

        private void OnDestroy()
        {
            if (_haloMat != null) Destroy(_haloMat);
        }
    }

    /// <summary>
    /// A freed heart shard on its way home: it shoots out of the cage, flies one round before Malik a little above his head
    /// (never between him and the camera), then streams up and away over the roofs toward the Manor. It destroys itself.
    /// </summary>
    public sealed class FreedShard : MonoBehaviour
    {
        public Vector3 Home;
        public float Wait;
        /// <summary>False: it does not circle him first (the shard that leaves his shoulder at the forge).</summary>
        public bool Circle = true;
        /// <summary>True: where it arrives the forge flares (a burst of Ember beside the burst of his own colour).</summary>
        public bool Flare;
        /// <summary>-1 to 1: how far to the side of the picture it leaves, so the shards of one plate open like a hand.</summary>
        public float Fan;
        /// <summary>True: it circles once round Malik before it rises (the shards of the last plate).</summary>
        public bool Round;
        private float _t, _angle;
        private Vector3 _from, _ahead = Vector3.forward, _v;
        private ShardLight _light;
        private bool _started;

        private void Update()
        {
            _t += Time.deltaTime;
            if (_t < Wait) return;
            if (!_started)
            {
                _started = true;
                _from = transform.position;
                Camera cam = Camera.main;
                Vector3 look = cam != null ? MathUtil.Flat(cam.transform.forward) : Vector3.forward;
                _ahead = look.sqrMagnitude > 0.01f ? look.normalized : Vector3.forward;
                Vector3 off = MathUtil.Flat(_from - Centre());
                _angle = Mathf.Atan2(off.z, off.x);
                _light = ShardLight.Put(gameObject, 0.6f, 0);
                if (_light != null)
                {
                    _light.Ribbon(Circle ? StoryHandRules.ShardTrail : StoryHandRules.ShardRibbon);
                    if (Round) { _light.Width(StoryHandRules.TrailRound); Calm(); }
                }
                // It shoots straight up out of the cage, a little away from him, and only then bends toward home.
                Vector3 off2 = MathUtil.Flat(_from - Game.PlayerPosition);
                _v = Vector3.up * 17f + (off2.sqrMagnitude > 0.01f ? off2.normalized : Vector3.forward) * 2.5f + (cam != null ? cam.transform.right : Vector3.right) * (Fan * StoryHandRules.FanSpeed);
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
                    if (Flare)
                    {
                        BattleFx.Impact(Home, Vector3.up, WarFamily.Ember, 2.2f);
                        BattleFx.Impact(Home + Vector3.up * 1.2f, Vector3.up, WarFamily.Ember, 1.4f);
                        BattleSounds.Play(BattleSounds.Clip.WardBreak, WarFamily.Ember, Home, 0.9f, 0.7f);
                    }
                    Destroy(gameObject);
                }
                return;
            }
            if (Round)
            {
                // The last ones thank him: out to him, once round him at the height of his chest, then up.
                float outT = StoryHandRules.ShardOut, roundT = StoryHandRules.ShardCircle;
                if (t < outT) { transform.position = Vector3.Lerp(_from, Ring(0f), QMath.Smooth01(t / outT)); return; }
                if (t < outT + roundT) { transform.position = Ring((t - outT) / roundT); return; }
                t -= outT + roundT;
            }
            // Up first, then the river home: the way bends slowly, so the trail stands as an arc over the roofs.
            Vector3 to = Home + Vector3.up * 40f - transform.position;
            Vector3 want = (to.sqrMagnitude > 1f ? to.normalized : Vector3.up) * StoryHandRules.ShardSpeed;
            _v = Vector3.Lerp(_v, want, Mathf.Clamp01((t < 0.7f ? 0.35f : 1.5f) * Time.deltaTime));
            transform.position += _v * Time.deltaTime;
            Camera eye = Camera.main;
            if (_light != null && eye != null)
            {
                // The line of the round grows to the full trail only once the shard is well away from him.
                float full = StoryHandRules.TrailWidth(Vector3.Distance(eye.transform.position, transform.position));
                _light.Width(Round ? Mathf.Lerp(StoryHandRules.TrailRound, full, Mathf.InverseLerp(0.25f, 1.1f, t)) : full);
            }
            if (t > StoryHandRules.ShardStream) Destroy(gameObject);
        }

        /// <summary>So close to the camera the white heart would burn the whole stone out: while it circles him the stone stays violet.</summary>
        private void Calm()
        {
            Renderer r = GetComponentInChildren<MeshRenderer>();
            if (r == null || r.sharedMaterial == null || !r.sharedMaterial.HasProperty("_HotColor")) return;
            MaterialPropertyBlock b = new MaterialPropertyBlock();
            r.GetPropertyBlock(b);
            b.SetColor("_HotColor", new Color(1.05f, 0.70f, 1.45f, 1f));
            b.SetColor("_HeartColor", new Color(0.55f, 0.20f, 1.25f, 1f));
            r.SetPropertyBlock(b);
        }

        private Vector3 Centre()
        {
            Vector3 him = Game.Player != null ? Game.Player.transform.position : Game.PlayerPosition;
            return Round ? him + Vector3.up * 1.5f : him + Vector3.up * 2f + _ahead * (StoryHandRules.ShardRadius + 0.7f);
        }

        /// <summary>A point of the one round he is given, 0 to 1; it climbs a little at the end, ready to leave.</summary>
        private Vector3 Ring(float k)
        {
            float a = _angle + k * Mathf.PI * 2f;
            return Centre() + new Vector3(Mathf.Cos(a), 0.5f * k * k, Mathf.Sin(a)) * StoryHandRules.ShardRadius + Vector3.up * StoryHandRules.RoundLift(Fan);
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
