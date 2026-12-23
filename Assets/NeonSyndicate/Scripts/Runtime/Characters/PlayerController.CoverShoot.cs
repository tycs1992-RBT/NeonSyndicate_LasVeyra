using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// Shooting around cover: leaning out at the side when an end of the cover is within reach, firing on the run from
    /// cover to cover with less damage taken, and the true spread of both for the crosshair. The rules are in
    /// CoverShootRules; PlayerController.Cover.cs only calls in here.
    /// </summary>
    public sealed partial class PlayerController
    {
        private float _dashGunAt = -9f, _dashGunUp;
        private float _endLeft = -1f, _endRight = -1f, _endScanAt = -9f;
        private int _coverLean, _coverLeanFrame = -9;

        /// <summary>True while Malik shoots on the run from cover to cover (his upper body turns to the aim).</summary>
        public bool CoverDashFiring { get { return CoverDashing && Time.time - _dashGunAt < 0.45f; } }

        /// <summary>True when the crosshair is needed although Malik does not aim: blind fire and the run between covers.</summary>
        public bool ShowsCoverAim { get { return Weapons != null && Weapons.Current != null && Weapons.Current.IsGun && (CoverBlindFiring || CoverDashing); } }

        /// <summary>The true spread of a shot fired blind or on the run, in degrees.</summary>
        public float CoverAimSpread
        {
            get
            {
                float hip = Weapons != null ? Weapons.CurrentSpread(false, 0f, false) : 0f;
                return CoverDashing ? CoverShootRules.DashSpread(hip) : CoverShootRules.BlindSpread(hip);
            }
        }

        /// <summary>True when an end of the cover is close enough to lean out there (for the hint card).</summary>
        public bool CoverLeanPossible
        {
            get
            {
                if (!InCover) return false;
                ScanCoverEnds();
                return _endLeft >= 0f || _endRight >= 0f;
            }
        }

        /// <summary>Times the damage Malik takes: less while he runs from cover to cover.</summary>
        private float CoverDashGuard { get { return CoverDashing ? CoverShootRules.DashDamage : 1f; } }

        /// <summary>The trigger during a run from cover to cover: the gun comes up and fires with the wider spread.</summary>
        private bool CoverDashFire(WeaponDef d, bool held, bool press)
        {
            if (!d.IsGun || Weapons == null) return true;
            // He cannot shoot behind himself while running.
            if (Game.Cam != null && Mathf.Abs(Mathf.DeltaAngle(_yaw, Game.Cam.Yaw)) > 100f) return true;
            if (Time.time - _dashGunAt > 0.3f) _dashGunUp = 0f;
            _dashGunAt = Time.time;
            _dashGunUp += Time.deltaTime;
            if (_dashGunUp < 0.1f) return true;
            if (d.Fire == FireKind.Spin) Weapons.HoldSpin();
            if (Weapons.TryFire(AimPoint, held, press, CoverAimSpread))
            {
                _pressBuffer = 0f;
                MoveBook.Used("gun.dash");
            }
            return true;
        }

        /// <summary>
        /// The side to lean out while aiming (0 = none) and how far: past the end of low cover when the stick points
        /// there, past a near end of high cover always.
        /// </summary>
        private int CoverLean(float lateralIn, ref float outBy)
        {
            if (Time.frameCount - _coverLeanFrame > 2) _coverLean = 0;
            _coverLeanFrame = Time.frameCount;
            ScanCoverEnds();
            bool low = _cs.Height == CoverHeight.Low;
            int before = _coverLean;
            _coverLean = low ? CoverShootRules.LowLean(lateralIn, _endLeft, _endRight, _coverLean) : CoverShootRules.HighLean(_endLeft, _endRight, _coverSide);
            if (_coverLean == 0) return 0;
            outBy = CoverShootRules.LeanOut(_coverLean < 0 ? _endLeft : _endRight);
            if (_coverLean != before)
            {
                if (Game.Cam != null) Game.Cam.ShoulderLeft = _coverLean < 0;
                MoveBook.Used("gun.lean");
            }
            return _coverLean;
        }

        private void ScanCoverEnds()
        {
            if (Time.time < _endScanAt && Time.time > _endScanAt - 1f) return;
            _endScanAt = Time.time + 0.15f;
            _endLeft = CoverEnd(-1);
            _endRight = CoverEnd(1);
        }

        /// <summary>Metres to the end of the cover on one side, or -1 when it is too far or there is no room to step out.</summary>
        private float CoverEnd(int side)
        {
            Vector3 along = _cs.Right * side;
            Vector3 o = _coverBase + Vector3.up * CoverRules.WaistHeight;
            float end = -1f;
            for (float s = CoverRules.EdgeProbe; s <= CoverShootRules.LeanReach + 0.01f; s += 0.2f)
            {
                if (Physics.Raycast(o + along * s, -_cs.Normal, CoverRules.Standoff + 0.45f, CoverFinder.Mask, QueryTriggerInteraction.Ignore)) continue;
                end = s;
                break;
            }
            if (end < 0f) return -1f;
            float way = CoverShootRules.LeanOut(end);
            if (Physics.Raycast(o, along, way + 0.3f, CoverFinder.Mask, QueryTriggerInteraction.Ignore)) return -1f;
            // Firm ground out there (not the edge of a roof).
            return Physics.Raycast(o + along * way, Vector3.down, CoverRules.WaistHeight + 0.5f, CoverFinder.Mask, QueryTriggerInteraction.Ignore) ? end : -1f;
        }
    }
}
