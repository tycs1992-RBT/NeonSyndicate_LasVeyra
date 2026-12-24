using System;
using UnityEngine;

namespace NeonSyndicate
{
    // How the places take care of him: a blow or a fall that would kill sets him back on his feet by the last lamp, a pit gives
    // him back to his last ledge, a load in the middle of a place waits until the place stands again, and for a moment the
    // camera looks at the landmark or at the Artifact.
    public sealed partial class PlaceSystem
    {
        /// <summary>He is being put somewhere: the picture goes dark, he stands there as soon as there is a floor, light again.</summary>
        private sealed class Move
        {
            public Vector3 At;
            public float Yaw, Damage, Since;
            public bool Heal, Put;
            /// <summary>Nothing happens before this place stands; then he stands up at its last lamp, or where a debug beat begins.</summary>
            public Place Wait;
            public int Beat = -1;
        }

        private Move _move;
        private PlayerController _guarded;
        private Func<DamageInfo, bool> _catch, _own;
        private Vector3 _safe, _lookTo, _lookFrom, _lookEye;
        private float _safeIn, _lastY, _look, _lookFor;
        private bool _fell, _hasSafe, _loaded;

        // ================================================================== nobody dies here

        /// <summary>Catches a blow that would kill him while he is in a place. Whoever caught it before is still asked first.</summary>
        private void Guard(PlayerController p)
        {
            if (p.Health == null || RingSystem.BoutRunning) return;
            if (_catch == null) _catch = Catch;
            if (ReferenceEquals(p.Health.OnLethal, _catch)) return;
            _own = p.Health.OnLethal;
            p.Health.OnLethal = _catch;
            _guarded = p;
        }

        private void Unguard()
        {
            if (_guarded != null && _guarded.Health != null && ReferenceEquals(_guarded.Health.OnLethal, _catch)) _guarded.Health.OnLethal = _own;
            _guarded = null;
            _own = null;
            _fell = false;
        }

        private bool Catch(DamageInfo info)
        {
            if (_own != null && _own(info)) return true;
            _fell = true;
            return true;
        }

        private void HeFell(Place a, PlayerController p)
        {
            _fell = false;
            if (_move != null) return;
            EndFight("he fell");
            SetBack(LampSpot(a), a.Site.Yaw, true, 0f);
            if (Game.Hud != null) Game.Hud.Notify("You wake by the last lamp. Nothing is lost.", 4f);
        }

        /// <summary>The lamp he stands up at: gate, wheel exit or guardian door.</summary>
        private static Vector3 LampSpot(Place a)
        {
            Vector3[] lamps = a.Parts != null ? a.Parts.Lamps : null;
            if (lamps == null || lamps.Length == 0) return Outdoors(a.Site, 24f);
            return lamps[PlaceRules.Lamp(Bits(a), lamps.Length)];
        }

        /// <summary>A spot on the open ground this far before the gate. The Choir's is on the quay by its first stone.</summary>
        private static Vector3 Outdoors(PlaceSite s, float before)
        {
            Vector3 at = s.Id == PlaceId.Choir
                ? new Vector3(s.Origin.x - 42f - Mathf.Max(0f, before - 24f), 24f, CityLayout.CanalZ + 19.5f)
                : PlacePlanner.ToWorld(s.Origin, s.Yaw, new Vector3(0f, 6f, -before));
            RaycastHit hit;
            if (Physics.Raycast(at + Vector3.up * 34f, Vector3.down, out hit, 90f, Layers.WorldMask, QueryTriggerInteraction.Ignore)) at.y = hit.point.y + 0.06f;
            else at.y = s.Id == PlaceId.Choir ? 0.2f : s.Origin.y;
            return at;
        }

        // ================================================================== ledges and pits

        private void TickFall(Place a, PlayerController p, Vector3 me, float dt)
        {
            float speed = (me.y - _lastY) / dt;
            _lastY = me.y;
            if (p.InVehicle || p.IsRagdolled || p.IsDead) return;
            if (p.IsGroundedPublic)
            {
                _safeIn -= dt;
                if (_safeIn > 0f) return;
                _safeIn = 0.3f;
                if (Floor(me)) { _safe = me; _hasSafe = true; }
                return;
            }
            float below = _safe.y - me.y;
            if (!_hasSafe || p.Gliding || p.TravelState == TravelMode.Flight || speed > -6f || !PlaceRules.Pit(below)) return;
            if (below < PlaceRules.SafeFall && Physics.Raycast(me + Vector3.up * 0.5f, Vector3.down, PlaceRules.SafeFall - below + 0.5f, Layers.WorldMask, QueryTriggerInteraction.Ignore)) return;
            // The Hanging Choir takes no toll: it is a long way down there already.
            float toll = a.Site.Id == PlaceId.Choir ? 0f : PlaceRules.PitDamage;
            SetBack(_hasSafe && Floor(_safe) ? _safe : LampSpot(a), MathUtil.YawOf(p.transform.forward), false, toll);
        }

        private static bool Floor(Vector3 at)
        {
            return Physics.Raycast(at + Vector3.up * 0.5f, Vector3.down, 1.6f, Layers.WorldMask, QueryTriggerInteraction.Ignore);
        }

        // ================================================================== putting him somewhere

        private void SetBack(Vector3 at, float yaw, bool heal, float damage)
        {
            _move = new Move { At = at, Yaw = yaw, Heal = heal, Damage = damage };
            if (Game.Hud != null) Game.Hud.FadeTo(1f, 0.22f);
        }

        /// <summary>
        /// After a load, and when a place was just built: whoever stands in the air or in the rock of a place that was not there
        /// a moment ago is put by its last lamp.
        /// </summary>
        private void WakeInside(Vector3 me)
        {
            PlayerController p = Game.Player;
            if (p == null || p.InVehicle || _move != null) return;
            for (int i = 0; i < _places.Length; i++)
            {
                Place a = _places[i];
                if (a == null || PlacePlanner.Outside(a.Site, me) > 0f) continue;
                float up = me.y - a.Site.Origin.y;
                if (up < -26f || up > 90f) continue;
                if (a.Ready)
                {
                    if (!Physics.CheckCapsule(me + Vector3.up * 0.6f, me + Vector3.up * 1.4f, 0.2f, Layers.WorldMask, QueryTriggerInteraction.Ignore)) return;
                    SetBack(LampSpot(a), a.Site.Yaw, false, 0f);
                    return;
                }
                // Loaded inside a place that does not stand yet: only its own floors count here, the open ground is far below.
                if (up < -0.5f && !PlacePlanner.Sinks(a.Site.Id)) continue;
                // On the sand over the Tidegrave he may stand; under it there is nothing yet.
                if (up > -1f && PlacePlanner.Sinks(a.Site.Id)) continue;
                _move = new Move { At = me, Yaw = a.Site.Yaw, Wait = a, Put = true };
                if (Game.Hud != null) Game.Hud.FadeTo(1f, 0f);
                return;
            }
        }

        private void TickMove(PlayerController p)
        {
            Move m = _move;
            if (m == null) return;
            m.Since += Time.unscaledDeltaTime;
            if (p.InVehicle && !m.Put) { EndMove(true); return; }
            if (!m.Put)
            {
                if (m.Since < 0.26f) return;
                m.Put = true;
                m.Since = 0f;
                if (m.Heal || p.IsDead) p.Respawn(m.At, m.Yaw);
            }
            if (m.Wait != null && m.Since < 12f)
            {
                p.Teleport(m.At, m.Yaw);
                if (!m.Wait.Ready) return;
                m.At = m.Beat >= 0 ? BeatSpot(m.Wait, m.Beat) : LampSpot(m.Wait);
                m.Wait = null;
                m.Since = 0f;
            }
            p.Teleport(m.At, m.Yaw);
            if (m.Since < 0.12f) return;
            if (!Floor(m.At))
            {
                if (m.Since < 5f) return;
                Place a = _here ?? Nearest(m.At);
                if (a != null) p.Teleport(Outdoors(a.Site, 60f), a.Site.Yaw);
            }
            if (m.Damage > 0f && p.Health != null && p.Health.Health > 1f)
                p.Health.TakeDamage(DamageInfo.Make(Mathf.Min(m.Damage, p.Health.Health - 1f), m.At, Vector3.down, null, DamageType.Fall));
            EndMove(false);
        }

        private Place Nearest(Vector3 at)
        {
            Place best = null;
            float d = float.MaxValue;
            for (int i = 0; i < _places.Length; i++)
            {
                if (_places[i] == null) continue;
                float o = PlacePlanner.Outside(_places[i].Site, at);
                if (o < d) { d = o; best = _places[i]; }
            }
            return best;
        }

        private void EndMove(bool now)
        {
            if (_move == null) return;
            _move = null;
            _hasSafe = false;
            _lastY = Game.Player != null ? Game.Player.transform.position.y : 0f;
            if (Game.Hud != null) Game.Hud.FadeTo(0f, now ? 0f : 0.5f);
        }

        // ================================================================== the camera

        /// <summary>The camera turns from where it is and looks at something for a moment. Moving ends it.</summary>
        private void Look(Vector3 target, float seconds)
        {
            PlayerCamera cam = Game.Cam;
            if (cam == null || cam.InCinematic || _fight != PlaceFight.None) return;
            _lookEye = cam.transform.position;
            _lookFrom = _lookEye + cam.transform.forward * Mathf.Max(4f, Vector3.Distance(_lookEye, target));
            _lookTo = target;
            _look = 0f;
            _lookFor = seconds;
        }

        private void TickLook(float dt)
        {
            if (_lookFor <= 0f) return;
            _look += dt;
            bool skip = _look > 0.5f && GInput.Move.sqrMagnitude > 0.16f;
            if (Game.Cam == null || !Game.IsPlaying || skip || _look >= _lookFor || (Game.Player != null && !Game.Player.IsGroundedPublic))
            {
                EndLook();
                return;
            }
            float k = Mathf.Clamp01(_look / 0.8f);
            k = k * k * (3f - 2f * k);
            Game.Cam.SetCinematic(_lookEye, Vector3.Lerp(_lookFrom, _lookTo, k), Mathf.Lerp(58f, 48f, k));
        }

        private void EndLook()
        {
            if (_lookFor <= 0f) return;
            _lookFor = 0f;
            if (Game.Cam != null) Game.Cam.ClearCinematic();
        }
    }
}
