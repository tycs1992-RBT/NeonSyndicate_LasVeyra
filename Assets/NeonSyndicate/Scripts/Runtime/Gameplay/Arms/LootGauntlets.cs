using System;
using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// The loot gauntlets: shells of crystal that go over one of the twelve forms. This is the bag, what each form wears, what
    /// is found and what is broken down. What a shell is (name, worth, traits) comes from LootGauntletRules, what its traits do
    /// in a fight is in the other part of this class. Everything is kept in BattleSave.
    /// </summary>
    public static partial class LootGauntlets
    {
        /// <summary>A shell came into the bag.</summary>
        public static event Action<LootGauntletSave> Gained;

        private static readonly LootGauntletSave[] Worn = new LootGauntletSave[GauntletRules.Forms];
        private static BattleSave _seenBook;

        private static BattleSave Book { get { return Gauntlets.Save; } }

        /// <summary>Every shell he owns, worn ones included. The page may sort a copy, never this list.</summary>
        public static IList<LootGauntletSave> Bag { get { return Book.Shells; } }

        public static void ResetStatics()
        {
            Gained = null;
            _seenBook = null;
            Array.Clear(Worn, 0, Worn.Length);
            ResetFight();
        }

        /// <summary>The shell with this number, or null.</summary>
        public static LootGauntletSave Find(int uid)
        {
            List<LootGauntletSave> bag = Book.Shells;
            for (int i = 0; uid > 0 && i < bag.Count; i++) if (bag[i].Uid == uid) return bag[i];
            return null;
        }

        /// <summary>What a form wears, or null for the bare crystal. Read many times in a frame, so it is remembered until something changes.</summary>
        public static LootGauntletSave WornOf(ArmKind k)
        {
            if (!ReferenceEquals(_seenBook, Book)) Look();
            return Worn[Mathf.Clamp((int)k, 0, Worn.Length - 1)];
        }

        private static void Look()
        {
            _seenBook = Book;
            for (int i = 0; i < Worn.Length; i++)
            {
                LootGauntletSave s = Find(_seenBook.Worn[i]);
                Worn[i] = s != null && s.Form == i ? s : null;
            }
        }

        /// <summary>How much stronger this form hits now: the shell itself, the traits that grow in a fight, and the Horde Crown.</summary>
        public static float Worth(ArmKind k)
        {
            LootGauntletSave s = WornOf(k);
            return s == null ? FightWorth(null) : LootGauntletRules.Worth(s) * FightWorth(s);
        }

        /// <summary>True when the shell of this form carries the trait.</summary>
        public static bool Has(ArmKind k, int trait)
        {
            LootGauntletSave s = WornOf(k);
            return s != null && s.Traits.Contains(trait);
        }

        /// <summary>True when one of the two gauntlets on his arms carries the trait.</summary>
        public static bool Active(int trait) { return Has(Gauntlets.Main, trait) || Has(Gauntlets.Off, trait); }

        /// <summary>True when this form wears its named shell, so its own rule counts.</summary>
        public static bool Named(ArmKind k)
        {
            LootGauntletSave s = WornOf(k);
            return s != null && s.Named == (int)k;
        }

        /// <summary>True when a shell may be put on: he knows its form.</summary>
        public static bool Open(LootGauntletSave s) { return s != null && Gauntlets.Earned((ArmKind)s.Form); }

        /// <summary>True when this shell is on its form now.</summary>
        public static bool IsWorn(LootGauntletSave s) { return s != null && ReferenceEquals(WornOf((ArmKind)s.Form), s); }

        /// <summary>Puts a shell on its form. False when it is not there or its form still sleeps.</summary>
        public static bool Wear(int uid)
        {
            LootGauntletSave s = Find(uid);
            if (!Open(s)) return false;
            s.Seen = true;
            Book.Worn[s.Form] = s.Uid;
            Look();
            return true;
        }

        /// <summary>Takes the shell off a form; it stays in the bag.</summary>
        public static void TakeOff(ArmKind k)
        {
            Book.Worn[Mathf.Clamp((int)k, 0, Worn.Length - 1)] = 0;
            Look();
        }

        /// <summary>Breaks a shell down into family crystals. Worn ones and favourites are refused.</summary>
        public static bool Break(int uid)
        {
            LootGauntletSave s = Find(uid);
            if (s == null || s.Favorite || IsWorn(s)) return false;
            Book.Shells.Remove(s);
            Pay(s);
            return true;
        }

        private static void Pay(LootGauntletSave s)
        {
            FamilyCrystals.Give(GauntletRules.Family((ArmKind)s.Form), LootGauntletRules.CrystalsFor(s));
            int chunks = LootGauntletRules.ChunksFor(s);
            if (chunks > 0 && Game.Materials != null) Game.Materials.Add(ShardChunk, chunks, true);
        }

        /// <summary>One bit for each form he has learned.</summary>
        public static int Known
        {
            get
            {
                int bits = 0;
                for (int i = 0; i < GauntletRules.Forms; i++) if (Gauntlets.Earned((ArmKind)i)) bits |= 1 << i;
                return bits;
            }
        }

        /// <summary>The level of a shell that drops now from a breach of this tier.</summary>
        public static int LevelNow(int tier)
        {
            return LootGauntletRules.LevelFor(GearScore.PlayerLevel, tier, GearScore.Tier);
        }

        /// <summary>
        /// Finds a shell: from a seed and the tier of the breach. named is -1 for an ordinary one, else the number of the named
        /// shell. The rarity follows the tier like the chest of a breach.
        /// </summary>
        public static LootGauntletSave Give(int seed, int tier, int named)
        {
            GRand r = new GRand(seed ^ 0x51ee7);
            ArmKind form = named >= 0 ? (ArmKind)Mathf.Clamp(named, 0, GauntletRules.Forms - 1) : LootGauntletRules.FormFor(r, Known);
            return Add(LootGauntletRules.Make(seed, form, HordeRules.ChestRarity(r, tier, 0), LevelNow(tier), named >= 0));
        }

        /// <summary>Finds a shell of a rarity that was rolled already (the chest and the boss of a breach).</summary>
        public static LootGauntletSave Give(int seed, int tier, Rarity rarity)
        {
            GRand r = new GRand(seed ^ 0x51ee7);
            return Add(LootGauntletRules.Make(seed, LootGauntletRules.FormFor(r, Known), rarity, LevelNow(tier), false));
        }

        /// <summary>
        /// Puts a shell into the bag. When the bag is full the least of the others is broken down for its crystals; when the new
        /// one is the least itself, it goes. Returns what he got (its Uid is 0 when it was broken down at once).
        /// </summary>
        public static LootGauntletSave Add(LootGauntletSave s)
        {
            if (s == null) return null;
            BattleSave book = Book;
            if (book.Shells.Count >= LootGauntletRules.MostInBag)
            {
                LootGauntletSave least = Least();
                if (least == null || Price(least) >= Price(s))
                {
                    Pay(s);
                    if (Game.Hud != null) Game.Hud.Notify("Your bag of gauntlets is full. " + LootGauntletRules.NameOf(s) + " became crystals.", 4f);
                    return s;
                }
                book.Shells.Remove(least);
                Pay(least);
            }
            s.Uid = ++book.ShellSerial;
            book.Shells.Add(s);
            if (s.Named >= 0) book.NamedFound |= 1 << s.Named;
            Look();
            if (Gained != null)
                foreach (Delegate d in Gained.GetInvocationList())
                    try { ((Action<LootGauntletSave>)d)(s); } catch (Exception e) { Log.Exception("A loot gauntlet was found", e); }
            return s;
        }

        private static float Price(LootGauntletSave s) { return (s.Named >= 0 ? 10f : 0f) + s.Rarity + LootGauntletRules.Worth(s); }

        private static LootGauntletSave Least()
        {
            LootGauntletSave least = null;
            List<LootGauntletSave> bag = Book.Shells;
            for (int i = 0; i < bag.Count; i++)
                if (!bag[i].Favorite && !IsWorn(bag[i]) && (least == null || Price(bag[i]) < Price(least))) least = bag[i];
            return least;
        }

        /// <summary>True when he found this named shell once.</summary>
        public static bool Found(ArmKind k) { return (Book.NamedFound >> (int)k & 1) == 1; }

        /// <summary>
        /// The named shell for the first win of a tier: for the form he knows and used most that has none yet. -1 when he has
        /// all of them.
        /// </summary>
        public static int NextNamed()
        {
            int best = -1, most = -1;
            for (int i = 0; i < GauntletRules.Forms; i++)
            {
                if (!Gauntlets.Earned((ArmKind)i) || Found((ArmKind)i)) continue;
                int use = Book.FormUse != null && i < Book.FormUse.Length ? Book.FormUse[i] : 0;
                if (use > most) { most = use; best = i; }
            }
            return best;
        }

        /// <summary>Raises a shell by one level at the Forge. False when the crystals are missing or it is at the top.</summary>
        public static bool Raise(int uid, out string why)
        {
            LootGauntletSave s = Find(uid);
            why = "";
            if (s == null) { why = "It is gone."; return false; }
            if (s.Level >= LootGauntletRules.TopLevel) { why = "It cannot grow further."; return false; }
            WarFamily f = GauntletRules.Family((ArmKind)s.Form);
            int cost = LootGauntletRules.RaiseCost(s);
            if (!FamilyCrystals.Spend(f, cost)) { why = "You need " + cost + " " + FamilyCrystals.Name(f) + "."; return false; }
            s.Level++;
            return true;
        }

        /// <summary>Changes one trait of a shell at the Forge for another one. A Mythic keeps the trait of its family, a named one its rule.</summary>
        public static bool Reroll(int uid, int slot, out string why)
        {
            LootGauntletSave s = Find(uid);
            why = "";
            if (s == null || slot < 0 || slot >= s.Traits.Count) { why = "There is no trait here."; return false; }
            if (s.Rarity == (int)Rarity.Mythic && slot == 0) { why = "The first trait of a Mythic stays."; return false; }
            WarFamily f = GauntletRules.Family((ArmKind)s.Form);
            if (FamilyCrystals.Count(f) < RerollCrystals || Game.Materials == null || Game.Materials.Count(ShardChunk) < RerollChunks)
            {
                why = "You need " + RerollCrystals + " " + FamilyCrystals.Name(f) + " and " + RerollChunks + " Shard Chunks.";
                return false;
            }
            GRand r = new GRand(s.Seed ^ (++Book.ShellSerial * 7919));
            for (int guard = 0; guard < 200; guard++)
            {
                int t = r.Range(0, LootGauntletRules.Traits.Length);
                if (!LootGauntletRules.Fits(t, (ArmKind)s.Form) || s.Traits.Contains(t)) continue;
                if (!FamilyCrystals.Spend(f, RerollCrystals)) return false;
                Game.Materials.Remove(ShardChunk, RerollChunks);
                s.Traits[slot] = t;
                return true;
            }
            why = "No other trait fits.";
            return false;
        }

        public const int RerollCrystals = 40, RerollChunks = 2;
        private const string ShardChunk = "shard_chunk";

        /// <summary>Debug: a shell of this form and rarity (or its named one) goes into the bag and onto the form.</summary>
        public static string DebugGive(int form, int rarity, bool named)
        {
            ArmKind k = (ArmKind)Mathf.Clamp(form, 0, GauntletRules.Forms - 1);
            LootGauntletSave s = Add(LootGauntletRules.Make(Environment.TickCount, k, (Rarity)Mathf.Clamp(rarity, 0, 5), LevelNow(3), named));
            if (!Gauntlets.Earned(k)) Gauntlets.Grant(k);
            Wear(s.Uid);
            return Describe(s);
        }

        /// <summary>Debug: puts exactly this trait on the shell of a form (makes a Rare one when it wears none).</summary>
        public static string DebugTrait(int form, int trait)
        {
            ArmKind k = (ArmKind)Mathf.Clamp(form, 0, GauntletRules.Forms - 1);
            if (WornOf(k) == null) DebugGive(form, 2, false);
            LootGauntletSave s = WornOf(k);
            if (s == null) return "no shell";
            s.Traits.Clear();
            s.Traits.Add(Mathf.Clamp(trait, 0, LootGauntletRules.Traits.Length - 1));
            return Describe(s);
        }

        /// <summary>One line about a shell.</summary>
        public static string Describe(LootGauntletSave s)
        {
            if (s == null) return "none";
            string t = "";
            for (int i = 0; i < s.Traits.Count; i++) t += (i > 0 ? ", " : "") + LootGauntletRules.Traits[s.Traits[i]].Name;
            return LootGauntletRules.NameOf(s) + " (" + (Rarity)s.Rarity + ", level " + s.Level + ", worth " + LootGauntletRules.Worth(s).ToString("0.00") + "): " + t;
        }
    }
}
