using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>One beat of a finisher: a pose, how long it lasts and when it connects.</summary>
    public struct FinishBeat
    {
        public MeleeAnim Anim;
        public bool Mirror;
        public float Seconds;
        public float HitAt;

        public FinishBeat(MeleeAnim anim, float seconds, float hitAt, bool mirror = false)
        {
            Anim = anim;
            Seconds = seconds;
            HitAt = hitAt;
            Mirror = mirror;
        }
    }

    /// <summary>
    /// The rules of Malik's close combat, free of the engine: which heavy hit ends which chain of light hits, how far a
    /// swing carries him to his target, when a guard counts as a parry, who can be finished and how, and how every hit
    /// feels (pause, camera kick, the way the body is pushed). Tested by LookMeleeTests.
    /// </summary>
    public static class MeleeComboRules
    {
        // ------------------------------------------------------------------ the combo tree

        /// <summary>Seconds after a swing in which the next one still belongs to the same chain.</summary>
        public const float LinkSeconds = 0.8f;
        /// <summary>Share of the recovery after which a heavy may end the chain, whatever the light hit allows.</summary>
        public const float EnderCancel = 0.25f;

        private static MeleeMove Ender(string name, MeleeAnim anim, float windup, float active, float recovery, float damage, float poise, float stamina,
            float range, float arc, float lunge, float force, bool down)
        {
            return new MeleeMove
            {
                Name = name, Kind = MoveKind.Heavy, Anim = anim, Windup = windup, Active = active, Recovery = recovery, Damage = damage, Poise = poise,
                Stamina = stamina, Range = range, Arc = arc, Lunge = lunge, Force = force, Knockdown = down, HyperArmor = true, CancelAt = 0.5f
            };
        }

        // Each row: after one light (opens the guard), after two (throws up), after three or more (the big end), heavy after heavy.
        private static readonly MeleeMove[] FistEnders =
        {
            Ender("Breaker kick", MeleeAnim.Kick, 0.17f, 0.1f, 0.32f, 1.8f, 4.5f, 13f, 1.9f, 85f, 0.9f, 9f, false),
            Ender("Skyward fist", MeleeAnim.Uppercut, 0.2f, 0.12f, 0.38f, 2.2f, 3.6f, 15f, 1.7f, 95f, 0.6f, 13f, true),
            Ender("Whirling backfist", MeleeAnim.SpinSlash, 0.2f, 0.2f, 0.36f, 2.4f, 5f, 18f, 1.9f, 320f, 0.5f, 9f, false),
            Ender("Ground breaker", MeleeAnim.Slam, 0.32f, 0.14f, 0.46f, 2.6f, 6f, 22f, 2.6f, 320f, 0.4f, 8f, false)
        };

        private static readonly MeleeMove[] BladeEnders =
        {
            Ender("Rift kick", MeleeAnim.Kick, 0.15f, 0.1f, 0.28f, 1.5f, 4.5f, 12f, 1.9f, 85f, 0.9f, 9f, false),
            Ender("Fang rise", MeleeAnim.RisingSlash, 0.16f, 0.12f, 0.32f, 2.3f, 3f, 14f, 1.9f, 110f, 0.7f, 12f, true),
            Ender("Rift whirl", MeleeAnim.SpinSlash, 0.18f, 0.24f, 0.34f, 2.8f, 4f, 18f, 1.9f, 320f, 0.5f, 7f, false),
            Ender("Twin drive", MeleeAnim.Thrust, 0.2f, 0.12f, 0.38f, 2.7f, 3f, 18f, 2.2f, 60f, 2f, 8f, false)
        };

        private static readonly MeleeMove[] BluntEnders =
        {
            Ender("Gut ram", MeleeAnim.ShieldBash, 0.2f, 0.12f, 0.34f, 1.5f, 5f, 15f, 1.9f, 85f, 0.8f, 8f, false),
            Ender("Skylifter", MeleeAnim.RisingSlash, 0.26f, 0.14f, 0.42f, 2.2f, 5f, 19f, 2.1f, 110f, 0.6f, 14f, true),
            Ender("Out of the park", MeleeAnim.HomeRun, 0.32f, 0.16f, 0.48f, 2.9f, 6f, 23f, 2.2f, 170f, 0.6f, 14f, true),
            Ender("Pavement drop", MeleeAnim.Slam, 0.36f, 0.14f, 0.5f, 2.8f, 7f, 25f, 2.6f, 320f, 0.4f, 9f, false)
        };

        private static readonly MeleeMove[] KatanaEnders =
        {
            Ender("Aster kick", MeleeAnim.Kick, 0.15f, 0.1f, 0.28f, 1.4f, 4.5f, 12f, 1.9f, 85f, 0.9f, 9f, false),
            Ender("Aster ascent", MeleeAnim.RisingSlash, 0.17f, 0.12f, 0.34f, 2.3f, 3.2f, 16f, 2.5f, 120f, 0.8f, 12f, true),
            Ender("Aster ring", MeleeAnim.SpinSlash, 0.2f, 0.26f, 0.36f, 2.9f, 4.2f, 21f, 2.6f, 320f, 0.6f, 7f, false),
            Ender("Falling star", MeleeAnim.Overhead, 0.24f, 0.12f, 0.4f, 2.8f, 5f, 20f, 2.5f, 85f, 1.2f, 10f, false)
        };

        private static readonly MeleeMove[] MaulEnders =
        {
            Ender("Shaft ram", MeleeAnim.ShieldBash, 0.26f, 0.12f, 0.38f, 1.2f, 5f, 18f, 2f, 85f, 0.8f, 9f, false),
            Ender("Quake lift", MeleeAnim.RisingSlash, 0.34f, 0.16f, 0.48f, 1.8f, 6f, 25f, 2.5f, 120f, 0.5f, 14f, true),
            Ender("Worldbreaker", MeleeAnim.Slam, 0.42f, 0.16f, 0.58f, 2.6f, 9f, 31f, 3.3f, 320f, 0.4f, 12f, true),
            Ender("Grinder", MeleeAnim.SpinSlash, 0.36f, 0.3f, 0.48f, 2.1f, 6f, 28f, 2.7f, 320f, 0.4f, 11f, false)
        };

        private static readonly MeleeMove[] GauntletEnders =
        {
            Ender("Shock kick", MeleeAnim.Kick, 0.15f, 0.1f, 0.28f, 1.6f, 4.5f, 12f, 1.9f, 85f, 0.9f, 9f, false),
            Ender("Arc riser", MeleeAnim.Uppercut, 0.18f, 0.12f, 0.34f, 2.1f, 4f, 14f, 1.8f, 95f, 0.6f, 13f, true),
            Ender("Thunderfall", MeleeAnim.Slam, 0.28f, 0.14f, 0.44f, 2.7f, 7f, 21f, 3f, 320f, 0.5f, 9f, false),
            Ender("Storm clap", MeleeAnim.ShieldBash, 0.2f, 0.12f, 0.36f, 2.3f, 5f, 18f, 2.6f, 120f, 0.7f, 10f, false)
        };

        /// <summary>The four enders of a weapon class.</summary>
        public static MeleeMove[] Enders(MeleeClass c)
        {
            if (GauntletMoves.Is(c)) return GauntletMoves.Enders(c);
            switch (c)
            {
                case MeleeClass.Blade: return BladeEnders;
                case MeleeClass.Blunt: return BluntEnders;
                case MeleeClass.Katana: return KatanaEnders;
                case MeleeClass.Maul: return MaulEnders;
                case MeleeClass.Gauntlet: return GauntletEnders;
                default: return FistEnders;
            }
        }

        /// <summary>The heavy hit that follows this many light (or heavy) hits, or null for the plain heavy that starts a chain.</summary>
        public static MeleeMove EnderFor(MeleeClass c, int lights, int heavies)
        {
            MeleeMove[] e = Enders(c);
            if (lights > 0) return e[Mathf.Min(lights, 3) - 1];
            return heavies > 0 ? e[3] : null;
        }

        /// <summary>True for a move of the tables above (its name is shown when it lands).</summary>
        public static bool IsEnder(MeleeClass c, MeleeMove m)
        {
            if (m == null) return false;
            MeleeMove[] e = Enders(c);
            for (int i = 0; i < e.Length; i++) if (e[i].Name == m.Name) return true;
            return false;
        }

        /// <summary>A move whose hit is the body, not the weapon in hand (a kick, a ram): the blade line is not asked.</summary>
        public static bool BodyHit(MeleeAnim anim)
        {
            return anim == MeleeAnim.Kick || anim == MeleeAnim.ShieldBash;
        }

        // ------------------------------------------------------------------ the counter of hits in a row

        /// <summary>Seconds without a hit until the count starts again.</summary>
        public const float ComboKeep = 3.2f;

        /// <summary>Damage factor for the hits so far: one percent each from the third on, at most a quarter more.</summary>
        public static float ComboBonus(int hits)
        {
            return 1f + 0.01f * Mathf.Clamp(hits - 2, 0, 25);
        }

        // ------------------------------------------------------------------ soft lock and closing the gap

        /// <summary>How far the soft lock looks for an enemy (metres).</summary>
        public const float SoftRange = 5.4f;
        public const float SoftAngle = 110f;

        /// <summary>Lower is better. The stick (or the keys) says more than the camera, the enemy already picked keeps a small lead.</summary>
        public static float SoftScore(float dist, float cameraAngle, float stickAngle, bool stick, bool current)
        {
            float angle = stick ? stickAngle * 0.75f + cameraAngle * 0.25f : cameraAngle;
            return dist + angle * 0.035f - (current ? 0.7f : 0f);
        }

        /// <summary>How far a swing may carry him: its own lunge, or the gap to the target up to a limit.</summary>
        public static float Reach(MeleeMove m, float gap)
        {
            if (m == null) return 0f;
            float most = m.Kind == MoveKind.Light ? 2.6f : (m.Kind == MoveKind.Riposte ? 3.6f : 3.2f);
            return Mathf.Max(m.Lunge, Mathf.Clamp(gap, 0f, most));
        }

        // ------------------------------------------------------------------ parry

        /// <summary>Raising the guard again within this time gives no parry, so hammering the button does not work.</summary>
        public const float GuardMash = 0.35f;
        /// <summary>How long a parried enemy is open to the counter hit, and from how far.</summary>
        public const float CounterSeconds = 1.8f;
        public const float CounterReach = 4.3f;

        public static bool ParryArmed(float now, float lastPress)
        {
            return now - lastPress > GuardMash;
        }

        // ------------------------------------------------------------------ finishers

        /// <summary>How long an enemy whose balance broke stays open, and from how far it can be finished.</summary>
        public const float FinishSeconds = 1.5f;

        /// <summary>The body a weapon has to meet on a person (creatures bring their own size).</summary>
        public const float PersonHeight = 1.78f, PersonRadius = 0.27f;

        public const float FinishReach = 3.6f;
        /// <summary>Seconds of the dash to the enemy, and where he stands for the first beat.</summary>
        public const float FinishDash = 0.14f;
        public const float FinishStand = 1.05f;

        /// <summary>Share of the enemy's full health the last beat takes: everything for an ordinary one.</summary>
        public static float FinishShare(bool bossLike, bool elite)
        {
            return bossLike ? 0.05f : (elite ? 0.34f : 1.2f);
        }

        private static readonly FinishBeat[][] FistFinish =
        {
            new[] { new FinishBeat(MeleeAnim.Hook, 0.34f, 0.15f), new FinishBeat(MeleeAnim.Uppercut, 0.62f, 0.24f) },
            new[] { new FinishBeat(MeleeAnim.Cross, 0.28f, 0.12f), new FinishBeat(MeleeAnim.Hook, 0.32f, 0.14f), new FinishBeat(MeleeAnim.Kick, 0.6f, 0.2f) }
        };

        private static readonly FinishBeat[][] BladeFinish =
        {
            new[] { new FinishBeat(MeleeAnim.Stab, 0.4f, 0.18f), new FinishBeat(MeleeAnim.SlashLeft, 0.58f, 0.2f) },
            new[] { new FinishBeat(MeleeAnim.Kick, 0.36f, 0.16f), new FinishBeat(MeleeAnim.SpinSlash, 0.66f, 0.26f) }
        };

        private static readonly FinishBeat[][] KatanaFinish =
        {
            new[] { new FinishBeat(MeleeAnim.SlashRight, 0.34f, 0.15f), new FinishBeat(MeleeAnim.SpinSlash, 0.72f, 0.28f) },
            new[] { new FinishBeat(MeleeAnim.Thrust, 0.42f, 0.2f), new FinishBeat(MeleeAnim.RisingSlash, 0.66f, 0.22f) }
        };

        private static readonly FinishBeat[][] BluntFinish =
        {
            new[] { new FinishBeat(MeleeAnim.ShieldBash, 0.36f, 0.17f), new FinishBeat(MeleeAnim.HomeRun, 0.74f, 0.32f) },
            new[] { new FinishBeat(MeleeAnim.SlashLeft, 0.36f, 0.17f), new FinishBeat(MeleeAnim.Slam, 0.78f, 0.34f) }
        };

        private static readonly FinishBeat[][] GauntletFinish =
        {
            new[] { new FinishBeat(MeleeAnim.Hook, 0.3f, 0.13f), new FinishBeat(MeleeAnim.Slam, 0.7f, 0.3f) },
            new[] { new FinishBeat(MeleeAnim.Uppercut, 0.36f, 0.16f), new FinishBeat(MeleeAnim.ShieldBash, 0.6f, 0.22f) }
        };

        private static readonly FinishBeat[][] GunFinish =
        {
            new[] { new FinishBeat(MeleeAnim.Hook, 0.32f, 0.14f), new FinishBeat(MeleeAnim.Kick, 0.6f, 0.2f) },
            new[] { new FinishBeat(MeleeAnim.Kick, 0.38f, 0.17f), new FinishBeat(MeleeAnim.Hook, 0.56f, 0.2f) }
        };

        // A beast: one leap and a heavy strike from above.
        private static readonly FinishBeat[][] BeastFinish =
        {
            new[] { new FinishBeat(MeleeAnim.Slam, 0.78f, 0.34f) },
            new[] { new FinishBeat(MeleeAnim.Hook, 0.3f, 0.14f), new FinishBeat(MeleeAnim.Slam, 0.74f, 0.32f) }
        };

        /// <summary>The beats of a finisher; the variant alternates so two in a row never look the same.</summary>
        public static FinishBeat[] Finisher(MeleeClass c, bool gun, bool beast, int variant)
        {
            FinishBeat[][] set;
            if (beast) set = BeastFinish;
            else if (gun) set = GunFinish;
            else
            {
                switch (c)
                {
                    case MeleeClass.Blade: set = BladeFinish; break;
                    case MeleeClass.Katana: set = KatanaFinish; break;
                    case MeleeClass.Blunt:
                    case MeleeClass.Maul: set = BluntFinish; break;
                    case MeleeClass.Gauntlet:
                    case MeleeClass.StormCannon:
                    case MeleeClass.VoidFist:
                    case MeleeClass.GlassShield: set = GauntletFinish; break;
                    case MeleeClass.EmberBlade:
                    case MeleeClass.EmberClaws:
                    case MeleeClass.GlassFans: set = BladeFinish; break;
                    case MeleeClass.StormSpear:
                    case MeleeClass.GlassBow:
                    case MeleeClass.StormWhip:
                    case MeleeClass.VoidScythe: set = KatanaFinish; break;
                    case MeleeClass.EmberMaul:
                    case MeleeClass.VoidHook: set = BluntFinish; break;
                    default: set = FistFinish; break;
                }
            }
            return set[(variant & 0x7fffffff) % set.Length];
        }

        public static float Length(FinishBeat[] beats)
        {
            float s = 0f;
            for (int i = 0; beats != null && i < beats.Length; i++) s += beats[i].Seconds;
            return s;
        }

        // ------------------------------------------------------------------ how a hit feels

        /// <summary>The short pause of a landed hit in seconds.</summary>
        public static float Pause(MoveKind kind, bool killed, bool broke, bool reduced)
        {
            float s = kind == MoveKind.Riposte ? 0.085f : (kind == MoveKind.Heavy ? 0.056f : 0.034f);
            if (broke) s += 0.014f;
            if (killed) s += 0.014f;
            return Mathf.Min(s, 0.1f) * (reduced ? 0.35f : 1f);
        }

        /// <summary>The way the weapon travels when it connects (x right, y up, z forward).</summary>
        public static Vector3 SwingDirection(MeleeAnim anim, bool mirror)
        {
            Vector3 d;
            switch (anim)
            {
                case MeleeAnim.SlashRight: d = new Vector3(-1f, -0.15f, 0.35f); break;
                case MeleeAnim.SlashLeft: d = new Vector3(1f, -0.1f, 0.35f); break;
                case MeleeAnim.Hook: d = new Vector3(-0.8f, 0.08f, 0.6f); break;
                case MeleeAnim.HomeRun: d = new Vector3(-0.9f, 0.18f, 0.45f); break;
                case MeleeAnim.SpinSlash: d = new Vector3(-0.9f, 0f, 0.42f); break;
                case MeleeAnim.Overhead: d = new Vector3(0f, -0.8f, 0.6f); break;
                case MeleeAnim.Slam: d = new Vector3(0f, -0.6f, 0.55f); break;
                case MeleeAnim.Uppercut: d = new Vector3(-0.1f, 0.95f, 0.4f); break;
                case MeleeAnim.RisingSlash: d = new Vector3(-0.35f, 0.95f, 0.4f); break;
                case MeleeAnim.Kick: d = new Vector3(0f, 0.12f, 1f); break;
                default: d = new Vector3(0f, 0f, 1f); break;
            }
            if (mirror) d.x = -d.x;
            return d.normalized;
        }

        /// <summary>
        /// The world direction a hit pushes the body: mostly away from the attacker, bent to the side and up or down by the
        /// swing. It always stays within 60 degrees of the flat line from attacker to target, launchers excepted.
        /// </summary>
        public static Vector3 HitDirection(Vector3 away, MeleeAnim anim, bool mirror)
        {
            Vector3 f = new Vector3(away.x, 0f, away.z);
            if (f.sqrMagnitude < 1e-6f) return away;
            f = f.normalized;
            Vector3 right = new Vector3(f.z, 0f, -f.x);
            Vector3 s = SwingDirection(anim, mirror);
            Vector3 d = f * Mathf.Max(0.62f, s.z) + right * (s.x * 0.62f) + Vector3.up * (s.y * (s.y > 0f ? 0.9f : 0.35f));
            return d.normalized;
        }

        /// <summary>The camera's kick in degrees (x down, y right, z roll) for a landed hit.</summary>
        public static Vector3 CameraKick(MeleeAnim anim, bool mirror, bool heavy)
        {
            Vector3 s = SwingDirection(anim, mirror);
            float k = heavy ? 1.75f : 1f;
            return new Vector3(-s.y * 1.5f - (Mathf.Abs(s.x) < 0.2f && Mathf.Abs(s.y) < 0.3f ? 0.7f : 0f), s.x * 1.3f, -s.x * 1.2f) * k;
        }

        /// <summary>How far a hit shoves the one it hits (metres), by its force.</summary>
        public static float Shove(float force, bool broke, float bodyRadius)
        {
            float m = Mathf.Lerp(0.12f, 0.75f, Mathf.InverseLerp(1f, 12f, force)) + (broke ? 0.35f : 0f);
            return m * Mathf.Clamp01(0.45f / Mathf.Max(0.3f, bodyRadius));
        }

        /// <summary>How strongly the body reels, 0.6 for a jab to 1.5 when its balance breaks.</summary>
        public static float ReelPower(float force, bool heavy, bool broke)
        {
            if (broke) return 1.5f;
            return Mathf.Clamp(0.6f + Mathf.InverseLerp(1f, 10f, force) * 0.35f + (heavy ? 0.25f : 0f), 0.6f, 1.25f);
        }
    }
}
