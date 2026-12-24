using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// What moves in the Veilwell: the two worlds and what is solid in each, the gentle setting down, the mirror stairs
    /// that grow, the strikes on mirrors, sockets and the still stone, the hub that rides down the well, what is shown,
    /// the moment the Artifact rises and the debug jump.
    /// </summary>
    public sealed partial class PlaceWellRig
    {
        private float _clock, _look, _zoneLook, _moment, _hubClock, _wrong, _settle;
        private bool _hubDown, _hubArmed = true;

        // ------------------------------------------------------------------ the two worlds

        private void OnShifted(bool toInner)
        {
            if (_far || !_built) return;
            _inner = toInner;
            ApplyWorld();
            // The check waits a moment so the solid boxes of the new world are in place before he is judged.
            _settle = 0.05f;
        }

        /// <summary>The mirror stairs that are solid now (grown to the end), one bit for each.</summary>
        private int SolidStairs()
        {
            int bits = 0;
            for (int i = 0; i < Stairs; i++) if (_growT[i] >= 1f) bits |= 1 << i;
            return bits;
        }

        /// <summary>Makes solid what is real in the world he is in: the tower and its grown stairs in the Veil, the disc and the hub outside it.</summary>
        private void ApplyWorld()
        {
            if (_solidVeil != null && _solidVeil.activeSelf != _inner) _solidVeil.SetActive(_inner);
            if (_solidReal != null && _solidReal.activeSelf == _inner) _solidReal.SetActive(!_inner);
            if (_hubSolid != null && _hubSolid.activeSelf == _inner) _hubSolid.SetActive(!_inner);
            for (int i = 0; i < Stairs; i++)
            {
                bool on = _inner && _growT[i] >= 1f;
                if (_stairSolid[i] != null && _stairSolid[i].activeSelf != on) _stairSolid[i].SetActive(on);
            }
        }

        /// <summary>Whoever stands on a floor that stopped being real, or in stone that became real, is set down at the foot of the tower.</summary>
        private void SetDownIfNeeded(PlayerController player, Vector3 local)
        {
            if (player == null || !PlaceWellPlan.MustSetDown(local, State)) return;
            Vector3 foot = transform.TransformPoint(PlaceWellPlan.FootSpot + new Vector3(0f, 0.1f, 0f));
            BattleFx.Impact(player.transform.position, Vector3.up, WarFamily.Glass, 1.2f);
            player.Teleport(foot, _yaw);
            BattleFx.Impact(foot, Vector3.up, WarFamily.Glass, 1f);
            PlaceSounds.Beat(PlaceId.Well, PlaceSounds.WheelWrong, foot);
            _zoneLook = 0f;
            PlaceWell.RaiseSetDown();
        }

        // ------------------------------------------------------------------ mirror stairs

        private void Grow(int stair)
        {
            if ((_grown & (1 << stair)) != 0) return;
            _grown |= 1 << stair;
            _zoneLook = 0f;
            Vector3 world = transform.TransformPoint(PlaceWellPlan.Mirror(stair));
            BattleFx.Impact(world, transform.TransformDirection(Vector3.up), WarFamily.Glass, 1.4f);
            PlaceSounds.Beat(PlaceId.Well, PlaceSounds.WheelRight, world);
            PlaceWell.RaiseStair(stair);
        }

        private void GrowNow(int stair)
        {
            _grown |= 1 << stair;
            _growT[stair] = 1f;
            if (_stair[stair] != null) _stair[stair].localScale = Vector3.one;
            ApplyWorld();
            _zoneLook = 0f;
        }

        private void MoveStairs(float dt)
        {
            for (int i = 0; i < Stairs; i++)
            {
                if ((_grown & (1 << i)) == 0 || _growT[i] >= 1f) continue;
                _growT[i] = Mathf.MoveTowards(_growT[i], 1f, dt / PlaceWellRules.GrowSeconds);
                float t = _growT[i] * _growT[i] * (3f - 2f * _growT[i]);
                if (_stair[i] != null) _stair[i].localScale = new Vector3(1f, Mathf.Max(0.01f, t), 1f);
                if (_growT[i] >= 1f) ApplyWorld();
            }
        }

        // ------------------------------------------------------------------ strikes

        /// <summary>A strike in the world. True when a mirror, a socket or the still stone was reached.</summary>
        internal bool Strike(WarFamily family, Vector3 at, float reach)
        {
            if (_far || !_built) return false;
            Vector3 local = transform.InverseTransformPoint(at);
            // Mirrors are only there in the Veil, with the tower.
            for (int i = 0; i < Stairs && _inner; i++)
            {
                if (!PlaceWellRules.Reaches(local, reach, PlaceWellPlan.Mirror(i), PlaceWellRules.MirrorReach)) continue;
                if ((_grown & (1 << i)) != 0) return true;
                if (PlaceWellRules.Grows(family)) Grow(i);
                else Wrong(PlaceWellPlan.Mirror(i));
                return true;
            }
            if (PlaceWellRules.Reaches(local, reach, PlaceWellPlan.StillAt, PlaceWellRules.StillReach))
            {
                Still();
                return true;
            }
            for (int i = 0; i < Sockets; i++)
            {
                Vector3 crystal = PlaceWellPlan.Socket(i) + new Vector3(0f, 1.6f, 0f);
                if (!PlaceWellRules.Reaches(local, reach, crystal, PlaceWellRules.SocketReach)) continue;
                WellAnswer answer = PlaceWellRules.Strike(ref _lit, i, family, _inner);
                if (answer == WellAnswer.Nothing) return true;
                if (answer == WellAnswer.Wrong) { Wrong(crystal); return true; }
                Vector3 world = transform.TransformPoint(crystal);
                BattleFx.Impact(world, Vector3.up, PlaceWellRules.SocketFamily(i), 1.2f);
                PlaceSounds.Beat(PlaceId.Well, answer == WellAnswer.Solved ? PlaceSounds.WheelSolved : PlaceSounds.WheelRight, world);
                ShowKeys();
                if (answer == WellAnswer.Solved)
                {
                    SetDoor(1, true);
                    PlaceWell.RaiseWheel();
                }
                return true;
            }
            return false;
        }

        private void Wrong(Vector3 local)
        {
            _wrong = 1f;
            _liveDirty = true;
            PlaceSounds.Beat(PlaceId.Well, PlaceSounds.WheelWrong, transform.TransformPoint(local));
        }

        /// <summary>The wheel goes dark, unless it is solved.</summary>
        internal void Still()
        {
            if (!PlaceWellRules.Still(ref _lit)) return;
            PlaceSounds.Beat(PlaceId.Well, PlaceSounds.WheelWrong, transform.TransformPoint(PlaceWellPlan.StillAt));
            ShowKeys();
        }

        /// <summary>Gives every socket crystal its burning or its sleeping look and lays the spokes of light anew.</summary>
        private void ShowKeys()
        {
            for (int i = 0; i < Sockets; i++)
            {
                if (_keyLook[i] == null || _keySlot[i] < 0) continue;
                Material[] mats = _keyLook[i].sharedMaterials;
                if (_keySlot[i] >= mats.Length) continue;
                mats[_keySlot[i]] = (_lit & (1 << i)) != 0 ? _family[i] : _keyDim[i];
                _keyLook[i].sharedMaterials = mats;
            }
            _liveDirty = true;
        }

        // ------------------------------------------------------------------ the hub

        /// <summary>
        /// The hub rests in the wheel. Once the wheel is solved it carries whoever stands on it for a moment down the
        /// well to the court, and up again; with nobody on it, it goes to where he is. It is only there outside the Veil.
        /// </summary>
        private void MoveHub(float dt, PlayerController player, Vector3 local)
        {
            if (_inner || _lit != PlaceWellRules.AllLit) return;
            float head = PlaceWellPlan.LiftHead.y, foot = PlaceWellPlan.LiftFoot.y;
            bool on = player != null && PlaceWellPlan.OnHub(local, _hubTop);
            bool atEnd = Mathf.Approximately(_hubTop, _hubDown ? foot : head);
            if (atEnd)
            {
                if (!on) { _hubArmed = true; _hubClock = 0f; }
                else if (_hubArmed)
                {
                    _hubClock += dt;
                    if (_hubClock >= PlaceWellRules.HubWait) { _hubDown = !_hubDown; _hubArmed = false; _hubClock = 0f; }
                }
                if (!on && player != null)
                {
                    bool below = local.y < 6f && PlaceWellPlan.FromAxis(local) > PlaceWellPlan.ShaftRadius + 0.8f && PlaceWellPlan.FromAxis(local) < PlaceWellPlan.RingRadius;
                    if (below && !_hubDown) _hubDown = true;
                    else if (local.y > 20f && _hubDown) _hubDown = false;
                }
                return;
            }
            float before = _hubTop;
            _hubTop = Mathf.MoveTowards(_hubTop, _hubDown ? foot : head, PlaceWellRules.HubSpeed * dt);
            // Never down onto a man who stands under it.
            if (_hubTop < before && player != null && PlaceWellPlan.FromAxis(local) < PlaceWellPlan.ShaftRadius + 0.4f && local.y < _hubTop - 0.5f)
            {
                _hubTop = before;
                _hubDown = false;
            }
            if (_hub != null) _hub.localPosition = new Vector3(PlaceWellPlan.LiftHead.x, _hubTop, PlaceWellPlan.LiftHead.z);
            if (on && _hubTop > before && player.Controller != null && player.Controller.enabled) player.Controller.Move(new Vector3(0f, _hubTop - before, 0f));
        }

        // ------------------------------------------------------------------ every frame

        private void Update()
        {
            if (_far || !_built) return;
            float dt = Time.deltaTime;
            _look -= dt;
            if (_look <= 0f)
            {
                _look = 0.5f;
                bool near = (Game.PlayerPosition - transform.position).sqrMagnitude < NearRange * NearRange;
                if (near != _near)
                {
                    _near = near;
                    LightsOn(near);
                }
            }
            if (_moving) MoveDoors(dt);
            if (!_near) return;
            _clock += dt;
            InnerWorld veil = Game.Inner;
            bool inner = veil != null && veil.IsInner, shown = veil != null && veil.Blend > 0.5f;
            if (inner != _inner) OnShifted(inner);
            if (shown != _shown) { _shown = shown; _zoneLook = 0f; _liveDirty = true; }
            PlayerController player = Game.Player;
            if (player != null && player.InVehicle) player = null;
            Vector3 local = transform.InverseTransformPoint(Game.PlayerPosition);
            if (_settle > 0f)
            {
                _settle -= dt;
                if (_settle <= 0f) SetDownIfNeeded(player, local);
            }
            MoveStairs(dt);
            MoveHub(dt, player, local);
            // The Veil does not drain him while he is busy with the tower: the place is a riddle, not a race.
            bool hold = veil != null && inner && PlaceWellPlan.InRing(local);
            if (veil != null && hold != _pausedDrain)
            {
                _pausedDrain = hold;
                veil.DrainPaused = hold;
            }
            bool hum = !_done && PlaceWellRules.ShouldShift(local, _inner, _lit);
            if (hum != Humming) { Humming = hum; _liveDirty = true; }
            _zoneLook -= dt;
            if (_zoneLook <= 0f)
            {
                _zoneLook = 0.25f;
                Zones(false);
            }
            if (_wrong > 0f) { _wrong = Mathf.Max(0f, _wrong - dt * 1.6f); _liveDirty = true; }
            if (_moment > 0f) _moment = Mathf.Max(0f, _moment - dt);
            LiveLight(dt);
        }

        // ------------------------------------------------------------------ what is shown

        private static void Show(List<Renderer> zone, bool on)
        {
            for (int i = 0; i < zone.Count; i++) if (zone[i] != null && zone[i].enabled != on) zone[i].enabled = on;
        }

        private static void Show(Renderer r, bool on) { if (r != null && r.enabled != on) r.enabled = on; }

        /// <summary>
        /// Shows only what he can see: outside the Veil the disc and the shadow, in it the tower; the top of the wheel
        /// only from up there; in the halls only the halls; inside the tower not the ring. That keeps the draw calls few.
        /// </summary>
        private void Zones(bool force)
        {
            Vector3 local = transform.InverseTransformPoint(Game.PlayerPosition);
            bool halls = PlaceWellPlan.InHalls(local), shrine = halls && local.z > 109f;
            bool tower = _shown && PlaceWellPlan.InTower(local);
            bool deep = tower && (local.y > 5.5f || local.z > PlaceWellPlan.TowerCentre.z - 3f);
            bool high = local.y > 20f && !halls;
            bool nearDoor = PlaceWellPlan.FromAxis(local) < PlaceWellPlan.TowerOuter + 7f;
            // Through the open hall door he looks into the breach hall from outside.
            bool peek = !halls && local.z > 30f && local.y < 8f && _doorAt[1] > 0f;
            int key = (halls ? 1 : 0) | (shrine ? 2 : 0) | (tower ? 4 : 0) | (deep ? 8 : 0) | (high ? 16 : 0) | (nearDoor ? 32 : 0) | (peek ? 64 : 0) | (_shown ? 128 : 0) | (_grown << 8);
            if (!force && key == _zoneKey) return;
            _zoneKey = key;
            Show(_zGround, !halls || shrine);
            Show(_zRing, !halls && !deep);
            Show(_zHalls, halls);
            if (peek && _zHalls.Count > 0) Show(_zHalls[0], true);
            Show(_zReal, !_shown && !halls);
            Show(_zVeil, _shown && !halls);
            Show(_zWheel, high);
            Show(_keysReal, high && !_shown);
            Show(_keysVeil, high && _shown);
            for (int i = 0; i < Stairs; i++) Show(_stairLook[i], _shown && !halls && (tower || nearDoor) && (_grown & (1 << i)) != 0);
            Show(_doorLook[1], !halls || local.z < 76f);
            Show(_doorLook[2], halls);
            Show(_doorLook[3], halls && local.z > 76f);
            Show(_doorLook[4], shrine || (!halls && local.z > 90f));
            ZoneLight(halls, high);
        }

        // ------------------------------------------------------------------ the moment and the debug jump

        /// <summary>The moment the Artifact rises: all four sockets flare, the lights swell, the motes stand still.</summary>
        internal void Moment()
        {
            if (_far || !_built) return;
            _moment = 3f;
            _lit = PlaceWellRules.AllLit;
            ShowKeys();
            Vector3 world = transform.TransformPoint(PlaceWellPlan.ShrineSpot);
            BattleFx.Impact(world, Vector3.up, WarFamily.Glass, 2.6f);
            PlaceSounds.Beat(PlaceId.Well, PlaceSounds.ArtifactRises, world);
            HoldMotes();
        }

        /// <summary>Jumps to a stage: 0 far view, 1 way in, 2 puzzle, 3 breach room, 4 guardian, 5 pedestal. The doors before it stand open.</summary>
        internal void Stage(int stage)
        {
            stage = Mathf.Clamp(stage, 0, 5);
            Vector3 at;
            switch (stage)
            {
                case 0: at = new Vector3(-130f, 0f, -360f); break;
                case 1: at = PlaceWellPlan.GateOutside; break;
                case 2: at = PlaceWellPlan.Round(292.5f, 5.1f, PlaceWellPlan.WheelFloor); break;
                case 3: at = PlaceWellPlan.BreachCentre + new Vector3(0f, 0f, -PlaceWellPlan.BreachRadius + 2f); break;
                case 4: at = PlaceWellPlan.GuardianCentre + new Vector3(0f, 0f, -PlaceWellPlan.GuardianRadius + 2.5f); break;
                default: at = new Vector3(-2.6f, 0f, 112f); break;
            }
            for (int i = 1; i < Doors; i++) if (stage < i + 2) SetDoorNow(i, false);
            if (stage <= 2)
            {
                _lit = 0;
                _hubDown = false;
                _hubTop = PlaceWellPlan.LiftHead.y;
                if (_hub != null) _hub.localPosition = PlaceWellPlan.LiftHead;
                ShowKeys();
            }
            if (stage == 2) for (int i = 0; i < Stairs; i++) GrowNow(i);
            for (int i = 1; i < Doors - 1; i++) if (stage >= i + 2) SetDoorNow(i, true);
            // The way in begins outside the Veil; the puzzle is reached through it, so the jump leaves him in the world he is in.
            if (stage <= 1 && Game.Inner != null && Game.Inner.IsInner) Game.Inner.Shift(false, true);
            PlayerController player = Game.Player;
            if (player == null) { Log.Warn("Veilwell: no player to move."); return; }
            player.Teleport(transform.TransformPoint(at + new Vector3(0f, 0.1f, 0f)), _yaw);
            _zoneLook = 0f;
            Log.Info("Veilwell stage " + stage + " at " + at + ".");
        }

        private void SetDoorNow(int door, bool open)
        {
            if (open) SetDoor(door, true);
            else _doorOpen[door] = false;
            _doorAt[door] = open ? 1f : 0f;
            MoveDoors(0f);
        }
    }
}
