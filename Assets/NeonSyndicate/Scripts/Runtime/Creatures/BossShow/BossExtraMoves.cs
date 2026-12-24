using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// Runs one extra boss attack at a time: puts its marks on the ground (orange circles: leave them, red lanes: leave them,
    /// guard or parry them), strikes with crystals of the boss's family when they are full, and hurts only the player. It
    /// keeps its own list, so the fights that exist already are not touched. Clear() takes everything away at once.
    /// </summary>
    public sealed class BossExtraMoves
    {
        /// <summary>Metres above or below a mark within which it still hits.</summary>
        private const float Tall = 2.6f;

        private sealed class Live
        {
            public BossStrike Strike;
            public GroundRing Ring;
            public GroundLaneH8S Lane;
            public bool Shown, Done;
        }

        private readonly List<Live> _live = new List<Live>();
        private readonly List<Live> _spare = new List<Live>();
        private readonly List<BossStrike> _plan = new List<BossStrike>();
        private float _age;
        private float _damage;
        private float _hitAt = -9f;
        private float _soundAt = -9f;
        private WarFamily _family;
        private GameObject _source;
        private BossShards _shards;

        /// <summary>True while marks are on the ground or about to appear.</summary>
        public bool Busy { get { return _live.Count > 0; } }
        /// <summary>Seconds from the first mark to the last strike.</summary>
        public float Lasts { get; private set; }
        /// <summary>Strikes that are still to come (debug line).</summary>
        public int Left { get { return _live.Count; } }

        /// <summary>
        /// Lays an attack out. boss and player are ground points, body the boss's radius, damage one full strike before the
        /// caps of the difficulty. False when no place on the ground was found for it.
        /// </summary>
        public bool Begin(BossMove move, Vector3 boss, Vector3 player, float body, float damage, WarFamily family, GameObject source, BossShards shards)
        {
            Clear();
            BossPatterns.Build(move, boss, player, body, Random.Range(1, 99999), CombatDirector.EnemyWindupScale, _plan);
            _age = 0f;
            _damage = damage;
            _family = family;
            _source = source;
            _shards = shards;
            Lasts = 0f;
            for (int i = 0; i < _plan.Count; i++)
            {
                BossStrike s = _plan[i];
                Vector3 probe = s.At;
                probe.y = player.y;
                float g;
                if (!CreatureDirector.GroundAt(probe, 3f, out g) || Mathf.Abs(g - player.y) > 4f)
                {
                    // A lane may begin over a gap near the boss: it then starts at the player's own height.
                    if (!s.Lane) continue;
                    g = player.y;
                }
                s.At.y = g;
                Live l = _spare.Count > 0 ? _spare[_spare.Count - 1] : new Live();
                if (_spare.Count > 0) _spare.RemoveAt(_spare.Count - 1);
                l.Strike = s;
                l.Ring = null;
                l.Lane = null;
                l.Shown = false;
                l.Done = false;
                _live.Add(l);
                Lasts = Mathf.Max(Lasts, s.Delay + s.Fill);
            }
            return _live.Count > 0;
        }

        /// <summary>Takes every mark away; nothing of it hits any more.</summary>
        public void Clear()
        {
            for (int i = 0; i < _live.Count; i++)
            {
                Live l = _live[i];
                if (!l.Done)
                {
                    if (l.Ring != null) l.Ring.Release();
                    if (l.Lane != null) l.Lane.Release();
                }
                l.Ring = null;
                l.Lane = null;
                _spare.Add(l);
            }
            _live.Clear();
        }

        /// <summary>Moves the marks on by some game seconds. True in the frame in which the last strike has landed.</summary>
        public bool Tick(float dt)
        {
            if (_live.Count == 0) return false;
            _age += dt;
            for (int i = _live.Count - 1; i >= 0; i--)
            {
                Live l = _live[i];
                BossStrike s = l.Strike;
                if (!l.Shown && _age >= s.Delay)
                {
                    l.Shown = true;
                    // The mark of a late frame still gets its full time: the strike moves with it.
                    s.Delay = _age;
                    l.Strike = s;
                    Color fill = MarkFusionRules.FamilyColor(_family);
                    if (s.Lane) l.Lane = GroundLaneH8S.Show(s.At, s.Dir, s.Length, s.Size, s.Fill, CombatTellsH8S.ColorOf(CombatTellsH8S.SeverityOf(LaneFlags)));
                    else l.Ring = GroundRing.ShowHit(s.At, s.Size, s.Fill, fill, CombatTellsH8S.ColorOf(CombatTellsH8S.SeverityOf(RingFlags)));
                    if (l.Lane != null) l.Lane.Lock();
                }
                if (!l.Shown || _age < s.Delay + s.Fill) continue;
                if (l.Ring != null) l.Ring.Burst();
                if (l.Lane != null) l.Lane.Burst();
                l.Done = true;
                l.Ring = null;
                l.Lane = null;
                _live.RemoveAt(i);
                _spare.Add(l);
                Land(s);
                // A blow that came back from the Glass shield can end the boss, and with it all strikes that were still to come.
                if (i > _live.Count) i = _live.Count;
            }
            return _live.Count == 0;
        }

        private const DamageFlags RingFlags = DamageFlags.Unblockable | DamageFlags.Heavy;
        private const DamageFlags LaneFlags = DamageFlags.Parryable;

        private void Land(BossStrike s)
        {
            Show(s);
            PlayerController p = Game.Player;
            if (p == null || p.IsDead || _source == null) return;
            Vector3 feet = p.InVehicle ? p.CurrentVehicle.transform.position : p.transform.position;
            if (!s.Covers(feet) || Mathf.Abs(feet.y - s.At.y) > Tall + (s.Lane ? 0.12f * s.Length : 0f)) return;
            if (!CreatureFightRules.RingMayHit(Time.time, _hitAt)) return;
            _hitAt = Time.time;
            float raw = CreatureBrainLogic.CapHit(_damage * s.Damage, p.Health.MaxHealth, (int)Settings.Difficulty, CombatDirector.PlayerDamageTaken);
            if (p.InVehicle)
            {
                p.CurrentVehicle.ApplyDamage(raw * 2f, _source);
                return;
            }
            Vector3 dir = s.Lane ? s.Dir : MathUtil.Flat(feet - s.At);
            dir = dir.sqrMagnitude > 0.01f ? dir.normalized : Vector3.forward;
            DamageInfo info = DamageInfo.Make(raw, p.ChestPosition, dir, _source, DamageType.Melee);
            info.Flags = s.Lane ? LaneFlags : RingFlags;
            info.Force = 3f;
            info.Element = MarkFusionRules.ElementOf(_family);
            p.Health.TakeDamage(info);
        }

        private void Show(BossStrike s)
        {
            if (_shards != null)
            {
                if (s.Lane)
                {
                    int n = Mathf.Clamp(Mathf.RoundToInt(s.Length / 3.2f), 3, 7);
                    Vector3 side = BossPatterns.Turn(s.Dir, 90f);
                    for (int i = 0; i < n; i++)
                    {
                        Vector3 at = s.At + s.Dir * ((i + 0.6f) * s.Length / n) + side * (Random.Range(-0.45f, 0.45f) * s.Size);
                        float g;
                        if (CreatureDirector.GroundAt(at, 3f, out g) && Mathf.Abs(g - s.At.y) < 4f) at.y = g;
                        _shards.Spike(at, _family, Random.Range(1.1f, 1.7f), i * 0.022f, s.Dir * 0.35f);
                    }
                }
                else
                {
                    _shards.Spike(s.At, _family, 0.9f + 0.45f * s.Size, 0f, Vector3.zero);
                    _shards.Crown(s.At, _family, s.Size * 0.6f, 0.55f + 0.25f * s.Size, 3, 0.02f);
                }
            }
            if (Game.Fx != null && !s.Lane) Game.Fx.GroundDust(s.At, Mathf.Clamp(s.Size * 0.6f, 0.8f, 2.4f), 4);
            // Strikes that land together make one sound.
            if (Time.time - _soundAt < 0.07f) return;
            _soundAt = Time.time;
            Vector3 ear = s.Lane ? s.At + s.Dir * Mathf.Min(s.Length * 0.4f, 8f) : s.At;
            BossShowSounds.Play(BossShowSounds.Clip.Strike, ear, 0.75f, Random.Range(0.86f, 1.08f));
            if (Game.Cam != null) Game.Cam.Shake(0.1f);
        }
    }
}
