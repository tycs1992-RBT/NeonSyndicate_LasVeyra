using System.Text;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// Test doors of the boss show: start any boss at a fair place, jump to a phase, weaken it, play its entrance again. The
    /// F2 page "Boss show" and BossDebug use them; ordinary play never does.
    /// </summary>
    public sealed partial class BossShow
    {
        private const string DebugTag = "boss_show_debug";
        private int _wanted = -1;
        private float _wantedAt;
        private Vector3 _wantedPlace;
        private string _say = "";

        /// <summary>Starts a boss of the list; one that needs loaded ground first begins a good second later.</summary>
        internal string DebugStart(int index)
        {
            BossEntry e = BossCatalog.At(index);
            if (e == null) return "There is no boss " + index + ". The list has 0 to " + (BossCatalog.All.Length - 1) + ".";
            if (Game.Player == null || Game.Player.IsDead || Game.Root == null) return "Start or load a game first.";
            if (CrystalWarSystem.StoryMission) return "A mission is running: end it first.";
            DebugStop();
            if (Game.Menus != null) Game.Menus.Close();
            if (Game.Player.InVehicle) Game.Player.ExitVehicleImmediate(false);
            Vector3 place;
            switch (e.Kind)
            {
                case BossKind.Arena:
                    return Game.Creatures != null && Game.Creatures.ShowDebugArena(e.Id) ? e.Title + " begins in a second, in its own arena." : "This world has no arena for " + e.Title + ".";
                case BossKind.Regional:
                    if (Game.Creatures == null || Game.Layout == null || !Game.Layout.Realms04OD) return "This world has no realm courts.";
                    place = e.Id == RegionalBossRules04OD.Castellan ? Game.Layout.RealmChallenge04OC : Game.Layout.AzureGlade04OC;
                    Game.Root.TeleportPlayer(place + Vector3.back * 15f);
                    return Want(index, place, e.Title + " begins in a second, in its court.");
                case BossKind.Under:
                    if (Game.UnderBosses == null) return "The Underheart bosses are not running.";
                    if (Game.Creatures == null || !Game.Creatures.ShowOpenGround(out place)) return "There is no open ground in this world.";
                    Game.Root.TeleportPlayer(place);
                    return Want(index, place, e.Title + " begins in a second, on the open flats of the desert.");
                case BossKind.Night:
                    if (HearthSystem.Instance == null) return "Hearthspire is not running.";
                    string no = HearthSystem.Instance.ShowDebugNight(index - BossCatalog.FirstNight);
                    return no ?? e.Title + " comes to Hearthspire in a second.";
                default:
                    int keep = index - BossCatalog.FirstKeep;
                    SiegeBook book = CrystalWarSystem.Instance != null ? CrystalWarSystem.Instance.Book : null;
                    KeepStatus s = book != null ? book.Status(e.Id) : null;
                    if (s != null && s.State == SiegeState.Claimed) return "That keep is yours already: it has no captain.";
                    _forceBegin = true;
                    return WarDebug.Enter(keep) + ". " + e.Title + " waits before the dome.";
            }
        }

        private string Want(int index, Vector3 place, string say)
        {
            _wanted = index;
            _wantedAt = _clock + 1.2f;
            _wantedPlace = place;
            return say;
        }

        private void TickWanted()
        {
            if (_wanted < 0 || _clock < _wantedAt || Game.Player == null) return;
            BossEntry e = BossCatalog.At(_wanted);
            _wanted = -1;
            if (e.Kind == BossKind.Under)
            {
                _say = Game.UnderBosses.ShowBeginHere(e.Id);
                Log.Info(LogPrefix + "debug: " + _say);
                return;
            }
            Game.Creatures.ShowForgetDefeat(e.Id);
            Vector3 at = _wantedPlace;
            float g;
            if (CreatureDirector.GroundAt(at, 6f, out g)) at.y = g;
            CharacterBase b = Game.Creatures.SpawnBoss(e.Id, at, MathUtil.YawOf(MathUtil.Flat(Game.PlayerPosition - at)), new CreatureSpawnOptions { Hostile = true, Persistent = true, Tag = DebugTag });
            _say = b != null ? e.Title + " is here." : e.Title + " was refused: too many creatures are about. Try again.";
            Log.Info(LogPrefix + "debug: " + _say);
        }

        /// <summary>Jumps to a phase (1, 2 or 3) by setting the health just past its border. Phases only go forward.</summary>
        internal string DebugPhase(int n)
        {
            Fight f = _fight;
            if (f == null || f.Health == null || !f.Health.IsAlive) return "No boss is being fought.";
            int phase = Mathf.Clamp(n, 1, 3) - 1;
            f.Health.Health = f.Health.MaxHealth * BossShowRules.ShareFor(f.Entry, phase);
            return f.Name + ": health for phase " + (phase + 1) + (phase < f.Phase ? " (its phase stays " + (f.Phase + 1) + ": phases only go forward)." : ".");
        }

        /// <summary>Leaves the boss 3 percent of its health: one or two hits end the fight.</summary>
        internal string DebugWeaken()
        {
            Fight f = _fight;
            if (f == null || f.Health == null || !f.Health.IsAlive) return "No boss is being fought.";
            if (f.Health.Armor > 0f) f.Health.Armor = 1f;
            f.Health.Health = Mathf.Max(1f, f.Health.MaxHealth * 0.03f);
            return f.Name + " has " + Mathf.RoundToInt(f.Health.Health) + " health left. It roars once more, then strike.";
        }

        /// <summary>Plays the full entrance of a boss as if it was never met (starting its fight when it is not on).</summary>
        internal string DebugEntrance(int index)
        {
            BossEntry e = BossCatalog.At(index);
            if (e == null) return "There is no boss " + index + ".";
            _met.Remove(e.Id);
            Fight f = _fight;
            if (f == null || f.Entry != e) return DebugStart(index);
            EndEntrance(false);
            _card = null;
            f.Introduced = false;
            f.SceneBefore = false;
            f.Waited = 0f;
            return e.Title + " enters again.";
        }

        /// <summary>Ends every boss fight without a winner and clears all of the show.</summary>
        internal string DebugStop()
        {
            Fight f = _fight;
            string said = f == null ? "Nothing was running." : f.Name + " is gone.";
            _wanted = -1;
            _forceBegin = false;
            DropAll("debug stop");
            if (Game.Creatures != null && Game.Creatures.ActiveBoss != null) Game.Creatures.EndBossFight();
            UnderBossFight under = Game.UnderBosses != null ? Game.UnderBosses.ActiveFight : null;
            if (under != null && under.State != UnderBossFight.FightState.Ended) under.End(UBossEnd.Aborted, "Ended from the debug page.");
            if (HearthSystem.Instance != null && HearthSystem.Instance.ShowNightBoss != null) HearthSystem.Instance.DebugEnd(false);
            if (f != null && f.Entry.Kind == BossKind.Keep) WarDebug.Stand(f.Entry.Index - BossCatalog.FirstKeep);
            return said;
        }

        /// <summary>The whole list: number, id, name, place, and whether the player has met it.</summary>
        internal string DebugList()
        {
            StringBuilder all = new StringBuilder();
            for (int i = 0; i < BossCatalog.All.Length; i++)
            {
                BossEntry e = BossCatalog.All[i];
                all.Append(i).Append("  ").Append(e.Id).Append("  ").Append(e.Title).Append("  (").Append(PlaceOf(e)).Append(_met.Contains(e.Id) ? ", met)" : ", not met)").Append('\n');
            }
            return all.ToString();
        }

        private static string PlaceOf(BossEntry e)
        {
            switch (e.Kind)
            {
                case BossKind.Arena:
                    BossArena a = Game.Creatures != null ? Game.Creatures.ArenaFor(e.Id) : null;
                    return a != null ? a.Name + " at " + Mathf.RoundToInt(a.Center.x) + ", " + Mathf.RoundToInt(a.Center.z) : "its arena";
                case BossKind.Regional: return e.Id == RegionalBossRules04OD.Castellan ? "the Castellan's court" : "the Sovereign's court";
                case BossKind.Under: return "the Underheart, in tests the desert flats";
                case BossKind.Night: return "a Shatter Night at Hearthspire";
                default:
                    SiegeBook book = CrystalWarSystem.Instance != null ? CrystalWarSystem.Instance.Book : null;
                    KeepDefinition d = book != null ? book.Definition(e.Id) : null;
                    return d != null ? d.title : "its keep";
            }
        }

        private void DrawPage(Rect body)
        {
            float x = body.x, y = body.y, wide = 292f, tall = 40f;
            UIKit.Text(new Rect(x, y, body.width, 28f), Summary, 18, Color.white, TextAnchor.UpperLeft);
            y += 36f;
            string[] names = { "Phase 2", "Phase 3", "Weaken (3 percent)", "Stop", "Crystal attack" };
            for (int i = 0; i < names.Length; i++)
            {
                if (!UIKit.Button(new Rect(x + i * (wide * 0.8f + 8f), y, wide * 0.8f, tall), names[i], false, 17)) continue;
                _say = i == 0 ? DebugPhase(2) : i == 1 ? DebugPhase(3) : i == 2 ? DebugWeaken() : i == 3 ? DebugStop() : DebugCrystal(null);
            }
            y += tall + 14f;
            for (int i = 0; i < BossCatalog.All.Length; i++)
            {
                BossEntry e = BossCatalog.All[i];
                Rect r = new Rect(x + (i % 4) * (wide + 10f), y + (i / 4) * (tall + 8f), wide, tall);
                if (UIKit.Button(r, i + "  " + e.Title, _fight != null && _fight.Entry == e, 17)) _say = DebugStart(i);
            }
            y += Mathf.CeilToInt(BossCatalog.All.Length / 4f) * (tall + 8f) + 8f;
            UIKit.Text(new Rect(x, y, body.width, 28f), _say, 18, UIKit.Gold, TextAnchor.UpperLeft);
        }
    }
}
