using System;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// A target that is no creature at all: a seal on a dome, a part of a giant. It has no body to see, no mind and no life of
    /// its own, only a ball in the air and somebody who hears every blow. Because it is a creature to the rest of the game,
    /// fists, powers, the pet, guns and the lock find it without a line of new code.
    /// </summary>
    public sealed partial class Creature
    {
        private Func<DamageInfo, float> _struck;

        /// <summary>True for a target of a great battle (it never thinks, moves or falls by itself).</summary>
        public bool IsTarget { get { return _struck != null; } }

        /// <summary>
        /// Makes a target. Struck gets every blow and says how much of it counted: 0 means that it rang off. Its bar shows the
        /// life that Shows gave it.
        /// </summary>
        internal static Creature MakeTarget(Transform parent, string name, Vector3 at, float radius, string tag, Func<DamageInfo, float> struck)
        {
            GameObject go = new GameObject("Target " + name);
            go.SetActive(false);
            go.layer = Layers.Characters;
            go.transform.SetParent(parent, false);
            go.transform.position = at;
            Creature c = go.AddComponent<Creature>();
            c._struck = struck;
            SphereCollider ball = go.AddComponent<SphereCollider>();
            ball.radius = radius;
            // Blows find it, nobody bumps into it.
            ball.excludeLayers = ~0;
            GameObject middle = new GameObject("Middle");
            middle.transform.SetParent(go.transform, false);
            c.AimAnchor = c.HeadAnchor = middle.transform;
            c.Setup(CreatureSpeciesDb.Get("glass_mite"), new CreatureSpawnOptions { NoRewards = true, Persistent = true, Hostile = true, Tag = tag, DisplayName = name }, 0f);
            c.Health.enabled = false;
            c.Health.FilterBurns = false;
            c.Health.SurfaceTint = Color.white;
            c.Health.Surface = ImpactSurface.Crystal;
            c.Poise = c.MaxPoise = 100000f;
            c.Size = radius * 2f;
            c.Radius = c.BodyRadius = radius;
            c.BodyHeight = radius * 2f;
            c.Ready = true;
            go.SetActive(true);
            return c;
        }

        /// <summary>How wide the target is now, and where its ball sits.</summary>
        internal void TargetSize(float radius, Vector3 offset)
        {
            SphereCollider ball = GetComponent<SphereCollider>();
            if (ball != null)
            {
                ball.radius = radius;
                ball.center = offset;
            }
            AimAnchor.localPosition = offset;
            Size = BodyHeight = radius * 2f;
            Radius = BodyRadius = radius;
        }

        /// <summary>The life its bar shows.</summary>
        internal void TargetShows(float left, float full)
        {
            Health.MaxHealth = Mathf.Max(1f, full);
            Health.Health = Mathf.Clamp(left, 1f, Health.MaxHealth);
        }

        private bool TargetFilter(ref DamageInfo info)
        {
            if (_dead || !Ready || info.Amount <= 0f || float.IsNaN(info.Amount)) return false;
            float took = _struck(info);
            // Its end is told by whoever owns it, never by a last blow.
            took = Mathf.Min(took, Health.Health - 1f);
            if (took <= 0f) return false;
            info.Amount = took;
            return true;
        }
    }
}
