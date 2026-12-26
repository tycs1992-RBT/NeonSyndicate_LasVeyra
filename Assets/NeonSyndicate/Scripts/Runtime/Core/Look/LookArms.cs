using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// Look Revamp: the pair of crystal gloves Malik wears. Both hands show the family and rarity of his first style, a thin
    /// band on both wrists glows in the family of the second. Nothing of a weapon stands on his arms: the weapon of a style
    /// is crystal light (HandLight) that is poured out of the hand while a move of the style runs and breaks when it ends.
    /// The names of the old arms stay (Want, Growth, Kick, Fist, Swing), so everything that led them leads the gloves.
    /// </summary>
    [DefaultExecutionOrder(2100)]
    public sealed class LookArms : MonoBehaviour
    {
        /// <summary>How far the crystal is out while he walks about, and while a gun or a steering wheel is in his hands.</summary>
        public const float Rest = 0.55f, Roots = 0.06f;
        /// <summary>How far the old bracer is out while the glove parts are missing, and the most Worn tells of a growth.</summary>
        public const float Glove = 0.14f;
        /// <summary>How much of its light the lamp of a hand keeps while the hand hangs at his side.</summary>
        private const float LampAtRest = 0f;
        /// <summary>The lamp of the arm stands so far before the fist (metres), or it burns a white spot into the back of the glove. Round the fist itself the glove has its own light.</summary>
        private const float LampBefore = 0.26f;
        /// <summary>How far the knuckles lie from the wrist along the hand, in metres on a body of scale 1.</summary>
        public const float Knuckles = 0.086f;

        private static LookArms _live;
        private static readonly int EyeId = Shader.PropertyToID("_LookEye");

        /// <summary>The charge of the cannon or the bow, and how cracked the shield is (both 0 to 1).</summary>
        public float Charge, Cracks;
        /// <summary>The wanted growth of both arms, 0 folded to 1 out.</summary>
        public float Want = Rest;
        /// <summary>A cut runs now, and it is the left arm that cuts.</summary>
        public bool Cutting, CutLeft;
        /// <summary>The shield itself stands in front of him (its grip stays on the arm without it).</summary>
        public bool PaneUp;

        /// <summary>
        /// The whip or the hook chain lashes to this point now: share runs 0 to 1 over the blow (below 0: it hangs at rest),
        /// and it is the chain of the left arm. Set every frame while the blow runs.
        /// </summary>
        public float LashShare = -1f;
        public Vector3 LashTo;
        public bool LashLeft;

        /// <summary>The spear, or the fans, left the hand: only their roots stay on the arm until they are back.</summary>
        public bool SpearOut, FansOut;

        /// <summary>One of the two arms.</summary>
        private sealed class Side
        {
            public readonly LookArmShape[] Shapes = new LookArmShape[GauntletRules.Forms];
            public bool Left, Worn;
            public ArmKind Kind;
            public int Level = 1;
            public float Growth, Pane, Kick;
            public Light Lamp;
            /// <summary>The Glass fans whose twin still lies in the other hand.</summary>
            public LookArmShape Fans;
            public Transform Stand;
            public readonly int[] Built = new int[GauntletRules.Forms];
            public LookWhip Whip, Chain;
            public LookBow Bow;
            public LookGlove Glove;
            /// <summary>The old bracer that stands in while the glove parts are missing.</summary>
            public LookArmShape Bracer;
            /// <summary>Two points on the weapon of this arm, its middle and its tip: the ribbon of a cut runs between them.</summary>
            public Transform Mid, Tip;
        }

        private readonly Side _right = new Side(), _left = new Side { Left = true };
        private PlayerController _player;
        private HumanoidRig _rig;
        private Transform _ball, _halo;
        private LineRenderer[] _sparks;
        private float _nextSpark;
        private int _warm, _core = 1;

        /// <summary>Forgets the live one (the objects went with the scene).</summary>
        public static void ResetStatics()
        {
            _live = null;
            LookArmShape.ResetStatics();
            LookArmFx.ResetStatics();
            LookGlove.ResetStatics();
            LookGloveNamed.ResetStatics();
        }

        /// <summary>The arms of this player, made again when his body was rebuilt. Null without a body.</summary>
        public static LookArms Of(PlayerController p)
        {
            if (p == null || p.Rig == null || p.Rig.ForearmR == null || p.Rig.ForearmL == null) return null;
            if (_live != null && _live._rig == p.Rig && _live._player == p) return _live;
            if (_live != null) Destroy(_live.gameObject);
            GameObject go = new GameObject("Look gauntlets");
            _live = go.AddComponent<LookArms>();
            _live._player = p;
            _live._rig = p.Rig;
            _live.Prepare();
            return _live;
        }

        /// <summary>How far the main hand has grown, 0 folded to 1 out.</summary>
        public float Growth { get { return _right.Growth; } }

        /// <summary>Puts a form on each arm. A form that comes new to an arm breaks out of the bracer again.</summary>
        public void Wear(ArmKind main, ArmKind off, int mainLevel, int offLevel)
        {
            Put(_right, main, mainLevel);
            Put(_left, off, offLevel);
        }

        private void Put(Side s, ArmKind kind, int level)
        {
            if (s.Worn && s.Kind == kind && s.Level == level) return;
            bool news = !s.Worn || s.Kind != kind;
            if (s.Worn && news)
            {
                if (Game.Fx != null && Want > 0.4f) Game.Fx.CrystalBurst(Wrist(s.Left), LookPower.Light(ArmRules.Family(kind)), 8, 1.6f);
            }
            s.Worn = true;
            s.Kind = kind;
            s.Level = level;
            if (!news) return;
            s.Growth = Mathf.Min(s.Growth, 0.22f);
            s.Pane = 0f;
            s.Kick = 1f;
            Charge = 0f;
        }

        /// <summary>The shield left his arm (thrown or broken): the pane is gone at once and can grow again.</summary>
        public void DropPane()
        {
            PaneUp = false;
            _right.Pane = 0f;
            _left.Pane = 0f;
        }

        /// <summary>A short jolt and flare of the main hand, or of the off hand: a shot, a hit, something caught.</summary>
        public void Kick(float strength, bool left = false)
        {
            Side s = left ? _left : _right;
            s.Kick = Mathf.Max(s.Kick, strength);
        }

        /// <summary>The middle of the ball of lightning in front of the main fist.</summary>
        public Vector3 Muzzle { get { return Fist(false); } }

        /// <summary>The knuckles of the main (right) or off (left) hand: where everything that leaves his fist starts.</summary>
        public Vector3 Fist(bool left)
        {
            Transform hand = _rig == null ? null : left ? _rig.HandL : _rig.HandR;
            return hand != null ? hand.TransformPoint(0f, -Knuckles * _rig.Scale, 0f) : transform.position;
        }

        /// <summary>The wrist of an arm.</summary>
        public Vector3 Wrist(bool left)
        {
            Transform hand = _rig == null ? null : left ? _rig.HandL : _rig.HandR;
            return hand != null ? hand.position : transform.position;
        }

        /// <summary>The body these arms sit on (for looks that hang more on its bones).</summary>
        public HumanoidRig Rig { get { return _rig; } }

        /// <summary>What an arm wears now and how far it is out, for looks that grow over a form. False for a bare arm.</summary>
        public bool Worn(bool left, out ArmKind kind, out float growth, out float pane)
        {
            Side s = left ? _left : _right;
            kind = s.Kind; growth = Mathf.Min(s.Growth, Glove); pane = 0f;
            return s.Worn;
        }

        private LookArmShape Shape(Side s, ArmKind kind)
        {
            int i = (int)kind, level = Gauntlets.Level(kind), key = level * 100 + _core;
            if (s.Shapes[i] != null && s.Built[i] != key)
            {
                // A new level of mastery or a grown core: the arm is built again with its new crystal.
                s.Shapes[i].Remove();
                s.Shapes[i] = null;
            }
            if (s.Shapes[i] == null)
            {
                s.Built[i] = key;
                s.Shapes[i] = new LookArmShape(kind, Whole(kind, level, _core), s.Left ? _rig.ForearmL : _rig.ForearmR, s.Left ? _rig.HandL : _rig.HandR, s.Stand,
                    s.Left ? _rig.UpperArmL : _rig.UpperArmR, Mathf.Max(0.3f, _rig.Scale), s.Left);
            }
            return s.Shapes[i];
        }

        /// <summary>Everything an arm wears: the form, the clusters of its mastery and the core.</summary>
        private static ArmPiece[] Whole(ArmKind kind, int level, int core)
        {
            ArmPiece[] form = LookArmRules.Pieces(kind), ranks = LookArmRules.Ranks(GauntletRules.Family(kind), level), heart = LookArmRules.Core(core);
            ArmPiece[] all = new ArmPiece[form.Length + ranks.Length + heart.Length];
            form.CopyTo(all, 0);
            ranks.CopyTo(all, form.Length);
            heart.CopyTo(all, form.Length + ranks.Length);
            return all;
        }

        /// <summary>
        /// The weapon of light of the style on this arm: poured out when a move of the style begins, held while it runs,
        /// broken when it ends. The pane of the shield stands while he guards, the cannon and the bow grow with the charge.
        /// </summary>
        private void Flashes(Side s)
        {
            HandTone tone = HandLight.ToneOf(s.Kind);
            bool loose = s.Kind == ArmKind.StormWhip || s.Kind == ArmKind.VoidHook;
            bool away = (s.Kind == ArmKind.StormSpear && SpearOut) || (s.Kind == ArmKind.GlassFans && FansOut);
            if (s.Kind == ArmKind.Glass && PaneUp) HandLight.Hold(_player, s.Kind, s.Left, tone, Mathf.Max(0.3f, s.Pane));
            else if (!s.Left && Charge > 0.02f && (s.Kind == ArmKind.Storm || s.Kind == ArmKind.GlassBow)) HandLight.Hold(_player, s.Kind, false, tone, 0.25f + 0.75f * Charge);
            // A blow of the style: its caller flashed the weapon already (HandLight.Style), maybe in the other hand. Only a cut
            // that nobody flashed gets its weapon here, so it is never there twice.
            else if (Cutting && CutLeft == s.Left && !away && (s.Kind == ArmKind.GlassFans || !HandLight.Shows(_player, s.Kind, !s.Left))) HandLight.Hold(_player, s.Kind, s.Left, tone);
            else if (loose && LashShare >= 0f && LashLeft == s.Left) HandLight.Hold(_player, s.Kind, s.Left, tone);
        }

        /// <summary>The glove of an arm; while its parts are missing the old bracer of the first style stays, close to the arm.</summary>
        private void Gloves(Side s, ArmKind first, ArmKind second, float dt)
        {
            if (_player.MorphDepth >= 2)
            {
                // One with a grown pet his arms are its arms: they have grown gauntlets of their own.
                if (s.Glove != null && s.Glove.Ready) s.Glove.Remove();
                if (s.Bracer != null) s.Bracer.Pose(0f, 0f, 0f, 0f);
                return;
            }
            if (s.Glove == null) s.Glove = new LookGlove(_rig, s.Left);
            LootGauntletSave shell = LootGauntlets.WornOf(first);
            s.Glove.Show(GauntletRules.Family(first), shell != null ? shell.Rarity : 0, shell != null && shell.Named >= 0, GauntletRules.Family(second), second != first, Charge + s.Kick);
            LookGloveNamed.Wear(_rig, s.Left, shell != null ? shell.Named : -1, Charge + s.Kick, s.Glove != null ? s.Glove.CrestRoot : null);
            LookArmShape stand = s.Glove.Ready ? null : Shape(s, first);
            if (s.Bracer != null && s.Bracer != stand) s.Bracer.Pose(0f, 0f, 0f, 0f);
            s.Bracer = stand;
            if (stand != null) stand.Pose(Glove, 0f, 1f, dt);
        }

        private void Prepare()
        {
            Ready(_right, "Right");
            Ready(_left, "Left");
            GameObject ball = Shapes.MeshObject("Ball", Shapes.SphereMesh, new[] { Mats.Emissive(new Color(0.82f, 0.90f, 1f), 4f) }, transform, false);
            GameObject halo = Shapes.MeshObject("Halo", Shapes.QuadMesh, new[] { Mats.Glow(new Color(0.10f, 0.52f, 0.62f, 0.55f)) }, transform, false);
            _ball = ball.transform;
            _halo = halo.transform;
            ball.SetActive(false);
            halo.SetActive(false);
            _sparks = new LineRenderer[4];
            for (int i = 0; i < _sparks.Length; i++)
            {
                _sparks[i] = LookArmFx.Line(transform, 7);
                _sparks[i].widthMultiplier = 0.014f;
                _sparks[i].enabled = false;
            }
        }

        private void Ready(Side s, string name)
        {
            s.Stand = new GameObject("Stand " + name).transform;
            s.Stand.SetParent(transform, false);
            GameObject lamp = new GameObject("Light " + name);
            lamp.transform.SetParent(transform, false);
            s.Lamp = lamp.AddComponent<Light>();
            s.Lamp.type = LightType.Point;
            // Short: the gauntlet lights the ground and what it hits, it does not paint his whole coat.
            s.Lamp.range = 0.8f;
            s.Lamp.shadows = LightShadows.None;
            s.Lamp.enabled = false;
            // The two points of the ribbon ride on the forearm bone itself, so they are never a frame behind it.
            Transform forearm = s.Left ? _rig.ForearmL : _rig.ForearmR;
            s.Mid = new GameObject("Swing mid").transform;
            s.Tip = new GameObject("Swing tip").transform;
            s.Mid.SetParent(forearm, false);
            s.Tip.SetParent(forearm, false);
        }

        /// <summary>The middle of the weapon of the main (right) or off (left) arm: one end of the ribbon of a cut.</summary>
        public Transform SwingMid(bool left) { return left ? _left.Mid : _right.Mid; }

        /// <summary>The tip of the weapon of the main (right) or off (left) arm: the cutting end of the ribbon.</summary>
        public Transform SwingTip(bool left) { return left ? _left.Tip : _right.Tip; }

        /// <summary>
        /// The ribbon of a cut on one arm, in the language of the family it wears, for the hit window and 0.12 s more
        /// (BattleFx.Swing). Power 0.5 light, 1 heavy, 1.6 charged.
        /// </summary>
        public void Swing(bool left, float seconds, float power)
        {
            Side s = left ? _left : _right;
            if (!s.Worn || s.Mid == null || s.Tip == null) return;
            PlaceSwing(s);
            BattleFx.Swing(GauntletRules.Family(s.Kind), s.Mid, s.Tip, seconds, power);
        }

        private void LateUpdate()
        {
            if (_player == null || _rig == null || _rig.ForearmR == null)
            {
                Destroy(gameObject);
                return;
            }
            float dt = Time.deltaTime;
            if (Time.frameCount % 30 == 0) _core = HearthCore.Level();
            Side cannon = null;
            ArmKind first = _right.Worn ? _right.Kind : _left.Kind, second = _left.Worn ? _left.Kind : first;
            for (int i = 0; i < 2; i++)
            {
                Side s = i == 0 ? _right : _left;
                if (!s.Worn) continue;
                s.Growth = Mathf.MoveTowards(s.Growth, Want, dt / (Want > s.Growth ? ArmRules.GrowSeconds : ArmRules.FoldSeconds));
                s.Pane = Mathf.MoveTowards(s.Pane, PaneUp && s.Kind == ArmKind.Glass ? 1f : 0f, dt / (PaneUp ? 0.12f : 0.25f));
                s.Kick = Mathf.MoveTowards(s.Kick, 0f, dt * 4f);
                if (s.Kind == ArmKind.Glass) PlaceStand(s);
                Gloves(s, first, second, dt);
                Flashes(s);
                // The ball of lightning hangs in front of the fist only while the cannon charges or has just fired.
                if (s.Kind == ArmKind.Storm && (Charge > 0.02f || s.Kick > 0.05f)) cannon = s;
                Shine(s);
            }
            if (cannon != null) Lightning(cannon);
            else if (_ball.gameObject.activeSelf) HideBall();
            Trail();
            Warm();
        }

        /// <summary>
        /// While an arm cuts, one sharp ribbon runs between the middle and the tip of its weapon, in the language of its
        /// family (BattleFx.Swing). The soft wide streak that used to float in front of his head and chest is gone.
        /// </summary>
        private void Trail()
        {
            for (int i = 0; i < 2; i++)
            {
                Side s = i == 0 ? _right : _left;
                if (!s.Worn || s.Mid == null || s.Tip == null) continue;
                PlaceSwing(s);
                if (!Cutting || CutLeft != s.Left || s.Growth <= 0.4f) continue;
                if (!BattleFx.SwingHold(s.Tip)) BattleFx.Swing(GauntletRules.Family(s.Kind), s.Mid, s.Tip, 0.06f, CutPower());
            }
        }

        /// <summary>How strong the cut that runs now is: 0.5 a light blow, 1 a heavy one or a move of the form, 1.6 fully charged.</summary>
        private float CutPower()
        {
            PlayerCombat c = _player != null ? _player.Combat : null;
            MeleeMove m = c != null ? c.CurrentMove : null;
            if (m == null) return 1f;
            if (c.Charged >= 0.99f) return 1.6f;
            return m.Kind == MoveKind.Light ? 0.5f : 1f;
        }

        /// <summary>Puts the two points of the ribbon on the weapon: along the forearm for a stiff form, out on the lash while a whip or a chain flies.</summary>
        private void PlaceSwing(Side s)
        {
            bool loose = s.Kind == ArmKind.StormWhip || s.Kind == ArmKind.VoidHook;
            if (loose && LashShare >= 0f && LashLeft == s.Left)
            {
                Vector3 fist = Fist(s.Left), end = Vector3.Lerp(fist, LashTo, Mathf.Clamp01(LashShare * 2f));
                s.Tip.position = end;
                s.Mid.position = Vector3.Lerp(fist, end, 0.55f);
                return;
            }
            float tip = BattleFxFamilyRules.WeaponTip(LookArmRules.Tip(s.Kind), LookArmRules.ArmLength, !loose), mid = BattleFxFamilyRules.WeaponMid(tip, LookArmRules.ArmLength);
            float side = (s.Left ? -0.05f : 0.05f) * _rig.Scale;
            s.Tip.localPosition = new Vector3(side, -tip * _rig.Scale, 0f);
            s.Mid.localPosition = new Vector3(side, -mid * _rig.Scale, 0f);
        }

        /// <summary>One weapon of light he owns is made ready at a time, so its first flash does not stutter.</summary>
        private void Warm()
        {
            if (_warm >= GauntletRules.Forms || Time.frameCount % 30 != 0) return;
            ArmKind k = (ArmKind)_warm;
            if (Gauntlets.Earned(k)) HandLight.Weapon(k);
            _warm++;
        }

        private void HideBall()
        {
            _ball.gameObject.SetActive(false);
            _halo.gameObject.SetActive(false);
            for (int i = 0; i < _sparks.Length; i++) _sparks[i].enabled = false;
        }

        /// <summary>The shield stands upright in front of the forearm that carries it and leans back a little when it is hit.</summary>
        private void PlaceStand(Side s)
        {
            float size = _rig.Scale, hand = s.Left ? 1f : -1f;
            Vector3 ahead = _player.transform.forward, side = _player.transform.right * hand;
            Vector3 at = Vector3.Lerp(s.Left ? _rig.ForearmL.position : _rig.ForearmR.position, s.Left ? _rig.HandL.position : _rig.HandR.position, 0.6f)
                + ahead * ((0.20f - 0.06f * s.Kick) * size) + side * (0.05f * size) - Vector3.up * (0.22f * size);
            s.Stand.SetPositionAndRotation(at, Quaternion.LookRotation(ahead, Vector3.up) * Quaternion.Euler(-7f - 9f * s.Kick, -5f * hand, 3f * hand));
        }

        private void Lightning(Side s)
        {
            bool calm = Game.CrystalCombat != null && Game.CrystalCombat.ReducedEffects;
            float size = Mathf.Clamp01(s.Growth * 1.7f - 0.7f) * (0.050f + (s.Left ? 0f : 0.115f * Charge) + 0.05f * s.Kick) * _rig.Scale;
            bool on = size > 0.004f;
            if (_ball.gameObject.activeSelf != on)
            {
                _ball.gameObject.SetActive(on);
                _halo.gameObject.SetActive(on);
            }
            Vector3 at = Fist(s.Left);
            float beat = calm ? 1f : 1f + 0.12f * Mathf.Sin(Time.time * 47f);
            _ball.position = at;
            _ball.localScale = Vector3.one * (size * beat);
            _halo.position = at;
            // Light never covers his body: the glow around the ball stays within a hand's breadth of it.
            _halo.localScale = Vector3.one * Mathf.Min(BattleFxFamilyRules.BodyReach, size * 5.5f * beat);
            if (Game.Cam != null) _halo.rotation = Game.Cam.transform.rotation;
            if (Time.time < _nextSpark) return;
            _nextSpark = Time.time + 0.045f;
            Transform arm = s.Left ? _rig.ForearmL : _rig.ForearmR;
            float push = s.Left ? 0f : Charge;
            for (int i = 0; i < _sparks.Length; i++)
            {
                bool lit = on && Random.value < (calm ? 0.25f : 0.35f + 0.6f * push);
                _sparks[i].enabled = lit;
                if (!lit) continue;
                float a = Random.value * 6.283f, wide = (0.10f + 0.06f * push) * _rig.Scale;
                Vector3 rim = arm.TransformPoint(Mathf.Cos(a) * wide, -(0.36f + 0.08f * Random.value) * _rig.Scale, Mathf.Sin(a) * wide);
                LookArmFx.Zigzag(_sparks[i], at, rim, 0.035f + 0.05f * push);
            }
        }

        private void Shine(Side s)
        {
            bool calm = Game.CrystalCombat != null && Game.CrystalCombat.ReducedEffects;
            WarFamily f = GauntletRules.Family(s.Kind);
            float flick = f == WarFamily.Ember && !calm ? 0.88f + 0.12f * Mathf.PerlinNoise(Time.time * 11f, s.Left ? 0.7f : 0.3f) : 1f;
            // With only the roots out (a gun in the hand, a vehicle) the glove stays dark: the lamp sits inside the fist and would
            // paint the leather like hot iron.
            float grown = Mathf.Clamp01((s.Growth - Roots - 0.03f) / (1f - Roots - 0.03f));
            s.Lamp.color = LookPower.Light(ArmRules.Family(s.Kind));
            float push = s.Left ? 0f : Charge;
            // On a dark night the picture opens up to three times: the lamp goes down with it, or his face burns white.
            float eye = Mathf.Pow(Mathf.Max(1f, Shader.GetGlobalFloat(EyeId)), -0.7f);
            // Under the sun a small lamp must not paint his whole coat: it is at its full strength only after dark.
            float sun = Game.Atmo != null ? Mathf.Lerp(0.55f, 1f, Mathf.Clamp01(Game.Atmo.NightFactor)) : 1f;
            // A hand that hangs at his side is a hand's breadth from his coat: there the lamp is almost out, and it comes up as
            // the fist goes out, is charged or strikes.
            Vector3 at = Vector3.Lerp(Wrist(s.Left), Fist(s.Left), 0.6f), off = at - _player.transform.position;
            off.y = 0f;
            float away = Mathf.Max(Mathf.InverseLerp(0.42f, 0.70f, off.magnitude / Mathf.Max(0.3f, _rig.Scale)), Mathf.Max(push * 0.7f, s.Kick));
            s.Lamp.enabled = grown > 0f && away > 0.02f;
            s.Lamp.intensity = eye * sun * Mathf.Lerp(LampAtRest, 1f, away) * BattleFx.OwnLight * grown * (f == WarFamily.Void ? 0.6f * BattleFx.VoidGlow : f == WarFamily.Glass ? 0.45f : 0.7f) * flick * (1f + push * 0.5f + s.Kick * 0.8f);
            s.Lamp.transform.position = s.Pane > 0.3f ? s.Stand.position + _player.transform.forward * 0.25f : at + off.normalized * LampBefore;
        }

        private void OnDestroy()
        {
            for (int i = 0; i < GauntletRules.Forms; i++)
            {
                if (_right.Shapes[i] != null) _right.Shapes[i].Remove();
                if (_left.Shapes[i] != null) _left.Shapes[i].Remove();
            }
            for (int i = 0; i < 2; i++)
            {
                Side s = i == 0 ? _right : _left;
                if (s.Whip != null) s.Whip.Remove();
                if (s.Chain != null) s.Chain.Remove();
                if (s.Bow != null) s.Bow.Remove();
                if (s.Glove != null) s.Glove.Remove();
                if (s.Mid != null) Destroy(s.Mid.gameObject);
                if (s.Tip != null) Destroy(s.Tip.gameObject);
            }
            if (_live == this) _live = null;
        }

        /// <summary>
        /// For pictures: every form fully grown, side by side in front of a point, each on a plain dark arm. Destroy the
        /// returned object to take them away.
        /// </summary>
        public static GameObject ShowAll(Vector3 at, Quaternion turn)
        {
            GameObject root = new GameObject("Look arm weapons on show");
            root.transform.SetPositionAndRotation(at, turn);
            Material cloth = Mats.Solid(new Color(0.09f, 0.075f, 0.07f), 0.25f);
            for (int i = 0; i < GauntletRules.Forms; i++)
            {
                Transform arm = new GameObject(GauntletRules.Names[i]).transform;
                arm.SetParent(root.transform, false);
                // Held up like raised fists, the back of the hand towards whoever looks.
                arm.localPosition = new Vector3((i - (GauntletRules.Forms - 1) * 0.5f) * 0.9f, 0.95f, 0f);
                arm.localRotation = Quaternion.LookRotation(Vector3.right, Vector3.down);
                GameObject sleeve = Shapes.MeshObject("Sleeve", Shapes.CylinderMesh, new[] { cloth }, arm, true);
                sleeve.transform.localPosition = new Vector3(0f, -0.11f, 0f);
                sleeve.transform.localScale = new Vector3(0.115f, 0.17f, 0.115f);
                Transform hand = new GameObject("Hand").transform;
                hand.SetParent(arm, false);
                hand.localPosition = new Vector3(0f, -LookArmRules.ArmLength, 0f);
                Transform stand = new GameObject("Stand").transform;
                stand.SetParent(root.transform, false);
                stand.localPosition = arm.localPosition + new Vector3(0f, 0.12f, 0.34f);
                LookArmShape shape = new LookArmShape((ArmKind)i, arm, hand, stand, LookArmRules.MadeFor, false);
                shape.Pose(1f, 1f, 0f, 0f);
                if (i == (int)ArmKind.Glass) shape.Crack(0.5f);
            }
            return root;
        }
    }
}
