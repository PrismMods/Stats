using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using Newtonsoft.Json;

namespace Stats.Core
{
    /// <summary>The same numbers as the lifetime record, by day. A file holds a month, so that writing one stays quick however long
    /// the record gets. Not thread-safe, like Book.</summary>
    public sealed class Diary
    {
        internal const string Folder = "days";
        private static readonly JsonSerializerSettings Short = new JsonSerializerSettings { DefaultValueHandling = DefaultValueHandling.Ignore };
        private readonly SortedDictionary<DateTime, Book> _days = new SortedDictionary<DateTime, Book>();
        private readonly HashSet<string> _locked = new HashSet<string>();

        /// <summary>The first day with anything on it.</summary>
        public DateTime? First => _days.Count == 0 ? (DateTime?)null : _days.Keys.First();

        /// <summary>The month to save, or null when the run counts for nothing.</summary>
        public string Add(Run run)
        {
            if (!run.Counts) return null;
            On(run.Start).Add(run);
            return Month(run.Start);
        }

        public string Add(Edits edits, DateTime when)
        {
            On(when).Add(edits, when);
            return Month(when);
        }

        private static string Month(DateTime day) => day.ToString("yyyy-MM", CultureInfo.InvariantCulture);
        private static DateTime? Day(string text) =>
            DateTime.TryParseExact(text, Book.DayFormat, CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTime day) ? day : (DateTime?)null;

        private Book On(DateTime when)
        {
            if (!_days.TryGetValue(when.Date, out Book book)) _days[when.Date] = book = new Book();
            return book;
        }

        /// <summary>As Book.With.</summary>
        public Diary With(Run run, Edits edits, DateTime now)
        {
            var diary = new Diary();
            foreach (var day in _days) diary._days[day.Key] = day.Value;
            // Only the days that change are copied.
            foreach (DateTime day in new[] { now.Date, (run?.Start ?? now).Date })
                if (_days.TryGetValue(day, out Book book)) diary._days[day] = book.With(null, new Edits(), now);
            if (run != null) diary.Add(run);
            if (edits.Any) diary.Add(edits, now);
            return diary;
        }

        /// <summary>One day's record, or null when nothing is on it.</summary>
        public Book At(DateTime day) => _days.TryGetValue(day.Date, out Book book) ? book : null;

        /// <summary>The days of a period as one record.</summary>
        public Book Sum(Period period) => Sum(period.From, period.To);

        /// <summary>to is the day after the last.</summary>
        public Book Sum(DateTime from, DateTime to)
        {
            var sum = new Book();
            foreach (var day in Days(from, to)) sum.Add(day.Value);
            return sum;
        }

        /// <summary>The days with anything on them; to is the day after the last.</summary>
        internal IEnumerable<KeyValuePair<DateTime, Book>> Days(DateTime from, DateTime to) => _days.Where(d => d.Key >= from && d.Key < to);

        public static Diary Load(string folder)
        {
            var diary = new Diary();
            string dir = Path.Combine(folder, Folder);
            if (!Directory.Exists(dir)) return diary;
            // A month can have only its copy left: when its file was set aside, and nothing was saved since.
            const string copy = ".bak";
            foreach (string path in Directory.GetFiles(dir, "*.json").Concat(Directory.GetFiles(dir, "*.json" + copy).Select(p => p.Substring(0, p.Length - copy.Length))).Distinct())
            {
                string month = Path.GetFileNameWithoutExtension(path);
                if (Day(month + "-01") == null) continue;
                var days = Disk.Load(path, Read, out bool locked);
                if (locked) diary._locked.Add(month);
                if (days == null) continue;
                foreach (var day in days)
                    if (Day(day.Key) is DateTime at) diary._days[at] = day.Value;
            }
            return diary;
        }

        private static Dictionary<string, Book> Read(string json)
        {
            var days = JsonConvert.DeserializeObject<Dictionary<string, Book>>(json);
            return days != null && days.Values.All(b => b != null && b.Mend()) ? days : null;
        }

        /// <summary>Writes a month's file; false when it was not saved.</summary>
        public bool Save(string folder, string month)
        {
            if (month == null) return true;
            if (_locked.Contains(month)) return false;
            var days = _days.Where(d => Month(d.Key) == month).ToDictionary(d => d.Key.ToString(Book.DayFormat, CultureInfo.InvariantCulture), d => d.Value);
            return Disk.Write(Path.Combine(folder, Folder, month + ".json"), JsonConvert.SerializeObject(days, Short));
        }
    }
}
