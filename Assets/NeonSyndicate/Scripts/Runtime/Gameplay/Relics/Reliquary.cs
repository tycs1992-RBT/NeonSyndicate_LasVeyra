using System;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// The Reliquary at the hero's home: a small round hall with a ribbed vault in which every found Artifact stands on show
    /// on its own plinth. Build makes it once, Refresh shows what is owned, worn and newest.
    /// </summary>
    public static class Reliquary
    {
        private static ReliquaryView _view;
        private static int _owned, _worn = -1, _newest = -1;

        /// <summary>True once the hall stands.</summary>
        public static bool Built { get { return _view != null; } }

        /// <summary>Forgets the hall and what was shown. Call it from GameExtras.ResetStatics.</summary>
        public static void ResetStatics()
        {
            _view = null;
            _owned = 0;
            _worn = -1;
            _newest = -1;
        }

        /// <summary>
        /// Builds the hall on the first free level spot in front of the home, its door towards the court, with a paved way to it.
        /// A second call does nothing while the hall stands.
        /// </summary>
        public static void Build(Transform home, Vector3 ground)
        {
            if (_view != null) return;
            try
            {
                Vector3 at = Spot(ground);
                at.y = Ground(at, ground.y) + 0.07f;
                Vector3 away = at - ground;
                away.y = 0f;
                if (away.sqrMagnitude < 0.01f) away = Vector3.right;
                GameObject go = new GameObject("Reliquary");
                if (home != null) go.transform.SetParent(home, true);
                // The door is on the hall's -z side: turn that side to the court.
                go.transform.SetPositionAndRotation(at, Quaternion.LookRotation(away.normalized, Vector3.up));
                _view = go.AddComponent<ReliquaryView>();
                _view.Make();
                _view.Show(_owned, _worn, _newest);
                ReliquaryPath.Lay(go.transform, ground);
                // Grass and stones that came up before the hall stood would grow through its floor.
                LookGround.Bare(at, ReliquaryLayout.Radius + 1.4f);
                PlaceSounds.Reliquary(_view.transform, _owned, _newest);
                Log.Info("Reliquary built at " + at);
            }
            catch (Exception e)
            {
                Log.Exception("Reliquary", e);
            }
        }

        /// <summary>Far from home the hall is put away, near it stands again.</summary>
        internal static void Stand(bool near)
        {
            if (_view != null && _view.gameObject.activeSelf != near) _view.gameObject.SetActive(near);
        }

        /// <summary>Shows the owned ones (a bit for each), the worn one (-1 for none) and puts a spark on the newest (-1 for none).</summary>
        public static void Refresh(int owned, int worn, int newest)
        {
            _owned = owned & 0xFFF;
            _worn = worn;
            _newest = newest;
            if (_view == null) return;
            try { _view.Show(_owned, _worn, _newest); }
            catch (Exception e) { Log.Exception("Reliquary refresh", e); }
            PlaceSounds.Reliquary(_view.transform, _owned, _newest);
        }

        /// <summary>The spot in the world where the player stands to look at plinth i (zero before the hall is built).</summary>
        public static Vector3 Plinth(int i)
        {
            if (_view == null || i < 0 || i >= ReliquaryLayout.Count) return Vector3.zero;
            return _view.transform.TransformPoint(ReliquaryLayout.Stand(i));
        }

        /// <summary>The plinth the given spot of the world stands before, or -1.</summary>
        public static int Near(Vector3 world, float within)
        {
            if (_view == null) return -1;
            Vector3 local = _view.transform.InverseTransformPoint(world);
            if (local.y < -1f || local.y > 4f) return -1;
            return ReliquaryLayout.Nearest(local, within);
        }

        /// <summary>The line cut into plinth i: where its Artifact is said to lie.</summary>
        public static string Lies(int i) { return ArtifactLook.Lies(i); }

        /// <summary>Debug: shows the first n Artifacts as found (0 empties the hall, 12 opens the eye), the first worn, the last newest.</summary>
        public static void DebugFill(int n)
        {
            n = Mathf.Clamp(n, 0, ReliquaryLayout.Count);
            Refresh((1 << n) - 1, n > 0 ? 0 : -1, n - 1);
            Log.Info("Reliquary debug: " + n + " of 12 shown" + (_view == null ? " (the hall is not built yet)" : ""));
        }

        /// <summary>Where the hall may stand: to the right of the home's front, near first, never inside anything and never on a slope.</summary>
        private static Vector3 Spot(Vector3 ground)
        {
            for (int r = 0; r < Far.Length; r++)
                for (int a = 0; a < Turns.Length; a++)
                {
                    float w = Turns[a] * Mathf.Deg2Rad;
                    Vector3 at = ground + new Vector3(Mathf.Sin(w) * Far[r], 0f, Mathf.Cos(w) * Far[r]);
                    if (!Taken(at) && Level(at)) return at;
                }
            Log.Warn("Reliquary: no free spot around the home, it is built 60 m in front of it.");
            return ground + new Vector3(0f, 0f, -60f);
        }

        private static readonly float[] Far = { 40f, 44f, 48f, 54f, 60f };
        private static readonly float[] Turns = { 142f, 154f, 130f, 118f, 106f, 94f, 206f, 218f, 230f, 242f, 254f, 180f };

        /// <summary>True when the ground under the whole hall lies within 0.7 m of height.</summary>
        private static bool Level(Vector3 at)
        {
            float low = float.MaxValue, high = float.MinValue;
            for (int i = 0; i < 9; i++)
            {
                Vector3 p = i == 0 ? at : at + ReliquaryLayout.Polar(ReliquaryLayout.Radius + 0.6f, 45f * i, 0f);
                RaycastHit hit;
                if (!Physics.Raycast(new Vector3(p.x, at.y + 6f, p.z), Vector3.down, out hit, 14f, Layers.WorldMask, QueryTriggerInteraction.Ignore)) return false;
                low = Mathf.Min(low, hit.point.y);
                high = Mathf.Max(high, hit.point.y);
            }
            return high - low < 0.7f;
        }

        private static bool Taken(Vector3 at)
        {
            float y = Ground(at, at.y);
            return Physics.CheckBox(new Vector3(at.x, y + 3.4f, at.z), new Vector3(9.6f, 2.6f, 9.6f), Quaternion.identity, Layers.WorldMask, QueryTriggerInteraction.Ignore);
        }

        /// <summary>The highest ground under the hall (middle and four points of the wall), so the floor is never buried.</summary>
        private static float Ground(Vector3 at, float fallback)
        {
            float best = float.MinValue;
            for (int i = 0; i < 5; i++)
            {
                Vector3 p = i == 0 ? at : at + ReliquaryLayout.Polar(ReliquaryLayout.Radius, 90f * i, 0f);
                RaycastHit hit;
                if (Physics.Raycast(new Vector3(p.x, at.y + 6f, p.z), Vector3.down, out hit, 14f, Layers.WorldMask, QueryTriggerInteraction.Ignore)) best = Mathf.Max(best, hit.point.y);
            }
            return best > float.MinValue ? best : fallback;
        }
    }
}
