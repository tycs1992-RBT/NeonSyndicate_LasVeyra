using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// The numbers and the geometry of the Link: a held line of crystal light from his hand to the heart of his pet, from Junior on,
    /// on the ground, in a fight. The line cuts whoever it is swept through and leaves the mark of the pet; standing still it does
    /// nothing. It burns the Bond bar, breaks when the two are too far apart, and one press lets them trade places. Engine-free and
    /// tested by BondLineRulesTests.
    /// </summary>
    public static class BondLineRules
    {
        /// <summary>A share of the bar he needs to begin, seconds a full bar lasts, and seconds of rest after a Link.</summary>
        public const float Needs = 0.25f, FullSeconds = 20f, Rest = 3f;
        /// <summary>What a trade costs, what a hit he takes costs, and what a beaten enemy gives back.</summary>
        public const float TradeCosts = 0.04f, HurtCosts = 0.03f, KillGives = 0.02f;
        /// <summary>Good answers feed the bar at half their worth, never above what he began with plus this.</summary>
        public const float AnswerShare = 0.5f, MostBack = 0.25f;

        /// <summary>The button held this long lets go of the line (or begins it where a tap means something else), seconds until the line has grown, seconds the pet takes to spring to its place.</summary>
        public const float HoldSeconds = 0.33f, GrowSeconds = 0.3f, LeapAfter = 0.12f;
        /// <summary>The pet steps back when the line is shorter than Short, comes after him when it is longer than Long; from Warn on the line flickers, at Breaks it breaks.</summary>
        public const float Short = 4f, ShortTo = 6.5f, Long = 12f, LongTo = 9.5f, Warn = 13f, Breaks = 16f;
        /// <summary>So long may a wall stand between them, and so long may the fight be over.</summary>
        public const float WallSeconds = 1.5f, CalmSeconds = 4f;
        /// <summary>Enemies this near him decide where the pet springs to; an enemy this near makes it a fight.</summary>
        public const float Around = 12f, FightNear = 25f;

        /// <summary>Metres a second at which a cut begins to count and at which it is as strong as it gets.</summary>
        public const float SlowCut = 1.5f, FullCut = 6f;
        /// <summary>The same enemy again after this long while the line runs over him, and the least time between two cuts.</summary>
        public const float Again = 0.8f, Least = 0.18f;
        /// <summary>One enemy takes a point of the mark at most this often.</summary>
        public const float PointRest = 1.2f;
        /// <summary>So many cuts at most in a tenth of a second (a breach has hundreds).</summary>
        public const int MostCuts = 12;

        /// <summary>Seconds between two trades, seconds both are light, seconds nothing hurts him, and how near the line everybody is cut by a trade.</summary>
        public const float TradeRest = 2.5f, TradeSeconds = 0.25f, TradeSafe = 0.4f, TradeWide = 0.6f;

        /// <summary>Seconds a press on the trade is remembered while the pet still leaps to its place.</summary>
        public const float TradeWish = 1.6f;
        /// <summary>A blow on the pet that he guards costs him this share of the stamina a blow on himself would.</summary>
        public const float SharedGuard = 0.5f;
        /// <summary>While the pet draws the enemies onto its armour he takes this share of every hit.</summary>
        public const float TauntShare = 0.65f;
        /// <summary>From its place the pet throws a lance of its own this often.</summary>
        public const float OwnEvery = 5f;

        /// <summary>True when a pet of this stage can hold a line.</summary>
        public static bool Holds(int stage) { return PetStageRules.Limit(stage) >= PetStageRules.Junior; }

        /// <summary>Half the thickness of the line: the kiln beast holds a thick one.</summary>
        public static float Half(string archetype) { return archetype == BondIds.AshWarden ? 0.32f : 0.2f; }

        /// <summary>The bar after a moment of the Link.</summary>
        public static float Drain(float bar, float dt) { return Mathf.Max(0f, bar - dt / FullSeconds); }

        /// <summary>What an answer gives back: half its worth, up to the ceiling of this Link.</summary>
        public static float Back(float bar, float began, float worth) { return Mathf.Max(bar, Mathf.Min(bar + worth * AnswerShare, Mathf.Min(1f, began + MostBack))); }

        /// <summary>0 while the line is safe, 1 where it breaks.</summary>
        public static float Strain(float length) { return Mathf.Clamp01((length - Warn) / (Breaks - Warn)); }

        /// <summary>How hard a line that runs at this speed cuts: 0 is a touch, 1 the full cut.</summary>
        public static float Speed01(float speed) { return Mathf.Clamp01((speed - SlowCut) / (FullCut - SlowCut)); }

        /// <summary>The damage of one cut before the level of the pet and its heart.</summary>
        public static float Damage(int stage, float speed01)
        {
            float full = 12f + 4f * (PetStageRules.Limit(stage) - PetStageRules.Junior);
            return Mathf.Lerp(full * 0.5f, full, Mathf.Clamp01(speed01));
        }

        /// <summary>The push of a cut on his balance: a slow one like a light hit, a full one like a heavy one.</summary>
        public static float Push(string archetype, float speed01) { return Mathf.Lerp(archetype == BondIds.AshWarden ? 20f : 9f, 28f, Mathf.Clamp01(speed01)); }

        /// <summary>Points of the pet's mark: one, two for a full cut.</summary>
        public static float Points(float speed01) { return speed01 >= 0.8f ? 2f : 1f; }

        /// <summary>Hits a swarmer of a breach takes until the line breaks him.</summary>
        public static int SwarmCuts(int tier) { return tier <= 3 ? 1 : 2; }

        /// <summary>
        /// Where on the line a point is, seen from above: 0 at his hand, 1 at the pet, and how far beside it (plus on the one side, minus on
        /// the other).
        /// </summary>
        public static float Beside(Vector3 palm, Vector3 heart, Vector3 at, out float along)
        {
            float dx = heart.x - palm.x, dz = heart.z - palm.z, len = Mathf.Sqrt(dx * dx + dz * dz);
            if (len < 0.01f)
            {
                along = 0f;
                return Mathf.Sqrt((at.x - palm.x) * (at.x - palm.x) + (at.z - palm.z) * (at.z - palm.z));
            }
            dx /= len;
            dz /= len;
            float x = at.x - palm.x, z = at.z - palm.z;
            along = (x * dx + z * dz) / len;
            return x * dz - z * dx;
        }

        /// <summary>
        /// Does the line touch or pass this body in this moment? Two pictures of the line (a frame ago and now), the body then and now. Side is
        /// how far beside the line he stands now. A line that jumped over him in one frame has passed him all the same.
        /// </summary>
        public static bool Touches(Vector3 palmWas, Vector3 heartWas, Vector3 atWas, Vector3 palm, Vector3 heart, Vector3 at, float half, out float along, out float side)
        {
            float before;
            float was = Beside(palmWas, heartWas, atWas, out before);
            side = Beside(palm, heart, at, out along);
            float len = Mathf.Max(0.1f, new Vector2(heart.x - palm.x, heart.z - palm.z).magnitude), over = half / len;
            if (along < -over || along > 1f + over) return false;
            if (Mathf.Abs(side) <= half) return true;
            return before > -over && before < 1f + over && was * side < 0f;
        }

        /// <summary>How fast the line runs at this place of it, straight across itself, against a body that moves too.</summary>
        public static float Across(Vector3 palm, Vector3 heart, Vector3 palmSpeed, Vector3 heartSpeed, float along, Vector3 bodySpeed)
        {
            float dx = heart.x - palm.x, dz = heart.z - palm.z, len = Mathf.Sqrt(dx * dx + dz * dz);
            if (len < 0.01f) return 0f;
            Vector3 v = Vector3.Lerp(palmSpeed, heartSpeed, Mathf.Clamp01(along)) - bodySpeed;
            return Mathf.Abs(v.x * dz / len - v.z * dx / len);
        }

        /// <summary>
        /// May the line cut him now? In: he stood in it the frame before as well. A line that rests on him does nothing; one that runs
        /// over him cuts again after a while.
        /// </summary>
        public static bool Cuts(bool wasIn, float sinceLast, float speed)
        {
            if (sinceLast < Least) return false;
            if (!wasIn) return speed > SlowCut * 0.5f;
            return sinceLast >= Again && speed > SlowCut;
        }

        /// <summary>
        /// The place the pet springs to: on the far side of the enemies' middle, so that the line lies across them, between 6 and 9 metres
        /// from him. Round turns it a little when that place is taken (0 first, then 30 degrees to either side and further).
        /// </summary>
        public static Vector3 Far(Vector3 hero, Vector3 middle, Vector3 ahead, int round)
        {
            Vector3 way = new Vector3(middle.x - hero.x, 0f, middle.z - hero.z);
            float far = way.magnitude;
            if (far < 0.6f)
            {
                way = new Vector3(ahead.x, 0f, ahead.z);
                if (way.sqrMagnitude < 0.01f) way = Vector3.forward;
                far = 3.5f;
            }
            way.Normalize();
            float a = Round(round) * Mathf.Deg2Rad, c = Mathf.Cos(a), s = Mathf.Sin(a);
            way = new Vector3(way.x * c + way.z * s, 0f, way.z * c - way.x * s);
            return hero + way * Mathf.Clamp(far + 3.6f, 6f, 9f);
        }

        /// <summary>The turns that are tried one after the other, in degrees.</summary>
        public static float Round(int round)
        {
            if (round <= 0) return 0f;
            float a = 30f * ((round + 1) / 2);
            return round % 2 == 1 ? a : -a;
        }

        /// <summary>
        /// Where the pet has to go so that the line stays between its limits: its own place while the length is fine, further out when
        /// he comes too near, after him when he runs away.
        /// </summary>
        public static Vector3 Keep(Vector3 hero, Vector3 pet)
        {
            Vector3 way = new Vector3(pet.x - hero.x, 0f, pet.z - hero.z);
            float len = way.magnitude;
            if (len < 0.05f || (len >= Short && len <= Long)) return pet;
            Vector3 to = hero + way / len * (len < Short ? ShortTo : LongTo);
            to.y = pet.y;
            return to;
        }
    }
}
