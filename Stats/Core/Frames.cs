using System.Collections.Generic;

namespace Stats.Core
{
    /// <summary>Which levels still need a frame since the game was started: one from half-way in, and until a run gets there one from where a run ended.</summary>
    public sealed class Frames
    {
        private readonly Dictionary<string, bool> _half = new Dictionary<string, bool>();

        /// <summary>Whether to take one now; it is taken for granted that it then is.</summary>
        public bool Wants(string level, bool half)
        {
            // Every level that was never saved would have the same one.
            if (string.IsNullOrEmpty(level) || level == Run.Unsaved || _half.TryGetValue(level, out bool has) && (has || !half)) return false;
            _half[level] = half;
            return true;
        }
    }
}
