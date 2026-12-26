using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// Settings: the page "Sounds". The four volumes, and below them what was heard a moment ago, in plain words: HEAR plays it
    /// again, OFF keeps it quiet for good. The list is taken when the page opens, so no row moves under the pointer.
    /// </summary>
    public sealed partial class MenuSystem
    {
        /// <summary>The number of the page "Sounds" in the settings.</summary>
        internal const int SoundsPage = 4;

        private static readonly Color SoundsSmall = new Color(0.8f, 0.85f, 0.9f);

        private List<SoundRow> _soundRows = new List<SoundRow>();
        private bool _soundsOff;
        private int _soundsLeaf, _soundsDrawn = -10;
        private AudioSource _again;
        private string _againName = "";
        private float _againUntil;

        private void DrawSounds(Rect r, float x, float y)
        {
            if (Time.frameCount - _soundsDrawn > 2) TakeSounds(false);
            _soundsDrawn = Time.frameCount;
            float w = r.width - 80f, half = w * 0.5f, lw = Mathf.Min(220f, half * 0.4f), sw = half - lw - 130f, y2 = y;
            Settings.MasterVolume = VolumeSlider(ref y, x, lw, sw, "Master volume", Settings.MasterVolume);
            Settings.MusicVolume = VolumeSlider(ref y, x, lw, sw, "Music volume", Settings.MusicVolume);
            Settings.SfxVolume = VolumeSlider(ref y2, x + half, lw, sw, "Effects volume", Settings.SfxVolume);
            Settings.VoiceVolume = VolumeSlider(ref y2, x + half, lw, sw, "Voices", Settings.VoiceVolume);
            y += 6f;
            UIKit.Text(new Rect(x, y, w, 26f), "Something annoys you? HEAR plays it again. Switch it from ON to OFF and it stays quiet for good.", 18, SoundsSmall, TextAnchor.UpperLeft);
            y += 34f;
            int off = RecordedSounds.Memory.OffCount;
            if (UIKit.Button(new Rect(x, y, 190f, 40f), "Just heard", !_soundsOff, 20)) TakeSounds(false);
            if (UIKit.Button(new Rect(x + 200f, y, 230f, 40f), "Switched off: " + off, _soundsOff, 20)) TakeSounds(true);
            if (_soundsOff && off > 0 && UIKit.Button(new Rect(x + 440f, y, 140f, 40f), "All on", false, 20))
            {
                RecordedSounds.AllOn();
                TakeSounds(true);
                Status("Every sound is on again.");
            }
            float top = y + 54f;
            int columns = SoundsPageRules.Columns(w), under = SoundsPageRules.Rows(r.yMax - 72f - top), leaves = SoundsPageRules.Leaves(_soundRows.Count, columns * under);
            _soundsLeaf = Mathf.Clamp(_soundsLeaf, 0, leaves - 1);
            if (leaves > 1)
            {
                if (UIKit.Button(new Rect(x + w - 230f, y, 60f, 40f), "<", false, 20)) _soundsLeaf = (_soundsLeaf + leaves - 1) % leaves;
                UIKit.Text(new Rect(x + w - 165f, y, 100f, 40f), (_soundsLeaf + 1) + " of " + leaves, 20, Color.white, TextAnchor.MiddleCenter);
                if (UIKit.Button(new Rect(x + w - 60f, y, 60f, 40f), ">", false, 20)) _soundsLeaf = (_soundsLeaf + 1) % leaves;
            }
            if (_soundRows.Count == 0)
                UIKit.Text(new Rect(x, top + 6f, w, 30f), _soundsOff ? "Nothing is switched off." : "Nothing yet. Play for a moment, then come back here.", 20, SoundsSmall, TextAnchor.UpperLeft);
            float cw = SoundsPageRules.ColumnWidth(w);
            for (int i = 0, k = _soundsLeaf * columns * under; i < columns * under && k < _soundRows.Count; i++, k++)
                SoundLine(k, new Rect(x + i / under * (cw + SoundsPageRules.ColumnGap), top + i % under * SoundsPageRules.RowHeight, cw, SoundsPageRules.RowHeight));
        }

        private float VolumeSlider(ref float y, float x, float lw, float sw, string label, float value)
        {
            return SettingSlider(ref y, x, lw, sw, label, value, 0f, 1f, value < 0.005f ? "off" : Mathf.RoundToInt(value * 100f) + "%");
        }

        private void SoundLine(int index, Rect r)
        {
            SoundRow s = _soundRows[index];
            float room = r.width - SoundsPageRules.ButtonRoom;
            if (s.Font == 0)
            {
                s.Font = UiFit.LargestFont(20, 13, room, size => UIKit.Measure(s.Words, size).x);
                _soundRows[index] = s;
            }
            UIKit.Text(new Rect(r.x, r.y, room, 26f), s.Words, s.Font, s.On ? Color.white : new Color(0.6f, 0.62f, 0.66f), TextAnchor.UpperLeft);
            UIKit.Text(new Rect(r.x, r.y + 23f, room, 20f), s.When.Length > 0 ? s.When + "   (" + s.Name + ")" : "(" + s.Name + ")", 14, SoundsSmall, TextAnchor.UpperLeft);
            if (s.Again && UIKit.Button(new Rect(r.xMax - 190f, r.y + 1f, 92f, 38f), "HEAR", false, 18)) HearAgain(s);
            if (!UIKit.Button(new Rect(r.xMax - 92f, r.y + 1f, 92f, 38f), s.On ? "ON" : "OFF", s.On, 18)) return;
            s.On = !s.On;
            _soundRows[index] = s;
            RecordedSounds.Switch(s.Name, s.On);
            if (!s.On) StopAgain();
            Status(s.On ? "It can be heard again." : "It stays quiet from now on.");
        }

        private void TakeSounds(bool switchedOff)
        {
            _soundsOff = switchedOff;
            _soundsLeaf = 0;
            _soundRows = RecordedSounds.Page(switchedOff);
        }

        private void HearAgain(SoundRow s)
        {
            StopAgain();
            float volume, from;
            AudioClip clip = RecordedSounds.Again(s.Name, s.Last, out volume, out from);
            if (clip == null)
            {
                Status("This sound cannot be played here.");
                return;
            }
            if (_again == null)
            {
                _again = gameObject.AddComponent<AudioSource>();
                _again.playOnAwake = false;
                _again.spatialBlend = 0f;
                _again.ignoreListenerPause = true;
            }
            _againName = s.Name;
            _again.clip = clip;
            _again.volume = volume;
            _again.time = Mathf.Clamp(from, 0f, Mathf.Max(0f, clip.length - 0.1f));
            _again.Play();
            _againUntil = Time.unscaledTime + (RecordedSounds.IsMusic(s.Name) ? SoundsPageRules.AgainMusic : SoundsPageRules.AgainSeconds);
        }

        /// <summary>What is played again ends after a moment, and when the page is left.</summary>
        private void TickSounds()
        {
            if (_again != null && _again.clip != null && (Time.unscaledTime > _againUntil || Time.frameCount - _soundsDrawn > 3)) StopAgain();
        }

        private void StopAgain()
        {
            if (_again == null || _again.clip == null) return;
            AudioClip clip = _again.clip;
            _again.Stop();
            _again.clip = null;
            RecordedSounds.Enough(_againName, clip);
        }
    }
}
