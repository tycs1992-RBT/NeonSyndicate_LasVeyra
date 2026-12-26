using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// The proportions of the five pets in their four stages (0 baby, 1 junior, 2 senior, 3 master). It is the same animal
    /// growing up: a baby has a big head, short legs and stubby wings, a junior reaches to his hip, a senior is long in the leg
    /// and broad in the back so that it can carry him, a master is a great beast. The skeleton follows from these numbers, the
    /// sculpted bodies (Resources/Look/Beasts/pet_(archetype)_s(stage).bytes) are made on it in Blender. Pure and deterministic.
    /// </summary>
    public static class PetStageLooks
    {
        /// <summary>How many stages there are.</summary>
        public const int Count = 4;

        /// <summary>One row of growth: what the stage does to the numbers of today's body.</summary>
        private readonly struct Growth
        {
            public readonly float Scale, Head, Neck, Leg, Body, Tail, Wing, Bulk;

            public Growth(float scale, float head, float neck, float leg, float body, float tail, float wing, float bulk)
            {
                Scale = scale;
                Head = head;
                Neck = neck;
                Leg = leg;
                Body = body;
                Tail = tail;
                Wing = wing;
                Bulk = bulk;
            }
        }

        //                                                     scale head  neck  leg   body  tail  wing  bulk
        private static readonly Growth[] Glint = { new Growth(0.62f, 1.38f, 0.72f, 0.72f, 0.82f, 0.70f, 0.60f, 1.08f), new Growth(1.95f, 0.98f, 1.10f, 1.06f, 1.00f, 1.00f, 1.00f, 1.00f), new Growth(3.90f, 0.80f, 1.45f, 1.26f, 1.06f, 1.00f, 1.16f, 1.40f), new Growth(6.60f, 0.74f, 1.60f, 1.24f, 1.10f, 1.05f, 1.22f, 1.50f) };
        private static readonly Growth[] Hob = { new Growth(0.46f, 1.45f, 0.85f, 0.85f, 0.70f, 0.50f, 1f, 1.10f), new Growth(1.45f, 1.05f, 1.10f, 1.15f, 0.84f, 0.62f, 1f, 1.05f), new Growth(2.45f, 0.92f, 1.35f, 1.42f, 0.86f, 0.60f, 1f, 1.05f), new Growth(3.90f, 0.88f, 1.45f, 1.50f, 0.90f, 0.66f, 1f, 1.20f) };
        private static readonly Growth[] Skein = { new Growth(0.55f, 1.40f, 0.75f, 0.80f, 0.80f, 0.55f, 0.55f, 1.12f), new Growth(1.75f, 1.00f, 1.10f, 1.15f, 1.00f, 0.90f, 0.95f, 1.30f), new Growth(3.40f, 0.82f, 1.35f, 1.40f, 1.00f, 0.92f, 1.10f, 2.00f), new Growth(5.60f, 0.78f, 1.50f, 1.42f, 1.04f, 1.00f, 1.20f, 2.20f) };
        private static readonly Growth[] Jackal = { new Growth(0.33f, 1.42f, 0.75f, 0.74f, 0.84f, 0.70f, 1f, 2.30f), new Growth(0.98f, 1.02f, 1.00f, 1.00f, 1.00f, 1.00f, 1f, 1.90f), new Growth(1.86f, 0.88f, 1.15f, 1.12f, 1.02f, 1.00f, 1f, 2.60f), new Growth(2.95f, 0.86f, 1.25f, 1.16f, 1.06f, 1.10f, 1f, 2.90f) };
        private static readonly Growth[] Wyvern = { new Growth(0.45f, 1.40f, 0.70f, 0.76f, 0.80f, 0.60f, 0.58f, 1.12f), new Growth(1.45f, 1.00f, 1.05f, 1.08f, 1.00f, 0.92f, 0.95f, 1.00f), new Growth(2.85f, 0.84f, 1.25f, 1.30f, 1.02f, 0.95f, 1.12f, 1.65f), new Growth(4.80f, 0.80f, 1.40f, 1.34f, 1.06f, 1.02f, 1.22f, 1.80f) };

        private static Growth Row(string archetype, int stage)
        {
            Growth[] g = archetype == BondIds.AshWarden ? Hob : archetype == BondIds.StormSkimmer ? Skein : archetype == BondIds.NeonJackal ? Jackal : archetype == BondIds.VioletWyvern ? Wyvern : Glint;
            return g[Mathf.Clamp(stage, 0, Count - 1)];
        }

        /// <summary>The look of a pet in a stage. The colours are those of the pet, whatever its stage.</summary>
        public static CreatureLook For(string archetype, int seed, int stage)
        {
            CreatureLook k = CompanionLooks.For(archetype, seed, 0);
            Growth g = Row(archetype, stage);
            k.Scale *= g.Scale;
            k.HeadSize *= g.Head;
            k.NeckLength *= g.Neck;
            k.LegLength *= g.Leg;
            k.BodyLength *= g.Body;
            k.TailLength *= g.Tail;
            k.WingSpan *= g.Wing;
            k.Bulk *= g.Bulk;
            k.GlowStrength *= 1f + 0.12f * stage;
            if (archetype == BondIds.QuartzGuide) k.Horns = stage >= 2 ? 3 : 1;
            return k;
        }
    }
}
