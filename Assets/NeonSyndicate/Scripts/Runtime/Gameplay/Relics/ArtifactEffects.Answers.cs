using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// The Artifacts that answer an attack or a Fusion: Choir Lens (a caught bolt flies home), Tide Knot (a Slip drags them to
    /// where he stood), Rime Mirror (glass closes around a parried foe), Veil Compass (a Fusion leaves a tear) and Brannoch's
    /// Knuckle (a won Clash feeds the Bond). Rime Mirror and Veil Compass make his blows worth more on somebody: HitFactor.
    /// </summary>
    public sealed partial class ArtifactEffects
    {
        /// <summary>The bolt on its way home: metres a second, how close it must come, and how long it may take.</summary>
        private const float HomeSpeed = 34f, HomeNear = 0.7f, HomeLast = 3f;
        /// <summary>The glass closes this long after the parry, so that the foe reels first and stands there like a statue of it.</summary>
        private const float GlassAfter = 0.16f;
        /// <summary>Seconds between two breaths of the tear.</summary>
        private const float TearEvery = 0.22f;

        private struct Homing
        {
            public CharacterBase To;
            public GameObject Body;
            public Vector3 At;
            public float Damage, Until;
            public WarFamily Family;
            public bool On;
        }

        private readonly Homing[] _homing = new Homing[4];
        private int _homingCount;

        private bool _knotAsk, _clashAsk, _tearAsk;
        private Vector3 _stood, _tearSpot, _tearAt;
        private float _tearUntil = -9f, _tearNext;
        private const int InsideMost = 12;
        private readonly List<CharacterBase> _inside = new List<CharacterBase>(64);

        private CharacterBase _glassAsk, _glassWho;
        private float _glassAt, _glassNext = -9f, _glassUntil = -9f;
        private bool _glassStill;

        private void DropAnswers()
        {
            _knotAsk = _clashAsk = _tearAsk = false;
            _glassAsk = null;
            _tearUntil = -9f;
            _inside.Clear();
            Break(false);
            for (int i = 0; i < _homing.Length; i++) EndHoming(i);
            _homingCount = 0;
        }

        private void StepAnswers(PlayerController p, float dt)
        {
            if (_homingCount > 0) StepHoming(p, dt);
            if (_knotAsk)
            {
                _knotAsk = false;
                PullTogether(p, _stood);
            }
            if (!ReferenceEquals(_glassAsk, null) && Time.time >= _glassAt)
            {
                CharacterBase who = _glassAsk;
                _glassAsk = null;
                Encase(who);
            }
            if (!ReferenceEquals(_glassWho, null)) StepGlass(p);
            if (_tearAsk)
            {
                _tearAsk = false;
                Tear(_tearSpot);
            }
            if (Time.time < _tearUntil) StepTear(p);
            else if (_inside.Count > 0) _inside.Clear();
            if (_clashAsk)
            {
                _clashAsk = false;
                FeedBond(p);
            }
        }

        /// <summary>
        /// What his blows are worth on this one beyond the usual: in the glass of the Rime Mirror, in the tear of the Veil Compass.
        /// CharacterHealth asks for every blow of his, so it answers at once when neither is there.
        /// </summary>
        internal static float HitFactor(CharacterBase who)
        {
            ArtifactEffects e = Instance;
            if (e == null || who == null) return 1f;
            float now = Time.time, k = 1f;
            if (now < e._glassUntil && ReferenceEquals(e._glassWho, who)) k = ArtifactRules.MirrorWorth;
            if (now < e._tearUntil && e.InTear(who)) k *= ArtifactRules.TearWorth;
            return k;
        }

        // ================================================================== Choir Lens

        /// <summary>The caught bolt leaves his arm again and finds the one who sent it.</summary>
        private void SendHome(CharacterBase to, Vector3 from, float amount, WarFamily f)
        {
            PlayerController p = Game.Player;
            if (p == null || !ArmWeapons.MayHit(to)) return;
            int slot = -1;
            for (int i = 0; i < _homing.Length && slot < 0; i++) if (!_homing[i].On) slot = i;
            if (slot < 0) return;
            Vector3 at = p.Rig != null && p.Rig.HandL != null ? p.Rig.HandL.position : from.sqrMagnitude > 0.01f ? from : p.ChestPosition;
            Vector3 way = to.ChestPosition - at;
            GameObject body = BattleFx.Bolt(f, 1.25f);
            if (body != null) body.transform.SetPositionAndRotation(at, way.sqrMagnitude > 0.01f ? Quaternion.LookRotation(way) : p.transform.rotation);
            _homing[slot] = new Homing { To = to, Body = body, At = at, Damage = ArtifactRules.Returned(amount), Until = Time.time + HomeLast, Family = f, On = true };
            _homingCount++;
            Acts(ArtifactRules.ChoirLens, 1f, true);
            BattleFx.Shards(WarFamily.Glass, at, way.normalized, 5f, 0.6f, 0.09f, 0.5f, 6);
            ArmSounds.Play(ArmSounds.Clip.Reflect, at, 0.85f, 1.2f, 80f);
        }

        private void StepHoming(PlayerController p, float dt)
        {
            for (int i = 0; i < _homing.Length; i++)
            {
                if (!_homing[i].On) continue;
                CharacterBase to = _homing[i].To;
                if (!ArmWeapons.MayHit(to) || Time.time > _homing[i].Until)
                {
                    BattleFx.Shards(_homing[i].Family, _homing[i].At, Vector3.up, 3f, 1f, 0.08f, 0.4f, 4);
                    EndHoming(i);
                    continue;
                }
                Vector3 way = to.ChestPosition - _homing[i].At;
                float far = way.magnitude, step = HomeSpeed * dt;
                if (far > step + HomeNear + ArmWeapons.Wide(to) * 0.5f)
                {
                    _homing[i].At += way / far * step;
                    if (_homing[i].Body != null) _homing[i].Body.transform.SetPositionAndRotation(_homing[i].At, Quaternion.LookRotation(way));
                    continue;
                }
                WarFamily f = _homing[i].Family;
                float damage = _homing[i].Damage;
                Vector3 at = to.ChestPosition;
                EndHoming(i);
                BattleFx.Hit(f, at, -way, 1.2f);
                BattleFx.Shards(WarFamily.Glass, at, way.normalized, 4f, 0.9f, 0.10f, 0.6f, 6);
                BattleSounds.Play(BattleSounds.Clip.HitBig, f, at, 0.8f, 1.1f);
                Strike(p, to, f, damage, way);
            }
        }

        private void EndHoming(int i)
        {
            if (!_homing[i].On) return;
            if (_homing[i].Body != null) BattleFx.Return(_homing[i].Body);
            _homing[i] = default(Homing);
            _homingCount = Mathf.Max(0, _homingCount - 1);
        }

        // ================================================================== Tide Knot

        private void PullTogether(PlayerController p, Vector3 spot)
        {
            Acts(ArtifactRules.TideKnot, 1f, true);
            Vector3 middle = spot + Vector3.up * 1.1f, ground;
            ArmWeapons.Instance.FoesNear(p, middle, ArtifactRules.KnotReach + 1f, _near);
            int shown = 0;
            for (int i = 0; i < _near.Count; i++)
            {
                CharacterBase c = _near[i];
                if (!ArmWeapons.MayDrag(p, c) || !ArmWeapons.InSight(middle, c)) continue;
                Vector3 way = ArtifactRules.Pull(c.transform.position, spot);
                if (way.sqrMagnitude < 0.01f) continue;
                ArmWeapons.Instance.DragBy(c, way);
                if (shown++ < 6) BattleFx.Motes(WarFamily.Void, c.ChestPosition, way.normalized, 5f, 0.35f, 0.07f, 0.4f, 4);
            }
            _near.Clear();
            HordeSwarm swarm = HordeSwarm.Instance;
            // The same three metres for a swarm: a short hard pull instead of a drag for each body.
            if (swarm != null && swarm.Alive > 0) swarm.PullIn(spot, ArtifactRules.KnotReach, 9f, ArtifactRules.KnotPull / 9f);
            BattleFx.Inward(WarFamily.Void, middle, 2.8f, BattleFx.Calm ? 10 : 26, 0.10f);
            if (ArmWeapons.Floor(spot, out ground)) BattleFx.Trace(WarFamily.Void, ground, Flat(p.transform.position - spot), 1.8f);
            ArmSounds.Play(ArmSounds.Clip.Lunge, middle, 0.8f, 0.7f, 70f);
        }

        // ================================================================== Rime Mirror

        private void Encase(CharacterBase who)
        {
            if (!ArmWeapons.MayHit(who)) return;
            if (Creature.InSwarm(who))
            {
                Creature small = (Creature)who;
                small.Swarm.Chill(small.SwarmIndex, ArtifactRules.MirrorSeconds);
                return;
            }
            Break(false);
            _glassNext = Time.time + ArtifactRules.MirrorRest;
            _glassUntil = Time.time + ArtifactRules.MirrorSeconds;
            _glassWho = who;
            _glassStill = false;
            NpcController n = who as NpcController;
            Creature beast = who as Creature;
            // A boss is not held. It takes more all the same.
            if (!ResonanceSystem.IsBossLike(who))
            {
                if (n != null && !n.IsCreature && !n.IsRagdolled && !n.InVehicle && !n.CarriedH8S && n.Anim != null)
                {
                    // It stops thinking (that ends by itself) and stands there in the pose of the parry.
                    n.BeginHeldH8S(ArtifactRules.MirrorSeconds);
                    n.Anim.Frozen = true;
                    _glassStill = true;
                }
                else if (n != null) n.CreatureStagger(ArtifactRules.MirrorSeconds);
                else if (beast != null) beast.Stagger(ArtifactRules.MirrorSeconds);
            }
            Acts(ArtifactRules.RimeMirror, 1f, true);
            Vector3 at = who.ChestPosition, ground;
            float wide = Mathf.Clamp(ArmWeapons.Wide(who), 0.4f, 2f);
            // Ice stands around its legs as long as it is held.
            if (ArmWeapons.Floor(who.transform.position, out ground)) Crystals(ground, WarFamily.Glass, 5, wide + 0.35f, 0.75f + wide * 0.6f, ArtifactRules.MirrorSeconds + 0.6f);
            BattleFx.Shards(WarFamily.Glass, at, Vector3.up, 2.4f, 1f, 0.09f, 0.6f, 8);
            if (Game.Fx != null) Game.Fx.GlassBurst(at, LookPower.Light("glass"), BattleFx.Calm ? 5 : 12);
            BattleFx.Glint(at, WarFamily.Glass, 2.6f, 6f, 0.18f);
            ArmSounds.Play(ArmSounds.Clip.ShieldUp, at, 0.9f, 1.25f, 70f);
        }

        private void StepGlass(PlayerController p)
        {
            CharacterBase who = _glassWho;
            if (who == null || who.IsDead || who.IsRagdolled) { Break(true); return; }
            if (Time.time >= _glassUntil) { Break(true); return; }
            // A finishing blow moves its victim itself; anything else that lets go of the pose is held again.
            if (_glassStill && p.Combat.Finishing) Loosen();
            if (_glassStill && who.Anim != null) who.Anim.Frozen = true;
            Tint(who, WarFamily.Glass, BattleFx.Calm ? 0.2f : 0.36f);
        }

        /// <summary>The light on the body that a blow of this crystal leaves, held as long as this is called every frame: steady, it never blinks.</summary>
        private static void Tint(CharacterBase who, WarFamily f, float light)
        {
            // A body lets this light fade by 6 a second; what it loses in this frame is added, so it stays even at any frame rate.
            light += Time.deltaTime * 6f;
            who.HitCrystal(f);
            Creature beast = who as Creature;
            if (beast != null) { if (beast.CRig != null) beast.CRig.HitFlash(light); }
            else if (who.Rig != null) who.Rig.HitFlash(light);
        }

        private void Loosen()
        {
            if (!_glassStill) return;
            _glassStill = false;
            CharacterBase who = _glassWho;
            // Still frozen by a Fusion: that one lets go of the pose itself.
            if (who != null && who.Anim != null && !who.IsRagdolled && !who.IsDead && !MarkFusionSystem.IsFrozen(who)) who.Anim.Frozen = false;
        }

        /// <summary>The glass opens: the one inside is free again.</summary>
        private void Break(bool heard)
        {
            if (ReferenceEquals(_glassWho, null)) return;
            Loosen();
            CharacterBase who = _glassWho;
            _glassWho = null;
            _glassUntil = -9f;
            if (!heard || who == null) return;
            Vector3 at = who.ChestPosition;
            BattleFx.Shards(WarFamily.Glass, at, Vector3.up, 4.2f, 1.1f, 0.12f, 0.8f, 12);
            if (Game.Fx != null) Game.Fx.GlassBurst(at, LookPower.Light("glass"), BattleFx.Calm ? 5 : 14);
            ArmSounds.Play(ArmSounds.Clip.Shatter, at, 0.7f, 1.15f, 60f);
        }

        // ================================================================== Veil Compass

        /// <summary>The tear stands where the Fusion happened. A new one takes the place of the old one.</summary>
        private void Tear(Vector3 at)
        {
            _tearAt = at;
            _tearUntil = Time.time + ArtifactRules.TearSeconds;
            _tearNext = 0f;
            Acts(ArtifactRules.VeilCompass, 1f, true);
            Vector3 ground;
            if (ArmWeapons.Floor(at, out ground))
            {
                BattleFx.Trace(WarFamily.Void, ground, Flat(at - Game.PlayerPosition), 2.8f);
                Crystals(ground, WarFamily.Void, 6, ArtifactRules.TearReach, 1.35f, ArtifactRules.TearSeconds + 0.7f);
            }
            BattleFx.Shards(WarFamily.Void, at + Vector3.up, Vector3.up, 4f, 0.9f, 0.13f, 0.9f, 8);
            ArmSounds.Play(ArmSounds.Clip.Punch, at + Vector3.up, 0.8f, 0.6f, 80f);
            ShowHidden(at);
        }

        private void StepTear(PlayerController p)
        {
            if (Time.time >= _tearNext)
            {
                _tearNext = Time.time + TearEvery;
                BattleFx.Inward(WarFamily.Void, _tearAt + Vector3.up * 1.2f, ArtifactRules.TearReach * 0.85f, BattleFx.Calm ? 5 : 12, 0.11f);
                ArmWeapons.Instance.FoesNear(p, _tearAt + Vector3.up, ArtifactRules.TearReach + 1f, _inside);
                for (int i = _inside.Count - 1; i >= 0; i--)
                    if (Creature.InSwarm(_inside[i]) || !InTear(_inside[i])) _inside.RemoveAt(i);
                if (_inside.Count > InsideMost) _inside.RemoveRange(InsideMost, _inside.Count - InsideMost);
            }
            // Whoever stands in it wears its light: those are the ones that take more.
            float light = BattleFx.Calm ? 0.12f : 0.22f;
            for (int i = 0; i < _inside.Count; i++)
                if (_inside[i] != null && !_inside[i].IsDead && !ReferenceEquals(_inside[i], _glassWho)) Tint(_inside[i], WarFamily.Void, light);
        }

        private bool InTear(CharacterBase who)
        {
            Vector3 d = who.transform.position - _tearAt;
            float reach = ArtifactRules.TearReach + ArmWeapons.Wide(who) * 0.5f;
            return Mathf.Abs(d.y) < 4f && d.x * d.x + d.z * d.z <= reach * reach;
        }

        // ================================================================== Brannoch's Knuckle

        private void FeedBond(PlayerController p)
        {
            if (Game.Bonds == null) return;
            Game.Bonds.KillFill(ArtifactRules.KnuckleBond);
            Acts(ArtifactRules.BrannochsKnuckle, 1f, true);
            BattleFx.Inward(WarFamily.Ember, p.ChestPosition, 1.9f, BattleFx.Calm ? 8 : 22, 0.10f);
            BattleFx.Motes(WarFamily.Ember, CharmAt(p), Vector3.up, 2.2f, 0.8f, 0.07f, 0.8f, 10);
            ArmSounds.Play(ArmSounds.Clip.Grow, p.ChestPosition, 0.6f, 1.25f, 40f);
        }
    }
}
