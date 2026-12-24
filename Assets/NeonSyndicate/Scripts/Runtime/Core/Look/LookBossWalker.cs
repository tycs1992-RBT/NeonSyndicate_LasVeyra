using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// The suit of rigid pieces on a boss that walks like a person. It follows what the game does to the body below: hidden with it, brighter
    /// while a blow is wound up, white for a moment when struck, dark after death. The crystals of a limb break off with the limb's
    /// breakable part, the crown with the head, and the two halves of the mantle ride on the crest the fight spreads.
    /// </summary>
    public sealed class LookBossWalker : MonoBehaviour
    {
        private struct Held
        {
            public BossPiece Piece;
            public Renderer Renderer;
            public bool Crystal, Fallen;
        }

        private static readonly int Pulse = Shader.PropertyToID("_Glow"), Flash = Shader.PropertyToID("_HitFlash"), Emission = Shader.PropertyToID("_EmissionColor");
        private static readonly PartAnchor[] Limbs = { PartAnchor.Head, PartAnchor.Chest, PartAnchor.ForeLimbs, PartAnchor.HindLimbs };

        private readonly List<GameObject> _nodes = new List<GameObject>();
        private readonly List<Held> _all = new List<Held>();
        private readonly List<Renderer> _lit = new List<Renderer>(), _metal = new List<Renderer>();
        private readonly bool[] _broken = new bool[Limbs.Length];
        private HumanoidRig _rig;
        private NpcController _owner;
        private MaterialPropertyBlock _read, _write;
        private Color _light;
        private bool _shown = true, _settled;
        private float _sentLight = -1f, _sentFlash, _gone;

        /// <summary>The group that chooses between the near and the far pieces.</summary>
        public LODGroup Levels;
        /// <summary>For pictures: a pulse of its own instead of the rig's (below 0: the rig's).</summary>
        public float Show = -1f;

        /// <summary>Starts an empty suit for a rig; light is the heart's glow at rest, as the shader gets it.</summary>
        public void Begin(HumanoidRig rig, Color light)
        {
            _rig = rig;
            _light = light;
            _settled = false;
            _sentLight = -1f;
            _sentFlash = 0f;
            _gone = 0f;
            for (int i = 0; i < _broken.Length; i++) _broken[i] = false;
        }

        /// <summary>Takes one level of a hung piece into the suit.</summary>
        public void Take(BossPiece piece, Transform node, Renderer solid, Renderer clear, Renderer lit)
        {
            if (!_nodes.Contains(node.gameObject)) _nodes.Add(node.gameObject);
            if (solid != null) { _all.Add(new Held { Piece = piece, Renderer = solid }); _metal.Add(solid); }
            if (clear != null) _all.Add(new Held { Piece = piece, Renderer = clear, Crystal = true });
            if (lit != null) { _all.Add(new Held { Piece = piece, Renderer = lit }); _lit.Add(lit); }
        }

        /// <summary>Takes the suit off (the body below is built anew).</summary>
        public void Drop()
        {
            for (int i = 0; i < _nodes.Count; i++) if (_nodes[i] != null) Destroy(_nodes[i]);
            if (Levels != null) Destroy(Levels.gameObject);
            Levels = null;
            _nodes.Clear();
            _all.Clear();
            _lit.Clear();
            _metal.Clear();
        }

        /// <summary>
        /// Runs once, a frame after the boss was built: by then the fight has hung its old crests and stone boxes on the bones. The mantle
        /// moves onto the crest that spreads, and the old pieces are no longer drawn.
        /// </summary>
        private void Settle()
        {
            _settled = true;
            _owner = GetComponentInParent<NpcController>();
            if (_rig.Chest == null) return;
            Transform left = _rig.Chest.Find("04OF articulated crest 0"), right = _rig.Chest.Find("04OF articulated crest 1");
            for (int i = 0; i < _all.Count; i++)
            {
                int side = _all[i].Piece.Vane;
                Transform vane = side < 0 ? left : side > 0 ? right : null, node = _all[i].Renderer != null ? _all[i].Renderer.transform.parent : null;
                if (vane != null && node != null && node.parent != vane) node.SetParent(vane, false);
            }
            MeshRenderer[] drawn = _rig.GetComponentsInChildren<MeshRenderer>(true);
            for (int i = 0; i < drawn.Length; i++)
            {
                string n = drawn[i].name;
                if (n == "04OF crest surface" || n == "04OG root surface" || n == "Stormroot jointed regalia" || n == "Veilglass jointed regalia") drawn[i].enabled = false;
            }
        }

        private void LateUpdate()
        {
            if (_rig == null || _rig.Body == null) return;
            if (!_settled) Settle();
            Breaks();
            bool show = _rig.Body.enabled;
            if (show != _shown)
            {
                _shown = show;
                for (int i = 0; i < _all.Count; i++) if (_all[i].Renderer != null) _all[i].Renderer.enabled = show && !_all[i].Fallen;
            }
            if (!show) return;
            if (_read == null)
            {
                _read = new MaterialPropertyBlock();
                _write = new MaterialPropertyBlock();
            }
            _rig.Body.GetPropertyBlock(_read);
            bool calm = Game.CrystalCombat != null && Game.CrystalCombat.ReducedEffects;
            float pulse = Show >= 0f ? Show : _read.HasFloat(Pulse) ? _read.GetFloat(Pulse) : 1f, flash = _read.HasFloat(Flash) ? HitTint.Strength(_read.GetFloat(Flash)) : 0f;
            if (_owner != null && _owner.IsDead) _gone = Mathf.MoveTowards(_gone, 1f, Time.deltaTime / 1.6f);
            float light = LookBossBodyRules.Shine(pulse, _gone, calm);
            if (Mathf.Abs(light - _sentLight) > 0.02f)
            {
                _sentLight = light;
                _write.Clear();
                _write.SetVector(Emission, _light * light);      // SetVector: the numbers are linear already
                for (int i = 0; i < _lit.Count; i++) if (_lit[i] != null) _lit[i].SetPropertyBlock(_write);
            }
            if (calm) flash *= 0.35f;
            if (Mathf.Abs(flash - _sentFlash) > 0.02f || flash <= 0f && _sentFlash > 0f)
            {
                _sentFlash = flash;
                _write.Clear();
                _write.SetVector(Emission, new Color(1f, 0.92f, 0.80f) * (flash * 0.40f));
                for (int i = 0; i < _metal.Count; i++) if (_metal[i] != null) _metal[i].SetPropertyBlock(flash > 0f ? _write : null);
            }
        }

        /// <summary>Lets the crystals of a broken part fall, and the crown with the head.</summary>
        private void Breaks()
        {
            if (_owner == null || _owner.Health == null || _owner.Health.Parts == null || _owner.Health.Parts.Book == null) return;
            CreaturePartBook book = _owner.Health.Parts.Book;
            for (int k = 0; k < Limbs.Length; k++)
            {
                if (_broken[k]) continue;
                int part = book.IndexOf(Limbs[k]);
                if (part < 0 || !book.Broken(part)) continue;
                _broken[k] = true;
                for (int i = 0; i < _all.Count; i++)
                {
                    Held h = _all[i];
                    if (h.Piece.Part != Limbs[k] || !h.Crystal && !h.Piece.Falls) continue;
                    h.Fallen = true;
                    _all[i] = h;
                    if (h.Renderer != null) h.Renderer.enabled = false;
                }
            }
        }
    }
}
