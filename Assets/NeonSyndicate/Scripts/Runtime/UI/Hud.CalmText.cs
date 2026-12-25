using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// The calm screen, words: the button prompt (lower middle), at most two notes at the left side, the goal line, the
    /// combat words, and the places they keep so that nothing lies on top of anything else.
    /// </summary>
    public sealed partial class Hud
    {
        private string _calmPrompt = "", _calmPromptRaw, _calmWhy = "";
        private int _calmPromptPad = -1;
        private float _calmPromptWide;
        private Vehicle _calmRide;
        private bool _calmRideDriven;
        private string _calmRideText;
        private readonly string[] _calmNoteText = new string[2];
        private readonly int[] _calmNotePad = new int[2];
        private readonly Note[] _calmNotes = new Note[2];
        private readonly float[] _calmNoteAlpha = new float[2];
        private readonly float[] _calmNoteTop = new float[2];
        private readonly float[] _calmNoteTall = new float[2];
        private string _calmGoalFitFor;
        private float _calmGoalFitWidth;
        private int _calmGoalSize = 26, _calmGoalRows = 1;

        // ------------------------------------------------------------------ the prompt

        private void DrawPromptsCalm(float W, float H, PlayerController p)
        {
            if (p.Focus != null && !p.InVehicle) CalmAsk(p.Focus.CurrentPrompt);
            else if (p.EnterCandidate != null && !p.InVehicle && !p.Entering)
            {
                Vehicle v = p.EnterCandidate;
                bool driven = v.Driver != null && !v.Driver.IsPlayer;
                if (_calmRideText == null || v != _calmRide || driven != _calmRideDriven)
                {
                    _calmRide = v;
                    _calmRideDriven = driven;
                    _calmRideText = "Press F to " + (driven ? "take the " : v.Def.IsBike ? "ride the " : "enter the ") + v.Def.Name;
                }
                CalmAsk(_calmRideText);
            }
            else if (_calmWhy.Length > 0) CalmAsk(_calmWhy);
            if (CalmHud.PromptAlpha > 0f && !string.IsNullOrEmpty(_calmPrompt))
            {
                CalmFade.Set(CalmHud.PromptAlpha);
                float w = Mathf.Min(700f, _calmPromptWide + 40f), h = Mathf.Max(42f, Mathf.Ceil(_calmPromptWide / 660f) * 27f + 15f);
                Rect r = new Rect(W * 0.5f - w * 0.5f, CalmLowTop(h), w, h);
                CrystalUi.Plate(r, new Color(0f, 0f, 0f, 0.58f), new Color(0.6f, 0.45f, 1f, 0.9f));
                UIKit.Text(new Rect(r.x + 20f, r.y + 7f, w - 40f, h - 14f), _calmPrompt, 21, Color.white, TextAnchor.UpperCenter, FontStyle.Normal, false, true);
            }
            DrawNotesCalm();
            CalmHud.Part(CalmBlock.World);
        }

        /// <summary>Takes a new prompt: its button names and its width are worked out once.</summary>
        private void CalmAsk(string raw)
        {
            int pad = CalmPad;
            if (pad == _calmPromptPad && raw == _calmPromptRaw) return;
            _calmPromptPad = pad;
            _calmPromptRaw = raw;
            _calmPrompt = GInput.Prompt(raw) ?? "";
            _calmPromptWide = _calmPrompt.Length > 0 ? UIKit.Measure(_calmPrompt, 21).x : 0f;
        }

        /// <summary>The top of the one box in the lower middle: above a boss bar, a boss's warning and a long subtitle.</summary>
        internal float CalmLowTop(float height)
        {
            float H = UIKit.Height;
            bool foot = Game.Player != null && !Game.Player.InVehicle, boss = Time.frameCount - _calmBossFrame <= 1;
            float top = CalmLayout.LowTop(H, _underground && foot, boss, _saidTop, height, _calmBossRise);
            if (!CalmHud.TellShows) return top;
            return Mathf.Min(top, CalmTellTop(H - 214f) - 32f - height);
        }

        /// <summary>The bar of a boss's warning: above the boss's name when that has moved up.</summary>
        internal float CalmTellTop(float normal)
        {
            return Time.frameCount - _calmBossFrame <= 1 ? Mathf.Min(normal, BossBarTop(UIKit.Height) - _calmBossRise - 10f) : normal;
        }

        /// <summary>The width of the boss bar. Asking also tells that one is on the screen.</summary>
        private float CalmBossWidth(float W)
        {
            _calmBossFrame = Time.frameCount;
            _calmBossRise = CalmLayout.BossRise;
            return CalmHud.BossWidth(W);
        }

        /// <summary>
        /// The bar of an Underheart boss: at the bottom like every boss's bar, so that nothing is written across its body.
        /// Asking also tells that one is on the screen, and that its lines above the bar need room.
        /// </summary>
        internal Rect UnderBossPlace(float W, float H)
        {
            float w = CalmBossWidth(W);
            _calmBossRise = CalmLayout.UnderBossRise;
            return new Rect(W * 0.5f - w * 0.5f, BossBarTop(H), w, 14f);
        }

        private void DrawCalloutsCalm(float W, float H)
        {
            if (_callouts.Count == 0) return;
            float below = CalmHud.LowTaken || CalmHud.TellShows ? CalmLowTop(44f) : Time.frameCount - _calmBossFrame <= 1 ? BossBarTop(H) - _calmBossRise : _saidTop > 0f ? _saidTop : H - 130f;
            float top = CalmLayout.CalloutTop(H, below);
            // A bar with something to hold (or an arrest) stands there: start under it.
            bool bar = _progressFrame >= Time.frameCount - 1 || (Game.Police != null && Game.Police.ArrestProgress > 0.01f);
            if (bar) top = Mathf.Max(top, H * 0.66f + 14f);
            int lines = Mathf.Min(CalmLayout.CalloutLines(H, below), Mathf.FloorToInt((below - top) / HudLayout04E.CalloutStep));
            for (int i = Mathf.Max(0, _callouts.Count - lines); i < _callouts.Count; i++)
            {
                Callout c = _callouts[i];
                float a = Mathf.Clamp01(c.Time * 2f), pop = 1f + Mathf.Max(0f, c.Time - 1.2f) * 1.6f;
                UIKit.Text(new Rect(0f, top, W, HudLayout04E.CalloutStep), c.Text, Mathf.RoundToInt(29f * pop), new Color(c.Color.r, c.Color.g, c.Color.b, a), TextAnchor.MiddleCenter, FontStyle.Bold);
                top += HudLayout04E.CalloutStep;
            }
        }

        // ------------------------------------------------------------------ notes

        /// <summary>
        /// The two notes whose time runs now get a place at the left side and keep it until they are gone. The others wait.
        /// </summary>
        private void UpdateCalmNotes(float dt)
        {
            bool wait = CalmHud.StandingShows && CalmLayout.NotesMeetStanding(UIKit.Width, UIKit.Height, CalmHud.DropNow);
            for (int s = 0; s < 2; s++)
            {
                Note n = _calmNotes[s];
                bool live = n != null && n.Time > 0f && _notes.Contains(n) && !Waits(n);
                // A note that waits keeps its place and enough time to be read afterwards.
                if (live && wait) n.Time = Mathf.Max(n.Time, 2.5f);
                _calmNoteAlpha[s] = Mathf.MoveTowards(_calmNoteAlpha[s], live && !wait ? 1f : 0f, dt / CalmRules.FadeSeconds);
                if (!live && _calmNoteAlpha[s] <= 0f) _calmNotes[s] = null;
            }
            for (int i = 0, read = 0; i < _notes.Count && read < 2; i++)
            {
                Note n = _notes[i];
                if (Waits(n)) continue;
                read++;
                if (n == _calmNotes[0] || n == _calmNotes[1]) continue;
                int free = _calmNotes[0] == null ? 0 : _calmNotes[1] == null ? 1 : -1;
                if (free < 0) break;
                // The newer one goes below the older one.
                if (free == 0 && _calmNotes[1] != null)
                {
                    _calmNotes[0] = _calmNotes[1];
                    _calmNoteAlpha[0] = _calmNoteAlpha[1];
                    _calmNoteTop[0] = _calmNoteTop[1];
                    _calmNoteTall[0] = _calmNoteTall[1];
                    _calmNoteText[0] = _calmNoteText[1];
                    _calmNotePad[0] = _calmNotePad[1];
                    free = 1;
                }
                _calmNotes[free] = n;
                _calmNoteAlpha[free] = 0f;
                _calmNoteTop[free] = -1f;
                _calmNoteTall[free] = 0f;
            }
        }

        private void DrawNotesCalm()
        {
            float W = UIKit.Width, H = UIKit.Height, drop = CalmHud.DropNow, top = CalmLayout.NotesTop(W, H, drop), end = top + CalmLayout.NotesRoom(W, H, drop);
            float step = Event.current.type == EventType.Repaint ? Time.unscaledDeltaTime * 260f : 0f;
            for (int s = 0; s < 2; s++)
            {
                Note n = _calmNotes[s];
                if (n == null) continue;
                if (_calmNoteTall[s] <= 0f || _calmNotePad[s] != CalmPad)
                {
                    _calmNotePad[s] = CalmPad;
                    _calmNoteText[s] = GInput.Prompt(n.Text) ?? "";
                    _calmNoteTall[s] = CalmLayout.NoteHeight(W, UIKit.Measure(_calmNoteText[s], 17).x);
                }
                string text = _calmNoteText[s];
                float tall = _calmNoteTall[s];
                // No room for the second one: it stays out of sight, and so its text is read when the first has gone.
                if (s > 0 && top + tall > end + 0.5f) { n.Time = Mathf.Max(n.Time, 2.5f); continue; }
                _calmNoteTop[s] = _calmNoteTop[s] < 0f ? top : Mathf.MoveTowards(_calmNoteTop[s], top, step);
                CalmFade.Set(_calmNoteAlpha[s]);
                Rect r = new Rect(HudLayout04E.MinimapX, _calmNoteTop[s], CalmLayout.NoteWidth(W), tall);
                CrystalUi.Plate(r, new Color(0f, 0f, 0f, 0.5f), new Color(0.6f, 0.45f, 1f, 0.9f));
                UIKit.Text(new Rect(r.x + 16f, r.y + 7f, r.width - 28f, r.height - 12f), text, 17, new Color(0.95f, 0.96f, 1f), TextAnchor.UpperLeft, FontStyle.Normal, false, true);
                top = Mathf.Max(top, _calmNoteTop[s]) + tall + CalmLayout.NoteGap;
            }
        }

        // ------------------------------------------------------------------ the middle

        private string _calmBannerFitFor, _calmTitleFitFor, _calmBigFitFor;
        private float _calmBannerFitWidth, _calmTitleFitWidth, _calmBigFitWidth;
        private int _calmBannerSize = 40, _calmBannerRows = 1, _calmBigSize = 74;

        /// <summary>The banner: a title and one or two short lines on a soft dark plate.</summary>
        private void DrawCalmBanner(float W, float H)
        {
            if (_bannerTime <= 0f || string.IsNullOrEmpty(_bannerTitle) || BannerWaits) return;
            Rect r = CalmLayout.Banner(W, H, 1);
            string sub = _bannerSub ?? "";
            if (!ReferenceEquals(_calmBannerFitFor, sub) || _calmBannerFitWidth != r.width)
            {
                _calmBannerFitFor = sub;
                _calmBannerFitWidth = r.width;
                _calmBannerRows = sub.Length == 0 ? 0 : Mathf.Clamp(Mathf.CeilToInt(UIKit.Measure(sub, 21).x * 1.06f / (r.width - 48f)), 1, 3);
            }
            if (!ReferenceEquals(_calmTitleFitFor, _bannerTitle) || _calmTitleFitWidth != r.width)
            {
                _calmTitleFitFor = _bannerTitle;
                _calmTitleFitWidth = r.width;
                _calmBannerSize = HudLayout04E.FitFontSize(UIKit.Measure(_bannerTitle, 40, FontStyle.Bold).x, r.width - 40f, 40, 24);
            }
            r = CalmLayout.Banner(W, H, _calmBannerRows);
            float t = _bannerMax - _bannerTime, a = Mathf.Clamp01(Mathf.Min(t * 4f, _bannerTime * 4f));
            CrystalUi.Plate(r, new Color(0f, 0f, 0f, 0.42f * a), new Color(_bannerColor.r, _bannerColor.g, _bannerColor.b, 0.7f * a));
            UIKit.Text(new Rect(r.x + 20f, r.y + 4f, r.width - 40f, 48f), _bannerTitle, _calmBannerSize, new Color(_bannerColor.r, _bannerColor.g, _bannerColor.b, a), TextAnchor.MiddleCenter, FontStyle.Bold);
            if (sub.Length > 0) UIKit.Text(new Rect(r.x + 20f, r.y + 52f, r.width - 40f, r.height - 54f), sub, 21, new Color(1f, 1f, 1f, 0.94f * a), TextAnchor.UpperCenter, FontStyle.Normal, true, true);
        }

        /// <summary>The one big message: the same words as before on a plate that leaves the sides free.</summary>
        private void DrawCalmBig(float W, float H)
        {
            if (_bigTime <= 0f || string.IsNullOrEmpty(_bigText)) return;
            Rect r = CalmLayout.Big(W, H);
            float a = Mathf.Clamp01(_bigTime * 1.5f);
            if (!ReferenceEquals(_calmBigFitFor, _bigText) || _calmBigFitWidth != r.width)
            {
                _calmBigFitFor = _bigText;
                _calmBigFitWidth = r.width;
                _calmBigSize = HudLayout04E.FitFontSize(UIKit.Measure(_bigText, 74, FontStyle.Bold).x, r.width - 40f, 74, 34);
            }
            CrystalUi.Plate(r, new Color(0f, 0f, 0f, 0.55f * a), new Color(_bigColor.r, _bigColor.g, _bigColor.b, a));
            UIKit.Text(new Rect(r.x, r.y + 8f, r.width, 86f), _bigText, _calmBigSize, new Color(_bigColor.r, _bigColor.g, _bigColor.b, a), TextAnchor.MiddleCenter, FontStyle.Bold);
            if (!string.IsNullOrEmpty(_bigSub)) UIKit.Text(new Rect(r.x + 16f, r.y + 92f, r.width - 32f, 48f), _bigSub, 23, new Color(1f, 1f, 1f, a), TextAnchor.MiddleCenter, FontStyle.Bold, true, true);
        }

        // ------------------------------------------------------------------ the goal

        /// <summary>The goal line at the bottom (or above what is said). Gives back its top edge.</summary>
        private float DrawCalmGoal(float W, float sy)
        {
            float w = CalmLayout.SubtitleWidth(W, CalmHud.Facts.Vehicle);
            if (!ReferenceEquals(_calmGoalFitFor, _objective) || _calmGoalFitWidth != w)
            {
                _calmGoalFitFor = _objective;
                _calmGoalFitWidth = w;
                float full = UIKit.Measure(_objective, 26, FontStyle.Bold).x;
                _calmGoalSize = HudLayout04E.FitFontSize(full, w - 20f, 26, 21);
                _calmGoalRows = Mathf.Clamp(Mathf.CeilToInt(full * _calmGoalSize / 26f / (w - 20f)), 1, 3);
            }
            float tall = _calmGoalRows * _calmGoalSize * 1.3f + 6f, bottom = CalmLayout.GoalBottom(UIKit.Height, sy, CalmHud.FootTall);
            CalmHud.Part(CalmBlock.Objective);
            UIKit.Text(new Rect(W * 0.5f - w * 0.5f, bottom - tall, w, tall), _objective, _calmGoalSize, Color.Lerp(Color.white, UIKit.Gold, _objectiveFlash), TextAnchor.LowerCenter, FontStyle.Bold, true, true);
            CalmHud.Part(CalmBlock.World);
            return bottom - tall - 2f;
        }

        // ------------------------------------------------------------------ where to

        /// <summary>What the slim compass points at: the route when there is one (goal), else the nearest landmark.</summary>
        private bool CalmTarget(out string title, out Vector3 target, out bool goal)
        {
            Gps g = Game.Gps;
            goal = g != null && g.HasTarget;
            if (goal)
            {
                target = g.NextRoutePoint;
                title = g.HasMissionTarget ? "Mission" : g.HasWaypoint ? "Your waypoint" : string.IsNullOrEmpty(g.LeadLabel) ? "Your lead" : g.LeadLabel;
                return true;
            }
            title = "Las Veyra";
            target = Vector3.zero;
            CityLayout city = Game.Layout;
            if (city == null) return false;
            Vector3 at = Game.PlayerPosition;
            bool found = false;
            if (city.Gothic04OB)
            {
                bool near = MathUtil.FlatDistance(at, city.RealmThreshold04OB) < 50f;
                target = near ? city.RealmGrotto04OB : city.RealmThreshold04OB;
                title = near ? "Mineral Grotto" : "Crystal Threshold";
                found = true;
                if (city.Fractured04OC && at.x < -155f) { target = city.AzureGlade04OC; title = "Azure Shardwood"; }
                else if (city.Fractured04OC && at.x > 100f && at.z > 80f && city.ResolveRealmAnchor04OC("Realm:forge-scar", out target)) title = "Forge Scar";
            }
            float nearest = float.MaxValue;
            foreach (SpineSite04O site in city.Spine04O)
            {
                float d = MathUtil.FlatSqrDistance(site.Position, at);
                if (d >= nearest) continue;
                nearest = d;
                target = site.Position;
                title = site.Title;
                found = true;
            }
            return found;
        }
    }
}
