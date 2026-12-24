using System;
using System.Collections;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// The Cinderthroat Kiln: a split red chimney rock 70 m high with fire alive inside it. Outside, four climb ledges, a
    /// wall run across the crack and the mouth to drop through; inside, the throat, the wheel hall with its three slag
    /// gates, the round breach room, the guardian's hall with the great bellows, the shrine and the slag stair out.
    /// Meshes come from the Blender kit (tools/look/blender/place_kiln.py), every number from PlaceKilnPlan, which that
    /// script writes. The frame of the place: origin at the gate sill, x across, y up, z goes in.
    /// </summary>
    public static partial class PlaceKiln
    {
        /// <summary>How many steps BuildSteps takes.</summary>
        public const int StepCount = 12;

        private static GameObject _debug;

        /// <summary>Forgets the debug site (it went with the scene). Call from the place hub's ResetStatics.</summary>
        public static void ResetStatics() { _debug = null; }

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
            if (s == null || p == null) yield break;
            PlaceKilnRig rig = null;
            try { rig = PlaceKilnRig.Begin(s, root, p); }
            catch (Exception e) { Log.Exception("Cinderthroat Kiln", e); }
            if (rig == null)
            {
                Fallback(s, p);
                yield break;
            }
            for (int step = 1; step < StepCount; step++)
            {
                yield return null;
                if (rig == null) yield break;
                try { rig.Step(step); }
                catch (Exception e) { Log.Exception("Cinderthroat Kiln step " + step, e); }
            }
        }

        /// <summary>The shape one sees from far away, without collision: the split rock, the light in its crack, the sparks.</summary>
        public static GameObject Far(PlaceSite s)
        {
            GameObject go = new GameObject("Far " + (s != null && !string.IsNullOrEmpty(s.Name) ? s.Name : "Cinderthroat Kiln"));
            if (s == null) return go;
            go.transform.SetPositionAndRotation(s.Origin, Quaternion.Euler(0f, s.Yaw, 0f));
            try { go.AddComponent<PlaceKilnRig>().MakeFar(s.Done); }
            catch (Exception e) { Log.Exception("Cinderthroat Kiln far shape", e); }
            return go;
        }

        /// <summary>
        /// For looking at it: builds the Kiln at a place with all doors open and returns its root. Called again it takes
        /// the Kiln away and returns null.
        /// </summary>
        public static GameObject DebugSite(Vector3 origin, float yaw)
        {
            if (_debug != null)
            {
                UnityEngine.Object.Destroy(_debug);
                _debug = null;
                return null;
            }
            _debug = new GameObject("Kiln debug site");
            PlaceSite site = new PlaceSite { Id = PlaceId.Kiln, Name = "Cinderthroat Kiln", Family = WarFamily.Ember, Origin = origin, Yaw = yaw, Done = false };
            PlaceParts p = Build(site, _debug.transform);
            if (p.SetDoor != null) for (int i = 0; i < 5; i++) p.SetDoor(i, true);
            Log.Info("Kiln debug site at " + origin + ", " + PlaceKilnPlan.NearTriangles + " triangles, " + PlaceKilnPlan.SolidCount + " solid boxes.");
            return _debug;
        }

        /// <summary>When nothing could be made: the spots are still true, so nobody is sent to the middle of the world.</summary>
        private static void Fallback(PlaceSite s, PlaceParts p)
        {
            FillSpots(s, p);
            p.SetDoor = (door, open) => { };
            p.SetDone = done => { };
        }

        /// <summary>Writes every spot, lamp and object of the plan into p, in the world.</summary>
        internal static void FillSpots(PlaceSite s, PlaceParts p)
        {
            p.BreachCentre = PlaceKilnPlan.ToWorld(s.Origin, s.Yaw, PlaceKilnPlan.BreachCentre);
            p.GuardianCentre = PlaceKilnPlan.ToWorld(s.Origin, s.Yaw, PlaceKilnPlan.GuardianCentre);
            p.GuardianSpawn = PlaceKilnPlan.ToWorld(s.Origin, s.Yaw, PlaceKilnPlan.GuardianSpawn);
            p.ShrineSpot = PlaceKilnPlan.ToWorld(s.Origin, s.Yaw, PlaceKilnPlan.ShrineSpot);
            p.ShortCutEnd = PlaceKilnPlan.ToWorld(s.Origin, s.Yaw, PlaceKilnPlan.ShortCutEnd);
            // A metre of each round room belongs to its rough wall: fights stay inside that.
            p.BreachRadius = PlaceKilnPlan.BreachRadius - 1f;
            p.GuardianRadius = PlaceKilnPlan.GuardianRadius - 1f;
            float[] lamps = PlaceKilnPlan.LampData;
            p.Lamps = new Vector3[lamps.Length / 3];
            for (int i = 0; i < p.Lamps.Length; i++) p.Lamps[i] = PlaceKilnPlan.ToWorld(s.Origin, s.Yaw, new Vector3(lamps[i * 3], lamps[i * 3 + 1], lamps[i * 3 + 2]));
            p.Objects.Clear();
            ObjSpot[] objects = PlaceKilnPlan.Objects();
            for (int i = 0; i < objects.Length; i++)
            {
                ObjSpot o = objects[i];
                o.At = PlaceKilnPlan.ToWorld(s.Origin, s.Yaw, o.At);
                o.Yaw += s.Yaw;
                p.Objects.Add(o);
            }
        }
    }
}
