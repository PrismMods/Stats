using System;
using System.IO;
using System.Linq;
using Stats.Core;

internal static partial class Program
{
    private static DateTime Day(int year, int month, int day) => new(year, month, day, 20, 15, 0);

    // A run of so many seconds that dies halfway.
    private static Run On(DateTime at, float seconds = 1f, string map = "m", float speed = 1f, string file = null)
    {
        var run = new Run(map, "Title " + map, "Artist", speed, at) { File = file };
        run.Tick(seconds);
        run.Press("K", 1f);
        run.Hit("XPerfect");
        run.Die(0.5f);
        return run;
    }

    private static void Periods()
    {
        Test("a period holds the runs of its days and no others", () =>
        {
            var diary = new Diary();
            foreach (var at in new[] { Day(2026, 12, 21), Day(2026, 12, 27), Day(2026, 12, 28), Day(2026, 11, 30), Day(2025, 12, 31) }) diary.Add(On(at));
            long Runs(Reach reach, DateTime day) => diary.Sum(Period.Of(reach, day)).Main.Attempts;
            Equal(2L, Runs(Reach.Week, Day(2026, 12, 24)), "Monday the 21st to Sunday the 27th");
            Equal(1L, Runs(Reach.Week, Day(2027, 1, 1)), "the week over New Year");
            Equal(3L, Runs(Reach.Month, Day(2026, 12, 1)), "December");
            Equal(4L, Runs(Reach.Year, Day(2026, 6, 6)), "2026");
            Equal(5L, Runs(Reach.All, Day(2026, 6, 6)), "all");
            Equal(0L, Runs(Reach.Month, Day(2026, 10, 1)), "an empty month");
            Equal(new DateTime(2025, 12, 31), diary.First.Value);
        });

        Test("the days added together are the same as one record of it all", () =>
        {
            var random = new Random(7);
            var diary = new Diary(); var book = new Book();
            for (int i = 0; i < 400; i++)
            {
                DateTime at = Day(2026, 1, 1).AddDays(random.Next(300)).AddHours(-random.Next(20));
                float speed = new[] { 1f, 1f, 0.8f, 1.2f }[random.Next(4)];
                var run = new Run("m" + random.Next(9), "T", "A", speed, at, random.Next(5) > 0);
                run.Tick(0.5f);
                for (int k = 0; k < random.Next(30); k++) { run.Press("K" + random.Next(6), k * 0.1f); run.Hit(random.Next(4) > 0 ? "XPerfect" : "EarlyPerfect"); }
                if (random.Next(3) > 0) run.Die((float)random.NextDouble()); else run.Clear();
                diary.Add(run); book.Add(run);
            }
            var edits = new Edits { Seconds = 9, TilesPlaced = 4 }; edits.Events["Twirl"] = 2; edits.Levels.Add("/a");
            diary.Add(edits, Day(2026, 3, 3)); book.Add(edits, Day(2026, 3, 3));
            Book sum = diary.Sum(Period.Of(Reach.All, Noon));
            string Text(Book b)
            {
                string Of(Tally t) => $"{t.Seconds:0.00} {t.Attempts} {t.ClearAttempts} {t.Deaths} {t.Clears} {t.PurePerfects} {t.NoMissSections} {t.PureSections} {t.PeakKeys} {t.Streak} {t.Closest} {t.TopSpeed} "
                    + string.Join(",", t.Keys.Concat(t.Hits).Concat(t.ClearHits).OrderBy(p => p.Key, StringComparer.Ordinal).ThenBy(p => p.Value)) + t.ClearPresses + " " + t.HitPresses + " " + t.NoMissClears
                    + string.Join(",", t.Maps.OrderBy(m => m.Key).Select(m => $"{m.Key} {m.Value.Title} {m.Value.Seconds:0.00} {m.Value.Attempts} {m.Value.ClearAttempts} {m.Value.Deaths} {m.Value.Clears} {m.Value.PurePerfects} {m.Value.Best}"));
                return Of(b.Main) + "\n" + Of(b.Practice) + "\n" + Of(b.Speed) + "\n" + string.Join(",", b.Hours.Select(h => h.ToString("0.00"))) + "\n" + string.Join(",", b.Days) + "\n"
                    + b.Editor.Seconds + b.Editor.TilesPlaced + b.Editor.EventsPlaced + b.Editor.Levels.Count + b.DayStreak;
            }
            Equal(Text(book), Text(sum));
            Text(diary.Sum(Period.Of(Reach.All, Noon)));
            Equal(Text(book), Text(diary.Sum(Period.Of(Reach.All, Noon))), "adding up changes no day");
        });

        Test("a chart edited on another day stays one map in a sum", () =>
        {
            var diary = new Diary();
            diary.Add(On(Day(2026, 12, 1), map: "old", file: "/a/main.adofai")); diary.Add(On(Day(2026, 12, 2), map: "new", file: "/a/main.adofai"));
            var maps = diary.Sum(Period.Of(Reach.Month, Day(2026, 12, 9))).Main.Maps;
            Equal(1, maps.Count); Equal("new", maps.Keys.Single()); Equal(2L, maps["new"].Attempts);
        });

        Test("the diary has a file for each month, and writes only the one that changed", () => InFolder(dir =>
        {
            var diary = new Diary();
            True(diary.Save(dir, diary.Add(On(Day(2026, 11, 30)))), "saved"); True(diary.Save(dir, diary.Add(On(Day(2026, 12, 1)))), "saved");
            string november = Path.Combine(dir, "days", "2026-11.json"), december = Path.Combine(dir, "days", "2026-12.json");
            True(File.Exists(november) && File.Exists(december), "two files");
            File.WriteAllText(november, File.ReadAllText(november) + "\n\n");
            long before = new FileInfo(november).Length;
            var again = Diary.Load(dir);
            Equal(2L, again.Sum(Period.Of(Reach.All, Noon)).Main.Attempts);
            again.Save(dir, again.Add(On(Day(2026, 12, 1), 0.5f)));
            Equal(before, new FileInfo(november).Length, "November's file");
            Near(1.5, Diary.Load(dir).Sum(Period.Of(Reach.Month, Day(2026, 12, 5))).Main.Seconds);
        }));

        Test("a month that cannot be read is set aside, and the others stay", () => InFolder(dir =>
        {
            var diary = new Diary();
            foreach (int month in new[] { 10, 11, 11, 12 }) diary.Save(dir, diary.Add(On(Day(2026, month, 1))));
            File.WriteAllText(Path.Combine(dir, "days", "2026-11.json"), "{ broken");
            File.WriteAllText(Path.Combine(dir, "days", "2026-12.json"), "null"); 
            File.WriteAllText(Path.Combine(dir, "days", "notes.json"), "{}");
            var again = Diary.Load(dir);
            // November as it was before its last run; December had no earlier copy.
            Equal(2L, again.Sum(Period.Of(Reach.All, Noon)).Main.Attempts);
            Equal(2, Directory.GetFiles(Path.Combine(dir, "days"), "*.bad-*").Length, "kept for the player");
        }));

        Test("a month whose file is gone comes from its copy, also at the start after next", () => InFolder(dir =>
        {
            var diary = new Diary();
            string month = diary.Add(NewRun());
            diary.Save(dir, month); diary.Save(dir, month);
            string file = Path.Combine(dir, "days", month + ".json");
            File.WriteAllText(file, "{ broken");
            for (int start = 1; start <= 2; start++) Equal(1, Diary.Load(dir).At(Noon)?.Main.Attempts ?? 0, "start " + start);
        }));

        Test("autoplay is in no day either", () =>
        {
            var diary = new Diary(); var run = On(Noon); run.Auto = true;
            True(diary.Add(run) == null, "no month to write"); True(diary.First == null, "no day");
        });

        Test("periods step back and forth and are named in both languages", () =>
        {
            void Is(Period p, string from, string to, string english, string korean)
            {
                Equal(from, p.From.ToString("yyyy-MM-dd")); Equal(to, p.To.ToString("yyyy-MM-dd"), "to"); Equal(english, p.Name(false)); Equal(korean, p.Name(true));
            }
            Is(Period.Of(Reach.Week, Noon), "2026-12-21", "2026-12-28", "Dec 21 – 27, 2026", "2026년 12월 21일 – 27일");
            Is(Period.Of(Reach.Week, Day(2026, 12, 27)), "2026-12-21", "2026-12-28", "Dec 21 – 27, 2026", "2026년 12월 21일 – 27일");
            Is(Period.Of(Reach.Week, Noon).Step(1), "2026-12-28", "2027-01-04", "Dec 28 – Jan 3, 2027", "2026년 12월 28일 – 1월 3일");
            Is(Period.Of(Reach.Month, Noon), "2026-12-01", "2027-01-01", "December 2026", "2026년 12월");
            Is(Period.Of(Reach.Month, Day(2026, 3, 31)).Step(-1), "2026-02-01", "2026-03-01", "February 2026", "2026년 2월");
            Is(Period.Of(Reach.Year, Noon).Step(-2), "2024-01-01", "2025-01-01", "2024", "2024년");
        });

        Test("the run being played and the last edits show at once, and the record itself waits for their end", () =>
        {
            var book = new Book(); var diary = new Diary();
            foreach (var at in new[] { Day(2026, 12, 23), Noon }) { book.Add(On(at)); diary.Add(On(at)); }
            var run = new Run("m", "T", "A", 1f, Noon.AddMinutes(5)); run.Tick(0.75f); run.Press("K", 1f); run.Hit("XPerfect");
            var edits = new Edits { Seconds = 7, TilesPlaced = 2 };
            for (int i = 0; i < 2; i++)   // looking twice counts nothing twice
            {
                Book now = book.With(run, edits, Noon.AddMinutes(9)); Diary days = diary.With(run, edits, Noon.AddMinutes(9));
                foreach (Book b in new[] { now, days.Sum(Period.Of(Reach.All, Noon)), days.Sum(Period.Of(Reach.Week, Noon)) })
                {
                    Equal(3L, b.Main.Attempts); Near(2.75, b.Main.Seconds); Equal(3L, b.Main.Presses); Equal(2L, b.Main.Deaths); Near(7, b.Editor.Seconds); Equal(2L, b.Editor.TilesPlaced);
                    Equal(3L, b.Main.Maps["m"].Attempts); Equal(2, b.DayStreak);
                }
                Near(2.75, now.LongestSession, "the session goes on");
            }
            Equal(2L, book.Main.Attempts); Equal(2L, diary.Sum(Period.Of(Reach.All, Noon)).Main.Attempts); Equal(false, book.Editor.Any);
            Equal(2L, book.Main.Maps["m"].Attempts);
            var auto = On(Noon); auto.Auto = true;
            Equal(2L, book.With(auto, new Edits(), Noon).Main.Attempts, "not a run with autoplay");
            Equal(2L, book.With(null, new Edits(), Noon).Main.Attempts); Equal(null, new Diary().With(null, new Edits(), Noon).First);
        });

        Test("the map being played shows at once, before its tiles are hashed", () =>
        {
            Run Live(string file) { var run = new Run(null, "Song", "Artist", 1f, Noon) { File = file }; run.Tick(1f); return run; }
            var book = new Book();
            Equal("Song", book.With(Live("/a.adofai"), new Edits(), Noon).Main.Favourite?.Title, "first run");
            Equal("Song", book.With(Live(null), new Edits(), Noon).Main.Favourite?.Title, "never saved");
            var before = Live("/a.adofai"); before.Map = "C::a"; book.Add(before);
            Equal(1, book.With(Live("/a.adofai"), new Edits(), Noon).Main.Maps.Count, "played before");
            Equal("C::a", book.Main.Maps.Keys.Single(), "the record itself keeps its key");
        });

        Test("the clock shows its seconds up to 100 hours", () =>
        {
            foreach (var (s, english, korean) in new[] { (0d, "0 s", "0초"), (59.9, "59 s", "59초"), (284, "4 m 44 s", "4분 44초"), (3600, "1 h 0 m 0 s", "1시간 0분 0초"), (7544, "2 h 5 m 44 s", "2시간 5분 44초"), (360000, "100 h", "100시간") })
            { Equal(english, Format.Clock(s, false)); Equal(korean, Format.Clock(s, true)); }
        });

        Test("days in a row are told apart, the most first", () =>
        {
            var book = new Book();
            foreach (var at in new[] { Day(2026, 1, 30), Day(2026, 1, 31), Day(2026, 2, 1), Day(2026, 2, 3), Day(2026, 2, 5), Day(2026, 2, 6), Day(2026, 2, 6) }) book.Add(On(at));
            Equal("01-30:3 02-05:2 02-03:1", string.Join(" ", book.Streaks().Select(s => s.From.ToString("MM-dd") + ":" + s.Days)));
            Equal(3, book.DayStreak); Equal(0, new Book().DayStreak);
        });

        Test("a map is found on a day it had other tiles, by its file", () =>
        {
            var tally = new Book(); tally.Add(On(Day(2026, 1, 1), map: "old", file: "/a.adofai"));
            Equal(1L, tally.Main.Level("old", null).Attempts); Equal(1L, tally.Main.Level("new", "/a.adofai").Attempts);
            True(tally.Main.Level("new", "/b.adofai") == null && tally.Main.Level("new", null) == null && tally.Main.Level("new", "") == null, "another one");
        });

        Test("another reach stays around the same days", () =>
        {
            DateTime From(Reach from, DateTime day, Reach to) => Period.Of(from, day).Turn(to, Noon).From;
            Equal(new DateTime(2026, 12, 21), From(Reach.All, Noon, Reach.Week)); Equal(new DateTime(2026, 12, 1), From(Reach.Year, Noon, Reach.Month));
            Equal(new DateTime(2025, 12, 1), From(Reach.Year, Day(2025, 3, 3), Reach.Month), "last month of an earlier year");
            Equal(new DateTime(2026, 11, 30), From(Reach.Month, Day(2026, 11, 5), Reach.Week), "last week of an earlier month");
            Equal(new DateTime(2026, 11, 1), From(Reach.Week, Day(2026, 11, 5), Reach.Month));
            Equal(Reach.All, Period.Of(Reach.Week, Noon).Turn(Reach.All, Noon).Reach);
        });

        Test("a graph's steps cover its period without a hole", () =>
        {
            void Steps(Period p, DateTime first, int count, string label, string last)
            {
                var steps = p.Steps(first, Noon, false);
                Equal(count, steps.Count); Equal(label, steps[0].Label); Equal(last, steps[count - 1].Label);
                for (int i = 1; i < count; i++) Equal(steps[i - 1].To, steps[i].From, "step " + i);
                True(steps.Any(s => s.From <= Noon && Noon < s.To) || Noon < p.From || p.To <= Noon, "today is on it");
            }
            Steps(Period.Of(Reach.Week, Noon), Noon, 7, "Mon", "Sun");
            Steps(Period.Of(Reach.Month, Noon), Noon, 31, "1", "31");
            Steps(Period.Of(Reach.Month, Day(2028, 2, 2)), Noon, 29, "1", "29");
            Steps(Period.Of(Reach.Year, Noon), Noon, 12, "Jan", "Dec");
            // All time: by day while it is short, then by month, then by year.
            Steps(Period.Of(Reach.All, Noon), Noon, 7, "Dec 18", "Dec 24");
            Steps(Period.Of(Reach.All, Noon), Day(2026, 12, 1), 24, "Dec 1", "Dec 24");
            Steps(Period.Of(Reach.All, Noon), Day(2026, 5, 9), 8, "May 2026", "Dec 2026");
            Steps(Period.Of(Reach.All, Noon), Day(2020, 5, 9), 7, "2020", "2026");
            Equal("24일", Period.Of(Reach.Month, Noon).Steps(Noon, Noon, true)[23].Label); Equal("월", Period.Of(Reach.Week, Noon).Steps(Noon, Noon, true)[0].Label);
            Equal("December 24, 2026", Period.Of(Reach.Month, Noon).Steps(Noon, Noon, false)[23].Name); Equal("2026년 12월", Period.Of(Reach.Year, Noon).Steps(Noon, Noon, true)[11].Name);
        });

        Test("an axis has round steps and holds every value", () =>
        {
            void Is(Axis a, double low, double high, double step) { Near(low, a.Low); Near(high, a.High); Near(step, a.Step); }
            Is(Axis.Time(100), 0, 120, 60); Is(Axis.Time(50 * 60), 0, 3600, 1800); Is(Axis.Time(5 * 3600), 0, 6 * 3600, 2 * 3600); Is(Axis.Time(0), 0, 60, 60);
            Equal("0 1 m 30 m 1 h 12 h", string.Join(" ", new double[] { 0, 60, 1800, 3600, 43200 }.Select(s => Format.Tick(s, false)))); Equal("2시간", Format.Tick(7200, true));
            Is(Axis.Count(0), 0, 1, 1); Is(Axis.Count(3), 0, 3, 1); Is(Axis.Count(14.9), 0, 15, 5); Is(Axis.Count(47632240), 0, 60000000, 20000000);
            Is(Axis.Share(0.947, 0.982), 0.94, 1, 0.02); Is(Axis.Share(1, 1), 0.99, 1, 0.005); Is(Axis.Share(0.2, 0.9), 0.2, 1, 0.2); Is(Axis.Share(0, 0), 0, 0.01, 0.005);
            var random = new Random(3);
            for (int i = 0; i < 3000; i++)
            {
                double a = random.NextDouble(), b = a + (1 - a) * random.NextDouble() * random.NextDouble(), big = Math.Pow(10, random.NextDouble() * 7);
                foreach (var (axis, low, high) in new[] { (Axis.Share(a, b), a, b), (Axis.Time(big), 0, big) })
                {
                    double lines = (axis.High - axis.Low) / axis.Step;
                    True(axis.Low <= low + 1e-9 && axis.High >= high - 1e-9 && lines > 0.99 && lines < 4.01 && Math.Abs(lines - Math.Round(lines)) < 1e-6, $"{low} to {high}: {axis.Low} {axis.High} {axis.Step}");
                }
            }
        });

        Test("a reset starts from nothing and keeps the old record in a folder of its own", () => InFolder(dir =>
        {
            var book = new Book(); var diary = new Diary();
            for (int i = 0; i < 2; i++) { book.Add(On(Noon)); book.Save(dir); diary.Save(dir, diary.Add(On(Noon))); }
            Directory.CreateDirectory(Path.Combine(dir, "mine"));
            string kept = Disk.SetAside(dir, Noon);
            Equal(Path.Combine(dir, "before reset 2026-12-24 12.30.00"), kept);
            Equal(0L, Book.Load(dir).Main.Attempts); True(Diary.Load(dir).First == null, "no day is left");
            Equal(2L, Book.Load(kept).Main.Attempts, "the copy"); Equal(2L, Diary.Load(kept).Sum(Period.Of(Reach.All, Noon)).Main.Attempts, "its days");
            True(Directory.Exists(Path.Combine(dir, "mine")), "what is not Stats' own stays");
            new Book().Save(dir);
            True(Disk.SetAside(dir, Noon) != kept, "a second reset in the same second has its own folder");
            True(Disk.SetAside(Path.Combine(dir, "nothing here"), Noon) != null, "nothing to keep is no failure");
        }));

        Test("a year of days stands in columns of weeks from Monday", () =>
        {
            var played = new System.Collections.Generic.Dictionary<DateTime, double> { [new DateTime(2026, 12, 24)] = 100, [new DateTime(2026, 1, 1)] = 1, [new DateTime(2025, 12, 25)] = 26, [new DateTime(2025, 12, 24)] = 999, [new DateTime(2026, 6, 1)] = 25 };
            YearGrid Of(Reach reach, DateTime day) => new(Period.Of(reach, day), Noon, d => played.TryGetValue(d, out double s) ? s : 0);
            YearGrid all = Of(Reach.All, Noon), year = Of(Reach.Year, Noon), week = Of(Reach.Week, Day(2026, 3, 4)), leap = Of(Reach.Year, Day(2012, 5, 5));
            Equal((new DateTime(2025, 12, 25), new DateTime(2026, 12, 25), 53), (all.From, all.To, all.Weeks), "twelve months to today");
            Equal((new DateTime(2026, 1, 1), new DateTime(2027, 1, 1), 53), (year.From, year.To, year.Weeks), "that year");
            Equal((new DateTime(2025, 3, 9), new DateTime(2026, 3, 9)), (week.From, week.To), "twelve months to the end of the week");
            Equal(54, leap.Weeks, "a leap year from a Sunday");
            Equal(DateTime.Parse("2025-12-22"), all.At(0, 0), "a Monday"); True(!all.Has(all.At(0, 2)) && all.Has(all.At(0, 3)) && !all.Has(all.At(52, 4)), "it begins and ends within a week");
            Equal("4 1 2 0 0", string.Join(" ", new[] { all.At(52, 3), new DateTime(2026, 1, 1), new DateTime(2025, 12, 25), new DateTime(2025, 12, 24), new DateTime(2026, 7, 1) }.Select(all.Level)), "in four shades of the most, and what is outside is none");
            Equal(1, all.Level(new DateTime(2026, 6, 1)), "a quarter is still the first");
            Equal(4, all.Played); Equal(3, year.Played); Equal(0, leap.Played); Equal(0, leap.Level(new DateTime(2012, 2, 2)));
            Equal("0 Jan, 4 Feb, 8 Mar", string.Join(", ", year.Months(false).Take(3).Select(m => m.Week + " " + m.Label)));
            Equal("0 12월, 1 1월", string.Join(", ", all.Months(true).Take(2).Select(m => m.Week + " " + m.Label)), "the month it begins in too");
            Equal(12, year.Months(false).Count());
        });

        Test("a day has its own record, or none", () =>
        {
            var diary = new Diary(); diary.Add(On(Noon, 0.5f)); diary.Add(On(Noon, 0.7f, speed: 0.5f));
            Near(0.5, diary.At(Noon).Main.Seconds); Near(0.7, diary.At(Noon).Practice.Seconds); True(diary.At(Noon.AddDays(1)) == null, "the next");
        });

        Test("a shared page is a picture of its own, all pages a folder in order", () => InFolder(dir =>
        {
            string one = Disk.Picture(dir, Noon, 1, false), every = Disk.Picture(dir, Noon, 1, true);
            Equal(Path.Combine(dir, "pictures", "2026-12-24 12.30.00 page 2.png"), one);
            Equal(Path.Combine(dir, "pictures", "2026-12-24 12.30.00", "page 02.png"), every);
            True(Disk.WriteAll(one, new byte[] { 1, 2 }), "the folders are made");
            Equal(2L, new FileInfo(one).Length);
            new Book().Save(dir);
            Disk.SetAside(dir, Noon);
            True(File.Exists(one), "a reset leaves the pictures where they are");
            True(!Disk.WriteAll(Path.Combine(one, "page 01.png"), new byte[] { 1 }), "a place that takes no file is a failure, not a crash");
        }));

        Test("a reset that cannot move everything changes nothing", () => InFolder(dir =>
        {
            var book = new Book(); book.Add(On(Noon)); book.Save(dir);
            var diary = new Diary(); diary.Save(dir, diary.Add(On(Noon)));
            Func<string, string, bool> fails = (from, to) => { if (from.EndsWith("days")) return false; File.Move(from, to); return true; };
            True(Disk.SetAside(dir, Noon, fails) == null, "it says so");
            Equal(1L, Book.Load(dir).Main.Attempts); Equal(1L, Diary.Load(dir).Sum(Period.Of(Reach.All, Noon)).Main.Attempts);
            Equal(0, Directory.GetDirectories(dir, "before*").Length, "no empty folder is left");
        }));
    }
}
