using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// The attackers of a Shatter Night. Every one is a creature the game already has, spawned and removed by the creature
    /// director; this part only gives it a goal: Breakers the gate, Leeches the ward, Fliers a turret, Burrowers the
    /// player in the yard, and Spitters a place outside from which they lob crystal over the walls at marked rings.
    /// </summary>
    public sealed partial class HearthSystem
    {
        /// <summary>One attacker and what it is up to.</summary>
        private sealed class Foe
        {
            public CharacterBase Body;
            public Creature Beast;
            public NpcController Person;
            public NightRole Role;
            public string Tag;
            public float Cost, Steer, Spit, Stuck;
            public Vector3 Last;
            public Blip Mark;

            /// <summary>Dead, removed or crumbled.</summary>
            public bool Gone { get { return Body == null || Body.IsDead || Body.Health == null || !Body.Health.IsAlive; } }
        }

        /// <summary>One lobbed crystal in the air.</summary>
        private sealed class Lob
        {
            public Transform Stone;
            public Vector3 From, To;
            public float Time;
            public HearthPost Post;
            public GameObject Source;
            public GroundRing Ring;
        }

        private const string FoeTag = "hearth_night";
        private readonly List<Foe> _foes = new List<Foe>();
        private readonly List<Lob> _lobs = new List<Lob>();
        private readonly Stack<Transform> _stones = new Stack<Transform>();
        private Foe _bossFoe;
        private int _fresh, _tagSerial;

        // ================================================================== who is out there

        private float AliveBodies()
        {
            float n = 0f;
            for (int i = 0; i < _foes.Count; i++) if (!_foes[i].Gone) n += _foes[i].Cost;
            return n;
        }

        private int AliveOf(NightRole role)
        {
            int n = 0;
            for (int i = 0; i < _foes.Count; i++) if (_foes[i].Role == role && !_foes[i].Gone) n++;
            return role == NightRole.Leech ? (n + ShatterNightRules.SwarmSize - 1) / ShatterNightRules.SwarmSize : n;
        }

        private Foe FoeOf(CharacterBase who)
        {
            for (int i = 0; who != null && i < _foes.Count; i++) if (_foes[i].Body == who) return _foes[i];
            return null;
        }

        // ================================================================== bringing them in

        private Foe SpawnFoe(NightRole role, bool boss)
        {
            if (Game.Creatures == null) return null;
            string species = boss ? _boss.Species : ShatterNightRules.SpeciesOf(role);
            // Every Spitter hunts alone (a shared tag would make a pack that circles its target).
            string tag = role == NightRole.Spitter ? FoeTag + "_" + (++_tagSerial) : FoeTag;
            bool drops = boss || _spawned % 4 == 0;
            CreatureSpawnOptions o = new CreatureSpawnOptions
            {
                Tag = tag,
                Hostile = true,
                Persistent = true,
                Elite = boss,
                HealthScale = boss ? _boss.HealthScale : ShatterNightRules.HealthScale(role, _tier),
                DamageScale = ShatterNightRules.DamageScale(_tier),
                DisplayName = boss ? _boss.Name : null,
                NoRewards = !drops
            };
            Vector3 at = Entry(role);
            Color light = role == NightRole.Burrower ? LookPower.Light("ember") : Violet;
            if (Game.Fx != null)
            {
                Game.Fx.Flash(at + Vector3.up, light, Calm ? 1.5f : 4f, 16f, 0.4f);
                if (role == NightRole.Burrower) Game.Fx.GroundDust(at, 3f, 14);
                else Game.Fx.ShadowBurst(at + Vector3.up, Violet, 10, boss ? 2.4f : 1.2f);
            }
            _spawned++;
            Foe first = null;
            if (role == NightRole.Leech)
            {
                List<CharacterBase> swarm = Game.Creatures.SpawnGroup(species, at, ShatterNightRules.SwarmSize, o);
                for (int i = 0; i < swarm.Count; i++) first = Enlist(swarm[i], role, tag, first == null);
            }
            else first = Enlist(Game.Creatures.Spawn(species, at, role == NightRole.Burrower ? 180f : 0f, o), role, tag, true);
            if (first == null) Log.Warn(LogPrefix + "No body for " + species + " tonight.");
            return first;
        }

        private Foe Enlist(CharacterBase body, NightRole role, string tag, bool mark)
        {
            if (body == null) return null;
            CreatureSpecies sp = CreatureDirector.SpeciesOf(body);
            Foe f = new Foe
            {
                Body = body,
                Beast = body as Creature,
                Person = body as NpcController,
                Role = role,
                Tag = tag,
                Cost = CreatureEcology.BodyCost(sp),
                Spit = 2.5f + 2f * Random.value,
                Last = body.transform.position
            };
            if (mark) f.Mark = Blip.Add(BlipKind.Enemy, body.transform, Vector3.zero, Violet, ShatterNightRules.LetterOf(role), "", false);
            _foes.Add(f);
            return f;
        }

        /// <summary>Where a role enters: from the rift, high beside it, at the flanks outside, or from under the yard.</summary>
        private Vector3 Entry(NightRole role)
        {
            float side = Random.value < 0.5f ? -1f : 1f;
            switch (role)
            {
                case NightRole.Burrower: return Ground(Random.Range(-5f, 5f), Random.Range(-8f, -3f));
                case NightRole.Spitter: return Ground(side * Random.Range(9f, 14f), _riftZ + Random.Range(0f, 5f));
                case NightRole.Flier: return At(side * Random.Range(3f, 9f), 9f, _riftZ - 2f);
                default: return Ground(Random.Range(-3.5f, 3.5f), _riftZ + 2.5f);
            }
        }

        // ================================================================== steering

        private void TickFoes(float dt)
        {
            for (int i = _foes.Count - 1; i >= 0; i--)
            {
                Foe f = _foes[i];
                if (f.Gone)
                {
                    if (f.Mark != null) Blip.Remove(f.Mark);
                    _foes.RemoveAt(i);
                    _fallen++;
                    _fresh++;
                    continue;
                }
                HoldAtGate(f);
                f.Steer -= dt;
                if (f.Steer <= 0f)
                {
                    f.Steer = 2f + 0.8f * Random.value;
                    Steer(f);
                }
                Unstick(f, dt);
                if (f.Role == NightRole.Spitter) TickSpitter(f, dt);
            }
        }

        private void Steer(Foe f)
        {
            CharacterBase goal = GoalOf(f);
            if (goal == null) return;
            PlayerController p = Game.Player;
            if (f.Person != null)
            {
                // A golem that fights the player at arm's length keeps fighting him.
                if (f.Person.Target == p && p != null && !p.IsDead && MathUtil.FlatDistance(f.Body.transform.position, p.transform.position) < 5f) return;
                if (f.Person.Target != goal) f.Person.Attack(goal);
                return;
            }
            Creature c = f.Beast;
            if (c == null || !c.Ready || c.Mode == CreatureMode.Flee) return;
            if (f.Role == NightRole.Spitter) c.RoleKeepRange(24f);
            if (f.Role != NightRole.Leech && f.Role != NightRole.Spitter && c.Target == p && p != null && !p.IsDead && MathUtil.FlatDistance(c.transform.position, p.transform.position) < 9f) return;
            if (c.Mode == CreatureMode.Hunt && c.Target == goal) return;
            if (c.Mode == CreatureMode.Return) c.RoleResume(goal);
            else c.JoinHunt(goal);
        }

        /// <summary>What an attacker goes for now: its role's goal while that stands, else the ward, else the player.</summary>
        private CharacterBase GoalOf(Foe f)
        {
            CharacterBase player = Game.Player != null && !Game.Player.IsDead ? Game.Player : null;
            CharacterBase core = _corePost;
            switch (f.Role)
            {
                case NightRole.Breaker:
                case NightRole.Spitter:
                    return _gatePost != null && _gatePost.Standing ? _gatePost : core;
                case NightRole.Flier:
                    for (int i = 0; i < _turretPosts.Length; i++) if (_turretPosts[i] != null && _turretPosts[i].Standing) return _turretPosts[i];
                    return player ?? core;
                case NightRole.Burrower:
                    return player != null && Distance < 24f ? player : core;
                default:
                    return core;
            }
        }

        /// <summary>The barricade has no wall of its own (the player walks through it): it holds the big ones here.</summary>
        private void HoldAtGate(Foe f)
        {
            if (f.Role != NightRole.Breaker || _fight == null || !_fight.GateUp) return;
            Vector3 p = f.Body.transform.position, l = p - _ground;
            if (l.z < -15.9f || l.z > -11.5f || Mathf.Abs(l.x) > 4.6f) return;
            p.z = _ground.z - 15.9f;
            f.Body.transform.position = p;
        }

        /// <summary>An attacker that walks against a wall for a while steps through a crystal to just inside the gate.</summary>
        private void Unstick(Foe f, float dt)
        {
            if (f.Role != NightRole.Breaker && f.Role != NightRole.Leech) return;
            Vector3 p = f.Body.transform.position;
            f.Stuck += dt;
            if ((p - f.Last).sqrMagnitude > 1.2f)
            {
                f.Last = p;
                f.Stuck = 0f;
                return;
            }
            CharacterBase goal = f.Person != null ? f.Person.Target : f.Beast != null ? f.Beast.Target : null;
            float reach = goal != null ? MathUtil.FlatDistance(p, goal.transform.position) - goal.BodyRadius : 0f;
            if (f.Stuck < 7f || reach < 5f) return;
            f.Stuck = 0f;
            bool gate = _fight != null && _fight.GateUp;
            Vector3 to = Ground(Random.Range(-1.6f, 1.6f), gate && f.Role == NightRole.Breaker ? -17.5f : -10f);
            if (Game.Fx != null)
            {
                Game.Fx.ShadowBurst(p + Vector3.up, Violet, 10, 1.2f);
                Game.Fx.ShadowBurst(to + Vector3.up, Violet, 10, 1.2f);
            }
            if (f.Person != null) f.Person.CreatureTeleport(to, 0f);
            else if (f.Beast != null) f.Beast.RolePlace(to, 0f);
            f.Last = to;
        }

        // ================================================================== the lobbed crystals

        private void TickSpitter(Foe f, float dt)
        {
            Creature c = f.Beast;
            if (c == null || !c.Ready || c.IsStaggered) return;
            f.Spit -= dt;
            if (f.Spit > 0f) return;
            f.Spit = ShatterNightRules.SpitEvery * Random.Range(0.85f, 1.2f);
            PlayerController p = Game.Player;
            HearthPost post = null;
            Vector3 to;
            if (p != null && !p.IsDead && Distance < 30f && Random.value < 0.5f)
            {
                to = p.transform.position + p.Velocity * (0.45f * ShatterNightRules.SpitFlight);
                to.y = p.transform.position.y;
            }
            else
            {
                if (_gatePost != null && _gatePost.Standing && Random.value < 0.6f) post = _gatePost;
                else if (_turretPosts[0] != null && _turretPosts[0].Standing && Random.value < 0.4f) post = _turretPosts[0];
                else post = _corePost;
                if (post == null) return;
                to = post.transform.position;
            }
            Vector3 from = c.HeadPosition + Vector3.up * 0.3f;
            Transform stone = _stones.Count > 0 ? _stones.Pop() : null;
            if (stone == null)
            {
                stone = new GameObject("Home lobbed crystal").transform;
                stone.SetParent(transform, false);
                HearthLook.Crystal(stone, "glass", 1, new Vector3(0f, -0.4f, 0f), Quaternion.identity, 0.85f, false);
                HearthLook.Crystal(stone, "glass", 0, new Vector3(0f, 0.4f, 0f), Quaternion.Euler(180f, 40f, 0f), 0.6f, false);
            }
            stone.gameObject.SetActive(true);
            stone.position = from;
            c.RoleCry();
            HearthSounds.Play(HearthSounds.Clip.SpitThrow, from, 0.8f, Random.Range(0.92f, 1.08f), 110f);
            _lobs.Add(new Lob
            {
                Stone = stone,
                From = from,
                To = to,
                Post = post,
                Source = c.gameObject,
                Ring = GroundRing.ShowHit(to, ShatterNightRules.SpitRadius, ShatterNightRules.SpitFlight, LookPower.Light("glass"), new Color(1f, 0.55f, 0.15f))
            });
        }

        private void TickSpits(float dt)
        {
            for (int i = _lobs.Count - 1; i >= 0; i--)
            {
                Lob l = _lobs[i];
                l.Time += dt;
                float k = Mathf.Clamp01(l.Time / ShatterNightRules.SpitFlight);
                if (l.Stone != null)
                {
                    l.Stone.position = Vector3.Lerp(l.From, l.To, k) + Vector3.up * (32f * k * (1f - k));
                    l.Stone.Rotate(310f * dt, 190f * dt, 0f, Space.Self);
                }
                if (k < 1f) continue;
                _lobs.RemoveAt(i);
                Land(l);
            }
        }

        private void Land(Lob l)
        {
            if (l.Ring != null) l.Ring.Burst();
            Store(l.Stone);
            Color glass = LookPower.Light("glass");
            if (Game.Fx != null)
            {
                Game.Fx.CrystalBurst(l.To + Vector3.up * 0.4f, glass, Calm ? 10 : 20, 1.7f);
                Game.Fx.Flash(l.To + Vector3.up, glass, Calm ? 1.5f : 3.5f, 12f, 0.25f);
            }
            HearthSounds.Play(HearthSounds.Clip.SpitLand, l.To, 0.9f, Random.Range(0.9f, 1.08f), 90f);
            if (l.Post != null) Strike(l.Post, l.Post.Kind == HearthPostKind.Core ? ShatterNightRules.SpitWard : ShatterNightRules.SpitPost, NightRole.Spitter);
            PlayerController p = Game.Player;
            if (p == null || p.IsDead || p.Health == null) return;
            Vector3 d = p.transform.position - l.To;
            if (Mathf.Abs(d.y) > 2f || d.x * d.x + d.z * d.z > ShatterNightRules.SpitRadius * ShatterNightRules.SpitRadius) return;
            DamageInfo info = DamageInfo.Make(ShatterNightRules.SpitPlayer, p.ChestPosition, d.sqrMagnitude > 0.01f ? d : Vector3.forward, l.Source, DamageType.Power);
            info.Force = 3f;
            p.Health.TakeDamage(info);
        }

        private void Store(Transform stone)
        {
            if (stone == null) return;
            stone.gameObject.SetActive(false);
            _stones.Push(stone);
        }

        private void ClearSpits()
        {
            for (int i = 0; i < _lobs.Count; i++)
            {
                if (_lobs[i].Ring != null) _lobs[i].Ring.Release();
                Store(_lobs[i].Stone);
            }
            _lobs.Clear();
        }

        private void ClearFoes()
        {
            for (int i = 0; i < _foes.Count; i++)
            {
                if (_foes[i].Mark != null) Blip.Remove(_foes[i].Mark);
                if (Game.Creatures != null && _foes[i].Body != null) Game.Creatures.DespawnTag(_foes[i].Tag);
            }
            _foes.Clear();
            _fresh = 0;
        }
    }
}
