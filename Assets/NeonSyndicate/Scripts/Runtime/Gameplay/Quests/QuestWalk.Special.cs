using System;
using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// The quest walk, part three: the steps with a system of their own (rooms, rescues, fusion, courses, the bosses and
    /// machines below the city, parcels, resonance), the questions on screen and the clean slate between two quests. What is
    /// won by code instead of by playing is written down as a remark.
    /// </summary>
    public sealed partial class QuestWalk
    {
        private CompanionRescueSite _site;

        /// <summary>Closes what covers the game and answers the questions a quest asks.</summary>
        private void AnswerScreens()
        {
            if (Game.Phone != null && Game.Phone.IsOpen) Game.Phone.Close();
            string type = _started && _step != null ? _step.Type : "";
            if (type == "Rescue" && Game.Bonds != null)
            {
                BondNamingCard card = Game.Bonds.GetComponent<BondNamingCard>();
                if (card != null && card.IsOpen) card.Keep();
            }
            MenuSystem menus = Game.Menus;
            if (menus == null || !menus.IsOpen) return;
            if (type == "Build" && Game.Builds != null && Game.Builds.AtFitting)
            {
                List<PresetLine04E> lines;
                string said;
                if (!Game.Builds.ApplyPreset(BuildSystem.Presets[0], out lines, out said)) Note("the build was refused: " + said);
                menus.Close();
                return;
            }
            if (!menus.ChoiceOpen || !_started)
            {
                menus.Close();
                return;
            }
            int pick = type == "Venue" ? QuestWalkRules.VenueAnswer(_step.ActionId) : 0;
            if (type != "Venue")
            {
                QuestRun run = Game.Quests.Running;
                string key = run != null ? run.Phase + "/" + run.Step : "card";
                int asked;
                _asked.TryGetValue(key, out asked);
                _asked[key] = asked + 1;
                pick = QuestWalkRules.Pick(ChoiceAnswer, asked, menus.ChoiceCount);
            }
            menus.AnswerChoice(pick);
        }

        /// <summary>A clean slate for the next quest: on foot, on this side of the Veil, no stars, no world event, normal clock.</summary>
        private static void Clear()
        {
            GameTime.SetFast(1f);
            PlayerController p = Game.Player;
            if (Game.Fusion != null && Game.Fusion.State != FusionState.Separate) Game.Fusion.ForceSeparate("Quest walk");
            if (p.InVehicle) p.ExitVehicleImmediate(false);
            if (Game.Abilities != null) Game.Abilities.SetThirdEye(false);
            if (Game.Inner != null && Game.Inner.IsInner) Game.Inner.Shift(false, true);
            if (Game.Wanted != null) Game.Wanted.ClearAll();
            if (Game.Police != null) Game.Police.ClearAll();
            if (Game.Events == null) return;
            for (int i = 0; i < Game.Events.Active.Count; i++)
                if (!Game.Events.Active[i].Done) Game.Events.Active[i].Miss("");
        }

        /// <summary>What has to happen in every single frame: carrying a parcel, the tuning ring, the quiet beat.</summary>
        private void EveryFrame(MissionContext ctx, QuestRun run, QuestStep s)
        {
            if (s.Type == "Courier") Carry(run);
            else if (s.Type == "Rescue" && _site != null && _site.Rules != null && _site.Rules.Phase == RescuePhase.Tuning && _site.Rules.Ring < 0.12f) Press(0f, "Tuning Prompt");
        }

        private void Special(MissionContext ctx, QuestRun run, QuestStep s, float age)
        {
            switch (s.Type)
            {
                case "Venue": Room(run, s, age); break;
                case "Attune":
                    Stay(run.Last, true, 2.2f);
                    Interactable tune = FindPrompt("Tune resonance");
                    if (tune != null && tune.CurrentPrompt.StartsWith("QUIET BEAT", StringComparison.Ordinal)) PressThis(tune, 0f);
                    break;
                case "Rescue": Rescue(run, age); break;
                case "UBoss":
                    Stay(run.Last, true, 6f);
                    UnderBossFight fight = Game.UnderBosses != null ? Game.UnderBosses.ActiveFight : null;
                    if (fight == null || !fight.Running || age < 1f) break;
                    Note("this boss was beaten by code, its fight is not proved");
                    fight.DebugKill();
                    break;
                case "Mechanism":
                    Stay(run.Last, true, 6f);
                    ChoirMechanism machine = Game.UnderBosses != null ? Game.UnderBosses.ActiveMechanism : null;
                    if (machine == null || age < 1f) break;
                    Note("this machine was solved by code, its puzzle is not proved");
                    machine.End(true, "Solved by the quest walk.");
                    break;
                case "Park": Park(run, s); break;
                case "Fuse": Fuse(run, s); break;
                case "Course": Course(s); break;
                case "Equip": Equip(); break;
                case "CityEvent": CityEvent(run, age); break;
            }
        }

        private static Interactable FindPrompt(string name)
        {
            for (int i = 0; i < Interactable.All.Count; i++)
                if (Interactable.All[i] != null && Interactable.All[i].name == name && Interactable.All[i].isActiveAndEnabled) return Interactable.All[i];
            return null;
        }

        // ------------------------------------------------------------------ rooms, parcels

        private void Room(QuestRun run, QuestStep s, float age)
        {
            VenueBinding04C venue = Game.Inhabited != null ? Game.Inhabited.FindVenue(s.VenueId) : null;
            if (venue == null || !venue.Available) return;
            Vector3 at = venue.Point(QuietSignal04C.AnchorFor(s.VenueId, s.ActionId));
            Beat(run, at, 25f, age);
            // The station answers within two meters: closer than that, always.
            if (!Near(at, 1.85f) || Mathf.Abs(Game.PlayerPosition.y - at.y) > 1.2f)
            {
                // The room may need a moment to wake up: only a place that stays blocked is a remark.
                Vector3 spot;
                if (!Beside(at, 1.9f, true, out spot) && _misses++ > 4) Note("nobody can stand beside the station " + s.VenueId + ":" + s.ActionId + " at " + Place(at) + " with an open line to it");
                Game.Player.Teleport(spot, MathUtil.YawOf(MathUtil.Flat(at - spot)));
                return;
            }
            Interactable it = FindPrompt("Quiet Signal " + QuietSignal04C.ActionKey(s.VenueId, s.ActionId));
            if (it != null && it.Available(Game.PlayerPosition, false)) PressThis(it, 0f);
        }

        private void Carry(QuestRun run)
        {
            PlayerController p = Game.Player;
            Interactable take = FindPrompt("Recover sealed reserve"), fit = FindPrompt("Fit sealed reserve");
            if (take == null || fit == null) return;
            if (take.Condition == null || take.Condition())
            {
                // Clear the way first: a hit makes him drop the parcel.
                Beat(run, take.transform.position, 40f, 0f);
                PressThis(take, 0f);
                return;
            }
            Vector3 to = fit.transform.position;
            float left = Vector3.Distance(p.transform.position, to);
            if (left > 3f)
            {
                Beat(run, p.transform.position, 40f, 0f);
                p.Teleport(Vector3.MoveTowards(p.transform.position, to, Mathf.Min(5f, left - 1.2f)), MathUtil.YawOf(MathUtil.Flat(to - p.transform.position)));
            }
            else if (fit.Condition == null || fit.Condition()) PressThis(fit, 0f);
        }

        // ------------------------------------------------------------------ companions

        /// <summary>A companion walks with the player: this kind, or the one he already has.</summary>
        private CompanionRecord WakeCompanion(string kind)
        {
            BondSystem b = Game.Bonds;
            if (b == null) return null;
            CompanionRecord c = b.Active;
            if (c != null && (kind.Length == 0 || c.Archetype == kind)) return c;
            c = kind.Length > 0 ? b.FindArchetype(kind) : (b.Roster.Count > 0 ? b.Roster[0] : null);
            if (c == null && kind.Length > 0)
            {
                c = b.Grant(kind, BondIds.DefaultName(kind), "Quest walk");
                Note("the player had no " + BondIds.Title(kind) + " yet, the walk gave him one");
            }
            if (c == null) return null;
            string said;
            b.SetActive(c.Uid, out said);
            b.Summon(c.Uid, out said);
            return b.Active;
        }

        private void Rescue(QuestRun run, float age)
        {
            if (_site == null) _site = FindAnyObjectByType<CompanionRescueSite>();
            if (_site == null || _site.Rules == null)
            {
                Stay(run.Last, run.LastExact, 12f);
                return;
            }
            RescueRules r = _site.Rules;
            Vector3 at = _site.Site;
            if (r.Phase == RescuePhase.Clamped && r.CanWorkClamp)
            {
                Press(age > 12f ? 0f : age, "Clamp Prompt");
                return;
            }
            bool closer = r.Phase == RescuePhase.Tuning || (r.Phase == RescuePhase.Approach && r.Calm >= 1f && !r.Flaring);
            float want = closer ? 1.9f : 7.5f;
            if (Mathf.Abs(MathUtil.FlatDistance(Game.PlayerPosition, at) - want) < 0.8f) return;
            Vector3 spot;
            for (int i = 0; i < 8; i++)
            {
                float a = (_hop + i) * Mathf.PI / 4f;
                Vector3 c = at + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * want;
                RaycastHit hit;
                if (!Physics.Raycast(c + Vector3.up * 1.5f, Vector3.down, out hit, 4f, Layers.WorldMask, QueryTriggerInteraction.Ignore)) continue;
                if (Mathf.Abs(hit.point.y - at.y) > 2f) continue;
                spot = hit.point + Vector3.up * 0.03f;
                Game.Player.Teleport(spot, MathUtil.YawOf(MathUtil.Flat(at - spot)));
                return;
            }
        }

        // ------------------------------------------------------------------ the bike

        private Vehicle Bike(Vector3 at)
        {
            if (Game.Garage == null) return null;
            ChassisRecord rec = Game.Garage.EnsurePersonal();
            Vehicle v = Game.Garage.PersonalBody;
            if (v == null && rec != null) v = Game.Garage.SpawnBody(rec, at, 0f, false);
            PlayerController p = Game.Player;
            if (v == null || (p.InVehicle && p.CurrentVehicle == v)) return v;
            if (p.InVehicle) p.ExitVehicleImmediate(false);
            p.EnterVehicleImmediate(v, 0);
            return v;
        }

        private static void Ride(Vector3 to)
        {
            PlayerController p = Game.Player;
            if (p.InVehicle && (MathUtil.FlatDistance(p.CurrentVehicle.transform.position, to) > 2f || Mathf.Abs(p.CurrentVehicle.transform.position.y - to.y) > 3f))
                p.Teleport(to + Vector3.up * 0.2f, p.CurrentVehicle.transform.eulerAngles.y);
        }

        private void Park(QuestRun run, QuestStep s)
        {
            Vector3 at = run.Last;
            float radius;
            if (string.IsNullOrEmpty(s.At) && (Game.Fusion == null || !Game.Fusion.TryBay(out at, out radius))) return;
            if (Bike(at) != null) Ride(at);
        }

        private void Fuse(QuestRun run, QuestStep s)
        {
            FusionSystem f = Game.Fusion;
            if (f == null) return;
            string why;
            if (s.Text == "separate")
            {
                if (f.IsFused && !f.RequestSeparate(out why)) Note("separating was refused: " + why);
                return;
            }
            string kind = "";
            foreach (string a in BondIds.Archetypes) if (!string.IsNullOrEmpty(s.Form) && FusionIds.FormFor(a) == s.Form) kind = a;
            if (f.IsFused && !string.IsNullOrEmpty(s.Form) && f.ActiveForm != s.Form)
            {
                f.RequestSeparate(out why);
                return;
            }
            Vector3 at = string.IsNullOrEmpty(s.At) ? Game.PlayerPosition : run.Last;
            if (Bike(at) == null) return;
            if (!string.IsNullOrEmpty(s.At)) Ride(at);
            if (f.State != FusionState.Separate) return;
            CompanionRecord c = WakeCompanion(kind);
            if (c == null) return;
            if (Game.Bonds.RankOf(c.Uid) < BondIds.FusionRank) Game.Bonds.RaiseRank(c.Uid, BondIds.FusionRank, "Quest walk");
            if (!f.RequestFuse(out why)) Note("fusing was refused: " + why);
        }

        private void Course(QuestStep s)
        {
            FusionSystem f = Game.Fusion;
            FusionCourse course;
            if (f == null || !f.TryCourse(s.Course, out course) || course == null || course.Points.Length == 0) return;
            if (!f.IsFused)
            {
                string why;
                Bike(course.Points[0]);
                if (f.State == FusionState.Separate && !f.RequestFuse(out why)) Note("fusing for the course was refused: " + why);
                return;
            }
            // From marker to marker; at the last one he stops and uses the ability.
            int i = Mathf.Min(_hop++, course.Points.Length - 1);
            Ride(course.Points[i]);
            if (i == course.Points.Length - 1) f.UseAbilityNow();
        }

        // ------------------------------------------------------------------ the crystal focus, the city event

        private void Equip()
        {
            LootArmory loot = Game.Loot;
            if (loot == null || Game.Player.Weapons == null) return;
            for (int i = 0; i < loot.Slots.Length; i++)
                if (CrystalForgeRules.IsFocus(loot.Slots[i])) { Aim((WeaponId)((int)WeaponId.Loot1 + i)); return; }
            for (int i = 0; i < loot.Backpack.Count; i++)
                if (CrystalForgeRules.IsFocus(loot.Backpack[i])) { loot.Equip(loot.Backpack[i], 0, true); return; }
            string said = "";
            if (Game.Arsenal != null && !Game.Arsenal.Claim(CrystalEntitlementRules.StarterToken, CrystalClaimAction.EquipFree, 0, out said)
                && !Game.Arsenal.Claim(CrystalEntitlementRules.StarterToken, CrystalClaimAction.EquipReplace, 0, out said)) Note("the first crystal focus could not be claimed: " + said);
        }

        private static void Aim(WeaponId id)
        {
            Game.Player.Weapons.Inventory.Select(id);
            foreach (CrystalPracticeTarget t in FindObjectsByType<CrystalPracticeTarget>(FindObjectsSortMode.None))
                t.TakeDamage(DamageInfo.Make(10f, t.transform.position + Vector3.up, Vector3.forward, Game.Player.gameObject, DamageType.Bullet));
        }

        private void CityEvent(QuestRun run, float age)
        {
            if (Press(age, "Quest interact") || Game.Events == null) return;
            for (int k = 0; k < Game.Events.Active.Count; k++)
            {
                EventInstance e = Game.Events.Active[k];
                if (e == null || e.Done || !e.QuestOwned04I) continue;
                // The crews are here to be talked apart: nobody is beaten, and the seal wants him close for three seconds.
                Stay(e.Pos, false, 14f);
                if (age < 3f) return;
                for (int i = 0; i < Interactable.All.Count; i++)
                {
                    Interactable it = Interactable.All[i];
                    if (it == null || !it.isActiveAndEnabled || it.AutoTrigger || !it.transform.IsChildOf(e.Root) || !it.Available(it.transform.position, false)) continue;
                    PressThis(it, 0f);
                    return;
                }
                return;
            }
        }
    }
}
