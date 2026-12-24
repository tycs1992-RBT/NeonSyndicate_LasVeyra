using System;
using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// The Strains at runtime, driven by ResonanceSystem.BurstFired (the target and its mark), whatever set the mark off: a
    /// gauntlet hit, the off hand, a swap, a power, the pet or a gun. A Strain in a socket fires when a mark of its own
    /// family is consumed: Chainflare (Ember, Kindled) throws Kindled onto the
    /// two nearest enemies within 12 m along arcs of flame; Overclock (Storm, Stormlit) gives back 30 percent of the
    /// crystal bar with a blue electric surge into the player; Event Horizon (Void, Unmoored) opens a three second
    /// singularity (HorizonSingularity). Each has its own colour, shape and sound, and its name flashes under the
    /// crosshair, so it is clear which one fired. The stronghold Resonance counter is not touched.
    /// </summary>
    public sealed partial class CrystalWarSystem
    {
        /// <summary>At most this many singularities at once (rapid bursts never stack a pile of them).</summary>
        public const int MaxHorizons = 2;

        private bool _burstHooked;
        private readonly List<HorizonSingularity> _horizons = new List<HorizonSingularity>();
        private readonly List<CharacterBase> _strainWork = new List<CharacterBase>();
        private readonly Dictionary<string, int> _strainFired = new Dictionary<string, int>(StringComparer.Ordinal);
        private string _flashText;
        private Color _flashColor;
        private float _flashUntil;

        /// <summary>How often each Strain fired this session (for the debug page).</summary>
        public int StrainFiredCount(string strain)
        {
            int n;
            return strain != null && _strainFired.TryGetValue(strain, out n) ? n : 0;
        }

        private void InitStrains()
        {
            ResonanceSystem.BurstFired += OnBurst;
            BattleHooks.SetOff += OnSetOff;
            InitMoreStrains();
            _burstHooked = true;
        }

        private void DisposeStrains()
        {
            if (_burstHooked)
            {
                ResonanceSystem.BurstFired -= OnBurst;
                BattleHooks.SetOff -= OnSetOff;
            }
            _burstHooked = false;
            foreach (HorizonSingularity h in _horizons) if (h != null) Destroy(h.gameObject);
            _horizons.Clear();
        }

        /// <summary>The war family whose mark this is (None has no family).</summary>
        public static bool FamilyOfMark(ResonanceState mark, out WarFamily family)
        {
            switch (mark)
            {
                case ResonanceState.Kindled: family = WarFamily.Ember; return true;
                case ResonanceState.Stormlit: family = WarFamily.Storm; return true;
                case ResonanceState.Unmoored: family = WarFamily.Void; return true;
                case ResonanceState.Glassbound: family = WarFamily.Glass; return true;
                default: family = WarFamily.Ember; return false;
            }
        }

        /// <summary>Whose marks went off in this frame.</summary>
        private readonly HashSet<CharacterBase> _offNow = new HashSet<CharacterBase>();
        private int _offFrame = -1;

        /// <summary>The battle's own news of a mark that went off (gauntlets, powers, the pet).</summary>
        private void OnSetOff(CharacterBase target, WarFamily mark, WarFamily by, BattleSource source)
        {
            OnBurst(target, (ResonanceState)((int)mark + 1));
        }

        /// <summary>A mark went off. The same one may be told twice in one frame, by the burst and by the battle: it counts once.</summary>
        private void OnBurst(CharacterBase target, ResonanceState mark)
        {
            if (Book == null || target == null) return;
            WarFamily family;
            if (!FamilyOfMark(mark, out family)) return;
            if (_offFrame != Time.frameCount) _offNow.Clear();
            _offFrame = Time.frameCount;
            if (!_offNow.Add(target)) return;
            if (Strains != null) Strains.CountSetOff();
            IList<string> sockets = Book.Sockets;
            for (int i = 0; i < sockets.Count; i++)
            {
                string strain = sockets[i];
                if (string.IsNullOrEmpty(strain) || !StrainRules.Triggers(strain, family)) continue;
                try { FireStrain(strain, target); }
                catch (Exception e) { Log.Exception(LogPrefix + "Strain " + strain, e); }
            }
        }

        /// <summary>Fires one Strain on the target of a burst (also the debug page's test button).</summary>
        public void FireStrain(string strain, CharacterBase target)
        {
            if (target == null) return;
            Vector3 at = target.ChestPosition;
            switch (strain)
            {
                case StrainRules.Chainflare: Chainflare(target, at); break;
                case StrainRules.Overclock: Overclock(at); break;
                case StrainRules.EventHorizon: EventHorizon(at); break;
                default: return;
            }
            int n;
            _strainFired.TryGetValue(strain, out n);
            _strainFired[strain] = n + 1;
            _flashText = "STRAIN: " + StrainRules.NameOf(strain).ToUpperInvariant();
            _flashColor = KeepLook.Glow(StrainRules.FamilyOf(strain));
            _flashUntil = Time.unscaledTime + 1.3f;
            NoteStrain(strain);
        }

        /// <summary>Kindled leaps along arcs of flame onto the two nearest enemies within 12 m.</summary>
        private void Chainflare(CharacterBase target, Vector3 at)
        {
            GameObject shooter = Game.Player != null ? Game.Player.gameObject : null;
            _strainWork.Clear();
            _strainWork.AddRange(LootCombat.FoesAround(at, StrainRules.ChainflareRadius, shooter));
            _strainWork.Remove(target);
            _strainWork.Sort((a, b) => (a.ChestPosition - at).sqrMagnitude.CompareTo((b.ChestPosition - at).sqrMagnitude));
            Color ember = KeepLook.Glow(WarFamily.Ember);
            int marked = 0;
            for (int i = 0; i < _strainWork.Count && marked < StrainRules.ChainflareTargets; i++)
            {
                CharacterBase c = _strainWork[i];
                if (c == null || c.IsDead) continue;
                ResonanceSystem.Prime(c, ResonanceState.Kindled);
                Vector3 to = c.ChestPosition;
                if (Game.Fx != null)
                {
                    for (int k = 1; k <= 6; k++)
                    {
                        float t = k / 7f;
                        Game.Fx.FirePuff(Vector3.Lerp(at, to, t) + Vector3.up * Mathf.Sin(t * Mathf.PI) * 1.1f, 0.45f);
                    }
                    Game.Fx.Flash(to, ember, 4f, 6f, 0.25f);
                }
                marked++;
            }
            if (Game.Fx != null) Game.Fx.CrystalBurst(at, ember, 18, 1f);
            _strainWork.Clear();
            CrystalWarSounds.Play(CrystalWarSounds.Clip.Chainflare, at, 0.9f, 1f, 70f);
        }

        /// <summary>30 percent of the crystal bar comes back, in a blue surge from the target into the player.</summary>
        private void Overclock(Vector3 at)
        {
            Abilities a = Game.Abilities;
            if (a != null) a.AddEnergy(StrainRules.OverclockEnergy(a.MaxEnergy));
            Color storm = KeepLook.Glow(WarFamily.Storm);
            if (Game.Fx != null)
            {
                Game.Fx.Sparks(at, Vector3.up * 6f, 30);
                Game.Fx.Flash(at, storm, 6f, 8f, 0.2f);
                if (Game.Player != null)
                {
                    Vector3 chest = Game.Player.ChestPosition;
                    for (int k = 1; k <= 5; k++) Game.Fx.Sparks(Vector3.Lerp(at, chest, k / 6f), Vector3.up * 2f, 6);
                    Game.Fx.Flash(chest, storm, 5f, 5f, 0.3f);
                }
            }
            CrystalWarSounds.Play(CrystalWarSounds.Clip.Overclock, Game.Player != null ? Game.Player.ChestPosition : at, 0.9f, 1f, 40f);
        }

        /// <summary>A singularity opens where the burst landed (at most two at once).</summary>
        private void EventHorizon(Vector3 at)
        {
            _horizons.RemoveAll(h => h == null);
            if (_horizons.Count >= MaxHorizons) return;
            float gun = 0f;
            if (Game.Player != null && Game.Player.Weapons != null && Game.Player.Weapons.Current != null)
            {
                WeaponDef d = NeonSyndicate.Weapons.Get(Game.Player.Weapons.Current.Id);
                if (d != null && d.IsGun) gun = d.Damage * ResonanceRules.BurstMultiplier;
            }
            // Gauntlets, powers and the pet set marks off too, so the hole never hangs on the gun in hand.
            float burstHit = StrainRules.HorizonHit(gun, Abilities.PowerScale) * StrainStrength * ResonatorRules.MarkPower(CoreLevel);
            _horizons.Add(HorizonSingularity.Open(at, Game.Player != null ? Game.Player.gameObject : null, burstHit, transform));
        }

        /// <summary>The name of the Strain that just fired, under the crosshair for a moment.</summary>
        private void DrawStrainFlash(float W, float H)
        {
            if (_flashText == null || Time.unscaledTime > _flashUntil) return;
            float a = Mathf.Clamp01((_flashUntil - Time.unscaledTime) / 0.4f);
            UIKit.Text(new Rect(W * 0.5f - 200f, H * 0.5f + 62f, 400f, 30f), _flashText, 22, new Color(_flashColor.r, _flashColor.g, _flashColor.b, a), TextAnchor.MiddleCenter, FontStyle.Bold);
        }
    }
}
