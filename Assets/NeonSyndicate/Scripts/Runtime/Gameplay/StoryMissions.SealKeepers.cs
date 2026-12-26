using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// Glass Saints (m07): Officer Valez holds the ward open for six minutes. Behind it stand three Seal Keepers, crystal
    /// thralls that shield the Warden's hunters. Each one lets nothing through but one hand move, and its body shows which:
    /// the stone one cracks under the ground pound, the drifting one under the shard volley (or its own bolt thrown back),
    /// the glass one under the clap or the twin beam. No checkpoints, as before.
    /// </summary>
    public static partial class StoryMissions
    {
        private static readonly District[] KeeperDistricts = { District.LasVeyraCore, District.GlassHeights, District.MirageStrip };
        private static readonly int[] KeeperSalts = { 7, 21, 12 };

        /// <summary>Where the three Seal Keepers stand (0 stone, 1 drifting, 2 glass).</summary>
        public static Vector3 KeeperSpot(int i)
        {
            i = Mathf.Clamp(i, 0, 2);
            return MissionManager.WalkPointIn(KeeperDistricts[i], KeeperSalts[i]);
        }

        private static IEnumerator M07(MissionContext c)
        {
            yield return c.Talk("Officer Valez", "I investigate. That is the job. And what I found is that the Warden's hunters walk out of every cell I put them in.",
                "Officer Valez", "Three Seal Keepers stand behind the ward and sign them free. Crystal thralls. Blades slide off them, bolts too. I tried. I have the bruises.",
                "Malik", "Then what breaks them?",
                "Officer Valez", "Each one wears a hand on its body. Give it that hand and nothing else. I can hold the ward open six minutes, then I never knew you.");
            c.M.CrimesIgnored = true;
            if (Game.Wanted != null) Game.Wanted.ClearAll();
            StoryHands.CheckKit(c.Def.Id);
            HandWatch watch = new HandWatch();
            List<NpcController> keepers = new List<NpcController>();
            List<SealKeeper> seals = new List<SealKeeper>();
            GangDef jury = Gangs.Get(6);
            for (int i = 0; i < 3; i++)
            {
                KeeperKind kind = (KeeperKind)i;
                Vector3 spot = KeeperSpot(i);
                NpcController keeper = c.Enemy(spot, WeaponId.Fists, KeeperLook(kind), 180f);
                keeper.DisplayName = StoryHandRules.KeeperName(kind);
                // A giant of its stone: the whole body grows from the feet, and what is measured from its height grows with it.
                float grow = StoryHandRules.KeeperGrow(kind, KeeperLook(kind).Height);
                keeper.transform.localScale = Vector3.one * grow;
                keeper.BodyHeight *= grow;
                keeper.FightAs(kind == KeeperKind.Stone ? CrewKind.Warder : kind == KeeperKind.Floating ? CrewKind.Caster : CrewKind.Striker, KeeperFamily(kind), 0);
                keeper.GuardAt(keeper.transform.position);
                seals.Add(SealKeeper.Put(keeper, kind, watch));
                keepers.Add(keeper);
                for (int g = 0; g < 2; g++)
                {
                    NpcController guard = c.Enemy(OpenGround(c, spot + new Vector3(g * 4f - 2f, 0f, 3f), spot), WeaponId.Fists, Gangs.Look(jury, new System.Random(100 + i * 3 + g)), 100f);
                    guard.DisplayName = "Glass Jury thrall";
                    guard.GuardAt(guard.transform.position);
                    guard.SetState(NpcState.Idle);
                }
            }
            c.Timer(StoryHandRules.WardWindow, "THE WARD IS OPEN", "The ward closed again. The Seal Keepers stand.");
            c.WaitsKill(keepers);
            List<Blip> blips = new List<Blip>();
            for (int i = 0; i < keepers.Count; i++) blips.Add(c.BlipOn(keepers[i].transform, StoryHandRules.Tint(StoryHandRules.Shown((KeeperKind)i)), keepers[i].DisplayName, BlipKind.Enemy));
            while (true)
            {
                watch.Tick();
                int alive = 0, nearest = -1;
                float best = float.MaxValue;
                for (int i = 0; i < keepers.Count; i++)
                {
                    NpcController n = keepers[i];
                    if (n == null || n.IsDead)
                    {
                        if (blips[i] != null) { c.RemoveBlip(blips[i]); blips[i] = null; }
                    if (n != null && seals[i] != null) seals[i].Gone();
                        continue;
                    }
                    alive++;
                    if (seals[i] != null) seals[i].Watch();
                    float d = MathUtil.FlatDistance(n.transform.position, Game.PlayerPosition);
                    if (d < best) { best = d; nearest = i; }
                }
                if (Game.Hud != null) Game.Hud.SetCounter("Seal Keepers", keepers.Count - alive, keepers.Count);
                if (alive == 0) break;
                c.Target(keepers[nearest].transform.position);
                c.Objective(StoryHandRules.KeeperName((KeeperKind)nearest) + ": " + StoryHands.How(StoryHandRules.Shown((KeeperKind)nearest)));
                yield return null;
            }
            if (Game.Hud != null) Game.Hud.ClearCounter();
            c.ClearTarget();
            c.Objective("");
            c.ClearTimer();
            c.M.CrimesIgnored = false;
            yield return c.Talk("Officer Valez (phone)", "Three seals gone. Every hunter they signed free is back on my list, and this time the cell holds.",
                "Officer Valez (phone)", "The ward is shut. I saw nothing, you broke nothing. Nice hands, though.");
            StoryHands.Pay(c.Def.Id, 907);
        }

        private static WarFamily KeeperFamily(KeeperKind kind)
        {
            return kind == KeeperKind.Stone ? WarFamily.Ember : kind == KeeperKind.Floating ? WarFamily.Storm : WarFamily.Glass;
        }

        private static Appearance KeeperLook(KeeperKind kind)
        {
            Appearance a = Appearance.Random(new System.Random(90 + (int)kind));
            // A thrall of dark stone: the darkest skin, everything it wears near black, no jacket.
            a.Skin = 5;
            a.ShirtRow = 1; a.Shirt = 0; a.PantsRow = 1; a.Pants = 0; a.ShoesRow = 1; a.Shoes = 0;
            a.Jacket = false; a.LongSleeves = true; a.Glasses = false; a.Female = false;
            a.Headwear = Headwear.None;
            a.Beard = false;
            if (kind == KeeperKind.Stone) { a.Bulk = 1.8f; a.Height = 1.16f; }
            else if (kind == KeeperKind.Floating) { a.Bulk = 1.1f; a.Height = 1.16f; }
            else { a.Bulk = 1.2f; a.Height = 1.18f; }
            return a;
        }
    }

    /// <summary>
    /// The seal of a Seal Keeper: it lets nothing through but hits that follow the one hand move of its kind. Three such
    /// hand moves crack it, the third shatters seal and Keeper. The plates around the body and the hand over its head show it.
    /// </summary>
    public sealed class SealKeeper : IDamageFilter, IStoryWalkThing
    {
        private readonly NpcController _owner;
        private readonly KeeperKind _kind;
        private readonly HandWatch _watch;
        private readonly IDamageFilter _inner;
        private readonly WardLook _look;
        private readonly KeeperBody _body;
        private readonly SealDisc _disc;
        private readonly List<GameObject> _signs = new List<GameObject>();
        private float _share = 1f, _crackAt = -9f, _countedAt = -99f;
        private bool _open;

        /// <summary>How whole the seal is, 1 to 0.</summary>
        public float Share { get { return _share; } }

        private SealKeeper(NpcController owner, KeeperKind kind, HandWatch watch)
        {
            _owner = owner;
            _kind = kind;
            _watch = watch;
            _inner = owner.Health.Filter;
            WarFamily f = owner.CrewFamily;
            _look = BattleFx.Ward(owner, f);
            _look.Set(1f);
            _body = KeeperBody.Put(owner, kind);
            _body.Grow = owner.transform.localScale.y;
            // The seal disc behind the head carries the hand sign and the three rings.
            float scale = Mathf.Max(0.01f, owner.transform.localScale.y);
            float tall = Mathf.Max(1.7f, owner.BodyHeight / scale);
            _disc = SealDisc.Put(owner.transform, new Vector3(0f, tall + 0.2f + (kind == KeeperKind.Floating ? KeeperBody.Float / scale : 0f), -0.42f), 0.9f, f, kind);
        }

        /// <summary>Seals a Keeper. Fire and every other filter of the body stay behind the seal.</summary>
        public static SealKeeper Put(NpcController owner, KeeperKind kind, HandWatch watch)
        {
            SealKeeper s = new SealKeeper(owner, kind, watch);
            owner.Health.Filter = s;
            owner.Health.FilterBurns = true;
            return s;
        }

        /// <summary>The seal of this body, or null.</summary>
        public static SealKeeper Of(CharacterBase who)
        {
            return who != null && who.Health != null ? who.Health.Filter as SealKeeper : null;
        }

        /// <summary>A crystal bolt he caught and threw back struck this Keeper: it cracks the drifting one like a volley.</summary>
        public void ThrownBolt(Vector3 at)
        {
            if (_kind != KeeperKind.Floating || _open || _owner == null || _owner.IsDead || Game.Player == null || !Crack(at, -99f)) return;
            // The last third went to his own bolt: he falls as he would to a volley.
            Fall(at);
        }

        /// <summary>
        /// Asked every frame: he clapped or came down on the ground close to this Keeper and in front of it. That counts even
        /// when the wave of the move ends a step before the crystal.
        /// </summary>
        public void Watch()
        {
            if (_open || _owner == null || _owner.IsDead || Game.Player == null) return;
            HandMove move = StoryHandRules.Shown(_kind);
            if (_kind == KeeperKind.Floating || !_watch.Did(move)) return;
            Vector3 way = MathUtil.Flat(_owner.transform.position - Game.PlayerPosition);
            if (!StoryHandRules.CloseMoveCounts(move, way.magnitude, Vector3.Dot(way.normalized, Game.Player.transform.forward)) || !Crack(_owner.ChestPosition, _watch.DoneAt(move))) return;
            Fall(_owner.ChestPosition);
        }

        private void Fall(Vector3 at)
        {
            DamageInfo end = DamageInfo.Make(_owner.Health.Health + _owner.Health.Armor + 1000f, at, Vector3.up, Game.Player.gameObject, DamageType.Power);
            end.Flags |= DamageFlags.Unblockable;
            _owner.Health.TakeDamage(end);
        }

        /// <summary>The Keeper is dead: its body goes and big pieces of crystal burst out (asked once by the mission).</summary>
        public void Gone()
        {
            if (_body != null) _body.Burst();
        }

        public void WalkBreak()
        {
            _open = true;
            _share = 0f;
            Shatter();
        }

        public bool FilterDamage(ref DamageInfo info)
        {
            if (_open) return true;
            if (_owner == null || !info.FromPlayer || info.Amount <= 0f) return false;
            bool right = _kind == KeeperKind.Floating && info.Crew;
            float far = MathUtil.FlatDistance(_owner.transform.position, Game.PlayerPosition), doneAt = -99f;
            for (int m = 0; m < HandMoveRules.Moves && !right; m++)
            {
                HandMove move = (HandMove)m;
                if (!StoryHandRules.Opens(_kind, move) || far > StoryHandRules.KeeperReachOf(_kind, move)) continue;
                doneAt = _watch.DoneAt(move);
                right = StoryHandRules.StillCounts(move, Time.time, doneAt, _countedAt);
            }
            if (!right)
            {
                // The rest of the hit that has just cracked it makes no dull sound of its own.
                if (Time.time - _crackAt < 0.7f) return false;
                _look.Hit(info.Point);
                BattleSounds.Play(BattleSounds.Clip.WardHit, _owner.CrewFamily, info.Point, 0.5f, 0.8f);
                return false;
            }
            if (!Crack(info.Point, doneAt)) return false;
            info.Amount = _owner.Health.Health + _owner.Health.Armor + 1000f;
            info.Flags |= DamageFlags.Unblockable;
            return true;
        }

        /// <summary>One right hand move, done at this time: a third of the seal goes. True when it shattered.</summary>
        private bool Crack(Vector3 at, float doneAt)
        {
            if (_open) return true;
            if (Time.time - _crackAt < 0.45f) return false;
            _crackAt = Time.time;
            _countedAt = Mathf.Max(_countedAt, doneAt);
            _share -= StoryHandRules.KeeperShare;
            bool calm = Game.CrystalCombat != null && Game.CrystalCombat.ReducedEffects;
            BattleFx.Impact(at, Vector3.up, StoryHands.Mine(), _share > 0f ? 0.6f : 1.1f);
            CombatDirector.HitStop(calm ? 0.02f : 0.06f);
            Pad.Rumble(0.6f, 0.6f, 0.14f);
            if (_share > 0f)
            {
                _look.Set(Mathf.Clamp01(_share));
                _look.Hit(at);
                if (_body != null) _body.BreakTo(_share);
                if (_disc != null) { _disc.BreakRing(); _disc.Flash(); }
                BattleSounds.Play(BattleSounds.Clip.WardHit, _owner.CrewFamily, at, 0.8f, 1.3f);
                return false;
            }
            _open = true;
            Shatter();
            if (Game.Cam != null) Game.Cam.Shake(calm ? 0.15f : 0.35f);
            return true;
        }

        private void Shatter()
        {
            _look.Break();
            if (_disc != null) _disc.Burst();
            for (int i = 0; i < _signs.Count; i++) if (_signs[i] != null) Object.Destroy(_signs[i]);
            _signs.Clear();
            if (_owner != null) BattleSounds.Play(BattleSounds.Clip.WardBreak, _owner.CrewFamily, _owner.ChestPosition, 0.9f, 1f);
        }
    }
}
