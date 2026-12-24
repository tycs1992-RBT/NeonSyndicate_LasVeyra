using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// One object as the world knows it, near or far: where it stands, whether it is open, and what it is doing right now. The
    /// whole map holds some six hundred of these; only the few round him wear a body (WorldObject).
    /// </summary>
    internal sealed class WorldThing
    {
        public ObjSpot Spot;
        /// <summary>Its saved bit (WorldObjectTable.Bit), or -1 when nothing of it is kept.</summary>
        public int Bit = -1;
        /// <summary>The hidden place it belongs to, or -1 for the open world.</summary>
        public int Place = -1;
        public bool Open, Hidden, Veil, Wild;
        /// <summary>Prism: turns so far. Node: hits so far. Posts: a bit for each lit one. Bridge: how often it grew. Lift and slab: 1 while it goes to its far end.</summary>
        public int Step;
        /// <summary>Lift and slab: how far along its way it is, 0 to 1. Prism: how long its beam has rested on the lock.</summary>
        public float Way;
        /// <summary>Lift and slab: how far it stands from where it began, in the world.</summary>
        public Vector3 Moved;
        /// <summary>When a bridge wilts or lit posts go dark. No hit counts before Again. The sign over it shows until SignUntil.</summary>
        public float Until, Again, SignUntil;
        public WarFamily Sign;
        /// <summary>The body it wears while he is near.</summary>
        public WorldObject Body;
        /// <summary>What its Link points at, the first thing that holds it shut, and the next holder of the same thing.</summary>
        public WorldThing To, Lock, NextLock;
        /// <summary>The next thing in the same 64 m cell.</summary>
        public WorldThing NextInCell;

        public ObjKind Kind { get { return Spot.Kind; } }

        /// <summary>The first thing that still holds this one shut, or null.</summary>
        public WorldThing HeldBy
        {
            get
            {
                for (WorldThing l = Lock; l != null; l = l.NextLock) if (!l.Open) return l;
                return null;
            }
        }

        /// <summary>The thing where it is now (lifts and slabs move).</summary>
        public ObjSpot Now
        {
            get
            {
                ObjSpot s = Spot;
                s.At += Moved;
                return s;
            }
        }

        /// <summary>The middle of the thing at the height of a hand, for lights, sounds and signs.</summary>
        public Vector3 Middle { get { return Spot.At + Moved + Vector3.up * (Spot.Kind == ObjKind.PullSlab ? 0.2f : Mathf.Min(1.5f, WorldObjectLook.Size(Spot.Kind).y * 0.5f)); } }
    }

    /// <summary>
    /// One of the 48 bodies that stand in for the objects near him: the look, its solid boxes, the prompt of a stele or a chest.
    /// It has no Update; WorldObjects moves what moves. Bullets and fists tell it, and it tells the system.
    /// </summary>
    public sealed class WorldObject : MonoBehaviour, IDamageable
    {
        internal WorldThing Of;
        internal GameObject Look;
        internal ObjKind LookKind;
        internal WarFamily LookFamily;
        internal readonly List<BoxCollider> Boxes = new List<BoxCollider>(6);
        /// <summary>The floor of a lift or a slab: it moves, and he with it.</summary>
        internal Transform Carrier;
        internal BoxCollider CarrierBox;
        /// <summary>The part of the look that the system moves (Lift, Slab, Head), found once for each look.</summary>
        internal Transform Mover;
        /// <summary>Prism: where its head looks now, in degrees. Lift: how far it has woken, 0 to 1.</summary>
        internal float Turned, Risen;
        internal Interactable Prompt;
        internal GameObject Beam;
        /// <summary>The solid boxes change at this moment (while a thing opens they still stand), 0 for no change.</summary>
        internal float SolidsAt;

        /// <summary>Only what breaks under any hit counts as a target; a gun shows no hit mark on a door.</summary>
        public bool IsAlive { get { return Of != null && !Of.Open && WorldObjectTable.AnyHit(Of.Kind); } }

        public void TakeDamage(DamageInfo info)
        {
            if (Of != null && WorldObjects.Instance != null) WorldObjects.Instance.Hurt(Of, info);
        }
    }
}
