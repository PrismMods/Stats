using System;
using System.Globalization;
using System.IO;
using System.Linq;
using Newtonsoft.Json;

namespace Stats.Core
{
    /// <summary>What the player chose on the last page. It has a file of its own, which a reset of the record leaves alone.</summary>
    public sealed class Settings
    {
        public const string FileName = "settings.json";
        private const double MostProgress = 95, LeastAccuracy = 50, MostAccuracy = 99.9;

        public static Settings Now = new Settings();

        /// <summary>In whole percent: a run counts once it is past this much of the map.</summary>
        public int Progress = 10;
        /// <summary>In percent, to two places: over this X-Accuracy a run is an attempt to clear.</summary>
        public double Accuracy = 95;
        /// <summary>"en", "ko", or nothing for the game's own.</summary>
        public string Language = "";
        /// <summary>The page of judgements shows those of clears alone.</summary>
        public bool ClearsOnly;

        /// <summary>What opens the window, as "Ctrl+Shift+S"; nothing for the mod's own.</summary>
        public string Shortcut = "";

        /// <summary>False when it is not taken: a key alone, or with Shift, would open the window in the middle of typing, except F1 and on.</summary>
        public bool ChooseShortcut(string chord)
        {
            string[] parts = (chord ?? "").Split('+');
            string key = parts[parts.Length - 1];
            if (!parts.Any(p => p == "Ctrl" || p == "Alt" || p == "Cmd") && !(key.Length > 1 && key[0] == 'F' && char.IsDigit(key[1]))) return false;
            Shortcut = chord;
            return true;
        }

        public void StepProgress(int way) => SetProgress(Progress + way);
        public void StepAccuracy(int way) => SetAccuracy(Accuracy + way * 0.1);
        /// <summary>As the player typed it; false when it is no number.</summary>
        public bool TypeProgress(string text) { bool read = Read(text, out double value); if (read) SetProgress(value); return read; }
        public bool TypeAccuracy(string text) { bool read = Read(text, out double value); if (read) SetAccuracy(value); return read; }

        private void SetProgress(double value) => Progress = (int)Math.Round(Within(value, 0, MostProgress));
        private void SetAccuracy(double value) => Accuracy = Math.Round(Within(value, LeastAccuracy, MostAccuracy), 2);
        private static double Within(double value, double least, double most) => value > least ? Math.Min(most, value) : least;
        private static bool Read(string text, out double value) =>
            double.TryParse((text ?? "").Replace("%", "").Replace(',', '.').Trim(), NumberStyles.AllowDecimalPoint | NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out value)
            && !double.IsNaN(value) && !double.IsInfinity(value);

        /// <summary>Whether the words are Korean; they are English for every other language. game: the game is in Korean.</summary>
        public bool Korean(bool game) => string.IsNullOrEmpty(Language) ? game : Language == "ko";

        public static Settings Load(string folder)
        {
            Settings settings = Disk.Load(Path.Combine(folder, FileName), JsonConvert.DeserializeObject<Settings>, out _) ?? new Settings();
            settings.StepProgress(0);
            settings.StepAccuracy(0);
            settings.Language = settings.Language ?? "";
            settings.Shortcut = settings.Shortcut ?? "";
            return settings;
        }

        /// <summary>False when it was not saved.</summary>
        public bool Save(string folder) => Disk.Write(Path.Combine(folder, FileName), JsonConvert.SerializeObject(this, Formatting.Indented));
    }
}
