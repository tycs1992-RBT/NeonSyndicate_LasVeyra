using System;
using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// The four crystal powers made visible: crystals that grow on a crew's armour and on Malik's better gear, and the burst
    /// that breaks out of the ground when a power goes off. Looks only: damage, timing and armour values are untouched.
    /// </summary>
    public static class LookPower
    {
        private const string GearTag = "Gear crystals ";
        private static readonly Dictionary<string, Mesh> Crests = new Dictionary<string, Mesh>(StringComparer.Ordinal);

        /// <summary>How many bursts are on screen now (at most four, so a big fight stays fast).</summary>
        public static int Live;

        public static void ResetStatics()
        {
            Crests.Clear();
            Live = 0;
        }

        /// <summary>The crystal family behind a mark.</summary>
        public static string FamilyOf(ResonanceState s)
        {
            switch (s)
            {
                case ResonanceState.Kindled: return "ember";
                case ResonanceState.Stormlit: return "storm";
                case ResonanceState.Glassbound: return "glass";
                default: return "void";
            }
        }

        /// <summary>The one crystal family each street crew wears. Null for everyone else.</summary>
        public static string CrewFamily(string faction)
        {
            switch (faction)
            {
                case "ember_court": case "quartz_kings": return "ember";
                case "static_saints": case "roof_oni": return "storm";
                case "brass_union": case "mirage_lotus": case "hollow_cult": return "void";
                case "glass_jury": case "canal_choir": return "glass";
                default: return null;
            }
        }

        /// <summary>The family of the crew whose home this street is.</summary>
        public static string CrewFamily(Vector3 at)
        {
            District home = CityLayout.DistrictAt(at);
            foreach (FactionDef f in FactionDb.All)
                if (f.Kind == FactionKind.Syndicate && f.Home == home) return CrewFamily(f.Id);
            return null;
        }

        /// <summary>A gang member wears its gang's crystals, any other hostile fighter those of the crew that owns the street.</summary>
        public static string CrewOf(NpcController n)
        {
            if (n == null) return null;
            FactionDef gang = n.GangId >= 0 ? FactionDb.ForGang(n.GangId) : null;
            if (gang != null) return CrewFamily(gang.Id);
            return n.Role == NpcRole.Enemy || n.Role == NpcRole.Gang ? CrewFamily(n.transform.position) : null;
        }

        /// <summary>The crew whose cloth a fighter wears: the one its plates belong to, else its gang or its street.</summary>
        public static string ClothOf(NpcController n)
        {
            ArmorPlates plates = n != null ? n.Plates : null;
            return plates != null && plates.Loadout.Crystal != null ? plates.Loadout.Crystal : CrewOf(n);
        }

        /// <summary>The metal a crew's plates are made of: burnt iron, pale copper, old brass or polished silver.</summary>
        public static Color CrewSteel(string family)
        {
            switch (family)
            {
                case "ember": return new Color(0.17f, 0.125f, 0.11f);
                case "storm": return new Color(0.40f, 0.31f, 0.23f);
                case "void": return new Color(0.43f, 0.33f, 0.16f);
                default: return new Color(0.60f, 0.63f, 0.68f);
            }
        }

        /// <summary>The cloth of a crew: soot black, storm grey, boiler brown or knight's blue, a little different on every fighter.
        /// Anything that is not cloth keeps its usual dye.</summary>
        public static Color CrewCloth(string family, string slot, int seed, Color usual)
        {
            int k = slot == "linen" ? 0 : slot == "cloth" || slot == "vest" || slot == "coat" ? 1 : slot == "cloth2" ? 2 : slot == "denim" ? 3 : slot == "scarf" ? 4 : -1;
            if (k < 0) return usual;
            Color[] own = family == "ember" ? EmberCloth : family == "storm" ? StormCloth : family == "void" ? VoidCloth : GlassCloth;
            float shade = 0.86f + 0.07f * (Mathf.Abs(seed) % 5);
            return new Color(own[k].r * shade, own[k].g * shade, own[k].b * shade);
        }

        // Shirt, coat and vest, second cloth, trousers, scarf.
        private static readonly Color[] EmberCloth = { new Color(0.165f, 0.125f, 0.105f), new Color(0.20f, 0.15f, 0.13f), new Color(0.30f, 0.13f, 0.09f), new Color(0.17f, 0.15f, 0.145f), new Color(0.40f, 0.125f, 0.07f) };
        private static readonly Color[] StormCloth = { new Color(0.44f, 0.45f, 0.40f), new Color(0.32f, 0.40f, 0.40f), new Color(0.48f, 0.47f, 0.41f), new Color(0.26f, 0.27f, 0.26f), new Color(0.50f, 0.50f, 0.44f) };
        private static readonly Color[] VoidCloth = { new Color(0.205f, 0.175f, 0.15f), new Color(0.26f, 0.21f, 0.17f), new Color(0.33f, 0.26f, 0.16f), new Color(0.20f, 0.185f, 0.18f), new Color(0.27f, 0.16f, 0.38f) };
        private static readonly Color[] GlassCloth = { new Color(0.34f, 0.38f, 0.45f), new Color(0.17f, 0.22f, 0.36f), new Color(0.43f, 0.47f, 0.54f), new Color(0.21f, 0.24f, 0.31f), new Color(0.16f, 0.23f, 0.47f) };

        public static Color Light(string family)
        {
            switch (family)
            {
                case "ember": return new Color(1f, 0.24f, 0.06f);
                case "storm": return new Color(0.22f, 0.92f, 0.90f);
                case "glass": return new Color(0.72f, 0.90f, 1f);
                default: return new Color(0.50f, 0.22f, 0.98f);
            }
        }

        public static Material Shine(string family)
        {
            return LookMats.GearGlow(Light(family), family == "glass" ? 0.55f : family == "void" ? 1.5f : 1.2f);
        }

        /// <summary>A small crown of crystals growing out of a bone or an armour piece. Size is the height of the tallest one.</summary>
        public static GameObject Crest(Transform root, string name, Vector3 at, Vector3 outward, string family, float size, Material shine)
        {
            if (!LookMats.On || root == null || shine == null) return null;
            Mesh mesh;
            if (!Crests.TryGetValue(family, out mesh) || mesh == null)
            {
                mesh = CrestMesh(family);
                Crests[family] = mesh;
            }
            GameObject go = new GameObject(name);
            go.layer = root.gameObject.layer;
            go.transform.SetParent(root, false);
            go.transform.localPosition = at;
            go.transform.localRotation = Quaternion.FromToRotation(Vector3.up, outward.normalized);
            go.transform.localScale = Vector3.one * size;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            go.AddComponent<MeshRenderer>().sharedMaterial = shine;
            return go;
        }

        private static Mesh CrestMesh(string family)
        {
            int count;
            float thick, lean, reach;
            switch (family)
            {
                case "ember": count = 12; thick = 0.105f; lean = 0.85f; reach = 0.30f; break;
                case "storm": count = 17; thick = 0.062f; lean = 1.05f; reach = 0.26f; break;
                case "glass": count = 10; thick = 0.100f; lean = 0.60f; reach = 0.26f; break;
                default: count = 8; thick = 0.185f; lean = 0.55f; reach = 0.32f; break;
            }
            List<Vector3> p = new List<Vector3>(), n = new List<Vector3>();
            List<int> t = new List<int>();
            for (int i = 0; i < count; i++)
            {
                float f = (i + 0.5f) / count, turn = i * 2.39996f, edge = Mathf.Sqrt(f);
                Vector3 d = new Vector3(Mathf.Cos(turn), 0f, Mathf.Sin(turn));
                float h = Mathf.Lerp(1f, 0.38f, f) * (0.80f + 0.20f * Mathf.Sin(i * 5.3f));
                LookGear.Shard(p, n, t, d * (edge * reach) - Vector3.up * 0.10f, (Vector3.up + d * (lean * edge)).normalized, thick * Mathf.Lerp(1f, 0.6f, f), h, turn);
            }
            for (int i = 0; i < 6 && family == "void"; i++)
            {
                Vector3 d = new Vector3(Mathf.Cos(i * 1.05f), 0f, Mathf.Sin(i * 1.05f));
                LookGear.Shard(p, n, t, d * 0.62f + Vector3.up * (0.45f + 0.35f * Mathf.Sin(i * 2.7f)), (Vector3.up + d).normalized, 0.045f, 0.15f, i);
            }
            Mesh mesh = new Mesh { name = "Look crest " + family };
            mesh.SetVertices(p);
            mesh.SetNormals(n);
            mesh.SetTriangles(t, 0);
            mesh.RecalculateBounds();
            return mesh;
        }

        /// <summary>
        /// Crystals on Malik's shoulders, bracers and back, more with every step of his best gear: none up to Uncommon, a hint
        /// of blue at Rare, full growth at Mythic. Shell and hands are the named sets worn there (-1 for none): their plates stay
        /// free up to Epic and carry small stones in their own light above it.
        /// </summary>
        public static void Dress(HumanoidRig rig, Rarity best, bool any, int shell, int hands)
        {
            if (rig == null) return;
            int step = LookMats.On && any ? (int)best : 0;
            Transform[] bones = { rig.UpperArmL, rig.UpperArmR, rig.ForearmL, rig.ForearmR, rig.Chest };
            string tag = GearTag + step + "," + shell + "," + hands;
            bool worn = false;
            foreach (Transform bone in bones)
            {
                if (bone == null) return;
                for (int i = bone.childCount - 1; i >= 0; i--)
                {
                    GameObject old = bone.GetChild(i).gameObject;
                    if (!old.name.StartsWith(GearTag, StringComparison.Ordinal)) continue;
                    if (old.name == tag) worn = true;
                    else UnityEngine.Object.Destroy(old);
                }
            }
            if (worn || step < 2) return;
            float s = Mathf.Max(0.3f, rig.Scale), big = step == 2 ? 0.075f : 0.105f + 0.022f * step;
            string family = step == 2 ? "glass" : step == 3 ? "void" : step == 4 ? "ember" : "storm";
            Material shine = LookMats.GearGlow(GearSystem.RarityColor(best), 0.6f + 0.18f * step);
            bool plated = LookGearRules.Known(shell), braced = LookGearRules.Known(hands);
            float high = big * LookGearRules.Growth(shell, step), low = big * LookGearRules.Growth(hands, step);
            Material top = plated ? LookMats.GearGlow(LookGearRules.Light(shell), 0.5f + 0.15f * step) : shine;
            Material arm = braced ? LookMats.GearGlow(LookGearRules.Light(hands), 0.5f + 0.15f * step) : shine;
            // The plates of a set stand further out than his coat, so what grows on them starts further out too.
            float wide = plated ? 0.055f : 0f, far = braced ? 0.022f : 0f;
            for (int side = 0; side < 2; side++)
            {
                float x = side == 0 ? -1f : 1f;
                if (high > 0f) Crest(bones[side], tag, new Vector3((0.050f + wide) * x, 0.045f + wide, -0.025f - wide * 0.4f) * s, new Vector3(0.80f * x, 1f, -0.40f), family, high * s, top);
                if (step > 2 && low > 0f) Crest(bones[2 + side], tag, new Vector3((0.036f + far) * x, -0.085f, -0.012f) * s, new Vector3(x, 0.85f, -0.35f), family, low * 0.62f * s, arm);
            }
            if (step > 3) Crest(bones[4], tag, new Vector3(0f, 0.13f, -0.135f - wide * 0.4f) * s, new Vector3(0f, 0.65f, -1f), family, high * 0.85f * s, top);
        }

        /// <summary>Crystals break out of the street around a target, throw their light on the wet stone and are gone in half a second.</summary>
        public static void Burst(Vector3 feet, Vector3 at, ResonanceState mark, float size) { Burst(feet, at, mark, size, 9f); }

        /// <summary>The same with the strength of its one short lamp given (0: none), for bursts that come two or three at one spot.</summary>
        public static void Burst(Vector3 feet, Vector3 at, ResonanceState mark, float size, float lamp)
        {
            if (!LookMats.On || Live >= 4) return;
            Vector3 ground = PedManager.Ground(feet + Vector3.up * 0.5f);
            if (Mathf.Abs(ground.y - feet.y) > 3f) return;
            bool calm = Game.CrystalCombat != null && Game.CrystalCombat.ReducedEffects;
            string family = FamilyOf(mark);
            GameObject go = new GameObject("Look burst " + family);
            go.transform.position = ground;
            go.AddComponent<LookPowerBurst>().Play(family, calm ? size * 0.7f : size, calm);
            if (!calm && lamp > 0f && Game.Fx != null) Game.Fx.Flash(ground + Vector3.up * (0.9f + 0.7f * size), Light(family), lamp, lamp >= 9f ? 15f : 9f, 0.30f);
        }
    }
}
