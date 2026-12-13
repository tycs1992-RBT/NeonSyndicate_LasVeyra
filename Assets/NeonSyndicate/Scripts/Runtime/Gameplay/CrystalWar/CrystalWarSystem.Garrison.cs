using System;
using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// The garrison of the keep being fought: raised when its siege begins or resumes, kept only while the book says the
    /// fight runs there (a siege that is not paused, or a counterattack), and cleared, every body with it, the moment
    /// it stops: the player left, the siphon filled, the ward returned, or the war was replaced. One garrison at a time,
    /// because the book allows one fight at a time.
    /// </summary>
    public sealed partial class CrystalWarSystem
    {
        private KeepGarrison _garrison;
        /// <summary>Who fell in each keep's current siege (a resumed siege raises only the survivors).</summary>
        private readonly Dictionary<string, GarrisonRecord> _records = new Dictionary<string, GarrisonRecord>(StringComparer.Ordinal);

        /// <summary>The fighters at the keep being fought, or null.</summary>
        public KeepGarrison Garrison { get { return _garrison; } }

        private void RaiseGarrison(KeepView view)
        {
            if (view == null || Book == null) return;
            if (_garrison != null && _garrison.View == view) return;
            ClearGarrison("another keep's fight began");
            try
            {
                GarrisonRecord record;
                if (!_records.TryGetValue(view.Definition.id, out record))
                {
                    record = new GarrisonRecord();
                    _records[view.Definition.id] = record;
                }
                _garrison = new KeepGarrison(view, transform, Game.Seed * 31 + view.Index * 7919 + Book.Revision, record);
                _garrison.Raise();
            }
            catch (Exception e)
            {
                Log.Exception(LogPrefix + "Garrison " + view.Definition.id, e);
                ClearGarrison("it failed to raise");
            }
        }

        /// <summary>The siege at this keep is over (the ward returned, the choice was made): its next siege starts with a full garrison.</summary>
        private void ForgetGarrison(string id)
        {
            if (id != null) _records.Remove(id);
        }

        private void ClearGarrison(string why)
        {
            if (_garrison == null) return;
            KeepGarrison g = _garrison;
            _garrison = null;
            try { g.Clear(); }
            catch (Exception e) { Log.Exception(LogPrefix + "Garrison clear", e); }
            Log.Info(LogPrefix + g.View.Definition.title + ": garrison cleared (" + why + "), " + g.Kills + " of " + g.Spawned + " fighters fell.");
        }

        /// <summary>Every frame: the garrison stays only while its keep's fight runs.</summary>
        private void TickGarrison(float dt)
        {
            if (_garrison == null) return;
            KeepStatus s = Book != null ? Book.Status(_garrison.View.Definition.id) : null;
            if (s == null || !(s.Active || s.AttackRunning))
            {
                ClearGarrison(s == null ? "the war was replaced" : (s.AwaitingChoice ? "the siphon is full" : "the fight stopped"));
                return;
            }
            _garrison.Tick(dt, s.Active);
        }
    }
}
