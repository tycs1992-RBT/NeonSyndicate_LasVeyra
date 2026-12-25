using System;

namespace NeonSyndicate
{
    /// <summary>
    /// The numbers of the six guardians of the hidden places: who they are, how long a duel lasts, when the great attack
    /// comes, how long its sign shows, which answer is the best one and how long he stands open after it, and the
    /// families the Well Warden turns to. Plain arithmetic, tested offline by GuardianTests.
    /// </summary>
    public static class GuardianRules
    {
        /// <summary>How many guardians there are: one for each hidden place.</summary>
        public const int Count = 6;
        /// <summary>How tall he stands against an ordinary person, and the tallest the people rig allows by itself.</summary>
        public const float Tall = 1.3f, RigTall = 1.2f;
        /// <summary>The whole body is scaled by this on top of the rig.</summary>
        public const float BodyScale = Tall / RigTall;

        /// <summary>The health of an ordinary captain before his rank counts, as the crews have it.</summary>
        public const float CaptainBase = 110f;
        /// <summary>Health he loses at these shares brings the great attack: once at each.</summary>
        public const float FirstShare = 0.66f, SecondShare = 0.33f;
        /// <summary>The shortest and the longest sign of a great attack, in seconds.</summary>
        public const float SignMin = 0.7f, SignMax = 0.9f;
        /// <summary>No opening after the right answer is shorter than this.</summary>
        public const float OpenMin = 1.5f;
        /// <summary>The waits between the strikes of a pattern are shortened to this share: the hall is small.</summary>
        public const float DelayScale = 0.6f;
        /// <summary>No lane of a pattern is longer than this (the halls are 14 to 16 metres wide).</summary>
        public const float LaneMost = 16f;
        /// <summary>After one strike of a great attack touched the hero, no other does for this long.</summary>
        public const float HitGap = 0.7f;
        /// <summary>The entrance: the seal bursts, then he lifts his weapon and his name is called. The hero keeps control all the time.</summary>
        public const float SealBreaks = 0.6f, EntranceLasts = 2.6f;
        /// <summary>The fall: the crystal goes out from the hands inward, he kneels, he breaks, the light travels.</summary>
        public const float FallDims = 0.9f, FallKneels = 0.8f, FallLight = 1.5f;
        /// <summary>The player being away from the hall, or dead, for this long puts him back.</summary>
        public const float AwayResets = 2.5f;

        private static readonly string[] Names = { "Slag Warden", "Bell Warden", "Drowned Warden", "Cage Warden", "Rime Warden", "Well Warden" };
        private static readonly string[] Files = { "kiln", "choir", "tide", "cage", "rime", "well" };
        private static readonly string[] Greats = { "Kiln Walk", "Choir Fan", "Undertow", "Cage Cross", "Rime Rain", "Well Fan" };
        private static readonly WarFamily[] Families = { WarFamily.Ember, WarFamily.Glass, WarFamily.Void, WarFamily.Storm, WarFamily.Ember, WarFamily.Ember };
        private static readonly BossMove[] Moves = { BossMove.Walk, BossMove.Fan, BossMove.CloseFar, BossMove.Cross, BossMove.Rain, BossMove.WideFan };
        private static readonly BattleAnswer[] Answers = { BattleAnswer.Slip, BattleAnswer.Catch, BattleAnswer.Guard, BattleAnswer.Parry, BattleAnswer.Slip, BattleAnswer.None };
        private static readonly CrewKind[] Kinds = { CrewKind.Striker, CrewKind.Caster, CrewKind.Striker, CrewKind.Caster, CrewKind.Striker, CrewKind.Caster };
        /// <summary>The top of his crown above the ground, in metres: the sign of an answer stands above it.</summary>
        private static readonly float[] Tops = { 3.35f, 3.45f, 2.9f, 3.8f, 3.2f, 2.85f };
        private static readonly WarFamily[] Wheel = { WarFamily.Ember, WarFamily.Glass, WarFamily.Storm, WarFamily.Void };

        /// <summary>A place number brought into the six.</summary>
        public static int Place(int place) { return place < 0 ? 0 : place >= Count ? Count - 1 : place; }

        /// <summary>His name on the screen.</summary>
        public static string Name(int place) { return Names[Place(place)]; }

        /// <summary>The word in the names of his parts: guard_(word)_crown, _torso, _arm.</summary>
        public static string File(int place) { return Files[Place(place)]; }

        /// <summary>The name of his great attack.</summary>
        public static string GreatName(int place) { return Greats[Place(place)]; }

        /// <summary>The crystal family he begins with.</summary>
        public static WarFamily Family(int place) { return Families[Place(place)]; }

        /// <summary>What kind of captain he is between his great attacks.</summary>
        public static CrewKind Kind(int place) { return Kinds[Place(place)]; }

        /// <summary>The pattern of his great attack on the ground.</summary>
        public static BossMove Move(int place) { return Moves[Place(place)]; }

        /// <summary>How high the top of his crown stands.</summary>
        public static float Top(int place) { return Tops[Place(place)]; }

        /// <summary>
        /// The clothes under the dress in near black iron tones (palette row 5, armour): no coloured trousers, no white
        /// shoes, no cloth cap (a helmet stays, in iron). Everything else of the look stays.
        /// </summary>
        public static Appearance Iron(Appearance a)
        {
            a.ShirtRow = 5; a.Shirt = 5;
            a.PantsRow = 5; a.Pants = 13;
            a.ShoesRow = 5; a.Shoes = 15;
            a.Jacket = true; a.JacketRow = 5; a.JacketColor = 2;
            a.LongSleeves = true;
            if (a.Headwear == Headwear.Cap || a.Headwear == Headwear.Bandana || a.Headwear == Headwear.Beanie) a.Headwear = Headwear.None;
            a.HatRow = 5; a.Hat = 13;
            return a;
        }

        /// <summary>The crew whose clothes he wears under the dress, by family.</summary>
        public static int Crew(WarFamily f)
        {
            switch (f)
            {
                case WarFamily.Ember: return 0;
                case WarFamily.Storm: return 4;
                case WarFamily.Void: return 2;
                default: return 5;
            }
        }

        // ------------------------------------------------------------------ how long the duel lasts

        /// <summary>The seconds a duel should last on a level of difficulty: about 80 on Story, 100 on Balanced, 115 above.</summary>
        public static float Seconds(DifficultyLevel d)
        {
            return d == DifficultyLevel.Story ? 80f : d == DifficultyLevel.Balanced ? 100f : 115f;
        }

        /// <summary>
        /// What the hero takes off a captain in a second, wards and waiting included. The crews set a captain to seven and
        /// a half times his base health "for a minute": 110 x 7.5 / 60 = 13.75 a second.
        /// </summary>
        public static float HeroPace { get { return CaptainBase * PaceScale / 60f; } }

        /// <summary>The captain the pace was taken from. Its own number: tougher captains must not make the wardens tougher too.</summary>
        private const float PaceScale = 7.5f;

        /// <summary>His health: the hero's pace times the 80 seconds of Story (1100, a captain and a third).</summary>
        public static float Health { get { return (float)Math.Round(HeroPace * Seconds(DifficultyLevel.Story)); } }

        /// <summary>The share of every hit he really takes: 1 on Story, less above, so the same health lasts 100 and 115 seconds.</summary>
        public static float Taken(DifficultyLevel d) { return Seconds(DifficultyLevel.Story) / Seconds(d); }

        /// <summary>The seconds the duel takes at the hero's pace on a level of difficulty.</summary>
        public static float Lasts(DifficultyLevel d) { return Health / (HeroPace * Taken(d)); }

        // ------------------------------------------------------------------ the great attack

        /// <summary>How many great attacks are due at a share of health (0, 1 or 2).</summary>
        public static int Due(float share) { return share <= SecondShare ? 2 : share <= FirstShare ? 1 : 0; }

        /// <summary>True when one more great attack has to come: each threshold fires once, however the health jumps.</summary>
        public static bool Fires(float share, int fired) { return fired < 2 && Due(share) > fired; }

        /// <summary>The seconds the sign of a great attack shows: 0.8 at the usual wind-up, never under 0.7 or over 0.9.</summary>
        public static float Sign(float windup)
        {
            float s = 0.8f * (windup <= 0f ? 1f : windup);
            return s < SignMin ? SignMin : s > SignMax ? SignMax : s;
        }

        /// <summary>The best answer to the great attack of a place. The Well Warden asks what his family of the moment asks.</summary>
        public static BattleAnswer Best(int place, WarFamily now)
        {
            BattleAnswer a = Answers[Place(place)];
            if (a != BattleAnswer.None) return a;
            switch (now)
            {
                case WarFamily.Ember: return BattleAnswer.Slip;
                case WarFamily.Glass: return BattleAnswer.Catch;
                case WarFamily.Void: return BattleAnswer.Guard;
                default: return BattleAnswer.Parry;
            }
        }

        /// <summary>The seconds he stands open after the right answer.</summary>
        public static float Opening(BattleAnswer a)
        {
            switch (a)
            {
                case BattleAnswer.Clash: return 2.4f;
                case BattleAnswer.Catch: return 2f;
                case BattleAnswer.Parry: return 1.8f;
                case BattleAnswer.Slip: return 1.8f;
                default: return 1.6f;
            }
        }

        /// <summary>The share of the hero's health one strike of a great attack takes after the level's own easing: 0.22, 0.28, 0.36.</summary>
        public static float HitShare(DifficultyLevel d)
        {
            return d == DifficultyLevel.Story ? 0.22f : d == DifficultyLevel.Balanced ? 0.28f : 0.36f;
        }

        /// <summary>
        /// The damage one strike is sent with. taken is the level's factor on what the hero takes (it is divided out, so the
        /// share above is what arrives); weight is the strike's own share in its pattern, held between 0.6 and 1.1.
        /// </summary>
        public static float Hit(float heroHealth, DifficultyLevel d, float taken, float weight)
        {
            float w = weight < 0.6f ? 0.6f : weight > 1.1f ? 1.1f : weight;
            return Math.Max(1f, heroHealth) * HitShare(d) * w / Math.Max(0.05f, taken);
        }

        // ------------------------------------------------------------------ the Well Warden's families

        /// <summary>The family that beats another on the wheel.</summary>
        public static WarFamily Beater(WarFamily f)
        {
            for (int i = 0; i < Wheel.Length; i++)
                if (GauntletRules.Beats(Wheel[i]) == f) return Wheel[i];
            return f;
        }

        /// <summary>The family the Well Warden begins with: it turns with the seed.</summary>
        public static WarFamily WellFirst(int seed) { return Wheel[(seed & 0x7fffffff) % Wheel.Length]; }

        /// <summary>
        /// The family the Well Warden turns to: the one that beats the family the hero struck him with last, unless he wore
        /// it already in this duel (used holds one bit for each family he wore); then the next on the wheel he has not worn.
        /// </summary>
        public static WarFamily WellNext(WarFamily now, int used, WarFamily hero)
        {
            used |= 1 << (int)now;
            WarFamily want = Beater(hero);
            if ((used & (1 << (int)want)) == 0) return want;
            int at = Array.IndexOf(Wheel, now);
            for (int i = 1; i <= Wheel.Length; i++)
            {
                WarFamily f = Wheel[(at + i) % Wheel.Length];
                if ((used & (1 << (int)f)) == 0) return f;
            }
            return now;
        }
    }
}
