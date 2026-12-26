using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// A test driver for Play mode (off unless a tester calls Begin): starts a story mission and brings every step to its end
    /// the honest way: it moves the player or the needed car to the place, beats the people the step waits for, presses the
    /// prompt, ends the talk. It writes down each step with its objective and time and reports a step that takes over 25 s.
    /// The owner's autosave stays untouched for the rest of the session.
    /// </summary>
    public sealed class StoryWalk : MonoBehaviour
    {
        /// <summary>A step that takes longer than this is reported as stuck.</summary>
        public const float StuckAfter = 25f;

        /// <summary>True while a walk runs.</summary>
        public static bool Busy { get; private set; }

        /// <summary>What the walk has seen so far, one line for every step.</summary>
        public static string Report { get { return _report.ToString(); } }

        /// <summary>The number of missions that did not pass.</summary>
        public static int Problems { get; private set; }

        /// <summary>The answer the walk gives to the last choice: 0 Mercy, 1 Power.</summary>
        public static int ChoiceAnswer;

        private static readonly StringBuilder _report = new StringBuilder();
        private static StoryWalk _live;

        private int _mission, _last, _serial, _steps, _failedPart;
        private bool _failAtParts, _started, _stuck, _wasInvulnerable;
        private float _missionAt, _stepAt, _actAt, _waitUntil, _carAgain;
        private StepKind _kind;
        private string _text = "";

        /// <summary>Plays one story mission, 0 to 11 (a game must be running: New Game or Free Roam).</summary>
        public static void Begin(int mission) { BeginAll(mission, mission); }

        /// <summary>
        /// Plays the missions from .. to one after another. With failAtParts each long mission fails once at every checkpoint
        /// and goes on from there, which tests "go on from the last part" too.
        /// </summary>
        public static void BeginAll(int from = 0, int to = 11, bool failAtParts = false)
        {
            if (Busy) return;
            _report.Length = 0;
            Problems = 0;
            if (Game.Missions == null || Game.Player == null)
            {
                Write("No game is running. Start Free Roam first: NeonSyndicate.Game.Root.NewGame(true)");
                return;
            }
            GameObject go = new GameObject("Story walk");
            _live = go.AddComponent<StoryWalk>();
            _live._mission = Mathf.Clamp(from, 0, Game.Missions.Story.Count - 1);
            _live._last = Mathf.Clamp(to, _live._mission, Game.Missions.Story.Count - 1);
            _live._failAtParts = failAtParts;
            _live._wasInvulnerable = Game.Player.Health.Invulnerable;
            Busy = true;
        }

        /// <summary>Stops the walk (the running mission stays).</summary>
        public static void Stop()
        {
            if (_live != null) _live.End("stopped by the tester");
        }

        /// <summary>Clean start for Enter Play Mode without a domain reload.</summary>
        public static void ResetStatics()
        {
            Busy = false;
            Problems = 0;
            ChoiceAnswer = 0;
            _report.Length = 0;
            _live = null;
        }

        private static void Write(string line)
        {
            _report.Append(line).Append('\n');
            Log.Info("[StoryWalk] " + line);
        }

        private static string Seconds(float s) { return s.ToString("0.0", CultureInfo.InvariantCulture) + " s"; }

        private void Update()
        {
            float now = Time.unscaledTime;
            // Story progress moves during a walk: the owner's autosave must never see that.
            LookShots.HoldAutosave(true);
            MissionManager m = Game.Missions;
            if (m == null || Game.Player == null || Game.State == GameState.Title || Game.State == GameState.Loading) { End("the game was left"); return; }
            Game.Player.Health.Invulnerable = true;
            if (Game.Phone != null && Game.Phone.IsOpen) Game.Phone.Close();
            if (Game.Menus != null && Game.Menus.IsOpen && !Game.Menus.ChoiceOpen) Game.Menus.Close();
            if (now < _waitUntil) return;
            if (!_started)
            {
                _started = true;
                _stuck = false;
                _serial = -1;
                _steps = 0;
                _failedPart = 0;
                _missionAt = now;
                Write("== " + m.Story[_mission].Id + " \"" + m.Story[_mission].Title + "\"");
                if (Game.Wanted != null) Game.Wanted.ClearAll();
                m.DebugStart(_mission);
                return;
            }
            MissionContext ctx = m.Active;
            if (ctx == null) { MissionOver(m, now); return; }
            StepInfo step = ctx.Now;
            if (step.Serial != _serial)
            {
                if (_serial > 0) WriteStep(now);
                _serial = step.Serial;
                _kind = step.Kind;
                _stepAt = now;
                _actAt = now + 0.35f;
                _carAgain = 0f;
                _steps++;
            }
            _text = ctx.ObjectiveText;
            if (_failAtParts && ctx.Part.Number > _failedPart)
            {
                _failedPart = ctx.Part.Number;
                Write("   (failed on purpose at part " + _failedPart + ", going on from there)");
                m.Fail("Story walk test.");
                m.TryAgain(true);
                _serial = -1;
                return;
            }
            if (step.Kind == StepKind.Talk) { ctx.SkipTalk(); }
            else if (now >= _actAt)
            {
                _actAt = now + 0.5f;
                try { Act(ctx, step, now - _stepAt); }
                catch (Exception e) { Write("   ERROR in the walk: " + e.Message); Log.Exception("Story walk", e); }
            }
            if (now - _stepAt > StuckAfter && step.Kind != StepKind.None && !_stuck)
            {
                _stuck = true;
                Write("   STUCK after " + Seconds(now - _stepAt) + ": [" + step.Kind + "] " + _text + "  player " + Place(Game.PlayerPosition) + " step " + Place(step.Pos));
                m.Fail("Story walk: a step did not end.");
            }
        }

        private void WriteStep(float now)
        {
            Write("   " + Seconds(now - _stepAt).PadLeft(7) + "  [" + _kind + "] " + _text);
        }

        private void MissionOver(MissionManager m, float now)
        {
            WriteStep(now);
            bool passed = m.StoryProgress > _mission && !_stuck;
            if (!passed) Problems++;
            Write((passed ? "PASSED " : "NOT PASSED ") + m.Story[_mission].Id + " in " + Seconds(now - _missionAt) + ", " + _steps + " steps" + (passed ? "" : ". Reason: " + m.LastFail));
            m.CancelRetry();
            if (_mission >= _last) { End("done, " + Problems + " problem(s)"); return; }
            _mission++;
            _started = false;
            _waitUntil = now + 2f;
        }

        private void End(string how)
        {
            Write("Story walk " + how + ".");
            Busy = false;
            if (_live == this) _live = null;
            if (Game.Player != null && Game.Player.Health != null) Game.Player.Health.Invulnerable = _wasInvulnerable;
            Destroy(gameObject);
        }

        private void OnDestroy()
        {
            if (_live == this) { _live = null; Busy = false; }
        }

        // ------------------------------------------------------------------ bringing a step to its end

        private static string Place(Vector3 p) { return "(" + Mathf.RoundToInt(p.x) + ", " + Mathf.RoundToInt(p.y) + ", " + Mathf.RoundToInt(p.z) + ")"; }

        private static void PutPlayer(Vector3 at, bool onFoot)
        {
            PlayerController p = Game.Player;
            if (onFoot && p.InVehicle) p.ExitVehicleImmediate(false);
            Vector3 g = GameRoot.FindGround(at);
            p.Teleport(g + Vector3.up * (p.InVehicle ? 0.3f : 0.05f), p.transform.eulerAngles.y);
            if (Game.Cam != null) Game.Cam.SnapBehindPlayer();
        }

        private static void Sit(Vehicle car)
        {
            PlayerController p = Game.Player;
            if (car == null || (p.InVehicle && p.CurrentVehicle == car)) return;
            if (p.InVehicle) p.ExitVehicleImmediate(false);
            if (car.Driver != null) car.Driver.ExitVehicleImmediate(false);
            p.EnterVehicleImmediate(car, 0);
        }

        /// <summary>
        /// Puts a car on the road next to its goal, close enough that it counts as arrived. When no road comes that near, it
        /// stands at the goal itself.
        /// </summary>
        private static void Move(Vehicle car, Vector3 to, float radius)
        {
            Vector3 near = MissionManager.RoadNear(to);
            if (MathUtil.FlatDistance(near, to) > Mathf.Max(4f, radius * 0.7f)) near = to;
            Vector3 road = GameRoot.FindGround(near) + Vector3.up * 0.6f;
            Quaternion turn = Quaternion.Euler(0f, MissionManager.RoadYawNear(road), 0f);
            car.Body.position = road;
            car.Body.rotation = turn;
            car.transform.SetPositionAndRotation(road, turn);
            car.Body.linearVelocity = Vector3.zero;
            car.Body.angularVelocity = Vector3.zero;
        }

        private void Act(MissionContext ctx, StepInfo s, float age)
        {
            PlayerController p = Game.Player;
            switch (s.Kind)
            {
                case StepKind.GoTo:
                case StepKind.DriveTo:
                case StepKind.Race:
                    if (s.Car != null) Sit(s.Car);
                    PutPlayer(s.Pos, s.OnFoot);
                    break;
                case StepKind.Enter:
                    if (s.Car != null) Sit(s.Car);
                    break;
                case StepKind.Exit:
                    if (p.InVehicle) p.ExitVehicleImmediate(false);
                    break;
                case StepKind.Kill:
                    // The echo of the first duel (PrologueDuel) is struck down the same way: the blow goes through its own
                    // rule for falling, so it breaks into crystal as it does for a player, lessons or not.
                    for (int i = 0; s.Targets != null && i < s.Targets.Count; i++)
                    {
                        NpcController n = s.Targets[i];
                        if (n == null || n.IsDead) continue;
                        // A Seal Keeper lets nothing through but one hand move: the walk opens its seal first.
                        IStoryWalkThing seal = n.Health.Filter as IStoryWalkThing;
                        if (seal != null) seal.WalkBreak();
                        n.Health.Kill(p.gameObject, DamageType.Bullet);
                    }
                    break;
                case StepKind.LoseWanted:
                    if (Game.Wanted != null) Game.Wanted.ClearAll();
                    if (Game.Police != null) Game.Police.ClearAll();
                    break;
                case StepKind.Press:
                    PutPlayer(s.Pos, true);
                    Interactable it = Interactable.Nearest(p.transform.position, false);
                    if (it != null && it.name == "Mission interact") it.Activate();
                    else if (age > 5f) Write("   the prompt cannot be pressed, in front of it is: " + (it != null ? it.CurrentPrompt : "nothing (player " + Place(p.transform.position) + ", prompt " + Place(s.Pos) + ")"));
                    break;
                case StepKind.Tail:
                case StepKind.Chase:
                    // The car drives a moment first, then it is where it wanted to go, with the player behind it. Moved once and
                    // then left alone for a while: it has to roll the last meters and stop by itself.
                    if (s.Car == null || age < 2f || Time.unscaledTime < _carAgain) break;
                    _carAgain = Time.unscaledTime + 9f;
                    Move(s.Car, s.Pos, s.Kind == StepKind.Chase ? s.Radius : 25f);
                    PutPlayer(MissionManager.RoadNear(s.Car.transform.position - s.Car.transform.forward * 45f), false);
                    break;
                case StepKind.Stop:
                    if (s.Car == null || age < 2f) break;
                    PutPlayer(s.Car.transform.position - s.Car.transform.forward * 14f, false);
                    for (int i = 0; i < 2; i++) s.Car.TirePopped[i] = true;
                    break;
                case StepKind.Break:
                    for (int i = 0; s.Things != null && i < s.Things.Count; i++)
                    {
                        Component c = s.Things[i] as Component;
                        if (c == null) continue;
                        if (i == 0) PutPlayer(c.transform.position + Vector3.right * 14f, true);
                        // Locks that only a hand move opens (lock plates, a shard cage) are opened the way the right hand would.
                        IStoryWalkThing hands = s.Things[i] as IStoryWalkThing;
                        if (hands != null) { hands.WalkBreak(); continue; }
                        s.Things[i].TakeDamage(DamageInfo.Make(200f, c.transform.position + Vector3.up, Vector3.forward, p.gameObject, DamageType.Explosion));
                    }
                    break;
                case StepKind.Choice:
                    ctx.Answer = Mathf.Clamp(ChoiceAnswer, 0, 1);
                    if (Game.Menus != null && Game.Menus.IsOpen) Game.Menus.Close();
                    break;
            }
        }
    }
}
