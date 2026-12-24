using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// The end of a boss: 0.8 seconds of slow motion with the camera a little closer, the body breaks into crystals of its
    /// family, what it dropped falls out of it in an arc, and a card lists what was won. The rewards themselves are given by
    /// the systems that always gave them; this only shows them.
    /// </summary>
    public sealed partial class BossShow
    {
        /// <summary>Seconds a drop flies from the boss to the ground.</summary>
        private const float FlySeconds = 0.8f;
        /// <summary>Real seconds after the last blow in which something that appears near the boss is its reward.</summary>
        private const float DropWindow = 1.3f;
        private const int MostRows = 8;

        private sealed class Blow
        {
            public BossEntry Entry;
            public string Name;
            public Transform Body;
            public UnderBossFight Under;
            public Vector3 Feet;
            public float Tall, Wide, Age, Landed = -1f;
            public bool Broke, Carded, Hide;
            public readonly HashSet<Transform> Known = new HashSet<Transform>();
            public readonly List<BossDrop> Drops = new List<BossDrop>();
        }

        private Blow _blow;
        private readonly List<BossDrop> _fresh = new List<BossDrop>();
        private readonly List<int> _stock = new List<int>();
        private int _money, _lumen;
        private float _stockAt;

        // ================================================================== what the player had before

        private void TakeSnapshot()
        {
            _stockAt = _clock + 0.5f;
            _money = Game.Economy != null ? Game.Economy.Money : 0;
            _lumen = Game.Progress != null ? Game.Progress.Lumen : 0;
            _stock.Clear();
            if (Game.Materials == null) return;
            for (int i = 0; i < MaterialDb.All.Length; i++) _stock.Add(Game.Materials.Count(MaterialDb.All[i].Id));
        }

        // A burning boss can fall without a last hit, so the numbers are read again while it is nearly beaten.
        private void RefreshSnapshot()
        {
            if (_clock >= _stockAt) TakeSnapshot();
        }

        private void OnHurt(DamageInfo info)
        {
            // The hit that ends the fight is reported just before the death: nothing has been given yet.
            if (_fight != null && _fight.Health != null && _fight.Health.Health <= 0f) TakeSnapshot();
            _crystal.Struck(info);
        }

        // ================================================================== the last blow

        private void OnDied(DamageInfo info)
        {
            Fight f = _fight;
            if (f == null || f.Over) return;
            f.Over = true;
            DropBlow();
            BossShowRules.ClearLosses(_lossIds, _lossCounts, f.Entry.Id);
            Meet(f.Entry.Id);
            PlayerController p = Game.Player;
            if (p == null || p.IsDead || Game.State == GameState.Title || Game.State == GameState.Loading) return;
            EndEntrance(false);
            _moves.Clear();
            _crystal.Stop();
            _card = null;
            Blow b = new Blow
            {
                Entry = f.Entry,
                Name = f.Name,
                Body = f.Under != null ? f.Under.BodyTransform : f.Body.transform,
                Under = f.Under,
                Feet = FeetOf(f),
                Tall = TallOf(f),
                Wide = WideOf(f),
                // Creature bosses burst on their own and the Underheart machines stay as wrecks; people and beasts vanish here.
                Hide = f.Under == null && (f.Beast != null || (f.Person != null && !f.Person.IsCreature))
            };
            // What lies here already is not its reward.
            Gather(100000f);
            for (int i = 0; i < _fresh.Count; i++) if (_fresh[i].Age > 0f) b.Known.Add(_fresh[i].Go);
            _blow = b;
            Safe(BossShowRules.BlowSafe);
            Vector3 chest = b.Feet + Vector3.up * (b.Tall * 0.6f);
            Color tint = MarkFusionRules.FamilyColor(b.Entry.Look);
            CombatDirector.Slow(BossShowRules.BlowSeconds, BossShowRules.BlowSpeed);
            if (Game.Cam != null)
            {
                Game.Cam.LeanIn(1.2f, BossShowRules.BlowSeconds + 0.4f);
                Game.Cam.Shake(0.3f);
            }
            BossShowSounds.Play(BossShowSounds.Clip.LastBlow, chest, 1f, 1f);
            _shards.Fly(b.Feet, b.Tall, b.Entry.Look, 8, 3.2f);
            if (Game.Fx != null) Game.Fx.Flash(chest, Color.Lerp(tint, Color.white, 0.4f), 7f, 12f + b.Tall * 2f, 0.35f);
            Pad.Rumble(0.8f, 0.4f, 0.35f);
            Log.Info(LogPrefix + b.Entry.Id + " falls after " + Mathf.RoundToInt(f.Age) + " s.");
        }

        private void TickBlow(float real)
        {
            Blow b = _blow;
            if (b == null) return;
            b.Age += real;
            if (!b.Broke)
            {
                if (b.Body != null) b.Feet = b.Body.position;
                if (b.Age >= BossShowRules.BlowSeconds + 0.08f) BreakApart(b);
            }
            if (!b.Carded && b.Age >= BossShowRules.RewardAfter && Game.State == GameState.Playing && !SceneNow())
            {
                b.Carded = true;
                ShowReward(b);
            }
            if ((b.Carded && b.Age > BossShowRules.BlowSeconds + FlySeconds + 1.6f) || b.Age > 15f) DropBlow();
        }

        private void BreakApart(Blow b)
        {
            b.Broke = true;
            Vector3 chest = b.Feet + Vector3.up * (b.Tall * 0.55f);
            Color tint = MarkFusionRules.FamilyColor(b.Entry.Look);
            _shards.Fly(b.Feet, b.Tall, b.Entry.Look, Mathf.Clamp(Mathf.RoundToInt(22f + b.Tall * 4f), 26, 48), 4.5f + b.Tall * 0.7f);
            _shards.Crown(b.Feet, b.Entry.Look, b.Wide + 0.6f, Mathf.Clamp(b.Tall * 0.3f, 0.7f, 2f), 8, 0f);
            if (Game.Fx != null)
            {
                Game.Fx.CrystalBurst(chest, tint, 40, 1f + b.Tall * 0.35f);
                Game.Fx.Flash(chest, tint, 8f, 16f + b.Tall * 2f, 0.6f);
                Game.Fx.GroundDust(b.Feet, Mathf.Clamp(b.Tall * 0.5f, 1f, 3f), 12);
            }
            if (Game.Cam != null) Game.Cam.Shake(0.5f);
            if (!b.Hide || b.Body == null) return;
            Renderer[] parts = b.Body.GetComponentsInChildren<Renderer>(true);
            for (int i = 0; i < parts.Length; i++) parts[i].enabled = false;
        }

        // ================================================================== the falling reward

        private void Gather(float age)
        {
            _fresh.Clear();
            if (Game.Loot != null) Game.Loot.ShowFresh(age, _fresh);
            if (Game.Gear != null) Game.Gear.ShowFresh(age, _fresh);
        }

        /// <summary>Late in every frame, before it is drawn: new drops wait small inside the boss, then fly to their place.</summary>
        private void MoveDrops()
        {
            Blow b = _blow;
            if (b == null) return;
            if (b.Age < DropWindow)
            {
                Gather(3f);
                for (int i = 0; i < _fresh.Count; i++)
                {
                    BossDrop d = _fresh[i];
                    if (b.Drops.Count >= MostRows || (d.Pos - b.Feet).sqrMagnitude > 14f * 14f || !b.Known.Add(d.Go)) continue;
                    b.Drops.Add(d);
                }
            }
            Vector3 from = b.Feet + Vector3.up * (b.Tall * 0.55f);
            for (int i = 0; i < b.Drops.Count; i++)
            {
                BossDrop d = b.Drops[i];
                if (d.Go == null) continue;
                float t = Mathf.Clamp01((b.Age - BossShowRules.BlowSeconds - 0.12f - i * 0.12f) / FlySeconds);
                d.Go.position = t >= 1f ? d.Pos : BossShowRules.Arc(from, d.Pos, t, 1.8f + b.Tall * 0.25f);
                d.Go.localScale = Vector3.one * Mathf.Lerp(0.02f, 1f, Mathf.Clamp01(t * 1.6f));
                if (t < 1f || b.Landed >= 0f) continue;
                b.Landed = b.Age;
                BossShowSounds.Play(BossShowSounds.Clip.Reward, d.Pos, 0.8f, 1f);
            }
        }

        /// <summary>Everything that still flies is put down at once.</summary>
        private void DropBlow()
        {
            Blow b = _blow;
            _blow = null;
            if (b == null) return;
            for (int i = 0; i < b.Drops.Count; i++)
            {
                BossDrop d = b.Drops[i];
                if (d.Go == null) continue;
                d.Go.position = d.Pos;
                d.Go.localScale = Vector3.one;
            }
        }

        // ================================================================== the reward card

        private void ShowReward(Blow b)
        {
            Card c = new Card
            {
                Title = b.Name.ToUpperInvariant() + (b.Entry.Kind == BossKind.Keep ? " HAS FALLEN" : " IS BEATEN"),
                Line = b.Under != null ? b.Under.RewardLine : "",
                Tint = MarkFusionRules.FamilyColor(b.Entry.Look),
                Life = BossShowRules.RewardSeconds,
                Reward = true
            };
            for (int i = 0; i < b.Drops.Count; i++) Add(c, b.Drops[i].Name + "  (" + b.Drops[i].Rarity + ")", GearSystem.RarityColor(b.Drops[i].Rarity));
            // A night pays its own way a moment later and says so: here only what the boss dropped is named.
            if (b.Entry.Kind != BossKind.Night)
            {
                int money = Game.Economy != null ? Game.Economy.Money - _money : 0, lumen = Game.Progress != null ? Game.Progress.Lumen - _lumen : 0;
                if (money > 0) Add(c, MathUtil.Money(money), new Color(0.55f, 1f, 0.6f));
                if (lumen > 0) Add(c, "+" + lumen + " Lumen", new Color(0.6f, 0.9f, 1f));
                for (int i = 0; Game.Materials != null && i < MaterialDb.All.Length && i < _stock.Count; i++)
                {
                    int n = Game.Materials.Count(MaterialDb.All[i].Id) - _stock[i];
                    if (n > 0) Add(c, n + " x " + MaterialDb.All[i].Name, new Color(0.92f, 0.9f, 1f));
                }
            }
            else if (c.Rows.Count == 0) return;
            if (c.Rows.Count > MostRows)
            {
                int more = c.Rows.Count - MostRows + 1;
                c.Rows.RemoveRange(MostRows - 1, more);
                Add(c, "and " + more + " more", new Color(0.75f, 0.78f, 0.85f));
            }
            if (c.Rows.Count == 0 && c.Line.Length == 0)
            {
                c.Line = "The way is open.";
                c.Life = 3f;
            }
            _card = c;
            if (b.Landed < 0f) BossShowSounds.PlayFlat(BossShowSounds.Clip.Reward, 0.6f, 1f);
        }

        private static void Add(Card c, string text, Color color)
        {
            c.Rows.Add(new CardRow { Text = text, Color = color });
        }
    }
}
