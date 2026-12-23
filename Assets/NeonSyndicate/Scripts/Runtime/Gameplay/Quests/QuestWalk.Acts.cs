using System;
using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// The quest walk, part two: what it does in the ordinary steps (go, talk, press, fight, collect, escort, hunt, rifts,
    /// scans, the Veil), and the small helpers for standing somewhere, pressing a prompt and beating creatures.
    /// </summary>
    public sealed partial class QuestWalk
    {
        private static readonly string[] StepPrompts =
        {
            "Mission interact", "Quest interact", "Quest fitting", "Quest care", "Quest tool", "Tune resonance"
        };

        private bool _looked;
        private int _hop, _misses;

        private void NewStep()
        {
            _looked = false;
            _hop = 0;
            _misses = 0;
            _site = null;
        }

        /// <summary>One small act towards the end of the step (about three times a second).</summary>
        private void Act(MissionContext ctx, QuestRun run, QuestStep s, float age)
        {
            if (!RightSide(s)) return;
            if (Game.Wanted != null && Game.Wanted.Stars > 0) Game.Wanted.ClearAll();
            Vector3 at = run.Last;
            bool exact = run.LastExact;
            LookAtPlace(s, at, exact);
            switch (s.Type)
            {
                case "GoTo":
                    if (Game.Player.InVehicle && s.OnFoot) Game.Player.ExitVehicleImmediate(false);
                    Put(at, exact);
                    break;
                case "Talk":
                case "Interact":
                case "Shortcut":
                case "Build":
                    if (!Press(age, StepPrompts)) GoOn(ctx, s, at, exact);
                    break;
                case "Care":
                    WakeCompanion("");
                    if (!Press(age, StepPrompts)) GoOn(ctx, s, at, exact);
                    break;
                case "Assist":
                    if (!Press(age, "Quest tool")) Stay(at, exact, 2.6f);
                    break;
                case "Kill":
                case "Survive":
                case "Defend":
                case "Skirmish":
                    if (!string.IsNullOrEmpty(s.At) || s.Type != "Survive") Stay(at, exact, 9f);
                    if (age > 0.6f) Beat(run, at, s.Type == "Skirmish" ? 60f : 45f, age);
                    break;
                case "Boss":
                    Stay(at, exact, 25f);
                    if (age > 1f) Beat(run, at, 90f, age);
                    break;
                case "Collect": Collect(ctx, s); break;
                case "Escort": Escort(ctx, run, s, age); break;
                case "Hunt": Hunt(ctx, run, age); break;
                case "CloseRift": CloseRift(ctx, run, age); break;
                case "Scan": Scan(run); break;
                case "Shift": break;
                default: Special(ctx, run, s, age); break;
            }
        }

        // ------------------------------------------------------------------ the ordinary steps

        /// <summary>No prompt yet: the step still wants the player nearer (a walk first, a room or an underground cell that wakes up).</summary>
        private static void GoOn(MissionContext ctx, QuestStep s, Vector3 at, bool exact)
        {
            StepInfo now = ctx.Now;
            if (now.Kind == StepKind.GoTo && MathUtil.FlatDistance(now.Pos, at) < 30f) Stay(now.Pos, exact, Mathf.Max(1.5f, now.Radius * 0.8f));
            else if (!string.IsNullOrEmpty(s.At)) Stay(at, exact, 4f);
        }

        private void Collect(MissionContext ctx, QuestStep s)
        {
            for (int i = 0; i < Interactable.All.Count; i++)
            {
                Interactable it = Interactable.All[i];
                if (it == null || it.name != "Quest cache" || !it.isActiveAndEnabled || !it.transform.IsChildOf(ctx.M.transform)) continue;
                // Walking in is enough. Standing in it already means it was refused: step out and in again.
                if (it.Available(Game.PlayerPosition, false)) Game.Player.Teleport(it.transform.position + Vector3.right * 4f + Vector3.up * 0.05f, 0f);
                else Game.Player.Teleport(it.transform.position + Vector3.up * 0.05f, 0f);
                return;
            }
            if (Game.Materials == null) return;
            if (s.Caches <= 0) Note("the player has to gather " + s.Count + " " + s.Material + " in the world, the walk gave them");
            else Note("the caches did not hold enough " + s.Material + ", the walk gave the rest");
            Game.Materials.Add(s.Material, Mathf.Max(1, s.Count), true);
        }

        private void Escort(MissionContext ctx, QuestRun run, QuestStep s, float age)
        {
            string who = !string.IsNullOrEmpty(s.Name) ? s.Name : "your charge";
            NpcController ally = null;
            for (int i = ctx.Npcs.Count - 1; i >= 0 && ally == null; i--)
                if (ctx.Npcs[i] != null && !ctx.Npcs[i].IsDead && ctx.Npcs[i].DisplayName == who) ally = ctx.Npcs[i];
            if (ally == null) return;
            ally.Health.Invulnerable = true;
            Vector3 here = ally.transform.position;
            Beat(run, here, 50f, age);
            if (!Near(here, 4.4f))
            {
                Put(here + Vector3.right * 1.5f, false);
                return;
            }
            if (ally.State == NpcState.Idle || ally.State == NpcState.Scripted) return;
            // Both go on together, twenty meters at a time.
            Vector3 to = run.PlaceTo(s.To, s.ToOffsetX, s.ToOffsetZ);
            Vector3 way = MathUtil.Flat(to - here);
            Vector3 next = way.magnitude <= 21f ? to : here + way.normalized * 20f;
            // The canal has bridges for people on foot: the walk goes on at the other bank.
            for (int hop = 0; hop < 8 && Mathf.Abs(next.z - CityLayout.CanalZ) < CityLayout.CanalBandHalf + 3f; hop++) next += way.normalized * 8f;
            next.y = Mathf.Max(here.y, to.y);
            Put(next, false);
            ctx.CatchUp(ally, 3.5f);
        }

        private void Hunt(MissionContext ctx, QuestRun run, float age)
        {
            if (Press(age, "Mission interact")) return;
            StepInfo now = ctx.Now;
            // Once the quarry is out, the step has no walking target any more: fight from where he stands.
            if (now.Kind == StepKind.GoTo) Stay(now.Pos, false, 20f);
            Beat(run, Game.PlayerPosition, 60f, age);
        }

        private void CloseRift(MissionContext ctx, QuestRun run, float age)
        {
            RiftTear near = null;
            float best = float.MaxValue;
            for (int i = 0; i < RiftTear.OpenRifts.Count; i++)
            {
                RiftTear t = RiftTear.OpenRifts[i];
                if (t == null || t.Closed || !t.transform.IsChildOf(ctx.M.transform)) continue;
                float d = MathUtil.FlatDistance(t.transform.position, Game.PlayerPosition);
                if (d >= best) continue;
                best = d;
                near = t;
            }
            if (near == null) return;
            Vector3 g = near.transform.position;
            if (best > 12f)
            {
                Put(g + near.transform.forward * 7f, false);
                if (Boxed(g)) Note("the rift at " + Place(g) + " stands inside stone or is walled in on every side");
                return;
            }
            Beat(run, g, 40f, age);
            near.TakeDamage(DamageInfo.Make(near.MaxHealth * 0.6f + 50f, near.CorePosition, (near.CorePosition - Game.PlayerPosition).normalized, Game.Player.gameObject, DamageType.Explosion));
        }

        private void Scan(QuestRun run)
        {
            CharacterBase c = null;
            for (int i = run.Creatures.Count - 1; i >= 0 && c == null; i--)
                if (run.Creatures[i] != null && !run.Creatures[i].IsDead) c = run.Creatures[i];
            Abilities eye = Game.Abilities;
            if (c == null || eye == null)
            {
                Stay(run.Last, run.LastExact, 20f);
                return;
            }
            Vector3 t = c.transform.position;
            Camera cam = Game.Cam != null ? Game.Cam.Cam : null;
            Vector3 v = cam != null ? cam.WorldToViewportPoint(t + Vector3.up) : Vector3.zero;
            bool seen = v.z > 0f && v.x > 0.2f && v.x < 0.8f && v.y > 0.15f && v.y < 0.85f;
            if (!seen || !Near(t, 24f))
            {
                // A little further round it each time, until it can be seen.
                float a = _hop++ * 0.9f;
                Vector3 spot = t + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * 11f;
                Put(spot, false);
                Game.Player.Teleport(Game.PlayerPosition, MathUtil.YawOf(MathUtil.Flat(t - spot)));
                if (Game.Cam != null) Game.Cam.SnapBehindPlayer();
            }
            eye.AddEnergy(60f);
            if (!eye.ThirdEyeActive) eye.SetThirdEye(true);
        }

        /// <summary>
        /// Shifts to the side of the Veil the step asks for (as the player does with the held Third Eye). False while he is
        /// still on the wrong side.
        /// </summary>
        private bool RightSide(QuestStep s)
        {
            if (Game.Inner == null) return true;
            if (Game.Inner.IsInner && Game.Abilities != null) Game.Abilities.AddEnergy(60f);
            bool asks = s.Veil == "Inner" || s.Veil == "Outer" || s.Type == "Shift";
            bool want = s.Type == "Shift" ? s.Inner : s.Veil == "Inner";
            if (!asks || Game.Inner.IsInner == want) return true;
            if (Game.Inner.Blend > 0.01f && Game.Inner.Blend < 0.99f) return false;
            Game.Inner.Shift(want, false);
            return false;
        }

        // ------------------------------------------------------------------ helpers

        private static bool Near(Vector3 at, float radius)
        {
            return MathUtil.FlatDistance(Game.PlayerPosition, at) < radius && Mathf.Abs(Game.PlayerPosition.y - at.y) < 4f;
        }

        /// <summary>Stands the player at a place: exactly there (rooms, the Underheart), else on the ground of that place.</summary>
        private static void Put(Vector3 at, bool exact)
        {
            PlayerController p = Game.Player;
            Vector3 g = exact ? at : QuestWorld.Ground(at);
            p.Teleport(g + Vector3.up * (p.InVehicle ? 0.3f : 0.05f), p.transform.eulerAngles.y);
        }

        private static void Stay(Vector3 at, bool exact, float within)
        {
            if (Game.Player.InVehicle) Game.Player.ExitVehicleImmediate(false);
            if (!Near(at, within)) Put(at, exact);
        }

        /// <summary>
        /// Goes to the nearest open prompt with one of these names and presses it, when the game would give the press to it.
        /// Writes down what stands in front of it, or that nobody can stand beside it.
        /// </summary>
        private bool Press(float age, params string[] names)
        {
            Interactable it = null;
            float best = float.MaxValue;
            for (int i = 0; i < Interactable.All.Count; i++)
            {
                Interactable x = Interactable.All[i];
                if (x == null || !x.isActiveAndEnabled || Array.IndexOf(names, x.name) < 0) continue;
                if (!x.Available(x.transform.position, false)) continue;
                float d = MathUtil.FlatDistance(x.transform.position, Game.PlayerPosition);
                if (d >= best) continue;
                best = d;
                it = x;
            }
            return it != null && PressThis(it, age);
        }

        private bool PressThis(Interactable it, float age)
        {
            PlayerController p = Game.Player;
            if (p.InVehicle) p.ExitVehicleImmediate(false);
            Vector3 at = it.transform.position;
            if (!it.Available(p.transform.position, false) || age > 3f)
            {
                Vector3 spot;
                if (!Beside(at, it.Radius, true, out spot, it.transform))
                {
                    if (Beside(at, it.Radius, false, out spot)) Note("the prompt \"" + it.CurrentPrompt + "\" at " + Place(at) + " is behind or inside stone, it can be pressed only through it");
                    else Note("nobody can stand beside the prompt \"" + it.CurrentPrompt + "\" at " + Place(at));
                }
                p.Teleport(spot, MathUtil.YawOf(MathUtil.Flat(at - spot)));
            }
            Interactable front = Interactable.Nearest(p.transform.position, false);
            if (front == it)
            {
                it.Activate();
                return true;
            }
            if (age > 4f) Note("the press at " + Place(at) + " goes to " + (front != null ? "\"" + front.CurrentPrompt + "\"" : "nothing") + " instead of \"" + it.CurrentPrompt + "\"");
            return true;
        }

        /// <summary>
        /// A free place to stand within reach of a point, half way out first, then nearer, then at the edge; with openLine only
        /// where nothing stands between. False (and the point itself) when there is none.
        /// </summary>
        private static bool Beside(Vector3 at, float reach, bool openLine, out Vector3 spot, Transform prompt = null)
        {
            RaycastHit wall;
            for (int ring = 0; ring < 3; ring++)
                for (int i = 0; i < 12; i++)
                {
                    float a = i * Mathf.PI / 6f, far = reach * (ring == 0 ? 0.55f : (ring == 1 ? 0.28f : 0.92f)), slope = Mathf.Max(1.1f, far * 0.5f);
                    Vector3 c = at + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * far;
                    RaycastHit hit;
                    if (!Physics.Raycast(c + Vector3.up * (slope + 0.1f), Vector3.down, out hit, slope * 2f + 0.2f, Layers.WorldMask, QueryTriggerInteraction.Ignore)) continue;
                    if (Physics.CheckCapsule(hit.point + Vector3.up * 0.45f, hit.point + Vector3.up * 1.5f, 0.3f, Layers.WorldMask, QueryTriggerInteraction.Ignore)) continue;
                    if (openLine && Physics.Linecast(hit.point + Vector3.up * 1.25f, at + Vector3.up * 0.7f, out wall, Layers.WorldMask, QueryTriggerInteraction.Ignore) && !Itself(wall.collider, prompt, at)) continue;
                    // A hollow inside a stone is no place a player can walk to.
                    if (!openLine && Boxed(hit.point)) continue;
                    spot = hit.point + Vector3.up * 0.03f;
                    return true;
                }
            spot = at + Vector3.up * 0.05f;
            return false;
        }

        /// <summary>True when the thing in the way is the object of the prompt itself (a lamp, a chest, an anvil).</summary>
        private static bool Itself(Collider c, Transform prompt, Vector3 at)
        {
            if (prompt != null && (c.transform.IsChildOf(prompt) || prompt.IsChildOf(c.transform))) return true;
            Vector3 s = c.bounds.size;
            return Mathf.Max(s.x, s.z) < 3.2f && MathUtil.FlatDistance(c.bounds.center, at) < 1.2f;
        }

        /// <summary>
        /// True when no straight way leads to a point from outside: all twelve lines from five meters away and the one from
        /// above meet stone. (From the inside a drawn stone cannot be felt, so the lines go inwards.)
        /// </summary>
        private static bool Boxed(Vector3 at)
        {
            Vector3 c = at + Vector3.up * 1.1f;
            for (int i = 0; i < 12; i++)
            {
                float a = i * Mathf.PI / 6f;
                if (!Physics.Linecast(c + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * 5f, c, Layers.WorldMask, QueryTriggerInteraction.Ignore)) return false;
            }
            return Physics.Linecast(c + Vector3.up * 14f, c, Layers.WorldMask, QueryTriggerInteraction.Ignore);
        }

        /// <summary>Once for every step with a place in the open: could a player on foot get there at all?</summary>
        private void LookAtPlace(QuestStep s, Vector3 at, bool exact)
        {
            if (_looked || exact || string.IsNullOrEmpty(s.At) || s.At == "Player") return;
            _looked = true;
            Vector3 g = QuestWorld.Ground(at), spot;
            float reach = s.Radius > 0f ? Mathf.Min(s.Radius, 12f) : (s.Type == "GoTo" ? QuestDefaults.GoToRadius : 2.4f);
            if (Boxed(g) && !Beside(g, reach, false, out spot)) Note("the place " + s.At + " " + Place(g) + " is inside stone or walled in on every side, nobody gets nearer than " + Mathf.RoundToInt(reach) + " m on foot");
            // Out in the hills the land itself is higher than the map point, only in the city that means a roof.
            else if (g.y > at.y + 3f && !s.At.StartsWith("Realm:", StringComparison.Ordinal) && !CityLayout.IsWilderness(CityLayout.DistrictAt(at))) Note("the place " + s.At + " " + Place(at) + " is covered, the ground above it is " + Mathf.RoundToInt(g.y - at.y) + " m higher");
        }

        /// <summary>Beats the creatures of this quest and every open enemy near a point. Friends, children and pets are left alone.</summary>
        private void Beat(QuestRun run, Vector3 at, float radius, float age)
        {
            // Peaceful creatures of the quest fall only in the steps that ask for it (a hunt, a named kill).
            // Shades and stalkers hide between their attacks: after a while the walk strikes them all the same.
            bool all = _step != null && (_step.Type == "Kill" || _step.Type == "Boss" || _step.Type == "Hunt" || age > 14f);
            for (int i = run.Creatures.Count - 1; i >= 0; i--)
                if (i < run.Creatures.Count && (all || BondSystem.IsHostileTarget(run.Creatures[i]))) Strike(run, run.Creatures[i], age);
            List<CharacterBase> foes = LootCombat.FoesAround(at, radius, Game.Player.gameObject);
            for (int i = foes.Count - 1; i >= 0; i--)
                if (i < foes.Count && BondSystem.IsHostileTarget(foes[i])) Strike(run, foes[i], age);
        }

        private static void Strike(QuestRun run, CharacterBase c, float age)
        {
            if (c == null || c.IsDead || c.IsPlayer || c.NeverHarmed || c.Health == null) return;
            NpcController n = c as NpcController;
            if (n != null && run.Allies.Contains(n)) return;
            // A creature that shrugs the blow off (under the sand, behind a shield) is beaten without its guard after a while.
            IDamageFilter guard = c.Health.Filter;
            if (age > 6f) c.Health.Filter = null;
            c.Health.Kill(Game.Player.gameObject, DamageType.Bullet);
            // The blow may have taken it out of the world at once.
            if (c != null && c.Health != null) c.Health.Filter = guard;
        }
    }
}
