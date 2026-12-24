using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// The Artifacts on the HUD: in the Reliquary a plate for the plinth he stands before (the name and what it does, or where an
    /// empty one's Artifact is said to lie) with the prompt to wear it, and in a fight the row of kills of the Horde Crown.
    /// </summary>
    public sealed partial class ArtifactEffects
    {
        /// <summary>How near a plinth speaks, how often he is looked for, and how long he looks at the newest before its spark goes out.</summary>
        private const float PlinthReach = 2.2f, HallEvery = 0.2f, SeenAfter = 1.6f;
        private const float PlateWide = 660f, PlateHigh = 100f;

        private Interactable _ask;
        private int _at = -1, _saidFor = -1;
        private float _hallNext, _stoodSince, _plate;
        private string _askText = "", _name = "", _says = "", _sofar = "";
        private bool _found;

        private void StepHall(PlayerController p)
        {
            _plate = Mathf.MoveTowards(_plate, _at >= 0 ? 1f : 0f, Time.unscaledDeltaTime * 5f);
            if (Time.unscaledTime < _hallNext) return;
            _hallNext = Time.unscaledTime + HallEvery;
            int at = p.InVehicle || p.IsDead || !Reliquary.Built ? -1 : Reliquary.Near(p.transform.position, PlinthReach);
            if (at != _at)
            {
                _at = at;
                _stoodSince = Time.unscaledTime;
                if (at >= 0) Place(at);
            }
            if (_at < 0) return;
            Say(_at);
            if (_at == Artifacts.Newest && Time.unscaledTime - _stoodSince > SeenAfter) Artifacts.Seen(_at);
        }

        /// <summary>He is not at a plinth any more: no plate, no prompt.</summary>
        private void LeaveHall()
        {
            _at = -1;
            _plate = 0f;
        }

        /// <summary>The one prompt of the hall goes to the plinth he stands before.</summary>
        private void Place(int at)
        {
            if (_ask == null)
            {
                _ask = Interactable.Create("Artifact plinth", Reliquary.Plinth(at), PlinthReach, "Press E to wear it", WearHere, transform);
                _ask.Condition = MayWearHere;
                _ask.DynamicPrompt = AskText;
                _ask.Blocked = WhyNotHere;
            }
            _ask.transform.position = Reliquary.Plinth(at);
        }

        private string AskText() { return _askText; }

        private bool HereToWear { get { return _at >= 0 && Artifacts.Owns(_at) && !Artifacts.Wears(_at); } }

        private bool MayWearHere() { return HereToWear && Artifacts.MayChange; }

        private string WhyNotHere() { return HereToWear && !Artifacts.MayChange ? Artifacts.InAFight : ""; }

        private void WearHere()
        {
            if (!HereToWear || !Artifacts.Wear(_at)) return;
            MoveBook.Used("artifact.hall");
            _saidFor = -1;
            Say(_at);
        }

        /// <summary>The words of a plinth. They are made once for each state, not once a frame.</summary>
        private void Say(int at)
        {
            bool has = Artifacts.Owns(at), worn = Artifacts.Wears(at);
            int needs = has ? 0 : ArtifactRules.Needs(at), have = needs > 0 ? Artifacts.Have(at) : 0;
            int key = at * 1000 + (has ? 500 : 0) + (worn ? 250 : 0) + have;
            if (key == _saidFor) return;
            _saidFor = key;
            _found = has;
            _name = has ? ArtifactRules.Name(at).ToUpperInvariant() + (worn ? ", WORN" : "") : "AN EMPTY PLINTH";
            _says = has ? ArtifactRules.Line(at) : ArtifactRules.Hint(at);
            _sofar = needs > 1 ? have + " of " + needs : "";
            _askText = "Press E to wear " + ArtifactRules.Name(at);
        }

        // ================================================================== drawing

        private void DrawOnHud(float W, float H)
        {
            if (Event.current == null || Event.current.type != EventType.Repaint) return;
            if (_plate > 0.01f && _name.Length > 0) DrawPlate(W, H);
            if (_row >= RowShown) DrawRow(W, H);
        }

        /// <summary>The plate stands over the prompt, so that both are read together.</summary>
        private void DrawPlate(float W, float H)
        {
            float low = CalmHud.On && Game.Hud != null ? Game.Hud.CalmLowTop(42f) : HudLayout04E.PromptsTop(H, false);
            Color light = ArtifactLook.Light((int)ArtifactRules.Family(_saidFor / 1000));
            float wide = Mathf.Min(PlateWide, W - 80f);
            Rect r = new Rect((W - wide) * 0.5f, low - 14f - PlateHigh, wide, PlateHigh);
            CrystalUi.Panel(r, _found ? light : CrystalUi.Pale, 0.9f * _plate);
            LookIcons.Draw(new Rect(r.x + 16f, r.y + 18f, 64f, 64f), IconKind.Artifact, _saidFor / 1000, ArtifactRules.Family(_saidFor / 1000), -1, (_found ? 1f : 0.28f) * _plate);
            Color head = _found ? Color.Lerp(light, Color.white, 0.55f) : CrystalUi.Soft;
            float x = r.x + 96f, w = r.width - 114f;
            UIKit.Text(new Rect(x, r.y + 12f, w, 30f), _name, 23, new Color(head.r, head.g, head.b, _plate), TextAnchor.MiddleLeft, FontStyle.Bold);
            if (_sofar.Length > 0) UIKit.Text(new Rect(x, r.y + 12f, w, 30f), _sofar, 20, new Color(CrystalUi.Gold.r, CrystalUi.Gold.g, CrystalUi.Gold.b, _plate), TextAnchor.MiddleRight, FontStyle.Bold);
            UIKit.Text(new Rect(x, r.y + 44f, w, 48f), _says, 18, new Color(1f, 1f, 1f, 0.92f * _plate), TextAnchor.UpperLeft, FontStyle.Normal, true, true);
        }

        /// <summary>The words of the row, made once for each length.</summary>
        private readonly string[] _rowWords = new string[1 + (int)(ArtifactRules.CrownMost / ArtifactRules.CrownStep + 0.5f)];

        /// <summary>Under the count of his hits: how much stronger he is now, and how long the row still lasts.</summary>
        private void DrawRow(float W, float H)
        {
            int n = Mathf.Clamp(_row, 0, _rowWords.Length - 1);
            bool full = n == _rowWords.Length - 1;
            if (_rowWords[n] == null) _rowWords[n] = "+" + Mathf.RoundToInt((ArtifactRules.Crown(n) - 1f) * 100f) + "%";
            float x = W * 0.5f + 230f, y = H * 0.5f + 34f, left = RowLeft;
            Color light = Color.Lerp(ArtifactLook.Light((int)ArtifactRules.Family(ArtifactRules.HordeCrown)), Color.white, 0.35f);
            LookIcons.Draw(new Rect(x - 4f, y, 34f, 34f), IconKind.Artifact, ArtifactRules.HordeCrown, ArtifactRules.Family(ArtifactRules.HordeCrown), -1, 0.55f + 0.45f * left);
            UIKit.Text(new Rect(x + 36f, y, 110f, 32f), _rowWords[n], full ? 27 : 23, full ? UIKit.Gold : light, TextAnchor.MiddleLeft, FontStyle.Bold);
            UIKit.Bar(new Rect(x, y + 36f, 120f, 4f), left, light, new Color(0f, 0f, 0f, 0.45f));
        }
    }
}
