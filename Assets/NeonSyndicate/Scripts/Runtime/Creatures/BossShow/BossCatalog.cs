using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>Where a boss fight comes from.</summary>
    public enum BossKind
    {
        /// <summary>A creature boss in its own arena (Foreman, Djinn, Queen, Titan).</summary>
        Arena = 0,
        /// <summary>A guardian of one of the crystal realms.</summary>
        Regional = 1,
        /// <summary>A boss of the Underheart.</summary>
        Under = 2,
        /// <summary>The boss at the end of a Shatter Night.</summary>
        Night = 3,
        /// <summary>The captain of a keep.</summary>
        Keep = 4
    }

    /// <summary>The extra attacks a boss can be given (BossPatterns lays them on the ground).</summary>
    public enum BossMove
    {
        /// <summary>None: the boss has its own script for this phase.</summary>
        None = 0,
        /// <summary>Three lanes that spread from the boss. Stand between them or close in.</summary>
        Fan = 1,
        /// <summary>Five lanes that spread from the boss. Stand between them or close in.</summary>
        WideFan = 2,
        /// <summary>A plus of two lanes on the player, then a turned one.</summary>
        Cross = 3,
        /// <summary>The ground around the boss, then a ring further out: run out, then back in.</summary>
        CloseFar = 4,
        /// <summary>Crystals fall in circles on and around the player.</summary>
        Rain = 5,
        /// <summary>Circles that walk from the boss to the player in rows: step aside.</summary>
        Walk = 6
    }

    /// <summary>Everything the show needs to know about one boss: what it is called, what helps, how long it lasts.</summary>
    public sealed class BossEntry
    {
        /// <summary>Its place in the list (BossDebug uses it).</summary>
        public int Index;
        /// <summary>Its id: a creature id, an Underheart boss id, a keep id or a night boss name in small letters.</summary>
        public string Id = "";
        /// <summary>The name on the card.</summary>
        public string Title = "";
        /// <summary>One line about it under the name.</summary>
        public string Line = "";
        /// <summary>Where the fight comes from.</summary>
        public BossKind Kind;
        /// <summary>The crystals it breaks into.</summary>
        public WarFamily Look;
        /// <summary>The element that hurts it more (None when it has none).</summary>
        public Element Weak = Element.None;
        /// <summary>Its weak point in a few words, used when no element hurts it more.</summary>
        public string Open = "";
        /// <summary>The first hint after two lost fights.</summary>
        public string HintA = "";
        /// <summary>The second hint.</summary>
        public string HintB = "";
        /// <summary>The share of health where the second phase begins.</summary>
        public float Second = 0.66f;
        /// <summary>The share of health where the third phase begins.</summary>
        public float Third = 0.33f;
        /// <summary>The health it was written with (first gear tier, first round).</summary>
        public float Health;
        /// <summary>How many times that health it gets, because it was written too thin.</summary>
        public float Boost = 1f;
        /// <summary>The average share of the player's damage that lands over a whole fight (plates below 1, open windows above).</summary>
        public float Taken = 1f;
        /// <summary>The damage of one strike of its extra attacks for a new player.</summary>
        public float Hit = 20f;
        /// <summary>The extra attack from the second phase on.</summary>
        public BossMove SecondMove;
        /// <summary>The extra attack from the third phase on.</summary>
        public BossMove ThirdMove;
        /// <summary>The banner line when the second phase begins.</summary>
        public string SecondSay = "";
        /// <summary>The banner line when the third phase begins.</summary>
        public string ThirdSay = "";
    }

    /// <summary>
    /// The list of all boss fights: the four arenas, two realm guardians, four Underheart bosses, three night bosses and
    /// eight keep captains. Engine-free, tested offline.
    /// </summary>
    public static class BossCatalog
    {
        /// <summary>The first index of each kind.</summary>
        public const int FirstRegional = 4, FirstUnder = 6, FirstNight = 10, FirstKeep = 13;

        /// <summary>Every boss, in the order the debug list uses.</summary>
        public static readonly BossEntry[] All = Build();

        /// <summary>The entry with this id, or null.</summary>
        public static BossEntry Find(string id)
        {
            if (string.IsNullOrEmpty(id)) return null;
            for (int i = 0; i < All.Length; i++)
                if (All[i].Id == id) return All[i];
            return null;
        }

        /// <summary>The entry at an index, or null.</summary>
        public static BossEntry At(int index)
        {
            return index >= 0 && index < All.Length ? All[index] : null;
        }

        /// <summary>The words about what hurts it most: a crystal family or its weak point.</summary>
        public static string WeakText(BossEntry e)
        {
            WarFamily f;
            if (e == null) return "";
            return MarkFusionRules.FamilyOf(e.Weak, out f) ? "WEAK TO " + MarkFusionRules.FamilyName(f).ToUpperInvariant() : e.Open;
        }

        private static BossEntry[] Build()
        {
            BossEntry[] all =
            {
                // ---------------------------------------------------------------- arenas
                new BossEntry
                {
                    Id = "golem_foreman", Title = "Shard Golem Foreman", Kind = BossKind.Arena, Look = WarFamily.Storm, Weak = Element.Volt,
                    Line = "The first golem the quarry ever woke. It still runs the shift.",
                    HintA = "Break its plates first: heavy blows and Storm crystals stagger it.",
                    HintB = "Its core opens after every big discharge. Save your best for that.",
                    Health = 3000f, Taken = 1f
                },
                new BossEntry
                {
                    Id = "mirage_djinn", Title = "Mirage Djinn", Kind = BossKind.Arena, Look = WarFamily.Ember, Weak = Element.Frost,
                    Line = "A desert storm that learned to wear faces.",
                    HintA = "Only the real Djinn casts a shadow. Glass crystals hurt it most.",
                    HintB = "Leave the sand rings early, then strike while it rests.",
                    Health = 3600f, Taken = 1.02f
                },
                new BossEntry
                {
                    Id = "wraith_queen", Title = "Mirror Wraith Queen", Kind = BossKind.Arena, Look = WarFamily.Glass, Weak = Element.Ember,
                    Line = "She holds court in glass, wearing the face of whoever came last.",
                    HintA = "Her copies share her guard: break one and they all crack.",
                    HintB = "Watch the floor for glowing glass. Ember crystals hurt her most.",
                    Health = 3400f, Taken = 1f
                },
                new BossEntry
                {
                    Id = "glacier_titan", Title = "Glacier Titan", Kind = BossKind.Arena, Look = WarFamily.Glass, Weak = Element.Ember,
                    Line = "It slept under the ice until somebody dug.",
                    HintA = "When it kneels, burn the core in its chest with Ember crystals.",
                    HintB = "Stand between the ice lanes, or run in close under it.",
                    Health = 4200f, Taken = 1.06f, Hit = 42f, SecondMove = BossMove.WideFan, ThirdMove = BossMove.Rain,
                    SecondSay = "AVALANCHE: STAND BETWEEN THE LANES", ThirdSay = "FALLING ICE: KEEP WALKING"
                },
                // ---------------------------------------------------------------- realm guardians
                new BossEntry
                {
                    Id = "veilglass_castellan", Title = "Veilglass Castellan", Kind = BossKind.Regional, Look = WarFamily.Void, Open = "OPEN AFTER EACH CAST",
                    Line = "Its oath outlived the people it was made to guard.",
                    HintA = "Its armor opens right after each big attack. Save your best for that.",
                    HintB = "Step between the marks on the floor, then strike.",
                    Third = 0.32f, Health = 720f, Boost = 3.1f, Taken = 0.92f, Hit = 18f, SecondMove = BossMove.CloseFar, ThirdMove = BossMove.Cross,
                    SecondSay = "RUN OUT, THEN BACK IN", ThirdSay = "CROSSED LANES: STEP INTO A CORNER"
                },
                new BossEntry
                {
                    Id = "stormroot_sovereign", Title = "Stormroot Sovereign", Kind = BossKind.Regional, Look = WarFamily.Storm, Open = "OPEN AFTER A SURGE",
                    Line = "Root and crystal grew around a sentinel. Now the woodland walks.",
                    HintA = "Storm marks land where you stood. Keep walking.",
                    HintB = "Close in right after the surge: its roots lie open.",
                    Third = 0.32f, Health = 840f, Boost = 3.2f, Taken = 1f, Hit = 18f, SecondMove = BossMove.Fan, ThirdMove = BossMove.Walk,
                    SecondSay = "ROOT LANES: STAND BETWEEN THEM", ThirdSay = "WALKING STORM: STEP ASIDE"
                },
                // ---------------------------------------------------------------- the Underheart
                new BossEntry
                {
                    Id = "valve_guardian", Title = "Valve Guardian", Kind = BossKind.Under, Look = WarFamily.Glass, Weak = Element.Frost,
                    Line = "It keeps the pressure in, and everyone else out.",
                    HintA = "Step aside from the steam jet, then hit the valve wheel on its back.",
                    HintB = "Glass crystals hurt it most. Leave the marks on the floor early.",
                    Health = 1300f, Boost = 1.8f, Taken = 1.05f, SecondSay = "FLOOR VENTS: LEAVE THE MARKS", ThirdSay = "LANES OF STEAM: STAND BETWEEN THEM"
                },
                new BossEntry
                {
                    Id = "cinder_matron", Title = "The Cinder Matron", Kind = BossKind.Under, Look = WarFamily.Ember, Weak = Element.Frost,
                    Line = "Everything that burns down here is a child of hers.",
                    HintA = "Lead her charge across a frosted plate: it cracks her shell.",
                    HintB = "Shut the lures down first. Glass crystals hurt her most.",
                    Health = 2800f, Taken = 1.05f
                },
                new BossEntry
                {
                    Id = "vaultbreaker", Title = "The Vaultbreaker", Kind = BossKind.Under, Look = WarFamily.Ember, Weak = Element.Volt,
                    Line = "It came for the vault. You are only in the way.",
                    HintA = "It turns slowly. Run round it and hit the glowing seams.",
                    HintB = "Get clear when it overheats, then hit the open core.",
                    Health = 3200f, Taken = 1.05f
                },
                new BossEntry
                {
                    Id = "kiln_regent", Title = "The Kiln Regent", Kind = BossKind.Under, Look = WarFamily.Ember, Weak = Element.Frost,
                    Line = "The last ruler of the fire under the city.",
                    HintA = "Quench the burning vents, then hit the crown when it vents.",
                    HintB = "Stand in the gaps between the beams. Glass crystals hurt it most.",
                    Health = 3800f, Taken = 1.05f
                },
                // ---------------------------------------------------------------- Shatter Night
                new BossEntry
                {
                    Id = "gatebreaker", Title = "Gatebreaker", Kind = BossKind.Night, Look = WarFamily.Storm, Weak = Element.Volt,
                    Line = "It walks straight to the gate, then to the core.",
                    HintA = "Storm crystals hurt it most. Hit the glowing core in its chest.",
                    HintB = "Meet it outside the gate, and stand between its lanes.",
                    Health = 2520f, Taken = 1.05f, Hit = 24f, SecondMove = BossMove.Fan, ThirdMove = BossMove.Rain,
                    SecondSay = "THE GROUND SPLITS: STAND BETWEEN", ThirdSay = "CRYSTAL RAIN: KEEP WALKING"
                },
                new BossEntry
                {
                    Id = "wardtearer", Title = "Wardtearer", Kind = BossKind.Night, Look = WarFamily.Void, Weak = Element.Volt,
                    Line = "It dives at the turrets, then at you.",
                    HintA = "Shoot it in the dive: a wing hit brings it down.",
                    HintB = "Storm crystals hurt it most. Run sideways when it turns to you.",
                    Health = 2400f, Taken = 1f, Hit = 22f, SecondMove = BossMove.Cross, ThirdMove = BossMove.Rain,
                    SecondSay = "IT TEARS LANES: STEP INTO A CORNER", ThirdSay = "VOID RAIN: KEEP WALKING"
                },
                new BossEntry
                {
                    Id = "deepcoil", Title = "Deepcoil", Kind = BossKind.Night, Look = WarFamily.Ember, Weak = Element.Frost,
                    Line = "It comes up under your feet. Keep moving.",
                    HintA = "Never stand still when the ground shakes. Glass crystals hurt it most.",
                    HintB = "Shoot it the moment it breaks out of the ground.",
                    Health = 2925f, Taken = 1.05f, Hit = 26f, SecondMove = BossMove.CloseFar, ThirdMove = BossMove.Walk,
                    SecondSay = "RUN OUT, THEN BACK IN", ThirdSay = "IT DIGS TOWARD YOU: STEP ASIDE"
                },
                // ---------------------------------------------------------------- keep captains
                Captain("keep_ember_court", "Ash Marshal", "Burns for the Ember Court.", WarFamily.Ember, 1, BossMove.CloseFar, BossMove.Rain),
                Captain("keep_static_saints", "Dead Air Deacon", "Preaches for the Static Saints.", WarFamily.Storm, 2, BossMove.Fan, BossMove.Walk),
                Captain("keep_brass_union", "Tower Steward", "Keeps the lifts of the Brass Union.", WarFamily.Void, 2, BossMove.Rain, BossMove.Cross),
                Captain("keep_glass_jury", "Cold Magistrate", "Passes sentence for the Glass Jury.", WarFamily.Glass, 3, BossMove.Cross, BossMove.WideFan),
                Captain("keep_quartz_kings", "Dustcrown Baron", "Dug his crown out of the quarry.", WarFamily.Ember, 3, BossMove.Walk, BossMove.CloseFar),
                Captain("keep_roof_oni", "Eave Warlord", "Falls on the streets like weather.", WarFamily.Storm, 4, BossMove.Rain, BossMove.WideFan),
                Captain("keep_mirage_lotus", "Thousandfold Hostess", "Never the one you aim at.", WarFamily.Void, 4, BossMove.Walk, BossMove.Cross),
                Captain("keep_canal_choir", "Drowned Cantor", "Leads the song under the water.", WarFamily.Glass, 5, BossMove.CloseFar, BossMove.Rain)
            };
            for (int i = 0; i < all.Length; i++) all[i].Index = i;
            return all;
        }

        private static BossEntry Captain(string id, string title, string line, WarFamily look, int level, BossMove second, BossMove third)
        {
            return new BossEntry
            {
                Id = id, Title = title, Line = line, Kind = BossKind.Keep, Look = look, Open = "HEAD, ONCE THE HELMET BREAKS",
                HintA = "Shoot the plates off first, then aim for the head.",
                HintB = "Clear the crew around the captain, then fight in the open yard.",
                Health = 660f * (1f + 0.25f * (level - 1)), Boost = 2.8f, Taken = 1f, Hit = 14f + 2f * level,
                SecondMove = second, ThirdMove = third, SecondSay = Say(second), ThirdSay = Say(third)
            };
        }

        /// <summary>What to do about an extra attack, in a few words.</summary>
        public static string Say(BossMove m)
        {
            switch (m)
            {
                case BossMove.Fan:
                case BossMove.WideFan: return "CRYSTAL LANES: STAND BETWEEN THEM";
                case BossMove.Cross: return "CROSSED LANES: STEP INTO A CORNER";
                case BossMove.CloseFar: return "RUN OUT, THEN BACK IN";
                case BossMove.Rain: return "CRYSTAL RAIN: KEEP WALKING";
                case BossMove.Walk: return "WALKING CRYSTALS: STEP ASIDE";
                default: return "";
            }
        }
    }
}
