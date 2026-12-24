using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// The pet as somebody an enemy can go for. The pet's body is no character, so this stand-in sits on it: a handler's beast
    /// and taunted enemies hunt it, and what hits it wears the pet's own health (BondSystem.HurtByFoe). It has no collider,
    /// blocks nothing and is found by no lock or aim. It is gone while the pet is down, hidden or away: whoever hunted it then
    /// goes back to the player by himself.
    /// </summary>
    public sealed class PetStandIn : CharacterBase, IDamageFilter
    {
        private CompanionController _body;

        /// <summary>The stand-in of the pet that is out now, or null.</summary>
        public static PetStandIn Active { get { return Game.Bonds != null ? Game.Bonds.StandIn : null; } }

        public override Vector3 Velocity { get { return _body != null ? _body.Velocity : Vector3.zero; } }

        protected override void OnBeforeRagdoll() { }

        protected override void OnAfterRagdoll() { }

        /// <summary>Puts a stand-in on the body of a pet.</summary>
        public static PetStandIn Make(CompanionController body)
        {
            GameObject go = new GameObject("Pet stand-in");
            go.transform.SetParent(body.transform, false);
            PetStandIn p = go.AddComponent<PetStandIn>();
            p._body = body;
            p.DisplayName = body.DisplayName;
            p.Health = go.AddComponent<CharacterHealth>();
            p.Health.MaxHealth = p.Health.Health = 1000f;
            p.Health.Filter = p;
            GameObject chest = new GameObject("Chest");
            chest.transform.SetParent(go.transform, false);
            chest.transform.localPosition = Vector3.up * Mathf.Max(0.35f, body.Profile.BodyHeight * 0.6f);
            p.AimAnchor = p.HeadAnchor = chest.transform;
            p.BodyRadius = Mathf.Max(0f, body.Profile.BodyRadius - 0.3f);
            return p;
        }

        /// <summary>The pet takes the hit; the stand-in itself is never hurt.</summary>
        public bool FilterDamage(ref DamageInfo info)
        {
            if (Game.Bonds != null) Game.Bonds.HurtByFoe(info);
            return false;
        }
    }
}
