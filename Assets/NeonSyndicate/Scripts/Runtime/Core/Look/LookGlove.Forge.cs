using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// The forged gauntlet, run 5: the row of mastery studs on the cuff (one lit for each mastery level of the form in
    /// front) and the heart crystal on the back of the hand (five sizes for the core of Hearthspire). Both are asked
    /// every frame and change at once when they rise. The light between the plates (slot "gap") is the glove's own light.
    /// </summary>
    public sealed partial class LookGlove
    {
        private readonly GameObject[] _studs = new GameObject[LookGloveRules.MasterySteps];
        private readonly List<Material> _own = new List<Material>(), _heartLights = new List<Material>();
        private GameObject _heart, _crest, _coreStone;
        private Material _studOff;
        private int _mastery = -1, _core = -1;
        private float _heartGlow = 1f;

        /// <summary>Mastery studs lit now (0 to 5) and the step of the heart crystal (1 to 5); -1 before the glove is built.</summary>
        public int StudsLit { get { return _mastery; } }
        public int CoreStep { get { return _core; } }

        /// <summary>The hung cuff and back plate of the family worn now (null while they are missing): a named pair may hang its crest on them.</summary>
        public Transform CuffRoot { get { return _parts[0] != null ? _parts[0].transform : null; } }
        public Transform BackRoot { get { return _parts[1] != null ? _parts[1].transform : null; } }
        /// <summary>The hung crest of the family (coals, prongs, crescent, fan), null while it is missing. It hangs like the cuff; a named pair may switch it off (SetActive) and hang its own.</summary>
        public Transform CrestRoot { get { return _crest != null ? _crest.transform : null; } }
        /// <summary>The family worn now (0 Ember, 1 Storm, 2 Void, 3 Glass), -1 before the glove is built.</summary>
        public int Family { get { return _family; } }

        /// <summary>For a look without playing: fixed values instead of the game's (a negative number gives the game's back).</summary>
        public static int DebugMastery = -1, DebugCore = -1;

        /// <summary>Hangs the five studs after the cuff was built; the heart follows in Forged.</summary>
        private void Forge(int side, WarFamily first)
        {
            _mastery = -1; _core = -1;
            _studOff = LookGear.Worn("dark", Metal[Mathf.Clamp(_family, 0, 3)] * 0.55f);
            if (_parts[0] == null) return;
            _crest = Hang(LookGloveRules.Pieces(_family, _rig.Scale, _rig.Scale)[0], LookGloveRules.Crest(_family), side, first);
            for (int i = 0; i < _studs.Length; i++) _studs[i] = Hang(LookGloveRules.StudPiece(_family, i, _rig.Scale), LookGloveRules.Stud, side, first);
        }

        /// <summary>Asks for the mastery of the form in front and the core level, and shows what changed.</summary>
        private void Forged()
        {
            if (!_ready) return;
            int mastery = LookGloveRules.StudsLit(DebugMastery >= 0 ? DebugMastery : Gauntlets.Level(Gauntlets.Main));
            int core = LookGloveRules.CoreStep(DebugCore >= 0 ? DebugCore : HearthCore.Level());
            if (mastery != _mastery)
            {
                _mastery = mastery;
                Material lit = _glow != null ? _glow : Mats.Emissive(GemLight((WarFamily)_family), 1f);
                for (int i = 0; i < _studs.Length; i++) Paint(_studs[i], LookGloveRules.Stud, "gap", i < mastery ? lit : _studOff);
            }
            if (core == _core) return;
            _core = core;
            Drop(ref _heart);
            Drop(ref _coreStone);
            Disown();
            float hand = _rig.Scale * (_rig.Layout != null && _rig.Layout.Female ? 0.9f : 1f);
            GlovePiece p = LookGloveRules.HeartPiece(_family, core, hand);
            _heartGlow = LookGloveRules.HeartGlow(core);
            if (_parts[1] != null) _heart = Hang(p, p.Part, _left ? 0 : 1, (WarFamily)_family);
            OwnStone(_heart, _heartGlow);
            // The same crystal again, bigger, on the back of the cuff at the wrist: the core level shows from behind.
            GlovePiece q = LookGloveRules.CorePiece(_family, core, _rig.Scale);
            if (_parts[0] != null) _coreStone = Hang(q, q.Part, _left ? 0 : 1, (WarFamily)_family);
            OwnStone(_coreStone, _heartGlow);
        }

        /// <summary>Gives a heart crystal its own copies of its lights, so the core level can brighten it without the plates.</summary>
        private void OwnStone(GameObject stone, float glow)
        {
            if (stone == null) return;
            foreach (MeshRenderer r in stone.GetComponentsInChildren<MeshRenderer>(true))
            {
                Material[] mats = r.sharedMaterials;
                for (int s = 0; s < mats.Length; s++)
                {
                    // The glove's own light lives; the copy starts from the family's light at rest and lives with it (Shine).
                    bool lives = Mine(mats[s]);
                    Material from = lives ? LookArmShape.Skin(LitSlots[Mathf.Clamp(_family, 0, 3)]) : mats[s];
                    if (from == null) continue;
                    Material copy = new Material(from) { name = from.name + " heart" };
                    for (int i = 0; i < GlowNames.Length; i++) if (copy.HasProperty(GlowNames[i])) copy.SetColor(GlowNames[i], copy.GetColor(GlowNames[i]) * glow);
                    _own.Add(copy);
                    if (lives) _heartLights.Add(copy);
                    mats[s] = copy;
                }
                r.sharedMaterials = mats;
            }
        }

        /// <summary>Takes the studs and the heart off with the glove.</summary>
        private void Unforge()
        {
            for (int i = 0; i < _studs.Length; i++) Drop(ref _studs[i]);
            Drop(ref _heart);
            Drop(ref _coreStone);
            Drop(ref _crest);
            Disown();
            _mastery = -1; _core = -1;
        }

        private void Disown()
        {
            for (int i = 0; i < _own.Count; i++) if (_own[i] != null) Object.Destroy(_own[i]);
            _own.Clear();
            _heartLights.Clear();
        }

        /// <summary>Gives every face of one slot of a hung part a material.</summary>
        private static void Paint(GameObject go, string part, string slot, Material m)
        {
            if (go == null || m == null) return;
            for (int l = 0; l < go.transform.childCount; l++)
            {
                MeshRenderer r = go.transform.GetChild(l).GetComponent<MeshRenderer>();
                GearPart g = LookGear.Get(part, l);
                if (r == null || g == null) continue;
                Material[] mats = r.sharedMaterials;
                for (int s = 0; s < g.Slots.Length && s < mats.Length; s++) if (g.Slots[s] == slot) mats[s] = m;
                r.sharedMaterials = mats;
            }
        }
    }
}
