using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// The worn Artifact as he sees it: small, floating behind the wrist of his main hand. It turns slowly, swells and lights
    /// up when it does something, and beats like a heart while the next heavy blow will burst (Kiln Heart). It hangs on the
    /// bone, so it follows every pose by itself.
    /// </summary>
    public sealed partial class ArtifactEffects
    {
        /// <summary>The small model is 6 cm wide; seen from behind his back that is little, so it is worn a third larger.</summary>
        private const float CharmSize = 1.35f;
        /// <summary>
        /// Where it floats, on the forearm of a body of normal size (the arm points along -y, +x is the back of the hand, -z the
        /// side of the little finger, which he turns to the camera). Measured against the parts of all twelve forms: the shield
        /// and the maul fill the first spot, so with them it floats behind the hand.
        /// </summary>
        private static readonly Vector3 CharmSpot = new Vector3(0.060f, -0.170f, -0.135f), CharmLow = new Vector3(0.055f, -0.310f, -0.058f);

        private GameObject _charm;
        private int _charmId = -1;
        private float _pulse, _charmTurn;
        private bool _justWorn;
        private Vector3 _charmHere;

        /// <summary>It answers: 0.3 a small beat, 1 the whole light. The light is the one of the gauntlet on that arm.</summary>
        private void Pulse(float power)
        {
            _pulse = Mathf.Max(_pulse, Mathf.Clamp01(power));
            if (power < 0.75f || Game.Player == null) return;
            LookArms arms = LookArms.Of(Game.Player);
            if (arms != null) arms.Kick(BattleFx.Calm ? 0.35f : 0.8f);
        }

        /// <summary>He put one on. It is shown in the next frame that runs: the page he did it on may still be open.</summary>
        internal static void NoteWorn() { if (Instance != null) Instance._justWorn = true; }

        /// <summary>Where the small one floats now, or his wrist when there is none.</summary>
        private Vector3 CharmAt(PlayerController p)
        {
            if (_charm != null) return _charm.transform.position;
            return p.Rig != null && p.Rig.HandR != null ? p.Rig.HandR.position : p.ChestPosition;
        }

        private void DropCharm()
        {
            if (_charm != null) Destroy(_charm);
            _charm = null;
            _charmId = -1;
            _pulse = 0f;
        }

        private void StepCharm(PlayerController p, float dt)
        {
            HumanoidRig rig = p.Rig;
            // Without an arm there is nothing to hang it on; it is made again with the new body.
            if (_worn < 0 || rig == null || rig.ForearmR == null)
            {
                if (_charm != null || _charmId >= 0) DropCharm();
                return;
            }
            if (_charm == null || _charmId != _worn || _charm.transform.parent != rig.ForearmR) HangCharm(rig);
            if (_justWorn && dt > 0f)
            {
                _justWorn = false;
                WarFamily f = ArtifactRules.Family(_worn);
                Pulse(1f);
                BattleFx.Inward(f, CharmAt(p), 0.9f, BattleFx.Calm ? 6 : 16, 0.07f);
                ArmSounds.Play(ArmSounds.Clip.Grow, p.ChestPosition, 0.7f, 0.85f, 30f);
            }
            bool seen = Game.Cam == null || !Game.Cam.IsFirstPerson;
            if (_charm.activeSelf != seen) _charm.SetActive(seen);
            _pulse = Mathf.MoveTowards(_pulse, 0f, dt * 1.6f);
            if (!seen) return;
            float beat = KilnReady ? 0.30f + 0.18f * Mathf.Sin(Time.time * 7.5f) : _worn == ArtifactRules.HordeCrown ? 0.035f * _row : 0f;
            _charmTurn = Mathf.Repeat(_charmTurn + dt * (38f + 520f * _pulse), 360f);
            ArmKind main = Gauntlets.Main;
            Vector3 spot = main == ArmKind.Glass || main == ArmKind.EmberMaul ? CharmLow : CharmSpot;
            _charmHere = Vector3.Lerp(_charmHere, spot, 1f - Mathf.Exp(-8f * dt));
            float scale = Mathf.Max(0.3f, rig.Scale) / LookArmRules.MadeFor;
            Transform t = _charm.transform;
            t.localPosition = (_charmHere + new Vector3(0.006f * Mathf.Sin(Time.time * 1.9f), 0.010f * Mathf.Sin(Time.time * 1.3f), 0f)) * scale;
            t.localRotation = Quaternion.Euler(0f, _charmTurn, 0f);
            t.localScale = Vector3.one * (CharmSize * scale * (1f + Mathf.Max(beat, 0.85f * _pulse)));
        }

        private void HangCharm(HumanoidRig rig)
        {
            DropCharm();
            _charmId = _worn;
            _charm = ArtifactLook.Charm(_worn);
            _charm.transform.SetParent(rig.ForearmR, false);
            _charmHere = CharmSpot;
            Dress(_charm.transform, rig.ForearmR.gameObject.layer);
        }

        /// <summary>It is drawn where his body is drawn.</summary>
        private static void Dress(Transform t, int layer)
        {
            t.gameObject.layer = layer;
            for (int i = 0; i < t.childCount; i++) Dress(t.GetChild(i), layer);
        }
    }
}
