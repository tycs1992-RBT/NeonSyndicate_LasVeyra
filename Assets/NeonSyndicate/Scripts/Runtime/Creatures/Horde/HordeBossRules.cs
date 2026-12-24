using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>What a move of a horde boss is made of. The fight runs one piece of code for each.</summary>
    public enum HordeAct
    {
        /// <summary>A great blow of its own body in front of it.</summary>
        Blow,
        /// <summary>It drags swarmers into itself, heals from each one that arrives alive, then lets the load go.</summary>
        Eat,
        /// <summary>It takes swarmers one after another and throws them at him.</summary>
        Throw,
        /// <summary>It calls swarmers up in a ring around him; the ring closes.</summary>
        CallRing,
        /// <summary>It lights swarmers near him; they burst where they stand.</summary>
        Burst,
        /// <summary>It calls a court of swarmers around itself; while enough of them live a ward halves what it takes.</summary>
        Court,
        /// <summary>It rushes down a line through its own swarm and throws what stands in the way ahead of it.</summary>
        Ride
    }

    /// <summary>How a move uses the swarm (None for the one move of its own body).</summary>
    public enum SwarmUse { None, Calls, Eats, Throws, Bursts, Hides, Rides }

    /// <summary>One move of a horde boss in numbers.</summary>
    public sealed class HordeMove
    {
        /// <summary>Its name, and the one line that tells the player what to do about it.</summary>
        public string Name = "", Line = "";
        public HordeAct Act;
        public SwarmUse Use;
        /// <summary>The one answer of the five that beats it.</summary>
        public BattleAnswer Best;
        /// <summary>Seconds of swarm work before the sign begins (dragging them in, calling the court).</summary>
        public float Prelude;
        /// <summary>Seconds from the first light of the sign until the blow lands.</summary>
        public float Sign;
        /// <summary>Seconds it rests after the move: then the swarm presses.</summary>
        public float Rest;
        /// <summary>Seconds until the same move may come again.</summary>
        public float Wait;
        /// <summary>The distance from the edge of its body to him at which it may begin the move.</summary>
        public float Near, Far;
        /// <summary>Swarmers it takes or calls, and whether it brings them itself when too few live.</summary>
        public int Bodies;
        public bool Brings;
        /// <summary>How often the blow comes in one move (a volley).</summary>
        public int Times = 1;
        /// <summary>Ring, burst or half lane width in metres; the length of a rush; seconds a rush takes.</summary>
        public float Radius, Reach, Live;
        /// <summary>The damage of the move's own blow in strikes of this boss (moves with a crystal blow keep it there).</summary>
        public float Damage;
        /// <summary>The blow that the shared boss attack code plays (a cone, a ring, a bolt or a ray), or null.</summary>
        public BossCrystalMove Crystal;
        /// <summary>The way the body moves for it.</summary>
        public CreatureAction Pose = CreatureAction.Roar;
    }

    /// <summary>One horde boss: whose body it wears, how it is shaped, its three moves and what changes at half health.</summary>
    public sealed class HordeBossRow
    {
        public string Name = "", Species = "", HalfName = "", HalfLine = "";
        public WarFamily Family;
        /// <summary>How much bigger than its species it is, and the distance it keeps in the pauses.</summary>
        public float Scale = 1f, Hold = 5f;
        public HordeMove[] Moves = new HordeMove[0];
        /// <summary>The second blow that the half health change adds, or null.</summary>
        public BossCrystalMove HalfBlow;
    }

    /// <summary>
    /// The five leaders of the breaches, free of the engine: whose body they wear and how it is reshaped, their three moves
    /// with sign, answer and rest, what changes at half health, how the next move is chosen, and how much they can take.
    /// HordeBoss runs them; HordeBossTests checks them.
    /// </summary>
    public static class HordeBossRules
    {
        public const int MovesEach = 3;
        /// <summary>No sign may be shorter than the first number, and a good one is at least the second.</summary>
        public const float LeastSign = 0.45f, GoodSign = 0.6f;
        /// <summary>The share of its health at which a boss changes, once.</summary>
        public const float HalfAt = 0.5f;
        /// <summary>No single hit takes more than this share of its health.</summary>
        public const float HitCap = 0.04f;
        /// <summary>A mark set off on it: this share of its health on top, seconds it reels, and seconds until the next one counts.</summary>
        public const float SetOffShare = 0.025f, SetOffReels = 1.4f, SetOffAgain = 4f;
        /// <summary>Each swarmer it eats alive gives this share of its health back.</summary>
        public const float EatHeals = 0.01f;
        /// <summary>Its balance as a share of its health: it breaks a few times in a fight, not at every blow.</summary>
        public const float PoiseShare = 0.045f;
        /// <summary>The Hollow Maw after half: a swarmer that dies this near feeds it this share.</summary>
        public const float StarvedReach = 8f, StarvedHeals = 0.006f;
        /// <summary>The Mirror Matron's court: with this many of it alive she takes only this share.</summary>
        public const int CourtHolds = 3;
        public const float CourtTaken = 0.35f;
        /// <summary>The Tear Itself turns to the next family after this many seconds, faster after half.</summary>
        public const float TurnEvery = 18f, TurnEveryHalf = 11f;
        /// <summary>Seconds it climbs out, seconds it stands as crystal when beaten, and seconds until the tear has taken the pieces.</summary>
        public const float Enters = 1.6f, FallHolds = 0.9f, FallEnds = 2.6f;
        /// <summary>While its sign fills it still follows him for this share of it; a roll out in the last seconds is a Slip.</summary>
        public const float Follow = 0.62f, LastMoment = 0.36f;
        /// <summary>The share of time a player really strikes it (the rest he answers and fights the swarm).</summary>
        public const float Uptime = 0.6f;

        private static readonly string[] Bodies = { "ember_scavenger", "sun_griffin", "violet_wyvern", "crystal_basilisk", "hollow_shade" };
        /// <summary>
        /// Light hits of a beginner's ember blade a player of each tier lands in a second on it while he strikes, all his damage
        /// counted (heavy hits, powers, marks). A practised one does twice this and is through in half the time.
        /// </summary>
        private static readonly float[] Blows = { 7f, 7f, 7.5f, 8f, 9f };
        /// <summary>The factor on every hit it takes. Its length comes from its health (HordeRules.BossWorth), so the numbers over it stay as big as he is used to.</summary>
        private static readonly float[] Takes = { 0.8f, 0.8f, 0.8f, 0.8f, 0.8f };

        private static readonly HordeBossRow[] Rows = Make();

        private static BossCrystalMove Blow(string name, BattleAnswer best, float sign, float reach, float halfAngle, float damage)
        {
            return new BossCrystalMove { Boss = "horde", Name = name, Shape = BossCrystalShape.Blow, Best = best, Sign = sign, Reach = reach, Size = halfAngle, Damage = damage, Live = 0.25f };
        }

        private static BossCrystalMove Lance(string name, float sign, float damage)
        {
            return new BossCrystalMove { Boss = "horde", Name = name, Shape = BossCrystalShape.Lance, Best = BattleAnswer.Catch, Sign = sign, Reach = 28f, Size = 0.55f, Damage = damage, Live = 0.3f };
        }

        private static BossCrystalMove Wave(string name, float sign, float reach, float damage)
        {
            return new BossCrystalMove { Boss = "horde", Name = name, Shape = BossCrystalShape.Wave, Best = BattleAnswer.Slip, Sign = sign, Reach = reach, Size = 0.8f, Damage = damage, Live = 0.4f };
        }

        private static HordeBossRow[] Make()
        {
            return new[]
            {
                new HordeBossRow
                {
                    Name = "Gleaner", Species = Bodies[0], Family = WarFamily.Ember, Scale = 4.6f, Hold = 5f,
                    HalfName = "Stoked", HalfLine = "Its kiln burns white. Thrown cinders leave burning ground.",
                    Moves = new[]
                    {
                        new HordeMove
                        {
                            Name = "Glean", Line = "It eats its swarm to heal. Kill what it drags in, then roll through the belch.", Act = HordeAct.Eat, Use = SwarmUse.Eats, Best = BattleAnswer.Slip,
                            Prelude = 1.3f, Sign = 0.85f, Rest = 2.2f, Wait = 11f, Near = 0f, Far = 14f, Bodies = 4, Pose = CreatureAction.Roar,
                            Crystal = Wave("Kiln Belch", 0.85f, 9f, 0.9f)
                        },
                        new HordeMove
                        {
                            Name = "Cinder Toss", Line = "It throws its swarm at you. Catch them.", Act = HordeAct.Throw, Use = SwarmUse.Throws, Best = BattleAnswer.Catch,
                            Prelude = 0.35f, Sign = 0.7f, Rest = 2.0f, Wait = 8f, Near = 5f, Far = 60f, Bodies = 3, Times = 3, Radius = 2.2f, Pose = CreatureAction.Spit,
                            Crystal = Lance("Cinder Toss", 0.7f, 0.8f)
                        },
                        new HordeMove
                        {
                            Name = "Kiln Rake", Line = "A wide rake of its claws. Parry it.", Act = HordeAct.Blow, Use = SwarmUse.None, Best = BattleAnswer.Parry,
                            Sign = 0.75f, Rest = 1.8f, Wait = 5f, Near = 0f, Far = 5f, Pose = CreatureAction.Claw,
                            Crystal = Blow("Kiln Rake", BattleAnswer.Parry, 0.75f, 4.2f, 60f, 1.3f)
                        }
                    }
                },
                new HordeBossRow
                {
                    Name = "Static Brood", Species = Bodies[1], Family = WarFamily.Storm, Scale = 1.9f, Hold = 6f,
                    HalfName = "Overcharged", HalfLine = "Its antlers arc without rest. The ring of hounds closes twice.",
                    Moves = new[]
                    {
                        new HordeMove
                        {
                            Name = "Brood Call", Line = "A ring of hounds closes on you. Roll out through it.", Act = HordeAct.CallRing, Use = SwarmUse.Calls, Best = BattleAnswer.Slip,
                            Sign = 1.0f, Rest = 2.4f, Wait = 10f, Near = 0f, Far = 60f, Bodies = 8, Brings = true, Radius = 7f, Damage = 1.2f, Pose = CreatureAction.Howl
                        },
                        new HordeMove
                        {
                            Name = "Live Wire", Line = "Lit hounds burst. Kill them first, or guard.", Act = HordeAct.Burst, Use = SwarmUse.Bursts, Best = BattleAnswer.Guard,
                            Sign = 0.9f, Rest = 2.0f, Wait = 9f, Near = 0f, Far = 30f, Bodies = 5, Radius = 2.6f, Damage = 0.9f, Pose = CreatureAction.Roar
                        },
                        new HordeMove
                        {
                            Name = "Wing Clap", Line = "Both wings come down. Meet it with a charged hit.", Act = HordeAct.Blow, Use = SwarmUse.None, Best = BattleAnswer.Clash,
                            Sign = 0.9f, Rest = 1.8f, Wait = 6f, Near = 0f, Far = 6f, Pose = CreatureAction.Slam,
                            Crystal = Blow("Wing Clap", BattleAnswer.Clash, 0.9f, 5.2f, 56f, 1.6f)
                        }
                    }
                },
                new HordeBossRow
                {
                    Name = "Hollow Maw", Species = Bodies[2], Family = WarFamily.Void, Scale = 2.6f, Hold = 5f,
                    HalfName = "Starved", HalfLine = "Its jaw hangs open. Swarmers that die near it feed it: kill them away from it.",
                    Moves = new[]
                    {
                        new HordeMove
                        {
                            Name = "Inhale", Line = "It swallows its swarm and breathes it out as a ray. Kill what it drags in, then catch the ray.", Act = HordeAct.Eat, Use = SwarmUse.Eats, Best = BattleAnswer.Catch,
                            Prelude = 1.4f, Sign = 0.85f, Rest = 2.4f, Wait = 12f, Near = 0f, Far = 18f, Bodies = 6, Pose = CreatureAction.Breath,
                            Crystal = new BossCrystalMove { Boss = "horde", Name = "Hollow Breath", Shape = BossCrystalShape.Ray, Best = BattleAnswer.Catch, Sign = 0.85f, Reach = 22f, Size = 0.65f, Damage = 1.5f, Live = 0.9f, Hits = 5 }
                        },
                        new HordeMove
                        {
                            Name = "Undertow", Line = "It rides its swarm down a line. Roll through it.", Act = HordeAct.Ride, Use = SwarmUse.Rides, Best = BattleAnswer.Slip,
                            Sign = 0.8f, Rest = 2.2f, Wait = 8f, Near = 4f, Far = 60f, Radius = 1.7f, Reach = 18f, Live = 0.32f, Damage = 1.35f, Pose = CreatureAction.Charge
                        },
                        new HordeMove
                        {
                            Name = "Gnash", Line = "The jaw snaps shut. Parry it.", Act = HordeAct.Blow, Use = SwarmUse.None, Best = BattleAnswer.Parry,
                            Sign = 0.7f, Rest = 1.8f, Wait = 5f, Near = 0f, Far = 5.5f, Pose = CreatureAction.Bite,
                            Crystal = Blow("Gnash", BattleAnswer.Parry, 0.7f, 4.6f, 50f, 1.4f)
                        }
                    }
                },
                new HordeBossRow
                {
                    Name = "Mirror Matron", Species = Bodies[3], Family = WarFamily.Glass, Scale = 3.2f, Hold = 7f,
                    HalfName = "Second Face", HalfLine = "Her fan stands open. A wave of panes follows her Fan Slash.",
                    HalfBlow = Wave("Pane Wave", 0.8f, 11f, 1.1f),
                    Moves = new[]
                    {
                        new HordeMove
                        {
                            Name = "Mirror Court", Line = "Her court of eyes wards her. Break three of them, and catch her lance.", Act = HordeAct.Court, Use = SwarmUse.Hides, Best = BattleAnswer.Catch,
                            Prelude = 1.0f, Sign = 0.8f, Rest = 2.2f, Wait = 16f, Near = 0f, Far = 60f, Bodies = 6, Brings = true, Radius = 4.5f, Pose = CreatureAction.Howl,
                            Crystal = Lance("Court Lance", 0.8f, 1.2f)
                        },
                        new HordeMove
                        {
                            Name = "Shatter Walk", Line = "She runs through her own swarm and breaks it. Roll through her line.", Act = HordeAct.Ride, Use = SwarmUse.Rides, Best = BattleAnswer.Slip,
                            Sign = 0.85f, Rest = 2.2f, Wait = 9f, Near = 4f, Far = 60f, Radius = 1.9f, Reach = 20f, Live = 0.3f, Damage = 1.4f, Pose = CreatureAction.Charge
                        },
                        new HordeMove
                        {
                            Name = "Fan Slash", Line = "Her tail of panes sweeps round. Meet it with a charged hit.", Act = HordeAct.Blow, Use = SwarmUse.None, Best = BattleAnswer.Clash,
                            Sign = 0.9f, Rest = 1.8f, Wait = 6f, Near = 0f, Far = 6.5f, Pose = CreatureAction.TailSwipe,
                            Crystal = Blow("Fan Slash", BattleAnswer.Clash, 0.9f, 5.6f, 62f, 1.6f)
                        }
                    }
                },
                new HordeBossRow
                {
                    Name = "The Tear Itself", Species = Bodies[4], Family = WarFamily.Void, Scale = 3.0f, Hold = 7f,
                    HalfName = "Split Wide", HalfLine = "It turns its crystal faster, and each turn sends a ring. Roll through.",
                    HalfBlow = Wave("Turning Ring", 0.8f, 12f, 1.2f),
                    Moves = new[]
                    {
                        new HordeMove
                        {
                            Name = "Pour", Line = "It pours a ring of swarmers around you. Roll out through it.", Act = HordeAct.CallRing, Use = SwarmUse.Calls, Best = BattleAnswer.Slip,
                            Sign = 0.9f, Rest = 2.2f, Wait = 9f, Near = 0f, Far = 60f, Bodies = 8, Brings = true, Radius = 7.5f, Damage = 1.3f, Pose = CreatureAction.Howl
                        },
                        new HordeMove
                        {
                            Name = "Swallow", Line = "It swallows its swarm and spits it back. Kill what it drags in, then catch the bolts.", Act = HordeAct.Eat, Use = SwarmUse.Eats, Best = BattleAnswer.Catch,
                            Prelude = 1.4f, Sign = 0.7f, Rest = 2.4f, Wait = 12f, Near = 0f, Far = 18f, Bodies = 8, Times = 3, Pose = CreatureAction.Breath,
                            Crystal = Lance("Spit Back", 0.7f, 1.0f)
                        },
                        new HordeMove
                        {
                            Name = "Rend", Line = "Its arms come down together. Meet them with a charged hit.", Act = HordeAct.Blow, Use = SwarmUse.None, Best = BattleAnswer.Clash,
                            Sign = 0.85f, Rest = 1.8f, Wait = 6f, Near = 0f, Far = 7f, Pose = CreatureAction.Slam,
                            Crystal = Blow("Rend", BattleAnswer.Clash, 0.85f, 6f, 58f, 1.7f)
                        }
                    }
                }
            };
        }

        private static int At(int tier) { return Mathf.Clamp(tier, 1, HordeRules.Tiers) - 1; }

        /// <summary>Everything of the boss of a tier, 1 to 5.</summary>
        public static HordeBossRow Row(int tier) { return Rows[At(tier)]; }

        /// <summary>The creature species whose body the boss of a tier uses.</summary>
        public static string Species(int tier) { return Bodies[At(tier)]; }

        public static string Name(int tier) { return HordeRules.Tier(tier).Boss; }

        /// <summary>The crystal family of the boss of a tier. The Tear Itself begins as this one and turns through all four.</summary>
        public static WarFamily Family(int tier) { return HordeRules.Tier(tier).BossFamily; }

        /// <summary>How many times The Tear Itself has turned after this many seconds; halfAt is the second it changed, or less than 0.</summary>
        public static int TearTurns(float seconds, float halfAt)
        {
            float turns = halfAt < 0f || seconds < halfAt ? seconds / TurnEvery : halfAt / TurnEvery + (seconds - halfAt) / TurnEveryHalf;
            return Mathf.Max(0, (int)turns);
        }

        /// <summary>The family The Tear Itself has after so many turns: Void, Glass, Ember, Storm, and round again.</summary>
        public static WarFamily TearFamily(int turns) { return (WarFamily)(((int)WarFamily.Void + Mathf.Max(0, turns)) % 4); }

        /// <summary>Its health: some hundred swarmers of its tier.</summary>
        public static float Health(int tier, float swarmer) { return Mathf.Max(200f, swarmer * HordeRules.BossWorth(tier)); }

        /// <summary>The damage of one strike of the boss, before the difficulty and the cap of one hit.</summary>
        public static float Strike(int tier) { return HordeRules.Tier(tier).Bite * 3.2f; }

        /// <summary>The factor on every hit it takes (see Seconds).</summary>
        public static float Taken(int tier) { return Takes[At(tier)]; }

        /// <summary>
        /// Seconds the fight lasts for a player of its tier who lands this many light hits of a beginner's ember blade a
        /// second while he strikes (0 takes the number of the tier), without the healing of a meal.
        /// </summary>
        public static float Seconds(int tier, float blowsASecond)
        {
            HordeTier t = HordeRules.Tier(tier);
            float blows = blowsASecond > 0f ? blowsASecond : Blows[At(tier)];
            // In light hits: the health is so many swarmers of Health hits each.
            float health = t.Health * HordeRules.BossWorth(tier);
            return health / (blows * Uptime * Taken(tier));
        }

        /// <summary>What a hit takes from it after the wheel of four, the size of the fight, a ward and the cap of one hit.</summary>
        public static float HitOn(int tier, float amount, float maxHealth, bool hasFamily, WarFamily by, WarFamily mine, float ward)
        {
            float a = amount * Taken(tier) * Mathf.Clamp01(ward);
            if (hasFamily) a *= GauntletRules.HealthFactor(by, mine);
            return Mathf.Min(a, maxHealth * HitCap);
        }

        /// <summary>The factor on what a hit takes from its balance: the wheel of four, as for every enemy.</summary>
        public static float BalanceOn(bool hasFamily, WarFamily by, WarFamily mine) { return hasFamily ? GauntletRules.WardFactor(by, mine) : 1f; }

        /// <summary>The shortest sign of a move: its own, or that of its crystal blow.</summary>
        public static float SignOf(HordeMove m)
        {
            if (m == null) return 0f;
            return m.Crystal != null ? Mathf.Min(m.Sign, m.Crystal.Sign) : m.Sign;
        }

        /// <summary>Swarmers that must live before a move can begin (0 when it brings its own or can do without).</summary>
        public static int Needs(HordeMove m)
        {
            if (m == null || m.Brings) return 0;
            if (m.Act == HordeAct.Burst) return 2;
            return m.Act == HordeAct.Eat ? 1 : 0;
        }

        /// <summary>
        /// The next move: one whose distance fits, that has what it needs and has waited long enough, never the last one twice
        /// when another fits. When nothing fits the waiting is forgiven, then the distance (what reaches far comes), so no
        /// move and no player is ever out of reach for good. waits holds the seconds each move still has to wait.
        /// </summary>
        public static int Pick(int tier, float edge, int alive, int last, float[] waits, float roll)
        {
            HordeMove[] moves = Row(tier).Moves;
            for (int pass = 0; pass < 3; pass++)
            {
                int n = 0, other = 0;
                for (int i = 0; i < moves.Length; i++)
                {
                    if (!Fits(moves[i], edge, alive, pass, waits != null && i < waits.Length ? waits[i] : 0f)) continue;
                    n++;
                    if (i != last) other++;
                }
                if (n == 0) continue;
                bool skipLast = other > 0;
                int among = skipLast ? other : n, want = Mathf.Clamp((int)(Mathf.Clamp01(roll) * among), 0, among - 1);
                for (int i = 0; i < moves.Length; i++)
                {
                    if (!Fits(moves[i], edge, alive, pass, waits != null && i < waits.Length ? waits[i] : 0f) || skipLast && i == last) continue;
                    if (want-- == 0) return i;
                }
            }
            // Nothing has what it needs: the move that asks for the fewest swarmers and reaches farthest.
            int best = 0;
            for (int i = 1; i < moves.Length; i++)
                if (Needs(moves[i]) < Needs(moves[best]) || Needs(moves[i]) == Needs(moves[best]) && moves[i].Far > moves[best].Far) best = i;
            return best;
        }

        private static bool Fits(HordeMove m, float edge, int alive, int pass, float wait)
        {
            if (alive < Needs(m)) return false;
            if (pass == 0 && wait > 0f) return false;
            if (pass < 2) return edge >= m.Near && edge <= m.Far;
            // Too far or too near for everything: only what reaches far may come.
            return m.Far >= 30f;
        }

        /// <summary>How strong the blow after a meal is: half for an empty mouth, full when all it wanted arrived.</summary>
        public static float Fed(int eaten, int wanted)
        {
            return 0.5f + 0.5f * Mathf.Clamp01(wanted <= 0 ? 1f : eaten / (float)wanted);
        }

        /// <summary>How many bolts a volley after a meal has: one, and one more for every third swarmer eaten.</summary>
        public static int Volley(int eaten, int most) { return Mathf.Clamp(1 + Mathf.Max(0, eaten) / 3, 1, Mathf.Max(1, most)); }

        // ------------------------------------------------------------------ the body

        private static CrystalFamilyH8S Stone(WarFamily f)
        {
            switch (f)
            {
                case WarFamily.Ember: return CrystalFamilyH8S.Ember;
                case WarFamily.Storm: return CrystalFamilyH8S.Azure;
                case WarFamily.Void: return CrystalFamilyH8S.Amethyst;
                default: return CrystalFamilyH8S.Rime;
            }
        }

        /// <summary>
        /// The body of the boss of a tier: its species reshaped until nobody takes it for that species (size, bulk, neck,
        /// head, tail, wings), dark with the crystal of its own family. HordeBossLook grows the rest on it.
        /// </summary>
        public static CreatureLook Look(int tier, int seed)
        {
            HordeBossRow row = Row(tier);
            CreatureLook k = CreatureLooks.For(row.Species, seed).Clone();
            ObsidianLookH8S.Apply(k, row.Species);
            CrystalFamilyH8S f = Stone(row.Family);
            k.Species = row.Species;
            k.FamilyH8S = f;
            k.Hide = ObsidianPaletteH8S.BodyCell(ObsidianPaletteH8S.RegionalBody(f));
            k.Membrane = k.Hide;
            k.Crystal = ObsidianPaletteH8S.CrystalCell(f, ObsidianPaletteH8S.Mid);
            k.Glow = ObsidianPaletteH8S.GlowCell(f);
            k.ClusterH8S = 0.85f;
            k.Scale = row.Scale;
            switch (At(tier))
            {
                case 0:
                    // The Gleaner: a fat low hauler with a short thick tail, its back kept free for the kiln.
                    k.Bulk = 2.3f;
                    k.HeadSize = 1.3f;
                    k.NeckLength = 0.2f;
                    k.TailLength = 0.5f;
                    k.LegLength = 0.72f;
                    k.Sprawl = 0.6f;
                    k.Spines = 0;
                    k.BackFreeH8S = true;
                    k.ShoulderHeavyH8S = true;
                    break;
                case 1:
                    // The Static Brood: tall and lean on long legs, a long neck, wings held high as masts.
                    k.Bulk = 0.85f;
                    k.NeckLength = 0.95f;
                    k.LegLength = 1.35f;
                    k.TailLength = 1.3f;
                    k.WingSpan = 4.6f;
                    k.HeadSize = 0.95f;
                    k.Crest = true;
                    k.Mane = false;
                    break;
                case 2:
                    // The Hollow Maw: a hunched two legged thing that is mostly head, its wings shrunk to hooks.
                    k.Bulk = 1.5f;
                    k.HeadSize = 1.8f;
                    k.NeckLength = 0.3f;
                    k.WingSpan = 3.2f;
                    k.TailLength = 0.8f;
                    k.LegLength = 1.15f;
                    break;
                case 3:
                    // The Mirror Matron: a long low lizard with a raised neck and a long tail, her back free for the fan.
                    k.Bulk = 1.15f;
                    k.NeckLength = 0.75f;
                    k.TailLength = 0.9f;
                    k.LegLength = 1.25f;
                    k.HeadSize = 0.9f;
                    k.Spines = 0;
                    k.BackFreeH8S = true;
                    break;
                default:
                    // The Tear Itself: no beast at all, a floating heart with many arms.
                    k.Bulk = 1.2f;
                    k.Tendrils = 8;
                    break;
            }
            return k;
        }
    }
}
