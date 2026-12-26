using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Newtonsoft.Json.Linq;

namespace Stats.Core
{
    /// <summary>How long each of the player's game instances was played, as Celestine Client records it (its core/lib/src/playtime.dart).</summary>
    public static class Instances
    {
        // Seconds a byte of a session file stands for.
        private const int Tick = 5;

        /// <summary>None when the record can't be made sense of, or changes while it is read.</summary>
        public static List<(string Name, double Seconds)> Read(string game)
        {
            try { return All(game); }
            catch (Exception) { return new List<(string, double)>(); }
        }

        private static List<(string, double)> All(string game)
        {
            var seconds = new Dictionary<string, double>();
            string dir = Path.Combine(game, ".celestine-playtime");
            if (!Directory.Exists(dir)) return new List<(string, double)>();

            JObject totals = Json(Path.Combine(dir, "totals.json"));
            var folded = new HashSet<string>((totals?["folded"] as JArray)?.Select(n => (string)n) ?? Enumerable.Empty<string>());
            if (totals?["instances"] is JObject known)
                foreach (JProperty p in known.Properties())
                    seconds[p.Name] = (double?)(p.Value as JObject)?["seconds"] ?? 0;
            foreach (FileInfo file in new DirectoryInfo(dir).GetFiles())
            {
                // <instance>.<how>.<start>.<process id>
                string[] part = file.Name.Split('.');
                if (part.Length != 4 || (part[1] != "steam" && part[1] != "direct") || !long.TryParse(part[2], out _) || folded.Contains(file.Name)) continue;
                seconds.TryGetValue(part[0], out double before);
                seconds[part[0]] = before + file.Length * Tick;
            }
            JObject active = Json(Path.Combine(game, ".celestine-version", "state.json"));
            return seconds.Where(p => p.Value > 0).OrderByDescending(p => p.Value).Select(p => (Name(game, p.Key, active), p.Value)).ToList();
        }

        private static string Name(string game, string id, JObject active)
        {
            if (id == "steam") return "Steam";
            try
            {
                string label = File.ReadAllText(Path.Combine(game, ".celestine-instances", id, "label")).Trim();
                if (label.Length > 0) return label;
            }
            catch (Exception) { }   // the active instance has none
            return (string)active?["build"] == id && (string)active["label"] is string now ? now : "Build " + id;
        }

        private static JObject Json(string path)
        {
            try { return File.Exists(path) ? JToken.Parse(File.ReadAllText(path)) as JObject : null; }
            catch (Exception) { return null; }
        }
    }
}
