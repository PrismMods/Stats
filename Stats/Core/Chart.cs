using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;

namespace Stats.Core
{
    public static class Chart
    {
        /// <summary>A custom level's identity, from what it is and not where its file lies (as Topaz's LevelKey does); null when there
        /// is nothing to tell it by. path is the tile letters of older charts.</summary>
        public static string Key(string author, string artist, string song, IList<float> angles, string path)
        {
            var tiles = new StringBuilder();
            if (angles != null && angles.Count > 0)
                foreach (float angle in angles) tiles.Append(angle.ToString("R", CultureInfo.InvariantCulture)).Append(',');
            else tiles.Append(path);
            var all = new StringBuilder(tiles.Length + 64);
            bool any = false;
            foreach (string field in new[] { author, artist, song, tiles.ToString() })
            {
                any |= !string.IsNullOrEmpty(field);
                // Lengths first, so that no two sets of fields read the same.
                all.Append(field?.Length ?? 0).Append(':').Append(field);
            }
            if (!any) return null;
            using (SHA256 sha = SHA256.Create())
            {
                var hex = new StringBuilder("C::");
                foreach (byte b in sha.ComputeHash(Encoding.UTF8.GetBytes(all.ToString()))) hex.Append(b.ToString("x2"));
                return hex.ToString();
            }
        }

        /// <summary>What to call a level that has no song name: its folder.</summary>
        public static string FileTitle(string path)
        {
            // A level never saved. The game's Mono throws for an empty path, where newer .NET returns null.
            if (string.IsNullOrEmpty(path)) return "";
            string folder = Path.GetFileName(Path.GetDirectoryName(path) ?? "");
            return folder.Length > 0 ? folder : Path.GetFileNameWithoutExtension(path);
        }

        /// <summary>One line without rich text tags.</summary>
        public static string Plain(string text) => string.IsNullOrEmpty(text) ? ""
            : Regex.Replace(Regex.Replace(text, "</?[a-zA-Z][^<>]*>", ""), "\\s+", " ").Trim();

        private static readonly Regex Tag = new Regex("\\G<(/?)([a-zA-Z]+)(?:\\s*=\\s*[\"']?([^<>\"']*))?[^<>]*>");
        // The sizes in a title are of the game's own text, which is about as large as this.
        private const float Usual = 100f, Smallest = 35f;

        /// <summary>One line in the colours and sizes the level's author gave it, for a dark page where all is bold; null when that is
        /// no different from Plain. caption: what the game shows, which ends in the song: a tag may have begun before it.</summary>
        public static string Styled(string caption, string song)
        {
            if (string.IsNullOrEmpty(song)) return null;
            if (caption == null || !caption.EndsWith(song, StringComparison.Ordinal)) caption = song;
            int from = caption.Length - song.Length, slanted = 0;
            var colors = new Stack<string>();
            var sizes = new Stack<float>();
            var letters = new List<(char Letter, string Color, float Size, bool Slanted)>();
            for (int i = 0; i < caption.Length; i++)
            {
                Match tag = Tag.Match(caption, i);
                if (tag.Success)
                {
                    bool ends = tag.Groups[1].Length > 0;
                    string value = tag.Groups[3].Value.Trim();
                    switch (tag.Groups[2].Value.ToLowerInvariant())
                    {
                        case "color": if (!ends) colors.Push(Readable(value)); else if (colors.Count > 0) colors.Pop(); break;
                        case "size": if (!ends) sizes.Push(float.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out float size) && size > 0 ? size : Usual); else if (sizes.Count > 0) sizes.Pop(); break;
                        case "i": slanted = Math.Max(0, slanted + (ends ? -1 : 1)); break;
                    }
                    i += tag.Length - 1;
                    continue;
                }
                bool space = char.IsWhiteSpace(caption[i]);
                if (i < from || space && (letters.Count == 0 || letters[letters.Count - 1].Letter == ' ')) continue;
                letters.Add((space ? ' ' : caption[i], colors.Count > 0 ? colors.Peek() : null, sizes.Count > 0 ? sizes.Peek() : Usual, slanted > 0));
            }
            if (letters.Count > 0 && letters[letters.Count - 1].Letter == ' ') letters.RemoveAt(letters.Count - 1);
            if (letters.Count == 0) return null;
            float largest = letters.Max(l => l.Size);
            var text = new StringBuilder();
            bool any = false;
            for (int i = 0, end; i < letters.Count; i = end)
            {
                var (_, color, size, slant) = letters[i];
                for (end = i + 1; end < letters.Count && letters[end].Color == color && letters[end].Size == size && letters[end].Slanted == slant; end++) { }
                string part = new string(letters.Skip(i).Take(end - i).Select(l => l.Letter).ToArray());
                int percent = (int)Math.Round(Math.Max(Smallest, size / largest * 100f));
                if (slant) part = "<i>" + part + "</i>";
                if (percent != 100) part = "<size=" + percent + "%>" + part + "</size>";
                if (color != null) part = "<color=" + color + ">" + part + "</color>";
                any |= slant || percent != 100 || color != null;
                text.Append(part);
            }
            return any ? text.ToString() : null;
        }

        private const string Named = "aqua 00ffff black 000000 blue 0000ff brown a52a2a cyan 00ffff darkblue 0000a0 fuchsia ff00ff green 008000 grey 808080 lightblue add8e6 lime 00ff00 " +
            "magenta ff00ff maroon 800000 navy 000080 olive 808000 orange ffa500 purple 800080 red ff0000 silver c0c0c0 teal 008080 white ffffff yellow ffff00";

        /// <summary>A colour of a tag as it can be read on a dark page; null for none, and for one that hides the text: such a level shows its name in its own way.</summary>
        private static string Readable(string value)
        {
            string hex = value.StartsWith("#", StringComparison.Ordinal) ? value.Substring(1)
                : Regex.Match(Named, "\\b" + (value.Length > 0 ? Regex.Escape(value) : "none") + " ([0-9a-f]{6})\\b", RegexOptions.IgnoreCase).Groups[1].Value;
            if (hex.Length == 3 || hex.Length == 4) hex = string.Concat(hex.Select(c => new string(c, 2)));
            if (hex.Length == 6) hex += "ff";
            if (hex.Length != 8 || !uint.TryParse(hex, NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture, out uint all) || (all & 255) == 0) return null;
            double[] parts = { all >> 24, all >> 16 & 255, all >> 8 & 255 };
            double shown = (all & 255) / 255.0;
            for (int i = 0; i < 3; i++) parts[i] = parts[i] * shown + 0x11 * (1 - shown);
            double Light(double part) => Math.Pow(part / 255, 2.2);
            while (0.2126 * Light(parts[0]) + 0.7152 * Light(parts[1]) + 0.0722 * Light(parts[2]) < 0.15)
                for (int i = 0; i < 3; i++) parts[i] += (255 - parts[i]) * 0.04;
            return "#" + string.Concat(parts.Select(p => ((int)Math.Round(p)).ToString("X2")));
        }
    }
}
