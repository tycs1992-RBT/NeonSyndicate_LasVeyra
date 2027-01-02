using System;
using UnityEngine;

namespace NeonSyndicate
{
    // The pet of an Echo: a made pet body of the second stage that the mind leads step by step (its own brain sleeps, as the
    // rival's beast does while he leads it). It follows its Echo, strikes what the Echo strikes every three to four seconds,
    // stands over it when it is down, and cannot be killed.
    internal sealed partial class EchoMind
    {
        /// <summary>Not the battle's own tag: nobody counts the pet of an Echo as an enemy that is left.</summary>
        internal const string PetTag = "heartfall_echo";

        private CompanionBodyFactory.Job _job;
        private Creature _pet;
        private Func<DamageInfo, bool> _petLethal;
        private Aim _petAim;
        private bool _petGoes, _petDown, _petWarned;
        private float _petStrikeAt, _petHitAt = -1f, _petGoUntil;

        private void CallPet()
        {
            try
            {
                string kind = EchoRules.Pet(_which);
                _job = CompanionBodyFactory.RequestStage(kind, 4100 + _which * 17, 2, "", CompanionLooks.DetailFor(kind, Settings.Graphics));
            }
            catch (Exception e) { Log.Exception("An Echo's pet is asked for", e); }
        }

        internal bool PetAt(out Vector3 at)
        {
            at = _pet != null ? _pet.transform.position : (_n != null ? _n.transform.position : Vector3.zero);
            return _pet != null;
        }

        internal bool OwnsPet(GameObject source) { return _pet != null && source == _pet.gameObject; }

        private void TickPet(float now, bool down)
        {
            _petDown = down;
            if (_pet == null)
            {
                if (_job == null || !_job.Finished || _n == null) return;
                if (!_job.Failed && _job.Body != null) BringPet(now);
                else if (!_petWarned)
                {
                    _petWarned = true;
                    Log.Warn("Heartfall: the pet of " + EchoRules.Name(_which) + " has no body: " + _job.Error);
                }
                _job = null;
                return;
            }
            if (!_pet.Led) _pet.LedTake(this);
            if (_petHitAt < 0f || now < _petHitAt) return;
            // The claw lands.
            _petHitAt = -1f;
            _petGoes = false;
            if (!Alive(ref _petAim)) return;
            Vector3 p = At(ref _petAim), from = _pet.ChestPosition;
            if ((p - from).sqrMagnitude > 20f) return;
            // Over its fallen Echo it strikes a half stronger.
            Hurt(BodyOf(ref _petAim), p, EchoRules.PetDamage * (down ? 1.5f : 1f), from, _pet.gameObject, false);
            BattleFx.Impact(p, (from - p).normalized, _fam, 0.8f);
        }

        private void BringPet(float now)
        {
            try
            {
                string kind = EchoRules.Pet(_which);
                Transform t = _n.transform;
                Vector3 at = PedManager.Ground(t.position - t.forward * 2.2f + t.right * 1.7f * _side + Vector3.up * 0.5f);
                if (Mathf.Abs(at.y - t.position.y) > 2.5f) at = t.position - t.forward * 1.5f;
                Creature c = Creature.Spawn(CreatureSpeciesDb.Get(kind), at, t.eulerAngles.y, new CreatureSpawnOptions
                {
                    Tag = PetTag, Hostile = false, Persistent = true, NoRewards = true, DisplayName = EchoRules.Name(_which) + "'s echo", Seed = 4100 + _which * 17
                }, _job.Body, null);
                if (c == null) return;
                _pet = c;
                c.FreeHand = true;
                if (c.Health != null)
                {
                    _petLethal = PetLethal;
                    c.Health.OnLethal = _petLethal;
                }
                c.SkyGlow(1.6f);
                if (_run.Home != null) c.transform.SetParent(_run.Home, true);
                c.LedTake(this);
                _petStrikeAt = now + EchoRules.PetGap(_rand);
                BattleFx.Impact(c.ChestPosition, Vector3.up, _fam, 1.3f);
            }
            catch (Exception e) { Log.Exception("An Echo's pet steps out", e); }
        }

        private static bool PetLethal(DamageInfo info) { return true; }

        /// <summary>One frame of the pet (IBeastLead): where it goes, and when it strikes.</summary>
        public void StepBeast(float dt)
        {
            if (_pet == null || _n == null) return;
            float now = Time.time;
            Transform t = _n.transform;
            Vector3 me = t.position, at = _pet.transform.position, to, face = me + t.forward * 4f;
            if (_petGoes && (now > _petGoUntil || !Alive(ref _petAim)))
            {
                // It did not get there: the blow goes as a bolt from its jaw.
                _petGoes = false;
                if (_petHitAt < 0f && Alive(ref _petAim)) Spit(now);
            }
            if (_linkOn)
            {
                to = _linkPetAt;
                face = me;
            }
            else if (_petDown)
            {
                // Across its fallen Echo, between it and whoever comes.
                to = me + t.right * 0.7f;
                if (_petGoes) face = At(ref _petAim);
            }
            else if (_petGoes)
            {
                Vector3 p = At(ref _petAim), d = MathUtil.Flat(at - p);
                to = p + (d.sqrMagnitude > 0.01f ? d.normalized : t.forward) * 2f;
                face = p;
                if (_petHitAt < 0f && Mathf.Abs(p.y - at.y) < 3f && MathUtil.FlatDistance(at, p) < 2.9f) Claw(now);
            }
            else
            {
                to = me - t.forward * 2.2f + t.right * 1.7f * _side;
                if (_hasAim && Alive(ref _aim)) face = At(ref _aim);
            }
            to.y = at.y;
            float far = MathUtil.FlatDistance(at, to);
            _pet.LedGo(to, far > 7f ? 10f : far > 0.6f ? 5.5f : 0f, face, dt);
            if (now >= _petStrikeAt && _petHitAt < 0f && !_petGoes && !_linkOn) PetStrike(now, me, at);
        }

        /// <summary>It picks what its Echo strikes (over a fallen Echo: whoever is nearest to it) and goes for it, or spits when it hangs high or far.</summary>
        private void PetStrike(float now, Vector3 me, Vector3 at)
        {
            Aim aim = new Aim { Swarm = -1 };
            bool any = false;
            if (_petDown)
            {
                HordeSwarm swarm = _run.Swarm;
                int k = swarm != null ? swarm.Nearest(me + Vector3.up * 0.5f, 5f) : -1;
                if (k >= 0) { aim.Swarm = k; any = true; }
                else
                {
                    for (int i = 0; i < _foeCount && !any; i++)
                    {
                        CharacterBase c = _foes[i];
                        if (c == null || c.IsDead || MathUtil.FlatDistance(c.transform.position, me) > 6f) continue;
                        aim.Body = c;
                        any = true;
                    }
                }
            }
            else if (_hasAim && Alive(ref _aim))
            {
                aim = _aim;
                any = true;
            }
            if (!any)
            {
                _petStrikeAt = now + 0.5f;
                return;
            }
            _petAim = aim;
            Vector3 p = At(ref aim);
            float flat = MathUtil.FlatDistance(at, p);
            if (p.y - at.y > 2.6f || flat > 16f || (_petDown && flat > 3.2f))
            {
                Spit(now);
                return;
            }
            if (_petDown)
            {
                Claw(now);
                return;
            }
            _petGoes = true;
            _petGoUntil = now + 2.5f;
        }

        private void Claw(float now)
        {
            _pet.SkyAct(CreatureAction.Claw, 0.45f, 0.15f, 0.4f);
            _petHitAt = now + 0.18f;
            _petStrikeAt = now + EchoRules.PetGap(_rand);
        }

        private void Spit(float now)
        {
            _pet.SkyAct(CreatureAction.Spit, 0.5f, 0.1f, 0.4f);
            Vector3 from = _pet.ChestPosition, p = At(ref _petAim);
            Fire(from + (p - from).normalized * 0.8f, _petAim, EchoRules.PetDamage * (_petDown ? 1.5f : 1f), _pet.gameObject);
            _petStrikeAt = now + EchoRules.PetGap(_rand);
        }

        private void EndPet()
        {
            if (_job != null) _job.Cancelled = true;
            _job = null;
            if (_pet == null) return;
            try
            {
                BattleFx.Impact(_pet.ChestPosition, Vector3.up, _fam, 1.5f);
                _pet.LedLeave();
                if (_pet.Health != null) _pet.Health.OnLethal = null;
            }
            catch (Exception e) { Log.Exception("An Echo's pet leaves", e); }
            UnityEngine.Object.Destroy(_pet.gameObject);
            _pet = null;
        }
    }
}
