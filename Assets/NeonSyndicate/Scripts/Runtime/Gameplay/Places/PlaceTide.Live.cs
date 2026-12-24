using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>The Tidegrave while he is there: strikes, the pull slabs, the wheel of the tide stones, the lift stone, the sand that gives him back.</summary>
    public sealed partial class PlaceTideRig
    {
        private const float LiftSpeed = 4f, LiftWait = 0.7f;

        private TideWheel _wheel;
        private float _liftTop, _liftClock, _pitClock, _look, _zoneLook, _clock, _moment, _bump;
        private bool _liftArmed = true, _liftDown;

        // ------------------------------------------------------------------ strikes

        /// <summary>A strike in the world. True when a knot, the cracked wall, a tide stone or the still stone was reached.</summary>
        internal bool Strike(WarFamily family, Vector3 at, float reach)
        {
            if (_far || !_built) return false;
            Vector3 local = transform.InverseTransformPoint(at);
            // Knots: the nearest one that is still waiting.
            int knot = -1;
            float best = float.MaxValue;
            for (int i = 0; i < _slab.Length; i++)
            {
                if (_slabPulled[i]) continue;
                Vector3 k = PlaceTidePlan.Knot(i);
                float d = (local - k).sqrMagnitude;
                if (d < best && PlaceTideRules.Reaches(local, reach, k, PlaceTideRules.KnotReach)) { best = d; knot = i; }
            }
            // The fourth knot stands three metres from the cracked wall that holds its slab: a strike on the wall is for the wall.
            if (knot >= 0 && _wallStands && !PlaceTideRules.SlabFree(knot, true) && PlaceTideRules.NearerToBox(local, PlaceTidePlan.WallBox(), Mathf.Sqrt(best))) knot = -1;
            if (knot >= 0)
            {
                if (!PlaceTideRules.Pulls(family)) return true;
                if (PlaceTideRules.SlabFree(knot, _wallStands)) Pull(knot);
                else
                {
                    // The fourth slab strains against the cracked wall: the cracks flare and tell him what is in the way.
                    _bump = 1f;
                    ObjectSounds.Refuse(ObjKind.CrackedWall, WarFamily.Void, _wall.transform.position);
                }
                return true;
            }
            TideSolid wall = PlaceTidePlan.WallBox();
            if (_wallStands && PlaceTideRules.Reaches(local, reach, wall.At, PlaceTideRules.WallReach))
            {
                if (PlaceTideRules.Pulls(family)) Burst(true);
                else _bump = 0.5f;
                return true;
            }
            if (PlaceTideRules.Reaches(local, reach, PlaceTidePlan.StillAt, PlaceTideRules.StillReach))
            {
                Still();
                return true;
            }
            for (int i = 0; i < PlaceTideRules.Stones; i++)
            {
                Vector3 stone = PlaceTidePlan.Stone(i) + new Vector3(0f, 1.6f, 0f);
                if (!PlaceTideRules.Reaches(local, reach, stone, PlaceTideRules.StoneReach)) continue;
                TideAnswer answer = PlaceTideRules.Strike(ref _wheel, i, family);
                if (answer == TideAnswer.Nothing) return true;
                Vector3 world = transform.TransformPoint(stone + new Vector3(0f, 1.6f, 0f));
                BattleFx.Impact(world, Vector3.up, PlaceTideRules.StoneFamily(i), 1.2f);
                PlaceSounds.Beat(PlaceId.Tide, 6, world);
                ShowTides();
                if (answer == TideAnswer.Solved)
                {
                    SetDoor(1, true);
                    PlaceTide.RaiseWheel();
                }
                return true;
            }
            return false;
        }

        /// <summary>The wheel goes dark, unless it is solved.</summary>
        internal void Still()
        {
            if (_wheel.Solved || _wheel.Count == 0) return;
            PlaceTideRules.Still(ref _wheel);
            PlaceSounds.Beat(PlaceId.Tide, 7, transform.TransformPoint(PlaceTidePlan.StillAt));
            ShowTides();
        }

        /// <summary>Gives every tide stone its lit or its dark crystal and lets the sand over the well run as the wheel stands.</summary>
        private void ShowTides()
        {
            if (_tides != null)
            {
                Material[] mats = _tides.sharedMaterials;
                for (int i = 0; i < PlaceTideRules.Stones; i++)
                {
                    int slot = _tideSlot[i];
                    if (slot < 0 || slot >= mats.Length) continue;
                    mats[slot] = (_wheel.Lit & (1 << i)) != 0 ? _tideLit[i] : _tideDim[i];
                }
                _tides.sharedMaterials = mats;
            }
            ShowSand();
        }

        // ------------------------------------------------------------------ the pull slabs

        private void Pull(int slab)
        {
            if (_slabPulled[slab]) return;
            _slabPulled[slab] = true;
            _liveDirty = true;
            Vector3 world = transform.TransformPoint(PlaceTidePlan.Knot(slab));
            BattleFx.Impact(world, Vector3.up, WarFamily.Void, 1f);
            ObjectSounds.Open(ObjKind.PullSlab, WarFamily.Void, world);
        }

        /// <summary>The cracked wall bursts: its stone and its solid box go.</summary>
        private void Burst(bool loud)
        {
            if (!_wallStands) return;
            _wallStands = false;
            _liveDirty = true;
            if (_wall != null) _wall.SetActive(false);
            if (!loud) return;
            Vector3 world = transform.TransformPoint(PlaceTidePlan.WallBox().At);
            BattleFx.Impact(world, transform.TransformDirection(Vector3.left), WarFamily.Void, 2.4f);
            ObjectSounds.Open(ObjKind.CrackedWall, WarFamily.Void, world);
        }

        /// <summary>Every slab lies in its place and the cracked wall is gone (the gate was opened from outside: a loaded game, the debug jump).</summary>
        private void SlabsHome()
        {
            Burst(false);
            for (int i = 0; i < _slab.Length; i++)
            {
                _slabPulled[i] = true;
                _slabT[i] = 1f;
                if (_slab[i] != null) _slab[i].localPosition = PlaceTidePlan.SlabDock(i);
            }
            _liveDirty = true;
        }

        /// <summary>Every slab waits again, the wall stands, the gate is shut (the debug jump to the way in).</summary>
        private void SlabsAway()
        {
            _wallStands = true;
            if (_wall != null) _wall.SetActive(true);
            for (int i = 0; i < _slab.Length; i++)
            {
                _slabPulled[i] = false;
                _slabT[i] = 0f;
                if (_slab[i] != null) _slab[i].localPosition = PlaceTidePlan.SlabPark(i);
            }
            _doorOpen[0] = false;
            _moving = true;
            _liveDirty = true;
        }

        private void MoveSlabs(float dt, PlayerController player, Vector3 local)
        {
            bool landed = false;
            for (int i = 0; i < _slab.Length; i++)
            {
                if (!_slabPulled[i] || _slabT[i] >= 1f || _slab[i] == null) continue;
                Vector3 before = _slab[i].localPosition;
                _slabT[i] = Mathf.MoveTowards(_slabT[i], 1f, dt / PlaceTideRules.SlabSeconds);
                Vector3 now = PlaceTidePlan.SlabAt(i, _slabT[i]);
                _slab[i].localPosition = now;
                _liveDirty = true;
                // A man who stands on a slab that comes rides with it.
                float half = PlaceTidePlan.SlabSide * 0.5f;
                if (player != null && Mathf.Abs(local.x - before.x) < half && Mathf.Abs(local.z - before.z) < half && local.y > before.y - 0.3f && local.y < before.y + 1f)
                    Carry(player, transform.TransformVector(now - before));
                if (_slabT[i] < 1f) continue;
                landed = true;
                Vector3 world = transform.TransformPoint(now);
                BattleFx.Impact(world, Vector3.up, WarFamily.Void, 1.6f);
                ObjectSounds.Open(ObjKind.PullSlab, WarFamily.Void, world);
            }
            if (!landed || SlabsIn != PlaceTidePlan.AllSlabs || _doorOpen[0]) return;
            _doorOpen[0] = true;
            _moving = true;
            PlaceTide.RaiseWay();
        }

        private static void Carry(PlayerController player, Vector3 by)
        {
            if (player == null || player.InVehicle || player.Controller == null || !player.Controller.enabled) return;
            player.Controller.Move(by);
        }

        // ------------------------------------------------------------------ the lift stone

        /// <summary>
        /// The lift stone rests at the top. With its grille open it comes down for a man who stands in the shrine, and it
        /// carries whoever stands on it for a moment to the other end; then it waits until he has stepped off.
        /// </summary>
        private void MoveLift(float dt, PlayerController player, Vector3 local)
        {
            float head = PlaceTidePlan.LiftHead.y, foot = PlaceTidePlan.LiftFoot.y;
            bool on = player != null && PlaceTidePlan.OnLift(local, _liftTop);
            bool atEnd = Mathf.Approximately(_liftTop, _liftDown ? foot : head);
            if (atEnd)
            {
                if (!on) { _liftArmed = true; _liftClock = 0f; }
                else if (_liftArmed)
                {
                    _liftClock += dt;
                    if (_liftClock >= LiftWait && (_liftDown || _doorOpen[4])) { _liftDown = !_liftDown; _liftArmed = false; _liftClock = 0f; }
                }
                // Nobody on it: it goes to where he is, down when he stands in the shrine with the grille open, up when he is outside.
                if (!on && _doorOpen[4])
                {
                    bool inShrine = local.y < foot + 6f && local.z > 136f && local.x < 5.2f;
                    bool outside = local.y > -1f;
                    if (inShrine && !_liftDown) _liftDown = true;
                    else if (outside && _liftDown) _liftDown = false;
                }
                return;
            }
            float before = _liftTop;
            _liftTop = Mathf.MoveTowards(_liftTop, _liftDown ? foot : head, LiftSpeed * dt);
            // Never down onto a man who stands under it.
            if (_liftTop < before && player != null && Mathf.Abs(local.x - PlaceTidePlan.LiftHead.x) < 2f && Mathf.Abs(local.z - PlaceTidePlan.LiftHead.z) < 2f && local.y < _liftTop - 0.5f && local.y > foot - 1f)
            {
                _liftTop = before;
                _liftDown = false;
            }
            if (_lift != null) _lift.localPosition = new Vector3(PlaceTidePlan.LiftHead.x, _liftTop, PlaceTidePlan.LiftHead.z);
            if (on && _liftTop > before) Carry(player, new Vector3(0f, _liftTop - before, 0f));
            _zoneLook = 0f;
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
            PlayerController player = Game.Player;
            if (player != null && player.InVehicle) player = null;
            Vector3 local = transform.InverseTransformPoint(Game.PlayerPosition);
            MoveSlabs(dt, player, local);
            MoveLift(dt, player, local);
            if (PlaceTideRules.Tick(ref _wheel, dt))
            {
                PlaceSounds.Beat(PlaceId.Tide, 7, transform.TransformPoint(PlaceTidePlan.WellAt));
                ShowTides();
            }
            // The sand gives him back: whoever falls into the pit stands on the jetty again a moment later.
            if (player != null && PlaceTidePlan.Fallen(local))
            {
                _pitClock += dt;
                if (_pitClock >= PlaceTideRules.PitSeconds)
                {
                    _pitClock = 0f;
                    Vector3 jetty = transform.TransformPoint(PlaceTidePlan.JettySpot);
                    BattleFx.Impact(player.transform.position, Vector3.up, WarFamily.Void, 1.4f);
                    player.Teleport(jetty, _yaw);
                    BattleFx.Impact(jetty, Vector3.up, WarFamily.Void, 1f);
                }
            }
            else _pitClock = 0f;
            _zoneLook -= dt;
            if (_zoneLook <= 0f)
            {
                _zoneLook = 0.25f;
                Zones(false);
            }
            if (_bump > 0f) { _bump = Mathf.Max(0f, _bump - dt * 1.6f); _liveDirty = true; }
            if (_moment > 0f) _moment = Mathf.Max(0f, _moment - dt);
            LiveLight(dt);
        }

        // ------------------------------------------------------------------ the moment and the debug jump

        /// <summary>The moment the Artifact rises: all four tide stones flare, the lights swell, the stones in the air stand still.</summary>
        internal void Moment()
        {
            if (_far || !_built) return;
            _moment = 3f;
            _wheel = PlaceTideRules.SolvedWheel();
            ShowTides();
            Vector3 world = transform.TransformPoint(PlaceTidePlan.ShrineSpot);
            BattleFx.Impact(world, Vector3.up, WarFamily.Void, 2.6f);
            HoldStones();
        }

        /// <summary>Jumps to a stage: 0 far view, 1 way in, 2 puzzle, 3 breach room, 4 guardian, 5 pedestal. The doors before it stand open.</summary>
        internal void Stage(int stage)
        {
            stage = Mathf.Clamp(stage, 0, 5);
            Vector3 at;
            switch (stage)
            {
                case 0: at = new Vector3(-120f, 3f, -380f); break;
                case 1: at = PlaceTidePlan.JettySpot; break;
                case 2: at = new Vector3(0f, PlaceTidePlan.WheelFloor, PlaceTidePlan.WheelZ - PlaceTidePlan.WheelRadius + 1.5f); break;
                case 3: at = PlaceTidePlan.BreachCentre + new Vector3(0f, 0f, -PlaceTidePlan.BreachRadius + 2f); break;
                case 4: at = PlaceTidePlan.GuardianCentre + new Vector3(0f, 0f, -PlaceTidePlan.GuardianRadius + 2.5f); break;
                default: at = PlaceTidePlan.LiftCall + new Vector3(-3.6f, 0f, -2f); break;
            }
            if (stage <= 1) SlabsAway();
            for (int i = 1; i < Doors; i++) if (stage < i + 2) SetDoorNow(i, false);
            if (stage <= 2)
            {
                _wheel = new TideWheel();
                ShowTides();
            }
            for (int i = 0; i < Doors - 1; i++) if (stage >= i + 2) SetDoorNow(i, true);
            PlayerController player = Game.Player;
            if (player == null) { Log.Warn("Tidegrave: no player to move."); return; }
            player.Teleport(transform.TransformPoint(at + new Vector3(0f, 0.1f, 0f)), _yaw);
            _zoneLook = 0f;
            Log.Info("Tidegrave stage " + stage + " at " + at + ".");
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
