using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>The acts of a Heartfall, in their order. Won and Lost are ends.</summary>
    public enum HeartAct { None, Fall, Storm, Wardens, Titan, Won, Lost }

    /// <summary>What can be struck on the Titan. The first nine are armour, the last one is its heart.</summary>
    public enum TitanPart { CrownL, CrownR, ShoulderL, ShoulderR, ForearmL, ForearmR, Chest, KneeL, KneeR, Heart, Count }

    /// <summary>What a pair of Wardens falls to. Every pair has one plain answer.</summary>
    public enum WardenAnswer { PerfectGuard, CutTheLine, BothDown }

    /// <summary>
    /// The numbers of the great battle, in one place, for one to four fighters and for the five tiers (Docs/HEARTFALL.md). Pure: no
    /// engine calls. Nothing here knows who is at the keyboard: it counts fighters.
    /// </summary>
    public static partial class HeartfallRules
    {
        public const int MostFighters = 4, Tiers = 5;

        // ------------------------------------------------------------------ the field (metres round its centre)

        public const float Radius = 80f, WardRadius = 30f, AnchorRing = 34f, MouthRing = 58f, ShardHigh = 28f;
        public const int Seals = 3, Anchors = 3, Mouths = 3;
        /// <summary>
        /// Where things stand: degrees clockwise from north, and metres from the centre. An anchor and its mouth share one angle, so a
        /// wave out of a mouth is for that anchor. The seals hang on the dome between them, low, middle and high.
        /// </summary>
        public static float AnchorAngle(int i) { return 120f * i; }
        public static float SealAngle(int i) { return 180f + 120f * i; }
        private static readonly float[] SealHigh = { 6f, 14f, 22f };
        public static float SealHeight(int i) { return SealHigh[Mathf.Clamp(i, 0, Seals - 1)]; }
        public static float SealRing(int i) { float h = SealHeight(i); return Mathf.Sqrt(WardRadius * WardRadius - h * h); }
        /// <summary>Whoever goes farther out than this is called back, and after this long the battle folds without him.</summary>
        public const float Leash = 150f, LeashSeconds = 25f;

        // ------------------------------------------------------------------ one to four fighters

        private static readonly float[] TitanBy = { 1f, 1.7f, 2.45f, 3.2f }, WardenBy = { 1f, 1.5f, 1.95f, 2.4f }, BodiesBy = { 1f, 1.25f, 1.5f, 1.7f }, RewardBy = { 1f, 1.25f, 1.5f, 1.8f };

        private static int Crew(int fighters) { return Mathf.Clamp(fighters, 1, MostFighters) - 1; }
        private static int At(int tier) { return Mathf.Clamp(tier, 1, Tiers) - 1; }

        /// <summary>The marks of threat the screen shows, one to four.</summary>
        public static int Threat(int fighters) { return Crew(fighters) + 1; }

        /// <summary>How many anchors a wave goes for at once: two from two fighters on.</summary>
        public static int AnchorsAtOnce(int fighters) { return Crew(fighters) >= 1 ? 2 : 1; }

        /// <summary>Pairs of Wardens: a third one from three fighters on.</summary>
        public static int Pairs(int fighters) { return Crew(fighters) >= 2 ? 3 : 2; }

        /// <summary>With four fighters the Titan's heart has two halves that must break within TwinSeconds of each other.</summary>
        public static bool TwinHeart(int fighters) { return Crew(fighters) >= 3; }
        public const float TwinSeconds = 6f;

        /// <summary>Who an extra fighter is good for: crystals and the rarity of the chest.</summary>
        public static float Reward(int fighters) { return RewardBy[Crew(fighters)]; }

        // ------------------------------------------------------------------ the five tiers

        // A higher tier hits harder and comes with more. Health rises only a little, so that the battle stays one of about twenty minutes.
        private static readonly float[] HealthAt = { 1f, 1.06f, 1.12f, 1.19f, 1.27f }, HarmAt = { 1f, 1.15f, 1.3f, 1.45f, 1.6f };

        public static float HealthScale(int tier) { return HealthAt[At(tier)]; }
        public static float HarmScale(int tier) { return HarmAt[At(tier)]; }

        // None, Fall, Storm, Wardens, Titan. Tuned with the test player: with a good plan two of the three Second Winds are spent.
        private static readonly float[] ActHarmAt = { 1f, 1.2f, 2f, 1.4f, 1.5f };

        /// <summary>How hard the blows of an act are.</summary>
        public static float ActHarm(HeartAct act) { int i = (int)act; return i > 0 && i < ActHarmAt.Length ? ActHarmAt[i] : 1f; }
        /// <summary>An Echo cannot read a blow as a person does, so the measure of the act is taken off it again, and before the Titan it feels two thirds.</summary>
        public static float EchoHurt(HeartAct act) { return (act == HeartAct.Titan ? 0.67f : 1f) / ActHarm(act); }
        /// <summary>Story is softer, the two harder settings bite more. 0 Story, 1 Street, 2 and more the rest.</summary>
        public static float Hard(int difficulty) { return difficulty <= 0 ? 0.8f : difficulty == 1 ? 1f : 1.2f; }

        /// <summary>A tier can be chosen when the one below it is won. Won counts tiers from 1, 0 is none.</summary>
        public static bool Open(int tier, int won) { return tier >= 1 && tier <= Tiers && tier <= won + 1; }

        /// <summary>The swarm of a tier, in the tiers of the breaches (they know 1 to 5 too).</summary>
        public static int SwarmTier(int tier, int wave) { return Mathf.Clamp(tier + (wave >= 3 ? 2 : 1), 1, 5); }

        // ------------------------------------------------------------------ act 1, the Fall

        /// <summary>The ward grows thin by itself after this long, so that nobody can be stuck before it.</summary>
        public const float FallSlow = 210f, FallThins = 60f;
        private const float SealHealth = 900f;
        /// <summary>Metres he starts from the centre when a beacon opens the battle.</summary>
        public const float RideIn = 480f;

        public static float Seal(int tier, int fighters, float might) { return SealHealth * HealthScale(tier) * WardenBy[Crew(fighters)] * Mathf.Max(0.5f, might); }

        /// <summary>Hunters of the sky on the way: how many come in all, and how many at once.</summary>
        public static int Hunters(int fighters, int tier) { return 2 + Crew(fighters) + (tier >= 3 ? 1 : 0); }
        public static int HuntersAtOnce(int fighters, int difficulty) { return Crew(fighters) >= 1 || difficulty >= 2 ? 2 : 1; }

        // ------------------------------------------------------------------ act 2, the Storm

        public const int Waves = 5;
        /// <summary>A wave is called this long before it comes, and it ends by itself after WaveSeconds.</summary>
        public const float WaveCall = 6f, WaveSeconds = 52f, WaveBreath = 5f;
        private const float AnchorHealth = 900f;
        private static readonly int[] WaveBodies = { 210, 285, 345, 390, 490 };

        public static float Anchor(int tier, int fighters) { return AnchorHealth * (1f + 0.2f * Crew(fighters)) * (1f + 0.25f * At(tier)); }

        public static int Bodies(int wave, int fighters) { return Mathf.RoundToInt(WaveBodies[Mathf.Clamp(wave, 1, Waves) - 1] * BodiesBy[Crew(fighters)]); }

        /// <summary>The last wave comes out of all mouths at once: the flood that the anchors answer.</summary>
        public static bool IsFlood(int wave) { return wave >= Waves; }

        /// <summary>
        /// An anchor gathers light while nothing bites it. Full, it sings when a fighter lays his hand on it: every small enemy in the
        /// ring breaks. A song nobody called is kept and strikes the heart when the race begins.
        /// </summary>
        public const float ChargeSeconds = 85f, BiteRests = 2f, SongHeals = 0.3f, SongKept = 0.05f, SongReach = 5f;
        public static float SongRing(int fighters) { return 26f + 3f * Crew(fighters); }

        /// <summary>Crystal fighters among a wave: they step out one after the other.</summary>
        public static int Foes(int wave, int fighters, int tier) { return Mathf.Min(7, 1 + (wave >= 2 ? 1 : 0) + (wave >= 4 ? 1 : 0) + (wave >= Waves ? 1 : 0) + Crew(fighters) + (tier >= 3 ? 1 : 0)); }

        /// <summary>A beaten swarmer gives this much of the usual back to the Bond bar while the Link or the one being fights.</summary>
        public const float CrowdGives = 0.18f;

        /// <summary>The waves in the middle turn to another anchor when half of them has come: he has to ride over, or let it bleed.</summary>
        public static bool Turns(int wave) { return wave >= 2 && wave < Waves; }

        // ------------------------------------------------------------------ act 3, the Wardens

        private const float WardenHealth = 2200f, WardenBeast = 1300f, WardenOne = 3700f;

        public static float Warden(int tier, int fighters, float might) { return WardenHealth * Scale(tier, fighters, might); }
        public static float Beast(int tier, int fighters, float might) { return WardenBeast * Scale(tier, fighters, might); }
        public static float OneBody(int tier, int fighters, float might) { return WardenOne * Scale(tier, fighters, might); }
        private static float Scale(int tier, int fighters, float might) { return HealthScale(tier) * WardenBy[Crew(fighters)] * Mathf.Max(0.5f, might); }

        /// <summary>Closed armour lets this much through. An answered pair stands open for OpenSeconds and takes OpenWorth times the blow.</summary>
        public const float Closed = 0.25f, OpenSeconds = 7f, OpenWorth = 1.5f;
        /// <summary>The fighter and the beast of the last kind of pair have to fall within this long of each other.</summary>
        public const float BothSeconds = 10f;
        /// <summary>Their time: pairs that still stand then walk into the shard, and each makes the Titan this much tougher.</summary>
        public const float WardenSeconds = 420f, WardenLeftHealth = 0.1f;

        // ------------------------------------------------------------------ act 4, the Titan

        public const float TitanHigh = 18f;
        private const float TitanHealth = 40000f;
        /// <summary>Each anchor that fell gives it this much more.</summary>
        public const float LostAnchorHealth = 0.1f, LostAnchorHarm = 0.08f;
        /// <summary>Its health at the end of phase 1, 2 and 3. Nothing goes below the floor of the phase that runs.</summary>
        private static readonly float[] Floors = { 0.72f, 0.42f, 0f };
        public const int Phases = 3;
        /// <summary>One blow takes at most this share of its whole health, and everything within ten seconds at most this.</summary>
        public const float MostBlow = 0.03f, MostBurst = 0.16f, BurstSeconds = 10f;
        /// <summary>Armour takes blows first. Broken armour opens what is under it for good; closed armour lets a little through.</summary>
        public const float ThroughArmour = 0.35f, OpenPart = 1.15f, HeartOpen = 1.9f;

        public static float Titan(int tier, int fighters, float might, int anchorsLost)
        {
            return TitanHealth * HealthScale(tier) * TitanBy[Crew(fighters)] * Mathf.Max(0.5f, might) * (1f + LostAnchorHealth * Mathf.Clamp(anchorsLost, 0, Anchors));
        }

        /// <summary>The armour of a part, as a share of its whole health.</summary>
        public static float PartShare(TitanPart p)
        {
            switch (p)
            {
                case TitanPart.CrownL: case TitanPart.CrownR: return 0.055f;
                case TitanPart.ShoulderL: case TitanPart.ShoulderR: return 0.065f;
                case TitanPart.ForearmL: case TitanPart.ForearmR: return 0.05f;
                case TitanPart.KneeL: case TitanPart.KneeR: return 0.05f;
                case TitanPart.Chest: return 0.08f;
                default: return 0f;
            }
        }

        public static float Floor(int phase) { return Floors[Mathf.Clamp(phase, 1, Phases) - 1]; }

        /// <summary>What has to be broken before a phase can end: the four high parts, the three strings, then nothing but its life.</summary>
        public static bool Asked(int phase, TitanPart p) { return phase == 1 && p <= TitanPart.ShoulderR; }

        /// <summary>The high parts that may still stand when phase 1 ends.</summary>
        public const int HighLeft = 1;
        private const int StringsFirst = 4;
        /// <summary>Strings of light that hold it up in phase 2: one more for each lost anchor, one less after each fall.</summary>
        public static int Strings(int anchorsLost, int falls) { return Mathf.Clamp(StringsFirst + Mathf.Clamp(anchorsLost, 0, Anchors) - falls, 2, StringsFirst + Anchors); }
        /// <summary>The Link has to lie on a string this long, or its light mends again.</summary>
        public const float CutSeconds = 0.45f, CutReach = 0.9f;
        /// <summary>The heart lies open this long after the last string of a round is cut, and this is how often it may get up again.</summary>
        public const float HeartOpenSeconds = 14f;
        /// <summary>The race: this long until the shard is back in the Veil. Everything he does pushes the clock back a little.</summary>
        public const float RaceSeconds = 105f, RaceBack = 20f;
        /// <summary>
        /// What a blow on the heart is worth in the race: fists and a pet side by side do not get through in time, one being does. The open
        /// heart feeds the bond too, so he stays one with his pet this many times as long.
        /// </summary>
        public const float RaceAlone = 0.75f, RaceOne = 1.95f, RaceLonger = 2f;

        /// <summary>A lost race costs a Second Wind and starts again with this much of the clock.</summary>
        public const float RaceAgain = 0.45f;

        // ------------------------------------------------------------------ close calls

        public const int SecondWinds = 3;
        public const float DownSeconds = 8f, RiseHealth = 0.45f, RiseSafe = 2.5f;
        /// <summary>An Echo that is out comes back by itself after so long: a phase of the Titan lasts minutes, and the Titan grew for every fighter.</summary>
        public const float EchoOutSeconds = 25f;
        /// <summary>His pet fights for him while he lies: from when on, how often, and how far it reaches.</summary>
        public const float PetStrikesFrom = 3.6f, PetStrikeRest = 1.5f, PetStrikeReach = 6.5f;
        /// <summary>This much harm to a Warden or the Titan from the ground lifts him too: there is not always somebody small to beat.</summary>
        public static float RiseBy(int tier) { return 260f * HealthScale(tier); }
        /// <summary>Under RallyUnder of his health his blows fill the bar RallyFill times as fast, until he is over RallyEnds.</summary>
        public const float RallyUnder = 0.25f, RallyEnds = 0.4f, RallyFill = 2.2f;

        /// <summary>
        /// How the fight goes, from -1 (nearly lost) to 1 (far ahead): the health of those who stand, what is left of the Second Winds,
        /// and the anchors. The battle reads this, never the fighter.
        /// </summary>
        public static float Mood(float meanHealth, int down, int fighters, int windsLeft, int anchorsStanding, float ahead)
        {
            float m = (Mathf.Clamp01(meanHealth) - 0.5f) * 1.1f;
            m -= 0.5f * down / Mathf.Max(1f, fighters);
            m += (windsLeft - 1.5f) * 0.16f;
            m += (anchorsStanding - 1.5f) * 0.08f;
            return Mathf.Clamp(m + Mathf.Clamp(ahead, -0.4f, 0.4f), -1f, 1f);
        }

        /// <summary>How long the enemy rests between two attacks: shorter when he is far ahead, one breath longer when it is nearly lost.</summary>
        public static float Press(float mood) { return mood > 0.35f ? Mathf.Lerp(1f, 0.72f, (mood - 0.35f) / 0.65f) : mood < -0.35f ? Mathf.Lerp(1f, 1.45f, (-0.35f - mood) / 0.65f) : 1f; }

        /// <summary>
        /// One breath: everybody steps back for this long, once in an act, when it is nearly lost. It comes to whoever still stands: no
        /// Second Wind left and under half of the health, or under LowShare of it for LowSeconds.
        /// </summary>
        public const float BreathSeconds = 5f, LowShare = 0.2f, LowSeconds = 7f;
        public static bool NearlyLost(int windsLeft, float leastHealth, float lowFor) { return (windsLeft <= 0 && leastHealth < 0.5f) || lowFor >= LowSeconds; }

        // ------------------------------------------------------------------ team moves

        /// <summary>Two Masters let loose within this long of each other join into one greater attack.</summary>
        public const float TwinUnleash = 3f, TwinWorth = 1.6f;
        /// <summary>A mark set off by somebody else than its maker is worth this much more.</summary>
        public const float SharedFusion = 1.35f;
        /// <summary>So long a fighter of the PC leaves marks of others alone after one, and what both get into the bond bar.</summary>
        public const float SharedRest = 4f, SharedBar = 0.05f;
        /// <summary>The line between two gauntlets: how near a friend must stand to take the other end, how far it holds, what a cut takes.</summary>
        public const float JoinFrom = 14f, JoinTo = 20f, JoinCut = 60f;
        /// <summary>An Echo gathers its great attack in this many seconds, faster with every blow it lands.</summary>
        public const float EchoChargeSeconds = 95f, EchoCharge = 0.00025f;
        /// <summary>The joined attack: its blow on everybody there, and how wide it reaches.</summary>
        public const float TwinBlow = 900f, TwinReach = 12f;

        /// <summary>True when two great attacks came close enough to each other to join.</summary>
        public static bool Joins(float first, float second) { return first > 0f && second >= first && second - first <= TwinUnleash; }

        // ------------------------------------------------------------------ the chest

        public static int Crystals(int tier, int fighters) { return Mathf.RoundToInt((18 + 10 * At(tier)) * Reward(fighters)); }

        /// <summary>The rarity of the gauntlets in the chest: 2 Rare, 3 Epic, 4 Legendary, 5 Mythic. Roll runs from 0 to 1.</summary>
        public static int ChestRarity(int tier, int fighters, float roll)
        {
            float luck = Mathf.Clamp01(roll) + 0.07f * Crew(fighters) + 0.14f * At(tier);
            return luck > 1.32f ? 5 : luck > 0.9f ? 4 : luck > 0.45f ? 3 : 2;
        }

        public static int Pieces(int fighters) { return Crew(fighters) >= 2 ? 3 : 2; }
    }
}
