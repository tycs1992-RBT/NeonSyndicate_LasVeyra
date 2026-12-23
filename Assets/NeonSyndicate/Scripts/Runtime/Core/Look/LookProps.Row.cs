using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>For pictures: a labelled row of every made thing in front of the player, page by page, built by the game's own builders.</summary>
    public static partial class LookProps
    {
        /// <summary>How many pages Row knows.</summary>
        public const int RowPages = 8;
        private static GameObject _row;
        private static int _rowPage = -1, _rowAsked = -1;

        private static readonly string[][] RowKinds =
        {
            new[] { "money", "health", "armour", "key", "gear", "data crystal", "shard", "relic" },
            new[] { "chest 1", "chest 1 open", "chest 2", "chest 2 open", "chest 3", "chest 3 open" },
            new[] { "Crate", "Cache", "Satchel", "Crystal", "Mote", "Feather", "Campfire", "Brazier" },
            new[] { "Board", "Altar", "Shrine", "Anvil", "Forge", "Totem", "Soapbox" },
            new[] { "Stall", "Jammer", "BusStop", "Cones", "Tracks" },
            new[] { "Wreck", "Boat", "Scaffold", "Bike" },
            new[] { "spell stone", "emblem", "forge anvil", "listener", "menders", "prop_bench", "ledger" },
            new[] { "prop_barrel", "prop_sack", "prop_toolbox", "prop_lantern", "prop_radio", "prop_medcase", "prop_crate_open" }
        };

        // Metres between two things of a page, and from the player to the row: a whole page fits into one picture.
        private static readonly float[] RowGap = { 1.35f, 3.3f, 1.8f, 2.8f, 4.2f, 5.5f, 1.75f, 1.2f };
        private static readonly float[] RowAway = { 6f, 7.5f, 6f, 7.5f, 8f, 11f, 6f, 6f };

        /// <summary>
        /// Puts page 0 to 7 of the looks in a row 6 m in front of the player (large things a little further). The same page asked for again gives
        /// the next one, and after the last page the row is taken away. A page below 0 takes it away at once.
        /// </summary>
        public static void Row(int page)
        {
            int show = LookPropsRules.RowPage(page, _row != null ? _rowAsked : -1, _rowPage, RowPages);
            if (_row != null) Object.Destroy(_row);
            _row = null;
            _rowPage = _rowAsked = -1;
            if (show < 0 || Game.Player == null) return;
            Transform who = Game.Player.transform;
            Vector3 f = MathUtil.Flat(who.forward);
            f = f.sqrMagnitude < 0.01f ? Vector3.forward : f.normalized;
            Vector3 right = new Vector3(f.z, 0f, -f.x);
            _row = new GameObject("Look props row " + show);
            _rowPage = show;
            _rowAsked = page;
            string[] kinds = RowKinds[show];
            float yaw = MathUtil.YawOf(-f), gap = RowGap[show];
            for (int i = 0; i < kinds.Length; i++)
            {
                Vector3 at = PedManager.Ground(who.position + f * RowAway[show] + right * ((i - (kinds.Length - 1) * 0.5f) * gap));
                float high = 1.6f;
                try
                {
                    high = Place(kinds[i], at, yaw, _row.transform);
                }
                catch (System.Exception e)
                {
                    Log.Exception("Look props row, " + kinds[i], e);
                }
                Label(kinds[i].Replace("prop_", ""), at + Vector3.up * high, yaw, _row.transform);
            }
            Log.Info("Look props row, page " + show + " of " + (RowPages - 1) + ": " + string.Join(", ", kinds) + (LookMats.On ? "" : " (the look is off: these are the old shapes)"));
        }

        /// <summary>Builds one thing of the row and tells how high its label goes.</summary>
        private static float Place(string kind, Vector3 at, float yaw, Transform parent)
        {
            foreach (string known in QuestCatalog.Props)
            {
                if (known != kind) continue;
                QuestProps.Build(kind, at, yaw, parent, new Color(0.45f, 0.85f, 1f));
                Vector3 low, high;
                return LookPropsRules.OldSize(kind, out low, out high) ? high.y + 0.35f : 1.6f;
            }
            GameObject go = new GameObject("Row " + kind);
            go.transform.SetParent(parent, false);
            go.transform.SetPositionAndRotation(at, Quaternion.Euler(0f, yaw, 0f));
            Transform t = go.transform;
            switch (kind)
            {
                case "money": return PickRow(go, PickupKind.Cash);
                case "health": return PickRow(go, PickupKind.Health);
                case "armour": return PickRow(go, PickupKind.Armor);
                case "key": Key(NodeAt(t, 0.8f)); return 1.5f;
                case "gear": Hang(NodeAt(t, 0.8f), "prop_gearcase", Vector3.zero, new Color(1f, 0.6f, 0.15f), true); return 1.3f;
                case "data crystal": Collectible(t, CollectibleKind.DataChip, new Color(0.2f, 0.58f, 1f)); Shimmer(t, new Color(0.2f, 0.58f, 1f), 1.32f, 1.5f); return 1.7f;
                case "shard": Collectible(t, CollectibleKind.CrystalShard, new Color(0.7f, 0.35f, 1f)); Shimmer(t, new Color(0.7f, 0.35f, 1f), 1.52f, 1.5f); return 1.9f;
                case "spell stone": Collectible(t, CollectibleKind.SpellStone, new Color(1f, 0.5f, 0.2f)); return 1.5f;
                case "relic": Relic(NodeAt(t, 1.15f), NodeAt(t, 1.15f), new Color(0.4f, 0.85f, 1f)); return 1.9f;
                case "chest 1": return ChestRow(t, LootChestKind.Common, "prop_chest_1", 0.42f, 0.66f, false);
                case "chest 1 open": return ChestRow(t, LootChestKind.Common, "prop_chest_1", 0.42f, 0.66f, true);
                case "chest 2": return ChestRow(t, LootChestKind.Sealed, "prop_chest_2", 0.55f, 0.75f, false);
                case "chest 2 open": return ChestRow(t, LootChestKind.Sealed, "prop_chest_2", 0.55f, 0.75f, true);
                case "chest 3": return ChestRow(t, LootChestKind.Vault, "prop_chest_3", 0.6f, 0.95f, false);
                case "chest 3 open": return ChestRow(t, LootChestKind.Vault, "prop_chest_3", 0.6f, 0.95f, true);
                case "ledger":
                {
                    GameObject desk = BuildFixtures04E.LedgerTerminal(t, at);
                    desk.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
                    GameObject[] trophies;
                    BuildFixtures04E.TrophyCase(t, desk.transform, out trophies);
                    return 1.7f;
                }
                case "emblem": BuildFixtures04E.FittingEmblem(t, at + Vector3.down * 0.7f); return 1.8f;
                case "forge anvil": ForgeStations.Anvil(at, yaw, 1f, t, "Row anvil"); return 1.5f;
                case "listener": ForgeStations.ListeningCrystal(at, t); return 2.2f;
                case "menders": ForgeStations.MendersSign(at, yaw, t); return 2.9f;
                default:
                    if (Has(kind)) Hang(t, kind, Vector3.zero, new Color(1f, 0.72f, 0.3f));
                    return kind == "prop_bench" ? 1.8f : 1.2f;
            }
        }

        private static Transform NodeAt(Transform parent, float height)
        {
            GameObject n = new GameObject("Node");
            n.transform.SetParent(parent, false);
            n.transform.localPosition = new Vector3(0f, height, 0f);
            return n.transform;
        }

        private static float PickRow(GameObject go, PickupKind kind)
        {
            Pickup p = go.AddComponent<Pickup>();
            p.Kind = kind;
            p.Visual = NodeAt(go.transform, 0.42f);
            Pick(p);
            Shimmer(go.transform, LookPropsRules.PickupLight(kind), 0.78f, 1.05f);
            return 1.25f;
        }

        private static float ChestRow(Transform t, LootChestKind kind, string part, float h, float d, bool open)
        {
            GameObject lid = new GameObject("Lid");
            lid.transform.SetParent(t, false);
            lid.transform.localPosition = new Vector3(0f, h, -d * 0.5f);
            GameObject seal = null;
            if (kind == LootChestKind.Sealed && !open)
            {
                seal = new GameObject("Seal");
                seal.transform.SetParent(t, false);
            }
            Chest(t, lid.transform, seal, kind, LootWorld.KindColor(kind));
            if (open) lid.transform.localRotation = Quaternion.Euler(-105f, 0f, 0f);
            return kind == LootChestKind.Vault ? 1.9f : 1.6f;
        }

        private static void Label(string words, Vector3 at, float yaw, Transform parent)
        {
            Font font = Mats.UIFont;
            if (font == null) return;
            GameObject go = new GameObject("Label " + words);
            go.transform.SetParent(parent, false);
            go.transform.SetPositionAndRotation(at, Quaternion.Euler(0f, yaw + 180f, 0f));
            TextMesh t = go.AddComponent<TextMesh>();
            t.font = font;
            t.text = words;
            t.fontSize = 64;
            t.characterSize = 0.022f;
            t.anchor = TextAnchor.LowerCenter;
            t.alignment = TextAlignment.Center;
            t.color = Color.white;
            MeshRenderer r = go.GetComponent<MeshRenderer>();
            r.sharedMaterial = LookMats.On ? LookMats.Text(font) : font.material;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }
    }
}
