using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// What his hands do right now, for the light of his gloves (GloveGlowRules): the charge of a fist, the last blow that
    /// went out, the last move. HandFx tells it; LookGlove asks for it every frame.
    /// </summary>
    public static partial class HandLight
    {
        private static float _glowCharge, _glowChargeAt = -99f, _glowHitAt = -99f, _glowMoveAt = -99f, _glowDebugAmount;
        private static int _glowDebug = -1;
        private static EchoHand _armDebug;
        private static float _armDebugFrom, _armDebugUntil, _armDebugFar, _armDebugSize;

        private static Texture2D _glintMap;
        private static Mesh _glintMesh;

        /// <summary>
        /// The picture of the glint round a fist: a small hard heart and thin rays (four long, four short), clear between
        /// them, so it reads as light that leaves a crystal and never as a ball. White; the skin gives it the family's colour.
        /// </summary>
        public static Texture2D GlintMap()
        {
            if (_glintMap != null) return _glintMap;
            const int N = 128;
            Color32[] px = new Color32[N * N];
            for (int y = 0; y < N; y++)
            {
                for (int x = 0; x < N; x++)
                {
                    float u = (x + 0.5f) / N * 2f - 1f, v = (y + 0.5f) / N * 2f - 1f;
                    px[y * N + x] = new Color32(255, 255, 255, (byte)(255f * HandLightRules.Glint(u, v)));
                }
            }
            _glintMap = new Texture2D(N, N, TextureFormat.RGBA32, true) { name = "Look glove glint", wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.DontSave };
            _glintMap.SetPixels32(px);
            _glintMap.Apply(true, true);
            return _glintMap;
        }

        /// <summary>A flat piece one unit wide that looks along -z, seen from both sides.</summary>
        public static Mesh GlintMesh()
        {
            if (_glintMesh != null) return _glintMesh;
            _glintMesh = new Mesh { name = "Look glove glint", hideFlags = HideFlags.DontSave };
            _glintMesh.SetVertices(new[] { new Vector3(-0.5f, -0.5f, 0f), new Vector3(-0.5f, 0.5f, 0f), new Vector3(0.5f, 0.5f, 0f), new Vector3(0.5f, -0.5f, 0f) });
            _glintMesh.SetUVs(0, new[] { new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(1f, 0f) });
            _glintMesh.SetColors(new[] { Color.white, Color.white, Color.white, Color.white });
            _glintMesh.SetNormals(new[] { Vector3.back, Vector3.back, Vector3.back, Vector3.back });
            _glintMesh.SetTriangles(new[] { 0, 1, 2, 0, 2, 3, 0, 2, 1, 0, 3, 2 }, 0);
            _glintMesh.RecalculateBounds();
            return _glintMesh;
        }

        private static void ResetGlow()
        {
            _glowCharge = 0f; _glowChargeAt = -99f; _glowHitAt = -99f; _glowMoveAt = -99f; _glowDebug = -1; _glowDebugAmount = 0f; _armDebug = null; _glintMap = null; _glintMesh = null;
        }

        /// <summary>Every frame while a blow is charged (share 0 to 1): the light climbs up his arm.</summary>
        public static void GlowCharge(float share)
        {
            _glowCharge = Mathf.Clamp01(share);
            _glowChargeAt = _glowMoveAt = Time.time;
        }

        /// <summary>He moved a hand (any hand move began): the gloves stay awake.</summary>
        public static void GlowMove() { _glowMoveAt = Time.time; }

        /// <summary>A blow of his hands went out or landed: the gloves flare and the light runs back up the arm.</summary>
        public static void GlowHit() { _glowHitAt = _glowMoveAt = Time.time; }

        /// <summary>What the glove on this arm of this body is told now. Only the player's gloves live; all others rest.</summary>
        public static GloveGlow GlowNow(HumanoidRig rig, bool left)
        {
            PlayerController p = Game.Player;
            if (p == null || rig == null || p.Rig != rig) return GloveGlow.AtRest;
            switch (_glowDebug)
            {
                case 0: return GloveGlow.AtRest;
                case 1: return new GloveGlow(true, 0f, 99f, 0f);
                case 2: return new GloveGlow(true, _glowDebugAmount, 99f, 0f) { Second = left };
                case 3: return new GloveGlow(true, 0f, _glowDebugAmount * (GloveGlowRules.FlareSeconds + GloveGlowRules.BackSeconds), 0f);
                case 4: return new GloveGlow(false, 0f, 99f, _glowDebugAmount * GloveGlowRules.FadeSeconds);
            }
            float now = Time.time;
            PlayerCombat c = p.Combat;
            bool fight = !p.IsDead && (CombatDirector.InCombat || (c != null && (c.LockTarget != null || c.State == PlayerCombat.Phase.Attacking)));
            if (fight) _glowMoveAt = now;
            float charge = now - _glowChargeAt < 0.1f ? _glowCharge : 0f;
            // Both cuffs climb with a charge; the left one, which does not charge, at 70 percent of the brightness.
            return new GloveGlow(fight, charge, now - _glowHitAt, now - _glowMoveAt) { Second = left };
        }

        /// <summary>
        /// For a look at the light of his gloves, held until the next call: state 0 rest, 1 in a fight, 2 charging (amount 0
        /// to 1, 0.5 is half), 3 a blow (amount 0 the flare at its peak, held; up to 1 on its way back), 4
        /// after the fight (amount 0 to 1 of the two seconds of the fade), 5 one live blow now, -1 the live game again.
        /// </summary>
        public static void DebugGlow(int state, float amount)
        {
            _glowDebugAmount = Mathf.Clamp01(amount);
            if (state == 5) { _glowDebug = -1; GlowHit(); return; }
            _glowDebug = state >= 0 && state <= 4 ? state : -1;
        }

        /// <summary>
        /// For a look at the arm of light: an open hand of a family (0 Ember, 1 Storm, 2 Void, 3 Glass) grows out of his
        /// right fist in 0.6 s, stands so many metres ahead of him on its arm for the seconds, then breaks from the
        /// fingertips to the wrist while the arm is drawn back into his fist. He may walk and turn meanwhile.
        /// </summary>
        public static void DebugArm(int family, float seconds, float metres = 2.5f, float size = 1.4f)
        {
            if (Game.Player == null) return;
            if (_armDebug != null) _armDebug.Break(Vector3.zero);
            _armDebug = Lead(HandShape.Palm, false, new HandTone((WarFamily)Mathf.Clamp(family, 0, 3), 3, false));
            _armDebugFrom = Time.time; _armDebugUntil = Time.time + Mathf.Max(0.7f, seconds); _armDebugFar = Mathf.Max(0.3f, metres); _armDebugSize = Mathf.Max(0.2f, size);
        }

        /// <summary>Leads the hand of DebugArm; called once a frame before the hands are placed.</summary>
        private static void DebugArmTick(float now)
        {
            if (_armDebug == null) return;
            PlayerController p = Game.Player;
            if (p == null || !_armDebug.Live || now >= _armDebugUntil)
            {
                _armDebug.Break(Vector3.zero);
                _armDebug = null;
                return;
            }
            Transform t = p.transform;
            Vector3 at = p.ChestPosition + t.forward * _armDebugFar + t.right * 0.8f + Vector3.up * 0.3f;
            _armDebug.Set(at, Quaternion.LookRotation(t.forward, Vector3.up), _armDebugSize, Mathf.Clamp01((now - _armDebugFrom) / 0.6f));
        }
    }
}
