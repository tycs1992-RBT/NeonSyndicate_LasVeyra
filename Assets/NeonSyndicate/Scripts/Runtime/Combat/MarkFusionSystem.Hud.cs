using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// What the player reads about a fusion: its name for a moment just above the crosshair, the damage it did beside the
    /// enemy, and, while aiming at a marked enemy, what setting it off will do. Also the discoveries, the move cards that
    /// explain the idea once, and the first elemental gun of a new player.
    /// </summary>
    public sealed partial class MarkFusionSystem
    {
        private const float TagSeconds = 1.25f;

        private sealed class Tag
        {
            public MarkFusionKind Kind;
            public WarFamily A, B;
            public Vector3 At;
            public float Total, Born = -99f;
            public string Text = "";
            public int Shown = -1;
        }

        private readonly Tag[] _tags = { new Tag(), new Tag(), new Tag(), new Tag(), new Tag(), new Tag() };
        private MarkFusionKind _call, _hint;
        private WarFamily _callMark, _callGun, _hintMark, _hintGun;
        private float _callAt = -99f, _teachAt;
        private bool _callNew;
        private static readonly string[] SetOffNames = MakeHints();

        private static string[] MakeHints()
        {
            string[] s = new string[8];
            for (int i = 1; i < s.Length; i++) s[i] = "Set it off: " + MarkFusionRules.NameOf((MarkFusionKind)i).ToUpperInvariant();
            return s;
        }

        private void InitHud()
        {
            HudOverlays.Register("mark fusions", DrawHud);
            MenuPages.Register(new MenuPage { Title = "FUSIONS", Order = 6, Draw = MarkFusionPage.Draw, Visible = () => Game.Player != null });
            DebugPages.Register(new MenuPage { Title = "Fusions", Order = 62, Draw = DrawDebug });
            MoveBook.Add("fusion.mark", "Fusions", "Fusion", "Hits, then R or X", "Hits, then X or LB + RT",
                "Your hits leave a mark. Set it off with another element: clap your hands, use the second pair, cast a power or call your pet. The two crystals fuse.");
            MoveBook.Add("fusion.overtone", "Fusions", "Overtone", "R, X or B", "X, LB + RT or a power",
                "Set a mark off with its own element: the burst comes with its own echo, a quarter stronger and wider.");
            MoveBook.Add("fusion.prison", "Fusions", "Break the crystal", "Left mouse", "RB",
                "Any hit on a floating enemy shatters its crystal. The splinters hit everyone near.");
        }

        /// <summary>The name on the screen, the discovery and the cards.</summary>
        private void Announce(MarkFusionCast c)
        {
            _call = c.Kind;
            _callMark = c.Mark;
            _callGun = c.Gun;
            _callAt = Time.unscaledTime;
            _callNew = MarkFusionPage.Discover(c.Mark, c.Gun);
            if (_callNew)
            {
                MarkFusionSounds.PlayFlat(MarkFusionSounds.Clip.Found, 0.55f);
                if (Game.Hud != null) Game.Hud.Notify("New fusion found: " + MarkFusionRules.NameOf(c.Kind) + ". See FUSIONS in the pause menu.", 4f);
            }
            if (c.Pet) return;
            MoveBook.Used(c.Kind == MarkFusionKind.Overtone ? "fusion.overtone" : "fusion.mark");
            if (c.Kind == MarkFusionKind.CrystalPrison && !c.Boss) MoveBook.Teach("fusion.prison");
        }

        /// <summary>Keeps the damage tag of a fusion up to date.</summary>
        private void Count(MarkFusionCast c)
        {
            if (c.Total < 0.5f) return;
            Tag t = null;
            for (int i = 0; i < _tags.Length && t == null; i++) if (_tags[i].Kind == c.Kind && ReferenceEquals(_owners[i], c)) t = _tags[i];
            if (t == null)
            {
                int oldest = 0;
                for (int i = 1; i < _tags.Length; i++) if (_tags[i].Born < _tags[oldest].Born) oldest = i;
                t = _tags[oldest];
                _owners[oldest] = c;
                t.Kind = c.Kind;
                t.A = c.Mark;
                t.B = c.Gun;
                t.Total = 0f;
                t.Shown = -1;
            }
            if (c.Total > t.Total + 0.5f)
            {
                t.Total = c.Total;
                t.Born = Time.unscaledTime;
                Vector3 at = c.Target != null ? c.Target.ChestPosition : c.At;
                t.At = at + Vector3.up * 0.55f;
            }
        }

        private readonly MarkFusionCast[] _owners = new MarkFusionCast[6];

        /// <summary>The tag stays on the screen, but it no longer belongs to the pooled cast.</summary>
        private void Disown(MarkFusionCast c)
        {
            for (int i = 0; i < _owners.Length; i++) if (ReferenceEquals(_owners[i], c)) _owners[i] = null;
        }

        private void UpdateTeaching()
        {
            PlayerController p = Game.Player;
            _hint = MarkFusionKind.None;
            if (p == null || p.IsDead || p.Weapons == null || !Game.IsPlaying) return;
            WarFamily by;
            if (!InHand(p.Weapons.Current, out by)) return;
            CharacterBase t = p.AimTarget;
            ResonanceState s = t != null && !t.IsDead ? ResonanceSystem.StateOf(t) : ResonanceState.None;
            if (MarkFusionRules.FamilyOf(s, out _hintMark))
            {
                _hintGun = by;
                _hint = MarkFusionRules.Of(_hintMark, by);
            }
            if (Time.unscaledTime < _teachAt) return;
            _teachAt = Time.unscaledTime + 0.7f;
            // The card comes up when it can be tried: an element in hand and a power ready.
            Abilities ab = Game.Abilities;
            if (ab == null || !ab.AnyUnlocked || ab.Energy < 20f) return;
            int marks = Marks();
            if ((marks & ~(1 << (int)by)) != 0) MoveBook.Teach("fusion.mark");
            if ((marks & (1 << (int)by)) != 0 && (MoveBook.Known("fusion.mark") || _hint == MarkFusionKind.Overtone)) MoveBook.Teach("fusion.overtone");
        }

        /// <summary>
        /// The family of the off hand while the gauntlets are out, null with one form only. The gauntlets fill this in, so the
        /// line under the crosshair and the move cards also work without a gun.
        /// </summary>
        public static System.Func<WarFamily?> OffHand;

        /// <summary>The element that would set a mark off now: the gun's, or the off hand's when no gun is out.</summary>
        private static bool InHand(WeaponDef held, out WarFamily family)
        {
            if (held != null && held.IsGun) return MarkFusionRules.FamilyOf(held.Element, out family);
            WarFamily? hand = OffHand != null ? OffHand() : null;
            family = hand ?? WarFamily.Ember;
            return hand != null;
        }

        /// <summary>The families the player's powers can mark now, one bit each.</summary>
        private static int Marks()
        {
            Abilities ab = Game.Abilities;
            int marks = 0;
            for (int i = 0; ab != null && i < Abilities.Spells.Length && i < ab.Unlocked.Length; i++)
            {
                WarFamily f;
                if (ab.Unlocked[i] && MarkFusionRules.FamilyOf(ResonanceRules.StateForSpell(Abilities.Spells[i].Id), out f)) marks |= 1 << (int)f;
            }
            return marks;
        }

        /// <summary>
        /// LootArmory passes every new gun through here. While the player owns no gun with an element, the next ordinary gun
        /// carries one, of a family his powers do not mark yet, exactly as if it had been infused at the Forge. So the first
        /// chest or the first gun an enemy drops makes the first fusion possible. Named guns stay as they are.
        /// </summary>
        public static LootGun FirstElement(LootArmory armory, LootGun gun)
        {
            if (armory == null || gun == null) return gun;
            try
            {
                bool owns = false;
                for (int i = 0; i < armory.Slots.Length; i++) owns |= armory.Slots[i] != null && armory.Slots[i].Element != Element.None;
                for (int i = 0; i < armory.Backpack.Count && !owns; i++) owns = armory.Backpack[i] != null && armory.Backpack[i].Element != Element.None;
                bool named = gun.Unique >= 0 || RegionalArsenal04OE.IsWeapon(gun);
                if (!MarkFusionRules.NeedsElement(owns, gun.Element, named)) return gun;
                return LootForgeMath.Infused(gun, MarkFusionRules.StarterElement(gun.Seed, Marks()));
            }
            catch (System.Exception e)
            {
                Log.Exception("First elemental gun", e);
                return gun;
            }
        }

        // ------------------------------------------------------------------ drawing

        private void DrawHud(float w, float h)
        {
            if (Game.State != GameState.Playing) return;
            DrawTags(w, h);
            float t = Time.unscaledTime - _callAt, cx = w * 0.5f, cy = h * 0.5f;
            if (_call != MarkFusionKind.None && t < MarkFusionRules.CalloutSeconds) DrawCall(cx, cy, t);
            if (_hint == MarkFusionKind.None || t < MarkFusionRules.CalloutSeconds) return;
            // What setting the mark off does, under the crosshair. An unknown fusion stays a surprise.
            bool known = MarkFusionPage.Has(_hintMark, _hintGun);
            float beat = 0.72f + 0.2f * Mathf.Sin(Time.unscaledTime * 6f);
            Color c = Color.Lerp(MarkFusionRules.FamilyColor(_hintGun), Color.white, 0.45f);
            c.a = beat;
            UIKit.Text(new Rect(cx - 200f, cy + 38f, 400f, 22f), known ? SetOffNames[(int)_hint] : "Set it off: a new fusion", 16, c, TextAnchor.MiddleCenter, FontStyle.Bold);
            Two(cx, cy + 61f, 44f, 2f, _hintMark, _hintGun, beat * 0.9f);
        }

        /// <summary>The name of the fusion: jumps in, stands, fades, always above the crosshair.</summary>
        private void DrawCall(float cx, float cy, float t)
        {
            float a = Mathf.Clamp01(t / 0.05f) * Mathf.Clamp01((MarkFusionRules.CalloutSeconds - t) / 0.35f), k = 1f - Mathf.Clamp01(t / 0.16f);
            float big = 1f + 0.55f * k * k * k;
            Color first = MarkFusionRules.FamilyColor(_callMark), second = MarkFusionRules.FamilyColor(_callGun);
            Matrix4x4 old = GUI.matrix;
            GUIUtility.ScaleAroundPivot(new Vector2(big, big), new Vector2(cx, cy - 78f) * UIKit.Scale);
            Rect line = new Rect(cx - 320f, cy - 108f, 640f, 44f);
            // Two soft copies in the two colours stand behind the white name.
            Color shade = first;
            shade.a = 0.75f * a;
            UIKit.Text(new Rect(line.x - 2f, line.y, line.width, line.height), CallText(), 36, shade, TextAnchor.MiddleCenter, FontStyle.Bold, false);
            shade = second;
            shade.a = 0.75f * a;
            UIKit.Text(new Rect(line.x + 2f, line.y + 1f, line.width, line.height), CallText(), 36, shade, TextAnchor.MiddleCenter, FontStyle.Bold, false);
            UIKit.Text(line, CallText(), 36, new Color(1f, 1f, 1f, a), TextAnchor.MiddleCenter, FontStyle.Bold);
            Two(cx, cy - 62f, 120f * (1f - k) + 10f, 3f, _callMark, _callGun, a);
            if (_callNew) UIKit.Text(new Rect(cx - 200f, cy - 130f, 400f, 22f), "NEW FUSION", 15, new Color(1f, 0.86f, 0.42f, a), TextAnchor.MiddleCenter, FontStyle.Bold);
            GUI.matrix = old;
        }

        private string CallText() { return MarkFusionPage.Upper(_call); }

        /// <summary>A bar in the two family colours, meeting in the middle.</summary>
        internal static void Two(float cx, float y, float half, float thick, WarFamily a, WarFamily b, float alpha)
        {
            Color c = MarkFusionRules.FamilyColor(a);
            c.a = alpha;
            UIKit.Rect(new Rect(cx - half, y, half, thick), c);
            c = MarkFusionRules.FamilyColor(b);
            c.a = alpha;
            UIKit.Rect(new Rect(cx, y, half, thick), c);
        }

        private void DrawTags(float w, float h)
        {
            if (!Settings.DamageNumbers || Game.Cam == null || Game.Cam.Cam == null) return;
            Camera cam = Game.Cam.Cam;
            float now = Time.unscaledTime, scale = UIKit.Scale;
            for (int i = 0; i < _tags.Length; i++)
            {
                Tag t = _tags[i];
                float age = now - t.Born;
                if (age > TagSeconds || t.Total < 0.5f) continue;
                Vector3 sp = cam.WorldToScreenPoint(t.At + Vector3.up * (0.75f * age));
                if (sp.z < 0.5f) continue;
                int whole = Mathf.RoundToInt(t.Total);
                if (whole != t.Shown)
                {
                    t.Shown = whole;
                    t.Text = whole.ToString();
                }
                float x = sp.x / scale + 46f, y = (Screen.height - sp.y) / scale, a = Mathf.Clamp01((TagSeconds - age) / 0.4f), pop = 1f + 0.35f * Mathf.Clamp01(1f - age / 0.12f);
                if (x < 0f || x > w || y < 0f || y > h) continue;
                Color c = Color.Lerp(MarkFusionRules.FamilyColor(t.B), Color.white, 0.55f);
                c.a = a;
                UIKit.Text(new Rect(x - 70f, y - 34f, 140f, 30f), t.Text, Mathf.RoundToInt(25f * pop), c, TextAnchor.MiddleCenter, FontStyle.Bold);
                c = Color.Lerp(MarkFusionRules.FamilyColor(t.A), Color.white, 0.35f);
                c.a = 0.95f * a;
                UIKit.Text(new Rect(x - 90f, y - 8f, 180f, 16f), MarkFusionPage.Upper(t.Kind), 12, c, TextAnchor.MiddleCenter, FontStyle.Bold);
                Two(x, y + 9f, 30f, 2f, t.A, t.B, 0.9f * a);
            }
        }
    }
}
