using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// The five small places of the Frostline and what happens at them: the frozen caravan with its strongbox, the lantern
    /// cave, the watch tower with a chest on top, the warm well that heals, and the fallen courier with its shut hold. The
    /// shapes are in the Build partial.
    /// </summary>
    public sealed partial class OutlandFrost : OutlandPlace
    {
        private static readonly Color Warm = new Color(1f, 0.66f, 0.34f), Mint = new Color(0.45f, 0.95f, 0.9f);
        private readonly FrostSpot _f;
        private Light _flicker;
        private Blip _blip;
        private float _fx, _heal, _seed;
        private bool _inWater;
        /// <summary>Where the light burns and where the find lies (in the space of the place).</summary>
        private Vector3 _lamp, _find;

        public OutlandFrost(OutlandSystem sys, FrostSpot f) : base(sys) { _f = f; }

        protected override void Where(out Vector3 at, out float yaw, out float room)
        {
            at = _f.At;
            yaw = _f.Yaw;
            room = _f.Radius + 1f;
        }

        protected override void OnShell()
        {
            _seed = _f.Id.Length * 3.1f;
            switch (_f.Kind)
            {
                case FrostKind.Caravan: Caravan(); break;
                case FrostKind.Cave: Cave(); break;
                case FrostKind.Tower: Tower(); break;
                case FrostKind.Spring: Spring(); break;
                default: Wreck(); break;
            }
        }

        private string TakePrompt
        {
            get
            {
                switch (_f.Kind)
                {
                    case FrostKind.Caravan: return "Press E to open the strongbox";
                    case FrostKind.Wreck: return "Press E to pry the hold open";
                    default: return "Press E to open the chest";
                }
            }
        }

        protected override void OnWake()
        {
            _flicker = OutlandLook.Lamp(Live, _lamp, _f.Kind == FrostKind.Spring ? Mint : Warm, _f.Kind == FrostKind.Cave ? 17f : 13f, 2.6f);
            if (_f.Kind == FrostKind.Cave) OutlandSounds.Fire(Live, _lamp);
            if (_f.Kind == FrostKind.Spring)
            {
                OutlandLook.Lamp(Live, _find, Warm, 8f, 1.4f);
                return;
            }
            Vector3 at = World(_find.x, _find.y, _find.z);
            Interactable take = Interactable.Create(_f.Name, at + Vector3.up * 0.4f, 2.2f, TakePrompt, () => Sys.TakeFrost(_f, at), Live);
            take.Condition = () => !Sys.FrostTaken(_f.Id);
        }

        public override void Tick(float dt, float distance)
        {
            if (distance < _f.Radius + 22f && Sys.Quiet()) Sys.FindFrost(_f);
            float t = Time.time * 6f + _seed;
            _flicker.intensity = 2.6f + (OutlandLook.Calm ? 0f : (Mathf.PerlinNoise(t, _seed) - 0.5f) * 1.2f);
            _fx -= dt;
            if (Game.Fx != null && _fx <= 0f && distance < 120f) Breath();
            if (_f.Kind == FrostKind.Spring) Bathe(dt, distance);
        }

        /// <summary>Fire in the cave, steam over the well, sparks at the wreck.</summary>
        private void Breath()
        {
            switch (_f.Kind)
            {
                case FrostKind.Cave:
                    _fx = OutlandLook.Calm ? 0.3f : 0.12f;
                    Game.Fx.FirePuff(World(_lamp.x + Random.Range(-0.15f, 0.15f), 0.24f, _lamp.z + Random.Range(-0.15f, 0.15f)), 0.36f);
                    break;
                case FrostKind.Spring:
                    _fx = OutlandLook.Calm ? 0.7f : 0.28f;
                    Game.Fx.Smoke(World(Random.Range(-3f, 3f), 0.3f, Random.Range(-2.4f, 2.4f)), new Vector3(0.2f, 0.9f, 0.1f), 1.1f, 0.95f);
                    break;
                case FrostKind.Wreck:
                    _fx = Random.Range(1.2f, 3.5f);
                    if (!OutlandLook.Calm) Game.Fx.Sparks(World(_lamp.x, _lamp.y, _lamp.z), Vector3.up * 2f, 5);
                    break;
                default: _fx = 5f; break;
            }
        }

        /// <summary>The water of the well heals and refills whoever stands in it.</summary>
        private void Bathe(float dt, float distance)
        {
            PlayerController p = Game.Player;
            bool now = distance < 3.7f && p != null && !p.IsDead && !p.InVehicle && Mathf.Abs(p.transform.position.y - At.y) < 1.6f;
            if (now && !_inWater)
            {
                if (Game.Hud != null) Game.Hud.Notify("The water is warm. Your wounds close.", 3f);
                if (Game.Fx != null) Game.Fx.Splash(p.transform.position, 1.1f);
            }
            _inWater = now;
            if (!now) return;
            p.Health.Burning = 0f;
            if (p.Combat != null) p.Combat.Stamina = Mathf.Min(p.Combat.MaxStamina, p.Combat.Stamina + 45f * dt);
            if (Game.Abilities != null) Game.Abilities.AddEnergy(7f * dt);
            _heal -= dt;
            if (_heal > 0f) return;
            _heal = 0.5f;
            if (p.Health.Health < p.Health.MaxHealth) p.Health.Heal(p.Health.MaxHealth * 0.04f);
        }

        /// <summary>A found place stays on the map.</summary>
        public override void Mark()
        {
            bool known = Sys.FrostFound(_f.Id);
            if (known && _blip == null)
            {
                _blip = Blip.Add(BlipKind.Activity, null, At + Vector3.up * 0.01f, new Color(0.62f, 0.86f, 1f), "*", _f.Name, false);
                _blip.ShowOnMinimap = false;
                _blip.Size = 0.9f;
            }
            if (!known && _blip != null) { Blip.Remove(_blip); _blip = null; }
        }

        protected override void OnSleep() { _flicker = null; _inWater = false; }
    }
}
