using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>What one frame of feeding brought.</summary>
    public enum TameEvent
    {
        /// <summary>Nothing new.</summary>
        None,
        /// <summary>The crystal was let go at the right moment: one beat done.</summary>
        Fed,
        /// <summary>Let go too early or held too long. The beat is still open.</summary>
        Missed,
        /// <summary>The third miss, or the player walked away: it runs off.</summary>
        Lost,
        /// <summary>The third beat: it is tame.</summary>
        Tamed
    }

    /// <summary>
    /// The rules of taming a wild animal: when it kneels, and the three short beats in which the player offers it a
    /// crystal. Hold the use button and the crystal grows, let go while it fits the ring. Plain values, tested offline.
    /// </summary>
    public sealed class TamingRules
    {
        /// <summary>Below this share of its health a wild one kneels.</summary>
        public const float KneelAt = PetHeartRules.TameHealth;
        /// <summary>Beats of a taming, and the miss at which it runs off.</summary>
        public const int Beats = 3, Misses = 3;
        /// <summary>The crystal fits between these two sizes (0 to 1).</summary>
        public const float BandLow = 0.60f, BandHigh = 0.93f;
        /// <summary>A press shorter than this is not an offer yet (the press that started it, a slip).</summary>
        public const float Slip = 0.14f;
        /// <summary>Metres at which the player has walked away.</summary>
        public const float LeaveAt = 5f;
        /// <summary>Seconds a kneeling animal waits for him.</summary>
        public const float KneelSeconds = 30f;
        /// <summary>Calming: how close, how long, and the pause after it ran off (metres, seconds, seconds).</summary>
        public const float CalmRange = 7f, CalmSeconds = 2.6f, Shy = 25f;

        /// <summary>Beats done.</summary>
        public int Fed { get; private set; }
        /// <summary>Misses so far.</summary>
        public int Missed { get; private set; }
        /// <summary>The size of the crystal in his hand, 0 to 1.</summary>
        public float Grow { get; private set; }
        /// <summary>True while the crystal has the right size.</summary>
        public bool Fits { get { return Grow >= BandLow && Grow <= BandHigh; } }

        private float _held;
        private bool _wait;

        /// <summary>How calm it is, 0 wild to 1 tame. The crystals show it.</summary>
        public float Calm { get { return Mathf.Clamp01((Fed + (Fits ? 0.25f : 0f)) / Beats); } }

        /// <summary>A new taming. The press that started it has to be let go or runs on as the first offer.</summary>
        public void Begin()
        {
            Fed = 0;
            Missed = 0;
            Grow = 0f;
            _held = 0f;
            _wait = false;
        }

        /// <summary>Seconds the crystal needs to grow to full size: every beat is a little quicker.</summary>
        public static float GrowSeconds(int beat) { return Mathf.Max(0.9f, 1.55f - 0.22f * Mathf.Max(0, beat)); }

        /// <summary>One frame. held is the use button, distance the metres to the animal.</summary>
        public TameEvent Tick(bool held, float dt, float distance)
        {
            if (distance > LeaveAt) return TameEvent.Lost;
            if (_wait)
            {
                // After a miss the button has to come up once.
                if (!held) _wait = false;
                return TameEvent.None;
            }
            if (held)
            {
                _held += Mathf.Max(0f, dt);
                Grow = Mathf.Clamp01(_held / GrowSeconds(Fed));
                if (Grow < 1f) return TameEvent.None;
                _wait = true;
                return Miss();
            }
            if (_held <= 0f) return TameEvent.None;
            bool slip = _held < Slip, fits = Fits;
            if (slip || !fits)
            {
                if (!slip) return Miss();
                _held = 0f;
                Grow = 0f;
                return TameEvent.None;
            }
            _held = 0f;
            Grow = 0f;
            Fed++;
            return Fed >= Beats ? TameEvent.Tamed : TameEvent.Fed;
        }

        private TameEvent Miss()
        {
            _held = 0f;
            Grow = 0f;
            Missed++;
            return Missed >= Misses ? TameEvent.Lost : TameEvent.Missed;
        }

        /// <summary>
        /// May this wild animal be tamed at all? Only an ordinary one of a kind that bonds and that he has not got yet. A
        /// marked one belongs to a quest, an event or a boss: only free animals, the calm ones of a habitat and those of
        /// the sanctuary near the start count (its sparring partner does not).
        /// </summary>
        public static bool Free(string species, bool elite, bool boss, bool owned, bool ambient, string tag)
        {
            if (elite || boss || owned || !PetHeartRules.Tameable(species)) return false;
            if (string.IsNullOrEmpty(tag)) return ambient;
            return tag == DebugTag || tag == SanctuaryTag || tag.StartsWith("04b/habitat/", System.StringComparison.Ordinal);
        }

        /// <summary>The mark of the animals the debug page puts down.</summary>
        public const string DebugTag = "pet_debug";

        /// <summary>The mark of the calm animals at the sanctuary near the start (StarterHabitat).</summary>
        public const string SanctuaryTag = "starter01c_habitat";

        /// <summary>The calming meter: it fills while he crouches close to one that has not noticed a fight, else it sinks.</summary>
        public static float CalmStep(float calm, float dt, bool crouched, bool provoked, float distance)
        {
            bool on = crouched && !provoked && distance <= CalmRange;
            return Mathf.Clamp01(calm + Mathf.Max(0f, dt) * (on ? 1f / CalmSeconds : -0.8f));
        }

        /// <summary>
        /// How strong its crystals burn this moment: wild ones flicker hard and uneven, every beat takes some of it away,
        /// a tame one glows steadily.
        /// </summary>
        public static float Flicker(float time, float calm)
        {
            float wild = 1f - Mathf.Clamp01(calm);
            float a = Mathf.Sin(time * 23f) * 0.5f + Mathf.Sin(time * 37.3f + 1.7f) * 0.3f + Mathf.Sin(time * 61f + 0.4f) * 0.2f;
            return 1f + wild * 0.75f * a + (1f - wild) * 0.08f * Mathf.Sin(time * 2.2f);
        }
    }

    /// <summary>
    /// Short forms of what a companion says about itself, for the small card on the HUD (one line of at most 30 letters).
    /// The full sentence stands on the BONDS page. Engine-free, tested offline.
    /// </summary>
    public static class PetCardText
    {
        /// <summary>The most letters a line of the card holds.</summary>
        public const int MaxLetters = 30;

        /// <summary>The short form of a reason why it does not follow. call is how it is called ("hold N").</summary>
        public static string Short(string reason, string call)
        {
            if (string.IsNullOrEmpty(reason)) return "";
            if (reason.StartsWith("back in", System.StringComparison.Ordinal) && reason.IndexOf(',') > 0) return reason.Substring(0, reason.IndexOf(','));
            if (reason.StartsWith("hurt:", System.StringComparison.Ordinal)) return "hurt, stays behind you";
            if (Has(reason, "BONDS page")) return "call it in Pause, BONDS";
            if (Has(reason, "safe ground")) return "joins you in a moment";
            if (Has(reason, "fell behind")) return "fell behind, " + call;
            if (Has(reason, "lost your trail")) return "lost your trail, " + call;
            if (Has(reason, "stuck")) return "is stuck, " + call;
            if (Has(reason, "cross the heat") || Has(reason, "jump that heat")) return "too hot, takes another way";
            if (Has(reason, "climb")) return "cannot climb there";
            if (Has(reason, "drop")) return "slipped down, " + call;
            if (Has(reason, "obstacle")) return "something is in its way";
            if (Has(reason, "reach you")) return "no way here, " + call;
            return reason.Length <= MaxLetters ? reason : "cannot follow, " + call;
        }

        /// <summary>The largest letter size at which a text of this width at `size` still fits, never below `least`.</summary>
        public static int Fit(float width, float room, int size, int least)
        {
            if (width <= room || width <= 0f) return size;
            return Mathf.Clamp(Mathf.FloorToInt(size * room / width), least, size);
        }

        private static bool Has(string text, string part) { return text.IndexOf(part, System.StringComparison.OrdinalIgnoreCase) >= 0; }
    }
}
