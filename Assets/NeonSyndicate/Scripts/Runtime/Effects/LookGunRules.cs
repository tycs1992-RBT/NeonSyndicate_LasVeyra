using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>What the marker in the middle of the screen says about a hit.</summary>
    public enum HitMarkKind { None = 0, Hit = 1, Crit = 2, Weak = 3, Armor = 4, Break = 5, Shield = 6, Kill = 7, BurstKill = 8 }

    /// <summary>The picture a shot leaves on a surface.</summary>
    public enum GunMark { None = 0, Stone = 1, Metal = 2, Glass = 3, Wood = 4, Soil = 5, Sand = 6, Snow = 7, Water = 8, Crystal = 9, Scorch = 10 }

    /// <summary>What is known about one hit of the player, so one rule can choose its marker.</summary>
    public struct HitFacts
    {
        /// <summary>The target died from this hit.</summary>
        public bool Killed;
        /// <summary>The hit was a Resonance Burst.</summary>
        public bool Burst;
        /// <summary>An armour plate or a creature part came off.</summary>
        public bool Broke;
        /// <summary>A guard or a dodge cancelled the hit.</summary>
        public bool Blocked;
        /// <summary>The head or a weak point was hit.</summary>
        public bool Weak;
        /// <summary>The weapon rolled a critical hit.</summary>
        public bool Crit;
        /// <summary>Damage the health took.</summary>
        public float Health;
        /// <summary>Damage the armour took.</summary>
        public float Armor;
    }

    /// <summary>
    /// The rules behind everything seen and heard when a shot goes out and lands: which marker a hit gets, the colours, the
    /// size of flashes, which picture a surface gets and how long it stays, when armour cracks. Plain maths, no engine calls.
    /// </summary>
    public static class LookGunRules
    {
        /// <summary>Burnt out crystal chips that can lie around at once.</summary>
        public const int ChipPool = 40;
        /// <summary>Armour chunks that can lie around at once.</summary>
        public const int ChunkPool = 14;
        /// <summary>Marks on walls and ground at once.</summary>
        public const int MarkPool = 64;
        /// <summary>Glowing rims around fresh metal marks at once.</summary>
        public const int RimPool = 8;
        /// <summary>Muzzle stars at once.</summary>
        public const int StarPool = 12;
        /// <summary>Seconds a mark stays, fading included.</summary>
        public const float MarkLife = 25f;
        /// <summary>Seconds of the fade at the end of a mark's life.</summary>
        public const float MarkFade = 4f;
        /// <summary>Seconds a ring on water lives.</summary>
        public const float WaterLife = 1.1f;
        /// <summary>Seconds a muzzle star lives: two or three frames at 60 frames a second.</summary>
        public const float StarLife = 0.05f;
        /// <summary>Seconds a chip lives, and seconds an armour chunk lies around.</summary>
        public const float ChipLife = 1.7f, ChunkLife = 4.5f;
        /// <summary>A plate or part at or below this share of its strength shows cracks.</summary>
        public const float CrackShare = 0.5f;
        /// <summary>Extra damage of a Sunderheart blast that lands on a bare head.</summary>
        public const float BlastHeadMultiplier = 1.5f;
        /// <summary>Metres within which a weak point is shown while aiming.</summary>
        public const float WeakPointRange = 40f;

        // ------------------------------------------------------------------ markers

        /// <summary>The marker of a hit: a kill beats everything, then shields, broken pieces, weak points, armour and criticals.</summary>
        public static HitMarkKind MarkFor(HitFacts f)
        {
            if (f.Killed) return f.Burst ? HitMarkKind.BurstKill : HitMarkKind.Kill;
            if (f.Blocked) return HitMarkKind.Shield;
            if (f.Broke) return HitMarkKind.Break;
            if (f.Health <= 0.001f && f.Armor <= 0.001f) return HitMarkKind.Shield;
            if (f.Armor > f.Health) return HitMarkKind.Armor;
            if (f.Weak) return HitMarkKind.Weak;
            return f.Crit ? HitMarkKind.Crit : HitMarkKind.Hit;
        }

        /// <summary>True for the small ticks of burning and shock: they show no marker unless they kill.</summary>
        public static bool StatusTick(bool fireOrPower, float amount, int weaponId, bool killed)
        {
            return !killed && fireOrPower && weaponId < 0 && amount <= 3.5f;
        }

        /// <summary>Seconds a marker is on screen.</summary>
        public static float Life(HitMarkKind k)
        {
            switch (k)
            {
                case HitMarkKind.Hit: return 0.18f;
                case HitMarkKind.Crit: return 0.28f;
                case HitMarkKind.Weak: return 0.30f;
                case HitMarkKind.Armor: return 0.20f;
                case HitMarkKind.Break: return 0.42f;
                case HitMarkKind.Shield: return 0.26f;
                case HitMarkKind.Kill: return 0.42f;
                case HitMarkKind.BurstKill: return 0.55f;
                default: return 0f;
            }
        }

        /// <summary>How important a marker is: a lesser one never hides a greater one that just appeared.</summary>
        public static int Rank(HitMarkKind k)
        {
            switch (k)
            {
                case HitMarkKind.BurstKill: return 7;
                case HitMarkKind.Kill: return 6;
                case HitMarkKind.Break: return 5;
                case HitMarkKind.Weak: return 4;
                case HitMarkKind.Crit: return 3;
                case HitMarkKind.Armor: return 2;
                case HitMarkKind.Shield: return 1;
                case HitMarkKind.Hit: return 1;
                default: return 0;
            }
        }

        /// <summary>True when a new marker takes the place of the one on screen, which is age seconds old.</summary>
        public static bool Replaces(HitMarkKind now, float age, HitMarkKind next)
        {
            if (next == HitMarkKind.None) return false;
            return now == HitMarkKind.None || Rank(next) >= Rank(now) || age < 0f || age > Life(now) * 0.55f;
        }

        /// <summary>The colour of a marker (a burst kill takes the family's colour instead).</summary>
        public static Color MarkColor(HitMarkKind k)
        {
            switch (k)
            {
                case HitMarkKind.Crit: return new Color(1f, 0.80f, 0.22f);
                case HitMarkKind.Weak: return new Color(1f, 0.52f, 0.10f);
                case HitMarkKind.Armor: return new Color(0.60f, 0.72f, 0.86f);
                case HitMarkKind.Break: return new Color(0.42f, 0.72f, 1f);
                case HitMarkKind.Shield: return new Color(0.64f, 0.66f, 0.70f);
                case HitMarkKind.Kill: return new Color(1f, 0.20f, 0.15f);
                case HitMarkKind.BurstKill: return new Color(1f, 0.55f, 0.95f);
                default: return Color.white;
            }
        }

        /// <summary>A quick start and a soft stop, 0 to 1.</summary>
        public static float EaseOut(float t)
        {
            float u = 1f - Mathf.Clamp01(t);
            return 1f - u * u * u;
        }

        /// <summary>How solid a marker is over its life (0 to 1): full at first, gone at the end.</summary>
        public static float MarkerAlpha(float t)
        {
            return Mathf.Clamp01((1f - Mathf.Clamp01(t)) / 0.45f);
        }

        // ------------------------------------------------------------------ colours

        /// <summary>The bright colour of an element for flashes, tracers and glows.</summary>
        public static Color ElementColor(Element e)
        {
            switch (e)
            {
                case Element.Ember: return new Color(1f, 0.40f, 0.10f);
                case Element.Volt: return new Color(0.26f, 0.94f, 0.92f);
                case Element.Void: return new Color(0.64f, 0.34f, 1f);
                case Element.Frost: return new Color(0.76f, 0.92f, 1f);
                default: return Color.white;
            }
        }

        /// <summary>The colour of a shot: its element, or the crystal's own colour when the gun has none.</summary>
        public static Color ShotColor(Element e, CrystalBehavior b)
        {
            if (e != Element.None) return ElementColor(e);
            Color c = CrystalFocusModels.PaletteOf(b).Active;
            return new Color(c.r, c.g, c.b, 1f);
        }

        // ------------------------------------------------------------------ the muzzle

        /// <summary>Metres across a muzzle star; charged and heavy shots are bigger.</summary>
        public static float FlashSize(CrystalBehavior b, bool charged)
        {
            float s;
            switch (b)
            {
                case CrystalBehavior.PrismThread: s = 0.26f; break;
                case CrystalBehavior.GyreCrescent: s = 0.46f; break;
                case CrystalBehavior.Sunderheart: s = 0.78f; break;
                case CrystalBehavior.MirageChoir: s = 0.54f; break;
                case CrystalBehavior.Mirrorwake: s = 0.64f; break;
                default: s = 0.38f; break;
            }
            return charged ? s * 1.35f : s;
        }

        /// <summary>How strong the light of a muzzle star is.</summary>
        public static float FlashPower(CrystalBehavior b, bool charged)
        {
            return 1.1f + FlashSize(b, charged) * 3.4f;
        }

        /// <summary>How far the light of a muzzle star reaches, in metres.</summary>
        public static float FlashRange(CrystalBehavior b, bool charged)
        {
            return 3.2f + FlashSize(b, charged) * 6f;
        }

        /// <summary>Size of the star over its short life (0 to 1): it bursts out at full size and shrinks.</summary>
        public static float FlashScale(float t)
        {
            if (t >= 1f) return 0f;
            return Mathf.Lerp(1f, 0.38f, Mathf.Clamp01(t));
        }

        /// <summary>Burnt out chips a shot throws; none with reduced effects.</summary>
        public static int ChipCount(CrystalBehavior b, bool charged, bool reduced)
        {
            if (reduced || b == CrystalBehavior.None) return 0;
            int n = b == CrystalBehavior.Sunderheart || b == CrystalBehavior.MirageChoir ? 2 : 1;
            return charged ? n + 1 : n;
        }

        // ------------------------------------------------------------------ marks on surfaces

        /// <summary>
        /// The picture for a surface. The game reports snow as water, so canal says whether the spot is really in the canal;
        /// sand says whether bare ground is desert.
        /// </summary>
        public static GunMark MarkOf(ImpactSurface s, bool canal, bool snow, bool sand)
        {
            switch (s)
            {
                case ImpactSurface.Metal: return GunMark.Metal;
                case ImpactSurface.Glass: return GunMark.Glass;
                case ImpactSurface.Wood: return GunMark.Wood;
                case ImpactSurface.Crystal: return GunMark.Crystal;
                case ImpactSurface.Dirt: return snow ? GunMark.Snow : (sand ? GunMark.Sand : GunMark.Soil);
                case ImpactSurface.Water: return canal || !snow ? GunMark.Water : GunMark.Snow;
                case ImpactSurface.Flesh:
                case ImpactSurface.Shadow: return GunMark.None;
                default: return GunMark.Stone;
            }
        }

        /// <summary>Metres across a mark; roll (0 to 1) varies it.</summary>
        public static float MarkSize(GunMark m, float roll)
        {
            float r = Mathf.Clamp01(roll);
            switch (m)
            {
                case GunMark.Metal: return Mathf.Lerp(0.12f, 0.17f, r);
                case GunMark.Glass: return Mathf.Lerp(0.38f, 0.56f, r);
                case GunMark.Wood: return Mathf.Lerp(0.17f, 0.25f, r);
                case GunMark.Soil: return Mathf.Lerp(0.26f, 0.38f, r);
                case GunMark.Sand: return Mathf.Lerp(0.32f, 0.46f, r);
                case GunMark.Snow: return Mathf.Lerp(0.30f, 0.44f, r);
                case GunMark.Water: return Mathf.Lerp(0.9f, 1.2f, r);
                case GunMark.Crystal: return Mathf.Lerp(0.20f, 0.30f, r);
                case GunMark.Scorch: return 1f;
                default: return Mathf.Lerp(0.18f, 0.27f, r);
            }
        }

        /// <summary>Seconds a mark of this kind stays.</summary>
        public static float LifeOf(GunMark m)
        {
            return m == GunMark.None ? 0f : (m == GunMark.Water ? WaterLife : MarkLife);
        }

        /// <summary>How solid a mark is at an age: full until the last seconds, then it fades to nothing.</summary>
        public static float MarkAlpha(GunMark m, float age)
        {
            float life = LifeOf(m);
            if (life <= 0f || age >= life) return 0f;
            float fade = m == GunMark.Water ? life : MarkFade;
            return Mathf.Clamp01((life - age) / fade);
        }

        /// <summary>Metres a mark floats above its surface. Neighbours in the pool differ, so two marks on one spot never flicker.</summary>
        public static float MarkLift(int index)
        {
            return 0.009f + 0.0016f * (Mathf.Abs(index) % 8);
        }

        /// <summary>The surface a material's name points to (Concrete when the name says nothing).</summary>
        public static ImpactSurface SurfaceByName(string name)
        {
            if (string.IsNullOrEmpty(name)) return ImpactSurface.Concrete;
            string s = name.ToLowerInvariant();
            if (s.Contains("glass") || s.Contains("window") || s.Contains("storefront")) return ImpactSurface.Glass;
            if (s.Contains("wood") || s.Contains("timber") || s.Contains("plank") || s.Contains("bark") || s.Contains("trunk") || s.Contains("palm")
                || s.Contains("crate") || s.Contains("door") || s.Contains("bench")) return ImpactSurface.Wood;
            if (s.Contains("crystal") || s.Contains("quartz") || s.Contains("gem")) return ImpactSurface.Crystal;
            if (s.Contains("metal") || s.Contains("steel") || s.Contains("iron") || s.Contains("brass") || s.Contains("bronze") || s.Contains("copper")
                || s.Contains("chrome") || s.Contains("container") || s.Contains("pipe")) return ImpactSurface.Metal;
            return ImpactSurface.Concrete;
        }

        // ------------------------------------------------------------------ armour

        /// <summary>True when a plate or part is weak enough to show cracks but still holds.</summary>
        public static bool Cracked(float hp, float max)
        {
            return max > 0f && hp > 0.01f && hp <= max * CrackShare;
        }

        /// <summary>Chunks a broken piece falls into: three for big ones, two for small ones or with reduced effects.</summary>
        public static int ChunkCount(float size, bool reduced)
        {
            return reduced || size < 0.12f ? 2 : 3;
        }

        // ------------------------------------------------------------------ sound

        /// <summary>How a maker tunes the shot: below 1 is deeper.</summary>
        public static float MakerPitch(LootMaker m)
        {
            switch (m)
            {
                case LootMaker.Saltglass: return 1.07f;
                case LootMaker.Brassjaw: return 0.84f;
                case LootMaker.Veyra: return 1.02f;
                case LootMaker.Cinderline: return 1.12f;
                case LootMaker.Dunehold: return 0.93f;
                default: return 0.98f;
            }
        }

        /// <summary>How loud the tail of a shot is: heavy shots roll away further.</summary>
        public static float TailVolume(CrystalBehavior b, bool charged)
        {
            return Mathf.Clamp(0.12f + FlashSize(b, charged) * 0.26f, 0.12f, 0.42f);
        }
    }
}
