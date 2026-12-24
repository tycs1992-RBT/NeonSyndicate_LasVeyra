using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>How a boss is introduced when its fight begins.</summary>
    public enum BossEntrance
    {
        /// <summary>Nothing now (a scene, a menu or a capture is running, or the player is down).</summary>
        None = 0,
        /// <summary>Only the name card.</summary>
        Card = 1,
        /// <summary>The camera on the boss, the roar and the large card.</summary>
        Full = 2
    }

    /// <summary>What is going on around the player when a boss fight begins.</summary>
    public struct BossMoment
    {
        /// <summary>The player has met this boss before.</summary>
        public bool Met;
        /// <summary>The game is being played (not the title, a menu, a cutscene or the wasted screen).</summary>
        public bool Playing;
        /// <summary>The player is alive.</summary>
        public bool Alive;
        /// <summary>The player has the controls.</summary>
        public bool Controls;
        /// <summary>Something else already holds the camera, or the running story step has a scene of its own.</summary>
        public bool Scene;
        /// <summary>Screenshots or measurements are being taken.</summary>
        public bool Capture;
        /// <summary>The player drives or rides at speed: the camera stays with the vehicle.</summary>
        public bool Riding;
        /// <summary>Such a scene was running since the fight began: it has introduced the boss already.</summary>
        public bool SceneBefore;
    }

    /// <summary>
    /// The rules of the boss show: entrance, phases, the safe pause between them, the last blow, hints after lost fights and
    /// how much health and damage a boss has against a player of a given level. Engine-free, tested offline.
    /// </summary>
    public static class BossShowRules
    {
        /// <summary>Seconds of the full entrance.</summary>
        public const float EntranceSeconds = 2.6f;
        /// <summary>Seconds before a button can skip it (so the shot that woke the boss does not skip it too).</summary>
        public const float SkipAfter = 0.4f;
        /// <summary>Seconds the player stays safe after the entrance has ended.</summary>
        public const float SafeTail = 1f;
        /// <summary>Seconds the name card stays when there is no full entrance.</summary>
        public const float CardSeconds = 3.6f;
        /// <summary>Longest wait for a running scene to end before the card is dropped.</summary>
        public const float SceneWait = 12f;
        /// <summary>Seconds of the pause between two phases (the boss roars and cannot be hurt).</summary>
        public const float PauseSeconds = 1.2f;
        /// <summary>Metres around the boss in which the roar pushes the player back.</summary>
        public const float PushReach = 7.5f;
        /// <summary>Speed of that push in metres per second right beside the boss.</summary>
        public const float PushSpeed = 7f;
        /// <summary>Seconds of slow motion on the last blow.</summary>
        public const float BlowSeconds = 0.8f;
        /// <summary>The speed of the world in that time.</summary>
        public const float BlowSpeed = 0.3f;
        /// <summary>Seconds in which nothing can hurt the player after the last blow.</summary>
        public const float BlowSafe = 1.6f;
        /// <summary>Game seconds a beaten boss reels before it breaks apart: the end of the slow motion.</summary>
        public const float BreakAfter = 0.3f;
        /// <summary>Real seconds after the last blow until the reward card opens.</summary>
        public const float RewardAfter = 1.9f;
        /// <summary>Seconds the reward card stays.</summary>
        public const float RewardSeconds = 5.2f;
        /// <summary>The shortest warning on the ground before any strike.</summary>
        public const float MinWarning = 0.75f;
        /// <summary>Lost fights against the same boss before a hint is given.</summary>
        public const int LossesForHint = 2;
        /// <summary>How much more damage lands while a boss is staggered or open.</summary>
        public const float OpenBonus = 1.25f;
        /// <summary>Seconds after a stagger in which nothing wears a boss's balance down again: it reels, but is never held.</summary>
        public const float StaggerRest = 4f;
        /// <summary>Seconds a boss stands open after one of its extra attacks.</summary>
        public const float OpenAfterMove = 2.2f;
        /// <summary>The shortest and the longest fight the health is set for (seconds of ordinary shooting).</summary>
        public const float ShortFight = 66f, LongFight = 140f;
        /// <summary>The limits the owner asked for.</summary>
        public const float ShortestFight = 60f, LongestFight = 150f;

        // ================================================================== entrance

        /// <summary>How to introduce a boss now.</summary>
        public static BossEntrance Entrance(BossMoment m)
        {
            if (!m.Playing || !m.Alive || m.Capture || m.Scene) return BossEntrance.None;
            if (m.Met || m.SceneBefore || !m.Controls || m.Riding) return BossEntrance.Card;
            return BossEntrance.Full;
        }

        /// <summary>True when a press may end the entrance at this age.</summary>
        public static bool MaySkip(float age)
        {
            return age >= SkipAfter && age < EntranceSeconds;
        }

        // ================================================================== phases

        /// <summary>The phase (0, 1 or 2) for a share of health.</summary>
        public static int PhaseOf(BossEntry e, float share)
        {
            if (e == null) return 0;
            return share <= e.Third ? 2 : (share <= e.Second ? 1 : 0);
        }

        /// <summary>The share of health where the next phase begins (below zero in the last phase).</summary>
        public static float NextBorder(BossEntry e, int phase)
        {
            if (e == null) return -1f;
            return phase <= 0 ? e.Second : (phase == 1 ? e.Third : -1f);
        }

        /// <summary>The share of health a debug jump sets for a phase (0, 1 or 2): just past its border.</summary>
        public static float ShareFor(BossEntry e, int phase)
        {
            if (e == null) return 1f;
            return phase <= 0 ? 1f : (phase == 1 ? e.Second : e.Third) - 0.01f;
        }

        /// <summary>The extra attack of a phase. The last phase takes turns between the new one and the one before.</summary>
        public static BossMove MoveFor(BossEntry e, int phase, int turn)
        {
            if (e == null || phase <= 0) return BossMove.None;
            if (phase == 1 || e.ThirdMove == BossMove.None) return e.SecondMove;
            return turn % 2 == 0 || e.SecondMove == BossMove.None ? e.ThirdMove : e.SecondMove;
        }

        /// <summary>Seconds between two extra attacks (shorter in the last phase; windup is the difficulty's wind-up scale).</summary>
        public static float MoveGap(int phase, float windup)
        {
            return (phase >= 2 ? 7.5f : 9f) * Mathf.Clamp(windup, 0.8f, 1.4f);
        }

        /// <summary>The seconds a strike is announced on the ground, never under MinWarning on any difficulty.</summary>
        public static float Warning(float fill, float windup)
        {
            return Mathf.Max(MinWarning, fill * Mathf.Clamp(windup, 0.85f, 1.5f));
        }

        /// <summary>The share of a hit that wears a boss's balance down: nothing during a stagger and for StaggerRest after it.</summary>
        public static float PoiseShare(float now, float staggeredAt)
        {
            return now - staggeredAt < StaggerRest ? 0f : 1f;
        }

        /// <summary>The push of a roar at a distance from the boss: full beside it, nothing at the edge of its reach.</summary>
        public static float Push(float distance)
        {
            return distance >= PushReach ? 0f : PushSpeed * (1f - 0.6f * Mathf.Clamp01(distance / PushReach));
        }

        // ================================================================== hints

        /// <summary>The hint for a boss that has beaten the player this often, or an empty line.</summary>
        public static string Hint(BossEntry e, int losses)
        {
            if (e == null || losses < LossesForHint) return "";
            return (losses - LossesForHint) % 2 == 0 || e.HintB.Length == 0 ? e.HintA : e.HintB;
        }

        /// <summary>Counts one lost fight in the two saved lists.</summary>
        public static int AddLoss(List<string> ids, List<int> counts, string id)
        {
            int at = ids.IndexOf(id);
            if (at < 0)
            {
                ids.Add(id);
                at = ids.Count - 1;
            }
            while (counts.Count < ids.Count) counts.Add(0);
            counts[at] = Mathf.Min(99, counts[at] + 1);
            return counts[at];
        }

        /// <summary>The lost fights since the last win.</summary>
        public static int Losses(List<string> ids, List<int> counts, string id)
        {
            int at = ids.IndexOf(id);
            return at >= 0 && at < counts.Count ? counts[at] : 0;
        }

        /// <summary>A win wipes the count.</summary>
        public static void ClearLosses(List<string> ids, List<int> counts, string id)
        {
            int at = ids.IndexOf(id);
            if (at >= 0 && at < counts.Count) counts[at] = 0;
        }

        // ================================================================== health and damage by level

        /// <summary>How much stronger an ordinary gun, gear and skill set is at a level than at level 1 (about 1.95 at 50).</summary>
        public static float Growth(int level)
        {
            int l = Mathf.Clamp(level, 1, 60);
            return (1f + 0.008f * (l - 1)) * Mathf.Lerp(1f, 1.4f, (l - 1) / 49f);
        }

        /// <summary>
        /// The damage per second of ordinary play at a level. The six crystal guns make 33 at level 1 and 47 at level 50 on
        /// paper (rare, sustained, LookBossTests counts them); gear and skills add to that, missed shots and running cost some.
        /// </summary>
        public static float PlayerDps(int level)
        {
            return 32f * Growth(level);
        }

        /// <summary>
        /// The health a boss gets. now is its health after the city tier has scaled it by tierFactor, armor what its plates
        /// hold on top. Thin bosses get their boost, every boss grows with the player's level where the tier did not do it
        /// already, and the result is kept inside a fight of ShortFight to LongFight seconds.
        /// </summary>
        public static float HealthFor(BossEntry e, float now, float armor, int level, float tierFactor)
        {
            if (e == null) return now;
            float dps = PlayerDps(level) * Mathf.Max(0.1f, e.Taken);
            float want = now * e.Boost * Mathf.Max(1f, Growth(level) / Mathf.Max(1f, tierFactor)) + Mathf.Max(0f, armor);
            return Mathf.Max(1f, Mathf.Clamp(want, ShortFight * dps, LongFight * dps) - Mathf.Max(0f, armor));
        }

        /// <summary>The seconds of ordinary shooting a boss with this health and armor lasts.</summary>
        public static float Seconds(BossEntry e, float health, float armor, int level)
        {
            return e == null ? 0f : (health + Mathf.Max(0f, armor)) / (PlayerDps(level) * Mathf.Max(0.1f, e.Taken));
        }

        /// <summary>How much harder a boss hits at a level, less what the city tier has added already (never below 1).</summary>
        public static float DamageFactor(int level, float tierDamage)
        {
            return Mathf.Max(1f, (1f + 0.008f * (Mathf.Clamp(level, 1, 60) - 1)) / Mathf.Max(1f, tierDamage));
        }

        // ================================================================== timing

        /// <summary>0 to 1 to 0: how visible something is that lives for life seconds.</summary>
        public static float Fade(float age, float life, float fadeIn, float fadeOut)
        {
            if (!(age >= 0f) || age >= life) return 0f;
            return Mathf.Min(Mathf.Clamp01(age / Mathf.Max(0.01f, fadeIn)), Mathf.Clamp01((life - age) / Mathf.Max(0.01f, fadeOut)));
        }

        /// <summary>A point on the arc of a falling reward (0 at the boss, 1 on the ground).</summary>
        public static Vector3 Arc(Vector3 from, Vector3 to, float t, float height)
        {
            t = Mathf.Clamp01(t);
            return Vector3.Lerp(from, to, t) + Vector3.up * (4f * height * t * (1f - t));
        }
    }
}
