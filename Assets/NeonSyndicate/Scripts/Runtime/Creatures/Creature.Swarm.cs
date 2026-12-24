using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// The thin body of a swarmer: a creature without bones, brain or drawing. It only carries health and one capsule, so
    /// that every blow, power, gun, Fusion and pet that knows creatures finds it. HordeSwarm moves it, draws it and decides
    /// what happens when it is hit. The bodies are kept and used again.
    /// </summary>
    public sealed partial class Creature
    {
        /// <summary>The swarm this thin body belongs to, or null for every ordinary creature.</summary>
        public HordeSwarm Swarm { get; private set; }
        /// <summary>Its place in the swarm's list.</summary>
        public int SwarmIndex { get; private set; }
        public bool IsSwarmer { get { return Swarm != null; } }

        /// <summary>True for a body of a swarm, whatever kind of reference the caller holds.</summary>
        public static bool InSwarm(CharacterBase c)
        {
            Creature s = c as Creature;
            return s != null && s.Swarm != null;
        }

        private CapsuleCollider _swarmBody;

        /// <summary>Makes one thin body, switched off until the swarm needs it.</summary>
        internal static Creature MakeSwarmer(HordeSwarm swarm, int index, Transform parent)
        {
            GameObject go = new GameObject("Swarmer " + index);
            go.SetActive(false);
            go.layer = Layers.Characters;
            go.transform.SetParent(parent, false);
            Creature c = go.AddComponent<Creature>();
            c.Swarm = swarm;
            c.SwarmIndex = index;
            c._swarmBody = go.AddComponent<CapsuleCollider>();
            // Blows and shots aim at the middle of the small body, not at the height of a grown person's chest.
            GameObject middle = new GameObject("Middle"), top = new GameObject("Top");
            middle.transform.SetParent(go.transform, false);
            top.transform.SetParent(go.transform, false);
            c.AimAnchor = middle.transform;
            c.HeadAnchor = top.transform;
            c.Setup(CreatureSpeciesDb.Get("glass_mite"), new CreatureSpawnOptions { NoRewards = true, Persistent = true, Hostile = true, Tag = HordeSwarm.BodyTag, DisplayName = "Swarmer" }, 0f);
            // Burning is told by the swarm itself, so the health needs no step of its own.
            c.Health.enabled = false;
            c.Health.FilterBurns = false;
            c.Poise = c.MaxPoise = 100000f;
            c.Ready = true;
            return c;
        }

        /// <summary>Puts the thin body back into the world as another swarmer.</summary>
        internal void SwarmWake(int kind, float size, float health, Vector3 at)
        {
            float tall = SwarmMesh.Tall[kind] * size, floats = kind == (int)SwarmKind.GlassEye ? SwarmMesh.EyeFloats : 0f;
            _dead = false;
            _hurt = 0f;
            _vel = Vector3.zero;
            _staggerUntil = 0f;
            Size = Mathf.Max(0.5f, tall);
            Radius = BodyRadius = SwarmMesh.Radius[kind] * size;
            BodyHeight = floats + tall;
            // One capsule from the ground up: a floating eye can be reached by a blow too.
            float high = Mathf.Max(floats + tall, Radius * 2f + 0.05f);
            _swarmBody.radius = Radius + 0.06f;
            _swarmBody.height = high;
            _swarmBody.center = new Vector3(0f, high * 0.5f, 0f);
            AimAnchor.localPosition = new Vector3(0f, floats + tall * 0.55f, 0f);
            HeadAnchor.localPosition = new Vector3(0f, floats + tall, 0f);
            Health.MaxHealth = Mathf.Max(1f, health);
            Health.Revive(Health.MaxHealth);
            Health.Armor = 0f;
            Health.SurfaceTint = BattleFx.Tint((WarFamily)kind);
            transform.SetPositionAndRotation(at, Quaternion.identity);
            Target = Game.Player;
            Mode = CreatureMode.Hunt;
            Provoked = true;
            ResonanceSystem.Forget(this);
            GauntletMarks.Forget(this);
            gameObject.SetActive(true);
        }

        /// <summary>Takes the thin body out of the world until it is needed again.</summary>
        internal void SwarmSleep()
        {
            _dead = true;
            Mode = CreatureMode.Dead;
            ResonanceSystem.Forget(this);
            GauntletMarks.Forget(this);
            if (gameObject.activeSelf) gameObject.SetActive(false);
        }

        /// <summary>The swarm's own damage took it (a chain, a blast, fire): dead from now on, without the events of a blow.</summary>
        internal void SwarmGone()
        {
            _dead = true;
            Mode = CreatureMode.Dead;
        }

        /// <summary>Follows the swarm's own numbers.</summary>
        internal void SwarmPlace(Vector3 at, float yaw, Vector3 velocity)
        {
            _vel = velocity;
            transform.SetPositionAndRotation(at, Quaternion.AngleAxis(yaw, Vector3.up));
        }

        private bool SwarmFilter(ref DamageInfo info)
        {
            if (_dead || Swarm == null) return false;
            return Swarm.Filter(SwarmIndex, ref info);
        }

        private void SwarmHurt(DamageInfo info)
        {
            if (Swarm != null && Health.LastApplied > 0f && Health.IsAlive) Swarm.Hurt(SwarmIndex, info);
            if (info.FromPlayer) CombatDirector.MarkCombat();
        }

        private void SwarmDied(DamageInfo info)
        {
            if (_dead) return;
            _dead = true;
            Mode = CreatureMode.Dead;
            if (Swarm != null) Swarm.Fell(SwarmIndex, info);
        }
    }
}
