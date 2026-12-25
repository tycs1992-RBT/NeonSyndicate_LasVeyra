using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// Procedural meshes for loot guns, built from the gun's archetype, maker and seven parts. Origin at the grip, +Z
    /// along the barrel, +Y up, with a "Muzzle" child and, on two-handed guns, a "Foregrip" child for the support hand.
    /// None of the makers build human firearms: each is an alien design language with its own shapes and colours
    /// (Saltglass grown ceramic with bone ribs and a tuning-fork emitter, Brassjaw beetle-wing brass plates and a
    /// mandible jaw, Veyra floating crystal shards around a prism core with a crystal lance, Cinderline vented black
    /// chitin with red seams and triple spines, Dunehold nautilus shells with an egg drum on top, Oddwire mismatched
    /// coils, tesla rings and a hovering orb). Rarity adds glowing veins that follow the shapes, the element lights the
    /// core. Meshes are cached per gun look, not per weapon slot, so a slot's model changes with its gun.
    /// Submeshes: 0 body, 1 metal, 2 accent, 3 rarity glow, 4 element glow. The partial files hold the shape kit
    /// (Kit), the shared frame and parts (Frame) and one file per maker.
    /// </summary>
    public static partial class LootGunModels
    {
        private sealed class Built
        {
            public Mesh Mesh;
            /// <summary>The same gun in few faces for a few metres away (sculpted guns only, made when it is first wanted).</summary>
            public Mesh Far;
            /// <summary>A copy of the gun, kept until its far mesh is made.</summary>
            public LootGun Source;
            public Vector3 Muzzle;
            public Vector3 Foregrip;
            public bool TwoHanded;
        }

        private static readonly Dictionary<string, Built> _cache = new Dictionary<string, Built>();
        private static readonly Dictionary<string, Built> _lookCache = new Dictionary<string, Built>();
        private static readonly Dictionary<int, Material> _lookMats = new Dictionary<int, Material>();
        private static Shader _lookShader;
        private static bool _lookAsked, _lookWarned;
        private static GameObject _debugRow;

        public static void ResetStatics()
        {
            _cache.Clear();
            _lookCache.Clear();
            _lookMats.Clear();
            _lookShader = null;
            _lookAsked = false;
            _lookWarned = false;
            _debugRow = null;
            Unpaint();
        }

        /// <summary>Everything that changes the look (two guns with the same key share one mesh).</summary>
        public static string Key(LootGun g)
        {
            string k = (int)g.Archetype + "_" + (int)g.Maker + "_" + (int)g.Rarity + "_" + (int)g.Element + "_" + (g.IsUnique ? 1 : 0) + "_";
            for (int i = 0; i < g.Parts.Length; i++) k += g.Parts[i];
            return k;
        }

        public static bool IsTwoHanded(LootGun g)
        {
            return g.Archetype != LootArchetype.Pistol && g.Archetype != LootArchetype.HandCannon && g.Archetype != LootArchetype.Smg;
        }

        public static GameObject Create(LootGun g, string name, Transform parent, out Transform muzzle)
        {
            // The six named foci have their own authored silhouettes (CrystalFocusModels); every other gun is its maker's.
            CrystalBehavior crystal = g != null ? CrystalCombatPolicy04F.LootBehavior(g) : CrystalBehavior.None;
            if (crystal != CrystalBehavior.None)
            {
                GameObject held = CreateHeld(WeaponId.Fists, g, crystal, name, parent, out muzzle);
                return held != null ? held : CrystalFocusModels.Create(crystal, g, name, parent, out muzzle);
            }
            return CreateBase(g, name, parent, out muzzle);
        }

        /// <summary>The ordinary loot gun model (also the crystal foci's fallback while their art is missing).</summary>
        public static GameObject CreateBase(LootGun g, string name, Transform parent, out Transform muzzle)
        {
            Built b;
            return Assemble(g, name, parent, out muzzle, out b);
        }

        private static GameObject Assemble(LootGun g, string name, Transform parent, out Transform muzzle, out Built b)
        {
            string key = Key(g);
            GameObject go;
            Material whole = LookMaterial(g);
            if (whole != null)
            {
                // F4: the whole gun is one mesh with one material, every corner names its own surface (one draw call). The
                // sculpted gun of the kit comes first, the one of plain shapes when its files are missing.
                if (!_lookCache.TryGetValue(key, out b) || b == null || b.Mesh == null)
                {
                    b = BuildCarved(g) ?? BuildWhole(g);
                    _lookCache[key] = b;
                }
                go = Shapes.MeshObject(name, b.Mesh, new[] { whole }, parent, true);
                // Loose pieces circle the gun in the shader: leave room for them, so the gun is not culled early. The mesh keeps
                // its true size, because the hands read the stock and the grip from it.
                Bounds room = b.Mesh.bounds;
                room.Expand(0.3f);
                go.GetComponent<MeshRenderer>().localBounds = room;
            }
            else
            {
                if (!_cache.TryGetValue(key, out b) || b == null || b.Mesh == null)
                {
                    b = Build(g);
                    _cache[key] = b;
                }
                Material[] worn = MaterialsFor(g);
                go = Shapes.MeshObject(name, b.Mesh, worn, parent, true);
                LookGear.Grow(go, b.Mesh, key, (int)g.Rarity, worn[3]);
            }
            GameObject mz = new GameObject("Muzzle");
            mz.transform.SetParent(go.transform, false);
            mz.transform.localPosition = b.Muzzle;
            muzzle = mz.transform;
            if (b.TwoHanded)
            {
                GameObject fg = new GameObject(WeaponGrip.ForegripName);
                fg.transform.SetParent(go.transform, false);
                fg.transform.localPosition = b.Foregrip;
            }
            return go;
        }

        // ------------------------------------------------------------------ colours

        private static readonly Color[] BodyColor =
        {
            new Color(0.88f, 0.87f, 0.82f), new Color(0.72f, 0.55f, 0.25f), new Color(0.18f, 0.16f, 0.24f),
            new Color(0.06f, 0.06f, 0.07f), new Color(0.64f, 0.53f, 0.37f), new Color(0.1f, 0.42f, 0.42f)
        };

        private static readonly Color[] AccentColor =
        {
            new Color(0.62f, 0.7f, 0.76f), new Color(0.35f, 0.24f, 0.12f), new Color(0.55f, 0.85f, 1f),
            new Color(1f, 0.22f, 0.08f), new Color(0.36f, 0.33f, 0.24f), new Color(0.45f, 0.2f, 0.55f)
        };

        private static readonly float[] RarityGlow = { 0.5f, 1.3f, 1.9f, 2.5f, 3.2f, 3.8f };

        /// <summary>A lit part: cut crystal with power in it, or the plain glowing paint when the look is off.</summary>
        private static Material Lit(Color c, float intensity) { return LookMats.GearGlow(c, intensity) ?? Mats.Emissive(c, intensity); }

        private static Material[] MaterialsFor(LootGun g)
        {
            int m = (int)g.Maker;
            Color rc = GearSystem.RarityColor(g.Rarity);
            Material body = LookGear.Gun(BodyColor[m], g.Maker == LootMaker.Brassjaw) ?? Mats.Solid(BodyColor[m], g.Maker == LootMaker.Brassjaw || g.Maker == LootMaker.Saltglass ? 0.65f : (g.Maker == LootMaker.Cinderline ? 0.55f : 0.35f));
            Material metal = g.Maker == LootMaker.Saltglass || g.Maker == LootMaker.Veyra ? Mats.Chrome : (g.Maker == LootMaker.Oddwire ? Mats.Solid(new Color(0.62f, 0.36f, 0.2f), 0.7f) : Mats.DarkMetal);
            Material accent;
            if (g.Maker == LootMaker.Veyra) accent = Lit(g.Element != Element.None ? GearSystem.ElementColor(g.Element) : AccentColor[m], 1.6f);
            else if (g.Maker == LootMaker.Cinderline) accent = Lit(AccentColor[m], 1.5f);
            else accent = LookGear.Gun(AccentColor[m], false) ?? Mats.Solid(AccentColor[m], 0.45f);
            if (LookMats.On) metal = g.Maker == LootMaker.Oddwire ? LookGear.Gun(new Color(0.62f, 0.36f, 0.2f), true) : LookGear.Gun(Color.gray, true);
            Material rarity = Lit(rc, RarityGlow[(int)g.Rarity]);
            if (LookMats.On)
            {
                // Every maker has its own stuff: ivory glaze, beetle brass, loose shards, hot black shell, carved sandstone, stained copper.
                int step = (int)g.Rarity;
                body = g.Maker == LootMaker.Veyra ? LookMats.GearGlow(new Color(0.46f, 0.26f, 0.86f), 0.55f) ?? body : LookGear.Maker(g.Maker, 0, rc, step) ?? body;
                metal = g.Maker == LootMaker.Veyra ? LookMats.GearGlow(new Color(0.42f, 0.80f, 0.92f), 0.45f) ?? metal : LookGear.Maker(g.Maker, 1, rc, step) ?? metal;
                accent = LookGear.Maker(g.Maker, 2, rc, step) ?? accent;
            }
            Material element = Lit(g.Element != Element.None ? GearSystem.ElementColor(g.Element) : rc, 2.6f);
            return new[] { body, metal, accent, rarity, element };
        }

        // ------------------------------------------------------------------ building

        private static Built Build(LootGun g)
        {
            MeshBuilder b = new MeshBuilder(5);
            Vector3 muzzle, foregrip;
            BuildGeometry(g, b, out muzzle, out foregrip);
            // The old materials read one plain uv; the surface and phase notes are for the one-material gun only.
            for (int i = 0; i < b.UVs.Count; i++) b.UVs[i] = PlainUv;
            return new Built
            {
                Mesh = b.ToMesh("Loot Gun " + LootGenerator.MakerShort[(int)g.Maker] + " " + g.Archetype),
                Muzzle = muzzle,
                Foregrip = foregrip,
                TwoHanded = IsTwoHanded(g)
            };
        }

        /// <summary>
        /// Builds a gun's geometry into a five-submesh builder and returns the muzzle and support-hand points. Pure maths
        /// (no Unity objects are created), so the offline harness can measure every gun; Create wraps it in a mesh.
        /// </summary>
        public static void BuildGeometry(LootGun g, MeshBuilder b, out Vector3 muzzle, out Vector3 foregrip)
        {
            Frame f = BuildFrame(g, b);
            muzzle = f.Muzzle;
            foregrip = f.Foregrip;
        }

        private static Frame BuildFrame(LootGun g, MeshBuilder b)
        {
            Unpaint();
            Frame f = MakeFrame(g, b);
            switch (f.Mk)
            {
                case LootMaker.Saltglass: Saltglass(f); break;
                case LootMaker.Brassjaw: Brassjaw(f); break;
                case LootMaker.Veyra: Veyra(f); break;
                case LootMaker.Cinderline: Cinderline(f); break;
                case LootMaker.Dunehold: Dunehold(f); break;
                default: Oddwire(f); break;
            }
            SharedParts(f);
            RarityGrowth(f);
            Unpaint();
            return f;
        }

        // ------------------------------------------------------------------ F4: one mesh, one material

        /// <summary>A whole gun as plain arrays: uv is (surface, part, phase of a loose piece or 0, height of the axis it circles).</summary>
        public sealed class Whole
        {
            public Vector3[] Points, Normals;
            public Vector4[] Uv;
            public int[] Triangles;
            public Vector3 Muzzle, Foregrip;
        }

        /// <summary>
        /// The surface of LookGun.shader a corner gets: the one the piece asked for (uv.x of the builder), or the maker's own
        /// for its submesh (0 body, 1 metal, 2 accent, 3 rarity crystal, 4 the heart).
        /// </summary>
        public static int SurfaceOf(LootMaker maker, int sub, float asked)
        {
            if (asked >= 1f) return Mathf.RoundToInt(asked);
            if (sub == 3) return 13;
            if (sub == 4) return 14;
            switch (maker)
            {
                case LootMaker.Saltglass: return sub == 0 ? 1 : 2;
                case LootMaker.Brassjaw: return sub == 2 ? 4 : 3;
                case LootMaker.Veyra: return 12;
                case LootMaker.Cinderline: return sub == 0 ? 5 : (sub == 1 ? 6 : 15);
                case LootMaker.Dunehold: return sub == 1 ? 9 : 7;
                default: return sub == 0 ? 8 : (sub == 1 ? 9 : SurfIron);
            }
        }

        /// <summary>Builds a gun as one piece. Pure maths, so the offline harness and the tests can look at every corner.</summary>
        public static Whole BuildWholeData(LootGun g)
        {
            MeshBuilder b = new MeshBuilder(5);
            Frame f = BuildFrame(g, b);
            int n = b.Vertices.Count, total = 0;
            for (int s = 0; s < 5; s++) total += b.Triangles(s).Count;
            Whole w = new Whole { Points = b.Vertices.ToArray(), Normals = b.Normals.ToArray(), Uv = new Vector4[n], Triangles = new int[total], Muzzle = f.Muzzle, Foregrip = f.Foregrip };
            int at = 0;
            for (int s = 0; s < 5; s++)
            {
                IReadOnlyList<int> t = b.Triangles(s);
                for (int i = 0; i < t.Count; i++)
                {
                    int v = t[i];
                    Vector2 uv = b.UVs[v];
                    w.Uv[v] = new Vector4(SurfaceOf(g.Maker, s, uv.x), s, uv.y >= 1f ? 0.001f + (uv.y - 1f) : 0f, f.Cy);
                    w.Triangles[at++] = v;
                }
            }
            return w;
        }

        private static Built BuildWhole(LootGun g)
        {
            Whole w = BuildWholeData(g);
            Mesh mesh = new Mesh { name = "Loot Gun " + LootGenerator.MakerShort[(int)g.Maker] + " " + g.Archetype + " whole" };
            if (w.Points.Length > 65000) mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            mesh.SetVertices(w.Points);
            mesh.SetNormals(w.Normals);
            mesh.SetUVs(0, w.Uv);
            mesh.SetTriangles(w.Triangles, 0, false);
            mesh.RecalculateBounds();
            return new Built { Mesh = mesh, Muzzle = w.Muzzle, Foregrip = w.Foregrip, TwoHanded = IsTwoHanded(g) };
        }

        /// <summary>The one material of a whole gun (per maker, rarity and element), or null when the look or its shader is missing.</summary>
        private static Material LookMaterial(LootGun g)
        {
            if (g == null || !LookMats.On) return null;
            if (!_lookAsked)
            {
                _lookAsked = true;
                _lookShader = Resources.Load<Shader>("Look/Shaders/LookGun");
                if (_lookShader != null && !_lookShader.isSupported) _lookShader = null;
            }
            if (_lookShader == null)
            {
                if (!_lookWarned) Log.Warn("Loot guns: Look/Shaders/LookGun is missing or not supported, the guns keep their five old materials.");
                _lookWarned = true;
                return null;
            }
            int key = (int)g.Maker * 100 + (int)g.Rarity * 10 + (int)g.Element;
            Material m;
            if (_lookMats.TryGetValue(key, out m) && m != null) return m;
            Color rarity = GearSystem.RarityColor(g.Rarity), heart = g.Element != Element.None ? GearSystem.ElementColor(g.Element) : rarity;
            m = new Material(_lookShader) { name = "Look gun " + key };
            m.SetFloat("_Style", 0f);
            m.SetColor("_SeamColor", Vivid(rarity).linear);
            m.SetColor("_HeartColor", Vivid(heart).linear);
            m.SetFloat("_Rarity", (int)g.Rarity);
            m.SetVector("_Loose", g.Maker == LootMaker.Veyra ? new Vector4(0.006f, 0.55f, 0.004f, 0f) : new Vector4(0.005f, 0.3f, 0.003f, 0f));
            _lookMats[key] = m;
            return m;
        }

        /// <summary>A light colour with a dark body beside it reads; a pale one burns white in the day: keep it saturated.</summary>
        private static Color Vivid(Color c)
        {
            float h, s, v;
            Color.RGBToHSV(c, out h, out s, out v);
            if (s < 0.1f) return new Color(v * 0.6f, v * 0.6f, v * 0.62f);
            return Color.HSVToRGB(h, Mathf.Max(s, 0.72f), Mathf.Clamp(v, 0.55f, 1f));
        }

        // ------------------------------------------------------------------ story and shop guns

        /// <summary>
        /// The makers' look for a story or shop gun that is not a loot gun: which archetype and maker it is drawn as (Common,
        /// so dull and whole, with the maker's own heart). Null for everything that is not such a gun. Looks only: the gun's
        /// numbers stay in Weapons.
        /// </summary>
        public static LootGun StoryLook(WeaponId id)
        {
            LootArchetype a;
            LootMaker m;
            switch (id)
            {
                case WeaponId.VectorSidearm: a = LootArchetype.Pistol; m = LootMaker.Saltglass; break;
                case WeaponId.BrassHammer: a = LootArchetype.HandCannon; m = LootMaker.Brassjaw; break;
                case WeaponId.CoilBurst: a = LootArchetype.Smg; m = LootMaker.Oddwire; break;
                case WeaponId.MicroSpray: a = LootArchetype.Smg; m = LootMaker.Cinderline; break;
                case WeaponId.GlassShot: a = LootArchetype.Shotgun; m = LootMaker.Saltglass; break;
                case WeaponId.RiotDrum: a = LootArchetype.Shotgun; m = LootMaker.Dunehold; break;
                case WeaponId.ArcCarbine: a = LootArchetype.AssaultRifle; m = LootMaker.Oddwire; break;
                case WeaponId.CinderLMG: a = LootArchetype.AssaultRifle; m = LootMaker.Cinderline; break;
                case WeaponId.LongWatch: a = LootArchetype.Sniper; m = LootMaker.Veyra; break;
                case WeaponId.PulseLauncher: a = LootArchetype.Launcher; m = LootMaker.Dunehold; break;
                case WeaponId.Hammerhead: a = LootArchetype.Launcher; m = LootMaker.Brassjaw; break;
                case WeaponId.Buzzsaw: a = LootArchetype.Smg; m = LootMaker.Brassjaw; break;
                default: return null;
            }
            Element[] heart = { Element.Frost, Element.Ember, Element.Void, Element.Ember, Element.Ember, Element.Volt };
            LootGun g = new LootGun { Archetype = a, Maker = m, Rarity = Rarity.Common, Element = heart[(int)m], Name = id.ToString() };
            // The shoulder pod for the rocket launcher, the plain frame for everything else.
            if (id == WeaponId.Hammerhead) g.Parts[(int)LootPart.Body] = 2;
            if (id == WeaponId.CinderLMG) g.Parts[(int)LootPart.Barrel] = 3;
            return g;
        }

        /// <summary>
        /// A story or shop gun in its maker's look, with its Muzzle and (on two-handed ones) Foregrip child, or null when the
        /// look is off, its shader is missing or the weapon is not such a gun: the caller then builds the old model.
        /// </summary>
        public static GameObject CreateStory(WeaponId id, string name, Transform parent, out Transform muzzle)
        {
            muzzle = null;
            LootGun g = StoryLook(id);
            if (g == null || LookMaterial(g) == null) return null;
            return CreateBase(g, name, parent, out muzzle);
        }

        // ------------------------------------------------------------------ review

        /// <summary>Stands the six makers (the same long gun, Epic) on small stands before the camera. Calling it again takes them away.</summary>
        public static void DebugRow() { DebugStand(-1); }

        /// <summary>Stands the six rarities of one maker's long gun before the camera (maker 0 to 5). Calling it again takes them away.</summary>
        public static void DebugRarity(int maker = 3) { DebugStand(Mathf.Clamp(maker, 0, 5)); }

        private static void DebugStand(int maker)
        {
            if (_debugRow != null)
            {
                Object.Destroy(_debugRow);
                _debugRow = null;
                return;
            }
            Camera cam = Camera.main;
            if (cam == null) return;
            Vector3 fwd = cam.transform.forward;
            fwd.y = 0f;
            fwd = fwd.sqrMagnitude > 0.001f ? fwd.normalized : Vector3.forward;
            Vector3 right = Vector3.Cross(Vector3.up, fwd);
            _debugRow = new GameObject("Loot gun review row");
            _debugRow.transform.position = cam.transform.position + fwd * 3f - Vector3.up * 0.45f;
            for (int i = 0; i < 6; i++)
            {
                LootGun g = LootGenerator.Generate(9100 + i * 37, 10, maker < 0 ? Rarity.Epic : (Rarity)i, (int)LootArchetype.AssaultRifle, maker < 0 ? i : maker);
                if (g == null) continue;
                Vector3 at = _debugRow.transform.position + right * ((i - 2.5f) * 0.85f);
                GameObject stand = Shapes.Box("Stand " + i, _debugRow.transform, Vector3.zero, new Vector3(0.12f, 0.9f, 0.12f), Mats.DarkMetal, false);
                stand.transform.position = at - Vector3.up * 0.55f;
                Transform muzzle;
                GameObject gun = CreateBase(g, "Review " + g.Maker + " " + g.Rarity, _debugRow.transform, out muzzle);
                // The butt toward the camera, as the player sees a gun he holds.
                gun.transform.SetPositionAndRotation(at - fwd * 0.2f, Quaternion.LookRotation(fwd, Vector3.up));
            }
        }
    }
}
