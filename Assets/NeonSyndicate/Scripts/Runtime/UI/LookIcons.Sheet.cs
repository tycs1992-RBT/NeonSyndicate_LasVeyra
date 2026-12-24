using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>The debug sheet of the icons: one screen with every icon and its name, to judge them in the running game.</summary>
    public static partial class LookIcons
    {
        private static GameObject _sheet;
        private static bool _sheetOn;

        /// <summary>True while the sheet is on screen.</summary>
        public static bool SheetShown { get { return _sheetOn; } }

        /// <summary>Shows or hides one screen with all icons and their names. Esc hides it too.</summary>
        public static void DebugSheet()
        {
            _sheetOn = !_sheetOn;
            if (_sheetOn && _sheet == null)
            {
                _sheet = new GameObject("LookIcons sheet") { hideFlags = HideFlags.HideAndDontSave };
                _sheet.AddComponent<LookIconsSheet>();
            }
            if (_sheet != null) _sheet.SetActive(_sheetOn);
        }

        private static void SheetReset()
        {
            _sheetOn = false;
            if (_sheet != null)
            {
                if (Application.isPlaying) Object.Destroy(_sheet); else Object.DestroyImmediate(_sheet);
            }
            _sheet = null;
        }

        /// <summary>Draws the sheet: every kind in its row block, each icon with a rarity ring that changes along the row.</summary>
        internal static void DrawSheet()
        {
            UIKit.BeginScaledMenu();
            float w = UIKit.Width, h = UIKit.Height;
            CrystalUi.Panel(new Rect(8f, 8f, w - 16f, h - 16f), CrystalUi.Pale, 1f, 0.97f);
            int total = 0;
            for (int k = 0; k < IconGlyphs.Kinds; k++) total += IconGlyphs.Count((IconKind)k);
            // The biggest cell that lets all of them fit.
            int cols = 20;
            float cell = (w - 40f) / cols, tall = cell * 0.78f + 20f;
            int rows = (total + cols - 1) / cols;
            if (rows * tall > h - 70f) { tall = (h - 70f) / rows; }
            float size = Mathf.Min(cell - 12f, tall - 20f);
            UIKit.Text(new Rect(24f, 14f, w - 48f, 26f), "ICONS  " + total + "   kept " + KeptCount + "   waiting " + WaitingCount + "   (Esc closes; small copies at 28 on the right of each)",
                17, CrystalUi.Soft, TextAnchor.UpperLeft, FontStyle.Bold);
            int at = 0;
            for (int k = 0; k < IconGlyphs.Kinds; k++)
            {
                IconKind kind = (IconKind)k;
                for (int id = 0; id < IconGlyphs.Count(kind); id++, at++)
                {
                    float x = 20f + (at % cols) * cell, y = 46f + (at / cols) * tall;
                    WarFamily f = (WarFamily)IconGlyphs.FamilyOf(kind, id);
                    int rarity = kind == IconKind.Trait || kind == IconKind.Named ? id % 6 : -1;
                    Draw(new Rect(x + 2f, y, size, size), kind, id, f, rarity);
                    Draw(new Rect(x + size + 4f, y + size - 28f, 28f, 28f), kind, id, f);
                    UIKit.Text(new Rect(x - 4f, y + size, cell + 8f, 18f), IconGlyphs.Name(kind, id), 11, CrystalUi.Soft, TextAnchor.UpperCenter, FontStyle.Normal, false);
                }
            }
        }
    }

    /// <summary>Holds the debug sheet of the icons on screen, above the game's own pages.</summary>
    public sealed class LookIconsSheet : MonoBehaviour
    {
        private void Update()
        {
            LookIcons.Warm();
        }

        private void OnGUI()
        {
            GUI.depth = -200;
            Event e = Event.current;
            if (e != null && e.type == EventType.KeyDown && e.keyCode == KeyCode.Escape)
            {
                LookIcons.DebugSheet();
                e.Use();
                return;
            }
            LookIcons.DrawSheet();
        }
    }
}
