using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>What the clash needs of the Twin Beam: where it runs while it burns, and a way to take it over.</summary>
    public sealed partial class ArmWeapons
    {
        /// <summary>True while the Twin Beam burns. From is between his palms, way is where it points.</summary>
        internal bool ClashBeam(PlayerController p, out Vector3 from, out Vector3 way)
        {
            from = Vector3.zero;
            way = Vector3.forward;
            if (p == null || !Beaming || _beam == null || _beamT < 0.16f) return false;
            from = Palms(p);
            way = _beamWay;
            return true;
        }

        /// <summary>The clash draws both beams from now on: his own goes out without its last word.</summary>
        internal void ClashTookBeam()
        {
            if (!Beaming) return;
            if (_beam != null) _beam.Off(false);
            _beam = null;
            _beamOver = 0f;
        }
    }
}
