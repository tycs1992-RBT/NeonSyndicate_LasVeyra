using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>Two forces pressing against each other. Set it every frame; End decides it.</summary>
    public sealed partial class ClashLook
    {
        internal BattleFx.ClashBody Body;

        /// <summary>Where both sides stand and who is winning: -1 they, 0 even, 1 me. The meeting point moves towards the loser.</summary>
        public void Set(Vector3 mineAt, Vector3 theirsAt, float balance) { if (Body != null) Body.Set(mineAt, theirsAt, balance); }

        /// <summary>The player pressed: sparks of both lights fly off sideways and the meeting point kicks.</summary>
        public void Press() { if (Body != null) Body.Press(); }

        /// <summary>The clash is decided: the bar shoots into the loser and the loser's crystal breaks.</summary>
        public void End(bool iWon) { if (Body != null) Body.Decide(iWon); }

        /// <summary>Who the two are, so both take the braced pose and the end shows on their bodies. A real clash of the player finds them by itself.</summary>
        public void Fighters(CharacterBase mine, CharacterBase theirs) { if (Body != null) Body.Fighters(mine, theirs); }

        /// <summary>The clash falls apart without a winner: the bar goes out, nobody is thrown.</summary>
        public void Cancel() { if (Body != null) Body.Cancel(); }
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
        /// small: cracks on the pane he holds (BattleFx.Moments.Guard.cs), a hard line and a sharp star. Sizes and seconds come
        /// from AnswerFeel.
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
                    GuardHit(at, back, f, s);
                    break;
                case BattleAnswer.Parry:
                    {
                        // The star stands where the two weapons meet: between the two chests, 1.2 to 1.4 m over the floor
                        // (never at the knees or on the ground, where the point of a low blow lies).
                        Vector3 mid = at;
                        float floorY;
                        if (mine)
                        {
                            Vector3 chest = player.ChestPosition, flat = new Vector3(from.x - chest.x, 0f, from.z - chest.z);
                            float far = flat.magnitude;
                            flat = far < 0.01f ? player.transform.forward : flat / far;
                            mid = chest + flat * BattleFxHitRules.ParryReach(far);
                            floorY = player.transform.position.y;
                        }
                        else
                        {
                            Vector3 gn, g = Ground(at + Vector3.up * 0.5f, out gn);
                            floorY = g.y <= at.y + 0.5f && at.y - g.y < 3f ? g.y : at.y - 1.3f;
                        }
                        at = new Vector3(mid.x, BattleFxHitRules.ParryHeight(floorY, at.y), mid.z);
                        back = from - at;
                        back.y = 0f;
                        back = back.sqrMagnitude < 1e-4f ? Vector3.forward : back.normalized;
                    }
                    _lastParry = PutMoment(MomentParry, f, Mine, at, back, s);
                    if (mine) PoseBegin(player, AnswerPose.Parry);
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
                    SlipGrey(slip.SlowSeconds);
                    if (Game.Fx != null && player.Rig != null && player.Rig.Body != null) Game.Fx.TravelAfterimage(player.Rig.Body, 0.38f);
                    break;
                default:
                    // The clash itself shows its own end (ClashBody.Decide); this is for a clash that had no look.
                    if (Time.unscaledTime - _clashEndedAt < 0.5f) break;
                    ClashEnded(at, at - back * 0.8f, at + back * 0.8f, Mine, f, true, s);
                    break;
            }
        }

        /// <summary>The picture of a decided clash: the bar runs from the winner's fist through the point where the two met into the loser's chest.</summary>
        private static void ClashEnded(Vector3 meet, Vector3 winnerFist, Vector3 loserChest, WarFamily winner, WarFamily loser, bool iWon, float size)
        {
            _clashEndedAt = Time.unscaledTime;
            Vector3 toLoser = loserChest - meet;
            toLoser = toLoser.sqrMagnitude < 1e-5f ? Vector3.forward : toLoser.normalized;
            MomentBody end = PutMoment(MomentClashEnd, winner, loser, meet, toLoser, size);
            if (end != null)
            {
                end.Won = iWon;
                end.From = winnerFist;
                end.To = loserChest;
            }
            if (!iWon) _lostAt = Time.unscaledTime;
            Shards(loser, loserChest, toLoser + Vector3.up * 0.3f, 6f, 0.7f, 0.1f, 0.8f, 10);
            Shards(winner, loserChest, toLoser, 4f, 1f, 0.08f, 0.6f, 4);
            Motes(winner, loserChest, toLoser, 6f, 1f, 0.06f, 0.5f, Calm ? 4 : 10);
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
        /// Two fighters braced against each other: out of each fist grows a row of real crystal splinters in the colour of
        /// its family, leaning forward and overlapping like scales, round and a forearm thick, with a crown around the fist
        /// and a small star at its head. The two rows push against each other; the stronger one eats the other splinter by
        /// splinter as the balance moves. A thin hot seam where they meet, sparks sideways on every press, and the ground
        /// cracking under both. The first touch flashes the whole screen in both colours. Call Set every frame and End when
        /// it is decided. Three draw calls.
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

        internal sealed partial class ClashBody
        {
            public Transform Root;
            public ClashLook Owner;

            private readonly MeshRenderer _a, _b, _c, _d;
            private readonly MeshFilter _am, _bm;
            private readonly MomentSheet _sheet;
            private WarFamily _mine, _theirs;
            private Vector3 _from, _to, _meet, _groundA, _groundB;
            private float _balance, _age, _idle, _tick, _turn, _kick;
            private int _countA, _countB;
            private bool _set;
            private CharacterBase _me, _foe;

            public ClashBody()
            {
                GameObject go = new GameObject("Clash");
                go.transform.SetParent(BattleFx.Root, false);
                Root = go.transform;
                _a = Part("Mine", Root, null, null);
                _b = Part("Theirs", Root, null, null);
                _am = _a.GetComponent<MeshFilter>();
                _bm = _b.GetComponent<MeshFilter>();
                _c = Part("Crown mine", Root, null, null);
                _d = Part("Crown theirs", Root, null, null);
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
                _me = null;
                _foe = null;
                _countA = 0;
                _countB = 0;
                _a.sharedMaterial = Stone(mine);
                _b.sharedMaterial = Stone(theirs);
                _a.enabled = false;
                _b.enabled = false;
                _c.GetComponent<MeshFilter>().sharedMesh = ClashCrownMesh(mine);
                _d.GetComponent<MeshFilter>().sharedMesh = ClashCrownMesh(theirs);
                _c.sharedMaterial = Stone(mine);
                _d.sharedMaterial = Stone(theirs);
                _c.enabled = false;
                _d.enabled = false;
                Root.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            }

            public void Fighters(CharacterBase mine, CharacterBase theirs)
            {
                _me = mine;
                _foe = theirs;
                if (!_set) return;
                PoseBegin(_me, AnswerPose.Clash);
                PoseBegin(_foe, AnswerPose.Clash);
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
                // The clash of the player with a crew fighter knows its two bodies by itself.
                if (_me == null && _foe == null && CrewBattle.Clashing)
                {
                    _me = Game.Player;
                    _foe = CrewBattle.With;
                }
                PoseBegin(_me, AnswerPose.Clash);
                PoseBegin(_foe, AnswerPose.Clash);
                // The ground under each of them, found once: it cracks while they push.
                Vector3 normal;
                Vector3 flat = new Vector3(way.x, 0f, way.z);
                flat = flat.sqrMagnitude < 1e-5f ? Vector3.forward : flat.normalized;
                _groundA = Ground(_me != null ? _me.transform.position + Vector3.up * 0.3f : mineAt - flat * 0.4f, out normal);
                _groundB = Ground(_foe != null ? _foe.transform.position + Vector3.up * 0.3f : theirsAt + flat * 0.4f, out normal);
                // The first touch: one flash of the whole screen in both colours, and a short blade of an arc behind each side.
                ScreenFlash(Tint(_mine), Tint(_theirs), AnswerFeel.ClashFlash);
                PutMoment(MomentClashArc, _mine, _theirs, _meet, way, 1f);
                Shards(_mine, _meet, -way + Vector3.up * 0.4f, 5f, 0.8f, 0.09f, 0.6f, 5);
                Shards(_theirs, _meet, way + Vector3.up * 0.4f, 5f, 0.8f, 0.09f, 0.6f, 5);
                Glint(_meet, _theirs, 4f, 8f, 0.2f);
                Pose(0f);
            }

            /// <summary>One press of the player: the star kicks and sparks of both lights leave sideways.</summary>
            public void Press()
            {
                if (!_set) return;
                _kick = 1f;
                Vector3 way = _to - _from;
                way = way.sqrMagnitude < 1e-5f ? Vector3.forward : way.normalized;
                Vector3 side = Vector3.Cross(way, Vector3.up);
                side = side.sqrMagnitude < 1e-5f ? Vector3.right : side.normalized;
                int n = Calm ? 2 : 4;
                // The light of the stronger crystal falls on both of them for a blink.
                Glint(_meet, _balance >= 0f ? _mine : _theirs, 2.5f, 5f, 0.12f);
                if (_mine == WarFamily.Void) Inward(_mine, _meet, 0.7f, n, 0.06f); else Motes(_mine, _meet, side + Vector3.up * 0.3f, 7f, 0.4f, 0.06f, 0.3f, n);
                if (_theirs == WarFamily.Void) Inward(_theirs, _meet, 0.7f, n, 0.06f); else Motes(_theirs, _meet, -side + Vector3.up * 0.3f, 7f, 0.4f, 0.06f, 0.3f, n);
            }

            /// <summary>One row of splinters from a fist to the place where the rows meet.</summary>
            private static int Row(MeshRenderer r, MeshFilter mf, WarFamily f, Vector3 fist, Vector3 meet, float grown, float strong, float roll)
            {
                Vector3 way = meet - fist;
                float span = way.magnitude;
                if (span < 0.02f || grown <= 0.01f) { r.enabled = false; return 0; }
                way /= span;
                int count = Mathf.Clamp(Mathf.RoundToInt(span / ClashRowStep), 1, ClashRowMax);
                Mesh mesh = ClashRowMesh(f, count);
                if (mf.sharedMesh != mesh) mf.sharedMesh = mesh;
                Quaternion along = Quaternion.LookRotation(way, Mathf.Abs(way.y) > 0.9f ? Vector3.forward : Vector3.up) * Quaternion.AngleAxis(roll, Vector3.forward);
                r.transform.SetPositionAndRotation(fist, along);
                float wide = grown * strong;
                r.transform.localScale = new Vector3(wide, wide, grown * span / (count * ClashRowStep));
                r.enabled = true;
                return count;
            }

            private void Pose(float dt)
            {
                Vector3 way = _to - _from;
                float span = way.magnitude;
                if (span < 1e-3f) { way = Vector3.forward; span = 1e-3f; } else way /= span;
                _turn = Mathf.Repeat(_turn + dt * 50f, 360f);
                _kick = Mathf.Max(0f, _kick - dt / 0.12f);
                // The rows grow out of the fists in the first moment and then grind against each other; a press kicks
                // them thicker for a blink, and the losing one is a little thinner.
                float grown = Mathf.Clamp01(_age / 0.15f);
                grown = 1f - (1f - grown) * (1f - grown);
                Vector3 shake = Random.insideUnitSphere * (0.012f * (1f - Mathf.Abs(_balance) * 0.5f));
                int countA = Row(_a, _am, _mine, _from, _meet + shake, BeamKind ? 0f : grown, (1f + 0.15f * _balance) * (1f + 0.12f * _kick), _turn);
                int countB = Row(_b, _bm, _theirs, _to, _meet + shake, BeamKind ? 0f : grown, (1f - 0.15f * _balance) * (1f + 0.12f * _kick), -_turn);
                // A splinter that is eaten breaks off where the rows meet.
                if (grown >= 1f && countA < _countA) Shards(_mine, _meet, -way + Vector3.up * 0.5f, 3f, 0.8f, 0.09f, 0.5f, 1);
                if (grown >= 1f && countB < _countB) Shards(_theirs, _meet, way + Vector3.up * 0.5f, 3f, 0.8f, 0.09f, 0.5f, 1);
                _countA = countA;
                _countB = countB;

                _sheet.Begin(_meet);
                Vector3 across = Vector3.Cross(way, _sheet.Eye - _meet);
                across = across.sqrMagnitude < 1e-6f ? Vector3.up : across.normalized;
                // My crystal dims when I am losing; theirs never does (the enemy does not get the comfort).
                float mineLit = _balance < 0f ? 1f + 0.8f * _balance : 1f;
                Cracks(_mine, _groundA, way, mineLit, 3);
                Cracks(_theirs, _groundB, -way, 1f, 7);
                // The crown: a half of each family, both leaning to the loser, and the winner's chevrons marching at him.
                Quaternion look = Quaternion.LookRotation(way, Mathf.Abs(way.y) > 0.9f ? Vector3.forward : Vector3.up);
                CrownHalf(_c, _meet + shake, look, _balance, 1, grown, _kick, _turn);
                CrownHalf(_d, _meet + shake, look, _balance, -1, grown, _kick, _turn);
                CrownPaint(_sheet, _mine, _theirs, _meet, way, _balance, grown, _kick, _age);
                Beats(dt);
                _sheet.End();
            }

            /// <summary>Cracks that run out over the ground from under a fighter, dark with the light of his crystal in them.</summary>
            private void Cracks(WarFamily f, Vector3 ground, Vector3 way, float lit, int salt)
            {
                float grow = Mathf.Clamp01(_age / 0.35f);
                if (grow <= 0.01f) return;
                Vector3 flat = new Vector3(way.x, 0f, way.z);
                flat = flat.sqrMagnitude < 1e-5f ? Vector3.forward : flat.normalized;
                Vector3 perp = new Vector3(flat.z, 0f, -flat.x), lift = Vector3.up * 0.025f;
                Color32 dark = _sheet.Dark(0.88f), glow = f == WarFamily.Void ? _sheet.Ink(Hot(f), lit, 0.95f) : _sheet.Ink(Tint(f), lit, 0.95f);
                for (int k = 0; k < 5; k++)
                {
                    float a = k * 1.2566f + (Hash(k, salt) - 0.5f) * 0.5f, cs = Mathf.Cos(a), sn = Mathf.Sin(a);
                    Vector3 d = flat * cs + perp * sn, side = perp * cs - flat * sn;
                    float length = (0.5f + 0.5f * Hash(k, salt + 1)) * grow;
                    Vector3 was = ground + lift + d * 0.08f;
                    for (int s = 1; s <= 3; s++)
                    {
                        float u = s / 3f;
                        Vector3 p = ground + lift + d * (0.08f + length * u) + side * ((Hash(k * 3 + s, salt + 2) - 0.5f) * 0.22f * length);
                        float w0 = 0.045f * (1f - (s - 1) / 3f) + 0.008f, w1 = 0.045f * (1f - u) + 0.008f;
                        _sheet.Flat(was, p, w0, w1, dark, dark);
                        _sheet.Flat(was, p, w0 * 0.35f, w1 * 0.35f, glow, glow);
                        was = p;
                    }
                }
            }

            public void Decide(bool iWon)
            {
                WarFamily winner = iWon ? _mine : _theirs, loser = iWon ? _theirs : _mine;
                CharacterBase lost = iWon ? _foe : _me;
                Vector3 fist = iWon ? _from : _to, chest = lost != null ? lost.ChestPosition : iWon ? _to : _from;
                if (_set)
                {
                    ClashEnded(_meet, fist, chest, winner, loser, iWon, 1f);
                    // The bodies: the winner drives through; Malik, beaten, skids back low on one hand; an enemy is thrown open.
                    PoseTurn(iWon ? _me : _foe, AnswerPose.Clash, 1f, 0.1f, 0.4f);
                    if (iWon) PoseTurn(_foe, AnswerPose.ClashThrown, 1f, 0.12f, 0.55f);
                    else PoseTurn(_me, AnswerPose.ClashSkid, 1f, 0.18f, AnswerFeel.ClashLostSeconds - 0.2f);
                }
                Free();
            }

            /// <summary>Nobody won: the look goes and both stand up again.</summary>
            public void Cancel()
            {
                PoseRelease(_me, AnswerPose.Clash);
                PoseRelease(_foe, AnswerPose.Clash);
                Free();
            }

            private void Free()
            {
                if (Owner != null) Owner.Body = null;
                Owner = null;
                _me = null;
                _foe = null;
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
                if (_idle > (_set ? 0.6f : 5f)) { Cancel(); return; }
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
