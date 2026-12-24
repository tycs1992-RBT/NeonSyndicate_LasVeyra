using System;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// Fable F4 wayside: the bodies of the four kinds of place on the pavement (calling stone, banker's niche,
    /// apothecary cabinet, market barrow), the signal lantern on its curved arm, and the two brass marks.
    /// </summary>
    public static partial class LookWayside
    {
        /// <summary>
        /// Stands a body at every pavement place that had none (the prompt, the map mark and the sound stay where they
        /// are). They are solid: what he sees as tall as himself he cannot walk through.
        /// </summary>
        public static void Places(CityLayout layout, Transform root)
        {
            if (!On || layout == null || root == null) return;
            Transform all = null;
            foreach (Poi p in layout.Pois)
            {
                string kind = LookWaysideRules.Kind(p.Type);
                if (kind == null) continue;
                if (all == null)
                {
                    all = new GameObject("Wayside Places").transform;
                    all.SetParent(root, false);
                }
                Place(all, kind, p.Id, p.Position, p.Facing);
            }
        }

        private static Transform Place(Transform parent, string kind, int id, Vector3 at, Vector3 facing)
        {
            string part = LookWaysideRules.Part(kind, id);
            LookPart kit = LookKit.Get(part);
            if (kit == null) { Warn(part); return null; }
            facing.y = 0f;
            if (facing.sqrMagnitude < 0.01f) facing = Vector3.forward;
            facing.Normalize();
            // A barrow stands along the pavement, everything else looks at the street. The back is put against the lot line,
            // which lies 0.9 m behind the place (CityLayout), so the person who uses it stands in front of it.
            bool along = kind == "barrow";
            float back = along ? Mathf.Max(-kit.Bounds.min.x, kit.Bounds.max.x) : -kit.Bounds.min.z;
            GameObject go = new GameObject("Place " + part);
            go.transform.SetParent(parent, false);
            go.transform.position = at - facing * Mathf.Max(0f, 0.85f - back);
            go.transform.rotation = Quaternion.LookRotation(facing, Vector3.up) * Quaternion.Euler(0f, along ? 90f : 0f, 0f);
            Transform body = Stand(go.transform, part, LookWaysideRules.Tone(id), at, Layers.World);
            if (body == null) { UnityEngine.Object.Destroy(go); return null; }
            CameraScenery.Note(body.GetChild(0).GetComponent<Renderer>());
            go.layer = Layers.World;
            BoxCollider solid = go.AddComponent<BoxCollider>();
            solid.center = kit.Bounds.center;
            solid.size = Vector3.Scale(kit.Bounds.size, new Vector3(0.88f, 1f, 0.88f));
            return go.transform;
        }

        /// <summary>
        /// A signal: stone foot, iron stem with brass knops, a curved arm and a crystal lantern in a brass ring. The three
        /// stones go into the caller's lamp mesh exactly where the old three crystals went (slots group, group + 1,
        /// group + 2: ember, gold, teal from the top), so the traffic lights light them as they always did.
        /// False when the old signal has to be built.
        /// </summary>
        public static bool Signal(Func<Vector3, Material, MeshBuilder> get, MeshBuilder lamps, Vector3 pole, Vector3 armDir, Vector3 face, float armLength, float poleHeight, int group)
        {
            if (!On || get == null || lamps == null) return false;
            GearPart lantern = LookGear.Get("way_signal", 0);
            if (lantern == null) { Warn("way_signal"); return false; }
            Vector3 up = Vector3.up;
            MeshBuilder stone = get(pole, Mats.Concrete), iron = get(pole, Mats.DarkMetal), brass = get(pole, Mats.Chrome);
            stone.Box(0, pole + up * 0.08f, new Vector3(0.56f, 0.16f, 0.56f), Quaternion.identity, UVMode.Unit);
            stone.Cylinder(0, pole + up * 0.16f, 0.27f, 0.21f, 0.34f, 8, Quaternion.identity, false);
            stone.Cylinder(0, pole + up * 0.50f, 0.24f, 0.12f, 0.08f, 8, Quaternion.identity, true);
            iron.Cylinder(0, pole + up * 0.58f, 0.085f, 0.065f, poleHeight - 0.58f, 6, Quaternion.identity, false);
            float[] knops = { 0.58f, 2.36f, 4.36f, poleHeight - 0.09f };
            for (int i = 0; i < knops.Length; i++) brass.Cylinder(0, pole + up * knops[i], 0.12f, 0.12f, 0.08f, 8, Quaternion.identity, true);
            brass.Cylinder(0, pole + up * poleHeight, 0.10f, 0.02f, 0.22f, 6, Quaternion.identity, true);
            const int steps = 8;
            Vector3 last = pole;
            for (int i = 0; i <= steps; i++)
            {
                Vector2 a = LookWaysideRules.Arm(i / (float)steps, armLength, poleHeight);
                Vector3 p = pole + armDir * a.x + up * a.y;
                if (i > 0) iron.Limb(0, last, p, 0.055f, 5);
                if (i == 2) iron.Limb(0, pole + up * (poleHeight - 1.1f) + armDir * 0.07f, p, 0.035f, 4);
                last = p;
            }
            brass.Cylinder(0, last - up * 0.05f, 0.075f, 0.075f, 0.10f, 6, Quaternion.identity, true);
            // The lantern hangs where the old head was; its lit side looks the way the old crystals looked.
            Vector3 head = pole + up * (poleHeight - LookWaysideRules.LanternDrop) + armDir * armLength;
            Matrix4x4 m = Matrix4x4.TRS(head, Quaternion.LookRotation(face, up), Vector3.one * LookWaysideRules.LanternScale);
            int n = lantern.Slots.Length;
            int[] toLamps = new int[n], toIron = new int[n], toBrass = new int[n];
            for (int s = 0; s < n; s++)
            {
                string slot = lantern.Slots[s];
                toLamps[s] = slot == "sig0" ? group : slot == "sig1" ? group + 1 : slot == "sig2" ? group + 2 : -1;
                toIron[s] = slot == "iron" ? 0 : -1;
                toBrass[s] = slot == "gild" ? 0 : -1;
            }
            lamps.AddPart(lantern.Points, lantern.Normals, lantern.Uv, lantern.Shade, lantern.Faces, toLamps, m);
            iron.AddPart(lantern.Points, lantern.Normals, lantern.Uv, lantern.Shade, lantern.Faces, toIron, m);
            brass.AddPart(lantern.Points, lantern.Normals, lantern.Uv, lantern.Shade, lantern.Faces, toBrass, m);
            return true;
        }

        /// <summary>Worn brass for the lip of a ramp and the like, or the old paint when the look is off.</summary>
        public static Material Lip(Material old) { return On ? Mats.Chrome : old; }

        /// <summary>
        /// A landing place on a roof: an inlaid brass rose of eight points in a rim, no letter. side is the side of the
        /// square pad, y the height the old paint lay at. False when the old mark has to be drawn.
        /// </summary>
        public static bool LandingRose(MeshBuilder brass, float x, float z, float side, float y)
        {
            if (!On || brass == null) return false;
            System.Collections.Generic.List<Vector2> rose = LookWaysideRules.Rose();
            float r = side * 0.46f;
            for (int i = 0; i + 2 < rose.Count; i += 3)
            {
                Vector2 a = rose[i], b = rose[i + 1], c = rose[i + 2];
                brass.Triangle(0, new Vector3(x + a.x * r, y, z + a.y * r), new Vector3(x + b.x * r, y, z + b.y * r), new Vector3(x + c.x * r, y, z + c.y * r), Vector3.up, a, b, c);
            }
            return true;
        }
    }
}
