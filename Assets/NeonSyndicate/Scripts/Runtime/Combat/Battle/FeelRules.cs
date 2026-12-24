using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>How heavy a blow of a gauntlet is, for everything the hit makes the world do.</summary>
    public enum HitWeight { Light, Ender, Heavy, Charged }

    /// <summary>What one blow does: to time, the camera, the pad, and to the enemy who takes it.</summary>
    public struct HitFeel
    {
        /// <summary>Seconds the world stands still.</summary>
        public float Pause;
        /// <summary>Camera shake, 0 to 1.</summary>
        public float Shake;
        /// <summary>Strength and length of the rumble.</summary>
        public float Pad, PadSeconds;
        /// <summary>Degrees the enemy's chest and head turn away from the blow, and how long until he stands straight again.</summary>
        public float Turn, TurnSeconds;
        /// <summary>Metres he slides or flies back.</summary>
        public float Push;
        /// <summary>The light of the family on his edge: how strong (1 is plain) and for how long.</summary>
        public float Rim, RimSeconds;
        /// <summary>He may leave the ground (heavy and launcher).</summary>
        public bool Lifts;
        /// <summary>He is thrown off his feet.</summary>
        public bool Thrown;
        /// <summary>Only head and chest move: he keeps his feet (a firm elite).</summary>
        public bool HeadOnly;
    }

    /// <summary>
    /// The weight of a hit as numbers, free of the engine: the pause, the shake, the rumble, and how far the enemy bends,
    /// slides and lights up. PlayerCombat asks for the pause, the enemy's impact pose asks for the rest.
    /// </summary>
    public static class FeelRules
    {
        /// <summary>The turn is reached this long after the hit, then it eases back.</summary>
        public const float SnapSeconds = 0.04f;

        /// <summary>The weight of a blow from what it is. charged: share of a full charge, 0 to 1.</summary>
        public static HitWeight Weight(MoveKind kind, bool ender, bool launcher, bool plunge, float charged, bool fusion)
        {
            if (fusion || plunge || charged >= FightFeelRules.ChargedFrom) return HitWeight.Charged;
            if (kind == MoveKind.Heavy || launcher) return HitWeight.Heavy;
            if (ender || kind == MoveKind.Running || kind == MoveKind.Air || kind == MoveKind.Riposte) return HitWeight.Ender;
            return HitWeight.Light;
        }

        /// <summary>What a blow of this weight does. calm: reduced effects, the shake is halved.</summary>
        public static HitFeel Of(HitWeight w, bool calm)
        {
            HitFeel f = new HitFeel();
            switch (w)
            {
                case HitWeight.Light:
                    f.Pause = 0.05f; f.Shake = 0f; f.Pad = 0.2f; f.PadSeconds = 0.06f;
                    f.Turn = 14f; f.TurnSeconds = 0.18f; f.Push = 0.15f; f.Rim = 1f; f.RimSeconds = 0.10f;
                    break;
                case HitWeight.Ender:
                    f.Pause = 0.07f; f.Shake = 0.08f; f.Pad = 0.4f; f.PadSeconds = 0.08f;
                    f.Turn = 25f; f.TurnSeconds = 0.24f; f.Push = 0.4f; f.Rim = 1.3f; f.RimSeconds = 0.12f;
                    break;
                case HitWeight.Heavy:
                    f.Pause = 0.09f; f.Shake = 0.15f; f.Pad = 0.6f; f.PadSeconds = 0.12f;
                    f.Turn = 40f; f.TurnSeconds = 0.32f; f.Push = 0.8f; f.Rim = 1.7f; f.RimSeconds = 0.16f;
                    f.Lifts = true;
                    break;
                default:
                    f.Pause = 0.12f; f.Shake = 0.25f; f.Pad = 0.9f; f.PadSeconds = 0.16f;
                    f.Turn = 55f; f.TurnSeconds = 0.45f; f.Push = 2f; f.Rim = 2.2f; f.RimSeconds = 0.20f;
                    f.Lifts = true; f.Thrown = true;
                    break;
            }
            if (calm) f.Shake *= 0.5f;
            return f;
        }

        /// <summary>The same blow on an enemy who stands firm: the light on his edge and a turn of the head, nothing else.</summary>
        public static HitFeel Firm(HitFeel f)
        {
            f.Turn = Mathf.Min(f.Turn, 14f);
            f.TurnSeconds = Mathf.Min(f.TurnSeconds, 0.18f);
            f.Push = 0f;
            f.Lifts = false;
            f.Thrown = false;
            f.HeadOnly = true;
            return f;
        }

        /// <summary>Degrees the enemy is turned away right now, age seconds after the hit: there in a blink, back slowly.</summary>
        public static float Flinch(HitFeel f, float age)
        {
            if (age <= 0f || age >= f.TurnSeconds || f.TurnSeconds <= SnapSeconds) return 0f;
            if (age < SnapSeconds) return f.Turn * (age / SnapSeconds);
            float u = (age - SnapSeconds) / (f.TurnSeconds - SnapSeconds);
            return f.Turn * (1f - u) * (1f - u);
        }

        /// <summary>Metres the enemy has been pushed so far, age seconds after the hit: fast first, then he digs in.</summary>
        public static float Slide(HitFeel f, float age)
        {
            if (age <= 0f || f.TurnSeconds <= 0f) return 0f;
            float u = Mathf.Clamp01(age / f.TurnSeconds);
            return f.Push * (1f - (1f - u) * (1f - u));
        }

        /// <summary>The light on the enemy's edge right now, age seconds after the hit.</summary>
        public static float RimNow(HitFeel f, float age)
        {
            if (age < 0f || age >= f.RimSeconds || f.RimSeconds <= 0f) return 0f;
            return f.Rim * (1f - age / f.RimSeconds);
        }
    }

    /// <summary>
    /// The rules of a flash of the whole screen. The count itself is the shared one (FightFeelRules.FlashAllowed, kept by
    /// ScreenFlashes): this only says what a flash looks like and what stands in for a refused one.
    /// </summary>
    public static class FlashRules
    {
        /// <summary>How much of the picture a full flash covers at its brightest.</summary>
        public const float FullShare = 0.55f;
        /// <summary>The edge light that stands in for a flash with reduced effects, and for a flash that was refused.</summary>
        public const float CalmVignette = 0.15f, RefusedVignette = FightFeelRules.SmallShare;
        /// <summary>A share of edge light becomes this much cover at the very rim of the picture (the middle stays clear).</summary>
        public static float VignetteAlpha(float share) { return Mathf.Clamp01(share * 1.5f); }
        /// <summary>The share of its time a flash stays at its brightest before it falls.</summary>
        public const float HoldShare = 0.4f;

        /// <summary>The same question ScreenFlashes asks, under the name of the design page: at most three in ten seconds.</summary>
        public static bool Allow(float[] lastThree, float now) { return FightFeelRules.FlashAllowed(lastThree, now); }

        /// <summary>Is this a full flash? Never with reduced effects, never when the count said no.</summary>
        public static bool Full(bool calm, bool allowed) { return !calm && allowed; }

        /// <summary>How bright a flash is, 1 to 0, age seconds after it began.</summary>
        public static float Alpha(float age, float seconds)
        {
            if (seconds <= 0f || age < 0f || age >= seconds) return 0f;
            float u = age / seconds;
            return u < HoldShare ? 1f : 1f - (u - HoldShare) / (1f - HoldShare);
        }

        /// <summary>The edge light shown when a flash may not be full.</summary>
        public static float Vignette(bool calm) { return calm ? CalmVignette : RefusedVignette; }
    }

    /// <summary>What an answer does to time, the camera, the pad and the screen, and how big and long its picture is.</summary>
    public struct AnswerFeelRow
    {
        /// <summary>Seconds the world stands still.</summary>
        public float Pause;
        /// <summary>The speed of time afterwards (1 is none) and for how long.</summary>
        public float Slow, SlowSeconds;
        /// <summary>Camera shake, 0 to 1.</summary>
        public float Shake;
        /// <summary>Metres the camera leans in, and for how long.</summary>
        public float Lean, LeanSeconds;
        /// <summary>Rumble: low motor, high motor, seconds.</summary>
        public float PadLow, PadHigh, PadSeconds;
        /// <summary>Light of the family on the edge of the screen, 0 to 1.</summary>
        public float Vignette;
        /// <summary>How much of the world's colour is taken away at the edge of the screen, 0 to 1.</summary>
        public float Dim;
        /// <summary>The widest reach of the picture in metres, and how long its busy part lasts.</summary>
        public float Size, Seconds;
        /// <summary>Metres the loser is thrown or pushed (clash only).</summary>
        public float Throw;
        /// <summary>It asks for one flash of the whole screen.</summary>
        public bool Flash;
    }

    /// <summary>
    /// The feel of the five answers as one table, free of the engine. Catch, Slip and Clash are the three big moments;
    /// Guard and Parry stay clearly smaller. BattleFx draws by Size and Seconds, PlayerCombat and CrewBattle take the rest.
    /// </summary>
    public static class AnswerFeel
    {
        /// <summary>With reduced effects every moment keeps its shapes with this share of the light.</summary>
        public const float CalmLight = 1f / 3f;
        /// <summary>With reduced effects time never runs slower than this.</summary>
        public const float CalmSlowest = 0.7f;
        /// <summary>A small answer is never bigger than this share of the smallest big moment.</summary>
        public const float SmallShare = 0.65f;

        // ---- the Catch, in seconds after the answer ----
        /// <summary>The bolt stands stretched in front of the palm until here, then it winds in, then the arm has drunk it, then the crystal on the arm has settled.</summary>
        public const float CatchStop = 0.10f, CatchDrunk = 0.30f, CatchSettled = 0.50f;
        /// <summary>Metres between the stopped bolt and the palm, turns of the spiral, the swell of the arm at its peak, and the shards that circle it.</summary>
        public const float CatchGap = 0.4f, CatchTurns = 2f, CatchSwell = 1.9f;
        public const int CatchShards = 3;
        /// <summary>The size the crystal on the loaded arm settles at, the radius of the circle of its shards and their length in metres.</summary>
        public const float CatchLoaded = 1.6f, CatchOrbit = 0.22f, CatchShardLong = 0.14f;
        /// <summary>The off arm reaches this far and this long before the arm is loaded.</summary>
        public const float CatchReach = 0.5f, CatchReachSeconds = 0.3f;

        // ---- the Guard ----
        /// <summary>The pane in front of the forearm in metres: wide, high, the width of its bright edge, and how much its face covers.</summary>
        public const float GuardWide = 0.8f, GuardTall = 1.1f, GuardEdge = 0.02f, GuardFace = 0.25f;
        /// <summary>A blow on the pane: the ring of cracks runs this long, and the pane is pushed back this far before it springs.</summary>
        public const float GuardCrackSeconds = 0.25f, GuardPush = 0.1f, GuardSpringSeconds = 0.45f;

        // ---- the Parry ----
        /// <summary>The star of a parry in metres, how long the hard white line lies on the enemy's weapon, how long the star lasts and how long his shards fall.</summary>
        public const float ParryStar = 0.45f, ParryLine = 0.05f, ParryStarSeconds = 0.14f, ParryFall = 0.36f;

        // ---- the Slip ----
        /// <summary>The glass ghost stands whole until the blow goes through it here, and its pieces are gone here.</summary>
        public const float SlipBreak = 0.10f, SlipGone = 0.60f;
        /// <summary>Ghosts along the way of the dodge, the metres between them, and how much of the old opacity their faces keep.</summary>
        public const int SlipGhosts = 3;
        public const float SlipGhostGap = 0.7f, SlipGhostFace = 0.25f, SlipGhostFade = 0.45f, SlipGhostInside = 0.1f;
        /// <summary>The world keeps this share of its colour in a Slip; the colour goes in this many seconds and comes back in these.</summary>
        public const float SlipColour = 0.35f, SlipGreyIn = 0.08f, SlipGreyOut = 0.35f;

        // ---- the Clash ----
        /// <summary>The flash of the first touch, and how long the picture of the end lasts.</summary>
        public const float ClashFlash = 0.10f, ClashEndSeconds = 0.45f;
        /// <summary>Half the width of the bar between the fists, and the size of the small star where the two halves meet (and with reduced effects).</summary>
        public const float ClashHalf = 0.16f, ClashStar = 0.3f, ClashStarCalm = 0.25f;
        /// <summary>A lost clash: his own light falls to this share for this long, and he slides back this far.</summary>
        public const float ClashLostLight = 0.2f, ClashLostSeconds = 1f, ClashLostSlide = 2f;

        /// <summary>What an answer does. calm: reduced effects (no flash, time not under 0.7, half the shake).</summary>
        public static AnswerFeelRow Of(BattleAnswer a, bool calm)
        {
            AnswerFeelRow r = new AnswerFeelRow();
            r.Slow = 1f;
            switch (a)
            {
                case BattleAnswer.Guard:
                    r.Pause = 0.04f; r.PadLow = 0.2f; r.PadHigh = 0.2f; r.PadSeconds = 0.06f;
                    r.Size = 0.5f; r.Seconds = GuardCrackSeconds;
                    break;
                case BattleAnswer.Parry:
                    r.Pause = 0.07f; r.Shake = 0.10f; r.PadLow = 0.5f; r.PadHigh = 0.6f; r.PadSeconds = 0.10f;
                    r.Size = 0.8f; r.Seconds = ParryLine + ParryFall;
                    break;
                case BattleAnswer.Catch:
                    r.Pause = 0.08f; r.Slow = 0.4f; r.SlowSeconds = 0.3f; r.Shake = 0.12f;
                    r.PadLow = 0.4f; r.PadHigh = 0.9f; r.PadSeconds = 0.16f;
                    r.Vignette = 0.20f; r.Size = 2f; r.Seconds = CatchSettled;
                    break;
                case BattleAnswer.Slip:
                    r.Pause = 0.05f; r.Slow = 0.3f; r.SlowSeconds = 0.5f;
                    r.PadLow = 0.1f; r.PadHigh = 0.4f; r.PadSeconds = 0.12f;
                    r.Dim = 0.65f; r.Size = 1.9f; r.Seconds = SlipGone;
                    break;
                case BattleAnswer.Clash:
                    r.Pause = 0.12f; r.Shake = 0.4f; r.Lean = 0.9f; r.LeanSeconds = 3f;
                    r.PadLow = 0.6f; r.PadHigh = 0.6f; r.PadSeconds = 0.2f;
                    r.Flash = true; r.Size = 3f; r.Seconds = ClashFlash;
                    break;
                default:
                    return r;
            }
            return calm ? Calmed(r) : r;
        }

        /// <summary>The end of a clash. Won: pause, flash, the loser flies, time slows. Lost: the own light dims, he is pushed back, no flash.</summary>
        public static AnswerFeelRow ClashEnd(bool won, bool calm)
        {
            AnswerFeelRow r = new AnswerFeelRow();
            r.Slow = 1f;
            r.Size = 3f;
            r.Seconds = ClashEndSeconds;
            if (won)
            {
                r.Pause = 0.12f; r.Slow = 0.3f; r.SlowSeconds = 0.4f; r.Shake = 0.45f; r.Throw = 2f;
                r.PadLow = 0.9f; r.PadHigh = 0.9f; r.PadSeconds = 0.3f; r.Flash = true;
            }
            else
            {
                r.Pause = 0.06f; r.Shake = 0.6f; r.Throw = ClashLostSlide; r.Vignette = 0.15f;
                r.PadLow = 0.9f; r.PadHigh = 0.5f; r.PadSeconds = 0.3f;
            }
            return calm ? Calmed(r) : r;
        }

        private static AnswerFeelRow Calmed(AnswerFeelRow r)
        {
            if (r.Flash) r.Vignette = Mathf.Max(r.Vignette, FlashRules.CalmVignette);
            r.Flash = false;
            r.Slow = Mathf.Max(r.Slow, CalmSlowest);
            r.Shake *= 0.5f;
            return r;
        }

        /// <summary>How much light a moment gives: all of it, or a third with reduced effects.</summary>
        public static float Light(bool calm) { return calm ? CalmLight : 1f; }

        /// <summary>The three moments nobody may miss.</summary>
        public static bool Big(BattleAnswer a) { return a == BattleAnswer.Catch || a == BattleAnswer.Slip || a == BattleAnswer.Clash; }

        /// <summary>How far from the line into the palm the caught bolt winds, in metres, at a share of its way (0 far, 1 in the hand).</summary>
        public const float SpiralFar = 0.45f, SpiralNear = 0.045f;

        /// <summary>How far from the line into the palm the caught bolt winds at a share of its way: 0.45 m far out, next to nothing in the hand.</summary>
        public static float SpiralRadius(float share)
        {
            float u = 1f - Mathf.Clamp01(share);
            return SpiralNear + (SpiralFar - SpiralNear) * u * Mathf.Sqrt(u);
        }

        /// <summary>The angle of the spiral in radians at a share of its way: two full turns.</summary>
        public static float SpiralAngle(float share) { return Mathf.Clamp01(share) * CatchTurns * 2f * Mathf.PI; }

        /// <summary>
        /// How big the crystal on the off arm is, age seconds after the catch: nothing until the bolt is drunk, then it
        /// swells to 1.9 and settles at 1.6, big enough to be seen from across the ring.
        /// </summary>
        public static float Swell(float age)
        {
            if (age <= CatchDrunk) return 0f;
            float peak = CatchDrunk + (CatchSettled - CatchDrunk) * 0.4f;
            if (age < peak) return CatchSwell * (age - CatchDrunk) / (peak - CatchDrunk);
            if (age < CatchSettled) return Mathf.Lerp(CatchSwell, CatchLoaded, (age - peak) / (CatchSettled - peak));
            return CatchLoaded;
        }

        /// <summary>How many of the three shards still circle the arm with this share of the time left (1 fresh, 0 gone).</summary>
        public static int ShardsLeft(float left)
        {
            if (left <= 0f) return 0;
            return Mathf.Clamp(Mathf.CeilToInt(left * CatchShards - 1e-4f), 1, CatchShards);
        }

        /// <summary>Metres the pane of a guard is pushed towards him, age seconds after a blow: back at once, then it springs and comes to rest.</summary>
        public static float GuardSpring(float age)
        {
            if (age < 0f || age >= GuardSpringSeconds) return 0f;
            float fade = 1f - age / GuardSpringSeconds;
            return GuardPush * Mathf.Exp(-7f * age) * Mathf.Cos(24f * age) * fade;
        }

        /// <summary>How far the ring of cracks has run over the pane, 0 at the blow to 1 after a quarter second: fast first.</summary>
        public static float GuardCrack(float age)
        {
            float u = Mathf.Clamp01(age / GuardCrackSeconds);
            return 1f - (1f - u) * (1f - u);
        }

        /// <summary>
        /// How much of its colour the world has lost in a Slip, 0 none to 1 all that a Slip takes (down to 35 percent), age
        /// seconds after it began and held for held seconds. In over 0.08 s, out over 0.35 s. Reduced effects: half of it.
        /// </summary>
        public static float SlipGrey(float age, float held, bool calm)
        {
            if (age <= 0f || age >= held + SlipGreyOut) return 0f;
            float up = Mathf.Clamp01(age / SlipGreyIn), down = age <= held ? 1f : 1f - (age - held) / SlipGreyOut;
            float w = Mathf.Min(up, down);
            w = w * w * (3f - 2f * w);
            return calm ? w * 0.5f : w;
        }

        /// <summary>How bright his own crystal is after a lost clash (1 is as always): a fifth for a second, then back within 0.3 s.</summary>
        public static float OwnLight(float sinceLost)
        {
            if (sinceLost < 0f || sinceLost >= ClashLostSeconds + 0.3f) return 1f;
            if (sinceLost < 0.08f) return Mathf.Lerp(1f, ClashLostLight, sinceLost / 0.08f);
            if (sinceLost <= ClashLostSeconds) return ClashLostLight;
            return Mathf.Lerp(ClashLostLight, 1f, (sinceLost - ClashLostSeconds) / 0.3f);
        }

        /// <summary>How far the pieces of the glass ghost have come apart, 0 whole to 1 gone.</summary>
        public static float GhostApart(float age)
        {
            if (age <= SlipBreak) return 0f;
            return Mathf.Clamp01((age - SlipBreak) / (SlipGone - SlipBreak));
        }
    }
}
