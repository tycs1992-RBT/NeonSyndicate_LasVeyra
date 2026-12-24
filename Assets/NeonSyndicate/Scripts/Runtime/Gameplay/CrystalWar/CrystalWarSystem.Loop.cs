using System;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// The Crystal War's frame: the book's clock runs on active play time (pause and menus freeze it), its events become
    /// banners, and the parts of the war (keeps, garrisons, sieges, Strains, pages) are set up and torn down here.
    /// </summary>
    public sealed partial class CrystalWarSystem
    {
        private float _problemLogged = -999f;

        /// <summary>Everything after the book: the keeps, pages, overlays and listeners. Each part is wrapped on its own.</summary>
        private void InitParts()
        {
            Part("Keeps", InitKeeps);
            Part("Siege", InitSiege);
            Part("HUD", delegate { HudOverlays.Register(HudKey, DrawHud); });
            Part("Strains", InitStrains);
            Part("Home", InitHome);
            Part("WAR page", InitPage);
            Part("F2 War page", InitDebugPage);
        }

        /// <summary>The book was replaced (new game, load, reset): every view shows the new state.</summary>
        private void OnWarReplaced()
        {
            Part("Reset siege", ResetSiege);
            Part("Clear garrison", delegate { ClearGarrison("the war was replaced"); _records.Clear(); });
            Part("Refresh keeps", delegate { RefreshViews(true); });
            // A load counts the player's numbers before the book is there, so they are counted again in any case.
            Part("Core energy", delegate { _coreCounted = 0; SyncCoreEnergy(); });
        }

        private void DisposeParts()
        {
            Part("HUD", delegate { HudOverlays.Unregister(HudKey); });
            Part("WAR page", DisposePage);
            Part("F2 War page", DisposeDebugPage);
            Part("Strains", DisposeStrains);
            Part("Reset siege", ResetSiege);
            Part("Release player", delegate { HookPlayer(null); });
            Part("Clear garrison", delegate { ClearGarrison("the war closed"); });
            Part("Dispose keeps", DisposeKeeps);
        }

        /// <summary>Runs one part of the war so that its failure is logged and the rest still runs.</summary>
        private static void Part(string name, Action run)
        {
            try { run(); }
            catch (Exception e) { Log.Exception(LogPrefix + name, e); }
        }

        private void Update()
        {
            if (Book == null || !Game.IsPlaying) return;
            try
            {
                _events.Clear();
                float dt = Time.deltaTime;
                SyncCoreEnergy();
                string present = PresentAt();
                // CW3: while a Shatter Night runs at home the War Clock waits, so there are never two attacks at once.
                Book.Tick(dt, NowHours, present, StoryMission || HearthSystem.HoldsWarClock, _events);
                for (int i = 0; i < _events.Count; i++)
                {
                    if (_events[i].Kind == WarEventKind.WardReturned) ForgetGarrison(_events[i].KeepId);
                    ShowEvent(_events[i]);
                }
                TickSiege(dt, present);
                TickCounterattack();
                TickWaves(dt);
                TickGarrison(dt);
                TickViews(dt);
            }
            catch (Exception e)
            {
                // A war bug must never stop the game: log it at most every ten seconds.
                if (Time.unscaledTime - _problemLogged > 10f)
                {
                    _problemLogged = Time.unscaledTime;
                    Log.Exception(LogPrefix + "War frame", e);
                }
            }
        }

        private string TitleOf(string id)
        {
            KeepDefinition d = Book != null ? Book.Definition(id) : null;
            return d != null ? d.title : id;
        }

        private void ShowEvent(WarEvent e)
        {
            string title = TitleOf(e.KeepId);
            switch (e.Kind)
            {
                case WarEventKind.WardReturned:
                    Note(title + ": the ward stands again. The siege cost you nothing; come back any time.", 5f);
                    break;
                case WarEventKind.AttackAnnounced:
                    Banner("COUNTERATTACK COMING", "The syndicate is coming back for " + title + " in about two in-game hours. Be there to hold it.", UIKit.Gold, 7f);
                    break;
                case WarEventKind.AttackPostponed:
                    Note("The attack on " + title + " waits until you are free.", 4f);
                    break;
                case WarEventKind.AttackStarted:
                    Banner("HOLD " + title.ToUpperInvariant(), "The syndicate is attacking. Stay at the keep until the attack breaks.", UIKit.Pink, 6f);
                    break;
                case WarEventKind.AttackHeld:
                    KeepView held = View(e.KeepId);
                    if (held != null) FamilyCrystals.Give(held.Family, FamilyCrystals.OfKeep(KeepLevel(held), false));
                    Banner("KEEP HELD", title + " is still yours. The aftershock ward keeps the next attack away for a day.", UIKit.Cyan, 6f);
                    break;
                case WarEventKind.AttackLost:
                    int hours = Mathf.RoundToInt(e.TributeDaysLost * 24f);
                    Banner(hours > 0 ? "TRIBUTE RAIDED" : "THE KEEP STANDS", hours > 0 ? "The syndicate took " + hours + (hours == 1 ? " in-game hour" : " in-game hours") + " of the tribute stored at " + title +
                           " (a quarter of it, never more). Your Strains and levels are safe." : "They broke into " + title + " but found no tribute to take. Your Strains and levels are safe.", UIKit.Gold, 7f);
                    break;
                case WarEventKind.RebuildStarted:
                    Note(title + ": the syndicate is rebuilding its keep.", 4f);
                    break;
                case WarEventKind.Rebuilt:
                    Banner("KEEP REBUILT", title + " stands again, its ward up and its garrison stronger.", UIKit.Gold, 6f);
                    break;
                case WarEventKind.TributeFull:
                    Note(title + ": the tribute store is full. Collect it at the Heartshard.", 5f);
                    break;
            }
            Log.Info(LogPrefix + e.Kind + " at " + title + (e.TributeDaysLost > 0f ? " (" + e.TributeDaysLost.ToString("0.00") + " tribute days lost)" : ""));
        }
    }
}
