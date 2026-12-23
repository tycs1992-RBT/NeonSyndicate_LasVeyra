using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// Brings the Strip to life at night and the home court by day and night. Each place is built in small steps when the player
    /// comes near, uses the shared budget of extra people, and leaves again behind him or when he enters the Veil.
    /// </summary>
    public sealed class LookStreetLife : MonoBehaviour
    {
        public static LookStreetLife Instance { get; private set; }
        /// <summary>Distances for the Strip and the court: built nearer than the first, gone beyond the second.</summary>
        public const float StripNear = 150f, StripFar = 210f, CourtNear = 95f, CourtFar = 140f;
        private LookStreetPlan.StripPlaces _strip;
        private LookStreetPlan.CourtPlaces _court;
        private Task _job;
        private LookPlace _stripPlace, _courtPlace;
        private float _next;
        private bool _building, _night, _ready;

        public static void ResetStatics() { Instance = null; }

        public void Init() { Instance = this; }

        private void OnDestroy()
        {
            Drop(ref _stripPlace);
            Drop(ref _courtPlace);
            if (Instance == this) Instance = null;
        }

        private static void Drop(ref LookPlace p)
        {
            if (p != null) p.Remove();
            p = null;
        }

        private void Update()
        {
            if (!LookMats.On || Game.Layout == null || Game.Player == null || !Planned()) return;
            Vector3 player = Game.Player.transform.position;
            float dt = Time.deltaTime;
            if (_stripPlace != null) _stripPlace.Tick(dt, player);
            if (_courtPlace != null) _courtPlace.Tick(dt, player);
            if (Time.time < _next) return;
            _next = Time.time + 0.5f;
            bool veil = Game.Inner != null && (Game.Inner.IsInner || Game.Inner.Blend > 0.4f), away = WorldBounds.IsUnderground(player) || player.y > 260f;
            _night = LookStreetPlan.StripNight(Game.Atmo != null ? Game.Atmo.NightFactor : 1f, _night);
            if (_strip != null)
            {
                float d = MathUtil.FlatDistance(player, _strip.Heart);
                bool hidden = d > 80f || !LookPlace.Visible(_strip.Heart, 12f);
                if (_stripPlace != null && !_building && (veil || d > StripFar || (!_night && hidden))) Drop(ref _stripPlace);
                if (_stripPlace == null && !_building && LookPeople.Allowed && !away && _night && d < StripNear && (hidden || d > 45f)) Raise(_stripPlace = new LookStripPlace(_strip), "Strip life");
            }
            if (_court == null || _building) return;
            float c = MathUtil.FlatDistance(player, Game.Layout.RealmCourt04OB);
            if (_courtPlace != null && (veil || c > CourtFar)) Drop(ref _courtPlace);
            if (_courtPlace == null && LookPeople.Allowed && !away && c < CourtNear) Raise(_courtPlace = new LookCourtPlace(_court), "Court life");
        }

        private void Raise(LookPlace p, string name) { StartCoroutine(Build(p, name)); }

        private System.Collections.IEnumerator Build(LookPlace p, string name)
        {
            _building = true;
            IEnumerator<int> steps = p.Build();
            while (true)
            {
                bool more;
                try { more = !p.Gone && steps.MoveNext(); }
                catch (System.Exception e) { Log.Exception(name, e); more = false; }
                if (!more) break;
                yield return null;
            }
            p.Done();
            _building = false;
        }

        /// <summary>The places are chosen once on a worker thread from the finished city.</summary>
        private bool Planned()
        {
            if (_ready) return true;
            if (_job == null)
            {
                CityLayout layout = Game.Layout;
                _job = Task.Run(() =>
                {
                    _strip = LookStreetPlan.Strip(layout);
                    _court = LookStreetPlan.Court(layout);
                });
                return false;
            }
            if (!_job.IsCompleted) return false;
            if (_job.IsFaulted) { Log.Warn("Street life could not be planned: " + _job.Exception.InnerException); _strip = null; _court = null; }
            LookStreetMusic.Clip(LookStreetMusic.Tune.Club);
            _ready = true;
            return true;
        }

        // ------------------------------------------------------------------ for tests in Play mode

        /// <summary>Sets the clock to 22:00 and brings the player to the pavement in front of the club.</summary>
        public static bool GoStrip()
        {
            if (Instance == null || Instance._strip == null || Game.Player == null) return false;
            if (Game.Atmo != null) Game.Atmo.SetTime(22f);
            Vector3 at = Instance._strip.Door + new Vector3(6.6f, 0f, -9f), g;
            if (LookPeople.Ground(at, 8f, out g)) at = g;
            Game.Player.Teleport(at + Vector3.up * 0.2f, -20f);
            Drop(ref Instance._stripPlace);
            Instance._night = true;
            Instance._next = 0f;
            if (!Instance._building) Instance.Raise(Instance._stripPlace = new LookStripPlace(Instance._strip), "Strip life");
            return true;
        }

        /// <summary>Brings the player to the edge of the home court, looking at its middle.</summary>
        public static bool GoCourt()
        {
            if (Instance == null || Instance._court == null || Game.Player == null || Game.Layout == null) return false;
            Vector3 c = Game.Layout.RealmCourt04OB, at = c + new Vector3(0f, 0f, -13f), g;
            if (LookPeople.Ground(at, 8f, out g)) at = g;
            Game.Player.Teleport(at + Vector3.up * 0.2f, 0f);
            Instance._next = 0f;
            return true;
        }
    }
}
