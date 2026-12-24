using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// The bodies of the four swarmers, near and far, stored as SwarmMesh says. They are made in Blender by
    /// tools/look/blender/swarm_*.py and baked to Resources/Look/Kit/swarm_*.bytes (the format is in SwarmKit.Read.cs).
    /// A body whose file is missing or broken becomes a simple lump of the right size, and one line goes to the log.
    /// How the channels are meant to move a body (the Blender test pictures were bent with exactly this):
    /// a limb corner turns about the x axis through its joint by swing * sin(2 pi (Phase / Stride + moment)) * weight,
    /// where a positive angle carries a foot backwards, and is lifted by its share "along" while -cos of the same is above 0;
    /// a jaw corner with side 0 turns about x (a positive angle drops a jaw that points forward), with side -1 or 1 about y
    /// by side * angle (a positive angle opens it outwards); the iris (head) and the loose stones turn about y through
    /// their joint, the middle of the prism. Skulls are part of the body, so a jaw never leaves its head.
    /// </summary>
    public static partial class SwarmKit
    {
        private static readonly string[] _files = { "swarm_mite", "swarm_hound", "swarm_grasp", "swarm_eye" };
        private static readonly Mesh[] _made = new Mesh[SwarmMesh.Kinds * SwarmMesh.Levels];
        private static readonly SwarmBodyData[][] _data = new SwarmBodyData[SwarmMesh.Kinds][];
        private static readonly int[] _shards = new int[SwarmMesh.Kinds];
        private static bool _warned;

        /// <summary>Forgets every body, so the next play session reads and builds them again.</summary>
        public static void ResetStatics()
        {
            for (int i = 0; i < _made.Length; i++) _made[i] = null;
            for (int i = 0; i < _data.Length; i++) { _data[i] = null; _shards[i] = 0; }
            _warned = false;
        }

        /// <summary>The name of the baked file of a kind in Resources/Look/Kit, without its ending.</summary>
        public static string FileName(int kind)
        {
            return _files[Mathf.Clamp(kind, 0, SwarmMesh.Kinds - 1)];
        }

        /// <summary>How many pieces a body breaks into. Every corner carries a shard number below this.</summary>
        public static int ShardCount(int kind)
        {
            int k = Mathf.Clamp(kind, 0, SwarmMesh.Kinds - 1);
            Load(k);
            return _shards[k];
        }

        /// <summary>The shared body of a kind: level 0 near, 1 far. Never null.</summary>
        public static Mesh Body(int kind, int level)
        {
            int k = Mathf.Clamp(kind, 0, SwarmMesh.Kinds - 1), l = Mathf.Clamp(level, 0, SwarmMesh.Levels - 1), at = k * SwarmMesh.Levels + l;
            if (_made[at] == null) _made[at] = Build(Data(k, l), FileName(k) + (l == 0 ? " near" : " far"));
            return _made[at];
        }

        /// <summary>The corners of a body as they lie in its file (or of the simple lump when the file is missing).</summary>
        public static SwarmBodyData Data(int kind, int level)
        {
            int k = Mathf.Clamp(kind, 0, SwarmMesh.Kinds - 1), l = Mathf.Clamp(level, 0, SwarmMesh.Levels - 1);
            Load(k);
            return _data[k][l];
        }

        private static void Load(int kind)
        {
            if (_data[kind] != null) return;
            SwarmBodyData[] levels = null;
            int shards = 0;
            try
            {
                TextAsset asset = Resources.Load<TextAsset>("Look/Kit/" + _files[kind]);
                if (asset != null)
                {
                    int fileKind;
                    levels = Read(asset.bytes, out fileKind, out shards);
                    if (levels != null && fileKind != kind) levels = null;
                }
            }
            catch (System.Exception e)
            {
                Log.Exception("SwarmKit could not read " + _files[kind], e);
                levels = null;
            }
            if (levels == null)
            {
                if (!_warned) Log.Warn("SwarmKit: Resources/Look/Kit/" + _files[kind] + ".bytes is missing or broken, the swarm is drawn as simple lumps.");
                _warned = true;
                levels = new SwarmBodyData[SwarmMesh.Levels];
                for (int l = 0; l < SwarmMesh.Levels; l++) levels[l] = Fallback(kind, l);
                shards = FallbackShards;
            }
            _shards[kind] = shards;
            _data[kind] = levels;
        }

        private static Mesh Build(SwarmBodyData d, string name)
        {
            int n = d.Points.Length;
            int[] corners = new int[n];
            for (int i = 0; i < n; i++) corners[i] = i;
            Mesh m = new Mesh { name = "Swarm " + name };
            m.SetVertices(d.Points);
            m.SetColors(d.Colours);
            m.SetUVs(0, d.Uv0);
            m.SetUVs(1, d.Uv1);
            m.SetUVs(2, d.Uv2);
            m.SetTriangles(corners, 0);
            if (d.Normals != null && d.Normals.Length == n) m.SetNormals(d.Normals);
            else m.RecalculateNormals();
            m.RecalculateBounds();
            return m;
        }
    }
}
