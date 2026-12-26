namespace NeonSyndicate
{
    /// <summary>When the field of plants and stones is sorted again, and when the picture cannot wait for a worker. Plain numbers, tested offline.</summary>
    public static class LookFieldRules
    {
        /// <summary>Degrees the sorting sees more than the picture (up and down together, so ten at every edge).</summary>
        public const float Slack = 20f;

        /// <summary>Frames a sorting may wait for a free worker.</summary>
        public const int Patience = 2;

        /// <summary>The camera moved 0.6 m, turned 3.8 degrees or zoomed half a degree since the last sorting (moved is a square, along the cosine of the turn).</summary>
        public static bool Again(float moved, float along, float zoom) { return moved > 0.36f || along < 0.9978f || zoom > 0.5f; }

        /// <summary>A cut: more than three metres, about eight degrees or six degrees of zoom at once. The slack would not hide a frame of waiting.</summary>
        public static bool Cut(float moved, float along, float zoom) { return moved > 9f || along < 0.9903f || zoom > 6f; }
    }
}
