using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// The parts of the gun handling that need a system: the ring of the reload around the crosshair, the reward of a
    /// perfect one, the sounds, the entries of the move book, the F2 page and the debug commands (one gun per maker).
    /// </summary>
    public sealed class GunFeelSystem : MonoBehaviour
    {
        private const int Dots = 48;
        private const float Radius = 44f;
        private static Mesh _crystalMesh;
        private static readonly Vector2[] Ring = new Vector2[Dots];
        private static bool _ringReady;
        private static string _said = "";

        /// <summary>Perfect reloads since the game started (the hint under the ring goes away after three).</summary>
        public static int Perfects { get; private set; }

        /// <summary>Called by GameExtras.ResetStatics.</summary>
        public static void ResetStatics()
        {
            Perfects = 0;
            _crystalMesh = null;
            _ringReady = false;
            _said = "";
            GunFeelSounds.ResetStatics();
        }

        /// <summary>Starts the sounds, the ring on the HUD, the move cards and the F2 page.</summary>
        public void Init()
        {
            GunFeelSounds.Init(transform);
            HudOverlays.Register("gun feel", DrawHud);
            DebugPages.Register(new MenuPage { Title = "Gun feel", Order = 56, Draw = DrawPage });
            MoveBook.Add("gun.reload", "Shooting", "Perfect reload", "R, then R again", "D-pad down, then again",
                "Reloading cools the gun. Press again while the marker is in the bright part: the gun is ready at once and hits 15 percent harder for 4 seconds.");
            MoveBook.Add("gun.dash", "Shooting", "Shoot on the run between covers", "In cover hold X, then left mouse", "In cover hold A, then RT",
                "Look at another cover and hold the cover button to run there. Fire on the way: less exact, but you take little damage.");
            MoveBook.Add("gun.lean", "Shooting", "Lean out at the side", "In cover right mouse + A or D", "In cover LT + left stick",
                "Near the end of a low wall, aim and steer to that side: Malik leans out and stays low instead of standing up.");
        }

        private void Update()
        {
            PlayerController p = Game.Player;
            if (p == null || !Game.IsPlaying || p.IsDead || !p.InCover || Time.frameCount % 20 != 0) return;
            if (p.Weapons == null || p.Weapons.Current == null || !p.Weapons.Current.IsGun) return;
            if (p.CoverTime > 1.2f && p.CoverDashVisible) MoveBook.Teach("gun.dash");
            if (p.CoverTime > 2f && p.CoverNow.Height == CoverHeight.Low && p.CoverLeanPossible) MoveBook.Teach("gun.lean");
        }

        internal static void CountPerfect()
        {
            Perfects++;
            MoveBook.Used("gun.reload");
        }

        // ------------------------------------------------------------------ the ring

        private static void DrawHud(float w, float h)
        {
            PlayerController p = Game.Player;
            if (p == null || p.IsDead || p.InVehicle || p.Weapons == null || !Game.IsPlaying) return;
            WeaponController wc = p.Weapons;
            bool reloading = wc.GunReloading;
            float power = wc.PerfectLeft / GunReloadRules.PerfectSeconds;
            if (!reloading && power <= 0f) return;
            if (!_ringReady)
            {
                for (int i = 0; i < Dots; i++)
                {
                    float a = (i + 0.5f) / Dots * Mathf.PI * 2f;
                    Ring[i] = new Vector2(Mathf.Sin(a), -Mathf.Cos(a)) * Radius;
                }
                _ringReady = true;
            }
            Vector2 c = new Vector2(w * 0.5f, h * 0.5f);
            if (reloading) DrawReload(c, wc);
            else DrawPower(c, power, Time.unscaledTime - wc.GunReloadResultAt);
        }

        private static void DrawReload(Vector2 c, WeaponController wc)
        {
            float t = wc.GunReloadT, from = wc.GunReloadFrom, to = wc.GunReloadTo;
            bool open = !wc.GunReloadTried;
            bool missed = wc.GunReloadResult == GunReloadPress.Missed;
            bool now = open && t >= from && t <= to;
            for (int i = 0; i < Dots; i++)
            {
                float at = (i + 0.5f) / Dots;
                bool bright = at >= from && at <= to;
                Color col;
                float size;
                if (bright && open)
                {
                    col = now ? Color.white : UIKit.Gold;
                    size = now ? 9f : 7f;
                }
                else
                {
                    bool done = at <= t;
                    col = missed ? new Color(1f, 0.4f, 0.32f, done ? 0.85f : 0.35f) : new Color(0.6f, 0.9f, 1f, done ? 0.85f : 0.3f);
                    size = done ? 4.5f : 3.5f;
                }
                Dot(c + Ring[i], size, col);
            }
            float a = t * Mathf.PI * 2f;
            Vector2 m = c + new Vector2(Mathf.Sin(a), -Mathf.Cos(a)) * Radius;
            Dot(m, 15f, new Color(0f, 0f, 0f, 0.55f));
            Dot(m, 11f, now ? UIKit.Gold : Color.white);
            if (missed && Time.unscaledTime - wc.GunReloadResultAt < 0.6f)
                UIKit.Text(new Rect(c.x - 120f, c.y + 84f, 240f, 24f), "Missed", 16, new Color(1f, 0.5f, 0.4f), TextAnchor.MiddleCenter, FontStyle.Bold);
            else if (open && Perfects < 3)
                UIKit.Text(new Rect(c.x - 220f, c.y + 84f, 440f, 24f), (Pad.Connected && Pad.LastUsed ? Pad.Glyph(PadButton.DDown) : "R") + " again in the bright part", 16, Color.white, TextAnchor.MiddleCenter, FontStyle.Bold);
        }

        private static void DrawPower(Vector2 c, float power, float since)
        {
            // The reward: the ring bursts open once, then a thin golden ring runs out over four seconds.
            float burst = Mathf.Clamp01(1f - since / 0.3f);
            for (int i = 0; i < Dots; i += 2)
            {
                float at = (i + 0.5f) / Dots;
                if (at > power && burst <= 0f) continue;
                Dot(c + Ring[i] * (1f + 0.5f * (1f - burst) * (burst > 0f ? 1f : 0f)), burst > 0f ? 8f : 4f, new Color(1f, 0.84f, 0.35f, burst > 0f ? 0.4f + 0.6f * burst : 0.75f));
            }
            if (since < 1.2f)
                UIKit.Text(new Rect(c.x - 160f, c.y + 84f, 320f, 24f), "+15% damage", 18, new Color(1f, 0.84f, 0.35f, Mathf.Clamp01(2.4f - since * 2f)), TextAnchor.MiddleCenter, FontStyle.Bold);
        }

        private static void Dot(Vector2 at, float size, Color c)
        {
            UIKit.Tex(new Rect(at.x - size * 0.5f, at.y - size * 0.5f, size, size), UIKit.Circle, c);
        }

        // ------------------------------------------------------------------ the spare crystal

        /// <summary>A small crystal for the left hand (hidden until the reload shows it).</summary>
        internal static GameObject MakeCrystal(Transform hand)
        {
            if (hand == null) return null;
            if (_crystalMesh == null)
            {
                MeshBuilder m = new MeshBuilder(1);
                Vector3 top = new Vector3(0f, 0.06f, 0f), low = new Vector3(0f, -0.045f, 0f);
                for (int i = 0; i < 6; i++)
                {
                    float a = i * Mathf.PI / 3f, b = (i + 1) * Mathf.PI / 3f;
                    Vector3 u = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * 0.019f, v = new Vector3(Mathf.Cos(b), 0f, Mathf.Sin(b)) * 0.019f;
                    Vector3 side = (u + v).normalized;
                    m.Triangle(0, u, top, v, (side + Vector3.up * 0.3f).normalized, Vector2.zero, Vector2.up, Vector2.right);
                    m.Triangle(0, v, low, u, (side - Vector3.up * 0.4f).normalized, Vector2.zero, Vector2.up, Vector2.right);
                }
                _crystalMesh = m.ToMesh("Spare crystal");
            }
            GameObject go = Shapes.MeshObject("Spare crystal", _crystalMesh, new[] { Mats.Emissive(UIKit.Cyan, 1.6f) }, hand, false);
            go.transform.localPosition = WeaponGrip.HandleLeft(1f);
            go.SetActive(false);
            return go;
        }

        // ------------------------------------------------------------------ debug

        /// <summary>Gives one gun of a maker (0 Saltglass to 5 Oddwire) and puts it into a loot slot (0 to 3).</summary>
        public static string GiveMakerGun(int maker, int slot, LootArchetype kind)
        {
            if (Game.Loot == null) return "no loot armory";
            maker = Mathf.Clamp(maker, 0, GunFeelRules.NoMaker - 1);
            LootGun g = LootGenerator.Generate(9100 + maker * 17 + (int)kind, LootArmory.PlayerLevel, Rarity.Rare, (int)kind, maker);
            Game.Loot.AddToBackpack(g, true);
            if (slot >= 0 && slot < 4) Game.Loot.Equip(g, slot, true);
            return GunFeelRules.Maker(maker).Name + ": " + GunFeelRules.Maker(maker).Line;
        }

        /// <summary>One gun of each of the six makers, all the same kind: four in the slots, two in the backpack.</summary>
        public static string GiveMakerGuns()
        {
            for (int i = GunFeelRules.NoMaker - 1; i >= 0; i--) GiveMakerGun(i, i < 4 ? i : -1, LootArchetype.Smg);
            return "Slots 1 to 4: Saltglass, Brassjaw, Veyra, Cinderline. Backpack: Dunehold, Oddwire.";
        }

        /// <summary>Heats the gun in hand and starts its reload.</summary>
        public static void HeatAndReload()
        {
            if (Game.Player != null && Game.Player.Weapons != null) Game.Player.Weapons.DebugHeatAndReload();
        }

        /// <summary>Presses reload in the perfect moment of the running reload (or starts one and gives its reward).</summary>
        public static void PerfectNow()
        {
            if (Game.Player != null && Game.Player.Weapons != null) Game.Player.Weapons.DebugPerfect();
        }

        /// <summary>Empties the charge pool, to watch it come back.</summary>
        public static void EmptyCharge()
        {
            if (Game.CrystalCombat != null) Game.CrystalCombat.Spend(Game.CrystalCombat.Charge);
        }

        private static void DrawPage(Rect r)
        {
            float x = r.x + 20f, y = r.y + 12f, width = r.width - 40f;
            if (UIKit.Button(new Rect(x, y, 330f, 36f), "One gun of each maker", false, 17)) _said = GiveMakerGuns();
            if (UIKit.Button(new Rect(x + 340f, y, 250f, 36f), "Heat and reload", false, 17)) HeatAndReload();
            if (UIKit.Button(new Rect(x + 600f, y, 220f, 36f), "Perfect reload", false, 17)) PerfectNow();
            if (UIKit.Button(new Rect(x + 830f, y, 220f, 36f), "Empty charge", false, 17)) EmptyCharge();
            y += 44f;
            for (int i = 0; i < GunFeelRules.NoMaker; i++)
            {
                GunMakerFeel m = GunFeelRules.Maker(i);
                if (UIKit.Button(new Rect(x, y, 190f, 32f), m.Name, false, 16)) _said = GiveMakerGun(i, 0, LootArchetype.Smg);
                UIKit.Text(new Rect(x + 200f, y, width - 200f, 32f), m.Line + "   (up x" + m.Up.ToString("0.00") + ", stays " + (m.Stay * 100f).ToString("0") + "%, back " + m.Recover.ToString("0.0") + "/s, spread x" + m.Hip.ToString("0.00") + ", reload x" + m.Reload.ToString("0.00") + ")",
                    15, Color.white, TextAnchor.MiddleLeft);
                y += 36f;
            }
            y += 6f;
            WeaponController wc = Game.Player != null ? Game.Player.Weapons : null;
            string gun = wc != null ? wc.GunFeelLine() : "no player";
            UIKit.Text(new Rect(x, y, width, 60f), gun, 16, UIKit.Cyan, TextAnchor.UpperLeft, FontStyle.Normal, true, true);
            y += 60f;
            if (UIKit.Button(new Rect(x, y, 330f, 36f), "Aim help: " + AimHelpRules.Word(Settings.AimHelp), false, 17)) Settings.CycleAimHelp();
            UIKit.Text(new Rect(x + 345f, y, width - 345f, 36f), "Controller only. Now: " + (Game.Cam != null ? Game.Cam.AimHelpState : "no camera"), 15, Color.white, TextAnchor.MiddleLeft);
            y += 42f;
            if (_said.Length > 0) UIKit.Text(new Rect(x, y, width, 40f), _said, 16, UIKit.Gold, TextAnchor.UpperLeft, FontStyle.Normal, true, true);
        }
    }
}
