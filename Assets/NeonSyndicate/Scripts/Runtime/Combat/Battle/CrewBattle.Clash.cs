using System;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// The clash, the highlight of a fight: his fist meets an enemy's crystal blow, or his Twin Beam a caster's beam, and
    /// the two push against each other for three beats. A ring of light closes on the knot for each beat; ONE press of
    /// attack as it touches wins the beat (ClashRules decides everything). This file runs one clash from its start to
    /// its clean end; CrewBattle.ClashWays.cs finds the moments in which one begins.
    /// </summary>
    public sealed partial class CrewBattle
    {
        private CharacterBase _with;
        private WarFamily _mine, _theirs;
        private ClashScore _score;
        private ClashKind _kind;
        private float _for, _seen, _grindAt, _window, _lastClashAt = -99f, _gap, _slowUntil = -1f;
        private Vector3 _knotAt;
        private float _shove;
        private const string SlowKey = "clash";

        /// <summary>How far the enemy's fist is in front of his own along the line between the two (metres): he steps until they touch.</summary>
        public static float FistGap { get { return Instance != null ? Instance._gap : 0f; } }
        private bool _pressed;
        private int _begun, _won, _lost, _great;
        private readonly ClashBeat[] _beatWas = new ClashBeat[ClashRules.Beats];
        private Action<bool> _over;
        private Func<Vector3> _hand;
        private ClashLook _clash;

        /// <summary>True while a clash runs.</summary>
        public static bool Clashing { get { return Instance != null && Instance._with != null; } }
        /// <summary>The same, for the test player.</summary>
        public static bool InClash { get { return Clashing; } }
        /// <summary>Seconds until the ring touches the knot (minus when it is past). 99 when no beat is open or his press of this beat is spent.</summary>
        public static float BeatIn
        {
            get
            {
                CrewBattle b = Instance;
                return b == null || b._with == null || b._pressed ? 99f : ClashRules.BeatIn(b._score, b._for);
            }
        }
        /// <summary>Where the knot stands: minus 1 at him, plus 1 at the enemy.</summary>
        public static float Balance { get { return Instance != null ? Instance._score.Knot : 0f; } }
        /// <summary>The same as the picture shows it (it follows softly).</summary>
        public static float Shown { get { return Instance != null ? Instance._seen : 0f; } }
        /// <summary>What beat number i (0 to 2) of this clash came to; Open while it has not been played.</summary>
        internal static ClashBeat BeatWas(int i) { return Instance != null && i >= 0 && i < ClashRules.Beats ? Instance._beatWas[i] : ClashBeat.Open; }
        public static CharacterBase With { get { return Instance != null ? Instance._with : null; } }
        public static WarFamily Theirs { get { return Instance != null ? Instance._theirs : WarFamily.Ember; } }
        /// <summary>Fist against blow, or beam against beam.</summary>
        public static ClashKind Kind { get { return Instance != null ? Instance._kind : ClashKind.Fist; } }
        /// <summary>How many clashes began, were won (great ones among them) and lost since this fight system woke up.</summary>
        public static int ClashBegun { get { return Instance != null ? Instance._begun : 0; } }
        public static int ClashWon { get { return Instance != null ? Instance._won : 0; } }
        public static int ClashLost { get { return Instance != null ? Instance._lost : 0; } }
        public static int ClashGreat { get { return Instance != null ? Instance._great : 0; } }

        /// <summary>A crystal fighter's great blow meets the player's charged hit (the old way in, kept).</summary>
        public static bool TryClash(NpcController n, float charge)
        {
            if (n == null || !n.ClashWaits) return false;
            if (!Begin(n, n.CrewFamily, charge, n.IsChampion, n.CrewHand, n.ClashOver)) return false;
            n.ClashBegan();
            return true;
        }

        /// <summary>Starts a fist clash with anybody (bosses call this). The call back gets true when the player wins.</summary>
        public static bool Begin(CharacterBase with, WarFamily theirs, float charge, bool boss, Func<Vector3> hand, Action<bool> over)
        {
            return BeginKind(with, theirs, charge, hand, over, ClashKind.Fist);
        }

        internal static bool BeginKind(CharacterBase with, WarFamily theirs, float charge, Func<Vector3> hand, Action<bool> over, ClashKind kind)
        {
            CrewBattle b = Instance;
            PlayerController p = Game.Player;
            if (b == null || b._with != null || with == null || with.IsDead || p == null || p.IsDead || p.Combat == null || p.IsRagdolled || p.InVehicle) return false;
            if (GameTime.Paused || GInput.GameplayBlocked) return false;
            b.HideGlints();
            b._with = with;
            b._kind = kind;
            b._mine = GauntletRules.Family(Gauntlets.Main);
            b._theirs = theirs;
            // Wheelbreaker: his crystal is never the weak one, so the clash starts even at the worst.
            bool even = GauntletRules.Edge(b._mine, theirs) < 0 && LootGauntlets.NeverWeak(b._mine);
            b._score = ClashRules.Begin(ClashRules.Lead(even ? theirs : b._mine, theirs, charge));
            // Titan Grip used to count each press twice; now it gives him a wider moment.
            b._window = ClashRules.Window(Settings.Difficulty) * (LootGauntlets.ClashPress > 1 ? 1.3f : 1f);
            b._seen = b._score.Knot;
            b._for = 0f;
            b._pressed = false;
            for (int i = 0; i < ClashRules.Beats; i++) b._beatWas[i] = ClashBeat.Open;
            b._hand = hand;
            b._over = over;
            b._begun++;
            b._lastClashAt = Time.time;
            b._clash = BattleFx.Clash(b._mine, theirs);
            if (b._clash != null)
            {
                b._clash.Kind(kind == ClashKind.Beam);
                b._clash.Fighters(p, with);
            }
            p.Combat.HoldClash(with);
            CrowdLetsGo(p, with);
            BattleSounds.Play(BattleSounds.Clip.ClashStart, theirs, Middle(p, with), 1f, 1f);
            AnswerFeelRow r = AnswerFeel.Of(BattleAnswer.Clash, BattleFx.Calm);
            CombatDirector.HitStop(r.Pause);
            Pad.Rumble(r.PadLow, r.PadHigh, r.PadSeconds);
            if (Game.Cam != null) Game.Cam.Shake(r.Shake);
            b._grindAt = Time.unscaledTime + 0.15f;
            MoveBook.Teach("answer.clash");
            return true;
        }

        /// <summary>Everybody within nine metres breaks off what he was about to do to the player: a clash belongs to two.</summary>
        private static void CrowdLetsGo(PlayerController p, CharacterBase with)
        {
            Vector3 mid = Middle(p, with);
            for (int i = 0; i < NpcController.All.Count; i++)
            {
                NpcController n = NpcController.All[i];
                if (n != null && n != with && n.FightsWithCrystal && (n.transform.position - mid).sqrMagnitude < 81f) n.ClashLetsGo();
            }
        }

        private static Vector3 Middle(PlayerController p, CharacterBase c) { return (p.ChestPosition + c.ChestPosition) * 0.5f; }

        private void TickClash()
        {
            PlayerController p = Game.Player;
            if (_slowUntil >= 0f && (Time.unscaledTime >= _slowUntil || GameTime.Paused)) EndSlow();
            PaintBurst();
            if (_with == null)
            {
                // He was taken out of the world in the middle of it (a mission ended): the hands let go.
                if (!ReferenceEquals(_with, null) || _clash != null) CancelClash();
                TickWays(p);
                return;
            }
            // Every way out that is not a win or a loss ends it cleanly: a menu, a fall, a ragdoll, a car, somebody gone.
            if (GameTime.Paused || GInput.GameplayBlocked || p == null || p.IsDead || p.IsRagdolled || p.InVehicle || _with.IsDead || _with.IsRagdolled
                || (_with is NpcController bout && bout.RingRetired) || p.Combat == null || !p.Combat.Clashing || Vector3.Distance(p.transform.position, _with.transform.position) > (_kind == ClashKind.Beam ? 24f : 14f))
            {
                CancelClash();
                return;
            }
            float dt = Mathf.Min(0.05f, Time.unscaledDeltaTime);
            _for += dt;
            bool press = Act.ClashPress;
            // Only the first press of a beat counts, and it is judged at once.
            if (press && !_pressed && _for >= ClashRules.Grace && _score.Beat < ClashRules.Beats)
            {
                _pressed = true;
                OnBeat(p, ClashRules.Press(ref _score, _for, _window));
            }
            if (ClashRules.Step(ref _score, ref _pressed, _for, _window) == ClashBeat.Missed) OnBeat(p, ClashBeat.Missed);
            _seen = Mathf.Lerp(_seen, _score.Knot, 1f - Mathf.Exp(-18f * dt));
            if (Time.unscaledTime >= _grindAt)
            {
                // Two crystals grind on each other: higher when he wins.
                _grindAt = Time.unscaledTime + 1.15f;
                BattleSounds.Play(BattleSounds.Clip.Grind, _seen >= 0f ? _mine : _theirs, Middle(p, _with), 0.6f, 1f + 0.25f * _seen);
            }
            Vector3 mine = _kind == ClashKind.Beam ? ArmWeapons.Palms(p)
                : p.Rig != null && p.Rig.HandR != null ? p.Rig.HandR.position + p.transform.forward * 0.25f : p.ChestPosition;
            Vector3 theirs = _hand != null ? _hand() : _with.ChestPosition;
            _shove = ClashCoreRules.ShoveAfter(_shove, dt);
            NpcController crew = _with as NpcController;
            if (_kind == ClashKind.Fist && crew != null && crew.FightsWithCrystal)
            {
                // Both right fists are driven to ONE point between the two chests; it wanders toward the loser.
                Vector3 a = p.transform.position, b = _with.transform.position, line = MathUtil.Flat(b - a);
                line = line.sqrMagnitude > 0.01f ? line.normalized : p.transform.forward;
                Vector3 point = (a + b) * 0.5f + Vector3.up * ClashCoreRules.PointHigh + line * ClashCoreRules.PointAlong(_seen, _shove);
                Goal(p, point, 1);
                Goal(_with, point, 1);
                mine = point - line * 0.04f;
                theirs = point + line * 0.04f;
            }
            else if (_kind == ClashKind.Beam)
            {
                Goal(p, _with.ChestPosition, 2);
                Goal(_with, p.ChestPosition, 2);
            }
            Vector3 flat = MathUtil.Flat(_with.transform.position - p.transform.position);
            _gap = flat.sqrMagnitude > 0.01f ? Vector3.Dot(theirs - mine, flat.normalized) : 0f;
            _knotAt = Vector3.Lerp(mine, theirs, Mathf.Clamp01(0.5f + 0.5f * _seen));
            if (_clash != null)
            {
                _clash.Set(mine, theirs, _seen);
                _clash.Ring(_pressed ? 99f : ClashRules.BeatIn(_score, _for), _window);
            }
            // No real beam of his burns beside the painted one (he may still hold the palms open).
            if (ArmWeapons.Instance != null) ArmWeapons.Instance.ClashTookBeam();
            // The view slides to the side and close, and the crowd gives the two room.
            if (Game.Cam != null) Game.Cam.ClashSide(_with.transform.position - p.transform.position, _kind == ClashKind.Beam ? 34f : 74f, _kind == ClashKind.Beam ? 0.6f : 1.2f, dt);
            Vector3 knot = Vector3.Lerp(mine, theirs, 0.5f);
            for (int i = 0; i < NpcController.All.Count; i++)
            {
                NpcController n = NpcController.All[i];
                if (n != null && n != _with && n.FightsWithCrystal && (n.transform.position - knot).sqrMagnitude < 81f) n.ClashStandBack(knot, dt);
            }
            if (ClashRules.Over(_score, _for)) EndClash(ClashRules.Won(_score));
        }

        /// <summary>One beat is decided: the knot jumps, a deep hit or a dull one sounds, the pad answers.</summary>
        private void OnBeat(PlayerController p, ClashBeat b)
        {
            if (b == ClashBeat.Open) return;
            _shove = b == ClashBeat.Good ? ClashCoreRules.Shove : -ClashCoreRules.Shove;
            _beatWas[Mathf.Clamp(ClashRules.Judged(_score) - 1, 0, ClashRules.Beats - 1)] = b;
            if (_clash != null) _clash.Beat(b);
            Vector3 at = Middle(p, _with);
            bool calm = BattleFx.Calm;
            if (b == ClashBeat.Good)
            {
                BattleSounds.Play(BattleSounds.Clip.HitBig, _mine, at, 1f, 0.82f + 0.09f * _score.Good);
                Pad.Rumble(0.75f, 0.45f, 0.16f);
                if (Game.Cam != null) Game.Cam.Shake(calm ? 0.07f : 0.14f);
                CombatDirector.HitStop(calm ? 0.02f : 0.04f);
                return;
            }
            BattleSounds.Play(b == ClashBeat.Wrong ? BattleSounds.Clip.WardHit : BattleSounds.Clip.Guard, _theirs, at, b == ClashBeat.Wrong ? 0.8f : 0.5f, 0.75f);
            Pad.Rumble(0.2f, 0.6f, 0.08f);
            if (Game.Cam != null) Game.Cam.Shake(calm ? 0.03f : 0.06f);
        }

        private void EndClash(bool won)
        {
            CharacterBase with = _with;
            Action<bool> over = _over;
            WarFamily theirs = _theirs;
            ClashKind kind = _kind;
            bool great = won && ClashRules.Great(_score);
            if (won) _won++; else _lost++;
            if (great) _great++;
            if (_clash != null) _clash.End(won);
            Forget();
            PlayerController p = Game.Player;
            if (p == null || p.Combat == null) return;
            Vector3 mid = Middle(p, with);
            BattleSounds.Play(won ? BattleSounds.Clip.ClashWin : BattleSounds.Clip.ClashLose, won ? _mine : theirs, mid, 1f, great ? 0.85f : 1f);
            BattleSounds.Play(BattleSounds.Clip.GrindBreak, won ? theirs : _mine, mid, 0.9f, 1f);
            AnswerFeelRow r = AnswerFeel.ClashEnd(won, BattleFx.Calm);
            CombatDirector.HitStop(r.Pause);
            if (r.SlowSeconds > 0f) CombatDirector.Slow(r.SlowSeconds, r.Slow, true);
            if (Game.Cam != null) Game.Cam.Shake(r.Shake * (great ? 1.4f : 1f));
            Pad.Rumble(r.PadLow, r.PadHigh, r.PadSeconds * (great ? 1.5f : 1f));
            // The winner's family burns into the ground where the loser was thrown back.
            Transform loser = won ? with.transform : p.transform, winner = won ? p.transform : with.transform;
            BattleFx.Trace(won ? _mine : theirs, loser.position, MathUtil.Flat(loser.position - winner.position), 1.2f);
            if (won) Burst(p, with, theirs, great);
            EndBurst(p, with, theirs, won, great);
            p.Combat.ClashOver(won, great, with, theirs);
            try { if (over != null) over(won); }
            catch (Exception e) { Log.Exception("Clash", e); }
            if (!won || with.IsDead || with.Health == null) return;
            // Beam: his beam runs through to the caster. Three of three: the greater burst bites too.
            float hurt = (kind == ClashKind.Beam ? 1.6f : 0f) + (great ? 1.2f : 0f);
            if (hurt <= 0f) return;
            Vector3 way = (with.ChestPosition - p.ChestPosition).normalized;
            with.Health.TakeDamage(DamageInfo.Make(GauntletMoves.BaseDamage(Gauntlets.Main) * hurt, with.ChestPosition, way, p.gameObject, DamageType.Power));
        }

        /// <summary>
        /// The picture that says who won, in place of a word: a burst as wide as two men where the knot stood, thrown at the
        /// loser (at the enemy when he wins, at him when he loses), and half a second of slow time (not with Reduced Effects).
        /// </summary>
        private void EndBurst(PlayerController p, CharacterBase with, WarFamily theirs, bool won, bool great)
        {
            bool calm = BattleFx.Calm;
            WarFamily strong = won ? _mine : theirs, weak = won ? theirs : _mine;
            Vector3 at = _knotAt, loser = won ? with.ChestPosition : p.ChestPosition;
            Vector3 push = (loser - at).sqrMagnitude > 0.01f ? (loser - at).normalized : p.transform.forward;
            Vector3 eye = Game.Cam != null ? (Game.Cam.transform.position - at).normalized : -push;
            float half = ClashCoreRules.Burst * 0.5f * (calm ? 0.6f : 1f) * (great ? 1.25f : 1f);
            // The same language as the heart: needles of light, real splinters, a short soft flash, a shock ring on the ground.
            _burstAt = at;
            _burstWay = push;
            _burstMine = strong;
            _burstTheirs = weak;
            _burstBig = (calm ? 1.4f : 2.2f) * (great ? 1.25f : 1f);
            _burstFrom = Time.unscaledTime;
            if (!won) BattleFx.Ring(theirs, p.transform.position + Vector3.up * 0.1f, Vector3.up, 0.3f, half, 0.12f, 0.4f, true);
            BattleFx.Shards(weak, at, push + Vector3.up * 0.4f, 7f, 0.9f, 0.06f, 1.2f, calm ? 4 : 9);
            BattleFx.Shards(strong, at, push + Vector3.up * 0.2f, 8f, 0.8f, 0.045f, 1.2f, calm ? 3 : 6);
            if (!calm)
            {
                GameTime.Request(SlowKey, ClashCoreRules.Slow);
                _slowUntil = Time.unscaledTime + ClashCoreRules.SlowSeconds;
            }
            if (!won || !great || with.IsDead) return;
            // Three of three: the enemy is thrown off his feet.
            with.Knockdown(push * 7f + Vector3.up * 2.5f, with.ChestPosition, 0.8f);
        }

        private BattleFx.MomentSheet _burst;
        private Vector3 _burstAt, _burstWay;
        private WarFamily _burstMine, _burstTheirs;
        private float _burstBig, _burstFrom = -9f;
        private const float BurstSeconds = 0.32f;

        /// <summary>The short soft flash of the end: the heart once more, big, with long needles, gone in a third of a second.</summary>
        private void PaintBurst()
        {
            float u = (Time.unscaledTime - _burstFrom) / BurstSeconds;
            if (u >= 1f || u < 0f)
            {
                if (_burst != null && _burst.Render != null && _burst.Render.enabled) _burst.Hide();
                return;
            }
            if (_burst == null || _burst.Render == null) _burst = BattleFx.LightSheet();
            if (_burst == null) return;
            _burst.Begin(_burstAt);
            float grow = 0.5f + 0.5f * Mathf.Sqrt(u), fade = (1f - u) * (1f - u);
            BattleFx.ClashLight(_burst, _burstAt, _burstWay, _burstMine, _burstTheirs, ClashCoreRules.Heart(1f) * _burstBig * grow, _burstBig * grow, Time.unscaledTime, fade, false);
            _burst.End();
        }

        private void EndSlow()
        {
            if (_slowUntil < 0f) return;
            _slowUntil = -1f;
            GameTime.Release(SlowKey);
        }

        /// <summary>A won clash: a ring of both colours runs over the ground and knocks the crowd back. Three of three: wider and longer.</summary>
        private void Burst(PlayerController p, CharacterBase with, WarFamily theirs, bool great)
        {
            Vector3 at = with.transform.position + Vector3.up * 0.15f;
            float wide = (great ? 6.5f : 4.2f) * (BattleFx.Calm ? 0.7f : 1f);
            BattleFx.Ring(_mine, at, Vector3.up, 0.4f, wide, 0.16f, great ? 0.55f : 0.4f, true);
            BattleFx.Ring(theirs, at, Vector3.up, 0.2f, wide * 0.8f, 0.1f, great ? 0.5f : 0.36f, false);
            if (great)
            {
                BattleFx.Ring(_mine, with.ChestPosition, MathUtil.Flat(p.transform.position - with.transform.position).normalized, 0.3f, 2.6f, 0.12f, 0.4f, true);
                BattleFx.Shards(theirs, with.ChestPosition, Vector3.up, 7f, 1f, 0.11f, 0.9f, BattleFx.Calm ? 6 : 12);
            }
            for (int i = 0; i < NpcController.All.Count; i++)
            {
                NpcController n = NpcController.All[i];
                if (n == null || n == with || !n.FightsWithCrystal) continue;
                if ((n.transform.position - at).sqrMagnitude < wide * wide) n.ClashKnockedBack(great ? 1.1f : 0.7f);
            }
        }

        /// <summary>The enemy cannot go on (a boss begins a new phase, or his fight is over): nobody wins this clash.</summary>
        internal static void BreakOff() { if (Instance != null) Instance.CancelClash(); }

        /// <summary>Ends a clash without a winner (somebody left, died or the game went to a menu).</summary>
        private void CancelClash()
        {
            HideGlints();
            EndSlow();
            _burstFrom = -9f;
            if (_burst != null && _burst.Render != null) _burst.Hide();
            if (ReferenceEquals(_with, null) && _clash == null) return;
            if (_clash != null) _clash.Cancel();
            NpcController n = _with as NpcController;
            Forget();
            if (n != null) n.ClashFellApart();
            if (Game.Player != null && Game.Player.Combat != null) Game.Player.Combat.LetGoOfClash();
        }

        /// <summary>Tells a body where its fist (1) or both palms (2) have to be; 0 lets go (the pose blends it out by itself).</summary>
        private static void Goal(CharacterBase who, Vector3 point, int kind)
        {
            if (who == null || who.Anim == null || who.Anim.Pose == null) return;
            who.Anim.Pose.HandGoal = point;
            who.Anim.Pose.HandGoalKind = kind;
        }

        private void Forget()
        {
            Goal(Game.Player, Vector3.zero, 0);
            Goal(_with, Vector3.zero, 0);
            _shove = 0f;
            _with = null;
            _clash = null;
            _over = null;
            _hand = null;
            _pressed = false;
        }
    }
}
