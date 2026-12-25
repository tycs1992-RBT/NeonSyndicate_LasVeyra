using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// Look Revamp: one of the pair of crystal gloves he wears at rest, hung by LookGloveRules: a cuff on the forearm, a back
    /// plate on the hand and a plate on every finger joint in the family of his first style, small stones and a trim for
    /// the rarity of its loot gauntlet, and a thin band on the wrist that glows in the family of the second style. The
    /// crystal leads: the metal between it is dark and tinted in the family, and the light inside the plates breathes at
    /// rest and flares on a kick. Nothing stands out; the weapons are light now (HandLight). A missing part is left out.
    /// </summary>
    public sealed class LookGlove
    {
        /// <summary>How wide and how tall the band on the wrist is, in metres on a body of normal size.</summary>
        public const float BandWide = 0.082f, BandTall = 0.0045f;
        /// <summary>The breath of the light inside the plates: how deep, how fast (turns a second), and how much a full kick adds.</summary>
        public const float Breath = 0.22f, BreathSpeed = 0.27f, Flare = 1.6f;

        /// <summary>Thumb plates are rolled so that their outer face looks this way on the right hand (back of the hand and thumb side).</summary>
        public const bool ThumbRoll = true;
        public static readonly Vector3 ThumbFace = new Vector3(1f, 0f, 1f);

        private static bool _warned;
        private static readonly string[] LitSlots = { "hot", "spark", "voidlit", "crack" };
        private static readonly Color[] Metal = { new Color(0.17f, 0.065f, 0.045f), new Color(0.06f, 0.20f, 0.21f), new Color(0.075f, 0.05f, 0.13f), new Color(0.09f, 0.17f, 0.27f) };
        private static readonly string[] GlowNames = { "_HeartColor", "_HotColor", "_GlowColor", "_EmissionColor" };

        private readonly HumanoidRig _rig;
        private readonly Transform _hand;
        private readonly float _scale;
        private readonly bool _left;
        private readonly GameObject[] _parts = new GameObject[LookGloveRules.PiecesPerHand + 2];
        private GameObject _band, _mark;
        private Material _glow;
        private readonly Color[] _glowBase = new Color[4];
        private readonly bool[] _glowHas = new bool[4];
        private int _family = -1, _rarity = -1, _second = -1, _named = -2;
        private bool _ready;

        /// <summary>True when the cuff or the back plate of the family worn now is there.</summary>
        public bool Ready { get { return _ready; } }

        /// <summary>A glove for one arm of a body.</summary>
        public LookGlove(HumanoidRig rig, bool left)
        {
            _rig = rig; _left = left;
            _hand = rig != null ? (left ? rig.HandL : rig.HandR) : null;
            _scale = (rig != null ? Mathf.Max(0.3f, rig.Scale) : 1f) / LookArmRules.MadeFor;
        }

        /// <summary>Forgets that the missing parts were named once.</summary>
        public static void ResetStatics() { _warned = false; }

        /// <summary>The light of the family for the small stones: saturated, never the white of a lamp.</summary>
        public static Color GemLight(WarFamily f) { return LookPower.Light(LookArmRules.FamilyName(f)); }

        /// <summary>How bright the light inside the plates is at a time: it breathes round 1 and flares with a kick (0 to 1).</summary>
        public static float Glow(float time, float kick)
        {
            return 1f + Breath * Mathf.Sin(time * BreathSpeed * 6.2832f) + Flare * Mathf.Clamp01(kick);
        }

        /// <summary>Shows the pair: the first style's family and rarity, the second style's band, a ring for a named gauntlet. Kick 0 to 1 flares the light.</summary>
        public void Show(WarFamily first, int rarity, bool named, WarFamily second, bool two, float kick)
        {
            if (_rig == null || _hand == null || _rig.Bones == null) return;
            int steps = LookGloveRules.GemStep(rarity);
            if ((int)first != _family || steps != _rarity) Build(first, steps);
            int band = two ? (int)second : -1;
            if (band != _second)
            {
                _second = band;
                Drop(ref _band);
                if (band >= 0) _band = Ring(LookArmShape.Skin(LitSlots[Mathf.Clamp(band, 0, 3)]), 0f, BandWide);
            }
            int mark = named ? steps : -1;
            if (mark != _named)
            {
                _named = mark;
                Drop(ref _mark);
                // A named gauntlet: one more ring, in the colour of its rarity, above the band.
                if (named) _mark = Ring(Mats.Emissive(GearSystem.RarityColor((Rarity)Mathf.Clamp(rarity, 0, 5)), 1.1f), 0.012f, BandWide * 1.04f);
            }
            float k = Mathf.Clamp01(kick);
            if (_band != null)
            {
                float tall = BandTall * (1f + 1.2f * k) * _scale, wide = BandWide * (1f + 0.10f * k) * _scale;
                _band.transform.localScale = new Vector3(wide, tall, wide);
            }
            if (_glow == null) return;
            float glow = BattleFx.Calm ? 1f + Flare * 0.5f * k : Glow(Time.time, k);
            for (int i = 0; i < GlowNames.Length; i++) if (_glowHas[i]) _glow.SetColor(GlowNames[i], _glowBase[i] * glow);
        }

        private void Build(WarFamily first, int steps)
        {
            Remove();
            _family = (int)first; _rarity = steps;
            int side = _left ? 0 : 1;
            // The light inside the plates is this glove's own copy, so it can breathe without the crews' crystals breathing too.
            Material lit = LookArmShape.Skin(LitSlots[Mathf.Clamp(_family, 0, 3)]);
            if (lit != null)
            {
                _glow = new Material(lit) { name = lit.name + " glove" };
                for (int i = 0; i < GlowNames.Length; i++)
                {
                    _glowHas[i] = _glow.HasProperty(GlowNames[i]);
                    if (_glowHas[i]) _glowBase[i] = _glow.GetColor(GlowNames[i]);
                }
            }
            GlovePiece[] list = LookGloveRules.Pieces(_family, _rig.Scale, _rig.Scale * (_rig.Layout != null && _rig.Layout.Female ? 0.9f : 1f));
            for (int i = 0; i < list.Length && i < LookGloveRules.PiecesPerHand; i++) _parts[i] = Hang(list[i], list[i].Part, side, first);
            _ready = _parts[0] != null || _parts[1] != null;
            if (_ready && steps > 0)
            {
                _parts[LookGloveRules.PiecesPerHand] = Hang(list[0], LookGloveRules.GemsCuff(steps), side, first);
                _parts[LookGloveRules.PiecesPerHand + 1] = Hang(list[1], LookGloveRules.GemsHand(steps), side, first);
            }
            if (_ready || _warned) return;
            _warned = true;
            Log.Warn("Look gloves: " + list[0].Part + " and " + list[1].Part + " are missing, the old bracer stays on his arm.");
        }

        /// <summary>Takes the glove off the body.</summary>
        public void Remove()
        {
            for (int i = 0; i < _parts.Length; i++) Drop(ref _parts[i]);
            Drop(ref _band); Drop(ref _mark);
            if (_glow != null) Object.Destroy(_glow);
            _glow = null; _ready = false;
            _family = -1; _rarity = -1; _second = -1; _named = -2;
        }

        /// <summary>Hangs a part where the rules put a piece (the stones hang like the cuff and the back plate).</summary>
        private GameObject Hang(GlovePiece p, string part, int side, WarFamily family)
        {
            int bone = LookGloveRules.Bone(p, side);
            Transform on = part != null && bone >= 0 && bone < _rig.Bones.Length ? _rig.Bones[bone] : null;
            if (on == null) return null;
            GameObject go = LookArmShape.Hang(part, on, p.Bone != GloveBone.Finger);
            if (go == null) return null;
            go.transform.localPosition = LookGloveRules.Mirror(p.At, side);
            go.transform.localRotation = Turned(p, side);
            go.transform.localScale = new Vector3(side == 0 ? -p.Scale.x : p.Scale.x, p.Scale.y, p.Scale.z);
            // Crystal leads: the metal is dark and tinted in the family (never grey steel), the trim takes the rarity,
            // the stones the family's light, and the light inside the plates is the copy that breathes.
            int f = Mathf.Clamp((int)family, 0, 3);
            Color tint = GearSystem.RarityColor((Rarity)Mathf.Clamp(_rarity, 0, 5));
            Material steel = LookGear.Worn("dark", Metal[f]);
            Material rim = LookGear.Worn("steel", _rarity >= HandLightRules.RimFrom ? new Color(tint.r * 0.55f, tint.g * 0.55f, tint.b * 0.55f) : Metal[f] * 1.5f);
            Material gem = Mats.Emissive(GemLight(family), 1.0f);
            for (int l = 0; l < go.transform.childCount; l++)
            {
                MeshRenderer r = go.transform.GetChild(l).GetComponent<MeshRenderer>();
                GearPart g = LookGear.Get(part, l);
                if (r == null || g == null) continue;
                Material[] mats = r.sharedMaterials;
                for (int s = 0; s < g.Slots.Length && s < mats.Length; s++)
                {
                    string slot = g.Slots[s];
                    if (slot == "rim" && rim != null) mats[s] = rim;
                    else if (slot == "steel" && steel != null) mats[s] = steel;
                    else if (slot == "gem") mats[s] = gem;
                    else if (slot == LitSlots[f] && _glow != null) mats[s] = _glow;
                }
                r.sharedMaterials = mats;
            }
            return go;
        }

        /// <summary>
        /// The turn of a piece on its bone: the short turn from down the arm to its direction. A thumb plate also needs its
        /// roll: the short turn left its outer face about 46 degrees towards the back of the hand, so it is rolled until
        /// that face looks out between the back of the hand and the thumb side (ThumbRoll false gives the short turn back).
        /// </summary>
        public static Quaternion Turned(GlovePiece p, int side)
        {
            Vector3 along = LookGloveRules.Mirror(p.Along, side).normalized;
            if (!ThumbRoll || p.Bone != GloveBone.Finger || p.Finger != 4) return Quaternion.FromToRotation(Vector3.down, along);
            Vector3 y = -along, face = LookGloveRules.Mirror(ThumbFace, side);
            Vector3 x = (face - y * Vector3.Dot(face, y)).normalized;
            // The left plate is the mirror picture (its x scale is negative), so its own +x must look the other way.
            if (side == 0) x = -x;
            return Quaternion.LookRotation(Vector3.Cross(x, y), y);
        }

        /// <summary>A thin ring round the wrist, the arm runs through it (the arm points along -y of the hand).</summary>
        private GameObject Ring(Material m, float up, float wide)
        {
            GameObject go = Shapes.MeshObject("Look glove band", Shapes.CylinderMesh, new[] { m }, _hand, false);
            go.layer = _hand.gameObject.layer;
            go.transform.localPosition = new Vector3(0f, up * _scale, 0f);
            go.transform.localScale = new Vector3(wide * _scale, BandTall * _scale, wide * _scale);
            return go;
        }

        private static void Drop(ref GameObject go)
        {
            if (go != null) Object.Destroy(go);
            go = null;
        }
    }
}
