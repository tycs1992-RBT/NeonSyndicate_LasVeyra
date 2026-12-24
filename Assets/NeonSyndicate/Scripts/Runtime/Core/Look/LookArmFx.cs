using System;
using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// Look Revamp: the short lived light and stone of the arm weapons: bolts that jump from enemy to enemy, crystals that
    /// break out of the ground along a line, and the pane of ice that flies. Everything is pooled and has no colliders.
    /// </summary>
    public sealed class LookArmFx : MonoBehaviour
    {
        private const int Bolts = 10, Spikes = 18;

        private struct Bolt
        {
            public LineRenderer Line;
            public Vector3 A, B;
            public float Age, Life, Width, Wild, Next;
        }

        private struct Spike
        {
            public Transform Root;
            public MeshFilter Filter;
            public MeshRenderer Render;
            public float Age, Life, Size;
        }

        private static LookArmFx _live;
        private static Material _bolt;
        private static readonly Material[] Streaks = new Material[4];
        private static readonly Dictionary<string, Material[]> Skins = new Dictionary<string, Material[]>(StringComparer.Ordinal);

        private readonly Bolt[] _bolts = new Bolt[Bolts];
        private readonly Spike[] _spikes = new Spike[Spikes];
        private int _nextBolt, _nextSpike;

        /// <summary>Forgets the pool and the materials.</summary>
        public static void ResetStatics()
        {
            _live = null;
            _bolt = null;
            for (int i = 0; i < Streaks.Length; i++) Streaks[i] = null;
            Skins.Clear();
        }

        private static LookArmFx Live
        {
            get
            {
                if (_live == null) _live = new GameObject("Look arm effects").AddComponent<LookArmFx>();
                return _live;
            }
        }

        /// <summary>The streak behind a cut, in the light of the form's family.</summary>
        public static Material Streak(WarFamily family)
        {
            int i = (int)family;
            if (Streaks[i] == null)
            {
                Color c = family == WarFamily.Ember ? new Color(1.7f, 0.42f, 0.08f, 1f) : family == WarFamily.Storm ? new Color(0.30f, 1.55f, 1.70f, 1f)
                    : family == WarFamily.Void ? new Color(0.85f, 0.26f, 1.90f, 1f) : new Color(0.70f, 1.25f, 1.70f, 1f);
                Streaks[i] = BattleFx.LightMat("Look arm streak " + family, c, Tex.SoftDot());
            }
            return Streaks[i];
        }

        /// <summary>A thin line of lightning with this many points.</summary>
        public static LineRenderer Line(Transform parent, int points)
        {
            if (_bolt == null)
            {
                // Laid over the picture at about twice a white wall, deep teal: added light came out plain white by day.
                _bolt = BattleFx.LightMat("Look arm bolt", new Color(0.05f, 1.4f, 1.26f, 1f), null);
                if (_bolt.HasProperty("_DstBlend")) _bolt.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            }
            GameObject go = new GameObject("Bolt");
            go.transform.SetParent(parent, false);
            LineRenderer line = go.AddComponent<LineRenderer>();
            line.useWorldSpace = true;
            line.positionCount = points;
            line.sharedMaterial = _bolt;
            line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            line.receiveShadows = false;
            line.widthCurve = new AnimationCurve(new Keyframe(0f, 1f), new Keyframe(1f, 0.55f));
            return line;
        }

        /// <summary>Gives a line a new random zigzag between two points.</summary>
        public static void Zigzag(LineRenderer line, Vector3 a, Vector3 b, float wild)
        {
            int n = line.positionCount;
            for (int i = 0; i < n; i++)
            {
                float f = i / (float)(n - 1);
                line.SetPosition(i, Vector3.Lerp(a, b, f) + UnityEngine.Random.insideUnitSphere * (wild * Mathf.Sin(f * Mathf.PI)));
            }
        }

        /// <summary>Lightning between two points for a moment.</summary>
        public static void Strike(Vector3 a, Vector3 b, float width, float life)
        {
            LookArmFx fx = Live;
            int i = fx._nextBolt;
            fx._nextBolt = (i + 1) % Bolts;
            Bolt bolt = fx._bolts[i];
            if (bolt.Line == null) bolt.Line = Line(fx.transform, 14);
            bolt.A = a;
            bolt.B = b;
            bolt.Age = 0f;
            bolt.Life = life;
            bolt.Width = width;
            bolt.Wild = Mathf.Clamp(Vector3.Distance(a, b) * 0.035f, 0.08f, 0.55f);
            bolt.Next = 0f;
            bolt.Line.enabled = true;
            bolt.Line.widthMultiplier = width;
            Zigzag(bolt.Line, a, b, bolt.Wild);
            fx._bolts[i] = bolt;
        }

        /// <summary>A crystal of a family breaks out of the ground, holds for a blink and shrinks away.</summary>
        public static void Rise(Vector3 ground, Vector3 lean, string family, float size, float life)
        {
            string name = family == "ember" ? "solo_8" : family == "storm" ? "solo_4" : family == "glass" ? "solo_6" : "solo_1";
            LookPart part = LookMats.On ? LookKit.Get(name) : null;
            if (part == null || part.Levels.Length == 0)
            {
                if (Game.Fx != null) Game.Fx.CrystalBurst(ground + Vector3.up * 0.3f, LookPower.Light(family), 6, 2f);
                return;
            }
            int level = Mathf.Min(1, part.Levels.Length - 1);
            Material[] mats;
            if (!Skins.TryGetValue(name, out mats) || mats.Length == 0 || mats[0] == null)
            {
                mats = new Material[part.Slots[level].Length];
                for (int s = 0; s < mats.Length; s++) mats[s] = LookMats.FightSurface(name, part.Slots[level][s], family);
                Skins[name] = mats;
            }
            LookArmFx fx = Live;
            int i = fx._nextSpike;
            fx._nextSpike = (i + 1) % Spikes;
            Spike spike = fx._spikes[i];
            if (spike.Root == null)
            {
                GameObject go = new GameObject("Spike");
                go.transform.SetParent(fx.transform, false);
                spike.Root = go.transform;
                spike.Filter = go.AddComponent<MeshFilter>();
                spike.Render = go.AddComponent<MeshRenderer>();
            }
            spike.Filter.sharedMesh = part.Levels[level];
            spike.Render.sharedMaterials = mats;
            spike.Render.enabled = true;
            spike.Age = 0f;
            spike.Life = life;
            spike.Size = size / Mathf.Max(0.05f, part.Bounds.max.y);
            spike.Root.SetPositionAndRotation(ground - Vector3.up * 0.05f, Quaternion.FromToRotation(Vector3.up, (Vector3.up + lean).normalized) * Quaternion.Euler(0f, UnityEngine.Random.value * 360f, 0f));
            spike.Root.localScale = Vector3.one * 0.001f;
            fx._spikes[i] = spike;
        }

        /// <summary>The pane of ice that is thrown, or a plain glowing plate when its part is missing.</summary>
        public static GameObject Disc()
        {
            GameObject go = LookArmShape.Hang(LookArmRules.Disc, null, false);
            if (go != null) return go;
            go = Shapes.MeshObject("Look arm disc", Shapes.CylinderMesh, new[] { Mats.Emissive(new Color(0.65f, 0.90f, 1f), 0.8f) }, null, false);
            go.transform.localScale = new Vector3(0.8f, 0.03f, 0.8f);
            return go;
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            for (int i = 0; i < Bolts; i++)
            {
                if (_bolts[i].Line == null || !_bolts[i].Line.enabled) continue;
                Bolt b = _bolts[i];
                b.Age += dt;
                float left = 1f - b.Age / b.Life;
                if (left <= 0f) b.Line.enabled = false;
                else
                {
                    b.Line.widthMultiplier = b.Width * left;
                    if (b.Age >= b.Next)
                    {
                        b.Next = b.Age + 0.04f;
                        Zigzag(b.Line, b.A, b.B, b.Wild);
                    }
                }
                _bolts[i] = b;
            }
            for (int i = 0; i < Spikes; i++)
            {
                if (_spikes[i].Root == null || !_spikes[i].Render.enabled) continue;
                Spike s = _spikes[i];
                s.Age += dt;
                if (s.Age >= s.Life) s.Render.enabled = false;
                else
                {
                    float up = ArmRules.Piece(s.Age, 0f, 0.10f), gone = Mathf.Clamp01((s.Age - s.Life * 0.6f) / (s.Life * 0.4f));
                    s.Root.localScale = Vector3.one * Mathf.Max(0.001f, s.Size * up * (1f - gone * gone));
                }
                _spikes[i] = s;
            }
        }
    }
}
