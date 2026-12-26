using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// The clock and the numbers of an Unleash: a master grows into its ancient sire for ten seconds, roars, fills the field twice,
    /// strikes great blows in between, bursts, and then rests. Pets are counted as in PetBattleRules.Index: 0 Glint, 1 Hob, 2 Skein,
    /// 3 the jackal, 4 the wyvern. Engine-free and tested by PetUnleashRulesTests. BondSystem.Unleash runs it, PetSire is the body,
    /// PetUnleashFx the light.
    /// </summary>
    public static class PetUnleashRules
    {
        /// <summary>The moments of one Unleash in seconds: full size, the roar, the two attacks that fill the field, the head goes up.</summary>
        public const float Grown = 1.5f, RoarAt = 1.5f, FieldOne = 2.5f, FieldTwo = 6.5f, LiftAt = 9f;

        /// <summary>How long one field attack takes until its last piece has landed.</summary>
        public const float FieldSeconds = 1.2f;

        /// <summary>The roar reaches this far, and whoever hears it reels this long.</summary>
        public const float RoarReach = 20f, RoarReels = 1f;

        /// <summary>From the moment a great blow begins until it lands.</summary>
        public const float BlowLead = 0.32f;

        /// <summary>What a great blow is worth in hits of the master, for the one it is meant for and for whoever stands this near to him.</summary>
        public const float BlowWorth = 3f, BlowSide = 1.8f, BlowWide = 4f;

        /// <summary>What a field attack is worth in hits of the master, for everybody and for a boss.</summary>
        public const float FieldWorth = 12f, FieldBoss = 25f;

        /// <summary>The most one Unleash takes from a boss, as a share of its whole health.</summary>
        public const float BossShare = 0.12f;

        /// <summary>So near to a boss the sire sets off no marks: the bursts would hurt the boss on top of its share.</summary>
        public const float BossQuiet = 10f;

        /// <summary>Half the width of the howl of the jackal's sire, in degrees.</summary>
        public const float HowlHalf = 35f;

        /// <summary>The marks that go off in one field attack at most: more would hide the fight and cost frames.</summary>
        public const int MostSetOff = 6;

        private static readonly float[] Reaches = { 18f, 16f, 14f, 24f, 12f };
        private static readonly float[] Blows = { 4.2f, 4.9f, 5.6f, 6.2f, 8.2f, 8.8f };

        /// <summary>How many great blows it strikes.</summary>
        public static int BlowCount { get { return Blows.Length; } }

        /// <summary>The second at which a great blow lands.</summary>
        public static float BlowAt(int i) { return Blows[Mathf.Clamp(i, 0, Blows.Length - 1)]; }

        /// <summary>How far the field attack of a pet reaches from its middle (from the mouth for the howl).</summary>
        public static float Reach(int pet) { return Reaches[Mathf.Clamp(pet, 0, Reaches.Length - 1)]; }

        /// <summary>The size of the sire at a moment: it bursts out of the size of the master, fast at first.</summary>
        public static float Size(float t)
        {
            float k = 1f - Mathf.Clamp01(t / Grown);
            return Mathf.Lerp(1f, 1f / PetStageRules.UnleashSize, k * k * k);
        }

        /// <summary>True when a field attack of this pet strikes somebody who stands there. Heights do not count.</summary>
        public static bool Inside(int pet, Vector3 middle, Vector3 way, Vector3 at)
        {
            float x = at.x - middle.x, z = at.z - middle.z, far = Mathf.Sqrt(x * x + z * z);
            if (far > Reach(pet) + 0.6f) return false;
            if (pet != 3 || far < 3f) return true;
            float m = Mathf.Sqrt(way.x * way.x + way.z * way.z);
            return m < 1e-4f || (x * way.x + z * way.z) / (far * m) >= Mathf.Cos(HowlHalf * Mathf.Deg2Rad);
        }

        /// <summary>
        /// When a field attack strikes somebody, in seconds from its beginning: lances fall here and there, the quake and the howl run
        /// outward, the crown rises nearly at once, the fall lands at one blow. Share is his distance as a part of the reach, roll 0 to 1.
        /// </summary>
        public static float HitAt(int pet, float share, float roll)
        {
            share = Mathf.Clamp01(share);
            roll = Mathf.Clamp01(roll);
            float at;
            switch (pet)
            {
                case 0: at = Mathf.Lerp(0.35f, 0.85f, roll); break;
                case 1: at = Mathf.Lerp(0.25f, 0.72f, share); break;
                case 2: at = Mathf.Lerp(0.42f, 0.62f, share); break;
                case 3: at = Mathf.Lerp(0.08f, 0.55f, share); break;
                default: at = 0.47f + 0.05f * share; break;
            }
            return at * FieldSeconds;
        }

        /// <summary>
        /// What a hit on a boss is sent with: never more than what is left of its share. rate is what the boss loses for every point
        /// that is sent, as the hits before have shown (its own armour, the difficulty and the crystal of the pet change it).
        /// </summary>
        public static float BossDamage(float worth, float whole, float taken, float rate = 1f)
        {
            return Mathf.Clamp(worth, 0f, Mathf.Max(0f, whole * BossShare - Mathf.Max(0f, taken)) / Mathf.Clamp(rate, 0.2f, 5f));
        }

        /// <summary>What has to go back to a boss that lost more than its share.</summary>
        public static float BossOver(float whole, float taken) { return Mathf.Max(0f, taken - Mathf.Max(0f, whole) * BossShare); }

        /// <summary>So far round him an enemy keeps the sire in the fight. Its first field attack is always shown, and it waits a moment for more.</summary>
        public const float DoneReach = 40f, DoneFrom = 4.2f, DoneAfter = 2.4f;

        /// <summary>True when the sire may go before its ten seconds are over: nobody has stood against him for a while.</summary>
        public static bool Done(float time, float empty) { return time >= DoneFrom && empty >= DoneAfter; }

        /// <summary>How long the pet rests after it.</summary>
        public static float Rest(bool freeRoam) { return freeRoam ? PetStageRules.UnleashRestFree : PetStageRules.UnleashRest; }

        /// <summary>His own blow in the crystal of the pet: stronger near a master, more so while the sire stands.</summary>
        public static float NearWorth(int stage, bool sameCrystal, bool unleashed, bool rests, float metres)
        {
            if (!sameCrystal || rests || PetStageRules.Limit(stage) < PetStageRules.Master) return 1f;
            return unleashed ? PetStageRules.UnleashWorth : PetStageRules.NearMaster(stage, true, metres);
        }

        // ------------------------------------------------------------------ where it stands

        /// <summary>How many places are tried.</summary>
        public const int Places = 11;

        // Where they lie: shares of the distance ahead of him and to the chosen side.
        private static readonly float[] Ahead = { 1f, 1f, 1.14f, 1.14f, 0.86f, 0.86f, 1.22f, 1.22f, 1f, 0.66f, 0.66f };
        private static readonly float[] Aside = { 0.24f, -0.24f, 0.12f, -0.12f, 0.36f, -0.36f, 0.30f, -0.30f, 0f, 0.45f, -0.45f };

        /// <summary>A flying one stands this much higher than its body: it hovers, and its neck and wings go up.</summary>
        public const float FlyerTop = 3f;

        /// <summary>Its head ends this far before him: near enough to strike whoever stands round him, far enough to be seen whole.</summary>
        public const float HeadGap = 6f;

        /// <summary>
        /// How far from him its middle stands. Front is how far its head reaches before its middle, tall how high it stands with its
        /// crown (the whole of it has to be under the top edge of the picture), keep how many metres ahead of him have to stay free
        /// (a boss that stands there).
        /// </summary>
        public static float StandOff(float front, float tall, float keep)
        {
            return Mathf.Clamp(Mathf.Max(Mathf.Max(front + HeadGap, tall * 1.4f), keep + front * 0.7f), 14f, 24f);
        }

        /// <summary>
        /// A place for the sire, best first: at the back of the picture and to one side, so that all of it is seen and it covers
        /// nobody; then further back, nearer or straight ahead. Side is plus 1 right in the picture or minus 1 left.
        /// </summary>
        public static Vector3 Place(int i, Vector3 look, Vector3 hero, float front, float tall, float keep, int side)
        {
            Vector3 ahead = new Vector3(look.x, 0f, look.z);
            ahead = ahead.sqrMagnitude > 1e-6f ? ahead.normalized : Vector3.forward;
            Vector3 right = new Vector3(ahead.z, 0f, -ahead.x) * (side >= 0 ? 1f : -1f);
            float far = StandOff(front, tall, keep);
            int k = Mathf.Clamp(i, 0, Places - 1);
            return hero + ahead * (far * Ahead[k]) + right * (far * Aside[k]);
        }

        /// <summary>It sets out when its place in the picture is this far away, and stands again when it is this near.</summary>
        public const float SetsOut = 4.5f, Arrives = 0.6f;

        /// <summary>True while it should walk: it does not follow every small turn of the camera.</summary>
        public static bool Walks(bool walks, float left) { return left > (walks ? Arrives : SetsOut); }

        /// <summary>
        /// One step on its way to its place: in an arc round him, never through him, faster the further it has to go round (9 to 32 m
        /// a second). Heights stay as they are.
        /// </summary>
        public static Vector3 Step(Vector3 now, Vector3 want, Vector3 hero, float dt)
        {
            float ax = now.x - hero.x, az = now.z - hero.z, bx = want.x - hero.x, bz = want.z - hero.z;
            float ra = Mathf.Sqrt(ax * ax + az * az), rb = Mathf.Sqrt(bx * bx + bz * bz);
            if (ra < 0.5f || rb < 0.5f) return new Vector3(want.x, now.y, want.z);
            float turn = Mathf.Atan2(bx, bz) - Mathf.Atan2(ax, az);
            if (turn > Mathf.PI) turn -= 2f * Mathf.PI;
            else if (turn < -Mathf.PI) turn += 2f * Mathf.PI;
            float arc = Mathf.Abs(turn) * ra, left = Mathf.Sqrt(arc * arc + (rb - ra) * (rb - ra));
            if (left < 1e-3f) return new Vector3(want.x, now.y, want.z);
            float part = Mathf.Min(1f, StepSpeed(turn) * Mathf.Max(0f, dt) / left), a = Mathf.Atan2(ax, az) + turn * part, r = Mathf.Lerp(ra, rb, part);
            return new Vector3(hero.x + Mathf.Sin(a) * r, now.y, hero.z + Mathf.Cos(a) * r);
        }

        /// <summary>How fast it goes when it has this far to turn round him (radians).</summary>
        public static float StepSpeed(float turn) { return Mathf.Lerp(9f, 32f, Mathf.Abs(turn) / 1.6f); }

        /// <summary>
        /// What is left of a great piece of crystal or light where it stands: behind him all of it, between the camera and him nothing
        /// in the middle and only low ones at the edges, nothing right before the lens. Deep and side are metres from the camera along
        /// and across the line to him, hero how far away he is, high and half the height and half the width of the piece.
        /// </summary>
        public static float LensShare(float deep, float side, float hero, float high, float half)
        {
            float behind = Mathf.Clamp01((deep - hero + 0.6f) / 2.2f);
            if (behind >= 1f) return 1f;
            if (deep < 1.2f) return 0f;
            float edge = Mathf.Clamp01((Mathf.Abs(side) - half - 0.8f - 0.16f * deep) / 1.6f);
            float low = Mathf.Min(1f, (0.1f + 0.2f * deep) / Mathf.Max(0.1f, high));
            return Mathf.Lerp(edge * low, 1f, behind);
        }

        /// <summary>
        /// The middle of a field attack that is a disc: at the enemies it is meant for, but far enough ahead of him that its great
        /// pieces do not come down before the lens.
        /// </summary>
        public static Vector3 Middle(int pet, Vector3 look, Vector3 hero, Vector3 foes)
        {
            Vector3 ahead = new Vector3(look.x, 0f, look.z);
            ahead = ahead.sqrMagnitude > 1e-6f ? ahead.normalized : Vector3.forward;
            float deep = (foes.x - hero.x) * ahead.x + (foes.z - hero.z) * ahead.z, least = Reach(pet) * 0.5f;
            return deep >= least ? foes : foes + ahead * (least - Mathf.Max(deep, -4f));
        }
    }
}
