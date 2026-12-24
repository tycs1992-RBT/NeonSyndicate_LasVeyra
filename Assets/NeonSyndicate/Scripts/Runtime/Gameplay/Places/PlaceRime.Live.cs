using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>The living side of Rimehollow: strikes on the bowls, the ice and the wind, the clock of the fire, every frame, the moment and the debug jump.</summary>
    public sealed partial class PlaceRimeRig
    {
        private readonly List<int> _litTris = new List<int>(), _coldTris = new List<int>();
        private readonly int[] _bowlSlot = { -1, -1, -1, -1, -1 };
        private RimeLine _line;
        private float _look, _zoneLook, _clock, _moment, _hint;
        private int _hintBowl = -1;
        private bool _entered;

        // ------------------------------------------------------------------ strikes

        /// <summary>A strike in the frame of the world. True when it touched a bowl, an ice door, the mouth of the wind or the cold stone.</summary>
        internal bool Strike(WarFamily family, Vector3 at, float reach)
        {
            if (_far || !_built) return false;
            Vector3 local = transform.InverseTransformPoint(at);
            if (!PlaceRimePlan.InGallery(local) && (local - PlaceRimePlan.SourceAt).sqrMagnitude > 400f) return false;
            // The nearest thing wins: a bowl and an ice door can stand two metres apart.
            int bowl = -1, door = -1;
            float best = float.MaxValue;
            for (int i = 0; i < PlaceRimePlan.Bowls; i++)
            {
                Vector3 b = PlaceRimePlan.BowlFire(i);
                float d = (local - b).magnitude - PlaceRimeRules.BowlReach;
                if (d < best && PlaceRimeRules.Reaches(local, reach, b, PlaceRimeRules.BowlReach)) { best = d; bowl = i; }
            }
            for (int i = 0; i < PlaceRimePlan.IceDoors; i++)
            {
                if (PlaceRimeRules.DoorGone(_line, i)) continue;
                Vector3 m = PlaceRimePlan.IceBox(i).At;
                float d = (local - m).magnitude - PlaceRimeRules.DoorReach;
                if (d < best && PlaceRimeRules.Reaches(local, reach, m, PlaceRimeRules.DoorReach)) { best = d; door = i; bowl = -1; }
            }
            if (PlaceRimeRules.Stills(family) && NearWind(local, reach))
            {
                Answer(PlaceRimeRules.StrikeWind(ref _line, family), PlaceRimePlan.WindAt, family);
                return true;
            }
            if (door >= 0)
            {
                Answer(PlaceRimeRules.StrikeDoor(ref _line, door, family), PlaceRimePlan.IceBox(door).At, family);
                return true;
            }
            if (bowl >= 0)
            {
                RimeAnswer answer = PlaceRimeRules.StrikeBowl(ref _line, bowl, family, PlaceRimePlan.DoorsBefore(bowl), PlaceRimePlan.WindBowl, PlaceRimePlan.Bowls);
                Answer(answer, PlaceRimePlan.BowlFire(bowl), family);
                return true;
            }
            if (PlaceRimeRules.Reaches(local, reach, PlaceRimePlan.StillAt, PlaceRimeRules.StillReach))
            {
                Still();
                return true;
            }
            return NearWind(local, reach);
        }

        private static bool NearWind(Vector3 local, float reach)
        {
            // The wind can be struck anywhere along its way across the gallery.
            Vector3 a = PlaceRimePlan.WindAt, b = PlaceRimePlan.WindTo, ab = b - a;
            float t = Mathf.Clamp01(Vector3.Dot(local - a, ab) / Mathf.Max(0.01f, ab.sqrMagnitude));
            return PlaceRimeRules.Reaches(local, reach, a + ab * t, PlaceRimeRules.WindReach);
        }

        /// <summary>Shows and sounds what a strike did. A refusal points at what is in the way: the next bowl, the ice, the wind.</summary>
        private void Answer(RimeAnswer answer, Vector3 localAt, WarFamily family)
        {
            Vector3 world = transform.TransformPoint(localAt);
            switch (answer)
            {
                case RimeAnswer.Nothing:
                    return;
                case RimeAnswer.Lit:
                case RimeAnswer.Held:
                    BattleFx.Impact(world, Vector3.up, WarFamily.Ember, answer == RimeAnswer.Lit ? 1.3f : 0.7f);
                    PlaceSounds.Beat(PlaceId.Rime, 6, world);
                    break;
                case RimeAnswer.Solved:
                    BattleFx.Impact(world, Vector3.up, WarFamily.Ember, 2.2f);
                    PlaceSounds.Beat(PlaceId.Rime, 2, world);
                    SetDoor(1, true);
                    PlaceRime.RaiseWheel();
                    break;
                case RimeAnswer.Melted:
                    BattleFx.Impact(world, transform.TransformDirection(Vector3.back), WarFamily.Glass, 1.8f);
                    PlaceSounds.Beat(PlaceId.Rime, 1, world);
                    _moving = true;
                    break;
                case RimeAnswer.Stilled:
                    BattleFx.Impact(world, transform.TransformDirection(Vector3.right), WarFamily.Storm, 1.4f);
                    PlaceSounds.Beat(PlaceId.Rime, 6, world);
                    break;
                default:
                    // Skipped, barred or blown: the bowl that is next flares for a moment.
                    _hint = 1f;
                    _hintBowl = PlaceRimeRules.Wanted(_line);
                    PlaceSounds.Beat(PlaceId.Rime, 7, world);
                    break;
            }
            ShowLine();
        }

        /// <summary>The cold stone: the line goes dark, the wind blows again.</summary>
        internal void Still()
        {
            if (_far || !_built || _line.Solved || (_line.Lit == 0 && _line.WindStill <= 0f)) return;
            PlaceRimeRules.Still(ref _line);
            PlaceSounds.Beat(PlaceId.Rime, 7, transform.TransformPoint(PlaceRimePlan.StillAt));
            ShowLine();
        }

        /// <summary>Shows the line as it stands: which bowls burn, whether the mouth of the wind glows.</summary>
        private void ShowLine()
        {
            if (_fires != null && _fireTris != null)
            {
                _litTris.Clear();
                _coldTris.Clear();
                for (int i = 0; i < PlaceRimePlan.Bowls; i++)
                {
                    if (_bowlTris[i] == null) continue;
                    (i < _line.Lit ? _litTris : _coldTris).AddRange(_bowlTris[i]);
                }
                _fires.subMeshCount = 3;
                _fires.SetTriangles(_fireTris, 0, false);
                _fires.SetTriangles(_litTris, 1, false);
                _fires.SetTriangles(_coldTris, 2, false);
            }
            else if (_firesPlain != null)
            {
                Material[] mats = _firesPlain.sharedMaterials;
                for (int i = 0; i < PlaceRimePlan.Bowls; i++)
                    if (_bowlSlot[i] >= 0 && _bowlSlot[i] < mats.Length) mats[_bowlSlot[i]] = i < _line.Lit ? _fire : _cold;
                _firesPlain.sharedMaterials = mats;
            }
            if (_gallery != null && _windSlot >= 0)
            {
                Material[] mats = _gallery.sharedMaterials;
                if (_windSlot < mats.Length)
                {
                    mats[_windSlot] = PlaceRimeRules.WindBlows(_line) ? _voidGlow : _void;
                    _gallery.sharedMaterials = mats;
                }
            }
            _moving = true;
            _liveDirty = true;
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
            RimeTick tick = PlaceRimeRules.Tick(ref _line, dt, PlaceRimePlan.WindBowl);
            if (tick != RimeTick.Nothing)
            {
                Vector3 world = transform.TransformPoint(tick == RimeTick.Dark ? PlaceRimePlan.SourceAt : PlaceRimePlan.WindAt);
                if (tick != RimeTick.Dark) BattleFx.Impact(world, transform.TransformDirection(Vector3.right), WarFamily.Void, 1.2f);
                if (tick != RimeTick.WindBack) PlaceSounds.Beat(PlaceId.Rime, 7, world);
                ShowLine();
            }
            _zoneLook -= dt;
            if (_zoneLook <= 0f)
            {
                _zoneLook = 0.25f;
                Zones(false);
                if (!_entered && PlaceRimePlan.InGallery(transform.InverseTransformPoint(Game.PlayerPosition)))
                {
                    _entered = true;
                    PlaceRime.RaiseWay();
                }
            }
            if (_hint > 0f) { _hint = Mathf.Max(0f, _hint - dt * 1.4f); _liveDirty = true; }
            if (_moment > 0f) _moment = Mathf.Max(0f, _moment - dt);
            LiveLight(dt);
        }

        /// <summary>True when a point of the world lies on the frozen floor of the guardian's hall.</summary>
        internal bool OnFrozenFloor(Vector3 world)
        {
            if (_far) return false;
            Vector3 local = transform.InverseTransformPoint(world);
            float dx = local.x - PlaceRimePlan.GuardianCentre.x, dz = local.z - PlaceRimePlan.GuardianCentre.z, r = PlaceRimePlan.GuardianRadius - 1.2f;
            return local.y > -0.5f && local.y < 3f && dx * dx + dz * dz < r * r;
        }

        // ------------------------------------------------------------------ the moment and the debug jump

        /// <summary>The Artifact rises: every bowl burns, the lights swell, the ribbon over the fall turns to gold.</summary>
        internal void Moment()
        {
            if (_far || !_built) return;
            _moment = 3f;
            _line = PlaceRimeRules.SolvedLine();
            ShowLine();
            Vector3 world = transform.TransformPoint(PlaceRimePlan.ShrineSpot);
            BattleFx.Impact(world, Vector3.up, WarFamily.Ember, 2.6f);
            PlaceSounds.Beat(PlaceId.Rime, 5, world);
            RibbonTone(Gold);
        }

        private void SetDoorNow(int door, bool open)
        {
            SetDoor(door, open);
            if (door > 0 && door < Doors) _doorAt[door] = open ? 1f : 0f;
        }

        /// <summary>The debug jump: 0 far view, 1 way in, 2 puzzle, 3 breach room, 4 guardian, 5 pedestal. Doors behind the stage stand open.</summary>
        internal void Stage(int stage)
        {
            stage = Mathf.Clamp(stage, 0, 5);
            Vector3 at;
            float turn = 0f;
            switch (stage)
            {
                case 0: at = new Vector3(-60f, 3f, -400f); break;
                case 1: at = new Vector3(-19f, 0.2f, 0.9f); break;
                case 2: at = new Vector3(0f, PlaceRimePlan.TerraceA + 0.1f, PlaceRimePlan.GalleryFrom + 0.6f); break;
                case 3: at = PlaceRimePlan.BreachCentre + new Vector3(0f, 0.1f, PlaceRimePlan.HollowRadius - 3f); turn = 180f; break;
                case 4: at = PlaceRimePlan.GuardianCentre + new Vector3(0f, 0.1f, -PlaceRimePlan.GuardianRadius + 2.5f); break;
                default: at = new Vector3(0f, 0.1f, PlaceRimePlan.ShrineFrom + 1.2f); break;
            }
            if (stage >= 3)
            {
                _line = PlaceRimeRules.SolvedLine();
                SetDoorNow(1, true);
            }
            if (stage >= 4) SetDoorNow(2, true);
            if (stage >= 5) SetDoorNow(3, true);
            ShowLine();
            MoveDoors(0f);
            _moving = true;
            PlayerController player = Game.Player;
            if (player == null || player.InVehicle) { Log.Warn("Rimehollow: no player on foot to move."); return; }
            player.Teleport(transform.TransformPoint(at), _yaw + turn);
            _zoneLook = 0f;
            Log.Info("Rimehollow stage " + stage + ".");
        }
    }
}
