using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace NeonSyndicate
{
    /// <summary>
    /// What an enemy aims at while Afterimage runs: a body without a skeleton or a collider that nothing can hurt. It is a
    /// CharacterBase only so that an enemy can hold it as its target.
    /// </summary>
    public sealed class DecoyBody : CharacterBase
    {
        public override Vector3 Velocity { get { return Vector3.zero; } }
        protected override void OnBeforeRagdoll() { }
        protected override void OnAfterRagdoll() { }

        /// <summary>Gives the decoy a chest to aim at and health that never drops.</summary>
        public void Prepare()
        {
            DisplayName = "The image of Malik";
            GameObject chest = new GameObject("Chest");
            chest.transform.SetParent(transform, false);
            chest.transform.localPosition = Vector3.up * 1.25f;
            AimAnchor = chest.transform;
            Health = gameObject.AddComponent<CharacterHealth>();
            Health.MaxHealth = 1000f;
            Health.Health = 1000f;
            Health.Invulnerable = true;
        }
    }

    /// <summary>
    /// Afterimage (Void, Mirage Step): the player's own shape stays where the step began, enemies turn on it,
    /// and after three seconds it bursts, hurts what stands close and leaves it Unmoored. Glass Twin (Glass, a slipped
    /// blow) is the same body in clear glass, stands for a shorter time and leaves Glassbound. Police and wild creatures
    /// are not fooled, nor are the fighters of a finite encounter, who follow their own script.
    /// </summary>
    public sealed partial class StrainWorks
    {
        private const int DecoyParts = 6;
        private DecoyBody _decoy;
        private readonly MeshFilter[] _decoyMesh = new MeshFilter[DecoyParts];
        private readonly MeshRenderer[] _decoyDraw = new MeshRenderer[DecoyParts];
        private readonly Mesh[] _decoyBaked = new Mesh[DecoyParts];
        private readonly List<SkinnedMeshRenderer> _skins = new List<SkinnedMeshRenderer>();
        private readonly List<NpcController> _lured = new List<NpcController>();
        private Material _decoySkin;
        private Light _decoyLight;
        private float _decoyLeft, _decoyScan, _decoyPuff, _decoyFull = 1f;
        private WarFamily _decoyOf = WarFamily.Void;

        /// <summary>Afterimage: the decoy stands up at a point in the player's pose (also the debug button).</summary>
        public void RaiseDecoy(PlayerController p, Vector3 at)
        {
            RaiseDecoy(p, at, WarFamily.Void, StrainMoreRules.DecoySeconds);
            _war.StrainFired(StrainRules.Afterimage);
        }

        /// <summary>The light of the decoy's body: violet smoke for the Void, clear ice for Glass.</summary>
        private static Color DecoyTint(WarFamily f)
        {
            return f == WarFamily.Glass ? new Color(0.45f, 0.86f, 0.95f, 0.6f) : new Color(0.62f, 0.34f, 1f, 0.6f);
        }

        /// <summary>A decoy of one family stands up for some seconds. One stands at a time: an older one bursts first.</summary>
        private void RaiseDecoy(PlayerController p, Vector3 at, WarFamily family, float seconds)
        {
            if (_decoyLeft > 0f) EndDecoy(true);
            if (_decoy == null) BuildDecoy();
            _decoyOf = family;
            _decoyFull = Mathf.Max(0.5f, seconds);
            Vector3 shift = at - p.transform.position;
            _decoy.transform.SetPositionAndRotation(at, p.transform.rotation);
            _skins.Clear();
            p.GetComponentsInChildren(false, _skins);
            int used = 0;
            for (int i = 0; i < _skins.Count && used < DecoyParts; i++) if (_skins[i].enabled) used += Bake(_skins[i], used, shift);
            if (used == 0 && p.Rig != null) used += Bake(p.Rig.Body, 0, shift);
            _skins.Clear();
            for (int i = 0; i < DecoyParts; i++) _decoyDraw[i].enabled = i < used;
            _decoy.gameObject.SetActive(true);
            _decoyLeft = _decoyFull;
            _decoyScan = 0f;
            _decoyPuff = 0f;
            Color dark = KeepLook.Glow(family);
            _decoyLight.color = dark;
            if (Game.Fx != null)
            {
                Game.Fx.Flash(at + Vector3.up, dark, Calm ? 3f : 6f, 7f, 0.3f);
                if (family == WarFamily.Glass) Game.Fx.GlassBurst(at + Vector3.up, dark, Calm ? 6 : 16);
                else Game.Fx.ShadowBurst(at + Vector3.up, dark, Calm ? 6 : 14, 0.7f);
            }
            StrainSounds.Play(StrainSounds.Clip.DecoyRise, at + Vector3.up, 0.9f, family == WarFamily.Glass ? 1.35f : 1f, 60f);
        }

        private void BuildDecoy()
        {
            GameObject go = new GameObject("Afterimage decoy");
            go.transform.SetParent(transform, false);
            _decoy = go.AddComponent<DecoyBody>();
            _decoy.Prepare();
            _decoySkin = Mats.Additive("Afterimage decoy", DecoyTint(WarFamily.Void), null);
            for (int i = 0; i < DecoyParts; i++)
            {
                GameObject part = new GameObject("Shape " + i);
                part.transform.SetParent(go.transform, false);
                _decoyBaked[i] = new Mesh { name = "Afterimage decoy " + i };
                _decoyBaked[i].MarkDynamic();
                _decoyMesh[i] = part.AddComponent<MeshFilter>();
                _decoyMesh[i].sharedMesh = _decoyBaked[i];
                _decoyDraw[i] = part.AddComponent<MeshRenderer>();
                _decoyDraw[i].shadowCastingMode = ShadowCastingMode.Off;
                _decoyDraw[i].receiveShadows = false;
            }
            GameObject lamp = new GameObject("Light");
            lamp.transform.SetParent(go.transform, false);
            lamp.transform.localPosition = Vector3.up * 1.2f;
            _decoyLight = lamp.AddComponent<Light>();
            _decoyLight.type = LightType.Point;
            _decoyLight.color = KeepLook.Glow(WarFamily.Void);
            _decoyLight.range = 6f;
            _decoyLight.shadows = LightShadows.None;
            go.SetActive(false);
        }

        /// <summary>Freezes one skinned part of the player into the decoy. Returns 1 when it worked.</summary>
        private int Bake(SkinnedMeshRenderer skin, int part, Vector3 shift)
        {
            if (skin == null || skin.sharedMesh == null) return 0;
            // Without its scale: the shape then stands right at scale one, whatever the imported skeleton is scaled by.
            skin.BakeMesh(_decoyBaked[part], false);
            Transform t = _decoyDraw[part].transform;
            t.SetPositionAndRotation(skin.transform.position + shift, skin.transform.rotation);
            int subs = Mathf.Max(1, skin.sharedMesh.subMeshCount);
            if (_decoyDraw[part].sharedMaterials.Length != subs || _decoyDraw[part].sharedMaterial != _decoySkin)
            {
                Material[] all = new Material[subs];
                for (int i = 0; i < subs; i++) all[i] = _decoySkin;
                _decoyDraw[part].sharedMaterials = all;
            }
            return 1;
        }

        private void TickDecoy(float dt)
        {
            if (_decoyLeft <= 0f || _decoy == null) return;
            _decoyLeft -= dt;
            float t = Mathf.Clamp01(1f - _decoyLeft / _decoyFull);
            // It flickers slowly, then faster and brighter: the burst can be read before it comes.
            float beat = 0.5f + 0.5f * Mathf.Sin(Time.time * Mathf.Lerp(6f, 26f, t * t));
            _decoyLight.intensity = (1.2f + 2.6f * t) * (0.6f + 0.4f * beat);
            Color full = DecoyTint(_decoyOf) * (0.55f + 0.35f * beat + 0.5f * t);
            _decoySkin.color = full;
            if (_decoySkin.HasProperty("_TintColor")) _decoySkin.SetColor("_TintColor", full);
            _decoyPuff -= dt;
            if (_decoyPuff <= 0f && Game.Fx != null)
            {
                _decoyPuff = Calm ? 0.3f : 0.12f;
                Vector3 puff = _decoy.transform.position + Vector3.up * Random.Range(0.2f, 1.7f);
                if (_decoyOf == WarFamily.Glass) Game.Fx.CrystalBurst(puff, KeepLook.Glow(WarFamily.Glass), 2, 0.5f);
                else Game.Fx.Smoke(puff, Vector3.up * 0.6f, 0.35f, 0.7f);
            }
            _decoyScan -= dt;
            if (_decoyScan <= 0f) { _decoyScan = 0.2f; Lure(); }
            if (_decoyLeft <= 0f) EndDecoy(true);
        }

        /// <summary>Enemies and gang members who hunt the player hunt the decoy instead.</summary>
        private void Lure()
        {
            PlayerController p = Game.Player;
            if (p == null) return;
            Vector3 at = _decoy.transform.position;
            for (int i = 0; i < NpcController.All.Count; i++)
            {
                NpcController n = NpcController.All[i];
                if (n == null || n.IsDead || n.IsCreature || n.NeverHarmed || n.EncounterRole != null || (n.Role != NpcRole.Enemy && n.Role != NpcRole.Gang) || !n.IsHostileToPlayer) continue;
                if (n.Target != p || (n.transform.position - at).sqrMagnitude > StrainMoreRules.DecoyPull * StrainMoreRules.DecoyPull) continue;
                n.Target = _decoy;
                if (!_lured.Contains(n)) _lured.Add(n);
            }
        }

        /// <summary>Everyone looks at the player again; with burst the decoy goes up in a flash that leaves its family's mark.</summary>
        private void EndDecoy(bool burst)
        {
            _decoyLeft = 0f;
            if (_decoy == null) return;
            for (int i = 0; i < _lured.Count; i++) if (_lured[i] != null && _lured[i].Target == _decoy) _lured[i].Target = Game.Player;
            _lured.Clear();
            bool stood = _decoy.gameObject.activeSelf;
            _decoy.gameObject.SetActive(false);
            PlayerController p = Game.Player;
            if (!burst || !stood || p == null) return;
            Vector3 feet = _decoy.transform.position, at = feet + Vector3.up;
            bool glass = _decoyOf == WarFamily.Glass;
            ResonanceState mark = glass ? ResonanceState.Glassbound : ResonanceState.Unmoored;
            Color dark = KeepLook.Glow(_decoyOf);
            if (Game.Fx != null)
            {
                if (glass) Game.Fx.GlassBurst(at, dark, Calm ? 16 : 50);
                else Game.Fx.ShadowBurst(at, dark, Calm ? 12 : 34, 1.4f);
                Game.Fx.CrystalBurst(at, dark, Calm ? 12 : 34, 1.8f);
                Game.Fx.GroundDust(feet, 2.4f, Calm ? 6 : 14);
                Game.Fx.Flash(at, dark, Calm ? 5f : 10f, 13f, 0.35f);
            }
            LookPower.Burst(feet, at, mark, 1.4f);
            StrainSounds.Play(glass ? StrainSounds.Clip.GlassBurst : StrainSounds.Clip.DecoyBurst, at, 1f, 1f, 110f);
            if (Game.Cam != null) Game.Cam.Shake(Calm ? 0.12f : 0.25f);
            _foes.Clear();
            _foes.AddRange(LootCombat.FoesAround(at, StrainMoreRules.DecoyBurst, p.gameObject));
            for (int i = 0; i < _foes.Count; i++)
            {
                CharacterBase c = _foes[i];
                if (c == null || c.IsDead || c.NeverHarmed) continue;
                c.Health.TakeDamage(DamageInfo.Make(Hit(StrainMoreRules.DecoyDamage), c.ChestPosition, c.ChestPosition - at, p.gameObject, DamageType.Power));
                if (c.IsDead) continue;
                // Glass Twin follows the rule of the battle's Strains: an enemy keeps the mark it carries.
                if (glass) Leave(c, mark);
                else ResonanceSystem.Prime(c, mark);
            }
            _foes.Clear();
        }
    }
}
