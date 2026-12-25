using System;
using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    // The ground under the hidden places. While the city lays its ground it leaves an opening for the Tidegrave, which lies
    // under the sand and brings its own land; a lid of the same sand covers that opening as long as the place does not stand.
    // While the wilds are planned the six places find their ground and the open scatter there makes room.
    public sealed partial class PlaceSystem
    {
        private const string OpeningId = "Place:tide";

        // What the planner found while the world was built. It belongs to the world, not to a play.
        private static PlacePlan _plan;
        private static WildsPlan _wilds;
        private static List<WildsLayout.Reserved> _reserved;
        private static GameObject _lid;

        /// <summary>
        /// Called by the city builder before it lays the ground (one line in CityBuilder.BuildGround): leaves the opening for the
        /// Tidegrave and lays the lid over it at once, so there is never a hole in the desert.
        /// </summary>
        public static void OpenGround(CityLayout city)
        {
            try
            {
                if (!PlacePlanner.SunkFits(city)) return;
                RectF r = PlacePlanner.Opening();
                _lid = new GameObject("Sand over the Tidegrave");
                _lid.layer = Layers.World;
                BoxCollider box = _lid.AddComponent<BoxCollider>();
                box.center = new Vector3(r.CenterX, -1f, r.CenterZ);
                box.size = new Vector3(r.Width, 2f, r.Depth);
                MeshBuilder b = new MeshBuilder(1) { Tile = 12f };
                b.FlatRect(0, r.X0, r.Z0, r.X1, r.Z1, -0.03f, UVMode.World);
                Shapes.MeshObject("Sand", b.ToMesh("Sand over the Tidegrave"), new[] { LiveGroundMaterialsL3.Floor }, _lid.transform, false);
                WorldApertures.Register(OpeningId, r);
                Log.Info(LogPrefix + "The desert has an opening for " + PlacePlanner.Names[(int)PlaceId.Tide] + ".");
            }
            catch (Exception e)
            {
                Log.Exception(LogPrefix + "Opening the ground", e);
                WorldApertures.Unregister(OpeningId);
                if (_lid != null) UnityEngine.Object.Destroy(_lid);
                _lid = null;
            }
        }

        /// <summary>True when a place can stand as its maker built it: one that lies under the sand needs the opening.</summary>
        private static bool GroundOpen(PlaceId id) { return !PlacePlanner.Sinks(id) || (_lid != null && WorldApertures.Find(OpeningId) != null); }

        /// <summary>The sand lies over the opening whenever the place under it does not stand.</summary>
        private void Lid()
        {
            if (_lid == null) return;
            Place a = _places[(int)PlaceId.Tide];
            bool shut = a == null || !a.Ready || a.Shell;
            if (_lid.activeSelf != shut) _lid.SetActive(shut);
        }

        /// <summary>
        /// Called by the wilds between planning and building: finds the ground of the six places and of all things of the open
        /// world and gives back the plan without the open scatter under them. The plan of the wilds itself stays whole for
        /// everyone who reads it later.
        /// </summary>
        public static WildsPlan MakeRoom(CityLayout city, WildsPlan wilds, List<WildsLayout.Reserved> reserved)
        {
            WildsPlan made = wilds;
            try
            {
                _wilds = wilds;
                _reserved = reserved;
                int dunes = PlacePlanner.Level(wilds);
                if (dunes > 0) Log.Info(LogPrefix + dunes + " rises of the land went, so the ground of the Tidegrave is flat.");
                _plan = PlacePlanner.Plan(city, wilds, reserved);
                int carved;
                made = PlacePlanner.Carve(wilds, _plan, out carved);
                Log.Info(LogPrefix + _plan.Found + " of " + PlacePlanner.Count + " hidden places found their ground, " + carved + " pieces of open scatter make room.");
            }
            catch (Exception e)
            {
                Log.Exception(LogPrefix + "Planning", e);
                _plan = null;
                made = wilds;
            }
            return WorldObjects.MakeRoom(city, wilds, made, reserved, _plan);
        }

        /// <summary>The site of a place, or null when it found no ground.</summary>
        public static PlaceSite SiteOf(PlaceId id) { return _plan != null ? _plan.Sites[(int)id] : null; }

        /// <summary>True when a point lies on the ground of a hidden place or this near to it, for others who look for free ground.</summary>
        public static bool Covers(Vector3 p, float margin)
        {
            for (int i = 0; _plan != null && i < PlacePlanner.Count; i++)
                if (i != (int)PlaceId.Choir && _plan.Sites[i] != null && PlacePlanner.Outside(_plan.Sites[i], p) < margin) return true;
            return false;
        }

        private static float _roofAsk = -1f;
        private static bool _roofed;

        /// <summary>True when the eye is under the roof of the hidden place he is in: something built is over it (asked four times a second).</summary>
        public static bool Roofed(Vector3 eye)
        {
            if (Here == null) { _roofed = false; _roofAsk = -1f; return false; }
            float now = Time.unscaledTime;
            if (now < _roofAsk) return _roofed;
            _roofAsk = now + 0.25f;
            RaycastHit over;
            _roofed = Physics.Raycast(eye, Vector3.up, out over, 45f, Layers.WorldMask, QueryTriggerInteraction.Ignore);
            return _roofed;
        }

        /// <summary>What the planner of the world objects needs to keep clear of the places, or null.</summary>
        internal static PlacePlan PlannedPlaces { get { return _plan; } }

        /// <summary>Forgets everything that outlives a scene. Called from GameExtras.ResetStatics.</summary>
        public static void ResetStatics()
        {
            Instance = null;
            _plan = null;
            _wilds = null;
            _reserved = null;
            _lid = null;
            _roofAsk = -1f;
            _roofed = false;
        }
    }
}
