using System.Collections;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>The captain of a keep speaks once when its siege begins: one line, under his own name.</summary>
    public sealed partial class CrystalWarSystem
    {
        private Coroutine _taunt;

        private void SayTaunt(KeepView view, bool resumed)
        {
            if (_taunt != null) StopCoroutine(_taunt);
            _taunt = resumed || view == null || string.IsNullOrEmpty(view.Definition.taunt) ? null : StartCoroutine(TauntSoon(view));
        }

        /// <summary>Waits until the alarm banner was read, then speaks if the captain still stands and nothing else talks.</summary>
        private IEnumerator TauntSoon(KeepView view)
        {
            yield return new WaitForSeconds(3.2f);
            _taunt = null;
            if (Game.Hud == null || StoryMission || _garrison == null || _garrison.View != view) yield break;
            NpcController captain = _garrison.Captain;
            if (captain != null && !captain.IsDead) Game.Hud.SubtitleAfter(view.Definition.captain, view.Definition.taunt, 5f);
        }
    }
}
