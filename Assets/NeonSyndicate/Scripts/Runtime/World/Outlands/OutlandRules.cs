using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>The six kinds of things to do at the named places of the wilds.</summary>
    public enum OutlandKind
    {
        /// <summary>Crystals ring one after the other; strike them in the same order.</summary>
        Chimes,
        /// <summary>Run, leap or fly through rings of light before the light fades.</summary>
        SkyTrail,
        /// <summary>A nest of wild creatures with a named champion.</summary>
        Nest,
        /// <summary>An old stone that wants powers of one crystal family.</summary>
        Waystone,
        /// <summary>A stranded traveller, a lost pack and a small choice.</summary>
        Traveller,
        /// <summary>A crystal that sings under the ground, louder the closer you are.</summary>
        Singer
    }

    /// <summary>How the player crosses a sky trail: with the travel powers he has.</summary>
    public enum OutlandWay { Ground, Leap, Flight }

    /// <summary>One thing to do in the wilds: at which place, of which kind, and what it gives.</summary>
    public sealed class OutlandTask
    {
        public WildSiteKind Place;
        /// <summary>For places that exist twice (the nomad camps): the first or the second.</summary>
        public int Nth;
        public OutlandKind Kind;
        /// <summary>The colour of its crystals; for a waystone also the powers it wants.</summary>
        public WarFamily Family = WarFamily.Glass;
        public int Seed;
        public string Title = "", Goal = "";
        public int Money, Lumen;
        public string Material = "";
        public int Count;
        /// <summary>Rarity of the gun in the reward, or -1 for none.</summary>
        public int Gun = -1;
        /// <summary>Creatures of a nest or of an ambush.</summary>
        public string Creature = "", Champion = "", ChampionName = "";
        public int Pack;
        /// <summary>The traveller's name.</summary>
        public string Who = "";
    }

    /// <summary>
    /// The rules of the outer lands, engine-free and tested offline: what each named place offers and pays, how a chime
    /// puzzle, a sky trail, a waystone and a buried song behave, how skill point pieces add up, and when a camp may be
    /// used. Placement is in OutlandPlanner, the running game in OutlandSystem.
    /// </summary>
    public static class OutlandRules
    {
        /// <summary>This many pieces make one skill point.</summary>
        public const int PiecesPerPoint = 3;
        /// <summary>Paid once when every place is done.</summary>
        public const int AllDoneMoney = 8000, AllDoneLumen = 1500;

        /// <summary>What each named place offers. One row per kind of place, two for the nomad camps.</summary>
        public static readonly OutlandTask[] Tasks =
        {
            new OutlandTask { Place = WildSiteKind.HoodooMaze, Kind = OutlandKind.Singer, Family = WarFamily.Ember, Seed = 11, Title = "The Song in the Maze",
                Goal = "Follow a singing crystal through the rock towers and dig up what it guards.", Money = 900, Lumen = 150, Material = "shard_chunk", Count = 4, Gun = (int)Rarity.Rare },
            new OutlandTask { Place = WildSiteKind.SunkenTemple, Kind = OutlandKind.Chimes, Family = WarFamily.Void, Seed = 23, Title = "The Temple Chimes",
                Goal = "Strike the crystals in the order they rang.", Money = 500, Lumen = 300, Material = "rift_shard", Count = 2 },
            new OutlandTask { Place = WildSiteKind.StoneCircle, Kind = OutlandKind.Waystone, Family = WarFamily.Ember, Seed = 37, Title = "The Sun Stone",
                Goal = "Wake the old stone with Ember powers.", Money = 400, Lumen = 250, Material = "ember_crystal", Count = 3 },
            new OutlandTask { Place = WildSiteKind.Watchtower, Kind = OutlandKind.SkyTrail, Family = WarFamily.Ember, Seed = 41, Title = "The Redwatch Round",
                Goal = "Cross every ring of light around the tower in time.", Money = 1200, Lumen = 200, Material = "wyvern_membrane", Count = 3 },
            new OutlandTask { Place = WildSiteKind.TitanBones, Kind = OutlandKind.Nest, Family = WarFamily.Void, Seed = 53, Title = "The Nest in the Ribs",
                Goal = "Clear the nest and beat Old Rattlecrown.", Money = 800, Lumen = 250, Gun = (int)Rarity.Epic, Creature = "ash_burrower", Pack = 4, Champion = "quartz_drake", ChampionName = "Old Rattlecrown" },
            new OutlandTask { Place = WildSiteKind.SkyshipWreck, Kind = OutlandKind.Singer, Family = WarFamily.Storm, Seed = 67, Title = "The Dawnstrider's Strongbox",
                Goal = "The ship's crystal still sings under the sand. Find it.", Money = 1500, Lumen = 150, Material = "core_volt", Count = 1, Gun = (int)Rarity.Rare },
            new OutlandTask { Place = WildSiteKind.Oasis, Kind = OutlandKind.Chimes, Family = WarFamily.Storm, Seed = 71, Title = "The Mirrorwell Song",
                Goal = "Strike the crystals in the order they rang.", Money = 500, Lumen = 300, Material = "mirror_glass", Count = 3 },
            new OutlandTask { Place = WildSiteKind.NomadCamp, Nth = 0, Kind = OutlandKind.Traveller, Family = WarFamily.Glass, Seed = 83, Title = "The Water Carrier",
                Goal = "Bring Oren Tallow the pack he lost.", Money = 900, Lumen = 200, Material = "glass_chitin", Count = 4, Who = "Oren Tallow" },
            new OutlandTask { Place = WildSiteKind.CrystalGrove, Kind = OutlandKind.Chimes, Family = WarFamily.Glass, Seed = 97, Title = "The Choir of the Grove",
                Goal = "Strike the crystals in the order they rang.", Money = 500, Lumen = 350, Material = "glass_chitin", Count = 8 },
            new OutlandTask { Place = WildSiteKind.GeyserFlats, Kind = OutlandKind.SkyTrail, Family = WarFamily.Storm, Seed = 101, Title = "Above the Breathing Flats",
                Goal = "Cross every ring of light around the geysers in time.", Money = 1200, Lumen = 200, Material = "sun_feather", Count = 2 },
            new OutlandTask { Place = WildSiteKind.Obelisks, Kind = OutlandKind.Waystone, Family = WarFamily.Storm, Seed = 113, Title = "The Shardwatch Stone",
                Goal = "Wake the old stone with Storm powers.", Money = 400, Lumen = 250, Material = "core_volt", Count = 1 },
            new OutlandTask { Place = WildSiteKind.RuinedVillage, Kind = OutlandKind.Nest, Family = WarFamily.Ember, Seed = 127, Title = "What Moved into Emberfall",
                Goal = "Clear the nest and beat Sootmother.", Money = 800, Lumen = 250, Gun = (int)Rarity.Epic, Creature = "ember_scavenger", Pack = 4, Champion = "kiln_crab", ChampionName = "Sootmother" },
            new OutlandTask { Place = WildSiteKind.WindRelay, Kind = OutlandKind.SkyTrail, Family = WarFamily.Glass, Seed = 131, Title = "The Old Relay Run",
                Goal = "Cross every ring of light around the turbines in time.", Money = 1200, Lumen = 200, Material = "griffin_heart", Count = 1 },
            new OutlandTask { Place = WildSiteKind.NomadCamp, Nth = 1, Kind = OutlandKind.Traveller, Family = WarFamily.Ember, Seed = 149, Title = "The Salt Trader",
                Goal = "Bring Sela Varn the pack she lost. Something else has found it.", Money = 1100, Lumen = 250, Material = "ember_crystal", Count = 2, Creature = "glass_mite", Pack = 3, Who = "Sela Varn" },
            new OutlandTask { Place = WildSiteKind.IceCave, Kind = OutlandKind.Nest, Family = WarFamily.Glass, Seed = 151, Title = "The Frostmaw Den",
                Goal = "Clear the den and beat Paleclaw.", Money = 900, Lumen = 300, Material = "frost_essence", Count = 3, Gun = (int)Rarity.Epic, Creature = "frost_stalker", Pack = 3, Champion = "rime_griffin", ChampionName = "Paleclaw" },
            new OutlandTask { Place = WildSiteKind.FrozenWreck, Kind = OutlandKind.Singer, Family = WarFamily.Glass, Seed = 163, Title = "The Last Song of the Barge",
                Goal = "A crystal sings under the snow beside the barge. Find it.", Money = 1000, Lumen = 200, Material = "glacier_shard", Count = 3, Gun = (int)Rarity.Rare },
            new OutlandTask { Place = WildSiteKind.HotSpring, Kind = OutlandKind.Waystone, Family = WarFamily.Glass, Seed = 173, Title = "The Steam Stone",
                Goal = "Wake the old stone with Glass powers.", Money = 400, Lumen = 250, Material = "frost_essence", Count = 3 },
        };

        /// <summary>The thing to do at a place (nth counts places of the same kind), or null.</summary>
        public static OutlandTask For(WildSiteKind place, int nth)
        {
            OutlandTask first = null;
            foreach (OutlandTask t in Tasks)
            {
                if (t.Place != place) continue;
                if (t.Nth == nth) return t;
                if (first == null) first = t;
            }
            return first;
        }

        /// <summary>One plain sentence about how to play a kind, shown when it starts for the first time.</summary>
        public static string HowTo(OutlandKind kind)
        {
            switch (kind)
            {
                case OutlandKind.Chimes: return "Watch and listen. Then strike the crystals in the same order with E / Y or with a hit.";
                case OutlandKind.SkyTrail: return "The clock starts at the first ring. Run, leap or fly through the bright one.";
                case OutlandKind.Nest: return "Clear the nest. When most of it is gone, its champion comes.";
                case OutlandKind.Waystone: return "Stand in the ring of light and use a power of the stone's colour.";
                case OutlandKind.Traveller: return "Follow the mark on the map to the lost pack and bring it back.";
                default: return "The crystal sings louder and faster the closer you are. Dig with E / Y.";
            }
        }

        // ------------------------------------------------------------------ pieces

        /// <summary>Adds skill point pieces. Returns what is left over; points is how many full skill points came out.</summary>
        public static int AddPieces(int have, int gained, out int points)
        {
            int n = Mathf.Max(0, have) + Mathf.Max(0, gained);
            points = n / PiecesPerPoint;
            return n % PiecesPerPoint;
        }

        // ------------------------------------------------------------------ chimes

        public const int ChimeRounds = 3;
        /// <summary>Wrong strikes until the crystals fall silent (a new try is free).</summary>
        public const int ChimeMisses = 4;
        /// <summary>The longest order (the size of the array ChimeOrder fills).</summary>
        public const int ChimeMost = 5;
        private static readonly float[] ChimeScale = { 1f, 1.125f, 1.25f, 1.5f, 1.667f, 2f };

        /// <summary>How many strikes a round has: three, four, five.</summary>
        public static int ChimeLength(int round) { return Mathf.Clamp(3 + round, 3, ChimeMost); }

        /// <summary>The order of a round (never the same crystal twice in a row). Returns its length.</summary>
        public static int ChimeOrder(int seed, int round, int stones, int[] into)
        {
            int n = Mathf.Min(ChimeLength(round), into.Length), last = -1;
            for (int i = 0; i < n; i++)
            {
                int pick = Mathf.Min(stones - 1, Mathf.FloorToInt(MathUtil.Hash01(seed * 31 + round * 7, i * 13 + 5) * stones));
                if (pick == last) pick = (pick + 1 + Mathf.FloorToInt(MathUtil.Hash01(seed, i + round * 17) * (stones - 1))) % stones;
                if (pick == last) pick = (pick + 1) % stones;
                into[i] = pick;
                last = pick;
            }
            return n;
        }

        /// <summary>The note of a crystal as a pitch factor (a five-tone scale, so every order sounds like a tune).</summary>
        public static float ChimePitch(int stone) { return ChimeScale[Mathf.Clamp(stone, 0, ChimeScale.Length - 1)]; }

        /// <summary>Seconds between two crystals while they show the order: slower after mistakes.</summary>
        public static float ChimeGap(int misses) { return 0.62f + 0.13f * Mathf.Clamp(misses, 0, 3); }

        // ------------------------------------------------------------------ sky trails

        public const int TrailRings = 8;
        /// <summary>How close to a ring's middle counts as through it.</summary>
        public const float TrailReach = 3.6f;

        /// <summary>The best way the player has: flying, leaping or running.</summary>
        public static OutlandWay WayFor(bool leap, bool flight) { return flight ? OutlandWay.Flight : leap ? OutlandWay.Leap : OutlandWay.Ground; }

        /// <summary>Height of a ring's middle over the ground: low for runners, up and down for leapers, a climb and a dive for flyers.</summary>
        public static float TrailHeight(OutlandWay way, int ring, int count)
        {
            float t = count > 1 ? Mathf.Clamp01(ring / (float)(count - 1)) : 0f;
            switch (way)
            {
                case OutlandWay.Flight: return 3f + 36f * Mathf.Sin(t * Mathf.PI) + (ring % 2 == 1 ? 3f : 0f);
                case OutlandWay.Leap: return ring % 2 == 0 ? 1.9f : 5.5f + 2.5f * Mathf.Sin(t * Mathf.PI);
                default: return 1.7f;
            }
        }

        /// <summary>The time for a trail in seconds: its length at a fair speed for the way, plus a little for every ring.</summary>
        public static float TrailTime(IList<Vector3> rings, OutlandWay way)
        {
            float length = 0f;
            for (int i = 1; i < rings.Count; i++) length += (rings[i] - rings[i - 1]).magnitude;
            float speed = way == OutlandWay.Flight ? 17f : way == OutlandWay.Leap ? 11f : 9f;
            return Mathf.Ceil(length / speed + 1.1f * rings.Count + 4f);
        }

        /// <summary>True when a step from a to b passed close enough to the middle of a ring.</summary>
        public static bool Through(Vector3 a, Vector3 b, Vector3 ring, float reach)
        {
            float t;
            // Teleports and loads are no steps.
            if ((b - a).sqrMagnitude > 3600f) return (b - ring).sqrMagnitude <= reach * reach;
            return (MathUtil.ClosestPointOnSegment(a, b, ring, out t) - ring).sqrMagnitude <= reach * reach;
        }

        // ------------------------------------------------------------------ nests

        /// <summary>How much more health a species gets as a champion: about 1100 in all, never less than its own.</summary>
        public static float ChampionScale(float health) { return Mathf.Clamp(1100f / Mathf.Max(1f, health), 1f, 9f); }

        // ------------------------------------------------------------------ waystones

        public const int StoneSteps = 4;
        public const float StoneSeconds = 90f, StoneCircle = 2.4f, StoneRing = 6.4f;
        /// <summary>Crystal energy one press of E gives the stone while the player has no power of its family.</summary>
        public const float StoneGift = 22f;

        /// <summary>Where the ring of light lies for a step: degrees around the stone.</summary>
        public static float StoneAngle(int seed, int step) { return Mathf.Repeat(MathUtil.Hash01(seed, 77) * 360f + step * 137.5f, 360f); }

        /// <summary>A power was just used when its recharge jumped up.</summary>
        public static bool WasCast(float before, float now) { return now > before + 0.2f; }

        // ------------------------------------------------------------------ the buried song

        /// <summary>Finds until the cache opens.</summary>
        public const int Songs = 3;
        public const float SongSeconds = 75f, DigReach = 2.8f;

        /// <summary>How loud the song is at a distance in metres: full close by, never quite silent.</summary>
        public static float SongLoudness(float metres)
        {
            float near = Mathf.Clamp01(1f - (metres - 2.5f) / 62f);
            return Mathf.Max(0.07f, near * near);
        }

        /// <summary>Seconds between two notes of the song: a slow call far off, a quick one close by.</summary>
        public static float SongPulse(float metres) { return Mathf.Lerp(0.30f, 1.45f, Mathf.Clamp01((metres - 2f) / 48f)); }

        /// <summary>Which of the planned spots the song uses for a find (different ones within a try and from try to try).</summary>
        public static int SongSpot(int seed, int attempt, int find, int spots)
        {
            if (spots <= 0) return -1;
            int start = Mathf.FloorToInt(MathUtil.Hash01(seed + attempt * 101, 9) * spots) % spots;
            // A step of about two fifths of the circle keeps two finds in a row apart.
            int step = Mathf.Max(1, Mathf.RoundToInt(spots * 0.4f));
            if (step * 2 % spots == 0 && step > 1) step--;
            return (start + find * step) % spots;
        }

        // ------------------------------------------------------------------ camps

        public const float Morning = 7f, Evening = 19.5f;

        /// <summary>Hours to sleep from now until an hour of the day (a whole day when it is that hour already).</summary>
        public static float HoursUntil(float now, float target)
        {
            float h = Mathf.Repeat(target - now, 24f);
            return h < 0.25f ? h + 24f : h;
        }

        /// <summary>Why the player cannot rest or travel now, or an empty text when he can.</summary>
        public static string CampBlock(bool mission, bool fight, int stars, bool veil, bool task)
        {
            if (mission) return "Finish your mission first.";
            if (fight) return "Not while somebody fights you.";
            if (stars > 0) return "Not while you are hunted.";
            if (veil) return "Not from inside the Veil.";
            if (task) return "Finish what you started here first.";
            return "";
        }
    }
}
