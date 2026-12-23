using System;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>What a post at home stands for.</summary>
    public enum HearthPostKind
    {
        /// <summary>The crystal barricade in the gate.</summary>
        Gate = 0,
        /// <summary>A ward turret.</summary>
        Turret = 1,
        /// <summary>The ward itself, hit at the core.</summary>
        Core = 2
    }

    /// <summary>
    /// A thing at home that attackers can hunt and hit. It is a light body without a rig or a mind: enemies aim at it as at
    /// a person, and every blow is handed to the night (NightFight) while its own health stays full. The player, his pets
    /// and his turrets can never hurt it, so nothing is ever broken by accident.
    /// </summary>
    public sealed class HearthPost : CharacterBase, IDamageFilter
    {
        private const float Full = 1000000f;

        /// <summary>What this post stands for.</summary>
        public HearthPostKind Kind;
        /// <summary>Which turret it is (0 or 1); 0 for the gate and the core.</summary>
        public int Index;
        /// <summary>Hears every blow: the post, the damage, and who struck it.</summary>
        public Action<HearthPost, float, CharacterBase> Struck;

        private Collider _touch;
        private CharacterController _passes;

        public override Vector3 Velocity { get { return Vector3.zero; } }

        protected override void OnBeforeRagdoll() { }

        protected override void OnAfterRagdoll() { }

        /// <summary>
        /// Makes a post. Feet: where it stands. Chest: the height attackers aim at, in metres over the feet. Radius: how wide
        /// it is for them. Its collider is a small ball at the feet: blows look for one nearby, but bullets fly over it.
        /// </summary>
        public static HearthPost Create(Transform parent, HearthPostKind kind, int index, Vector3 feet, float chest, float radius)
        {
            GameObject go = new GameObject("Home post " + kind + " " + index);
            go.layer = Layers.Characters;
            go.transform.SetParent(parent, false);
            go.transform.position = feet;
            HearthPost p = go.AddComponent<HearthPost>();
            p.Kind = kind;
            p.Index = index;
            p.DisplayName = kind == HearthPostKind.Gate ? "Gate barricade" : (kind == HearthPostKind.Turret ? "Ward turret" : "Ward");
            p.BodyRadius = radius;
            p.BodyHeight = Mathf.Max(1f, chest);
            GameObject aim = new GameObject("Aim");
            aim.transform.SetParent(go.transform, false);
            aim.transform.localPosition = Vector3.up * chest;
            p.AimAnchor = p.HeadAnchor = aim.transform;
            p.Team = go.AddComponent<TeamTag>();
            p.Team.Team = NeonSyndicate.Team.Player;
            p.Health = go.AddComponent<CharacterHealth>();
            p.Health.MaxHealth = p.Health.Health = Full;
            p.Health.Armor = 0f;
            p.Health.HeadHeight = 1000f;
            p.Health.Surface = ImpactSurface.Crystal;
            p.Health.SurfaceTint = LookPower.Light("glass");
            p.Health.Filter = p;
            p.Health.Damaged += p.OnStruck;
            SphereCollider ball = go.AddComponent<SphereCollider>();
            ball.radius = 0.2f;
            ball.center = Vector3.up * 0.2f;
            // Found by blows, but nobody bumps into it: it touches no layer at all.
            ball.excludeLayers = ~0;
            p._touch = ball;
            return p;
        }

        /// <summary>Only attackers can hit a post: not the player, not his side, and nothing without a source.</summary>
        public bool FilterDamage(ref DamageInfo info)
        {
            if (info.Source == null || info.FromPlayer || float.IsNaN(info.Amount) || info.Amount <= 0f) return false;
            int gang;
            return TeamTag.Of(info.Source, out gang) != NeonSyndicate.Team.Player;
        }

        private void OnStruck(DamageInfo info)
        {
            Health.Health = Full;
            Health.Burning = 0f;
            if (Struck != null) Struck(this, info.Amount, info.Source != null ? info.Source.GetComponentInParent<CharacterBase>() : null);
        }

        /// <summary>True while attackers may pick this post. A fallen post counts as dead, so they look for something else.</summary>
        public bool Standing
        {
            get { return Health != null && Health.IsAlive; }
            set { if (Health != null) Health.Health = value ? Full : 0f; }
        }

        /// <summary>The player walks straight through a post (its little ball never trips him).</summary>
        public void LetThrough(PlayerController player)
        {
            CharacterController c = player != null ? player.GetComponent<CharacterController>() : null;
            if (c == null || c == _passes || _touch == null) return;
            Physics.IgnoreCollision(_touch, c, true);
            _passes = c;
        }
    }
}
