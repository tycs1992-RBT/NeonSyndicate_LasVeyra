using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// Guns are one tool among others: they are drawn on purpose (a tap of Tab, LB with D-pad right on a controller, a number
    /// key or the weapon wheel) and put themselves away a few seconds after the last shot or the end of the fight, so the
    /// crystal gauntlets are back in both hands.
    /// </summary>
    public sealed partial class PlayerController
    {
        /// <summary>Seconds without a shot, an aim or a fight before the gun goes away.</summary>
        public const float GunAway = 6f;

        private WeaponId _lastGun = WeaponId.Fists;
        private float _gunAt, _gunSeen = -1f;
        private bool _plunging;

        /// <summary>True while a gun (or something to throw) is in his hands.</summary>
        public bool GunOut { get { WeaponDef d = Weapons != null ? Weapons.Current : null; return d != null && d.Fire != FireKind.Melee; } }

        /// <summary>Hands free for the gauntlets.</summary>
        public void PutGunAway()
        {
            if (Weapons != null && Weapons.Inventory.Current != WeaponId.Fists) Weapons.Inventory.Select(WeaponId.Fists);
        }

        /// <summary>Takes the last used gun into his hands, else the best one he carries. False without a gun.</summary>
        public bool DrawGun(bool driveBy = false)
        {
            WeaponInventory inv = Weapons.Inventory;
            WeaponId id = _lastGun;
            if (id == WeaponId.Fists || !inv.Usable(id) || !NeonSyndicate.Weapons.Get(id).IsGun || (driveBy && !NeonSyndicate.Weapons.Get(id).DriveBy)) id = BestGun(inv, driveBy);
            if (id == WeaponId.Fists)
            {
                if (!driveBy && Game.Hud != null) Game.Hud.Notify("You carry no gun. The gauntlets are enough.", 2f);
                return false;
            }
            inv.Select(id);
            _gunAt = Time.time;
            MoveBook.Used("battle.gun");
            return true;
        }

        private static WeaponId BestGun(WeaponInventory inv, bool driveBy)
        {
            WeaponSlot[] order = { WeaponSlot.Rifle, WeaponSlot.SMG, WeaponSlot.Handgun, WeaponSlot.Shotgun, WeaponSlot.Heavy, WeaponSlot.Sniper };
            for (int i = 0; i < order.Length; i++)
            {
                WeaponId id = inv.BestInSlot(order[i]);
                if (id != WeaponId.Fists && inv.Usable(id) && NeonSyndicate.Weapons.Get(id).IsGun && (!driveBy || NeonSyndicate.Weapons.Get(id).DriveBy)) return id;
            }
            return WeaponId.Fists;
        }

        /// <summary>One press: draw the gun, or put it away.</summary>
        public void ToggleGun()
        {
            if (IsDead || IsRagdolled || !ControlsEnabled || (Combat != null && Combat.State != PlayerCombat.Phase.Free)) return;
            if (GunOut) PutGunAway();
            else DrawGun();
        }

        /// <summary>Called before the weapon buttons are read: remembers the gun and puts it away after the fight.</summary>
        private void TickGuns(bool canControl)
        {
            WeaponDef d = Weapons.Current;
            if (d.IsGun) _lastGun = d.Id;
            if (d.Fire == FireKind.Melee)
            {
                _gunAt = Time.time;
                if (InVehicle && canControl && Act.DriveByAim && DrawGun(true)) _gunAt = Time.time;
                return;
            }
            bool shot = !Mathf.Approximately(_gunSeen, Weapons.ShotsFired);
            _gunSeen = Weapons.ShotsFired;
            if (shot || Aiming || AimingDownSights || InCover || GInput.Fire || GInput.Aim || CombatDirector.InCombat || !Weapons.CanAct || Combat.State != PlayerCombat.Phase.Free || Combat.LockTarget != null)
                _gunAt = Time.time;
            if (Time.time - _gunAt > GunAway && !HandsBusy) PutGunAway();
        }

        // ------------------------------------------------------------------ attacks in the air (PlayerCombat.Gauntlet.cs)

        /// <summary>He hangs in the air for the moment of a hit instead of falling out of it.</summary>
        public void HangAt(float vy) { if (!_grounded) _vy = Mathf.Max(_vy, vy); }

        /// <summary>He drops like a stone; the landing of a plunge does not hurt him.</summary>
        public void FallAt(float vy)
        {
            if (_grounded) return;
            _vy = Mathf.Min(_vy, vy);
            _plunging = true;
        }

        /// <summary>He leaps after the enemy he has just sent up: the slam that ends an uppercut begins with it.</summary>
        public void HopUp(float vy)
        {
            _vy = Mathf.Max(_vy, vy);
            _grounded = false;
        }
    }
}
