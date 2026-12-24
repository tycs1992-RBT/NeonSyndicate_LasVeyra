using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>A reward lying on the ground: what it is and where it belongs.</summary>
    public struct BossDrop
    {
        /// <summary>The object with its beam and model.</summary>
        public Transform Go;
        /// <summary>Where it lies.</summary>
        public Vector3 Pos;
        /// <summary>Its name.</summary>
        public string Name;
        /// <summary>Its rarity.</summary>
        public Rarity Rarity;
        /// <summary>Seconds it has been lying there.</summary>
        public float Age;
    }

    // Small doors into the fights that exist already, so none of their files has to change for them.

    public sealed partial class CreatureBoss
    {
        /// <summary>The boss is open by its own rules (kneeling, an exposed core, the rest after a cast): it takes more damage there already.</summary>
        internal bool ShowOpen
        {
            get { return Kneeling || WindowOpen04D || (Regional04OD && _regionalCycle04OD.Recovery > 0f && _regionalCycle04OD.Tell <= 0f); }
        }

        /// <summary>The boss is on its feet and does nothing else, so an extra attack may start.</summary>
        internal bool ShowFree
        {
            get
            {
                if (Npc == null || Npc.IsDead || Npc.IsStaggered || Kneeling || !Npc.CreatureEngaged || Npc.CreatureAttacking || Time.time < Npc.CreatureBusyUntil) return false;
                if (_kit != null && _kit.Busy) return false;
                if (Regional04OD) return _regionalCycle04OD.Tell <= 0f && _regionalCycle04OD.Recovery <= 0f;
                return _hazards.Count == 0;
            }
        }

        /// <summary>The boss stands still and starts nothing for some seconds.</summary>
        internal void ShowHold(float seconds)
        {
            float until = Time.time + seconds;
            _nextMove = Mathf.Max(_nextMove, until + 0.6f);
            _next04D = Mathf.Max(_next04D, until + 0.6f);
            if (Npc == null || Npc.IsDead) return;
            Npc.CreatureBusyUntil = Mathf.Max(Npc.CreatureBusyUntil, until);
            Npc.CreatureCancelAttack();
        }

        /// <summary>The casting pose with its glow and call, and no other move until it is over.</summary>
        internal void ShowCast(float seconds)
        {
            Cast(seconds);
            _nextMove = Mathf.Max(_nextMove, Time.time + seconds + 1.6f);
        }

        /// <summary>The Titan kneels as long after the safe pause as it would have without it.</summary>
        internal void ShowKneelAgain()
        {
            if (!Kneeling || Npc == null || Npc.IsDead) return;
            _kneelUntil = Time.time + 3.4f;
            _nextMove = Mathf.Max(_nextMove, Time.time + 3.5f);
            Npc.CreatureStagger(3.4f);
        }

        /// <summary>A realm guardian stands open for a moment, by its own rules.</summary>
        internal void ShowOpenGuardian()
        {
            if (Regional04OD) _regionalCycle04OD.Interrupt();
        }
    }

    public abstract partial class UnderBossFight
    {
        /// <summary>An open window waits as long as the safe pause lasts, so the player loses nothing of it.</summary>
        internal void ShowHold(float seconds)
        {
            float now = Time.time;
            if (Window.IsOpen(now)) Window.Open(now, Window.Until - now + seconds, Window.Multiplier, Window.Focus, Window.Label);
        }

        /// <summary>Metres between two steam lanes and half the width of one: clear ground of 2.6 metres lies between them.</summary>
        private const float SteamStep = 4.6f, SteamHalf = 1f;
        private bool _steamTurn;

        /// <summary>
        /// The last phase of the Valve Guardian: every second time its vents burst, long lanes of steam cross the room side by
        /// side, one of them over the player. False when the old vent rings shall burst instead.
        /// </summary>
        internal bool ShowSteamLanes()
        {
            if (Phase < 2) return false;
            _steamTurn = !_steamTurn;
            if (!_steamTurn) return false;
            Vector3 dir = MathUtil.DirFromYaw(UnityEngine.Random.Range(0f, 360f)), side = BossPatterns.Turn(dir, 90f), at = MathUtil.Flat(PlayerFeet - ArenaCenter);
            float mine = Vector3.Dot(at, side), inward = mine > 0f ? -SteamStep : SteamStep;
            // They belong to the room, not to the move the boss makes now: breaking that move leaves them.
            int saved = MoveSerial;
            MoveSerial = 0;
            for (int i = -1; i <= 2; i++)
            {
                float off = mine + i * inward, far = ArenaRadius * 0.94f;
                if (Mathf.Abs(off) > far - 2f) continue;
                float half = Mathf.Sqrt(far * far - off * off);
                Hazard h = AddLane(Lane04D.Make(ArenaCenter + side * off - dir * half, dir, half * 2f, SteamHalf), ArenaCenter.y, 0f, 1.5f, 0.9f, DamageType.Fire, DamageFlags.None, BurstFx.Steam);
                h.OnBurst = SteamAlong;
            }
            MoveSerial = saved;
            return true;
        }

        private static void SteamAlong(Hazard h)
        {
            if (Game.Fx == null) return;
            int n = Mathf.Clamp(Mathf.RoundToInt(h.Lane.Length / 4f), 3, 12);
            for (int i = 0; i < n; i++)
            {
                Vector3 at = h.Lane.Origin + h.Lane.Dir * ((i + 0.5f) * h.Lane.Length / n);
                at.y = h.Y + 0.3f;
                Game.Fx.Smoke(at, Vector3.up * 4f, 1.5f, 0.04f);
            }
        }
    }

    public sealed partial class UnderheartBosses
    {
        /// <summary>Debug: begins a fight around the player, who stands inside its boundary. Returns what happened.</summary>
        internal string ShowBeginHere(string id)
        {
            PlayerController p = Game.Player;
            if (p == null) return "There is no player.";
            float radius = DebugRadius(id), g;
            Vector3 fwd = MathUtil.Flat(p.transform.forward);
            fwd = fwd.sqrMagnitude > 0.1f ? fwd.normalized : Vector3.forward;
            Vector3 c = p.transform.position + fwd * (radius * 0.45f);
            if (UnderBossFx.Floor(c, 3f, 8f, out g)) c.y = g;
            string why;
            BossFightHandle h = Begin(id, c, MathUtil.YawOf(-fwd), radius, out why);
            return h.Failed ? "Refused: " + why : UnderBossIds.Title(id) + " wakes.";
        }
    }

    public sealed partial class Creature
    {
        /// <summary>The beast starts no attack for some seconds.</summary>
        internal void ShowHold(float seconds)
        {
            _nextAttackAt = Mathf.Max(_nextAttackAt, Time.time + seconds);
        }
    }

    public sealed partial class HearthSystem
    {
        /// <summary>The living boss of the night, or null.</summary>
        internal CharacterBase ShowNightBoss { get { return _part == Part.Boss && _bossFoe != null && !_bossFoe.Gone ? _bossFoe.Body : null; } }
        /// <summary>The list id of tonight's boss.</summary>
        internal string ShowNightId { get { return string.IsNullOrEmpty(_boss.Name) ? "" : _boss.Name.ToLowerInvariant(); } }

        /// <summary>Debug: calls a night and jumps to a boss (0, 1 or 2). Returns why not, or null.</summary>
        internal string ShowDebugNight(int turn)
        {
            string no = DebugNight();
            if (no != null) return no;
            if (_fight == null) return "The night did not begin.";
            _boss = ShatterNightRules.Boss(turn, _tier);
            DebugWave(_fight.Waves + 1);
            return null;
        }
    }

    public sealed partial class LootArmory
    {
        /// <summary>Lists the guns that fell in the last seconds.</summary>
        internal void ShowFresh(float age, List<BossDrop> into)
        {
            for (int i = 0; i < _drops.Count; i++)
            {
                Drop d = _drops[i];
                if (d.Go != null && d.Gun != null && d.Age <= age) into.Add(new BossDrop { Go = d.Go.transform, Pos = d.Pos, Name = d.Gun.Name, Rarity = d.Gun.Rarity, Age = d.Age });
            }
        }
    }

    public sealed partial class GearSystem
    {
        /// <summary>Lists the armor and weapons that fell in the last seconds.</summary>
        internal void ShowFresh(float age, List<BossDrop> into)
        {
            for (int i = 0; i < _drops.Count; i++)
            {
                LootDrop d = _drops[i];
                if (d.Go == null || d.Age > age) continue;
                bool item = d.Item != null;
                into.Add(new BossDrop { Go = d.Go.transform, Pos = d.Pos, Name = item ? d.Item.Name : Weapons.Get(d.Weapon).Name, Rarity = item ? d.Item.Rarity : Rarity.Mythic, Age = d.Age });
            }
        }
    }

    public sealed partial class CreatureDirector
    {
        /// <summary>Debug: a boss that was beaten once can be started again.</summary>
        internal void ShowForgetDefeat(string bossId)
        {
            _defeated.Remove(bossId);
        }

        /// <summary>Debug: goes to a boss's own arena and starts its fight a second later. False when this world has no such arena.</summary>
        internal bool ShowDebugArena(string bossId)
        {
            BossArena a = ArenaFor(bossId);
            if (a == null) return false;
            DebugBoss(a);
            return true;
        }

        /// <summary>Debug: the middle of the open flats in the desert. The boss that lives there stays away while they are used.</summary>
        internal bool ShowOpenGround(out Vector3 at)
        {
            BossArena a = ArenaFor("mirage_djinn");
            at = a != null ? a.Center : Vector3.zero;
            if (a == null) return false;
            a.QuietUntil = Mathf.Max(a.QuietUntil, Time.time + 8f);
            return true;
        }
    }
}
