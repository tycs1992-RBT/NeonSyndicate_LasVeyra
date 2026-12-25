using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// The bolt of a chain and the push of a kill. A jump of the chain is drawn as two lines over each other: a wide
    /// sheath in the strong colour of the family with a dark edge, which covers what is behind it so it keeps its colour
    /// by day, and a thin bright core of light. A killed body is thrown first; its burst of pieces waits here until it
    /// lands. Now and then a thin arc jumps between two Spark Hounds that stand close.
    /// </summary>
    public static partial class SwarmFx
    {
        private const int Breaks = 64, SheathRows = 16, HoundKind = 1;
        private static readonly LineRenderer[] _core = new LineRenderer[Arcs];
        private static readonly Vector3[] _breakAt = new Vector3[Breaks], _breakPush = new Vector3[Breaks];
        private static readonly float[] _breakWhen = new float[Breaks];
        private static readonly int[] _breakKind = new int[Breaks];
        private static readonly int IdEye = Shader.PropertyToID("_LookEye");
        private static int _breakCount;
        private static Material _sheath;
        private static Texture2D _sheathTex;
        private static float _packNext;
        private static bool _sheathWarned;

        /// <summary>Bursts that still wait for their body to land (for the debug readout).</summary>
        public static int BreaksWaiting { get { return _breakCount; } }

        private static void ResetBolt()
        {
            for (int i = 0; i < Arcs; i++) _core[i] = null;
            _breakCount = 0;
            _sheath = null;
            _sheathTex = null;
            _packNext = 0f;
            _packTick = 0;
            _sheathWarned = false;
        }

        /// <summary>The strong colour of a family for a thing that covers: deep, never pale.</summary>
        private static Color Strong(WarFamily f)
        {
            switch (f)
            {
                case WarFamily.Ember: return new Color(1f, 0.30f, 0.04f, 1f);
                case WarFamily.Storm: return new Color(0.05f, 0.85f, 0.78f, 1f);
                case WarFamily.Void: return new Color(0.50f, 0.14f, 1f, 1f);
                default: return new Color(0.16f, 0.52f, 1f, 1f);
            }
        }

        /// <summary>The material of the sheath: across the line a dark edge, then the full colour of the line itself.</summary>
        private static Material Sheath()
        {
            if (_sheath != null) return _sheath;
            try
            {
                _sheathTex = new Texture2D(2, SheathRows, TextureFormat.RGBA32, false) { name = "Swarm bolt", wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear, hideFlags = HideFlags.DontSave };
                for (int y = 0; y < SheathRows; y++)
                {
                    float across = Mathf.Abs((y + 0.5f) / SheathRows * 2f - 1f);
                    float light = across > 0.75f ? 0.06f : 1f, cover = across > 0.9f ? 0.45f : 1f;
                    Color c = new Color(light, light, light, cover);
                    _sheathTex.SetPixel(0, y, c);
                    _sheathTex.SetPixel(1, y, c);
                }
                _sheathTex.Apply(false, true);
                _sheath = Mats.SpriteMat("Swarm bolt", Color.white, _sheathTex);
            }
            catch (System.Exception e)
            {
                Log.Exception("Swarm bolt material", e);
                _sheath = null;
            }
            if (_sheath == null)
            {
                if (!_sheathWarned) Log.Warn("Swarm: the covering material of the chain bolt could not be made. The bolt is drawn as plain light.");
                _sheathWarned = true;
                _sheath = BattleFx.LineMat;
            }
            return _sheath;
        }

        private static LineRenderer Line(ref LineRenderer l, string name, Material mat, int order)
        {
            if (l != null) return l;
            GameObject go = new GameObject(name);
            go.transform.SetParent(_runner != null ? _runner.transform : BattleFx.Root, false);
            l = go.AddComponent<LineRenderer>();
            l.useWorldSpace = true;
            l.positionCount = ArcPoints;
            l.sharedMaterial = mat;
            l.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            l.receiveShadows = false;
            l.numCornerVertices = 0;
            l.numCapVertices = 2;
            l.textureMode = LineTextureMode.Stretch;
            // Thin where it leaves and where it lands, full in between.
            l.widthCurve = new AnimationCurve(new Keyframe(0f, 0.45f), new Keyframe(0.2f, 1f), new Keyframe(0.75f, 0.8f), new Keyframe(1f, 0.3f));
            l.sortingOrder = order;
            return l;
        }

        /// <summary>Lays one bolt from a to b in the shape of its family and returns its slot.</summary>
        private static int Lay(Vector3 a, Vector3 b, WarFamily f, float width, float life, float now)
        {
            float turn = Random.value < 0.5f ? -1f : 1f;
            Vector3 along = b - a;
            float length = along.magnitude;
            Vector3 dir = length > 1e-4f ? along / length : Vector3.forward;
            Vector3 side = Vector3.Cross(dir, Vector3.up);
            side = side.sqrMagnitude > 1e-6f ? side.normalized : Vector3.right;
            for (int k = 0; k < ArcPoints; k++)
            {
                float t = k / (float)(ArcPoints - 1), bow = Mathf.Sin(t * Mathf.PI);
                Vector3 p = Vector3.Lerp(a, b, t);
                switch (f)
                {
                    case WarFamily.Ember: p += Vector3.up * (0.14f * length * bow) + Random.insideUnitSphere * (0.05f * bow); break;
                    case WarFamily.Storm:
                        // Lightning: it mostly turns back at every point, by a different length each time, now and then it runs on.
                        if (Random.value < 0.78f) turn = -turn;
                        p += side * (turn * Random.Range(0.05f, 0.30f) * bow) + Vector3.up * (Random.Range(-0.20f, 0.20f) * bow) + dir * (Random.Range(-0.12f, 0.12f) * bow);
                        break;
                    case WarFamily.Void: p += Vector3.down * (0.12f * bow); break;
                    default: p += side * (k == 4 ? 0.11f : 0f); break;
                }
                _pts[k] = p;
            }
            int i = _nextArc;
            _nextArc = (i + 1) % Arcs;
            LineRenderer l = Line(ref _arc[i], "Swarm arc " + i, Sheath(), 0);
            LineRenderer c = Line(ref _core[i], "Swarm arc core " + i, BattleFx.LineMat, 1);
            l.SetPositions(_pts);
            c.SetPositions(_pts);
            l.enabled = true;
            c.enabled = true;
            _arcBorn[i] = now;
            _arcLife[i] = Mathf.Max(0.02f, life);
            _arcWidth[i] = width;
            _arcHot[i] = BattleFx.Hot(f);
            _arcTint[i] = Strong(f);
            Fade(i, l, 1f);
            return i;
        }

        /// <summary>A bolt stands at full width for the first half of its time, then thins out. The sheath is dimmed as the eye opens at night.</summary>
        private static void Fade(int i, LineRenderer l, float left)
        {
            float hold = left > 0.45f ? 1f : Mathf.Clamp01(left / 0.45f);
            float eye = Mathf.Max(1f, Shader.GetGlobalFloat(IdEye)), dim = 1f / Mathf.Lerp(1f, eye, 0.8f);
            Color t = _arcTint[i];
            t.r *= dim;
            t.g *= dim;
            t.b *= dim;
            t.a = Mathf.Min(1f, hold * 1.5f);
            l.widthMultiplier = _arcWidth[i] * 1.05f * (0.4f + 0.6f * hold);
            l.startColor = t;
            l.endColor = t;
            LineRenderer c = _core[i];
            if (c == null) return;
            Color h = _arcHot[i];
            h.a = hold;
            c.widthMultiplier = _arcWidth[i] * SwarmFeelRules.ChainCore * (0.3f + 0.7f * hold);
            c.startColor = h;
            c.endColor = h;
        }

        private static void HideCore(int i)
        {
            if (i >= 0 && i < Arcs && _core[i] != null) _core[i].enabled = false;
        }

        /// <summary>The small burst on a body the chain reaches: a ring that opens towards where the bolt came from, and splinters.</summary>
        private static void Reached(WarFamily f, Vector3 at, Vector3 dir)
        {
            BattleFx.Ring(f, at, -dir, 0.10f, 0.55f, 0.07f, 0.22f, true);
            BattleFx.Shards(f, at, Vector3.up, 3.4f, 0.9f, 0.06f, 0.3f, BattleFx.Calm ? 2 : 4);
            BattleFx.Motes(f, at, dir, 5f, 0.9f, 0.05f, 0.22f, 4);
        }

        /// <summary>
        /// A blow killed a swarmer and throws it with this flat speed (SwarmFeelRules.Throw). Its burst of pieces comes
        /// where it lands, when it lands. Without a speed it breaks where it stands, at once.
        /// </summary>
        public static void Thrown(Vector3 at, int kind, Vector3 speed)
        {
            Vector3 flat = new Vector3(speed.x, 0f, speed.z);
            if (flat.sqrMagnitude < 0.01f || _breakCount >= Breaks || !SwarmFeelRules.Real(flat.x) || !SwarmFeelRules.Real(flat.z))
            {
                Die(at, kind, speed);
                return;
            }
            _breakAt[_breakCount] = at + flat * SwarmMesh.ThrownSeconds;
            _breakPush[_breakCount] = flat;
            _breakKind[_breakCount] = kind;
            _breakWhen[_breakCount] = Time.time + SwarmMesh.ThrownSeconds;
            _breakCount++;
        }

        /// <summary>Shows the bursts of the bodies that have landed by now.</summary>
        private static void Land(float now)
        {
            for (int i = _breakCount - 1; i >= 0; i--)
            {
                if (_breakWhen[i] > now) continue;
                Vector3 at = _breakAt[i], push = _breakPush[i];
                int kind = _breakKind[i];
                _breakCount--;
                _breakAt[i] = _breakAt[_breakCount];
                _breakPush[i] = _breakPush[_breakCount];
                _breakKind[i] = _breakKind[_breakCount];
                _breakWhen[i] = _breakWhen[_breakCount];
                Die(at, kind, push);
            }
        }

        private static bool Hound(SwarmAgent a)
        {
            return a.Kind == HoundKind && a.Size > 0.01f && a.Dying <= 0f && a.Rise <= 0.01f && a.Frozen <= 0.01f;
        }

        private static readonly Vector3[] PackAt = new Vector3[64];
        private static readonly bool[] PackHound = new bool[64];
        private static readonly int[] PackA = new int[SwarmArcRules.Most], PackB = new int[SwarmArcRules.Most];
        private static int _packTick;

        /// <summary>
        /// Twice a second thin arcs jump between Spark Hounds that run within 5 metres of each other (SwarmArcRules): the pack
        /// is charged. At most eight short bolts at a time, no light.
        /// </summary>
        public static void Pack(SwarmAgent[] agents, int count)
        {
            if (agents == null || count < 2) return;
            float now = Time.time;
            if (now < _packNext) return;
            _packNext = now + Random.Range(0.35f, 0.6f);
            try
            {
                if (!Use()) return;
                if (count > agents.Length) count = agents.Length;
                if (count > PackAt.Length) count = PackAt.Length;
                for (int i = 0; i < count; i++)
                {
                    PackHound[i] = Hound(agents[i]);
                    PackAt[i] = PackHound[i] ? agents[i].Pos : Vector3.zero;
                }
                // Hounds that run close together are a pack: lightning jumps between several pairs at once.
                int pairs = SwarmArcRules.Pick(PackAt, PackHound, count, ++_packTick, PackA, PackB);
                float high = SwarmMesh.Tall[HoundKind] * 0.8f;
                for (int n = 0; n < pairs; n++)
                {
                    SwarmAgent one = agents[PackA[n]], two = agents[PackB[n]];
                    Vector3 from = one.Pos + Vector3.up * (high * one.Size + one.Lift), to = two.Pos + Vector3.up * (high * two.Size + two.Lift);
                    Lay(from, to, WarFamily.Storm, 0.07f, 0.14f, now);
                }
            }
            catch (System.Exception e)
            {
                _faults++;
                if (_faults <= 3) Log.Exception("Swarm pack arc", e);
            }
        }
    }
}
