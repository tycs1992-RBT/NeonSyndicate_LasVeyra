using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// The siege at one keep, as the player meets it. Coming within AlertRadius of a dormant keep begins its siege (the
    /// book refuses while the war is closed, during a story mission and while a counterattack is fought). Leaving the
    /// keep, falling, entering the Veil or a story mission starting pauses the siege: the garrison goes, nothing is lost,
    /// and the ward returns after ten minutes away. With the ward down, standing in the shard ring advances the 75 second
    /// siphon (it waits outside the ring and never resets) while the waves come (CrystalWarSystem.Waves). A full siphon
    /// opens the Claim or Shatter panel; the first one at a keep also adds its Strain echo (the book) and gives one
    /// guaranteed loot gun. Every change is a request to the book; this file only forwards and shows.
    /// </summary>
    public sealed partial class CrystalWarSystem
    {
        /// <summary>A dormant keep wakes when the player comes this close to its centre (its walls stand 20 m out).</summary>
        public const float AlertRadius = 48f;

        private string _presentAt;
        private CrystalWarChoicePanel _panel;

        /// <summary>The keep the player stands at this frame (inside its war radius), or null.</summary>
        public string PresentKeep { get { return _presentAt; } }
        public CrystalWarChoicePanel ChoicePanel { get { return _panel; } }

        private void InitSiege()
        {
            _panel = gameObject.AddComponent<CrystalWarChoicePanel>();
            _panel.War = this;
        }

        /// <summary>The war was replaced or closed: no fight and no open panel carries over.</summary>
        private void ResetSiege()
        {
            EndWaves();
            ReleaseQuiet();
            if (_panel != null) _panel.CloseSilently();
        }

        /// <summary>Every frame of play, after the book's clock: begin, pause and the siphon.</summary>
        private void TickSiege(float dt, string presentAt)
        {
            _presentAt = presentAt;
            string active = Book.ActiveSiege;
            if (active != null && (presentAt != active || StoryMission))
            {
                PauseSiege(active, StoryMission ? "a mission or quest began" : "you left the keep");
                active = null;
            }
            KeepView here = presentAt != null ? View(presentAt) : null;
            if (here == null) return;
            string id = here.Definition.id;
            KeepStatus s = Book.Status(id);
            bool waiting = s.State == SiegeState.Dormant || (s.Suspended && SiegeBook.IsOpenState(s.State, s.SiphonFull));
            if (waiting && Near(here, AlertRadius) && WarOpen && !StoryMission && Book.ActiveAttack == null)
            {
                TryBeginSiege(here);
                s = Book.Status(id);
            }
            if (!s.Suspended && (s.State == SiegeState.WardDown || (s.State == SiegeState.Siphoning && !s.SiphonFull)))
            {
                SiphonResult r = Book.AdvanceSiphon(id, dt, here.InRing(Game.PlayerPosition));
                if (r == SiphonResult.Completed || r == SiphonResult.CompletedFirst) SiphonFilled(here, r == SiphonResult.CompletedFirst);
            }
        }

        /// <summary>True while the player is this close to a keep's centre, on its level of the world.</summary>
        private static bool Near(KeepView v, float radius)
        {
            if (v == null) return false;
            Vector3 p = Game.PlayerPosition;
            return MathUtil.FlatSqrDistance(p, v.Origin) < radius * radius && Mathf.Abs(p.y - v.Origin.y) < 40f;
        }

        /// <summary>
        /// Asks the book to begin the siege at a keep (or to resume a paused one) and raises its garrison. The book
        /// refuses while the war is closed, during a story mission and while a counterattack is being fought.
        /// </summary>
        private bool TryBeginSiege(KeepView view)
        {
            if (Book == null || view == null) return false;
            string id = view.Definition.id;
            KeepStatus before = Book.Status(id);
            if (before == null || !Book.Begin(id, WarOpen, StoryMission)) return false;
            bool resumed = before.State != SiegeState.Dormant;
            // A fresh siege starts with the full garrison; a resumed one brings back only those still standing.
            if (!resumed) ForgetGarrison(id);
            Color glow = KeepLook.Glow(view.Family);
            if (resumed) Banner("SIEGE RESUMED", view.Definition.title + ": everything you broke is still broken.", glow, 5f);
            else Banner(view.Definition.title.ToUpperInvariant() + " ALERTED",
                        "Break the " + before.Pylons + " ward pylons (aim for their glowing weak points), then siphon the Heartshard.", glow, 6f);
            CrystalWarSounds.Play(CrystalWarSounds.Clip.Alarm, view.Center + Vector3.up * 6f, 0.9f, 1f, 200f);
            Log.Info(LogPrefix + view.Definition.title + (resumed ? ": siege resumed." : ": siege begun (alerted)."));
            RefreshViews(true);
            RaiseGarrison(view);
            SayTaunt(view, resumed);
            return true;
        }

        /// <summary>The player left, fell, shifted into the Veil or a story mission began: the siege waits, nothing is lost.</summary>
        private void PauseSiege(string id, string why)
        {
            if (Book == null || !Book.Abandon(id)) return;
            KeepStatus s = Book.Status(id);
            bool touched = s != null && (s.PylonsDown > 0 || s.Siphon > 0f);
            Note(TitleOf(id) + ": siege paused (" + why + "). Nothing is lost. " +
                 (touched ? "Come back within ten minutes, or the ward returns." : "The keep calms down if you stay away."), 5f);
            Log.Info(LogPrefix + TitleOf(id) + ": siege paused, " + why + ".");
            RefreshViews(true);
        }

        /// <summary>The siphon is full: the waves stop, the first one pays its gun, and the choice opens.</summary>
        private void SiphonFilled(KeepView view, bool first)
        {
            Vector3 heart = view.Center + Vector3.up * KeepGeometry.CoreHeight;
            Color glow = KeepLook.Glow(view.Family);
            if (Game.Fx != null)
            {
                Game.Fx.CrystalBurst(heart, glow, 60, 2f);
                Game.Fx.Flash(heart, glow, 8f, 20f, 0.5f);
            }
            CrystalWarSounds.Play(CrystalWarSounds.Clip.SiphonDone, heart, 1f, 1f, 160f);
            if (Game.Cam != null) Game.Cam.Shake(0.3f);
            EndWaves();
            // Every won siege pays in the crystals of the keep's family (the book reports a full siphon once per siege).
            int crystals = FamilyCrystals.OfKeep(KeepLevel(view), true);
            FamilyCrystals.Give(view.Family, crystals);
            string strain = StrainRules.NameOf(view.Definition.strain);
            if (first) GrantFirstSiphon(view);
            // A keep that was built up again holds the echo of a Strain of the battle, as long as its family has one left.
            else strain = BringEcho(view.Family);
            Banner("SIPHON COMPLETE", strain != null ? "You carry the echo of " + strain + ". Infuse it at the Hearthspire core. Now decide the Heartshard's fate."
                                                     : "Decide the Heartshard's fate: Claim or Shatter.", glow, 7f);
            Log.Info(LogPrefix + view.Definition.title + ": siphon complete, " + crystals + " " + FamilyCrystals.Name(view.Family) + (first ? " (first: " + strain + " echo and a guaranteed gun)." : "."));
            RefreshViews(true);
            OpenChoice(view);
        }

        /// <summary>The level of a keep now (it grows with every rebuild).</summary>
        private int KeepLevel(KeepView view)
        {
            KeepStatus s = Book.Status(view.Definition.id);
            return s != null ? s.Level : view.Definition.level;
        }

        /// <summary>The first siphon at a keep gives one guaranteed loot gun (the gear score may raise its rarity).</summary>
        private void GrantFirstSiphon(KeepView view)
        {
            if (Game.Loot == null) return;
            try
            {
                LootGun g = Game.Loot.NewGun(GearScore.Bump(Rarity.Epic), LootSource.Champion);
                if (g == null) return;
                if (!Game.Loot.AddToBackpack(g, true)) Game.Loot.SpawnDrop(g, view.World(new Vector3(0f, KeepGeometry.FloorTop + 0.4f, -KeepGeometry.RingRadius - 1.2f)), true);
            }
            catch (System.Exception e) { Log.Exception(LogPrefix + "First siphon gun", e); }
        }

        /// <summary>Opens the Claim or Shatter panel (never during a story mission). False when it could not open now.</summary>
        public bool OpenChoice(KeepView view)
        {
            if (_panel == null || view == null || StoryMission) return false;
            return _panel.Open(view);
        }

        /// <summary>The panel's request: the book decides, then the outcome is shown and paid (CrystalWarSystem.Outcomes).</summary>
        public bool Choose(KeepView view, SiegeChoice choice)
        {
            if (Book == null || view == null) return false;
            string id = view.Definition.id;
            KeepStatus before = Book.Status(id);
            if (before == null || !Book.Choose(id, choice, NowHours)) return false;
            ForgetGarrison(id);
            Log.Info(LogPrefix + view.Definition.title + ": " + (choice == SiegeChoice.Claim ? "claimed." : "shattered."));
            try { ApplyChoice(view, choice, before); }
            catch (System.Exception e) { Log.Exception(LogPrefix + "Choice outcome", e); }
            RefreshViews(true);
            return true;
        }

        // ================================================================== the Heartshard's own prompt

        /// <summary>The Heartshard offers its use only when it has something to do.</summary>
        public bool HeartshardUsable(KeepView view)
        {
            KeepStatus s = view != null && Book != null ? Book.Status(view.Definition.id) : null;
            return s != null && !StoryMission && (s.AwaitingChoice || (s.State == SiegeState.Claimed && !s.AttackRunning));
        }

        public string HeartshardPrompt(KeepView view)
        {
            KeepStatus s = view != null && Book != null ? Book.Status(view.Definition.id) : null;
            if (s == null) return "The Heartshard";
            if (s.AwaitingChoice) return "Decide the Heartshard's fate: Claim or Shatter";
            if (s.State == SiegeState.Claimed) return "Collect tribute (" + Mathf.RoundToInt(s.TributeDays * 24f) + " in-game hours stored)";
            return "The Heartshard";
        }

        public void UseHeartshard(KeepView view)
        {
            KeepStatus s = view != null && Book != null ? Book.Status(view.Definition.id) : null;
            if (s == null) return;
            if (s.AwaitingChoice) OpenChoice(view);
            else if (s.State == SiegeState.Claimed && !s.AttackRunning) CollectTributeAt(view);
        }
    }
}
