using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>What the traits of the loot gauntlets give the pet: a fuller Bond bar and more seconds of the Bond Form.</summary>
    public sealed partial class BondSystem
    {
        /// <summary>How far beyond its usual length kills may stretch a Bond Form, in seconds.</summary>
        private const float FormMost = 6f;

        /// <summary>Seconds until the pet's next tag move, sooner with Tag Echo and the Deepcoil Scale, never under one second.</summary>
        private static float TagWait(CompanionRecord r, int level)
        {
            return Mathf.Max(1f, PetBattleRules.TagCooldown(r.Archetype, r.Rank, level) * RelicMods.TagRest - LootGauntlets.TagSooner);
        }

        /// <summary>A kill feeds the Bond bar (Pack Bond), only while a pet is out and not one with him.</summary>
        public void KillFill(float share)
        {
            if (_whole) _linkMeter = Mathf.Min(1f, _linkMeter + Mathf.Max(0f, share) * 0.5f);
            else if (!_formOn && Active != null && share > 0f) FillLink(share);
        }

        /// <summary>The running Bond Form lasts a little longer (Molten Form), never more than six seconds beyond its usual length.</summary>
        public void FormMore(float seconds)
        {
            if (_whole) _linkMeter = Mathf.Min(1f, _linkMeter + Mathf.Max(0f, seconds) / OneRules.FightSeconds);
            else if (_formOn && seconds > 0f) _formLeft = Mathf.Max(_formLeft, Mathf.Min(_formLeft + seconds, PetBattleRules.FormSeconds + FormMost));
        }
    }
}
