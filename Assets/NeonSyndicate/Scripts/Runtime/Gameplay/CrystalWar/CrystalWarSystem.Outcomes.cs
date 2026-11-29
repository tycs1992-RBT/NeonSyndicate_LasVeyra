using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// What follows the choice at a full siphon, once the book has recorded it: the banner, the sound and the light of a
    /// Claim or a Shatter. The payouts (tribute, the Shatter loot burst and reputation) and the counterattack fight are
    /// added by CW1 step 8 in this same file.
    /// </summary>
    public sealed partial class CrystalWarSystem
    {
        private void ApplyChoice(KeepView view, SiegeChoice choice, KeepStatus before)
        {
            Vector3 heart = view.Center + Vector3.up * KeepGeometry.CoreHeight;
            if (choice == SiegeChoice.Claim)
            {
                CrystalWarSounds.Play(CrystalWarSounds.Clip.Claim, heart, 1f, 1f, 220f);
                if (Game.Fx != null) Game.Fx.Flash(heart, KeepLook.Malik, 9f, 24f, 0.6f);
                Banner(view.Definition.title.ToUpperInvariant() + " CLAIMED", "Your colours fly over the keep. Tribute builds up at the Heartshard; the syndicate will come back once.", KeepLook.Malik, 7f);
            }
            else
            {
                CrystalWarSounds.Play(CrystalWarSounds.Clip.Shatter, heart, 1f, 1f, 240f);
                if (Game.Fx != null) Game.Fx.GlassBurst(heart, KeepLook.Glow(view.Family), 120);
                if (Game.Cam != null) Game.Cam.Shake(0.6f);
                Banner("HEARTSHARD SHATTERED", view.Definition.title + " lies in ruins. The syndicate will rebuild it in seven in-game days.", UIKit.Pink, 7f);
            }
        }

        /// <summary>The Heartshard of a claimed keep pays out its stored tribute.</summary>
        private void CollectTributeAt(KeepView view)
        {
            Note("Tribute collection arrives with CW1 step 8.", 3f);
        }
    }
}
