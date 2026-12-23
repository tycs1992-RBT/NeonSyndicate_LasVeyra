using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>What the running mission waits for. StoryWalk reads it to play a mission without anyone at the keyboard.</summary>
    public enum StepKind { None, Wait, Talk, GoTo, DriveTo, Enter, Kill, LoseWanted, Press, Tail, Chase, Stop, Break, Exit, Race, Choice }

    /// <summary>The step a mission script is waiting in right now.</summary>
    public sealed class StepInfo
    {
        /// <summary>What must happen.</summary>
        public StepKind Kind;
        /// <summary>Counts up with every new step.</summary>
        public int Serial;
        /// <summary>The place to reach (or where a chased car is going).</summary>
        public Vector3 Pos;
        /// <summary>How close to it is close enough.</summary>
        public float Radius = 3f;
        /// <summary>The player must arrive on foot.</summary>
        public bool OnFoot;
        /// <summary>The car to sit in, or the car that is chased.</summary>
        public Vehicle Car;
        /// <summary>The people who have to be beaten.</summary>
        public List<NpcController> Targets;
        /// <summary>Things that have to be broken (each part that takes damage).</summary>
        public List<IDamageable> Things;
    }

    /// <summary>A place inside a long mission from which a new try can go on.</summary>
    public struct StoryPart
    {
        /// <summary>0 is the beginning of the mission.</summary>
        public int Number;
        /// <summary>Where the player starts again.</summary>
        public Vector3 At;
        /// <summary>Where the mission's car stands.</summary>
        public Vector3 Car;
        /// <summary>Which way that car faces.</summary>
        public float CarYaw;
        /// <summary>One more place the script needs (where the fight is).</summary>
        public Vector3 Spot;
    }

    /// <summary>
    /// Steps and helpers that make every story step come to an end: any car is good enough, people who were left behind catch
    /// up, the last foes come to the player, clocks hold while he is forced to stop, and long missions remember their last part.
    /// </summary>
    public sealed partial class MissionContext
    {
        /// <summary>The step the script waits in.</summary>
        public StepInfo Now { get; private set; } = new StepInfo();

        /// <summary>The part this try started from (Number 0: the beginning).</summary>
        public StoryPart From;

        /// <summary>The last part this try has reached.</summary>
        public StoryPart Part;

        /// <summary>An answer to the story choice given by StoryWalk (-1: none, the player chooses on the card).</summary>
        public int Answer = -1;

        private float _calmSince;
        private int _aliveBefore = -1;
        private bool _helpTarget;

        // ------------------------------------------------------------------ what the script waits for

        /// <summary>Notes the step that begins now. It changes nothing for the player.</summary>
        public StepInfo Waits(StepKind kind, Vector3 pos = default, float radius = 3f, bool onFoot = false, Vehicle car = null)
        {
            Now = new StepInfo { Kind = kind, Serial = Now.Serial + 1, Pos = pos, Radius = radius, OnFoot = onFoot, Car = car };
            return Now;
        }

        /// <summary>The step that begins now is a fight against these people.</summary>
        public void WaitsKill(List<NpcController> targets)
        {
            Waits(StepKind.Kill).Targets = targets;
            _aliveBefore = -1;
            _calmSince = Time.time;
        }

        /// <summary>The step that begins now is to break these things.</summary>
        public void WaitsBreak<T>(List<T> things) where T : Component, IDamageable
        {
            List<IDamageable> list = new List<IDamageable>();
            foreach (T t in things) if (t != null) list.Add(t);
            Waits(StepKind.Break).Things = list;
        }

        /// <summary>Ends the conversation that plays now (StoryWalk; the player uses Backspace or B).</summary>
        public void SkipTalk() { _skipRest = true; }

        private bool InStory { get { return Def != null && SagaDirection04L.Chapter(Def.Id) >= 0; } }

        // ------------------------------------------------------------------ parts

        /// <summary>
        /// The player reached the next part of a long mission: a new try after a fail starts here instead of at the beginning.
        /// </summary>
        public void PartDone(int number, Vector3 at, Vehicle car = null, Vector3 spot = default)
        {
            if (number <= Part.Number) return;
            Part = new StoryPart { Number = number, At = at, Spot = spot };
            if (car != null)
            {
                Part.Car = car.transform.position;
                Part.CarYaw = MathUtil.YawOf(MathUtil.Flat(car.transform.forward));
            }
            if (Game.Hud != null) Game.Hud.Notify("Checkpoint. If this goes wrong you can go on from here.", 3f);
        }

        // ------------------------------------------------------------------ steps that always end

        /// <summary>Waits until the player sits in a vehicle. The offered one is marked, any other one is just as good.</summary>
        public IEnumerator EnterAny(Vehicle offered, string objective)
        {
            Objective(objective);
            Blip b = offered != null ? BlipOn(offered.transform, new Color(0.3f, 0.7f, 1f), objective, BlipKind.VehicleTarget) : null;
            Waits(StepKind.Enter, default, 3f, false, offered);
            while (!Player.InVehicle || Player.CurrentVehicle == null || Player.CurrentVehicle.IsDestroyed)
            {
                if (offered == null || offered.IsDestroyed)
                {
                    if (b != null) { RemoveBlip(b); b = null; ClearTarget(); }
                    Objective("Get in any vehicle. Phone > Bring my bike sends you yours.");
                }
                else Target(offered.transform.position);
                yield return null;
            }
            if (b != null) RemoveBlip(b);
            ClearTarget();
        }

        /// <summary>Waits until the player has come close to a place, or until one of the foes has found him first.</summary>
        public IEnumerator Reach(Vector3 pos, float radius, List<NpcController> foes, string objective)
        {
            if (MathUtil.FlatDistance(Game.PlayerPosition, pos) <= radius) yield break;
            Objective(objective);
            Target(pos);
            Blip b = BlipAt(pos, new Color(1f, 0.85f, 0.2f), objective);
            Waits(StepKind.DriveTo, pos, radius);
            while (MathUtil.FlatDistance(Game.PlayerPosition, pos) > radius && !FoeNear(foes, 35f)) yield return null;
            RemoveBlip(b);
            ClearTarget();
        }

        /// <summary>True when one of these people is alive and close to the player.</summary>
        public static bool FoeNear(List<NpcController> foes, float within)
        {
            for (int i = 0; foes != null && i < foes.Count; i++)
                if (foes[i] != null && !foes[i].IsDead && MathUtil.FlatDistance(foes[i].transform.position, Game.PlayerPosition) < within) return true;
            return false;
        }

        /// <summary>A companion who was left behind comes to the player's side, so a scene never waits for a long walk.</summary>
        public void CatchUp(NpcController who, float within = 30f)
        {
            if (who == null || who.IsDead || Player == null) return;
            if (who.InVehicle && Player.InVehicle && who.CurrentVehicle == Player.CurrentVehicle) return;
            Vector3 gap = who.transform.position - Player.transform.position;
            if (MathUtil.Flat(gap).magnitude <= within && Mathf.Abs(gap.y) < 6f) return;
            if (who.InVehicle) who.ExitVehicleImmediate(false);
            Vector3 ground = GameRoot.FindGround(Player.transform.position - Player.transform.forward * 2f);
            who.transform.position = StoryMissions.OpenGround(this, ground, ground);
        }

        /// <summary>A mission clock that stands still while holds() is true (out of the ambulance, or pinned down by foes).</summary>
        public void FairTimer(float seconds, string label, string failReason, Func<bool> holds)
        {
            Timer(seconds, label, failReason);
            FailIf(() =>
            {
                if (TimerEnd <= 0f || !holds()) return false;
                TimerEnd += Time.deltaTime;
                if (Game.Hud != null) Game.Hud.SetTimer(label, TimeLeft);
                return false;
            }, failReason);
        }

        /// <summary>While the player sits in a car next to a prompt he has to leave it first: say so.</summary>
        private void PressHint(Vector3 pos, string objective)
        {
            bool sits = Player != null && Player.InVehicle && MathUtil.FlatDistance(Game.PlayerPosition, pos) < 9f;
            Objective(sits ? "Get out of the vehicle." : objective);
        }

        // ------------------------------------------------------------------ help in a fight

        /// <summary>
        /// Story fights only: the route line leads to the nearest foe who is far away, and when nobody was hurt for a long time
        /// the last ones come to the player. So no fight waits for somebody who hangs on a roof or ran off.
        /// </summary>
        private void HelpKill(List<NpcController> targets)
        {
            if (!InStory || Player == null) return;
            NpcController near = null;
            float best = float.MaxValue, hurt = Player.Health != null ? Player.Health.LastDamageTime : 0f;
            int alive = 0;
            for (int i = 0; i < targets.Count; i++)
            {
                NpcController n = targets[i];
                if (n == null || n.IsDead) continue;
                alive++;
                if (n.Health.LastDamageTime > hurt) hurt = n.Health.LastDamageTime;
                float d = MathUtil.FlatDistance(n.transform.position, Game.PlayerPosition);
                if (d < best) { best = d; near = n; }
            }
            if (near == null) return;
            if (alive != _aliveBefore) { _aliveBefore = alive; _calmSince = Time.time; }
            if (best > 45f) { Target(near.transform.position); _helpTarget = true; }
            else if (_helpTarget) EndHelp();
            float calm = Time.time - Mathf.Max(_calmSince, hurt);
            if (!StoryRules.BringFoes(calm, best)) return;
            _calmSince = Time.time;
            int brought = 0;
            for (int i = 0; i < targets.Count && brought < 3; i++)
            {
                NpcController n = targets[i];
                if (n == null || n.IsDead || n.Role != NpcRole.Enemy) continue;
                if (best > 70f || n == near) Bring(n, brought++);
            }
            if (brought > 0 && Game.Hud != null) Game.Hud.Notify("They have found you. Behind you!", 3f);
        }

        /// <summary>The fight is over: the route line goes away.</summary>
        private void EndHelp()
        {
            if (_helpTarget) ClearTarget();
            _helpTarget = false;
        }

        private void Bring(NpcController n, int slot)
        {
            Vector3 view = Game.Cam != null ? MathUtil.Flat(Game.Cam.transform.forward) : MathUtil.Flat(Player.transform.forward);
            view = view.sqrMagnitude > 0.01f ? view.normalized : Vector3.forward;
            Vector3 back = -view * 17f + MathUtil.RightOf(view) * (slot == 0 ? 0f : slot == 1 ? 9f : -9f);
            Vector3 mine = GameRoot.FindGround(Player.transform.position);
            if (n.InVehicle) n.ExitVehicleImmediate(false);
            n.transform.position = StoryMissions.OpenGround(this, mine + back, mine);
            n.Attack(Player);
        }
    }
}
