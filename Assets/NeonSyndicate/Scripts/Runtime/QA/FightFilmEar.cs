using System;
using System.Collections.Concurrent;
using System.IO;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// Hears what the player hears while a film is made (FightFilm puts it beside the listener) and writes it into a sound file as
    /// it goes on, so that a film of twenty minutes needs no memory.
    /// </summary>
    public sealed class FightFilmEar : MonoBehaviour
    {
        private readonly ConcurrentQueue<byte[]> _heard = new ConcurrentQueue<byte[]>();
        private int _channels = 2, _rate = 48000, _bytes;
        private FileStream _file;

        private void Awake() { _rate = AudioSettings.outputSampleRate; }

        /// <summary>Opens the sound file. Its head is written again at the end, when the length is known.</summary>
        public void Begin(string file)
        {
            _file = File.Create(file);
            Head();
        }

        private void OnAudioFilterRead(float[] data, int channels)
        {
            // The sound thread: only a copy, no Unity calls.
            byte[] body = new byte[data.Length * 2];
            for (int i = 0; i < data.Length; i++)
            {
                float f = data[i];
                short v = (short)((f > 1f ? 1f : f < -1f ? -1f : f) * 32767f);
                body[2 * i] = (byte)(v & 255);
                body[2 * i + 1] = (byte)((v >> 8) & 255);
            }
            _channels = channels;
            _heard.Enqueue(body);
        }

        private void Update()
        {
            byte[] body;
            while (_file != null && _heard.TryDequeue(out body))
            {
                _file.Write(body, 0, body.Length);
                _bytes += body.Length;
            }
        }

        /// <summary>Writes the rest and the right length, and closes the file.</summary>
        public void End()
        {
            if (_file == null) return;
            Update();
            Head();
            _file.Dispose();
            _file = null;
        }

        private void OnDestroy() { End(); }

        private void Head()
        {
            _file.Seek(0, SeekOrigin.Begin);
            byte[] head = new byte[44];
            using (MemoryStream m = new MemoryStream(head))
            using (BinaryWriter w = new BinaryWriter(m))
            {
                w.Write(System.Text.Encoding.ASCII.GetBytes("RIFF"));
                w.Write(36 + _bytes);
                w.Write(System.Text.Encoding.ASCII.GetBytes("WAVEfmt "));
                w.Write(16);
                w.Write((short)1);
                w.Write((short)_channels);
                w.Write(_rate);
                w.Write(_rate * _channels * 2);
                w.Write((short)(_channels * 2));
                w.Write((short)16);
                w.Write(System.Text.Encoding.ASCII.GetBytes("data"));
                w.Write(_bytes);
            }
            _file.Write(head, 0, head.Length);
            _file.Seek(0, SeekOrigin.End);
        }
    }
}
