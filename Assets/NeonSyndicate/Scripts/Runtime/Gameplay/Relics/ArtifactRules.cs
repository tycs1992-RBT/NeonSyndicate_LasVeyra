using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// The rules of the twelve Artifacts, free of the engine: what each one does in words and in numbers, where it is said to
    /// lie, how it is earned, and the small sums behind the effects. He keeps every one he finds and wears one at a time.
    /// Names, families and the lines on the plinths are in ArtifactTable, which the models share.
    /// </summary>
    public static class ArtifactRules
    {
        public const int Count = ArtifactTable.Count, All = (1 << Count) - 1;

        // Numbers of the twelve; saves keep them, so the order never changes.
        public const int KilnHeart = 0, ChoirLens = 1, TideKnot = 2, StormcageKey = 3, RimeMirror = 4, VeilCompass = 5,
            BrannochsKnuckle = 6, HordeCrown = 7, ReadersEye = 8, HarvestSickle = 9, DeepcoilScale = 10, KeepbreakerSigil = 11;

        /// <summary>Kiln Heart: which heavy blow bursts, how far the fire reaches, its share of the blow, and what it adds to a mark.</summary>
        public const int KilnEvery = 3;
        public const float KilnReach = 4f, KilnShare = 0.4f, KilnPoints = 1f;
        /// <summary>Choir Lens: what the bolt is worth on its way home, and the least and the most it can be.</summary>
        public const float LensShare = 1.5f, LensLeast = 14f, LensMost = 90f;
        /// <summary>Tide Knot: how far it reaches, how far they are pulled, and how close to the spot they stop.</summary>
        public const float KnotReach = 7f, KnotPull = 3f, KnotStop = 1.4f;
        /// <summary>Stormcage Key: how many it leaps to, how far from the one he struck, and what each leap is worth.</summary>
        public const int KeyJumps = 3;
        public const float KeyReach = 8f, KeyShare = 0.5f;
        /// <summary>Rime Mirror: how long the glass holds, what the one inside takes, and the rest between two.</summary>
        public const float MirrorSeconds = 2.5f, MirrorWorth = 1.3f, MirrorRest = 8f;
        /// <summary>Veil Compass: how long the tear stays, how wide it is, what those inside take, and how far hidden things show.</summary>
        public const float TearSeconds = 3f, TearReach = 4f, TearWorth = 1.25f, TearShows = 40f;
        /// <summary>Brannoch's Knuckle: the share of the Bond bar a won Clash brings.</summary>
        public const float KnuckleBond = 0.35f;
        /// <summary>Horde Crown: what each kill adds, the most it can be, and how long a row lasts without another kill.</summary>
        public const float CrownStep = 0.04f, CrownMost = 0.4f, CrownKeeps = 4f;
        /// <summary>Reader's Eye: how much faster the better family breaks a ward.</summary>
        public const float EyeWard = 1.2f;
        /// <summary>Harvest Sickle: crystals more from a node and a wave, and how many falls by a Fusion pay in a minute.</summary>
        public const int SickleMore = 1, SickleAMinute = 6;
        /// <summary>Deepcoil Scale: what is left of the pet's rest, how much sooner he may step in, and the shortest that rest can get.</summary>
        public const float ScaleTag = 0.7f, ScaleStep = 10f, ScaleLeast = 8f;
        /// <summary>Keepbreaker Sigil: energy for an enemy felled by a far move.</summary>
        public const float SigilEnergy = 5f;

        /// <summary>What the six that do not lie in a place ask for: gold medals, tier 3 breaches won, steles read, nodes cut, keeps held.</summary>
        public const int Medals = 6, BreachTier = 3, BreachWins = 1, Steles = 14, Nodes = 40, Keeps = 4;

        private static readonly string[] Lines =
        {
            "Every third heavy blow erupts.",
            "A caught bolt flies back.",
            "A Slip drags them in.",
            "The blow after a swap leaps on.",
            "A parried foe freezes.",
            "A Fusion tears the Veil.",
            "A won Clash feeds the Bond.",
            "Kills in a row make you stronger.",
            "You always see what they fear.",
            "Crystals come easier.",
            "Your partner is never far.",
            "The far move never fails."
        };

        private static readonly string[] Whats =
        {
            "Every 3rd heavy blow bursts into fire that reaches 4 metres around the one it hit, for 40 percent of the blow, and begins an Ember mark.",
            "Catch a bolt and it flies back to the one who sent it, half again as strong.",
            "Slip past an attack and every foe within 7 metres is pulled 3 metres toward the spot where you stood.",
            "Swap hands, and your next blow leaps on to 3 more foes within 8 metres, for 50 percent of the blow.",
            "Parry a foe and glass closes around it for 2.5 seconds. Until it breaks the foe takes 30 percent more. It rests 8 seconds.",
            "A Fusion of two crystals opens a tear for 3 seconds. Foes within 4 metres of it take 25 percent more, and hidden things within 40 metres show on your map.",
            "Win a Clash and 35 percent of the Bond bar is yours at once.",
            "Each kill makes your blows 4 percent stronger, up to 40. The row ends 4 seconds after a kill, or when a blow reaches you.",
            "The sign of the crystal a foe fears stands over it near and far, and that crystal breaks wards 20 percent faster.",
            "Crystal nodes and breach waves give 1 more. A foe that falls to a Fusion drops 1 crystal of the kind that set it off, 6 times a minute.",
            "The tag move of your pet is ready 30 percent sooner, and stepping into your partner rests 10 seconds less.",
            "Without energy the far move keeps its full strength, and a foe that falls to it gives 5 energy back."
        };

        public static bool Valid(int id) { return ArtifactTable.Valid(id); }

        private static int At(int id) { return Mathf.Clamp(id, 0, Count - 1); }

        public static string Name(int id) { return ArtifactTable.Names[At(id)]; }

        /// <summary>The one short line he reads.</summary>
        public static string Line(int id) { return Lines[At(id)]; }

        /// <summary>The whole rule with its numbers, for the page.</summary>
        public static string What(int id) { return Whats[At(id)]; }

        /// <summary>Where it is said to lie, never exactly: the same words that are cut into its plinth.</summary>
        public static string Hint(int id) { return ArtifactTable.Lies[At(id)]; }

        public static WarFamily Family(int id) { return (WarFamily)ArtifactTable.Rows[At(id)].Family; }

        // ================================================================== what he owns (one bit for each)

        public static bool Owns(int bits, int id) { return Valid(id) && (bits >> id & 1) == 1; }

        public static int With(int bits, int id) { return Valid(id) ? (bits | 1 << id) & All : bits & All; }

        public static int CountOf(int bits)
        {
            int n = 0;
            for (int i = 0; i < Count; i++) if (Owns(bits, i)) n++;
            return n;
        }

        /// <summary>How many of its kind this one asks for, 0 for one that lies in a place.</summary>
        public static int Needs(int id)
        {
            switch (id)
            {
                case BrannochsKnuckle: return Medals;
                case HordeCrown: return BreachWins;
                case ReadersEye: return Steles;
                case HarvestSickle: return Nodes;
                case KeepbreakerSigil: return Keeps;
                default: return 0;
            }
        }

        /// <summary>The ones he has earned with these deeds, one bit for each.</summary>
        public static int Earned(int medals, int breaches, int steles, int nodes, int keeps)
        {
            int bits = 0;
            if (medals >= Medals) bits |= 1 << BrannochsKnuckle;
            if (breaches >= BreachWins) bits |= 1 << HordeCrown;
            if (steles >= Steles) bits |= 1 << ReadersEye;
            if (nodes >= Nodes) bits |= 1 << HarvestSickle;
            if (keeps >= Keeps) bits |= 1 << KeepbreakerSigil;
            return bits;
        }

        // ================================================================== the sums behind the effects

        /// <summary>The blows Kiln Heart counts: a heavy one, a charged one and the one that throws them up.</summary>
        public static bool Heavy(GauntletHit hit) { return hit == GauntletHit.Heavy || hit == GauntletHit.Charged || hit == GauntletHit.Launcher; }

        /// <summary>What a caught bolt is worth on its way home.</summary>
        public static float Returned(float amount) { return float.IsNaN(amount) ? LensLeast : Mathf.Clamp(amount * LensShare, LensLeast, LensMost); }

        /// <summary>The way a foe is pulled toward a spot: flat, never past the point where it would stand on it.</summary>
        public static Vector3 Pull(Vector3 from, Vector3 spot)
        {
            Vector3 way = spot - from;
            way.y = 0f;
            float far = way.magnitude;
            if (far > KnotReach || far <= KnotStop + 0.05f) return Vector3.zero;
            return way / far * Mathf.Min(KnotPull, far - KnotStop);
        }

        /// <summary>The kills in a row after one more, when the last was this long ago.</summary>
        public static int Row(int now, float sinceLast)
        {
            int most = Mathf.RoundToInt(CrownMost / CrownStep);
            return sinceLast <= CrownKeeps ? Mathf.Clamp(now + 1, 1, most) : 1;
        }

        /// <summary>How much stronger his blows are after this many kills in a row.</summary>
        public static float Crown(int row) { return 1f + Mathf.Clamp(row * CrownStep, 0f, CrownMost); }

        /// <summary>How long stepping into the partner rests with the Deepcoil Scale. A rest that is short already stays as it is.</summary>
        public static float StepRest(float rest, float sooner) { return Mathf.Max(Mathf.Min(rest, ScaleLeast), rest - Mathf.Max(0f, sooner)); }

        /// <summary>
        /// True when something that may happen only so often within a minute may happen now; then it is noted. The list holds the
        /// times of the last ones, as many as may happen, and starts with times far in the past.
        /// </summary>
        public static bool MayPay(float[] last, float now)
        {
            int oldest = 0;
            for (int i = 1; i < last.Length; i++) if (last[i] < last[oldest]) oldest = i;
            if (now - last[oldest] < 60f) return false;
            last[oldest] = now;
            return true;
        }
    }
}
