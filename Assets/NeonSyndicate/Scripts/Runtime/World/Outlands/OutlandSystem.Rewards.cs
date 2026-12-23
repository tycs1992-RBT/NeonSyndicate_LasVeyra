using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>What was done and found in the outer lands (saved with the wilds), the rewards, resting and travel between camps.</summary>
    public sealed partial class OutlandSystem
    {
        private readonly HashSet<string> _done = new HashSet<string>(), _camps = new HashSet<string>(), _found = new HashSet<string>(), _taken = new HashSet<string>();
        private int _pieces;
        private bool _allDone, _resting;

        public bool IsDone(string id) { return _done.Contains(id); }
        public int DoneCount { get { return _done.Count; } }
        /// <summary>Skill point pieces in hand (three make one skill point).</summary>
        public int Pieces { get { return _pieces; } }
        public bool CampFound(string id) { return _camps.Contains(id); }
        public bool FrostFound(string id) { return _found.Contains(id); }
        public bool FrostTaken(string id) { return _taken.Contains(id); }

        // ------------------------------------------------------------------ the save

        /// <summary>Forgets everything (new game, back to the title).</summary>
        public void ResetAll()
        {
            Clear();
            _done.Clear();
            _camps.Clear();
            _found.Clear();
            _taken.Clear();
            _pieces = 0;
            _allDone = false;
            Tries = 0;
            Told.Clear();
        }

        /// <summary>Writes the outer lands into the wilds' block of the save.</summary>
        public void Capture(SaveData d)
        {
            if (d.Wilds == null) d.Wilds = new WildsSave();
            d.Wilds.Done = new List<string>(_done);
            d.Wilds.Camps = new List<string>(_camps);
            d.Wilds.FrostFound = new List<string>(_found);
            d.Wilds.FrostTaken = new List<string>(_taken);
            d.Wilds.Pieces = _pieces;
            d.Wilds.AllDone = _allDone;
        }

        /// <summary>Reads it back; an old save simply has done nothing out here yet.</summary>
        public void Restore(SaveData d)
        {
            ResetAll();
            WildsSave w = d != null ? d.Wilds : null;
            if (w == null) return;
            Fill(_done, w.Done);
            Fill(_camps, w.Camps);
            Fill(_found, w.FrostFound);
            Fill(_taken, w.FrostTaken);
            _pieces = Mathf.Clamp(w.Pieces, 0, OutlandRules.PiecesPerPoint - 1);
            _allDone = w.AllDone;
        }

        private static void Fill(HashSet<string> into, List<string> from)
        {
            if (from == null) return;
            foreach (string s in from) if (!string.IsNullOrEmpty(s)) into.Add(s);
        }

        // ------------------------------------------------------------------ rewards

        /// <summary>A task is done: pays it, adds the piece of a skill point and saves. With money given only that is paid.</summary>
        public void Finish(OutlandActivity a, int money, bool piece)
        {
            OutlandTask t = a.Spot.Task;
            if (!_done.Add(a.Spot.Id)) return;
            bool whole = money < 0;
            Pay(t.Title, whole ? t.Money : money, whole ? t.Lumen : 0, whole ? t.Material : "", t.Count, whole ? t.Gun : -1);
            int points = 0;
            if (piece) _pieces = OutlandRules.AddPieces(_pieces, 1, out points);
            string line = piece ? (points > 0 ? "The third piece: a full skill point" : "Piece " + _pieces + " of " + OutlandRules.PiecesPerPoint + " of a skill point") : "Paid in full";
            if (Game.Hud != null) Game.Hud.Banner(t.Title.ToUpperInvariant() + " DONE", line + ".  " + _done.Count + " of " + Plan.Spots.Count + " places.", OutlandLook.Tone(t.Family), 5f);
            if (points > 0 && Game.Skills != null) Game.Skills.Grant(points);
            if (!_allDone && _done.Count >= Plan.Spots.Count)
            {
                _allDone = true;
                Pay("The whole of the wilds", OutlandRules.AllDoneMoney, OutlandRules.AllDoneLumen, "", 0, (int)Rarity.Legendary);
                if (Game.Hud != null) Game.Hud.Notify("Every place of the wilds has given up its secret. " + MathUtil.Money(OutlandRules.AllDoneMoney) + " and a Legendary gun.", 8f);
            }
            if (Game.Root != null) Game.Root.Autosave();
        }

        /// <summary>Pays money, Lumen, a material and a gun (rarity below zero: none).</summary>
        private static void Pay(string why, int money, int lumen, string material, int count, int gun)
        {
            if (money > 0 && Game.Economy != null) Game.Economy.Earn(money, why);
            if (lumen > 0 && Game.Progress != null) Game.Progress.AddLumen(lumen);
            if (!string.IsNullOrEmpty(material) && count > 0 && Game.Materials != null) Game.Materials.Add(material, count, true);
            if (gun < 0 || Game.Loot == null) return;
            LootGun g = Game.Loot.NewGun((Rarity)gun, LootSource.Champion);
            if (g == null) return;
            if (Game.Loot.AddToBackpack(g, false)) LootArmory.GiveStarterAmmo(g);
            else Game.Loot.SpawnDrop(g, Game.PlayerPosition + Vector3.up * 0.8f, false);
            if (Game.Hud != null) Game.Hud.Notify("Gun: " + g.Name + ". Pause menu > ARSENAL.", 6f);
        }

        /// <summary>The player sees a small Frostline place for the first time.</summary>
        public void FindFrost(FrostSpot f)
        {
            if (!_found.Add(f.Id)) return;
            if (Game.Hud != null) Game.Hud.Banner(f.Name.ToUpperInvariant(), f.About, new Color(0.62f, 0.86f, 1f), 5f);
            if (Game.Audio != null) Game.Audio.Play2D(SfxId.CrystalChime, 0.6f, 0.9f);
            if (Game.Progress != null) Game.Progress.AddLumen(60);
        }

        /// <summary>Opens what lies at a Frostline place, once.</summary>
        public void TakeFrost(FrostSpot f, Vector3 at)
        {
            if (!_taken.Add(f.Id)) return;
            OutlandSounds.Play(OutlandSounds.Clip.Open, at, 0.9f);
            if (Game.Fx != null) Game.Fx.CrystalBurst(at + Vector3.up * 0.6f, new Color(1f, 0.8f, 0.45f), OutlandLook.Calm ? 5 : 16, 1.6f);
            Pad.Rumble(0.2f, 0.4f, 0.25f);
            Pay(f.Name, f.Money, f.Lumen, f.Material, f.Count, f.Gun);
            if (Game.Root != null) Game.Root.Autosave();
        }

        // ------------------------------------------------------------------ camps

        /// <summary>A camp is known from now on: it can be rested at and travelled to.</summary>
        public void FindCamp(OutlandCampSpot c)
        {
            if (!_camps.Add(c.Id)) return;
            if (Game.Hud != null) Game.Hud.Banner("CAMP FOUND", c.Name + ". Rest at the fire, or travel between camps and home.", new Color(1f, 0.72f, 0.4f), 5f);
            if (Game.Audio != null) Game.Audio.Play2D(SfxId.CrystalChime, 0.6f, 1.1f);
            if (Game.Progress != null) Game.Progress.AddLumen(40);
        }

        /// <summary>The panel at a camp fire.</summary>
        public void OpenCamp(OutlandCampSpot here)
        {
            FindCamp(here);
            string block = CampBlock();
            if (block.Length > 0) { if (Game.Hud != null) Game.Hud.Notify(block, 2.5f); return; }
            float now = Game.Atmo != null ? Game.Atmo.Hours : 12f;
            List<OutlandPanel.Choice> c = new List<OutlandPanel.Choice>
            {
                new OutlandPanel.Choice("Warm up", "Full health, tonics, stamina and crystal energy. The game is saved.", () => Rest(here, 0f)),
                new OutlandPanel.Choice("Sleep until morning", "The same, and the clock moves to 7:00.", () => Rest(here, OutlandRules.HoursUntil(now, OutlandRules.Morning))),
                new OutlandPanel.Choice("Sleep until evening", "The same, and the clock moves to 19:30.", () => Rest(here, OutlandRules.HoursUntil(now, OutlandRules.Evening))),
                new OutlandPanel.Choice("Travel", "Go home or to another camp you have found.", () => OpenTravel(here))
            };
            Panel.Show(here.Name.ToUpperInvariant(), "The fire is warm. It is " + MathUtil.Clock(now) + ".", new Color(1f, 0.72f, 0.4f), c);
        }

        /// <summary>The list of places to travel to. From is the camp the player is at (null at home).</summary>
        public void OpenTravel(OutlandCampSpot from)
        {
            string block = CampBlock();
            if (block.Length > 0) { if (Game.Hud != null) Game.Hud.Notify(block, 2.5f); return; }
            List<OutlandPanel.Choice> c = new List<OutlandPanel.Choice>();
            if (from != null && Game.Root != null) c.Add(new OutlandPanel.Choice("Home", "Back to your safehouse in the city.", GoHome));
            foreach (OutlandCampSpot s in Plan.Camps)
            {
                if (s == from) continue;
                OutlandCampSpot to = s;
                bool known = CampFound(s.Id);
                c.Add(new OutlandPanel.Choice(known ? s.Name : "A camp you have not found", WildsLayout.BiomeName(WildsLayout.BiomeAt(s.At.x, s.At.z)), () => Travel(to), known ? "" : "Find it first. Smoke shows it from afar."));
            }
            Panel.Show("TRAVEL", "Where to?", new Color(1f, 0.72f, 0.4f), c);
        }

        /// <summary>True when the player stands at a found camp or at home, where a journey may start.</summary>
        public bool AtTravelPoint(out OutlandCampSpot camp)
        {
            camp = null;
            if (Plan == null) return false;
            Vector3 p = Game.PlayerPosition;
            foreach (OutlandCampSpot c in Plan.Camps) if (CampFound(c.Id) && MathUtil.FlatDistance(c.At, p) < 24f) { camp = c; return true; }
            return Game.Root != null && MathUtil.FlatDistance(Game.Root.SurfaceSafehouseOrHome(), p) < 45f && Mathf.Abs(p.y) < 60f;
        }

        /// <summary>A short fade, then the player stands beside the fire of a camp.</summary>
        public void Travel(OutlandCampSpot to)
        {
            if (Game.Root == null || Game.Root.InTransition || CampBlock().Length > 0) return;
            Game.Root.TravelTo(Ground(Front(to)), to.Yaw + 180f);
        }

        private void GoHome()
        {
            if (Game.Root == null || Game.Root.InTransition || CampBlock().Length > 0) return;
            Vector3 home = Game.Root.SurfaceSafehouseOrHome();
            if (home != Vector3.zero) Game.Root.TravelTo(home, 0f);
        }

        /// <summary>Rests at a fire; with hours the picture fades while the time passes.</summary>
        public void Rest(OutlandCampSpot c, float hours)
        {
            if (_resting || Game.Player == null || CampBlock().Length > 0) return;
            StartCoroutine(Resting(c, hours));
        }

        private IEnumerator Resting(OutlandCampSpot c, float hours)
        {
            _resting = true;
            bool sleep = hours > 0f;
            if (sleep)
            {
                if (Game.Hud != null) Game.Hud.FadeTo(1f, 0.7f);
                yield return new WaitForSecondsRealtime(0.85f);
            }
            // A load or the title may have come in between.
            if (_resting && Game.State == GameState.Playing && Game.Player != null)
            {
                PlayerController p = Game.Player;
                if (sleep && Game.Atmo != null) Game.Atmo.AdvanceHours(hours);
                p.Health.Heal(p.Health.MaxHealth);
                p.Health.Burning = 0f;
                if (p.Combat != null)
                {
                    p.Combat.RefillTonics();
                    p.Combat.Stamina = p.Combat.MaxStamina;
                }
                if (Game.Abilities != null) Game.Abilities.AddEnergy(Game.Abilities.MaxEnergy);
                if (Game.Audio != null) Game.Audio.Play2D(SfxId.Power, 0.4f, 0.8f);
                Pad.Rumble(0.2f, 0.2f, 0.3f);
                // Direct, as at a shrine: the timed autosave would skip a save made a moment after another one.
                bool ok = LookShots.SavesHeld || SaveSystem.Save(0);
                string time = Game.Atmo != null ? MathUtil.Clock(Game.Atmo.Hours) : "";
                if (Game.Hud != null) Game.Hud.Banner("RESTED", c.Name + (time.Length > 0 ? ", " + time : "") + (ok ? ". Saved." : ". The save failed (see the Console)."), new Color(1f, 0.72f, 0.4f), 3.5f);
            }
            if (sleep)
            {
                yield return new WaitForSecondsRealtime(0.35f);
                if (Game.Hud != null) Game.Hud.FadeTo(0f, 0.9f);
            }
            _resting = false;
        }
    }
}
