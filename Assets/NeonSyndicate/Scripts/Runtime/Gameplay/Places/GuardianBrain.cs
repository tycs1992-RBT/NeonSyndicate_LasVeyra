using System;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>The keeper of a hidden place: a rank 2 captain in the dress of a boss with moves of his own. Stand in.</summary>
    public sealed class GuardianBrain : MonoBehaviour
    {
        /// <summary>He fell.</summary>
        public event Action Fell;

        /// <summary>Puts the guardian of a place on its spot, warded until Unward is called.</summary>
        public static NpcController Spawn(PlaceSite s, Vector3 at, float yaw) { return null; }

        /// <summary>The wheel was solved: his ward breaks and the fight begins.</summary>
        public void Unward() { }

        private void RaiseFell() { if (Fell != null) Fell(); }
    }
}
