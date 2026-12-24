using System;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// How a horde boss comes into the world and how it leaves it. It falls big: the body stops where it stands and turns
    /// to crystal, it holds for a breath, then it breaks and the tear pulls the pieces in and shuts over them.
    /// </summary>
    public sealed partial class HordeBoss
    {
        private int _fallStep;
        private float _fallFx;
        private Vector3 _fallAt, _fallDir;

        /// <summary>
        /// Makes the body of the boss of a tier: its species reshaped (HordeBossRules.Look), with this much health, hostile,
        /// never sent away for being far, without the rewards of a creature. Hand it to Begin. Null when the creatures are
        /// not running.
        /// </summary>
        public static CharacterBase SpawnBody(int tier, Vector3 at, float yaw, float health)
        {
            tier = Mathf.Clamp(tier, 1, HordeRules.Tiers);
            CreatureSpecies sp = CreatureSpeciesDb.Get(HordeBossRules.Species(tier));
            if (sp == null)
            {
                Log.Warn("Horde boss: unknown species '" + HordeBossRules.Species(tier) + "'");
                return null;
            }
            try
            {
                int seed = 61724 + tier * 97;
                CreatureBody body = CreatureBuilder.Build(HordeBossRules.Look(tier, seed), 2);
                CreatureSpawnOptions o = new CreatureSpawnOptions
                {
                    Tag = BodyTag, Hostile = true, Persistent = true, Elite = true, NoRewards = true, DisplayName = HordeBossRules.Name(tier), Seed = seed
                };
                float y;
                if (CreatureDirector.GroundAt(at, 3f, out y)) at.y = y;
                Creature c = Creature.Spawn(sp, at, yaw, o, body, null);
                c.Seed = seed;
                if (c.Health != null)
                {
                    c.Health.MaxHealth = Mathf.Max(1f, health);
                    c.Health.Health = c.Health.MaxHealth;
                }
                // The creature director knows every creature of the world: clean-ups and the screen read its list.
                if (Game.Creatures != null && Game.Creatures.Live != null && !Game.Creatures.Live.Contains(c)) Game.Creatures.Live.Add(c);
                return c;
            }
            catch (Exception e)
            {
                Log.Exception("Horde boss body", e);
                return null;
            }
        }

        // ================================================================== the fall

        private void BeginFall(DamageInfo info)
        {
            Beaten = true;
            StopMove();
            EndCourt(false);
            DropZones();
            _stage = Stage.Fall;
            _t = 0f;
            _fallStep = 0;
            _fallFx = 0f;
            Vector3 chest = Body.ChestPosition, feet = Body.transform.position;
            _fallAt = info.Point.sqrMagnitude > 0.01f ? info.Point : chest;
            Vector3 away = MathUtil.Flat(info.Direction);
            _fallDir = away.sqrMagnitude > 0.01f ? away.normalized : MathUtil.Flat(chest - Game.PlayerPosition).normalized;
            // It stops where it stands, in the pose it had, and its hide goes to crystal.
            if (_beast != null)
            {
                _beast.HordeStill();
                if (_beast.CRig != null)
                {
                    _beast.CRig.SetCollidersEnabled(false);
                    Material stone = BattleFx.Lit(_family);
                    if (stone != null && _beast.CRig.Renderer != null) _beast.CRig.Renderer.sharedMaterial = stone;
                }
            }
            if (_look != null) _look.Crystal(_family);
            HordeBossSounds.Play(HordeBossSounds.Clip.Crystal, _family, chest, 1f, 1f);
            BattleFx.Ring(_family, feet + Vector3.up * 0.15f, Vector3.up, Wide * 0.5f, Wide + 5f, 0.3f, HordeBossRules.FallHolds, false);
            BattleFx.Glint(chest, _family, 9f, 22f, HordeBossRules.FallHolds);
            CombatDirector.HitStop(0.12f);
            if (Game.Cam != null) Game.Cam.Shake(0.6f);
            if (Swarm != null) Swarm.Angry = true;
        }

        private void TickFall(float dt)
        {
            _t += dt;
            Vector3 tear = TearAt + Vector3.up * 1.2f;
            if (_fallStep == 0)
            {
                // One breath of stillness.
                if (_t < HordeBossRules.FallHolds) return;
                _fallStep = 1;
                Vector3 chest = Body.ChestPosition;
                BattleFx.Shatter(Body, _family, 3f, _fallAt, _fallDir, ShatterTier.Full);
                if (_look != null) _look.Hide();
                if (_beast != null && _beast.CRig != null && _beast.CRig.Renderer != null) _beast.CRig.Renderer.enabled = false;
                Vector3 to = tear - chest;
                Vector3 pull = to.sqrMagnitude > 0.25f ? to.normalized : Vector3.up;
                BattleFx.Shards(_family, chest, pull, 12f, 0.7f, 0.4f, 1.2f, 28);
                BattleFx.Shards(_family, chest + Vector3.up * Tall * 0.3f, Vector3.up, 8f, 1f, 0.3f, 1f, 14);
                BattleFx.Glint(chest, _family, 12f, 26f, 0.4f);
                HordeBossSounds.Play(HordeBossSounds.Clip.Swallow, _family, tear, 1f, 1f);
                CombatDirector.HitStop(0.08f);
                if (Game.Cam != null) Game.Cam.Shake(1f);
                return;
            }
            if (_fallStep == 1)
            {
                // The tear pulls everything in.
                _fallFx -= dt;
                if (_fallFx <= 0f)
                {
                    _fallFx = 0.12f;
                    BattleFx.Inward(_family, tear, 4f + Wide * 2f, 10, 0.2f);
                    Vector3 from = Body.ChestPosition + UnityEngine.Random.insideUnitSphere * Wide;
                    Vector3 to = tear - from;
                    if (to.sqrMagnitude > 0.25f) BattleFx.Shards(_family, from, to.normalized, 14f, 0.25f, 0.3f, 0.7f, 5);
                }
                if (_t < HordeBossRules.FallEnds) return;
                _fallStep = 2;
                BattleFx.Ring(_family, TearAt + Vector3.up * 0.2f, Vector3.up, 6f, 0.3f, 0.35f, 0.45f, false);
                BattleFx.Glint(tear, _family, 10f, 24f, 0.3f);
                BattleFx.Impact(tear, Vector3.up, _family, 2f);
                return;
            }
            // The broken body stays hidden a little longer for the pieces that still lie there, then it is taken away.
            if (_t < HordeBossRules.FallEnds + 2.5f) return;
            Unbind();
            if (_look != null) { _look.Remove(); _look = null; }
            if (Body != null) Destroy(Body.gameObject);
            Body = null;
            _beast = null;
            _stage = Stage.Gone;
            if (Instance == this) Instance = null;
            enabled = false;
        }
    }
}
