using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// The Glass shield: while the button is held nothing from the front gets through but a part of blasts and fire. A hit in
    /// the first moment flies back. Letting go throws the front pane, which cuts through enemies and comes back, or shatters
    /// on a wall. The shield has no collider, so it never blocks a door, a shot of his own or the camera.
    /// </summary>
    public sealed partial class ArmWeapons
    {
        private readonly List<CharacterBase> _sliced = new List<CharacterBase>(16);
        private GameObject _disc;
        private Vector3 _discAt, _discWay;
        private float _taken, _drain, _discGone, _discAge;
        private bool _discOn, _discBack;

        private void PressGlass(PlayerController p)
        {
            if (_move != Move.None || !Ready(p, ArmKind.Glass) || !Pay(ArmRules.Cost(ArmKind.Glass, 0f, false))) return;
            Begin(Move.Guard, p, CameraYaw(p));
            _taken = 0f;
            _drain = 0f;
            LookArms look = LookArms.Of(p);
            if (look != null)
            {
                look.Cracks = 0f;
                look.PaneUp = true;
            }
            ArmSounds.Play(ArmSounds.Clip.ShieldUp, p.ChestPosition, 0.7f);
        }

        private void TickGuard(PlayerController p, LookArms look, float dt)
        {
            CharacterBase locked = p.Combat != null ? p.Combat.LockTarget : null;
            _wantYaw = Fair(locked) ? YawTo(p, locked) : CameraYaw(p);
            Brake(p, 0.45f, dt);
            _drain += dt;
            if (_drain > 0.5f)
            {
                _drain -= 0.5f;
                if (!Pay(ArmRules.GuardDrain * 0.5f)) _letGo = true;
            }
            if (look != null) look.Cracks = ArmRules.Cracks(_taken);
            if (!_letGo || _t < ArmRules.ShortestGuard) return;
            _move = Move.Throw;
            _t = 0f;
            _struck = false;
            CharacterBase target = InSight(p, p.ChestPosition, Quaternion.Euler(0f, _wantYaw, 0f) * Vector3.forward, 14f);
            if (target != null) _wantYaw = YawTo(p, target);
            _discWay = target != null ? (target.ChestPosition - p.ChestPosition).normalized : Vector3.zero;
            Cool(ArmKind.Glass, ArmRules.Cooldown(ArmKind.Glass, 0f));
        }

        private void TickThrow(PlayerController p, LookArms look, float dt)
        {
            const float whole = 0.44f;
            Swing(p, MeleeAnim.SlashRight, true, _t / whole, 0.26f, 0.26f);
            Brake(p, 0.5f, dt);
            if (!_struck && _t >= 0.15f)
            {
                _struck = true;
                Launch(p, look);
            }
            if (_t >= whole) StopMove(p);
        }

        // ================================================================== stopping hits

        /// <summary>
        /// Sits in front of the player's own damage filter, so the raised shield takes a hit before the ordinary guard does: on a
        /// controller LB is part of the arm button and would raise that guard too. It does nothing while the shield is down.
        /// </summary>
        private sealed class ShieldFirst : IDamageFilter
        {
            private readonly ArmWeapons _arms;
            private readonly IDamageFilter _inner;

            public ShieldFirst(ArmWeapons arms, IDamageFilter inner)
            {
                _arms = arms;
                _inner = inner;
            }

            public bool FilterDamage(ref DamageInfo info)
            {
                if (_arms != null && !_arms.Block(ref info)) return false;
                return _inner == null || _inner.FilterDamage(ref info);
            }
        }

        /// <summary>Done once per body, before he can ever take cover: the cover filter then wraps both, as it always did.</summary>
        private void StandInFront(PlayerController p)
        {
            if (p.Combat != null && p.Health != null && ReferenceEquals(p.Health.Filter, p.Combat)) p.Health.Filter = new ShieldFirst(this, p.Combat);
        }

        /// <summary>The shield looks at every hit first. False cancels the hit; what gets past goes on to dodge, armour and the rest.</summary>
        private bool Block(ref DamageInfo info)
        {
            PlayerController p = Game.Player;
            if (_move != Move.Guard || p == null || info.Amount <= 0f) return true;
            bool heavy = (info.Flags & DamageFlags.Unblockable) != 0;
            float past = ArmRules.PastShield(info.Type, heavy);
            Vector3 ahead = Quaternion.Euler(0f, _wantYaw, 0f) * Vector3.forward;
            if (past >= 1f || !ArmRules.Frontal(ahead, info.Direction)) return true;
            LookArms look = LookArms.Of(p);
            Vector3 at = look != null ? look.PaneCentre : p.ChestPosition + ahead * 0.6f;
            if (look != null) look.Kick(1f);
            if (info.Source != null) CombatDirector.MarkCombat();
            if (_t <= ArmRules.ParrySeconds && !heavy && (info.Source != null || info.Type != DamageType.Fire))
            {
                Reflect(p, info, at);
                return false;
            }
            _taken += info.Amount;
            ArmSounds.Play(ArmSounds.Clip.ShieldHit, at, 0.75f, 1.05f - 0.25f * ArmRules.Cracks(_taken));
            Jolt(0.10f, 0.35f, 0.35f, 0.08f);
            if (Game.Fx != null) Game.Fx.GlassBurst(at + ahead * 0.1f, LookPower.Light("glass"), Calm ? 2 : 5);
            if (_taken >= ArmRules.ShieldStrength) Break(p, look, at);
            info.Amount *= past;
            info.Force = Mathf.Min(info.Force, 4f);
            // The rest has been through the shield: the ordinary guard must not take stamina for it once more.
            info.Flags = (info.Flags & ~DamageFlags.Knockdown) | DamageFlags.Unblockable;
            return past > 0f;
        }

        /// <summary>A hit in the first moment goes back to where it came from.</summary>
        private void Reflect(PlayerController p, DamageInfo info, Vector3 at)
        {
            ArmSounds.Play(ArmSounds.Clip.Reflect, at, 0.95f, 1f, 80f);
            Jolt(0.25f, 0.5f, 0.9f, 0.16f);
            CombatDirector.Slow(0.22f, 0.4f);
            if (Game.Hud != null) Game.Hud.CombatText("Reflected", LookPower.Light("glass"));
            if (Game.Fx != null)
            {
                Game.Fx.GlassBurst(at, LookPower.Light("glass"), Calm ? 6 : 16);
                if (!Calm) Game.Fx.Flash(at, LookPower.Light("glass"), 7f, 8f, 0.16f);
            }
            CharacterBase who = info.Source != null ? info.Source.GetComponentInParent<CharacterBase>() : null;
            if (!Fair(who) || !LootCombat.IsFoe(who, p.gameObject)) return;
            LookArmFx.Strike(at, who.ChestPosition, 0.07f, 0.22f);
            if (Game.Fx != null) Game.Fx.Tracer(at, who.ChestPosition);
            if (info.Type == DamageType.Melee && !ResonanceSystem.IsBossLike(who))
            {
                NpcController man = who as NpcController;
                Creature beast = who as Creature;
                if (man != null) man.OnParried(p);
                else if (beast != null) beast.OnParried(p);
            }
            Hit(p, who, ArmKind.Glass, ArmRules.Reflect(info.Amount), who.ChestPosition - at, DamageType.Power, 0f);
        }

        /// <summary>It has taken all it can: it bursts and needs longer to grow again.</summary>
        private void Break(PlayerController p, LookArms look, Vector3 at)
        {
            StopMove(p);
            if (look != null) look.DropPane();
            Cool(ArmKind.Glass, 6f);
            Shatter(at);
            Jolt(0.4f, 0.8f, 0.8f, 0.25f);
            if (Game.Hud != null) Game.Hud.CombatText("Shield broken", LookPower.Light("glass"));
        }

        private static void Shatter(Vector3 at)
        {
            ArmSounds.Play(ArmSounds.Clip.Shatter, at, 0.9f, 1f, 80f);
            if (Game.Fx == null) return;
            Game.Fx.GlassBurst(at, LookPower.Light("glass"), Calm ? 10 : 30);
            Game.Fx.CrystalBurst(at, LookPower.Light("glass"), Calm ? 6 : 16, 3.5f);
        }

        // ================================================================== the flying pane

        private void Launch(PlayerController p, LookArms look)
        {
            Vector3 ahead = Quaternion.Euler(0f, _wantYaw, 0f) * Vector3.forward;
            _discAt = p.ChestPosition + ahead * 0.7f;
            if (_discWay.sqrMagnitude < 0.5f)
            {
                Vector3 aim = (p.AimPoint - _discAt).normalized;
                _discWay = Vector3.Dot(aim, ahead) > 0.5f ? aim : ahead;
            }
            if (look != null) look.DropPane();
            if (_disc == null) _disc = LookArmFx.Disc();
            _disc.SetActive(true);
            _disc.transform.SetPositionAndRotation(_discAt, Quaternion.LookRotation(_discWay));
            _discOn = true;
            _discBack = false;
            _discGone = 0f;
            _discAge = 0f;
            _sliced.Clear();
            ArmSounds.Play(ArmSounds.Clip.Throw, _discAt, 0.8f);
            Alarm(p);
        }

        private void TickDisc(PlayerController p, float dt)
        {
            if (!_discOn) return;
            _discAge += dt;
            Vector3 home = p.ChestPosition + p.transform.forward * 0.3f;
            if (_discBack) _discWay = (home - _discAt).normalized;
            float step = ArmRules.DiscSpeed * dt * (_discBack ? 1.15f : 1f);
            if (_discBack && (home - _discAt).magnitude < step + 0.5f)
            {
                Land();
                _ready[(int)ArmKind.Glass] = Mathf.Min(_ready[(int)ArmKind.Glass], Time.time + 0.4f);
                if (Game.Abilities != null) Game.Abilities.AddEnergy(4f);
                ArmSounds.Play(ArmSounds.Clip.Catch, home, 0.7f);
                Pad.Rumble(0.2f, 0.5f, 0.08f);
                return;
            }
            RaycastHit wall;
            if (_discAge > 3f || Physics.SphereCast(_discAt, 0.18f, _discWay, out wall, step, Layers.WorldMask, QueryTriggerInteraction.Ignore))
            {
                Land();
                Shatter(_discAt);
                return;
            }
            Vector3 middle = _discAt + _discWay * (step * 0.5f);
            _discAt += _discWay * step;
            _discGone += step;
            List<CharacterBase> foes = Foes(p, middle, ArmRules.DiscWidth * 0.75f + step * 0.5f);
            for (int i = 0; i < foes.Count; i++)
            {
                CharacterBase c = foes[i];
                if (_sliced.Contains(c)) continue;
                _sliced.Add(c);
                Hit(p, c, ArmKind.Glass, ArmRules.DiscDamage, _discWay, DamageType.Power, 0f);
                ArmSounds.Play(ArmSounds.Clip.ShieldHit, c.ChestPosition, 0.8f, 1.2f);
                if (Game.Fx != null) Game.Fx.GlassBurst(c.ChestPosition, LookPower.Light("glass"), Calm ? 3 : 9);
            }
            if (!_discBack && _discGone >= ArmRules.DiscRange)
            {
                _discBack = true;
                _sliced.Clear();
            }
            Vector3 flat = Flat(_discWay);
            Quaternion lean = Quaternion.LookRotation(flat.sqrMagnitude > 0.01f ? flat : Vector3.forward) * Quaternion.Euler(0f, 0f, 14f);
            _disc.transform.SetPositionAndRotation(_discAt, lean * Quaternion.Euler(0f, _discAge * 1500f % 360f, 0f));
        }

        private void Land()
        {
            _discOn = false;
            if (_disc != null) _disc.SetActive(false);
        }
    }
}
