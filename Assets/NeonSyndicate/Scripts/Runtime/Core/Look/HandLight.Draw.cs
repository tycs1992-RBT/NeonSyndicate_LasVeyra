using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>Moves every live piece of hand light after the bones were posed (LookArms runs at 2100).</summary>
    [DefaultExecutionOrder(2150)]
    public sealed class HandLightRunner : MonoBehaviour
    {
        private void LateUpdate() { HandLight.Tick(); }
    }

    /// <summary>
    /// Draws the crystal light: a fixed pool of renderers, one draw call for each live echo hand or weapon of light, their
    /// values set through one shared property block. Nothing is allocated while it runs.
    /// </summary>
    public static partial class HandLight
    {
        /// <summary>Most things of light alive at once; the oldest makes room.</summary>
        public const int Most = 40;

        private enum Mode { Free, Thrown, Led, Flash }

        private sealed class Item
        {
            public GameObject Go;
            public Transform T;
            public MeshFilter Filter;
            public MeshRenderer Render;
            public Mode Mode;
            public HandLightShape Shape;
            public HandTone Tone;
            public HandShape Hand, Next;
            public float NextAt = -1f;
            public ArmKind Style;
            public PlayerController Owner;
            public bool Left, Stand;
            public float Born, End, Seconds, Size, Cap = 1f, Shown = 1f;
            public Vector3 From, To, Push;
            public Quaternion Facing;
            public int Stamp;
            /// <summary>The body whose arm it grows out of, its arm of light, and whether that has begun to break.</summary>
            public HumanoidRig Rig;
            public Arm Arm;
            public bool Snapped;
        }

        /// <summary>A led echo hand: it lives in a pooled renderer until it broke or the renderer was needed again.</summary>
        private sealed class LedHand : EchoHand
        {
            public Item On;
            public int Stamp;
            private bool Mine { get { return On != null && On.Stamp == Stamp && On.Mode == Mode.Led; } }
            public override bool Live { get { return Mine && On.End > Time.time; } }
            public override void Set(Vector3 at, Quaternion facing, float size, float shown)
            {
                if (!Live) return;
                On.From = at; On.Facing = facing; On.Size = size; On.Shown = Mathf.Clamp01(shown);
            }
            public override void Shape(HandShape shape, float seconds)
            {
                if (!Live) return;
                On.NextAt = -1f;
                if (On.Hand == shape) return;
                if (seconds > 0.3f) { On.Next = shape; On.NextAt = Time.time + seconds; return; }
                Turn(On, shape);
            }
            public override void Break(Vector3 push)
            {
                if (!Live) return;
                On.End = Time.time; On.Push = push;
            }
        }

        private static readonly int FamilyId = Shader.PropertyToID("_Family"), GrowId = Shader.PropertyToID("_Grow"), BreakId = Shader.PropertyToID("_Break"),
            AxisId = Shader.PropertyToID("_Axis"), SpanId = Shader.PropertyToID("_Span"), PushId = Shader.PropertyToID("_Push"), RimId = Shader.PropertyToID("_Rim");
        private static readonly string[] PlainSlots = { "hot", "storm", "voidlit", "ice" };
        private static Item[] _pool;
        private static Transform _root;
        private static Material _light;
        private static MaterialPropertyBlock _block;
        private static bool _plain, _looked;
        private static int _stamp;

        /// <summary>How many things of light are drawn now (one draw call each).</summary>
        public static int Live
        {
            get
            {
                int n = 0;
                for (int i = 0; _pool != null && _root != null && i < _pool.Length; i++) if (_pool[i].Mode != Mode.Free) n++;
                return n;
            }
        }

        static partial void Reset()
        {
            _pool = null; _root = null; _light = null; _block = null; _plain = false; _looked = false;
            Made.Clear(); Missed.Clear(); ResetGlow(); ResetArms();
        }

        /// <summary>The family and rarity of a style as he wears it now.</summary>
        public static HandTone ToneOf(ArmKind style, bool crowd = false)
        {
            LootGauntletSave worn = LootGauntlets.WornOf(style);
            return new HandTone((WarFamily)((int)style % 4), worn != null ? worn.Rarity : 0, crowd);
        }

        private static bool Ensure()
        {
            if (_root != null && _pool != null) return true;
            GameObject root = new GameObject("Hand light");
            root.AddComponent<HandLightRunner>();
            _root = root.transform;
            _block = new MaterialPropertyBlock();
            if (!_looked)
            {
                _looked = true;
                Shader s = LookMats.On ? Resources.Load<Shader>("Look/Shaders/LookHandLight") : null;
                if (s != null && s.isSupported) _light = new Material(s) { name = "Look hand light" };
                else { _plain = true; Log.Warn("Hand light: the shader LookHandLight is not there, plain crystal is drawn and it shrinks instead of breaking."); }
            }
            _pool = new Item[Most];
            for (int i = 0; i < Most; i++)
            {
                Item it = new Item { Go = new GameObject("Light " + i) };
                it.T = it.Go.transform;
                it.T.SetParent(_root, false);
                it.Filter = it.Go.AddComponent<MeshFilter>();
                it.Render = it.Go.AddComponent<MeshRenderer>();
                it.Render.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                it.Render.receiveShadows = false;
                it.Render.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off;
                it.Render.reflectionProbeUsage = UnityEngine.Rendering.ReflectionProbeUsage.Off;
                it.Go.SetActive(false);
                _pool[i] = it;
            }
            return true;
        }

        private static void Turn(Item it, HandShape shape)
        {
            it.NextAt = -1f;
            HandLightShape next = Hand(shape);
            if (next == null) return;
            it.Hand = shape; it.Shape = next; it.Filter.sharedMesh = next.Mesh;
        }

        private static Item Take(HandLightShape shape, Mode mode, HandTone tone)
        {
            if (shape == null || shape.Mesh == null || !Ensure()) return null;
            Item best = null;
            for (int i = 0; i < _pool.Length; i++)
            {
                Item it = _pool[i];
                if (it.Mode == Mode.Free) { best = it; break; }
                if (best == null || it.Born < best.Born) best = it;
            }
            Loose(best);
            best.Rig = null; best.Snapped = false;
            best.Mode = mode; best.Shape = shape; best.Tone = tone; best.Stamp = ++_stamp;
            best.Born = Time.time; best.End = float.MaxValue; best.Cap = 1f; best.Shown = 1f; best.Push = Vector3.zero; best.Owner = null; best.Stand = false; best.NextAt = -1f;
            best.Filter.sharedMesh = shape.Mesh;
            best.Render.sharedMaterial = _plain ? LookArmShape.Skin(PlainSlots[Mathf.Clamp((int)tone.Family, 0, 3)]) : _light;
            best.Render.enabled = false;
            best.Go.SetActive(true);
            return best;
        }

        static partial void Thrown(HandShape shape, bool left, Vector3 from, Vector3 to, Quaternion facing, float size, float seconds, HandTone tone)
        {
            Item it = Take(Hand(shape, size < HandLightRules.SmallHand), Mode.Thrown, tone);
            if (it == null) return;
            it.Hand = shape; it.Left = left; it.From = from; it.To = to; it.Facing = facing; it.Size = size * (tone.Crowd ? 1.25f : 1f);
            it.Seconds = Mathf.Max(0.02f, seconds); it.End = it.Born + it.Seconds;
            it.Push = (to - from) / it.Seconds * 0.07f;
            Join(it);
            Place(it, Time.time);
        }

        static partial void Led(HandShape shape, bool left, HandTone tone, ref EchoHand hand)
        {
            Item it = Take(Hand(shape), Mode.Led, tone);
            if (it == null) return;
            it.Hand = shape; it.Left = left; it.Shown = 0f; it.Size = 0f;
            Join(it);
            hand = new LedHand { On = it, Stamp = it.Stamp };
        }

        static partial void Flash(PlayerController p, ArmKind style, bool left, float seconds, HandTone tone)
        {
            // A hand that already holds this weapon keeps it longer; it is never poured out twice.
            float end = Time.time + Mathf.Max(0.02f, seconds);
            Item it = Begin(p, style, left, tone);
            if (it != null) it.End = Mathf.Max(it.End, end);
            // The fans come in pairs: the second one flashes in the other hand.
            if (style != ArmKind.GlassFans) return;
            it = Begin(p, style, !left, tone);
            if (it != null) it.End = Mathf.Max(it.End, end);
        }

        /// <summary>True while the weapon of light of this style is in that hand of his (not yet breaking).</summary>
        public static bool Shows(PlayerController p, ArmKind style, bool left)
        {
            for (int i = 0; _pool != null && _root != null && i < _pool.Length; i++)
            {
                Item it = _pool[i];
                if (it.Mode == Mode.Flash && it.Style == style && it.Left == left && it.Owner == p && it.End > Time.time) return true;
            }
            return false;
        }

        /// <summary>
        /// Holds the weapon of light of a style in his hand for as long as this is called every frame: it is poured out at
        /// the first call and breaks when the calls stop. Grown below 1 lets it grow with a charge.
        /// </summary>
        public static void Hold(PlayerController p, ArmKind style, bool left, HandTone tone, float grown = 1f)
        {
            Keep(Begin(p, style, left, tone), grown);
            if (style == ArmKind.GlassFans) Keep(Begin(p, style, !left, tone), grown);
        }

        private static void Keep(Item it, float grown)
        {
            if (it == null) return;
            it.End = Mathf.Max(it.End, Time.time + 0.07f);
            it.Cap = Mathf.Clamp01(grown);
        }

        private static Item Begin(PlayerController p, ArmKind style, bool left, HandTone tone)
        {
            if (p == null || p.Rig == null) return null;
            for (int i = 0; _pool != null && _root != null && i < _pool.Length; i++)
            {
                Item old = _pool[i];
                if (old.Mode == Mode.Flash && old.Style == style && old.Left == left && old.Owner == p && old.End > Time.time) return old;
            }
            Item it = Take(Weapon(style), Mode.Flash, tone);
            if (it == null) return null;
            it.Style = style; it.Left = left; it.Owner = p; it.Stand = style == ArmKind.Glass;
            it.End = Time.time + 0.07f;
            return it;
        }

        /// <summary>Called once a frame after the pose: every live thing follows its hand, flies, grows and breaks.</summary>
        internal static void Tick()
        {
            if (_pool == null || _root == null) return;
            float now = Time.time;
            DebugArmTick(now);
            for (int i = 0; i < _pool.Length; i++) if (_pool[i].Mode != Mode.Free) Place(_pool[i], now);
            ReachOut();
        }

        private static void Place(Item it, float now)
        {
            bool calm = BattleFx.Calm;
            float age = now - it.Born, broken = HandLightRules.Broken(now - it.End, calm), grown = 1f, scale = 1f;
            Vector3 at = it.From, size = Vector3.one;
            Quaternion turn = it.Facing;
            bool mirror = false;
            if (broken >= 1f || (it.Mode == Mode.Flash && (it.Owner == null || it.Owner.Rig == null || it.Owner.Rig.ForearmR == null)))
            {
                Loose(it);
                it.Mode = Mode.Free;
                it.Go.SetActive(false);
                return;
            }
            if (it.Mode == Mode.Flash)
            {
                HumanoidRig rig = it.Owner.Rig;
                Transform arm = it.Left ? rig.ForearmL : rig.ForearmR, hand = it.Left ? rig.HandL : rig.HandR;
                scale = Mathf.Max(0.3f, rig.Scale) / LookArmRules.MadeFor;
                grown = Mathf.Min(it.Cap, HandLightRules.Grown(age, HandLightRules.FlashGrow));
                if (it.Stand && hand != null)
                {
                    // The shield: a pane of light that stands upright a hand's breadth in front of the open palm.
                    Vector3 ahead = it.Owner.transform.forward;
                    at = hand.position + ahead * (0.24f * scale) - Vector3.up * (0.10f * scale);
                    turn = Quaternion.LookRotation(ahead, Vector3.up);
                }
                else
                {
                    // It grows out of the hand, not out of the elbow: the size is taken from the fist outward.
                    float big = HandLightRules.FlashSize(it.Style);
                    turn = arm.rotation;
                    at = arm.position + turn * new Vector3(0f, LookArmRules.ArmLength * scale * (big - 1f) + it.Shape.Near * scale * big, 0f);
                    scale *= big;
                    mirror = it.Left;
                }
            }
            else
            {
                if (it.NextAt > 0f && now >= it.NextAt) Turn(it, it.Next);
                float fly = it.Mode == Mode.Thrown ? Mathf.Clamp01(age / it.Seconds) : 0f;
                if (it.Mode == Mode.Thrown) at = Vector3.Lerp(it.From, it.To, fly);
                // It grows out of his real hand: a led hand leaves his fist for its place, and none hides the enemy from the camera.
                if (it.Rig != null) at = Tied(it, at);
                // The part is a left hand, 1 long, the fingers along +z and the back up: an open hand turns its palm forward.
                if (HandLightRules.PalmFirst(it.Hand)) turn = turn * Quaternion.LookRotation(Vector3.up, Vector3.back);
                scale = it.Size / it.Shape.Unit * (it.Mode == Mode.Thrown ? HandLightRules.ThrownSize(age, it.Size) : HandLightRules.LedSize(it.Shown, it.Size));
                grown = it.Mode == Mode.Thrown ? HandLightRules.Grown(age, HandLightRules.ThrowGrow) : it.Shown;
                mirror = !it.Left;
                Vector3 middle = HandLightRules.Middle(it.Hand) * scale;
                if (mirror) middle.x = -middle.x;
                at -= turn * middle;
                if (it.Mode == Mode.Thrown && fly < 1f)
                {
                    Vector3 way = Quaternion.Inverse(turn) * (it.To - it.From).normalized;
                    size += new Vector3(Mathf.Abs(way.x), Mathf.Abs(way.y), Mathf.Abs(way.z)) * (HandLightRules.Stretch - 1f);
                }
            }
            if (scale <= 0.0005f) { it.Render.enabled = false; return; }
            if (_plain) scale *= 1f - broken;
            size *= scale;
            if (mirror) size.x = -size.x;
            it.T.SetPositionAndRotation(at, turn);
            it.T.localScale = size;
            it.Render.enabled = true;
            if (_plain)
            {
                if (it.Arm != null) ArmTick(it, age, broken, calm, at, turn * Vector3.forward, scale, new Color(0f, 0f, 0f, 0f));
                return;
            }
            HandLightShape s = it.Shape;
            float spread = s.Size * (calm ? 0.3f : 0.6f) * (it.Tone.Crowd ? 1.3f : 1f);
            Vector3 push = it.Mode == Mode.Flash ? (Vector3)s.Axis * (s.Length * 0.5f) : it.T.InverseTransformVector(it.Push);
            Color rim = new Color(0f, 0f, 0f, 0f);
            if (it.Tone.Rarity >= HandLightRules.RimFrom)
            {
                rim = GearSystem.RarityColor((Rarity)Mathf.Clamp(it.Tone.Rarity, 0, 5)) * 1.8f;
                rim.a = 1f;
            }
            _block.SetFloat(FamilyId, (int)it.Tone.Family);
            _block.SetFloat(GrowId, Mathf.Clamp01(grown));
            _block.SetFloat(BreakId, broken);
            // A hand breaks from the fingertips to the wrist; a weapon of light all over at once.
            _block.SetFloat(OrderId, it.Mode == Mode.Flash ? 0f : 1f);
            _block.SetVector(AxisId, s.Axis);
            _block.SetVector(SpanId, new Vector4(s.Length, s.Wide, spread, (it.Stamp % 97) * 0.37f));
            _block.SetVector(PushId, push);
            _block.SetColor(RimId, rim);
            it.Render.SetPropertyBlock(_block);
            if (it.Arm != null) ArmTick(it, age, broken, calm, at, turn * Vector3.forward, scale, rim);
        }

        /// <summary>
        /// Where a hand that is tied to his arm is drawn: a led hand comes out of his fist, and a hand that has left him is
        /// moved aside when it would hide the enemy he fights from the camera.
        /// </summary>
        private static Vector3 Tied(Item it, Vector3 at)
        {
            Vector3 wrist, way;
            float body;
            if (!Cuff(it.Rig, it.Left, out wrist, out way, out body)) return at;
            Vector3 fist = wrist + way * (0.08f * body);
            if (it.Mode == Mode.Led) at = Vector3.Lerp(fist, at, HandLightRules.Out(it.Shown));
            PlayerController p = Game.Player;
            PlayerCombat c = p != null ? p.Combat : null;
            CharacterBase foe = c != null ? (c.LockTarget != null ? c.LockTarget : c.SoftTarget) : null;
            if (foe == null || foe.IsDead || Game.Cam == null) return at;
            float gone = Mathf.Clamp01(((at - fist).magnitude - HandLightRules.AsideFrom) / 0.8f);
            if (gone <= 0f) return at;
            float size = it.Size * (it.Mode == Mode.Thrown ? 1f : it.Shown);
            return at + HandLightRules.Aside(Game.Cam.transform.position, foe.ChestPosition, at, size * 0.35f) * gone;
        }

        /// <summary>
        /// For a look at it: 0 to 4 throws the five hands (fist, palm, spread, claw, grip) in the four families, side by
        /// side, away from the player; 5 to 16 flashes the weapon of light of one of the twelve styles in his right hand.
        /// </summary>
        public static void DebugShow(int what)
        {
            PlayerController p = Game.Player;
            if (p == null) return;
            if (what >= 5)
            {
                ArmKind style = (ArmKind)Mathf.Clamp(what - 5, 0, GauntletRules.Forms - 1);
                Style(p, style, false, 1.5f, new HandTone((WarFamily)((int)style % 4), 3, false));
                return;
            }
            HandShape[] shapes = { HandShape.Fist, HandShape.Palm, HandShape.Spread, HandShape.Claw, HandShape.Grip };
            Transform t = p.transform;
            for (int f = 0; f < 4; f++)
            {
                Vector3 from = t.position + Vector3.up * 1.3f + t.right * ((f - 1.5f) * 1.3f) + t.forward * 1.2f;
                Throw(shapes[Mathf.Clamp(what, 0, 4)], f % 2 == 0, from, from + t.forward * 5f, Quaternion.LookRotation(t.forward, Vector3.up), 1.1f, 1.6f, new HandTone((WarFamily)f, f + 1, false));
            }
        }
    }
}
