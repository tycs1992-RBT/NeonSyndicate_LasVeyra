using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// Look Revamp, sprint F2: the looks of the twelve named gauntlets, the trophies of the horde bosses. A named one is a
    /// head of its own (Resources/Look/Kit/named_*.bytes) that takes the place of the weapon of its form on whichever arm
    /// wears that form: the same grip, reach and hit points, the roots and bracer of the form under it. An ordinary loot
    /// gauntlet only gets a thin ring at the wrist in the colour of its rarity. Everything is taken off again the moment
    /// the arm changes. The living crystal and the light of the rules are drawn in LookArmNamed.Draw.cs.
    /// </summary>
    public static partial class LookArmNamed
    {
        /// <summary>What this file hung on one arm.</summary>
        private sealed class ArmSkin
        {
            public bool Left, Built;
            public int Named = -1, Rarity = -1, Sign;
            public float Scale = 1f, Next;
            public Transform Forearm, Hand, Stand, Other, Twin, Ring, Loose;
            public Transform[] Heads;
            public NamedHead[] Table;
            public readonly List<Renderer> Hidden = new List<Renderer>();
        }

        /// <summary>One pair of arms that is dressed, or one show piece that stands in the world.</summary>
        private sealed class Wearer
        {
            public LookArms Arms;
            public Transform Show;
            public bool IsShow;
            public ArmKind Form;
            public int Named = -1, Rarity = -1;
            public readonly ArmSkin R = new ArmSkin(), L = new ArmSkin { Left = true };
        }

        private static readonly List<Wearer> Wearers = new List<Wearer>();
        private static readonly Dictionary<string, Material> Skins = new Dictionary<string, Material>();
        private static readonly List<MeshRenderer> Found = new List<MeshRenderer>();
        private static readonly Material[] RingMats = new Material[6];
        private static Mesh _ringMesh;

        /// <summary>Forgets everything (the objects went with the scene).</summary>
        public static void ResetStatics()
        {
            Wearers.Clear();
            Skins.Clear();
            Found.Clear();
            for (int i = 0; i < RingMats.Length; i++) RingMats[i] = null;
            _ringMesh = null;
            ResetDraw();
        }

        /// <summary>
        /// Says what the arm that wears a form looks like from now on: named 0 to 11 puts the trophy head on it, named -1
        /// leaves the ordinary form with a ring of its rarity (0 Common to 5 Mythic), rarity -1 takes everything off.
        /// </summary>
        public static void Dress(LookArms arms, ArmKind form, int named, int rarity)
        {
            if (arms == null) return;
            Wearer w = null;
            for (int i = 0; i < Wearers.Count; i++) if (!Wearers[i].IsShow && Wearers[i].Arms == arms && Wearers[i].Form == form) w = Wearers[i];
            if (rarity < 0)
            {
                if (w == null) return;
                Strip(w.R);
                Strip(w.L);
                Wearers.Remove(w);
                return;
            }
            if (w == null)
            {
                w = new Wearer { Arms = arms };
                Wearers.Add(w);
            }
            w.Form = form;
            w.Named = LookArmNamedRules.Valid(named) ? named : -1;
            w.Rarity = Mathf.Min(rarity, RingMats.Length - 1);
            Runner();
        }

        /// <summary>
        /// Stands one named gauntlet alone in the world for a picture, on a plain arm that points up, fully grown; 12 stands
        /// all twelve in a row 1.4 m apart. Destroy the object that comes back to take it away again.
        /// </summary>
        public static GameObject Show(Vector3 at, int named)
        {
            if (named >= LookArmNamedRules.Count)
            {
                GameObject row = new GameObject("Named show row");
                row.transform.position = at;
                for (int i = 0; i < LookArmNamedRules.Count; i++)
                {
                    GameObject one = Show(at + LookArmNamedRules.ShowOffset(i, LookArmNamedRules.Count), i);
                    if (one != null) one.transform.SetParent(row.transform, true);
                }
                return row;
            }
            if (!LookArmNamedRules.Valid(named)) return null;
            GameObject holder = new GameObject("Named show " + named);
            holder.transform.position = at + Vector3.up * 0.9f;
            Transform forearm = new GameObject("Forearm").transform, hand = new GameObject("Hand").transform, other = new GameObject("Other").transform, stand = new GameObject("Stand").transform;
            forearm.SetParent(holder.transform, false);
            forearm.localRotation = Quaternion.Euler(0f, 0f, 180f) * Quaternion.Euler(0f, 90f, 0f);
            hand.SetParent(forearm, false);
            hand.localPosition = new Vector3(0f, -LookArmRules.ArmLength, 0f);
            other.SetParent(holder.transform, false);
            other.localPosition = new Vector3(0f, -5000f, 0f);
            stand.SetParent(holder.transform, false);
            stand.localPosition = new Vector3(0f, 0.1f, -0.9f);
            GameObject sleeve = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            Collider col = sleeve.GetComponent<Collider>();
            if (col != null) Object.Destroy(col);
            sleeve.transform.SetParent(forearm, false);
            sleeve.transform.localPosition = new Vector3(0f, -LookArmRules.ArmLength * 0.5f, 0f);
            sleeve.transform.localScale = new Vector3(0.10f, LookArmRules.ArmLength * 0.5f, 0.10f);
            sleeve.GetComponent<MeshRenderer>().sharedMaterial = Skin("n_coal");
            try
            {
                LookArmShape plain = new LookArmShape((ArmKind)named, forearm, hand, stand, LookArmRules.MadeFor, false);
                plain.Pose(1f, named == 3 ? 1f : 0f, 0f, 0f);
            }
            catch (System.Exception e) { Log.Warn("Named show: the ordinary form could not be built (" + e.Message + ")."); }
            Wearer w = new Wearer { Show = holder.transform, IsShow = true, Form = (ArmKind)named, Named = named, Rarity = (int)Rarity.Legendary };
            Build(w.R, named, w.Rarity, forearm, hand, stand, other, 1f, true);
            string end = LookArmNamedRules.LooseEnd(named);
            if (end != null)
            {
                GameObject loose = Hang(end, holder.transform);
                if (loose != null)
                {
                    loose.transform.localPosition = new Vector3(0.45f, -0.2f, 0f);
                    loose.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f);
                }
            }
            Wearers.Add(w);
            Runner();
            return holder;
        }

        /// <summary>Looks after one arm of a wearer: builds, hides, poses or takes off.</summary>
        private static void Side(Wearer w, ArmSkin a)
        {
            ArmKind kind = w.Form;
            float growth = 0f, pane = 0f;
            HumanoidRig rig = w.Arms.Rig;
            Transform forearm = rig == null ? null : a.Left ? rig.ForearmL : rig.ForearmR;
            bool worn = forearm != null && w.Arms.isActiveAndEnabled && w.Arms.Worn(a.Left, out kind, out growth, out pane) && kind == w.Form;
            if (!worn)
            {
                if (a.Built) Strip(a);
                return;
            }
            if (a.Built && (a.Named != w.Named || a.Rarity != w.Rarity || a.Forearm != forearm)) Strip(a);
            if (!a.Built)
            {
                Transform stand = w.Arms.transform.Find(a.Left ? "Stand Left" : "Stand Right");
                Build(a, w.Named, w.Rarity, forearm, a.Left ? rig.HandL : rig.HandR, stand, a.Left ? rig.HandR : rig.HandL, Mathf.Max(0.3f, rig.Scale) / LookArmRules.MadeFor, false);
            }
            int form = (int)w.Form;
            if ((form == 9 && w.Arms.SpearOut) || (form == 11 && w.Arms.FansOut)) growth = Mathf.Min(growth, 0.45f);
            float twin = w.Arms.Want > 0.9f && !w.Arms.FansOut ? growth : 0f;
            int sign = Sign(a, w.Arms.transform);
            if (sign != a.Sign || (a.Hidden.Count > 0 && a.Hidden[0] == null) || (a.Named >= 0 && (a.Hidden.Count == 0 || (a.Loose == null && LookArmNamedRules.LooseEnd(a.Named) != null)) && Time.unscaledTime > a.Next))
            {
                Hide(a, w.Arms.transform);
                a.Sign = Sign(a, w.Arms.transform);
                a.Next = Time.unscaledTime + 0.5f;
            }
            Pose(a, growth, pane, twin);
        }

        /// <summary>A number that changes when the ordinary arm was built again (a new level of mastery, a grown core).</summary>
        private static int Sign(ArmSkin a, Transform arms)
        {
            int n = a.Forearm != null ? a.Forearm.childCount : 0;
            if (a.Hand != null) n += a.Hand.childCount * 31;
            if (a.Stand != null) n += a.Stand.childCount * 961;
            if (a.Other != null) n += a.Other.childCount * 29791;
            if (arms != null) n += arms.childCount * 7;
            return n;
        }

        private static void Build(ArmSkin a, int named, int rarity, Transform forearm, Transform hand, Transform stand, Transform other, float scale, bool ringed)
        {
            a.Named = named; a.Rarity = rarity; a.Forearm = forearm; a.Hand = hand; a.Stand = stand; a.Other = other; a.Scale = scale;
            a.Built = true;
            a.Sign = -1;
            if (named >= 0)
            {
                a.Table = LookArmNamedRules.Heads(named);
                a.Heads = new Transform[a.Table.Length];
                for (int i = 0; i < a.Table.Length; i++)
                {
                    NamedHead h = a.Table[i];
                    bool onStand = h.Bone == ArmBone.Stand;
                    Transform on = h.Bone == ArmBone.Forearm ? forearm : h.Bone == ArmBone.Hand ? hand : stand;
                    GameObject go = on == null ? null : Hang(h.Part, on);
                    if (go == null) continue;
                    go.transform.localPosition = new Vector3(a.Left && !onStand ? -h.At.x : h.At.x, h.At.y, h.At.z) * scale;
                    go.SetActive(false);
                    a.Heads[i] = go.transform;
                }
                if (named == 11 && other != null)
                {
                    GameObject go = Hang(a.Table[0].Part, other);
                    if (go != null)
                    {
                        go.transform.localPosition = new Vector3(a.Left ? a.Table[0].At.x : -a.Table[0].At.x, a.Table[0].At.y, a.Table[0].At.z) * scale;
                        go.SetActive(false);
                        a.Twin = go.transform;
                    }
                }
            }
            // On his own arms the gauntlet shows the rarity itself (LookGlove): the ring is only for the row of pictures.
            if (ringed && rarity >= 0 && forearm != null)
            {
                GameObject ring = Shapes.MeshObject("Look named ring", RingMesh(), new[] { RingMat(rarity) }, forearm, false);
                ring.layer = forearm.gameObject.layer;
                ring.transform.localPosition = new Vector3(0f, -LookArmNamedRules.RingAlong * scale, 0f);
                ring.transform.localScale = Vector3.one * scale;
                a.Ring = ring.transform;
            }
        }

        /// <summary>Switches the parts of the ordinary form off that the named head stands in for, and swaps the end of its chain.</summary>
        private static void Hide(ArmSkin a, Transform arms)
        {
            a.Hidden.Clear();
            if (a.Named < 0) return;
            string[] names = LookArmNamedRules.Hidden(a.Named);
            Scan(a.Forearm, names, a.Hidden);
            Scan(a.Hand, names, a.Hidden);
            Scan(a.Stand, names, a.Hidden);
            if (a.Named == 11) Scan(a.Other, names, a.Hidden);
            string end = LookArmNamedRules.LooseEnd(a.Named);
            if (end == null || arms == null) return;
            string usual = a.Named == 5 ? "Look arm_whip_tip" : "Look arm_hook_head";
            Transform tip = null;
            for (int i = 0; i < arms.childCount && tip == null; i++)
            {
                Transform c = arms.GetChild(i);
                tip = c.name == usual ? c : c.Find(usual);
            }
            if (tip == null) return;
            if (a.Loose != null && a.Loose.parent != tip) { Object.Destroy(a.Loose.gameObject); a.Loose = null; }
            for (int i = 0; i < tip.childCount; i++)
            {
                Transform c = tip.GetChild(i);
                MeshRenderer r = c == a.Loose ? null : c.GetComponent<MeshRenderer>();
                if (r == null) continue;
                r.enabled = false;
                a.Hidden.Add(r);
            }
            if (a.Loose == null)
            {
                GameObject go = Hang(end, tip);
                if (go != null) a.Loose = go.transform;
            }
        }

        private static void Scan(Transform bone, string[] names, List<Renderer> into)
        {
            if (bone == null) return;
            for (int i = 0; i < bone.childCount; i++)
            {
                Transform c = bone.GetChild(i);
                string n = c.name;
                if (n.Length < 6 || n[0] != 'L' || n[4] != ' ') continue;
                bool hit = false;
                for (int j = 0; j < names.Length && !hit; j++) hit = n.Length == names[j].Length + 5 && n.EndsWith(names[j], System.StringComparison.Ordinal);
                if (!hit) continue;
                c.GetComponentsInChildren<MeshRenderer>(true, Found);
                for (int k = 0; k < Found.Count; k++)
                {
                    Found[k].enabled = false;
                    into.Add(Found[k]);
                }
            }
            Found.Clear();
        }

        private static void Pose(ArmSkin a, float growth, float pane, float twin)
        {
            for (int i = 0; a.Heads != null && i < a.Heads.Length; i++)
            {
                Transform t = a.Heads[i];
                if (t == null) continue;
                bool onStand = a.Table[i].Bone == ArmBone.Stand;
                Vector3 size = LookArmNamedRules.Size(a.Table[i], onStand ? pane : growth) * a.Scale;
                Place(t, size, a.Left && !onStand);
                if (i == 0 && size.y > 0.6f * a.Scale) Alive(t, a.Named, a.Scale);
            }
            if (a.Twin != null && a.Table != null) Place(a.Twin, LookArmNamedRules.Size(a.Table[0], twin) * (a.Scale * LookArmNamedRules.TwinSize), !a.Left);
        }

        private static void Place(Transform t, Vector3 size, bool mirror)
        {
            bool on = size.y > 0.001f;
            if (t.gameObject.activeSelf != on) t.gameObject.SetActive(on);
            if (on) t.localScale = new Vector3(mirror ? -size.x : size.x, size.y, size.z);
        }

        /// <summary>Takes everything this file hung on an arm off again and shows the ordinary parts as they were.</summary>
        private static void Strip(ArmSkin a)
        {
            for (int i = 0; i < a.Hidden.Count; i++) if (a.Hidden[i] != null) a.Hidden[i].enabled = true;
            a.Hidden.Clear();
            for (int i = 0; a.Heads != null && i < a.Heads.Length; i++) if (a.Heads[i] != null) Object.Destroy(a.Heads[i].gameObject);
            if (a.Twin != null) Object.Destroy(a.Twin.gameObject);
            if (a.Ring != null) Object.Destroy(a.Ring.gameObject);
            if (a.Loose != null) Object.Destroy(a.Loose.gameObject);
            a.Heads = null; a.Table = null; a.Twin = null; a.Ring = null; a.Loose = null;
            a.Forearm = null; a.Hand = null; a.Stand = null; a.Other = null;
            a.Built = false; a.Named = -1; a.Rarity = -1;
        }

        /// <summary>Hangs one part of the kit on a bone, in three levels of detail, in the surfaces of the named gauntlets.</summary>
        private static GameObject Hang(string part, Transform parent)
        {
            if (parent == null || LookGear.Get(part, 0) == null) return null;
            GameObject root = new GameObject("Look " + part);
            root.layer = parent.gameObject.layer;
            root.transform.SetParent(parent, false);
            LOD[] lods = new LOD[3];
            for (int l = 0; l < lods.Length; l++)
            {
                string[] slots = LookGear.Get(part, l).Slots;
                Material[] mats = new Material[slots.Length];
                for (int s = 0; s < slots.Length; s++) mats[s] = Skin(slots[s]);
                GameObject go = Shapes.MeshObject(part + " " + l, LookGear.Solid(part, l), mats, root.transform, l < 2);
                go.layer = root.layer;
                lods[l] = new LOD(l == 0 ? 0.030f : l == 1 ? 0.010f : 0.0012f, new Renderer[] { go.GetComponent<MeshRenderer>() });
            }
            LODGroup group = root.AddComponent<LODGroup>();
            group.SetLODs(lods);
            group.RecalculateBounds();
            return root;
        }

        /// <summary>The surface of a slot: the worked metal, bone, stone and clean crystal of the trophies, or the crystal of the form.</summary>
        private static Material Skin(string slot)
        {
            if (slot.Length < 3 || slot[0] != 'n' || slot[1] != '_') return LookArmShape.Skin(slot);
            Material m;
            string key = slot + (LookMats.On ? "+" : "-");
            if (Skins.TryGetValue(key, out m) && m != null) return m;
            m = LookMats.On ? Fine(slot) : null;
            if (m == null) m = Plain(slot);
            Skins[key] = m;
            return m;
        }

        private static Material Fine(string slot)
        {
            switch (slot)
            {
                case "n_iron": return LookGear.Worn("dark", new Color(0.10f, 0.095f, 0.09f));
                case "n_coal": return LookGear.Worn("dark", new Color(0.045f, 0.038f, 0.036f));
                case "n_stone": return LookGear.Worn("canvas", new Color(0.21f, 0.19f, 0.175f));
                case "n_bronze": return LookGear.Worn("brass", new Color(0.50f, 0.34f, 0.16f));
                case "n_copper": return LookGear.Worn("brass", new Color(0.46f, 0.22f, 0.12f));
                case "n_gilt": return LookGear.Worn("gild", new Color(0.95f, 0.72f, 0.25f));
                case "n_wire": return LookGear.Worn("steel", new Color(0.09f, 0.36f, 0.40f));
                case "n_bone": return LookGear.Worn("paint", new Color(0.78f, 0.72f, 0.58f));
                case "n_dawn": return Gem("Named dawn", new Color(1f, 0.70f, 0.28f), new Color(0.75f, 0.20f, 0.03f), new Color(2.0f, 1.0f, 0.3f), 0.05f);
                case "n_cloud": return Gem("Named cloud", new Color(0.045f, 0.085f, 0.105f), new Color(0.008f, 0.016f, 0.024f), new Color(0.05f, 0.32f, 0.40f), 0.45f);
                case "n_milk": return Gem("Named milk", new Color(0.56f, 0.73f, 0.83f), new Color(0.12f, 0.30f, 0.45f), new Color(0.10f, 0.25f, 0.35f), 0.85f);
                case "n_eye": return Gem("Named eye", new Color(0.05f, 0.08f, 0.46f), new Color(0.01f, 0.01f, 0.15f), new Color(0.2f, 0.5f, 1.6f), 0.05f);
                case "n_mirror": return Gem("Named mirror", new Color(0.10f, 0.32f, 0.44f), new Color(0.01f, 0.05f, 0.12f), new Color(0.12f, 0.55f, 0.75f), 0.10f);
                default: return null;
            }
        }

        private static Material Gem(string name, Color body, Color deep, Color glow, float cloudy)
        {
            Material m = LookMats.Crystal(name, body, deep, glow, cloudy);
            if (m != null && m.HasProperty("_Scale")) m.SetFloat("_Scale", 0.075f);
            return m;
        }

        private static Material Plain(string slot)
        {
            switch (slot)
            {
                case "n_dawn": return Mats.Emissive(new Color(1f, 0.62f, 0.2f), 1.6f);
                case "n_eye": return Mats.Emissive(new Color(0.15f, 0.3f, 1f), 0.9f);
                case "n_milk": return Mats.Solid(new Color(0.56f, 0.73f, 0.83f), 0.7f);
                case "n_mirror": return Mats.Solid(new Color(0.10f, 0.32f, 0.44f), 0.9f);
                case "n_cloud": return Mats.Solid(new Color(0.045f, 0.085f, 0.105f), 0.8f);
                case "n_bronze": return Mats.Solid(new Color(0.50f, 0.34f, 0.16f), 0.6f);
                case "n_copper": return Mats.Solid(new Color(0.46f, 0.22f, 0.12f), 0.6f);
                case "n_gilt": return Mats.Solid(new Color(0.95f, 0.72f, 0.25f), 0.7f);
                case "n_wire": return Mats.Solid(new Color(0.09f, 0.36f, 0.40f), 0.6f);
                case "n_bone": return Mats.Solid(new Color(0.78f, 0.72f, 0.58f), 0.3f);
                case "n_stone": return Mats.Solid(new Color(0.21f, 0.19f, 0.175f), 0.15f);
                default: return Mats.Solid(new Color(0.09f, 0.085f, 0.08f), 0.4f);
            }
        }

        private static Material RingMat(int rarity)
        {
            rarity = Mathf.Clamp(rarity, 0, RingMats.Length - 1);
            if (RingMats[rarity] == null) RingMats[rarity] = Mats.Emissive(GearSystem.RarityColor((Rarity)rarity), 1.3f);
            return RingMats[rarity];
        }

        /// <summary>The thin band at the wrist: a flat ring around the arm, shared by everyone.</summary>
        private static Mesh RingMesh()
        {
            if (_ringMesh != null) return _ringMesh;
            const int around = 20, across = 6;
            Vector3[] v = new Vector3[around * across];
            int[] t = new int[around * across * 6];
            for (int i = 0; i < around; i++)
                for (int j = 0; j < across; j++)
                {
                    float a = i * 6.2832f / around, b = j * 6.2832f / across, r = 0.056f + Mathf.Cos(b) * LookArmNamedRules.RingThick;
                    v[i * across + j] = new Vector3(Mathf.Cos(a) * r, Mathf.Sin(b) * LookArmNamedRules.RingThick * 2.2f, Mathf.Sin(a) * r);
                    int k = (i * across + j) * 6, i1 = (i + 1) % around, j1 = (j + 1) % across;
                    t[k] = i * across + j; t[k + 1] = i * across + j1; t[k + 2] = i1 * across + j;
                    t[k + 3] = i1 * across + j; t[k + 4] = i * across + j1; t[k + 5] = i1 * across + j1;
                }
            _ringMesh = new Mesh { name = "Named ring" };
            _ringMesh.vertices = v;
            _ringMesh.triangles = t;
            _ringMesh.RecalculateNormals();
            _ringMesh.RecalculateBounds();
            return _ringMesh;
        }
    }
}
