using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace Stats.Core
{
    public sealed class MapTally
    {
        public string Title, Artist, File;
        /// <summary>The title as its level styles it (Chart.Styled); null when it does not, and of what was counted before this was kept.</summary>
        public string Style;
        public bool ShouldSerializeStyle() => Style != null;
        public double Seconds;
        public long Attempts, ClearAttempts, Deaths, Clears, PurePerfects;
        public float Best;
        /// <summary>Each clear by itself, but for those from before they were kept and those of practice.</summary>
        public List<Clear> Log = new List<Clear>();
        public bool ShouldSerializeLog() => Log.Count > 0;
        [JsonIgnore] public bool Tried => ClearAttempts > 0 || Clears > 0;
        [JsonExtensionData] public IDictionary<string, JToken> Newer;
    }

    /// <summary>One clear as it was played.</summary>
    public sealed class Clear
    {
        /// <summary>When it began.</summary>
        public DateTime At;
        public float Speed;
        public Dictionary<string, long> Hits = new Dictionary<string, long>();
        [JsonExtensionData] public IDictionary<string, JToken> Newer;

        [JsonIgnore] public double? XAcc => Tally.Accuracy(Hits);
        [JsonIgnore] public bool Pure => Run.OnlyPerfect(Hits);
        [JsonIgnore] public bool NoMiss => !Hits.ContainsKey("TooEarly") && !Hits.Keys.Any(Run.Ends);
    }

    /// <summary>Every number of one bucket.</summary>
    public sealed class Tally
    {
        public double Seconds;
        public long Attempts, ClearAttempts, Deaths, Clears, PurePerfects;
        /// <summary>Runs played without a miss to the end of what was being practised or to a death (Run.NoMiss), and those with every judgement perfect.</summary>
        public long NoMissSections, PureSections;
        /// <summary>Clears without a miss, pure perfects with them.</summary>
        public long NoMissClears;
        public int PeakKeys, Streak;
        /// <summary>The highest progress at a death, 0 to 1, and the fastest cleared speed.</summary>
        public float Closest, TopSpeed;
        public Dictionary<string, long> Keys = new Dictionary<string, long>(), Hits = new Dictionary<string, long>();
        /// <summary>Of the runs that were cleared alone, which are in the others too.</summary>
        public Dictionary<string, long> ClearHits = new Dictionary<string, long>();
        public long ClearPresses;
        /// <summary>The keys of the runs whose judgements are in Hits, which Keys has of every run.</summary>
        public long HitPresses;
        public Dictionary<string, MapTally> Maps = new Dictionary<string, MapTally>();
        /// <summary>Of practice, the same again by the pitch in percent. What was counted before this was kept is in none of them.</summary>
        public SortedDictionary<int, Tally> ByPitch = new SortedDictionary<int, Tally>();
        public bool ShouldSerializeByPitch() => ByPitch.Count > 0;
        /// <summary>The runs by the difficulty they were played on. Not of what was counted before this was kept.</summary>
        public Dictionary<string, long> Difficulties = new Dictionary<string, long>();
        public bool ShouldSerializeDifficulties() => Difficulties.Count > 0;
        [JsonExtensionData] public IDictionary<string, JToken> Newer;

        /// <summary>The maps with an attempt to clear, and those of them that were cleared. What was counted before attempts were has clears without one.</summary>
        [JsonIgnore] public int MapsTried => Maps.Values.Count(m => m.Tried);
        [JsonIgnore] public int MapsCleared => Maps.Values.Count(m => m.Clears > 0);

        /// <summary>The one most runs were played on, the stricter of two alike; null when none is known.</summary>
        [JsonIgnore] public string Difficulty => Difficulties.OrderByDescending(d => d.Value).ThenBy(d => Array.IndexOf(Strictness, d.Key)).Select(d => d.Key).FirstOrDefault();
        private static readonly string[] Strictness = { "Strict", "Normal", "Lenient" };

        // The game's own weights (HitMarginHelper.PlayerHitMarginWeights). Presses too many are not in its accuracy;
        // what ends a run (Run.Ends) is, but not in ours.
        private static readonly Dictionary<string, double> Weights = new Dictionary<string, double>
        {
            { "XPerfect", 1 }, { "PerfectMinus", 1 }, { "PerfectPlus", 1 }, { "Perfect", 1 }, { "EarlyPerfect", 0.75 }, { "LatePerfect", 0.75 },
            { "VeryEarly", 0.4 }, { "VeryLate", 0.4 }, { "TooEarly", 0.2 },
        };

        /// <summary>What one judgement is worth, 0 to 1; null when it is not in the accuracy.</summary>
        internal static double? Weight(string margin) => Weights.TryGetValue(margin, out double weight) ? weight : (double?)null;

        /// <summary>The accuracy of these judgements together, 0 to 1.</summary>
        internal static double? Accuracy(Dictionary<string, long> hits)
        {
            double sum = 0, all = 0;
            foreach (var hit in hits)
                if (Weight(hit.Key) is double weight) { sum += weight * hit.Value; all += hit.Value; }
            return all > 0 ? sum / all : (double?)null;
        }
        [JsonIgnore] public float? XAcc => (float?)Accuracy(Hits);
        [JsonIgnore] public long Presses => Keys.Values.Sum();
        [JsonIgnore] public double KeysPerSecond => Seconds > 0 ? Presses / Seconds : 0;
        [JsonIgnore] public MapTally Favourite => Maps.Values.OrderByDescending(m => m.Seconds).FirstOrDefault();
        [JsonIgnore] public MapTally MostCleared => Maps.Values.Where(m => m.Clears > 0).OrderByDescending(m => m.Clears).FirstOrDefault();
        [JsonIgnore] public MapTally Deadliest => Maps.Values.Where(m => m.Deaths > 0).OrderByDescending(m => m.Deaths).FirstOrDefault();

        /// <summary>A map by its key, or by its file when its tiles were others then; null when it is not here.</summary>
        internal MapTally Level(string key, string file) => Maps.TryGetValue(key, out MapTally map) ? map
            : string.IsNullOrEmpty(file) ? null : Maps.Values.FirstOrDefault(m => m.File == file);

        private Tally At(int percent)
        {
            if (!ByPitch.TryGetValue(percent, out Tally tally)) ByPitch[percent] = tally = new Tally();
            return tally;
        }

        /// <summary>Of the pitches from one to another, both with them.</summary>
        internal Tally Between(int lowest, int highest)
        {
            var sum = new Tally();
            foreach (var pair in ByPitch) if (pair.Key >= lowest && pair.Key <= highest) sum.Add(pair.Value);
            return sum;
        }

        internal void Add(Run run, bool byPitch = false)
        {
            if (byPitch) At(Pitches.Percent(run.Speed)).Add(run);
            // At 100% how it was played says something only of a run that was meant.
            bool meant = run.Attempt || run.Pitch != Pitch.Main;
            Seconds += run.Seconds;
            Attempts++;
            ClearAttempts += run.Attempt ? 1 : 0;
            Clears += run.Cleared ? 1 : 0;
            PurePerfects += run.Pure ? 1 : 0;
            NoMissClears += run.Cleared && run.NoMiss ? 1 : 0;
            NoMissSections += run.NoMiss ? 1 : 0;
            PureSections += run.PureSection ? 1 : 0;
            PeakKeys = Math.Max(PeakKeys, run.PeakKeys);
            Sum(Keys, run.Keys);
            if (run.Difficulty != null) Sum(Difficulties, new Dictionary<string, long> { { run.Difficulty, 1 } });
            if (meant)
            {
                Deaths += run.Deaths;
                Streak = Math.Max(Streak, run.Streak);
                Closest = Math.Max(Closest, run.Closest);
                Sum(Hits, run.Hits);
                HitPresses += run.Keys.Values.Sum();
            }
            if (run.Cleared)
            {
                TopSpeed = Math.Max(TopSpeed, run.Speed);
                Sum(ClearHits, run.Hits);
                ClearPresses += run.Keys.Values.Sum();
            }
            // A run being played has no key yet: its file finds the map it was before.
            string key = !string.IsNullOrEmpty(run.Map) ? run.Map : !string.IsNullOrEmpty(run.File) ? run.File : Run.Unsaved;
            MapTally map = Of(key, run.File, run.Title, run.Artist, run.Style);
            map.Seconds += run.Seconds;
            map.Attempts++;
            map.ClearAttempts += run.Attempt ? 1 : 0;
            map.Deaths += meant ? run.Deaths : 0;
            map.Clears += run.Cleared ? 1 : 0;
            map.PurePerfects += run.Pure ? 1 : 0;
            map.Best = Math.Max(map.Best, run.Best);
            if (run.Cleared && run.Pitch != Pitch.Practice) map.Log.Add(new Clear { At = run.Start, Speed = run.Speed, Hits = new Dictionary<string, long>(run.Hits) });
        }

        // The key of the last map played from each file.
        private Dictionary<string, string> _files;

        private MapTally Of(string key, string file, string title, string artist, string style)
        {
            if (_files == null)
            {
                _files = new Dictionary<string, string>();
                foreach (var pair in Maps) if (!string.IsNullOrEmpty(pair.Value.File)) _files[pair.Value.File] = pair.Key;
            }
            if (!Maps.TryGetValue(key, out MapTally map))
            {
                // New tiles in a file played before: the same chart, edited since.
                if (!string.IsNullOrEmpty(file) && _files.TryGetValue(file, out string edited) && Maps.TryGetValue(edited, out map))
                {
                    // Or the chart is played from another file since, and this is a new one.
                    if (map.File == file) Maps.Remove(edited); else map = null;
                }
                Maps[key] = map ?? (map = new MapTally());
            }
            if (!string.IsNullOrEmpty(file)) _files[file] = key;
            map.File = file;
            map.Title = title;
            map.Artist = artist;
            map.Style = style;
            return map;
        }

        /// <summary>Adds what was counted after this.</summary>
        internal void Add(Tally later)
        {
            Seconds += later.Seconds;
            Attempts += later.Attempts;
            ClearAttempts += later.ClearAttempts;
            Deaths += later.Deaths;
            Clears += later.Clears;
            PurePerfects += later.PurePerfects;
            NoMissClears += later.NoMissClears;
            NoMissSections += later.NoMissSections;
            PureSections += later.PureSections;
            PeakKeys = Math.Max(PeakKeys, later.PeakKeys);
            Streak = Math.Max(Streak, later.Streak);
            Closest = Math.Max(Closest, later.Closest);
            TopSpeed = Math.Max(TopSpeed, later.TopSpeed);
            Sum(Keys, later.Keys);
            Sum(Difficulties, later.Difficulties);
            Sum(Hits, later.Hits);
            Sum(ClearHits, later.ClearHits);
            ClearPresses += later.ClearPresses;
            HitPresses += later.HitPresses;
            foreach (var pair in later.ByPitch) At(pair.Key).Add(pair.Value);
            foreach (var pair in later.Maps)
            {
                MapTally more = pair.Value, map = Of(pair.Key, more.File, more.Title, more.Artist, more.Style);
                map.Seconds += more.Seconds;
                map.Attempts += more.Attempts;
                map.ClearAttempts += more.ClearAttempts;
                map.Deaths += more.Deaths;
                map.Clears += more.Clears;
                map.PurePerfects += more.PurePerfects;
                map.Best = Math.Max(map.Best, more.Best);
                map.Log.AddRange(more.Log);
            }
        }

        internal static void Sum(Dictionary<string, long> to, Dictionary<string, long> from)
        {
            foreach (var pair in from)
            {
                to.TryGetValue(pair.Key, out long n);
                to[pair.Key] = n + pair.Value;
            }
        }
    }

    /// <summary>The lifetime record. Not thread-safe: whoever shares it locks it.</summary>
    public sealed class Book
    {
        public const string FileName = "stats.json";
        internal const string DayFormat = "yyyy-MM-dd";

        public Tally Main = new Tally(), Practice = new Tally(), Speed = new Tally();
        /// <summary>Seconds played by the hour a run began in, and the days anything was played.</summary>
        public double[] Hours = new double[24];
        public SortedSet<string> Days = new SortedSet<string>(StringComparer.Ordinal);
        /// <summary>Most seconds in levels between one start of the game and its end, practice and speed trials too.</summary>
        public double LongestSession;
        public Edits Editor = new Edits();
        /// <summary>The day the first thing was counted.</summary>
        public string Since;
        [JsonExtensionData] public IDictionary<string, JToken> Newer;

        private double _session;
        private bool _locked;

        public Tally this[Pitch pitch] => pitch == Pitch.Main ? Main : pitch == Pitch.Practice ? Practice : Speed;

        /// <summary>Time played, like the keys, is of every run.</summary>
        [JsonIgnore] public double Seconds => Main.Seconds + Practice.Seconds + Speed.Seconds;

        /// <summary>The keys of every run, whatever its speed or start, and the time they took. Nothing else is in it.</summary>
        [JsonIgnore] public Tally Keys
        {
            get
            {
                var all = new Tally { Seconds = Seconds };
                foreach (Tally tally in new[] { Main, Practice, Speed }) Tally.Sum(all.Keys, tally.Keys);
                return all;
            }
        }

        public void Add(Edits edits, DateTime when)
        {
            Editor.Add(edits);
            Began(when);
        }

        private void Began(DateTime when) => Since = Since ?? when.ToString(DayFormat, CultureInfo.InvariantCulture);

        public void Add(Run run)
        {
            if (!run.Counts) return;
            Began(run.Start);
            this[run.Pitch].Add(run, run.Pitch == Pitch.Practice);
            _session += run.Seconds;
            LongestSession = Math.Max(LongestSession, _session);
            Hours[run.Start.Hour] += run.Seconds;
            Days.Add(run.Start.ToString(DayFormat, CultureInfo.InvariantCulture));
        }

        /// <summary>Adds what was counted after this.</summary>
        internal void Add(Book later)
        {
            Main.Add(later.Main);
            Practice.Add(later.Practice);
            Speed.Add(later.Speed);
            for (int i = 0; i < Hours.Length; i++) Hours[i] += later.Hours[i];
            Days.UnionWith(later.Days);
            LongestSession = Math.Max(LongestSession, later.LongestSession);
            Editor.Add(later.Editor);
            Since = Since ?? later.Since;
            _session = later._session;
        }

        /// <summary>A copy with what has not ended yet: the run being played, if there is one, and the last edits.</summary>
        public Book With(Run run, Edits edits, DateTime now)
        {
            var book = new Book();
            book.Add(this);
            if (run != null) book.Add(run);
            if (edits.Any) book.Add(edits, now);
            return book;
        }

        /// <summary>The most days in a row on which anything was played.</summary>
        [JsonIgnore] public int DayStreak => Streaks().Select(s => s.Days).FirstOrDefault();

        /// <summary>The days in a row on which anything was played, the most first.</summary>
        internal List<(DateTime From, int Days)> Streaks()
        {
            var all = new List<(DateTime From, int Days)>();
            foreach (string text in Days)
            {
                if (!DateTime.TryParseExact(text, DayFormat, CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTime day)) continue;
                int last = all.Count - 1;
                if (last >= 0 && day == all[last].From.AddDays(all[last].Days)) all[last] = (all[last].From, all[last].Days + 1); else all.Add((day, 1));
            }
            return all.OrderByDescending(s => s.Days).ToList();
        }

        [JsonIgnore] public int? BusiestHour
        {
            get
            {
                double most = Hours.Max();
                return most > 0 ? Array.IndexOf(Hours, most) : (int?)null;
            }
        }

        public string ToJson() => JsonConvert.SerializeObject(this, Formatting.Indented);

        /// <summary>The record in this folder. One that can't be read is set aside and the one before it used.</summary>
        public static Book Load(string folder)
        {
            Book book = Disk.Load(Path.Combine(folder, FileName), Read, out bool locked) ?? new Book();
            // What is there could be neither read nor moved, so this session must not replace it.
            book._locked = locked;
            return book;
        }

        private static Book Read(string json)
        {
            var book = JsonConvert.DeserializeObject<Book>(json);
            return book != null && book.Mend() ? book : null;
        }

        /// <summary>Fills in what older versions did not write; false when this is no record at all.</summary>
        internal bool Mend()
        {
            if (Main == null || Practice == null || Speed == null) return false;
            if (Hours == null || Hours.Length != 24) Hours = new double[24];
            Days = new SortedSet<string>(Days ?? new SortedSet<string>(), StringComparer.Ordinal);
            Editor = Editor ?? new Edits();
            // Nearly every judgement is a key pressed, but for what ends a run.
            foreach (Tally tally in new[] { Main, Practice, Speed })
            {
                if (tally.HitPresses == 0) tally.HitPresses = tally.Hits.Where(h => !Run.Ends(h.Key)).Sum(h => h.Value);
                tally.NoMissClears = Math.Max(tally.NoMissClears, tally.PurePerfects);
            }
            Practice.ByPitch = Practice.ByPitch ?? new SortedDictionary<int, Tally>();
            Practice.ByPitch.Remove(0);   // where an unreleased version put the runs without one
            Since = Since ?? Days.Min;
            return true;
        }

        /// <summary>False when it was not saved.</summary>
        public bool Save(string folder) => !_locked && Disk.Write(Path.Combine(folder, FileName), ToJson());
    }
}
