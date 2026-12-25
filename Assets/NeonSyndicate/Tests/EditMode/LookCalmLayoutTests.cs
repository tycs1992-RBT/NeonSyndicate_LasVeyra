using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace NeonSyndicate.Tests
{
    /// <summary>
    /// The calm screen in the main situations, at 16:9, 16:10 and 21:9: every block that shows gets the box it is drawn in
    /// (from CalmLayout and HudLayout04E, as the drawing code does), and no two boxes may touch the same place.
    /// </summary>
    public sealed class LookCalmLayoutTests
    {
        private static readonly int[][] Screens = { new[] { 1920, 1080 }, new[] { 1680, 1050 }, new[] { 2560, 1080 } };

        /// <summary>The setting HUD scale: from its smallest to its normal size nothing may touch.</summary>
        private static readonly float[] Sizes = { 1f, 0.9f, 0.75f };

        /// <summary>What is said and shown on top of the blocks.</summary>
        private sealed class Said
        {
            public bool Goal, Boss, Tell, Prompt, Link, Callouts, CoverHint, Travel, Line, Banner, Big, Phase, Slot, Siege, Event, Land, Lead, Clocks, Fusion, Radio, Chip;
            public int Rows, Notes, PetLines;
            /// <summary>The setting Subtitle size (0.9 to 1.4).</summary>
            public float Letters = 1f;
            public bool Pickup, Gear, Toasts, Site, Card;
        }

        private static void Add(List<HudBox04E> list, string name, Rect r) { list.Add(new HudBox04E(name, r, false)); }

        private static List<HudBox04E> Boxes(CalmFacts f, Said m, float W, float H)
        {
            List<HudBox04E> b = new List<HudBox04E>();
            float drop = f.Slim ? CalmLayout.Drop(W, H) : 0f;
            // The left column.
            float bars = CalmRules.Want(CalmBlock.HealthBig, f) > 0f ? 544f : 254f;
            if (CalmRules.Want(CalmBlock.Energy, f) > 0f || CalmRules.Want(CalmBlock.Stamina, f) > 0f) bars = Mathf.Max(bars, f.Veil ? 620f : 444f);
            Add(b, "vitals", new Rect(38f, 32f, bars, CalmRules.Want(CalmBlock.Tonics, f) > 0f ? 80f : 60f));
            Add(b, "faction messages", new Rect(40f, 166f, 480f, 112f));
            if (m.Notes > 0) Add(b, "notes", new Rect(36f, CalmLayout.NotesTop(W, H, drop), CalmLayout.NoteWidth(W), CalmLayout.NotesRoom(W, H, drop)));
            if (CalmRules.Want(CalmBlock.Rewards, f) > 0f) Add(b, "rewards", CalmLayout.Down(HudLayout04E.RewardsChip(W, H, 520f), drop));
            if (CalmRules.Want(CalmBlock.Ward, f) > 0f && !f.Vehicle) Add(b, "ward", CalmLayout.Down(HudLayout04E.WardBox(W, H), drop));
            Rect panel = CalmLayout.Down(HudLayout04E.BondsPanel(W, H), drop);
            bool open = CalmRules.Want(CalmBlock.PetDetail, f) > 0f;
            if (open)
            {
                Add(b, "pet", new Rect(panel.x - 4f, panel.y - 4f, panel.width + 8f, panel.height + 8f));
                Add(b, "pet link", CalmLayout.PetLink(panel));
            }
            else if (CalmRules.Want(CalmBlock.Pet, f) > 0f) Add(b, "pet small", CalmLayout.PetSmall(panel));
            if (m.PetLines > 0)
            {
                float foot = (open ? panel.y : CalmLayout.PetSmall(panel).y + 4f) - 26f, tall = m.PetLines * 44f;
                Add(b, "pet lines", new Rect(panel.x - 4f, foot - tall, CalmLayout.ColumnRight - HudLayout04E.MinimapX + 8f, tall));
            }
            if (f.Slim) Add(b, "compass", CalmLayout.Compass(W, H));
            else
            {
                Add(b, "map", new Rect(32f, HudLayout04E.MinimapTop(H) - 4f, 338f, HudLayout04E.MinimapH + 34f));
                Add(b, "route hint", HudLayout04E.RouteHint(W, H));
            }
            if (CalmRules.Want(CalmBlock.ArmIcon, f) > 0f && !f.Vehicle)
            {
                Add(b, "arm", CalmLayout.ArmIcon(H));
                Add(b, "arm key", CalmLayout.ArmLabel(H));
            }
            // The top right corner and the right side.
            float wanted = CalmRules.Want(CalmBlock.Wanted, f), money = CalmRules.Want(CalmBlock.Money, f), card = CalmRules.Want(CalmBlock.Weapon, f);
            float end = CalmLayout.WeaponTop(wanted, money) + CalmLayout.WeaponHeight(card) + CalmRules.Want(CalmBlock.Resonance, f) * (CalmLayout.ResonanceHeight + 6f);
            if (m.Clocks) end += 2f * (CalmLayout.ClockHeight + 6f);
            Add(b, "corner", new Rect(W - 440f, CalmLayout.TopMargin, 400f, end - CalmLayout.TopMargin));
            float gadgets = CalmRules.Want(CalmBlock.Gadgets, f);
            if (gadgets > 0f) Add(b, "gadgets", new Rect(W - 253f, CalmLayout.GadgetsTop(H), 213f, 120f));
            if (m.Pickup) Add(b, "gun card", new Rect(W - 470f, H * 0.5f - 250f, 430f, 470f + 3f * 26f + 32f));
            if (m.Gear) Add(b, "gear cards", new Rect(W - 470f, H * 0.36f, 430f, 148f));
            if (m.Toasts) Add(b, "bestiary", new Rect(W - 560f, Mathf.Max(210f, end + 8f), 520f, 3f * 46f));
            if (m.Site) Add(b, "site", CalmLayout.Site(new Rect(W - 450f, H - 348f, 420f, 140f), H, gadgets, f.Vehicle));
            if (m.Card) Add(b, "move card", new Rect(W - 40f - CalmLayout.MoveCardWidth, CalmLayout.MoveCardTop(H, m.Fusion), CalmLayout.MoveCardWidth, CalmLayout.MoveCardHeight));
            if (m.Fusion)
            {
                Add(b, "fusion", HudLayout04E.FusionPanel(W, H));
                Add(b, "fusion line", HudLayout04E.FusionToastBox(W, H));
            }
            if (f.Vehicle)
            {
                Add(b, "speed", new Rect(W - 340f, H - 130f, 300f, 94f));
                Add(b, "names", new Rect(W - 480f, H - 286f, 440f, 116f));
            }
            else
            {
                if (CalmRules.Want(CalmBlock.Lumen, f) > 0f) Add(b, "lumen", new Rect(W - 310f, H - 100f, 270f, 70f));
                if (m.Chip) Add(b, "district", HudLayout04E.DistrictChipFoot(W, H));
            }
            Middle(b, f, m, W, H);
            return b;
        }

        /// <summary>The centre of the screen, from the bottom up, with the same steps as the drawing code.</summary>
        private static void Middle(List<HudBox04E> b, CalmFacts f, Said m, float W, float H)
        {
            float c = W * 0.5f, foot = m.CoverHint ? CalmLayout.TallFoot : f.InCover || m.Travel || m.Line ? 1f : 0f;
            if (m.Lead) Add(b, "strip", HudLayout04E.BottomStrip(W, H));
            if (f.InCover) Add(b, "cover", new Rect(c - 260f, H - 92f, 520f, 52f));
            if (m.CoverHint) Add(b, "cover hint", new Rect(c - 300f, H - 126f, 600f, 28f));
            if (m.Travel) Add(b, "travel", new Rect(c - 165f, H - 86f, 330f, 46f));
            if (m.Line) Add(b, "encounter", new Rect(c - 440f, H - 106f, 880f, 26f));
            float sy = H - 150f, saidTop = 0f, w = CalmLayout.SubtitleWidth(W, f.Vehicle);
            if (m.Rows > 0)
            {
                float tall = Mathf.Clamp((m.Rows + 0.5f) * 28f * 1.3f * m.Letters, 64f, 230f);
                sy = H - CalmLayout.SaidFloor(foot) - tall;
                saidTop = sy - 8f;
                Add(b, "subtitle", new Rect(c - w * 0.5f - 12f, sy - 8f, w + 24f, tall + 16f));
                sy -= 48f;
            }
            if (m.Goal)
            {
                float tall = 26f * 1.3f + 6f, bottom = CalmLayout.GoalBottom(H, sy, foot);
                Add(b, "goal", new Rect(c - w * 0.5f, bottom - tall, w, tall));
                saidTop = bottom - tall - 2f;
            }
            float below = saidTop > 0f ? saidTop : H - 130f;
            if (m.Boss)
            {
                float bw = CalmLayout.BossWidth(W, f.Vehicle), top = CalmLayout.BossTop(H, saidTop);
                Add(b, "boss", new Rect(c - bw * 0.5f - 3f, top - 30f, bw + 6f, 48f));
                below = top - 34f;
            }
            float tell = m.Boss ? Mathf.Min(H - 214f, CalmLayout.BossTop(H, saidTop) - 44f) : H - 214f;
            if (m.Tell)
            {
                Add(b, "boss warning", new Rect(c - 420f, tell - 30f, 840f, 36f));
                below = tell - 32f;
            }
            if (m.Prompt || m.Link)
            {
                float tall = m.Link ? 85f : 42f, wide = m.Link ? 470f : 700f, top = CalmLayout.LowTop(H, false, m.Boss, saidTop, tall);
                if (m.Tell) top = Mathf.Min(top, tell - 32f - tall);
                Add(b, "prompt", new Rect(c - wide * 0.5f, top, wide, tall));
                below = top;
            }
            if (m.Callouts)
            {
                float under = m.Tell || m.Prompt || m.Link ? CalmLayout.LowTop(H, false, m.Boss, saidTop, 44f) : below;
                if (m.Tell) under = Mathf.Min(under, tell - 32f - 44f);
                int words = CalmLayout.CalloutLines(H, under);
                if (words > 0) Add(b, "combat words", new Rect(c - 250f, CalmLayout.CalloutTop(H, under), 500f, words * HudLayout04E.CalloutStep));
            }
            // The crosshair with the words of the guns under it.
            if (!m.Big) Add(b, "crosshair", new Rect(c - 200f, H * 0.5f - 100f, 400f, 100f + CalmLayout.CrosshairFoot));
            // The top, from the strip down.
            if (m.Siege) Add(b, "siege", SiegePanel(W, H));
            if (m.Radio) Add(b, "radio", new Rect(c - 420f, 30f, 840f, 70f));
            if (m.Event) Add(b, "event", new Rect(c - 340f, 106f, 680f, 86f));
            if (m.Land) Add(b, "turf card", CalmLayout.Land(W));
            if (m.Banner) Add(b, "banner", CalmLayout.Banner(W, H, 2));
            if (m.Big) Add(b, "big", CalmLayout.Big(W, H));
            if (m.Phase) Add(b, "phase", new Rect(c - 380f, H * 0.27f - 10f, 760f, 100f));
            if (m.Slot) Add(b, "encounter slot", HudLayout04E.EncounterSlot(W, H));
        }

        /// <summary>The panel of a siege, as CrystalWarSystem.HudRect places it.</summary>
        private static Rect SiegePanel(float W, float H)
        {
            float left = 812f, right = W - 452f, w = Mathf.Min(600f, right - left);
            if (right - left >= 360f) return new Rect((left + right) * 0.5f - w * 0.5f, 16f, w, 84f);
            w = Mathf.Min(560f, W - 80f);
            return new Rect(W * 0.5f - w * 0.5f, H * 0.18f + 124f, w, 84f);
        }

        private static void Check(string situation, CalmFacts f, Said m)
        {
            foreach (float scale in Sizes)
            foreach (int[] s in Screens)
            {
                Vector2 v = HudLayout04E.VirtualSize(s[0], s[1], scale);
                List<HudBox04E> all = Boxes(f, m, v.x, v.y);
                foreach (HudBox04E box in all)
                {
                    Rect r = box.Rect;
                    Assert.IsTrue(r.x >= 0f && r.y >= 0f && r.xMax <= v.x && r.yMax <= v.y, situation + " at " + s[0] + "x" + s[1] + ": " + box.Name + " leaves the screen " + r);
                }
                for (int i = 0; i < all.Count; i++)
                    for (int k = i + 1; k < all.Count; k++)
                        Assert.IsFalse(Touch(all[i].Rect, all[k].Rect), situation + " at " + s[0] + "x" + s[1] + ": " + all[i].Name + " " + all[i].Rect + " and " + all[k].Name + " " + all[k].Rect);
            }
        }

        private static bool Touch(Rect a, Rect b)
        {
            return a.x < b.xMax - 0.6f && b.x < a.xMax - 0.6f && a.y < b.yMax - 0.6f && b.y < a.yMax - 0.6f;
        }

        private static CalmFacts Foot() { return new CalmFacts { Slim = true, HasPet = true, HasGadget = true }; }

        [Test]
        public void Exploring()
        {
            CalmFacts f = Foot();
            Check("walking", f, new Said());
            Check("walking into a street that belongs to somebody", f, new Said { Land = true, Notes = 2, PetLines = 2, Prompt = true, Site = true, Lead = true });
            Check("walking with everything small", f, new Said { Notes = 2, PetLines = 2, Prompt = true, Card = true, Chip = true, Event = true, Lead = true });
            f.Note(CalmBlock.Rewards);
            f.Note(CalmBlock.Lumen);
            f.Note(CalmBlock.Money);
            f.Note(CalmBlock.Gadgets);
            f.Note(CalmBlock.PetDetail);
            Check("much changed at once", f, new Said { Notes = 2, PetLines = 2, Prompt = true, Site = true, Lead = true, Banner = true });
            Check("a gun on the ground", new CalmFacts { Slim = true, HasPet = true, HasGadget = true, Pickup = true }, new Said { Pickup = true, Prompt = true, Notes = 2 });
        }

        [Test]
        public void EverythingHeld()
        {
            CalmFacts f = Foot();
            f.Held = true;
            Check("the key held", f, new Said { Notes = 2, PetLines = 2, Site = true, Lead = true, Goal = true, Prompt = true });
        }

        [Test]
        public void Fighting()
        {
            CalmFacts f = Foot();
            f.Fight = true;
            f.Wanted = true;
            f.LowCharge = true;
            Check("a fight", f, new Said { Callouts = true, Prompt = true, Notes = 2, PetLines = 2, Gear = true });
            Check("a fight with a goal", f, new Said { Callouts = true, Goal = true, Toasts = true, Clocks = true, Banner = true });
            Check("a fight with a pet link", f, new Said { Callouts = true, Link = true, Goal = true, Card = true });
            f.InCover = true;
            Check("in cover", f, new Said { Callouts = true, Prompt = true, Rows = 2, Goal = true });
            Check("in cover with the edge hint", f, new Said { Callouts = true, CoverHint = true, Rows = 1, Goal = true });
        }

        [Test]
        public void ABossWithWordsUnderIt()
        {
            CalmFacts f = Foot();
            f.Fight = true;
            Check("a boss", f, new Said { Boss = true, Callouts = true, Phase = true });
            Check("a boss with a goal", f, new Said { Boss = true, Goal = true, Callouts = true, Prompt = true, Slot = true, Notes = 2, PetLines = 1 });
            Check("a boss who speaks", f, new Said { Boss = true, Goal = true, Rows = 2, Callouts = true, Prompt = true, Slot = true });
            Check("a boss who warns", f, new Said { Boss = true, Tell = true, Goal = true, Callouts = true });
        }

        [Test]
        public void ASiege()
        {
            CalmFacts f = Foot();
            f.Siege = true;
            f.SiteBusy = true;
            Check("a siege", f, new Said { Siege = true, Callouts = true, Notes = 2, PetLines = 1, Banner = true, Site = true });
            Check("a siege with a boss", f, new Said { Siege = true, Boss = true, Rows = 1, Callouts = true, Card = true });
        }

        [Test]
        public void DrivingAndFlying()
        {
            CalmFacts f = new CalmFacts { Vehicle = true, HasPet = true, HasGadget = true };
            Check("driving", f, new Said { Goal = true, Notes = 2, PetLines = 1, Radio = true, Event = true, Site = true });
            f.Fight = true;
            f.Wanted = true;
            f.Aiming = true;
            Check("a chase", f, new Said { Goal = true, Rows = 2, Notes = 2, Clocks = true });
            f.Fight = false;
            Check("fused with the pet", f, new Said { Fusion = true, Card = true, Goal = true, Radio = true, Land = true });
            CalmFacts air = Foot();
            air.Flying = true;
            air.Energy = 0.5f;
            Check("flying", air, new Said { Travel = true, Goal = true, Rows = 1, Notes = 1 });
        }

        [Test]
        public void TalkingAndTheMiddle()
        {
            CalmFacts f = Foot();
            for (int rows = 1; rows <= 4; rows++) Check("somebody speaks " + rows, f, new Said { Rows = rows, Goal = true, Notes = 2, PetLines = 1, Lead = true });
            Check("the largest letters", f, new Said { Rows = 4, Letters = 1.4f, Goal = true, Prompt = true, Notes = 2, PetLines = 1, Lead = true });
            f.Fight = true;
            Check("the largest letters in a fight", f, new Said { Rows = 3, Letters = 1.4f, Goal = true, Callouts = true, Notes = 2, PetLines = 1 });
            Check("the largest letters under a boss", f, new Said { Rows = 3, Letters = 1.4f, Goal = true, Boss = true, Callouts = true });
            f.Fight = false;
            Check("an encounter line", f, new Said { Line = true, Rows = 2, Goal = true });
            Check("a big message", f, new Said { Big = true, Goal = true, Notes = 2, Gear = true });
        }

        [Test]
        public void CombatWordsGiveWayOnlyWhenThereIsNoRoom()
        {
            const float H = 1080f;
            Assert.AreEqual(2, CalmLayout.CalloutLines(H, H - 130f), "nothing stands below");
            Assert.AreEqual(2, CalmLayout.CalloutLines(H, CalmLayout.LowTop(H, false, false, 0f, 44f)), "a button prompt");
            Assert.GreaterOrEqual(CalmLayout.CalloutLines(H, CalmLayout.BossTop(H, 0f) - 34f), 2, "a boss bar");
            // An Underheart boss has two more lines above its bar: they end under the heat row and leave the crosshair free.
            float block = CalmLayout.BossTop(H, 0f) - CalmLayout.UnderBossRise;
            Assert.GreaterOrEqual(block, HudLayout04E.HeatTop(H) + HudLayout04E.HeatRowHeight, "clear of the heat row");
            Assert.GreaterOrEqual(CalmLayout.CalloutLines(H, block), 2, "room for the combat words");
            Assert.Less(CalmLayout.LowTop(H, false, true, 0f, 44f, CalmLayout.UnderBossRise) + 44f, block, "the button to press stands above it");
            Assert.AreEqual(CalmLayout.LowTop(H, false, true, 0f, 44f), CalmLayout.LowTop(H, false, true, 0f, 44f, CalmLayout.BossRise), 0.001f);
            Assert.AreEqual(0, CalmLayout.CalloutLines(H, H * 0.5f + 150f));
        }

        [Test]
        public void TheNotesFitTheirPlace()
        {
            foreach (int[] s in Screens)
            {
                Vector2 v = HudLayout04E.VirtualSize(s[0], s[1], 1f);
                float slim = CalmLayout.NotesRoom(v.x, v.y, CalmLayout.Drop(v.x, v.y)), map = CalmLayout.NotesRoom(v.x, v.y, 0f);
                Assert.GreaterOrEqual(slim, 2f * CalmLayout.NoteHeight(v.x, 1000f) + CalmLayout.NoteGap, "two long notes on foot");
                Assert.GreaterOrEqual(map, 2f * CalmLayout.NoteHeight(v.x, 270f) + CalmLayout.NoteGap, "two short ones beside the map");
                Assert.GreaterOrEqual(map, CalmLayout.NoteHeight(v.x, 920f), "or one long one");
            }
        }
    }
}
