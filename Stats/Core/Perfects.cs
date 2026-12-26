using System;
using System.Collections.Generic;

namespace Stats.Core
{
    /// <summary>The game's setting "XPerfect Judgment Text": which of its three perfects a player is told apart. The record always has all of them.</summary>
    internal static class Perfects
    {
        /// <summary>setting: the name of its value; null in a game without it. What is not told apart is one "Perfect", as on the game's result screen.</summary>
        internal static Dictionary<string, long> As(Dictionary<string, long> hits, string setting)
        {
            var shown = new Dictionary<string, long>();
            foreach (var hit in hits)
            {
                string name = hit.Key == "XPerfect" && !Exact(setting) || (hit.Key == "PerfectMinus" || hit.Key == "PerfectPlus") && !Signed(setting) ? "Perfect" : hit.Key;
                shown.TryGetValue(name, out long n);
                shown[name] = n + hit.Value;
            }
            return shown;
        }

        internal static bool Exact(string setting) => Has(setting, "XPerfect");
        internal static bool Signed(string setting) => Has(setting, "Signed");
        private static bool Has(string setting, string word) => setting != null && setting.IndexOf(word, StringComparison.Ordinal) >= 0;
    }
}
