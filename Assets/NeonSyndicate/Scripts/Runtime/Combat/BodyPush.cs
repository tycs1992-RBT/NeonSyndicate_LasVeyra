using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// Moves a person or a creature that is pushed, pulled or steps aside. Only Malik has a mover that takes a push, everybody
    /// else walks by his own brain, so this sweeps a ball along the step: never through a wall, never over an edge.
    /// </summary>
    public static class BodyPush
    {
        /// <summary>The ball that is swept, how high it rides over the feet, and how far it keeps off a wall.</summary>
        private const float Ball = 0.28f, High = 0.9f, Gap = 0.12f;

        /// <summary>One flat step of somebody. False when a wall, an edge or his state stops it, then the push is over.</summary>
        public static bool Step(CharacterBase who, Vector3 way)
        {
            if (who == null || who.IsDead || who.IsRagdolled || who.InVehicle) return false;
            NpcController n = who as NpcController;
            if (n != null && n.CarriedH8S) return false;
            way.y = 0f;
            float far = way.magnitude;
            if (far < 0.0001f) return true;
            if (!Clear(who, way, far)) return false;
            who.transform.position += way;
            return true;
        }

        /// <summary>True when there is room for him along the whole way.</summary>
        public static bool Room(CharacterBase who, Vector3 way)
        {
            way.y = 0f;
            float far = way.magnitude;
            return who != null && (far < 0.0001f || Clear(who, way, far));
        }

        private static bool Clear(CharacterBase who, Vector3 way, float far)
        {
            Vector3 from = who.transform.position + Vector3.up * High, dir = way / far;
            RaycastHit hit;
            // The ray as well: a ball that already touches a wall does not see it.
            if (Physics.Raycast(from, dir, far + Ball, Layers.WorldMask, QueryTriggerInteraction.Ignore)) return false;
            if (Physics.SphereCast(from, Ball, dir, out hit, far + Gap, Layers.WorldMask, QueryTriggerInteraction.Ignore)) return false;
            // Whoever stands on the ground keeps ground under him; whoever flies only needs the air to be free.
            return !Floor(from) || Floor(from + way);
        }

        private static bool Floor(Vector3 from)
        {
            return Physics.Raycast(from, Vector3.down, High + 0.7f, Layers.WorldMask | (1 << Layers.Debris), QueryTriggerInteraction.Ignore);
        }
    }
}
