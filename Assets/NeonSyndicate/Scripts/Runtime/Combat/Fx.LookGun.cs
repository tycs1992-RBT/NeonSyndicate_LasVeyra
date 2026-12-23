using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>Coloured sparks and the thin breath of smoke of the gun effects, from the pooled particle emitters.</summary>
    public sealed partial class Fx
    {
        private ParticleSystem _gunSparks;

        /// <summary>Small glowing sparks in any colour.</summary>
        public void GunSparks(Vector3 pos, Vector3 vel, Color c, int count, float size, float spread)
        {
            if (_gunSparks == null) _gunSparks = Emitter("Gun Sparks", Mats.Additive("Look Gun Spark", Color.white, Tex.SoftDot()), 260, 0.55f, true);
            Emit(_gunSparks, pos, vel, size, 0.3f, c, count, spread);
        }

        /// <summary>A little smoke that leaves the muzzle and hangs for a moment.</summary>
        public void GunBreath(Vector3 pos, Vector3 dir, float size)
        {
            Emit(_smoke, pos + dir * 0.1f, dir * 1.1f + Vector3.up * 0.4f, 0.17f * size, 0.7f, new Color(0.66f, 0.68f, 0.74f, 0.17f), 1, 0.12f);
        }

        /// <summary>Small bits of the struck material that jump out and fall.</summary>
        public void GunBits(Vector3 pos, Vector3 vel, Color c, int count, float size)
        {
            Emit(_debris, pos, vel, size, 0.6f, c, count, 1.7f);
        }
    }
}
