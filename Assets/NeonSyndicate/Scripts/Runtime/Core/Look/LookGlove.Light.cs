using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// The light of a glove. Every glowing part goes with one strength (GloveGlowRules, told by HandLight.GlowNow): the
    /// family's light in the plates and gaps, and every other glowing skin that hangs on the glove (the crystals of the
    /// cuff, the knuckle stones, the small stones), which get this glove's own copies. With the strength the colour goes
    /// from the deep family colour to nearly white. Round the fist of the player a light without shadows reaches the coat
    /// and the ground, and a thin glint of rays that faces the camera shows the fist from every side.
    /// </summary>
    public sealed partial class LookGlove
    {
        /// <summary>A glowing skin of this glove that came from somewhere else: its copy and the colours it had.</summary>
        private sealed class Own
        {
            public Material From, Copy;
            public readonly Color[] Base = new Color[4];
            public readonly bool[] Has = new bool[4];
        }

        private readonly Material[] _lights = new Material[GloveGlowRules.Zones * 2];
        private readonly Material[] _cuffLights = new Material[GloveGlowRules.Thirds];
        private Material _edgeLight;
        private readonly List<Own> _taken = new List<Own>();
        private readonly List<MeshRenderer> _found = new List<MeshRenderer>();
        private int _takenFor;
        private Light _lamp;
        private GameObject _halo;
        private Material _haloSkin;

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

        /// <summary>The light of the seams and channels of one third of the cuff (0 wrist, 1 middle, 2 elbow): the charge climbs them.</summary>
        private Material CuffLight(int third)
        {
            third = Mathf.Clamp(third, 0, GloveGlowRules.Thirds - 1);
            if (_cuffLights[third] == null) _cuffLights[third] = new Material(_glow) { name = _glow.name + " cuff " + third };
            return _cuffLights[third];
        }

        /// <summary>The thin line of the family's light on the worn edges of the plates: this glove's own copy.</summary>
        private Material EdgeLight()
        {
            if (_edgeLight == null && _glow != null) _edgeLight = new Material(_glow) { name = _glow.name + " edge" };
            return _edgeLight;
        }

        /// <summary>Sets the light of every glowing part for this frame. Kick is the old flare of the arm (0 to 1) and still lifts it a little.</summary>
        private void Shine(float kick)
        {
            if (_glow == null) return;
            bool calm = BattleFx.Calm;
            float eye = Shader.GetGlobalFloat("_LookEye"), time = Time.time;
            GloveGlow g = HandLight.GlowNow(_rig, _left);
            float lift = 0.5f * Mathf.Clamp01(kick) * GloveGlowRules.Awake(g);
            Take();
            for (int i = 0; i < _lights.Length; i++)
            {
                if (_lights[i] == null) continue;
                Paint(_lights[i], _glowBase, _glowHas, GloveGlowRules.Level(i / 2, (i & 1) == 1, g, time, calm) + lift, eye, 1f);
            }
            for (int i = 0; i < _cuffLights.Length; i++) if (_cuffLights[i] != null) Paint(_cuffLights[i], _glowBase, _glowHas, GloveGlowRules.CuffLevel(i, g, time, calm) + lift, eye, 1f);
            // The crystal in the palm, the lit studs, the heart crystal and everything taken go with the back of the hand.
            float hand = GloveGlowRules.Level(GloveGlowRules.Hand, false, g, time, calm) + lift;
            Paint(_glow, _glowBase, _glowHas, hand, eye, 1f);
            if (_edgeLight != null) Paint(_edgeLight, _glowBase, _glowHas, GloveGlowRules.EdgeLevel(hand), eye, 1f);
            for (int i = 0; i < _heartLights.Count; i++) if (_heartLights[i] != null) Paint(_heartLights[i], _glowBase, _glowHas, hand, eye, _heartGlow);
            for (int i = 0; i < _taken.Count; i++) if (_taken[i].Copy != null) Paint(_taken[i].Copy, _taken[i].Base, _taken[i].Has, hand, eye, 1f);
            LookGloveNamed.Shine(_rig, _left, GloveGlowRules.Seen(hand, eye));
            Round(hand, eye);
        }

        /// <summary>True for a light of this glove (its copy, or the copy of a zone).</summary>
        private bool Mine(Material m)
        {
            if (m == null) return false;
            if (m == _glow) return true;
            for (int i = 0; i < _lights.Length; i++) if (_lights[i] == m) return true;
            for (int i = 0; i < _cuffLights.Length; i++) if (_cuffLights[i] == m) return true;
            return m == _edgeLight;
        }

        /// <summary>One glowing skin at a strength: brighter, and from its own deep colour to nearly white.</summary>
        private void Paint(Material m, Color[] from, bool[] has, float level, float eye, float more)
        {
            float white = GloveGlowRules.White(level), shine = GloveGlowRules.Seen(level, eye) * more;
            for (int i = 0; i < GlowNames.Length; i++)
            {
                if (!has[i]) continue;
                Color c = from[i];
                float top = Mathf.Max(c.r, Mathf.Max(c.g, c.b));
                Color pale = new Color(top, top, top, c.a);
                Color lit = Color.Lerp(c, pale, white) * shine;
                lit.a = c.a;
                m.SetColor(GlowNames[i], lit);
            }
        }

        /// <summary>
        /// Finds every glowing skin on the parts of this glove that is not its own light yet (crystals of the cuff, knuckle
        /// stones, small stones) and gives the part this glove's copy, so it can brighten without the crews' crystals. It
        /// looks again only when the parts were built anew.
        /// </summary>
        private void Take()
        {
            int sum = _heart != null ? _heart.GetInstanceID() : 1;
            if (_coreStone != null) sum = sum * 31 + _coreStone.GetInstanceID();
            for (int i = 0; i < _parts.Length; i++) if (_parts[i] != null) sum = sum * 31 + _parts[i].GetInstanceID();
            for (int i = 0; i < _studs.Length; i++) if (_studs[i] != null) sum = sum * 31 + _studs[i].GetInstanceID();
            if (sum == _takenFor) return;
            _takenFor = sum;
            for (int i = 0; i < _parts.Length; i++) TakeFrom(_parts[i]);
            TakeFrom(_heart);
            TakeFrom(_coreStone);
        }

        private void TakeFrom(GameObject part)
        {
            if (part == null) return;
            part.GetComponentsInChildren(true, _found);
            for (int r = 0; r < _found.Count; r++)
            {
                Material[] mats = _found[r].sharedMaterials;
                bool changed = false;
                for (int s = 0; s < mats.Length; s++)
                {
                    Material m = mats[s];
                    if (m == null || Mine(m) || m == _studOff || _heartLights.Contains(m)) continue;
                    Own own = null;
                    for (int i = 0; i < _taken.Count; i++)
                    {
                        if (_taken[i].Copy == m) { own = _taken[i]; break; }
                        if (_taken[i].From == m) { own = _taken[i]; mats[s] = own.Copy; changed = true; break; }
                    }
                    if (own != null) continue;
                    bool glows = false;
                    for (int i = 0; i < GlowNames.Length; i++)
                    {
                        if (!m.HasProperty(GlowNames[i])) continue;
                        Color c = m.GetColor(GlowNames[i]);
                        if (Mathf.Max(c.r, Mathf.Max(c.g, c.b)) > 0.35f) glows = true;
                    }
                    if (!glows) continue;
                    own = new Own { From = m, Copy = new Material(m) { name = m.name + " glove" } };
                    for (int i = 0; i < GlowNames.Length; i++)
                    {
                        own.Has[i] = m.HasProperty(GlowNames[i]);
                        if (own.Has[i]) own.Base[i] = m.GetColor(GlowNames[i]);
                    }
                    _taken.Add(own);
                    mats[s] = own.Copy;
                    changed = true;
                }
                if (changed) _found[r].sharedMaterials = mats;
            }
            _found.Clear();
        }

        /// <summary>
        /// The light round the fist of the player and its glint: off at rest, a reach of 1.5 m in a fight, 3 m at a full
        /// charge and 5 m in a flare. The light has no shadows and goes down with the open eye of the night.
        /// </summary>
        private void Round(float level, float eye)
        {
            PlayerController p = Game.Player;
            float reach = p != null && p.Rig == _rig ? GloveGlowRules.Reach(level) : 0f;
            if (reach <= 0f)
            {
                if (_lamp != null) _lamp.enabled = false;
                if (_halo != null && _halo.activeSelf) _halo.SetActive(false);
                return;
            }
            Color tone = GemLight((WarFamily)Mathf.Clamp(_family, 0, 3));
            float white = GloveGlowRules.White(level);
            // Well out of the fist and away from his body: close to it the light would burn white patches into the coat.
            Vector3 fist = _hand.position, off = fist - p.transform.position;
            off.y = 0f;
            Vector3 at = fist + (off.sqrMagnitude > 1e-4f ? off.normalized : p.transform.right) * (GloveGlowRules.LampOut * _scale) + Vector3.down * (GloveGlowRules.LampDown * _scale);
            if (_lamp == null)
            {
                GameObject go = new GameObject("Look glove light");
                go.transform.SetParent(_hand, false);
                _lamp = go.AddComponent<Light>();
                _lamp.type = LightType.Point;
                _lamp.shadows = LightShadows.None;
            }
            _lamp.enabled = true;
            _lamp.transform.position = at;
            _lamp.range = reach * _scale;
            _lamp.color = Color.Lerp(tone, Color.white, white * 0.45f);
            _lamp.intensity = GloveGlowRules.Lamp(level, eye) * BattleFx.OwnLight * (_family == (int)WarFamily.Void ? 0.8f : 1f);
            Transform cam = Game.Cam != null ? Game.Cam.transform : null;
            if (cam == null) return;
            if (_halo == null)
            {
                _haloSkin = Mats.SpriteMat("Look glove glint", tone, HandLight.GlintMap());
                _halo = Shapes.MeshObject("Look glove glint", HandLight.GlintMesh(), new[] { _haloSkin }, _hand, false);
                _halo.layer = _hand.gameObject.layer;
            }
            if (!_halo.activeSelf) _halo.SetActive(true);
            float wide = GloveGlowRules.Halo(level) * _scale;
            Vector3 toEye = (cam.position - fist).normalized;
            // It stands a hand's breadth towards the eye, so the fist does not cut it in two, and turns slowly.
            _halo.transform.SetPositionAndRotation(fist + toEye * (0.07f * _scale), Quaternion.LookRotation(-toEye, cam.up) * Quaternion.AngleAxis(20f + Time.time * 14f, Vector3.forward));
            Vector3 parent = _hand.lossyScale;
            _halo.transform.localScale = new Vector3(wide / Mathf.Max(1e-4f, Mathf.Abs(parent.x)), wide / Mathf.Max(1e-4f, Mathf.Abs(parent.y)), wide / Mathf.Max(1e-4f, Mathf.Abs(parent.z)));
            Color glint = Color.Lerp(tone, Color.white, white * 0.6f);
            glint.a = Mathf.Lerp(0.55f, 0.95f, white) * Mathf.Pow(Mathf.Max(1f, eye), -0.3f);
            _haloSkin.color = glint;
        }

        private void DropLights()
        {
            for (int i = 0; i < _lights.Length; i++)
            {
                if (_lights[i] != null) Object.Destroy(_lights[i]);
                _lights[i] = null;
            }
            for (int i = 0; i < _cuffLights.Length; i++)
            {
                if (_cuffLights[i] != null) Object.Destroy(_cuffLights[i]);
                _cuffLights[i] = null;
            }
            if (_edgeLight != null) Object.Destroy(_edgeLight);
            _edgeLight = null;
            for (int i = 0; i < _taken.Count; i++) if (_taken[i].Copy != null) Object.Destroy(_taken[i].Copy);
            _taken.Clear();
            _takenFor = 0;
            if (_lamp != null) Object.Destroy(_lamp.gameObject);
            if (_halo != null) Object.Destroy(_halo);
            if (_haloSkin != null) Object.Destroy(_haloSkin);
            _lamp = null; _halo = null; _haloSkin = null;
        }
    }
}
