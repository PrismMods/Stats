using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using PrismLib.UI.Toolkit;
using Stats.Core;
using static Stats.UI.Words;

namespace Stats.UI
{
    /// <summary>All there is to one number: how it came about, and what it is made of.</summary>
    internal sealed class Detail
    {
        /// <summary>Amount is how long its bar is; without one there is none.</summary>
        internal struct Row
        {
            public string Name, Said; public double Amount;
            /// <summary>Of a clear: its judgements, which then stand under the name instead of a bar, and what stands beside them.</summary>
            public Dictionary<string, long> Hits; public string Note; public bool Pure;
        }
        internal ReelLook Look;
        /// <summary>Under: small print below the value, or nothing.</summary>
        internal string Title, Value, Under = "";
        internal Graph Graph;
        internal readonly List<(string Name, List<Row> Rows)> Lists = new List<(string, List<Row>)>();
    }

    /// <summary>Makes a number's details of the record as it is then, so that they can be of other days a moment later.</summary>
    internal delegate Detail Open(Source from);

    /// <summary>A period's record, whole and by the steps of its graphs.</summary>
    internal sealed class Source
    {
        internal readonly Book Book;
        internal readonly List<KeyValuePair<DateTime, Book>> Days;
        internal readonly List<(Period.Part Step, List<Book> Days)> Steps;

        internal Source(Book life, Diary diary, Period period, DateTime today)
        {
            Book = period.Reach == Reach.All ? life : diary.Sum(period);
            Days = diary.Days(period.From, period.To).ToList();
            Steps = period.Steps(diary.First ?? today, today, Korean).Select(s => (s, Days.Where(d => d.Key >= s.From && d.Key < s.To).Select(d => d.Value).ToList())).ToList();
        }
    }

    /// <summary>The details of every number on the pages.</summary>
    internal static class Details
    {
        /// <summary>How one kind of number is written, and the scale of a graph of it.</summary>
        private sealed class Unit
        {
            internal Func<double, double, Axis> Axis;
            internal Func<double, string> Tick, Said;
            internal bool Line;
        }
        private static string Short(double value) => value.ToString("0.#", CultureInfo.InvariantCulture);
        private static readonly Unit
            Number = new Unit { Axis = (low, high) => Core.Axis.Count(high), Tick = v => Format.Count((long)v), Said = v => Format.Count((long)v) },
            // The same, said as a sentence says it.
            Died = new Unit { Axis = Number.Axis, Tick = Number.Tick, Said = v => Words.Deaths((long)v) },
            Tried = new Unit { Axis = Number.Axis, Tick = Number.Tick, Said = v => Words.Attempts((long)v) },
            Won = new Unit { Axis = Number.Axis, Tick = Number.Tick, Said = v => Words.Clears((long)v) },
            Hours = new Unit { Axis = (low, high) => Core.Axis.Time(high), Tick = v => Format.Tick(v, Korean), Said = v => Format.Time(v, Korean) },
            Exact = new Unit { Axis = Core.Axis.Share, Tick = v => Short(v * 100) + "%", Said = v => Pages.Accuracy(v), Line = true },
            Share = new Unit { Axis = Core.Axis.Share, Tick = v => Short(v * 100) + "%", Said = v => Format.Percent((float)v), Line = true },
            Rate = new Unit { Axis = (low, high) => Core.Axis.Count(high), Tick = Short, Said = v => v.ToString("0.0", CultureInfo.InvariantCulture), Line = true },
            Pitch = new Unit { Axis = (low, high) => Core.Axis.Count(high), Tick = v => Short(v) + "%", Said = v => Math.Round(v) + "%", Line = true };

        // Whose numbers.
        private delegate IEnumerable<Tally> Where(Book book);
        private static readonly Where Every = b => new[] { b.Main, b.Practice, b.Speed }, Main = b => new[] { b.Main }, Speed = b => new[] { b.Speed },
            Hundred = b => b.Practice.ByPitch.Where(p => p.Key == 100).Select(p => p.Value),
            // The pitches chosen on the page.
            Practice = b => PracticePage.Chosen == null ? new[] { b.Practice } : b.Practice.ByPitch.Where(Chosen).Select(p => p.Value);
        private static bool Chosen(KeyValuePair<int, Tally> at) => !(PracticePage.Chosen is var (lowest, highest)) || at.Key >= lowest && at.Key <= highest;

        // What is counted in them; nothing when there is nothing to say.
        private delegate double? Measure(IReadOnlyCollection<Tally> of);
        private static Measure Sum(Func<Tally, double> count) => of => of.Sum(count);
        // The page says 0 for none.
        private static readonly Measure Longest = all => all.Select(t => (double)t.Streak).DefaultIfEmpty(0).Max();
        private static Measure Most(Func<Tally, double> of) => all => all.Select(of).DefaultIfEmpty(0).Max() is double most && most > 0 ? most : (double?)null;
        private static double Different(IEnumerable<Tally> all, Func<MapTally, bool> which) => all.SelectMany(t => t.Maps).Where(m => which(m.Value)).Select(m => m.Key).Distinct().Count();
        private static Measure Part(Func<Tally, double> of, Func<Tally, double> whole) => all => all.Sum(whole) is double sum && sum > 0 ? all.Sum(of) / sum : (double?)null;

        // One of the lists.
        private delegate (string Name, IEnumerable<Detail.Row> Rows) By(Book book, List<Tally> of, Measure measure, Unit unit);
        private static Detail.Row Row(string name, double amount, string said) => new Detail.Row { Name = name, Amount = amount, Said = said };
        private static IEnumerable<Detail.Row> Each(IEnumerable<(string Name, Tally Tally)> of, Measure measure, Unit unit) =>
            from one in of let value = measure(new[] { one.Tally }) where value > 0 select Row(one.Name, value.Value, unit.Said(value.Value));
        private static By Maps(Func<MapTally, double> count, Unit other = null) => (book, of, measure, unit) => ("By level",
            from map in Together(of).Maps.Values let n = count(map) where n > 0 orderby n descending select Row(Pages.Name(map), n, (other ?? unit).Said(n)));
        // Each clear, the last one first, or the fastest. of: null for those of every map; else the names would all be the same, so the day is the name.
        private static By Log(Func<Clear, bool> which = null, Func<Tally, MapTally> only = null, bool fastest = false) => (book, of, measure, unit) => ("Clear log",
            from map in only == null ? Together(of).Maps.Values : new[] { only(Together(of)) }.AsEnumerable() from clear in map.Log where which == null || which(clear) orderby fastest ? clear.Speed : 0 descending, clear.At descending
            // Short months, so that every row has the same size of letters.
            let day = Korean ? Format.Date(clear.At, true) : clear.At.ToString("MMM d, yyyy", CultureInfo.InvariantCulture) let percent = Core.Pitches.Percent(clear.Speed) let speed = percent == 100 ? "" : percent + "%"
            select new Detail.Row
            {
                Name = only == null ? Pages.Name(map) : day, Note = string.Join(" · ", new[] { speed, only == null ? day : "" }.Where(s => s.Length > 0)),
                Said = clear.XAcc is double accuracy ? Pages.Accuracy(accuracy) : "–", Hits = clear.Hits, Pure = clear.Pure,
            });
        // The accuracy of all the clears together, under their number.
        private static Open WithAccuracy(Open open, Where where) => from =>
        {
            Detail detail = open(from);
            if (Tally.Accuracy(Added(where(from.Book), t => t.ClearHits)) is double accuracy) detail.Under = T("Average XAcc") + " " + Pages.Accuracy(accuracy);
            return detail;
        };
        private static By Named(string list, Func<Tally, Dictionary<string, long>> counts, Func<string, string> name) => (book, of, measure, unit) => (list,
            from one in Added(of, counts) orderby one.Value descending select Row(name(one.Key), one.Value, Format.Count(one.Value)));
        private static readonly By
            Keys = Named("By key", t => t.Keys, key => key),
            Difficulties = Named("By difficulty", t => t.Difficulties, T),
            Kinds = (book, of, measure, unit) => ("By kind", Each(new[] { (T("100% pitch"), book.Main), (T("Practice"), book.Practice), (T("Speed trials"), book.Speed) }, measure, unit)),
            Pitches = (book, of, measure, unit) => ("By pitch", Each(book.Practice.ByPitch.Where(Chosen).Reverse().Select(p => (p.Key + "%", p.Value)), measure, unit));
        private static By Judged(Func<Tally, Dictionary<string, long>> hits) => (book, of, measure, unit) =>
        {
            var kinds = Judgement.Shown(Added(of, hits));
            double all = kinds.Sum(k => k.Count);
            return ("By judgement", kinds.Select(k => Row(k.Name, k.Count, Format.Count(k.Count) + " · " + Format.Percent((float)(k.Count / all)))));
        };

        private static Tally Together(IReadOnlyCollection<Tally> of)
        {
            if (of.Count == 1) return of.First();
            var sum = new Tally();
            foreach (Tally tally in of) sum.Add(tally);
            return sum;
        }

        private static Dictionary<string, long> Added(IEnumerable<Tally> of, Func<Tally, Dictionary<string, long>> counts)
        {
            var sum = new Dictionary<string, long>();
            foreach (Tally tally in of) Tally.Sum(sum, counts(tally));
            return sum;
        }

        private static Graph Over(Source from, ReelLook look, Unit unit, Func<List<Book>, double?> measure, string title = "Over time")
        {
            var values = from.Steps.Select(s => measure(s.Days)).ToList();
            var known = values.Where(v => v.HasValue).Select(v => v.Value).DefaultIfEmpty(0).ToList();
            return new Graph(look, T(title), T("None yet"), unit.Line, unit.Axis(known.Min(), known.Max()), unit.Tick,
                from.Steps.Select((s, i) => new Graph.Point { Label = s.Step.Label, Name = s.Step.Name, Value = values[i], Said = values[i] is double value ? unit.Said(value) : "" }));
        }

        private static Detail Make(Source from, ReelLook look, string title, string value, Graph graph, params (string Name, IEnumerable<Detail.Row> Rows)[] lists)
        {
            var detail = new Detail { Look = look, Title = T(title), Value = value, Graph = graph };
            foreach (var (name, rows) in lists)
                if (rows.ToList() is var all && all.Count > 0) detail.Lists.Add((T(name), all));
            return detail;
        }

        // What pitches the numbers are of, where only some of them were chosen.
        private static string Range(Where where, Source from)
        {
            if (where == Hundred) return T("100 pitch, Strict");
            if (where != Practice || !(PracticePage.Chosen is var (lowest, highest))) return "";
            var of = from.Book.Practice.ByPitch.Keys.Concat(new[] { 10, 100 }).Where(p => p >= lowest && p <= highest).ToList();
            return of.Count == 0 ? "" : T("Pitch") + " " + (of.Min() == of.Max() ? "" : of.Min() + "% – ") + of.Max() + "%";
        }

        private static Open Of(ReelLook look, string title, Where where, Unit unit, Measure measure, params By[] by) => from =>
        {
            var of = where(from.Book).ToList();
            Detail detail = Make(from, look, title, measure(of) is double value ? unit.Said(value) : "–", Over(from, look, unit, days => measure(days.SelectMany(d => where(d)).ToList())), by.Select(b => b(from.Book, of, measure, unit)).ToArray());
            detail.Under = Range(where, from);
            return detail;
        };

        /// <summary>One map's part of a number: of the map that has the most of something.</summary>
        private static Open Of(ReelLook look, string title, Where where, Func<Tally, MapTally> pick, bool named, Unit unit, Func<MapTally, double> count, bool best, params By[] by) => from =>
        {
            var of = where(from.Book).ToList();
            Tally all = Together(of);
            MapTally map = pick(all);
            if (map == null) return Make(from, look, title, T("None yet"), null);
            string key = all.Maps.First(m => m.Value == map).Key, said = unit.Said(count(map));
            double? In(IEnumerable<Tally> tallies)
            {
                var values = tallies.Select(t => t.Level(key, map.File)).Where(m => m != null).Select(count).DefaultIfEmpty(0);
                double value = best ? values.Max() : values.Sum();
                return best && value <= 0 ? (double?)null : value;
            }
            Detail detail = Make(from, look, title, named ? Pages.Name(map) : said, Over(from, look, unit, days => In(days.SelectMany(d => where(d)))), by.Select(b => b(from.Book, of, In, unit)).ToArray());
            detail.Under = string.Join(" · ", new[] { named ? map.Artist : Pages.Name(map), named ? said : map.Artist, Range(where, from) }.Where(s => !string.IsNullOrEmpty(s)));
            return detail;
        };

        // ---- the title and the keys

        internal static readonly Open Played = Of(Looks.Main, "Time played", Every, Hours, Sum(t => t.Seconds), Maps(m => m.Seconds), Kinds);
        internal static readonly Open Presses = Of(Looks.Main, "Keypresses", Every, Number, Sum(t => t.Presses), Keys, Kinds);
        internal static readonly Open KeysPerSecond = Of(Looks.Main, "Average KPS", Every, Rate, Part(t => t.Presses, t => t.Seconds), Kinds);
        internal static readonly Open KeysUsed = Of(Looks.Main, "Keys used", Every, Number, of => of.SelectMany(t => t.Keys.Keys).Distinct().Count(), Keys);
        internal static readonly Open FavouriteKey = from =>
        {
            var of = Every(from.Book).ToList();
            var most = Added(of, t => t.Keys).OrderByDescending(k => k.Value).FirstOrDefault();
            if (most.Key == null) return Make(from, Looks.Main, "Favorite key", T("None yet"), null);
            Measure count = Sum(t => t.Keys.TryGetValue(most.Key, out long n) ? n : 0);
            Detail detail = Make(from, Looks.Main, "Favorite key", most.Key, Over(from, Looks.Main, Number, days => count(days.SelectMany(d => Every(d)).ToList())), Keys(from.Book, of, count, Number), Kinds(from.Book, of, count, Number));
            detail.Under = T("Keypresses") + " " + Format.Count(most.Value);
            return detail;
        };

        // ---- the judgements, of real attempts or of clears, as the page has it

        private static Dictionary<string, long> Hits(Tally of) => Settings.Now.ClearsOnly ? of.ClearHits : of.Hits;
        private static Open Accurate(ReelLook look, Where where, Func<Tally, Dictionary<string, long>> hits, params By[] by) => Of(look, "Average XAcc", where, Exact, of => Tally.Accuracy(Added(of, hits)), by);
        internal static readonly Open Accuracy = Accurate(Looks.Main, Main, Hits, Kinds);
        /// <summary>One judgement by the game's name of it. said: what it is called in the window.</summary>
        internal static Open Of(string margin, string said) => from =>
        {
            Detail detail = Of(Looks.Main, "Judgements", Main, Number, Sum(t => Judgement.As(Hits(t)).TryGetValue(margin, out long n) ? n : 0), Kinds)(from);
            detail.Title = said;
            return detail;
        };

        // ---- deaths and clears

        internal static readonly Open Deaths = Of(Looks.Deaths, "Deaths in real attempts", Main, Number, Sum(t => t.Deaths), Maps(m => m.Deaths));
        internal static readonly Open Closest = Of(Looks.Deaths, "Closest call", Main, Share, Most(t => t.Closest),
            (book, of, measure, unit) => ("Best run on levels not cleared", Maps(m => m.Clears == 0 ? m.Best : 0)(book, of, measure, unit).Rows));
        internal static readonly Open Deadliest = Of(Looks.Deaths, "Deadliest level", Main, t => t.Deadliest, true, Died, m => m.Deaths, false, Maps(m => m.Deaths, Number));
        internal static readonly Open Clears = WithAccuracy(Of(Looks.Main, "Clears", Main, Number, Sum(t => t.Clears), Log(), Maps(m => m.Clears)), Main);
        internal static readonly Open Pure = Of(Looks.Pure, "Pure perfects", Main, Number, Sum(t => t.PurePerfects), Log(c => c.Pure), Maps(m => m.PurePerfects));
        internal static readonly Open Attempted = Of(Looks.Main, "Levels attempted", Main, Number, of => Different(of, m => m.Tried), Maps(m => m.ClearAttempts, Tried));
        internal static readonly Open Cleared = Of(Looks.Main, "Level clear rate", Main, Share, of => Different(of, m => m.Tried) is double all && all > 0 ? Different(of, m => m.Clears > 0) / all : (double?)null,
            (book, of, measure, unit) => ("By level", from map in book.Main.Maps.Values where map.Clears > 0 && map.ClearAttempts > 0 let part = Math.Min(1, map.Clears / (double)map.ClearAttempts)
                orderby part descending, map.Clears descending select Row(Pages.Name(map), part, Format.Percent((float)part) + " · " + Format.Count(map.Clears) + " / " + Format.Count(map.ClearAttempts))));
        internal static readonly Open NoMiss = Of(Looks.Main, "No-miss clears", Main, Number, Sum(t => t.NoMissClears), Log(c => c.NoMiss));
        internal static readonly Open MostCleared = Of(Looks.Main, "Most cleared level", Main, t => t.MostCleared, true, Won, m => m.Clears, false, Maps(m => m.Clears, Number));

        // ---- the favourite map

        private static Open Favourite(string title, Unit unit, Func<MapTally, double> count, bool best = false, params By[] by) => Of(Looks.Main, title, Main, t => t.Favourite, false, unit, count, best, by);
        internal static readonly Open MapTime = Favourite("Time", Hours, m => m.Seconds, false, Kinds), MapAttempts = Favourite("Real attempt count", Number, m => m.ClearAttempts),
            MapClears = Favourite("Clears", Number, m => m.Clears, false, Log(null, t => t.Favourite)), MapPure = Favourite("Pure perfects", Number, m => m.PurePerfects, false, Log(c => c.Pure, t => t.Favourite)), MapBest = Favourite("Best run", Share, m => m.Best, true);
        private static Open MostPlayed(ReelLook look, Where where) => Of(look, "Most played level", where, t => t.Favourite, true, Hours, m => m.Seconds, false, Maps(m => m.Seconds));

        // ---- the cards

        private static Open Levels(ReelLook look, string title, Where where, params By[] by) =>
            Of(look, title, where, Number, of => Different(of, _ => true), by.Prepend(Maps(m => m.Seconds, Hours)).ToArray());
        internal static readonly Open Runs = Of(Looks.Main, "Runs", Main, Number, Sum(t => t.Attempts), Maps(m => m.Attempts), Difficulties);
        internal static readonly Open MapsPlayed = Levels(Looks.Main, "Levels played", Main);
        internal static readonly Open Combo = Of(Looks.Main, "Longest perfect combo", Main, Number, Longest, Kinds);
        internal static readonly Open Session = from => Make(from, Looks.Main, "Longest session", Format.Time(from.Book.LongestSession, Korean), Over(from, Looks.Main, Hours, days => days.Select(d => d.LongestSession).DefaultIfEmpty(0).Max()));
        internal static readonly Open DaysInRow = from => Make(from, Looks.Main, "Most days in a row", Format.Count(from.Book.DayStreak), Over(from, Looks.Main, Number, days => days.Count(d => d.Days.Count > 0), "Days played"),
            ("Longest streaks", from.Book.Streaks().Select(s => Row(Format.Date(s.From, Korean) + (s.Days > 1 ? " – " + Format.Date(s.From.AddDays(s.Days - 1), Korean) : ""), s.Days, F(s.Days == 1 ? "{0} day" : "{0} days", s.Days)))));
        internal static readonly Open FavouriteHour = from =>
        {
            var days = new double[7];
            foreach (var day in from.Days) days[((int)day.Key.DayOfWeek + 6) % 7] += day.Value.Seconds;
            return Make(from, Looks.Main, "Favorite hour", from.Book.BusiestHour is int hour ? Format.Hour(hour, Korean) : "–", Pages.ByHour(from.Book),
                ("By weekday", days.Select((s, i) => Row(Korean ? "월화수목금토일"[i] + "요일" : ((DayOfWeek)((i + 1) % 7)).ToString(), s, Format.Time(s, Korean)))));
        };

        internal static readonly Open PracticeTime = Of(Looks.Practice, "Time", Practice, Hours, Sum(t => t.Seconds), Maps(m => m.Seconds), Pitches);
        internal static readonly Open PracticePresses = Of(Looks.Practice, "Keypresses", Practice, Number, Sum(t => t.Presses), Keys, Pitches);
        internal static readonly Open PracticeRuns = Of(Looks.Practice, "Practice runs", Practice, Number, Sum(t => t.Attempts), Maps(m => m.Attempts), Pitches, Difficulties);
        internal static readonly Open PracticeCombo = Of(Looks.Practice, "Longest perfect combo", Practice, Number, Longest, Pitches);
        internal static readonly Open PracticeAccuracy = Accurate(Looks.Practice, Practice, t => t.Hits, Pitches);
        internal static readonly Open PracticeMaps = Levels(Looks.Practice, "Levels practiced", Practice, Pitches);
        internal static readonly Open PracticeNoMiss = Of(Looks.Practice, "No-miss sections", Hundred, Number, Sum(t => t.NoMissSections));
        internal static readonly Open PracticePure = Of(Looks.Practice, "Pure perfect sections", Hundred, Number, Sum(t => t.PureSections));
        internal static readonly Open PracticeMap = MostPlayed(Looks.Practice, Practice);

        internal static readonly Open SpeedTime = Of(Looks.Speed, "Time", Speed, Hours, Sum(t => t.Seconds), Maps(m => m.Seconds));
        internal static readonly Open SpeedPresses = Of(Looks.Speed, "Keypresses", Speed, Number, Sum(t => t.Presses), Keys);
        internal static readonly Open SpeedDeaths = Of(Looks.Speed, "Deaths", Speed, Number, Sum(t => t.Deaths), Maps(m => m.Deaths));
        internal static readonly Open SpeedJudgements = Of(Looks.Speed, "Judgements", Speed, Number, of => Judgement.Shown(Added(of, t => t.Hits)).Sum(k => k.Count), Judged(t => t.Hits));
        internal static readonly Open SpeedAccuracy = Accurate(Looks.Speed, Speed, t => t.Hits);
        internal static readonly Open SpeedFastest = Of(Looks.Speed, "Fastest clear", Speed, Pitch, Most(t => t.TopSpeed * 100), Log(fastest: true));
        internal static readonly Open SpeedClears = WithAccuracy(Of(Looks.Speed, "Clears", Speed, Number, Sum(t => t.Clears), Log(), Maps(m => m.Clears)), Speed);
        internal static readonly Open SpeedPure = Of(Looks.Speed, "Pure perfects", Speed, Number, Sum(t => t.PurePerfects), Log(c => c.Pure), Maps(m => m.PurePerfects));
        internal static readonly Open SpeedMap = MostPlayed(Looks.Speed, Speed);

        // ---- the level editor

        private static Open Edited(string title, Unit unit, Func<Edits, double> count, bool events = false, Func<double, string> said = null) => from => Make(from, Looks.Editor, title, (said ?? unit.Said)(count(from.Book.Editor)),
            Over(from, Looks.Editor, unit, days => days.Sum(d => count(d.Editor))), ("By event", events ? Events(from.Book.Editor) : new Detail.Row[0]));
        private static IEnumerable<Detail.Row> Events(Edits of) => of.Events.OrderByDescending(e => e.Value).Select(e => Row(Pages.EventName(e.Key), e.Value, Format.Count(e.Value)));
        internal static readonly Open EditTime = Edited("Time editing", Hours, e => e.Seconds, false, s => Format.Clock(s, Korean));
        internal static readonly Open EditLevels = from => Make(from, Looks.Editor, "Levels edited", Format.Count(from.Book.Editor.Levels.Count), Over(from, Looks.Editor, Number, days => days.SelectMany(d => d.Editor.Levels).Distinct().Count()),
            ("Levels edited", from.Book.Editor.Levels.Select(Chart.FileTitle).OrderBy(name => name, StringComparer.CurrentCultureIgnoreCase).Select(name => Row(name, 0, ""))));
        internal static readonly Open TilesPlaced = Edited("Tiles placed", Number, e => e.TilesPlaced), TilesDeleted = Edited("Tiles deleted", Number, e => e.TilesDeleted),
            EventsPlaced = Edited("Events placed", Number, e => e.EventsPlaced, true), EventsDeleted = Edited("Events deleted", Number, e => e.EventsDeleted), Decorations = Edited("Decorations placed", Number, e => e.Decorations);
        internal static readonly Open FavouriteEvent = from =>
        {
            string kind = from.Book.Editor.FavouriteEvent;
            if (kind == null) return Make(from, Looks.Editor, "Favorite event", T("None yet"), null);
            Detail detail = Edited("Favorite event", Number, e => e.Events.TryGetValue(kind, out long n) ? n : 0, true)(from);
            detail.Under = T("Events placed") + " " + detail.Value;
            detail.Value = Pages.EventName(kind);
            return detail;
        };
    }
}
