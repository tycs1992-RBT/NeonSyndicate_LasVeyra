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

    /// <summary>The arm weapon's icon on the calm screen: beside the slim compass, with its button below it.</summary>
    public sealed partial class ArmWeapons
    {
        /// <summary>The arm is out, in use or recharging.</summary>
        internal bool CalmArmBusy { get { return _wheel || _out || Busy || _ready[(int)_kind] > Time.time; } }

        private CalmWord _wordArmWait, _wordArmKey;

        private void DrawCalmIcon(float h)
        {
            if (!CalmHud.On) { DrawIcon(h); return; }
            float shown = CalmHud.Alpha(CalmBlock.ArmIcon);
            if (shown <= 0f) return;
            CalmHud.Part(CalmBlock.ArmIcon);
            int k = (int)_kind;
            Color light = LookPower.Light(ArmRules.Family(_kind));
            float left = Mathf.Max(0f, _ready[k] - Time.time);
            bool poor = !_free && Game.Abilities != null && Game.Abilities.Energy < ArmRules.Cost(_kind, 0f, false) * SkillMods.PowerCost;
            float dim = poor ? 0.40f : left > 0f ? 0.55f : 1f;
            Rect r = CalmLayout.ArmIcon(h);
            UIKit.Tex(r, UIKit.Circle, new Color(0f, 0f, 0f, 0.5f));
            UIKit.Tex(r, UIKit.Ring, new Color(light.r, light.g, light.b, _out ? 1f : 0.55f * dim));
            DrawSign(k, r.center, 18f, new Color(light.r, light.g, light.b, dim));
            int tenths = Mathf.CeilToInt(left * 10f), pad = Pad.Connected && Pad.LastUsed ? 1 + (int)Pad.Family : 0;
            if (_wordArmWait.New(tenths)) _wordArmWait.Text = (tenths * 0.1f).ToString("0.0");
            if (left > 0f) UIKit.Text(r, _wordArmWait.Text, 18, Color.white, TextAnchor.MiddleCenter, FontStyle.Bold);
            if (_wordArmKey.New(pad)) _wordArmKey.Text = pad > 0 ? Pad.Tag(PadButton.LB) + " " + Pad.Tag(PadButton.DRight) : "Y";
            UIKit.Text(CalmLayout.ArmLabel(h), _wordArmKey.Text, 13, poor ? new Color(1f, 0.45f, 0.4f) : new Color(1f, 1f, 1f, 0.85f), TextAnchor.MiddleCenter, FontStyle.Bold);
            CalmHud.Part(CalmBlock.World);
        }
    }
}
