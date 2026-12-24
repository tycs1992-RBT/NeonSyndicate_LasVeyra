using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// One facet of a crystal power: what it is called, what it says, and the numbers its behaviour uses. A facet changes how
    /// a power works, not only how strong it is. Damage is always a share of the power's own damage, so skills, gear and the
    /// chosen law count for a facet exactly as they count for the plain power.
    /// </summary>
    public sealed class FacetDef
    {
        /// <summary>The power (its place in Abilities.Spells) and which of its two facets this is (1 or 2).</summary>
        public int Power, Facet;
        /// <summary>A stable name for logs and tests.</summary>
        public string Id;
        public string Name;
        /// <summary>What changes, in one plain line.</summary>
        public string Line;
        /// <summary>How many: shots, foes, pieces or leaps.</summary>
        public int Many;
        /// <summary>How far it reaches, in metres.</summary>
        public float Reach;
        /// <summary>How long it lasts, in seconds.</summary>
        public float Seconds;
        /// <summary>Damage of one hit, as a share of the power's own damage.</summary>
        public float Share;
        /// <summary>Seconds between two beats, or the wait before the late effect.</summary>
        public float Beat;
        /// <summary>Damage share of the closing hit (a burst, a slam), 0 when there is none.</summary>
        public float End;
    }

    /// <summary>
    /// The facets of the crystal powers, free of the engine: two for each of the seventeen powers, how they open (by using the
    /// power or by a facet stone), which one is chosen, and the small sums their behaviour needs. The choice is saved in
    /// BattleSave (Facet, FacetOpen and PowerUse, one entry for each power).
    /// </summary>
    public static class FacetRules
    {
        /// <summary>How many powers have facets, how many facets each has, and how many there are in all.</summary>
        public const int Powers = CrystalPowerRules.Count, PerPower = 2, Count = Powers * PerPower;
        /// <summary>Casts that hit or helped until the first and until the second facet opens.</summary>
        public const int FirstCasts = 12, SecondCasts = 40;
        /// <summary>The longest line that fits the shrine page.</summary>
        public const int LineLength = 70;
        private const int MostUses = 9999;

        /// <summary>How likely a facet stone is: from a champion, from a boss, and in a Veil Vault.</summary>
        public const float ChampionStone = 0.08f, BossStone = 0.35f, VaultStone = 0.2f;

        private static readonly FacetDef[] All =
        {
            // Ember Chain. Ring: foes struck, reach around Malik, time of one turn. Fuse: foes lit, reach of each burst, wait.
            F(CrystalPowerRules.EmberChain, 1, "ring_lash", "Ring Lash", "The fire whips all around you and throws foes back.", 8, 8f, 0.3f, 0.9f, 0f, 0f),
            F(CrystalPowerRules.EmberChain, 2, "slow_fuse", "Slow Fuse", "Struck foes glow, then burst and burn whoever is near.", 4, 3.4f, 1.2f, 0.45f, 0.2f, 1f),
            // Quartz Ward. Shell: size and time of the dome, heat on the wall. Break: reach of the shards, longest charge.
            F(CrystalPowerRules.QuartzWard, 1, "standing_shell", "Standing Shell", "The shell stays where you cast it and burns foes who touch it.", 6, 4f, 10f, 0.25f, 0.5f, 0f),
            F(CrystalPowerRules.QuartzWard, 2, "shellbreak", "Shellbreak", "The ward breaks outward at its end. Cast again to break it early.", 10, 7f, 3f, 0.5f, 0.35f, 1f),
            // Mirage Step. Wake: foes dragged, reach at the start, time of the drag. Door: seconds it stays, reach of its burst.
            F(CrystalPowerRules.MirageStep, 1, "drag_wake", "Drag Wake", "Foes near your start are dragged along behind you.", 6, 5.5f, 0.4f, 0.5f, 0f, 0f),
            F(CrystalPowerRules.MirageStep, 2, "night_door", "Night Door", "A door stays open. Cast again at once to step back through it.", 8, 4f, 3f, 0f, 0.35f, 1f),
            // Static Lance. Rod: reach and time of the rod, beat of its strikes. Line: foes pierced, length.
            F(CrystalPowerRules.StaticLance, 1, "planted_rod", "Planted Rod", "The spear stays as a rod and strikes foes near it.", 1, 8f, 5f, 0.22f, 0.6f, 0f),
            F(CrystalPowerRules.StaticLance, 2, "through_line", "Through Line", "The spear goes through every foe on its line.", 8, 70f, 0f, 0.85f, 0f, 0f),
            // Gravity Well. Sinkhole: reach, time, beat of the crush. Rolling: reach, time, and the throw at the end.
            F(CrystalPowerRules.GravityWell, 1, "slow_sinkhole", "Slow Sinkhole", "The well stays open and keeps dragging foes in.", 10, 9f, 4f, 0.25f, 0.5f, 0f),
            F(CrystalPowerRules.GravityWell, 2, "rolling_well", "Rolling Well", "The well rolls forward and carries foes along.", 8, 4.5f, 2.6f, 0.25f, 0.5f, 1.2f),
            // Glass Sight. Motes: how many, how far they shoot, share of a needle, beat. Still: foes held, reach, seconds held.
            F(CrystalPowerRules.GlassSight, 1, "glass_motes", "Glass Motes", "Three motes circle you and shoot at foes caught in glass.", 3, 26f, 12f, 0.7f, 0.55f, 0f),
            F(CrystalPowerRules.GlassSight, 2, "still_glass", "Still Glass", "Foes close to you stand frozen in glass for a moment.", 6, 9f, 1.6f, 0f, 0f, 0f),
            // Canal Mend. Pool: size, time, share of the plain healing for each second. Wave: reach, time to run out, share healed at once.
            F(CrystalPowerRules.CanalMend, 1, "healing_pool", "Healing Pool", "The water stays as a pool that heals you and your pet.", 6, 4f, 8f, 0.2f, 0.5f, 0f),
            F(CrystalPowerRules.CanalMend, 2, "breaking_wave", "Breaking Wave", "Heals at once, and a wave throws foes back.", 10, 8f, 0.45f, 0.7f, 0f, 0f),
            // Roc Call. Circling: dives, reach, time, beat. Talons: reach of the grip, height, share for the others under the slam.
            F(CrystalPowerRules.RocCall, 1, "circling_roc", "Circling Roc", "The Roc circles you and dives at one foe after another.", 9, 30f, 10f, 1f, 1.1f, 0f),
            F(CrystalPowerRules.RocCall, 2, "talons", "Talons", "The Roc lifts one foe high and slams it into the others.", 8, 5f, 0.8f, 1.2f, 0.45f, 2.6f),
            // Ghost Frequency. Hush: size and time of the field, how often foes falter. Passing: reach, time, rest for the same foe.
            F(CrystalPowerRules.GhostFrequency, 1, "hush_field", "Hush Field", "The silence stays as a field. Foes inside falter and miss.", 8, 8f, 12f, 0f, 1.5f, 0f),
            F(CrystalPowerRules.GhostFrequency, 2, "cold_passing", "Cold Passing", "Foes you brush past are hurt, marked and stunned.", 8, 1.9f, 12f, 1f, 2.5f, 0f),
            // Drive Sigil. Wake: pieces of road, width, time each piece stays, beat. Prow: foes, length of the pulse, half width, beat.
            F(CrystalPowerRules.DriveSigil, 1, "storm_wake", "Storm Wake", "Lightning stays on the road behind your vehicle.", 12, 2.2f, 2.4f, 0.5f, 0.5f, 0f),
            F(CrystalPowerRules.DriveSigil, 2, "thunder_prow", "Thunder Prow", "A thunder pulse throws whatever is ahead of you, again and again.", 8, 14f, 4f, 1f, 1.1f, 0f),
            // Sunbolt. Three: bolts, degrees of the fan. Hanging: reach of its heat, time it hangs, beat, burst.
            F(CrystalPowerRules.Sunbolt, 1, "three_suns", "Three Suns", "The bolt splits in three that fan out.", 3, 18f, 0f, 0.45f, 0f, 0f),
            F(CrystalPowerRules.Sunbolt, 2, "hanging_sun", "Hanging Sun", "The bolt hangs where it lands, burns, then bursts.", 10, 5f, 2.4f, 0.1f, 0.4f, 0.75f),
            // Shard Gaze. Split: foes, reach of a fork. Script: marks on the ground, reach of a burst, wait, gap between two marks.
            F(CrystalPowerRules.ShardGaze, 1, "split_gaze", "Split Gaze", "The beam forks on to two more foes.", 2, 9f, 0f, 0.45f, 0.1f, 0f),
            F(CrystalPowerRules.ShardGaze, 2, "ember_script", "Ember Script", "The beam writes fire on the ground that bursts a moment later.", 12, 2.2f, 1.1f, 0.25f, 0.45f, 0f),
            // Cinderfall. Rain: crystals, size of the ring they fall in, time each burns, share, gap. Star: reach of the pull, its time.
            F(CrystalPowerRules.Cinderfall, 1, "cinder_rain", "Cinder Rain", "Five small crystals rain down one after another.", 5, 5f, 1.5f, 0.42f, 0.17f, 0f),
            F(CrystalPowerRules.Cinderfall, 2, "drawing_star", "Drawing Star", "It drags foes to the middle before it lands.", 10, 10f, 1.3f, 1f, 0f, 0f),
            // Volt Dash. Trail: half width, time it stays, share, beat. Leap: foes, reach of the first leap, share.
            F(CrystalPowerRules.VoltDash, 1, "storm_trail", "Storm Trail", "The way you dashed stays charged and strikes foes on it.", 8, 1.3f, 3f, 0.3f, 0.5f, 0f),
            F(CrystalPowerRules.VoltDash, 2, "leaping_bolt", "Leaping Bolt", "You leap from foe to foe, up to four in a row.", 4, 12f, 0.3f, 1f, 0f, 0f),
            // Null Dart. Moons: most at once, how close a foe must come, time they wait, share, gap. Seed: foes, reach, wait, burst.
            F(CrystalPowerRules.NullDart, 1, "dark_moons", "Dark Moons", "The shards circle you and fly at any foe who comes close.", 6, 10f, 12f, 1.1f, 0.28f, 0f),
            F(CrystalPowerRules.NullDart, 2, "null_seed", "Null Seed", "One seed sticks, drags foes in and bursts.", 8, 6f, 0.9f, 0.5f, 0f, 2.4f),
            // Glass Needles. Skip: reach of a skip, share. Circle: needles, how far a needle turns toward a foe, share.
            F(CrystalPowerRules.GlassNeedles, 1, "skipping_needles", "Skipping Needles", "Each needle skips on to one more foe, or off a wall.", 1, 10f, 0f, 0.75f, 0f, 0f),
            F(CrystalPowerRules.GlassNeedles, 2, "full_circle", "Full Circle", "The needles fly out all around you.", 12, 13f, 0f, 0.8f, 0f, 0f),
            // Shardfall Garden. Ring: blades, size of the ring. Standing: time the blades stay, reach of the shatter, beat, burst.
            F(CrystalPowerRules.ShardfallGarden, 1, "garden_ring", "Garden Ring", "The blades break out in a ring around you.", 12, 3f, 0f, 1f, 0f, 0f),
            F(CrystalPowerRules.ShardfallGarden, 2, "standing_garden", "Standing Garden", "The blades stay up for a while, then shatter.", 14, 1.5f, 3.5f, 0.12f, 0.6f, 0.5f)
        };

        private static FacetDef F(int power, int facet, string id, string name, string line, int many, float reach, float seconds, float share, float beat, float end)
        {
            return new FacetDef { Power = power, Facet = facet, Id = id, Name = name, Line = line, Many = many, Reach = reach, Seconds = seconds, Share = share, Beat = beat, End = end };
        }

        // ================================================================== what there is

        /// <summary>True for a power that has facets.</summary>
        public static bool Known(int power) { return power >= 0 && power < Powers; }

        private static bool Real(int power, int facet) { return Known(power) && facet >= 1 && facet <= PerPower; }

        /// <summary>One facet (1 or 2) of a power, or null.</summary>
        public static FacetDef Of(int power, int facet)
        {
            return Real(power, facet) ? All[power * PerPower + facet - 1] : null;
        }

        /// <summary>The short name of a facet, empty for none.</summary>
        public static string Name(int power, int facet)
        {
            FacetDef d = Of(power, facet);
            return d != null ? d.Name : "";
        }

        /// <summary>What a facet changes, in one plain line, empty for none.</summary>
        public static string Line(int power, int facet)
        {
            FacetDef d = Of(power, facet);
            return d != null ? d.Line : "";
        }

        /// <summary>Casts that hit or helped until a facet opens by itself.</summary>
        public static int CastsNeeded(int facet) { return facet <= 1 ? FirstCasts : SecondCasts; }

        // ================================================================== what is open and chosen

        /// <summary>Mends the three lists of a save that was edited, cut short or comes from before they existed. False without a save.</summary>
        public static bool Fix(BattleSave b)
        {
            if (b == null) return false;
            b.Facet = Sized(b.Facet);
            b.FacetOpen = Sized(b.FacetOpen);
            b.PowerUse = Sized(b.PowerUse);
            for (int i = 0; i < Powers; i++)
            {
                b.FacetOpen[i] &= (1 << PerPower) - 1;
                b.PowerUse[i] = Mathf.Clamp(b.PowerUse[i], 0, MostUses);
                if (b.Facet[i] != 0 && !Opened(b, i, b.Facet[i])) b.Facet[i] = 0;
            }
            return true;
        }

        private static int[] Sized(int[] list)
        {
            if (list != null && list.Length >= Powers) return list;
            int[] whole = new int[Powers];
            for (int i = 0; list != null && i < list.Length; i++) whole[i] = list[i];
            return whole;
        }

        private static bool Holds(int[] list, int power) { return list != null && power < list.Length; }

        /// <summary>True when a facet of a power is open.</summary>
        public static bool Opened(BattleSave b, int power, int facet)
        {
            return b != null && Real(power, facet) && Holds(b.FacetOpen, power) && (b.FacetOpen[power] & (1 << (facet - 1))) != 0;
        }

        /// <summary>The facet a power uses now: 0 for the plain power, else 1 or 2. A closed one never counts.</summary>
        public static int Chosen(BattleSave b, int power)
        {
            if (b == null || !Known(power) || !Holds(b.Facet, power)) return 0;
            int facet = b.Facet[power];
            return Opened(b, power, facet) ? facet : 0;
        }

        /// <summary>Chooses a facet (0 goes back to the plain power). False when it is closed or already chosen.</summary>
        public static bool Choose(BattleSave b, int power, int facet)
        {
            if (!Known(power) || !Fix(b) || b.Facet[power] == facet) return false;
            if (facet != 0 && !Opened(b, power, facet)) return false;
            b.Facet[power] = facet;
            return true;
        }

        /// <summary>How often a power hit or helped so far.</summary>
        public static int Uses(BattleSave b, int power)
        {
            return b != null && Known(power) && Holds(b.PowerUse, power) ? Mathf.Clamp(b.PowerUse[power], 0, MostUses) : 0;
        }

        /// <summary>How far a facet is on its way to open by use (0 to 1).</summary>
        public static float Progress(BattleSave b, int power, int facet)
        {
            return Opened(b, power, facet) ? 1f : Mathf.Clamp01(Uses(b, power) / (float)CastsNeeded(facet));
        }

        /// <summary>How a closed facet opens, with how far it is.</summary>
        public static string HowToOpen(BattleSave b, int power, int facet)
        {
            int need = CastsNeeded(facet);
            return "Use this power " + need + " times (" + Mathf.Min(Uses(b, power), need) + " of " + need + ")";
        }

        /// <summary>Counts one cast that hit or helped. Returns the facet that opened just now, or 0.</summary>
        public static int OpenByUse(BattleSave b, int power)
        {
            if (!Known(power) || !Fix(b)) return 0;
            if (b.PowerUse[power] < MostUses) b.PowerUse[power]++;
            for (int facet = 1; facet <= PerPower; facet++)
                if (b.PowerUse[power] >= CastsNeeded(facet) && Open(b, power, facet)) return facet;
            return 0;
        }

        /// <summary>Opens one facet. False when it is open already.</summary>
        public static bool Open(BattleSave b, int power, int facet)
        {
            if (!Real(power, facet) || !Fix(b) || Opened(b, power, facet)) return false;
            b.FacetOpen[power] |= 1 << (facet - 1);
            return true;
        }

        /// <summary>How many facets of the known powers are still closed (what a stone could open).</summary>
        public static int Closed(BattleSave b, bool[] known)
        {
            int n = 0;
            for (int i = 0; i < Count; i++) if (StoneCanOpen(b, known, i)) n++;
            return n;
        }

        private static bool StoneCanOpen(BattleSave b, bool[] known, int i)
        {
            int power = i / PerPower;
            return b != null && known != null && power < known.Length && known[power] && !Opened(b, power, i % PerPower + 1);
        }

        /// <summary>
        /// A facet stone opens one closed facet of a known power; roll (0 to 1) picks which. False, with nothing changed, when
        /// there is none left to open.
        /// </summary>
        public static bool OpenByStone(BattleSave b, bool[] known, float roll, out int power, out int facet)
        {
            power = facet = 0;
            if (!Fix(b)) return false;
            int closed = Closed(b, known);
            if (closed == 0) return false;
            int pick = Mathf.Min(closed - 1, (int)(Mathf.Clamp01(roll) * closed));
            for (int i = 0; i < Count; i++)
            {
                if (!StoneCanOpen(b, known, i) || pick-- > 0) continue;
                power = i / PerPower;
                facet = i % PerPower + 1;
                return Open(b, power, facet);
            }
            return false;
        }

        // ================================================================== small sums for the behaviour

        /// <summary>
        /// What a whole share of damage is worth for a power before skills and gear, the same number the plain power uses. The
        /// powers that do no damage by themselves get a modest one. law is the Law of Power.
        /// </summary>
        public static float Worth(int power, bool law)
        {
            switch (power)
            {
                case CrystalPowerRules.EmberChain: return law ? 70f : 50f;
                case CrystalPowerRules.StaticLance: return law ? 90f : 65f;
                case CrystalPowerRules.GravityWell: return 25f;
                case CrystalPowerRules.RocCall: return law ? 45f : 32f;
                case CrystalPowerRules.Sunbolt: return law ? 190f : 130f;
                case CrystalPowerRules.ShardGaze: return 55f;
                case CrystalPowerRules.QuartzWard: return law ? 81f : 60f;
                case CrystalPowerRules.MirageStep: return law ? 54f : 40f;
                case CrystalPowerRules.Cinderfall: return CrystalPowerRules.CinderDamage * (law ? 1.35f : 1f);
                case CrystalPowerRules.VoltDash: return CrystalPowerRules.DashDamage * (law ? 1.35f : 1f);
                case CrystalPowerRules.NullDart: return CrystalPowerRules.DartDamage * (law ? 1.35f : 1f);
                case CrystalPowerRules.GlassNeedles: return CrystalPowerRules.NeedleDamage * (law ? 1.35f : 1f);
                case CrystalPowerRules.ShardfallGarden: return CrystalPowerRules.GardenDamage * (law ? 1.35f : 1f);
                case CrystalPowerRules.GlassSight: return law ? 20f : 15f;
                case CrystalPowerRules.CanalMend: return law ? 23f : 17f;
                default: return law ? 40f : 30f;
            }
        }

        /// <summary>The power whose mark a facet leaves: the power itself, or for one that marks nobody by itself the usual one of its family.</summary>
        public static int MarksLike(int power)
        {
            switch (power)
            {
                case CrystalPowerRules.QuartzWard: return CrystalPowerRules.EmberChain;
                case CrystalPowerRules.MirageStep:
                case CrystalPowerRules.GhostFrequency: return CrystalPowerRules.NullDart;
                case CrystalPowerRules.DriveSigil: return CrystalPowerRules.VoltDash;
                case CrystalPowerRules.CanalMend: return CrystalPowerRules.GlassNeedles;
                default: return power;
            }
        }

        /// <summary>One of count level directions all around, the first turned by a number of degrees.</summary>
        public static Vector3 RingWay(int i, int count, float turn)
        {
            float a = (turn + i * 360f / Mathf.Max(1, count)) * Mathf.Deg2Rad;
            return new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a));
        }

        /// <summary>Where the crystals of a rain fall, seen from the middle: the first in the middle, the others around it.</summary>
        public static Vector3 RainPlace(int i, int count, float spread, float turn)
        {
            return i <= 0 ? Vector3.zero : RingWay(i - 1, count - 1, turn) * spread;
        }

        /// <summary>How fast a well drags a body (metres a second): full from half way out, softer near the middle, nothing in the core.</summary>
        public static float Drag(float distance, float reach, float speed)
        {
            const float core = 1.1f;
            if (distance <= core || distance > reach) return 0f;
            return speed * Mathf.Lerp(0.35f, 1f, Mathf.InverseLerp(core, Mathf.Max(core + 0.1f, reach * 0.5f), distance));
        }

        /// <summary>How hard Shellbreak hits after the ward stood for a time: the share at once, all of it after the full time.</summary>
        public static float Charge(float held, float full, float start)
        {
            return Mathf.Lerp(start, 1f, full > 0f ? held / full : 1f);
        }

        /// <summary>Distance between a point and a stretch of line.</summary>
        public static float FromLine(Vector3 point, Vector3 a, Vector3 b)
        {
            Vector3 way = b - a;
            float long2 = way.sqrMagnitude;
            float t = long2 > 1e-6f ? Mathf.Clamp01(Vector3.Dot(point - a, way) / long2) : 0f;
            return (point - (a + way * t)).magnitude;
        }

        /// <summary>The way a needle leaves a wall it skips off, always away from the wall.</summary>
        public static Vector3 Skip(Vector3 way, Vector3 normal)
        {
            Vector3 n = normal.sqrMagnitude > 1e-6f ? normal.normalized : -way.normalized;
            Vector3 off = way - n * (2f * Vector3.Dot(way, n));
            if (Vector3.Dot(off, n) < 0.05f) off += n * 0.3f;
            return off.normalized;
        }

        /// <summary>The path of the Roc's dive: from its circle down to the foe half way through, then back up and past.</summary>
        public static Vector3 Dive(Vector3 from, Vector3 to, Vector3 end, float t)
        {
            t = Mathf.Clamp01(t);
            if (t < 0.5f)
            {
                float k = t * 2f;
                return Vector3.Lerp(from, to, k * k);
            }
            float u = (t - 0.5f) * 2f;
            return Vector3.Lerp(to, end, 1f - (1f - u) * (1f - u));
        }
    }
}
