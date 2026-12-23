using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>What the trigger of an ordinary gun does. The six signature crystal foci keep their own ways of firing.</summary>
    public enum GunAction
    {
        /// <summary>No ordinary gun: a signature focus, a blade or nothing.</summary>
        None,
        /// <summary>Pistol: one shard per press, holding charges a fan of three.</summary>
        Shard,
        /// <summary>Submachine gun: a stream of light shards while the trigger is down.</summary>
        Auto,
        /// <summary>Rifle: a steady stream of heavier shards that flies further.</summary>
        Rifle,
        /// <summary>Shotgun: one press, one cloud of shards.</summary>
        Scatter,
        /// <summary>Crystal caster: the beam.</summary>
        Beam,
        /// <summary>Hand cannon: one heavy instant shot per press.</summary>
        Cannon,
        /// <summary>Sniper: hold for a moment, let go, one precise pulse.</summary>
        Pulse,
        /// <summary>Launcher: the slow orb that bursts.</summary>
        Orb,
        /// <summary>The fixed drum shotgun: seeking shards on up to three targets.</summary>
        Choir
    }

    /// <summary>
    /// The triggers of the ordinary guns as numbers (engine-free, tested offline). A gun fires with the damage, the fire
    /// rate and the magazine that its maker, its parts and its level rolled: heat plays the magazine (a full magazine is
    /// one overheat), and one second of firing costs the same charge with every gun. An ordinary enemy falls within about
    /// a second of focused fire; bosses take a smaller share, so their fights keep their length.
    /// </summary>
    public static class GunActionRules
    {
        /// <summary>Charge one second of steady fire costs, whatever the gun (the pool holds 100).</summary>
        public const float ChargePerSecond = 10f;
        /// <summary>The share of an ordinary gun's damage that a boss takes.</summary>
        public const float BossShare = 0.55f;
        /// <summary>The six signature foci hit this much harder than their tables say, so they stay the best guns there are.</summary>
        public const float SignatureScale = 1.9f;
        /// <summary>The fastest any gun fires, in seconds between two shots.</summary>
        public const float Fastest = 0.066f;
        /// <summary>First row of the ordinary guns in GunFeelRules (rows 0 to 6 are the crystal behaviours).</summary>
        public const int FirstFeelRow = 7;
        /// <summary>Half the opening of the shotgun's cloud, in degrees, before the maker and the stance widen it.</summary>
        public const float ScatterCone = 2.6f;

        /// <summary>What the trigger of a weapon does (None for a signature focus and for everything that is no gun).</summary>
        public static GunAction Of(WeaponDef d)
        {
            if (d == null || !d.IsGun) return GunAction.None;
            if (d.Loot != null)
            {
                if (RegionalArsenal04OE.IsWeapon(d.Loot) || CrystalFocusDb.BehaviorOfUnique(d.Loot.Unique) != CrystalBehavior.None) return GunAction.None;
                return Of(d.Loot.Archetype);
            }
            switch (d.Id)
            {
                case WeaponId.VectorSidearm: return GunAction.Shard;
                case WeaponId.CoilBurst:
                case WeaponId.MicroSpray: return GunAction.Auto;
                case WeaponId.BrassHammer: return GunAction.Cannon;
                case WeaponId.LongWatch: return GunAction.Pulse;
                case WeaponId.GlassShot: return GunAction.Scatter;
                case WeaponId.RiotDrum: return GunAction.Choir;
                case WeaponId.PulseLauncher:
                case WeaponId.Hammerhead: return GunAction.Orb;
                case WeaponId.ArcCarbine: return GunAction.Rifle;
                case WeaponId.CinderLMG:
                case WeaponId.Buzzsaw: return GunAction.Beam;
                default: return GunAction.None;
            }
        }

        /// <summary>What the trigger of a kind of loot gun does.</summary>
        public static GunAction Of(LootArchetype kind)
        {
            switch (kind)
            {
                case LootArchetype.Pistol: return GunAction.Shard;
                case LootArchetype.Smg: return GunAction.Auto;
                case LootArchetype.AssaultRifle: return GunAction.Rifle;
                case LootArchetype.Shotgun: return GunAction.Scatter;
                case LootArchetype.HandCannon: return GunAction.Cannon;
                case LootArchetype.Sniper: return GunAction.Pulse;
                case LootArchetype.Launcher: return GunAction.Orb;
                default: return GunAction.Beam;
            }
        }

        /// <summary>The crystal that does the work of an action: its shot, sound, light and crosshair.</summary>
        public static CrystalBehavior Crystal(GunAction a)
        {
            switch (a)
            {
                case GunAction.Shard:
                case GunAction.Auto:
                case GunAction.Rifle:
                case GunAction.Scatter: return CrystalBehavior.Shardwake;
                case GunAction.Beam: return CrystalBehavior.PrismThread;
                case GunAction.Cannon:
                case GunAction.Pulse: return CrystalBehavior.Mirrorwake;
                case GunAction.Orb: return CrystalBehavior.Sunderheart;
                case GunAction.Choir: return CrystalBehavior.MirageChoir;
                default: return CrystalBehavior.None;
            }
        }

        /// <summary>True while holding the trigger keeps the gun firing.</summary>
        public static bool Automatic(GunAction a) { return a == GunAction.Auto || a == GunAction.Rifle || a == GunAction.Beam; }

        /// <summary>Times the rolled damage of one shot.</summary>
        public static float DamageScale(GunAction a)
        {
            switch (a)
            {
                case GunAction.Shard: return 1.2f;
                case GunAction.Scatter: return 1.35f;
                case GunAction.Cannon: return 1.3f;
                case GunAction.Pulse: return 1.35f;
                case GunAction.Orb: return 1.25f;
                case GunAction.Choir: return 1.6f;
                default: return 1f;
            }
        }

        /// <summary>The magazine heat stands in for: shots until the gun has to vent (the beam counts its ticks).</summary>
        public static int Magazine(GunAction a, int rolled)
        {
            switch (a)
            {
                case GunAction.Shard: return Mathf.Clamp(rolled, 9, 26);
                case GunAction.Auto: return Mathf.Clamp(rolled + 4, 24, 60);
                case GunAction.Rifle: return Mathf.Clamp(rolled, 20, 50);
                case GunAction.Scatter: return Mathf.Clamp(rolled, 4, 10);
                case GunAction.Cannon: return Mathf.Clamp(rolled, 5, 10);
                case GunAction.Pulse: return Mathf.Clamp(rolled, 4, 8);
                case GunAction.Orb: return Mathf.Clamp(rolled, 3, 5);
                case GunAction.Choir: return 5;
                default: return 36;
            }
        }

        /// <summary>Metres a shot of this action reaches.</summary>
        public static float Reach(GunAction a, float crystalRange)
        {
            switch (a)
            {
                case GunAction.Rifle: return 85f;
                case GunAction.Auto: return 60f;
                case GunAction.Scatter: return 30f;
                case GunAction.Pulse: return 140f;
                case GunAction.Cannon: return 75f;
                default: return crystalRange;
            }
        }

        /// <summary>Charge one shot costs: the same per second for every gun (charged is the stronger shot).</summary>
        public static float Cost(float interval, bool charged)
        {
            return Mathf.Clamp(ChargePerSecond * Mathf.Max(0f, interval) * (charged ? 2.2f : 1f), 0.5f, 22f);
        }

        /// <summary>The row of an action in the handling tables of GunFeelRules (None: the row of its crystal behaviour).</summary>
        public static int FeelRow(GunAction a, CrystalBehavior b)
        {
            switch (a)
            {
                case GunAction.Auto: return FirstFeelRow;
                case GunAction.Rifle: return FirstFeelRow + 1;
                case GunAction.Scatter: return FirstFeelRow + 2;
                case GunAction.Cannon: return FirstFeelRow + 3;
                default: return (int)b;
            }
        }

        /// <summary>The handling row of the weapon in hand.</summary>
        public static CrystalBehavior Feel(WeaponDef d) { return (CrystalBehavior)FeelRow(Of(d), CrystalCombatPolicy04F.Behavior(d)); }

        /// <summary>One plain line for the gun card and the shop.</summary>
        public static string Line(GunAction a)
        {
            switch (a)
            {
                case GunAction.Shard: return "One shard per press. Hold to charge a fan of three.";
                case GunAction.Auto: return "Hold to pour out light shards.";
                case GunAction.Rifle: return "Hold for a steady stream of heavy shards. Reaches far.";
                case GunAction.Scatter: return "One press, a whole cloud of shards. Best up close.";
                case GunAction.Beam: return "Hold for a beam that grows stronger on one target.";
                case GunAction.Cannon: return "One heavy shot per press. Slow, but it breaks armour.";
                case GunAction.Pulse: return "Hold a moment, let go: one exact shot that reaches far.";
                case GunAction.Orb: return "A slow orb that pulls enemies in and bursts.";
                case GunAction.Choir: return "Shards that find up to three enemies by themselves.";
                default: return "";
            }
        }

        /// <summary>
        /// Where shard number i of a cloud of count flies, in shares of the cone (x right, y up): one in the middle, the
        /// rest in a ring that turns a little with every shot, so no two clouds look the same but none has a hole.
        /// </summary>
        public static Vector2 Cloud(int i, int count, int shot)
        {
            if (i <= 0 || count <= 1) return Vector2.zero;
            float turn = (i - 1) / (float)(count - 1) * Mathf.PI * 2f + shot * 0.9f;
            float far = (i & 1) == 0 ? 1f : 0.62f;
            return new Vector2(Mathf.Cos(turn), Mathf.Sin(turn)) * far;
        }

        /// <summary>
        /// Turns a rolled gun into its live form. For a fixed gun the damage other people shoot with stays what it was
        /// (WeaponDef.Damage); the player's share is WeaponDef.GunScale.
        /// </summary>
        public static void Apply(WeaponDef d, GunAction a, float rolledDamage, float rolledInterval, int rolledPellets, int rolledClip, CrystalProfile p)
        {
            if (d == null || p == null || a == GunAction.None) return;
            float interval = Mathf.Max(Fastest, rolledInterval);
            if (a == GunAction.Scatter) interval = Mathf.Max(0.55f, rolledInterval);
            float damage = rolledDamage * DamageScale(a);
            if (a == GunAction.Beam)
            {
                // The beam pays its damage per second in ticks of a tenth of a second.
                damage = rolledDamage * Mathf.Max(1, rolledPellets) / Mathf.Max(0.05f, rolledInterval) * CrystalFocusDb.BeamTick * 0.92f;
                interval = CrystalFocusDb.BeamTick;
            }
            else if (a == GunAction.Choir)
            {
                damage = rolledDamage * Mathf.Max(1, rolledPellets) * DamageScale(a) / Mathf.Max(1, p.Count);
                interval = p.Interval;
            }
            if (d.Loot != null) d.Damage = damage;
            else d.GunScale = damage / Mathf.Max(0.01f, d.Damage);
            d.Interval = interval;
            d.Pellets = a == GunAction.Scatter ? Mathf.Clamp(rolledPellets, 5, 9) : 1;
            d.HeatPerShot = 1f / GunPartRules.Shots(d.Loot, a, Magazine(a, rolledClip));
            d.Range = Reach(a, p.Range) * GunPartRules.Range(d.Loot);
            d.Fire = Automatic(a) ? FireKind.Auto : FireKind.Semi;
        }
    }
}
