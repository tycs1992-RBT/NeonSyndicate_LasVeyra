using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// The Glass shield from afar: he throws the front pane, which cuts through enemies and comes back, or shatters on a wall.
    /// Raising it is the ordinary guard; with this form in either hand the guard costs less and lets nothing of a bolt through.
    /// </summary>
    public sealed partial class ArmWeapons
    {
        private readonly List<CharacterBase> _sliced = new List<CharacterBase>(16);
        private GameObject _disc;
        private Vector3 _discAt, _discWay;
        private float _discGone, _discAge, _discWeak = 1f;
        private bool _discOn, _discBack;

        private void PressGlass(PlayerController p)
        {
            PayFar(ArmRules.Cost(ArmKind.Glass, 0f, false));
            Begin(Move.Throw, p, CameraYaw(p));
            CharacterBase locked = p.Combat.LockTarget;
            if (Fair(locked)) _wantYaw = YawTo(p, locked);
            CharacterBase target = InSight(p, p.ChestPosition, Quaternion.Euler(0f, _wantYaw, 0f) * Vector3.forward, 14f);
            if (target != null) _wantYaw = YawTo(p, target);
            _discWay = target != null ? (target.ChestPosition - p.ChestPosition).normalized : Vector3.zero;
            Cool(_kind, ArmRules.Cooldown(ArmKind.Glass, 0f));
        }

        private void TickThrow(PlayerController p, LookArms look, float dt)
        {
            const float whole = 0.44f;
            Swing(p, MeleeAnim.SlashRight, false, _t / whole, 0.26f, 0.26f);
            Brake(p, 0.5f, dt);
            if (!_struck && _t >= 0.15f)
            {
                _struck = true;
                Launch(p, look);
            }
            if (_t >= whole) StopMove(p);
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
            _discWeak = _weak;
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
                Late(p, c, ArmKind.Glass, ArmRules.DiscDamage, _discWay, DamageType.Power, 30f, false, _discWeak);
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
            BattleFx.FarFollow(this, 3, _discAt, _discWay);
        }

        private void Land()
        {
            _discOn = false;
            BattleFx.FarLand(this);
            if (_disc != null) _disc.SetActive(false);
        }
    }
}
