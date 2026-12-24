using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>Two forces pressing against each other. Set it every frame; End decides it.</summary>
    public sealed class ClashLook
    {
        internal BattleFx.ClashBody Body;

        /// <summary>Where both sides stand and who is winning: -1 they, 0 even, 1 me. The meeting point moves towards the loser.</summary>
        public void Set(Vector3 mineAt, Vector3 theirsAt, float balance) { if (Body != null) Body.Set(mineAt, theirsAt, balance); }

        /// <summary>The player pressed: sparks of both lights fly off sideways and the meeting point kicks.</summary>
        public void Press() { if (Body != null) Body.Press(); }

        /// <summary>The clash is decided: the winner's light goes through the loser and the loser's crystal breaks.</summary>
        public void End(bool iWon) { if (Body != null) Body.Decide(iWon); }
    }

    public static partial class BattleFx
    {
        private const int PropCap = 8, ClashCap = 3;

        /// <summary>The family of the player's main hand, for looks that show both sides. It follows BattleHooks.Swapped by itself; set it once at the start of a fight.</summary>
        public static WarFamily Mine = WarFamily.Glass;

        private static readonly Prop[] _props = new Prop[PropCap];
        private static readonly List<ClashBody> _clashes = new List<ClashBody>();
        private static int _nextProp;

        /// <summary>The pane of a guard: the one small solid piece an answer may leave in the air.</summary>
        private struct Prop
        {
            public Transform T;
            public MeshFilter Filter;
            public MeshRenderer Render;
            public float Age, Life, Size;
            public Vector3 Facing, At;
        }

        private static void ResetAnswers()
        {
            for (int i = 0; i < PropCap; i++) _props[i] = default(Prop);
            _nextProp = 0;
            Mine = WarFamily.Glass;
            ResetMoments();
        }

        private static void ResetClashes() { _clashes.Clear(); }

        private static void OnSwapped(ArmKind main, ArmKind off) { Mine = GauntletRules.Family(main); }

        private static void PutPane(Mesh mesh, Material mat, Vector3 facing, Vector3 at, float size, float life)
        {
            int i = _nextProp;
            _nextProp = (i + 1) % PropCap;
            Prop p = _props[i];
            if (p.T == null)
            {
                p.Render = Part("Answer", Root, null, null);
                p.Filter = p.Render.GetComponent<MeshFilter>();
                p.T = p.Render.transform;
            }
            p.Filter.sharedMesh = mesh;
            p.Render.sharedMaterial = mat;
            p.Render.enabled = true;
            p.Age = 0f;
            p.Life = life;
            p.Size = size;
            p.Facing = facing;
            p.At = at;
            _props[i] = p;
            StepProp(i, 0f);
        }

        /// <summary>
        /// The look of one of the five answers. At is where it happens (the pane, the hand, the body), from is where the
        /// attack came from, f the family of the attack. Three of them are moments nobody may miss, each its own picture:
        /// Catch (the bolt stops, winds into the off hand, the arm wears its crystal), Slip (a ghost of glass stays behind
        /// and the blow breaks it), Clash (the end of a clash, when no ClashLook showed it already). Guard and Parry stay
        /// small: a pane with a few chips, a check mark of light. Sizes and seconds come from AnswerFeel.
        /// </summary>
        public static void Answer(BattleAnswer a, Vector3 at, Vector3 from, WarFamily f, float size)
        {
            if (a == BattleAnswer.None || Root == null) return;
            float s = Mathf.Clamp(size, 0.3f, 3f);
            Vector3 back = from - at;
            if (back.sqrMagnitude < 1e-4f) back = Vector3.forward;
            back.Normalize();
            PlayerController player = Game.Player;
            bool mine = player != null && (player.ChestPosition - at).sqrMagnitude < 6.25f;
            switch (a)
            {
                case BattleAnswer.Guard:
                    float pane = AnswerFeel.Of(a, false).Size * s;
                    PutPane(PlateMesh(Mine), Lit(Mine), back, at, pane * 1.1f, AnswerFeel.Of(a, false).Seconds);
                    Shards(f, at + back * 0.1f, back + Vector3.up * 0.3f, 4f, 0.9f, 0.07f * s, 0.45f, 4);
                    Motes(f, at + back * 0.1f, back, 3f, 1f, 0.04f * s, 0.3f, 3);
                    break;
                case BattleAnswer.Parry:
                    PutMoment(MomentParry, f, Mine, at, back, s);
                    Motes(f, at, back + Vector3.up, 5f, 0.8f, 0.045f * s, 0.22f, Calm ? 3 : 6);
                    Glint(at, f, 2.5f, 4f, 0.1f);
                    break;
                case BattleAnswer.Catch:
                    if (mine && player.Rig != null && player.Rig.HandL != null && player.Rig.ForearmL != null)
                    {
                        Catch(player.Rig.ForearmL, player.Rig.HandL, from, f, PlayerCombat.CaughtSeconds, s);
                        break;
                    }
                    PutMoment(MomentCatch, f, Mine, at, back, s);
                    break;
                case BattleAnswer.Slip:
                    MomentBody ghost = PutMoment(MomentSlip, f, Mine, at, back, s);
                    if (!mine) break;
                    if (ghost != null) ghost.OnPlayer = true;
                    AnswerFeelRow slip = AnswerFeel.Of(a, Calm);
                    ScreenDim(slip.Dim, slip.SlowSeconds + 0.1f);
                    if (Game.Fx != null && player.Rig != null && player.Rig.Body != null) Game.Fx.TravelAfterimage(player.Rig.Body, 0.38f);
                    break;
                default:
                    // The clash itself shows its own end (ClashBody.Decide); this is for a clash that had no look.
                    if (Time.unscaledTime - _clashEndedAt < 0.5f) break;
                    ClashEnded(at, back, Mine, f, true, s);
                    break;
            }
        }

        /// <summary>The picture of a decided clash at the point where the two met. toLoser points at the one who lost.</summary>
        private static void ClashEnded(Vector3 meet, Vector3 toLoser, WarFamily winner, WarFamily loser, bool iWon, float size)
        {
            _clashEndedAt = Time.unscaledTime;
            MomentBody end = PutMoment(MomentClashEnd, winner, loser, meet, toLoser, size);
            if (end != null) end.Won = iWon;
            Shards(loser, meet, toLoser + Vector3.up * 0.3f, 7f, 0.7f, 0.12f, 0.8f, 12);
            Shards(winner, meet, toLoser, 4f, 1f, 0.09f, 0.6f, 5);
            Motes(winner, meet, toLoser, 6f, 1f, 0.06f, 0.5f, Calm ? 5 : 12);
        }

        private static void StepProp(int i, float dt)
        {
            Prop p = _props[i];
            p.Age += dt;
            float t = p.Age / p.Life;
            if (t >= 1f || p.T == null)
            {
                if (p.Render != null) p.Render.enabled = false;
                _props[i] = p;
                return;
            }
            p.T.SetPositionAndRotation(p.At, Quaternion.LookRotation(p.Facing, Mathf.Abs(p.Facing.y) > 0.9f ? Vector3.forward : Vector3.up));
            p.T.localScale = Vector3.one * (p.Size * (t < 0.25f ? Mathf.Lerp(0.5f, 1.12f, t / 0.25f) : Mathf.Lerp(1.12f, 0.9f, t)));
            _props[i] = p;
        }

        private static void StepAnswers(float dt)
        {
            for (int i = 0; i < PropCap; i++)
                if (_props[i].Render != null && _props[i].Render.enabled) StepProp(i, dt);
            StepMoments();
        }

        // ------------------------------------------------------------------ the clash

        /// <summary>
        /// Two forces pressing against each other: one bar of both lights from fist to fist, two crystals grinding where
        /// they meet, marks on the bar that march towards the one who is losing, and sparks that fly off sideways on every
        /// press. The first touch flashes the whole screen in both colours. Call Set every frame and End when it is decided.
        /// </summary>
        public static ClashLook Clash(WarFamily mine, WarFamily theirs)
        {
            ClashLook look = new ClashLook();
            if (Root == null) return look;
            ClashBody body = null;
            for (int i = 0; i < _clashes.Count && body == null; i++) if (_clashes[i].Owner == null && _clashes[i].Root != null) body = _clashes[i];
            if (body == null)
            {
                if (_clashes.Count >= ClashCap) return look;
                body = new ClashBody();
                _clashes.Add(body);
            }
            body.Begin(look, mine, theirs);
            return look;
        }

        private static void StepClashes(float dt)
        {
            for (int i = 0; i < _clashes.Count; i++) if (_clashes[i].Owner != null) _clashes[i].Step(dt);
        }

        internal sealed class ClashBody
        {
            public Transform Root;
            public ClashLook Owner;

            private readonly MeshRenderer _a, _b;
            private readonly MeshFilter _am, _bm;
            private readonly MomentSheet _sheet;
            private WarFamily _mine, _theirs;
            private Vector3 _from, _to, _meet;
            private float _balance, _age, _idle, _tick, _turn, _kick;
            private bool _set;

            public ClashBody()
            {
                GameObject go = new GameObject("Clash");
                go.transform.SetParent(BattleFx.Root, false);
                Root = go.transform;
                _a = Part("Mine", Root, null, null);
                _b = Part("Theirs", Root, null, null);
                _am = _a.GetComponent<MeshFilter>();
                _bm = _b.GetComponent<MeshFilter>();
                // The sheet is painted in the space of the world, so it does not hang on the shaking crystals.
                _sheet = new MomentSheet(BattleFx.Root);
                go.SetActive(false);
            }

            public void Begin(ClashLook owner, WarFamily mine, WarFamily theirs)
            {
                Owner = owner;
                owner.Body = this;
                _mine = mine;
                _theirs = theirs;
                _age = 0f;
                _idle = 0f;
                _tick = 0f;
                _kick = 0f;
                _set = false;
                _am.sharedMesh = FlareMesh(mine);
                _bm.sharedMesh = FlareMesh(theirs);
                _a.sharedMaterial = Lit(mine);
                _b.sharedMaterial = theirs == WarFamily.Void ? Stone(theirs) : Lit(theirs);
            }

            public void Set(Vector3 mineAt, Vector3 theirsAt, float balance)
            {
                _from = mineAt;
                _to = theirsAt;
                _balance = Mathf.Clamp(balance, -1f, 1f);
                _idle = 0f;
                _meet = Vector3.Lerp(mineAt, theirsAt, BattleFxMath.Meet(_balance));
                if (_set) return;
                _set = true;
                Root.gameObject.SetActive(true);
                Vector3 way = theirsAt - mineAt;
                way = way.sqrMagnitude < 1e-5f ? Vector3.forward : way.normalized;
                // The first touch: one flash of the whole screen in both colours, and a blade of an arc behind each side.
                ScreenFlash(Tint(_mine), Tint(_theirs), AnswerFeel.ClashFlash);
                PutMoment(MomentClashArc, _mine, _theirs, _meet, way, 1f);
                Shards(_mine, _meet, -way + Vector3.up * 0.4f, 5f, 0.8f, 0.09f, 0.6f, 5);
                Shards(_theirs, _meet, way + Vector3.up * 0.4f, 5f, 0.8f, 0.09f, 0.6f, 5);
                Glint(_meet, _theirs, 4f, 8f, 0.2f);
                Pose(0f);
            }

            /// <summary>One press of the player: the crystals kick and sparks of both lights leave sideways.</summary>
            public void Press()
            {
                if (!_set) return;
                _kick = 1f;
                Vector3 way = _to - _from;
                way = way.sqrMagnitude < 1e-5f ? Vector3.forward : way.normalized;
                Vector3 side = Vector3.Cross(way, Vector3.up);
                side = side.sqrMagnitude < 1e-5f ? Vector3.right : side.normalized;
                int n = Calm ? 2 : 4;
                if (_mine == WarFamily.Void) Inward(_mine, _meet, 0.7f, n, 0.06f); else Motes(_mine, _meet, side + Vector3.up * 0.3f, 7f, 0.4f, 0.06f, 0.3f, n);
                if (_theirs == WarFamily.Void) Inward(_theirs, _meet, 0.7f, n, 0.06f); else Motes(_theirs, _meet, -side + Vector3.up * 0.3f, 7f, 0.4f, 0.06f, 0.3f, n);
            }

            private void Pose(float dt)
            {
                Vector3 way = _to - _from;
                float span = way.magnitude;
                if (span < 1e-3f) { way = Vector3.forward; span = 1e-3f; } else way /= span;
                _turn = Mathf.Repeat(_turn + dt * 300f, 360f);
                _kick = Mathf.Max(0f, _kick - dt / 0.12f);
                // The two crystals grind: the winner's is bigger and the pair shudders, more the closer the fight is.
                float shake = 0.03f * (1f - Mathf.Abs(_balance) * 0.5f);
                Root.position = _meet + Random.insideUnitSphere * shake;
                Quaternion along = Quaternion.LookRotation(way, Mathf.Abs(way.y) > 0.9f ? Vector3.forward : Vector3.up);
                _a.transform.localPosition = along * new Vector3(0f, 0f, -0.2f);
                _b.transform.localPosition = along * new Vector3(0f, 0f, 0.2f);
                _a.transform.localRotation = along * Quaternion.Euler(0f, 0f, _turn);
                _b.transform.localRotation = along * Quaternion.Euler(0f, 0f, -_turn);
                float scale = (Calm ? 0.65f : 0.8f) * (1f + 0.2f * _kick);
                _a.transform.localScale = Vector3.one * (scale * (1f + 0.4f * _balance));
                _b.transform.localScale = Vector3.one * (scale * (1f - 0.4f * _balance));

                _sheet.Begin(_meet);
                Vector3 across = Vector3.Cross(way, _sheet.Eye - _meet);
                across = across.sqrMagnitude < 1e-6f ? Vector3.up : across.normalized;
                int beat = Mathf.FloorToInt(_age * 30f);
                // My light dims when I am losing; theirs never does (the enemy does not get the comfort).
                float mineLit = _balance < 0f ? 1f + 0.55f * _balance : 1f;
                Half(_mine, _from, _meet, across, 0.10f * (1f + 0.45f * _balance), mineLit, beat, 1);
                Half(_theirs, _to, _meet, across, 0.10f * (1f - 0.45f * _balance), 1f, beat, 2);
                // The marks on the bar march towards the meeting point from both sides: the bigger ones are winning.
                Marks(_mine, _from, way, span * BattleFxMath.Meet(_balance), across, 0.15f * (1f + 0.6f * _balance), mineLit);
                Marks(_theirs, _to, -way, span * (1f - BattleFxMath.Meet(_balance)), across, 0.15f * (1f - 0.6f * _balance), 1f);
                // Where they meet: a fan of flat crystals of both colours that bends over the loser and jumps on a press.
                for (int k = 0; k < 10; k++)
                {
                    float sign = (k & 1) == 0 ? 1f : -1f, lean = (k / 2 - 2) * 0.34f + _balance * 0.5f;
                    Vector3 d = (across * sign + way * lean).normalized;
                    float len = (0.7f + 0.5f * Hash(k, beat)) * (1f + 0.7f * _kick);
                    _sheet.Crystal((k & 2) == 0 ? _mine : _theirs, _meet, d, len, 0.16f, (k & 2) == 0 ? mineLit : 1f, 0.95f);
                }
                WarFamily ahead = _balance >= 0f ? _mine : _theirs;
                float front = 0.55f + 0.4f * Mathf.Abs(_balance) + 0.25f * _kick;
                _sheet.Glow(_meet - across * front, _meet + across * front, 0.07f, 0.07f, Color.white, Hot(ahead), 1f, 1f, 1f);
                _sheet.End();
            }

            /// <summary>One half of the bar, from a fist to the meeting point: restless, thicker at the fist.</summary>
            private void Half(WarFamily f, Vector3 fist, Vector3 meet, Vector3 across, float width, float lit, int beat, int salt)
            {
                const int steps = 6;
                float jag = f == WarFamily.Storm ? 0.09f : f == WarFamily.Ember ? 0.05f : f == WarFamily.Void ? 0.02f : 0.012f;
                Vector3 was = fist;
                for (int i = 1; i <= steps; i++)
                {
                    float u = i / (float)steps;
                    Vector3 p = Vector3.Lerp(fist, meet, u);
                    if (i < steps) p += across * ((Hash(i + salt * 16, beat) - 0.5f) * 2f * jag);
                    _sheet.Bar(f, was, p, width * (1.15f - 0.3f * (i - 1) / steps), width * (1.15f - 0.3f * u), lit, 1f, 1f);
                    was = p;
                }
            }

            private void Marks(WarFamily f, Vector3 fist, Vector3 way, float span, Vector3 across, float size, float lit)
            {
                if (span < 0.3f || size < 0.03f) return;
                for (int k = 0; k < 3; k++)
                {
                    float q = Mathf.Repeat(_age * 1.6f + k / 3f, 1f), a = Mathf.Sin(Mathf.PI * q);
                    Vector3 tip = fist + way * (span * q);
                    _sheet.Glow(tip - way * size + across * (size * 1.3f), tip, 0.035f, 0.035f, Color.white, Hot(f), lit, a, a);
                    _sheet.Glow(tip - way * size - across * (size * 1.3f), tip, 0.035f, 0.035f, Color.white, Hot(f), lit, a, a);
                }
            }

            public void Decide(bool iWon)
            {
                WarFamily winner = iWon ? _mine : _theirs, loser = iWon ? _theirs : _mine;
                Vector3 toLoser = (iWon ? _to : _from) - _meet;
                toLoser = toLoser.sqrMagnitude < 1e-5f ? Vector3.forward : toLoser.normalized;
                if (_set) ClashEnded(_meet, toLoser, winner, loser, iWon, 1f);
                Free();
            }

            private void Free()
            {
                if (Owner != null) Owner.Body = null;
                Owner = null;
                _sheet.Hide();
                if (Root != null) Root.gameObject.SetActive(false);
            }

            public void Step(float dt)
            {
                if (Root == null) { Free(); return; }
                // A clash runs on real time (the fight pauses and slows around it), and so does its look.
                float real = GameTime.Paused ? 0f : Mathf.Min(0.05f, Time.unscaledDeltaTime);
                _age += real;
                _idle += real;
                if (_idle > (_set ? 0.6f : 5f)) { Free(); return; }
                if (!_set) return;
                Pose(real);
                _tick -= real;
                if (_tick > 0f) return;
                _tick = Calm ? 0.2f : 0.09f;
                Vector3 way = (_to - _from).normalized, side = Vector3.Cross(way, Random.onUnitSphere).normalized;
                WarFamily f = Random.value < 0.5f + 0.3f * _balance ? _mine : _theirs;
                if (f == WarFamily.Void) Inward(f, _meet, 0.8f, 3, 0.06f);
                else Motes(f, _meet, side, 6f, 0.5f, 0.055f, 0.35f, 3);
                if (Random.value < 0.3f) Shards(f == _mine ? _theirs : _mine, _meet, side + Vector3.up * 0.4f, 4f, 0.6f, 0.07f, 0.6f, 1);
            }
        }
    }
}
