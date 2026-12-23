using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// The parts of the gun traits that need a system: it runs their waiting effects once a frame (whatever is in the hand),
    /// owns their pooled crystals and lightning and their sounds, draws the small line under the crosshair, and holds the F2
    /// page and the debug commands.
    /// </summary>
    public sealed class GunTraitSystem : MonoBehaviour
    {
        private static readonly string[] Words = { "", "RESTED", "SPIN", "FAST FEET", "HITS IN A ROW", "FULL SPIN" };
        private static readonly Color[] Tints =
        {
            Color.white, new Color(1f, 0.86f, 0.4f), new Color(1f, 0.62f, 0.3f), new Color(0.5f, 1f, 0.7f), new Color(0.6f, 0.92f, 1f), new Color(1f, 0.5f, 0.3f)
        };
        private static string _said = "";
        private static int _page;
        private static bool _taught;

        /// <summary>The pooled crystals, lights and lightning of the traits (null before the system runs).</summary>
        public static PowerFx Visuals { get; private set; }

        /// <summary>Times the player's speed on foot (one named gun makes him faster after a close kill).</summary>
        public static float MoveFactor = 1f;

        /// <summary>Called by GameExtras.ResetStatics.</summary>
        public static void ResetStatics()
        {
            Visuals = null;
            MoveFactor = 1f;
            _said = "";
            _page = 0;
            _taught = false;
            GunTraitSounds.ResetStatics();
        }

        /// <summary>Makes the sounds and the pools, the line on the HUD, the move card and the F2 page.</summary>
        public void Init()
        {
            GunTraitSounds.Init(transform);
            Visuals = PowerFx.Create(transform);
            HudOverlays.Register("gun traits", DrawHud);
            DebugPages.Register(new MenuPage { Title = "Gun traits", Order = 65, Draw = DrawPage });
            MoveBook.Add("gun.traits", "Shooting", "What your gun can do", "Escape, then ARSENAL", "Menu button, then ARSENAL",
                "Every gun card lists its traits with one sentence each. The small line under the crosshair shows what is running right now.");
        }

        private void Update()
        {
            PlayerController p = Game.Player;
            if (p == null || p.Weapons == null) return;
            if (Game.IsPlaying) p.Weapons.GunTraitTick(Time.deltaTime);
            if (_taught || !Game.IsPlaying || Time.frameCount % 30 != 0) return;
            WeaponDef d = p.Weapons.Current;
            if (d == null || d.Loot == null || d.Loot.Traits.Count == 0) return;
            _taught = true;
            MoveBook.Teach("gun.traits");
        }

        /// <summary>The look of a gun's element for the pooled effects (no element is clear glass).</summary>
        public static WarFamily FamilyOf(WeaponDef d)
        {
            switch (d != null ? d.Element : Element.None)
            {
                case Element.Ember: return WarFamily.Ember;
                case Element.Volt: return WarFamily.Storm;
                case Element.Void: return WarFamily.Void;
                default: return WarFamily.Glass;
            }
        }

        // ------------------------------------------------------------------ the line under the crosshair

        private static void DrawHud(float w, float h)
        {
            PlayerController p = Game.Player;
            if (p == null || p.IsDead || p.InVehicle || p.Weapons == null || !Game.IsPlaying) return;
            float fill;
            int state = p.Weapons.GunTraitState(out fill);
            if (state <= 0 || state >= Words.Length) return;
            Color c = Tints[state];
            float y = h * 0.5f + 112f;
            UIKit.Text(new Rect(w * 0.5f - 120f, y, 240f, 20f), Words[state], 13, c, TextAnchor.UpperCenter, FontStyle.Bold);
            UIKit.Bar(new Rect(w * 0.5f - 45f, y + 19f, 90f, 4f), Mathf.Clamp01(fill), c, new Color(0f, 0f, 0f, 0.45f));
        }

        // ------------------------------------------------------------------ F2

        private static void DrawPage(Rect r)
        {
            WeaponController wc = Game.Player != null ? Game.Player.Weapons : null;
            float y = r.y;
            UIKit.Text(new Rect(r.x, y, r.width, 44f), wc != null ? wc.GunTraitLine() : "No player yet.", 15, UIKit.Cyan, TextAnchor.UpperLeft, FontStyle.Normal, true, true);
            y += 48f;
            float bw = (r.width - 20f) / 3f;
            if (UIKit.Button(new Rect(r.x, y, bw, 32f), "Traits", _page == 0, 15)) _page = 0;
            if (UIKit.Button(new Rect(r.x + bw + 10f, y, bw, 32f), "Named guns", _page == 1, 15)) _page = 1;
            if (UIKit.Button(new Rect(r.x + (bw + 10f) * 2f, y, bw, 32f), "Overheat now", false, 15)) _said = Overheat();
            y += 42f;
            int count = _page == 0 ? GunTraitRules.Count : GunUniqueRules.Count;
            float cw = (r.width - 10f) * 0.5f;
            for (int i = 0; i < count; i++)
            {
                Rect b = new Rect(r.x + (i % 2) * (cw + 10f), y + (i / 2) * 36f, cw, 32f);
                string text = _page == 0 ? GunTraitRules.Name((LootTrait)i) : LootUniques.Get(i) != null ? LootUniques.Get(i).Name : "Unique " + i;
                if (UIKit.Button(b, text, false, 14)) _said = _page == 0 ? GiveTrait((LootTrait)i, -1) : GiveUnique(i);
            }
            y += (count + 1) / 2 * 36f + 8f;
            UIKit.Text(new Rect(r.x, y, r.width, 60f), _said, 15, Color.white, TextAnchor.UpperLeft, FontStyle.Normal, true, true);
        }

        // ------------------------------------------------------------------ debug commands

        /// <summary>
        /// Puts a rare gun with exactly one trait into slot 1 and into the hand. kind is the LootArchetype number, or -1 for the
        /// first kind that can carry the trait. Returns what it did.
        /// </summary>
        public static string GiveTrait(LootTrait trait, int kind)
        {
            if (kind < 0) for (int k = 0; k < LootGenerator.ArchetypeCount && kind < 0; k++) if (GunTraitRules.Valid(trait, (LootArchetype)k)) kind = k;
            if (kind < 0 || kind >= LootGenerator.ArchetypeCount || !GunTraitRules.Valid(trait, (LootArchetype)kind)) return "That kind of gun cannot carry " + GunTraitRules.Name(trait) + ".";
            LootGun g = LootGenerator.Generate(77000 + (int)trait * 101 + kind, LootArmory.PlayerLevel, Rarity.Rare, kind, (int)LootMaker.Veyra);
            g.Traits.Clear();
            g.Traits.Add(trait);
            LootGenerator.Refresh(g);
            return Hand(g) + " " + GunTraitRules.Name(trait) + ": " + GunTraitRules.Text(trait, g.Archetype);
        }

        /// <summary>Puts one of the first seventeen named guns into slot 1 and into the hand. Returns what it did.</summary>
        public static string GiveUnique(int unique)
        {
            LootUniqueDef u = LootUniques.Get(unique);
            if (u == null || unique >= GunUniqueRules.Count) return "No such named gun.";
            LootGun g = LootGenerator.Generate(78000 + unique, LootArmory.PlayerLevel, Rarity.Legendary, -1, -1, unique);
            return Hand(g) + " " + GunUniqueRules.Line(unique);
        }

        private static string Hand(LootGun g)
        {
            if (Game.Loot == null || Game.Player == null) return "Start the game first.";
            Game.Loot.AddToBackpack(g, true);
            Game.Loot.Equip(g, 0, true);
            return g.Name + " is in slot 1.";
        }

        /// <summary>Heats the gun in hand past the limit: the next shot overheats it (for Overheat Nova).</summary>
        public static string Overheat()
        {
            WeaponController wc = Game.Player != null ? Game.Player.Weapons : null;
            return wc != null && wc.DebugAlmostHot() ? "The next shot overheats the gun." : "Take a loot gun into the hand first.";
        }
    }
}
