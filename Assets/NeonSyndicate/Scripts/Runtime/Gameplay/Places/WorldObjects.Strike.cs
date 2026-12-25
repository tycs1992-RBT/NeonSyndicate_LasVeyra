using System;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// How a strike reaches the things of the world: a swing takes what stands within its reach, a far move, a special and a
    /// power fly along a line and take the first thing of their family on it. What is right opens, what is wrong gives a dull
    /// knock and shows the crystal it wants. Nothing here runs unless he strikes.
    /// </summary>
    public sealed partial class WorldObjects
    {
        /// <summary>One thing takes a hit at most every so often: a swing that comes as an area and as a touch counts once.</summary>
        private const float OneHit = 0.18f, SignSeconds = 1.5f, CastSpeed = 45f;

        /// <summary>A blow that is on its way to a thing.</summary>
        private struct Blow
        {
            public WorldThing Thing;
            public WarFamily Family;
            public Vector3 At;
            public float Due, Reach;
            public bool Wrong;
        }

        private readonly Blow[] _blows = new Blow[12];

        // ================================================================== what comes in

        /// <summary>
        /// A strike or a power of a family lands at a point. The nearest shut thing of that family within reach (plus its own
        /// size) opens; urns and nodes in reach are all hit; when nothing there wants this family the nearest one says so.
        /// </summary>
        public void Strike(WarFamily family, Vector3 at, float reach)
        {
            WorldThing right = null, wrong = null;
            float best = float.MaxValue, least = float.MaxValue;
            for (int i = 0; i < _bodies.Count; i++)
            {
                WorldThing t = _bodies[i].Of;
                if (t == null || !Answers(t)) continue;
                float gap = WorldObjectTable.Gap(t.Now, WorldObjectLook.Size(t.Kind), at);
                if (gap > reach) continue;
                if (WorldObjectTable.AnyHit(t.Kind)) { Hit(t, family, at, reach); continue; }
                WarFamily needs;
                if (!WorldObjectTable.Needs(t.Spot, out needs)) continue;
                if (needs == family) { if (gap < best) { best = gap; right = t; } }
                else if (!t.Open && gap < least) { least = gap; wrong = t; }
            }
            if (right != null) Hit(right, family, at, reach);
            else if (wrong != null) Refuse(wrong);
        }

        /// <summary>A gauntlet struck. Close hits work at once, far ones when what he threw arrives.</summary>
        private void OnSwung(ArmKind kind, GauntletHit hit, Vector3 at, float reach)
        {
            PlayerController p = Game.Player;
            if (p == null || p.InVehicle) return;
            WarFamily f = GauntletRules.Family(kind);
            bool far = hit == GauntletHit.Far || hit == GauntletHit.Special;
            // A Void strike at a ring high above him pulls him up to it. In a fight only the far move does, so no blow throws him about.
            if (f == WarFamily.Void && (hit == GauntletHit.Far || !CombatDirector.InCombat) && Reel(p)) return;
            if (far) Fly(f, p.ChestPosition, at, reach, FarSpeed(kind, hit == GauntletHit.Special));
            else Strike(f, at, reach);
        }

        /// <summary>A power was cast.</summary>
        private void OnCast(WarFamily family, Vector3 at, float reach)
        {
            PlayerController p = Game.Player;
            if (p == null) return;
            if (family == WarFamily.Void && !p.InVehicle && Reel(p)) return;
            Fly(family, p.ChestPosition, at, reach, CastSpeed);
        }

        /// <summary>
        /// Something of a width flies from a point to another. What it lands on is struck when it gets there, else the first thing of
        /// its family on the line; without one the other thing there says what it wants. Walls between them count.
        /// </summary>
        private void Fly(WarFamily family, Vector3 from, Vector3 to, float width, float speed)
        {
            WorldThing right = null, wrong = null;
            float best = 2f, least = 2f, bestAt = 1f, leastAt = 1f, long_ = Vector3.Distance(from, to);
            for (int i = 0; i < _bodies.Count; i++)
            {
                WorldThing t = _bodies[i].Of;
                if (t == null || !Answers(t)) continue;
                float meets = WorldObjectTable.Meets(t.Now, WorldObjectLook.Size(t.Kind), from, to, width);
                if (meets < 0f) continue;
                if (WorldObjectTable.AnyHit(t.Kind)) { if (Free(from, t)) Send(t, family, Vector3.Lerp(from, to, meets), width, meets * long_ / speed, false); continue; }
                WarFamily needs;
                if (!WorldObjectTable.Needs(t.Spot, out needs)) continue;
                float order = WorldObjectTable.Order(WorldObjectTable.Gap(t.Now, WorldObjectLook.Size(t.Kind), to), width, meets);
                if (needs == family) { if (order < best && Free(from, t)) { best = order; bestAt = meets; right = t; } }
                else if (!t.Open && order < least && Free(from, t)) { least = order; leastAt = meets; wrong = t; }
            }
            if (right != null) Send(right, family, Vector3.Lerp(from, to, bestAt), width, bestAt * long_ / speed, false);
            else if (wrong != null) Send(wrong, family, Vector3.Lerp(from, to, leastAt), width, leastAt * long_ / speed, true);
        }

        /// <summary>True for a thing a strike still means something to: a shut one, and the two that can be called again and again.</summary>
        private static bool Answers(WorldThing t) { return !t.Open || t.Kind == ObjKind.AnchorRing || t.Kind == ObjKind.PullSlab; }

        /// <summary>True when no wall stands between a point and a thing (its own stone and what stands right before it do not count).</summary>
        private static bool Free(Vector3 from, WorldThing t)
        {
            Vector3 to = t.Middle;
            RaycastHit wall;
            if (!Physics.Linecast(from, to, out wall, Layers.WorldMask, QueryTriggerInteraction.Ignore)) return true;
            WorldObject body = wall.collider.GetComponentInParent<WorldObject>();
            if (body != null && body.Of == t) return true;
            Vector3 size = WorldObjectLook.Size(t.Kind);
            return Vector3.Distance(wall.point, to) < Mathf.Max(size.x, size.z) * 0.5f + 0.8f;
        }

        private void Send(WorldThing t, WarFamily family, Vector3 at, float reach, float after, bool wrong)
        {
            if (after < 0.03f) { if (wrong) Refuse(t); else Hit(t, family, at, reach); return; }
            for (int i = 0; i < _blows.Length; i++)
            {
                if (_blows[i].Thing != null) continue;
                _blows[i] = new Blow { Thing = t, Family = family, At = at, Reach = reach, Due = Time.time + after, Wrong = wrong };
                return;
            }
            // Twelve on their way at once is a storm of blows: this one lands now.
            if (!wrong) Hit(t, family, at, reach);
        }

        private void TickBlows()
        {
            float now = Time.time;
            for (int i = 0; i < _blows.Length; i++)
            {
                WorldThing t = _blows[i].Thing;
                if (t == null || now < _blows[i].Due) continue;
                Blow b = _blows[i];
                _blows[i].Thing = null;
                if (t.Body == null || !Answers(t)) continue;
                if (b.Wrong) Refuse(t);
                else Hit(t, b.Family, b.At, b.Reach);
            }
        }

        private void ClearBlows() { for (int i = 0; i < _blows.Length; i++) _blows[i].Thing = null; }

        /// <summary>A bullet, a fist, a blast or a power touched the solid body of a thing. Bullets break urns and dig nodes; only a crystal opens the rest.</summary>
        internal void Hurt(WorldThing t, DamageInfo info)
        {
            if (!info.FromPlayer || !Game.IsPlaying || info.Type == DamageType.Fall || !Answers(t)) return;
            if (WorldObjectTable.AnyHit(t.Kind))
            {
                bool hand = info.Type == DamageType.Melee && Act.Bare;
                Hit(t, info.HasFamily ? info.Family : hand ? GauntletRules.Family(Gauntlets.Main) : t.Spot.Family, info.Point, 0.3f);
                return;
            }
            WarFamily needs;
            if (!info.HasFamily || info.Type == DamageType.Bullet || !WorldObjectTable.Needs(t.Spot, out needs)) return;
            if (needs == info.Family) Hit(t, info.Family, info.Point, 0.3f);
        }

        // ================================================================== what it does

        /// <summary>A strike of the right family (or any strike where any counts) lands on a thing.</summary>
        private void Hit(WorldThing t, WarFamily family, Vector3 at, float reach)
        {
            float now = Time.time;
            if (now < t.Again) return;
            t.Again = now + OneHit;
            WorldThing by = t.HeldBy;
            if (by != null) { Refuse(by); return; }
            Tell(Struck, t.Spot);
            switch (t.Kind)
            {
                case ObjKind.Node:
                    t.Step++;
                    BattleFx.Shards(t.Spot.Family, t.Middle, Vector3.up, 3f, 1f, 0.08f, 0.6f, 6);
                    if (t.Step < WorldObjectTable.NodeHits) { ObjectSounds.Dig(t.Spot.Family, t.Middle, t.Step - 1); return; }
                    Open(t, family);
                    return;
                case ObjKind.ChainPosts: LightPosts(t, at, reach); return;
                case ObjKind.Prism: Turn(t); return;
                case ObjKind.BridgeSeed: Grow(t); return;
                case ObjKind.PullSlab: Call(t, family); return;
                case ObjKind.AnchorRing:
                    if (Game.Player != null) Reel(Game.Player, t);
                    return;
                default: Open(t, family); return;
            }
        }

        /// <summary>The wrong crystal: a dull knock, and the right one shows over the thing, or over the lock that holds it.</summary>
        private void Refuse(WorldThing t)
        {
            WorldThing by = t.HeldBy;
            if (by != null) t = by;
            WarFamily needs;
            if (!WorldObjectTable.Needs(t.Spot, out needs)) return;
            float now = Time.time;
            bool fresh = now > t.SignUntil - SignSeconds + 0.5f;
            t.Sign = needs;
            t.SignUntil = now + SignSeconds;
            if (!fresh) return;
            ObjectSounds.Refuse(t.Kind, needs, t.Middle);
            BattleFx.Motes(needs, t.Middle, Vector3.up, 1.2f, 0.8f, 0.06f, 0.5f, 4);
        }

        /// <summary>A thing opens: kept in the save, shown, paid and told.</summary>
        private void Open(WorldThing t, WarFamily by)
        {
            if (t.Open) return;
            t.Open = true;
            t.SignUntil = 0f;
            BattleSave book = PlaceSystem.Book;
            // A grown bridge wilts again; only the third one stays.
            if (t.Kind != ObjKind.BridgeSeed || t.Step >= WorldObjectTable.BridgeForGood) WorldObjectTable.Write(book.ObjOpen, t.Bit, true);
            _opened[(int)t.Kind]++;
            _marksDirty = true;
            WarFamily own;
            if (WorldObjectTable.Needs(t.Spot, out own)) book.PlaceTaught = WorldObjectTable.Teach(book.PlaceTaught, own);
            WorldObject body = t.Body;
            if (body != null && body.Look != null)
            {
                WorldObjectLook.Open(body.Look, body.LookKind, body.LookFamily);
                body.SolidsAt = Time.time + 0.45f;
            }
            if (t.Kind == ObjKind.Node)
            {
                book.NodesCut++;
                Artifacts.Told("NodesCut", book.NodesCut);
            }
            if (t.To != null && WorldObjectTable.Holds(t.Kind))
            {
                if (t.Kind == ObjKind.HollowBoulder && t.To.Kind == ObjKind.Node) Show(t.To, true);
                else ObjectSounds.Link(t.Spot.Family, t.Middle, t.To.Middle);
                _poll = 0f;
            }
            try { Pay(t, by); } catch (Exception e) { Log.Exception(LogPrefix + "Paying for " + t.Kind, e); }
            Tell(Opened, t.Spot);
        }

        private void Pay(WorldThing t, WarFamily by)
        {
            // A boulder with a node inside pays with the node.
            if (t.Kind == ObjKind.HollowBoulder && t.To != null) return;
            bool caged = false;
            for (WorldThing l = t.Lock; l != null; l = l.NextLock) caged |= l.Kind == ObjKind.IcePlug || l.Kind == ObjKind.LightCage;
            ObjPay pay = WorldObjectTable.Pays(t.Kind, t.Spot.Id, GauntletRules.Beats(by) == t.Spot.Family, caged);
            if (t.Kind == ObjKind.Node && Artifacts.Worn == HarvestSickle) pay.Crystals++;
            if (pay.Crystals > 0)
            {
                FamilyCrystals.Give(t.Spot.Family, pay.Crystals + (t.Kind == ObjKind.Node ? RelicMods.MoreCrystals : 0));
                BattleFx.Glint(t.Middle, t.Spot.Family, 1.4f, 5f, 0.3f);
            }
            if (pay.Coins > 0 && Game.Economy != null) Game.Economy.Earn(pay.Coins, WorldObjectTable.Name(t.Kind));
            if (pay.Chunks > 0 && Game.Materials != null) Game.Materials.Add("shard_chunk", pay.Chunks, true);
            if (pay.Gear) GiveGear(t);
            if (t.Spot.Id == WorldObjectPlanner.Deepcoil) Artifacts.Grant(DeepcoilScale);
        }

        /// <summary>The number of the Artifact that lies in a chest of the open world (behind the cracked wall over the Underheart), and of the one that gives a crystal more for each node.</summary>
        private const int DeepcoilScale = 10, HarvestSickle = 9;

        /// <summary>A piece of gear of his own strength, the same one for the same chest at the same level.</summary>
        private static void GiveGear(WorldThing t)
        {
            GearSystem gear = Game.Gear;
            if (gear == null) { FamilyCrystals.Give(t.Spot.Family, 10); return; }
            GRand r = new GRand(t.Spot.Id * 6151 + gear.CurrentPower * 31 + 5);
            int tier = GearScore.Tier, set = r.Chance(0.25f) ? r.Range(0, GearSystem.SetNames.Length) : -1;
            Rarity rarity = r.Chance(0.12f + 0.03f * tier) ? Rarity.Epic : Rarity.Rare;
            int power = gear.CurrentPower + 1 + GearScoreRules.GearPowerBonus(tier);
            GearItem it = GearSystem.GenerateSeeded((GearSlot)r.Range(0, GearSystem.SlotCount), rarity, power, r.Range(1, int.MaxValue), null, Element.None, set);
            gear.AdoptUid(it);
            if (gear.FreeSpace > 0) gear.Add(it, true);
            else gear.SpawnDrop(t.Spot.At + MathUtil.DirFromYaw(t.Spot.Yaw) * 1.4f, it, WeaponId.Count);
        }

        // ================================================================== the far moves and the powers

        /// <summary>How far a far move of a form reaches.</summary>
        private static float ReachOf(ArmKind k)
        {
            switch (k)
            {
                case ArmKind.Ember: return ArmRules.WaveRange;
                case ArmKind.Storm: return ArmRules.BoltRange;
                case ArmKind.Void: return ArmRules.LungeLength;
                case ArmKind.Glass: return ArmRules.DiscRange;
                default: return FormMoveRules.Of(k).Reach;
            }
        }

        /// <summary>
        /// Where the far move or the special of a gauntlet ends when nothing stands in its way, for BattleHooks.Swung. What is
        /// shot or thrown goes where he aims, what runs along the ground goes where he faces, an all round special stays with him.
        /// </summary>
        public static Vector3 FarEnd(PlayerController p, ArmKind k, bool special)
        {
            Vector3 chest = p.ChestPosition, ahead = p.transform.forward;
            if (special)
            {
                HandSpecial row = SpecialRules.Of(k);
                return row.Half > 170f ? chest : chest + ahead * row.Reach;
            }
            Vector3 aim = p.AimPoint - chest;
            bool shot = k == ArmKind.Storm || k == ArmKind.GlassBow || k == ArmKind.StormSpear || k == ArmKind.VoidHook;
            return chest + (shot && aim.sqrMagnitude > 1f ? aim.normalized : ahead) * ReachOf(k);
        }

        /// <summary>How wide the far move or the special of a gauntlet is, for BattleHooks.Swung.</summary>
        public static float FarReach(ArmKind k, bool special)
        {
            if (special)
            {
                HandSpecial row = SpecialRules.Of(k);
                return row.Half > 170f ? row.Reach : 1.8f;
            }
            return k == ArmKind.Storm || k == ArmKind.GlassBow || k == ArmKind.StormSpear || k == ArmKind.VoidHook ? 0.7f : 1.5f;
        }

        /// <summary>How fast it gets there, in metres a second.</summary>
        private static float FarSpeed(ArmKind k, bool special)
        {
            if (special) return 30f;
            switch (k)
            {
                case ArmKind.Storm: return 400f;
                case ArmKind.Ember: return ArmRules.WaveSpeed;
                case ArmKind.Glass: return ArmRules.DiscSpeed;
                case ArmKind.GlassBow: return FormMoveRules.ArrowSpeed;
                case ArmKind.StormSpear: return FormMoveRules.SpearSpeed;
                case ArmKind.VoidHook: return FormMoveRules.HookSpeed;
                case ArmKind.VoidScythe: return FormMoveRules.CrescentSpeed;
                default: return 24f;
            }
        }

        /// <summary>Where a power goes: at what he aims at when it attacks, else round himself.</summary>
        public static Vector3 CastPoint(int power, PlayerController p)
        {
            if (p == null) return Vector3.zero;
            PowerKind k = CrystalPowerRules.KindOf(power);
            Vector3 chest = p.ChestPosition, aim = p.AimPoint - chest;
            if (k != PowerKind.Fast && k != PowerKind.Heavy) return chest;
            return aim.sqrMagnitude < 1f ? chest + p.transform.forward * 3f : chest + Vector3.ClampMagnitude(aim, CastFar);
        }

        /// <summary>How wide a power is for the things of the world.</summary>
        public static float CastReach(int power)
        {
            PowerKind k = CrystalPowerRules.KindOf(power);
            return k == PowerKind.Heavy ? 3.5f : k == PowerKind.Fast ? 1.4f : 3f;
        }

        private const float CastFar = 30f;

        /// <summary>
        /// True when a power that found no enemy still has a thing of the world to work on: one that wants its family, on the way
        /// to what he aims at. The power then goes, costs what it costs, and opens the thing.
        /// </summary>
        public static bool CastOpens(int power, PlayerController p)
        {
            WorldObjects me = Instance;
            if (me == null || p == null || p.InVehicle) return false;
            WarFamily family = CrystalPowerRules.FamilyOf(power);
            Vector3 from = p.ChestPosition, to = CastPoint(power, p);
            if (family == WarFamily.Void && me.Aimed(p) != null) return true;
            for (int i = 0; i < me._bodies.Count; i++)
            {
                WorldThing t = me._bodies[i].Of;
                WarFamily needs;
                if (t == null || !Answers(t) || !WorldObjectTable.Needs(t.Spot, out needs) || needs != family) continue;
                if (WorldObjectTable.Meets(t.Now, WorldObjectLook.Size(t.Kind), from, to, CastReach(power)) >= 0f && Free(from, t)) return true;
            }
            return PlaceSystem.CastOpens(family, from, to, CastReach(power));
        }
    }
}
