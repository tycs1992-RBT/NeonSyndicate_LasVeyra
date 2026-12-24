using System;
using System.Collections;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// The Veilwell, the sixth hidden place: a ring of twelve standing stones 40 m wide on the Saltbrush Steppe, a
    /// stone disc that hangs 27 m over its middle with motes raining upward, and on the ground the shadow of a tower
    /// that is not there. In the Veil the tower stands, 60 m high, and only there it is solid: three floors of 9 m,
    /// joined by mirror stairs that Glass makes grow. On its top floor lies the wheel of four: four sockets, each
    /// opened with the family that beats its crystal, two crystals there only in the Veil and two only outside it.
    /// Solved, the hub of the wheel carries him down and the hall door behind the ring opens: breach hall, the hall of
    /// the Well Warden, the shrine, a side door out. Whoever stands on a floor that stops being real is set down
    /// gently at the foot of the tower. Meshes come from the Blender kit (tools/look/blender/place_well.py), every
    /// number from PlaceWellPlan, which that script writes.
    /// The frame of the place: origin at the sill of the gate stones on the plinth, x across, y up, z goes in.
    /// </summary>
    public static class PlaceWell
    {
        /// <summary>How many steps BuildSteps takes.</summary>
        public const int StepCount = 12;

        private static PlaceWellRig _live;
        private static GameObject _debug;

        /// <summary>All four sockets are open: the hub carries him down and the hall door opens.</summary>
        public static event Action WheelSolved;
        /// <summary>A mirror stair has grown (0 to 2).</summary>
        public static event Action<int> StairGrown;
        /// <summary>He stood on a floor that stopped being real and was set down at the foot of the tower.</summary>
        public static event Action SetDown;

        /// <summary>True while a built Veilwell stands in the world.</summary>
        public static bool Standing { get { return _live != null; } }

        /// <summary>The sockets of the wheel that are open, one bit for each (Ember, Storm, Glass, Void); 15 is solved.</summary>
        public static int SocketsLit { get { return _live != null ? _live.SocketsLit : 0; } }

        /// <summary>The mirror stairs that have grown, one bit for each.</summary>
        public static int StairsGrown { get { return _live != null ? _live.StairsGrown : 0; } }

        /// <summary>True when the stones hum: the next thing he can do lies in the other world.</summary>
        public static bool Humming { get { return _live != null && _live.Humming; } }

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
            PlaceWellRig rig = null;
            try { rig = PlaceWellRig.Begin(s, root, p); }
            catch (Exception e) { Log.Exception("Veilwell", e); }
            if (rig == null) yield break;
            _live = rig;
            for (int step = 1; step < StepCount; step++)
            {
                yield return null;
                if (rig == null) yield break;
                try { rig.Step(step); }
                catch (Exception e) { Log.Exception("Veilwell step " + step, e); }
            }
        }

        /// <summary>The shape one sees from far away, without collision: the ring of stones, the disc with its ring of light, the motes that rise.</summary>
        public static GameObject Far(PlaceSite s)
        {
            GameObject go = new GameObject("Far " + (s != null && !string.IsNullOrEmpty(s.Name) ? s.Name : "Veilwell"));
            if (s == null) return go;
            go.transform.SetPositionAndRotation(s.Origin, Quaternion.Euler(0f, s.Yaw, 0f));
            try { go.AddComponent<PlaceWellRig>().MakeFar(s.Done); }
            catch (Exception e) { Log.Exception("Veilwell far shape", e); }
            return go;
        }

        /// <summary>
        /// A strike of the gauntlet or a power near the place (wire it to the swing and the cast of the battle). Glass
        /// on a mirror makes its stair grow, the family that beats its crystal opens a socket, any strike on the still
        /// stone makes the wheel dark. True when something of the place was reached at all.
        /// </summary>
        public static bool Strike(WarFamily family, Vector3 at, float reach)
        {
            return _live != null && _live.Strike(family, at, reach);
        }

        /// <summary>Makes the wheel dark again, unless it is solved (the still stone by the hub does the same).</summary>
        public static void Still() { if (_live != null) _live.Still(); }

        /// <summary>The moment the Artifact rises: every socket flares, the lights swell, the motes stand still.</summary>
        public static void ArtifactMoment() { if (_live != null) _live.Moment(); }

        internal static void RaiseWheel() { Action heard = WheelSolved; if (heard != null) heard(); }
        internal static void RaiseStair(int stair) { Action<int> heard = StairGrown; if (heard != null) heard(stair); }
        internal static void RaiseSetDown() { Action heard = SetDown; if (heard != null) heard(); }
        internal static void Gone(PlaceWellRig rig) { if (_live == rig) _live = null; }

        /// <summary>Writes every spot, lamp and object of the plan into p, in the world.</summary>
        public static void FillSpots(PlaceSite s, PlaceParts p)
        {
            p.BreachCentre = PlaceWellPlan.ToWorld(s.Origin, s.Yaw, PlaceWellPlan.BreachCentre);
            p.GuardianCentre = PlaceWellPlan.ToWorld(s.Origin, s.Yaw, PlaceWellPlan.GuardianCentre);
            p.GuardianSpawn = PlaceWellPlan.ToWorld(s.Origin, s.Yaw, PlaceWellPlan.GuardianSpawn);
            p.ShrineSpot = PlaceWellPlan.ToWorld(s.Origin, s.Yaw, PlaceWellPlan.ShrineSpot);
            p.ShortCutEnd = PlaceWellPlan.ToWorld(s.Origin, s.Yaw, PlaceWellPlan.ShortCutEnd);
            // A metre and a half of each round hall belongs to its wall and its standing stones: fights stay inside that.
            p.BreachRadius = PlaceWellPlan.BreachRadius - 1.5f;
            p.GuardianRadius = PlaceWellPlan.GuardianRadius - 1.5f;
            float[] lamps = PlaceWellPlan.LampData;
            p.Lamps = new Vector3[lamps.Length / 3];
            for (int i = 0; i < p.Lamps.Length; i++) p.Lamps[i] = PlaceWellPlan.ToWorld(s.Origin, s.Yaw, new Vector3(lamps[i * 3], lamps[i * 3 + 1], lamps[i * 3 + 2]));
            p.Objects.Clear();
            ObjSpot[] objects = PlaceWellPlan.Objects();
            for (int i = 0; i < objects.Length; i++)
            {
                ObjSpot o = objects[i];
                o.At = PlaceWellPlan.ToWorld(s.Origin, s.Yaw, o.At);
                o.Yaw += s.Yaw;
                p.Objects.Add(o);
            }
        }

        // ------------------------------------------------------------------ debug

        /// <summary>
        /// For looking at it: builds the Veilwell at a place (nothing solved, every door shut) and returns its root.
        /// Called again it takes the Veilwell away and returns null. Use DebugStage to jump through it.
        /// </summary>
        public static GameObject DebugSite(Vector3 origin, float yaw)
        {
            if (_debug != null)
            {
                UnityEngine.Object.Destroy(_debug);
                _debug = null;
                return null;
            }
            _debug = new GameObject("Veilwell debug site");
            PlaceSite site = new PlaceSite { Id = PlaceId.Well, Name = "The Veilwell", Family = WarFamily.Glass, Origin = origin, Yaw = yaw, Done = false };
            Build(site, _debug.transform);
            Log.Info("Veilwell debug site at " + origin + ", " + PlaceWellPlan.NearTriangles + " triangles in the Veil, " + PlaceWellPlan.OutsideTriangles + " outside it, " + PlaceWellPlan.SolidCount + " solid boxes.");
            return _debug;
        }

        /// <summary>
        /// Jumps to a stage of the built place: 0 far view, 1 way in (before the gate, outside the Veil), 2 puzzle (on
        /// the wheel floor, all three stairs grown), 3 breach room, 4 guardian, 5 pedestal. The doors before it stand open.
        /// </summary>
        public static void DebugStage(int stage)
        {
            if (_live == null) { Log.Warn("Veilwell: nothing is built, call PlaceWell.DebugSite first."); return; }
            _live.Stage(stage);
        }

        /// <summary>Forgets everything, for a play session without a domain reload. Call from the place hub's ResetStatics.</summary>
        public static void ResetStatics()
        {
            _live = null;
            _debug = null;
            WheelSolved = null;
            StairGrown = null;
            SetDown = null;
        }
    }
}
