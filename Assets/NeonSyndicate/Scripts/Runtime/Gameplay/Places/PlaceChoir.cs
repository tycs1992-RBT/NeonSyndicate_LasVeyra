using System;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// The Hanging Choir, the second hidden place: a rock that floats high over the canal with six great glass bells hung
    /// round it. The way in is a stair of floating stones and one long glide, the wheel is six chimes on the bell walk
    /// (strike a chime with the family that beats the colour its bell wears and the bell answers), the breach comes in the
    /// open court, the guardian waits in the round hall below, and a ribbon of glass leads back down to the far quay.
    /// The place lies in its own frame: origin at the gate sill, +Z goes in. Give the site a yaw that lays +Z along the canal.
    /// </summary>
    public static class PlaceChoir
    {
        private static PlaceChoirLive _live;
        private static GameObject _debug;
        private static bool _hooked;

        /// <summary>The bells that ring, one bit for each, as the place shows them now.</summary>
        public static int Rung { get { return _live != null ? _live.Rung : 0; } }

        /// <summary>True while a built Choir stands in the world.</summary>
        public static bool Standing { get { return _live != null; } }

        /// <summary>Builds the whole place under a root and says where everything is.</summary>
        public static PlaceParts Build(PlaceSite s, Transform root) { return Build(s, root, true); }

        private static PlaceParts Build(PlaceSite s, Transform root, bool spread)
        {
            PlaceParts p = new PlaceParts();
            p.SetDoor = (door, open) => { };
            p.SetDone = done => { };
            if (s == null) return p;
            p.BreachCentre = s.Origin; p.GuardianCentre = s.Origin; p.GuardianSpawn = s.Origin; p.ShrineSpot = s.Origin; p.ShortCutEnd = s.Origin;
            p.BreachRadius = 17f; p.GuardianRadius = PlaceChoirPlan.HallRadius - 1f;
            try
            {
                GameObject go = new GameObject("Hanging Choir");
                if (root != null) go.transform.SetParent(root, true);
                go.transform.position = s.Origin;
                go.transform.rotation = Quaternion.Euler(0f, s.Yaw, 0f);
                PlaceChoirLive live = go.AddComponent<PlaceChoirLive>();
                live.Begin(s, p, spread);
                _live = live;
                if (!_hooked) { WorldObjects.Opened += OnOpened; _hooked = true; }
            }
            catch (Exception e) { Log.Exception("Hanging Choir build", e); }
            return p;
        }

        /// <summary>The shape one sees from far away, without collision: rock, bells, the slow ring of light.</summary>
        public static GameObject Far(PlaceSite s)
        {
            GameObject go = new GameObject("Far " + (s != null ? s.Name : "Hanging Choir"));
            if (s == null) return go;
            go.transform.position = s.Origin;
            go.transform.rotation = Quaternion.Euler(0f, s.Yaw, 0f);
            try { PlaceChoirLive.MakeFar(go, s.Done); }
            catch (Exception e) { Log.Exception("Hanging Choir far shape", e); }
            return go;
        }

        /// <summary>
        /// A strike of the gauntlet or a power near the place (wire it to the swing and the cast of the battle). Rings the
        /// bell whose chime it reaches when the family is the right one. True when a chime was reached at all.
        /// </summary>
        public static bool Strike(WarFamily family, Vector3 at, float reach)
        {
            return _live != null && _live.Strike(family, at, reach);
        }

        /// <summary>Stills every bell that was rung by a strike here (the still stone by the wheel door does the same).</summary>
        public static void Still() { if (_live != null) _live.Still(); }

        /// <summary>The moment the Artifact rises: every bell rings once and the beam turns to gold.</summary>
        public static void ArtifactMoment() { if (_live != null) _live.Moment(); }

        private static void OnOpened(ObjSpot spot)
        {
            if (_live == null || spot.Kind != ObjKind.WheelLock) return;
            int bell = spot.Id - PlaceChoirPlan.FirstBellId;
            if (bell >= 0 && bell < PlaceChoirPlan.Bells) _live.Opened(bell);
        }

        internal static void Gone(PlaceChoirLive live) { if (_live == live) _live = null; }

        // ------------------------------------------------------------------ debug

        /// <summary>Builds the place at once at a spot, for a look without the rest of the world. Returns its root.</summary>
        public static GameObject DebugSite(Vector3 origin, float yaw)
        {
            if (_debug != null) UnityEngine.Object.Destroy(_debug);
            _debug = new GameObject("Choir debug");
            PlaceSite s = new PlaceSite { Id = PlaceId.Choir, Name = "The Hanging Choir", Family = WarFamily.Glass, Origin = origin, Yaw = yaw, Done = false };
            Build(s, _debug.transform, false);
            GameObject far = Far(s);
            far.transform.SetParent(_debug.transform, true);
            far.SetActive(false);
            return _debug;
        }

        /// <summary>Jumps to a stage of the built place: 0 far view, 1 way in, 2 puzzle, 3 breach room, 4 guardian, 5 pedestal.</summary>
        public static void DebugStage(int stage)
        {
            if (_live == null) { Log.Warn("Hanging Choir: nothing is built, call PlaceChoir.DebugSite first."); return; }
            _live.Stage(stage);
        }

        /// <summary>Forgets everything, for a play session without a domain reload.</summary>
        public static void ResetStatics()
        {
            if (_hooked) WorldObjects.Opened -= OnOpened;
            _hooked = false;
            _live = null;
            _debug = null;
        }
    }
}
