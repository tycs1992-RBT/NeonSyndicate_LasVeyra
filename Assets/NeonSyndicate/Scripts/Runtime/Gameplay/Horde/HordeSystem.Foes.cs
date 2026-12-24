using System;
using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    // The full enemies that step out among the swarm, never more than four at once, and the boss at the end. In the Proving
    // Ring they are echoes: they break instead of dying, so nothing in the world counts them.
    public sealed partial class HordeSystem
    {
        private sealed class Foe
        {
            public NpcController Npc;
            public HordeFoe What;
            public WarFamily Family;
            public Blip Blip;
            /// <summary>An echo that took its last hit, and whether the last word on this one was said.</summary>
            public bool Broken, Done;
        }

        private static readonly int[] CrewOf = { 0, 1, 4, 7, 2, 3, 5, 6 };
        private readonly List<Foe> _foes = new List<Foe>(8);
        private readonly System.Random _looks = new System.Random(9173);
        private int _stepped;

        /// <summary>Full enemies that stand now.</summary>
        private int FoesAlive { get { return _foes.Count; } }

        /// <summary>The next full enemy steps out of the tear towards him.</summary>
        private void StepOut(Run r, PlayerController p)
        {
            HordeFoe what = r.Queue[0];
            r.Queue.RemoveAt(0);
            // Two of three are of the breach's own family, the third of the one it beats, like the swarm.
            WarFamily family = _stepped % 3 == 2 ? GauntletRules.Beats(r.Family) : r.Family;
            GangDef g = Gangs.Get(CrewOf[Mathf.Clamp((int)family, 0, 3) * 2 + (_stepped & 1)]);
            Appearance look = g != null ? Gangs.Look(g, _looks) : Appearance.Random(_looks);
            _stepped++;
            float yaw = MathUtil.YawOf(MathUtil.Flat(p.transform.position - r.At));
            Vector3 spot = r.At + MathUtil.DirFromYaw(yaw + r.Rand.Range(-55f, 55f)) * 1.8f;
            Vector3 at = PedManager.Ground(spot + Vector3.up * 0.5f);
            if (Mathf.Abs(at.y - r.At.y) > 2f) at = r.At;
            NpcController n = NpcController.Spawn(at + Vector3.up * 0.05f, yaw, NpcRole.Enemy, look, -1);
            if (n == null) return;
            // Owned at once, so a fault below can never leave a stray fighter behind.
            Foe foe = new Foe { Npc = n, What = what, Family = family };
            _foes.Add(foe);
            n.transform.SetParent(_root, true);
            n.Persistent = true;
            bool echo = r.Kind == HordeKind.Endless;
            // With the mark of the ring's own echoes he stays on its floor.
            n.MissionTag = echo ? RingSystem.FoeTag : FoeTag;
            // A breach pays by itself: crystals for each of them, no coin, no guns, no gear on the ground.
            n.DropsLoot = false;
            n.CashDrop = 0;
            string name = (echo ? "Echo, " : "") + (what.Rank >= 2 ? "Captain, " : what.Rank == 1 ? "Elite, " : "") + CrewRules.Name(family, what.Kind);
            n.FightAs(what.Kind, family, what.Rank);
            if (what.Rank == 1) n.MakeElite(name);
            else if (what.Rank >= 2) n.MakeChampion(name, 0);
            n.DisplayName = name;
            if (echo && n.Health != null) n.Health.OnLethal = delegate(DamageInfo info) { foe.Broken = true; return true; };
            else n.OnKilled = delegate(NpcController who) { FoeDied(foe, true); };
            foe.Blip = Blip.Add(BlipKind.Enemy, n.transform, at, CrystalUi.Family(family), "", name, false);
            r.Foes++;
            n.Attack(p);
            SwarmFx.Spawn(at, (int)family);
            BattleFx.Ring(family, at + Vector3.up * 0.12f, Vector3.up, 0.4f, what.Rank > 0 ? 3.2f : 2.2f, 0.25f, 0.5f, true);
            BattleFx.Glint(at + Vector3.up * 1.2f, family, 5f, 12f, 0.35f);
            if (what.Rank > 0 && Game.Hud != null) Game.Hud.CombatText(name.ToUpperInvariant(), CrystalUi.Family(family));
        }

        /// <summary>Each frame: who fell, who got lost, and that everybody still wants him.</summary>
        private void TickFoes(Run r, PlayerController p, bool poll)
        {
            for (int i = _foes.Count - 1; i >= 0; i--)
            {
                Foe f = _foes[i];
                NpcController n = f.Npc;
                if (n == null || n.IsDead)
                {
                    // Gone without a word (something else removed him): he counts as beaten, so that the wave can end.
                    FoeDied(f, false);
                    _foes.Remove(f);
                    continue;
                }
                if (f.Broken)
                {
                    FoeDied(f, false);
                    Retire(n, 1.4f);
                    _foes.Remove(f);
                    continue;
                }
                if (!poll) continue;
                Vector3 pos = n.transform.position;
                if (pos.y < r.At.y - 12f || (pos - r.Centre).sqrMagnitude > (r.Reach + 25f) * (r.Reach + 25f))
                {
                    FoeDied(f, false);
                    Retire(n, 1.4f);
                    _foes.Remove(f);
                    continue;
                }
                if (n.Target == null || n.Target.IsDead || !n.Hostile) n.Attack(p);
            }
        }

        /// <summary>A full enemy is beaten: his crystals fly to the player. Said once for each.</summary>
        private void FoeDied(Foe f, bool pays)
        {
            if (f.Done) return;
            f.Done = true;
            Blip.Remove(f.Blip);
            f.Blip = null;
            Run r = _run;
            if (!pays || r == null || r.Kind == HordeKind.Endless) return;
            Book.Kills++;
            Vector3 at = f.Npc != null ? f.Npc.ChestPosition : r.At + Vector3.up;
            Give(r, f.Family, FamilyCrystals.Drop(f.What.Rank, UnityEngine.Random.value), at, true);
        }

        private void SendFoesAway(float after)
        {
            for (int i = 0; i < _foes.Count; i++)
            {
                Foe f = _foes[i];
                f.Done = true;
                Blip.Remove(f.Blip);
                f.Blip = null;
                if (f.Npc != null && !f.Npc.IsDead)
                {
                    f.Npc.OnKilled = null;
                    Retire(f.Npc, after);
                }
            }
            _foes.Clear();
            // Whatever of a breach is still under its root goes too; the fallen lie a moment longer, like everywhere.
            for (int i = _root != null ? _root.childCount - 1 : -1; i >= 0; i--)
            {
                NpcController n = _root.GetChild(i).GetComponent<NpcController>();
                if (n == null || n.RingRetired) continue;
                if (!n.IsDead) Retire(n, after);
                else if (after <= 0f) Destroy(n.gameObject);
            }
        }

        private static void Retire(NpcController n, float after)
        {
            if (n == null) return;
            try { n.RingRetire(after > 0f); }
            catch (Exception e) { Log.Exception(LogPrefix + "A fighter leaves", e); }
            if (after <= 0f) Destroy(n.gameObject);
            else Destroy(n.gameObject, after);
        }

        // ================================================================== the boss

        /// <summary>Which boss leads: the one of the breach's tier; in the endless breach the next of the five after every tenth wave.</summary>
        private static int BossTier(Run r) { return r.Kind == HordeKind.Endless ? HordeRules.EndlessBossTier(r.Wave) : r.Tier; }

        /// <summary>The tear has split wide: the boss climbs out, and the first pack comes with it.</summary>
        private void SummonBoss(Run r, PlayerController p)
        {
            int tier = BossTier(r);
            Go(r, HordeStage.Boss);
            r.LeaderDown = false;
            r.PackWait = 1.8f;
            r.Total = r.Poured = 0;
            float yaw = MathUtil.YawOf(MathUtil.Flat(p.transform.position - r.At));
            Vector3 at = PedManager.Ground(r.At + MathUtil.DirFromYaw(yaw) * 1.5f + Vector3.up * 0.5f);
            if (Mathf.Abs(at.y - r.At.y) > 2f) at = r.At;
            // Every newly met enemy is scaled by what he wears, this one too, so the plain number goes in here.
            CharacterBase body = HordeBoss.SpawnBody(tier, at, yaw, HordeRules.BossHealth(tier, Hit, 1f));
            if (body == null)
            {
                Log.Warn(LogPrefix + "The boss of tier " + tier + " has no body. The breach ends without it.");
                return;
            }
            HordeBoss boss = body.gameObject.AddComponent<HordeBoss>();
            r.Leader = boss;
            boss.Begin(body, tier, r.Swarm);
            boss.TearAt = r.At;
            boss.Fell += delegate { r.LeaderDown = true; };
            r.PackWait = 1.8f;
            Pad.Rumble(0.9f, 0.4f, 1.1f);
            Log.Info(LogPrefix + HordeBoss.Name(tier) + " climbs out with " + (body.Health != null ? body.Health.MaxHealth.ToString("0") : "?") + " health.");
        }

        private void TickBoss(Run r, PlayerController p, float dt)
        {
            HordeBoss b = r.Leader;
            if (r.LeaderDown || b == null || (b.Body == null && !b.Beaten))
            {
                if (!r.LeaderDown && !ReferenceEquals(b, null)) Log.Warn(LogPrefix + "The boss is gone without falling. The breach ends without it.");
                BossDown(r);
                return;
            }
            if (r.Poured < r.Total)
            {
                PourOut(r, p, dt);
                return;
            }
            StopPour(r);
            r.PackWait -= dt;
            if (r.PackWait > 0f || r.Swarm.Alive >= Pack + 2 * r.Tier) return;
            // The next pack: twelve at the start, then six at a time.
            r.Total = r.Total == 0 ? FirstPack : Pack;
            r.Poured = 0;
            r.Pour = 0f;
            r.PackWait = PackGap;
        }

        /// <summary>The boss is beaten (or was never there): its swarm breaks with it. The endless breach goes on, any other one is won.</summary>
        private void BossDown(Run r)
        {
            StopPour(r);
            r.Swarm.Angry = false;
            r.Swarm.ShatterAll();
            SendFoesAway(1.4f);
            if (r.Kind == HordeKind.Endless)
            {
                r.Leader = null;
                Plan(r, r.Wave + 1);
                BreachLook.Stage(r.Tear, 0, 5);
                Go(r, HordeStage.Breath);
                return;
            }
            if (r.Leader != null && r.LeaderDown)
            {
                Book.Kills++;
                PayBoss(r);
            }
            Go(r, HordeStage.Falling);
        }
    }
}
