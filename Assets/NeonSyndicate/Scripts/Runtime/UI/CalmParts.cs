using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>What the calm screen asks the gadgets: is one in a slot, is one busy, does the ward do something.</summary>
    public sealed partial class GadgetSystem
    {
        internal bool CalmHasGadget { get { return AnySlotUsed; } }

        /// <summary>A gadget is aimed, stands in the world or recharges.</summary>
        internal bool CalmGadgetBusy
        {
            get
            {
                if (_aimSlot >= 0) return true;
                for (int i = 0; i < Slots.Length; i++) if (Slots[i] >= 0 && (!Cooldowns[i].Ready || SlotLife(i) >= 0f)) return true;
                return false;
            }
        }

        /// <summary>The ward is up, broken or recovering.</summary>
        internal bool CalmWardBusy
        {
            get
            {
                WardState04E s = WardStateNow;
                return s != WardState04E.Locked && s != WardState04E.NotSlotted && s != WardState04E.Ready;
            }
        }
    }

    /// <summary>What the calm screen asks the quests: the count of the running quest (the same object until it changes).</summary>
    public sealed partial class QuestBook
    {
        internal string CalmProgress { get { return _run != null ? _trackerProgress : null; } }
    }

    /// <summary>What the calm screen asks the loot: does the card of a gun on the ground show.</summary>
    public sealed partial class LootArmory
    {
        internal bool PickupShown
        {
            get
            {
                PlayerController p = Game.Player;
                if (p == null || p.IsDead || p.InVehicle) return false;
                Drop d = FocusedDrop();
                return d != null && d.Gun != null;
            }
        }
    }

    /// <summary>
    /// The gauntlet panel at the bottom of the screen: the off hand with its special on the left, the main hand on the right,
    /// and between them the four quick powers. It shows in a fight and for a while after something on it changed.
    /// </summary>
    public sealed partial class ArmWeapons
    {
        /// <summary>A far move or a special runs or recharges, or the wheel is open.</summary>
        internal bool CalmArmBusy { get { return _wheel || Busy || FarLeft(Gauntlets.Main) > 0f || SpecialLeft(Gauntlets.Off) > 0f; } }

        private static readonly string[] QuickKeys = { "1", "2", "3", "4" };
        private static readonly string[] QuickPads = { "Left", "Up", "Right", "Down" };
        private CalmWord _wordFar, _wordSpecial;
        private readonly CalmWord[] _wordPower = new CalmWord[QuickPowerRules.Slots];

        private void DrawPanel(float w, float h)
        {
            PlayerController p = Game.Player;
            if (p == null || p.Combat == null || !Act.Bare) return;
            float shown = CalmHud.On ? CalmHud.Alpha(CalmBlock.ArmIcon) : 1f;
            if (shown <= 0.01f) return;
            if (CalmHud.On) CalmHud.Part(CalmBlock.ArmIcon);
            bool pad = Pad.Connected && Pad.LastUsed;
            float mid = w * 0.5f, y = h - 62f;
            bool gaunt = p.Combat.GauntletsOn;
            if (gaunt)
            {
                ArmKind main = Gauntlets.Main, off = Gauntlets.Off;
                HandSpecial special = SpecialRules.Of(off);
                Hand(new Vector2(mid - 214f, y), off, SpecialLeft(off), special.Wait * SpecialWait(off), ref _wordSpecial, pad ? "LB RT" : "X", 34f, false);
                Hand(new Vector2(mid + 214f, y), main, FarLeft(main), _wait[(int)main], ref _wordFar, pad ? "LT RB" : "R", 38f, p.Combat.FreshHand);
            }
            Abilities a = Game.Abilities;
            if (a != null)
            {
                for (int i = 0; i < QuickPowerRules.Slots; i++)
                {
                    int power = QuickPower(i);
                    Vector2 c = new Vector2(mid + (i - 1.5f) * 78f, y + 6f);
                    Rect r = new Rect(c.x - 27f, c.y - 27f, 54f, 54f);
                    UIKit.Tex(r, UIKit.Circle, new Color(0.02f, 0.02f, 0.05f, 0.62f));
                    if (power >= 0)
                    {
                        WarFamily f = CrystalPowerRules.FamilyOf(power);
                        Color light = LookPower.Light(ArmRules.Family((ArmKind)(int)f));
                        float left = a.CooldownOf(power);
                        bool poor = a.Energy < Abilities.Spells[power].Cost * SkillMods.PowerCost;
                        float dim = poor ? 0.35f : left > 0f ? 0.5f : 1f;
                        UIKit.Tex(r, UIKit.Ring, new Color(light.r, light.g, light.b, dim));
                        PowerIcon(power, c, 20f, new Color(light.r, light.g, light.b, dim));
                        int tenths = Mathf.CeilToInt(left * (left < 10f ? 10f : 1f));
                        if (left > 0f)
                        {
                            if (_wordPower[i].New(tenths)) _wordPower[i].Text = left < 10f ? (tenths * 0.1f).ToString("0.0") : tenths.ToString();
                            UIKit.Text(r, _wordPower[i].Text, 18, Color.white, TextAnchor.MiddleCenter, FontStyle.Bold);
                        }
                    }
                    else UIKit.Tex(r, UIKit.Ring, new Color(1f, 1f, 1f, 0.14f));
                    UIKit.Text(new Rect(c.x - 34f, c.y + 25f, 68f, 18f), pad ? QuickPads[i] : QuickKeys[i], 13, new Color(1f, 1f, 1f, 0.8f), TextAnchor.MiddleCenter, FontStyle.Bold);
                }
            }
            if (CalmHud.On) CalmHud.Part(CalmBlock.World);
        }

        /// <summary>The sign of a power: the gem of its family. The look of it may be replaced (UI/PowerSigns.cs).</summary>
        private static void PowerIcon(int power, Vector2 c, float size, Color light)
        {
            int family = (int)CrystalPowerRules.FamilyOf(power);
            DrawSign(family, c, size * 0.8f, light);
        }

        private static void Hand(Vector2 c, ArmKind k, float left, float wait, ref CalmWord word, string key, float size, bool fresh)
        {
            Color light = LookPower.Light(ArmRules.Family(k));
            Rect r = new Rect(c.x - size, c.y - size, size * 2f, size * 2f);
            float dim = left > 0f ? 0.55f : 1f;
            UIKit.Tex(r, UIKit.Circle, new Color(light.r * 0.10f, light.g * 0.10f, light.b * 0.10f, 0.74f));
            UIKit.Tex(r, UIKit.Ring, fresh ? Color.Lerp(light, Color.white, 0.6f) : new Color(light.r, light.g, light.b, dim));
            DrawSign((int)k, c, size * 0.62f, new Color(light.r, light.g, light.b, dim));
            if (left > 0f)
            {
                int tenths = Mathf.CeilToInt(left * 10f);
                if (word.New(tenths)) word.Text = (tenths * 0.1f).ToString("0.0");
                UIKit.Text(r, word.Text, 18, Color.white, TextAnchor.MiddleCenter, FontStyle.Bold);
            }
            UIKit.Text(new Rect(c.x - 46f, c.y + size - 4f, 92f, 18f), key, 13, new Color(1f, 1f, 1f, 0.85f), TextAnchor.MiddleCenter, FontStyle.Bold);
        }
    }
}
