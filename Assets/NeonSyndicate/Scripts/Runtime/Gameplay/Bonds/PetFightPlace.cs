using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// Where the pet stands in a fight, so that it is always in the picture: beside the enemy he fights, on one side of the line
    /// from him to that enemy, never between the camera and him. The bigger it is, the further round the enemy it stands. A senior
    /// or a master stands behind the enemy as the camera sees him, so it towers over the fight and covers nobody. Engine-free and
    /// tested by PetFightPlaceTests.
    /// </summary>
    public static class PetFightPlace
    {
        /// <summary>Metres from the enemy.</summary>
        public static float Off(int stage)
        {
            switch (PetStageRules.Limit(stage))
            {
                case PetStageRules.Master: return 5.6f;
                case PetStageRules.Senior: return 4.1f;
                default: return 3f;
            }
        }

        /// <summary>Degrees round the enemy, away from the line to the hero (90 = right beside him).</summary>
        public static float Round(int stage)
        {
            switch (PetStageRules.Limit(stage))
            {
                case PetStageRules.Master: return 112f;
                case PetStageRules.Senior: return 95f;
                default: return 72f;
            }
        }

        /// <summary>How high a flying pet keeps its belly over the ground in a fight: high enough to look over the heads, low enough to stay in the picture.</summary>
        public static float Hover(int stage)
        {
            switch (PetStageRules.Limit(stage))
            {
                case PetStageRules.Master: return 1.6f;
                case PetStageRules.Senior: return 1.7f;
                default: return 1.55f;
            }
        }

        /// <summary>The spot on this side (plus 1 right of the hero's line of sight, minus 1 left), at the height of the enemy's feet.</summary>
        public static Vector3 Spot(Vector3 hero, Vector3 foe, int side, int stage)
        {
            Vector3 back = new Vector3(hero.x - foe.x, 0f, hero.z - foe.z);
            back = back.sqrMagnitude > 1e-4f ? back.normalized : Vector3.back;
            // Seen from the hero his right is (forward.z, 0, -forward.x), with forward pointing at the enemy.
            Vector3 right = new Vector3(-back.z, 0f, back.x) * (side >= 0 ? 1f : -1f);
            float a = Round(stage) * Mathf.Deg2Rad;
            return foe + (back * Mathf.Cos(a) + right * Mathf.Sin(a)) * Off(stage);
        }

        // ------------------------------------------------------------------ the big ones

        /// <summary>
        /// Where a big one stands while nothing happens: well to his side and a little ahead, so that he sees it whole and it hides
        /// nothing. Width: half the body.
        /// </summary>
        public static Vector3 Beside(Vector3 hero, Vector3 forward, int side, float width)
        {
            Vector3 f = FlatWay(forward), right = new Vector3(f.z, 0f, -f.x) * (side >= 0 ? 1f : -1f);
            return hero + right * (Mathf.Max(0f, width) + 2.7f) + f * 1.7f;
        }

        /// <summary>It settles this near to that spot, and stays until the spot has moved this far.</summary>
        public const float Settles = 1f, Stays = 3.2f;

        /// <summary>True for the stages that would hide the fight if they stood in it.</summary>
        public static bool Large(int stage) { return stage >= PetStageRules.Senior; }

        /// <summary>How far behind the enemy a big one stands, as the camera sees it, and how far to the side.</summary>
        public static float Deep(int stage) { return stage >= PetStageRules.Master ? 4.1f : 3f; }
        public static float Aside(int stage) { return stage >= PetStageRules.Master ? 4.9f : 3.4f; }

        /// <summary>A wide enemy pushes it further out: metres on top for the enemy's own radius.</summary>
        public static float Wider(float foeRadius) { return Mathf.Clamp(foeRadius - 0.6f, 0f, 0.8f); }

        private static Vector3 FlatWay(Vector3 v)
        {
            v.y = 0f;
            return v.sqrMagnitude > 1e-6f ? v.normalized : Vector3.forward;
        }

        /// <summary>
        /// The place of a big one: behind the enemy as the camera looks, to one side (plus 1 right in the picture, minus 1 left). An
        /// enemy beside or behind the hero is no landmark: then it stands ahead of the hero.
        /// </summary>
        public static Vector3 Behind(Vector3 look, Vector3 hero, Vector3 foe, int side, int stage, float foeRadius = 0.4f)
        {
            Vector3 ahead = FlatWay(look), right = new Vector3(ahead.z, 0f, -ahead.x) * (side >= 0 ? 1f : -1f);
            float deep = (foe.x - hero.x) * ahead.x + (foe.z - hero.z) * ahead.z;
            Vector3 mark = deep >= 0.8f ? foe : new Vector3(hero.x + ahead.x * 2.4f, foe.y, hero.z + ahead.z * 2.4f);
            return mark + ahead * Deep(stage) + right * (Aside(stage) + Wider(foeRadius));
        }

        /// <summary>How far from the middle of the picture it may stand (the edge is at about 1): the longer the body, the less.</summary>
        public static float Edge(int stage) { return stage >= PetStageRules.Master ? 0.56f : stage == PetStageRules.Senior ? 0.64f : 0.78f; }

        /// <summary>True while a big one that stands here is in the picture and covers nobody: well behind the hero, not too far out.</summary>
        public static bool Seen(Vector3 camera, Vector3 look, Vector3 hero, Vector3 at, int stage)
        {
            Vector3 ahead = FlatWay(look), to = new Vector3(at.x - camera.x, 0f, at.z - camera.z);
            float deep = to.x * ahead.x + to.z * ahead.z, aside = Mathf.Abs(to.x * ahead.z - to.z * ahead.x);
            float his = (hero.x - camera.x) * ahead.x + (hero.z - camera.z) * ahead.z;
            return deep > his + PetStageRules.BodyRadius(stage) + 0.9f && aside < deep * Edge(stage);
        }

        /// <summary>A place that is still good is kept: seen, and near enough to the enemy to strike.</summary>
        public static bool Good(Vector3 camera, Vector3 look, Vector3 hero, Vector3 foe, Vector3 at, int stage)
        {
            float x = at.x - foe.x, z = at.z - foe.z, far = Mathf.Sqrt(x * x + z * z);
            return far > 2.6f && far < Deep(stage) + Aside(stage) + 1.9f && Seen(camera, look, hero, at, stage);
        }

        /// <summary>A place that is still good is kept: it moves only when the enemy went further than this.</summary>
        public static float Keep(int stage) { return 1.3f + 0.45f * PetStageRules.Limit(stage); }
    }
}
