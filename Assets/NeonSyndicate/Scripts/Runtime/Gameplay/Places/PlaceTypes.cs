using System;
using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>The six hidden places of the open world.</summary>
    public enum PlaceId { Kiln = 0, Choir = 1, Tide = 2, Cage = 3, Rime = 4, Well = 5 }

    /// <summary>Where a hidden place stands and whether its Artifact was taken.</summary>
    public sealed class PlaceSite
    {
        public PlaceId Id;
        public string Name;
        public WarFamily Family;
        public Vector3 Origin;
        public float Yaw;
        public bool Done;
    }

    /// <summary>What a built place hands to PlaceSystem: its doors, rooms, lamps and the spots for objects.</summary>
    public sealed class PlaceParts
    {
        /// <summary>The five doors in the order he meets them: gate, wheel, breach, guardian, shrine.</summary>
        public Transform[] Doors = new Transform[5];
        public Vector3 BreachCentre, GuardianCentre, GuardianSpawn, ShrineSpot, ShortCutEnd;
        public float BreachRadius, GuardianRadius;
        public Vector3[] Lamps = new Vector3[0];
        public List<ObjSpot> Objects = new List<ObjSpot>();
        /// <summary>Opens (true) or shuts a door by its number. The place moves the door itself.</summary>
        public Action<int, bool> SetDoor;
        /// <summary>Shows the place as done: quiet, lit, its short cut open.</summary>
        public Action<bool> SetDone;
    }

    /// <summary>Every kind of thing a gauntlet can open, wake, break or grow.</summary>
    public enum ObjKind
    {
        GlassDoor, ColdBrazier, IcePlug, ThornHedge, WaxSeal,
        DeadLift, DeadGate, DeadBeacon, ChainPosts, DeadPump,
        CrackedWall, PullSlab, Keystone, HollowBoulder, AnchorRing,
        BridgeSeed, Prism, BeamLock, MirrorStair, LightCage,
        WheelLock, Node, Stele, Breakable, EchoChest
    }

    /// <summary>One object in the world. Id is stable (saves remember it), Link is the object it works on (-1 for none).</summary>
    [Serializable]
    public struct ObjSpot
    {
        public ObjKind Kind;
        public WarFamily Family;
        public Vector3 At;
        public float Yaw;
        public int Id, Link;
    }
}
