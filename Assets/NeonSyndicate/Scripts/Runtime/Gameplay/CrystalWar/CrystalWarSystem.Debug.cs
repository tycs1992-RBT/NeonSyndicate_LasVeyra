using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// Test requests for the F2 "War" page and the proof route: travel to a keep, drop its ward, start the siphon, finish
    /// the siege, choose, grant a Strain, start a counterattack, reset the war. They go through the same book requests as
    /// play (the book still refuses what it must), only faster. They are never reached from ordinary play.
    /// </summary>
    public sealed partial class CrystalWarSystem
    {
        /// <summary>Debug: moves the player to a keep, either just outside its gate (beyond the alert radius) or into the court.</summary>
        public bool DebugTravel(string id, bool outside)
        {
            KeepView v = View(id);
            if (v == null || Game.Root == null || Game.Player == null) return false;
            Vector3 gate = v.GateWorld;
            Vector3 away = MathUtil.Flat(gate - v.Origin);
            away = away.sqrMagnitude > 0.01f ? away.normalized : Vector3.back;
            Vector3 to = outside ? v.Origin + away * (AlertRadius + 14f) : gate + away * -2f;
            Game.Root.TeleportPlayer(to);
            Log.Info(LogPrefix + "Debug: travel to " + v.Definition.title + (outside ? " (outside the alert radius)." : " (inside the gate)."));
            return true;
        }

        /// <summary>Debug: begins the siege at a keep (the player must be at it) and breaks every pylon.</summary>
        public bool DebugDropWard(string id)
        {
            KeepView v = View(id);
            if (v == null || Book == null) return false;
            KeepStatus s = Book.Status(id);
            if (s.State == SiegeState.Dormant || (s.Suspended && SiegeBook.IsOpenState(s.State, s.SiphonFull)))
            {
                if (_presentAt != id) DebugTravel(id, false);
                _presentAt = id;
                if (!TryBeginSiege(v)) return false;
            }
            for (int i = 0; i < v.PylonCount; i++)
            {
                WardPylon p = v.Pylon(i);
                if (p != null && !Book.Status(id).PylonDown(i)) OnPylonBroken(p);
            }
            return Book.Status(id).State == SiegeState.WardDown;
        }

        /// <summary>Debug: drops the ward if needed and puts the player in the shard ring, so the siphon runs.</summary>
        public bool DebugStartSiphon(string id)
        {
            KeepView v = View(id);
            if (v == null) return false;
            KeepStatus s = Book.Status(id);
            if (s.WardUp && !DebugDropWard(id)) return false;
            if (Game.Root != null) Game.Root.TeleportPlayer(v.World(new Vector3(0f, KeepGeometry.FloorTop, -KeepGeometry.RingRadius * 0.6f)));
            _presentAt = id;
            Log.Info(LogPrefix + "Debug: " + v.Definition.title + " siphon started (player in the shard ring).");
            return true;
        }

        /// <summary>Debug: fills the siphon at once; the choice panel opens when openPanel is set.</summary>
        public bool DebugFinishSiege(string id, bool openPanel)
        {
            KeepView v = View(id);
            if (v == null) return false;
            KeepStatus s = Book.Status(id);
            if (s.WardUp && !DebugDropWard(id)) return false;
            SiphonResult r = Book.DebugFillSiphon(id);
            if (r != SiphonResult.Completed && r != SiphonResult.CompletedFirst) return Book.Status(id).AwaitingChoice;
            bool first = r == SiphonResult.CompletedFirst;
            if (openPanel) SiphonFilled(v, first);
            else
            {
                EndWaves();
                if (first) GrantFirstSiphon(v);
                else BringEcho(v.Family);
                RefreshViews(true);
                Log.Info(LogPrefix + "Debug: " + v.Definition.title + " siphon filled" + (first ? " (first)." : "."));
            }
            return true;
        }

        /// <summary>Debug: makes the choice at a full siphon without the panel.</summary>
        public bool DebugChoose(string id, SiegeChoice choice)
        {
            KeepView v = View(id);
            if (v == null) return false;
            if (_panel != null && _panel.IsOpen) return false;
            return Choose(v, choice);
        }

        /// <summary>Debug: owns a Strain at once (and sockets it if a socket is free).</summary>
        public bool DebugGrantStrain(string strain)
        {
            if (Book == null || !Book.DebugGrantStrain(strain)) return false;
            Log.Info(LogPrefix + "Debug: Strain granted: " + strain + (Book.IsSocketed(strain) ? " (socketed)." : "."));
            return true;
        }

        /// <summary>Debug: moves the player to a claimed keep and starts its counterattack now.</summary>
        public bool DebugStartCounterattack(string id)
        {
            KeepView v = View(id);
            if (v == null || Book == null || Book.Status(id).State != SiegeState.Claimed) return false;
            DebugTravel(id, false);
            _presentAt = id;
            if (!Book.DebugStartAttack(id)) return false;
            Banner("HOLD " + v.Definition.title.ToUpperInvariant(), "Test counterattack: stay at the keep until it breaks.", UIKit.Pink, 5f);
            RefreshViews(true);
            return true;
        }

        /// <summary>Debug: announces a claimed keep's counterattack for two in-game hours from now.</summary>
        public bool DebugScheduleCounterattack(string id)
        {
            return Book != null && Book.DebugScheduleAttack(id, NowHours);
        }

        /// <summary>Debug: a fresh war (every keep dormant, no Strains, empty sockets). Saves change only when the game is saved.</summary>
        public void DebugResetWar()
        {
            if (Book == null) return;
            Book.Reset();
            OnWarReplaced();
            Log.Info(LogPrefix + "Debug: the war was reset.");
        }
    }
}
