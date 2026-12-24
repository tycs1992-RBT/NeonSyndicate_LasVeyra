using UnityEngine;

namespace NeonSyndicate
{
    public static partial class LoadingStages
    {
        private static StageViewer _viewer;

        /// <summary>
        /// Shows a loading picture over the whole screen for a look (0 hall, 1 needle, 2 forge, 3 Glint, 4 breach). The
        /// same index again, or a number below 0, takes it away. True while a picture shows.
        /// </summary>
        public static bool DebugShow(int index)
        {
            bool same = _viewer != null && _viewer.Index == index;
            ResetViewer();
            if (same || index < 0) return false;
            index = Mathf.Clamp(index, 0, Count - 1);
            RenderTexture calm, bright;
            if (!Paint(index, out calm, out bright))
            {
                Log.Warn("Loading stage " + index + " could not be built (a kit part is missing).");
                return false;
            }
            GameObject go = new GameObject("Loading stage viewer");
            Object.DontDestroyOnLoad(go);
            _viewer = go.AddComponent<StageViewer>();
            _viewer.Index = index;
            _viewer.Calm = calm;
            _viewer.Bright = bright;
            return true;
        }

        /// <summary>Takes the debug picture away.</summary>
        private static void ResetViewer()
        {
            if (_viewer != null) Object.Destroy(_viewer.gameObject);
            _viewer = null;
        }

        /// <summary>Holds and draws the picture DebugShow asked for; gives its two stills back when it goes.</summary>
        private sealed class StageViewer : MonoBehaviour
        {
            public int Index;
            public RenderTexture Calm, Bright;
            private float _clock;

            private void Update()
            {
                _clock += Mathf.Min(Time.unscaledDeltaTime, 0.12f);
            }

            private void OnDestroy()
            {
                Drop(ref Calm);
                Drop(ref Bright);
            }

            private void OnGUI()
            {
                GUI.depth = -119;
                if (Event.current.type != EventType.Repaint) return;
                UIKit.BeginScaled();
                float w = UIKit.Width, h = UIKit.Height;
                UIKit.Rect(new Rect(0f, 0f, w, h), new Color(0.020f, 0.015f, 0.035f, 1f));
                Draw(Index, Calm, Bright, _clock, w, h, 1f);
                UIKit.Text(new Rect(24f, h - 44f, w, 30f), "Loading stage " + Index + ": " + LastMs.ToString("0") + " ms, " + LastTriangles + " triangles, " + LastLights + " lights", 18, new Color(1f, 1f, 1f, 0.7f), TextAnchor.UpperLeft);
            }
        }
    }
}
