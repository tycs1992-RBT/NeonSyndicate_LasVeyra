using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// The crystals and stones the home base is dressed with: real objects made from the Blender kit, so they can grow,
    /// shrink and go dark. Where the kit cannot be drawn (Low graphics, Built-in pipeline) plain glowing prisms stand in.
    /// </summary>
    public static class HearthLook
    {
        /// <summary>One crystal of a family. Pick varies the shape, height is in metres, a cluster is wider than a solo stone.</summary>
        public static Transform Crystal(Transform parent, string family, int pick, Vector3 at, Quaternion turn, float height, bool cluster)
        {
            int first = family == "ember" ? 8 : family == "storm" ? 4 : family == "glass" ? 6 : 1, kinds = family == "void" ? 3 : 2;
            string name = (cluster ? "cluster_" : "solo_") + (first + Mathf.Abs(pick) % kinds);
            LookPart part = LookKit.On ? LookKit.Get(name) : null;
            GameObject go;
            float full = 1f;
            if (part != null && part.Levels.Length > 0)
            {
                int level = Mathf.Min(1, part.Levels.Length - 1);
                string[] slots = part.Slots[level];
                Material[] mats = new Material[slots.Length];
                for (int i = 0; i < mats.Length; i++) mats[i] = LookKit.Surface(name, slots[i], family);
                go = Shapes.MeshObject("Home crystal", part.Levels[level], mats, parent, height > 1.4f);
                full = Mathf.Max(0.05f, part.Bounds.max.y);
                go.transform.localScale = Vector3.one * (height / full);
            }
            else
            {
                go = new GameObject("Home crystal");
                go.transform.SetParent(parent, false);
                GameObject stone = Shapes.Box("Prism", go.transform, new Vector3(0f, 0.5f, 0f), new Vector3(0.2f, 1f, 0.2f), Mats.Emissive(LookPower.Light(family), 1.1f), false);
                stone.transform.localRotation = Quaternion.Euler(0f, 45f, 0f);
                go.transform.localScale = Vector3.one * height;
            }
            go.transform.localPosition = at;
            go.transform.localRotation = turn;
            return go.transform;
        }

        /// <summary>A small stone foot for something to stand on.</summary>
        public static void Foot(Transform parent, Vector3 at, float size)
        {
            Matrix4x4 m = parent.localToWorldMatrix * Matrix4x4.TRS(at, Quaternion.identity, new Vector3(size, size * 0.9f, size));
            if (LookField.Add("merlon", "pale", m, parent)) return;
            Shapes.Box("Foot", parent, at + Vector3.up * (size * 0.45f), new Vector3(size, size * 0.9f, size), Mats.Concrete, false);
        }

        /// <summary>A soft light without shadows (lights are few: one per module at most).</summary>
        public static Light Lamp(Transform parent, Vector3 at, Color c, float range, float strength)
        {
            GameObject go = new GameObject("Home light");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = at;
            Light l = go.AddComponent<Light>();
            l.type = LightType.Point;
            l.color = c;
            l.range = range;
            l.intensity = strength;
            l.shadows = LightShadows.None;
            l.bounceIntensity = 0f;
            return l;
        }

        /// <summary>A flat ring of light on the ground (the same markers the rest of the game uses).</summary>
        public static Transform Disc(Transform parent, Vector3 at, float radius, Color c, float alpha)
        {
            GameObject go = Shapes.MeshObject("Home disc", Shapes.CylinderMesh, new[] { Mats.Marker(new Color(c.r, c.g, c.b, alpha)) }, parent, false);
            go.transform.localPosition = at;
            go.transform.localScale = new Vector3(radius * 2f, 0.03f, radius * 2f);
            return go.transform;
        }
    }
}
