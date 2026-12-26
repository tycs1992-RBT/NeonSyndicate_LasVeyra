using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// The light of a glove: one copy of the family's light for the finger plates, the back of the hand and the cuff, and one
    /// each for the gaps between their plates (slot "gap"), so that the light can climb from the knuckles to the elbow.
    /// GloveGlowRules says how bright each is; HandLight.GlowNow says what his hands do.
    /// </summary>
    public sealed partial class LookGlove
    {
        private readonly Material[] _lights = new Material[GloveGlowRules.Zones * 2];

        /// <summary>The place of a piece on the arm for the light.</summary>
        private static int ZoneOf(GlovePiece p)
        {
            return p.Bone == GloveBone.Finger ? GloveGlowRules.Fingers : p.Bone == GloveBone.Forearm ? GloveGlowRules.Cuff : GloveGlowRules.Hand;
        }

        /// <summary>The light of the plates of a piece, or of the gaps between them: this glove's own copy.</summary>
        private Material LightOf(GlovePiece p, bool gap)
        {
            if (_glow == null) return null;
            int i = ZoneOf(p) * 2 + (gap ? 1 : 0);
            if (_lights[i] == null) _lights[i] = new Material(_glow) { name = _glow.name + (gap ? " gap " : " zone ") + ZoneOf(p) };
            return _lights[i];
        }

        /// <summary>Sets the light of every zone for this frame. Kick is the old flare of the arm (0 to 1) and still lifts it.</summary>
        private void Shine(float kick)
        {
            if (_glow == null) return;
            bool calm = BattleFx.Calm;
            float eye = Shader.GetGlobalFloat("_LookEye"), time = Time.time;
            GloveGlow g = HandLight.GlowNow(_rig, _left);
            float floor = 1f + Flare * 0.5f * Mathf.Clamp01(kick) * GloveGlowRules.Awake(g);
            for (int i = 0; i < _lights.Length; i++)
            {
                if (_lights[i] == null) continue;
                Paint(_lights[i], GloveGlowRules.Seen(Mathf.Max(floor, GloveGlowRules.Shine(GloveGlowRules.Level(i / 2, (i & 1) == 1, g, time, calm))), eye));
            }
            // The crystal in the palm goes with the back of the hand.
            Paint(_glow, GloveGlowRules.Seen(Mathf.Max(floor, GloveGlowRules.Shine(GloveGlowRules.Level(GloveGlowRules.Hand, false, g, time, calm))), eye));
        }

        private void Paint(Material m, float shine)
        {
            for (int i = 0; i < GlowNames.Length; i++) if (_glowHas[i]) m.SetColor(GlowNames[i], _glowBase[i] * shine);
        }

        private void DropLights()
        {
            for (int i = 0; i < _lights.Length; i++)
            {
                if (_lights[i] != null) Object.Destroy(_lights[i]);
                _lights[i] = null;
            }
        }
    }
}
