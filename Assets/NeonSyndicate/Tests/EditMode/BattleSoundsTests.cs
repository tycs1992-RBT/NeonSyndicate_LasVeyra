using NUnit.Framework;
using UnityEngine;

namespace NeonSyndicate.Tests
{
    /// <summary>The sounds of a crystal fight: every recipe gives a clean clip, and the four families do not sound alike.</summary>
    public class BattleSoundsTests
    {
        private static float Brightness(float[] d)
        {
            double energy = 1e-9, change = 0.0;
            float last = 0f;
            for (int i = 0; i < d.Length; i++)
            {
                energy += d[i] * d[i];
                change += (d[i] - last) * (d[i] - last);
                last = d[i];
            }
            return (float)(change / energy);
        }

        [Test]
        public void EveryClipOfEveryFamilyIsCleanAndNotSilent()
        {
            for (int c = 0; c < (int)BattleSounds.Clip.Count; c++)
                for (int f = 0; f < 4; f++)
                {
                    float[] d = BattleSounds.Make((BattleSounds.Clip)c, (WarFamily)f);
                    string name = (BattleSounds.Clip)c + " " + (WarFamily)f;
                    Assert.Greater(d.Length, AudioSynth.Rate / 5, name);
                    Assert.Less(d.Length, AudioSynth.Rate * 2, name + " is short enough to be made in the middle of a fight");
                    float peak = 0f;
                    for (int i = 0; i < d.Length; i++)
                    {
                        Assert.IsFalse(float.IsNaN(d[i]) || float.IsInfinity(d[i]), name);
                        peak = Mathf.Max(peak, Mathf.Abs(d[i]));
                    }
                    Assert.Greater(peak, 0.5f, name);
                    Assert.LessOrEqual(peak, 1f, name);
                }
        }

        [Test]
        public void VoidSwallowsTheBrightSoundAndGlassRingsBrightest()
        {
            BattleSounds.Clip[] some = { BattleSounds.Clip.Tell, BattleSounds.Clip.Bolt, BattleSounds.Clip.WardBreak, BattleSounds.Clip.Shatter };
            foreach (BattleSounds.Clip c in some)
            {
                float ember = Brightness(BattleSounds.Make(c, WarFamily.Ember)), storm = Brightness(BattleSounds.Make(c, WarFamily.Storm));
                float deep = Brightness(BattleSounds.Make(c, WarFamily.Void)), glass = Brightness(BattleSounds.Make(c, WarFamily.Glass));
                Assert.Less(deep, ember * 0.5f, c + ": Void is far darker than Ember");
                Assert.Less(deep, storm * 0.5f, c + ": Void is far darker than Storm");
                Assert.Greater(glass, ember, c + ": Glass is brighter than Ember");
                Assert.Greater(glass, storm, c + ": Glass is brighter than Storm");
            }
        }

        [Test]
        public void ASignIsHeardButIsNotShrill()
        {
            for (int f = 0; f < 4; f++)
            {
                float tell = Brightness(BattleSounds.Make(BattleSounds.Clip.Tell, (WarFamily)f));
                Assert.Less(tell, 0.3f, ((WarFamily)f) + ": a sign keeps away from the piercing heights");
            }
        }
    }
}
