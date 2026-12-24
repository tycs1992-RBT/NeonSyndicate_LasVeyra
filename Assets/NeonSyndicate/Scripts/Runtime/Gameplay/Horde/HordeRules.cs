using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>The parts of the map a breach can open in. Saves keep the number, so new ones go to the end.</summary>
    public enum HordeRegion { Core, GlassHeights, Strip, OldSilver, Brass, Ash, Sunken, Grave, Skyrail, Redspire, Dunes, Barrens, Steppe, Frost }

    /// <summary>One tier of breach: how many come, how tough they are, and who leads them.</summary>
    public sealed class HordeTier
    {
        public string Name, Boss;
        /// <summary>Waves before the boss, and the swarmers of the first and the last wave.</summary>
        public int Waves, FirstWave, LastWave;
        /// <summary>The most swarmers alive at once.</summary>
        public int AtOnce;
        /// <summary>A swarmer's health as a share of one light hit of a beginner's ember blade, and the damage of its bite.</summary>
        public float Health, Bite;
        /// <summary>Full enemies in each wave from the second on; whether one of them is an elite; whether a captain comes.</summary>
        public int FullLeast, FullMost;
        public bool Elite, Captain;
        public WarFamily BossFamily;
    }

    /// <summary>One full enemy that steps out among the swarm.</summary>
    public struct HordeFoe
    {
        public CrewKind Kind;
        /// <summary>0 ordinary, 1 elite, 2 captain.</summary>
        public int Rank;
    }

    /// <summary>
    /// The rules of breaches, free of the engine: tiers and waves, which region has which tier, which kinds come, what they
    /// drop and what the chest holds. HordeSystem runs them.
    /// </summary>
    public static class HordeRules
    {
        public const int Tiers = 5, Regions = 14, MostMarks = 3, MostFull = 4;
        /// <summary>A mark opens this far from him, this far from the next mark, from home, and from doors, keeps, chests and quest places.</summary>
        public const float MarkNear = 250f, MarkFar = 900f, MarkApart = 400f, HomeClear = 150f, PlaceClear = 60f;
        /// <summary>The open ground a breach needs: this radius, with at most this difference in height.</summary>
        public const float SiteRadius = 22f, SiteStep = 1.5f;
        /// <summary>Beyond this many metres for this many seconds the breach folds; he may come back after the last number of seconds.</summary>
        public const float LeaveAt = 70f, LeaveSeconds = 20f, ComeBackAfter = 60f;
        /// <summary>The time from one breach to the next that keeps the streak, how long a mark waits in game days, and seconds until a new one opens.</summary>
        public const float StreakSeconds = 240f, NextMarkAfter = 90f;
        public const int MarkDays = 2, TopStreak = 5;
        /// <summary>A wave is won when this share of it fell or after this many seconds; then a pause that gives this share of health back.</summary>
        public const float WaveDone = 0.9f, WaveLongest = 75f, Breath = 6f, BreathHeals = 0.15f;
        /// <summary>So long the last full enemies of a wave may stand alone before the next wave pours out, in seconds.</summary>
        public const float LullMost = 5f;

        /// <summary>
        /// Whether a wave is over once its swarm broke lull seconds ago (0: it still runs): at once when no full enemy stands,
        /// after LullMost seconds when more waves follow, never before the last full enemy fell in the last wave.
        /// </summary>
        public static bool WaveOver(int fullAlive, float lull, bool more) { return lull > 0f && (fullAlive <= 0 || (more && lull >= LullMost)); }
        /// <summary>
        /// Swarmers that pour out in a second at the first tier, and how many more with every tier. Measured in play (24
        /// December 2026): he fells six to eight a second, and with fifteen a second a wave was gone before forty of them stood.
        /// </summary>
        public const float PourPerSecond = 22f, PourPerTier = 4f;

        /// <summary>Swarmers that pour out in a second at this tier (a good fighter fells about ten a second, so a flood has to be faster).</summary>
        public static float Pour(int tier) { return PourPerSecond + PourPerTier * Mathf.Clamp(tier - 1, 0, 4); }

        /// <summary>Share of a wave that breaks out of the ground around him instead of running out of the tear, and how near and far.</summary>
        public const float GroundShare = 0.70f, GroundNear = 4f, GroundFar = 9f;
        /// <summary>Share of a wave that is of the family the breach's own family beats, and the chance that a swarmer drops a crystal.</summary>
        public const float OtherShare = 0.3f, CrystalChance = 0.08f;
        /// <summary>Beyond this distance from the middle of the map on either axis the wild lands count as the outer lands.</summary>
        public const float OuterFrom = 1250f;

        private static readonly HordeTier[] Table =
        {
            new HordeTier { Name = "Trickle", Boss = "Gleaner", Waves = 3, FirstWave = 78, LastWave = 118, AtOnce = 46, Health = 0.5f, Bite = 7f, FullLeast = 1, FullMost = 1, BossFamily = WarFamily.Ember },
            new HordeTier { Name = "Spill", Boss = "Static Brood", Waves = 4, FirstWave = 88, LastWave = 136, AtOnce = 52, Health = 0.65f, Bite = 9f, FullLeast = 1, FullMost = 2, BossFamily = WarFamily.Storm },
            new HordeTier { Name = "Flood", Boss = "Hollow Maw", Waves = 5, FirstWave = 98, LastWave = 150, AtOnce = 58, Health = 0.95f, Bite = 11f, FullLeast = 2, FullMost = 2, Elite = true, BossFamily = WarFamily.Void },
            new HordeTier { Name = "Torrent", Boss = "Mirror Matron", Waves = 5, FirstWave = 106, LastWave = 164, AtOnce = 60, Health = 1.2f, Bite = 12.5f, FullLeast = 2, FullMost = 3, Elite = true, BossFamily = WarFamily.Glass },
            new HordeTier { Name = "Deluge", Boss = "The Tear Itself", Waves = 6, FirstWave = 114, LastWave = 180, AtOnce = 60, Health = 1.5f, Bite = 14f, FullLeast = 3, FullMost = 3, Elite = true, Captain = true, BossFamily = WarFamily.Void }
        };

        private static readonly string[] RegionNames =
        {
            "Las Veyra Core", "Glass Heights", "Mirage Strip", "Old Silver", "Brass Projects", "Ash Underpass", "Sunken Row", "Grave Frequency",
            "Skyrail Orbit", "Redspire Badlands", "Whispering Dune Sea", "Glasslight Barrens", "Saltbrush Steppe", "Rimewood"
        };

        private static readonly int[] RegionTier = { 1, 1, 2, 2, 2, 2, 2, 2, 2, 3, 3, 3, 3, 4 };

        /// <summary>The numbers of a tier, 1 to 5.</summary>
        public static HordeTier Tier(int tier) { return Table[Mathf.Clamp(tier, 1, Tiers) - 1]; }

        public static string RegionName(HordeRegion r) { return RegionNames[Mathf.Clamp((int)r, 0, Regions - 1)]; }

        /// <summary>The region of a point of the map.</summary>
        public static HordeRegion RegionAt(float x, float z)
        {
            if (WildsLayout.InWilds(x, z) || CityLayout.IsFrostline(x, z))
            {
                switch (WildsLayout.BiomeAt(x, z))
                {
                    case WildBiome.HoodooBadlands: return HordeRegion.Redspire;
                    case WildBiome.DuneSea: return HordeRegion.Dunes;
                    case WildBiome.CrystalBarrens: return HordeRegion.Barrens;
                    case WildBiome.FrostTaiga: return HordeRegion.Frost;
                    default: return HordeRegion.Steppe;
                }
            }
            switch (CityLayout.DistrictAt(x, z))
            {
                case District.LasVeyraCore: return HordeRegion.Core;
                case District.GlassHeights: return HordeRegion.GlassHeights;
                case District.MirageStrip: return HordeRegion.Strip;
                case District.OldSilver: return HordeRegion.OldSilver;
                case District.BrassProjects: return HordeRegion.Brass;
                case District.AshUnderpass: return HordeRegion.Ash;
                case District.SunkenRow: return HordeRegion.Sunken;
                case District.GraveFrequency: return HordeRegion.Grave;
                case District.SkyrailOrbit: return HordeRegion.Skyrail;
                case District.Frostline: return HordeRegion.Frost;
                default: return HordeRegion.Steppe;
            }
        }

        /// <summary>The tier of a breach at this point: the region's own, one more far out, one more from city tier 4 on.</summary>
        public static int TierAt(float x, float z, int cityTier)
        {
            int t = RegionTier[(int)RegionAt(x, z)];
            if (Mathf.Max(Mathf.Abs(x), Mathf.Abs(z)) >= OuterFrom) t++;
            if (cityTier >= 4) t++;
            return Mathf.Clamp(t, 1, Tiers);
        }

        /// <summary>The swarmers of a wave (1 is the first).</summary>
        public static int Bodies(int tier, int wave)
        {
            HordeTier t = Tier(tier);
            return Mathf.RoundToInt(Mathf.Lerp(t.FirstWave, t.LastWave, t.Waves <= 1 ? 1f : (wave - 1f) / (t.Waves - 1f)));
        }

        /// <summary>The most swarmers alive at once in this tier, never above the cap the PC can hold.</summary>
        public static int AtOnce(int tier, int cap) { return Mathf.Clamp(Mathf.Min(Tier(tier).AtOnce, cap), 8, SwarmMesh.Most); }

        /// <summary>A swarmer's health. The hit is one light hit of a beginner's ember blade.</summary>
        public static float SwarmHealth(int tier, float hit, float cityHealth) { return Mathf.Max(1f, Tier(tier).Health * hit * Mathf.Max(0.1f, cityHealth)); }

        /// <summary>
        /// How many swarmers of its own tier a boss is worth. Measured in play (24 December 2026): a practised player does the
        /// work of ten light hits a second on it, heavy hits, powers and marks counted, and a boss worth sixty of them for
        /// each tier fell in seven to twenty seconds, before it had shown its second move.
        /// </summary>
        private static readonly float[] Worth = { 420f, 440f, 400f, 335f, 320f };

        public static float BossWorth(int tier) { return Worth[Mathf.Clamp(tier, 1, Tiers) - 1]; }

        public static float BossHealth(int tier, float hit, float cityHealth) { return SwarmHealth(tier, hit, cityHealth) * BossWorth(tier); }

        /// <summary>The kind of the next swarmer: mostly the breach's own family, some of the family that one beats.</summary>
        public static int KindFor(WarFamily breach, GRand r) { return (int)(r.Chance(OtherShare) ? GauntletRules.Beats(breach) : breach); }

        /// <summary>Fills the list with the full enemies of a wave: none in the first, then more and stronger ones.</summary>
        public static void Foes(int tier, int wave, GRand r, List<HordeFoe> into)
        {
            into.Clear();
            HordeTier t = Tier(tier);
            if (wave < 2) return;
            int n = Mathf.Min(MostFull, r.Range(t.FullLeast, t.FullMost + 1));
            for (int i = 0; i < n; i++)
            {
                // The first tier only sends strikers, the second a caster too, the others every kind.
                int kinds = tier <= 1 ? 1 : tier == 2 ? 2 : 4;
                HordeFoe f = new HordeFoe { Kind = (CrewKind)r.Range(0, kinds), Rank = 0 };
                if (i == 0 && t.Captain && wave >= t.Waves - 1) f = new HordeFoe { Kind = CrewKind.Striker, Rank = 2 };
                else if (i == 0 && t.Elite) f.Rank = 1;
                into.Add(f);
            }
        }

        // ------------------------------------------------------------------ how many the PC can hold

        private static readonly int[] Caps = { 60, 52, 46, 40, 32 };

        /// <summary>The most bodies at once at a step: 0 is a fast PC, every further step holds fewer.</summary>
        public static int Cap(int step) { return Caps[Mathf.Clamp(step, 0, Caps.Length - 1)]; }

        /// <summary>The step after a few seconds of fighting: one down when the frames were long, one up again when they were short.</summary>
        public static int CapStep(int step, float frameMs)
        {
            if (frameMs > 20f) step++;
            else if (frameMs < 17.4f) step--;
            return Mathf.Clamp(step, 0, Caps.Length - 1);
        }

        // ------------------------------------------------------------------ what it pays

        /// <summary>Crystals after a wave: many of the breach's own family, a few of each other one.</summary>
        public static int WaveCrystals(int tier, bool own, int streak) { return Mathf.RoundToInt((own ? 3 : 1) * Mathf.Clamp(tier, 1, Tiers) * StreakCrystals(streak)); }

        public static int BossCrystals(int tier, int streak) { return Mathf.RoundToInt(10 * Mathf.Clamp(tier, 1, Tiers) * StreakCrystals(streak)); }

        /// <summary>Fifteen percent more crystals for each breach of the streak, up to five.</summary>
        public static float StreakCrystals(int streak) { return 1f + 0.15f * Mathf.Clamp(streak, 0, TopStreak); }

        /// <summary>The rarity of the chest's prize. The streak can lift it one step; the fifth breach in a row is Epic at least.</summary>
        public static Rarity ChestRarity(GRand r, int tier, int streak)
        {
            float v = r.Value();
            Rarity found;
            switch (Mathf.Clamp(tier, 1, Tiers))
            {
                case 1: found = v < 0.7f ? Rarity.Uncommon : Rarity.Rare; break;
                case 2: found = v < 0.85f ? Rarity.Rare : Rarity.Epic; break;
                case 3: found = v < 0.6f ? Rarity.Rare : Rarity.Epic; break;
                case 4: found = v < 0.85f ? Rarity.Epic : Rarity.Legendary; break;
                default: found = v < 0.04f ? Rarity.Mythic : v < 0.36f ? Rarity.Legendary : Rarity.Epic; break;
            }
            if (found < Rarity.Legendary && r.Chance(0.08f * Mathf.Clamp(streak, 0, TopStreak))) found++;
            if (streak >= TopStreak && found < Rarity.Epic) found = Rarity.Epic;
            return found;
        }

        /// <summary>Six chests in ten hold a loot gauntlet, the others a gear piece. The third breach in a row pays two things.</summary>
        public static bool ChestHoldsShell(GRand r) { return r.Chance(0.6f); }
        public static int ChestThings(int streak) { return streak >= 3 ? 2 : 1; }

        /// <summary>The chance that a boss leaves the named gauntlet of its family, and else an ordinary one.</summary>
        public const float BossNamed = 0.06f, BossShell = 0.5f;

        /// <summary>Three gear pieces in ten of a chest carry a trait that only breaches give; Count means none.</summary>
        public static AffixType ChestTrait(GRand r)
        {
            if (!r.Chance(0.3f)) return AffixType.Count;
            int which = r.Range(0, 3);
            return which == 0 ? AffixType.SwarmDamage : which == 1 ? AffixType.CrystalFind : AffixType.ChainReach;
        }

        /// <summary>
        /// The longest time of a wave is over: does it end with bodies left? In a breach always. The endless one counts waves, so
        /// there half of the wave must have fallen first (after four minutes it ends in any case, something may be stuck).
        /// </summary>
        public static bool TimeEnds(bool endless, int left, int total, float seconds)
        {
            if (seconds < WaveLongest) return false;
            return !endless || seconds >= 240f || left * 2 <= total;
        }

        // ------------------------------------------------------------------ the endless breach in the Proving Ring

        /// <summary>The swarmers of an endless wave: forty four, then eight more each time. How many of them stand at once is the business of the cap.</summary>
        public static int EndlessBodies(int wave) { return 36 + 8 * Mathf.Max(1, wave); }
        public static int EndlessTier(int wave) { return Mathf.Clamp(1 + (Mathf.Max(1, wave) - 1) / 5, 1, Tiers); }
        public static bool EndlessFull(int wave) { return wave > 0 && wave % 3 == 0; }
        public static bool EndlessBoss(int wave) { return wave > 0 && wave % 10 == 0; }
        /// <summary>The boss after a tenth wave: the five of them one after the other, then always the last.</summary>
        public static int EndlessBossTier(int wave) { return Mathf.Clamp(wave / 10, 1, Tiers); }

        // ------------------------------------------------------------------ where one may open

        /// <summary>The tier of a new mark: the one of its place, but lower when he could win none of the marks that stand (the least of them is given).</summary>
        public static int MarkTier(int place, int bestWon, int least)
        {
            int can = Mathf.Clamp(bestWon + 1, 1, Tiers);
            return Mathf.Clamp(least <= can ? place : Mathf.Min(place, can), 1, Tiers);
        }

        /// <summary>True when the ground heights of a site differ little enough to fight on.</summary>
        public static bool Flat(IList<float> heights)
        {
            float lo = float.MaxValue, hi = float.MinValue;
            for (int i = 0; i < heights.Count; i++)
            {
                if (float.IsNaN(heights[i])) return false;
                lo = Mathf.Min(lo, heights[i]);
                hi = Mathf.Max(hi, heights[i]);
            }
            return heights.Count > 0 && hi - lo <= SiteStep;
        }

        /// <summary>Which region opens next: the one that waited longest among those offered, or -1 when none is.</summary>
        public static int NextRegion(IList<int> offered, IList<int> lastIn)
        {
            int best = -1, least = int.MaxValue;
            for (int i = 0; i < offered.Count; i++)
            {
                int r = offered[i], last = r >= 0 && r < lastIn.Count ? lastIn[r] : 0;
                if (last < least) { least = last; best = r; }
            }
            return best;
        }
    }
}
