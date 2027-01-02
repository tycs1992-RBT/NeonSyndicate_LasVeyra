using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// One fighter of a great battle with their pet. The battle never asks for "the player", only for these: today he and the
    /// Echoes that the PC plays, later friends over the network.
    /// </summary>
    public abstract class BattleFighter
    {
        /// <summary>The place in the book of the battle (0 to 3).</summary>
        public int Index;

        public abstract string Name { get; }
        public abstract WarFamily Family { get; }
        /// <summary>The body enemies go for and blows land on. Null when it is gone.</summary>
        public abstract CharacterBase Body { get; }

        /// <summary>True for the fighter this PC shows its picture and its words to.</summary>
        public virtual bool Mine { get { return false; } }
        /// <summary>A human plays this fighter (here or on another PC), not the computer: what they do by hand counts as an answer.</summary>
        public virtual bool Played { get { return false; } }

        public bool Here { get { return Body != null && !Body.IsDead; } }
        public Vector3 Feet { get { return Body != null ? Body.transform.position : Vector3.zero; } }
        /// <summary>The middle of the fighter, with the pet he sits on.</summary>
        public virtual Vector3 Middle { get { return Body != null ? Body.ChestPosition : Vector3.zero; } }
        public Vector3 Velocity { get { return Body != null ? Body.Velocity : Vector3.zero; } }
        /// <summary>Health from 0 to 1.</summary>
        public virtual float Share { get { return Body != null && Body.Health != null ? Body.Health.Health / Mathf.Max(1f, Body.Health.MaxHealth) : 0f; } }

        /// <summary>On the pet's back; in the air (on a pet, as one being, or carried by the wind).</summary>
        public virtual bool Rides { get { return false; } }
        public virtual bool Aloft { get { return false; } }
        /// <summary>One being with the pet.</summary>
        public virtual bool IsOne { get { return false; } }
        /// <summary>Just now nothing can touch this fighter (a dodge, a roll, a dash).</summary>
        public virtual bool Slips { get { return false; } }

        /// <summary>Where the pet stands, when it is out.</summary>
        public virtual bool PetAt(out Vector3 at) { at = Feet; return false; }
        /// <summary>The line of the Link, when it is held.</summary>
        public virtual bool Line(out Vector3 a, out Vector3 b) { a = b = Feet; return false; }

        /// <summary>True when this blow came from the fighter or the pet.</summary>
        public virtual bool Owns(GameObject source) { return source != null && Body != null && source == Body.gameObject; }

        public virtual void FillBar(float share) { }

        /// <summary>At zero health: down, not out.</summary>
        public abstract void GoDown();
        /// <summary>On the feet again with this share of health.</summary>
        public abstract void Rise(float share);
        /// <summary>Each frame while down; left runs from 1 to 0.</summary>
        public virtual void Lies(float left) { }

        /// <summary>
        /// A blow of the battlefield lands: raw is the share of the fighter's full health (0.1 is a tenth). False when it was
        /// slipped, guarded or parried.
        /// </summary>
        public virtual bool Struck(float share, Vector3 from, CharacterBase by, WarFamily family, BattleAnswer best, bool block, bool heavy)
        {
            CharacterBase b = Body;
            if (b == null || b.Health == null || b.IsDead || Slips) return false;
            Vector3 way = MathUtil.Flat(b.transform.position - from);
            way = way.sqrMagnitude > 0.01f ? way.normalized : -b.transform.forward;
            DamageInfo info = DamageInfo.Make(Raw(share), b.ChestPosition - way * 0.3f, way, by != null ? by.gameObject : null, DamageType.Power);
            info.Crew = true;
            info.HasFamily = true;
            info.Family = family;
            info.Best = best;
            info.Flags = block ? DamageFlags.Parryable : DamageFlags.Unblockable;
            if (heavy) info.Flags |= DamageFlags.Heavy;
            info.Force = heavy ? 6f : 2.5f;
            info.Poise = info.Amount;
            float before = b.Health.Health + b.Health.Armor;
            b.Health.TakeDamage(info);
            return !b.Health.LastBlocked && b.Health.Health + b.Health.Armor < before;
        }

        /// <summary>The damage that takes this share of the fighter's health before armour and gear have their say.</summary>
        protected virtual float Raw(float share) { return share * Body.Health.MaxHealth; }

        public virtual void Throw(Vector3 speed, float seconds) { if (Body != null && !Body.IsDead) Body.Knockdown(speed, Body.ChestPosition, seconds); }

        /// <summary>A column of wind carries this fighter up.</summary>
        public virtual void Lift(float speed) { }
        /// <summary>Something draws this fighter along the ground.</summary>
        public virtual void Draw(Vector3 speed) { }

        /// <summary>Put somewhere at once.</summary>
        public virtual void Place(Vector3 at, float yaw) { if (Body != null) Body.transform.SetPositionAndRotation(at, Quaternion.Euler(0f, yaw, 0f)); }
    }

    /// <summary>He himself with the pet that is out.</summary>
    public sealed class HeroFighter : BattleFighter
    {
        private readonly PlayerController _p;
        private float _full;

        public HeroFighter(PlayerController p) { _p = p; }

        public override string Name { get { return "Malik"; } }
        public override WarFamily Family { get { return BondSystem.HeartOf(Game.Bonds != null ? Game.Bonds.Active : null); } }
        public override CharacterBase Body { get { return _p; } }
        public override bool Mine { get { return true; } }
        public override bool Played { get { return true; } }
        public override Vector3 Middle { get { return _p != null ? SkyHunter.Middle(_p) : Vector3.zero; } }
        public override bool Rides { get { return _p != null && _p.Mounted; } }
        public override bool Aloft { get { return HordeSwarm.Aloft(_p) || (_p != null && Time.time < LiftedUntil); } }
        public override bool IsOne { get { return Game.Bonds != null && Game.Bonds.Whole; } }
        /// <summary>A wind column holds him until then.</summary>
        public float LiftedUntil;

        public override bool Slips
        {
            get { return _p == null || (_p.Combat != null && _p.Combat.Invulnerable) || _p.MountRolls || (Game.Bonds != null && Game.Bonds.PartedSafe); }
        }

        public override bool PetAt(out Vector3 at)
        {
            Transform t = Game.Bonds != null ? Game.Bonds.ActiveBody : null;
            at = t != null ? t.position : Feet;
            return t != null;
        }

        public override bool Line(out Vector3 a, out Vector3 b)
        {
            a = b = Feet;
            return Game.Bonds != null && Game.Bonds.LineEnds(out a, out b);
        }

        public override void FillBar(float share) { if (Game.Bonds != null) Game.Bonds.AddBond(share); }

        protected override float Raw(float share) { return share * _p.Health.MaxHealth; }

        public override void GoDown() { _p.BattleDown(true); }

        public override void Rise(float share)
        {
            _p.BattleDown(false);
            _p.Health.Revive(_p.Health.MaxHealth * share);
        }

        public override void Lift(float speed)
        {
            LiftedUntil = Time.time + 0.3f;
            _p.Carry(speed);
        }

        public override void Draw(Vector3 speed) { _p.Drawn(speed); }

        public override void Place(Vector3 at, float yaw)
        {
            _p.Teleport(at + Vector3.up * 0.1f, yaw);
            if (Game.Cam != null) Game.Cam.SnapBehindPlayer();
        }
    }
}
