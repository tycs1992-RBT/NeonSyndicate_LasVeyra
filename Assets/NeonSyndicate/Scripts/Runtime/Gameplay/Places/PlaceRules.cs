using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>The fight that runs in a hidden place now.</summary>
    public enum PlaceFight { None, Breach, Guardian }

    /// <summary>
    /// The rules of a visit to a hidden place, without the engine: the saved bits, which beat comes next, which doors stand
    /// open, where he stands up again, what counts as the wheel and as the lesson of the last hall, and when a fall is a pit.
    /// </summary>
    public static class PlaceRules
    {
        /// <summary>The saved bits of a place (BattleSave.PlaceState). Gate: opened from inside, so he need not climb again.</summary>
        public const int Found = 1, Entered = 2, Wheel = 4, Breach = 8, Guardian = 16, Artifact = 32, ShortCut = 64, Gate = 128, All = 255;
        /// <summary>One more bit beside the beats: a day of the game began since the place stood last, so its crystal nodes have grown back.</summary>
        public const int Regrow = 256;
        /// <summary>The beats for the debug calls: 0 gate, 1 way in, 2 wheel, 3 breach, 4 guardian, 5 shrine, 6 done.</summary>
        public const int Beats = 7;
        /// <summary>From here on a place is marked on the map, stands in the world, is taken down, and is seen as a far shape.</summary>
        public const float SeenFrom = 600f, BuildFrom = 260f, DropFrom = 340f, FarFrom = 1200f;
        /// <summary>Waves of the breach room. Its tier is one more than the tier of the city, five at the most.</summary>
        public const int Waves = 3, MostTier = 5;
        /// <summary>Inside this much of a round room (as a share of its radius) its fight begins.</summary>
        public const float RoomShare = 0.82f;
        /// <summary>A fall this far below his last ledge, without gliding, puts him back there. It costs this much health and never kills.</summary>
        public const float PitFall = 20f, PitDamage = 10f;
        /// <summary>A fall that ends on a floor within this many metres is no pit: he lands on it.</summary>
        public const float SafeFall = 32f;
        /// <summary>Metres round the lamps in which a lamp counts as reached.</summary>
        public const float LampReach = 4.5f;
        /// <summary>The object ids of a place start at 1000 for the first, 2000 for the second and so on.</summary>
        public const int IdStep = 1000;

        public static bool Has(int bits, int bit) { return (bits & bit) != 0; }

        /// <summary>The place is done when its Artifact was taken.</summary>
        public static bool Done(int bits) { return Has(bits, Artifact); }

        /// <summary>The beat he stands at with these bits.</summary>
        public static int Beat(int bits)
        {
            if (Has(bits, Artifact)) return 6;
            if (Has(bits, Guardian)) return 5;
            if (Has(bits, Breach)) return 4;
            if (Has(bits, Wheel)) return 3;
            if (Has(bits, Gate)) return 2;
            return Has(bits, Entered) ? 1 : 0;
        }

        /// <summary>The bits of a place in which a beat is just about to be played.</summary>
        public static int BitsFor(int beat)
        {
            switch (Mathf.Clamp(beat, 0, Beats - 1))
            {
                case 0: return Found;
                case 1: return Found | Entered;
                case 2: return Found | Entered | Gate;
                case 3: return Found | Entered | Gate | Wheel;
                case 4: return Found | Entered | Gate | Wheel | Breach;
                case 5: return Found | Entered | Gate | Wheel | Breach | Guardian;
                default: return All;
            }
        }

        /// <summary>
        /// True where the gate does not stand open for whoever comes: the Kiln's is slagged and Rimehollow's frozen shut (the way
        /// in leads round them and they open from inside), the Tidegrave's opens when its five slabs lie in the pit, the lift
        /// gate of the Stormcage Spire when its socket takes Storm.
        /// </summary>
        public static bool GateWaits(PlaceId id) { return id == PlaceId.Kiln || id == PlaceId.Rime || id == PlaceId.Tide || id == PlaceId.Cage; }

        /// <summary>The things of the Stormcage Spire that the tower draws and answers for itself: lift, anchor rings, engines, coils.</summary>
        public static bool TowersOwn(int objectId) { return (objectId >= 4001 && objectId <= 4006) || objectId == PlaceCage.CoilA || objectId == PlaceCage.CoilB; }

        /// <summary>
        /// True when the gate opens now for good: he found the way round and stands behind it, or the slabs of the Tidegrave (a
        /// bit for each) all lie in their places. Local is his point in the frame of the place.
        /// </summary>
        public static bool GateOpens(PlaceId id, bool plain, Vector3 local, int slabs)
        {
            if (id == PlaceId.Tide && !plain) return slabs == 31;
            return local.z > 1f && local.z < 7f && Mathf.Abs(local.x) < 3.4f && local.y > -1.5f && local.y < 5f;
        }

        /// <summary>True for the place that hangs over the city: its open ground is the quay far below.</summary>
        public static bool Hangs(PlaceId id) { return id == PlaceId.Choir; }

        /// <summary>
        /// Whether a door stands open. It is worked out anew from the bits and the fight, so no fault can leave one shut: the
        /// doors before and behind a round room are shut only while its fight runs.
        /// </summary>
        public static bool DoorOpen(PlaceId id, int door, int bits, PlaceFight fight)
        {
            switch (door)
            {
                case 0: return (bits & (Gate | ShortCut | Artifact)) != 0 || (!GateWaits(id) && Has(bits, Entered));
                case 1: return (bits & (Wheel | Artifact)) != 0 && fight != PlaceFight.Breach;
                case 2: return (bits & (Breach | Artifact)) != 0 && fight != PlaceFight.Guardian;
                case 3: return (bits & (Guardian | Artifact)) != 0;
                case 4: return (bits & (ShortCut | Artifact)) != 0;
                default: return false;
            }
        }

        /// <summary>The lamp he stands up at again: gate, wheel exit, guardian door. Never one the place does not have.</summary>
        public static int Lamp(int bits, int lamps)
        {
            int at = Has(bits, Breach) ? 2 : Has(bits, Wheel) ? 1 : 0;
            return Mathf.Clamp(at, 0, Mathf.Max(0, lamps - 1));
        }

        /// <summary>The tier of the breach room.</summary>
        public static int Tier(int cityTier) { return Mathf.Clamp(cityTier + 1, 1, MostTier); }

        // ------------------------------------------------------------------ the objects of a place

        /// <summary>The first object id of a place.</summary>
        public static int FirstId(PlaceId id) { return ((int)id + 1) * IdStep; }

        /// <summary>The place an object id belongs to, or -1 for an object of the open world.</summary>
        public static int PlaceOf(int objectId) { return objectId < IdStep ? -1 : Mathf.Min(objectId / IdStep - 1, PlacePlanner.Count - 1); }

        /// <summary>True when an object is the lock or the cage of an echo chest: a treat beside the way, never part of it.</summary>
        public static bool HoldsChest(ObjSpot s, IList<ObjSpot> all) { return all != null && HoldsChest(s, all, 4); }

        private static bool HoldsChest(ObjSpot s, IList<ObjSpot> all, int deep)
        {
            if (deep <= 0 || s.Link <= 0) return false;
            for (int i = 0; i < all.Count; i++) if (all[i].Id == s.Link) return all[i].Kind == ObjKind.EchoChest || HoldsChest(all[i], all, deep - 1);
            return false;
        }

        /// <summary>The objects that must be open before the wheel is solved: every glass door and wheel lock that does not hold a chest.</summary>
        public static void WheelNeeds(IList<ObjSpot> spots, List<int> into)
        {
            into.Clear();
            if (spots == null) return;
            for (int i = 0; i < spots.Count; i++)
                if ((spots[i].Kind == ObjKind.GlassDoor || spots[i].Kind == ObjKind.WheelLock) && !HoldsChest(spots[i], spots)) into.Add(spots[i].Id);
        }

        /// <summary>
        /// The lesson of the place, once more in the hall of its keeper: the objects there that answer to a family. One of them
        /// used breaks his seal. Chests, nodes, steles and things that only break do not count.
        /// </summary>
        public static void Lessons(IList<ObjSpot> spots, Vector3 centre, float radius, List<int> into)
        {
            into.Clear();
            if (spots == null) return;
            float far = radius + 3f;
            for (int i = 0; i < spots.Count; i++)
            {
                ObjSpot s = spots[i];
                if (s.Kind == ObjKind.Breakable || s.Kind == ObjKind.Node || s.Kind == ObjKind.Stele || s.Kind == ObjKind.EchoChest || HoldsChest(s, spots)) continue;
                if (MathUtil.FlatSqrDistance(s.At, centre) <= far * far && Mathf.Abs(s.At.y - centre.y) < 5f) into.Add(s.Id);
            }
        }

        // ------------------------------------------------------------------ rooms and falls

        /// <summary>True when a point is well inside a round room (its middle, its radius) and on its floor.</summary>
        public static bool InRoom(Vector3 p, Vector3 centre, float radius)
        {
            float r = radius * RoomShare;
            return Mathf.Abs(p.y - centre.y) < 5f && MathUtil.FlatSqrDistance(p, centre) < r * r;
        }

        /// <summary>
        /// True when a fall is a pit: this far below his last ledge and not gliding. (The Tidegrave gives him back from its own
        /// pit, a moment before this would.)
        /// </summary>
        public static bool Pit(float below) { return below > PitFall; }

        /// <summary>Where the way in begins, in the frame of the place (for the debug call): a little before the gate.</summary>
        public static Vector3 WayIn(PlaceId id)
        {
            return id == PlaceId.Kiln ? new Vector3(7f, 0f, -11f) : new Vector3(0f, 0f, -6f);
        }
    }
}
