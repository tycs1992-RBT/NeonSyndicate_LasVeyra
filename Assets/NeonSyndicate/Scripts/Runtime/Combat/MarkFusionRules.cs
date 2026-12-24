using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>What a gun burst becomes when the gun's element meets the mark a power left.</summary>
    public enum MarkFusionKind
    {
        /// <summary>No fusion: a gun without an element (or no mark) fires the plain Resonance Burst.</summary>
        None = 0,
        /// <summary>Ember and Storm: burning lightning that jumps to three more enemies.</summary>
        PlasmaArc = 1,
        /// <summary>Ember and Glass: every armor plate breaks off and glowing splinters fly.</summary>
        Shatterburst = 2,
        /// <summary>Ember and Void: burning enemies are pulled to one spot, then a fire burst.</summary>
        CinderVortex = 3,
        /// <summary>Storm and Void: up to five enemies are pulled into line and a bolt runs down the line.</summary>
        Railpull = 4,
        /// <summary>Storm and Glass: a chain of frost freezes four enemies.</summary>
        FlashFreeze = 5,
        /// <summary>Void and Glass: the enemy floats in a crystal until a gun shot shatters it.</summary>
        CrystalPrison = 6,
        /// <summary>The same element twice: the plain burst, a quarter bigger.</summary>
        Overtone = 7
    }

    /// <summary>The numbers of one fusion. Shares are parts of the burst hit that set the fusion off.</summary>
    public struct MarkFusionNumbers
    {
        /// <summary>Extra damage to the marked enemy, on top of the burst itself.</summary>
        public float Main;
        /// <summary>Damage to each other enemy it reaches.</summary>
        public float Others;
        /// <summary>How far it reaches, in metres.</summary>
        public float Reach;
        /// <summary>How many other enemies it can reach (the marked one is not counted).</summary>
        public int Targets;
        /// <summary>How long the pull, the freeze or the prison lasts, in seconds.</summary>
        public float Seconds;
    }

    /// <summary>
    /// The six Fusions and Overtone in one engine-free place (tested offline): which two crystal families make which
    /// fusion, their names, colours, texts and every number. The order never matters: an Ember mark shot with a Storm gun
    /// and a Storm mark shot with an Ember gun are the same Plasma Arc. Bosses only ever take damage from a fusion.
    /// </summary>
    public static class MarkFusionRules
    {
        /// <summary>The crown of light of a fusion at size 1: where its empty middle ends and where it is brightest.</summary>
        public const float CrownHole = 0.27f, CrownRidge = 0.35f;
        /// <summary>The brightest a line or a ring of a fusion may be: twice a white wall. More burns out to white.</summary>
        public const float LineLight = 2f;
        /// <summary>The share of their old strength the lamps of a fusion keep: three of them at one spot bleached both fighters.</summary>
        public const float LampShare = 0.5f;

        /// <summary>How far ray i of the crown reaches: long and short in turn, never past the half metre of a quad.</summary>
        public static float CrownRadius(int i)
        {
            return (i & 1) == 0 ? 0.5f : (i & 2) == 0 ? 0.40f : 0.43f;
        }

        /// <summary>
        /// The colour a crown is laid over the picture with: the hue kept, brought to full saturation, at most 1.6 times a
        /// white wall, and never more than half covering, so the fighters behind it stay visible.
        /// </summary>
        public static Color CrownColor(Color c)
        {
            float max = Mathf.Max(c.r, Mathf.Max(c.g, c.b)), min = Mathf.Min(c.r, Mathf.Min(c.g, c.b));
            if (max <= 0.0001f) return new Color(0f, 0f, 0f, 0f);
            float r = c.r / max, g = c.g / max, b = c.b / max, low = min / max;
            if (low > 0.12f && low < 0.999f)
            {
                float s = (1f - 0.12f) / (1f - low);
                r = 0.12f + (r - low) * s; g = 0.12f + (g - low) * s; b = 0.12f + (b - low) * s;
            }
            return new Color(r * 1.6f, g * 1.6f, b * 1.6f, Mathf.Min(0.5f, c.a * 0.6f));
        }

        /// <summary>How much a real lamp is turned down when the eye of the picture opens (1 by day, 3.5 at full night).</summary>
        public static float NightLamp(float eye)
        {
            return Mathf.Pow(Mathf.Max(1f, eye), -0.75f);
        }

        /// <summary>The four crystal families: Ember, Storm, Void, Glass.</summary>
        public const int Families = 4;
        /// <summary>Different pairs of families: six fusions and four overtones.</summary>
        public const int Recipes = 10;
        /// <summary>At most this many fusions are alive at once; the one nearest its end makes room for a new one.</summary>
        public const int MaxLive = 4;
        /// <summary>Overtone: this much more damage and reach than the plain burst.</summary>
        public const float OvertoneBonus = 1.25f;
        /// <summary>Critical hits and headshots on a frozen enemy do this much more.</summary>
        public const float FrozenCrit = 1.5f;
        /// <summary>A weak gun still makes a fusion worth firing: shares never count from less than this.</summary>
        public const float MinBase = 24f;
        /// <summary>A charged gun on a weak spot never makes a fusion that ends the fight: shares never count from more.</summary>
        public const float MaxBase = ResonanceRules.SplashCap;
        /// <summary>Bosses and great beasts take this part of a fusion's extra damage, and nothing else.</summary>
        public const float BossShare = 0.6f;
        /// <summary>Elites and champions shake off a pull, a freeze or a prison sooner.</summary>
        public const float EliteControl = 0.6f;
        /// <summary>The name on the HUD pops in and is gone again after this many seconds.</summary>
        public const float CalloutSeconds = 1.2f;
        /// <summary>Frozen enemies stand still like statues for this long; the brittle time (Seconds) goes on longer.</summary>
        public const float StatueSeconds = 1.6f;

        // Rows are the mark, columns the gun, both in the order Ember, Storm, Void, Glass.
        private static readonly MarkFusionKind[,] Table =
        {
            { MarkFusionKind.Overtone, MarkFusionKind.PlasmaArc, MarkFusionKind.CinderVortex, MarkFusionKind.Shatterburst },
            { MarkFusionKind.PlasmaArc, MarkFusionKind.Overtone, MarkFusionKind.Railpull, MarkFusionKind.FlashFreeze },
            { MarkFusionKind.CinderVortex, MarkFusionKind.Railpull, MarkFusionKind.Overtone, MarkFusionKind.CrystalPrison },
            { MarkFusionKind.Shatterburst, MarkFusionKind.FlashFreeze, MarkFusionKind.CrystalPrison, MarkFusionKind.Overtone }
        };

        // ------------------------------------------------------------------ which fusion

        /// <summary>The fusion of two families (the same one twice is Overtone).</summary>
        public static MarkFusionKind Of(WarFamily mark, WarFamily gun)
        {
            int a = (int)mark, b = (int)gun;
            return a < 0 || b < 0 || a >= Families || b >= Families ? MarkFusionKind.None : Table[a, b];
        }

        /// <summary>The fusion a gun of this element makes on this mark. No mark or no element: None.</summary>
        public static MarkFusionKind Of(ResonanceState mark, Element gun)
        {
            WarFamily a, b;
            return FamilyOf(mark, out a) && FamilyOf(gun, out b) ? Of(a, b) : MarkFusionKind.None;
        }

        /// <summary>The family behind a mark. False when there is no mark.</summary>
        public static bool FamilyOf(ResonanceState mark, out WarFamily family)
        {
            int i = (int)mark - 1;
            family = i >= 0 && i < Families ? (WarFamily)i : WarFamily.Ember;
            return i >= 0 && i < Families;
        }

        /// <summary>The family of a gun's element (Volt is Storm, Frost is Glass). False for a gun without an element.</summary>
        public static bool FamilyOf(Element gun, out WarFamily family)
        {
            switch (gun)
            {
                case Element.Ember: family = WarFamily.Ember; return true;
                case Element.Volt: family = WarFamily.Storm; return true;
                case Element.Void: family = WarFamily.Void; return true;
                case Element.Frost: family = WarFamily.Glass; return true;
                default: family = WarFamily.Ember; return false;
            }
        }

        /// <summary>The mark a power of this family leaves.</summary>
        public static ResonanceState MarkOf(WarFamily family) { return (ResonanceState)((int)family + 1); }

        /// <summary>The gun element of this family.</summary>
        public static Element ElementOf(WarFamily family)
        {
            switch (family)
            {
                case WarFamily.Ember: return Element.Ember;
                case WarFamily.Storm: return Element.Volt;
                case WarFamily.Void: return Element.Void;
                default: return Element.Frost;
            }
        }

        /// <summary>The two families a fusion is made of (Overtone and None have no pair).</summary>
        public static bool Parents(MarkFusionKind kind, out WarFamily a, out WarFamily b)
        {
            for (int i = 0; i < Families; i++)
                for (int j = i + 1; j < Families; j++)
                    if (Table[i, j] == kind)
                    {
                        a = (WarFamily)i;
                        b = (WarFamily)j;
                        return true;
                    }
            a = b = WarFamily.Ember;
            return false;
        }

        // ------------------------------------------------------------------ numbers

        /// <summary>Every number of one fusion.</summary>
        public static MarkFusionNumbers Numbers(MarkFusionKind kind)
        {
            switch (kind)
            {
                case MarkFusionKind.PlasmaArc: return new MarkFusionNumbers { Main = 0.25f, Others = 0.60f, Reach = 11f, Targets = 3 };
                case MarkFusionKind.Shatterburst: return new MarkFusionNumbers { Main = 0.60f, Others = 0.45f, Reach = 5.5f, Targets = 6 };
                case MarkFusionKind.CinderVortex: return new MarkFusionNumbers { Main = 0.55f, Others = 0.55f, Reach = 8f, Targets = 8, Seconds = 1.5f };
                case MarkFusionKind.Railpull: return new MarkFusionNumbers { Main = 0.65f, Others = 0.65f, Reach = 7f, Targets = 4, Seconds = 0.5f };
                case MarkFusionKind.FlashFreeze: return new MarkFusionNumbers { Main = 0.25f, Others = 0.35f, Reach = 9f, Targets = 3, Seconds = 4f };
                case MarkFusionKind.CrystalPrison: return new MarkFusionNumbers { Main = 2.0f, Others = 0.55f, Reach = 5.5f, Targets = 6, Seconds = 4f };
                default: return new MarkFusionNumbers();
            }
        }

        /// <summary>Damage from a share of the burst hit. A boss never takes more than one whole share, and only part of that.</summary>
        public static float Damage(float burstHit, float share, bool boss)
        {
            float b = burstHit > MinBase ? Mathf.Min(burstHit, MaxBase) : MinBase;
            float s = Mathf.Max(0f, share);
            return b * (boss ? Mathf.Min(1f, s) * BossShare : s);
        }

        /// <summary>How long a fusion may hold an enemy: never a boss, shorter for an elite.</summary>
        public static float ControlSeconds(MarkFusionKind kind, bool boss, bool elite)
        {
            return boss ? 0f : Numbers(kind).Seconds * (elite ? EliteControl : 1f);
        }

        /// <summary>The factor Overtone puts on the burst hit and its reach: 1.25 when mark and gun are one family, else 1.</summary>
        public static float OvertoneFactor(ResonanceState mark, Element gun)
        {
            return Of(mark, gun) == MarkFusionKind.Overtone ? OvertoneBonus : 1f;
        }

        /// <summary>The factor on a hit against a frozen enemy: only critical hits and headshots get more.</summary>
        public static float FrozenFactor(bool frozen, bool crit, bool headshot)
        {
            return frozen && (crit || headshot) ? FrozenCrit : 1f;
        }

        // ------------------------------------------------------------------ the first gun with an element

        /// <summary>
        /// True when the gun a new player is about to find should carry an element: they own none yet, this one rolled none,
        /// and it is an ordinary gun (named guns and signature weapons keep exactly what they are).
        /// </summary>
        public static bool NeedsElement(bool ownsOne, Element rolled, bool special)
        {
            return !ownsOne && rolled == Element.None && !special;
        }

        /// <summary>
        /// The element of that first gun. marks holds one bit per family the player's powers can already mark with; the gun
        /// gets another family when it can, so the very first try is a real Fusion and not an Overtone.
        /// </summary>
        public static Element StarterElement(int seed, int marks)
        {
            int free = 0;
            for (int f = 0; f < Families; f++) if ((marks & (1 << f)) == 0) free++;
            if (free == 0)
            {
                marks = 0;
                free = Families;
            }
            int pick = (int)((uint)seed % (uint)free);
            for (int f = 0; f < Families; f++)
            {
                if ((marks & (1 << f)) != 0) continue;
                if (pick-- == 0) return ElementOf((WarFamily)f);
            }
            return Element.Volt;
        }

        // ------------------------------------------------------------------ the list of found fusions

        /// <summary>The place of a pair in the list of found recipes, 0 to 9. The order of the two does not matter.</summary>
        public static int Recipe(WarFamily a, WarFamily b)
        {
            int x = Mathf.Clamp(Mathf.Min((int)a, (int)b), 0, Families - 1), y = Mathf.Clamp(Mathf.Max((int)a, (int)b), 0, Families - 1);
            return x * Families - x * (x - 1) / 2 + y - x;
        }

        /// <summary>True when the pair was found before.</summary>
        public static bool Found(int found, WarFamily a, WarFamily b) { return (found & (1 << Recipe(a, b))) != 0; }

        /// <summary>The list with this pair added.</summary>
        public static int WithFound(int found, WarFamily a, WarFamily b) { return (found | (1 << Recipe(a, b))) & ((1 << Recipes) - 1); }

        /// <summary>How many recipes are found.</summary>
        public static int CountFound(int found)
        {
            int n = 0;
            for (int i = 0; i < Recipes; i++) if ((found & (1 << i)) != 0) n++;
            return n;
        }

        // ------------------------------------------------------------------ words and colours

        /// <summary>The family's name for the player.</summary>
        public static string FamilyName(WarFamily family)
        {
            switch (family)
            {
                case WarFamily.Ember: return "Ember";
                case WarFamily.Storm: return "Storm";
                case WarFamily.Void: return "Void";
                default: return "Glass";
            }
        }

        /// <summary>The style name the look code uses for the family.</summary>
        public static string StyleOf(WarFamily family)
        {
            switch (family)
            {
                case WarFamily.Ember: return "ember";
                case WarFamily.Storm: return "storm";
                case WarFamily.Void: return "void";
                default: return "glass";
            }
        }

        /// <summary>The family's light: orange red, cyan, violet or ice white.</summary>
        public static Color FamilyColor(WarFamily family)
        {
            switch (family)
            {
                case WarFamily.Ember: return new Color(1f, 0.24f, 0.06f);
                case WarFamily.Storm: return new Color(0.22f, 0.92f, 0.90f);
                case WarFamily.Void: return new Color(0.50f, 0.22f, 0.98f);
                default: return new Color(0.72f, 0.90f, 1f);
            }
        }

        /// <summary>The name of a fusion.</summary>
        public static string NameOf(MarkFusionKind kind)
        {
            switch (kind)
            {
                case MarkFusionKind.PlasmaArc: return "Plasma Arc";
                case MarkFusionKind.Shatterburst: return "Shatterburst";
                case MarkFusionKind.CinderVortex: return "Cinder Vortex";
                case MarkFusionKind.Railpull: return "Railpull";
                case MarkFusionKind.FlashFreeze: return "Flash Freeze";
                case MarkFusionKind.CrystalPrison: return "Crystal Prison";
                case MarkFusionKind.Overtone: return "Overtone";
                default: return "";
            }
        }

        /// <summary>What it does, in one line.</summary>
        public static string LineOf(MarkFusionKind kind)
        {
            switch (kind)
            {
                case MarkFusionKind.PlasmaArc: return "Burning lightning jumps to three more enemies.";
                case MarkFusionKind.Shatterburst: return "Breaks every armor plate and throws glowing splinters.";
                case MarkFusionKind.CinderVortex: return "Drags burning enemies to one spot, then bursts in fire.";
                case MarkFusionKind.Railpull: return "Pulls up to five enemies into line and sends a bolt through them.";
                case MarkFusionKind.FlashFreeze: return "Freezes four enemies. Critical hits on them hurt more for 4 seconds.";
                case MarkFusionKind.CrystalPrison: return "Locks the enemy in a floating crystal. Hit it once more to shatter it.";
                case MarkFusionKind.Overtone: return "The same element twice: a quarter more damage and reach.";
                default: return "";
            }
        }

        /// <summary>A riddle for one the player has not found yet.</summary>
        public static string HintOf(MarkFusionKind kind)
        {
            switch (kind)
            {
                case MarkFusionKind.PlasmaArc: return "Lightning that burns jumps far.";
                case MarkFusionKind.Shatterburst: return "Hot glass and thick armor do not get along.";
                case MarkFusionKind.CinderVortex: return "Fire falls into a dark place.";
                case MarkFusionKind.Railpull: return "Get them in line, then strike.";
                case MarkFusionKind.FlashFreeze: return "Frost runs along a spark.";
                case MarkFusionKind.CrystalPrison: return "Nothing falls, nothing moves.";
                case MarkFusionKind.Overtone: return "What if both are the same?";
                default: return "";
            }
        }
    }
}
