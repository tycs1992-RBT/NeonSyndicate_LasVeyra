using UnityEngine;
using K = NeonSyndicate.BigKit;
using S = NeonSyndicate.BigShapes;
using G = NeonSyndicate.GreatShapes;

namespace NeonSyndicate
{
    /// <summary>
    /// The great attack of the two as one: the ancient sire rises behind and over them, 7 to 11 m high, and one attack fills
    /// the field for about four seconds. Five attacks, each with a shape of its own (a sweeping ray, a rift between two walls,
    /// a whirl, a zigzag hunt, a dome of night with one cut), each in the crystal of the four hearts. Looks only: nothing here
    /// deals damage. Every piece is pooled in BigKit (owner 3) and ends by itself.
    /// </summary>
    public static partial class GreatFx
    {
        private const int Mine = 3;
        private static readonly float[] Hits = { 3.0f, 1.4f, 3.2f, 3.0f, 3.2f };
        private static readonly float[] Lengths = { 3.6f, 3.8f, 4.2f, 3.8f, 4.4f };
        private static readonly float[] SireHigh = { 10f, 8f, 11f, 7f, 10f };

        private static Vector3 _lastLeg, _huntAt, _huntDir;
        private static float _lastLegAt = -100f, _huntFrom;
        private static WarFamily _huntHeart;
        private static int _debugNext, _debugPet;
        private static WarFamily _debugHeart;
        private static Vector3 _debugAt, _debugDir;

        /// <summary>
        /// The builder may fill this: the living body of the sire of a pet (a PetSire of Run 6) that he poses himself. When it
        /// gives a body, Rise draws only the light round it (wings, spine, cracks); when it is null Rise draws its own sire.
        /// </summary>
        public static System.Func<int, Transform> BodyOf;

        /// <summary>The second in which the main blow of this attack lands.</summary>
        public static float HitAt(int pet) { return Hits[Mathf.Clamp(pet, 0, 4)]; }

        /// <summary>How long the whole attack runs, in seconds.</summary>
        public static float Length(int pet) { return Lengths[Mathf.Clamp(pet, 0, 4)]; }

        /// <summary>Takes every piece away and forgets everything.</summary>
        public static void ResetStatics()
        {
            K.Clear(Mine);
            BodyOf = null;
            Mouth = null;
            _lastLegAt = -100f;
            _huntFrom = 0f;
            _debugNext = 0;
            _lastLeg = _huntAt = _huntDir = _debugAt = _debugDir = Vector3.zero;
        }

        /// <summary>Where the mouth of a living sire is, for the ray that leaves it. Null for the body drawn here.</summary>
        internal static Vector3? Mouth;

        /// <summary>One frame of every piece. Call it once per frame.</summary>
        public static void Step(float dt)
        {
            K.Step(dt);
        }

        // ------------------------------------------------------------------ small tools

        private static Vector3 Flat(Vector3 dir)
        {
            dir.y = 0f;
            return dir.sqrMagnitude < 1e-6f ? Vector3.forward : dir.normalized;
        }

        private static Vector3 Side(Vector3 dir) { return Vector3.Cross(Vector3.up, dir).normalized; }

        /// <summary>The direction turned about the up axis by degrees (positive goes to the right of it).</summary>
        private static Vector3 Yawed(Vector3 dir, float degrees) { return Quaternion.AngleAxis(degrees, Vector3.up) * dir; }

        /// <summary>A turn whose y axis is exactly up and whose z axis looks as near to face as it can.</summary>
        private static Quaternion Turn(Vector3 up, Vector3 face)
        {
            up = up.sqrMagnitude < 1e-8f ? Vector3.up : up.normalized;
            Vector3 z = face - up * Vector3.Dot(face, up);
            if (z.sqrMagnitude < 1e-6f) z = Vector3.Cross(up, Mathf.Abs(up.y) < 0.9f ? Vector3.up : Vector3.right);
            return Quaternion.LookRotation(z.normalized, up);
        }

        private static Material Skin(WarFamily f)
        {
            Material m = PetUnleashFx.SireSkin(f);
            return m != null ? m : BigMats.Stone(f);
        }

        private static Material Light { get { return BattleFx.LineMat; } }

        private static Mesh Kind(WarFamily f)
        {
            return f == WarFamily.Ember ? S.Blade() : f == WarFamily.Storm ? S.Prong() : f == WarFamily.Void ? S.Block() : S.Pane();
        }

        /// <summary>A solid piece that shoots to its place, stands until the end and is thrown off with a speed.</summary>
        private static void Bit(Mesh mesh, Material mat, float delay, Vector3 from, Vector3 to, float move, float until, Vector3 size, Quaternion rot, Vector3 fling)
        {
            K.Add(mesh, mat, delay, K.Rise, from, to, move, Mathf.Max(0.05f, until - delay - move), 0.6f, K.Scatter, size, rot, Color.white);
            K.Via(fling);
            K.Spin(new Vector3(0.6f, 0.3f, 0.7f), 150f);
        }

        // ------------------------------------------------------------------ the sire

        /// <summary>
        /// The ancient sire rises behind and over him and stays for seconds: Aurel opens his wings, Torrak raises both fists and
        /// brings them down, Maelis hangs over him, Vantor's head looks over his shoulder, Ysmere spreads the two wing arms that
        /// become the dome. At the end every piece is thrown off. A living body (BodyOf) brings its own limbs and stands at stand.
        /// </summary>
        public static void Rise(int pet, WarFamily f, Vector3 at, Vector3 dir, float height, float seconds, Vector3? stand = null)
        {
            if (BattleFx.Root == null) return;
            try
            {
                K.Owner = Mine;
                pet = Mathf.Clamp(pet, 0, 4);
                dir = Flat(dir);
                float h = Mathf.Clamp(height, 4f, 14f), sec = Mathf.Max(1.2f, seconds), k = sec / Lengths[pet];
                at = K.G(at);
                Transform own = null;
                if (BodyOf != null) { try { own = BodyOf(pet); } catch (System.Exception) { own = null; } }
                Vector3 right = Side(dir), root = stand.HasValue ? K.G(stand.Value) : K.G(at - dir * (h * 0.42f));
                // The ground opens behind him and a spine of light stands in it for the whole time.
                PetUnleashFx.Cracks(f, root, h * 0.9f, 0f, 0.3f, sec - 0.8f, 0.8f);
                PetUnleashFx.Column(f, root, h * 0.20f, h * 1.25f, 0f, 0.25f, 0.6f, true);
                K.Add(S.Column(), BigMats.Fire(false), 0.1f, K.Stay, root, root, 0.3f, sec - 0.9f, 0.5f, K.Thin, new Vector3(h * 0.10f, h * 1.1f, h * 0.10f), Quaternion.identity, K.Light(f, 0.38f, false));
                K.Flicker(0.3f);
                K.At(0f, K.CueShards, f, root + Vector3.up * 0.4f, Vector3.up * 14f, h * 0.045f, 16);
                K.At(0.05f, K.CueRing, f, root + Vector3.up * 0.1f, Vector3.up, h * 0.8f, 1);
                K.At(0f, K.CueGlint, f, root + Vector3.up * (h * 0.6f), Vector3.zero, h * 2.6f, 7);
                if (own == null)
                {
                    Body(pet, f, root, dir, right, h, sec, k);
                    Limbs(pet, f, at, root, dir, right, h, sec, k);
                }
                // It breaks up: the light of its heart bursts and falls as splinters.
                Vector3 chest = root + Vector3.up * (h * 0.6f);
                K.At(sec - 0.08f, K.CueGlint, f, chest, Vector3.zero, h * 2.4f, 7);
                K.At(sec, K.CueShards, f, chest, Vector3.up * 8f, h * 0.05f, 18);
                K.At(sec + 0.04f, K.CueShards, f, chest - dir * (h * 0.3f), Vector3.up * 6f, h * 0.04f, 12);
                K.At(sec, K.CueMotes, f, chest, Vector3.up * 4f, 0.22f, 20);
            }
            catch (System.Exception e) { Log.Warn("Great attack: the sire failed: " + e.Message); }
        }

        /// <summary>The stand-in body: trunk, neck, head with a jaw that opens for the blow, eyes, shoulders and a crest down the back.</summary>
        private static void Body(int pet, WarFamily f, Vector3 root, Vector3 dir, Vector3 right, float h, float sec, float k)
        {
            Material skin = Skin(f), lit = BigMats.Lit(f);
            Vector3 up = Vector3.up, back = -dir;
            float blow = Hits[pet] * k, headSize = h * (pet == 3 ? 0.62f : pet == 1 ? 0.34f : 0.40f);
            Vector3 headAt = root + up * (h * (pet == 3 ? 0.70f : 0.88f)) + dir * (h * (pet == 3 ? 0.20f : 0.16f));
            if (pet == 2) headAt = root + dir * (h * 0.42f + h * 0.28f) + up * (h * 0.96f);
            Vector3 look = (dir - up * (pet == 2 ? 0.75f : 0.42f)).normalized;
            Quaternion headRot = Quaternion.LookRotation(look, up);
            if (pet != 2)
            {
                // The trunk: one great crystal with a collar, and a neck that leans forward over him.
                Vector3 lean = (up + dir * 0.16f).normalized;
                float trunk = h * (pet == 3 ? 0.50f : pet == 1 ? 0.74f : 0.66f), wide = pet == 1 ? 1.5f : pet == 3 ? 1.25f : 1f;
                K.Add(S.Spike(), skin, 0f, K.Rise, root - lean * trunk, root - lean * (trunk * 0.05f), 0.32f, sec - 0.32f, 0.6f, K.Scatter, new Vector3(trunk * wide, trunk, trunk * wide * 0.8f), Turn(lean, dir), Color.white);
                K.Via(back * 3f + up * 5f);
                Vector3 neckFrom = root + lean * (trunk * 0.72f), neckWay = (headAt - neckFrom);
                Bit(S.Tooth(), skin, 0.12f, neckFrom - up * h * 0.3f, neckFrom, 0.3f, sec, Vector3.one * (neckWay.magnitude * 1.15f), Turn(neckWay, dir), back * 2f + up * 6f);
                // Shoulders and the crest down the back, in the piece of the heart.
                for (int s = -1; s <= 1; s += 2)
                {
                    Vector3 sh = root + up * (trunk * 0.78f) + right * (s * trunk * 0.26f * wide), out1 = (up * 0.7f + right * (s * 0.8f) - dir * 0.2f).normalized;
                    Bit(S.Tooth(), skin, 0.16f, sh - out1 * h * 0.2f, sh, 0.25f, sec, Vector3.one * (h * 0.26f * wide), Turn(out1, dir), right * (s * 6f) + up * 5f);
                    Bit(Kind(f), lit, 0.22f, sh - out1 * h * 0.2f, sh + out1 * (h * 0.04f), 0.25f, sec, Vector3.one * (h * 0.20f), Turn((out1 + right * (s * 0.5f)).normalized, dir), right * (s * 8f) + up * 6f);
                }
                for (int i = 0; i < 5; i++)
                {
                    float v = 0.30f + 0.12f * i;
                    Vector3 p = root + up * (trunk * v * 1.25f) + back * (trunk * 0.20f), way = (up * 0.5f + back).normalized;
                    Bit(Kind(f), lit, 0.2f + 0.04f * i, p - way * h * 0.1f, p, 0.2f, sec, Vector3.one * (h * (0.20f - 0.02f * i)), Turn(way, right), back * 7f + up * (4f + i));
                }
            }
            // The head and its jaw: shut until the blow, then wide open.
            Bit(G.Head(), skin, 0.2f, headAt - up * (h * 0.45f) - dir * (h * 0.1f), headAt, 0.34f, sec, Vector3.one * headSize, headRot, dir * 4f + up * 7f);
            Vector3 hinge = headAt - headRot * Vector3.up * (headSize * 0.10f) - look * (headSize * 0.30f);
            float open = Mathf.Max(0.5f, blow - 0.25f);
            K.Add(G.Jaw(), skin, 0.2f, K.Rise, hinge - up * (h * 0.45f), hinge, 0.34f, Mathf.Max(0.05f, open - 0.54f), 0.02f, K.Hide, Vector3.one * headSize, headRot * Quaternion.Euler(6f, 0f, 0f), Color.white);
            Bit(G.Jaw(), skin, open, hinge, hinge, 0.02f, sec, Vector3.one * headSize, headRot * Quaternion.Euler(34f, 0f, 0f), dir * 5f + up * 2f);
            // A fire in the open maw.
            Vector3 maw = hinge + look * (headSize * 0.45f) - headRot * Vector3.up * (headSize * 0.12f);
            K.Add(S.Ball(), Light, open, K.Stay, maw, maw, 0.12f, Mathf.Max(0.1f, sec - open - 0.5f), 0.3f, K.Swell, Vector3.one * (headSize * 0.16f), Quaternion.identity, K.Light(f, 0.95f, true));
            K.From(Vector3.one * (headSize * 0.03f));
            K.Flicker(0.4f);
            for (int s = -1; s <= 1; s += 2)
            {
                Vector3 eye = headAt + headRot * new Vector3(0.15f * s, 0.11f, 0.02f) * headSize;
                K.Add(S.Ball(), Light, 0.5f, K.Stay, eye, eye, 0.08f, sec - 0.9f, 0.3f, K.Fade, Vector3.one * (headSize * 0.055f), Quaternion.identity, K.Light(f, 1f, true));
                K.From(Vector3.one * (headSize * 0.16f));
            }
        }

        /// <summary>What sets each sire apart and moves with its attack: wings, fists, the hanging ray, the mane, the wing arms.</summary>
        private static void Limbs(int pet, WarFamily f, Vector3 at, Vector3 root, Vector3 dir, Vector3 right, float h, float sec, float k)
        {
            Material skin = Skin(f), lit = BigMats.Lit(f);
            Vector3 up = Vector3.up, back = -dir;
            switch (pet)
            {
                case 0:
                    // Aurel: two wings of six long shards that open one after another, from the inner to the outer.
                    for (int s = -1; s <= 1; s += 2)
                        for (int i = 0; i < 6; i++)
                        {
                            float a = (12f + 15f * i) * Mathf.Deg2Rad, len = h * (0.98f - 0.07f * i);
                            Vector3 sh = root + up * (h * 0.58f) + right * (s * h * 0.10f) + back * (h * 0.05f);
                            Vector3 way = (up * Mathf.Cos(a) + right * (s * Mathf.Sin(a)) + back * 0.12f).normalized;
                            Bit(S.Petal(), i % 2 == 0 ? lit : skin, 0.30f + 0.07f * i, sh, sh, 0.22f, sec, new Vector3(len * 0.75f, len, len * 0.5f), Turn(way, dir), right * (s * (5f + 2f * i)) + up * 6f);
                            K.From(new Vector3(len * 0.2f, len * 0.15f, len * 0.2f));
                            if (i % 2 == 1) K.At(0.36f + 0.07f * i, K.CueShards, f, sh + way * len, way * 6f, h * 0.02f, 3);
                        }
                    break;
                case 1:
                    // Torrak: two fists rise over his head while he rises, hang, then come down in front of him.
                    float raise = 1.0f * k, down = 1.4f * k;
                    for (int s = -1; s <= 1; s += 2)
                    {
                        Vector3 sh = root + up * (h * 0.60f) + right * (s * h * 0.34f), high = root + up * (h * 1.05f) + right * (s * h * 0.30f) + dir * (h * 0.10f);
                        Vector3 land = K.G(at + dir * 2.6f + right * (s * 1.7f)) + up * (h * 0.09f);
                        Vector3 fist = Vector3.one * (h * 0.20f);
                        K.Add(S.Ball(), skin, 0.2f, K.Arc, sh - up * (h * 0.3f), high, raise - 0.25f, 0.05f, 0.02f, K.Hide, fist, Quaternion.Euler(20f * s, 30f, 0f), Color.white);
                        K.Via(sh + right * (s * h * 0.25f) + up * (h * 0.2f));
                        K.Add(S.Ball(), skin, raise, K.Fall, high, land, down - raise, 0.5f, 0.6f, K.Scatter, fist, Quaternion.Euler(20f * s, 30f, 0f), Color.white);
                        K.Via(right * (s * 5f) + up * 7f);
                        // A knuckle crown on each fist and a trail of light behind the fall.
                        K.Add(S.Crown(), lit, raise, K.Fall, high + up * (h * 0.05f), land + up * (h * 0.04f), down - raise, 0.5f, 0.6f, K.Scatter, Vector3.one * (h * 0.17f), Quaternion.identity, Color.white);
                        K.Via(right * (s * 7f) + up * 9f);
                        K.Add(S.Column(), BigMats.Fire(false), raise + 0.1f * k, K.Stay, land, land, 0.14f, 0.2f, 0.4f, K.Thin, new Vector3(h * 0.08f, h * 1.0f, h * 0.08f), Turn((high - land).normalized, dir), K.Light(f, 0.75f, false));
                        Bit(S.Tooth(), skin, 0.25f, sh - up * (h * 0.3f), sh, 0.25f, raise, Vector3.one * (h * 0.42f), Turn((high - sh).normalized, dir), right * (s * 6f) + up * 4f);
                        Bit(S.Tooth(), skin, down, sh, sh, 0.05f, sec, Vector3.one * (h * 0.50f), Turn((land - sh).normalized + up * 0.3f, dir), right * (s * 6f) + up * 4f);
                    }
                    break;
                case 2:
                    // Maelis: no trunk. Two broad wings and a long tail hang over him and a crown of crystal turns under her.
                    Vector3 mid = root + dir * (h * 0.42f) + up * (h * 0.98f);
                    for (int s = -1; s <= 1; s += 2)
                    {
                        for (int i = 0; i < 3; i++)
                        {
                            Vector3 way = (right * s + dir * (0.5f - 0.5f * i) - up * 0.16f).normalized;
                            float len = h * (0.85f - 0.14f * i);
                            Bit(S.Petal(), i == 1 ? lit : skin, 0.15f + 0.08f * i, mid + up * (h * 0.3f), mid, 0.3f, sec, new Vector3(len * 0.9f, len, len * 0.4f), Turn(way, up), right * (s * 8f) + up * 4f);
                            K.From(Vector3.one * (len * 0.15f));
                        }
                    }
                    Bit(S.Lance(), skin, 0.2f, mid + up * (h * 0.3f), mid + back * (h * 1.1f) + up * (h * 0.12f), 0.3f, sec, new Vector3(h * 0.5f, h * 1.1f, h * 0.5f), Turn(dir - up * 0.1f, up), back * 9f + up * 3f);
                    K.Add(S.Crown(), lit, 0.3f, K.Fall, mid + up * (h * 0.2f), mid - up * (h * 0.10f), 0.3f, sec - 1.1f, 0.5f, K.Shrink, Vector3.one * (h * 0.26f), Quaternion.identity, Color.white);
                    K.Spin(up, 140f);
                    // Her eye: the light every bolt of the end comes from.
                    K.Add(S.Ball(), Light, 0.4f, K.Stay, mid - up * (h * 0.10f), mid - up * (h * 0.10f), 0.2f, sec - 1.0f, 0.4f, K.Swell, Vector3.one * (h * 0.07f), Quaternion.identity, K.Light(f, 1f, true));
                    K.From(Vector3.one * (h * 0.2f));
                    K.Flicker(0.35f);
                    break;
                case 3:
                    // Vantor: a mane of blades behind the great head and two ears.
                    Vector3 nape = root + up * (h * 0.72f);
                    for (int i = 0; i < 9; i++)
                    {
                        float a = (i - 4) * 22f * Mathf.Deg2Rad;
                        Vector3 way = (up * Mathf.Cos(a) + right * Mathf.Sin(a) + back * 0.55f).normalized;
                        Bit(i % 2 == 0 ? S.Blade() : Kind(f), i % 2 == 0 ? skin : lit, 0.25f + 0.03f * i, nape, nape + way * (h * 0.12f), 0.2f, sec, Vector3.one * (h * (0.55f - 0.035f * Mathf.Abs(i - 4))), Turn(way, dir), way * 8f + up * 3f);
                        K.From(Vector3.one * (h * 0.1f));
                    }
                    break;
                default:
                    // Ysmere: two wing arms stand high and wide; the dome of the attack hangs from them.
                    for (int s = -1; s <= 1; s += 2)
                        for (int i = 0; i < 4; i++)
                        {
                            float a = (30f + 20f * i) * Mathf.Deg2Rad, len = h * (1.25f - 0.12f * i);
                            Vector3 sh = root + up * (h * 0.60f) + right * (s * h * 0.10f);
                            Vector3 way = (up * Mathf.Cos(a) + right * (s * Mathf.Sin(a)) + dir * (0.12f + 0.1f * i)).normalized;
                            Bit(S.Petal(), i % 2 == 0 ? skin : lit, 0.10f + 0.06f * i, sh, sh, 0.3f, sec, new Vector3(len * 0.55f, len, len * 0.4f), Turn(way, dir), right * (s * (6f + 2f * i)) + up * 5f);
                            K.From(Vector3.one * (len * 0.12f));
                        }
                    break;
            }
        }

        /// <summary>It fades and the two part: a ring of light leaves him, splinters fall, the ground cracks cool.</summary>
        public static void End(int pet, WarFamily f, Vector3 at, float seconds)
        {
            if (BattleFx.Root == null) return;
            try
            {
                K.Owner = Mine;
                float sec = Mathf.Max(0.4f, seconds);
                at = K.G(at);
                Vector3 chest = at + Vector3.up * 1.5f;
                K.At(0f, K.CueGlint, f, chest, Vector3.zero, 12f, 6);
                PetUnleashFx.Column(f, at, 0.7f, 9f, 0f, 0.1f, 0.45f, false);
                PetUnleashFx.Wave(f, at, 0.8f, 9f, 0.03f, Mathf.Min(0.6f, sec), false);
                PetUnleashFx.Cracks(f, at, 4f, 0f, 0.2f, sec, 0.5f);
                Vector3 side = new Vector3(1f, 0f, 0f);
                K.At(0f, K.CueShards, f, chest, (Vector3.up + side) * 5f, 0.3f, 8);
                K.At(0f, K.CueShards, f, chest, (Vector3.up - side) * 5f, 0.3f, 8);
                K.At(0.1f, K.CueMotes, f, chest, Vector3.up * 3f, 0.2f, 16);
            }
            catch (System.Exception e) { Log.Warn("Great attack: the end failed: " + e.Message); }
        }

        /// <summary>
        /// Shows the sire and the great attack of a pet (0 to 4) in a heart (0 to 3, below 0 the next one) at the player,
        /// with six legs of the hunt for Stormfang, and the end.
        /// </summary>
        public static void DebugShow(int pet, int family)
        {
            Vector3 at = Vector3.zero, fwd = Vector3.forward;
            if (Game.Player != null) { at = Game.Player.transform.position; fwd = Game.Player.transform.forward; }
            else if (Camera.main != null) { at = Camera.main.transform.position + Camera.main.transform.forward * 11f; fwd = Camera.main.transform.forward; }
            fwd = Flat(fwd);
            int step = _debugNext++;
            if (family < 0) family = step % 4;
            if (pet < 0) pet = step % 5;
            pet = Mathf.Clamp(pet, 0, 4);
            WarFamily f = (WarFamily)(family & 3);
            float[] reach = { 32f, 30f, 20f, 45f, 18f };
            K.Clear(Mine);
            _debugPet = pet;
            _debugHeart = f;
            _debugAt = at;
            _debugDir = fwd;
            Rise(pet, f, at, fwd, SireHigh[pet], Lengths[pet]);
            Attack(pet, f, at, fwd, reach[pet], 1f, Lengths[pet]);
            K.Owner = Mine;
            if (pet == 3) for (int i = 0; i < 6; i++) K.Call(0.6f + 0.26f * i, DebugLeg);
            K.Call(Lengths[pet], DebugEnd);
        }

        private static int _debugLeg;

        private static void DebugLeg()
        {
            int i = _debugLeg++ % 6;
            Vector3 right = Side(_debugDir);
            Vector3 from = i == 0 ? _debugAt : _debugAt + _debugDir * (5f + 4.5f * (i - 1)) + right * (((i - 1) & 1) == 0 ? 5f : -5f);
            Vector3 to = _debugAt + _debugDir * (5f + 4.5f * i) + right * ((i & 1) == 0 ? 5f : -5f);
            Leg(from, to, _debugHeart);
        }

        private static void DebugEnd() { End(_debugPet, _debugHeart, _debugAt, 0.8f); }
    }
}
