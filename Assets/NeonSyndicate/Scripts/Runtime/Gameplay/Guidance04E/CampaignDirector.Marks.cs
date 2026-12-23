using System.Collections.Generic;

namespace NeonSyndicate
{
    /// <summary>CampaignDirector: the campaign givers as stops for the map cross (MenuSystem.MapPad).</summary>
    public sealed partial class CampaignDirector
    {
        /// <summary>Adds every giver the map draws now, with name and state, to the list of marks.</summary>
        public void AddMapMarks(List<MapMark> marks)
        {
            if (marks == null) return;
            for (int i = 0; i < _slots.Count; i++)
            {
                CastSlot s = _slots[i];
                if (s == null || s.Def == null || !s.PostBound || !GuidanceRules04E.MapVisible(s.State)) continue;
                marks.Add(new MapMark { Position = s.Post, Name = s.Def.Name + ": " + GuidanceRules04E.LabelOf(s.State), Kind = MapCursorRules.Quests });
            }
        }
    }
}
