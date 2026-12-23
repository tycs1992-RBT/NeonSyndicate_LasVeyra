using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// The looks of pickups, keys, chests, the forge and home stations and the collectibles. Every call gives false and changes nothing when the
    /// look is off or a part is missing, so the old shapes stay.
    /// </summary>
    public static partial class LookProps
    {
        // ------------------------------------------------------------------ pickups

        /// <summary>Money is a purse full of coins, health a caged vial, armour a shield. False for weapons (they already are real guns).</summary>
        public static bool Pick(Pickup p)
        {
            string part = p != null ? LookPropsRules.PickupPart(p.Kind) : null;
            if (part == null || p.Visual == null || !Has(part)) return false;
            Hang(p.Visual, part, new Vector3(0f, -LookPropsRules.PickupDrop(p.Kind), 0f), LookPropsRules.PickupLight(p.Kind), true);
            return true;
        }

        /// <summary>A pool of soft light on the ground, a thin thread of it upwards and a small glint above: easy to find, nothing hidden behind it.</summary>
        public static bool Shimmer(Transform root, Color c, float star, float wide)
        {
            if (!LookMats.On || root == null) return false;
            GameObject pool = Shapes.MeshObject("Shimmer", Shapes.QuadMesh, new[] { Mats.Glow(new Color(c.r, c.g, c.b, 0.36f)) }, root, false);
            pool.transform.localPosition = new Vector3(0f, 0.045f, 0f);
            pool.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            pool.transform.localScale = new Vector3(wide, wide, 1f);
            GameObject thread = Shapes.MeshObject("Thread", Shapes.CylinderMesh, new[] { Mats.Glow(new Color(c.r, c.g, c.b, 0.16f)) }, root, false);
            thread.transform.localPosition = new Vector3(0f, star * 0.75f, 0f);
            thread.transform.localScale = new Vector3(0.035f, star * 1.5f, 0.035f);
            GameObject glint = new GameObject("Glint");
            glint.transform.SetParent(root, false);
            glint.transform.localPosition = new Vector3(0f, star, 0f);
            Material m = Mats.Glow(Color.Lerp(new Color(c.r, c.g, c.b, 0.9f), new Color(1f, 1f, 1f, 0.9f), 0.45f));
            for (int i = 0; i < 3; i++)
            {
                GameObject ray = Shapes.MeshObject("Ray", Shapes.QuadMesh, new[] { m }, glint.transform, false);
                ray.transform.localScale = i == 0 ? new Vector3(1f, 0.075f, 1f) : (i == 1 ? new Vector3(0.075f, 1.35f, 1f) : new Vector3(0.24f, 0.24f, 1f));
            }
            glint.AddComponent<LookPropGlint>();
            return true;
        }

        /// <summary>A chest key: brass, a crystal in its bow, a tag on a ring.</summary>
        public static bool Key(Transform spin)
        {
            if (spin == null || !Has("prop_key")) return false;
            Strip(spin);
            Hang(spin, "prop_key", Vector3.zero, new Color(1f, 0.72f, 0.28f), true);
            return true;
        }

        /// <summary>A dropped piece of gear: a slim case whose seam and lock shine in the colour of its rarity.</summary>
        public static bool GearDrop(Transform icon, Color rarity)
        {
            if (icon == null || !Has("prop_gearcase")) return false;
            Bare(icon);
            Hang(icon, new LookPiece("prop_gearcase", Vector3.zero, 0f, 1f / Mathf.Max(0.05f, icon.localScale.x)), rarity, true);
            return true;
        }

        // ------------------------------------------------------------------ chests

        /// <summary>The three ranks of chest: oak and iron, brass and dark steel with a lock of its own, violet crystal. The lid keeps its hinge.</summary>
        public static bool Chest(Transform root, Transform lid, GameObject seal, LootChestKind kind, Color light)
        {
            string n = kind == LootChestKind.Sealed ? "prop_chest_2" : (kind == LootChestKind.Vault ? "prop_chest_3" : "prop_chest_1");
            if (root == null || lid == null || !Has(n, n + "_lid") || (seal != null && !Has("prop_chest_2_seal"))) return false;
            Strip(root);
            Hang(root, n, Vector3.zero, light);
            Hang(lid, n + "_lid", Vector3.zero, light);
            if (seal != null) Hang(seal.transform, "prop_chest_2_seal", Vector3.zero, light);
            return true;
        }

        /// <summary>The night's chest in the Hearthspire yard: the brass and steel chest, its crystals in the colour of what lies inside.</summary>
        public static bool NightChest(Transform root, Color light)
        {
            if (root == null || !Has("prop_chest_2", "prop_chest_2_lid", "prop_chest_2_seal")) return false;
            Strip(root);
            Hang(root, "prop_chest_2", Vector3.zero, light);
            Hang(root, "prop_chest_2_lid", new Vector3(0f, 0.55f, -0.375f), light);
            Hang(root, "prop_chest_2_seal", Vector3.zero, light);
            return true;
        }

        // ------------------------------------------------------------------ story things

        /// <summary>The transmitters of the story: the quests' signal machine at the size of the old cabinet and mast.</summary>
        public static bool Mast(Transform root)
        {
            if (root == null || !Has("prop_jammer")) return false;
            Strip(root);
            Hang(root, new LookPiece("prop_jammer", Vector3.zero, 0f, 1.36f), new Color(0.55f, 0.6f, 1f));
            return true;
        }

        /// <summary>A data drive on the ground: the crystal chip in its brass clasp. The box itself keeps its stretched size, so the part undoes it.</summary>
        public static bool Drive(Transform box, Color light)
        {
            if (box == null || !Has("prop_datachip")) return false;
            Bare(box);
            LookPiece p = new LookPiece("prop_datachip", Vector3.zero);
            Vector3 s = box.localScale;
            p.Scale = new Vector3(1f / Mathf.Max(0.01f, s.x), 1f / Mathf.Max(0.01f, s.y), 1f / Mathf.Max(0.01f, s.z));
            Hang(box, p, light, true);
            return true;
        }

        // ------------------------------------------------------------------ stations

        /// <summary>An anvil on its stump (the horn to the right, as before) with a fire bowl beside it.</summary>
        public static bool Anvil(Transform root, float s)
        {
            if (root == null || !Has("prop_anvil", "prop_brazier")) return false;
            Color fire = new Color(1f, 0.5f, 0.15f);
            Strip(root);
            Hang(root, new LookPiece("prop_anvil", Vector3.zero, 90f, 0.92f * s), fire);
            Hang(root, new LookPiece("prop_brazier", new Vector3(-0.75f, 0f, 0.15f) * s, 0f, 0.56f * s), fire);
            LookRoadStopView.Flame(root, new Vector3(-0.75f * s, 0.74f * s, 0.15f * s), 0.36f * s, Color.white);
            return true;
        }

        /// <summary>The listening crystal over its ribbed plinth; the turning node stays the one the game turns.</summary>
        public static bool Listener(Transform root, Transform crystal)
        {
            if (root == null || crystal == null || !Has("prop_listener", "prop_crystal")) return false;
            Color violet = new Color(0.62f, 0.4f, 1f);
            Strip(root, crystal);
            Bare(crystal);
            Hang(root, "prop_listener", Vector3.zero, violet);
            Hang(crystal, new LookPiece("prop_crystal", Vector3.zero, 0f, 0.66f / Mathf.Max(0.05f, crystal.localScale.x)), violet);
            return true;
        }

        /// <summary>The Menders' sign: a wrought post, a cross of healing crystal, a medicine case at its foot.</summary>
        public static bool Menders(Transform root)
        {
            if (root == null || !Has("prop_menders")) return false;
            Strip(root);
            Hang(root, "prop_menders", Vector3.zero, new Color(0.3f, 1f, 0.6f));
            return true;
        }

        /// <summary>The turning shield over the fitting table.</summary>
        public static bool Emblem(Transform spin, Color light)
        {
            if (spin == null || !Has("prop_shield")) return false;
            Strip(spin);
            Hang(spin, "prop_shield", Vector3.zero, light);
            return true;
        }

        /// <summary>The reward ledger's desk. The reader crystal and the status lamp stay: the game turns the one and colours the other.</summary>
        public static bool Ledger(Transform root, Transform crystal, Transform lamp)
        {
            if (root == null || !Has("prop_ledger")) return false;
            Strip(root, crystal, lamp);
            Hang(root, "prop_ledger", Vector3.zero, new Color(1f, 0.76f, 0.34f));
            return true;
        }

        /// <summary>The trophy case at home and its four trophies (each stays switched on or off by the game).</summary>
        public static bool Trophies(Transform root, GameObject[] trophies)
        {
            if (root == null || trophies == null || trophies.Length < 4 || !Has("prop_trophycase", "prop_trophy_0", "prop_trophy_1", "prop_trophy_2", "prop_trophy_3")) return false;
            Color[] lights = { new Color(1f, 0.72f, 0.3f), new Color(1f, 0.42f, 0.12f), new Color(0.45f, 0.75f, 1f), new Color(1f, 0.6f, 0.2f) };
            Strip(root);
            Hang(root, "prop_trophycase", Vector3.zero, new Color(1f, 0.85f, 0.6f));
            for (int i = 0; i < 4; i++) if (trophies[i] != null) Hang(trophies[i].transform, "prop_trophy_" + i, Vector3.zero, lights[i]);
            return true;
        }

        // ------------------------------------------------------------------ collectibles

        /// <summary>Data crystals, violet shards and spell stones.</summary>
        public static bool Collectible(Transform model, CollectibleKind kind, Color light)
        {
            if (model == null || !Has("prop_datachip", "prop_crystal", "prop_spellstone")) return false;
            Strip(model);
            LookPiece p;
            if (kind == CollectibleKind.DataChip) { p = new LookPiece("prop_datachip", new Vector3(0f, 0.7f, 0f)); p.Turn = new Vector3(-62f, 0f, 0f); }
            else if (kind == CollectibleKind.CrystalShard) p = new LookPiece("prop_crystal", new Vector3(0f, 0.9f, 0f), 0f, 0.64f);
            else p = new LookPiece("prop_spellstone", Vector3.zero);
            Hang(model, p, light, true);
            return true;
        }

        /// <summary>An Echo Relic: a caged burning crystal and the ring of splinters the game turns round it.</summary>
        public static bool Relic(Transform model, Transform ring, Color light)
        {
            if (model == null || ring == null || !Has("prop_relic", "prop_relic_ring")) return false;
            Strip(model);
            Hang(model, "prop_relic", Vector3.zero, light, true);
            Hang(ring, "prop_relic_ring", Vector3.zero, light, true);
            return true;
        }
    }

    /// <summary>The small four pointed glint over a pickup: it faces the camera and flares up for a moment every two seconds.</summary>
    public sealed class LookPropGlint : MonoBehaviour
    {
        private const float Size = 0.30f;
        private float _t;

        private void Awake()
        {
            Vector3 p = transform.position;
            _t = Mathf.Repeat(p.x * 0.37f + p.z * 0.21f, 2.1f);
            transform.localScale = Vector3.one * (Size * 0.4f);
        }

        private void LateUpdate()
        {
            _t += Time.deltaTime;
            if (Game.Cam == null) return;
            Vector3 away = transform.position - Game.Cam.transform.position;
            if (away.sqrMagnitude > 6400f || away.sqrMagnitude < 0.01f) return;
            transform.rotation = Quaternion.LookRotation(away);
            bool calm = Game.CrystalCombat != null && Game.CrystalCombat.ReducedEffects;
            transform.localScale = Vector3.one * (Size * (0.25f + 0.75f * LookPropsRules.Twinkle(_t, calm)));
        }
    }
}
