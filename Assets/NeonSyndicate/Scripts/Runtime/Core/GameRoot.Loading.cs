namespace NeonSyndicate
{
    /// <summary>What the loading picture (LoadingLook) may read about the start of the game.</summary>
    public sealed partial class GameRoot
    {
        /// <summary>True until the title page opens.</summary>
        public bool Booting { get { return _booting; } }

        /// <summary>0 to 1.</summary>
        public float LoadProgress { get { return _progress; } }

        /// <summary>What is being built right now.</summary>
        public string LoadStatus { get { return _status; } }

        /// <summary>True when something went wrong: the plain page with the messages is shown then.</summary>
        public bool LoadTrouble { get { return _fatal || _errors.Count > 0; } }
    }
}
