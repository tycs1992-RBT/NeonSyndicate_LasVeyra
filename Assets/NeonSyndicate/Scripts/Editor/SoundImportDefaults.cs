#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
namespace NeonSyndicate.Editor
{
    /// <summary>
    /// The import settings of the recorded sound files (Assets/NeonSyndicate/Resources/Sound), set each time one is imported, so
    /// nobody has to click them: effects are mono, short ones ADPCM and unpacked as they load, long or looped ones Vorbis and
    /// packed in memory; voices are mono Vorbis, loaded in the background when somebody speaks; music is stereo Vorbis and read
    /// from the disk while it plays. The numbers are in SoundFileRules. No other sound file in the project is touched.
    /// </summary>
    public sealed class SoundImportDefaults : AssetPostprocessor
    {
        private static HashSet<string> _loops;

        /// <summary>A higher number makes Unity import the sound files again after the rules changed.</summary>
        public override uint GetVersion() { return 1; }

        private void OnPreprocessAudio()
        {
            SoundFolder folder = SoundFileRules.FolderOf(assetPath);
            AudioImporter audio = assetImporter as AudioImporter;
            if (folder == SoundFolder.None || audio == null) return;
            float seconds = 0f;
            int channels = 0;
            try { SoundFileRules.ReadOgg(File.ReadAllBytes(assetPath), out seconds, out channels); }
            catch (Exception e) { Debug.LogWarning("Sound import: the length of " + assetPath + " could not be read (" + e.Message + "). It counts as short."); }
            SoundFilePlan plan = SoundFileRules.Plan(folder, seconds, folder == SoundFolder.Effects && Loops().Contains(SoundFileRules.SlugOf(assetPath)));
            // Unity makes a file louder when it mixes it down to one channel. The loudness was measured before, so that is switched off.
            audio.forceToMono = plan.Mono && channels != 1;
            SerializedObject inner = new SerializedObject(audio);
            SerializedProperty louder = inner.FindProperty("m_Normalize");
            if (louder != null && louder.propertyType == SerializedPropertyType.Boolean && louder.boolValue)
            {
                louder.boolValue = false;
                inner.ApplyModifiedPropertiesWithoutUndo();
            }
            audio.loadInBackground = plan.Later;
            AudioImporterSampleSettings s = audio.defaultSampleSettings;
            s.loadType = plan.Streamed ? AudioClipLoadType.Streaming : plan.Quick ? AudioClipLoadType.DecompressOnLoad : AudioClipLoadType.CompressedInMemory;
            s.compressionFormat = plan.Quick ? AudioCompressionFormat.ADPCM : AudioCompressionFormat.Vorbis;
            s.quality = plan.Quality;
            s.sampleRateSetting = AudioSampleRateSetting.PreserveSampleRate;
            s.preloadAudioData = !plan.Later;
            audio.defaultSampleSettings = s;
        }

        /// <summary>The names of all effects that are played in a loop.</summary>
        private static HashSet<string> Loops()
        {
            if (_loops != null) return _loops;
            HashSet<string> loops = new HashSet<string>(StringComparer.Ordinal);
            foreach (MadeSound made in SoundCatalogue.All()) if (made.Loop) loops.Add(made.Slug);
            _loops = loops;
            return loops;
        }
    }
}
#endif
