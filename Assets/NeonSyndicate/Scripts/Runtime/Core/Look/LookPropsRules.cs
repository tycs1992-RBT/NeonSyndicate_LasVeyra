using System;
using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>One made part of a prop: which file, on which moving node, where, how it is turned and how large.</summary>
    public struct LookPiece
    {
        /// <summary>Name of the part in Resources/Look/Kit, without the ending.</summary>
        public string Part;
        /// <summary>Child of the prop the part hangs from ("Bob", "Van"), or null for the prop itself.</summary>
        public string Node;
        /// <summary>Where it stands on that node, in metres.</summary>
        public Vector3 At;
        /// <summary>How it is turned there, in degrees round x, y and z.</summary>
        public Vector3 Turn;
        /// <summary>Its size along each axis; a negative one mirrors it.</summary>
        public Vector3 Scale;

        /// <summary>A part that only turns round its upright axis and keeps its proportions.</summary>
        public LookPiece(string part, Vector3 at, float yaw = 0f, float scale = 1f, string node = null)
        {
            Part = part;
            Node = node;
            At = at;
            Turn = new Vector3(0f, yaw, 0f);
            Scale = Vector3.one * scale;
        }
    }

    /// <summary>
    /// Look Revamp: which made parts stand for which thing of the quests, pickups and chests, and how large the old plain shapes were (the
    /// tests hold the new ones to that size). Only tables and plain sums, so it can be checked without the engine.
    /// </summary>
    public static class LookPropsRules
    {
        /// <summary>Every material slot a prop part may use; LookProps has a surface for each.</summary>
        public static readonly string[] Slots =
        {
            "steel", "brass", "dark", "leather", "rubber", "canvas", "wood", "stone", "cloth", "pale", "paper", "coin", "silver", "bone", "signal",
            "glow", "gem", "liquid", "core", "lens", "screen", "hot", "coals", "beacon", "glass", "paint", "chrome", "accent"
        };

        /// <summary>The parts of the pickups, chests, stations, home fixtures and collectibles (the quest props are in Of).</summary>
        public static readonly string[] Singles =
        {
            "prop_pouch", "prop_vial", "prop_shield", "prop_key", "prop_gearcase", "prop_chest_1", "prop_chest_1_lid", "prop_chest_2", "prop_chest_2_lid",
            "prop_chest_2_seal", "prop_chest_3", "prop_chest_3_lid", "prop_ledger", "prop_trophycase", "prop_trophy_0", "prop_trophy_1", "prop_trophy_2",
            "prop_trophy_3", "prop_anvil", "prop_brazier", "prop_listener", "prop_menders", "prop_bench", "prop_datachip", "prop_spellstone", "prop_relic",
            "prop_relic_ring", "prop_lantern", "prop_toolbox", "prop_barrel", "prop_sack", "prop_radio", "prop_medcase", "prop_crate_open"
        };

        private static LookPiece[] One(string part, float height = 0f, string node = null)
        {
            return new[] { new LookPiece(part, new Vector3(0f, height, 0f), 0f, 1f, node) };
        }

        /// <summary>The parts of a quest prop. Unknown names give the crate, exactly as QuestProps does.</summary>
        public static LookPiece[] Of(string kind)
        {
            switch (kind)
            {
                case "Cache": return One("prop_cache", 0f, "Bob");
                case "Crystal": return One("prop_crystal", 0f, "Bob");
                case "Mote": return One("prop_mote", 0f, "Bob");
                case "Feather": return One("prop_feather", 0f, "Bob");
                case "Satchel": return One("prop_satchel");
                case "Wreck": return Wreck();
                case "Boat": return One("prop_boat");
                case "BusStop": return One("prop_busstop");
                case "Brazier": return One("prop_brazier");
                case "Campfire": return One("prop_campfire");
                case "Shrine": return One("prop_shrine");
                case "Jammer": return One("prop_jammer");
                case "Board": return One("prop_board");
                case "Altar": return One("prop_altar");
                case "Anvil": return One("prop_anvil");
                case "Forge": return new[] { new LookPiece("prop_anvil", Vector3.zero), new LookPiece("prop_hearth", new Vector3(1.6f, 0f, 0f)) };
                case "Scaffold": return new[] { new LookPiece("prop_scaffold", Vector3.zero), new LookPiece("prop_toolbox", new Vector3(-0.7f, 2.2f, 0.25f), 24f), new LookPiece("prop_lantern", new Vector3(-1.5f, 1.98f, 0.7f)) };
                case "Cones": return One("prop_cones");
                case "Tracks": return One("prop_tracks");
                case "Soapbox": return One("prop_soapbox");
                case "Bike": return One("bike_sport", -0.12f);
                case "Stall": return new[] { new LookPiece("prop_stall", Vector3.zero), new LookPiece("prop_barrel", new Vector3(-0.98f, 0f, -0.22f)) };
                case "Totem": return One("prop_totem");
                default: return One("prop_crate");
            }
        }

        /// <summary>The robbed van: tilted as before, one door still on it, the other on the ground, its cargo beside it.</summary>
        private static LookPiece[] Wreck()
        {
            LookPiece door = new LookPiece("car_van_door", new Vector3(0f, 0f, 0.45f), 0f, 1.06f, "Van");
            door.Scale = new Vector3(-1.06f, 1.06f, 1.06f);
            LookPiece lost = new LookPiece("car_van_door", new Vector3(3.0f, -0.44f, -0.99f));
            lost.Turn = new Vector3(0f, 0f, 90f);
            return new[]
            {
                new LookPiece("car_van", new Vector3(0f, 0f, 0.45f), 0f, 1.06f, "Van"), door, new LookPiece("prop_lantern", new Vector3(0f, 2.24f, 0.5f), 0f, 0.8f, "Van"), lost,
                new LookPiece("prop_crate_open", new Vector3(-1.9f, 0f, -2f)), new LookPiece("prop_crate", new Vector3(-2.5f, 0f, -0.9f), 90f, 0.6f)
            };
        }

        /// <summary>The colour a prop shines in: its own where the old one had one, otherwise the accent it was given.</summary>
        public static Color LightOf(string kind, Color accent)
        {
            switch (kind)
            {
                case "Wreck": return new Color(1f, 0.5f, 0.15f);
                case "Boat": return new Color(0.2f, 0.9f, 0.85f);
                case "BusStop": return new Color(0.3f, 0.8f, 1f);
                case "Jammer": return new Color(0.55f, 0.6f, 1f);
                case "Brazier":
                case "Campfire":
                case "Anvil":
                case "Forge": return new Color(1f, 0.5f, 0.15f);
                case "Scaffold":
                case "Cones": return new Color(1f, 0.66f, 0.2f);
                default: return accent;
            }
        }

        /// <summary>Where a prop's flame stands (w = its size). False for props that never burn.</summary>
        public static bool FlameOf(string kind, out Vector4 flame)
        {
            switch (kind)
            {
                case "Brazier": flame = new Vector4(0f, 1.34f, 0f, 0.72f); return true;
                case "Campfire": flame = new Vector4(0f, 0.20f, 0f, 0.85f); return true;
                case "Shrine": flame = new Vector4(0f, 0.86f, 0.2f, 0.48f); return true;
                case "Forge": flame = new Vector4(1.6f, 1.24f, 0f, 0.62f); return true;
                default: flame = Vector4.zero; return false;
            }
        }

        /// <summary>How high the bobbing node of a prop floats (0 for props that stand).</summary>
        public static float BobOf(string kind)
        {
            switch (kind)
            {
                case "Cache": return 0.8f;
                case "Crystal": return 1.1f;
                case "Mote":
                case "Feather": return 1f;
                default: return 0f;
            }
        }

        /// <summary>The room the old plain shapes filled, measured from the ground point of the prop. False for a kind without a size.</summary>
        public static bool OldSize(string kind, out Vector3 low, out Vector3 high)
        {
            switch (kind)
            {
                case "Crate": low = new Vector3(-0.56f, 0f, -0.42f); high = new Vector3(0.56f, 0.84f, 0.42f); return true;
                case "Cache": low = new Vector3(-0.24f, 0.65f, -0.24f); high = new Vector3(0.24f, 0.98f, 0.24f); return true;
                case "Satchel": low = new Vector3(-0.25f, 0f, -0.15f); high = new Vector3(0.25f, 0.41f, 0.15f); return true;
                case "Wreck": low = new Vector3(-2.8f, 0f, -2.7f); high = new Vector3(2.45f, 2.55f, 3.6f); return true;
                case "Boat": low = new Vector3(-1.3f, 0f, -3.75f); high = new Vector3(1.3f, 2.7f, 4.9f); return true;
                case "BusStop": low = new Vector3(-1.8f, 0f, -0.75f); high = new Vector3(2.24f, 2.66f, 0.75f); return true;
                case "Brazier": low = new Vector3(-0.375f, 0f, -0.375f); high = new Vector3(0.375f, 1.33f, 0.375f); return true;
                case "Campfire": low = new Vector3(-0.7f, 0f, -0.63f); high = new Vector3(0.7f, 0.25f, 0.63f); return true;
                case "Shrine": low = new Vector3(-0.8f, 0f, -0.8f); high = new Vector3(0.8f, 2.45f, 0.8f); return true;
                case "Jammer": low = new Vector3(-0.6f, 0f, -0.45f); high = new Vector3(0.6f, 5.43f, 0.48f); return true;
                case "Crystal": low = new Vector3(-0.25f, 0.55f, -0.25f); high = new Vector3(0.25f, 1.65f, 0.25f); return true;
                case "Mote": low = new Vector3(-0.135f, 0.7f, -0.135f); high = new Vector3(0.135f, 1.3f, 0.135f); return true;
                case "Feather": low = new Vector3(-0.025f, 0.975f, -0.45f); high = new Vector3(0.17f, 1.025f, 0.45f); return true;
                case "Board": low = new Vector3(-0.925f, 0f, -0.05f); high = new Vector3(0.925f, 1.98f, 0.06f); return true;
                case "Altar": low = new Vector3(-1f, 0f, -0.55f); high = new Vector3(1f, 0.92f, 0.55f); return true;
                case "Anvil": low = new Vector3(-0.3f, 0f, -0.55f); high = new Vector3(0.3f, 0.9f, 0.55f); return true;
                case "Forge": low = new Vector3(-0.3f, 0f, -0.6f); high = new Vector3(2.3f, 1.25f, 0.6f); return true;
                case "Scaffold": low = new Vector3(-1.6f, 0f, -0.77f); high = new Vector3(1.6f, 5f, 0.75f); return true;
                case "Cones": low = new Vector3(-1.96f, 0f, -0.16f); high = new Vector3(1.96f, 0.7f, 0.86f); return true;
                case "Tracks": low = new Vector3(-0.39f, 0.01f, -2.19f); high = new Vector3(0.39f, 0.03f, 2.19f); return true;
                case "Soapbox": low = new Vector3(-0.45f, 0f, -0.4f); high = new Vector3(0.95f, 1.5f, 0.4f); return true;
                case "Bike": low = new Vector3(-0.18f, 0f, -1.1f); high = new Vector3(0.18f, 1.03f, 1.1f); return true;
                case "Stall": low = new Vector3(-1.4f, 0f, -0.6f); high = new Vector3(1.4f, 2.34f, 1f); return true;
                case "Totem": low = new Vector3(-0.23f, 0f, -0.23f); high = new Vector3(0.23f, 3.65f, 0.23f); return true;
                default: low = high = Vector3.zero; return false;
            }
        }

        /// <summary>A point of a part as it stands in the prop: scaled, turned (z, then x, then y, as the engine does) and moved.</summary>
        public static Vector3 Placed(LookPiece p, Vector3 v)
        {
            v = Rolled(new Vector3(v.x * p.Scale.x, v.y * p.Scale.y, v.z * p.Scale.z), p.Turn) + p.At;
            return p.Node == "Van" ? Rolled(v, new Vector3(4f, 0f, 14f)) : v;
        }

        private static Vector3 Rolled(Vector3 v, Vector3 deg)
        {
            float c = Mathf.Cos(deg.z * Mathf.Deg2Rad), s = Mathf.Sin(deg.z * Mathf.Deg2Rad);
            v = new Vector3(v.x * c - v.y * s, v.x * s + v.y * c, v.z);
            c = Mathf.Cos(deg.x * Mathf.Deg2Rad);
            s = Mathf.Sin(deg.x * Mathf.Deg2Rad);
            v = new Vector3(v.x, v.y * c - v.z * s, v.y * s + v.z * c);
            c = Mathf.Cos(deg.y * Mathf.Deg2Rad);
            s = Mathf.Sin(deg.y * Mathf.Deg2Rad);
            return new Vector3(v.x * c + v.z * s, v.y, -v.x * s + v.z * c);
        }

        // ------------------------------------------------------------------ pickups

        /// <summary>The made part of a pickup, or null for a weapon (which already is a real gun).</summary>
        public static string PickupPart(PickupKind kind)
        {
            switch (kind)
            {
                case PickupKind.Cash: return "prop_pouch";
                case PickupKind.Health: return "prop_vial";
                case PickupKind.Armor: return "prop_shield";
                default: return null;
            }
        }

        /// <summary>How far the part is lowered so that it turns round its own middle.</summary>
        public static float PickupDrop(PickupKind kind)
        {
            return kind == PickupKind.Cash ? 0.15f : (kind == PickupKind.Health ? 0.215f : 0f);
        }

        /// <summary>The colour of the shimmer on the ground: warm for money and guns, red for health, blue for armour.</summary>
        public static Color PickupLight(PickupKind kind)
        {
            switch (kind)
            {
                case PickupKind.Health: return new Color(1f, 0.22f, 0.16f);
                case PickupKind.Armor: return new Color(0.30f, 0.56f, 1f);
                case PickupKind.Weapon: return new Color(1f, 0.80f, 0.42f);
                default: return new Color(1f, 0.72f, 0.30f);
            }
        }

        /// <summary>Height of a pickup's middle at a moment: low over the ground with a slow breath.</summary>
        public static float PickupHeight(float time)
        {
            return 0.42f + Mathf.Sin(time * 1.7f) * 0.035f;
        }

        /// <summary>Turning speed of a pickup, a key or a gear case, in degrees a second.</summary>
        public const float Turning = 40f;

        /// <summary>How bright the little star over a pickup stands (0 to 1): a short glint every two seconds, calm when effects are reduced.</summary>
        public static float Twinkle(float time, bool calm)
        {
            if (calm) return 0.45f;
            float t = Mathf.Repeat(time, 2.1f) / 0.7f;
            return t >= 1f ? 0.12f : 0.12f + 0.88f * Mathf.Sin(t * Mathf.PI) * Mathf.Sin(t * Mathf.PI);
        }

        /// <summary>
        /// Which page of the picture row comes next: the page asked for, or the one after the page shown when the same call is made again.
        /// asked is the page of the last call (-1 when no row stands). Gives -1 when the row is to go away.
        /// </summary>
        public static int RowPage(int page, int asked, int shown, int pages)
        {
            int next = page >= 0 && page == asked ? shown + 1 : page;
            return next < 0 || next >= pages ? -1 : next;
        }

        /// <summary>All parts any prop uses, each once.</summary>
        public static List<string> AllParts()
        {
            HashSet<string> seen = new HashSet<string>(StringComparer.Ordinal);
            List<string> all = new List<string>();
            foreach (string s in Singles) if (seen.Add(s)) all.Add(s);
            foreach (string kind in QuestCatalog.Props)
                foreach (LookPiece p in Of(kind)) if (seen.Add(p.Part)) all.Add(p.Part);
            return all;
        }
    }
}
