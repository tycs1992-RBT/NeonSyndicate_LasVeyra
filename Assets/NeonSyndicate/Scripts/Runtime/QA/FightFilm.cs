using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Threading;
using UnityEngine;
using UnityEngine.Experimental.Rendering;
using UnityEngine.Rendering;

namespace NeonSyndicate
{
    /// <summary>
    /// Films what the player sees and hears at true speed while the game goes on (off unless a tester starts it): the finished
    /// screen with its signs, so many times a second, written as numbered pictures by worker threads, and the sound beside it.
    /// A picture the game had no time for is simply missing; the film script repeats the one before.
    /// </summary>
    public sealed class FightFilm : MonoBehaviour
    {
        /// <summary>Pictures that may wait to be written; more are left out, so that filming never stops the game.</summary>
        private const int MostWaiting = 24;

        /// <summary>The pictures are at most this wide: less to copy and to write, and the clip has this size anyway.</summary>
        private const int Widest = 1280;

        private string _folder;
        private int _rate, _next, _waiting, _written, _missed;
        private double _start;
        private bool _on;
        private RenderTexture _screen, _small;
        /// <summary>The memory of the pictures, used again and again, so that filming leaves nothing to clean up.</summary>
        private readonly System.Collections.Concurrent.ConcurrentBag<byte[]> _free = new System.Collections.Concurrent.ConcurrentBag<byte[]>();
        private FightFilmEar _ear;

        // the rolling film: only the stretches somebody asked for stay
        private float _hold;
        private int _oldest;
        private readonly List<Vector2Int> _keep = new List<Vector2Int>();

        /// <summary>How many pictures were written so far, and how many the game had no time for.</summary>
        public int Written { get { return _written; } }
        public int Missed { get { return _missed; } }

        /// <summary>Seconds of film so far, and the folder it goes into.</summary>
        public float Seconds { get { return (float)(Time.realtimeSinceStartupAsDouble - _start); } }
        public string Folder { get { return _folder; } }

        /// <summary>True when this frame goes into the film: a single picture of the screen taken in the same frame would come out black.</summary>
        public bool TakesNow { get { return _on && (int)((Time.realtimeSinceStartupAsDouble + 0.004 - _start) * _rate) >= _next; } }

        /// <summary>Starts filming into a folder (it is made when it is missing), rate pictures a second.</summary>
        public static FightFilm Begin(string folder, int rate)
        {
            Directory.CreateDirectory(folder);
            GameObject go = new GameObject("Fight film");
            DontDestroyOnLoad(go);
            FightFilm f = go.AddComponent<FightFilm>();
            f._folder = folder;
            f._rate = Mathf.Clamp(rate, 10, 60);
            f._start = Time.realtimeSinceStartupAsDouble;
            f._on = true;
            AudioListener ear = FindAnyObjectByType<AudioListener>();
            if (ear != null)
            {
                f._ear = ear.gameObject.AddComponent<FightFilmEar>();
                f._ear.Begin(Path.Combine(folder, "film.wav"));
            }
            f.StartCoroutine(f.Roll());
            return f;
        }

        /// <summary>
        /// A rolling film for a long fight: pictures older than this many seconds are thrown away again, except the stretches that
        /// Keep asked for. The sound is kept whole.
        /// </summary>
        public void Rolling(float seconds) { _hold = Mathf.Max(2f, seconds); }

        /// <summary>Something worth seeing happens now: the film keeps what was just before it and what comes after it.</summary>
        public void Keep(float before, float after)
        {
            int now = (int)(Seconds * _rate);
            _keep.Add(new Vector2Int(now - (int)(before * _rate), now + (int)(after * _rate)));
        }

        private void Forget(int now)
        {
            int until = now - (int)(_hold * _rate);
            List<string> gone = null;
            for (; _oldest < until; _oldest++)
            {
                bool kept = false;
                for (int i = 0; i < _keep.Count && !kept; i++) kept = _oldest >= _keep[i].x && _oldest <= _keep[i].y;
                if (kept) continue;
                if (gone == null) gone = new List<string>(64);
                gone.Add(Path.Combine(_folder, "f_" + _oldest.ToString("00000") + ".jpg"));
            }
            if (gone == null) return;
            ThreadPool.QueueUserWorkItem(o =>
            {
                foreach (string f in gone)
                {
                    try { File.Delete(f); }
                    catch (Exception) { }
                }
            });
        }

        private IEnumerator Roll()
        {
            WaitForEndOfFrame end = new WaitForEndOfFrame();
            while (_on)
            {
                yield return end;
                int now = (int)((Time.realtimeSinceStartupAsDouble - _start) * _rate);
                if (now < _next) continue;
                _missed += now - _next;
                _next = now + 1;
                if (_hold > 0f && now - _oldest > (_hold + 1f) * _rate) Forget(now);
                if (_waiting >= MostWaiting) { _missed++; continue; }
                try { Take(now); }
                catch (Exception e)
                {
                    Log.Exception("Fight film", e);
                    _on = false;
                }
            }
        }

        private void Take(int number)
        {
            int full = Screen.width, tall = Screen.height, w = Mathf.Min(full, Widest) & ~1, h = Mathf.RoundToInt(tall * (w / (float)full)) & ~1;
            if (_screen == null || _screen.width != full || _screen.height != tall)
            {
                Free();
                _screen = new RenderTexture(full, tall, 0, GraphicsFormat.R8G8B8A8_SRGB) { name = "Fight film screen", filterMode = FilterMode.Bilinear };
                _small = new RenderTexture(w, h, 0, GraphicsFormat.R8G8B8A8_SRGB) { name = "Fight film picture" };
            }
            ScreenCapture.CaptureScreenshotIntoRenderTexture(_screen);
            // On some graphics systems the screen comes upside down; the picture is written the right way up.
            if (SystemInfo.graphicsUVStartsAtTop) Graphics.Blit(_screen, _small, new Vector2(1f, -1f), new Vector2(0f, 1f));
            else Graphics.Blit(_screen, _small);
            _waiting++;
            AsyncGPUReadback.Request(_small, 0, r => Got(r, number, w, h));
        }

        private void Got(AsyncGPUReadbackRequest r, int number, int w, int h)
        {
            if (r.hasError)
            {
                _waiting--;
                _missed++;
                return;
            }
            Unity.Collections.NativeArray<byte> data = r.GetData<byte>();
            byte[] raw;
            if (!_free.TryTake(out raw) || raw.Length != data.Length) raw = new byte[data.Length];
            data.CopyTo(raw);
            string file = Path.Combine(_folder, "f_" + number.ToString("00000") + ".jpg");
            ThreadPool.QueueUserWorkItem(o =>
            {
                try
                {
                    File.WriteAllBytes(file, ImageConversion.EncodeArrayToJPG(raw, GraphicsFormat.R8G8B8A8_SRGB, (uint)w, (uint)h, 0, 90));
                    Interlocked.Increment(ref _written);
                }
                catch (Exception) { Interlocked.Increment(ref _missed); }
                finally
                {
                    _free.Add(raw);
                    Interlocked.Decrement(ref _waiting);
                }
            });
        }

        /// <summary>Stops filming; the last pictures are still written. The sound goes into film.wav, the numbers into film.txt.</summary>
        public void End()
        {
            if (!_on && _ear == null) return;
            _on = false;
            double seconds = Time.realtimeSinceStartupAsDouble - _start;
            if (_ear != null)
            {
                _ear.End();
                Destroy(_ear);
                _ear = null;
            }
            File.WriteAllText(Path.Combine(_folder, "film.txt"), "rate " + _rate + "\nframes " + _next + "\nseconds " + seconds.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture)
                + "\nmissed " + _missed + "\nsize " + Screen.width + "x" + Screen.height + "\n");
            StartCoroutine(Leave());
        }

        private IEnumerator Leave()
        {
            float until = Time.realtimeSinceStartup + 8f;
            while (_waiting > 0 && Time.realtimeSinceStartup < until) yield return null;
            Destroy(gameObject);
        }

        private void Free()
        {
            if (_screen != null) Destroy(_screen);
            if (_small != null) Destroy(_small);
            _screen = _small = null;
        }

        private void OnDestroy()
        {
            _on = false;
            Free();
        }
    }
}
