using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// Look Revamp: one of the pair of crystal gloves he wears at rest, hung by LookGloveRules: a cuff on the forearm, a back
    /// plate on the hand and a plate on every finger joint in the family of his first style, small stones and a trim for
    /// the rarity of its loot gauntlet, and a thin band on the wrist that glows in the family of the second style. The
    /// crystal leads: the metal between it is dark and tinted in the family, and the light inside the plates breathes at
    /// rest and flares on a kick, and so does the crystal in the middle of the palm, where his powers leave the hand.
    /// Nothing stands out; the weapons are light now (HandLight). A missing part is left out.
    /// </summary>
    public sealed partial class LookGlove
    {
        /// <summary>How wide and how tall the band on the wrist is, in metres on a body of normal size: it lies round the lip of the cuff.</summary>
        public const float BandWide = 0.097f, BandTall = 0.006f;
        /// <summary>The breath of the light inside the plates: how deep, how fast (turns a second), and how much a full kick adds.</summary>
        public const float Breath = 0.22f, BreathSpeed = 0.27f, Flare = 1.6f;

        /// <summary>Thumb plates are rolled so that their outer face looks this way on the right hand (back of the hand and thumb side).</summary>
        public const bool ThumbRoll = true;
        public static readonly Vector3 ThumbFace = new Vector3(1f, 0f, 1f);

        private static bool _warned;
        private static Mesh _tube, _stone;
        private static readonly string[] LitSlots = { "hot", "spark", "voidlit", "crack" };
        // Dark forged steel with a breath of the family in it; the family's colour lives in the crystal, the seams and the worn edge.
        private static readonly Color[] Metal = { new Color(0.34f, 0.265f, 0.225f), new Color(0.215f, 0.30f, 0.315f), new Color(0.265f, 0.235f, 0.345f), new Color(0.25f, 0.295f, 0.36f) };
        private static readonly Color[] Edge = { new Color(0.62f, 0.36f, 0.20f), new Color(0.26f, 0.56f, 0.58f), new Color(0.42f, 0.32f, 0.62f), new Color(0.40f, 0.54f, 0.68f) };
        private static readonly string[] GlowNames = { "_HeartColor", "_HotColor", "_GlowColor", "_EmissionColor" };

        private readonly HumanoidRig _rig;
        private readonly Transform _hand;
        private readonly float _scale;
        private readonly bool _left;
        private readonly GameObject[] _parts = new GameObject[LookGloveRules.PiecesPerHand + 2];
        private GameObject _band, _mark, _palm;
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
        public static void ResetStatics() { _warned = false; _tube = null; _stone = null; DebugMastery = -1; DebugCore = -1; }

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
            Forged();
            int band = two ? (int)second : -1;
            if (band != _second)
            {
                _second = band;
                Drop(ref _band);
                if (band >= 0) _band = Ring(LookArmShape.Skin(LitSlots[Mathf.Clamp(band, 0, 3)]), 0.004f, BandWide);
            }
            int mark = named ? steps : -1;
            if (mark != _named)
            {
                _named = mark;
                Drop(ref _mark);
                // A named gauntlet: one more ring, in the colour of its rarity, above the band.
                if (named) _mark = Ring(Mats.Emissive(GearSystem.RarityColor((Rarity)Mathf.Clamp(rarity, 0, 5)), 1.1f), 0.014f, BandWide * 1.04f);
            }
            float k = Mathf.Clamp01(kick);
            if (_band != null)
            {
                float tall = BandTall * (1f + 1.2f * k) * _scale, wide = BandWide * (1f + 0.10f * k) * _scale;
                _band.transform.localScale = new Vector3(wide, tall, wide);
            }
            if (_palm != null)
            {
                float size = LookGloveRules.PalmSize * _scale * (1f + 0.35f * k);
                _palm.transform.localScale = new Vector3(_left ? -size : size, size, size);
            }
            Shine(k);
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
            if (_ready) _palm = Palm(_glow != null ? _glow : LookArmShape.Skin(LitSlots[Mathf.Clamp(_family, 0, 3)]), side);
            if (_ready && steps > 0)
            {
                _parts[LookGloveRules.PiecesPerHand] = Hang(list[0], LookGloveRules.GemsCuff(steps), side, first);
                _parts[LookGloveRules.PiecesPerHand + 1] = Hang(list[1], LookGloveRules.GemsHand(steps), side, first);
            }
            if (_ready) Forge(side, first);
            if (_ready || _warned) return;
            _warned = true;
            Log.Warn("Look gloves: " + list[0].Part + " and " + list[1].Part + " are missing, the old bracer stays on his arm.");
        }

        /// <summary>Takes the glove off the body.</summary>
        public void Remove()
        {
            LookGloveNamed.Remove(_rig, _left);
            for (int i = 0; i < _parts.Length; i++) Drop(ref _parts[i]);
            Drop(ref _band); Drop(ref _mark); Drop(ref _palm);
            Unforge();
            DropLights();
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
            Material steel = LookGear.Worn("forged", Metal[f]);
            Material rim = LookGear.Worn("steel", _rarity >= HandLightRules.RimFrom ? new Color(tint.r * 0.55f, tint.g * 0.55f, tint.b * 0.55f) : Edge[f]);
            // The lips of the plates are the family's own metal worn bright; dark leather pads the mouth and the gaps.
            Material lip = LookGear.Worn("steel", Edge[f]);
            Material pad = LookGear.Worn("rubber", new Color(0.055f, 0.045f, 0.04f));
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
                    // The worn edge of a plate carries a thin steady line of the family's light (bare worn metal without it).
                    else if (slot == "lip" && (_glow != null || lip != null)) mats[s] = _glow != null ? EdgeLight() : lip;
                    else if (slot == "pad" && pad != null) mats[s] = pad;
                    else if (slot == "steel" && steel != null) mats[s] = steel;
                    else if (slot == "gem") mats[s] = gem;
                    else if (slot.Length == 4 && slot.StartsWith("gap") && _glow != null) mats[s] = CuffLight(slot[3] - '0');
                    else if ((slot == LitSlots[f] || slot == "gap") && _glow != null) mats[s] = LightOf(p, slot == "gap");
                    // Without its own light the gap between the plates stays dark metal, never a white lamp.
                    else if (slot.StartsWith("gap") && steel != null) mats[s] = steel;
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
            if (!ThumbRoll || p.Bone != GloveBone.Finger || p.Finger != 4)
                return Quaternion.AngleAxis(side == 0 ? -p.Roll : p.Roll, Vector3.up) * Quaternion.FromToRotation(Vector3.down, along);
            Vector3 y = -along, face = LookGloveRules.Mirror(ThumbFace, side);
            Vector3 x = (face - y * Vector3.Dot(face, y)).normalized;
            // The left plate is the mirror picture (its x scale is negative), so its own +x must look the other way.
            if (side == 0) x = -x;
            return Quaternion.LookRotation(Vector3.Cross(x, y), y);
        }

        /// <summary>The crystal in the middle of the palm.</summary>
        private GameObject Palm(Material m, int side)
        {
            GameObject go = Shapes.MeshObject("Look glove palm", StoneMesh(), new[] { m }, _hand, false);
            go.layer = _hand.gameObject.layer;
            go.transform.localPosition = LookGloveRules.Mirror(LookGloveRules.PalmAt, side) * _scale;
            go.transform.localRotation = Quaternion.AngleAxis(side == 0 ? -LookGloveRules.PalmRoll : LookGloveRules.PalmRoll, Vector3.up);
            float size = LookGloveRules.PalmSize * _scale;
            go.transform.localScale = new Vector3(side == 0 ? -size : size, size, size);
            return go;
        }

        /// <summary>A cut stone one unit in radius that looks along -x: eight facets and a flat table, every face with its own points.</summary>
        private static Mesh StoneMesh()
        {
            if (_stone != null) return _stone;
            Vector3[] rim = new Vector3[8], top = new Vector3[8];
            for (int i = 0; i < 8; i++)
            {
                float c = Mathf.Cos(i * Mathf.PI / 4f), s = Mathf.Sin(i * Mathf.PI / 4f);
                rim[i] = new Vector3(0f, c * 1.25f, s);
                top[i] = new Vector3(-0.5f, c * 0.72f, s * 0.56f);
            }
            List<Vector3> at = new List<Vector3>(), way = new List<Vector3>();
            List<Color> tone = new List<Color>();
            for (int i = 0; i < 8; i++)
            {
                int j = (i + 1) & 7;
                Facet(at, way, tone, rim[i], rim[j], top[j], i);
                Facet(at, way, tone, rim[i], top[j], top[i], i);
                if (i > 0 && i < 7) Facet(at, way, tone, top[0], top[i], top[i + 1], 3);
            }
            _stone = Finish("Look glove palm stone", at, way, tone);
            return _stone;
        }

        /// <summary>A flat band one unit wide and one unit tall with nothing in the middle: the arm runs through it.</summary>
        private static Mesh TubeMesh()
        {
            if (_tube != null) return _tube;
            const int Steps = 24;
            List<Vector3> at = new List<Vector3>(), way = new List<Vector3>();
            List<Color> tone = new List<Color>();
            for (int i = 0; i < Steps; i++)
            {
                float a = i * 2f * Mathf.PI / Steps, b = (i + 1) * 2f * Mathf.PI / Steps;
                Vector3 p = new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a)), q = new Vector3(Mathf.Sin(b), 0f, Mathf.Cos(b)), half = Vector3.up * 0.5f;
                Vector3 o0 = p * 0.5f - half, o1 = q * 0.5f - half, o2 = q * 0.5f + half, o3 = p * 0.5f + half;
                Vector3 n0 = p * 0.475f - half, n1 = q * 0.475f - half, n2 = q * 0.475f + half, n3 = p * 0.475f + half;
                Facet(at, way, tone, o0, o1, o2, i, true); Facet(at, way, tone, o0, o2, o3, i, true);
                Facet(at, way, tone, n0, n2, n1, i, true); Facet(at, way, tone, n0, n3, n2, i, true);
                Facet(at, way, tone, o3, o2, n2, i, true); Facet(at, way, tone, o3, n2, n3, i, true);
                Facet(at, way, tone, o0, n1, o1, i, true); Facet(at, way, tone, o0, n0, n1, i, true);
            }
            _tube = Finish("Look glove band", at, way, tone);
            return _tube;
        }

        /// <summary>One flat face; without a fixed turn it is turned until it looks away from the middle of the stone.</summary>
        private static void Facet(List<Vector3> at, List<Vector3> way, List<Color> tone, Vector3 a, Vector3 b, Vector3 c, int own, bool turned = false)
        {
            Vector3 n = Vector3.Cross(b - a, c - a).normalized;
            if (!turned && Vector3.Dot(n, (a + b + c) / 3f - new Vector3(-0.2f, 0f, 0f)) < 0f) { Vector3 swap = b; b = c; c = swap; n = -n; }
            at.Add(a); at.Add(b); at.Add(c);
            // The corner colours of the crystal shader: shade, worn edge, the facet's own tone, root to tip.
            Color corner = new Color(1f, 0.45f, 0.35f + 0.3f * ((own * 5 & 7) / 7f), 0.95f);
            for (int i = 0; i < 3; i++) { way.Add(n); tone.Add(corner); }
        }

        private static Mesh Finish(string name, List<Vector3> at, List<Vector3> way, List<Color> tone)
        {
            int[] all = new int[at.Count];
            for (int i = 0; i < all.Length; i++) all[i] = i;
            Mesh m = new Mesh { name = name, hideFlags = HideFlags.DontSave };
            m.SetVertices(at);
            m.SetNormals(way);
            m.SetColors(tone);
            m.SetTriangles(all, 0);
            m.RecalculateBounds();
            return m;
        }

        /// <summary>A thin ring round the wrist, the arm runs through it (the arm points along -y of the hand).</summary>
        private GameObject Ring(Material m, float up, float wide)
        {
            GameObject go = Shapes.MeshObject("Look glove band", TubeMesh(), new[] { m }, _hand, false);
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
