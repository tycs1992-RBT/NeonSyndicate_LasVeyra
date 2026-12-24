using System;
using System.Collections;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// Rimehollow, the fifth hidden place: a horn of grey stone in the Rimewood with a frozen fall of blue ice 50 m
    /// high down its face, a fire alive inside the ice and a ribbon of light over it. The way in is up the four ice
    /// ledges of the butte before it and a glide through the hole in the fall. Behind the hole a fire must be carried:
    /// five cold bowls in a line, each lit with Ember within twelve seconds of the last, past two doors of Glass ice
    /// (Ember melts them) and a Void wind over the third bowl (Storm stills it). Then the long stair down, the hollow
    /// behind the fall (the breach room), the hall of the Rime Warden on its frozen floor, the shrine of the Rime
    /// Mirror, and, once the place is done, a door melted through the foot of the fall. Meshes come from the Blender
    /// kit (tools/look/blender/place_rime.py), every number from PlaceRimePlan, which that script writes.
    /// The frame of the place: origin where he arrives at the front edge of the plinth, x across, y up, z goes in.
    /// </summary>
    public static class PlaceRime
    {
        /// <summary>How many steps BuildSteps takes.</summary>
        public const int StepCount = 12;
        /// <summary>The ids of the two cold braziers in the guardian's hall: one of them lit lifts his ward.</summary>
        public const int HallBrazierA = 5005, HallBrazierB = 5006;

        private static PlaceRimeRig _live;
        private static GameObject _debug;
        private static bool _hooked;

        /// <summary>He came through the hole in the fall for the first time since the place was built.</summary>
        public static event Action WayOpened;
        /// <summary>All five bowls burn: the wind is dead and the door at the end of the gallery opens.</summary>
        public static event Action WheelSolved;
        /// <summary>A brazier in the guardian's hall was lit: his ward may fall.</summary>
        public static event Action HallBrazierLit;

        /// <summary>True while a built Rimehollow stands in the world.</summary>
        public static bool Standing { get { return _live != null; } }

        /// <summary>How many bowls of the line burn (0 to 5).</summary>
        public static int BowlsLit { get { return _live != null ? _live.BowlsLit : 0; } }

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
            PlaceRimeRig rig = null;
            try { rig = PlaceRimeRig.Begin(s, root, p); }
            catch (Exception e) { Log.Exception("Rimehollow", e); }
            if (rig == null) yield break;
            _live = rig;
            if (!_hooked) { WorldObjects.Opened += OnOpened; _hooked = true; }
            for (int step = 1; step < StepCount; step++)
            {
                yield return null;
                if (rig == null) yield break;
                try { rig.Step(step); }
                catch (Exception e) { Log.Exception("Rimehollow step " + step, e); }
            }
        }

        /// <summary>The shape one sees from far away, without collision: the horn, the ice with the fire in it, the ribbon of light that drifts over it.</summary>
        public static GameObject Far(PlaceSite s)
        {
            GameObject go = new GameObject("Far " + (s != null && !string.IsNullOrEmpty(s.Name) ? s.Name : "Rimehollow"));
            if (s == null) return go;
            go.transform.SetPositionAndRotation(s.Origin, Quaternion.Euler(0f, s.Yaw, 0f));
            try { go.AddComponent<PlaceRimeRig>().MakeFar(s.Done); }
            catch (Exception e) { Log.Exception("Rimehollow far shape", e); }
            return go;
        }

        /// <summary>
        /// A strike of the gauntlet or a power near the place (wire it to the swing and the cast of the battle). Ember
        /// on the next bowl of the line lights it, Ember on an ice door melts it, Storm on the mouth of the wind stills
        /// it, any strike on the cold stone makes the line dark. True when something of the place was reached at all.
        /// </summary>
        public static bool Strike(WarFamily family, Vector3 at, float reach)
        {
            return _live != null && _live.Strike(family, at, reach);
        }

        /// <summary>Makes the line dark again, unless it is whole (the cold stone by the hole does the same).</summary>
        public static void Still() { if (_live != null) _live.Still(); }

        /// <summary>The moment the Artifact rises: every fire leaps, the lights swell, the ribbon over the fall turns to gold.</summary>
        public static void ArtifactMoment() { if (_live != null) _live.Moment(); }

        /// <summary>True when a point of the world lies on the frozen floor of the guardian's hall (he slips longer there).</summary>
        public static bool OnFrozenFloor(Vector3 world) { return _live != null && _live.OnFrozenFloor(world); }

        private static void OnOpened(ObjSpot spot)
        {
            if (_live == null || (spot.Id != HallBrazierA && spot.Id != HallBrazierB)) return;
            Action heard = HallBrazierLit;
            if (heard != null) heard();
        }

        internal static void RaiseWay() { Action heard = WayOpened; if (heard != null) heard(); }
        internal static void RaiseWheel() { Action heard = WheelSolved; if (heard != null) heard(); }
        internal static void Gone(PlaceRimeRig rig) { if (_live == rig) _live = null; }

        /// <summary>Writes every spot, lamp and object of the plan into p, in the world.</summary>
        internal static void FillSpots(PlaceSite s, PlaceParts p)
        {
            p.BreachCentre = PlaceRimePlan.ToWorld(s.Origin, s.Yaw, PlaceRimePlan.BreachCentre);
            p.GuardianCentre = PlaceRimePlan.ToWorld(s.Origin, s.Yaw, PlaceRimePlan.GuardianCentre);
            p.GuardianSpawn = PlaceRimePlan.ToWorld(s.Origin, s.Yaw, PlaceRimePlan.GuardianSpawn);
            p.ShrineSpot = PlaceRimePlan.ToWorld(s.Origin, s.Yaw, PlaceRimePlan.ShrineSpot);
            p.ShortCutEnd = PlaceRimePlan.ToWorld(s.Origin, s.Yaw, PlaceRimePlan.ShortCutEnd);
            // A metre and a half of each round room belongs to its wall, its ribs and its ice: fights stay inside that.
            p.BreachRadius = PlaceRimePlan.HollowRadius - 1.5f;
            p.GuardianRadius = PlaceRimePlan.GuardianRadius - 1.5f;
            float[] lamps = PlaceRimePlan.LampData;
            p.Lamps = new Vector3[lamps.Length / 3];
            for (int i = 0; i < p.Lamps.Length; i++) p.Lamps[i] = PlaceRimePlan.ToWorld(s.Origin, s.Yaw, new Vector3(lamps[i * 3], lamps[i * 3 + 1], lamps[i * 3 + 2]));
            p.Objects.Clear();
            ObjSpot[] objects = PlaceRimePlan.Objects();
            for (int i = 0; i < objects.Length; i++)
            {
                ObjSpot o = objects[i];
                o.At = PlaceRimePlan.ToWorld(s.Origin, s.Yaw, o.At);
                o.Yaw += s.Yaw;
                p.Objects.Add(o);
            }
        }

        // ------------------------------------------------------------------ debug

        /// <summary>
        /// For looking at it: builds Rimehollow at a place (nothing solved, every door shut) and returns its root.
        /// Called again it takes Rimehollow away and returns null. Use DebugStage to jump through it.
        /// </summary>
        public static GameObject DebugSite(Vector3 origin, float yaw)
        {
            if (_debug != null)
            {
                UnityEngine.Object.Destroy(_debug);
                _debug = null;
                return null;
            }
            _debug = new GameObject("Rimehollow debug site");
            PlaceSite site = new PlaceSite { Id = PlaceId.Rime, Name = "Rimehollow", Family = WarFamily.Ember, Origin = origin, Yaw = yaw, Done = false };
            Build(site, _debug.transform);
            Log.Info("Rimehollow debug site at " + origin + ", " + PlaceRimePlan.NearTriangles + " triangles, " + PlaceRimePlan.SolidCount + " solid boxes.");
            return _debug;
        }

        /// <summary>Jumps to a stage of the built place: 0 far view, 1 way in, 2 puzzle, 3 breach room, 4 guardian, 5 pedestal.</summary>
        public static void DebugStage(int stage)
        {
            if (_live == null) { Log.Warn("Rimehollow: nothing is built, call PlaceRime.DebugSite first."); return; }
            _live.Stage(stage);
        }

        /// <summary>
        /// For looking at the breach room: starts its three waves in the hollow through HordeSystem.BeginRoom with the
        /// numbers of the built place, and opens the guardian door when they are beaten. False when it cannot begin.
        /// </summary>
        public static bool DebugBreach(int tier)
        {
            if (_live == null) { Log.Warn("Rimehollow: nothing is built, call PlaceRime.DebugSite first."); return false; }
            PlaceRimeRig rig = _live;
            Vector3 centre = rig.transform.TransformPoint(PlaceRimePlan.BreachCentre);
            return HordeSystem.BeginRoom(centre, PlaceRimePlan.HollowRadius - 1.5f, Mathf.Clamp(tier, 1, 5), WarFamily.Glass, 3, false, won =>
            {
                if (won && rig != null) rig.SetDoor(2, true);
            });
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
            HallBrazierLit = null;
        }
    }
}
