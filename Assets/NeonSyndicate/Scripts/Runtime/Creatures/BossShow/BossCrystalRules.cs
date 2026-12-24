using System;

namespace NeonSyndicate
{
    /// <summary>The shapes a boss's crystal attack can have.</summary>
    public enum BossCrystalShape
    {
        /// <summary>None: this boss has another new attack (BossExtraMoves).</summary>
        None = 0,
        /// <summary>A great blow in front of the body: a charged heavy hit meets it.</summary>
        Blow = 1,
        /// <summary>The body itself shoots along a line: roll through it.</summary>
        Rush = 2,
        /// <summary>One heavy bolt: the off hand drinks it.</summary>
        Lance = 3,
        /// <summary>A ring that runs outward over the ground: roll through it.</summary>
        Wave = 4,
        /// <summary>A beam that burns for a moment: the off hand drinks it.</summary>
        Ray = 5
    }

    /// <summary>One boss's crystal attack in numbers.</summary>
    public sealed class BossCrystalMove
    {
        /// <summary>The boss it belongs to (an id of BossCatalog).</summary>
        public string Boss = "";
        /// <summary>What it is called.</summary>
        public string Name = "";
        public BossCrystalShape Shape;
        /// <summary>The answer it asks for.</summary>
        public BattleAnswer Best;
        /// <summary>Seconds from the first light until it lands.</summary>
        public float Sign;
        /// <summary>Metres it reaches, counted from the edge of the body.</summary>
        public float Reach;
        /// <summary>Half its width in metres; for a blow half its opening in degrees.</summary>
        public float Size;
        /// <summary>All of its damage in strikes of this boss (BossEntry.Hit is one strike).</summary>
        public float Damage;
        /// <summary>Seconds it goes on: the flight of a rush or a bolt before it lands, the burning of a ray after it.</summary>
        public float Live;
        /// <summary>In how many hits its damage comes (a ray burns in several).</summary>
        public int Hits = 1;
    }

    /// <summary>
    /// The crystal attacks of the six bosses that had no new attack: two ask for a Catch, two for a Slip, two for a Clash.
    /// How long their signs are, how often they come, how hard they hit and what a good answer is worth. Engine-free, tested
    /// offline (BossCrystalTests). BossCrystal plays them.
    /// </summary>
    public static class BossCrystalRules
    {
        /// <summary>The shortest and the longest sign before one lands, on every difficulty.</summary>
        public const float MinSign = 0.6f, MaxSign = 0.9f;
        /// <summary>Seconds from the start of one to the start of the next (his free moment may come a little later).</summary>
        public const float ShortestGap = 10f, LongestGap = 11f;
        /// <summary>The longest he waits for a free moment before he lets his other attacks go on.</summary>
        public const float Patience = 3f;
        /// <summary>With the patience added, no two starts are further apart than this while he can reach the player.</summary>
        public const float SlowestGap = LongestGap + Patience;
        /// <summary>Seconds after he was introduced until the first one.</summary>
        public const float First = 5f;
        /// <summary>The share of the sign in which he still follows the player. Then he stands by his aim.</summary>
        public const float Follow = 0.62f;
        /// <summary>The last seconds of a sign that count as the last moment (a roll out of it is a Slip).</summary>
        public const float LastMoment = 0.36f;
        /// <summary>From this share of the sign on, a charged hit on him starts the clash.</summary>
        public const float ClashFrom = 0.25f;
        /// <summary>Speeds a ring may run at (metres per second).</summary>
        public const float SlowWave = 10f, FastWave = 26f;

        /// <summary>The six attacks, one for each boss.</summary>
        public static readonly BossCrystalMove[] All =
        {
            new BossCrystalMove { Boss = "golem_foreman", Name = "Thunderfall", Shape = BossCrystalShape.Blow, Best = BattleAnswer.Clash, Sign = 0.9f, Reach = 4.8f, Size = 58f, Damage = 1.6f, Live = 0.25f },
            new BossCrystalMove { Boss = "mirage_djinn", Name = "Ember Rush", Shape = BossCrystalShape.Rush, Best = BattleAnswer.Slip, Sign = 0.8f, Reach = 18f, Size = 1.5f, Damage = 1.35f, Live = 0.28f },
            new BossCrystalMove { Boss = "wraith_queen", Name = "Mirror Lance", Shape = BossCrystalShape.Lance, Best = BattleAnswer.Catch, Sign = 0.85f, Reach = 24f, Size = 0.55f, Damage = 1.3f, Live = 0.3f },
            new BossCrystalMove { Boss = "cinder_matron", Name = "Cinder Wheel", Shape = BossCrystalShape.Wave, Best = BattleAnswer.Slip, Sign = 0.85f, Reach = 13f, Size = 0.8f, Damage = 1.35f, Live = 0.4f },
            new BossCrystalMove { Boss = "vaultbreaker", Name = "Furnace Fist", Shape = BossCrystalShape.Blow, Best = BattleAnswer.Clash, Sign = 0.9f, Reach = 5.4f, Size = 52f, Damage = 1.6f, Live = 0.25f },
            new BossCrystalMove { Boss = "kiln_regent", Name = "Crown Ray", Shape = BossCrystalShape.Ray, Best = BattleAnswer.Catch, Sign = 0.85f, Reach = 26f, Size = 0.65f, Damage = 1.6f, Live = 0.9f, Hits = 5 }
        };

        /// <summary>The crystal attack of a boss, or null when it has none.</summary>
        public static BossCrystalMove Of(string boss)
        {
            if (string.IsNullOrEmpty(boss)) return null;
            for (int i = 0; i < All.Length; i++) if (All[i].Boss == boss) return All[i];
            return null;
        }

        /// <summary>Seconds of the sign on this difficulty (windup is the difficulty's wind-up scale), always between MinSign and MaxSign.</summary>
        public static float Sign(BossCrystalMove m, float windup)
        {
            return m == null ? MaxSign : Clamp(m.Sign * windup, MinSign, MaxSign);
        }

        /// <summary>Seconds from the start of one attack to the next (roll 0 to 1).</summary>
        public static float Gap(float roll) { return ShortestGap + (LongestGap - ShortestGap) * Clamp(roll, 0f, 1f); }

        /// <summary>
        /// The damage of one hit before the difficulty scales it. The whole attack is capped like every blow of a creature
        /// (a quarter, a third or half of the player's health), and a ray shares that among its hits.
        /// </summary>
        public static float Hit(BossCrystalMove m, float strike, float playerHealth, int difficulty, float damageTaken)
        {
            if (m == null) return 0f;
            return CreatureBrainLogic.CapHit(strike * m.Damage, playerHealth, difficulty, damageTaken) / Math.Max(1, m.Hits);
        }

        /// <summary>The distance from his body (metres) at which he begins one: a little less than it reaches, so stepping back is an answer but standing there is none.</summary>
        public static float Starts(BossCrystalMove m)
        {
            if (m == null) return 0f;
            switch (m.Shape)
            {
                case BossCrystalShape.Blow: return m.Reach - 0.8f;
                case BossCrystalShape.Rush: return m.Reach - 4f;
                case BossCrystalShape.Wave: return m.Reach - 2.5f;
                default: return m.Reach - 2f;
            }
        }

        // ------------------------------------------------------------------ what a good answer is worth

        /// <summary>Seconds he stands open after the right answer.</summary>
        public static float Opening(BattleAnswer a)
        {
            switch (a)
            {
                case BattleAnswer.Clash: return 2.4f;
                case BattleAnswer.Catch: return 2f;
                case BattleAnswer.Slip: return 1.8f;
                default: return 0f;
            }
        }

        /// <summary>The share of his balance the right answer takes. At nothing he reels.</summary>
        public static float Balance(BattleAnswer a)
        {
            switch (a)
            {
                case BattleAnswer.Clash: return 0.5f;
                case BattleAnswer.Catch: return 0.34f;
                case BattleAnswer.Slip: return 0.3f;
                default: return 0f;
            }
        }

        /// <summary>Seconds he reels after a lost clash.</summary>
        public const float ClashReel = 1.3f;

        /// <summary>The damage a lost clash does to him. It never takes his last point of health (BossCrystal sees to that).</summary>
        public static float ClashDamage(float bossHealth) { return Clamp(bossHealth * 0.045f, 60f, 320f); }

        /// <summary>The share of the full blow that still lands on a player who lost the clash, on top of what every lost clash costs.</summary>
        public const float ClashLost = 0.55f;

        // ------------------------------------------------------------------ geometry (flat ground, metres)

        /// <summary>The speed of a ring that starts at the edge of the body and reaches this distance at the end of a sign.</summary>
        public static float WaveSpeed(float distance, float body, float sign)
        {
            return Clamp(Math.Max(0f, distance - body) / Math.Max(0.1f, sign * 0.5f), SlowWave, FastWave);
        }

        /// <summary>When the ring leaves the body, so that it reaches this distance exactly at the end of the sign.</summary>
        public static float WaveStart(float distance, float body, float sign, float speed)
        {
            return Math.Max(0f, sign - Math.Max(0f, distance - body) / Math.Max(0.1f, speed));
        }

        /// <summary>When the body of a rush leaves, so that it passes the player exactly at the end of the sign.</summary>
        public static float RushStart(float distance, float length, float sign, float live)
        {
            return Math.Max(0f, sign - live * Clamp(distance / Math.Max(0.1f, length), 0f, 1f));
        }

        /// <summary>True when a point at this distance along and beside the line lies in a lane.</summary>
        public static bool InLane(float along, float beside, float length, float half, float body)
        {
            return along > -0.4f && along < length + body && Math.Abs(beside) < half + body;
        }

        /// <summary>True when a point at this distance and angle lies in the opening of a blow.</summary>
        public static bool InBlow(float distance, float angle, float reach, float half, float body)
        {
            return distance < reach + body && (angle < half + 4f || distance < body + 1.2f);
        }

        private static float Clamp(float v, float lo, float hi) { return v < lo ? lo : v > hi ? hi : v; }
    }
}
