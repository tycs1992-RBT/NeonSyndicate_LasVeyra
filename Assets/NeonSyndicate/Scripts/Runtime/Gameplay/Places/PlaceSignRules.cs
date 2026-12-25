using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>One piece of the sign that hangs over a hidden place: a crystal of a family, or a stone (Family -1).</summary>
    public struct SignPiece
    {
        public int Family;
        /// <summary>Its foot, measured from the axis the sign turns round.</summary>
        public Vector3 At;
        /// <summary>How tall it is in metres, how it is turned and how far it leans away from the axis, in degrees.</summary>
        public float Tall, Yaw, Lean;
    }

    /// <summary>
    /// What hangs in the sky over the hidden places, so that one sees from over a kilometre away that something is there.
    /// Pure numbers, no engine: sparks of ember crystal over the Kiln, a double stair of stones and void crystals over the
    /// Tidegrave, a crown of storm crystals round the Stormcage, blades of glass about a flame over Rimehollow, and a small
    /// crown over the Veilwell, where a tower stands that only the Veil shows. The Choir hangs in the sky by itself.
    /// </summary>
    public static class PlaceSignRules
    {
        /// <summary>The mirage of the tower is gone at this distance and full at that one.</summary>
        public const float MirageGone = 70f, MirageFull = 190f;
        /// <summary>From how far a sign is drawn at all.</summary>
        public const float SeenFrom = 2800f;

        /// <summary>The foot of the axis in the place's own frame.</summary>
        public static Vector3 Axis(PlaceId id)
        {
            switch (id)
            {
                case PlaceId.Kiln: return new Vector3(1.5f, 0f, 8f);
                case PlaceId.Tide: return new Vector3(13.85f, 0f, 23.54f);
                case PlaceId.Cage: return new Vector3(0f, 0f, 22f);
                case PlaceId.Rime: return new Vector3(0f, 0f, 76f);
                default: return new Vector3(0f, 0f, 22f);
            }
        }

        /// <summary>How fast the sign turns, in degrees a second.</summary>
        public static float Turn(PlaceId id)
        {
            switch (id)
            {
                case PlaceId.Kiln: return 5f;
                case PlaceId.Tide: return 3.2f;
                case PlaceId.Cage: return 7f;
                case PlaceId.Rime: return 2.4f;
                case PlaceId.Well: return 4f;
                default: return 0f;
            }
        }

        /// <summary>The pieces of a sign; empty for the Choir.</summary>
        public static List<SignPiece> Pieces(PlaceId id)
        {
            List<SignPiece> all = new List<SignPiece>(40);
            switch (id)
            {
                case PlaceId.Kiln:
                    for (int i = 0; i < 12; i++)
                    {
                        float t = i / 11f;
                        Add(all, 0, 97f * i, 2.5f + 10f * t, 62f + 66f * t * t, 9.5f - 6f * t, 10f + 16f * t);
                    }
                    break;
                case PlaceId.Tide:
                    for (int arm = 0; arm < 2; arm++)
                        for (int i = 0; i < 14; i++)
                        {
                            float t = i / 13f;
                            bool crystal = i % 3 == 1;
                            Add(all, crystal ? 2 : -1, arm * 180f + 470f * t, 17f - 11f * t, 40f + 122f * t, crystal ? 12f - 5f * t : 6.5f - 3f * t, crystal ? 6f : 24f);
                        }
                    break;
                case PlaceId.Cage:
                    for (int i = 0; i < 12; i++) Add(all, 1, 30f * i, 28f, (i & 1) == 0 ? 86f : 91f, (i & 1) == 0 ? 12f : 8f, 16f);
                    for (int i = 0; i < 6; i++) Add(all, 1, 60f * i + 15f, 12f, 108f, 6.5f, 10f);
                    Add(all, 1, 0f, 0f, 113f, 16f, 0f);
                    break;
                case PlaceId.Rime:
                    for (int i = 0; i < 10; i++) Add(all, 3, 36f * i, 17f, (i & 1) == 0 ? 48f : 52f, (i & 1) == 0 ? 15f : 10f, 20f);
                    Add(all, 0, 0f, 0f, 49f, 16f, 0f);
                    break;
                case PlaceId.Well:
                    for (int i = 0; i < 7; i++) Add(all, 2, 360f / 7f * i, 10f, 66f, 5.5f, 14f);
                    Add(all, 2, 0f, 0f, 68f, 14f, 0f);
                    break;
            }
            return all;
        }

        private static void Add(List<SignPiece> all, int family, float degrees, float radius, float high, float tall, float lean)
        {
            float a = degrees * Mathf.Deg2Rad;
            all.Add(new SignPiece { Family = family, At = new Vector3(Mathf.Sin(a) * radius, high, Mathf.Cos(a) * radius), Tall = tall, Yaw = degrees, Lean = lean });
        }

        /// <summary>
        /// How strongly the mirage of the tower stands in the air, 0 to 1: never near, never in the Veil (there the tower is
        /// real), and from afar it comes and goes slowly without ever leaving the eye alone for long.
        /// </summary>
        public static float Mirage(float distance, float seconds, float veil)
        {
            float t = Mathf.Clamp01((distance - MirageGone) / (MirageFull - MirageGone));
            float breath = 0.5f + 0.5f * Mathf.Sin(seconds * 0.55f);
            return t * t * (3f - 2f * t) * (0.42f + 0.50f * breath) * Mathf.Clamp01(1f - 3f * veil);
        }
    }
}
