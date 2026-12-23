using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// Tidemend (Glass, Canal Mend): a ring of glass water runs out from the player, turns enemies within eight metres to
    /// Glassbound, and the pet at his side heals while the mend runs.
    /// </summary>
    public sealed partial class StrainWorks
    {
        private GameObject _tide;
        private float _tideLeft, _tideGrow = 1f, _tideSpark;

        /// <summary>The tide runs out once (also the debug button).</summary>
        public void RaiseTide(PlayerController p)
        {
            Color glass = KeepLook.Glow(WarFamily.Glass);
            Vector3 at = p.transform.position;
            _tideLeft = StrainMoreRules.TideSeconds;
            _tideSpark = 0f;
            _tideGrow = 0f;
            if (_tide == null)
            {
                MeshBuilder m = new MeshBuilder(1);
                KeepGeometry.TideRing(m, 40);
                _tide = Shapes.MeshObject("Tidemend ring", m.ToMesh("Tidemend ring"), new[] { KeepLook.Veil(glass, LookMats.On ? 0.16f : 0.55f) }, transform, false);
                // The look: a thin curtain with a bright line running along the ground.
                if (LookMats.On) Shapes.MeshObject("Tidemend line", MarkFusionLook.Ring, new[] { MarkFusionLook.Lit(LookPower.Light("glass"), 1.6f) }, _tide.transform, false);
            }
            _tide.transform.position = at + Vector3.up * 0.12f;
            _tide.transform.localScale = new Vector3(0.1f, 1f, 0.1f);
            _tide.SetActive(true);
            ResonanceSystem.PrimeAround(at, StrainMoreRules.TideRadius, StrainMoreRules.TideTargets, ResonanceState.Glassbound, false);
            if (Game.Fx != null)
            {
                Game.Fx.Flash(at + Vector3.up, glass, Calm ? 3f : 6f, 10f, 0.4f);
                _foes.Clear();
                _foes.AddRange(LootCombat.FoesAround(at, StrainMoreRules.TideRadius, p.gameObject));
                for (int i = 0; i < _foes.Count && i < StrainMoreRules.TideTargets; i++) Game.Fx.GlassBurst(_foes[i].ChestPosition, glass, Calm ? 6 : 16);
                _foes.Clear();
            }
            StrainSounds.Play(StrainSounds.Clip.Tide, at + Vector3.up, 0.9f, 1f, 70f);
            _war.StrainFired(StrainRules.Tidemend);
        }

        private void TickTide(float dt)
        {
            if (_tide != null && _tide.activeSelf)
            {
                _tideGrow += dt / 0.7f;
                float r = StrainMoreRules.TideRadius * Mathf.Sqrt(Mathf.Clamp01(_tideGrow));
                _tide.transform.localScale = new Vector3(r, Mathf.Max(0.05f, 1.4f * (1f - _tideGrow)), r);
                if (_tideGrow >= 1f) _tide.SetActive(false);
            }
            if (_tideLeft <= 0f) return;
            _tideLeft -= dt;
            CompanionRecord pet = Game.Bonds != null ? Game.Bonds.Active : null;
            if (pet == null || pet.State == (int)CompanionState.Downed || pet.State == (int)CompanionState.Fused) return;
            pet.Health01 = Mathf.Min(1f, pet.Health01 + StrainMoreRules.TidePetShare * _war.StrainStrength * dt / StrainMoreRules.TideSeconds);
            Transform body = Game.Bonds.ActiveBody;
            _tideSpark -= dt;
            if (body == null || _tideSpark > 0f || Game.Fx == null) return;
            _tideSpark = 0.35f;
            Game.Fx.CrystalBurst(body.position + Vector3.up * 0.8f, KeepLook.Glow(WarFamily.Glass), Calm ? 4 : 10, 0.6f);
        }
    }
}
