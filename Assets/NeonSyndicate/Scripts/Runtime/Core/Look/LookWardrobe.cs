using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// Look Revamp wardrobe: clothes tailored in Blender for the live bodies (tools/look/blender/wardrobe.py). Everything a
    /// person wears is one skinned mesh on the body's own bones, so movement, hit areas and ragdolls stay as they were. The
    /// outfit follows the person's role and look, the dyes follow the person, and the skin under the cloth is left out.
    /// </summary>
    public static partial class LookWardrobe
    {
        /// <summary>One tailored outfit for one body.</summary>
        internal sealed class Outfit
        {
            public string[] Bones, Slots;
            public byte[] Raw;
            public int[] LevelAt;
            public long PartsAt;
            public Mesh[] Levels;
            public readonly Dictionary<string, Mesh> Skins = new Dictionary<string, Mesh>(StringComparer.Ordinal);
            public Vector3 Skull;
        }

        private struct Cloth
        {
            public float Layer, Tile, Smooth, Metal, Kind;
            public Cloth(float layer, float tile, float smooth, float metal, float kind) { Layer = layer; Tile = tile; Smooth = smooth; Metal = metal; Kind = kind; }
        }

        private static readonly string[] Scans = { "Leather", "Denim", "Linen", "MetalPainted", "RockDry" };
        private static readonly Dictionary<string, Cloth> Cloths = new Dictionary<string, Cloth>(StringComparer.Ordinal)
        {
            { "denim", new Cloth(1f, 0.34f, 0.20f, 0f, 0f) }, { "linen", new Cloth(2f, 0.30f, 0.16f, 0f, 0f) }, { "cloth", new Cloth(2f, 0.24f, 0.13f, 0f, 0f) },
            { "cloth2", new Cloth(1f, 0.26f, 0.15f, 0f, 0f) }, { "coat", new Cloth(1f, 0.30f, 0.34f, 0f, 1f) }, { "vest", new Cloth(1f, 0.20f, 0.24f, 0f, 0f) },
            { "scarf", new Cloth(2f, 0.27f, 0.13f, 0f, 0f) }, { "leather", new Cloth(0f, 0.44f, 0.40f, 0f, 1f) }, { "leather2", new Cloth(0f, 0.36f, 0.44f, 0f, 1f) },
            { "metal", new Cloth(3f, 0.50f, 0.62f, 0.9f, 2f) }, { "steel", new Cloth(3f, 0.80f, 0.60f, 0.95f, 2f) }, { "crystal", new Cloth(0f, 1f, 0.93f, 0f, 4f) },
            { "hair", new Cloth(0f, 1f, 0.42f, 0f, 3f) }, { "straw", new Cloth(2f, 0.28f, 0.30f, 0f, 0f) },
        };

        private static readonly string[] Townsmen = { "worker", "trader", "artisan", "traveler", "robe", "gardener" };
        private static readonly string[] Townswomen = { "dress", "artisan", "traveler", "gown", "worker", "gardener" };
        private static readonly string[] Guards = { "guard" }, Raiders = { "raider" }, Heavies = { "raider", "guard" }, Elders = { "gown", "dress" };
        private static readonly string[] MergedCloth = { "_Wool", "_Leather", "_Bronze", "_Steel" }, HeavyCloth = { "Jacket", "Trousers", "Vest", "Boots" }, ElderCloth = { "Dress", "Shoes", "Hair" };

        private static readonly Dictionary<string, Outfit> Outfits = new Dictionary<string, Outfit>(StringComparer.Ordinal);
        private static Texture2DArray _colours, _normals, _masks;
        private static Shader _shader;
        private static bool _tried;

        private static Color Rgb(float r, float g, float b) { return new Color(r, g, b, 1f); }

        /// <summary>Forgets every loaded outfit (called from LookMats.ResetStatics).</summary>
        public static void ResetStatics()
        {
            Outfits.Clear();
            ResetDebug();
            _colours = _normals = _masks = null;
            _shader = null;
            _tried = false;
        }

        /// <summary>Which tailored body a live cast row is, or an empty string when nothing was sewn for it.</summary>
        internal static string KeyOf(LiveCastRow row)
        {
            if (row == null || row.Model == null || !LookMats.On) return "";
            string identity = row.Model.Identity ?? "", label = row.Label ?? "";
            if (string.Equals(identity, "malik", StringComparison.OrdinalIgnoreCase)) return "malik";
            if (identity.IndexOf("syndicate-heavy", StringComparison.Ordinal) >= 0) return "heavy";
            if (identity.IndexOf("elder-woman", StringComparison.Ordinal) >= 0) return "elder";
            if (label.IndexOf("Court Defender", StringComparison.Ordinal) >= 0) return "men";
            if (label.IndexOf("Guild Artisan", StringComparison.Ordinal) >= 0) return "women";
            return "";
        }

        /// <summary>The skinned tangent rule the shader repeats in the rest pose.</summary>
        internal static Vector3 Side(Vector3 n)
        {
            Vector3 side = Vector3.Cross(n, Mathf.Abs(n.y) < 0.9f ? Vector3.up : Vector3.right);
            float length = side.magnitude;
            return length > 1e-5f ? side / length : Vector3.right;
        }

        /// <summary>
        /// Adds the clothing renderer to a fresh live body and takes the old coat pieces off. Call it before the body caches its
        /// renderers. False (and nothing changed) when there is no outfit for this body or the look is switched off.
        /// </summary>
        internal static bool Prepare(GameObject visual, string body)
        {
            if (visual == null || string.IsNullOrEmpty(body) || !LookMats.On || Ready() == null) return false;
            string first = body == "malik" ? "malik" : List(body, NpcRole.Civilian)[0];
            Outfit outfit = Load(body + "_" + first);
            if (outfit == null) return false;
            try
            {
                SkinnedMeshRenderer reference = null;
                List<GameObject> old = new List<GameObject>();
                Dictionary<string, SkinnedMeshRenderer> skins = new Dictionary<string, SkinnedMeshRenderer>(StringComparer.Ordinal);
                foreach (SkinnedMeshRenderer r in visual.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                {
                    if (r.sharedMesh == null) continue;
                    if (OldCloth(body, r.name)) { old.Add(r.gameObject); continue; }
                    skins[r.name] = r;
                    if (reference == null && Same(r.bones, outfit.Bones)) reference = r;
                }
                if (reference == null) { Log.Warn("Look wardrobe: the bones of " + body + " do not match its clothes; the old look stays."); return false; }
                Material material;
                SkinnedMeshRenderer clothes = Hang(visual, reference, "Look clothes", out material);
                LookWardrobeBody worn = visual.AddComponent<LookWardrobeBody>();
                worn.Body = body;
                worn.Clothes = clothes;
                worn.Dyes = material;
                worn.Skins = skins;
                worn.Bind = reference.sharedMesh.bindposes;
                foreach (KeyValuePair<string, SkinnedMeshRenderer> pair in skins) worn.First[pair.Key] = pair.Value.sharedMesh;
                LookFaces.Prepare(worn, reference);
                for (int i = 0; i < old.Count; i++) UnityEngine.Object.DestroyImmediate(old[i]);
                Put(worn, body + "_" + first);
                if (body == "malik")
                {
                    Dye(worn, MalikDye);
                    LookHair.Dress(visual);
                    AddGear(visual, worn, reference);
                    DressGear(worn);
                }
                return true;
            }
            catch (Exception e)
            {
                Log.Exception("Look wardrobe", e);
                return false;
            }
        }

        /// <summary>An empty cloth renderer with its own material on the bones of the body.</summary>
        private static SkinnedMeshRenderer Hang(GameObject visual, SkinnedMeshRenderer reference, string name, out Material material)
        {
            GameObject node = new GameObject(name);
            node.layer = Layers.IgnoreRaycast;
            node.transform.SetParent(visual.transform, false);
            SkinnedMeshRenderer cloth = node.AddComponent<SkinnedMeshRenderer>();
            cloth.bones = reference.bones;
            cloth.rootBone = reference.rootBone;
            Bounds bounds = reference.localBounds;
            bounds.Expand(0.6f);
            cloth.localBounds = bounds;
            material = new Material(_shader) { name = name, hideFlags = HideFlags.DontSave };
            material.SetTexture("_Cloth", _colours);
            material.SetTexture("_ClothN", _normals);
            material.SetTexture("_ClothM", _masks);
            cloth.sharedMaterial = material;
            return cloth;
        }

        /// <summary>A named story person: one fixed outfit and one fixed set of dyes per name.</summary>
        internal static void DressCast(GameObject visual, string castId)
        {
            LookFlesh.Dress(visual);
            LookWardrobeBody worn = visual != null ? visual.GetComponent<LookWardrobeBody>() : null;
            if (worn == null || worn.Body == "malik") return;
            int seed = 17;
            foreach (char c in castId ?? "") seed = (seed * 31 + c) & 0xFFFFFF;
            string[] list = List(worn.Body, NpcRole.Civilian);
            Put(worn, worn.Body + "_" + list[seed % list.Length]);
            Dye(worn, slot => Townsfolk(worn.Outfit, slot, seed / 7, Rgb(0.16f, 0.10f, 0.07f), Pin(visual)));
            LookFaces.Put(worn, seed + 3);
        }

        /// <summary>Picks the outfit and the dyes of a crowd person from the role and the look. Works on fresh and reused bodies.</summary>
        internal static void DressCrowd(GameObject visual, NpcRole role, Appearance look, Color gang, bool hasGang, bool elite, string crew = null)
        {
            LookFlesh.Dress(visual);
            LookWardrobeBody worn = visual != null ? visual.GetComponent<LookWardrobeBody>() : null;
            if (worn == null) return;
            int seed = (look.Shirt * 7 + look.ShirtRow * 5 + look.Pants * 13 + look.Hair * 3 + look.Skin * 11) & 0xFFFF;
            string[] list = List(worn.Body, role);
            Put(worn, worn.Body + "_" + list[seed % list.Length]);
            Color hair = LiveHairRules.Naturals[LiveHairRules.NaturalIndex(look)];
            // The four crews wear their own cloth, so a fighter's side shows from head to boots and not only on the plates.
            Color pin = Pin(visual);
            Dye(worn, slot =>
            {
                Color usual = Role(worn.Outfit, slot, role, seed / 3, hair, gang, hasGang, elite, pin);
                return crew != null ? LookPower.CrewCloth(crew, slot, seed, usual) : usual;
            });
            LookFaces.Put(worn, seed);
        }

        /// <summary>The Pale Heir: a long coat of bone white over dark grey, a red scarf at the collar, silver at the buckles and a red stone.</summary>
        internal static void DressRival(GameObject visual)
        {
            LookWardrobeBody worn = visual != null ? visual.GetComponent<LookWardrobeBody>() : null;
            if (worn == null || worn.Body == "malik") return;
            Put(worn, worn.Body + "_" + (worn.Body == "elder" ? "gown" : worn.Body == "heavy" ? "guard" : "traveler"));
            Dye(worn, RivalDye);
        }

        private static Color RivalDye(string slot)
        {
            switch (slot)
            {
                case "coat": return Rgb(0.90f, 0.87f, 0.80f);
                case "vest": return Rgb(0.80f, 0.77f, 0.71f);
                case "cloth": return Rgb(0.17f, 0.17f, 0.19f);
                case "cloth2": return Rgb(0.24f, 0.24f, 0.27f);
                case "linen": return Rgb(0.76f, 0.74f, 0.70f);
                case "scarf": return Rgb(0.46f, 0.07f, 0.08f);
                case "denim": return Rgb(0.15f, 0.15f, 0.17f);
                case "leather": return Rgb(0.15f, 0.14f, 0.14f);
                case "leather2": return Rgb(0.11f, 0.10f, 0.10f);
                case "steel":
                case "metal": return Rgb(0.80f, 0.81f, 0.84f);
                case "crystal": return Rgb(1f, 0.16f, 0.12f);
                case "hair": return Rgb(0.88f, 0.88f, 0.90f);
                default: return Rgb(0.6f, 0.58f, 0.55f);
            }
        }

        /// <summary>True when the outfit brings its own hair, hood, hat or helmet, so the old head pieces stay off.</summary>
        internal static bool OwnHead(GameObject visual)
        {
            LookWardrobeBody worn = visual != null ? visual.GetComponent<LookWardrobeBody>() : null;
            return worn != null && worn.Body != "malik";
        }

        /// <summary>The pieces of the old costume a tailored outfit replaces.</summary>
        private static bool OldCloth(string body, string name)
        {
            string[] words = body == "men" || body == "women" ? MergedCloth : body == "heavy" ? HeavyCloth : body == "elder" ? ElderCloth : null;
            if (words == null) return false;
            for (int i = 0; i < words.Length; i++) if (name.IndexOf(words[i], StringComparison.Ordinal) >= 0) return true;
            return false;
        }

        private static string[] List(string body, NpcRole role)
        {
            if (body == "elder") return Elders;
            if (body == "heavy") return Heavies;
            switch (role)
            {
                case NpcRole.Police:
                case NpcRole.Swat: return Guards;
                case NpcRole.Gang:
                case NpcRole.Enemy: return Raiders;
                default: return body == "women" ? Townswomen : Townsmen;
            }
        }

        private static Color MalikDye(string slot)
        {
            switch (slot)
            {
                case "denim": return Rgb(0.23f, 0.26f, 0.31f);
                case "linen": return Rgb(0.66f, 0.61f, 0.52f);
                case "vest": return Rgb(0.40f, 0.37f, 0.33f);
                case "coat": return Rgb(0.29f, 0.325f, 0.335f);
                case "scarf": return Rgb(0.17f, 0.35f, 0.55f);
                case "leather": return Rgb(0.37f, 0.25f, 0.16f);
                case "leather2": return Rgb(0.25f, 0.18f, 0.13f);
                case "metal": return Rgb(0.66f, 0.55f, 0.36f);
                case "crystal": return Rgb(0.30f, 0.82f, 0.95f);
                default: return Rgb(0.4f, 0.4f, 0.4f);
            }
        }

        /// <summary>
        /// The family light of the place a person stands in, for the small crystal they wear. The builder sets it at boot (it is
        /// cleared by ResetStatics); without it every pin is amber.
        /// </summary>
        public static Func<Vector3, Color> FamilyAt;

        private static Color Pin(GameObject visual)
        {
            Vector3 amber = LookClothRules.Amber.Rgb;
            Color family = Rgb(amber.x, amber.y, amber.z);
            try { if (FamilyAt != null && visual != null) family = FamilyAt(visual.transform.position); }
            catch (Exception e) { Log.Exception("Look wardrobe pin", e); FamilyAt = null; }
            Vector3 stone = LookClothRules.Pin(new Vector3(family.r, family.g, family.b));
            return Rgb(stone.x, stone.y, stone.z);
        }

        private static Color Townsfolk(string outfit, string slot, int seed, Color hair, Color pin)
        {
            if (slot == "hair") return hair;
            if (slot == "crystal") return pin;
            Vector3 dye;
            LookClothRules.Dye(outfit, slot, seed, out dye);
            return Rgb(dye.x, dye.y, dye.z);
        }

        private static Color Role(string outfit, string slot, NpcRole role, int seed, Color hair, Color gang, bool hasGang, bool elite, Color pin)
        {
            Color c = Townsfolk(outfit, slot, seed, hair, pin);
            bool police = role == NpcRole.Police, swat = role == NpcRole.Swat, bad = role == NpcRole.Gang || role == NpcRole.Enemy;
            if (!police && !swat && !bad) return c;
            Color mark = bad ? (hasGang ? Color.Lerp(gang, Rgb(0.30f, 0.26f, 0.24f), 0.35f) : Rgb(0.47f, 0.12f, 0.09f)) : police ? Rgb(0.20f, 0.28f, 0.47f) : Rgb(0.34f, 0.12f, 0.13f);
            switch (slot)
            {
                case "cloth": return bad ? Color.Lerp(Rgb(0.40f, 0.35f, 0.30f), mark, 0.25f) : Color.Lerp(Rgb(0.33f, 0.33f, 0.37f), mark, police ? 0.65f : 0.25f);
                case "cloth2": return bad ? Rgb(0.47f, 0.39f, 0.30f) : police ? Rgb(0.56f, 0.51f, 0.39f) : mark;
                case "vest": return bad ? Rgb(0.37f, 0.31f, 0.27f) : c;
                case "scarf": return mark;
                case "denim": return Rgb(0.31f, 0.295f, 0.29f);
                case "leather": return bad ? Rgb(0.38f, 0.26f, 0.18f) : Rgb(0.33f, 0.245f, 0.18f);
                case "steel": return swat ? Rgb(0.46f, 0.47f, 0.51f) : bad ? Rgb(0.56f, 0.53f, 0.51f) : c;
                // Fable F4: a warden's collar ring, buckles and trims are brass, so the watch reads as lantern keepers and not as a uniformed force.
                case "metal": return elite ? Rgb(0.78f, 0.62f, 0.30f) : bad ? Rgb(0.52f, 0.42f, 0.30f) : police ? Rgb(0.70f, 0.54f, 0.26f) : c;
                default: return c;
            }
        }

        private static void Dye(LookWardrobeBody worn, Func<string, Color> dye)
        {
            bool tall = worn.Body != "men" && worn.Body != "women";
            Dip(worn.Dyes, worn.Worn.Slots, dye, worn.Body == "malik" ? null : worn.Outfit);
            Vector3 s = worn.Worn.Skull;
            worn.Dyes.SetVector("_Skull", new Vector4(s.x, s.y, s.z, tall ? 1f : 0f));
            Joints(worn, tall);
        }

        /// <summary>Tells the cloth where knee, waist and elbow are in the rest pose, so folds gather and cloth rubs thin there.</summary>
        private static void Joints(LookWardrobeBody worn, bool tall)
        {
            Vector3 knee = Vector3.zero, hip = Vector3.zero, elbow = Vector3.zero, shoulder = Vector3.zero;
            bool known = worn.Body != "malik" && Rest(worn, "calf_l", "calf_r", out knee) && Rest(worn, "pelvis", "pelvis", out hip);
            known = known && Rest(worn, "lowerarm_l", "lowerarm_r", out elbow) && Rest(worn, "upperarm_l", "upperarm_r", out shoulder);
            if (!known)
            {
                worn.Dyes.SetVector("_Joints", new Vector4(0.5f, 1f, 0f, 0f));
                worn.Dyes.SetVector("_Elbow", new Vector4(0.4f, 1.3f, 0f, 0f));
                return;
            }
            Vector3 arm = (elbow - shoulder).normalized;
            worn.Dyes.SetVector("_Joints", new Vector4(tall ? knee.z : knee.y, tall ? hip.z : hip.y, 0f, 1f));
            worn.Dyes.SetVector("_Elbow", new Vector4(elbow.x, elbow.y, elbow.z, 1f));
            worn.Dyes.SetVector("_ArmAxis", new Vector4(arm.x, arm.y, arm.z, 0f));
        }

        /// <summary>Where a bone lies in the rest pose of the clothes, taking the one of a pair that is on the +x side.</summary>
        private static bool Rest(LookWardrobeBody worn, string left, string right, out Vector3 at)
        {
            at = Vector3.zero;
            if (worn.Worn == null || worn.Bind == null) return false;
            int a = Array.IndexOf(worn.Worn.Bones, left), b = Array.IndexOf(worn.Worn.Bones, right);
            if (a < 0 || b < 0 || a >= worn.Bind.Length || b >= worn.Bind.Length) return false;
            Vector3 pa = worn.Bind[a].inverse.MultiplyPoint3x4(Vector3.zero), pb = worn.Bind[b].inverse.MultiplyPoint3x4(Vector3.zero);
            at = pa.x >= pb.x ? pa : pb;
            return true;
        }

        /// <summary>
        /// Sets dye and cloth of every piece. With the name of a townsperson's outfit every piece also learns what it is woven of
        /// and how worn it is; without one (the player's gear, the children) the cloth stays as it always was.
        /// </summary>
        private static void Dip(Material dyes, string[] slots, Func<string, Color> dye, string outfit = null)
        {
            for (int i = 0; i < slots.Length && i < 10; i++)
            {
                Cloth cloth;
                if (!Cloths.TryGetValue(slots[i], out cloth)) cloth = Cloths["cloth"];
                Color paint = dye(slots[i]);
                Vector4 weave = Vector4.zero;
                Color c;
                if (outfit == null)
                {
                    // Cloth in the shade has to stay readable, so the dyes are set a step lighter than the swatches.
                    // Plant dyes: a fifth calmer than the swatches, so a scarf never shines out of the street.
                    float grey = paint.r * 0.30f + paint.g * 0.59f + paint.b * 0.11f;
                    paint = Color.Lerp(paint, new Color(grey, grey, grey, paint.a), 0.24f);
                    c = (paint * (cloth.Kind < 2f ? 1.2f : 1f)).linear;
                }
                else
                {
                    ClothWeave woven = LookClothRules.Weave(outfit, slots[i]);
                    if (woven != ClothWeave.Plain)
                    {
                        int layer;
                        float tile;
                        LookClothRules.Scan(woven, out layer, out tile);
                        cloth = new Cloth(layer, tile, LookClothRules.Smooth(woven), 0f, 0f);
                    }
                    if (cloth.Kind < 2f) weave = new Vector4((float)woven, Mathf.Max(0.05f, LookClothRules.Worn(outfit)), LookClothRules.Patches(outfit, slots[i]), LookClothRules.Folds(slots[i]));
                    else if (cloth.Kind == 4f) weave = new Vector4(0f, 0.7f, 0f, 0f);
                    Vector3 dipped = cloth.Kind == 3f || cloth.Kind == 4f ? new Vector3(paint.r, paint.g, paint.b) : LookClothRules.Dip(new Vector3(paint.r, paint.g, paint.b), cloth.Kind < 2f);
                    c = new Color(dipped.x, dipped.y, dipped.z, 1f).linear;
                }
                dyes.SetVector("_Dye" + i, new Vector4(c.r, c.g, c.b, cloth.Layer));
                dyes.SetVector("_Set" + i, new Vector4(cloth.Tile, cloth.Smooth, cloth.Metal, cloth.Kind));
                dyes.SetVector("_Weave" + i, weave);
            }
        }

        private static void Put(LookWardrobeBody worn, string id)
        {
            Outfit outfit = Load(id);
            if (outfit == null || outfit == worn.Worn) return;
            if (outfit.Levels == null) Build(outfit, worn.Bind, id, worn.Face != null);
            worn.Outfit = id.Substring(id.IndexOf('_') + 1);
            foreach (KeyValuePair<string, SkinnedMeshRenderer> pair in worn.Skins)
            {
                Mesh skin;
                if (pair.Value == null) continue;
                if (!outfit.Skins.TryGetValue(pair.Key, out skin)) 
                {
                    skin = Skin(outfit, pair.Key, worn.First[pair.Key], worn.Bind, id);
                    // A body with a new head loses the old painted one, its eyes and its brows.
                    if (worn.Face != null) skin = LookFaces.Behead(skin != null ? skin : worn.First[pair.Key], pair.Value.bones) ?? skin;
                    outfit.Skins[pair.Key] = skin;
                }
                if (skin != null) pair.Value.sharedMesh = skin;
                // Eyes and brows that moved to the new head leave an empty piece behind: it is not drawn in any pass.
                pair.Value.forceRenderingOff = Empty(pair.Value.sharedMesh);
            }
            worn.Wear(outfit);
        }

        private static bool Empty(Mesh m)
        {
            if (m == null) return true;
            for (int i = 0; i < m.subMeshCount; i++) if (m.GetIndexCount(i) > 0) return false;
            return true;
        }

        private static bool Same(Transform[] bones, string[] names)
        {
            if (bones == null || bones.Length != names.Length) return false;
            for (int i = 0; i < names.Length; i++) if (bones[i] == null || !string.Equals(bones[i].name, names[i], StringComparison.Ordinal)) return false;
            return true;
        }

        /// <summary>The shader and the scan stacks, or null when this machine cannot draw them.</summary>
        private static Shader Ready()
        {
            if (_tried) return _shader;
            _tried = true;
            Shader shader = Resources.Load<Shader>("Look/Shaders/LookCloth");
            if (shader == null || !shader.isSupported) { Log.Warn("Look wardrobe: the cloth shader is not available; people keep their old clothes."); return null; }
            _colours = Stack("C", false);
            _normals = Stack("N", true);
            _masks = Stack("M", true);
            if (_colours != null && _normals != null && _masks != null) _shader = shader;
            return _shader;
        }

        private static Texture2DArray Stack(string kind, bool linear)
        {
            Texture2D[] maps = new Texture2D[Scans.Length];
            bool same = QualitySettings.globalTextureMipmapLimit == 0;
            int small = int.MaxValue;
            for (int i = 0; i < maps.Length; i++)
            {
                maps[i] = LookMats.Map(Scans[i], kind);
                if (maps[i] == null) return null;
                small = Mathf.Min(small, maps[i].width);
                same &= maps[i].width == maps[i].height && Mathf.IsPowerOfTwo(maps[i].width) && maps[i].format == maps[0].format && maps[i].mipmapCount > 8;
            }
            Texture2DArray stack;
            if (same)
            {
                // A larger scan joins from the mip that has the size of the smallest one.
                int levels = Mathf.RoundToInt(Mathf.Log(small, 2f)) + 1;
                stack = new Texture2DArray(small, small, maps.Length, maps[0].format, levels, linear);
                for (int i = 0; i < maps.Length; i++)
                {
                    int skip = Mathf.RoundToInt(Mathf.Log(maps[i].width / (float)small, 2f));
                    for (int m = 0; m < levels; m++) Graphics.CopyTexture(maps[i], 0, m + skip, stack, i, m);
                }
            }
            else
            {
                const int size = 1024;
                stack = new Texture2DArray(size, size, maps.Length, TextureFormat.RGBA32, true, linear);
                RenderTexture page = new RenderTexture(size, size, 0, RenderTextureFormat.ARGB32, linear ? RenderTextureReadWrite.Linear : RenderTextureReadWrite.sRGB) { useMipMap = true, autoGenerateMips = false };
                for (int i = 0; i < maps.Length; i++)
                {
                    Graphics.Blit(maps[i], page);
                    page.GenerateMips();
                    for (int m = 0; m < stack.mipmapCount; m++) Graphics.CopyTexture(page, 0, m, stack, i, m);
                }
                page.Release();
            }
            stack.name = "Look cloth " + kind;
            stack.wrapMode = TextureWrapMode.Repeat;
            stack.filterMode = FilterMode.Trilinear;
            stack.anisoLevel = 4;
            stack.hideFlags = HideFlags.DontSave;
            return stack;
        }

        // ---------------------------------------------------------------- the LKW3 file

        private static Outfit Load(string id)
        {
            Outfit outfit;
            if (Outfits.TryGetValue(id, out outfit)) return outfit;
            Outfits[id] = null;
            // The trade outfits (wardrobe_trades.py: three levels, folds, tells) lie in the kit; an older file is the fallback.
            TextAsset asset = Resources.Load<TextAsset>("Look/Kit/Cloth/" + id);
            if (asset == null) asset = Resources.Load<TextAsset>("Look/Wardrobe/" + id);
            if (asset == null) { Log.Warn("Look wardrobe: no outfit " + id); return null; }
            try
            {
                outfit = new Outfit { Raw = asset.bytes };
                using (BinaryReader r = new BinaryReader(new MemoryStream(outfit.Raw)))
                {
                    if (r.ReadInt32() != 0x33574B4C) throw new InvalidDataException("not an LKW3 file");
                    outfit.Skull = new Vector3(r.ReadSingle(), r.ReadSingle(), r.ReadSingle());
                    outfit.Bones = Names(r);
                    outfit.Slots = Names(r);
                    outfit.LevelAt = new int[r.ReadInt32()];
                    for (int i = 0; i < outfit.LevelAt.Length; i++)
                    {
                        outfit.LevelAt[i] = (int)r.BaseStream.Position;
                        int v = r.ReadInt32(), f = r.ReadInt32();
                        r.BaseStream.Position += v * 28L + f * 6L;
                    }
                    outfit.PartsAt = r.BaseStream.Position;
                }
                Outfits[id] = outfit;
                return outfit;
            }
            catch (Exception e)
            {
                Log.Exception("Look wardrobe", e);
                return null;
            }
        }

        private static string[] Names(BinaryReader r)
        {
            string[] names = new string[r.ReadInt32()];
            for (int i = 0; i < names.Length; i++) names[i] = Text(r);
            return names;
        }

        private static string Text(BinaryReader r) { return Encoding.UTF8.GetString(r.ReadBytes(r.ReadInt32())); }

        private static void Build(Outfit outfit, Matrix4x4[] bind, string id, bool ownHair)
        {
            int hair = ownHair ? Array.IndexOf(outfit.Slots, "hair") : -1, band = ownHair && LookClothRules.BareHeaded(id) ? Array.IndexOf(outfit.Slots, "scarf") : -1;
            outfit.Levels = new Mesh[outfit.LevelAt.Length];
            for (int level = 0; level < outfit.Levels.Length; level++)
            {
                using (BinaryReader r = new BinaryReader(new MemoryStream(outfit.Raw)))
                {
                    r.BaseStream.Position = outfit.LevelAt[level];
                    int count = r.ReadInt32(), faces = r.ReadInt32();
                    Vector3[] at = new Vector3[count], normal = new Vector3[count];
                    Vector4[] tangent = new Vector4[count];
                    Color32[] colour = new Color32[count];
                    BoneWeight[] weight = new BoneWeight[count];
                    for (int i = 0; i < count; i++)
                    {
                        at[i] = new Vector3(r.ReadSingle(), r.ReadSingle(), r.ReadSingle());
                        normal[i] = new Vector3(r.ReadSByte(), r.ReadSByte(), r.ReadSByte()).normalized;
                        r.ReadSByte();
                        Vector3 side = Side(normal[i]);
                        tangent[i] = new Vector4(side.x, side.y, side.z, 1f);
                        colour[i] = new Color32(r.ReadByte(), r.ReadByte(), r.ReadByte(), r.ReadByte());
                        weight[i] = Weight(r);
                    }
                    Mesh mesh = new Mesh { name = "Look clothes " + id + " " + level, hideFlags = HideFlags.DontSave };
                    mesh.vertices = at;
                    mesh.normals = normal;
                    mesh.tangents = tangent;
                    mesh.colors32 = colour;
                    mesh.SetUVs(1, at);
                    mesh.SetUVs(2, normal);
                    mesh.boneWeights = weight;
                    mesh.bindposes = bind;
                    int[] all = Faces(r, faces);
                    if (hair >= 0 || band >= 0)
                    {
                        // The sewn cap of hair stays off: the new head grows its own.
                        int kept = 0;
                        for (int i = 0; i < all.Length; i += 3)
                        {
                            int slot = Mathf.Clamp((int)((colour[all[i]].b + 0.5f) / 25f), 0, 9);
                            if (slot == hair || slot == band) continue;
                            all[kept] = all[i]; all[kept + 1] = all[i + 1]; all[kept + 2] = all[i + 2];
                            kept += 3;
                        }
                        Array.Resize(ref all, kept);
                    }
                    mesh.triangles = all;
                    mesh.RecalculateBounds();
                    mesh.UploadMeshData(true);
                    outfit.Levels[level] = mesh;
                }
            }
        }

        private static BoneWeight Weight(BinaryReader r)
        {
            BoneWeight w = new BoneWeight { boneIndex0 = r.ReadByte(), boneIndex1 = r.ReadByte(), boneIndex2 = r.ReadByte(), boneIndex3 = r.ReadByte() };
            w.weight0 = r.ReadByte() / 255f;
            w.weight1 = r.ReadByte() / 255f;
            w.weight2 = r.ReadByte() / 255f;
            w.weight3 = r.ReadByte() / 255f;
            return w;
        }

        private static int[] Faces(BinaryReader r, int faces)
        {
            int[] list = new int[faces * 3];
            for (int i = 0; i < list.Length; i++) list[i] = r.ReadUInt16();
            return list;
        }

        /// <summary>The body mesh without the triangles the clothes cover, or the whole skin the outfit brings along; null leaves the mesh alone.</summary>
        private static Mesh Skin(Outfit outfit, string part, Mesh original, Matrix4x4[] bind, string id)
        {
            using (BinaryReader r = new BinaryReader(new MemoryStream(outfit.Raw)))
            {
                r.BaseStream.Position = outfit.PartsAt;
                int parts = r.ReadInt32();
                for (int p = 0; p < parts; p++)
                {
                    string name = Text(r);
                    int kind = r.ReadInt32();
                    bool mine = string.Equals(name, part, StringComparison.Ordinal);
                    if (kind == 0)
                    {
                        int whole = r.ReadInt32(), keep = r.ReadInt32();
                        if (!mine) { r.BaseStream.Position += keep * 4L; continue; }
                        if (original == null || !original.isReadable) return null;
                        int[] all = original.triangles, shown = new int[keep * 3];
                        if (all.Length != whole * 3) return null;
                        for (int i = 0; i < keep; i++)
                        {
                            int f = (int)r.ReadUInt32() * 3;
                            if (f + 2 >= all.Length) return null;
                            shown[i * 3] = all[f]; shown[i * 3 + 1] = all[f + 1]; shown[i * 3 + 2] = all[f + 2];
                        }
                        Mesh cut = UnityEngine.Object.Instantiate(original);
                        cut.name = original.name + " under " + id;
                        cut.hideFlags = HideFlags.DontSave;
                        cut.subMeshCount = 1;
                        cut.SetTriangles(shown, 0, false);
                        return cut;
                    }
                    int count = r.ReadInt32(), faces = r.ReadInt32();
                    if (!mine) { r.BaseStream.Position += count * 40L + faces * 6L; continue; }
                    Vector3[] at = new Vector3[count], normal = new Vector3[count];
                    Vector2[] uv = new Vector2[count];
                    BoneWeight[] weight = new BoneWeight[count];
                    for (int i = 0; i < count; i++)
                    {
                        at[i] = new Vector3(r.ReadSingle(), r.ReadSingle(), r.ReadSingle());
                        normal[i] = new Vector3(r.ReadSingle(), r.ReadSingle(), r.ReadSingle());
                        uv[i] = new Vector2(r.ReadSingle(), r.ReadSingle());
                        weight[i] = Weight(r);
                    }
                    Mesh mesh = new Mesh { name = part + " under " + id, hideFlags = HideFlags.DontSave };
                    mesh.vertices = at;
                    mesh.normals = normal;
                    mesh.uv = uv;
                    mesh.boneWeights = weight;
                    mesh.bindposes = bind;
                    mesh.triangles = Faces(r, faces);
                    mesh.RecalculateTangents();
                    mesh.RecalculateBounds();
                    return mesh;
                }
            }
            return null;
        }
    }
}
