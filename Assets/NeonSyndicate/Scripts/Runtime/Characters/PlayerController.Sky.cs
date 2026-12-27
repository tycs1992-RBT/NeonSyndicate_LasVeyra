using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// Fighting on the wing: a tap of the dodge button rolls the pet over to a side (nothing hits them meanwhile), a dive follows the
    /// flyer he means, a bite lunges, and with a flyer locked the pet comes level with it by itself.
    /// </summary>
    public sealed partial class PlayerController
    {
        private float _rollT, _rollAt, _rollSafe, _rollSide, _skyDiveT;
        private CharacterBase _divePrey;

        /// <summary>True while the pet rolls over in the air: nothing hits the two.</summary>
        public bool MountRolls { get { return _rollT > 0f || Time.time < _rollSafe; } }

        /// <summary>How far the roll has turned them (degrees, right is positive).</summary>
        private float RollTurn { get { return _rollT <= 0f ? 0f : _rollSide * 360f * Mathf.SmoothStep(0f, 1f, 1f - _rollT / SkyFightRules.RollSeconds); } }

        /// <summary>True where the storm of a hidden place takes the wings of the pet he rides.</summary>
        private bool StormStops()
        {
            PlaceSite s = PlaceStorm.At(transform.position);
            return s != null && (Game.Bonds == null || !Game.Bonds.StormKnows(s));
        }

        private void AirRoll(float dt, float side, bool canControl)
        {
            if (_rollT > 0f)
            {
                _rollT -= dt;
                Vector3 way = MathUtil.RightOf(MathUtil.DirFromYaw(_beastYaw)) * _rollSide;
                _external = way * (SkyFightRules.RollWay / SkyFightRules.RollSeconds * (_rollT > 0f ? 1f : 0.35f));
                if (_rollT <= 0f) _rollSafe = Time.time + 0.08f;
                return;
            }
            if (!canControl || _diving || !_beastWings || Time.time < _rollAt || !Act.Dodge) return;
            _rollSide = Mathf.Abs(side) > 0.25f ? Mathf.Sign(side) : AwayFromPrey();
            _rollT = SkyFightRules.RollSeconds;
            _rollAt = Time.time + SkyFightRules.RollRest;
            TravelSound(TravelSounds.Clip.Whoosh, 0.9f, 1.25f);
            Pad.Rumble(0.25f, 0.3f, 0.15f);
            MoveBook.Used("sky.fight");
        }

        /// <summary>Without a side he rolls away from the one he has locked.</summary>
        private float AwayFromPrey()
        {
            CharacterBase t = Combat != null ? Combat.LockTarget : null;
            if (t == null) return 1f;
            return Vector3.Dot(MathUtil.RightOf(MathUtil.DirFromYaw(_beastYaw)), t.ChestPosition - transform.position) > 0f ? -1f : 1f;
        }

        /// <summary>With a flyer locked the pet comes level with it by itself.</summary>
        private float LevelHelp(bool up, bool down)
        {
            Creature c = Combat != null ? Combat.LockTarget as Creature : null;
            if (c == null || c.IsDead || up || down || (c.SkyBrain == null && !c.InSky)) return 0f;
            return SkyFightRules.Level(c.ChestPosition.y - SkyHunter.Middle(this).y);
        }

        /// <summary>The bite carries them a little towards the prey.</summary>
        internal void AirLunge(Vector3 way, float gap)
        {
            if (MountAir) _external += way * Mathf.Clamp(gap * 3.2f, 0f, 13f);
        }

        /// <summary>It folds its wings and falls on a flyer below.</summary>
        internal bool BeginSkyDive(CharacterBase prey)
        {
            if (!MountAir || _diving || prey == null || prey.IsDead || _airTime < 0.15f) return false;
            _divePrey = prey;
            _skyDiveT = 0f;
            _diveWay = (prey.ChestPosition - SkyHunter.Middle(this)).normalized;
            _diving = true;
            _airTop = transform.position.y;
            _beast.PlayAction(CreatureAction.Dive, 1.2f, 0.12f, 0.5f, null);
            TravelSound(TravelSounds.Clip.Whoosh, 0.9f, 0.9f);
            return true;
        }

        /// <summary>One frame of a dive on a flyer: it steers after it, strikes it and catches itself. True while it runs.</summary>
        private bool SkyDiveOn(float dt)
        {
            if (_divePrey == null) return false;
            _skyDiveT += dt;
            Vector3 to = _divePrey.ChestPosition - SkyHunter.Middle(this);
            bool hit = to.magnitude < _divePrey.BodyRadius + PetRideRules.Radius(_beastStage) + 2.2f;
            if (hit && Game.Bonds != null) Game.Bonds.SkyDiveHit(_divePrey);
            if (hit || _divePrey.IsDead || _skyDiveT > 1.7f || (_skyDiveT > 0.3f && Vector3.Dot(to, _diveWay) < 0f))
            {
                _divePrey = null;
                _diving = false;
                _vel *= 0.55f;
                _vy = hit ? 7f : 2f;
                _beast.ClearAction();
                return true;
            }
            _diveWay = Vector3.RotateTowards(_diveWay, to.normalized, 80f * Mathf.Deg2Rad * dt, 0f);
            return false;
        }
    }
}
