using UnityEngine;
using UnityEngine.Rendering;

namespace NeonSyndicate
{
    /// <summary>
    /// Gives shots and beams the colour of the gun's element (or the crystal's own colour): a bright head, a soft tail that
    /// reads on a sunlit street, and tinted beam materials. Everything is built once per pooled body and only recoloured.
    /// </summary>
    public static class LookGunTint
    {
        /// <summary>Colours a pooled projectile for its new flight. Called after it was placed at the muzzle.</summary>
        public static void Dress(CrystalPooledVisual body, CrystalShotKind kind, CrystalShotSpec spec)
        {
            if (body == null || body.Go == null || spec == null) return;
            try { Put(body, kind, spec); }
            catch (System.Exception e) { LookGunFx.Failed("the glow of a shot", e); }
        }

        private static void Put(CrystalPooledVisual body, CrystalShotKind kind, CrystalShotSpec spec)
        {
            LookShotGlow g = body.Go.GetComponent<LookShotGlow>();
            if (!LookMats.On)
            {
                if (g != null) g.Hide();
                return;
            }
            if (g == null)
            {
                g = body.Go.AddComponent<LookShotGlow>();
                g.Build(kind);
            }
            g.Dress(LookGunRules.ShotColor(spec.Element, spec.Behavior), spec.Element != Element.None, spec.Concentrated ? 1.35f : 1f);
        }

        /// <summary>The material of a beam's core or sleeve in the element's colour.</summary>
        public static Material BeamMaterial(CrystalBehavior b, Element e, bool core)
        {
            Material plain = CrystalFocusModels.BeamMaterial(b, core);
            if (e == Element.None || !LookMats.On || plain == null) return plain;
            Color c = LookGunRules.ElementColor(e);
            return LookGunFx.Glow(core ? Color.Lerp(c, Color.white, 0.58f) : c, 4, Tex.LookGunTail());
        }

        /// <summary>The soft glow where a beam starts and ends in the element's colour.</summary>
        public static Material BeamGlow(CrystalBehavior b, Element e)
        {
            if (e == Element.None || !LookMats.On) return CrystalFocusModels.BeamGlowMaterial(b);
            return LookGunFx.Glow(LookGunRules.ElementColor(e) * 0.7f, 5, Tex.SoftDot());
        }
    }

    /// <summary>The bright head and the soft tail on one pooled projectile.</summary>
    public sealed class LookShotGlow : MonoBehaviour
    {
        private TrailRenderer _tail;
        private Transform _head;
        private MeshRenderer _headR;
        private MeshRenderer[] _body;
        private MaterialPropertyBlock _block;
        private float _width, _size;
        private Color _shown = Color.clear;

        /// <summary>Builds head and tail for one kind of shot (once per pooled body).</summary>
        public void Build(CrystalShotKind kind)
        {
            float time;
            switch (kind)
            {
                case CrystalShotKind.FanShard: _width = 0.055f; _size = 0.20f; time = 0.075f; break;
                case CrystalShotKind.Disc: _width = 0.11f; _size = 0.42f; time = 0.17f; break;
                case CrystalShotKind.Orb: _width = 0.20f; _size = 0.62f; time = 0.24f; break;
                case CrystalShotKind.ChoirShard: _width = 0.065f; _size = 0.24f; time = 0.15f; break;
                default: _width = 0.07f; _size = 0.26f; time = 0.09f; break;
            }
            // A body with moving parts keeps its own light control.
            _body = GetComponent<CrystalFocusRig>() == null ? GetComponentsInChildren<MeshRenderer>(true) : null;
            _block = new MaterialPropertyBlock();
            GameObject tail = new GameObject("Look Tail");
            tail.transform.SetParent(transform, false);
            _tail = tail.AddComponent<TrailRenderer>();
            _tail.time = time;
            _tail.minVertexDistance = 0.12f;
            _tail.startColor = Color.white;
            _tail.endColor = new Color(0f, 0f, 0f, 0f);
            _tail.numCapVertices = 2;
            _tail.shadowCastingMode = ShadowCastingMode.Off;
            _tail.receiveShadows = false;
            _tail.textureMode = LineTextureMode.Stretch;
            GameObject head = Shapes.MeshObject("Look Head", LookGunFx.GlowMesh(), new[] { LookGunFx.Glow(Color.white, 5, Tex.SoftDot()) }, transform, false);
            _headR = head.GetComponent<MeshRenderer>();
            _headR.receiveShadows = false;
            _head = head.transform;
        }

        /// <summary>Recolours head, tail and body and starts a fresh tail.</summary>
        public void Dress(Color c, bool element, float scale)
        {
            if (_tail == null || _headR == null) return;
            if (c != _shown)
            {
                _shown = c;
                _tail.sharedMaterial = LookGunFx.Glow(Color.Lerp(c, Color.white, 0.12f), 4, Tex.LookGunTail());
                _headR.sharedMaterial = LookGunFx.Glow(Color.Lerp(c, Color.white, 0.38f), 5, Tex.SoftDot());
                if (_body != null)
                {
                    _block.Clear();
                    if (element) _block.SetColor("_EmissionColor", c * 1.7f);
                    for (int i = 0; i < _body.Length; i++) if (_body[i] != null) _body[i].SetPropertyBlock(element ? _block : null);
                }
            }
            _tail.startWidth = _width * scale;
            _tail.endWidth = 0f;
            _tail.enabled = true;
            _tail.emitting = true;
            _tail.Clear();
            float parent = Mathf.Max(0.05f, transform.lossyScale.x);
            float s = _size * scale / parent;
            _head.localScale = new Vector3(s, s, s);
            _headR.enabled = true;
        }

        /// <summary>Switches head and tail off (the look library was turned off).</summary>
        public void Hide()
        {
            if (_tail != null) _tail.enabled = false;
            if (_headR != null) _headR.enabled = false;
        }
    }
}
