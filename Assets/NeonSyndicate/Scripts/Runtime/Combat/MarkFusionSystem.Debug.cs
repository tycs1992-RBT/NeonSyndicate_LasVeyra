using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>F2 page "Fusions" and the entry for test pictures: fires any fusion on real enemies in front of the player.</summary>
    public sealed partial class MarkFusionSystem
    {
        /// <summary>How fast running fusions age (1 = normal). Slower is only for looking at them; it is never saved.</summary>
        public static float DebugSpeed = 1f;

        private static readonly WarFamily[] Order = { WarFamily.Ember, WarFamily.Storm, WarFamily.Void, WarFamily.Glass };
        private static readonly int[] PairA = { 0, 0, 0, 1, 1, 2 }, PairB = { 1, 3, 2, 2, 3, 3 };

        private bool _due;
        private WarFamily _dueMark, _dueGun;
        private float _dueIn;
        private int _dueTries;

        /// <summary>
        /// Fires the fusion of two families on the nearest enemy in front of the player: a third of a second later, or as
        /// soon as the menu is closed. When no enemy stands there, three ordinary test enemies are placed first.
        /// </summary>
        public static void DebugFire(WarFamily a, WarFamily b)
        {
            MarkFusionSystem s = _instance;
            if (s == null || Game.Player == null) return;
            bool there = s.DebugTarget() != null;
            if (!there) DebugSpawn();
            s._due = true;
            s._dueMark = a;
            s._dueGun = b;
            s._dueIn = there ? 0.33f : 0.7f;
            s._dueTries = 0;
        }

        private void DebugHit(CharacterBase t, WarFamily a, WarFamily b)
        {
            ResonanceState mark = MarkFusionRules.MarkOf(a);
            ResonanceSystem.Prime(t, mark);
            float hit = Mathf.Max(60f, t.Health != null ? t.Health.MaxHealth * 0.25f : 60f);
            if (!Fire(t, mark, b, hit, PlayerObject)) Log.Info("Fusion test: nothing fired on " + t.name + " (one is still running, or it is protected).");
        }

        /// <summary>The nearest enemy in front of the player within 22 m.</summary>
        private CharacterBase DebugTarget()
        {
            PlayerController p = Game.Player;
            CharacterBase best = null;
            float score = float.MaxValue;
            _work.Clear();
            _work.AddRange(LootCombat.FoesAround(p.transform.position, 22f, p.gameObject));
            Vector3 way = Game.Cam != null ? Game.Cam.FlatForward : p.transform.forward;
            for (int i = 0; i < _work.Count; i++)
            {
                CharacterBase o = _work[i];
                if (!MayHurt(o)) continue;
                Vector3 to = MathUtil.Flat(o.transform.position - p.transform.position);
                float d = to.magnitude, side = Vector3.Dot(to.normalized, way);
                if (side < 0.45f || d < 2f) continue;
                float s = d * (2f - side);
                if (s >= score) continue;
                score = s;
                best = o;
            }
            _work.Clear();
            return best;
        }

        /// <summary>Three ordinary armed enemies in front of the player.</summary>
        private static void DebugSpawn()
        {
            PlayerController p = Game.Player;
            System.Random rnd = new System.Random(Random.Range(1, int.MaxValue));
            Vector3 way = Game.Cam != null ? Game.Cam.FlatForward : p.transform.forward, side = Vector3.Cross(Vector3.up, way);
            for (int k = 0; k < 3; k++)
            {
                Vector3 pos = PedManager.Ground(p.transform.position + way * (k == 1 ? 8f : 9.5f) + side * ((k - 1) * 3f));
                NpcController n = NpcController.Spawn(pos, MathUtil.YawOf(-way), NpcRole.Enemy, Appearance.Random(rnd), -1);
                if (n == null) continue;
                n.Arm(WeaponId.VectorSidearm);
                n.Attack(p);
            }
        }

        private void UpdateDebug()
        {
            if (!_due || !Game.IsPlaying) return;
            _dueIn -= Time.deltaTime;
            if (_dueIn > 0f) return;
            CharacterBase t = Game.Player != null ? DebugTarget() : null;
            _dueTries++;
            if (t == null && _dueTries < 6)
            {
                _dueIn = 0.4f;
                return;
            }
            _due = false;
            if (t != null) DebugHit(t, _dueMark, _dueGun);
            else Log.Warn("Fusion test: no enemy in front of the player to fire on.");
        }

        private void DrawDebug(Rect r)
        {
            float x = r.x, y = r.y, bw = 270f, bh = 44f, gap = 14f;
            UIKit.Text(new Rect(x, y, r.width, 28f), "FUSIONS", 22, UIKit.Gold, TextAnchor.UpperLeft, FontStyle.Bold);
            y += 32f;
            UIKit.Text(new Rect(x, y, r.width, 24f), "Alive " + _live.Count + " of " + MarkFusionRules.MaxLive + "   frozen " + _frozenCount + "   found " + MarkFusionPage.FoundCount + " of " + MarkFusionRules.Recipes
                + "   Each button fires on the nearest enemy in front (three are placed if there is none). Close the menu to see it.", 17, Color.white, TextAnchor.UpperLeft);
            y += 32f;
            for (int i = 0; i < PairA.Length; i++)
            {
                WarFamily a = Order[PairA[i]], b = Order[PairB[i]];
                MarkFusionKind kind = MarkFusionRules.Of(a, b);
                if (UIKit.Button(new Rect(x + (i % 3) * (bw + gap), y + (i / 3) * (bh + gap), bw, bh), MarkFusionRules.NameOf(kind) + " (" + _fired[(int)kind] + ")", false, 17)) DebugFire(a, b);
            }
            y += (bh + gap) * 2f;
            for (int i = 0; i < Order.Length; i++)
                if (UIKit.Button(new Rect(x + i * (bw + gap), y, bw, bh), "Overtone: " + MarkFusionRules.FamilyName(Order[i]), false, 17)) DebugFire(Order[i], Order[i]);
            y += bh + gap;
            if (UIKit.Button(new Rect(x, y, bw, bh), "Place three enemies", false, 17) && Game.Player != null) DebugSpawn();
            if (UIKit.Button(new Rect(x + bw + gap, y, bw, bh), "Slow look: " + (DebugSpeed < 0.9f ? "on" : "off"), DebugSpeed < 0.9f, 17)) DebugSpeed = DebugSpeed < 0.9f ? 1f : 0.2f;
            if (UIKit.Button(new Rect(x + (bw + gap) * 2f, y, bw, bh), "Forget what was found", false, 17)) MarkFusionPage.Forget();
            y += bh + gap;
            for (int i = 0; i < Order.Length; i++)
                if (UIKit.Button(new Rect(x + i * (bw + gap), y, bw, bh), "Give a " + MarkFusionRules.FamilyName(Order[i]) + " gun", false, 17)) DebugGive(Order[i]);
            y += bh + 18f;
            UIKit.Text(new Rect(x, y, r.width - 20f, 90f),
                "In play: leave a mark, then set it off with another element (off hand, swap, power, pet or gun). Shares of the burst hit: "
                + "Plasma Arc 25 + 60 percent on three, Shatterburst 60 + 45, Cinder Vortex 55 + 55, Railpull 65 + 65, Flash Freeze 25 + 35, Crystal Prison 200 + 55. Bosses take 60 percent of a share and nothing else.",
                16, new Color(0.78f, 0.78f, 0.8f), TextAnchor.UpperLeft, FontStyle.Normal, true, true);
        }

        /// <summary>F2: a rare gun of one element straight into the backpack.</summary>
        private static void DebugGive(WarFamily f)
        {
            LootArmory la = Game.Loot;
            if (la == null) return;
            LootGun g = LootForgeMath.Infused(la.NewGun(Rarity.Rare, LootSource.Normal), MarkFusionRules.ElementOf(f));
            if (!la.AddToBackpack(g, true) && Game.Hud != null) Game.Hud.Notify("The gun backpack is full.", 3f);
        }
    }
}
