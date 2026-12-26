using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>Hears what the player hears while a film is made (FightFilm puts it beside the listener) and writes it as a sound file.</summary>
    public sealed class FightFilmEar : MonoBehaviour
    {
        private readonly List<float[]> _parts = new List<float[]>(4096);
        private int _channels = 2, _rate = 48000, _samples;

        private void Awake() { _rate = AudioSettings.outputSampleRate; }

        private void OnAudioFilterRead(float[] data, int channels)
        {
            // The sound thread: only a copy, no Unity calls.
            float[] copy = new float[data.Length];
            Buffer.BlockCopy(data, 0, copy, 0, data.Length * 4);
            lock (_parts)
            {
                _channels = channels;
                _parts.Add(copy);
                _samples += data.Length;
            }
        }

        /// <summary>Writes everything heard so far as 16 bit sound.</summary>
        public void Save(string file)
        {
            lock (_parts)
            {
                byte[] body = new byte[_samples * 2];
                int at = 0;
                foreach (float[] p in _parts)
                    for (int i = 0; i < p.Length; i++)
                    {
                        short v = (short)(Mathf.Clamp(p[i], -1f, 1f) * 32767f);
                        body[at++] = (byte)(v & 255);
                        body[at++] = (byte)((v >> 8) & 255);
                    }
                using (BinaryWriter w = new BinaryWriter(File.Create(file)))
                {
                    w.Write(System.Text.Encoding.ASCII.GetBytes("RIFF"));
                    w.Write(36 + body.Length);
                    w.Write(System.Text.Encoding.ASCII.GetBytes("WAVEfmt "));
                    w.Write(16);
                    w.Write((short)1);
                    w.Write((short)_channels);
                    w.Write(_rate);
                    w.Write(_rate * _channels * 2);
                    w.Write((short)(_channels * 2));
                    w.Write((short)16);
                    w.Write(System.Text.Encoding.ASCII.GetBytes("data"));
                    w.Write(body.Length);
                    w.Write(body);
                }
            }
        }
    }
}
