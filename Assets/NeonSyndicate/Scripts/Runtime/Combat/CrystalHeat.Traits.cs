using UnityEngine;

namespace NeonSyndicate
{
    public sealed partial class CrystalHeat
    {
        /// <summary>
        /// Takes heat off a gun at once (Cooling Kill and a wish). A gun that vents already gets its vent shortened by the same
        /// share. Returns the heat that really went away.
        /// </summary>
        public float Cool(int uid, float amount)
        {
            Entry e = Get(uid, false);
            if (e == null || !(amount > 0f)) return 0f;
            float gone = Mathf.Min(e.Heat, amount);
            if (e.Venting)
            {
                e.VentLeft = Mathf.Max(0f, e.VentLeft - amount * e.VentTotal);
                e.Heat = Mathf.Clamp01(e.VentStartHeat * e.VentLeft / Mathf.Max(0.01f, e.VentTotal));
                return gone;
            }
            e.Heat -= gone;
            return gone;
        }
    }
}
