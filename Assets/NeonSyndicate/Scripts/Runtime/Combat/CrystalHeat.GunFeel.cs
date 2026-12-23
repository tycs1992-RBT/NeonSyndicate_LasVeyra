using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// What the reload needs from the heat book: a vent with its own length, one that ends at once (a perfect reload), one
    /// that takes a little longer (a missed press) and one that is broken off and keeps what has already been vented.
    /// </summary>
    public sealed partial class CrystalHeat
    {
        /// <summary>Seconds the running vent takes in all (0 when none runs).</summary>
        public float VentTotalOf(int uid)
        {
            Entry e = Get(uid, false);
            return e != null && e.Venting ? e.VentTotal : 0f;
        }

        /// <summary>Gives a vent that has just started its own length. The heat stays where it is and drains over it.</summary>
        public void SetVentLength(int uid, float seconds)
        {
            Entry e = Get(uid, false);
            if (e == null || !e.Venting) return;
            e.VentStartHeat = Mathf.Clamp01(e.Heat);
            e.VentTotal = Mathf.Max(0.3f, seconds);
            e.VentLeft = e.VentTotal;
        }

        /// <summary>Ends the vent at once: the gun is cold and can fire. Returns false when no vent runs.</summary>
        public bool FinishVent(int uid)
        {
            Entry e = Get(uid, false);
            if (e == null || !e.Venting) return false;
            e.Venting = false;
            e.Forced = false;
            e.VentLeft = 0f;
            e.Heat = 0f;
            return true;
        }

        /// <summary>Makes the running vent longer. The heat does not jump, it only drains more slowly from here.</summary>
        public void ExtendVent(int uid, float seconds)
        {
            Entry e = Get(uid, false);
            if (e == null || !e.Venting || !(seconds > 0f)) return;
            float heat = e.Heat;
            e.VentLeft += seconds;
            e.VentTotal += seconds;
            e.VentStartHeat = Mathf.Clamp(heat * e.VentTotal / Mathf.Max(0.01f, e.VentLeft), 0f, 2f);
        }

        /// <summary>Breaks the vent off: the gun can fire again and keeps the heat that is left. Returns false when none runs.</summary>
        public bool CutVent(int uid)
        {
            Entry e = Get(uid, false);
            if (e == null || !e.Venting) return false;
            e.Venting = false;
            e.Forced = false;
            e.VentLeft = 0f;
            e.LastHeatAt = Now;
            return true;
        }
    }
}
