using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// The movement profile of a pet in one of its four stages: how much room it takes, how far it stands from him, how high it
    /// hovers and how fast it is. Everything else (texts, colours, moves) stays as in the profile of its heart. Made once per
    /// profile and stage. Engine-free apart from the profile class.
    /// </summary>
    public static class PetStageProfile
    {
        private static readonly Dictionary<CompanionProfile, CompanionProfile[]> Made = new Dictionary<CompanionProfile, CompanionProfile[]>();

        public static void ResetStatics() { Made.Clear(); }

        /// <summary>This pet in this stage.</summary>
        public static CompanionProfile For(CompanionProfile p, int stage)
        {
            if (p == null) return null;
            stage = PetStageRules.Limit(stage);
            CompanionProfile[] four;
            if (!Made.TryGetValue(p, out four)) Made[p] = four = new CompanionProfile[PetStageRules.Count];
            if (four[stage] == null) four[stage] = Make(p, stage);
            return four[stage];
        }

        private static CompanionProfile Make(CompanionProfile p, int stage)
        {
            CompanionProfile s = p.Copy();
            s.Title = PetStageRules.Title(p.Archetype, stage);
            s.BodyHeight = PetStageRules.BodyHeight(p.Archetype, stage);
            s.BodyRadius = PetStageRules.BodyRadius(stage);
            s.FollowDistance = PetStageRules.Beside(stage);
            if (p.HoverHeight > 0f) s.HoverHeight = PetStageRules.Hover(stage);
            // Longer legs and wings carry it further; the small one runs as fast as it can.
            float faster = stage == PetStageRules.Master ? 1.25f : stage == PetStageRules.Senior ? 1.12f : 1f;
            s.WalkSpeed = p.WalkSpeed * faster;
            s.RunSpeed = p.RunSpeed * faster;
            s.SprintSpeed = p.SprintSpeed * faster;
            s.FlySpeed = p.FlySpeed * faster;
            s.TurnRate = p.TurnRate * (stage == PetStageRules.Master ? 0.62f : stage == PetStageRules.Senior ? 0.8f : 1f);
            return s;
        }
    }
}
