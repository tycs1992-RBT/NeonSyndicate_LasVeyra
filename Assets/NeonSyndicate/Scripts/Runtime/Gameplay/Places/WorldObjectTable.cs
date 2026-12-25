using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>What an object pays once: crystals of its family, coins, Shard Chunks, or a piece of gear.</summary>
    public struct ObjPay
    {
        public int Crystals, Coins, Chunks;
        public bool Gear;
        public bool Any { get { return Crystals > 0 || Coins > 0 || Chunks > 0 || Gear; } }
    }

    /// <summary>
    /// The plain facts about the 25 kinds of things a gauntlet can work on, without the engine: their names, the family that
    /// opens each, which of them hold something else shut, what they pay, how far away a strike still reaches them, and where
    /// the saved bit of an object id lies. The looks are in WorldObjectLook, the living system in WorldObjects.
    /// </summary>
    public static class WorldObjectTable
    {
        public const int Kinds = 25;
        /// <summary>Ids 1 to 639 are the open world, each place has 63 of its own (1001 to 1063, 2001 to 2063 and so on): 1024 bits in all.</summary>
        public const int WorldIds = 640, PlaceIds = 64, Bits = 1024;
        /// <summary>A crystal node takes three hits, chained posts want all three within this many seconds.</summary>
        public const int NodeHits = 3, Posts = 3;
        public const float PostSeconds = 6f;
        /// <summary>A grown bridge lasts a minute; the third time it grows it stays for good. A beam opens its lock after two seconds.</summary>
        public const float BridgeSeconds = 60f, BeamSeconds = 2f;
        public const int BridgeForGood = 3;
        /// <summary>How long a grown bridge is, how high a mirror stair and a fallen keystone lead.</summary>
        public const float BridgeLong = 12f, StairHigh = 8.8f, RampHigh = 6.2f;
        /// <summary>A beacon marks what lies this near to it on the map.</summary>
        public const float BeaconSees = 150f;
        /// <summary>The sign over a shut thing shows from here on, until he opened this many of the kind. The button shows until he opened two of the family.</summary>
        public const float SignFrom = 7f;
        /// <summary>From here on the small crystal over a thing he does not know yet is seen, when nothing stands before it.</summary>
        public const float SeenFrom = 28f;
        public const int KnowsKind = 3, KnowsFamily = 2;
        /// <summary>Far things that are pulled (anchor ring, slab): how far away and how close to the middle of the view.</summary>
        public const float RingReach = 30f, SlabReach = 46f, PullCone = 0.985f;

        private static readonly string[] Names =
        {
            "Glass door", "Cold brazier", "Ice plug", "Thorn hedge", "Wax seal",
            "Dead lift", "Dead gate", "Dead beacon", "Chained posts", "Dead pump",
            "Cracked wall", "Pull slab", "Keystone", "Hollow boulder", "Anchor ring",
            "Bridge seed", "Prism", "Beam lock", "Mirror stair", "Light cage",
            "Wheel lock", "Crystal node", "Stele", "Urn", "Echo chest"
        };

        public static string Name(ObjKind k) { return Names[Mathf.Clamp((int)k, 0, Kinds - 1)]; }

        /// <summary>The family of a kind: Ember 0 to 4, Storm 5 to 9, Void 10 to 14, Glass 15 to 19. False for the last five.</summary>
        public static bool FamilyOf(ObjKind k, out WarFamily f)
        {
            f = (WarFamily)(Mathf.Clamp((int)k, 0, 19) / 5);
            return (int)k < 20;
        }

        /// <summary>The family that beats another in the wheel.</summary>
        public static WarFamily Better(WarFamily f)
        {
            for (int i = 0; i < 4; i++) if (GauntletRules.Beats((WarFamily)i) == f) return (WarFamily)i;
            return f;
        }

        /// <summary>
        /// The family a thing asks for. A wheel lock shows one family and wants the one that beats it. False for what needs
        /// none: nodes and urns take any hit, steles and chests are used by hand.
        /// </summary>
        public static bool Needs(ObjSpot s, out WarFamily f)
        {
            if (s.Kind != ObjKind.WheelLock) return FamilyOf(s.Kind, out f);
            f = Better(s.Family);
            return true;
        }

        /// <summary>True when any hit counts, whatever its family (it also takes bullets).</summary>
        public static bool AnyHit(ObjKind k) { return k == ObjKind.Node || k == ObjKind.Breakable; }

        /// <summary>True for a thing he uses with a button.</summary>
        /// <summary>
        /// Which of several things a flying strike goes to: the smallest number wins. What it lands on (gap within its width) comes before
        /// what merely lies on its way (meets, 0 to 1): the slab under his feet must not swallow the blow he aims at a lock.
        /// </summary>
        public static float Order(float gap, float width, float meets) { return gap <= width ? gap / (1f + gap) - 1f : meets; }

        public static bool ByHand(ObjKind k) { return k == ObjKind.Stele || k == ObjKind.EchoChest; }

        /// <summary>
        /// True when a kind holds the thing its Link points at shut until it is open itself. The others (lifts, slabs, seeds,
        /// stairs, rings, ramps, beacons) only point at where they lead.
        /// </summary>
        public static bool Holds(ObjKind k)
        {
            switch (k)
            {
                case ObjKind.DeadLift:
                case ObjKind.PullSlab:
                case ObjKind.Keystone:
                case ObjKind.AnchorRing:
                case ObjKind.BridgeSeed:
                case ObjKind.MirrorStair:
                case ObjKind.DeadBeacon:
                case ObjKind.Node:
                case ObjKind.Stele:
                case ObjKind.Breakable:
                case ObjKind.EchoChest:
                    return false;
                default:
                    return true;
            }
        }

        // ------------------------------------------------------------------ the saved bits

        /// <summary>
        /// The saved bit of an object id: 1 to 639 for itself, then 64 for each place. -1 for an id that is not kept (such an
        /// object works, but is shut again after a load). It must never change: saves are read with it.
        /// </summary>
        public static int Bit(int id)
        {
            if (id <= 0) return -1;
            if (id < WorldIds) return id;
            int place = id / PlaceRules.IdStep - 1, n = id % PlaceRules.IdStep;
            return place >= 0 && place < PlacePlanner.Count && n > 0 && n < PlaceIds ? WorldIds + place * PlaceIds + n : -1;
        }

        public static bool Read(int[] bits, int bit)
        {
            return bits != null && bit >= 0 && bit >> 5 < bits.Length && (bits[bit >> 5] & (1 << (bit & 31))) != 0;
        }

        /// <summary>Sets or clears a bit. True when it changed.</summary>
        public static bool Write(int[] bits, int bit, bool on)
        {
            if (bits == null || bit < 0 || bit >> 5 >= bits.Length || Read(bits, bit) == on) return false;
            if (on) bits[bit >> 5] |= 1 << (bit & 31);
            else bits[bit >> 5] &= ~(1 << (bit & 31));
            return true;
        }

        /// <summary>How often he opened something with a family (0 to 3), kept in two bits each.</summary>
        public static int Taught(int packed, WarFamily f) { return packed >> ((int)f * 2) & 3; }

        public static int Teach(int packed, WarFamily f)
        {
            int n = Taught(packed, f), shift = (int)f * 2;
            return n >= 3 ? packed : (packed & ~(3 << shift)) | (n + 1) << shift;
        }

        // ------------------------------------------------------------------ reach

        /// <summary>How far a point is from the box a thing fills (its frame, front to +z, standing on y 0). 0 inside it.</summary>
        public static float Gap(ObjSpot s, Vector3 size, Vector3 p)
        {
            Vector3 l = PlacePlanner.ToLocal(s.At, s.Yaw, p);
            float x = Mathf.Max(0f, Mathf.Abs(l.x) - size.x * 0.5f), z = Mathf.Max(0f, Mathf.Abs(l.z) - size.z * 0.5f);
            float y = l.y < 0f ? -l.y : Mathf.Max(0f, l.y - size.y);
            return Mathf.Sqrt(x * x + y * y + z * z);
        }

        /// <summary>
        /// The first moment (0 to 1) in which something of this width that flies from one point to another touches the box of a
        /// thing, or -1 when it passes by.
        /// </summary>
        public static float Meets(ObjSpot s, Vector3 size, Vector3 from, Vector3 to, float width)
        {
            int steps = Mathf.Clamp(Mathf.CeilToInt(Vector3.Distance(from, to) / 0.6f), 1, 140);
            for (int i = 0; i <= steps; i++)
            {
                float t = i / (float)steps;
                if (Gap(s, size, Vector3.Lerp(from, to, t)) <= width) return t;
            }
            return -1f;
        }

        /// <summary>
        /// Which of the three chained posts a strike lights, as bits: a wide one all in its reach, a swing the nearest that is
        /// still dark. 0 when it falls short of them. Lit are the bits of those that burn already.
        /// </summary>
        public static int PostsHit(ObjSpot s, Vector3 at, float reach, int lit)
        {
            Vector3 l = PlacePlanner.ToLocal(s.At, s.Yaw, at);
            int all = 0, best = -1;
            float near = float.MaxValue;
            for (int i = 0; i < Posts; i++)
            {
                float x = l.x - (i - 1) * 2.2f, d = Mathf.Sqrt(x * x + l.z * l.z);
                if ((lit & (1 << i)) != 0 || d > reach + 0.6f) continue;
                all |= 1 << i;
                if (d < near) { near = d; best = i; }
            }
            return reach >= 3f ? all : best >= 0 ? 1 << best : 0;
        }

        /// <summary>How many strikes turn the head of a prism (45 degrees to its left each time) toward a point. 0 when it looks there already.</summary>
        public static int Turns(ObjSpot prism, Vector3 to)
        {
            float off = Mathf.DeltaAngle(MathUtil.YawOf(MathUtil.Flat(to - prism.At)), prism.Yaw);
            return ((Mathf.RoundToInt(off / 45f) % 8) + 8) % 8;
        }

        // ------------------------------------------------------------------ what it pays

        /// <summary>
        /// What a thing pays when it opens. The seed (its id) makes the same urn give the same thing in every game. Better: the
        /// last hit on a node was of the family that beats it. Cage: the chest stood in ice or in a cage of light.
        /// </summary>
        public static ObjPay Pays(ObjKind k, int seed, bool better, bool cage)
        {
            ObjPay p = new ObjPay();
            GRand r = new GRand(seed * 7919 + 17);
            switch (k)
            {
                case ObjKind.ColdBrazier: p.Crystals = 2; break;
                case ObjKind.WaxSeal: p.Chunks = 1; break;
                case ObjKind.HollowBoulder:
                case ObjKind.Node: p.Crystals = better ? 8 : r.Range(4, 7); break;
                case ObjKind.Breakable:
                    if (r.Chance(0.6f)) p.Crystals = r.Range(1, 4);
                    else p.Coins = r.Range(4, 13) * 10;
                    break;
                case ObjKind.EchoChest:
                    if (cage) p.Crystals = 6;
                    else if (r.Chance(0.6f)) p.Gear = true;
                    else p.Crystals = 10;
                    break;
            }
            return p;
        }

        /// <summary>True when a chest is held by ice or by a cage of light: those pay six crystals, never gear.</summary>
        public static bool Caged(int id, IList<ObjSpot> all)
        {
            for (int i = 0; all != null && i < all.Count; i++)
                if (all[i].Link == id && (all[i].Kind == ObjKind.IcePlug || all[i].Kind == ObjKind.LightCage)) return true;
            return false;
        }
    }
}
