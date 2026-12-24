using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// The icons of the game: one family of cut gems for every form, power, facet, Strain, trait, named gauntlet, Artifact,
    /// place, crystal, answer, swarm kind and horde boss. No picture files: each icon is painted once from the pure shapes
    /// of IconGlyphs (128 by 128, on a worker thread when it can wait), sent to the graphics card with smaller copies and
    /// kept. Drawing costs one draw and makes no garbage. While a picture is still being painted, Draw shows the plain gem
    /// of the family for a frame or two.
    /// </summary>
    public static partial class LookIcons
    {
        /// <summary>The size of every picture.</summary>
        public const int Size = 128;
        /// <summary>The size of the ring pictures that show a rarity.</summary>
        private const int RimSize = 64;
        /// <summary>At most this many pictures are kept (about 13.3 MB with their smaller copies); the one unused longest goes first.</summary>
        public const int MostKept = 152;
        /// <summary>Warm and Draw spend at most this long in one frame on sending finished pictures to the card.</summary>
        public const double FrameMilliseconds = 1.5;

        private sealed class Kept
        {
            public Texture2D Picture;
            public int Used;
        }

        private struct Painted
        {
            public int Key, Run;
            public byte[] Pixels;
        }

        private static readonly Dictionary<int, Kept> Made = new Dictionary<int, Kept>(192);
        private static readonly HashSet<int> Asked = new HashSet<int>();
        private static readonly ConcurrentQueue<int> Waiting = new ConcurrentQueue<int>();
        private static readonly ConcurrentQueue<Painted> Ready = new ConcurrentQueue<Painted>();
        private static readonly ConcurrentBag<byte[]> Spare = new ConcurrentBag<byte[]>();
        private static readonly Texture2D[] Rims = new Texture2D[IconGlyphs.Kinds];
        private static readonly Stopwatch Clock = new Stopwatch();
        private static IconPainter _mine;
        private static byte[] _pixels;
        private static int _run, _working, _tick, _warmKind, _warmId, _pumped = -1;
        private static double _spent;

        /// <summary>How many pictures are kept now, and how many wait to be painted. For the debug page.</summary>
        public static int KeptCount { get { return Made.Count; } }
        public static int WaitingCount { get { return Asked.Count; } }

        /// <summary>Forgets every picture (called by CrystalArtStatics.ResetStatics). Work still on its way is thrown away when it arrives.</summary>
        public static void ResetStatics()
        {
            _run++;
            foreach (KeyValuePair<int, Kept> k in Made) Drop(k.Value.Picture);
            Made.Clear();
            Asked.Clear();
            int key;
            while (Waiting.TryDequeue(out key)) { }
            Painted p;
            while (Ready.TryDequeue(out p)) { }
            for (int i = 0; i < Rims.Length; i++) { Drop(Rims[i]); Rims[i] = null; }
            _mine = null;
            _pixels = null;
            _tick = _warmKind = _warmId = 0;
            _pumped = -1;
            _spent = 0.0;
            SheetReset();
        }

        private static void Drop(Texture2D t)
        {
            if (t == null) return;
            if (Application.isPlaying) Object.Destroy(t); else Object.DestroyImmediate(t);
        }

        // ------------------------------------------------------------------ keys

        private static int Key(IconKind kind, int id, WarFamily family)
        {
            int f = (int)family;
            if (f < 0 || f > 3) f = 0;
            int k = (int)kind;
            if (k < 0 || k >= IconGlyphs.Kinds) k = 0;
            // An id out of range is the plain gem of the family: one picture for all of them.
            int i = IconGlyphs.Known((IconKind)k, id) ? id + 1 : 0;
            return (k << 12) | (i << 2) | f;
        }

        private static IconKind KindOf(int key) { return (IconKind)(key >> 12); }
        private static int IdOf(int key) { return ((key >> 2) & 1023) - 1; }
        private static int FamilyOf(int key) { return key & 3; }

        // ------------------------------------------------------------------ what others call

        /// <summary>
        /// Draws one icon. Call it inside OnGUI in UIKit's scaled space. rarity -1 draws no ring, 0 to 5 a ring in the
        /// colour of that rarity. It fades with its panel like the pieces of CrystalUi.
        /// </summary>
        public static void Draw(Rect r, IconKind kind, int id, WarFamily family, int rarity = -1, float alpha = 1f)
        {
            if (CalmFade.Hides() || alpha <= 0.003f) return;
            Event e = Event.current;
            if (e == null || e.type != EventType.Repaint) return;
            Pump();
            int key = Key(kind, id, family);
            Kept kept;
            Color old = GUI.color;
            if (Made.TryGetValue(key, out kept) && kept.Picture != null)
            {
                kept.Used = ++_tick;
                GUI.color = CalmFade.Of(new Color(1f, 1f, 1f, alpha));
                GUI.DrawTexture(r, kept.Picture);
            }
            else
            {
                Ask(key);
                Color c = CrystalUi.Family((WarFamily)FamilyOf(key));
                c.a = alpha;
                CrystalUi.Gem(new Rect(r.x + r.width * 0.22f, r.y + r.height * 0.05f, r.width * 0.56f, r.height * 0.9f), c, 1f);
            }
            if (rarity >= 0)
            {
                Texture2D rim = Rim(KindOf(key));
                if (rim != null)
                {
                    Color c = GearSystem.RarityColor((Rarity)Mathf.Clamp(rarity, 0, 5));
                    c.a = alpha;
                    GUI.color = CalmFade.Of(c);
                    GUI.DrawTexture(r, rim);
                }
            }
            GUI.color = old;
        }

        /// <summary>The finished picture of one icon, 128 by 128, made at once when it is not there yet (about a millisecond) and kept.</summary>
        public static Texture2D Get(IconKind kind, int id, WarFamily family)
        {
            int key = Key(kind, id, family);
            Kept kept;
            if (Made.TryGetValue(key, out kept) && kept.Picture != null)
            {
                kept.Used = ++_tick;
                return kept.Picture;
            }
            if (_mine == null) _mine = new IconPainter();
            if (_pixels == null) _pixels = new byte[Size * Size * 4];
            _mine.Paint(KindOf(key), IdOf(key), FamilyOf(key), Size, _pixels, true);
            return Keep(key, _pixels);
        }

        /// <summary>
        /// Makes the next few icons that are missing, in the order the pages need them. Call it once a frame while the game
        /// loads or a page is open. The painting runs on a worker thread; this call itself stays under 1.5 ms.
        /// </summary>
        public static void Warm()
        {
            Pump();
            if (Made.Count + Asked.Count >= MostKept - 4) return;
            for (int asked = 0, steps = 0; asked < 3 && steps < 24 && _warmKind < WarmOrder.Length; steps++)
            {
                IconKind kind = WarmOrder[_warmKind];
                if (_warmId >= IconGlyphs.Count(kind)) { _warmKind++; _warmId = 0; continue; }
                int key = Key(kind, _warmId, (WarFamily)IconGlyphs.FamilyOf(kind, _warmId));
                _warmId++;
                if (Made.ContainsKey(key) || Asked.Contains(key)) continue;
                Ask(key);
                asked++;
            }
        }

        private static readonly IconKind[] WarmOrder =
        {
            IconKind.Form, IconKind.Crystal, IconKind.Power, IconKind.Family, IconKind.Answer, IconKind.Strain, IconKind.Facet, IconKind.Trait,
            IconKind.Named, IconKind.Artifact, IconKind.Place, IconKind.SwarmKind, IconKind.HordeBoss
        };

        // ------------------------------------------------------------------ making

        private static void Ask(int key)
        {
            if (!Asked.Add(key)) return;
            Waiting.Enqueue(key);
            if (Interlocked.CompareExchange(ref _working, 1, 0) != 0) return;
            Task.Run((System.Action)Work);
        }

        /// <summary>The worker: paints what waits, one after the other, and stops when nothing is left.</summary>
        private static void Work()
        {
            try
            {
                IconPainter painter = new IconPainter();
                while (true)
                {
                    int key;
                    while (Waiting.TryDequeue(out key))
                    {
                        int run = Volatile.Read(ref _run);
                        byte[] px;
                        if (!Spare.TryTake(out px) || px == null || px.Length != Size * Size * 4) px = new byte[Size * Size * 4];
                        painter.Paint(KindOf(key), IdOf(key), FamilyOf(key), Size, px, true);
                        Ready.Enqueue(new Painted { Key = key, Run = run, Pixels = px });
                    }
                    Interlocked.Exchange(ref _working, 0);
                    // Something may have been asked for between the last look and the flag.
                    if (Waiting.IsEmpty || Interlocked.CompareExchange(ref _working, 1, 0) != 0) return;
                }
            }
            catch (System.Exception)
            {
                // Never let a worker take the game down: the missing icons stay plain gems and Get can still paint them.
                Interlocked.Exchange(ref _working, 0);
            }
        }

        /// <summary>Sends finished pictures to the card, at most 1.5 ms in one frame.</summary>
        private static void Pump()
        {
            if (Ready.IsEmpty) return;
            int frame = Time.frameCount;
            if (frame != _pumped) { _pumped = frame; _spent = 0.0; }
            if (_spent >= FrameMilliseconds) return;
            Clock.Restart();
            Painted p;
            while (_spent + Clock.Elapsed.TotalMilliseconds < FrameMilliseconds && Ready.TryDequeue(out p))
            {
                if (p.Run == _run)
                {
                    Asked.Remove(p.Key);
                    if (!Made.ContainsKey(p.Key)) Keep(p.Key, p.Pixels);
                }
                Spare.Add(p.Pixels);
            }
            _spent += Clock.Elapsed.TotalMilliseconds;
        }

        private static Texture2D Keep(int key, byte[] pixels)
        {
            if (Made.Count >= MostKept) Forget();
            Texture2D t = new Texture2D(Size, Size, TextureFormat.RGBA32, true, false)
            {
                name = "LookIcon " + KindOf(key) + " " + IdOf(key),
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Trilinear,
                hideFlags = HideFlags.HideAndDontSave
            };
            t.SetPixelData(pixels, 0);
            t.Apply(true, true);
            Kept kept;
            if (Made.TryGetValue(key, out kept)) { Drop(kept.Picture); kept.Picture = t; kept.Used = ++_tick; }
            else Made[key] = new Kept { Picture = t, Used = ++_tick };
            Asked.Remove(key);
            return t;
        }

        /// <summary>Lets go of the picture that was not used for the longest time.</summary>
        private static void Forget()
        {
            int oldest = int.MaxValue, at = -1;
            foreach (KeyValuePair<int, Kept> k in Made)
                if (k.Value.Used < oldest) { oldest = k.Value.Used; at = k.Key; }
            if (at < 0) return;
            Drop(Made[at].Picture);
            Made.Remove(at);
        }

        private static Texture2D Rim(IconKind kind)
        {
            int k = (int)kind;
            if (Rims[k] != null) return Rims[k];
            if (_mine == null) _mine = new IconPainter();
            byte[] px = new byte[RimSize * RimSize * 4];
            _mine.PaintRim(kind, RimSize, px, true);
            Texture2D t = new Texture2D(RimSize, RimSize, TextureFormat.RGBA32, true, false)
            {
                name = "LookIcon rim " + kind,
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Trilinear,
                hideFlags = HideFlags.HideAndDontSave
            };
            t.SetPixelData(px, 0);
            t.Apply(true, true);
            Rims[k] = t;
            return t;
        }
    }
}
