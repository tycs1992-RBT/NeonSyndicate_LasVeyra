using System;
using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// The looks of the 25 kinds of things a crystal gauntlet opens, wakes, breaks or grows (ObjKind). Old worked stone and
    /// dark brass carry a crystal, and the crystal says the family that opens the thing by colour and by habit: Ember
    /// spikes, Storm rods, Void blocks, Glass panes. The parts are made in Blender (tools/look/blender/kit_objects.py,
    /// Resources/Look/Kit/obj_*.bytes); the same script writes the table in WorldObjectLook.Data.cs. Every object is a
    /// root with named children (see Movers); meshes and materials are shared, and a thing at rest has no Update.
    /// </summary>
    public static partial class WorldObjectLook
    {
        /// <summary>How long an opening takes, in seconds.</summary>
        public const float OpenSeconds = 0.6f;
        /// <summary>How strongly the crystal of an opened thing is lit (the eye of the picture takes it down at night).</summary>
        private const float LitPower = 2.6f;
        private const int Kinds = 25;
        private static readonly string[] FamilyNames = { "ember", "storm", "void", "glass" };
        private static readonly string[] ShapeNames = { "cluster", "spray", "one" };

        /// <summary>One named child of an object: its part, when it shows and where it rests shut and open.</summary>
        internal struct Grp
        {
            public string Name, Part;
            /// <summary>0 always, 1 only while shut, 2 only while open.</summary>
            public int Show;
            /// <summary>-1 for every family, else the family this child belongs to (the kinds of breakables).</summary>
            public int Variant;
            public bool Mover, AutoShut, AutoOpen;
            public Vector3 ShutAt, ShutTurn, ShutSize, OpenAt, OpenTurn, OpenSize;
        }

        /// <summary>One key crystal of an object: the child it grows on, its shape and where it sits there.</summary>
        internal struct Key
        {
            public int Group, Shape, Family;
            public bool Lit;
            public Vector3 At, Turn, Size;
        }

        private static Grp G(string name, string part, int show, int variant, bool mover, bool autoShut, bool autoOpen,
            float ax, float ay, float az, float arx, float ary, float arz, float asx, float asy, float asz,
            float bx, float by, float bz, float brx, float bry, float brz, float bsx, float bsy, float bsz)
        {
            return new Grp
            {
                Name = name, Part = part, Show = show, Variant = variant, Mover = mover, AutoShut = autoShut, AutoOpen = autoOpen,
                ShutAt = new Vector3(ax, ay, az), ShutTurn = new Vector3(arx, ary, arz), ShutSize = new Vector3(asx, asy, asz),
                OpenAt = new Vector3(bx, by, bz), OpenTurn = new Vector3(brx, bry, brz), OpenSize = new Vector3(bsx, bsy, bsz)
            };
        }

        private static Key K(int group, int shape, int family, bool lit, float x, float y, float z, float rx, float ry, float rz, float sx, float sy, float sz)
        {
            return new Key { Group = group, Shape = shape, Family = family, Lit = lit, At = new Vector3(x, y, z), Turn = new Vector3(rx, ry, rz), Size = new Vector3(sx, sy, sz) };
        }

        private static readonly Dictionary<string, Material[]> Skins = new Dictionary<string, Material[]>(StringComparer.Ordinal);
        private static readonly Dictionary<int, Mesh> FarMeshes = new Dictionary<int, Mesh>();
        private static readonly Bounds[][] Solids = new Bounds[Kinds * 2][];
        private static readonly Material[][] KeySkins = new Material[8][];
        private static Material _brass, _far;
        private static GameObject _row;

        /// <summary>Forgets every shared material and mesh (Enter Play Mode without a domain reload). Call from GameExtras.ResetStatics.</summary>
        public static void ResetStatics()
        {
            Skins.Clear();
            FarMeshes.Clear();
            Array.Clear(Solids, 0, Solids.Length);
            Array.Clear(KeySkins, 0, KeySkins.Length);
            _brass = null;
            _far = null;
            _row = null;
            _fxBroken = false;
        }

        // ------------------------------------------------------------------ plain facts (pure data)

        private static int Index(ObjKind k) { return Mathf.Clamp((int)k, 0, Kinds - 1); }

        /// <summary>Width, height and depth of a kind while shut, in metres.</summary>
        public static Vector3 Size(ObjKind k) { return Sizes[Index(k)]; }

        /// <summary>The family that opens a kind, or false when the object itself carries its family (wheel lock, node, stele, breakable, chest).</summary>
        public static bool UsualFamily(ObjKind k, out WarFamily f)
        {
            int u = Usual[Index(k)];
            f = (WarFamily)Mathf.Max(0, u);
            return u >= 0;
        }

        /// <summary>Triangles of a kind near by, shut or open.</summary>
        public static int Triangles(ObjKind k, bool open) { return open ? TrisOpen[Index(k)] : TrisShut[Index(k)]; }

        /// <summary>The names of the children of a kind that are meant to be moved by the game (lift, gate, slab, bridge and so on).</summary>
        public static string[] Movers(ObjKind k)
        {
            Grp[] groups = Groups[Index(k)];
            List<string> names = new List<string>();
            for (int i = 0; i < groups.Length; i++) if (groups[i].Mover && !names.Contains(groups[i].Name)) names.Add(groups[i].Name);
            return names.ToArray();
        }

        /// <summary>
        /// The boxes that should block the player, in the object's own space (front to +z, standing on y = 0). Looks only:
        /// the builder makes the colliders. The same array is handed out every time, so do not change it.
        /// </summary>
        public static Bounds[] Solid(ObjKind k, bool open)
        {
            int slot = Index(k) * 2 + (open ? 1 : 0);
            Bounds[] made = Solids[slot];
            if (made != null) return made;
            float[] n = (open ? SolidOpen : SolidShut)[Index(k)];
            made = new Bounds[n.Length / 6];
            for (int i = 0; i < made.Length; i++) made[i] = new Bounds(new Vector3(n[i * 6], n[i * 6 + 1], n[i * 6 + 2]), new Vector3(n[i * 6 + 3], n[i * 6 + 4], n[i * 6 + 5]));
            Solids[slot] = made;
            return made;
        }

        /// <summary>How many boxes the far shape of a kind has (twelve triangles each).</summary>
        public static int FarBoxes(ObjKind k, bool open) { return (open ? FarOpen : FarShut)[Index(k)].Length / 8; }

        // ------------------------------------------------------------------ materials

        private static Material Brass()
        {
            if (_brass != null) return _brass;
            _brass = LookMats.Make("Look object brass", new LookRow { Map = "MetalPlate2", Tile = 0.8f, Desat = 1f, Tint = new Color(0.50f, 0.345f, 0.15f), Metal = 0.85f, Smooth = 0.85f, SmoothAdd = 0.04f, Grime = 0.7f, Moss = 0.1f });
            if (_brass != null)
            {
                if (_brass.HasProperty("_Kit")) _brass.SetFloat("_Kit", 1f);
                _brass.enableInstancing = true;
            }
            else _brass = Mats.Chrome;
            return _brass;
        }

        /// <summary>The crystal of a family: asleep (the grown mineral of the world) or lit (an opened thing).</summary>
        private static Material Crystal(int family, bool lit)
        {
            WarFamily f = (WarFamily)(family & 3);
            // Glass is clear by nature: lit it stays the same clear crystal with a strong blue light at its heart.
            if (lit && f != WarFamily.Glass) return LookMats.GearGlow(BattleFx.Tint(f), LitPower) ?? Mats.Emissive(BattleFx.Tint(f), 2f);
            // Shut: its crystal glows from inside, so one sees across a square that this stone is not like the others.
            Material grown = LookMats.FightCrystal(FamilyNames[family & 3]);
            if (grown != null)
            {
                grown = new Material(grown) { name = "Object crystal " + FamilyNames[family & 3] };
                if (lit && grown.HasProperty("_Heart"))
                {
                    grown.SetColor("_HeartColor", new Color(0.16f, 0.62f, 1.45f, 1f));
                    grown.SetColor("_HotColor", new Color(0.42f, 1.05f, 1.70f, 1f));
                    grown.SetColor("_EmissionColor", new Color(0.05f, 0.22f, 0.46f));
                    grown.SetVector("_Heart", new Vector4(0.45f, 0.46f, 0.7f, 0.9f));
                    return grown;
                }
                Brighter(grown, "_HeartColor", 1.8f);
                Brighter(grown, "_HotColor", 1.8f);
                return grown;
            }
            return LookKit.Surface("obj", "crystal", FamilyNames[family & 3]) ?? Mats.Emissive(BattleFx.Tint(f) * 0.5f, 0.5f);
        }

        private static void Brighter(Material m, string property, float gain)
        {
            if (!m.HasProperty(property)) return;
            Color c = m.GetColor(property);
            m.SetColor(property, new Color(c.r * gain, c.g * gain, c.b * gain, c.a));
        }

        private static Material Slot(string slot, int family, bool lit)
        {
            switch (slot)
            {
                case "gild": return Brass();
                case "crystal": return Crystal(family, lit);
                case "ice": return Crystal(3, false);
                case "rock": return LookKit.Surface("obj", "rock", "dark") ?? Mats.Rock;
                default: return LookKit.Surface("obj", "stone", "dark") ?? Mats.Concrete;
            }
        }

        /// <summary>The shared materials of a part for a family, asleep or lit.</summary>
        internal static Material[] SkinOf(LookPart part, int family, bool lit)
        {
            string key = part.Name + (lit ? " L" : " D") + family;
            Material[] mats;
            if (Skins.TryGetValue(key, out mats) && mats != null && mats.Length > 0 && mats[0] != null) return mats;
            string[] slots = part.Slots[0];
            mats = new Material[slots.Length];
            for (int i = 0; i < slots.Length; i++) mats[i] = Slot(slots[i], family, lit);
            Skins[key] = mats;
            return mats;
        }

        internal static Material[] KeySkin(int family, bool lit)
        {
            int slot = (family & 3) * 2 + (lit ? 1 : 0);
            if (KeySkins[slot] == null || KeySkins[slot][0] == null) KeySkins[slot] = new[] { Crystal(family, lit) };
            return KeySkins[slot];
        }

        // ------------------------------------------------------------------ making

        internal static bool Shown(ref Grp g, int family) { return g.Variant < 0 || g.Variant == (family & 3); }

        /// <summary>Where a child rests, shut or open. A child that only shows in one state shrinks away the way its family does.</summary>
        internal static void Rest(ref Grp g, int family, bool open, out Vector3 at, out Vector3 turn, out Vector3 size)
        {
            WarFamily f = (WarFamily)(family & 3);
            if (open)
            {
                at = g.OpenAt; turn = g.OpenTurn; size = g.OpenSize;
                if (g.AutoOpen) { at += VanishMove(f); size = VanishSize(f); }
            }
            else
            {
                at = g.ShutAt; turn = g.ShutTurn; size = g.ShutSize;
                if (g.AutoShut) { at += AppearMove(f); size = AppearSize(f); }
            }
        }

        private static Transform Hang(Transform parent, string name, LookPart part, Material[] mats)
        {
            GameObject go = parent.gameObject;
            if (name != null)
            {
                go = new GameObject(name);
                go.transform.SetParent(parent, false);
            }
            go.AddComponent<MeshFilter>().sharedMesh = part.Levels[0];
            go.AddComponent<MeshRenderer>().sharedMaterials = mats;
            return go.transform;
        }

        /// <summary>
        /// One object, shut or open, at the origin with its front towards +z, standing on y = 0. Children: one per name in
        /// the table ("Body", the movers, the parts that only show shut or open), key crystals as "Key n" under them.
        /// </summary>
        public static GameObject Make(ObjKind k, WarFamily f, bool open)
        {
            int kind = Index(k), family = (int)f & 3;
            GameObject root = new GameObject("Object " + k);
            Grp[] groups = Groups[kind];
            Key[] keys = Keys[kind];
            int drawn = 0;
            for (int i = 0; i < groups.Length; i++)
            {
                if (!Shown(ref groups[i], family)) continue;
                GameObject child = new GameObject(groups[i].Name);
                child.transform.SetParent(root.transform, false);
                // The light of an awake beacon turns; the child is switched off while the beacon is dead, so that costs nothing then.
                if (k == ObjKind.DeadBeacon && groups[i].Name == "Light") child.AddComponent<WorldObjectTurn>();
                LookPart part = groups[i].Part != null ? LookKit.Get(groups[i].Part) : null;
                if (part != null) { Hang(child.transform, null, part, SkinOf(part, family, open)); drawn++; }
                for (int j = 0; j < keys.Length; j++)
                {
                    if (keys[j].Group != i) continue;
                    int kf = keys[j].Family < 0 ? family : keys[j].Family & 3;
                    LookPart crystal = LookKit.Get("obj_c_" + FamilyNames[kf] + "_" + ShapeNames[keys[j].Shape]);
                    if (crystal == null) continue;
                    Transform t = Hang(child.transform, "Key " + j, crystal, KeySkin(kf, open && keys[j].Lit));
                    t.localPosition = keys[j].At;
                    t.localRotation = Quaternion.Euler(keys[j].Turn);
                    t.localScale = keys[j].Size;
                    drawn++;
                }
            }
            if (drawn == 0)
            {
                // The parts are not there: a plain block of the right size, so the game still shows where the thing is.
                GameObject block = GameObject.CreatePrimitive(PrimitiveType.Cube);
                UnityEngine.Object.Destroy(block.GetComponent<Collider>());
                block.name = "Plain";
                block.transform.SetParent(root.transform, false);
                block.transform.localPosition = new Vector3(0f, Sizes[kind].y * 0.5f, 0f);
                block.transform.localScale = Sizes[kind];
            }
            Set(root, k, f, open);
            return root;
        }

        /// <summary>Puts an object made by Make at rest, shut or open, at once (for a pool that reuses its models).</summary>
        public static void Set(GameObject g, ObjKind k, WarFamily f, bool open)
        {
            if (g == null) return;
            WorldObjectOpening running = g.GetComponent<WorldObjectOpening>();
            if (running != null) running.Drop();
            int kind = Index(k), family = (int)f & 3;
            Grp[] groups = Groups[kind];
            Key[] keys = Keys[kind];
            for (int i = 0; i < groups.Length; i++)
            {
                if (!Shown(ref groups[i], family)) continue;
                Transform t = g.transform.Find(groups[i].Name);
                if (t == null) continue;
                Vector3 at, turn, size;
                Rest(ref groups[i], family, open, out at, out turn, out size);
                t.localPosition = at;
                t.localRotation = Quaternion.Euler(turn);
                t.localScale = size;
                t.gameObject.SetActive(groups[i].Show == 0 || (groups[i].Show == 2) == open);
                MeshRenderer r = t.GetComponent<MeshRenderer>();
                LookPart part = r != null && groups[i].Part != null ? LookKit.Get(groups[i].Part) : null;
                if (part != null) r.sharedMaterials = SkinOf(part, family, open);
                for (int j = 0; j < keys.Length; j++)
                {
                    if (keys[j].Group != i) continue;
                    Transform key = t.Find("Key " + j);
                    MeshRenderer kr = key != null ? key.GetComponent<MeshRenderer>() : null;
                    if (kr != null) kr.sharedMaterials = KeySkin(keys[j].Family < 0 ? family : keys[j].Family & 3, open && keys[j].Lit);
                }
            }
        }

        // ------------------------------------------------------------------ far away

        private static readonly Color32[] FarTone = { new Color32(64, 64, 70, 255), new Color32(112, 80, 38, 255), new Color32(205, 195, 165, 255), new Color32(178, 204, 226, 255) };
        private static readonly Color32[] FarFamily = { new Color32(222, 62, 22, 255), new Color32(58, 214, 204, 255), new Color32(124, 52, 226, 255), new Color32(170, 216, 244, 255) };

        /// <summary>A cheap shape for far away (at most 60 triangles), shut, in the colour of the family that usually opens the kind.</summary>
        public static Mesh Far(ObjKind k, out Material m)
        {
            WarFamily f;
            return Far(k, UsualFamily(k, out f) ? (int)f : -1, false, out m);
        }

        /// <summary>The far shape of a kind for a family (-1: no family colour), shut or open. One material for all, ready for instanced drawing.</summary>
        public static Mesh Far(ObjKind k, int family, bool open, out Material m)
        {
            m = FarMaterial();
            int kind = Index(k), key = kind * 16 + (family < 0 ? 4 : family & 3) * 2 + (open ? 1 : 0);
            Mesh mesh;
            if (FarMeshes.TryGetValue(key, out mesh) && mesh != null) return mesh;
            float[] n = (open ? FarOpen : FarShut)[kind];
            int boxes = Mathf.Min(5, n.Length / 8);
            Vector3[] p = new Vector3[boxes * 24];
            Vector3[] nm = new Vector3[boxes * 24];
            Color32[] c = new Color32[boxes * 24];
            int[] t = new int[boxes * 36];
            for (int b = 0; b < boxes; b++)
            {
                int o = b * 8, tone = (int)n[o + 6];
                Color32 col = tone == 2 && family >= 0 ? FarFamily[family & 3] : FarTone[Mathf.Clamp(tone, 0, 3)];
                FarBox(p, nm, c, t, b, new Vector3(n[o], n[o + 1], n[o + 2]), new Vector3(n[o + 3], n[o + 4], n[o + 5]) * 0.5f, n[o + 7], col);
            }
            mesh = new Mesh { name = "Object far " + k + " " + family + (open ? " open" : " shut") };
            mesh.vertices = p;
            mesh.normals = nm;
            mesh.colors32 = c;
            mesh.triangles = t;
            mesh.RecalculateBounds();
            FarMeshes[key] = mesh;
            return mesh;
        }

        private static readonly Vector3[] FarSide = { Vector3.right, Vector3.left, Vector3.up, Vector3.down, Vector3.forward, Vector3.back };

        /// <summary>One box of a far shape, its faces looking outward; taper narrows its top (1 is a plain box).</summary>
        private static void FarBox(Vector3[] p, Vector3[] nm, Color32[] c, int[] t, int box, Vector3 mid, Vector3 half, float taper, Color32 col)
        {
            for (int s = 0; s < 6; s++)
            {
                Vector3 n = FarSide[s], u = new Vector3(n.y, n.z, n.x), w = Vector3.Cross(n, u);
                int v = box * 24 + s * 4, i = box * 36 + s * 6;
                for (int q = 0; q < 4; q++)
                {
                    Vector3 d = n + u * (q == 0 || q == 3 ? -1f : 1f) + w * (q < 2 ? -1f : 1f);
                    float k = d.y > 0f ? taper : 1f;
                    p[v + q] = mid + new Vector3(d.x * half.x * k, d.y * half.y, d.z * half.z * k);
                    nm[v + q] = n;
                    c[v + q] = col;
                }
                t[i] = v; t[i + 1] = v + 1; t[i + 2] = v + 2; t[i + 3] = v; t[i + 4] = v + 2; t[i + 5] = v + 3;
            }
        }

        /// <summary>True when the triangles of a far box look away from its middle (checked by the tests).</summary>
        public static bool FarBoxLooksOut()
        {
            Vector3[] p = new Vector3[24], nm = new Vector3[24];
            Color32[] c = new Color32[24];
            int[] t = new int[36];
            FarBox(p, nm, c, t, 0, Vector3.zero, Vector3.one, 0.5f, FarTone[0]);
            for (int i = 0; i < 36; i += 3)
            {
                Vector3 face = Vector3.Cross(p[t[i + 1]] - p[t[i]], p[t[i + 2]] - p[t[i]]);
                if (Vector3.Dot(face, p[t[i]] + p[t[i + 1]] + p[t[i + 2]]) <= 0f) return false;
            }
            return true;
        }

        private static Material FarMaterial()
        {
            if (_far != null) return _far;
            LookRow row = new LookRow { Map = "RockDry", Tile = 1.5f, Desat = 1f, Bump = 0.6f, Smooth = 0.5f, Macro = 0f, Grime = 0.1f, Moss = 0f, Dust = 0.3f, Wet = 0.3f };
            _far = LookMats.Make("Look object far", row, LookMats.TintTo(row, new Color(0.82f, 0.82f, 0.82f)));
            if (_far != null) _far.SetFloat("_VColor", 1f);
            else _far = new Material(Mats.Concrete) { name = "Object far plain" };
            _far.enableInstancing = true;
            return _far;
        }

        // ------------------------------------------------------------------ debug

        /// <summary>
        /// Puts all 25 kinds in five rows on the ground in front of a point, shut or open; called again it removes them.
        /// Kinds that carry their own family take the four families in turn.
        /// </summary>
        public static void DebugRow(Vector3 at, bool open)
        {
            if (_row != null) { UnityEngine.Object.Destroy(_row); _row = null; return; }
            _row = new GameObject("World object row");
            _row.transform.position = at;
            for (int i = 0; i < Kinds; i++)
            {
                WarFamily f;
                if (!UsualFamily((ObjKind)i, out f)) f = (WarFamily)((i + 1) & 3);
                GameObject go = Make((ObjKind)i, f, open);
                go.transform.SetParent(_row.transform, false);
                go.transform.localPosition = new Vector3((i % 5 - 2) * 14f, 0f, 8f + (i / 5) * 18f);
                go.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
            }
            Log.Info("World object row: 25 kinds, " + (open ? "open" : "shut") + ". WorldObjectLook.DebugOpenAll() opens them.");
        }

        /// <summary>Opens the things of the debug row one after the other (0.9 seconds apart).</summary>
        public static void DebugOpenAll()
        {
            if (_row == null) DebugRow(Game.Player != null ? Game.Player.transform.position : Vector3.zero, false);
            if (_row != null && _row.GetComponent<WorldObjectRowDebug>() == null) _row.AddComponent<WorldObjectRowDebug>();
        }
    }

    /// <summary>Debug only: opens the children of the row one by one, then removes itself.</summary>
    public sealed class WorldObjectRowDebug : MonoBehaviour
    {
        private int _next;
        private float _wait;

        private void Update()
        {
            _wait -= Time.deltaTime;
            if (_wait > 0f) return;
            _wait = 0.9f;
            if (_next >= transform.childCount) { Destroy(this); return; }
            WarFamily f;
            if (!WorldObjectLook.UsualFamily((ObjKind)_next, out f)) f = (WarFamily)((_next + 1) & 3);
            WorldObjectLook.Open(transform.GetChild(_next).gameObject, (ObjKind)_next, f);
            _next++;
        }
    }
}
