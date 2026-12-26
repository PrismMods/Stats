using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Stats.Core;

internal static partial class Program
{
    private static readonly List<(string Name, Action Body)> Tests = new();
    private static void Test(string name, Action body) => Tests.Add((name, body));

    private static void Equal<T>(T expected, T actual, string what = "")
    {
        if (!EqualityComparer<T>.Default.Equals(expected, actual))
            throw new Exception($"{what} expected <{expected}>, got <{actual}>");
    }
    private static void Near(double expected, double actual, string what = "")
    {
        if (Math.Abs(expected - actual) > 0.001) throw new Exception($"{what} expected <{expected}>, got <{actual}>");
    }
    private static void True(bool ok, string what) { if (!ok) throw new Exception(what); }

    private static readonly DateTime Noon = new(2026, 12, 24, 12, 30, 0);
    private static Run NewRun(float speed = 1f, string map = "m", DateTime? at = null) => new(map, "Title " + map, "Artist", speed, at ?? Noon);

    private static void InFolder(Action<string> body)
    {
        string dir = Path.Combine(Path.GetTempPath(), "stats-test-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dir);
        try { body(dir); } finally { Directory.Delete(dir, true); }
    }

    private static int Main()
    {
        // Most tests are of runs that say nothing about how far they got; what the rules ask for is in Rules.cs.
        Settings.Now = new Settings { Progress = 0, Accuracy = 0 };
        Counting();
        Rules();
        Editing();
        Reading();
        Keyboard();
        Periods();
        Wheel();
        Breaking();
        int failed = 0;
        foreach (var (name, body) in Tests)
            try { body(); }
            catch (Exception e) { failed++; Console.WriteLine("FAIL " + name + ": " + e.Message); }
        Console.WriteLine(failed == 0 ? $"ALL PASS ({Tests.Count})" : $"{failed} of {Tests.Count} FAILED");
        return failed == 0 ? 0 : 1;
    }

    private static void Counting()
    {
        Test("a run's speed picks its bucket, in whole percent", () =>
        {
            foreach (float s in new[] { 1f, 0.996f, 1.004f }) Equal(Pitch.Main, Pitches.Of(s), s.ToString());
            foreach (float s in new[] { 0.994f, 0.9f, 0.5f }) Equal(Pitch.Practice, Pitches.Of(s), s.ToString());
            foreach (float s in new[] { 1.006f, 1.1f, 2f }) Equal(Pitch.Speed, Pitches.Of(s), s.ToString());
        });

        Test("runs add up in their own bucket and map", () =>
        {
            var book = new Book();
            for (int i = 0; i < 2; i++)
            {
                var run = NewRun();
                for (int f = 0; f < 10; f++) run.Tick(0.5f);
                run.Press("D", 1f); run.Press("F", 1.1f); run.Press("D", 1.2f);
                run.Hit("XPerfect"); run.Hit("TooEarly");
                run.Die(0.4f + i * 0.1f);
                book.Add(run);
            }
            var slow = NewRun(0.9f); slow.Press("J", 1f); book.Add(slow);
            var fast = NewRun(1.3f, "n"); fast.Hit("XPerfect"); fast.Clear(); book.Add(fast);

            Tally main = book[Pitch.Main];
            Equal(6L, main.Presses, "presses"); Equal(4L, main.Keys["D"]); Equal(2L, main.Hits["TooEarly"]);
            Equal(2L, main.Attempts); Equal(2L, main.Deaths); Equal(0L, main.Clears);
            Near(10, main.Seconds, "seconds"); Near(0.5, main.Closest, "closest");
            Equal(2L, main.Maps["m"].Deaths); Near(0.5, main.Maps["m"].Best); Equal("Title m", main.Favourite.Title);
            Equal(1L, book[Pitch.Practice].Presses); Equal(1L, book[Pitch.Speed].Clears);
            Near(1.3, book[Pitch.Speed].TopSpeed, "top speed"); Near(1, book[Pitch.Speed].Maps["n"].Best);
        });

        Test("a run with autoplay at any point counts for nothing, the next one counts", () =>
        {
            var book = new Book();
            var run = NewRun(); run.Tick(1f); run.Press("D", 1f); run.Auto = true; run.Auto = false; run.Clear();
            book.Add(run);
            Equal(0L, book[Pitch.Main].Attempts); Equal(0L, book[Pitch.Main].Presses); Equal(0, book.Days.Count);
            var next = NewRun(); next.Press("D", 1f); book.Add(next);
            Equal(1L, book[Pitch.Main].Presses);
        });

        Test("a frame after a sleep or a hitch adds a second at most", () =>
        {
            var run = NewRun(); run.Tick(3600f); run.Tick(0.25f); run.Tick(-1f);
            Near(1.25, run.Seconds);
        });

        Test("the perfect streak passes over tiles the player never presses for", () =>
        {
            var run = NewRun();
            foreach (string m in new[] { "PerfectMinus", "XPerfect", "Midspin", "Auto", "PerfectPlus", "Perfect" }) run.Hit(m);
            Equal(4, run.Streak);
            run.Hit("EarlyPerfect"); run.Hit("XPerfect");
            Equal(4, run.Streak);
            var book = new Book(); book.Add(run);
            var next = NewRun(); next.Hit("XPerfect"); book.Add(next);
            Equal(4, book[Pitch.Main].Streak);
            True(!book[Pitch.Main].Hits.ContainsKey("Midspin") && !book[Pitch.Main].Hits.ContainsKey("Auto"), "tiles nobody pressed are no judgement");
        });

        Test("peak keys counts a sliding second", () =>
        {
            var run = NewRun();
            for (int i = 0; i < 8; i++) run.Press("D", 10f + i * 0.128f);
            run.Press("F", 11.5f); run.Press("F", 11.6f);
            Equal(8, run.PeakKeys);
            for (int i = 0; i < 300; i++) run.Press("G", 20f + i * 0.001f);
            Equal(300, run.PeakKeys, "a mash");
        });

        Test("favourite is the most played map, deadliest the one with most deaths", () =>
        {
            var book = new Book();
            var a = NewRun(1f, "a"); for (int i = 0; i < 30; i++) a.Tick(1f); book.Add(a);
            for (int i = 0; i < 3; i++) { var b = NewRun(1f, "b"); b.Tick(1f); b.Die(0.1f); book.Add(b); }
            Equal("Title a", book[Pitch.Main].Favourite.Title); Equal("Title b", book[Pitch.Main].Deadliest.Title);
            True(new Tally().Favourite == null && new Tally().Deadliest == null, "none yet");
        });

        Test("a run no-fail carried past a miss is no clear, and is as good as it was before the miss", () =>
        {
            var run = NewRun(); run.Tick(1f); run.Hit("FailMiss");
            run.Carried = true; run.Carried = false;
            run.Reach(0.4f); run.Clear();
            var book = new Book(); book.Add(run);
            Equal(0L, book[Pitch.Main].Clears); Near(0.4, book[Pitch.Main].Maps["m"].Best); Equal(1L, book[Pitch.Main].Attempts);
        });

        Test("after a miss that no-fail let pass, no judgement counts, but time and keys do", () =>
        {
            var run = NewRun();
            for (int i = 0; i < 20; i++) run.Hit(i % 2 == 0 ? "XPerfect" : "VeryLate");
            run.Hit("FailMiss");
            run.Carried = true;
            for (int i = 0; i < 480; i++) run.Hit("XPerfect");
            run.Tick(0.5f); run.Press("D", 1f);
            Equal(21L, run.Hits.Values.Sum(), "judgements"); Equal(1, run.Streak, "streak");
            Equal(1L, run.Keys["D"]); Near(0.5, run.Seconds);
        });

        Test("a clear and a pure perfect go from 0% to 100% in one run", () =>
        {
            Run Played(bool whole, bool end, params string[] hits)
            {
                var run = new Run("m", "Title", "Artist", 1f, Noon, whole);
                foreach (string h in hits) run.Hit(h);
                if (end) run.Clear(); else run.Die(0.9f);
                return run;
            }
            var book = new Book();
            book.Add(Played(true, true, "XPerfect", "PerfectMinus", "Midspin", "PerfectPlus", "Auto", "Perfect"));
            True(book.Main.Clears == 1 && book.Main.PurePerfects == 1, "all perfect, start to end");
            book.Add(Played(true, true, "XPerfect", "EarlyPerfect"));
            True(book.Main.Clears == 2 && book.Main.PurePerfects == 1, "one hit not perfect: a clear alone");
            book.Add(Played(true, true, "XPerfect", "OverPress"));
            True(book.Main.Clears == 3 && book.Main.PurePerfects == 1, "a press too many");
            book.Add(Played(false, true, "XPerfect"));
            True(book.Main.Clears == 3 && book.Practice.Clears == 0 && book.Practice.PurePerfects == 0, "from a checkpoint or a later tile: neither");
            book.Add(Played(true, false, "XPerfect"));
            True(book.Main.Clears == 3 && book.Main.PurePerfects == 1, "not to the end: neither");
            book.Add(Played(true, true)); book.Add(Played(true, true, "Auto", "Midspin"));
            True(book.Main.Clears == 3 && book.Main.Attempts == 4, "a chart that played itself to the end is no run");
            Equal(3L, book.Main.Maps["m"].Clears); Equal(1L, book.Main.Maps["m"].PurePerfects);
            var twice = new Run("n", "N", "", 1f, Noon); twice.Hit("XPerfect"); twice.Hit("Multipress"); twice.Clear();
            True(twice.Pure, "the game lets a multipress pass in a pure perfect");
            var slow = NewRun(0.9f); slow.Hit("XPerfect"); slow.Clear(); book.Add(slow);
            True(book.Practice.Clears == 1 && book.Practice.PurePerfects == 1 && book.Main.PurePerfects == 1, "each speed has its own");
            Equal("Title", book.Main.MostCleared.Title); True(new Tally().MostCleared == null, "none yet");
        });

        Test("a run that starts partway is practice at any speed, and is in no other count", () =>
        {
            var book = new Book();
            foreach (float speed in new[] { 1f, 1.3f, 0.8f })
            {
                var run = new Run("m", "Title", "Artist", speed, Noon, false);
                run.Tick(1f); run.Press("D", 1f); run.Hit("XPerfect"); run.Die(0.7f); book.Add(run);
            }
            Tally practice = book.Practice;
            Equal(3L, practice.Attempts); Equal(3L, practice.Hits["XPerfect"]); Equal(3L, practice.Presses); Equal(3L, practice.Deaths); Near(3, practice.Seconds);
            foreach (Tally other in new[] { book.Main, book.Speed })
                True(other.Attempts == 0 && other.Hits.Count == 0 && other.Presses == 0 && other.Deaths == 0 && other.Maps.Count == 0, "nothing elsewhere");
            True(book.Days.Count == 1 && book.BusiestHour == Noon.Hour, "but practice is play"); Near(3, book.LongestSession, "in the longest session"); Near(3, book.Seconds, "and time played");
        });

        Test("a chart that is edited stays one map, by its file", () =>
        {
            var book = new Book();
            void Play(string key, string file, bool clear = false)
            {
                var run = new Run(key, "Mine", "Me", 1f, Noon) { File = file }; run.Tick(1f);
                run.Hit("XPerfect"); if (clear) run.Clear(); else run.Die(0.2f);
                book.Add(run);
            }
            Play("a", "/maps/mine.adofai", true); Play("b", "/maps/mine.adofai"); Play("c", "/maps/mine.adofai");
            Equal("c", string.Join(",", book.Main.Maps.Keys)); Equal(3L, book.Main.Maps["c"].Attempts); Equal(1L, book.Main.Maps["c"].Clears);
            Play("c", "/moved/mine.adofai");
            Equal(4L, book.Main.Maps["c"].Attempts, "moved: known by its tiles");
            Play("d", "/maps/other.adofai"); Play("e", null); Play("f", "");
            Equal(4, book.Main.Maps.Count, "other files and levels without one stay apart");
            Play("d", "/moved/mine.adofai");
            Equal(4, book.Main.Maps.Count); Equal(2L, book.Main.Maps["d"].Attempts, "known tiles go before the file");
        });

        Test("a chart moved to another file leaves the old file to the next chart there", () =>
        {
            Run At(string map, string file) { var run = NewRun(1f, map); run.File = file; return run; }
            var book = new Book();
            book.Add(At("a", "/1.adofai")); book.Add(At("a", "/2.adofai")); book.Add(At("b", "/1.adofai"));
            Equal(2, book.Main.Maps.Count); Equal(2, book.Main.Maps["a"].Attempts);
        });

        Test("a record of thousands of maps is still added up at once", () =>
        {
            var book = new Book();
            for (int i = 0; i < 6000; i++) { var run = NewRun(1f, "map " + i); run.File = "/maps/" + i + ".adofai"; book.Add(run); }
            var clock = System.Diagnostics.Stopwatch.StartNew();
            Equal(6000, book.With(null, new Edits(), Noon).Main.Maps.Count);
            True(clock.ElapsedMilliseconds < 100, clock.ElapsedMilliseconds + " ms");
        });

        Test("time played, days, hours and the longest session are of every run", () =>
        {
            var book = new Book();
            foreach (int day in new[] { 1, 2, 3, 7, 8 })
            {
                var run = NewRun(day == 2 ? 0.8f : 1f, "m", new DateTime(2026, 12, day, 23, 59, 0)); run.Tick(1f); book.Add(run);
            }
            Equal(3, book.DayStreak); Equal(5, book.Days.Count); Equal((int?)23, book.BusiestHour); Near(5, book.LongestSession); Near(5, book.Hours[23]); Near(5, book.Seconds); Near(4, book.Main.Seconds);
            Equal(0, new Book().DayStreak); Equal((int?)null, new Book().BusiestHour);
        });

        Test("saving and loading keeps every number, and what a newer version added", () => InFolder(dir =>
        {
            string data = Path.Combine(dir, "PrismStats");
            var book = new Book();
            var run = NewRun(); run.Tick(1f); run.Press("D", 1f); run.Hit("XPerfect"); run.Die(0.7f); book.Add(run);
            book.Save(data);
            Equal(book.ToJson(), Book.Load(data).ToJson(), "same");
            string path = Path.Combine(data, "stats.json");
            File.WriteAllText(path, File.ReadAllText(path).Replace("\"LongestSession\"", "\"FromTheFuture\": 7,\n  \"LongestSession\""));
            Book back = Book.Load(data);
            back.Save(data);
            True(File.ReadAllText(path).Contains("FromTheFuture"), "unknown field kept");
            True(File.Exists(path + ".bak"), "previous file kept"); True(!File.Exists(path + ".tmp"), "no temp file left");
            Equal(1L, back[Pitch.Main].Keys["D"]); Near(0.7, back[Pitch.Main].Closest);
        }));

        Test("a file that cannot be read is set aside and the previous one used", () => InFolder(dir =>
        {
            var book = new Book(); var run = NewRun(); run.Press("D", 1f); book.Add(run);
            book.Save(dir); book.Save(dir);
            string path = Path.Combine(dir, "stats.json");
            File.WriteAllText(path, "{ \"Main\": {");
            Book back = Book.Load(dir);
            Equal(1L, back[Pitch.Main].Presses);
            Equal(1, Directory.GetFiles(dir, "stats.json.bad-*").Length, "kept aside");
            back.Save(dir);
            Equal("{ \"Main\": {", File.ReadAllText(Directory.GetFiles(dir, "stats.json.bad-*").Single()));
            File.WriteAllText(path, "null"); File.WriteAllText(path + ".bak", "[]");
            Equal(0L, Book.Load(dir)[Pitch.Main].Presses, "both unreadable: starts empty");
        }));

        Test("a file that is there but may not be opened is never written over", () => InFolder(dir =>
        {
            string path = Path.Combine(dir, "stats.json");
            Directory.CreateDirectory(path);   // in the way: neither readable nor replaceable
            Book book = Book.Load(dir);
            True(!book.Save(dir), "refused"); True(Directory.Exists(path), "still there");
        }));
    }
}
