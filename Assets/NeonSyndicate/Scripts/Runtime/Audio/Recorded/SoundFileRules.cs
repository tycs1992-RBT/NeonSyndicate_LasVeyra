using System;

namespace NeonSyndicate
{
    /// <summary>The three folders of recorded sound under Resources/Sound.</summary>
    public enum SoundFolder { None, Effects, Voices, Music }

    /// <summary>How a file of one of the folders is brought into the game.</summary>
    public struct SoundFilePlan
    {
        /// <summary>One channel (effects and voices), or as the file is (music).</summary>
        public bool Mono;
        /// <summary>ADPCM, unpacked as it is loaded: short effects start at once. Else Vorbis.</summary>
        public bool Quick;
        /// <summary>Read from the disk while it plays (music).</summary>
        public bool Streamed;
        /// <summary>Loaded without anybody waiting for it, and only when it is asked for (voices).</summary>
        public bool Later;
        /// <summary>The quality of Vorbis, 0 to 1.</summary>
        public float Quality;
    }

    /// <summary>
    /// The import settings of the recorded sound files, without the engine and the editor (Scripts/Editor/SoundImportDefaults
    /// sets them): which folder a file lies in, how long an .ogg file is, and what follows from that.
    /// </summary>
    public static class SoundFileRules
    {
        /// <summary>Only files under this folder are touched.</summary>
        public const string Root = "Assets/NeonSyndicate/Resources/Sound/";
        /// <summary>An effect from this length on stays packed in memory.</summary>
        public const float LongEffect = 4f;

        /// <summary>The folder a path lies in, None for everything that is not ours.</summary>
        public static SoundFolder FolderOf(string path)
        {
            if (string.IsNullOrEmpty(path)) return SoundFolder.None;
            string p = path.Replace('\\', '/');
            if (!p.StartsWith(Root, StringComparison.Ordinal)) return SoundFolder.None;
            string rest = p.Substring(Root.Length);
            if (rest.StartsWith("Effects/", StringComparison.Ordinal)) return SoundFolder.Effects;
            if (rest.StartsWith("Voices/", StringComparison.Ordinal)) return SoundFolder.Voices;
            return rest.StartsWith("Music/", StringComparison.Ordinal) ? SoundFolder.Music : SoundFolder.None;
        }

        /// <summary>The name of the sound a file belongs to: no folder, no ending, no number of the take.</summary>
        public static string SlugOf(string path)
        {
            if (string.IsNullOrEmpty(path)) return "";
            string name = path.Substring(path.Replace('\\', '/').LastIndexOf('/') + 1);
            int dot = name.LastIndexOf('.'), take = name.IndexOf(RecordedRules.TakeMark, StringComparison.Ordinal);
            if (dot >= 0) name = name.Substring(0, dot);
            return take > 0 && take < name.Length ? name.Substring(0, take) : name;
        }

        /// <summary>What to do with a file. An effect of unknown length (0) counts as short.</summary>
        public static SoundFilePlan Plan(SoundFolder folder, float seconds, bool loop)
        {
            switch (folder)
            {
                case SoundFolder.Effects: return new SoundFilePlan { Mono = true, Quick = !loop && seconds < LongEffect, Quality = 0.6f };
                case SoundFolder.Voices: return new SoundFilePlan { Mono = true, Later = true, Quality = 0.6f };
                case SoundFolder.Music: return new SoundFilePlan { Streamed = true, Quality = 0.65f };
                default: return new SoundFilePlan();
            }
        }

        /// <summary>
        /// Length and channels of an .ogg file with Vorbis or Opus sound, read from its own bytes: the first page says the rate,
        /// the last page how many samples there are. False (and 0) for anything else.
        /// </summary>
        public static bool ReadOgg(byte[] file, out float seconds, out int channels)
        {
            seconds = 0f;
            channels = 0;
            if (file == null || file.Length < 64 || !IsPage(file, 0)) return false;
            int head = 27 + file[26];
            if (head + 16 > file.Length) return false;
            double rate;
            if (file[head] == 1 && file[head + 1] == 'v' && file[head + 2] == 'o' && file[head + 3] == 'r')
            {
                channels = file[head + 11];
                rate = BitConverter.ToUInt32(file, head + 12);
            }
            else if (file[head] == 'O' && file[head + 1] == 'p' && file[head + 2] == 'u' && file[head + 3] == 's')
            {
                channels = file[head + 9];
                rate = 48000.0;
            }
            else return false;
            if (rate < 1.0) return false;
            for (int i = file.Length - 27; i >= 0; i--)
            {
                if (!IsPage(file, i)) continue;
                long samples = BitConverter.ToInt64(file, i + 6);
                if (samples <= 0) continue;
                seconds = (float)(samples / rate);
                return true;
            }
            return false;
        }

        private static bool IsPage(byte[] b, int at)
        {
            return at + 27 <= b.Length && b[at] == 'O' && b[at + 1] == 'g' && b[at + 2] == 'g' && b[at + 3] == 'S';
        }
    }
}
