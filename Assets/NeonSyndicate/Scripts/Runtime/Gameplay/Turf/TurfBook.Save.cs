using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>The book's save block: written land by land with its id, read back with every number checked.</summary>
    public sealed partial class TurfBook
    {
        /// <summary>Writes everything into a save block.</summary>
        public void Capture(TurfSave d)
        {
            for (int i = 0; i < _states.Length; i++)
            {
                TurfState s = _states[i];
                d.Ids.Add(TurfMap.All[i].Id);
                d.Owners.Add(s.Owner);
                d.Strengths.Add(s.Strength);
                d.Phases.Add((int)s.Phase);
                d.Pushers.Add(s.Pusher);
                d.Left.Add(s.Left);
                d.Forces.Add(s.Force);
                d.Rests.Add(s.Rest);
            }
            d.Pot = Pot;
            d.Wait = _wait;
            d.Peace = _peace;
            d.Serial = _serial;
            d.Won = Won;
            d.News.AddRange(News);
            d.NewsHours.AddRange(NewsHours);
        }

        /// <summary>Reads a save block. An old or broken one leaves fresh streets; a land it does not know stays fresh.</summary>
        public void Restore(TurfSave d)
        {
            Reset();
            if (d == null || d.Ids == null || d.Owners == null || d.Strengths == null) return;
            for (int k = 0; k < d.Ids.Count; k++)
            {
                TurfState s = State(TurfMap.IndexOf(d.Ids[k]));
                if (s == null || k >= d.Owners.Count || k >= d.Strengths.Count) continue;
                s.Owner = Mathf.Clamp(d.Owners[k], TurfRules.Nobody, TurfRules.Player);
                s.Strength = Number(d.Strengths[k], 30f, 0f, 100f);
                s.Rest = Number(At(d.Rests, k), 0f, 0f, 48f);
                int pusher = d.Pushers != null && k < d.Pushers.Count ? d.Pushers[k] : TurfRules.Nobody;
                int phase = d.Phases != null && k < d.Phases.Count ? d.Phases[k] : 0;
                if (phase < 1 || phase > 2 || pusher < 0 || pusher >= TurfRules.Gangs || pusher == s.Owner) continue;
                s.Phase = (TurfPhase)phase;
                s.Pusher = pusher;
                s.Left = Number(At(d.Left, k), 1f, 0f, TurfRules.PushHours);
                s.Force = Number(At(d.Forces, k), 15f, 0f, 40f);
            }
            Pot = Number(d.Pot, 0f, 0f, TurfRules.PotCap);
            _wait = Number(d.Wait, 1.5f, 0f, TurfRules.WaitMax);
            _peace = Number(d.Peace, 0f, 0f, TurfRules.PlayerPeace);
            _serial = Mathf.Max(0, d.Serial);
            Won = Mathf.Max(0, d.Won);
            for (int k = 0; d.News != null && k < d.News.Count && k < NewsLines; k++)
            {
                if (string.IsNullOrEmpty(d.News[k])) continue;
                News.Add(d.News[k]);
                NewsHours.Add(Number(At(d.NewsHours, k), 0f, 0f, 1e7f));
            }
        }

        private static float At(List<float> list, int k) { return list != null && k < list.Count ? list[k] : 0f; }

        private static float Number(float v, float broken, float min, float max)
        {
            return float.IsNaN(v) || float.IsInfinity(v) ? broken : Mathf.Clamp(v, min, max);
        }
    }
}
