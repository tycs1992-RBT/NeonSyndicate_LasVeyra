using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// What one sees and hears of a swarm beside its bodies: coming out, being hit, biting, breaking, the chain that jumps
    /// through the crowd and the roar of a wave. Looks and sounds only. Every body breaks in the swarm shader by itself;
    /// on top of that a kill throws a few loose pieces, a small burst in the shape of its family and one sound, but never
    /// more than ten bursts and four sounds in any tenth of a second, so a sweep through thirty stays clear and cheap.
    /// It uses the pools, shapes and colours of the battle effects. It keeps itself going once a frame; HordeSwarm may
    /// call Step as well.
    /// </summary>
    public static partial class SwarmFx
    {
        private const int Arcs = 14, ArcPoints = 7, Hops = 48;

        private struct Hop { public Vector3 From, To; public WarFamily Family; public float At; public int Number, Chain; }

        private static readonly SwarmGate _bursts = new SwarmGate(SwarmFeelRules.BurstsMost, SwarmFeelRules.CapSeconds);
        private static readonly SwarmGate _sounds = new SwarmGate(SwarmFeelRules.SoundsMost, SwarmFeelRules.CapSeconds);
        private static readonly LineRenderer[] _arc = new LineRenderer[Arcs];
        private static readonly float[] _arcBorn = new float[Arcs], _arcLife = new float[Arcs], _arcWidth = new float[Arcs];
        private static readonly Color[] _arcHot = new Color[Arcs], _arcTint = new Color[Arcs];
        private static readonly Vector3[] _pts = new Vector3[ArcPoints];
        private static readonly Hop[] _hops = new Hop[Hops];
        private static int _hopCount, _nextArc, _frame = -1, _faults;
        private static SwarmFxRunner _runner;

        // The chain that jumped last: where it ended, when it was asked for and shown, and the ring that closes it.
        private static Vector3 _lastTo, _endAt;
        private static float _lastAsked = -99f, _lastShown = -99f, _endTime = -1f;
        private static int _hopNumber, _chain, _endHops, _endChain = -1;
        private static WarFamily _chainFamily, _endFamily;

        /// <summary>Bursts and sounds that were let through and held back since the last reset, for the speed readout.</summary>
        public static int BurstsShown { get { return _bursts.Passed; } }
        public static int BurstsHeld { get { return _bursts.Held; } }
        public static int SoundsPlayed { get { return _sounds.Passed; } }
        public static int SoundsHeld { get { return _sounds.Held; } }

        /// <summary>Forgets every pooled line, the running chain and the caps. Call it from a reset hub.</summary>
        public static void ResetStatics()
        {
            _bursts.Clear();
            _sounds.Clear();
            for (int i = 0; i < Arcs; i++) { _arc[i] = null; _arcLife[i] = 0f; }
            _hopCount = 0;
            _nextArc = 0;
            _frame = -1;
            _faults = 0;
            _runner = null;
            _lastAsked = -99f;
            _lastShown = -99f;
            _endTime = -1f;
            _endChain = -1;
            _hopNumber = 0;
            _chain = 0;
            ResetDebug();
            SwarmSounds.ResetStatics();
        }

        /// <summary>True when the effects can run; makes the object that keeps them going when the scene took it away.</summary>
        private static bool Use()
        {
            Transform root = BattleFx.Root;
            if (root == null) return false;
            if (_runner == null)
            {
                for (int i = 0; i < Arcs; i++) { _arc[i] = null; _arcLife[i] = 0f; }
                GameObject go = new GameObject("Swarm effects");
                go.transform.SetParent(root, false);
                _runner = go.AddComponent<SwarmFxRunner>();
            }
            return true;
        }

        /// <summary>
        /// Called once a frame while a breach runs, with the time that passed. Calling it twice in a frame does nothing
        /// the second time: it shows the jumps of a chain that are due, closes a chain that ended and fades the arcs.
        /// </summary>
        public static void Step(float dt)
        {
            int frame = Time.frameCount;
            if (frame == _frame) return;
            _frame = frame;
            try
            {
                float now = Time.time;
                int kept = 0;
                for (int i = 0; i < _hopCount; i++)
                {
                    Hop h = _hops[i];
                    if (h.At <= now) Show(h, now);
                    else _hops[kept++] = h;
                }
                _hopCount = kept;
                if (_endTime >= 0f && now >= _endTime && !Waiting(_endChain))
                {
                    _endTime = -1f;
                    End(_endAt, _endFamily, _endHops);
                }
                for (int i = 0; i < Arcs; i++)
                {
                    if (_arcLife[i] <= 0f) continue;
                    LineRenderer l = _arc[i];
                    float left = 1f - (now - _arcBorn[i]) / _arcLife[i];
                    if (l == null || left <= 0f || left > 1f)
                    {
                        _arcLife[i] = 0f;
                        if (l != null) l.enabled = false;
                        continue;
                    }
                    l.widthMultiplier = _arcWidth[i] * (0.35f + 0.65f * left);
                    Color a = _arcHot[i], b = _arcTint[i];
                    a.a = left;
                    b.a = left;
                    l.startColor = a;
                    l.endColor = b;
                }
            }
            catch (System.Exception e)
            {
                _faults++;
                if (_faults <= 3) Log.Exception("Swarm effects", e);
            }
        }

        private static bool Waiting(int chain)
        {
            for (int i = 0; i < _hopCount; i++) if (_hops[i].Chain == chain) return true;
            return false;
        }

        // ------------------------------------------------------------------ one swarmer

        private static Vector3 Mid(Vector3 at, int kind)
        {
            int k = kind & 3;
            return at + Vector3.up * (SwarmMesh.Tall[k] * 0.5f + (k == (int)SwarmKind.GlassEye ? SwarmMesh.EyeFloats : 0f));
        }

        private static Vector3 Way(Vector3 push)
        {
            Vector3 p = SwarmFeelRules.CleanPush(push);
            Vector3 flat = p.sqrMagnitude > 0.01f ? p.normalized : Vector3.zero;
            return (flat + Vector3.up * 0.6f).normalized;
        }

        /// <summary>One climbs out of the tear or the ground here.</summary>
        public static void Spawn(Vector3 at, int kind)
        {
            if (!Use()) return;
            float now = Time.time;
            if (!_bursts.Ask(now)) return;
            WarFamily f = (WarFamily)(kind & 3);
            BattleFx.Motes(f, at + Vector3.up * 0.15f, Vector3.up, 2.2f, 0.7f, 0.05f, 0.5f, 4);
            BattleFx.Shards(f, at + Vector3.up * 0.1f, Vector3.up, 2.6f, 0.9f, 0.05f, 0.4f, 2);
            if (_sounds.Ask(now)) SwarmSounds.Play(SwarmSounds.Clip.Spawn, kind, at, 0.28f, Random.Range(0.9f, 1.3f));
        }

        /// <summary>One was hit and lives.</summary>
        public static void Hit(Vector3 at, int kind, WarFamily by, Vector3 push)
        {
            if (!Use()) return;
            float now = Time.time;
            if (!_bursts.Ask(now)) return;
            Vector3 mid = Mid(at, kind), way = Way(push);
            BattleFx.Shards(by, mid, way, 4.2f, 0.7f, 0.06f, 0.35f, 2);
            BattleFx.Motes(by, mid, way, 4f, 1f, 0.045f, 0.25f, 4);
            if (_sounds.Ask(now)) SwarmSounds.Play(SwarmSounds.Clip.Hit, kind, mid, 0.42f, Random.Range(0.95f, 1.2f));
        }

        /// <summary>One bites, grabs or throws.</summary>
        public static void Bite(Vector3 at, int kind)
        {
            if (!Use()) return;
            float now = Time.time;
            if (!_bursts.Ask(now)) return;
            WarFamily f = (WarFamily)(kind & 3);
            Vector3 mid = Mid(at, kind);
            Camera cam = Camera.main;
            Vector3 facing = cam != null ? -cam.transform.forward : Vector3.up;
            BattleFx.Ring(f, mid, facing, 0.05f, 0.38f, 0.045f, 0.14f, true);
            BattleFx.Motes(f, mid, Vector3.up, 2.5f, 1f, 0.04f, 0.2f, 3);
            if (_sounds.Ask(now)) SwarmSounds.Play(SwarmSounds.Clip.Bite, kind, mid, 0.5f, Random.Range(0.92f, 1.15f));
        }

        /// <summary>
        /// One breaks apart. Up to fifty in two seconds: the shader breaks every one of them, the loose pieces, the burst
        /// in the shape of the family and the sound come only while the caps allow.
        /// </summary>
        public static void Die(Vector3 at, int kind, Vector3 push)
        {
            if (!Use()) return;
            float now = Time.time;
            if (!_bursts.Ask(now)) return;
            int k = kind & 3;
            WarFamily f = (WarFamily)k;
            Vector3 mid = Mid(at, k), way = Way(push);
            int pieces = SwarmFeelRules.KillShards(k, Random.value);
            switch (f)
            {
                case WarFamily.Ember:
                    // Sparks: a spiked ring and embers that rise.
                    BattleFx.Shards(f, mid, way, 6f, 0.6f, 0.09f, 0.5f, pieces);
                    BattleFx.Motes(f, mid, Vector3.up, 2.4f, 0.9f, 0.06f, 0.8f, 6);
                    BattleFx.Ring(f, mid, way, 0.10f, 0.75f, 0.07f, 0.22f, false);
                    break;
                case WarFamily.Storm:
                    // A snap: a zigzag ring and sparks that fly straight and fast.
                    BattleFx.Shards(f, mid, way, 7.5f, 0.8f, 0.075f, 0.38f, pieces);
                    BattleFx.Motes(f, mid, way, 9f, 1f, 0.05f, 0.2f, 7);
                    BattleFx.Ring(f, mid, way, 0.08f, 0.9f, 0.05f, 0.18f, true);
                    break;
                case WarFamily.Void:
                    // It folds inward: lights are pulled to the middle and the ring closes.
                    BattleFx.Shards(f, mid, way, 3.6f, 0.6f, 0.09f, 0.55f, pieces);
                    BattleFx.Inward(f, mid, 0.85f, BattleFx.Calm ? 4 : 7, 0.07f);
                    BattleFx.Ring(f, mid, way, 0.95f, 0.08f, 0.09f, 0.22f, false);
                    break;
                default:
                    // Panes: thin clear pieces thrown wide, one clean ring.
                    BattleFx.Shards(f, mid, way, 5.5f, 0.95f, 0.085f, 0.6f, pieces);
                    BattleFx.Motes(f, mid, way, 1.6f, 1f, 0.04f, 0.6f, 4);
                    BattleFx.Ring(f, mid, way, 0.08f, 0.75f, 0.03f, 0.26f, true);
                    break;
            }
            if (_sounds.Ask(now)) SwarmSounds.Play(SwarmSounds.Clip.Pop, k, mid, 0.55f, Random.Range(0.88f, 1.25f));
        }

        // ------------------------------------------------------------------ the chain and the wave

        /// <summary>
        /// One jump of a chain, from one swarmer to the next (ground points or middles, both read well). Jumps that are
        /// asked for together are shown one after the other, a twentieth of a second apart; each arc is thicker than the
        /// one before, and the last swarmer of the chain gets a ring of splinters.
        /// </summary>
        public static void Chain(Vector3 from, Vector3 to, WarFamily f)
        {
            if (!Use()) return;
            float now = Time.time;
            bool goesOn = f == _chainFamily && SwarmFeelRules.ChainGoesOn(from, _lastTo, now - _lastAsked);
            if (!goesOn)
            {
                _chain++;
                _hopNumber = 0;
            }
            Hop h = new Hop { From = from, To = to, Family = f, Number = _hopNumber, Chain = _chain, At = SwarmFeelRules.ChainShowAt(now, _lastShown, goesOn) };
            _hopNumber++;
            _chainFamily = f;
            _lastTo = to;
            _lastAsked = now;
            _lastShown = h.At;
            if (h.At <= now || _hopCount >= Hops) Show(h, now);
            else _hops[_hopCount++] = h;
        }

        private static void Show(Hop h, float now)
        {
            // Another chain is still waiting for its end: close it now, so every chain gets its ring.
            if (_endTime >= 0f && _endChain != h.Chain) End(_endAt, _endFamily, _endHops);
            Vector3 lift = Vector3.up * 0.4f, a = h.From + lift, b = h.To + lift, along = b - a;
            float length = along.magnitude;
            Vector3 dir = length > 1e-4f ? along / length : Vector3.forward;
            Vector3 side = Vector3.Cross(dir, Vector3.up);
            side = side.sqrMagnitude > 1e-6f ? side.normalized : Vector3.right;
            for (int k = 0; k < ArcPoints; k++)
            {
                float t = k / (float)(ArcPoints - 1), bow = Mathf.Sin(t * Mathf.PI);
                Vector3 p = Vector3.Lerp(a, b, t);
                switch (h.Family)
                {
                    case WarFamily.Ember: p += Vector3.up * (0.14f * length * bow) + Random.insideUnitSphere * (0.05f * bow); break;
                    case WarFamily.Storm: p += side * (((k & 1) == 0 ? 0.22f : -0.22f) * bow) + Vector3.up * (Random.Range(-0.14f, 0.14f) * bow); break;
                    case WarFamily.Void: p += Vector3.down * (0.12f * bow); break;
                    default: p += side * (k == 3 ? 0.10f : 0f); break;
                }
                _pts[k] = p;
            }
            int i = _nextArc;
            _nextArc = (i + 1) % Arcs;
            LineRenderer l = _arc[i];
            if (l == null)
            {
                GameObject go = new GameObject("Swarm arc " + i);
                go.transform.SetParent(_runner != null ? _runner.transform : BattleFx.Root, false);
                l = go.AddComponent<LineRenderer>();
                l.useWorldSpace = true;
                l.positionCount = ArcPoints;
                l.sharedMaterial = BattleFx.LineMat;
                l.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                l.receiveShadows = false;
                l.numCornerVertices = 0;
                l.numCapVertices = 2;
                _arc[i] = l;
            }
            l.SetPositions(_pts);
            l.enabled = true;
            _arcBorn[i] = now;
            _arcLife[i] = (0.16f + 0.01f * Mathf.Min(h.Number, 8)) * (BattleFx.Calm ? 0.7f : 1f);
            _arcWidth[i] = SwarmFeelRules.ChainWidth(h.Number) * (BattleFx.Calm ? 0.7f : 1f);
            _arcHot[i] = BattleFx.Hot(h.Family);
            _arcTint[i] = BattleFx.Tint(h.Family);
            l.widthMultiplier = _arcWidth[i];
            l.startColor = _arcHot[i];
            l.endColor = _arcTint[i];
            BattleFx.Motes(h.Family, b, dir, 5f, 0.9f, 0.05f, 0.22f, 4);
            if (h.Number % 3 == 2) BattleFx.Glint(b, h.Family, 2.5f, 5f, 0.10f);
            if ((h.Number & 1) == 0) SwarmSounds.Play(SwarmSounds.Clip.Zap, (int)h.Family, b, 0.5f, 0.9f + 0.07f * Mathf.Min(h.Number, 12));
            _endTime = now + SwarmFeelRules.ChainEndsAfter;
            _endAt = b;
            _endFamily = h.Family;
            _endHops = h.Number + 1;
            _endChain = h.Chain;
        }

        /// <summary>The last swarmer of a chain: a ring of splinters, bigger the longer the chain was.</summary>
        private static void End(Vector3 at, WarFamily f, int hops)
        {
            _endTime = -1f;
            float s = 1f + 0.06f * Mathf.Min(hops, 12);
            if (f == WarFamily.Void) BattleFx.Ring(f, at, Vector3.up, 1.6f * s, 0.15f, 0.10f, 0.30f, true);
            else BattleFx.Ring(f, at, Vector3.up, 0.15f, 1.5f * s, 0.09f, 0.32f, true);
            int n = BattleFx.Calm ? 8 : 12;
            for (int k = 0; k < n; k++)
            {
                float angle = k * Mathf.PI * 2f / n;
                BattleFx.Shards(f, at, new Vector3(Mathf.Cos(angle), 0.35f, Mathf.Sin(angle)), 5.5f * s, 0.12f, 0.085f, 0.55f, 1);
            }
            BattleFx.Glint(at, f, 3.5f, 6f, 0.16f);
            SwarmSounds.Play(SwarmSounds.Clip.Pop, (int)f, at, 0.7f, 0.72f);
        }

        /// <summary>The roar of a new wave: a low swell, a tone higher with each wave.</summary>
        public static void WaveRoar(int wave, WarFamily f)
        {
            if (!Use()) return;
            SwarmSounds.Roar(wave, f);
        }
    }

    /// <summary>The one object that moves the swarm effects along, once a frame, after everybody has moved.</summary>
    public sealed class SwarmFxRunner : MonoBehaviour
    {
        private void LateUpdate() { SwarmFx.Step(Time.deltaTime); }
    }
}
