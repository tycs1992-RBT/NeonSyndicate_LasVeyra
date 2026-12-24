using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// The calm screen, drawing: the bars, the top right corner, the slim compass, the button prompt, the notes at the left
    /// side and the goal line. Everything else keeps its old drawing code and only fades (CalmHud.Part).
    /// </summary>
    public sealed partial class Hud
    {
        private static readonly Color CalmInk = new Color(0.86f, 0.9f, 0.96f);
        private static readonly Color CalmDark = new Color(0.01f, 0.015f, 0.03f, 0.5f);
        private static readonly string[] CalmDirections = { "N", "NE", "E", "SE", "S", "SW", "W", "NW" };
        private float _calmRightEnd = 210f, _calmMoneyWide;
        private CalmWord _wordMoney, _wordPop, _wordAmmo, _wordTime, _wordCount, _wordFar, _wordPower, _wordHeal, _wordFloor;
        private string _wordFloorOf;

        /// <summary>1 while the controller was used last, and which kind it is: a part of the number of every text with a button in it.</summary>
        private static int CalmPad { get { return Pad.Connected && Pad.LastUsed ? 1 + (int)Pad.Family : 0; } }

        /// <summary>Where the top right corner ended this frame.</summary>
        internal float CalmRightEnd { get { return _calmRightEnd; } }

        /// <summary>Hidden with the HUD key, except while that key is held.</summary>
        private bool CalmHidden { get { return Hidden && !CalmHud.HudKeyHeld; } }

        private void DrawCombatCalm(float W, float H, PlayerController p)
        {
            DrawVitalsCalm(p);
            CalmFade.Set(CalmHud.WarnAlpha);
            DrawRecovery04H(W, H, p);
            CalmHud.Part(CalmBlock.World);
            DrawWorldBars(W, H, p);
            DrawLockOn(W, H, p);
            DrawBossBar(W, H, p);
            DrawNumbers(W, H);
            DrawCalloutsCalm(W, H);
            CalmHud.Part(CalmBlock.Lumen);
            DrawLumen(W, H, p);
            CalmFade.Set(CalmHud.GearAlpha);
            DrawLoot(W, H);
            CalmHud.Part(CalmBlock.World);
            DrawVeilHold(W, H);
        }

        // ------------------------------------------------------------------ top left: health, stamina, energy, tonics

        private void DrawVitalsCalm(PlayerController p)
        {
            const float x = 40f;
            float y = 34f, big = CalmHud.Alpha(CalmBlock.HealthBig), maxHp = Mathf.Max(1f, p.Health.MaxHealth);
            CalmHud.Part(CalmBlock.Health);
            float w = Mathf.Lerp(250f, Mathf.Clamp(300f + maxHp * 0.4f, 340f, 540f), big), tall = Mathf.Lerp(6f, 13f, big);
            float health = Mathf.Clamp01(p.Health.Health / maxHp);
            UIKit.Rect(new Rect(x - 2f, y - 2f, w + 4f, tall + 4f), CalmDark);
            UIKit.Rect(new Rect(x, y, w * Mathf.Clamp01(_ghostHp / maxHp), tall), new Color(1f, 0.85f, 0.55f, 0.85f));
            Color low = Color.Lerp(new Color(0.7f, 0.06f, 0.06f), new Color(1f, 0.2f, 0.15f), Mathf.PingPong(Time.unscaledTime * 3f, 1f));
            UIKit.Rect(new Rect(x, y, w * health, tall), health < 0.25f ? low : new Color(0.86f, 0.16f, 0.17f));
            if (p.Health.Armor > 0.5f) UIKit.Rect(new Rect(x, y + tall + 1f, w * Mathf.Clamp01(p.Health.Armor / Mathf.Max(1f, p.Health.MaxArmor)), 3f), UIKit.Armor);
            y += tall + 9f;
            PlayerCombat c = p.Combat;
            float a = c != null ? CalmHud.Alpha(CalmBlock.Stamina) : 0f;
            if (a > 0f)
            {
                CalmHud.Part(CalmBlock.Stamina);
                CalmBar(x, y, Mathf.Clamp(180f + c.MaxStamina, 260f, 440f), 6f, c.Stamina / Mathf.Max(1f, c.MaxStamina), c.Exhausted ? new Color(0.62f, 0.66f, 0.24f) : new Color(0.28f, 0.8f, 0.4f));
                y += 14f * a;
            }
            Abilities ab = Game.Abilities;
            a = ab != null ? CalmHud.Alpha(CalmBlock.Energy) : 0f;
            if (a > 0f)
            {
                CalmHud.Part(CalmBlock.Energy);
                bool veil = Game.Inner != null && Game.Inner.IsInner;
                float ew = Mathf.Clamp(180f + ab.MaxEnergy, 260f, 440f);
                CalmBar(x, y, ew, 6f, ab.Energy / Mathf.Max(1f, ab.MaxEnergy), ab.ThirdEyeActive ? UIKit.Cyan : veil ? VeilViolet : new Color(0.35f, 0.68f, 1f));
                ResonanceSystem.DrawEnergyPulse(new Rect(x, y, ew, 6f));
                if (veil) DrawVeilTag(x + ew + 14f, y - 2f, ab);
                y += 14f * a;
            }
            CalmHud.StrainTop = y + 2f;
            a = c != null ? CalmHud.Alpha(CalmBlock.Tonics) : 0f;
            if (a > 0f)
            {
                CalmHud.Part(CalmBlock.Tonics);
                for (int i = 0; i < c.MaxTonics; i++)
                    UIKit.Tex(new Rect(x + i * 18f, y + 3f, 14f, 20f), UIKit.Circle, i < c.Tonics ? new Color(0.35f, 1f, 0.85f, 0.95f) : new Color(0.3f, 0.35f, 0.35f, 0.6f));
                if (_wordHeal.New(CalmPad)) _wordHeal.Text = "Heal " + (CalmPad > 0 ? Pad.Tag(PadButton.West) : "[Q]");
                UIKit.Text(new Rect(x + c.MaxTonics * 18f + 8f, y + 2f, 130f, 22f), c.Tonics > 0 ? _wordHeal.Text : "No tonics", 16, new Color(0.75f, 1f, 0.95f), TextAnchor.MiddleLeft);
                CalmHud.StrainLeft = x + c.MaxTonics * 18f + 100f;
            }
            else CalmHud.StrainLeft = x;
            CalmHud.Part(CalmBlock.World);
        }

        private static void CalmBar(float x, float y, float w, float h, float share, Color c)
        {
            UIKit.Rect(new Rect(x - 2f, y - 2f, w + 4f, h + 4f), CalmDark);
            UIKit.Rect(new Rect(x, y, w * Mathf.Clamp01(share), h), c);
        }

        // ------------------------------------------------------------------ top right: wanted, money, weapon, clocks

        private void DrawTopRightCalm(float W, float H, PlayerController p)
        {
            float x = W - 40f, y = CalmLayout.TopMargin;
            float a = Game.Wanted != null ? CalmHud.Alpha(CalmBlock.Wanted) : 0f;
            if (a > 0f)
            {
                CalmHud.Part(CalmBlock.Wanted);
                UIKit.Stars(x, y, 32f, Game.Wanted.Stars, Game.Wanted.Flashing, 1f);
                y += CalmLayout.WantedStep * a;
            }
            a = Game.Economy != null ? CalmHud.Alpha(CalmBlock.Money) : 0f;
            if (a > 0f)
            {
                CalmHud.Part(CalmBlock.Money);
                int owned = Mathf.RoundToInt(Game.Economy.DisplayMoney);
                if (_wordMoney.New(owned))
                {
                    _wordMoney.Text = MathUtil.Money(owned);
                    _calmMoneyWide = UIKit.Measure(_wordMoney.Text, 28, FontStyle.Bold).x;
                }
                UIKit.Text(new Rect(x - 400f, y, 400f, 34f), _wordMoney.Text, 28, new Color(0.55f, 0.95f, 0.6f), TextAnchor.UpperRight, FontStyle.Bold);
                if (_money.Count > 0)
                {
                    Popup pop = _money[_money.Count - 1];
                    if (_wordPop.New(pop.Amount)) _wordPop.Text = (pop.Amount >= 0 ? "+" : "-") + MathUtil.Money(Mathf.Abs(pop.Amount));
                    float used = _calmMoneyWide + 16f, f = Mathf.Clamp01(pop.Time);
                    UIKit.Text(new Rect(x - 400f, y + 5f, 400f - used, 28f), _wordPop.Text, 21, pop.Amount >= 0 ? new Color(0.6f, 1f, 0.65f, f) : new Color(1f, 0.45f, 0.45f, f), TextAnchor.UpperRight, FontStyle.Bold);
                }
                y += CalmLayout.MoneyStep * a;
            }
            y = DrawWeaponCalm(x, y, p);
            CalmHud.Part(CalmBlock.World);
            if (_timer >= 0f)
            {
                int t = Mathf.CeilToInt(_timer);
                if (_wordTime.New(t)) _wordTime.Text = (t / 60) + ":" + (t % 60).ToString("00");
                Color c = _timer < 15f && (Mathf.FloorToInt(Time.unscaledTime * 2f) & 1) == 0 ? new Color(1f, 0.35f, 0.35f) : Color.white;
                CalmClock(x, y, string.IsNullOrEmpty(_timerLabel) ? "TIME" : _timerLabel, _wordTime.Text, c);
                y += CalmLayout.ClockHeight + 6f;
            }
            if (!string.IsNullOrEmpty(_counterLabel))
            {
                if (_wordCount.New(CalmWord.Pair(_counterA, _counterB))) _wordCount.Text = _counterA + " / " + _counterB;
                CalmClock(x, y, _counterLabel, _wordCount.Text, UIKit.Gold);
                y += CalmLayout.ClockHeight + 6f;
            }
            _calmRightEnd = y;
        }

        private static void CalmClock(float right, float y, string label, string value, Color c)
        {
            Rect r = new Rect(right - CalmLayout.RightWidth, y, CalmLayout.RightWidth, CalmLayout.ClockHeight);
            UIKit.Rect(r, CalmDark);
            UIKit.Text(new Rect(r.x + 10f, r.y, 180f, r.height), label, 17, CalmInk, TextAnchor.MiddleLeft, FontStyle.Bold);
            UIKit.Text(new Rect(r.x + 100f, r.y, r.width - 110f, r.height), value, 25, c, TextAnchor.MiddleRight, FontStyle.Bold);
        }

        /// <summary>The weapon: a card while it matters, one quiet line when nobody uses it. The Resonance bar hangs below it.</summary>
        private float DrawWeaponCalm(float x, float y, PlayerController p)
        {
            WeaponController wc = p.Weapons;
            WeaponDef d = wc.Current;
            bool bare = d.Id == WeaponId.Fists;
            float card = bare ? 0f : CalmHud.Alpha(CalmBlock.Weapon), line = bare ? 0f : CalmHud.Alpha(CalmBlock.WeaponLine), left = x - CalmLayout.RightWidth;
            if (card > 0f)
            {
                CalmHud.Part(CalmBlock.Weapon);
                UIKit.Rect(new Rect(left, y, CalmLayout.RightWidth, CalmLayout.CardHeight), CalmDark);
                UIKit.Text(new Rect(left + 10f, y + 4f, CalmLayout.RightWidth - 20f, 25f), d.Name, 20, LootArmory.NameColor(d, Color.white), TextAnchor.MiddleRight, FontStyle.Bold);
                UIKit.Text(new Rect(left + 10f, y + 28f, CalmLayout.RightWidth - 20f, 24f), CalmAmmo(wc, d), 19, wc.Reloading ? UIKit.Gold : CalmInk, TextAnchor.MiddleRight);
            }
            else if (line > 0f)
            {
                CalmHud.Part(CalmBlock.WeaponLine);
                UIKit.Text(new Rect(left, y, CalmLayout.RightWidth, CalmLayout.LineHeight), d.Name, 17, LootArmory.NameColor(d, CalmInk), TextAnchor.MiddleRight);
            }
            y += CalmLayout.WeaponHeight(card);
            float a = Game.CrystalCombat != null ? CalmHud.Alpha(CalmBlock.Resonance) : 0f;
            if (a > 0f)
            {
                CalmHud.Part(CalmBlock.Resonance);
                y += Game.CrystalCombat.DrawCalmCharge(left, y, CalmLayout.RightWidth) * a;
            }
            return y;
        }

        /// <summary>The line under the weapon's name: what is loaded, how hot it is, or what kind of weapon it is.</summary>
        private string CalmAmmo(WeaponController wc, WeaponDef d)
        {
            if (wc.Reloading) return "Reloading";
            int id = (int)d.Id;
            if (!d.UsesAmmo)
            {
                if (!d.Overheats) return Weapons.SlotName(d.Slot);
                if (_wordAmmo.New(-1L - (wc.Overheated ? 1000 : Mathf.RoundToInt(wc.Heat * 100f)))) _wordAmmo.Text = LootArmory.HeatText(wc);
                return _wordAmmo.Text;
            }
            int loaded = d.ClipSize > 0 ? wc.Inventory.Clip[id] : -1, rest = d.ClipSize > 0 ? wc.Inventory.Reserve(d.Id) : wc.Inventory.Ammo[(int)d.Ammo];
            if (_wordAmmo.New(CalmWord.Pair(loaded + 2, rest))) _wordAmmo.Text = loaded >= 0 ? loaded + " / " + rest : rest.ToString();
            return _wordAmmo.Text;
        }

        // ------------------------------------------------------------------ bottom left: the slim compass

        /// <summary>Draws the slim compass when it stands in for the map. False when the map must be drawn (its block is set then).</summary>
        private bool DrawCompassCalm(float W, float H, PlayerController p)
        {
            if (!CalmHud.Facts.Slim)
            {
                CalmHud.Part(CalmBlock.Map);
                return false;
            }
            if (CalmHud.Alpha(CalmBlock.Compass) <= 0f) return true;
            CalmHud.Part(CalmBlock.Compass);
            Rect r = CalmLayout.Compass(W, H);
            UIKit.Rect(r, CalmDark);
            string title;
            Vector3 target;
            bool goal, found = CalmTarget(out title, out target, out goal);
            float yaw = Game.Cam != null ? Game.Cam.Yaw : 0f;
            string far = "";
            if (found)
            {
                Vector3 to = target - Game.PlayerPosition;
                float metres = goal ? Game.Gps.DistanceToTarget : MathUtil.Flat(to).magnitude;
                bool km = metres >= 1000f;
                if (_wordFar.New(km ? 1000000L + Mathf.RoundToInt(metres * 0.01f) : Mathf.RoundToInt(metres))) _wordFar.Text = km ? (metres / 1000f).ToString("0.0") + " km" : Mathf.RoundToInt(metres) + " m";
                far = _wordFar.Text;
                // The mark on the band: where to go next, at the edge when it is behind.
                float side = Mathf.DeltaAngle(yaw, Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg);
                CalmMark(r, side, goal ? UIKit.Gold : UIKit.Cyan);
            }
            UIKit.Text(new Rect(r.x + 12f, r.y + 5f, r.width - 100f, 24f), CalmFit(title, r.width - 104f, 17), 17, goal ? UIKit.Gold : Color.white, TextAnchor.MiddleLeft, FontStyle.Bold);
            UIKit.Text(new Rect(r.xMax - 90f, r.y + 5f, 78f, 24f), far, 17, Color.white, TextAnchor.MiddleRight, FontStyle.Bold);
            for (int i = 0; i < 8; i++)
            {
                float angle = Mathf.DeltaAngle(yaw, i * 45f), edge = Mathf.Abs(angle) / 90f;
                if (edge >= 1f) continue;
                bool main = (i & 1) == 0;
                UIKit.Text(new Rect(CalmBand(r, angle) - 16f, r.y + 31f, 32f, 20f), CalmDirections[i], main ? 16 : 12, new Color(1f, 1f, 1f, (main ? 0.95f : 0.55f) * (1f - edge * edge)), TextAnchor.MiddleCenter, main ? FontStyle.Bold : FontStyle.Normal);
            }
            CalmFootLine(r, goal);
            CalmHud.Part(CalmBlock.World);
            return true;
        }

        private string _fitFrom = "", _fitTo = "";
        private float _fitWidth;

        /// <summary>A name that fits its place: a long one ends in two dots, so it never runs into the distance beside it.</summary>
        private string CalmFit(string text, float width, int size)
        {
            if (string.IsNullOrEmpty(text)) return "";
            if (text == _fitFrom && Mathf.Abs(width - _fitWidth) < 0.5f) return _fitTo;
            string cut = text;
            while (cut.Length > 4 && UIKit.Measure(cut == text ? cut : cut + "..", size, FontStyle.Bold).x > width) cut = cut.Substring(0, cut.Length - 1).TrimEnd();
            _fitFrom = text;
            _fitWidth = width;
            _fitTo = cut == text ? cut : cut + "..";
            return _fitTo;
        }

        private static float CalmBand(Rect r, float angle) { return r.center.x + Mathf.Clamp(angle / 90f, -1f, 1f) * (r.width * 0.5f - 18f); }

        private static void CalmMark(Rect r, float angle, Color c)
        {
            float x = CalmBand(r, angle);
            UIKit.Rect(new Rect(x - 1.5f, r.y + 50f, 3f, 7f), c);
            UIKit.Rect(new Rect(r.x + 14f, r.y + 56f, r.width - 28f, 1f), new Color(1f, 1f, 1f, 0.25f));
        }

        /// <summary>The line under the band: up or down with the floor, else the chosen power while it matters, else where the player is.</summary>
        private void CalmFootLine(Rect r, bool goal)
        {
            Rect line = new Rect(r.x + 12f, r.y + 58f, r.width - 24f, 20f);
            Gps g = Game.Gps;
            if (goal && Game.Interiors != null && Game.Interiors.Inside)
            {
                UIKit.Text(line, "First back out to the street", 15, new Color(1f, 0.8f, 0.45f), TextAnchor.MiddleLeft);
                return;
            }
            // In the air every goal is below him, so only a named floor is worth a word.
            bool air = Game.Player != null && (Game.Player.TravelState == TravelMode.Flight || Game.Player.Gliding);
            int floor = air && string.IsNullOrEmpty(g.RouteFloorLabel) ? 0 : g.RouteVertical;
            if (goal && (floor != 0 || !string.IsNullOrEmpty(g.RouteFloorLabel)))
            {
                if (_wordFloor.New(floor) || !ReferenceEquals(_wordFloorOf, g.RouteFloorLabel))
                {
                    _wordFloorOf = g.RouteFloorLabel;
                    string way = floor > 0 ? "Go up" : floor < 0 ? "Go down" : "";
                    _wordFloor.Text = string.IsNullOrEmpty(g.RouteFloorLabel) ? way : (way.Length > 0 ? way + ": " : "") + g.RouteFloorLabel;
                }
                UIKit.Text(line, _wordFloor.Text, 15, new Color(1f, 0.8f, 0.45f), TextAnchor.MiddleLeft);
                return;
            }
            float a = Game.Abilities != null && Game.Abilities.AnyUnlocked && !Act.Bare ? CalmHud.Alpha(CalmBlock.PowerLine) : 0f;
            if (a > 0f)
            {
                Spell s = Abilities.Spells[Game.Abilities.Selected];
                float wait = Game.Abilities.CooldownOf(Game.Abilities.Selected);
                int tenths = Mathf.CeilToInt(Mathf.Max(0f, wait) * 10f), pad = CalmPad;
                if (_wordPower.New(CalmWord.Pair(Game.Abilities.Selected * 100 + pad, tenths)))
                    _wordPower.Text = (pad > 0 ? Pad.Tag(PadButton.LB) + "+" + Pad.Tag(PadButton.RT) : "[B]") + " " + s.Name + (tenths > 0 ? "  " + (tenths * 0.1f).ToString("0.0") + " s" : "");
                Color c = wait > 0f ? new Color(0.7f, 0.7f, 0.7f) : s.Color;
                UIKit.Text(line, _wordPower.Text, 15, new Color(c.r, c.g, c.b, a), TextAnchor.MiddleLeft, FontStyle.Bold);
                if (a >= 1f) return;
            }
            UIKit.Text(line, CityLayout.DistrictName(_lastDistrict), 15, new Color(CalmInk.r, CalmInk.g, CalmInk.b, 0.8f * (1f - a)), TextAnchor.MiddleLeft);
        }
    }
}
