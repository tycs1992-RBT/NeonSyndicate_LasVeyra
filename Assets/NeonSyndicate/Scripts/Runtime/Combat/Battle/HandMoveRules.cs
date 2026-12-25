using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>The ten moves of the hands that every family shares, in the order of the MOVES page.</summary>
    public enum HandMove
    {
        Fists, Palm, Charged, Pound, UpperSlam, Dash, Volley, Clap, Beam, GiantHand,
        Count
    }

    /// <summary>
    /// The numbers and words of the ten hand moves, free of the engine. Damage is counted in blows: one blow is the base damage of
    /// the first style (GauntletMoves.BaseDamage) with its mastery and its loot. The style (one of the twelve forms) keeps its own
    /// close moves; which of them the bare hands play and which of them flash the weapon of the style is decided here.
    /// </summary>
    public static class HandMoveRules
    {
        /// <summary>The moves of the hands.</summary>
        public const int Moves = (int)HandMove.Count;

        // ------------------------------------------------------------------ the numbers

        /// <summary>Palm blast: when the palm leaves the hand, how long the move holds him, the pause to the next one (seconds).</summary>
        public const float PalmLeaves = 0.09f, PalmSeconds = 0.32f, PalmWait = 0.36f;
        /// <summary>Palm blast: metres, metres a second, blows, how wide its way is, and its price in crystal energy.</summary>
        public const float PalmReach = 14f, PalmSpeed = 45f, PalmBlows = 1.5f, PalmHalf = 0.85f, PalmCost = 6f;
        /// <summary>The pane of the Glass palm stands this long where it stopped.</summary>
        public const float PaneSeconds = 1.5f;

        /// <summary>The attack button held this long with the aim held turns the palm blast into the beam.</summary>
        public const float BeamAfter = 0.34f;
        /// <summary>Beam: metres, blows a second, seconds between two bites, energy a second, energy it needs to start.</summary>
        public const float BeamReach = 16f, BeamBlows = 3.2f, BeamBite = 0.1f, BeamCost = 22f, BeamLeast = 6f;
        /// <summary>Beam: seconds until it is as strong as it gets, and what its last word is worth in blows (Void bursts, Ember flares up).</summary>
        public const float BeamGrow = 1.1f, BeamBurst = 1.6f;

        /// <summary>Volley: when the shards leave, how long the move holds him, the pause to the next one.</summary>
        public const float VolleyLeaves = 0.12f, VolleySeconds = 0.42f, VolleyWait = 1.5f;
        /// <summary>Volley: fingers, shards of each finger, metres, metres a second, half the fan in degrees, blows of one finger, price.</summary>
        public const int Fingers = 5, ShardsOfFinger = 5;
        public const float VolleyReach = 13f, VolleySpeed = 38f, VolleyHalf = 34f, VolleyBlows = 0.45f, VolleyCost = 14f;

        /// <summary>Clap: the small wave (always) and the great one: metres, half its width in degrees, metres a second, blows.</summary>
        public const float ClapSmall = 4f, ClapGreat = 9f, ClapHalf = 55f, ClapSpeed = 26f, ClapSmallBlows = 0.5f, ClapGreatBlows = 1.1f;
        /// <summary>The great clap: its price and the seconds until the next one.</summary>
        public const float ClapCost = 10f, ClapWait = 3f;

        /// <summary>Charged fist: from this share of the charge on a shockwave runs ahead: metres, half its width, metres a second, blows at full charge.</summary>
        public const float ShockFrom = 0.45f, ShockReach = 7f, ShockHalf = 1.3f, ShockSpeed = 24f, ShockBlows = 1.3f;

        /// <summary>Ground pound: the ring around the hit: metres and blows. The slam out of an uppercut is worth this much more.</summary>
        public const float PoundRadius = 5f, PoundBlows = 0.9f, SlamPower = 1.35f;
        /// <summary>After an uppercut that landed the next heavy press is the slam, this many seconds long; how fast he jumps after them.</summary>
        public const float SlamWindow = 1.3f, SlamHop = 8.5f;

        /// <summary>From this share of a dodge on a press is kept for the dash punch at its end. Earlier it is the press that began it.</summary>
        public const float DashEarly = 0.12f;

        /// <summary>Giant hand: it closes, it lets go, it is over (seconds); how high it lifts (metres).</summary>
        public const float GrabCloses = 0.26f, GrabThrows = 0.66f, GrabSeconds = 1.0f, GrabLift = 1.25f;
        /// <summary>Giant hand: metres a second of the throw, seconds and half width of the flight, blows to everyone he hits.</summary>
        public const float ThrowSpeed = 17f, ThrowUp = 3.2f, FlightSeconds = 0.85f, FlightHalf = 1.3f, FlightBlows = 2.5f;

        /// <summary>In a breach the clap, the beam, the pound and the shockwave are this much wider.</summary>
        public const float Crowd = 1.6f;

        /// <summary>Without the energy a hand move still works, at this part of its strength. The beam needs energy.</summary>
        public const float Empty = 0.55f;

        // ------------------------------------------------------------------ what a family adds

        /// <summary>Seconds an Ember hit keeps burning, by how big the hit is (0 a light fist, 1 a big move).</summary>
        public static float BurnSeconds(float size) { return 0.9f + 2.1f * Mathf.Clamp01(size); }

        /// <summary>How many more enemies a Storm hit jumps to and what part of the hit each of them takes.</summary>
        public static int Jumps(HandMove m)
        {
            switch (m)
            {
                case HandMove.Fists: return 1;
                case HandMove.Palm: return 2;
                case HandMove.Volley: return 1;
                case HandMove.Beam: return 3;
                case HandMove.GiantHand: return 4;
                default: return 2;
            }
        }
        public const float JumpShare = 0.4f, JumpReach = 5.5f;

        /// <summary>Metres a Void hit pulls (more than 0) or pushes (less than 0) an enemy: an open hand pulls, a fist pushes.</summary>
        public static float Pull(HandMove m)
        {
            switch (m)
            {
                case HandMove.Palm: return 6f;
                case HandMove.Volley: return 2.5f;
                case HandMove.Pound: return 3.5f;
                case HandMove.Clap: return 2f;
                case HandMove.Fists: return -0.5f;
                case HandMove.Charged: return -4f;
                case HandMove.Dash: return -2f;
                default: return 0f;
            }
        }

        /// <summary>Seconds a Glass hit pins an enemy, and what part of the hit its splinters are worth for those behind.</summary>
        public static float Pin(HandMove m)
        {
            switch (m)
            {
                case HandMove.Volley: return 1.2f;
                case HandMove.Charged: return 0.8f;
                case HandMove.GiantHand: return 1f;
                default: return 0f;
            }
        }
        public const float SplinterShare = 0.35f, SplinterReach = 3f, SplinterHalf = 35f;

        // ------------------------------------------------------------------ hands or style

        /// <summary>
        /// True when the weapon of the style flashes for this blow, false when it is a blow of the bare hands. The style has the last
        /// hit of the light chain, the big end of a chain and the counter after a parry; everything else is fists and palms.
        /// </summary>
        public static bool StyleBlow(FormSlot slot, int chainIndex, int chainLength)
        {
            if (slot == FormSlot.Finish || slot == FormSlot.Counter || slot == FormSlot.Far || slot == FormSlot.Special) return true;
            return IsLight(slot) && chainLength > 1 && chainIndex == chainLength - 1;
        }

        public static bool IsLight(FormSlot slot) { return slot >= FormSlot.Light1 && slot <= FormSlot.More; }

        /// <summary>
        /// The row of the hands that a close blow plays: light hits go right, left, right, both hands; a guard opener is the double
        /// palm, a heavy after a heavy both fists from above.
        /// </summary>
        public static FormSlot HandSlot(FormSlot slot, int chainIndex, int ender)
        {
            if (IsLight(slot)) return (FormSlot)((int)FormSlot.Light1 + Mathf.Clamp(chainIndex, 0, 3));
            if (slot != FormSlot.Count) return slot;
            return ender == 0 ? FormSlot.Light4 : ender == 3 ? FormSlot.Slam : FormSlot.Heavy;
        }

        /// <summary>True when the left hand leads this row of the hands.</summary>
        public static bool LeftLeads(FormSlot slot) { return slot == FormSlot.Light2 || slot == FormSlot.PalmLeft; }

        /// <summary>Which of the ten moves a row of the hands belongs to.</summary>
        public static HandMove MoveOf(FormSlot slot)
        {
            switch (slot)
            {
                case FormSlot.Heavy:
                case FormSlot.Charge: return HandMove.Charged;
                case FormSlot.Launch:
                case FormSlot.Slam: return HandMove.UpperSlam;
                case FormSlot.Dash:
                case FormSlot.Roll: return HandMove.Dash;
                case FormSlot.Plunge: return HandMove.Pound;
                case FormSlot.Palm:
                case FormSlot.PalmLeft: return HandMove.Palm;
                case FormSlot.Volley: return HandMove.Volley;
                case FormSlot.Clap: return HandMove.Clap;
                case FormSlot.Beam: return HandMove.Beam;
                case FormSlot.Grab:
                case FormSlot.Throw: return HandMove.GiantHand;
                default: return HandMove.Fists;
            }
        }

        /// <summary>The older body movement behind a row of the hands, for a body that has no such row.</summary>
        public static MeleeAnim AnimOf(FormSlot slot)
        {
            switch (slot)
            {
                case FormSlot.PalmLeft: return MeleeAnim.Jab;
                case FormSlot.Volley: return MeleeAnim.SlashRight;
                case FormSlot.Clap:
                case FormSlot.Beam: return MeleeAnim.Thrust;
                case FormSlot.Throw: return MeleeAnim.Hook;
                case FormSlot.Slam: return MeleeAnim.Slam;
                default: return MeleeAnim.Cross;
            }
        }

        // ------------------------------------------------------------------ shapes of the hits

        /// <summary>How strong the beam is after this many seconds (0.35 at once, 1 when it has grown).</summary>
        public static float BeamPower(float seconds) { return Mathf.Clamp01(0.35f + 0.65f * Mathf.Clamp01(seconds / BeamGrow)); }

        /// <summary>The steepest way down the beam takes against a swarm: from the height of his palms it meets the floor 12 m on.</summary>
        public const float BeamDip = 0.1f;

        /// <summary>
        /// The way of the beam against a swarm. Aimed at the feet of the nearest one it would end in the floor two metres on, so it
        /// stays nearly level and runs through them all. Straight down stays straight down.
        /// </summary>
        public static Vector3 LevelBeam(Vector3 way)
        {
            if (way.y >= -BeamDip) return way;
            float flat = Mathf.Sqrt(way.x * way.x + way.z * way.z);
            if (flat < 0.05f) return way;
            float s = Mathf.Sqrt(1f - BeamDip * BeamDip) / flat;
            return new Vector3(way.x * s, -BeamDip, way.z * s);
        }

        /// <summary>How far the beam bites to both sides of its line: Ember widens, Storm and Glass stay thin, Void is a ball at the end.</summary>
        public static float BeamHalf(WarFamily f, float share, float power, bool crowd)
        {
            float half;
            switch (f)
            {
                case WarFamily.Ember: half = Mathf.Lerp(0.35f, 1.6f, Mathf.Clamp01(share)) * (0.6f + 0.4f * power); break;
                case WarFamily.Storm: half = 0.55f; break;
                case WarFamily.Void: half = VoidBall(power); break;
                default: half = 0.4f; break;
            }
            return half * (crowd ? Crowd : 1f);
        }

        /// <summary>Radius of the dark ball at the end of the Void beam, and how far it drags.</summary>
        public static float VoidBall(float power) { return Mathf.Lerp(0.7f, 1.3f, Mathf.Clamp01(power)); }
        public const float VoidDrag = 5f, VoidDragSpeed = 5.5f;

        /// <summary>The Glass ray splits behind the first body into two more, this many degrees aside, each worth this part.</summary>
        public const float SplitDegrees = 14f, SplitShare = 0.6f;

        /// <summary>True when a point (flat, in his own frame: x to the right, z ahead) lies in a wave of this reach and half angle.</summary>
        public static bool InWave(float x, float z, float reach, float halfAngle, float girth)
        {
            float far = Mathf.Sqrt(x * x + z * z);
            if (far - girth > reach) return false;
            if (far < girth + 0.6f) return true;
            float off = Mathf.Abs(Mathf.Atan2(x, z)) * Mathf.Rad2Deg - Mathf.Atan2(girth, far) * Mathf.Rad2Deg;
            return off <= halfAngle;
        }

        /// <summary>True when a point lies in the lane of a shockwave: z metres ahead, x aside.</summary>
        public static bool InLane(float x, float z, float reach, float half, float girth)
        {
            return z > -0.3f - girth && z - girth <= reach && Mathf.Abs(x) - girth <= half;
        }

        /// <summary>Seconds of fighting between two lessons of the hands, and how many of them one fight brings.</summary>
        public const float LessonEvery = 13f;
        public const int LessonsPerFight = 2;

        private static readonly HandMove[] LessonOrder =
        {
            HandMove.Fists, HandMove.Palm, HandMove.Clap, HandMove.Charged, HandMove.UpperSlam, HandMove.Beam, HandMove.Volley, HandMove.Pound, HandMove.Dash
        };

        /// <summary>The next hand move a player is told about in a fight: the simple ones first. The giant hand waits for a swaying enemy. Count = nothing left.</summary>
        public static HandMove NextLesson(System.Func<HandMove, bool> known)
        {
            for (int i = 0; i < LessonOrder.Length; i++) if (!known(LessonOrder[i])) return LessonOrder[i];
            return HandMove.Count;
        }

        /// <summary>
        /// Which target a finger of the volley goes for: all five into a single one, else spread over them from the middle outwards.
        /// </summary>
        public static int TargetOfFinger(int finger, int targets, bool locked)
        {
            if (targets <= 0) return -1;
            return locked || targets == 1 ? 0 : finger % targets;
        }
    }
}
