using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// What the fifteen traits of the loot guns do on the live crystal guns, as plain numbers and plain sentences
    /// (engine-free, tested offline). The guns run on heat, not on magazines, so a trait that used to speak of rounds in a
    /// magazine has the matching effect in heat. One trait alone never shortens the fight with one enemy by more than about
    /// a quarter (MaxSingle); several traits together are held by GunTraitBudget (MaxTogether).
    /// </summary>
    public static class GunTraitRules
    {
        /// <summary>How many traits there are.</summary>
        public const int Count = 15;
        /// <summary>The most one trait multiplies the damage one enemy takes, on average.</summary>
        public const float MaxSingle = 1.3f;
        /// <summary>The most all traits of a gun together multiply it.</summary>
        public const float MaxTogether = 1.4f;
        /// <summary>Trait damage per second on other enemies, as a share of the gun's own damage per second.</summary>
        public const float AreaShare = 1.5f;

        /// <summary>Ricochet: the share of the damage a bounced shard keeps, how far it looks for an enemy, and the beam's pace in ticks.</summary>
        public const float BounceShare = 0.6f, BounceRange = 14f;
        /// <summary>Ricochet with the beam: a jump every four ticks of a tenth of a second.</summary>
        public const int BounceTicks = 4;
        /// <summary>Piercing: bodies behind the first one, and what is left after each.</summary>
        public const int PierceBodies = 2;
        /// <summary>Piercing: the share that is left for each body behind.</summary>
        public const float PierceKeep = 0.75f;
        /// <summary>Explosive Rounds: share and reach of the burst, how long a miss stands in the wall and what it bursts with.</summary>
        public const float SplashShare = 0.35f, SplashRadius = 2.2f, StickSeconds = 0.6f, StickShare = 0.5f;
        /// <summary>Explosive Rounds with the beam: one burst every five ticks.</summary>
        public const int SplashTicks = 5;
        /// <summary>Chain Lightning: enemies it jumps to and how far, and the share that strikes an enemy who stands alone.</summary>
        public const int ChainJumps = 2;
        /// <summary>Chain Lightning: metres of one jump and the share that strikes a lone enemy again.</summary>
        public const float ChainRange = 9f, ChainAlone = 0.5f;
        /// <summary>Split Shot: degrees between the middle and a side shard, and how far a split beam reaches.</summary>
        public const float SplitAngle = 5f, SplitRange = 8f, SplitBeam = 0.3f;
        /// <summary>Burst Fire: shots of a burst and what the last one does.</summary>
        public const int BurstShots = 3;
        /// <summary>Burst Fire: times the damage of the last shot, and the pace against steady fire.</summary>
        public const float BurstThird = 1.2f, BurstPaceShare = 0.9f;
        /// <summary>Charge Shot: seconds without firing, and how many ticks of the beam are stronger after them.</summary>
        public const float ChargeWait = 0.8f;
        /// <summary>Charge Shot with the beam: the first half second is stronger.</summary>
        public const int ChargeTicks = 5;
        /// <summary>Double Barrel: seconds to the second barrel, and degrees between the shards of a shotgun's second barrel.</summary>
        public const float DoubleGap = 0.09f, DoubleFan = 4.5f;
        /// <summary>Double Barrel: shards of a shotgun's second barrel, side by side, wider than the first cloud.</summary>
        public const int DoubleShards = 5;
        /// <summary>Cooling Kill: heat a kill takes off the gun (1 is a full overheat).</summary>
        public const float CoolKill = 0.35f;
        /// <summary>Life Steal: share of the damage that heals, and the most health per second.</summary>
        public const float LifeShare = 0.06f, LifePerSecond = 8f;
        /// <summary>Critical Cascade: chance per critical hit, how many add up and how long they last.</summary>
        public const float CascadeStep = 0.04f, CascadeSeconds = 3f;
        /// <summary>Critical Cascade: the most steps.</summary>
        public const int CascadeMax = 5;
        /// <summary>Overheat Nova: metres, and seconds of the gun's fire it is worth.</summary>
        public const float NovaRadius = 5f, NovaSeconds = 0.5f;
        /// <summary>Penetrator: the thickest cover in metres and what is left of the shot.</summary>
        public const float CoverThick = 0.7f, CoverKeep = 0.65f;
        /// <summary>Spin Up: seconds to full speed, how much faster that is, and seconds to lose it.</summary>
        public const float SpinSeconds = 1.5f, SpinMax = 0.25f, SpinLoss = 0.5f;
        /// <summary>The shortest pause between two shots any trait may bring, in seconds.</summary>
        public const float Shortest = 0.05f;

        /// <summary>True when a kind of gun really can carry a trait (the generator's own rule).</summary>
        public static bool Valid(LootTrait t, LootArchetype kind) { return LootGenerator.TraitValid(kind, t); }

        /// <summary>Every how many hits (or shots, or beam ticks) the trait acts; 1 is every time.</summary>
        public static int Every(LootTrait t, GunAction a)
        {
            switch (t)
            {
                case LootTrait.ChainLightning:
                    return a == GunAction.Shard ? 3 : a == GunAction.Auto ? 8 : a == GunAction.Rifle ? 6 : a == GunAction.Scatter ? 2 : a == GunAction.Beam ? 5 : 1;
                case LootTrait.HomingRockets:
                    return a == GunAction.Shard ? 3 : a == GunAction.Auto ? 8 : a == GunAction.Rifle ? 6 : a == GunAction.Beam ? 8 : 2;
                case LootTrait.SplitShot:
                    return a == GunAction.Auto ? 3 : a == GunAction.Rifle || a == GunAction.Beam ? 2 : 1;
                default: return 1;
            }
        }

        /// <summary>Damage of one lightning in shots of the gun: 35 percent of everything that hit since the last one.</summary>
        public static float ChainShots(GunAction a) { return 0.35f * Every(LootTrait.ChainLightning, a); }

        /// <summary>Damage of one seeking shard in shots of the gun: 20 percent of everything fired since the last one.</summary>
        public static float SeekShots(GunAction a) { return 0.2f * Every(LootTrait.HomingRockets, a); }

        /// <summary>Damage of one side shard in shots of the gun.</summary>
        public static float SplitShots(GunAction a) { return a == GunAction.Auto ? 0.7f : a == GunAction.Rifle ? 0.5f : 0.3f; }

        /// <summary>Damage of the second barrel in shots of the gun (a shotgun's flies wide: up close all of it hits, further away one shard).</summary>
        public static float DoubleShare(GunAction a) { return a == GunAction.Scatter ? 0.4f : 0.25f; }

        /// <summary>Times the damage of a rested gun's first shot (or of the first ticks of its beam).</summary>
        public static float ChargeBoost(GunAction a) { return a == GunAction.Cannon || a == GunAction.Beam ? 1.35f : 1.6f; }

        /// <summary>Bounces one shot may make (a cloud of shards throws only a few back).</summary>
        public static int BouncesPerShot(GunAction a) { return a == GunAction.Scatter ? 3 : 1; }

        /// <summary>Seconds to the next shot of a burst: two short gaps, then a rest, so three shots take 90 percent of the usual time.</summary>
        public static float BurstPace(float interval, int shotOfBurst)
        {
            float gap = Mathf.Max(Shortest, interval * 0.55f);
            return shotOfBurst < BurstShots - 1 ? gap : Mathf.Max(gap, interval * BurstShots * BurstPaceShare - gap * (BurstShots - 1));
        }

        /// <summary>Seconds to the next shot while the gun spins (0 cold, 1 full speed).</summary>
        public static float SpinPace(float interval, float spin)
        {
            return Mathf.Max(Mathf.Min(Shortest, interval), interval / (1f + SpinMax * Mathf.Clamp01(spin)));
        }

        /// <summary>The spin after a moment of firing or resting.</summary>
        public static float Spin(float spin, bool firing, float dt)
        {
            return Mathf.Clamp01(spin + (firing ? dt / SpinSeconds : -dt / SpinLoss));
        }

        /// <summary>Damage of the nova of an overheating gun: half a second of its fire, never less than 30 or more than 160.</summary>
        public static float NovaDamage(float damagePerSecond) { return Mathf.Clamp(damagePerSecond * NovaSeconds, 30f, 160f); }

        /// <summary>
        /// Seconds from the first shot to the fall of one enemy of so much health and armour at eight metres when every shot hits, with the
        /// traits in a mask (bit number is the trait). It runs the same rules as the live gun; the tests and the F2 page use it.
        /// </summary>
        public static float SecondsToKill(WeaponDef d, int traits, float health)
        {
            GunAction a = GunActionRules.Of(d);
            if (d == null || a == GunAction.None) return 0f;
            GunTraitBudget budget = new GunTraitBudget();
            float critMore = Mathf.Max(0f, d.CritMultiplier - 1f);
            float shot = d.ShotDamage * Mathf.Max(1, d.Pellets), done = 0f, spin = 0f, crits = 0f;
            float t = a == GunAction.Pulse ? 0.45f : 0f;
            for (int n = 1; n <= 600; n++)
            {
                float boost = 1f;
                if (Has(traits, LootTrait.ChargeShot) && n <= (a == GunAction.Beam ? ChargeTicks : 1)) boost *= ChargeBoost(a);
                if (Has(traits, LootTrait.BurstFire) && (n - 1) % BurstShots == BurstShots - 1) boost *= BurstThird;
                if (Has(traits, LootTrait.SpinUp) && a == GunAction.Beam) boost *= 1f + SpinMax * spin;
                float chance = d.CritChance;
                if (Has(traits, LootTrait.CritCascade)) chance += Mathf.Min(CascadeMax, crits) * CascadeStep;
                crits += chance;
                done += shot * boost * (1f + chance * critMore);
                budget.Direct(1, shot, shot * (boost - 1f), t);
                float extra = 0f;
                if (Has(traits, LootTrait.ChainLightning) && n % Every(LootTrait.ChainLightning, a) == 0) extra += ChainShots(a) * ChainAlone * shot;
                if (Has(traits, LootTrait.HomingRockets) && n % Every(LootTrait.HomingRockets, a) == 0) extra += SeekShots(a) * shot;
                if (Has(traits, LootTrait.DoubleBarrel)) extra += DoubleShare(a) / (a == GunAction.Scatter ? DoubleShards : 1) * shot;
                bool byItself = done >= health;
                done += budget.Allow(1, extra, t);
                if (done >= health) return byItself || !Has(traits, LootTrait.DoubleBarrel) ? t : t + DoubleGap;
                float wait = Has(traits, LootTrait.BurstFire) ? BurstPace(d.Interval, (n - 1) % BurstShots)
                    : Has(traits, LootTrait.SpinUp) && a != GunAction.Beam ? SpinPace(d.Interval, spin) : d.Interval;
                spin = Spin(spin, true, wait);
                t += wait;
            }
            return t;
        }

        private static bool Has(int mask, LootTrait t) { return (mask & (1 << (int)t)) != 0; }

        // ------------------------------------------------------------------ words

        /// <summary>The name of a trait on the card.</summary>
        public static string Name(LootTrait t)
        {
            switch (t)
            {
                case LootTrait.Ricochet: return "Ricochet";
                case LootTrait.Piercing: return "Piercing";
                case LootTrait.ExplosiveRounds: return "Bursting Shards";
                case LootTrait.ChainLightning: return "Chain Lightning";
                case LootTrait.HomingRockets: return "Seeking Shards";
                case LootTrait.SplitShot: return "Split Shot";
                case LootTrait.BurstFire: return "Burst Fire";
                case LootTrait.ChargeShot: return "Rested Shot";
                case LootTrait.DoubleBarrel: return "Double Barrel";
                case LootTrait.RefillOnKill: return "Cooling Kill";
                case LootTrait.LifeSteal: return "Life Steal";
                case LootTrait.CritCascade: return "Critical Cascade";
                case LootTrait.EmptyNova: return "Overheat Nova";
                case LootTrait.Penetrator: return "Cover Breaker";
                default: return "Spin Up";
            }
        }

        /// <summary>One short true sentence with its number: what the trait does on this kind of gun.</summary>
        public static string Text(LootTrait t, LootArchetype kind)
        {
            GunAction a = GunActionRules.Of(kind);
            bool beam = a == GunAction.Beam;
            switch (t)
            {
                case LootTrait.Ricochet:
                    if (beam) return "On a wall, a shard jumps to the nearest enemy every 0.4 s for " + Percent(BounceShare) + " damage.";
                    if (a == GunAction.Scatter) return "Up to 3 shards that hit a wall jump to the nearest enemy for " + Percent(BounceShare) + " damage.";
                    return "A shot that hits a wall jumps to the nearest enemy for " + Percent(BounceShare) + " damage.";
                case LootTrait.Piercing: return "Goes through and hits up to 2 enemies behind, each 25% weaker.";
                case LootTrait.ExplosiveRounds:
                    if (beam) return "Bursts every 0.5 s: " + Percent(SplashShare) + " damage to others within 2.2 m. On a wall it leaves shards that burst.";
                    return "Hits burst: " + Percent(SplashShare) + " damage to others within 2.2 m. Misses stick in the wall and burst after 0.6 s.";
                case LootTrait.ChainLightning:
                    if (beam) return "Every 0.5 s lightning jumps to 2 more enemies for 35% damage.";
                    if (a == GunAction.Orb) return "Each blast sends lightning to 2 enemies outside it for 35% damage.";
                    return Nth(Every(t, a), "hit") + " sends lightning to 2 more enemies for " + Percent(ChainShots(a)) + " of a shot.";
                case LootTrait.HomingRockets:
                    if (beam) return "Every 0.8 s a seeking shard joins the beam for 20% damage.";
                    return Nth(Every(t, a), "shot") + " also sends out a seeking shard for " + Percent(SeekShots(a)) + " of a shot.";
                case LootTrait.SplitShot:
                    if (beam) return "The beam splits from its target to 2 more enemies for 30% damage.";
                    return Nth(Every(t, a), "shot") + " throws 2 side shards, each for " + Percent(SplitShots(a)) + " of a shot.";
                case LootTrait.BurstFire: return (kind == LootArchetype.Pistol ? "One press fires 3 quick shots." : "Fires in quick bursts of 3.") + " The third hits 20% harder.";
                case LootTrait.ChargeShot:
                    if (beam) return "After 0.8 s of rest the beam starts " + Percent(ChargeBoost(a) - 1f) + " stronger for half a second.";
                    return "After 0.8 s of rest the next shot hits " + Percent(ChargeBoost(a) - 1f) + " harder.";
                case LootTrait.DoubleBarrel:
                    if (a == GunAction.Scatter) return "A second barrel follows every shot: 5 wider shards for " + Percent(DoubleShare(a)) + " damage.";
                    return "A second barrel follows every shot for " + Percent(DoubleShare(a)) + " damage.";
                case LootTrait.RefillOnKill: return "A kill takes 35% heat off the gun.";
                case LootTrait.LifeSteal: return "Heals you for 6% of your damage, up to 8 health a second.";
                case LootTrait.CritCascade: return "A critical hit adds 4% critical chance for 3 s, up to 20%.";
                case LootTrait.EmptyNova: return "Overheating bursts in a ring of crystals: enemies within 5 m are hurt and thrown down.";
                case LootTrait.Penetrator: return "Shoots through cover up to 0.7 m thick with 65% damage.";
                default:
                    if (beam) return "Keep the beam on: up to 25% stronger after 1.5 s.";
                    return "Keep firing: up to 25% faster after 1.5 s.";
            }
        }

        /// <summary>A share as whole percent ("35%").</summary>
        public static string Percent(float share) { return Mathf.RoundToInt(share * 100f) + "%"; }

        private static string Nth(int n, string what)
        {
            return n <= 1 ? "Every " + what : "Every " + n + (n == 2 ? "nd " : n == 3 ? "rd " : "th ") + what;
        }
    }
}
