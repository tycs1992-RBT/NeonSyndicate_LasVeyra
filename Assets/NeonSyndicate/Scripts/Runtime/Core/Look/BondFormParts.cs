using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>What a piece of the Bond Form hangs on.</summary>
    public enum BondBone { Chest, UpperArm, Forearm }

    /// <summary>One piece of the Bond Form: its file, its bone, the point there, whether both sides wear it and when it grows.</summary>
    public struct BondPiece
    {
        /// <summary>File name in Resources/Look/Kit.</summary>
        public string Part;
        /// <summary>The bone it hangs on.</summary>
        public BondBone Bone;
        /// <summary>The point on the bone (metres on a body of normal size; the right side for a pair).</summary>
        public Vector3 At;
        /// <summary>Worn on both sides, the left one mirrored.</summary>
        public bool Pair;
        /// <summary>Start and end of its growth inside the growth of the whole form (0 to 1).</summary>
        public float From, To;
        /// <summary>0 nothing, 1 a wing that beats and opens, 2 a ring that turns, 3 a piece that breathes.</summary>
        public int Life;
    }

    /// <summary>
    /// The pieces Malik wears while he and his companion are one, free of the engine: Glint's quartz wings, Hob's kiln
    /// armour and Skein's storm coil. The points are the table of tools/look/blender/bond_parts.py; the chest is x right,
    /// y up, z ahead, the arms as in LookArmRules.
    /// </summary>
    public static class LookBondRules
    {
        /// <summary>How many companions have a Bond Form, and how long it takes to grow.</summary>
        public const int Pets = 3;
        public const float GrowSeconds = 0.5f;
        /// <summary>The kinds of life a piece can have.</summary>
        public const int Still = 0, Wing = 1, Ring = 2, Breath = 3;

        public static readonly string[] Names = { "glint", "hob", "skein" };

        private static readonly BondPiece[][] Table =
        {
            new[]
            {
                P("bond_glint_shoulder", BondBone.UpperArm, 0.050f, -0.002f, 0f, true, 0f, 0.45f, Still),
                P("bond_glint_crest", BondBone.Chest, 0f, 0.215f, -0.100f, false, 0.10f, 0.60f, Still),
                P("bond_glint_wing", BondBone.Chest, 0.065f, 0.130f, -0.125f, true, 0.30f, 1f, Wing)
            },
            new[]
            {
                P("bond_hob_chest", BondBone.Chest, 0f, 0.065f, 0.165f, false, 0f, 0.55f, Breath),
                P("bond_hob_back", BondBone.Chest, 0f, 0.100f, -0.130f, false, 0f, 0.55f, Breath),
                P("bond_hob_shoulder", BondBone.UpperArm, 0.030f, -0.020f, 0f, true, 0.20f, 0.80f, Still),
                P("bond_hob_arm", BondBone.Forearm, 0.020f, -0.120f, 0f, true, 0.40f, 1f, Still)
            },
            new[]
            {
                P("bond_skein_shoulder", BondBone.UpperArm, 0.040f, -0.020f, 0f, true, 0f, 0.50f, Still),
                P("bond_skein_arm", BondBone.Forearm, 0.020f, -0.120f, 0f, true, 0.20f, 0.75f, Still),
                P("bond_skein_coil", BondBone.Chest, 0f, 0.110f, -0.115f, false, 0.30f, 0.80f, Still),
                P("bond_skein_ring", BondBone.Chest, 0f, 0.180f, -0.200f, false, 0.45f, 1f, Ring)
            }
        };

        /// <summary>The pieces of the form of one companion (0 Glint, 1 Hob, 2 Skein).</summary>
        public static BondPiece[] Pieces(int pet) { return Table[Mathf.Clamp(pet, 0, Pets - 1)]; }

        /// <summary>How far a wing is swept back, in degrees, for a spread from 0 (folded behind him) to 1 (wide open).</summary>
        public static float Sweep(float spread) { return Mathf.Lerp(58f, 4f, Mathf.Clamp01(spread)); }

        /// <summary>The growth of the form after a time, 0 to 1: fast at first, settling at the end.</summary>
        public static float Ease(float seconds)
        {
            float t = Mathf.Clamp01(seconds / GrowSeconds), u = 1f - t;
            return 1f - u * u;
        }

        private static BondPiece P(string part, BondBone bone, float x, float y, float z, bool pair, float from, float to, int life)
        {
            return new BondPiece { Part = part, Bone = bone, At = new Vector3(x, y, z), Pair = pair, From = from, To = to, Life = life };
        }
    }

    /// <summary>
    /// Look Revamp: the Bond Form on Malik's body. It grows out of him in about half a second, lives a slow life of its own
    /// (wings beat and open, coals breathe, the coil turns and sparks) and bursts into crystals when it ends. It follows the
    /// bones after every pose and changes nothing but the picture.
    /// </summary>
    [DefaultExecutionOrder(2110)]
    public sealed class LookBondForm : MonoBehaviour
    {
        /// <summary>How far the wings are open, 0 folded to 1 wide. Raise it for a leap, a glide or a blow.</summary>
        public float Spread = 0.35f;

        private HumanoidRig _rig;
        private BondPiece[] _pieces;
        private Transform[] _parts;
        private int[] _piece;
        private bool[] _left;
        private Light _lamp;
        private LineRenderer[] _sparks;
        private Transform _ring;
        private float _age, _open, _turn, _nextSpark, _scale;
        private bool _ended;

        /// <summary>Which companion this is the form of (0 Glint, 1 Hob, 2 Skein).</summary>
        public int Pet { get; private set; }

        /// <summary>How far the form has grown, 0 to 1.</summary>
        public float Growth { get; private set; }

        /// <summary>The light of a companion's crystal.</summary>
        public static Color LightOf(int pet)
        {
            return pet == 1 ? new Color(1f, 0.45f, 0.10f) : pet == 2 ? new Color(0.22f, 0.92f, 0.90f) : new Color(0.72f, 0.90f, 1f);
        }

        /// <summary>Lets the form of a companion grow on this player. A form he already wears ends first. Null without a body.</summary>
        public static LookBondForm Show(PlayerController p, int pet)
        {
            if (p == null || p.Rig == null || p.Rig.Chest == null) return null;
            LookBondForm old = p.GetComponentInChildren<LookBondForm>();
            if (old != null) old.End();
            GameObject go = new GameObject("Look bond form");
            go.transform.SetParent(p.transform, false);
            LookBondForm form = go.AddComponent<LookBondForm>();
            form.Pet = Mathf.Clamp(pet, 0, LookBondRules.Pets - 1);
            form._rig = p.Rig;
            try { form.Build(); }
            catch (System.Exception e) { Log.Exception("Bond form", e); }
            return form;
        }

        private void Build()
        {
            _pieces = LookBondRules.Pieces(Pet);
            _scale = Mathf.Max(0.3f, _rig.Scale) / LookArmRules.MadeFor;
            int count = 0;
            for (int i = 0; i < _pieces.Length; i++) count += _pieces[i].Pair ? 2 : 1;
            _parts = new Transform[count];
            _piece = new int[count];
            _left = new bool[count];
            int n = 0;
            for (int i = 0; i < _pieces.Length; i++)
            {
                for (int side = 0; side < (_pieces[i].Pair ? 2 : 1); side++, n++)
                {
                    BondPiece p = _pieces[i];
                    bool left = side == 1;
                    Transform on = p.Bone == BondBone.Chest ? _rig.Chest
                        : p.Bone == BondBone.UpperArm ? (left ? _rig.UpperArmL : _rig.UpperArmR) : (left ? _rig.ForearmL : _rig.ForearmR);
                    _piece[n] = i;
                    _left[n] = left;
                    if (on == null) continue;
                    GameObject go = LookArmShape.Hang(p.Part, on, Pet != 0);
                    if (go == null) continue;
                    go.transform.localPosition = new Vector3(left ? -p.At.x : p.At.x, p.At.y, p.At.z) * _scale;
                    go.SetActive(false);
                    _parts[n] = go.transform;
                    if (p.Life == LookBondRules.Ring) _ring = go.transform;
                }
            }
            GameObject lamp = new GameObject("Light");
            lamp.transform.SetParent(transform, false);
            _lamp = lamp.AddComponent<Light>();
            _lamp.type = LightType.Point;
            _lamp.range = 5f;
            _lamp.shadows = LightShadows.None;
            _lamp.color = LightOf(Pet);
            _lamp.intensity = 0f;
            if (Pet == 2)
            {
                _sparks = new LineRenderer[3];
                for (int i = 0; i < _sparks.Length; i++)
                {
                    _sparks[i] = LookArmFx.Line(transform, 6);
                    _sparks[i].widthMultiplier = 0.012f;
                    _sparks[i].enabled = false;
                }
            }
            _open = Spread;
        }

        private void LateUpdate()
        {
            if (_ended) return;
            if (_rig == null || _rig.Chest == null || _parts == null)
            {
                Destroy(gameObject);
                return;
            }
            float dt = Time.deltaTime, time = Time.time;
            bool calm = Game.CrystalCombat != null && Game.CrystalCombat.ReducedEffects;
            _age += dt;
            Growth = LookBondRules.Ease(_age);
            _open = Mathf.MoveTowards(_open, Mathf.Clamp01(Spread), dt * 2.5f);
            _turn = Mathf.Repeat(_turn + dt * (calm ? 16f : 38f), 360f);
            float breath = 0.5f + 0.5f * Mathf.Sin(time * 1.9f);
            for (int i = 0; i < _parts.Length; i++)
            {
                Transform t = _parts[i];
                if (t == null) continue;
                BondPiece p = _pieces[_piece[i]];
                float g = ArmRules.Piece(Growth, p.From, p.To) * _scale, mirror = _left[i] ? -1f : 1f;
                bool on = g > 0.001f;
                if (t.gameObject.activeSelf != on) t.gameObject.SetActive(on);
                if (!on) continue;
                if (p.Life == LookBondRules.Breath) g *= 1f + 0.014f * breath;
                t.localScale = new Vector3(g * mirror, g, g);
                if (p.Life == LookBondRules.Wing)
                {
                    // The right wing is drawn straight out along +x: a turn about y sweeps it back, one about z lifts it.
                    float beat = Mathf.Sin(time * (calm ? 1.2f : 2.3f) + (_left[i] ? 0.25f : 0f));
                    float sweep = LookBondRules.Sweep(_open) + beat * Mathf.Lerp(3f, 5f, _open);
                    float lift = Mathf.Lerp(-6f, 14f, _open) + beat * Mathf.Lerp(2.5f, 9f, _open);
                    t.localRotation = Quaternion.Euler(0f, sweep * mirror, lift * mirror);
                }
                else if (p.Life == LookBondRules.Ring) t.localRotation = Quaternion.Euler(0f, 0f, _turn);
            }
            float flick = Pet == 1 ? 0.75f + 0.5f * breath : Pet == 2 && !calm ? 0.85f + 0.3f * Mathf.PerlinNoise(time * 9f, 0.4f) : 1f;
            _lamp.intensity = Growth * (Pet == 0 ? 1.1f : 1.7f) * flick;
            // An arm behind the back: closer it burned the coat between the wings to plain white.
            _lamp.transform.position = _rig.Chest.TransformPoint(0f, 0.55f * _scale, (Pet == 1 ? 0.95f : -0.95f) * _scale);
            if (_sparks != null) Sparks(calm, time);
        }

        /// <summary>Short bolts jump between points of Skein's coil.</summary>
        private void Sparks(bool calm, float time)
        {
            if (time < _nextSpark) return;
            _nextSpark = time + (calm ? 0.16f : 0.06f);
            bool ready = _ring != null && _ring.gameObject.activeSelf && Growth > 0.8f;
            for (int i = 0; i < _sparks.Length; i++)
            {
                bool lit = ready && Random.value < (calm ? 0.2f : 0.45f);
                _sparks[i].enabled = lit;
                if (!lit) continue;
                float a = Random.value * 6.283f, b = a + Random.Range(0.5f, 1.4f), r = 0.285f;
                Vector3 from = _ring.TransformPoint(Mathf.Cos(a) * r, Mathf.Sin(a) * r, 0f);
                Vector3 to = _ring.TransformPoint(Mathf.Cos(b) * r, Mathf.Sin(b) * r, 0f);
                LookArmFx.Zigzag(_sparks[i], from, to, 0.035f * _scale);
            }
        }

        /// <summary>The form ends: it bursts into crystals in the light of the companion and is gone.</summary>
        public void End()
        {
            if (_ended) return;
            _ended = true;
            if (Game.Fx != null && _parts != null)
            {
                Color light = LightOf(Pet);
                for (int i = 0; i < _parts.Length; i++)
                    if (_parts[i] != null && _parts[i].gameObject.activeSelf) Game.Fx.CrystalBurst(_parts[i].position, light, 7, 1.4f);
                if (_rig != null && _rig.Chest != null) Game.Fx.CrystalBurst(_rig.Chest.position, light, 16, 2.2f);
            }
            Destroy(gameObject);
        }

        private void OnDestroy()
        {
            _ended = true;
            if (_parts == null) return;
            for (int i = 0; i < _parts.Length; i++) if (_parts[i] != null) Destroy(_parts[i].gameObject);
        }
    }
}
