using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// How an Echo's made body is coloured: a dark clear crystal person in the deep tone of its family, with brighter edges, a
    /// few lit seams and a bright heart. The made body marks its parts (body glass, bright plates, heart and lines, dark stones);
    /// this gives every part the look's one lit palette cell, so the shader can light their edges, and sets how strong it all is.
    /// Kept well under the hero's own brightness, so an Echo never outshines him and is never taken for an enemy.
    /// </summary>
    public static class EchoLooks
    {
        /// <summary>How strong the family's colour sits in the crystal (1 is the plain colour; above that it washes out).</summary>
        public const float Heart = 0.55f;
        /// <summary>How strong everything that shines is (edges, plates, heart, mask line).</summary>
        public const float Glow = 0.6f;

        /// <summary>The colours of an Echo's body, or null when the pet look it is made from is missing.</summary>
        public static CreatureLook For(int which)
        {
            CreatureLook from = CompanionLooks.For(EchoRules.Form(which), 7, 3);
            if (from == null) return null;
            CreatureLook k = from.Clone();
            // One lit cell for body, plates and heart: the body's parts differ by their kind, not by a pet's hide colours.
            k.Hide = k.Glow;
            k.Belly = k.Glow;
            k.Crystal = k.Glow;
            k.Accent = k.Glow;
            return k;
        }

        /// <summary>The deep tone of its crystal: warm amber, pale storm blue, deep violet (never pink).</summary>
        public static Color Tone(int which)
        {
            switch (which)
            {
                case EchoRules.Ashka: return new Color(1f, 0.55f, 0.20f);
                case EchoRules.Virel: return new Color(0.42f, 0.72f, 1f);
                default: return new Color(0.40f, 0.20f, 1f);
            }
        }

        private static readonly Material[] _glass = new Material[3];

        public static void ResetStatics()
        {
            for (int i = 0; i < _glass.Length; i++)
            {
                if (_glass[i] != null) Object.Destroy(_glass[i]);
                _glass[i] = null;
            }
        }

        /// <summary>What an Echo is made of: the same dark glass with a burning heart as the great crystals of its family's attacks, with a grain for a body.</summary>
        public static Material Glass(int which)
        {
            int i = Mathf.Clamp(which, 0, _glass.Length - 1);
            if (_glass[i] != null) return _glass[i];
            Material from = BigMats.Lit(EchoRules.Family(which));
            if (from == null || !from.HasProperty("_HeartColor")) return null;
            Material m = new Material(from) { name = "Echo crystal " + i };
            if (m.HasProperty("_Scale")) m.SetFloat("_Scale", 0.45f);
            if (m.HasProperty("_Joined")) m.SetFloat("_Joined", 1f);
            if (m.HasProperty("_Frost")) m.SetFloat("_Frost", 0.05f);
            // A whole body shines far more than one crystal: dimmer, and the violet one keeps its violet instead of turning pink.
            Color heart = m.GetColor("_HeartColor");
            m.SetColor("_HeartColor", new Color(heart.r * (which == EchoRules.Onn ? 0.42f : 0.6f), heart.g * 0.6f, heart.b * 0.6f, heart.a));
            _glass[i] = m;
            return m;
        }

        /// <summary>Paints a worn body as this Echo.</summary>
        public static void Paint(LookSuit suit, int which)
        {
            if (suit == null) return;
            suit.Light(Tone(which));
            suit.Tint(Heart, 0f, Glow);
            suit.Glass(Glass(which));
        }
    }
}
