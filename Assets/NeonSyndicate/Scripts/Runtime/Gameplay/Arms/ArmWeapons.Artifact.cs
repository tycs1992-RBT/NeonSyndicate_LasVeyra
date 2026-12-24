using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// What the effects of the worn Artifact borrow from the gauntlets, so that both find, drag and hold their enemies by the
    /// same rules: never a child, a protected person, an ally or the pet, and never the one he may counter now.
    /// </summary>
    public sealed partial class ArmWeapons
    {
        /// <summary>The enemies around a point, copied into a list of the caller (the lists in here are used again by every blow).</summary>
        internal void FoesNear(PlayerController p, Vector3 at, float radius, List<CharacterBase> into)
        {
            into.Clear();
            List<CharacterBase> foes = Foes(p, at, radius);
            for (int i = 0; i < foes.Count; i++) into.Add(foes[i]);
        }

        internal static bool MayHit(CharacterBase c) { return Fair(c); }

        internal static bool InSight(Vector3 from, CharacterBase c) { return Seen(from, c); }

        /// <summary>The floor under a point (a roof over him never counts). False when there is none near.</summary>
        internal static bool Floor(Vector3 at, out Vector3 ground) { return Under(at, 1.2f, 3f, out ground); }

        /// <summary>How wide an enemy is from its middle.</summary>
        internal static float Wide(CharacterBase c) { return Girth(c); }

        /// <summary>Small enough to be dragged, not one of a swarm (HordeSwarm moves those), and not open to his counter.</summary>
        internal static bool MayDrag(PlayerController p, CharacterBase c) { return Fair(c) && !Creature.InSwarm(c) && LightOne(c) && !Countered(p, c); }

        /// <summary>Drags somebody this far over the next moments, eight at once at the most.</summary>
        internal void DragBy(CharacterBase c, Vector3 way) { Drag(c, way); }
    }
}
