using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// The markers in the middle of the screen when the player hits something: white ticks for a hit, a bigger gold one for
    /// a critical, an orange diamond for the head or a weak point, blue grey bars for armour, flying blue shards when a
    /// plate or part comes off, a grey cross for a hit that did nothing, a closing red ring for a kill and the family's
    /// colour for a burst kill. Each has its own short sound. Fed by the player's resolved hits (CombatFeedbackH8S), by
    /// Underheart bosses (DamageNumbers.ReportAt) and by everything that used the old marker (Hud.HitMarker). Drawn as a HUD
    /// overlay, so it also shows through a scope, from cover and from a vehicle. Hits by pets and gadgets show nothing.
    /// </summary>
    public static class HitMarks
    {
        private static HitMarkKind _kind;
        private static float _at = -99f;
        private static float _scale = 1f;
        private static Color _tint = Color.white;
        private static int _frame = -1;
        private static int _brokeFrame = -1;
        private static int _burstFrame = -1;
        private static Color _burstColor = Color.white;
        private static int _muteFrame = -1;
        private static float _rowUntil = -99f;
        private static bool _hooked;

        /// <summary>The marker on screen, for tests in the running game.</summary>
        public static HitMarkKind Current { get { return Time.unscaledTime - _at < LookGunRules.Life(_kind) ? _kind : HitMarkKind.None; } }

        /// <summary>Clears everything (chained from LookGunFx.ResetStatics).</summary>
        public static void ResetStatics()
        {
            if (_hooked)
            {
                ResonanceSystem.BurstFired -= OnBurst;
                BattleHooks.SetOff -= OnSetOff;
            }
            _hooked = false;
            _kind = HitMarkKind.None;
            _at = -99f;
            _scale = 1f;
            _tint = Color.white;
            _frame = -1;
            _brokeFrame = -1;
            _burstFrame = -1;
            _burstColor = Color.white;
            _muteFrame = -1;
            _rowUntil = -99f;
        }

        /// <summary>Puts the marker on the HUD and listens for bursts (from LookGunFx.Init; safe to call again).</summary>
        public static void Init()
        {
            HudOverlays.Register("hit marks", Draw);
            ResonanceSystem.BurstFired -= OnBurst;
            ResonanceSystem.BurstFired += OnBurst;
            BattleHooks.SetOff -= OnSetOff;
            BattleHooks.SetOff += OnSetOff;
            _hooked = true;
        }

        // ------------------------------------------------------------------ what happened

        /// <summary>One of the player's hits on a character after it resolved: what health and armour took, and whether it was a burst.</summary>
        public static void OnPlayerHit(CharacterBase target, DamageInfo info, float health, float armor, bool burst)
        {
            if (Muted || target == null || target.Health == null || info.Origin != DamageOrigin.Player) return;
            bool killed = !target.Health.IsAlive;
            if (LookGunRules.StatusTick(info.Type == DamageType.Fire || info.Type == DamageType.Power, info.Amount, info.WeaponId, killed)) return;
            bool broke = _brokeFrame == Time.frameCount;
            _brokeFrame = -1;
            Show(new HitFacts { Killed = killed, Burst = burst, Broke = broke, Weak = WeakHit(target, info), Crit = info.Crit, Health = health, Armor = armor }, IsShot(info));
        }

        /// <summary>One of the player's hits on something that is no ordinary character (an Underheart boss, a lure, a vent).</summary>
        public static void OnTargetHit(DamageInfo info, float health, bool burst)
        {
            if (Muted || info.Origin != DamageOrigin.Player) return;
            UBossLockProxy04E boss = Game.UnderBosses != null ? Game.UnderBosses.LockProxy : null;
            bool killed = boss != null && boss.Health != null && !boss.Health.IsAlive;
            Show(new HitFacts { Killed = killed, Burst = burst, Weak = info.Crit || info.Headshot, Health = health }, IsShot(info));
        }

        /// <summary>
        /// A crystal shot reached a target. Characters report themselves (OnPlayerHit) unless a guard ate the whole hit; other
        /// targets, such as practice targets, get the plain marker here.
        /// </summary>
        public static void OnStrike(CharacterHealth health, bool killed)
        {
            if (Muted) return;
            if (health == null)
            {
                Plain(killed);
                return;
            }
            if (health.Owner == null || killed) return;
            if (health.LastBlocked || (health.LastApplied <= 0.001f && health.LastArmorApplied <= 0.001f)) Raise(HitMarkKind.Shield, 1f, LookGunRules.MarkColor(HitMarkKind.Shield));
        }

        /// <summary>The plain marker for everything that reports a hit without details. Does nothing when this frame's hit already showed one.</summary>
        public static void Plain(bool kill)
        {
            if (Muted || _frame == Time.frameCount) return;
            HitMarkKind k = kill ? HitMarkKind.Kill : HitMarkKind.Hit;
            Raise(k, 0.85f, LookGunRules.MarkColor(k));
        }

        /// <summary>A plate or a creature part just came off: the marker of this very hit shows flying shards.</summary>
        public static void NoteBroken()
        {
            _brokeFrame = Time.frameCount;
        }

        /// <summary>Hits between Mute(true) and Mute(false) show no marker (the player's gadgets fire on their own). Never outlasts its frame.</summary>
        public static void Mute(bool on)
        {
            _muteFrame = on ? Time.frameCount : -1;
        }

        private static bool Muted { get { return _muteFrame == Time.frameCount; } }

        /// <summary>A gauntlet, a power or the pet set a mark off: the marker takes the colour of the crystal that did it.</summary>
        private static void OnSetOff(CharacterBase target, WarFamily mark, WarFamily by, BattleSource how)
        {
            if (how == BattleSource.Gun || how == BattleSource.Pet) return;
            _burstFrame = Time.frameCount;
            _burstColor = LookPower.Light(ArmRules.Family((ArmKind)(int)by));
        }

        private static void OnBurst(CharacterBase target, ResonanceState state)
        {
            _burstFrame = Time.frameCount;
            _burstColor = LookPower.Light(LookPower.FamilyOf(state));
        }

        /// <summary>
        /// The head or a weak point was hit. The health component calls every bullet above 1.5 m a head hit, which says
        /// nothing on a tall beast, so there the real weak point is asked.
        /// </summary>
        private static bool WeakHit(CharacterBase target, DamageInfo info)
        {
            if (!info.Headshot || info.Type != DamageType.Bullet) return info.Headshot;
            Creature c = target as Creature;
            return c == null || (c.CRig != null && c.CRig.WeakVolumes != null && c.CRig.OnWeakPoint(info.Point, 0.1f));
        }

        /// <summary>Guns and the blasts of guns; blades, fists and powers get a smaller marker.</summary>
        private static bool IsShot(DamageInfo info)
        {
            return info.Type == DamageType.Bullet || info.Focus04N != CrystalBehavior.None;
        }

        private static void Show(HitFacts facts, bool shot)
        {
            HitMarkKind k = LookGunRules.MarkFor(facts);
            Color c = k == HitMarkKind.BurstKill && _burstFrame == Time.frameCount ? _burstColor : LookGunRules.MarkColor(k);
            Raise(k, shot ? 1f : 0.8f, c);
        }

        private static void Raise(HitMarkKind kind, float scale, Color tint)
        {
            float now = Time.unscaledTime;
            _frame = Time.frameCount;
            if (!LookGunRules.Replaces(_kind, now - _at, kind)) return;
            _kind = kind;
            _at = now;
            _scale = scale;
            _tint = tint;
            LookGunSounds.Mark(kind, scale);
        }

        // ------------------------------------------------------------------ for looking at it

        /// <summary>Shows one marker now, as a hit would.</summary>
        public static void DebugShow(HitMarkKind kind)
        {
            _kind = HitMarkKind.None;
            Raise(kind, 1f, kind == HitMarkKind.BurstKill ? LookPower.Light("storm") : LookGunRules.MarkColor(kind));
        }

        /// <summary>Shows all eight markers side by side, held at their best moment, for a picture.</summary>
        public static void DebugRow(float seconds)
        {
            _rowUntil = Time.unscaledTime + seconds;
        }

        // ------------------------------------------------------------------ drawing

        private static void Draw(float w, float h)
        {
            if (Event.current == null || Event.current.type != EventType.Repaint) return;
            float now = Time.unscaledTime;
            if (now < _rowUntil)
            {
                for (int i = 1; i <= (int)HitMarkKind.BurstKill; i++)
                {
                    HitMarkKind k = (HitMarkKind)i;
                    Vector2 at = new Vector2(w * 0.5f + (i - 4.5f) * 120f, h * 0.62f);
                    Paint(at, k, 0.42f, 1f, k == HitMarkKind.BurstKill ? LookPower.Light("storm") : LookGunRules.MarkColor(k));
                    UIKit.Text(new Rect(at.x - 60f, at.y + 44f, 120f, 26f), k.ToString(), 18, Color.white, TextAnchor.UpperCenter);
                }
            }
            if (_kind == HitMarkKind.None) return;
            float t = (now - _at) / LookGunRules.Life(_kind);
            if (t >= 1f)
            {
                _kind = HitMarkKind.None;
                return;
            }
            Paint(new Vector2(w * 0.5f, h * 0.5f), _kind, Mathf.Max(0f, t), _scale, _tint);
        }

        private static void Paint(Vector2 c, HitMarkKind kind, float t, float s, Color col)
        {
            float a = LookGunRules.MarkerAlpha(t), jump = LookGunRules.EaseOut(t * 2.4f);
            switch (kind)
            {
                case HitMarkKind.Crit:
                    Ticks(c, 45f, Mathf.Lerp(6f, 14f, jump) * s, 14f * s, 3.6f * s, col, a);
                    Ticks(c, 0f, Mathf.Lerp(6f, 17f, jump) * s, 5f * s, 2.6f * s, col, a * 0.9f);
                    break;
                case HitMarkKind.Weak:
                    Diamond(c, Mathf.Lerp(6f, 12.5f, jump) * s, 2.8f * s, col, a);
                    Ticks(c, 0f, Mathf.Lerp(12f, 21f, jump) * s, 7f * s, 2.8f * s, col, a);
                    break;
                case HitMarkKind.Armor:
                    Bars(c, Mathf.Lerp(8f, 12f, jump) * s, 12f * s, 3.6f * s, col, a);
                    break;
                case HitMarkKind.Break:
                    Bars(c, Mathf.Lerp(10f, 24f, jump) * s, 9f * s, 3.6f * s, col, a * 0.8f);
                    Shards(c, 8, Mathf.Lerp(8f, 40f, jump) * s, 9f * s, t, col, a);
                    break;
                case HitMarkKind.Shield:
                    Cross(c, Mathf.Lerp(12f, 9f, jump) * s, 3f * s, col, a);
                    Ring(c, 18f * s, col, a * 0.75f);
                    break;
                case HitMarkKind.Kill:
                    Ring(c, Mathf.Lerp(40f, 17f, jump) * s, col, a);
                    Ticks(c, 45f, Mathf.Lerp(26f, 7f, jump) * s, 12f * s, 3.8f * s, col, a);
                    break;
                case HitMarkKind.BurstKill:
                    Ring(c, Mathf.Lerp(56f, 20f, jump) * s, col, a);
                    Ring(c, Mathf.Lerp(20f, 46f, jump) * s, col, a * 0.5f);
                    Ticks(c, 45f, Mathf.Lerp(30f, 8f, jump) * s, 13f * s, 4f * s, col, a);
                    Shards(c, 6, Mathf.Lerp(12f, 50f, jump) * s, 10f * s, t, col, a);
                    break;
                default:
                    Ticks(c, 45f, Mathf.Lerp(4.5f, 9.5f, jump) * s, 8f * s, 2.6f * s, col, a);
                    break;
            }
        }

        /// <summary>Four ticks pointing outward.</summary>
        private static void Ticks(Vector2 c, float turn, float from, float len, float thick, Color col, float a)
        {
            Matrix4x4 m = GUI.matrix;
            if (turn != 0f) UIKit.RotateAround(c, turn);
            float h = thick * 0.5f;
            Bar(new Rect(c.x + from, c.y - h, len, thick), col, a);
            Bar(new Rect(c.x - from - len, c.y - h, len, thick), col, a);
            Bar(new Rect(c.x - h, c.y + from, thick, len), col, a);
            Bar(new Rect(c.x - h, c.y - from - len, thick, len), col, a);
            GUI.matrix = m;
        }

        /// <summary>Four bars around the middle, like the sides of a plate.</summary>
        private static void Bars(Vector2 c, float at, float len, float thick, Color col, float a)
        {
            Matrix4x4 m = GUI.matrix;
            UIKit.RotateAround(c, 45f);
            float h = len * 0.5f;
            Bar(new Rect(c.x + at, c.y - h, thick, len), col, a);
            Bar(new Rect(c.x - at - thick, c.y - h, thick, len), col, a);
            Bar(new Rect(c.x - h, c.y + at, len, thick), col, a);
            Bar(new Rect(c.x - h, c.y - at - thick, len, thick), col, a);
            GUI.matrix = m;
        }

        private static void Cross(Vector2 c, float half, float thick, Color col, float a)
        {
            Matrix4x4 m = GUI.matrix;
            UIKit.RotateAround(c, 45f);
            Bar(new Rect(c.x - half, c.y - thick * 0.5f, half * 2f, thick), col, a);
            Bar(new Rect(c.x - thick * 0.5f, c.y - half, thick, half * 2f), col, a);
            GUI.matrix = m;
        }

        /// <summary>An open diamond with a dark edge, readable on a bright street (the weak point overlay uses it too).</summary>
        public static void Diamond(Vector2 c, float half, float thick, Color col, float a)
        {
            Matrix4x4 m = GUI.matrix;
            UIKit.RotateAround(c, 45f);
            Rect r = new Rect(c.x - half, c.y - half, half * 2f, half * 2f);
            UIKit.Frame(new Rect(r.x - 1f, r.y - 1f, r.width + 2f, r.height + 2f), new Color(0f, 0f, 0f, 0.5f * a), thick + 2f);
            UIKit.Frame(r, new Color(col.r, col.g, col.b, a), thick);
            GUI.matrix = m;
        }

        private static void Shards(Vector2 c, int count, float at, float size, float t, Color col, float a)
        {
            for (int i = 0; i < count; i++)
            {
                float turn = i * 360f / count + 8f * ((i * 7) % 3);
                float far = at * (0.75f + 0.12f * ((i * 5) % 4));
                float rad = turn * Mathf.Deg2Rad;
                Vector2 p = new Vector2(c.x + Mathf.Cos(rad) * far, c.y + Mathf.Sin(rad) * far);
                Matrix4x4 m = GUI.matrix;
                UIKit.RotateAround(p, turn + 90f + t * (i % 2 == 0 ? 220f : -260f));
                UIKit.Tex(new Rect(p.x - size * 0.5f, p.y - size, size, size * 2f), UIKit.Star, new Color(col.r, col.g, col.b, a));
                GUI.matrix = m;
            }
        }

        private static void Ring(Vector2 c, float radius, Color col, float a)
        {
            UIKit.Tex(new Rect(c.x - radius, c.y - radius, radius * 2f, radius * 2f), UIKit.Ring, new Color(col.r, col.g, col.b, a));
        }

        /// <summary>One bar with a thin dark edge.</summary>
        private static void Bar(Rect r, Color col, float a)
        {
            UIKit.Rect(new Rect(r.x - 1f, r.y - 1f, r.width + 2f, r.height + 2f), new Color(0f, 0f, 0f, 0.5f * a));
            UIKit.Rect(r, new Color(col.r, col.g, col.b, a));
        }
    }
}
