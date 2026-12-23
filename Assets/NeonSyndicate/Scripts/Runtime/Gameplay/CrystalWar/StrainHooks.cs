using System;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// The four single lines in Abilities that the later Strains listen to. Each one does nothing unless its Strain sits in
    /// a Resonator socket, and a fault in a Strain never stops the power itself.
    /// </summary>
    public static class StrainHooks
    {
        /// <summary>The Strains at work when this one is socketed, else null.</summary>
        private static StrainWorks With(string strain)
        {
            CrystalWarSystem war = CrystalWarSystem.Instance;
            return war != null && war.Book != null && war.Book.IsSocketed(strain) ? war.Strains : null;
        }

        /// <summary>Quartz Ward went up for this many seconds (Flarequartz).</summary>
        public static void WardRaised(PlayerController p, float seconds)
        {
            try
            {
                StrainWorks w = With(StrainRules.Flarequartz);
                if (w != null && p != null) w.WardRaised(p, seconds);
            }
            catch (Exception e) { Log.Exception("Strain Flarequartz", e); }
        }

        /// <summary>Mirage Step moved the player away from start (Afterimage).</summary>
        public static void MirageStepped(PlayerController p, Vector3 start)
        {
            try
            {
                StrainWorks w = With(StrainRules.Afterimage);
                if (w != null && p != null) w.RaiseDecoy(p, start);
            }
            catch (Exception e) { Log.Exception("Strain Afterimage", e); }
        }

        /// <summary>Roc Call struck once (Twin Roc).</summary>
        public static void RocCalled(PlayerController p)
        {
            try
            {
                StrainWorks w = With(StrainRules.TwinRoc);
                if (w != null && p != null) w.CallTwin();
            }
            catch (Exception e) { Log.Exception("Strain Twin Roc", e); }
        }

        /// <summary>Canal Mend began (Tidemend).</summary>
        public static void MendCast(PlayerController p)
        {
            try
            {
                StrainWorks w = With(StrainRules.Tidemend);
                if (w != null && p != null) w.RaiseTide(p);
            }
            catch (Exception e) { Log.Exception("Strain Tidemend", e); }
        }
    }
}
