using System.Text;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// The four stages of a pet (baby, junior, senior, master) and everything that hangs on them as a number: what a stage
    /// needs, what a pet from an old save wakes as, how strong and how wide its moves are, what it can do and how much room
    /// it needs. The one place for these numbers. Engine-free and tested by PetStageRulesTests.
    /// </summary>
    public static class PetStageRules
    {
        public const int Baby = 0, Junior = 1, Senior = 2, Master = 3, Count = 4;

        /// <summary>In a save from before the stages: not known yet, decided once by Wakes.</summary>
        public const int Unknown = -1;

        /// <summary>What the next stage asks for.</summary>
        public const int JuniorPetLevel = 2, SeniorPetLevel = 4, SeniorHeartLevel = 3;

        /// <summary>
        /// A senior that is not Awakened yet can also earn the last stage by its bond: this much trust and this pet level. The
        /// rite then awakens it. (The reward that awakens a pet can be chosen for one pet only, and never for a tamed one.)
        /// </summary>
        public const int MasterTrust = 800, MasterPetLevel = 5;

        /// <summary>Near a master (this many metres) his own blows of its crystal are worth this much more.</summary>
        public const float MasterReach = 12f, MasterWorth = 1.2f, UnleashWorth = 1.4f;

        /// <summary>The spark of a baby: its own small one comes this often, the one he asks for (it leaves its mark) this often.</summary>
        public const float SparkPause = 5.5f, SparkAsked = 6f;

        /// <summary>The rite: how long the cocoon needs from its first thread to the new shape.</summary>
        public const float RiteSeconds = 10f;

        /// <summary>Unleash: how long the sire fights, how much larger it is than the master, and how long the pet rests after it.</summary>
        public const float UnleashSeconds = 10f, UnleashSize = 3f, UnleashRest = 45f, UnleashRestFree = 10f;

        private static readonly string[] Words = { "Baby", "Junior", "Senior", "Master" };

        public static int Limit(int stage) { return Mathf.Clamp(stage, Baby, Master); }

        private static readonly string[][] Titles =
        {
            new[] { "Quartz Hatchling", "Quartz Drakeling", "Quartz Drake", "Crowned Prism Drake" },
            new[] { "Ashshell Pup", "Ashshell Warden", "Kiln Bulwark", "Crowned Kiln Lord" },
            new[] { "Storm Fledgling", "Stormskimmer", "Storm Glider", "Crowned Gale Sovereign" },
            new[] { "Neon Whelp", "Neon Jackal", "Neon Stalker", "Crowned Neon Alpha" },
            new[] { "Violet Wyrmling", "Violet Wyvern", "Violet Skyrender", "Crowned Dusk Wyvern" }
        };

        private static readonly string[] Sires = { "Aurel, the First Prism", "Torrak, the Old Kiln", "Maelis, the First Gale", "Vantor, the Long Howl", "Ysmere, the Violet Dusk" };

        /// <summary>What this pet is called in this stage (a junior keeps the title it always had).</summary>
        public static string Title(string archetype, int stage)
        {
            int i = PetBattleRules.Index(archetype);
            return i >= 0 ? Titles[i][Limit(stage)] : BondIds.Title(archetype);
        }

        /// <summary>The ancient sire whose shape an unleashed master takes.</summary>
        public static string SireName(string archetype) { return Sires[Mathf.Max(0, PetBattleRules.Index(archetype))]; }

        /// <summary>Baby, Junior, Senior or Master.</summary>
        public static string Word(int stage) { return Words[Limit(stage)]; }

        // ------------------------------------------------------------------ growing

        /// <summary>
        /// What a pet from a save without stages wakes as: a junior, or a senior when it was Awakened at level 5. Never a master.
        /// </summary>
        public static int Wakes(int rank, int petLevel)
        {
            return rank >= BondIds.RankAwakened && petLevel >= 5 ? Senior : Junior;
        }

        /// <summary>A stage never goes back.</summary>
        public static int Grown(int now, int to) { return Mathf.Max(Limit(now), Limit(to)); }

        /// <summary>The least levels and the least rank of a pet that grew into this stage.</summary>
        public static int PetLevelOf(int stage) { int s = Limit(stage); return s >= Master ? MasterPetLevel : s == Senior ? SeniorPetLevel : s == Junior ? JuniorPetLevel : 1; }
        public static int HeartLevelOf(int stage) { return Limit(stage) >= Senior ? SeniorHeartLevel : 1; }
        public static int RankOf(int stage, int rank) { return Limit(stage) >= Master ? Mathf.Max(rank, BondIds.RankAwakened) : rank; }

        /// <summary>
        /// The story grows it too: after this many finished missions a pet is ready for its next stage at the latest, whatever its levels
        /// say. So he rides early, and becomes one with it before the middle of the twelve missions. The rite stays.
        /// </summary>
        public const int JuniorStory = 1, SeniorStory = 3, MasterStory = 5;

        /// <summary>The finished missions that make a pet ready to leave this stage.</summary>
        public static int StoryFrom(int stage) { int s = Limit(stage); return s == Baby ? JuniorStory : s == Junior ? SeniorStory : MasterStory; }

        /// <summary>True when the story alone has made it ready.</summary>
        public static bool ReadyByStory(int stage, int missions) { return Limit(stage) < Master && missions >= StoryFrom(stage); }

        /// <summary>True when the pet has done enough for its next stage (the rite is still to come).</summary>
        public static bool Ready(int stage, int petLevel, int heartLevel, int rank, int trust = 0, int missions = 0)
        {
            if (ReadyByStory(stage, missions)) return true;
            switch (Limit(stage))
            {
                case Baby: return petLevel >= JuniorPetLevel;
                case Junior: return petLevel >= SeniorPetLevel && heartLevel >= SeniorHeartLevel;
                case Senior: return rank >= BondIds.RankAwakened || (trust >= MasterTrust && petLevel >= MasterPetLevel);
                default: return false;
            }
        }

        /// <summary>What is still missing for the next stage, in plain words ("" when only the rite is left, or when it is a master).</summary>
        public static string Missing(int stage, int petLevel, int heartLevel, int rank, int trust = 0, int missions = 0)
        {
            if (ReadyByStory(stage, missions)) return "";
            StringBuilder b = new StringBuilder(64);
            switch (Limit(stage))
            {
                case Baby:
                    if (petLevel < JuniorPetLevel) b.Append("pet level ").Append(JuniorPetLevel).Append(" (now ").Append(petLevel).Append(')');
                    break;
                case Junior:
                    if (petLevel < SeniorPetLevel) b.Append("pet level ").Append(SeniorPetLevel).Append(" (now ").Append(petLevel).Append(')');
                    if (heartLevel < SeniorHeartLevel) b.Append(b.Length > 0 ? ", " : "").Append("heart level ").Append(SeniorHeartLevel).Append(" (now ").Append(heartLevel).Append(')');
                    break;
                case Senior:
                    if (rank >= BondIds.RankAwakened) break;
                    if (petLevel < MasterPetLevel) b.Append("pet level ").Append(MasterPetLevel).Append(" (now ").Append(petLevel).Append(')');
                    if (trust < MasterTrust) b.Append(b.Length > 0 ? ", " : "").Append("trust ").Append(MasterTrust).Append(" (now ").Append(trust).Append(')');
                    break;
            }
            // Below zero there is no story to wait for (Free Roam).
            if (b.Length > 0 && missions >= 0) b.Append(", or ").Append(StoryFrom(stage)).Append(StoryFrom(stage) == 1 ? " story mission (now " : " story missions (now ").Append(missions).Append(')');
            return b.ToString();
        }

        /// <summary>0 to 1: how far it has come on the way to the next stage (1 when the rite can begin).</summary>
        public static float Way(int stage, float petXp01, float heartXp01, float trust01)
        {
            switch (Limit(stage))
            {
                case Baby: return Mathf.Clamp01(petXp01);
                case Junior: return Mathf.Clamp01((Mathf.Clamp01(petXp01) + Mathf.Clamp01(heartXp01)) * 0.5f);
                case Senior: return Mathf.Clamp01(trust01);
                default: return 1f;
            }
        }

        // ------------------------------------------------------------------ what a stage can do

        private static readonly string[] Can =
        {
            "Sits on your shoulder, finds things and throws sparks. Nothing can hurt it.",
            "Fights beside you: its own attacks, the tag move, stepping in, the Bond Form.",
            "Carries you: stand by it and get on. Its Bond Form gives you its arms and its back. Folds into a light indoors.",
            "Becomes one with you, whenever you like: your whole body changes. A crowned great beast that can be unleashed."
        };

        /// <summary>What a pet can do in this stage, in one or two short sentences.</summary>
        public static string Does(int stage) { return Can[Limit(stage)]; }

        /// <summary>What its moves are worth.</summary>
        public static float Power(int stage) { return Pick(stage, 0.45f, 1f, 1.35f, 1.7f); }

        /// <summary>How wide its moves reach.</summary>
        public static float Reach(int stage) { return Pick(stage, 0.6f, 1f, 1.4f, 1.8f); }

        /// <summary>Its own blows also catch whoever stands this near to the one it strikes (0 = only him).</summary>
        public static float Wide(int stage) { return Pick(stage, 0f, 0f, 1.9f, 2.9f); }

        /// <summary>How much further from an enemy it stops its leap: its head reaches further than its feet.</summary>
        public static float Snout(int stage) { return Pick(stage, 0f, 0.35f, 1.2f, 2.3f); }

        /// <summary>How much more health it has.</summary>
        public static float Health(int stage) { return Pick(stage, 1f, 1f, 1.5f, 2.2f); }

        /// <summary>A baby cannot be hurt.</summary>
        public static bool CanBeHurt(int stage) { return Limit(stage) > Baby; }

        /// <summary>From junior on it is a full partner: own attacks, tag move, stepping in, striking together and the Bond Form.</summary>
        public static bool Partner(int stage) { return Limit(stage) >= Junior; }

        /// <summary>From senior on it is too big for doors and narrow lanes and folds into a light at his shoulder.</summary>
        public static bool Folds(int stage) { return Limit(stage) >= Senior; }

        /// <summary>Big enough to carry him.</summary>
        public static bool Carries(int stage) { return Limit(stage) >= Senior; }

        /// <summary>A master with a full Bond bar can be unleashed.</summary>
        public static bool CanUnleash(int stage, float bond01) { return Limit(stage) >= Master && PetHeartRules.Full(bond01); }

        /// <summary>His own blow in the crystal of a master that stands near.</summary>
        public static float NearMaster(int stage, bool sameCrystal, float metres)
        {
            return Limit(stage) >= Master && sameCrystal && metres <= MasterReach ? MasterWorth : 1f;
        }

        // ------------------------------------------------------------------ a baby on the ground

        /// <summary>The radius of the ring of light on the ground under a pet that fights.</summary>
        public static float Ring(int stage) { return Pick(stage, 0.5f, 1.1f, 1.8f, 2.7f); }

        /// <summary>Where a baby plays while he stands: this far before him and this far aside, so that the camera behind him sees it.</summary>
        public const float BabyAhead = 2.0f, BabyAside = 1.2f;
        /// <summary>On the ground it is drawn this much larger than on his shoulder, or it is a dot beside his boots.</summary>
        public const float BabyOnGround = 1.35f;
        /// <summary>When he walks faster than this for this long it jumps on his shoulder, where it is always in the picture.</summary>
        public const float BabyPace = 1.2f, BabyWalk = 0.3f;
        /// <summary>On the ground it keeps its spot this loosely.</summary>
        public const float BabyLoose = 0.9f;

        /// <summary>The spot of a baby on the ground. side is the side it likes: right from 0 on, left below.</summary>
        public static Vector3 BabySpot(Vector3 feet, Vector3 forward, int side)
        {
            Vector3 f = new Vector3(forward.x, 0f, forward.z);
            f = f.sqrMagnitude > 1e-6f ? f.normalized : Vector3.forward;
            return feet + f * BabyAhead + new Vector3(f.z, 0f, -f.x) * (side >= 0 ? BabyAside : -BabyAside);
        }

        // ------------------------------------------------------------------ room

        /// <summary>How tall each pet stands in each stage, in metres (measured on the bodies of PetStageLooks).</summary>
        private static readonly float[][] Tall =
        {
            new[] { 0.33f, 1.03f, 2.18f, 3.79f }, new[] { 0.33f, 0.94f, 1.54f, 2.43f }, new[] { 0.30f, 1.00f, 2.01f, 3.43f },
            new[] { 0.35f, 1.00f, 1.89f, 3.05f }, new[] { 0.31f, 1.06f, 2.19f, 3.84f }
        };

        /// <summary>The height of this pet in this stage.</summary>
        public static float BodyHeight(string archetype, int stage) { return Tall[Mathf.Max(0, PetBattleRules.Index(archetype))][Limit(stage)]; }

        /// <summary>
        /// The real size of each body with crown, tail and wings, in metres: height, snout before its middle, tail behind it, half
        /// the width (measured on the bodies in Resources/Look/Beasts).
        /// </summary>
        private static readonly PetSize[][] Sizes =
        {
            new[] { new PetSize(0.40f, 0.33f, 0.30f, 0.28f), new PetSize(1.18f, 1.14f, 1.52f, 1.47f), new PetSize(2.53f, 2.60f, 3.17f, 3.51f), new PetSize(4.98f, 4.71f, 6.18f, 6.35f) },
            new[] { new PetSize(0.40f, 0.42f, 0.33f, 0.20f), new PetSize(1.31f, 1.60f, 1.43f, 0.65f), new PetSize(2.47f, 2.88f, 2.38f, 1.24f), new PetSize(4.29f, 4.86f, 4.08f, 2.22f) },
            new[] { new PetSize(0.37f, 0.31f, 0.58f, 0.32f), new PetSize(1.13f, 1.07f, 2.04f, 1.73f), new PetSize(2.41f, 2.19f, 4.09f, 3.88f), new PetSize(4.27f, 3.76f, 7.34f, 6.98f) },
            new[] { new PetSize(0.38f, 0.31f, 0.15f, 0.08f), new PetSize(1.06f, 0.98f, 0.79f, 0.22f), new PetSize(2.09f, 2.08f, 1.53f, 0.51f), new PetSize(3.75f, 3.58f, 2.55f, 1.27f) },
            new[] { new PetSize(0.30f, 0.32f, 0.40f, 0.28f), new PetSize(1.13f, 1.14f, 1.73f, 1.57f), new PetSize(2.60f, 2.51f, 3.51f, 3.75f), new PetSize(5.12f, 4.57f, 6.46f, 7.22f) }
        };

        /// <summary>The real size of this pet in this stage.</summary>
        public static PetSize Size(string archetype, int stage) { return Sizes[Mathf.Max(0, PetBattleRules.Index(archetype))][Limit(stage)]; }

        /// <summary>The radius of its trunk (wings left out).</summary>
        public static float BodyRadius(int stage) { return Pick(stage, 0.16f, 0.45f, 0.85f, 1.35f); }

        /// <summary>How high a flying pet keeps its belly over the ground beside him.</summary>
        public static float Hover(int stage) { return Pick(stage, 1.05f, 1.25f, 1.0f, 0.9f); }

        /// <summary>Half the width it needs beside him with its wings folded, in metres.</summary>
        public static float HalfWidth(int stage) { return Pick(stage, 0.15f, 0.45f, 0.95f, 1.6f); }

        /// <summary>The height it needs over its feet.</summary>
        public static float Height(int stage) { return Pick(stage, 0.35f, 1.05f, 2.2f, 3.4f); }

        /// <summary>How far it stands from him.</summary>
        public static float Beside(int stage) { return Pick(stage, 1.1f, 2.1f, 3.1f, 5.4f); }

        /// <summary>It unfolds after there was room for this long, and folds after there was none for this long.</summary>
        public const float UnfoldAfter = 0.9f, FoldAfter = 0.35f;

        private static float Pick(int stage, float baby, float junior, float senior, float master)
        {
            switch (Limit(stage))
            {
                case Baby: return baby;
                case Junior: return junior;
                case Senior: return senior;
                default: return master;
            }
        }
    }

    /// <summary>How large a body is, in metres, with crown, tail and wings.</summary>
    public struct PetSize
    {
        /// <summary>The height, how far the snout stands before the middle, how far the tail reaches behind it, half the width.</summary>
        public float High, Front, Back, Side;

        public PetSize(float high, float front, float back, float side)
        {
            High = high;
            Front = front;
            Back = back;
            Side = side;
        }

        public float Long { get { return Front + Back; } }
    }
}
