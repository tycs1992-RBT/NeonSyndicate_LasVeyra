using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>How much of the screen is filled during play: only what matters now, or everything all the time.</summary>
    public enum ScreenMode
    {
        /// <summary>Only what matters now.</summary>
        Calm = 0,
        /// <summary>Everything, as it was before.</summary>
        Full = 1
    }

    /// <summary>One part of the playing screen that can fade on its own. World is everything that never fades (bars over enemies, crosshair, pins).</summary>
    public enum CalmBlock
    {
        World, Health, HealthBig, Stamina, Energy, Tonics, PowerLine, Strains, Wanted, Money, Weapon, WeaponLine, Resonance, Map, Compass,
        RouteHint, Pet, PetDetail, Ward, Gadgets, ArmIcon, Score, Lead, Tracker, Objective, Lumen, Rewards, SiteHint, Count
    }

    /// <summary>
    /// What is going on right now, read once per frame. Shares run from 0 to 1. For every block it also knows how many
    /// seconds ago its content changed.
    /// </summary>
    public sealed class CalmFacts
    {
        /// <summary>The player asks for everything: the HUD key, the map key or the phone.</summary>
        public bool Held;
        /// <summary>A scene plays: only spoken lines stay.</summary>
        public bool Scene;
        /// <summary>What the player is in the middle of.</summary>
        public bool Fight, Siege, Vehicle, Flying, Aiming, Wanted, Veil, ThirdEye;
        /// <summary>The slim compass stands in for the map (on foot, not wanted, above ground).</summary>
        public bool Slim;
        /// <summary>The fight for a fort or a relay runs: its line counts the wardens.</summary>
        public bool SiteBusy;
        /// <summary>The card of a gun on the ground is open (it needs the whole right side).</summary>
        public bool Pickup;
        /// <summary>The cover panel is up, and its line about the edge.</summary>
        public bool InCover, CoverHint;
        /// <summary>The panel of a fused ride is up at the right side.</summary>
        public bool Fusion;
        /// <summary>What the player has with him, and what of it is in use, broken or recharging.</summary>
        public bool HasPet, PetDown, HasGadget, GadgetBusy, WardBusy, ArmBusy, LowCharge;
        /// <summary>How full the bars are.</summary>
        public float Health = 1f, Stamina = 1f, Energy = 1f, PetHealth = 1f;

        private const float Long = 999f;
        private readonly float[] _since = new float[(int)CalmBlock.Count];

        /// <summary>A calm moment in which nothing has changed for long.</summary>
        public CalmFacts() { Forget(); }

        /// <summary>Back to a calm moment: nothing goes on, every bar is full. What the player has with him stays.</summary>
        public void Quiet()
        {
            Held = Scene = Fight = Siege = Vehicle = Flying = Aiming = Wanted = Veil = ThirdEye = false;
            SiteBusy = Pickup = InCover = CoverHint = Fusion = PetDown = GadgetBusy = WardBusy = ArmBusy = LowCharge = false;
            Health = Stamina = Energy = PetHealth = 1f;
            Forget();
        }

        /// <summary>Nothing changed for a long time.</summary>
        public void Forget() { for (int i = 0; i < _since.Length; i++) _since[i] = Long; }

        /// <summary>The content of this block has just changed.</summary>
        public void Note(CalmBlock block) { _since[(int)block] = 0f; }

        /// <summary>Seconds since the content of this block changed.</summary>
        public float Since(CalmBlock block) { return _since[(int)block]; }

        /// <summary>Time goes on.</summary>
        public void Tick(float dt) { for (int i = 0; i < _since.Length; i++) _since[i] = Mathf.Min(Long, _since[i] + dt); }

        /// <summary>A fight or a siege: the player needs everything that helps in one.</summary>
        public bool Busy { get { return Fight || Siege; } }
    }

    /// <summary>
    /// The calm screen: how visible every block of the HUD should be (0 to 1) in a situation, and how it gets there. Pure
    /// and tested; CalmHud reads the situation and Hud draws with the result.
    /// </summary>
    public static class CalmRules
    {
        /// <summary>How long a fade takes.</summary>
        public const float FadeSeconds = 0.25f;
        /// <summary>A block waits this long before it starts to fade out, so it never flickers.</summary>
        public const float HoldSeconds = 0.4f;
        /// <summary>How visible quiet things are: full health, the name of a weapon nobody uses.</summary>
        public const float Quiet = 0.5f;
        /// <summary>Below this share health or a pet counts as hurt.</summary>
        public const float Hurt = 0.6f;
        private const float Full = 0.985f;

        /// <summary>Seconds a block stays after its content changed.</summary>
        public static float Keep(CalmBlock b)
        {
            switch (b)
            {
                case CalmBlock.Weapon:
                case CalmBlock.Resonance:
                case CalmBlock.PetDetail:
                case CalmBlock.ArmIcon:
                case CalmBlock.PowerLine: return 6f;
                case CalmBlock.Lead:
                case CalmBlock.Tracker:
                case CalmBlock.Objective:
                case CalmBlock.Compass: return 8f;
                case CalmBlock.Rewards: return 10f;
                case CalmBlock.SiteHint: return 12f;
                case CalmBlock.Stamina:
                case CalmBlock.Energy: return 1.5f;
                default: return 4f;
            }
        }

        private static bool Fresh(CalmFacts f, CalmBlock b) { return f.Since(b) < Keep(b); }

        private static float On(bool yes) { return yes ? 1f : 0f; }

        /// <summary>How visible the block should be now, 0 to 1.</summary>
        public static float Want(CalmBlock b, CalmFacts f)
        {
            if (b == CalmBlock.World) return 1f;
            if (f.Scene) return b == CalmBlock.Objective ? 1f : 0f;
            // The map and the slim compass share one place, whatever is held.
            if (b == CalmBlock.Map) return On(!f.Slim);
            if (b == CalmBlock.RouteHint) return On(!f.Slim);
            if (b == CalmBlock.Compass) return !f.Slim ? 0f : f.Held || Fresh(f, b) ? 1f : f.Busy ? 0.45f : 0.85f;
            if (b == CalmBlock.WeaponLine) return f.Held || f.Vehicle || Want(CalmBlock.Weapon, f) > 0f ? 0f : Quiet;
            if (b == CalmBlock.Pet) return !f.HasPet || Want(CalmBlock.PetDetail, f) > 0f ? 0f : f.Vehicle ? Quiet : 0.8f;
            if (b == CalmBlock.PetDetail) return On(f.HasPet && (f.Held || f.PetDown || f.PetHealth < Hurt || (f.Busy && !f.Vehicle) || Fresh(f, b)));
            if (b == CalmBlock.Gadgets) return On(f.HasGadget && !f.Vehicle && !f.Pickup && (f.Held || f.GadgetBusy || f.Busy || Fresh(f, b)));
            if (f.Held) return 1f;
            switch (b)
            {
                case CalmBlock.Health: return f.Busy || f.Health < Full || Fresh(f, b) ? 1f : Quiet;
                case CalmBlock.HealthBig: return On(f.Busy || f.Health < Hurt || Fresh(f, CalmBlock.Health));
                case CalmBlock.Stamina: return On(!f.Vehicle && (f.Busy || f.Stamina < Full || Fresh(f, b)));
                case CalmBlock.Energy: return On(f.Busy || f.Veil || f.ThirdEye || f.Energy < Full || Fresh(f, b));
                case CalmBlock.Tonics: return On((f.Busy && !f.Vehicle) || f.Health < Hurt || Fresh(f, b));
                case CalmBlock.PowerLine: return On(f.Busy && f.Slim || (f.Slim && Fresh(f, b)));
                case CalmBlock.Strains: return On(f.Busy || Fresh(f, b));
                case CalmBlock.Wanted: return On(f.Wanted || Fresh(f, b));
                case CalmBlock.Weapon: return On(f.Aiming || Fresh(f, b) || (f.Busy && !f.Vehicle));
                case CalmBlock.Resonance: return On(!f.Vehicle && ((f.Busy && f.LowCharge) || Fresh(f, b)));
                case CalmBlock.Ward: return On(f.WardBusy || f.Busy || Fresh(f, b));
                case CalmBlock.ArmIcon: return On(f.ArmBusy || f.Busy || Fresh(f, b));
                case CalmBlock.Objective: return Fresh(f, b) ? 1f : 0.65f;
                case CalmBlock.Rewards: return On(!f.Busy && Fresh(f, b));
                case CalmBlock.SiteHint: return On(f.SiteBusy || (!f.Busy && !f.Aiming && !f.Fusion && Fresh(f, b)));
                // Gear score and city tier live in the pause menu.
                case CalmBlock.Score: return 0f;
                default: return On(Fresh(f, b));
            }
        }
    }

    /// <summary>The visibility of one block over time: up in a quarter of a second, down after a short wait, at once when asked.</summary>
    public struct CalmFader
    {
        /// <summary>How visible the block is now, 0 to 1.</summary>
        public float Alpha;
        private float _hold;

        /// <summary>One frame towards what is wanted. now: at once, while the player holds the key.</summary>
        public void Step(float want, float dt, bool now)
        {
            if (now && want >= Alpha) { Alpha = want; _hold = CalmRules.HoldSeconds; return; }
            float step = dt / CalmRules.FadeSeconds;
            if (want >= Alpha - 0.0001f)
            {
                _hold = CalmRules.HoldSeconds;
                Alpha = Mathf.MoveTowards(Alpha, want, step);
                return;
            }
            _hold -= dt;
            if (_hold <= 0f) Alpha = Mathf.MoveTowards(Alpha, want, step);
        }
    }

    /// <summary>
    /// One key with two uses: a short tap (true on release), and holding it. The tap keeps its old meaning.
    /// </summary>
    public struct CalmKey
    {
        /// <summary>Longer than this is a hold, not a tap.</summary>
        public const float TapSeconds = 0.3f;
        /// <summary>Holding counts from here on, so a quick tap does not flash the whole HUD.</summary>
        public const float ShowAfter = 0.12f;
        private float _down;

        /// <summary>The key is held.</summary>
        public bool Holding { get { return _down >= ShowAfter; } }

        /// <summary>One frame. True when the key was tapped (let go before it became a hold).</summary>
        public bool Step(bool down, float dt)
        {
            if (down) { _down += Mathf.Max(dt, 0.0001f); return false; }
            bool tap = _down > 0f && _down < TapSeconds;
            _down = 0f;
            return tap;
        }
    }
}
