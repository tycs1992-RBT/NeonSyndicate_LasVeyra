using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>The attacks of a hunter of the sky: the sign, the blow, what it leaves open. Every one is aimed at where he will be.</summary>
    internal sealed partial class SkyHunter
    {
        private const int Coals = 6;
        private const float CoalReach = 3.1f, CoalSeconds = 4f, RushSpeed = 44f;
        private readonly Vector3[] _coal = new Vector3[Coals];
        private readonly bool[] _coalOut = new bool[Coals];
        private Vector3 _was;
        private float _rush;

        private float Harm { get { return SkyFightRules.Damage((int)Settings.Difficulty) * (Guardian ? 1.4f : 1f); } }

        private void Begin(SkyMove m, PlayerController p, float cruise)
        {
            Move = m;
            Go(SkyPhase.Sign);
            _hit = _blown = false;
            _step = 0;
            float sign = SkyFightRules.Sign(m, Late);
            Vector3 me = Chest, him = Middle(p), v = p.Velocity;
            float reach = Body.Radius + Girth(p);
            Body.SkyAct(CreatureAction.Roar, sign, 0.4f, 0.9f);
            CreatureAudio.Play(Body.Species, CreatureCry.Attack, me, Body.Size);
            CombatDirector.MarkCombat();
            switch (m)
            {
                case SkyMove.TalonPass:
                case SkyMove.GaleLane:
                {
                    // It keeps his pace while the lane lights up, then it flies down the lane, through him and past him.
                    _from = me + Vector3.ClampMagnitude(v, cruise) * sign;
                    float way = (SkyFightRules.Lead(him, v, sign) - _from).magnitude / RushSpeed;
                    Vector3 goal = SkyFightRules.Lead(him, v, sign + way);
                    Vector3 dir = (goal - _from).normalized;
                    _to = goal + dir * (Guardian ? 14f : 11f);
                    SkyFightFx.Lane(_from, _to, reach * 1.5f, Family, sign);
                    break;
                }
                case SkyMove.Stoop:
                {
                    // It climbs over him; a cone of light falls on the place where he will be.
                    Vector3 goal = SkyFightRules.Lead(him, v, sign + 0.55f);
                    _from = goal + Vector3.up * 25f + MathUtil.Flat(me - him).normalized * 5f;
                    Vector3 dir = (goal - _from).normalized;
                    _to = goal + dir * 11f;
                    SkyFightFx.Cone(_from, dir, 17f, (goal - _from).magnitude + 5f, Family, sign);
                    break;
                }
                case SkyMove.WingGale:
                    SkyFightFx.Cone(me + v * (sign * 0.5f), him - me, 46f, 24f, Family, sign);
                    break;
                case SkyMove.FireSweep:
                    _mark = SkyFightRules.Lead(him, v, sign) - (me + v * sign);
                    _from = me + v * sign;
                    SkyFightFx.Cone(_from, _mark, 42f, 30f, Family, sign);
                    break;
                case SkyMove.VoidSpit:
                    SkyFightFx.Sphere(Body.SkyMouth + v * (sign * 0.5f), 1.1f, Family, sign);
                    break;
                case SkyMove.TailWhip:
                    SkyFightFx.Sphere(me + v * sign, 7.5f, Family, sign);
                    _mark = me + v * sign;
                    break;
                case SkyMove.FeatherStorm:
                {
                    _from = me + v * sign;
                    _mark = SkyFightRules.Lead(him, v, sign + 0.6f);
                    Vector3 side = MathUtil.RightOf(MathUtil.Flat(_mark - _from).normalized);
                    for (int i = -2; i <= 2; i++) SkyFightFx.Lane(_from + side * i, _mark + side * (i * 4.2f) + (_mark - _from).normalized * 7f, 1.3f, Family, sign);
                    break;
                }
                case SkyMove.EmberMines:
                {
                    Vector3 ahead = MathUtil.Flat(v).magnitude > 6f ? MathUtil.Flat(v).normalized : MathUtil.Flat(me - him).normalized, side = MathUtil.RightOf(ahead);
                    for (int i = 0; i < Coals; i++)
                    {
                        float a = i * Mathf.PI * 2f / Coals + _seed;
                        _coal[i] = him + v * (sign + 0.4f) + ahead * (9f + 4f * (i % 3)) + side * (Mathf.Cos(a) * 7.5f) + Vector3.up * (Mathf.Sin(a) * 4.5f);
                        _coalOut[i] = false;
                        SkyFightFx.Sphere(_coal[i], CoalReach, Family, sign + CoalSeconds);
                    }
                    break;
                }
                case SkyMove.ClawFall:
                    _mark = SkyFightRules.Lead(him, v, sign);
                    _from = _mark + Vector3.up * 20f + MathUtil.Flat(me - him).normalized * 8f;
                    SkyFightFx.Sphere(_mark, 8f, Family, sign);
                    break;
                case SkyMove.NightDive:
                    _mark = SkyFightRules.Lead(him, v, sign);
                    _from = _mark + Vector3.up * 22f;
                    SkyFightFx.Sphere(_mark, 7f, Family, sign);
                    break;
                case SkyMove.DarkPull:
                {
                    Vector3 ahead = MathUtil.Flat(v).magnitude > 6f ? MathUtil.Flat(v).normalized : MathUtil.Flat(me - him).normalized;
                    _mark = him + v * (sign * 0.8f) + ahead * 13f;
                    SkyFightFx.Sphere(_mark, 5f, Family, sign + 1.7f);
                    break;
                }
            }
            SkyHunters.Warned(this);
        }

        private void Signs(PlayerController p, float cruise, float dt)
        {
            float sign = SkyFightRules.Sign(Move, Late), left = Mathf.Max(0.05f, sign - _t);
            Body.SkyGlow(0.5f + 1.1f * Mathf.Clamp01(_t / sign));
            switch (Move)
            {
                case SkyMove.TalonPass:
                case SkyMove.GaleLane:
                case SkyMove.Stoop:
                    Reach(_from, left, _to - _from, dt);
                    break;
                case SkyMove.ClawFall:
                case SkyMove.NightDive:
                    Reach(_from, left, _mark - _from, dt);
                    if (Move == SkyMove.NightDive) Body.SkyFade(Mathf.Clamp01(1f - _t * 2.4f));
                    break;
                case SkyMove.BeakChain:
                    Close(p, dt);
                    break;
                default:
                    Body.SkyMove(Vector3.ClampMagnitude(p.Velocity + (Station(p, 15f + Body.Size) - Chest) * 0.8f, cruise * 1.3f), MathUtil.YawOf(MathUtil.Flat(Middle(p) - Chest)), 50f, 260f, Low, dt);
                    break;
            }
            if (_t < sign) return;
            Go(SkyPhase.Strike);
            _was = Middle(p);
            CreatureAudio.Play(Body.Species, CreatureCry.Attack, Chest, Body.Size);
            switch (Move)
            {
                case SkyMove.TalonPass:
                case SkyMove.GaleLane:
                    _rush = (_to - Chest).magnitude / RushSpeed;
                    Body.SkyAct(CreatureAction.Dive, _rush + 0.2f, 0.05f, 0.9f);
                    break;
                case SkyMove.Stoop:
                case SkyMove.ClawFall:
                case SkyMove.NightDive:
                    if (Move != SkyMove.Stoop) _to = _mark + (_mark - Chest).normalized * 9f;
                    _rush = (_to - Chest).magnitude / (RushSpeed * 1.15f);
                    Body.SkyFade(1f);
                    Body.SkyAct(CreatureAction.Dive, _rush + 0.2f, 0.05f, 0.9f);
                    if (Move != SkyMove.Stoop) Closes(p, Move == SkyMove.ClawFall ? 8f : 7f);
                    break;
                case SkyMove.WingGale: Gale(p); break;
                case SkyMove.FireSweep: Fire(p); break;
                case SkyMove.TailWhip:
                    Body.SkyAct(CreatureAction.TailSwipe, 0.5f, 0.1f, 0.5f);
                    if ((Middle(p) - Chest).magnitude < 6.5f + Girth(p)) Blow(p, 1f, Chest, DamageFlags.None);
                    break;
                case SkyMove.VoidSpit:
                case SkyMove.FeatherStorm: Body.SkyAct(CreatureAction.Spit, 0.6f, 0.05f, 0.7f); break;
                case SkyMove.EmberMines: Body.SkyAct(CreatureAction.Roar, 0.8f, 0.1f, 0.5f); break;
                case SkyMove.DarkPull: Body.SkyAct(CreatureAction.Breath, 1.7f, 0.05f, 0.95f); break;
            }
        }

        /// <summary>It has to be at a place in this many seconds, looking along a way.</summary>
        private void Reach(Vector3 at, float left, Vector3 look, float dt)
        {
            Vector3 want = Vector3.ClampMagnitude((at - Chest) / Mathf.Max(0.12f, left * 0.8f), 60f);
            Vector3 flat = MathUtil.Flat(look);
            Body.SkyMove(want, flat.sqrMagnitude > 0.5f ? MathUtil.YawOf(flat) : Body.SkyYaw, 160f, 320f, Low, dt);
        }

        /// <summary>Right before him, beak to face.</summary>
        private void Close(PlayerController p, float dt)
        {
            Vector3 mid = Middle(p), ahead = MathUtil.Flat(Chest - mid);
            ahead = ahead.sqrMagnitude < 0.5f ? MathUtil.DirFromYaw(p.MountYaw) : ahead.normalized;
            Vector3 at = mid + ahead * (Body.Radius + Girth(p) + 1.4f) + Vector3.up * 0.5f;
            Body.SkyMove(Vector3.ClampMagnitude(p.Velocity + (at - Chest) * 4f, 46f), MathUtil.YawOf(-ahead), 120f, 360f, p.MountAir ? Low : Body.Size * 0.2f, dt);
        }

        private void Strikes(PlayerController p, float cruise, float dt)
        {
            bool over;
            Vector3 mid = Middle(p);
            Body.SkyGlow(1.4f);
            switch (Move)
            {
                case SkyMove.TalonPass:
                case SkyMove.GaleLane:
                case SkyMove.Stoop:
                case SkyMove.ClawFall:
                case SkyMove.NightDive:
                {
                    float speed = Move == SkyMove.TalonPass || Move == SkyMove.GaleLane ? RushSpeed : RushSpeed * 1.15f;
                    Vector3 way = _to - Chest;
                    Body.SkyMove(way.normalized * speed, MathUtil.Flat(way).sqrMagnitude > 1f ? MathUtil.YawOf(MathUtil.Flat(way)) : Body.SkyYaw, 900f, 500f, Low, dt);
                    if (!_hit && !_blown && (mid - Chest).magnitude < Body.Radius * 0.75f + Girth(p) + 0.6f) Blow(p, Move == SkyMove.TalonPass ? 1f : 1.2f, Chest, DamageFlags.None);
                    over = _t >= _rush || way.magnitude < 2.5f;
                    break;
                }
                case SkyMove.BeakChain:
                {
                    Close(p, dt);
                    if (_step < 3 && _t >= _step * 0.6f)
                    {
                        Body.SkyAct(CreatureAction.Bite, 0.5f, 0.35f, 0.55f);
                        BattleFx.Impact(Body.SkyMouth, (mid - Chest).normalized, Family, 0.35f);
                        _step++;
                        _blown = false;
                    }
                    if (!_blown && _step > 0 && _t >= (_step - 1) * 0.6f + 0.24f)
                    {
                        _blown = true;
                        if ((mid - Chest).magnitude < Body.Radius + Girth(p) + 3f) Blow(p, 0.6f, Body.SkyMouth, DamageFlags.Parryable);
                    }
                    over = _t > 1.75f;
                    break;
                }
                case SkyMove.VoidSpit:
                {
                    Keep(p, cruise, dt);
                    if (_step < 3 && _t >= _step * 0.24f)
                    {
                        _step++;
                        Vector3 from = Body.SkyMouth;
                        float speed = Mathf.Max(24f, p.Velocity.magnitude + 15f), secs = (mid - from).magnitude / speed;
                        Spit(from, (SkyFightRules.Lead(mid, p.Velocity, secs) - from).normalized * speed, 0.7f, 0.55f);
                    }
                    over = _t > 0.85f;
                    break;
                }
                case SkyMove.FeatherStorm:
                {
                    Keep(p, cruise, dt);
                    if (_step == 0)
                    {
                        _step = 1;
                        Vector3 side = MathUtil.RightOf(MathUtil.Flat(_mark - _from).normalized);
                        float speed = Mathf.Max(30f, (_mark - Chest).magnitude / 0.55f);
                        for (int i = -2; i <= 2; i++) Spit(Chest + side * i, (_mark + side * (i * 4.2f) - Chest - side * i).normalized * speed, 0.7f, 0.5f);
                    }
                    over = _t > 0.8f;
                    break;
                }
                case SkyMove.EmberMines:
                {
                    Keep(p, cruise, dt);
                    for (int i = 0; i < Coals; i++)
                    {
                        if (_coalOut[i] || SkyFightRules.FromLane(_was, mid, _coal[i]) > CoalReach + Girth(p) * 0.6f) continue;
                        _coalOut[i] = true;
                        LookPower.Burst(_coal[i] - Vector3.up, _coal[i], PetHeartRules.MarkOf(Family), 1.1f);
                        Blow(p, 0.6f, _coal[i], DamageFlags.None);
                    }
                    over = _t > CoalSeconds;
                    break;
                }
                case SkyMove.DarkPull:
                {
                    Keep(p, cruise, dt);
                    Vector3 to = _mark - mid;
                    if (_t < 1.6f && to.magnitude < 30f && !p.MountRolls) p.AddExternalVelocity(to.normalized * (30f * dt));
                    if (_t >= 1.6f && !_blown)
                    {
                        _blown = true;
                        LookPower.Burst(_mark - Vector3.up, _mark, PetHeartRules.MarkOf(Family), 1.9f);
                        BattleFx.Impact(_mark, Vector3.up, Family, 2f);
                        if (to.magnitude < 5f + Girth(p)) Blow(p, 1.2f, _mark, DamageFlags.None);
                    }
                    over = _t > 1.7f;
                    break;
                }
                default:
                    Keep(p, cruise, dt);
                    over = _t > 0.45f;
                    break;
            }
            _was = mid;
            if (!over) return;
            Body.SkyGlow(0f);
            _wait = SkyFightRules.Open(Move, !_hit);
            Go(SkyPhase.Open);
        }

        private void Keep(PlayerController p, float cruise, float dt)
        {
            Steer(Station(p, 15f + Body.Size), p.Velocity, SkyFightRules.Pace(cruise, false) * 1.2f, dt, p);
        }

        private void Spit(Vector3 from, Vector3 velocity, float share, float radius)
        {
            Color c = BattleFx.Tint(Family);
            float dmg = CreatureBrainLogic.CapHit(Harm * share, Game.Player.Health.MaxHealth, (int)Settings.Difficulty, CombatDirector.PlayerDamageTaken);
            CreatureShot.Fire(from, velocity, 0f, dmg, radius, DamageType.Power, Element.None, c, Body.gameObject, DamageFlags.None, 1.4f);
        }

        /// <summary>The claws or the night close round a place: whoever is still in it is struck.</summary>
        private void Closes(PlayerController p, float radius)
        {
            LookPower.Burst(_mark - Vector3.up, _mark, PetHeartRules.MarkOf(Family), 1.8f);
            BattleFx.Impact(_mark, Vector3.up, Family, 2.2f);
            if ((Middle(p) - _mark).magnitude < radius) Blow(p, 1.2f, _mark, DamageFlags.None);
            _blown = true;
        }

        private void Gale(PlayerController p)
        {
            Vector3 to = Middle(p) - Chest;
            Body.SkyAct(CreatureAction.Roar, 0.6f, 0.05f, 0.7f);
            for (int i = 0; i < 3; i++) BattleFx.Cable(Family, Chest + MathUtil.RightOf(to.normalized) * ((i - 1) * 3f), Chest + to.normalized * 22f + MathUtil.RightOf(to.normalized) * ((i - 1) * 6f), 0.3f);
            // Who races is through it.
            float race = p.Mounted ? PetRideRules.Fly(p.MountKind, p.MountStage, true) : 40f;
            if (to.magnitude > 24f || p.Velocity.magnitude > race * 0.7f) return;
            if (Blow(p, 0.5f, Chest, DamageFlags.None)) p.AddExternalVelocity(to.normalized * 17f);
        }

        private void Fire(PlayerController p)
        {
            Vector3 dir = _mark.normalized;
            Body.SkyAct(CreatureAction.Breath, 0.8f, 0.05f, 0.8f);
            for (int i = 1; i <= 5; i++)
            {
                Vector3 at = Chest + dir * (5.5f * i);
                LookPower.Burst(at - Vector3.up, at, PetHeartRules.MarkOf(Family), 0.55f + 0.22f * i);
            }
            BattleFx.Cable(Family, Body.SkyMouth, Chest + dir * 30f, 0.5f);
            BattleSounds.Play(BattleSounds.Clip.Beam, Family, Body.SkyMouth, 1f, 0.7f);
            if (SkyFightRules.InCone(Middle(p) - Chest, dir, 42f, 30f, Girth(p) * 0.5f)) Blow(p, 1.1f, Body.SkyMouth, DamageFlags.None);
        }

        /// <summary>One blow on him. The air roll and a blink of safety let it pass.</summary>
        private bool Blow(PlayerController p, float share, Vector3 from, DamageFlags flags)
        {
            _hit = true;
            if (p.MountRolls)
            {
                _hit = false;
                _blown = true;
                return false;
            }
            bool took = Body.SkyDeal(p, Harm * share, flags == DamageFlags.Parryable ? DamageType.Melee : DamageType.Power, flags, 0f, from);
            if (took)
            {
                Landed++;
                _quietAt = Time.time;
                BattleFx.Impact(p.ChestPosition, (p.ChestPosition - from).normalized, Family, 1.3f);
                if (Game.Cam != null) Game.Cam.Shake(0.28f);
                Pad.Rumble(0.6f, 0.4f, 0.2f);
            }
            return took;
        }
    }
}
