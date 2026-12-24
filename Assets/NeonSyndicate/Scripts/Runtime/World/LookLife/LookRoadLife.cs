using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// Life on the open road: about twenty small stops between the city and the wilds. A stop is built piece by piece when the
    /// player comes near and taken away behind him, never more than three at once, and never while the player is in the Veil.
    /// </summary>
    public sealed class LookRoadLife : MonoBehaviour
    {
        public static LookRoadLife Instance { get; private set; }
        private List<LookRoadStop> _stops;
        private Task<List<LookRoadStop>> _job;
        private readonly List<LookRoadStopView> _alive = new List<LookRoadStopView>();
        private readonly HashSet<int> _dead = new HashSet<int>();
        /// <summary>The day each stop gave its small thing, by stop.</summary>
        private readonly Dictionary<int, int> _given = new Dictionary<int, int>();
        private float _next;
        private bool _building;

        public static void ResetStatics() { Instance = null; }

        /// <summary>The planned stops (empty until the plan is ready).</summary>
        public IList<LookRoadStop> Stops { get { return _stops ?? (IList<LookRoadStop>)new LookRoadStop[0]; } }
        public int Alive { get { return _alive.Count; } }

        public void Init() { Instance = this; }

        private void OnDestroy()
        {
            for (int i = 0; i < _alive.Count; i++) _alive[i].Remove();
            _alive.Clear();
            if (Instance == this) Instance = null;
        }

        private void Update()
        {
            if (!LookMats.On || Game.Layout == null || Game.Player == null) return;
            if (_stops == null) { Plan(); return; }
            Vector3 player = Game.Player.transform.position;
            float dt = Time.deltaTime;
            for (int i = 0; i < _alive.Count; i++) _alive[i].Tick(dt, player);
            if (Time.time < _next) return;
            _next = Time.time + 0.5f;
            bool veil = Game.Inner != null && (Game.Inner.IsInner || Game.Inner.Blend > 0.4f);
            for (int i = _alive.Count - 1; i >= 0; i--)
            {
                if (_building && i == _alive.Count - 1 && !veil) continue;
                if (!LookRoadPlan.Remove(MathUtil.FlatDistance(player, _alive[i].Stop.Position), veil)) continue;
                _alive[i].Remove();
                _alive.RemoveAt(i);
            }
            if (_building || !LookPeople.Allowed || WorldBounds.IsUnderground(player) || player.y > 260f) return;
            LookRoadStop best = null;
            float near = float.MaxValue;
            foreach (LookRoadStop s in _stops)
            {
                float d = MathUtil.FlatDistance(player, s.Position);
                if (d >= near || _dead.Contains(s.Index) || Standing(s) || !LookRoadPlan.Build(d, _alive.Count, false)) continue;
                near = d;
                best = s;
            }
            if (best == null) return;
            LookRoadStopView view = new LookRoadStopView(best, this);
            if (!view.FindGround()) { _dead.Add(best.Index); Log.Info("Road stop " + best.Index + " has no free ground, skipped."); return; }
            _alive.Add(view);
            StartCoroutine(Build(view));
        }

        private System.Collections.IEnumerator Build(LookRoadStopView view)
        {
            _building = true;
            IEnumerator<int> steps = view.Build();
            while (true)
            {
                bool more;
                try { more = !view.Gone && steps.MoveNext(); }
                catch (System.Exception e) { Log.Exception("Road stop " + view.Stop.Kind, e); more = false; }
                if (!more) break;
                yield return null;
            }
            _building = false;
        }

        private bool Standing(LookRoadStop s)
        {
            for (int i = 0; i < _alive.Count; i++) if (_alive[i].Stop == s) return true;
            return false;
        }

        /// <summary>Collects what must stay free on this thread, then lets a worker choose the places.</summary>
        private void Plan()
        {
            if (_job != null)
            {
                if (!_job.IsCompleted) return;
                if (_job.IsFaulted) Log.Warn("Road stops could not be planned: " + _job.Exception.InnerException);
                _stops = _job.IsFaulted ? new List<LookRoadStop>() : _job.Result;
                _job = null;
                Log.Info("Road stops planned: " + _stops.Count);
                return;
            }
            if (Game.Wilds != null && !Game.Wilds.LandmarksReady && Time.timeSinceLevelLoad < 60f) return;
            if (!LookLandmarks.Ready && Time.timeSinceLevelLoad < 60f) return;
            List<WildsLayout.Reserved> keep = new List<WildsLayout.Reserved>();
            CityLayout layout = Game.Layout;
            try
            {
                Vector3 p;
                if (Game.Strongholds != null)
                    foreach (string id in new[] { "hearthspire", "galehook", "sunscar" })
                        if (Game.Strongholds.TryGetVisualAnchor(id, out p)) keep.Add(new WildsLayout.Reserved(p, 110f));
                if (Game.Territories != null) foreach (Vector3 at in Game.Territories.PlacedOrigins()) keep.Add(new WildsLayout.Reserved(at, 75f));
                foreach (LootChestSite s in LootWorldLayout.Chests(layout, Game.Seed)) keep.Add(new WildsLayout.Reserved(s.Pos, 5f));
            }
            catch (System.Exception e) { Log.Exception("Road stops: reserved places", e); }
            foreach (Interactable it in Interactable.All) if (it != null) keep.Add(new WildsLayout.Reserved(it.transform.position, 6f));
            LookLandmarks.Reserve(keep);
            WorldObjects.Reserve(keep);
            WildsPlan wilds = Game.Wilds != null ? Game.Wilds.Plan : null;
            _job = Task.Run(() => LookRoadPlan.Plan(layout, wilds, keep));
        }

        // ------------------------------------------------------------------ small gifts, once a day at each stop

        private static int Today { get { return Game.Atmo != null ? Game.Atmo.Day : 0; } }

        public bool GaveToday(LookRoadStop s)
        {
            int day;
            return _given.TryGetValue(s.Index, out day) && day == Today;
        }

        public void Gave(LookRoadStop s) { _given[s.Index] = Today; }

        /// <summary>The nearest wild place nobody found yet, as a spoken hint (null when all are found).</summary>
        public static string Hint(Vector3 from)
        {
            if (Game.Wilds == null || Game.Wilds.Plan == null) return null;
            WildSite best = null;
            float near = float.MaxValue;
            foreach (WildSite s in Game.Wilds.Plan.Sites)
            {
                float d = MathUtil.FlatDistance(from, s.Center);
                if (d >= near || Game.Wilds.Found(s)) continue;
                near = d;
                best = s;
            }
            if (best == null) return null;
            return "You have not seen " + best.Name + " yet? Go " + LookRoadPlan.Compass(from, best.Center) + ", about " + Mathf.RoundToInt(near / 50f) * 50 + " metres.";
        }

        // ------------------------------------------------------------------ for tests in Play mode

        /// <summary>Brings the player to the first stop of a kind, on the road side of it.</summary>
        public static bool Go(LookRoadKind kind)
        {
            if (Instance != null) foreach (LookRoadStop s in Instance.Stops) if (s.Kind == kind) return Go(s.Index);
            return false;
        }

        /// <summary>Brings the player to a stop by its number.</summary>
        public static bool Go(int index)
        {
            if (Instance == null || Game.Player == null || index < 0 || index >= Instance.Stops.Count) return false;
            LookRoadStop s = Instance.Stops[index];
            Vector3 front = Quaternion.Euler(0f, s.Yaw, 0f) * Vector3.forward, at = s.Position + front * (LookRoadPlan.Room + 1.5f), ground;
            if (LookPeople.Ground(at, 30f, out ground)) at = ground;
            Game.Player.Teleport(at + Vector3.up * 0.2f, s.Yaw + 180f);
            Instance._dead.Remove(index);
            Instance._next = 0f;
            return true;
        }
    }
}
