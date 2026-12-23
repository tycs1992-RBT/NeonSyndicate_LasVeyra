using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// Keeps quest places where a player can really stand. Every drawn stone, trunk and crystal is solid now, so a place
    /// that was put down before by its map point alone can lie inside one. Such a place moves to the nearest open ground;
    /// all others stay exactly where the quest file puts them.
    /// </summary>
    public static class QuestStand
    {
        /// <summary>How far a place may move, ring by ring.</summary>
        private static readonly float[] Rings = { 1.6f, 3f, 4.5f, 6.5f, 9f, 12f, 16f };

        /// <summary>From how far away a prompt, a person or a small thing on the ground is used.</summary>
        private const float Reach = 2.2f;

        /// <summary>The place itself when somebody can stand beside it with nothing between, else the nearest spot where that works.</summary>
        public static Vector3 Near(Vector3 g)
        {
            if (WorldBounds.IsUnderground(g) || Good(g)) return g;
            for (int ring = 0; ring < Rings.Length; ring++)
            {
                int n = ring < 2 ? 8 : 16;
                for (int i = 0; i < n; i++)
                {
                    float a = (i + (ring & 1) * 0.5f) / n * Mathf.PI * 2f;
                    Vector3 c = QuestWorld.Ground(g + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * Rings[ring]);
                    // Never up on a roof or a ledge, never down into a trench.
                    if (Mathf.Abs(c.y - g.y) > 2.2f && Mathf.Abs(c.y) > 2.2f) continue;
                    if (Free(c) && Good(c)) return c;
                }
            }
            return g;
        }

        /// <summary>True when a person can walk up to this point: at least three free spots around it with an open line to it.</summary>
        private static bool Good(Vector3 g)
        {
            if (Closed(g)) return false;
            int open = 0;
            for (int i = 0; i < 12; i++)
            {
                float a = i * Mathf.PI / 6f;
                Vector3 c = g + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * (Reach * 0.62f);
                RaycastHit hit;
                if (!Physics.Raycast(c + Vector3.up * 1.2f, Vector3.down, out hit, 2.6f, Layers.WorldMask, QueryTriggerInteraction.Ignore)) continue;
                if (!Free(hit.point)) continue;
                if (Physics.Linecast(hit.point + Vector3.up * 1.25f, g + Vector3.up * 0.8f, Layers.WorldMask, QueryTriggerInteraction.Ignore)) continue;
                if (++open >= 3) return true;
            }
            return false;
        }

        private static bool Free(Vector3 ground)
        {
            return !Physics.CheckCapsule(ground + Vector3.up * 0.5f, ground + Vector3.up * 1.5f, 0.32f, Layers.WorldMask, QueryTriggerInteraction.Ignore);
        }

        /// <summary>
        /// True when stone closes a point on every side and from above. From the inside a drawn stone cannot be felt, so the
        /// lines go inwards.
        /// </summary>
        public static bool Closed(Vector3 g)
        {
            Vector3 c = g + Vector3.up * 1.1f;
            for (int i = 0; i < 12; i++)
            {
                float a = i * Mathf.PI / 6f;
                if (!Physics.Linecast(c + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * 5f, c, Layers.WorldMask, QueryTriggerInteraction.Ignore)) return false;
            }
            return Physics.Linecast(c + Vector3.up * 14f, c, Layers.WorldMask, QueryTriggerInteraction.Ignore);
        }
    }
}
