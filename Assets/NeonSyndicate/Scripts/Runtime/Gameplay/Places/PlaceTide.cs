using System;
using System.Collections;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// The Tidegrave, the third hidden place: a black ring arch 45 m high that stands half sunk in a round pit of
    /// whirling sand in the Dune Sea, with stones that fall upward through the break in its crown. The way in is five
    /// pull slabs over the pit (strike the violet knot of a slab with Void and it comes; the fourth waits behind a
    /// cracked wall), then the grave stair, the wheel of four tide stones, the breach room, the hall of the Drowned
    /// Warden, the shrine and a lift stone back to the dunes. Meshes come from the Blender kit
    /// (tools/look/blender/place_tide.py), every number from PlaceTidePlan, which that script writes.
    /// The frame of the place: origin at the head of the jetty on the rim of the pit, x across, y up, z goes in.
    /// </summary>
    public static class PlaceTide
    {
        /// <summary>How many steps BuildSteps takes.</summary>
        public const int StepCount = 10;
        /// <summary>The ids of the two pull slabs in the guardian's hall: one of them used lifts his ward.</summary>
        public const int HallSlabA = 3004, HallSlabB = 3005;

        private static PlaceTideRig _live;
        private static GameObject _debug;
        private static bool _hooked;

        /// <summary>All five slabs lie in their places and the gate opens.</summary>
        public static event Action WayOpened;
        /// <summary>All four tide stones are awake, the sand runs upward and the way out of the wheel room opens.</summary>
        public static event Action WheelSolved;
        /// <summary>A pull slab in the guardian's hall was used: his ward may fall.</summary>
        public static event Action HallSlabPulled;

        /// <summary>True while a built Tidegrave stands in the world.</summary>
        public static bool Standing { get { return _live != null; } }

        /// <summary>The slabs that lie in their places, one bit for each.</summary>
        public static int SlabsIn { get { return _live != null ? _live.SlabsIn : 0; } }

        /// <summary>The tide stones that are awake, one bit for each (Ember, Glass, Storm, Void).</summary>
        public static int StonesLit { get { return _live != null ? _live.StonesLit : 0; } }

        /// <summary>Builds the whole place under a root in one go and says where everything is.</summary>
        public static PlaceParts Build(PlaceSite s, Transform root)
        {
            PlaceParts p = new PlaceParts();
            IEnumerator steps = BuildSteps(s, root, p);
            while (steps.MoveNext()) { }
            return p;
        }

        /// <summary>
        /// The same build cut into StepCount steps, so no frame carries all of it: run it as a coroutine, or call
        /// MoveNext once a frame. The spots, doors and objects in p are filled before the first step ends; the meshes,
        /// solid boxes and lights follow. A step that fails is logged and the next one still runs.
        /// </summary>
        public static IEnumerator BuildSteps(PlaceSite s, Transform root, PlaceParts p)
        {
            if (p == null) yield break;
            p.SetDoor = (door, open) => { };
            p.SetDone = done => { };
            if (s == null) yield break;
            FillSpots(s, p);
            PlaceTideRig rig = null;
            try { rig = PlaceTideRig.Begin(s, root, p); }
            catch (Exception e) { Log.Exception("Tidegrave", e); }
            if (rig == null) yield break;
            _live = rig;
            if (!_hooked) { WorldObjects.Opened += OnOpened; _hooked = true; }
            for (int step = 1; step < StepCount; step++)
            {
                yield return null;
                if (rig == null) yield break;
                try { rig.Step(step); }
                catch (Exception e) { Log.Exception("Tidegrave step " + step, e); }
            }
        }

        /// <summary>The shape one sees from far away, without collision: the ring, the light on its inner rim, the stones that rise.</summary>
        public static GameObject Far(PlaceSite s)
        {
            GameObject go = new GameObject("Far " + (s != null && !string.IsNullOrEmpty(s.Name) ? s.Name : "Tidegrave"));
            if (s == null) return go;
            go.transform.SetPositionAndRotation(s.Origin, Quaternion.Euler(0f, s.Yaw, 0f));
            try { go.AddComponent<PlaceTideRig>().MakeFar(s.Done); }
            catch (Exception e) { Log.Exception("Tidegrave far shape", e); }
            return go;
        }

        /// <summary>
        /// A strike of the gauntlet or a power near the place (wire it to the swing and the cast of the battle). Void on
        /// a knot pulls its slab, Void on the cracked wall bursts it, the right family on a tide stone wakes it, any
        /// strike on the still stone makes the wheel dark. True when something of the place was reached at all.
        /// </summary>
        public static bool Strike(WarFamily family, Vector3 at, float reach)
        {
            return _live != null && _live.Strike(family, at, reach);
        }

        /// <summary>Makes the wheel dark again, unless it is solved (the still stone by the wheel door does the same).</summary>
        public static void Still() { if (_live != null) _live.Still(); }

        /// <summary>The moment the Artifact rises: every crystal flares, the stones in the air stand still and sink, the sand lies down.</summary>
        public static void ArtifactMoment() { if (_live != null) _live.Moment(); }

        private static void OnOpened(ObjSpot spot)
        {
            if (_live == null || (spot.Id != HallSlabA && spot.Id != HallSlabB)) return;
            Action heard = HallSlabPulled;
            if (heard != null) heard();
        }

        internal static void RaiseWay() { Action heard = WayOpened; if (heard != null) heard(); }
        internal static void RaiseWheel() { Action heard = WheelSolved; if (heard != null) heard(); }
        internal static void Gone(PlaceTideRig rig) { if (_live == rig) _live = null; }

        /// <summary>Writes every spot, lamp and object of the plan into p, in the world.</summary>
        internal static void FillSpots(PlaceSite s, PlaceParts p)
        {
            p.BreachCentre = PlaceTidePlan.ToWorld(s.Origin, s.Yaw, PlaceTidePlan.BreachCentre);
            p.GuardianCentre = PlaceTidePlan.ToWorld(s.Origin, s.Yaw, PlaceTidePlan.GuardianCentre);
            p.GuardianSpawn = PlaceTidePlan.ToWorld(s.Origin, s.Yaw, PlaceTidePlan.GuardianSpawn);
            p.ShrineSpot = PlaceTidePlan.ToWorld(s.Origin, s.Yaw, PlaceTidePlan.ShrineSpot);
            p.ShortCutEnd = PlaceTidePlan.ToWorld(s.Origin, s.Yaw, PlaceTidePlan.ShortCutEnd);
            // A metre and a half of each round room belongs to its wall, its ribs and its sand: fights stay inside that.
            p.BreachRadius = PlaceTidePlan.BreachRadius - 1.5f;
            p.GuardianRadius = PlaceTidePlan.GuardianRadius - 1.5f;
            float[] lamps = PlaceTidePlan.LampData;
            p.Lamps = new Vector3[lamps.Length / 3];
            for (int i = 0; i < p.Lamps.Length; i++) p.Lamps[i] = PlaceTidePlan.ToWorld(s.Origin, s.Yaw, new Vector3(lamps[i * 3], lamps[i * 3 + 1], lamps[i * 3 + 2]));
            p.Objects.Clear();
            ObjSpot[] objects = PlaceTidePlan.Objects();
            for (int i = 0; i < objects.Length; i++)
            {
                ObjSpot o = objects[i];
                o.At = PlaceTidePlan.ToWorld(s.Origin, s.Yaw, o.At);
                o.Yaw += s.Yaw;
                p.Objects.Add(o);
            }
        }

        // ------------------------------------------------------------------ debug

        /// <summary>
        /// For looking at it: builds the Tidegrave at a place (nothing solved, every door shut) and returns its root.
        /// Called again it takes the Tidegrave away and returns null. Use DebugStage to jump through it.
        /// </summary>
        public static GameObject DebugSite(Vector3 origin, float yaw)
        {
            if (_debug != null)
            {
                UnityEngine.Object.Destroy(_debug);
                _debug = null;
                return null;
            }
            _debug = new GameObject("Tidegrave debug site");
            PlaceSite site = new PlaceSite { Id = PlaceId.Tide, Name = "The Tidegrave", Family = WarFamily.Void, Origin = origin, Yaw = yaw, Done = false };
            Build(site, _debug.transform);
            Log.Info("Tidegrave debug site at " + origin + ", " + PlaceTidePlan.NearTriangles + " triangles, " + PlaceTidePlan.SolidCount + " solid boxes.");
            return _debug;
        }

        /// <summary>Jumps to a stage of the built place: 0 far view, 1 way in, 2 puzzle, 3 breach room, 4 guardian, 5 pedestal.</summary>
        public static void DebugStage(int stage)
        {
            if (_live == null) { Log.Warn("Tidegrave: nothing is built, call PlaceTide.DebugSite first."); return; }
            _live.Stage(stage);
        }

        /// <summary>Forgets everything, for a play session without a domain reload. Call from the place hub's ResetStatics.</summary>
        public static void ResetStatics()
        {
            if (_hooked) WorldObjects.Opened -= OnOpened;
            _hooked = false;
            _live = null;
            _debug = null;
            WayOpened = null;
            WheelSolved = null;
            HallSlabPulled = null;
        }
    }
}
