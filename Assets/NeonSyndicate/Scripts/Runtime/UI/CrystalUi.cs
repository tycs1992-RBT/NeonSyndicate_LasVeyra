using System;
using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// The crystal and glass pieces every screen is drawn with: panels of dark glass with a lit edge in a family colour,
    /// bars and pips cut like gems, rings, lanterns, the city's coin and the frame of the map. Each picture is made once in
    /// code (CrystalShapes) and kept; a piece costs one or two draws and makes no garbage. Everything fades with CalmFade
    /// like the pieces of UIKit. Use it inside UIKit.BeginScaled only.
    /// </summary>
    public static class CrystalUi
    {
        /// <summary>The two accents of the interface: pale blue light and warm gold.</summary>
        public static readonly Color Pale = new Color(0.60f, 0.80f, 1f), Gold = new Color(1f, 0.80f, 0.44f);
        /// <summary>The light of the Wardens' lanterns, and the blue of their constructs.</summary>
        public static readonly Color WardenGold = new Color(1f, 0.86f, 0.56f), WardenBlue = new Color(0.52f, 0.80f, 1f);
        /// <summary>Quiet text on dark glass.</summary>
        public static readonly Color Soft = new Color(0.82f, 0.87f, 0.95f);
        /// <summary>The red stone of health and the pale stone of shields.</summary>
        public static readonly Color Life = new Color(1f, 0.30f, 0.34f), Ward = new Color(0.55f, 0.82f, 1f);
        /// <summary>The glass itself.</summary>
        private static readonly Color Ink = new Color(0.030f, 0.036f, 0.074f);

        private static Texture2D _bodyBig, _bodySmall, _lightBig, _lightSmall, _barBack, _barFill, _barCuts;
        private static Texture2D _gem, _gemRim, _ringBack, _socket, _glow, _lantern, _lanternLight, _coin, _frame, _black;
        private static readonly Texture2D[] Rings = new Texture2D[CrystalShapes.RingSteps + 1];
        private static GUIStyle _panelBig, _panelSmall, _edgeBig, _edgeSmall, _back, _fill, _mapFrame;
        private static readonly Dictionary<int, GUIStyle> Heads = new Dictionary<int, GUIStyle>();
        private static readonly Dictionary<string, string> Wide = new Dictionary<string, string>(StringComparer.Ordinal);

        /// <summary>Forgets every picture and style (called by UIKit.ResetStatics).</summary>
        public static void ResetStatics()
        {
            _bodyBig = _bodySmall = _lightBig = _lightSmall = _barBack = _barFill = _barCuts = null;
            _gem = _gemRim = _ringBack = _socket = _glow = _lantern = _lanternLight = _coin = _frame = _black = null;
            Array.Clear(Rings, 0, Rings.Length);
            _panelBig = _panelSmall = _edgeBig = _edgeSmall = _back = _fill = _mapFrame = null;
            Heads.Clear();
            Wide.Clear();
        }

        // ------------------------------------------------------------------ colours

        /// <summary>The interface colour of a crystal family (lighter than its light in the world, so thin lines stay readable).</summary>
        public static Color Family(WarFamily f)
        {
            switch (f)
            {
                case WarFamily.Ember: return new Color(1f, 0.47f, 0.22f);
                case WarFamily.Storm: return new Color(0.30f, 0.93f, 0.88f);
                case WarFamily.Void: return new Color(0.72f, 0.48f, 1f);
                default: return new Color(0.76f, 0.91f, 1f);
            }
        }

        /// <summary>The interface colour of a form of the gauntlets.</summary>
        public static Color Family(ArmKind kind) { return Family(GauntletRules.Family(kind)); }

        private static Color With(Color c, float alpha) { return new Color(c.r, c.g, c.b, c.a * alpha); }

        private static bool Painting { get { Event e = Event.current; return e != null && e.type == EventType.Repaint; } }

        // ------------------------------------------------------------------ panels

        /// <summary>A plate of dark glass with cut corners and a thin lit edge in the family's colour. alpha 1 is the usual strength.</summary>
        public static void Panel(Rect r, Color family, float alpha) { Panel(r, family, alpha, 0.62f); }

        /// <summary>The same with a chosen glass: body 0 is clear, 1 lets nothing through.</summary>
        public static void Panel(Rect r, Color family, float alpha, float body) { Plate(r, family, CrystalShapes.Dense(body) * alpha, alpha); }

        /// <summary>
        /// A plate the way older drawing code asks for it: glass says how dark the ground is (only its alpha counts), edge is
        /// the colour and the strength of the lit edge. Both may carry the fade of their card.
        /// </summary>
        public static void Plate(Rect r, Color glass, Color edge) { Plate(r, new Color(edge.r, edge.g, edge.b, 1f), CrystalShapes.Dense(glass.a), Mathf.Clamp01(edge.a)); }

        /// <summary>The glass at the strength ground and its lit edge at the strength light, each on its own.</summary>
        private static void Plate(Rect r, Color family, float ground, float light)
        {
            if (CalmFade.Hides() || (ground <= 0.003f && light <= 0.003f) || !Painting) return;
            Color old = GUI.color, glass = new Color(Ink.r + family.r * 0.045f, Ink.g + family.g * 0.045f, Ink.b + family.b * 0.045f, ground);
            float low = Mathf.Min(r.width, r.height);
            if (low < CrystalShapes.SmallEdge * 2f)
            {
                // Too thin for cut corners: plain glass with its light on the left end.
                GUI.color = CalmFade.Of(glass);
                GUI.DrawTexture(r, UIKit.White);
                GUI.color = CalmFade.Of(With(family, 0.8f * light));
                GUI.DrawTexture(new Rect(r.x, r.y, 2f, r.height), UIKit.White);
            }
            else
            {
                bool small = low < CrystalShapes.PanelEdge * 2f;
                GUI.color = CalmFade.Of(glass);
                (small ? PanelSmall : PanelBig).Draw(r, false, false, false, false);
                GUI.color = CalmFade.Of(With(family, light));
                (small ? EdgeSmall : EdgeBig).Draw(r, false, false, false, false);
            }
            GUI.color = old;
        }

        /// <summary>A solid cut stone in one colour (a chosen button, a lit chip).</summary>
        public static void Slab(Rect r, Color stone, float alpha)
        {
            if (CalmFade.Hides() || alpha <= 0.003f || !Painting) return;
            Color old = GUI.color;
            float low = Mathf.Min(r.width, r.height);
            GUI.color = CalmFade.Of(With(stone, alpha));
            if (low < CrystalShapes.SmallEdge * 2f) GUI.DrawTexture(r, UIKit.White);
            else
            {
                bool small = low < CrystalShapes.PanelEdge * 2f;
                (small ? PanelSmall : PanelBig).Draw(r, false, false, false, false);
                GUI.color = CalmFade.Of(new Color(Mathf.Lerp(stone.r, 1f, 0.6f), Mathf.Lerp(stone.g, 1f, 0.6f), Mathf.Lerp(stone.b, 1f, 0.6f), stone.a * alpha));
                (small ? EdgeSmall : EdgeBig).Draw(r, false, false, false, false);
            }
            GUI.color = old;
        }

        /// <summary>Only the lit edge (a chosen or focused piece).</summary>
        public static void Edge(Rect r, Color family, float alpha)
        {
            if (CalmFade.Hides() || alpha <= 0.003f || !Painting) return;
            float low = Mathf.Min(r.width, r.height);
            if (low < CrystalShapes.SmallEdge * 2f) return;
            Color old = GUI.color;
            GUI.color = CalmFade.Of(With(family, alpha));
            (low < CrystalShapes.PanelEdge * 2f ? EdgeSmall : EdgeBig).Draw(r, false, false, false, false);
            GUI.color = old;
        }

        // ------------------------------------------------------------------ bars, stones, rings

        /// <summary>A bar like one long cut stone in its setting. back is how dark the empty setting is, 0 to 1.</summary>
        public static void Bar(Rect r, float value, Color family, float back)
        {
            if (CalmFade.Hides() || !Painting) return;
            Color old = GUI.color;
            if (back > 0f)
            {
                GUI.color = CalmFade.Of(new Color(0.25f + family.r * 0.45f, 0.25f + family.g * 0.45f, 0.28f + family.b * 0.45f, CrystalShapes.Dense(back) * family.a));
                if (r.height < 4.5f) GUI.DrawTexture(r, Black);
                else BarBackStyle.Draw(r, false, false, false, false);
            }
            Stone(r, value, family);
            GUI.color = old;
        }

        /// <summary>Only the stone of a bar, over a setting that is there already (a second value in the same bar).</summary>
        public static void Fill(Rect r, float value, Color family)
        {
            if (CalmFade.Hides() || !Painting) return;
            Color old = GUI.color;
            Stone(r, value, family);
            GUI.color = old;
        }

        private static void Stone(Rect r, float value, Color family)
        {
            float w = r.width * Mathf.Clamp01(value);
            if (w < 0.5f) return;
            Rect f = new Rect(r.x, r.y, w, r.height);
            GUI.color = CalmFade.Of(family);
            if (r.height < 4.5f) { GUI.DrawTexture(f, UIKit.White); return; }
            if (w < CrystalShapes.BarEnd * 2f) { GUI.DrawTexture(f, FillPicture); return; }
            FillStyle.Draw(f, false, false, false, false);
            if (r.height < 9f || w < 40f) return;
            // A tall stone shows its slanting faces.
            float end = CrystalShapes.BarEnd;
            GUI.color = CalmFade.Of(new Color(1f, 1f, 1f, 0.55f * family.a));
            GUI.DrawTextureWithTexCoords(new Rect(f.x + end, f.y, f.width - end * 2f, f.height), CutsPicture, new Rect(0f, 0f, (f.width - end * 2f) / CrystalShapes.BarWidth, 1f));
        }

        /// <summary>One cut stone, filled from its foot (0 is an empty setting, 1 a lit stone).</summary>
        public static void Gem(Rect r, Color c, float fill)
        {
            if (CalmFade.Hides() || !Painting) return;
            Color old = GUI.color;
            fill = Mathf.Clamp01(fill);
            GUI.color = CalmFade.Of(With(c, fill >= 1f ? 0.9f : 0.5f));
            GUI.DrawTexture(r, RimPicture);
            GUI.color = CalmFade.Of(c);
            if (fill >= 1f) GUI.DrawTexture(r, GemPicture);
            else if (fill > 0.02f) GUI.DrawTextureWithTexCoords(new Rect(r.x, r.yMax - r.height * fill, r.width, r.height * fill), GemPicture, new Rect(0f, 0f, 1f, fill));
            GUI.color = old;
        }

        /// <summary>A ring of cut stones in a square: fill lights it clockwise from the top.</summary>
        public static void Ring(Rect r, Color c, float fill)
        {
            if (CalmFade.Hides() || !Painting) return;
            Color old = GUI.color;
            GUI.color = CalmFade.Of(new Color(0.35f + c.r * 0.4f, 0.35f + c.g * 0.4f, 0.38f + c.b * 0.4f, 0.75f * c.a));
            GUI.DrawTexture(r, RingBackPicture);
            int step = fill <= 0.004f ? 0 : Mathf.Clamp(Mathf.RoundToInt(fill * CrystalShapes.RingSteps), 1, CrystalShapes.RingSteps);
            if (step > 0)
            {
                GUI.color = CalmFade.Of(c);
                GUI.DrawTexture(r, RingPicture(step));
            }
            GUI.color = old;
        }

        /// <summary>An eight-sided setting for a small picture (a pet's heart, a power's sign).</summary>
        public static void Socket(Rect r, Color family, float alpha) { Draw(r, SocketPicture, With(family, alpha)); }

        /// <summary>A soft round light.</summary>
        public static void Glow(Rect r, Color c) { Draw(r, GlowPicture, c); }

        /// <summary>A hanging lantern: its iron, and its light when lit is above 0. r is half as wide as tall.</summary>
        public static void Lantern(Rect r, Color light, float lit, float alpha)
        {
            Draw(r, LanternPicture, new Color(0.93f, 0.76f, 0.50f, (lit > 0f ? 1f : 0.55f) * alpha));
            if (lit > 0f) Draw(r, LanternLightPicture, With(light, lit * alpha));
        }

        /// <summary>
        /// The Wardens' five lanterns: one lit for each step of their hunt, gold and blue in turn. right is the right end, size
        /// the room of one lantern. While they search, the lit ones swing between bright and dim.
        /// </summary>
        public static void Lanterns(float right, float y, float size, int lit, bool searching, float alpha)
        {
            float step = size + 4f, wide = step * 5f;
            if (lit > 0) Panel(new Rect(right - wide - 4f, y - 5f, wide + 10f, size + 10f), WardenGold, alpha, 0.55f);
            for (int i = 0; i < 5; i++)
            {
                Rect r = new Rect(right - wide + 4f + i * step + size * 0.14f, y, size * 0.72f, size);
                bool on = i < lit;
                float shine = !on ? 0f : searching ? 0.30f + 0.70f * Mathf.PingPong(Time.unscaledTime * 1.6f + i * 0.35f, 1f) : 1f;
                Color c = (i & 1) == 0 ? WardenGold : WardenBlue;
                if (on) Glow(new Rect(r.center.x - size * 0.75f, r.center.y - size * 0.70f, size * 1.5f, size * 1.5f), With(c, 0.32f * shine * alpha));
                Lantern(r, c, shine, alpha);
            }
        }

        /// <summary>The city's coin.</summary>
        public static void Coin(Rect r, float alpha) { Draw(r, CoinPicture, new Color(1f, 1f, 1f, alpha)); }

        private static void Draw(Rect r, Texture2D t, Color c)
        {
            if (CalmFade.Hides() || !Painting) return;
            Color old = GUI.color;
            GUI.color = CalmFade.Of(c);
            GUI.DrawTexture(r, t);
            GUI.color = old;
        }

        // ------------------------------------------------------------------ the map

        /// <summary>The map's picture with its corners cut round, ready for the frame.</summary>
        public static void MapPicture(Rect r, Texture map, float alpha)
        {
            if (map == null || CalmFade.Hides() || !Painting) return;
            GUI.DrawTexture(r, map, ScaleMode.StretchToFill, true, 0f, CalmFade.Of(new Color(1f, 1f, 1f, alpha)), 0f, CrystalShapes.MapCorner);
        }

        /// <summary>The eight-sided frame of dark stone and gold that stands around the map's picture.</summary>
        public static void MapFrame(Rect map, float alpha)
        {
            if (CalmFade.Hides() || !Painting) return;
            float m = CrystalShapes.MapInset;
            Color old = GUI.color;
            GUI.color = CalmFade.Of(new Color(1f, 1f, 1f, alpha));
            FrameStyle.Draw(new Rect(map.x - m, map.y - m, map.width + m * 2f, map.height + m * 2f), false, false, false, false);
            GUI.color = old;
        }

        // ------------------------------------------------------------------ carved words

        /// <summary>A short heading in carved letters with room between them. Pass capitals.</summary>
        public static void Head(Rect r, string text, int size, Color c, TextAnchor anchor)
        {
            if (string.IsNullOrEmpty(text) || CalmFade.Hides()) return;
            string words = Spaced(LookWords.Seen(text));
            GUIStyle s = HeadStyle(size, anchor);
            Color old = GUI.color;
            c = CalmFade.Of(c);
            GUI.color = new Color(0f, 0f, 0f, 0.85f * c.a);
            GUI.Label(new Rect(r.x + 1.5f, r.y + 1.5f, r.width, r.height), words, s);
            GUI.color = c;
            GUI.Label(r, words, s);
            GUI.color = old;
        }

        /// <summary>How wide Head draws this text.</summary>
        public static float HeadWidth(string text, int size)
        {
            if (string.IsNullOrEmpty(text)) return 0f;
            Measured.text = Spaced(LookWords.Seen(text));
            return HeadStyle(size, TextAnchor.UpperLeft).CalcSize(Measured).x;
        }

        private static readonly GUIContent Measured = new GUIContent();

        /// <summary>The text with a little room between its letters (kept, so drawing makes no garbage).</summary>
        public static string Spaced(string text)
        {
            if (string.IsNullOrEmpty(text)) return "";
            string wide;
            if (Wide.TryGetValue(text, out wide)) return wide;
            // Texts that change all the time must not fill the memory.
            if (Wide.Count > 300) Wide.Clear();
            System.Text.StringBuilder sb = new System.Text.StringBuilder(text.Length * 2);
            for (int i = 0; i < text.Length; i++)
            {
                sb.Append(text[i]);
                if (i < text.Length - 1) sb.Append(' ');
            }
            wide = sb.ToString();
            Wide[text] = wide;
            return wide;
        }

        private static GUIStyle HeadStyle(int size, TextAnchor anchor)
        {
            int key = size * 16 + (int)anchor;
            GUIStyle s;
            if (Heads.TryGetValue(key, out s) && s != null) return s;
            s = new GUIStyle(GUI.skin != null ? GUI.skin.label : GUIStyle.none)
            {
                fontSize = size,
                fontStyle = FontStyle.Bold,
                alignment = anchor,
                wordWrap = false,
                richText = false,
                clipping = TextClipping.Overflow,
                padding = new RectOffset(0, 0, 0, 0),
                margin = new RectOffset(0, 0, 0, 0)
            };
            if (UIHead.Font != null) s.font = UIHead.Font;
            s.normal.textColor = Color.white;
            Heads[key] = s;
            return s;
        }

        // ------------------------------------------------------------------ pictures

        private static GUIStyle PanelBig { get { return _panelBig ?? (_panelBig = Nine(_bodyBig = Points(CrystalShapes.PanelSize, CrystalShapes.PanelSize, (x, y) => CrystalShapes.PanelBody(x, y, false)), CrystalShapes.PanelEdge, CrystalShapes.PanelEdge)); } }
        private static GUIStyle PanelSmall { get { return _panelSmall ?? (_panelSmall = Nine(_bodySmall = Points(CrystalShapes.SmallSize, CrystalShapes.SmallSize, (x, y) => CrystalShapes.PanelBody(x, y, true)), CrystalShapes.SmallEdge, CrystalShapes.SmallEdge)); } }
        private static GUIStyle EdgeBig { get { return _edgeBig ?? (_edgeBig = Nine(_lightBig = Points(CrystalShapes.PanelSize, CrystalShapes.PanelSize, (x, y) => CrystalShapes.PanelLight(x, y, false)), CrystalShapes.PanelEdge, CrystalShapes.PanelEdge)); } }
        private static GUIStyle EdgeSmall { get { return _edgeSmall ?? (_edgeSmall = Nine(_lightSmall = Points(CrystalShapes.SmallSize, CrystalShapes.SmallSize, (x, y) => CrystalShapes.PanelLight(x, y, true)), CrystalShapes.SmallEdge, CrystalShapes.SmallEdge)); } }
        private static GUIStyle BarBackStyle { get { return _back ?? (_back = Nine(_barBack = Points(CrystalShapes.BarWidth, CrystalShapes.BarHeight, CrystalShapes.BarBack), CrystalShapes.BarEnd, 0)); } }
        private static GUIStyle FillStyle { get { return _fill ?? (_fill = Nine(FillPicture, CrystalShapes.BarEnd, 0)); } }
        private static Texture2D FillPicture { get { if (_barFill == null) _barFill = Points(CrystalShapes.BarWidth, CrystalShapes.BarHeight, CrystalShapes.BarFill); return _barFill; } }

        private static Texture2D CutsPicture
        {
            get
            {
                if (_barCuts != null) return _barCuts;
                _barCuts = Points(CrystalShapes.BarWidth, CrystalShapes.BarHeight, CrystalShapes.BarCuts);
                _barCuts.wrapMode = TextureWrapMode.Repeat;
                return _barCuts;
            }
        }

        private static Texture2D GemPicture { get { if (_gem == null) _gem = Square(64, CrystalShapes.Gem); return _gem; } }
        private static Texture2D RimPicture { get { if (_gemRim == null) _gemRim = Square(64, CrystalShapes.GemRim); return _gemRim; } }
        private static Texture2D RingBackPicture { get { if (_ringBack == null) _ringBack = Square(96, (u, v) => CrystalShapes.RingFace(u, v, -1f)); return _ringBack; } }
        private static Texture2D SocketPicture { get { if (_socket == null) _socket = Square(64, CrystalShapes.Socket); return _socket; } }
        private static Texture2D GlowPicture { get { if (_glow == null) _glow = Square(64, CrystalShapes.Glow); return _glow; } }
        private static Texture2D LanternPicture { get { if (_lantern == null) _lantern = Square(64, CrystalShapes.LanternFrame); return _lantern; } }
        private static Texture2D LanternLightPicture { get { if (_lanternLight == null) _lanternLight = Square(64, CrystalShapes.LanternLight); return _lanternLight; } }
        private static Texture2D Black { get { if (_black == null) _black = Square(2, (u, v) => new Vector2(0.12f, 1f)); return _black; } }

        private static Texture2D RingPicture(int step)
        {
            Texture2D t = Rings[step];
            if (t != null) return t;
            float fill = step / (float)CrystalShapes.RingSteps;
            t = Square(96, (u, v) => CrystalShapes.RingFace(u, v, fill));
            Rings[step] = t;
            return t;
        }

        private static Texture2D CoinPicture
        {
            get
            {
                if (_coin != null) return _coin;
                _coin = Colours(64, 64, (x, y) => CrystalShapes.Coin(x / 32f - 1f, 1f - y / 32f));
                return _coin;
            }
        }

        private static GUIStyle FrameStyle
        {
            get
            {
                if (_mapFrame != null) return _mapFrame;
                Color dark = new Color(0.13f, 0.14f, 0.22f), gold = new Color(1f, 0.82f, 0.48f), pale = new Color(0.62f, 0.80f, 1f);
                _frame = Colours(CrystalShapes.FrameSize, CrystalShapes.FrameSize, (x, y) =>
                {
                    Vector2 edge, f = CrystalShapes.MapFrame(x, y, out edge);
                    Color c = Color.Lerp(Color.Lerp(new Color(dark.r * f.x, dark.g * f.x, dark.b * f.x), pale, edge.y * 0.7f), gold, edge.x * (0.55f + 0.45f * f.x));
                    c.a = f.y;
                    return c;
                });
                _mapFrame = Nine(_frame, CrystalShapes.FrameEdge, CrystalShapes.FrameEdge);
                return _mapFrame;
            }
        }

        private static GUIStyle Nine(Texture2D t, int side, int top)
        {
            GUIStyle s = new GUIStyle { border = new RectOffset(side, side, top, top) };
            s.normal.background = t;
            return s;
        }

        /// <summary>A white picture from a shape in points (y from the top).</summary>
        private static Texture2D Points(int w, int h, Func<float, float, Vector2> shape)
        {
            return Colours(w, h, (x, y) => { Vector2 p = shape(x, y); return new Color(p.x, p.x, p.x, p.y); });
        }

        /// <summary>A white picture from a shape in the square from -1 to 1 (v up).</summary>
        private static Texture2D Square(int size, Func<float, float, Vector2> shape)
        {
            float k = 2f / size;
            return Colours(size, size, (x, y) => { Vector2 p = shape(x * k - 1f, 1f - y * k); return new Color(p.x, p.x, p.x, p.y); });
        }

        private static Texture2D Colours(int w, int h, Func<float, float, Color> paint)
        {
            Texture2D t = new Texture2D(w, h, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear, hideFlags = HideFlags.HideAndDontSave };
            Color32[] px = new Color32[w * h];
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++) px[y * w + x] = paint(x + 0.5f, h - y - 0.5f);
            t.SetPixels32(px);
            t.Apply(false, true);
            return t;
        }
    }
}
