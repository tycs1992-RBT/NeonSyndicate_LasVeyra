using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// The forged gauntlets, run 5: where the row of mastery studs sits on the cuff, and the heart crystal on the back
    /// of the hand that grows with the core of Hearthspire. All numbers for the RIGHT hand in the axes of the game's
    /// bones (see LookGloveRules); the seats of the studs are the STUDS lines of tools/look/blender/hand_forge.py.
    /// </summary>
    public static partial class LookGloveRules
    {
        /// <summary>The row of studs on the outside of the cuff: one for each mastery level of a form. The heart crystal has five sizes.</summary>
        public const int MasterySteps = 5, CoreSteps = 5;
        /// <summary>File of one stud: its seat at the origin, its stone looks along +x.</summary>
        public const string Stud = "glove_stud";
        /// <summary>Length of the forearm the cuffs were made for, and where round the arm the row of studs runs (0 the thumb side, 90 the back of the hand, 180 the side a camera behind him sees).</summary>
        public const float ForeLength = 0.268f, StudAngle = 168f;

        /// <summary>Where along the forearm the five studs sit, as shares of its length from the elbow.</summary>
        private static readonly float[] StudAlong = { 0.40f, 0.47f, 0.54f, 0.61f, 0.68f };
        /// <summary>How high the metal of each family's cuff stands over the sleeve under each stud, in metres.</summary>
        private static readonly float[][] StudSeat =
        {
            new[] { 0.0163f, 0.0176f, 0.0160f, 0.0177f, 0.0161f },
            new[] { 0.0121f, 0.0125f, 0.0109f, 0.0118f, 0.0103f },
            new[] { 0.0193f, 0.0168f, 0.0182f, 0.0168f, 0.0161f },
            new[] { 0.0118f, 0.0124f, 0.0135f, 0.0119f, 0.0130f }
        };
        /// <summary>The sleeve of the forearm the cuffs were made on: where along it, and half its width to the thumb side and to the back of the hand.</summary>
        private static readonly float[] SleeveAt = { 0f, 0.10f, 0.20f, ForeLength };
        private static readonly float[] SleeveThumb = { 0.047f, 0.047f, 0.049f, 0.052f };
        private static readonly float[] SleeveBack = { 0.046f, 0.046f, 0.046f, 0.046f };
        /// <summary>The socket of the heart crystal on the hand bone, on a hand the parts were made for, before the back plate's roll and step.</summary>
        public static readonly Vector3 HeartSocket = new Vector3(0.0262f, -0.042f, 0f);
        /// <summary>The core stone on the back of the cuff near the wrist: where along the forearm (share of its length), how high each family's metal stands there, and how much bigger than the heart on the hand it is.</summary>
        public const float CoreAlong = 0.86f, CoreBigger = 1.3f;
        private static readonly float[] CoreSeat = { 0.0144f, 0.0110f, 0.0159f, 0.0111f };
        private static readonly float[] HeartSizes = { 0.56f, 0.67f, 0.78f, 0.89f, 1f };

        /// <summary>File of the heart crystal of a family, at its full size.</summary>
        public static string Heart(int family) { return "glove_" + Family(family) + "_heart"; }

        /// <summary>File of the family's crest (coals, prongs, crescent, fan): hung exactly like the cuff, so a named pair can hide it and hang its own.</summary>
        public static string Crest(int family) { return "glove_" + Family(family) + "_crest"; }

        /// <summary>How many studs are lit for a mastery level (1 to 5): one for each level he has reached.</summary>
        public static int StudsLit(int masteryLevel) { return Mathf.Clamp(masteryLevel, 0, MasterySteps); }

        /// <summary>The step of the heart crystal (1 to 5) for a level of Hearthspire's core.</summary>
        public static int CoreStep(int coreLevel) { return Mathf.Clamp(coreLevel, 1, CoreSteps); }

        /// <summary>How big the heart crystal is at a step, as a share of its full size.</summary>
        public static float HeartSize(int step) { return HeartSizes[Mathf.Clamp(step, 1, CoreSteps) - 1]; }

        /// <summary>How bright the heart crystal is at a step: dim at the first, half again as bright as the plates at the last.</summary>
        public static float HeartGlow(int step) { return 0.7f + 0.2f * (Mathf.Clamp(step, 1, CoreSteps) - 1); }

        /// <summary>
        /// A point on or over the sleeve of the right forearm on a body the parts were made for: along from the elbow in
        /// metres, round in degrees (see StudAngle), out off the sleeve in metres. Also gives the way out of the sleeve there.
        /// </summary>
        public static Vector3 OnSleeve(float along, float round, float outBy, out Vector3 way)
        {
            float thumb = Table(along, SleeveThumb), back = Table(along, SleeveBack);
            float c = Mathf.Cos(round * Mathf.Deg2Rad), s = Mathf.Sin(round * Mathf.Deg2Rad);
            way = new Vector3(s / back, 0f, c / thumb).normalized;
            return new Vector3(back * s, -along, thumb * c) + way * outBy;
        }

        /// <summary>One stud of the mastery row (0 next to the elbow, 4 at the wrist), hung on the forearm like the cuff.</summary>
        public static GlovePiece StudPiece(int family, int stud, float bodyScale)
        {
            int f = ((family % Families) + Families) % Families;
            stud = Mathf.Clamp(stud, 0, MasterySteps - 1);
            float big = bodyScale / MadeFor;
            Vector3 way;
            Vector3 at = OnSleeve(ForeLength * StudAlong[stud], StudAngle, StudSeat[f][stud], out way);
            // The part's stone looks along +x; a turn round the arm by this many degrees lets it look out of the sleeve.
            float roll = Mathf.Atan2(way.x, way.z) * Mathf.Rad2Deg - 90f;
            return new GlovePiece { Part = Stud, Bone = GloveBone.Forearm, At = at * big, Along = Vector3.down, Roll = roll, Scale = new Vector3(big, big, big) };
        }

        /// <summary>The heart crystal on the back of the hand at a step (1 to 5): it sits in the socket of the back plate and grows out of it.</summary>
        public static GlovePiece HeartPiece(int family, int step, float handScale)
        {
            float hand = handScale / MadeFor, size = hand * HeartSize(step);
            float turn = BackRoll * Mathf.Deg2Rad, c = Mathf.Cos(turn), s = Mathf.Sin(turn);
            Vector3 socket = HeartSocket * hand;
            Vector3 turned = new Vector3(socket.x * c + socket.z * s, socket.y, -socket.x * s + socket.z * c);
            return new GlovePiece { Part = Heart(family), Bone = GloveBone.Hand, At = BackStep * handScale + turned, Along = Vector3.down, Roll = BackRoll, Scale = new Vector3(size, size, size) };
        }

        /// <summary>The heart crystal again as one bigger stone on the back of the cuff at the wrist, where a camera behind him sees the core level (step 1 to 5).</summary>
        public static GlovePiece CorePiece(int family, int step, float bodyScale)
        {
            int f = ((family % Families) + Families) % Families;
            float big = bodyScale / MadeFor, size = big * CoreBigger * HeartSize(step);
            Vector3 way;
            Vector3 at = OnSleeve(ForeLength * CoreAlong, StudAngle, CoreSeat[f], out way);
            float roll = Mathf.Atan2(way.x, way.z) * Mathf.Rad2Deg - 90f;
            return new GlovePiece { Part = Heart(family), Bone = GloveBone.Forearm, At = at * big, Along = Vector3.down, Roll = roll, Scale = new Vector3(size, size, size) };
        }

        private static float Table(float along, float[] wide)
        {
            if (along <= SleeveAt[0]) return wide[0];
            for (int i = 1; i < SleeveAt.Length; i++)
                if (along <= SleeveAt[i]) return Mathf.Lerp(wide[i - 1], wide[i], (along - SleeveAt[i - 1]) / (SleeveAt[i] - SleeveAt[i - 1]));
            return wide[wide.Length - 1];
        }
    }
}
