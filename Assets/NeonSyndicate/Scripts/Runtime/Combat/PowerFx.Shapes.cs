using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// The shapes and surfaces of the crystal powers. With the look on, crystals are the Blender parts of the family (single
    /// crystals and clusters); without it, or when a part is missing, a simple six sided shard with a plain glow stands in.
    /// Every material is made once and kept.
    /// </summary>
    public sealed partial class PowerFx
    {
        private sealed class Shape
        {
            public Mesh Mesh;
            public Material[] Skin;
            public float High;
        }

        private readonly Dictionary<int, Shape> _shapes = new Dictionary<int, Shape>();
        private readonly Material[] _beams = new Material[4];
        private readonly Material[] _soft = new Material[4];
        private Material _dark;
        private Mesh _shard, _needle;
        private int _kind;

        /// <summary>The light of a family.</summary>
        public static Color LightOf(WarFamily f)
        {
            return LookPower.Light(CrystalPowerRules.Key(f));
        }

        /// <summary>The bright line material of a family.</summary>
        public Material Beam(WarFamily f)
        {
            Material m = _beams[(int)f];
            if (m != null) return m;
            m = Laid(BattleFx.LightMat("Power line " + f, new Color(Bright, Bright, Bright, 1f), Tex.PowerLine(f)));
            _beams[(int)f] = m;
            return m;
        }

        /// <summary>How bright the painted light is by day: a little above a white wall in the sun.</summary>
        private const float Bright = 2.1f;

        /// <summary>
        /// Light that lies over the picture instead of being added to it: added light turns white before a bright sky, and at
        /// night it burned out. It follows the eye (LookLight.shader).
        /// </summary>
        internal static Material Laid(Material m)
        {
            if (m == null) return m;
            if (m.HasProperty("_EyeShare")) m.SetFloat("_EyeShare", 0.85f);
            if (m.HasProperty("_EyeShare") && m.HasProperty("_DstBlend")) m.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            return m;
        }

        /// <summary>The flare of a family: cut rays around a small core.</summary>
        public Material Soft(WarFamily f)
        {
            Material m = _soft[(int)f];
            if (m != null) return m;
            m = Laid(BattleFx.LightMat("Power flare " + f, new Color(Bright, Bright, Bright, 1f), Tex.PowerFlare(f)));
            _soft[(int)f] = m;
            return m;
        }

        /// <summary>The near black of a Void sphere.</summary>
        public Material Dark
        {
            get
            {
                if (_dark == null) _dark = Mats.Solid(new Color(0.012f, 0.008f, 0.022f), 0.9f);
                return _dark;
            }
        }

        /// <summary>The lit crystal of a family for things that fly.</summary>
        public Material Shine(WarFamily f)
        {
            Material m = LookPower.Shine(CrystalPowerRules.Key(f));
            return m != null ? m : Mats.Emissive(LightOf(f), 2f);
        }

        /// <summary>A slim splinter one metre long, tip along +Z.</summary>
        public Mesh Needle
        {
            get
            {
                if (_needle == null) _needle = ShardMesh("Power needle", Vector3.forward, 0.075f);
                return _needle;
            }
        }

        private static Mesh ShardMesh(string name, Vector3 up, float thick)
        {
            List<Vector3> p = new List<Vector3>(), n = new List<Vector3>();
            List<int> t = new List<int>();
            LookGear.Shard(p, n, t, Vector3.zero, up, thick, 1f, 0.3f);
            Mesh m = new Mesh { name = name };
            m.SetVertices(p);
            m.SetNormals(n);
            m.SetTriangles(t, 0);
            m.RecalculateBounds();
            return m;
        }

        /// <summary>Gives a pooled crystal the next shape of its family and works out its full size.</summary>
        private void Dress(Growth g, WarFamily f, bool cluster, float height)
        {
            int kinds = f == WarFamily.Void ? 3 : 2;
            _kind = (_kind + 1) % 6;
            Shape s = Get(f, cluster, _kind % kinds);
            g.Filter.sharedMesh = s.Mesh;
            g.Renderer.sharedMaterials = s.Skin;
            g.Full = height / Mathf.Max(0.05f, s.High);
        }

        private Shape Get(WarFamily f, bool cluster, int kind)
        {
            int key = (int)f * 8 + (cluster ? 4 : 0) + kind;
            Shape s;
            if (_shapes.TryGetValue(key, out s) && s.Mesh != null) return s;
            s = LookMats.On ? FromKit(f, (cluster ? "cluster_" : "solo_") + (FirstPart(f) + kind)) : null;
            if (s == null)
            {
                if (_shard == null) _shard = ShardMesh("Power shard", Vector3.up, 0.16f);
                s = new Shape { Mesh = _shard, Skin = new[] { Shine(f) }, High = 1f };
            }
            _shapes[key] = s;
            return s;
        }

        /// <summary>The number of a family's first crystal in the Blender kit.</summary>
        private static int FirstPart(WarFamily f)
        {
            return f == WarFamily.Ember ? 8 : f == WarFamily.Storm ? 4 : f == WarFamily.Glass ? 6 : 1;
        }

        private static Shape FromKit(WarFamily f, string name)
        {
            LookPart part = LookKit.Get(name);
            if (part == null || part.Levels.Length == 0) return null;
            int level = Mathf.Min(1, part.Levels.Length - 1);
            string[] slots = part.Slots[level];
            Material[] skin = new Material[slots.Length];
            // The crystal of Glass is clear, its foot too: as solid stone a pound hid everybody behind it, and the tilted foot lay there like a black plank.
            Material clear = f == WarFamily.Glass ? LookIce.Tall : null;
            for (int i = 0; i < skin.Length; i++) skin[i] = clear != null ? clear : LookMats.FightSurface(name, slots[i], CrystalPowerRules.Key(f));
            return new Shape { Mesh = part.Levels[level], Skin = skin, High = part.Bounds.max.y };
        }
    }
}
