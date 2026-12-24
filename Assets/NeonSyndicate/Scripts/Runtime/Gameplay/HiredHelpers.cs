using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// Dante's two helpers: they come for 90 seconds, fight what fights the player, and then walk off by themselves. They are
    /// on the player's side all the time (his own rounds never turn them), they never come during a mission or a pursuit, and
    /// they leave at once when a mission starts.
    /// </summary>
    public sealed class HiredHelpers : MonoBehaviour
    {
        private readonly List<NpcController> _team = new List<NpcController>();
        private readonly System.Random _rand = new System.Random(90210);
        private float _until, _goneAt, _look;
        private bool _leaving;

        /// <summary>True while helpers are with the player.</summary>
        public bool Here { get { return _team.Count > 0 && !_leaving; } }

        private void Start()
        {
            HudOverlays.Register("hired helpers", Draw);
        }

        /// <summary>True when two helpers could come now; otherwise the line says why not.</summary>
        public bool CanCome(out string line)
        {
            PlayerController p = Game.Player;
            line = "Not now.";
            if (p == null || p.IsDead) return false;
            if (Game.Missions != null && Game.Missions.Active != null) { line = "You're on a job. My people don't walk into somebody else's plan."; return false; }
            if (Game.Wanted != null && Game.Wanted.Stars > 0) { line = "With wardens on you? My people have families. Lose them first."; return false; }
            if (_team.Count > 0) { line = "You already have my people. Use them."; return false; }
            // A room stands high above the street and goes away behind him: they would be left hanging in the air.
            if (WorldContext.RegionAt(p.transform.position, true) == WorldRegion.Interior) { line = "They can't get to you in there. Go somewhere more open."; return false; }
            Vector3 a, b;
            if (!Spots(out a, out b)) { line = "They can't get to you in there. Go somewhere more open."; return false; }
            return true;
        }

        /// <summary>Brings two helpers to free ground near the player.</summary>
        public bool Send(out string line)
        {
            Vector3 a, b;
            line = "They can't get to you there.";
            if (!Spots(out a, out b)) return false;
            Add(a, "Bram", WeaponId.CoilBurst);
            Add(b, "Odile", WeaponId.ArcCarbine);
            _until = Time.time + PhoneRules.HelperSeconds;
            _leaving = false;
            line = "Bram and Odile are with you. Ninety seconds, then they go home. Don't get them killed.";
            return true;
        }

        private void Add(Vector3 at, string name, WeaponId gun)
        {
            NpcController n = NpcController.Spawn(at, MathUtil.YawOf(MathUtil.Flat(Game.PlayerPosition - at)), NpcRole.Companion, Appearance.Random(_rand), -1);
            n.Persistent = true;
            n.DropsLoot = false;
            n.DisplayName = name;
            n.Health.MaxHealth = n.Health.Health = 320f;
            n.transform.SetParent(transform, true);
            n.Arm(gun);
            n.SetState(NpcState.Follow);
            _team.Add(n);
            if (Game.Fx != null) Game.Fx.Flash(at + Vector3.up, UIKit.Gold, 3f, 6f, 0.35f);
        }

        /// <summary>Two free places on the ground near the player, behind him when possible.</summary>
        private static bool Spots(out Vector3 a, out Vector3 b)
        {
            a = b = Vector3.zero;
            PlayerController p = Game.Player;
            if (p == null) return false;
            int found = 0;
            Vector3 back = -MathUtil.Flat(p.transform.forward).normalized;
            for (int i = 0; i < 28 && found < 2; i++)
            {
                float turn = ((i % 7) + 1) / 2 * (i % 2 == 0 ? 25f : -25f);
                Vector3 want = p.transform.position + Quaternion.Euler(0f, turn, 0f) * back * (4f + i / 7 * 2f);
                RaycastHit hit;
                if (!Physics.Raycast(want + Vector3.up * 2f, Vector3.down, out hit, 4.5f, Layers.WorldMask, QueryTriggerInteraction.Ignore) || hit.normal.y < 0.8f) continue;
                Vector3 g = hit.point;
                if (Physics.CheckCapsule(g + Vector3.up * 0.5f, g + Vector3.up * 1.5f, 0.38f, ~(1 << 2), QueryTriggerInteraction.Ignore)) continue;
                if (Physics.Linecast(p.transform.position + Vector3.up * 1.2f, g + Vector3.up * 1.2f, Layers.WorldMask, QueryTriggerInteraction.Ignore)) continue;
                if (found == 1 && (g - a).sqrMagnitude < 2.2f) continue;
                if (found++ == 0) a = g;
                else b = g;
            }
            return found == 2;
        }

        private void Update()
        {
            if (_team.Count == 0 || Time.time < _look) return;
            _look = Time.time + 0.4f;
            for (int i = _team.Count - 1; i >= 0; i--)
            {
                NpcController n = _team[i];
                if (n != null && !n.IsDead) continue;
                if (n != null) n.Persistent = false;
                _team.RemoveAt(i);
            }
            bool stop = Game.Player == null || Game.Player.IsDead || (Game.Missions != null && Game.Missions.Active != null);
            if (!_leaving && (stop || Time.time >= _until)) Leave();
            if (_leaving) Clear(stop);
        }

        private void Leave()
        {
            bool aboard = false;
            foreach (NpcController n in _team)
            {
                if (!n.InVehicle) continue;
                Vehicle v = n.CurrentVehicle;
                if (v != null && v.Speed > 3f && Time.time < _until + 40f) aboard = true;
            }
            // Nobody jumps out of a moving car: they wait until it is slow, at most 40 seconds.
            if (aboard) return;
            _leaving = true;
            _goneAt = Time.time + 14f;
            foreach (NpcController n in _team)
            {
                if (n.InVehicle) n.ExitVehicleImmediate(false);
                n.Target = null;
                n.Pacifist = true;
                n.IgnoreThreats = true;
                n.Role = NpcRole.Civilian;
                n.SetState(NpcState.Wander);
            }
            if (_team.Count > 0 && Game.Hud != null) Game.Hud.Notify("Dante's people go home.", 3f);
        }

        /// <summary>Takes the leaving helpers out of the world once nobody looks, or after a while in any case.</summary>
        private void Clear(bool now)
        {
            Camera cam = Camera.main;
            for (int i = _team.Count - 1; i >= 0; i--)
            {
                NpcController n = _team[i];
                Vector3 at = n.transform.position + Vector3.up;
                bool seen = false;
                if (cam != null)
                {
                    Vector3 s = cam.WorldToViewportPoint(at);
                    seen = s.z > 0f && s.x > -0.05f && s.x < 1.05f && s.y > -0.05f && s.y < 1.05f && s.z < 70f;
                }
                if (!now && Time.time < _goneAt && (seen || Time.time < _goneAt - 9f)) continue;
                if (seen && Game.Fx != null) Game.Fx.Flash(at, UIKit.Gold, 3f, 5f, 0.35f);
                Destroy(n.gameObject);
                _team.RemoveAt(i);
            }
            if (_team.Count == 0) _leaving = false;
        }

        private void Draw(float w, float h)
        {
            if (!Here) return;
            int left = Mathf.Max(0, Mathf.CeilToInt(_until - Time.time));
            UIKit.Rect(new Rect(36f, 292f, 214f, 30f), new Color(0f, 0f, 0f, 0.5f));
            UIKit.Text(new Rect(46f, 295f, 200f, 24f), "Dante's people   " + left / 60 + ":" + (left % 60).ToString("00"), 17, UIKit.Gold, TextAnchor.MiddleLeft, FontStyle.Bold);
        }
    }
}
