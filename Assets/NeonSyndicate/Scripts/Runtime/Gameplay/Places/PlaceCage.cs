using System;
using System.Collections;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// The Stormcage Spire, the fourth hidden place: a dead iron tower 80 m high on the glass sand, with four ring cages
    /// hung on it and a hoop of storm crystal turning round its crown. Lightning takes the crown every twenty seconds,
    /// also from a clear sky, and a ring of light runs down the cages after it. The way in: a dead lift at the foot that
    /// wants Storm, the ledges of the shaft and two anchor rings up to the third cage, the wheel of three dead engines,
    /// the hoist down to the breach room and up to the guardian's ring, the shrine bay and a charged sled back to the
    /// ground. Meshes come from the Blender kit (tools/look/blender/place_cage.py), every number from PlaceCagePlan,
    /// which that script writes. The frame: origin on the sand before the lift gate, x across, y up, z goes in.
    /// </summary>
    public static class PlaceCage
    {
        /// <summary>How many steps BuildSteps takes.</summary>
        public const int StepCount = 16;
        /// <summary>The ids of the two dead coils on the guardian's ring: one of them woken may lift his ward.</summary>
        public const int CoilA = 4008, CoilB = 4009;

        private static PlaceCageRig _live;
        private static GameObject _debug;

        /// <summary>The socket took Storm: the gate is open and the lift runs.</summary>
        public static event Action WayOpened;
        /// <summary>All three engines run and the door to the hoist opens.</summary>
        public static event Action WheelSolved;
        /// <summary>A dead coil on the guardian's ring was woken with Storm (0 or 1): his ward may fall.</summary>
        public static event Action<int> CoilWoken;

        /// <summary>True while a built Stormcage Spire stands in the world.</summary>
        public static bool Standing { get { return _live != null; } }

        /// <summary>The engines that run, one bit for each.</summary>
        public static int EnginesLit { get { return _live != null ? _live.EnginesLit : 0; } }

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
        /// MoveNext once a frame. The spots, doors and objects in p are filled before the first step ends; the solid
        /// boxes, the iron and the lights follow. A step that fails is logged and the next one still runs.
        /// </summary>
        public static IEnumerator BuildSteps(PlaceSite s, Transform root, PlaceParts p)
        {
            if (p == null) yield break;
            p.SetDoor = (door, open) => { };
            p.SetDone = done => { };
            if (s == null) yield break;
            FillSpots(s, p);
            PlaceCageRig rig = null;
            try { rig = PlaceCageRig.Begin(s, root, p); }
            catch (Exception e) { Log.Exception("Stormcage Spire", e); }
            if (rig == null) yield break;
            _live = rig;
            for (int step = 1; step < StepCount; step++)
            {
                yield return null;
                if (rig == null) yield break;
                try { rig.Step(step); }
                catch (Exception e) { Log.Exception("Stormcage Spire step " + step, e); }
            }
        }

        /// <summary>The shape one sees from far away, without collision: the tower, the hoop that turns, the lightning and its ring.</summary>
        public static GameObject Far(PlaceSite s)
        {
            GameObject go = new GameObject("Far " + (s != null && !string.IsNullOrEmpty(s.Name) ? s.Name : "Stormcage Spire"));
            if (s == null) return go;
            go.transform.SetPositionAndRotation(s.Origin, Quaternion.Euler(0f, s.Yaw, 0f));
            try { go.AddComponent<PlaceCageRig>().MakeFar(s.Done); }
            catch (Exception e) { Log.Exception("Stormcage Spire far shape", e); }
            return go;
        }

        /// <summary>
        /// A strike of the gauntlet or a power near the place (wire it to the swing and the cast of the battle). Storm on
        /// the socket wakes the lift, Void or Storm on an anchor ring pulls him up, the family that beats an engine wakes
        /// it (a wrong one trips a pulse), any strike on the breaker stops the wheel, Storm wakes a dead coil. True when
        /// something of the place was reached at all.
        /// </summary>
        public static bool Strike(WarFamily family, Vector3 at, float reach)
        {
            return _live != null && _live.Strike(family, at, reach);
        }

        /// <summary>Stops every engine of the wheel, unless it is solved (the breaker by the way into the wheel room does the same).</summary>
        public static void Still() { if (_live != null) _live.Still(); }

        /// <summary>The moment the Artifact rises: lightning takes the crown at once and every lamp of the tower swells.</summary>
        public static void ArtifactMoment() { if (_live != null) _live.Moment(); }

        internal static void RaiseWay() { Action heard = WayOpened; if (heard != null) heard(); }
        internal static void RaiseWheel() { Action heard = WheelSolved; if (heard != null) heard(); }
        internal static void RaiseCoil(int coil) { Action<int> heard = CoilWoken; if (heard != null) heard(coil); }
        internal static void Gone(PlaceCageRig rig) { if (_live == rig) _live = null; }

        /// <summary>Writes every spot, lamp and object of the plan into p, in the world.</summary>
        internal static void FillSpots(PlaceSite s, PlaceParts p)
        {
            p.BreachCentre = PlaceCagePlan.ToWorld(s.Origin, s.Yaw, PlaceCagePlan.BreachCentre);
            p.GuardianCentre = PlaceCagePlan.ToWorld(s.Origin, s.Yaw, PlaceCagePlan.GuardianCentre);
            p.GuardianSpawn = PlaceCagePlan.ToWorld(s.Origin, s.Yaw, PlaceCagePlan.GuardianSpawn);
            p.ShrineSpot = PlaceCagePlan.ToWorld(s.Origin, s.Yaw, PlaceCagePlan.ShrineSpot);
            p.ShortCutEnd = PlaceCagePlan.ToWorld(s.Origin, s.Yaw, PlaceCagePlan.ShortCutEnd);
            // A metre and a half of each ring belongs to its bars: fights stay inside that.
            p.BreachRadius = PlaceCagePlan.Radii[1] - 1.5f;
            p.GuardianRadius = PlaceCagePlan.Radii[3] - 1.5f;
            float[] lamps = PlaceCagePlan.LampData;
            p.Lamps = new Vector3[lamps.Length / 3];
            for (int i = 0; i < p.Lamps.Length; i++) p.Lamps[i] = PlaceCagePlan.ToWorld(s.Origin, s.Yaw, new Vector3(lamps[i * 3], lamps[i * 3 + 1], lamps[i * 3 + 2]));
            p.Objects.Clear();
            ObjSpot[] objects = PlaceCagePlan.Objects();
            for (int i = 0; i < objects.Length; i++)
            {
                ObjSpot o = objects[i];
                o.At = PlaceCagePlan.ToWorld(s.Origin, s.Yaw, o.At);
                o.Yaw += s.Yaw;
                p.Objects.Add(o);
            }
        }

        // ------------------------------------------------------------------ debug

        /// <summary>
        /// For looking at it: builds the Stormcage Spire at a place (nothing solved, every door shut) and returns its
        /// root. Called again it takes the Spire away and returns null. Use DebugStage to jump through it.
        /// </summary>
        public static GameObject DebugSite(Vector3 origin, float yaw)
        {
            if (_debug != null)
            {
                UnityEngine.Object.Destroy(_debug);
                _debug = null;
                return null;
            }
            _debug = new GameObject("Stormcage Spire debug site");
            PlaceSite site = new PlaceSite { Id = PlaceId.Cage, Name = "Stormcage Spire", Family = WarFamily.Storm, Origin = origin, Yaw = yaw, Done = false };
            Build(site, _debug.transform);
            Log.Info("Stormcage Spire debug site at " + origin + ", " + PlaceCagePlan.NearTriangles + " triangles, " + PlaceCagePlan.SolidCount + " solid boxes.");
            return _debug;
        }

        /// <summary>Jumps to a stage of the built place: 0 far view, 1 way in, 2 puzzle, 3 breach room, 4 guardian, 5 pedestal.</summary>
        public static void DebugStage(int stage)
        {
            if (_live == null) { Log.Warn("Stormcage Spire: nothing is built, call PlaceCage.DebugSite first."); return; }
            _live.Stage(stage);
        }

        /// <summary>Forgets everything, for a play session without a domain reload. Call from the hub's ResetStatics.</summary>
        public static void ResetStatics()
        {
            _live = null;
            _debug = null;
            WayOpened = null;
            WheelSolved = null;
            CoilWoken = null;
            PlaceCageRig.ResetStatics();
        }
    }
}
