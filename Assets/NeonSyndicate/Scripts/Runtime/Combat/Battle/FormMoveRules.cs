using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>The far move of one of the eight newer forms: how far it reaches, what it is worth and how long it takes.</summary>
    public struct FormFar
    {
        public string Name;
        /// <summary>Reach in metres, damage of one hit, how many hits one enemy can take from one use, and the balance damage of a hit.</summary>
        public float Reach, Damage, Poise;
        public int Hits;
        /// <summary>Crystal energy, seconds until the next one, length of the move on the body and the moment it acts.</summary>
        public float Cost, Wait, Whole, At;
        /// <summary>Made for a crowd (true) or for one enemy (false).</summary>
        public bool Crowd;
    }

    /// <summary>
    /// The far moves of the eight newer forms of the gauntlets, free of the engine. The first four forms keep their numbers
    /// in ArmRules. A crowd form does less to one enemy, a form for one enemy more.
    /// </summary>
    public static class FormMoveRules
    {
        /// <summary>Without crystal energy a far move still goes, with this share of its strength.</summary>
        public const float Weak = 0.55f;
        /// <summary>The bow: seconds to a full draw, the draw from which the arrow pierces, and the range of an arrow.</summary>
        public const float DrawSeconds = 0.8f, DrawFrom = 0.14f, PierceFrom = 0.95f, ArrowRange = 45f, ArrowSpeed = 80f;
        /// <summary>The spear in flight, the seconds it stays in what it struck, and what it is worth on its way back.</summary>
        public const float SpearSpeed = 38f, SpearStuck = 0.4f, SpearBack = 22f;
        /// <summary>The crescent of the scythe: speed and half its width. The fans: seconds of one round and half the width of it.</summary>
        public const float CrescentSpeed = 16f, CrescentHalf = 1.7f, FanSeconds = 1.05f, FanWide = 2.6f;
        /// <summary>The whip drags this far, and only enemies no thicker than this. The hook pulls them, a bigger one pulls Malik.</summary>
        public const float WhipDrag = 1.3f, LightGirth = 0.85f, MaulRadius = 3.4f, HookSpeed = 26f;
        /// <summary>The mirror pair of the fans stands this long, the storm spear in the ground this long.</summary>
        public const float MirrorSeconds = 2.5f, RodSeconds = 4f, RodEvery = 0.5f, RodDamage = 9f;

        private static FormFar Row(string name, float reach, float damage, int hits, float poise, float cost, float wait, float whole, float at, bool crowd)
        {
            return new FormFar { Name = name, Reach = reach, Damage = damage, Hits = hits, Poise = poise, Cost = cost, Wait = wait, Whole = whole, At = at, Crowd = crowd };
        }

        private static readonly FormFar[] Rows =
        {
            Row("Pounce", 9f, 30f, 2, 35f, 7f, 1.6f, 0.62f, 0.26f, false),
            Row("Long lash", 8f, 30f, 1, 30f, 6f, 1.3f, 0.52f, 0.22f, true),
            Row("Crescent", 10f, 38f, 1, 45f, 8f, 1.8f, 0.56f, 0.24f, true),
            Row("Arrow of ice", ArrowRange, 78f, 1, 60f, 12f, 1.3f, 0.30f, 0f, false),
            Row("Falling forge", 6f, 52f, 1, 140f, 10f, 2.4f, 0.95f, 0.55f, true),
            Row("Thrown spear", 20f, 46f, 1, 50f, 8f, 2.0f, 0.42f, 0.16f, false),
            Row("Chain pull", 14f, 48f, 1, 80f, 7f, 2.0f, 0.70f, 0.18f, false),
            Row("Flying fans", 9f, 14f, 4, 20f, 6f, 1.8f, 0.44f, 0.15f, true)
        };

        /// <summary>True for a form that has a far move of its own here (the eight newer ones).</summary>
        public static bool Has(ArmKind k) { return (int)k >= 4 && (int)k < 4 + Rows.Length; }

        /// <summary>The far move of a newer form. Ask Has first: an older form gets the first row.</summary>
        public static FormFar Of(ArmKind k) { return Rows[Has(k) ? (int)k - 4 : 0]; }

        /// <summary>The most one enemy can take from one use (the spear with its way back).</summary>
        public static float OneEnemy(ArmKind k)
        {
            FormFar f = Of(k);
            return f.Damage * f.Hits + (k == ArmKind.StormSpear ? SpearBack : 0f);
        }

        /// <summary>How full the bow is after the button was held this long.</summary>
        public static float Draw(float held) { return Mathf.Clamp01((held - DrawFrom) / (DrawSeconds - DrawFrom)); }

        /// <summary>What an arrow is worth at this draw, what it costs, and how long the bow rests afterwards.</summary>
        public static float ArrowDamage(float draw) { return Mathf.Lerp(24f, Of(ArmKind.GlassBow).Damage, Mathf.Pow(Mathf.Clamp01(draw), 1.2f)); }
        public static float ArrowCost(float draw) { return Mathf.Lerp(4f, Of(ArmKind.GlassBow).Cost, Mathf.Clamp01(draw)); }
        public static float ArrowWait(float draw) { return Mathf.Lerp(0.45f, Of(ArmKind.GlassBow).Wait, Mathf.Clamp01(draw)); }

        /// <summary>A full draw goes through everybody in its way.</summary>
        public static bool Pierces(float draw) { return draw >= PierceFrom; }

        /// <summary>The hook brings an ordinary enemy to Malik; a boss or a big beast stays and Malik comes.</summary>
        public static bool HookBrings(float girth, bool boss) { return !boss && girth <= LightGirth; }

        /// <summary>The whip drags only the light ones.</summary>
        public static bool WhipDrags(float girth, bool boss) { return !boss && girth <= LightGirth; }

        /// <summary>
        /// Where a fan is on its round, seen from where it was thrown: x to the right, z ahead. Share runs 0 to 1, side is
        /// 1 for the fan that leaves to the right and -1 for the other. It leaves and comes home at the thrower.
        /// </summary>
        public static Vector2 FanPoint(float share, float side, float reach)
        {
            float u = Mathf.Clamp01(share);
            return new Vector2(side * FanWide * Mathf.Sin(u * 2f * Mathf.PI) * 0.5f, reach * Mathf.Sin(u * Mathf.PI));
        }

        /// <summary>How far Malik leaps or lunges towards a target that far away (keep is where he stops in front of it).</summary>
        public static float Leap(float distance, bool target, float keep, float most)
        {
            return target ? Mathf.Clamp(distance - keep, 0f, most) : most * 0.6f;
        }
    }
}
