using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>Three finite autonomous city stories, owned by the existing event lifecycle and its tagged cleanup.</summary>
    public static partial class EventKinds
    {
        private sealed class CityWork04F
        {
            public bool Accepted;
            public bool Mediated;
            public bool Claimed;
            public bool Recording;
            public float Channel;
            public Vector3 RecordAt;
        }

        private static IEnumerator CrystalCity04F(EventInstance e)
        {
            e.Woken = true;
            EventTemplate t = e.T;
            bool rescue = t.Kind == "DrakeRescue";
            bool cache = t.Kind == "CrystalCache";
            List<NpcController> wardens = new List<NpcController>();
            List<NpcController> rivals = new List<NpcController>();
            CityWork04F work = new CityWork04F();
            int count = Mathf.Clamp(t.Count > 0 ? t.Count : 2, 1, CityCombatRules04F.FightersPerSide(Settings.Graphics == GraphicsPreset.Low));
            for (int i = 0; i < count; i++)
            {
                NpcController first = CityFighter04F(e, t.FactionA, 0, i, count, rivals);
                NpcController second = CityFighter04F(e, t.FactionB, 1, i, count, wardens);
                if (first == null || second == null)
                {
                    e.Miss("There is no room to fight here. The crews moved on.");
                    yield break;
                }
                wardens.Add(first);
                rivals.Add(second);
                yield return null;
            }
            NpcController handler = wardens.Count > 0 ? wardens[wardens.Count - 1] : null;
            NpcBondedDrake04F bonded = null;
            if (!string.IsNullOrEmpty(t.Prop)) e.AddProp(t.Prop, e.Pos, e.Yaw, Accent(e));
            Vector3 neutral;
            if (!CityNeutral04F(e.Pos, out neutral))
            { e.Miss("The way is blocked. The crews moved on."); yield break; }
            work.RecordAt = neutral;
            if (!cache && handler != null)
            {
                bonded = e.Root.gameObject.AddComponent<NpcBondedDrake04F>();
                bonded.Init(e, handler, rescue, neutral);
                e.CleanupHooks.Add(() => { if (bonded != null) bonded.Retire(); });
                handler.DisplayName = QuestWorld.FactionName(t.FactionA) + " Drake Handler";
            }
            Interactable accept = e.AddInteract(neutral, rescue ? "Press E to open a safe way for the handler" : cache ? "Press E to claim a share of the cache" : "Press E to talk them into letting the cargo pass", () =>
            {
                if (e.Done || work.Accepted) return;
                work.Accepted = true;
                work.Recording = true;
                work.Channel = 0f;
            }, false);
            accept.Condition = () => !e.Done && !work.Accepted;
            accept.Priority = 2;
            WorldMarker mark = WorldMarker.Create(neutral, new Color(0.4f, 0.95f, 0.8f), 1.4f, e.Root, false);
            e.Objects.Add(mark.gameObject);
            if (Game.Hud != null && e.DistToPlayer < 150f)
                Game.Hud.Notify(t.Callout, 6f);
            // Who strikes the Riftbound has taken a side: that counts like the word at the seal, so the help is paid.
            bool helped = false;
            foreach (NpcController rival in rivals)
            {
                CharacterHealth body = rival != null ? rival.Health : null;
                if (body == null) continue;
                System.Action<DamageInfo> hit = info => { if (info.FromPlayer) helped = true; };
                body.Damaged += hit;
                e.CleanupHooks.Add(() => { if (body != null) body.Damaged -= hit; });
            }
            bool concluded = false;
            bool alliedVictory = false;
            float limit = Mathf.Clamp(t.Seconds > 0f ? t.Seconds : CityCombatRules04F.EventSeconds, 40f, CityCombatRules04F.EventSeconds);
            float fightEnds = e.Age + limit;
            while (!e.Done && e.Age < fightEnds)
            {
                int a = EventInstance.Alive(wardens), b = EventInstance.Alive(rivals);
                if (helped) work.Accepted = true;
                // Handler survival is authoritative before mediation, victory, reunion and reward decisions.
                if (rescue && (handler == null || handler.IsDead || bonded != null && !bonded.Healthy))
                { e.Fail("The handler or the drake fell. The crew went home."); yield break; }
                if (work.Recording)
                {
                    bool near = Vector3.Distance(Game.PlayerPosition, work.RecordAt) < 3.5f && !Game.Player.IsDead;
                    work.Channel = near ? work.Channel + Time.deltaTime : 0f;
                    if (work.Channel >= 3f)
                    {
                        work.Recording = false;
                        if (!cache) work.Mediated = true;
                    }
                }
                if (rescue && bonded != null && (work.Mediated || b == 0)) bonded.OpenRoute();
                if (work.Mediated && !rescue)
                {
                    concluded = true;
                    alliedVictory = true;
                    break;
                }
                if (rescue && bonded != null && CityCombatRules04F.RescueReady(handler != null && !handler.IsDead, bonded.Reunited, work.Mediated, b == 0))
                {
                    concluded = true;
                    alliedVictory = true;
                    break;
                }
                if (!rescue && (a == 0 || b == 0))
                {
                    concluded = true;
                    alliedVictory = a > 0;
                    break;
                }
                if (e.StatusDue())
                {
                    string phase = e.Age < CityCombatRules04F.SetupSeconds ? "They are facing off" : "They are fighting";
                    e.Status = rescue && bonded != null && bonded.RouteOpen ? "The way is open. Keep the handler alive until the young drake reaches her" : work.Recording ? "Stay at the seal: " + Mathf.FloorToInt(work.Channel) + " of 3 s" : phase + ": " + a + " Wardens, " + b + " Riftbound. " + Mathf.CeilToInt(Mathf.Max(0f, fightEnds - e.Age)) + " s left";
                    if (rescue && bonded != null && bonded.Vitality != null) e.Status += ". Young drake " + Mathf.CeilToInt(bonded.Vitality.Health / 0.9f) + "%";
                }
                yield return null;
            }
            if (e.Done) yield break;
            StopCityFighters04F(wardens);
            StopCityFighters04F(rivals);
            if (!concluded)
            {
                e.Miss("The crews agreed to stop and went home.");
                yield break;
            }
            if (!alliedVictory)
            {
                e.Miss("The Riftbound won and moved on.");
                yield break;
            }
            if (!work.Accepted)
            {
                e.Miss("The Wardens won. You only watched, so there is nothing to collect.");
                yield break;
            }
            if (rescue && handler != null && !handler.IsDead) handler.GuardAt(e.Pos);
            // The player must physically return and claim. A death or corpse cleanup can never award this reward.
            Interactable claim = e.AddInteract(neutral, "Press E to take your share of the supplies", () => work.Claimed = true, false);
            claim.Condition = () => !e.Done && !work.Claimed;
            claim.Priority = 2;
            float collectUntil = e.Age + 30f;
            while (!work.Claimed && !e.Done && e.Age < collectUntil)
            {
                if (rescue && (handler == null || handler.IsDead || bonded == null || !bonded.Reunited))
                { e.Fail("The handler and the drake were parted again."); yield break; }
                if (e.StatusDue()) e.Status = "It is over. Go back to the green mark and take your share   " + Mathf.CeilToInt(collectUntil - e.Age) + " s";
                yield return null;
            }
            if (rescue && (handler == null || handler.IsDead || bonded == null || !bonded.Reunited))
            { e.Fail("The handler fell."); yield break; }
            if (CityCombatRules04F.Earned(work.Accepted, work.Claimed, e.Done))
                e.Succeed(e.QuestOwned04I?new QuestReward():t.Reward, 1f, work.Mediated ? "The cargo passes and nobody else was hurt." : null);
            else if (!e.Done) e.Miss("Nobody took the supplies, so the crews took them home.");
        }

        private static void StopCityFighters04F(List<NpcController> fighters)
        {
            foreach (NpcController actor in fighters)
            {
                if (actor == null || actor.IsDead) continue;
                if (actor.CityActor04F != null) actor.CityActor04F.StoodDown = true;
                actor.Target = null;
                actor.Hostile = false;
                actor.Weapons.CancelActions();
                actor.GuardAt(actor.transform.position);
                CombatDirector.ReleaseMeleeToken(actor);
                CombatDirector.ReleaseShotToken(actor);
            }
        }

        private static NpcController CityFighter04F(EventInstance e, string factionId, int side, int index, int count, List<NpcController> opponents)
        {
            FactionDef faction = FactionDb.Get(factionId);
            if (faction == null) return null;
            Vector3 at;
            Vector3 preferred = e.Pos + new Vector3(side == 0 ? -6f : 6f, 0f, (index - (count - 1) * 0.5f) * 3.2f);
            if (!CitySafeGround04F(preferred, e.Pos, out at)) return null;
            CrystalNpcRole04F role = index == 0 ? (side == 0 ? (e.T.Kind == "CrystalCache" ? CrystalNpcRole04F.WardSentinel : CrystalNpcRole04F.BladeWarden) : CrystalNpcRole04F.RiftDuelist)
                : index == 1 ? CrystalNpcRole04F.FocusWeaver : CrystalNpcRole04F.WardSentinel;
            Appearance look = side == 0 ? BodyFactory.PoliceLook() : Appearance.Random(e.Rand);
            look.SuitStyle = 3;
            look.ShellStyle = role == CrystalNpcRole04F.WardSentinel ? 3 : role == CrystalNpcRole04F.BladeWarden ? 2 : 1;
            look.GauntletStyle = role == CrystalNpcRole04F.RiftDuelist ? 3 : 1;
            look.VisorStyle = role == CrystalNpcRole04F.FocusWeaver ? 1 : role == CrystalNpcRole04F.WardSentinel ? 2 : 0;
            look.ArmorColor = side == 0 ? 9 : 4;
            look.Jacket = role == CrystalNpcRole04F.FocusWeaver;
            NpcRole npcRole = faction.Id == "frost_wardens" ? NpcRole.Police : NpcRole.Enemy;
            NpcController actor = NpcController.Spawn(at, side == 0 ? 90f : -90f, npcRole, look, faction.GangId);
            actor.Persistent = true;
            actor.MissionTag = e.Tag;
            actor.DropsLoot = false;
            actor.CashDrop = 0;
            actor.Courage = 1f;
            actor.SetCrystalRole04F(role, true);
            actor.DisplayName = faction.Name + " " + (role == CrystalNpcRole04F.FocusWeaver ? "Focus Weaver" : role == CrystalNpcRole04F.WardSentinel ? "Ward Sentinel" : "Blade Guard");
            actor.Health.MaxHealth = actor.Health.Health = 140f;
            actor.transform.SetParent(e.Root, true);
            actor.GuardAt(at);
            NpcCityActor04F member = actor.gameObject.AddComponent<NpcCityActor04F>();
            member.Bind(e, actor, side, opponents, faction.Color);
            e.Npcs.Add(actor);
            return actor;
        }

        /// <summary>The neutral spot five metres from the middle: behind it first, then on the other sides.</summary>
        private static bool CityNeutral04F(Vector3 center, out Vector3 grounded)
        {
            grounded = center;
            for (int i = 0; i < 8; i++)
            {
                float a = -Mathf.PI * 0.5f + (i % 2 == 0 ? 1 : -1) * ((i + 1) / 2) * Mathf.PI * 0.25f;
                if (CitySafeGround04F(center + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * 5f, center, out grounded)) return true;
            }
            return false;
        }

        /// <summary>True when a street meeting fits here: free ground for both crews and for the neutral spot between them.</summary>
        internal static bool CityHasRoom04F(Vector3 center)
        {
            Vector3 at;
            for (int side = -1; side <= 1; side += 2)
                for (int row = -1; row <= 1; row += 2)
                    if (!CitySafeGround04F(center + new Vector3(side * 6f, 0f, row * 1.6f), center, out at)) return false;
            return CityNeutral04F(center, out at);
        }

        /// <summary>Floor and body clearance on the street. Never uses indoor room floors or an occupied doorway.</summary>
        private static bool CitySafeGround04F(Vector3 preferred, Vector3 center, out Vector3 grounded)
        {
            grounded = preferred;
            for (int i = 0; i < 9; i++)
            {
                Vector3 candidate = preferred + new Vector3(Mathf.Cos(i * 2.4f), 0f, Mathf.Sin(i * 2.4f)) * (i == 0 ? 0f : 0.6f + i * 0.45f);
                if (MathUtil.FlatDistance(candidate, center) > 16f || PedManager.ExcludedVenue04C(candidate)) continue;
                RaycastHit hit;
                if (!Physics.Raycast(candidate + Vector3.up * 4f, Vector3.down, out hit, 8f, Layers.WorldMask, QueryTriggerInteraction.Ignore)) continue;
                if (hit.normal.y < 0.93f || Mathf.Abs(hit.point.y - center.y) > 1.2f || WorldBounds.IsUnderground(hit.point)) continue;
                if (Game.Layout.IsInsideBuilding(hit.point, 1.5f)) continue;
                if (Physics.CheckCapsule(hit.point + Vector3.up * 0.65f, hit.point + Vector3.up * 2f, 0.5f, Layers.WorldMask, QueryTriggerInteraction.Ignore)) continue;
                bool occupied = false;
                foreach (NpcController resident in NpcController.All)
                    if (resident != null && !resident.IsDead && MathUtil.FlatDistance(resident.transform.position, hit.point) < 1.4f) { occupied = true; break; }
                if (occupied || !TrafficManager.Clear(hit.point, 2f)) continue;
                grounded = hit.point;
                return true;
            }
            return false;
        }
    }
}
