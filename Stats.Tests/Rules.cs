using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using Stats.Core;

internal static partial class Program
{
    // How many are perfect, how many worth 0.75, how it ended ("" for a clear) and how far it got.
    private static Run Tried(int perfect, int other, string end, float reached, float speed = 1f, bool whole = true)
    {
        var run = new Run("m", "Title", "Artist", speed, Noon, whole);
        run.Tick(1f); run.Press("D", 1f);
        for (int i = 0; i < perfect; i++) run.Hit(i % 2 == 0 ? "XPerfect" : "PerfectPlus");
        for (int i = 0; i < other; i++) run.Hit("EarlyPerfect");
        if (end == "") run.Clear(); else { run.Hit(end); run.Die(reached); }
        return run;
    }

    // The other tests are of runs that say nothing about how far they got.
    private static void ByRule(Action body, int progress = 10, int accuracy = 95)
    {
        Settings before = Settings.Now;
        Settings.Now = new Settings { Progress = progress, Accuracy = accuracy };
        try { body(); } finally { Settings.Now = before; }
    }

    private static void Rules()
    {
        Test("a run that ends in the first 10% counts for nothing", () => ByRule(() =>
        {
            var book = new Book(); var diary = new Diary();
            foreach (float speed in new[] { 1f, 0.8f, 1.2f })
                foreach (float reached in new[] { 0f, 0.05f, 0.1f }) { book.Add(Tried(50, 0, "FailMiss", reached, speed)); Equal(null, diary.Add(Tried(50, 0, "FailMiss", reached, speed))); }
            Equal(new Book().ToJson(), book.ToJson(), "nothing at all");
            book.Add(Tried(50, 0, "FailMiss", 0.101f)); Equal(1L, book.Main.Attempts, "just past it");
            book.Add(Tried(5, 0, "", 1f)); Equal(2L, book.Main.Attempts, "a clear");
            book.Add(Tried(5, 0, "FailMiss", 0.05f, 1f, false)); Equal(1L, book.Practice.Attempts, "from partway");
            var carried = Tried(5, 0, "FailMiss", 0.05f); carried.Carried = true; book.Add(carried); Equal(3L, book.Main.Attempts, "no-fail let it go on");
            ByRule(() => { book.Add(Tried(50, 0, "FailMiss", 0.25f)); Equal(3L, book.Main.Attempts, "25% asked for"); book.Add(Tried(50, 0, "FailMiss", 0.26f)); Equal(4L, book.Main.Attempts); }, 25);
            ByRule(() => { book.Add(Tried(50, 0, "FailMiss", 0f)); Equal(5L, book.Main.Attempts, "0% asked for"); }, 0);
        }));

        Test("an attempt to clear gets past 10% with over 95% X-Accuracy, or to the end", () => ByRule(() =>
        {
            True(Tried(81, 19, "FailMiss", 0.3f).Attempt, "95.25%");
            True(!Tried(80, 20, "FailMiss", 0.3f).Attempt, "95% is not over 95%");
            True(!Tried(100, 0, "FailMiss", 0.1f).Attempt, "10% is not past 10%");
            foreach (string end in new[] { "FailMiss", "FailOverload", "TooLate" }) True(Tried(10, 0, end, 0.3f).Attempt, "what ended it is not held against it: " + end);
            True(!Tried(0, 0, "FailMiss", 0.3f).Attempt, "nothing hit");
            True(!Tried(100, 0, "FailMiss", 0.9f, 1f, false).Attempt, "from partway");
            True(Tried(1, 99, "", 1f).Attempt, "a clear always is");
            ByRule(() => True(Tried(70, 30, "FailMiss", 0.3f).Attempt, "92.5% of 90%"), 10, 90);
        }));

        Test("only a run on Strict is a clear, or an attempt at one", () => ByRule(() =>
        {
            Run Eased(string end, float reached, float speed = 1f) { var run = Tried(100, 0, end, reached, speed); run.Eased = true; run.Eased = false; return run; }
            var book = new Book();
            book.Add(Eased("", 1f)); book.Add(Eased("FailMiss", 0.5f));
            Tally main = book.Main;
            Equal(2L, main.Attempts, "they are runs"); Near(2, main.Seconds); Equal(2L, main.Presses);
            Equal(0L, main.Clears); Equal(0L, main.PurePerfects); Equal(0L, main.ClearAttempts); Equal(0L, main.Deaths); Equal(0, main.Hits.Count); Equal(null, main.MostCleared);
            book.Add(Eased("", 1f, 0.8f)); book.Add(Eased("", 1f, 1.2f)); book.Add(Tried(100, 0, "", 1f, 0.8f));
            Equal(1L, book.Practice.Clears, "the one on Strict"); Equal(0L, book.Speed.Clears); True(book.Speed.Hits.Count > 0, "practice and speed trials keep every judgement");
            book.Add(Eased("FailMiss", 0.05f)); Equal(2L, main.Attempts, "too short is too short");
        }));

        Test("deaths and judgements are of attempts to clear, time and keys of every run", () => ByRule(() =>
        {
            var book = new Book();
            book.Add(Tried(100, 0, "FailMiss", 0.3f)); book.Add(Tried(10, 90, "FailMiss", 0.9f)); book.Add(Tried(20, 30, "", 1f));
            Tally main = book.Main;
            Equal(3L, main.Attempts); Equal(2L, main.ClearAttempts); Equal(1L, main.Clears); Near(3, main.Seconds); Equal(3L, main.Presses);
            Equal(1L, main.Deaths); Near(0.3, main.Closest); Equal(100, main.Streak); Equal(30L, main.Hits["EarlyPerfect"]);
            Equal("1 1", main.MapsTried + " " + main.MapsCleared, "maps, not runs");
            Equal(1L, main.Maps["m"].Deaths); Equal(2L, main.Maps["m"].ClearAttempts); Near(1, main.Maps["m"].Best);
            book.Add(Tried(10, 90, "FailMiss", 0.9f, 0.8f)); book.Add(Tried(10, 90, "FailMiss", 0.9f, 1.2f));
            foreach (Tally other in new[] { book.Practice, book.Speed }) True(other.Deaths == 1 && other.Hits["EarlyPerfect"] == 90, "all of them at other speeds");
        }));

        Test("perfects are told apart as far as the game tells them apart", () =>
        {
            var hits = new Dictionary<string, long> { ["EarlyPerfect"] = 3, ["PerfectMinus"] = 100, ["XPerfect"] = 7095, ["PerfectPlus"] = 137, ["Perfect"] = 5 };
            string Of(string setting) => string.Join(" ", Perfects.As(hits, setting).OrderBy(h => h.Key, StringComparer.Ordinal).Select(h => h.Key + " " + h.Value));
            Equal("EarlyPerfect 3 Perfect 7337", Of("Default"));
            foreach (string x in new[] { "ShowXPerfect", "ShowXPerfectWithParticle" }) Equal("EarlyPerfect 3 Perfect 242 XPerfect 7095", Of(x));
            Equal("EarlyPerfect 3 Perfect 7100 PerfectMinus 100 PerfectPlus 137", Of("ShowSignedPerfects"));
            foreach (string all in new[] { "ShowXPerfectAndSignedPerfects", "ShowXPerfectWithParticleAndSignedPerfects" }) Equal("EarlyPerfect 3 Perfect 5 PerfectMinus 100 PerfectPlus 137 XPerfect 7095", Of(all));
            Equal(Of("Default"), Of(null), "a game without the setting");
            Near(Tally.Accuracy(hits).Value, Tally.Accuracy(Perfects.As(hits, "Default")).Value);
        });

        Test("every clear is kept with its judgements", () => ByRule(() =>
        {
            var book = new Book();
            Run first = Tried(98, 2, "", 1f);
            book.Add(first); book.Add(Tried(100, 0, "FailMiss", 0.3f)); book.Add(Tried(100, 0, "", 1f)); book.Add(Tried(100, 0, "", 1f, 1.2f)); book.Add(Tried(100, 0, "", 1f, 0.8f));
            List<Clear> log = book.Main.Maps["m"].Log;
            Equal("2 1 0", log.Count + " " + book.Speed.Maps["m"].Log.Count + " " + book.Practice.Maps["m"].Log.Count, "at 100%, sped up, and none of practice");
            Equal("100 2", log[0].Hits.Values.Sum() + " " + log[0].Hits["EarlyPerfect"]); Near(0.995, log[0].XAcc.Value); Equal(first.Start, log[0].At); Near(1.2, book.Speed.Maps["m"].Log[0].Speed);
            Equal("False True", log[0].Pure + " " + log[1].Pure); Equal("True True", log[0].NoMiss + " " + log[1].NoMiss);
            first.Hits["EarlyPerfect"] = 50; Equal(2L, log[0].Hits["EarlyPerfect"], "its own");
            var again = Newtonsoft.Json.JsonConvert.DeserializeObject<Book>(book.ToJson()); Equal(book.ToJson(), again.ToJson(), "saved and read");
            book.Add(again); Equal(4, book.Main.Maps["m"].Log.Count, "two records together");
            True(!Newtonsoft.Json.JsonConvert.SerializeObject(new MapTally()).Contains("Log"), "a map without a clear says nothing of it");
        }));

        Test("keypresses are of every run, practice and speed trials too", () => ByRule(() =>
        {
            var book = new Book();
            book.Add(Tried(100, 0, "FailMiss", 0.3f)); book.Add(Tried(100, 0, "FailMiss", 0.3f, 0.8f)); book.Add(Tried(100, 0, "FailMiss", 0.3f, 1.2f)); book.Add(Tried(5, 0, "FailMiss", 0.5f, 1f, false));
            var fast = Tried(100, 0, "FailMiss", 0.3f, 0.5f); fast.Press("F", 1.1f); fast.Press("F", 1.2f); book.Add(fast);
            Tally keys = book.Keys;
            Equal(7L, keys.Presses); Equal(5L, keys.Keys["D"]); Equal(2L, keys.Keys["F"]);
            Near(7 / book.Seconds, keys.KeysPerSecond, "the average is over the time of every run"); Near(0, new Book().Keys.KeysPerSecond, "nothing played");
            Equal(1L, book.Main.Presses, "the main numbers stay as they are"); True(!book.ToJson().Contains("\"Keys\": {\n    \"Seconds\""), "not saved twice");
        }));

        Test("the keys beside the judgements are of the same runs", () => ByRule(() => InFolder(dir =>
        {
            var book = new Book(); var diary = new Diary();
            Run Keyed(int more, Run run) { for (int i = 0; i < more; i++) run.Press("F", 1.1f + i); return run; }
            // An attempt, one that ended too early, a sloppy one, a clear and practice: each has a key D of its own.
            foreach (Run run in new[] { Keyed(1, Tried(100, 0, "FailMiss", 0.3f)), Keyed(10, Tried(5, 0, "FailMiss", 0.02f)), Keyed(20, Tried(10, 90, "FailMiss", 0.9f)), Keyed(3, Tried(3, 0, "", 1f)), Keyed(40, Tried(100, 0, "FailMiss", 0.3f, 0.8f)) })
                { book.Add(run); diary.Add(run); }
            string Said(Book b) => b.Main.HitPresses + " " + b.Main.ClearPresses + " " + b.Practice.HitPresses;
            Equal("6 4 41", Said(book));
            Equal(Said(book), Said(diary.Sum(Period.Of(Reach.All, Noon))), "by day");
            book.Save(dir); Equal(Said(book), Said(Book.Load(dir)), "saved");
            // A record from before they were kept: as many as there are judgements a key was pressed for.
            File.WriteAllText(Path.Combine(dir, Book.FileName), "{ \"Main\": { \"Keys\": { \"D\": 50 }, \"Hits\": { \"XPerfect\": 9, \"TooEarly\": 2, \"TooLate\": 3, \"FailOverload\": 1 } }, \"Practice\": {}, \"Speed\": {} }");
            Equal("11 0 0", Said(Book.Load(dir)), "older");
        })));

        Test("clears without a miss are counted, pure perfects with them", () => ByRule(() => InFolder(dir =>
        {
            var book = new Book(); var diary = new Diary();
            Run Missed(Run run) { run.Hit("TooEarly"); run.Clear(); return run; }
            Run Lenient(Run run) { run.Eased = true; return run; }
            // Good hits alone, all perfect, a press too early, Lenient, a death far in, and a clear at another speed.
            foreach (Run run in new[] { Tried(30, 5, "", 1f), Tried(30, 0, "", 1f), Missed(Tried(30, 0, "", 0.9f)), Lenient(Tried(30, 0, "", 1f)), Tried(30, 0, "FailMiss", 0.9f), Tried(30, 5, "", 1f, 0.8f) })
                { book.Add(run); diary.Add(run); }
            string Said(Book b) => b.Main.Clears + " " + b.Main.NoMissClears + " " + b.Main.PurePerfects + " " + b.Practice.NoMissClears;
            Equal("3 2 1 1", Said(book));
            Equal(Said(book), Said(diary.Sum(Period.Of(Reach.All, Noon))), "by day");
            book.Save(dir); Equal(Said(book), Said(Book.Load(dir)), "saved");
            // A record from before they were counted: of those, only the pure perfects are known.
            File.WriteAllText(Path.Combine(dir, Book.FileName), "{ \"Main\": { \"Clears\": 7, \"PurePerfects\": 2 }, \"Practice\": {}, \"Speed\": {} }");
            Equal("7 2 2 0", Said(Book.Load(dir)), "older");
        })));

        Test("the difficulty most runs were played on is known for each pitch", () => ByRule(() => InFolder(dir =>
        {
            var book = new Book(); var diary = new Diary();
            void Add(string on, float speed, int times) { for (int i = 0; i < times; i++) { var run = Tried(20, 0, "", 1f, speed); run.Difficulty = on; book.Add(run); diary.Add(run); } }
            Add("Strict", 1.3f, 1); Add("Normal", 0.85f, 2); Add("Strict", 0.85f, 1); Add("Lenient", 0.5f, 1); Add("Strict", 0.5f, 1); Add(null, 0.7f, 1);
            string Said(Book b) => string.Join(" ", b.Practice.ByPitch.Select(p => p.Key + ":" + p.Value.Difficulty)) + " " + b.Practice.Difficulty + " " + b.Speed.Difficulty;
            Equal("50:Strict 70: 85:Normal Strict Strict", Said(book), "as many of both is the stricter one");
            Equal(Said(book), Said(diary.Sum(Period.Of(Reach.All, Noon))), "by day");
            book.Save(dir); Equal(Said(book), Said(Book.Load(dir)), "saved");
        })));

        Test("the judgements of clears are also kept apart", () => ByRule(() => InFolder(dir =>
        {
            var book = new Book(); var diary = new Diary();
            foreach (Run run in new[] { Tried(100, 0, "FailMiss", 0.3f), Tried(3, 1, "", 1f), Tried(2, 0, "", 1f) }) { book.Add(run); diary.Add(run); }
            string Clears(Book b) => string.Join(" ", b.Main.ClearHits.OrderBy(h => h.Key).Select(h => h.Key + h.Value)) + " " + b.Main.ClearPresses;
            Equal("EarlyPerfect1 PerfectPlus2 XPerfect3 2", Clears(book));
            Equal(Clears(book), Clears(diary.Sum(Period.Of(Reach.All, Noon))), "by day");
            Near((5 + 0.75) / 6, Tally.Accuracy(book.Main.ClearHits).Value);
            Equal(null, Tally.Accuracy(new Tally().ClearHits));
            book.Save(dir); Equal(Clears(book), Clears(Book.Load(dir)), "saved");
            // A record from before they were.
            string path = Path.Combine(dir, Book.FileName);
            File.WriteAllText(path, "{ \"Main\": { \"Clears\": 4, \"Hits\": { \"XPerfect\": 9 } }, \"Practice\": {}, \"Speed\": {} }");
            Equal(" 0", Clears(Book.Load(dir)));
        })));

        Test("a practised section counts when it was played without a miss, whatever ended it, and also when all of it was perfect", () => ByRule(() => InFolder(dir =>
        {
            var book = new Book(); var diary = new Diary();
            void Is(long clean, long pure, string why, Run run)
            {
                book.Add(run); diary.Add(run);
                Equal(clean + " " + pure, book.Practice.NoMissSections + " " + book.Practice.PureSections, why);
            }
            Run Part(string end, params string[] more) { var run = Tried(5, 0, end, 0.5f, 1f, false); foreach (string hit in more) run.Hit(hit); return run; }
            Is(1, 1, "all perfect", Part(""));
            Is(2, 2, "a multipress passes, as in a level", Part("", "Multipress"));
            Is(3, 2, "early and late are no misses", Part("", "EarlyPerfect", "VeryLate", "OverPress"));
            Is(3, 2, "one too early is", Part("", "TooEarly"));
            foreach (string end in new[] { "FailMiss", "FailOverload", "TooLate" }) Is(3, 2, "died at once: " + end, Part(end));
            var left = new Run("m", "Title", "Artist", 1f, Noon, false); for (int i = 0; i < 20; i++) left.Hit("XPerfect"); Is(3, 2, "left by the player", left);
            var carried = new Run("m", "Title", "Artist", 1f, Noon, false); carried.Hit("XPerfect"); carried.Carried = true; carried.Clear(); Is(3, 2, "no-fail let it go on", carried);
            var eased = Part(""); eased.Eased = true; Is(3, 2, "not on Strict", eased);
            var auto = new Run("m", "Title", "Artist", 1f, Noon, false); auto.Hit("Auto"); auto.Clear(); Is(3, 2, "it played itself", auto);
            Is(4, 3, "a whole level played slower", Tried(5, 0, "", 1f, 0.8f));
            Equal(1L, book.Practice.Clears, "a section is no clear"); True(book.Practice.Maps["m"].Best == 1f && book.Main.Attempts == 0, "nor a best run");
            Book sum = diary.Sum(Period.Of(Reach.All, Noon));
            Equal("4 3", sum.Practice.NoMissSections + " " + sum.Practice.PureSections, "by day");
            book.Save(dir); Equal(4L, Book.Load(dir).Practice.NoMissSections, "saved");
        })));

        Test("practice is also kept apart by the pitch it was played at", () => ByRule(() => InFolder(dir =>
        {
            var book = new Book(); var diary = new Diary();
            string Of(Tally practice) => string.Join(", ", practice.ByPitch.OrderBy(p => p.Key).Select(p => p.Key + ": " + p.Value.Attempts + " " + p.Value.NoMissSections + " " + p.Value.PureSections));
            Equal(0, book.Practice.ByPitch.Count, "none before anything was practised");
            foreach (Run run in new[] {
                Tried(5, 0, "", 1f, 0.85f), Tried(5, 1, "", 1f, 0.85f), Tried(5, 0, "", 1f, 0.849f),   // the last is 85% too, as the game shows it
                Tried(5, 0, "", 0.5f, 1f, false), Tried(5, 1, "", 0.5f, 1f, false), Tried(5, 0, "FailMiss", 0.5f, 1f, false),
                Tried(5, 0, "", 0.5f, 1.5f, false), Tried(20, 0, "", 1f), Tried(20, 0, "", 1f, 1.2f) })
            { book.Add(run); diary.Add(run); }
            const string all = "85: 3 3 2, 100: 3 2 1, 150: 1 1 1";
            Equal(all, Of(book.Practice), "85% from the start, 100% and 150% from partway");
            Equal(7L, book.Practice.Attempts, "all of them together, as before");
            Equal(0, book.Main.ByPitch.Count + book.Speed.ByPitch.Count, "real attempts and speed trials are not split");
            Equal(3L, book.Practice.ByPitch[85].Presses, "with their keys"); Equal("Title", book.Practice.ByPitch[85].Favourite.Title, "and maps");
            string From(int lowest, int highest) { Tally some = book.Practice.Between(lowest, highest); return some.Attempts + " " + some.NoMissSections + " " + some.Maps.Count + " " + some.Presses; }
            Equal("6 5 1 6 / 3 2 1 3 / 0 0 0 0", From(85, 100) + " / " + From(86, 149) + " / " + From(101, 149), "several pitches together, both ends with them");
            Equal(all, Of(diary.Sum(Period.Of(Reach.Week, Noon)).Practice), "by day");
            Equal("85: 4 4 3, 100: 3 2 1, 150: 1 1 1", Of(book.With(Tried(5, 0, "", 1f, 0.85f), new Edits(), Noon).Practice), "with the run being played");
            Equal(all, Of(book.Practice), "which is not in the record yet");
            book.Save(dir); Equal(all, Of(Book.Load(dir).Practice), "saved");
            string month = diary.Add(Tried(5, 0, "", 1f, 0.7f)); diary.Save(dir, month);
            Equal("70: 1 1 1, " + all, Of(Diary.Load(dir).Sum(Period.Of(Reach.All, Noon)).Practice), "the days too");
            File.WriteAllText(Path.Combine(dir, Book.FileName), "{\"Main\":{},\"Practice\":{\"Attempts\":4,\"ByPitch\":{\"0\":{\"Attempts\":4}}},\"Speed\":{}}");
            Book old = Book.Load(dir); old.Add(Tried(5, 0, "", 1f, 0.9f));
            Equal("5 / 90: 1 1 1", old.Practice.Attempts + " / " + Of(old.Practice), "a record from before goes on");
        })));

        Test("practice on Normal or Lenient counts for everything but the sections", () =>
        {
            foreach (int progress in new[] { 10, 95 }) ByRule(() =>
            {
                var book = new Book();
                Run On(bool strict, Run run) { run.Eased = !strict; return run; }
                string Said(Tally of) => string.Join(" ", of.Attempts, of.Seconds, of.Presses, of.Hits.Values.Sum(), of.Streak, of.XAcc, of.Maps.Count);
                foreach (bool strict in new[] { true, false })
                {
                    var alone = new Book();
                    foreach (Run run in new[] { Tried(20, 1, "", 1f, 0.8f), Tried(20, 1, "", 0.5f, 1f, false), Tried(20, 1, "FailMiss", 0.5f, 1f, false) }) alone.Add(On(strict, run));
                    book.Add(alone);
                    Equal("3 3 3 64 20 " + alone.Practice.XAcc + " 1", Said(alone.Practice), (strict ? "Strict" : "eased") + ", limit " + progress);
                }
                Equal(6L, book.Practice.Attempts, "all of them, limit " + progress);
                Equal(2L, book.Practice.ByPitch[100].NoMissSections, "but only those on Strict are sections");
            }, progress);
        });

        Test("the misses a section ended by are not held against it", () => ByRule(() =>
        {
            // "|": the game's overload bar is empty again.
            string Of(string hits, string end = null)
            {
                var run = new Run("m", "Title", "Artist", 1f, Noon, false);
                for (int i = 0; i < 20; i++) run.Hit("XPerfect");
                foreach (string hit in hits.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries)) if (hit == "|") run.Calm(); else run.Hit(hit);
                if (end == null) run.Clear(); else { run.Hit(end); run.Die(0.5f); run.Calm(); }
                return (run.NoMiss ? "clean" : "missed") + (run.PureSection ? " pure" : "");
            }
            foreach (string end in new[] { "FailMiss", "FailOverload", "TooLate" }) Equal("clean pure", Of("", end), end);
            Equal("clean pure", Of("TooEarly TooEarly TooEarly", "FailOverload"), "three presses too many at once");
            Equal("clean pure", Of("TooEarly XPerfect TooEarly TooEarly", "FailOverload"), "with a good one among them");
            Equal("clean", Of("EarlyPerfect TooEarly TooEarly TooEarly", "FailOverload"), "not all perfect before it");
            Equal("missed", Of("TooEarly | TooEarly TooEarly TooEarly", "FailOverload"), "one long before them");
            Equal("missed", Of("TooEarly | XPerfect", "FailMiss"), "one that did not end it");
            Equal("missed", Of("TooEarly"), "played to its end, nothing is left out");
        }));

        Test("the settings stay, also over a reset, and nonsense in them does no harm", () => InFolder(dir =>
        {
            Settings none = Settings.Load(dir);
            True(none.Progress == 10 && none.Accuracy == 95 && none.Language == "" && !none.ClearsOnly, "as they come");
            none.StepProgress(1); none.StepAccuracy(-1); none.Language = "ko"; none.ClearsOnly = true;
            True(none.Save(dir), "saved");
            new Book().Save(dir); True(Disk.SetAside(dir, Noon) != null, "reset");
            Settings back = Settings.Load(dir);
            True(back.Progress == 11 && back.Accuracy == 94.9 && back.Language == "ko" && back.ClearsOnly, "back");
            for (int i = 0; i < 3; i++) back.StepAccuracy(1);
            True(back.Accuracy == 95.2, "tenths stay tenths"); 
            for (int i = 0; i < 600; i++) { back.StepProgress(1); back.StepAccuracy(1); }
            True(back.Progress == 95 && back.Accuracy == 99.9, "the most");
            for (int i = 0; i < 600; i++) { back.StepProgress(-1); back.StepAccuracy(-1); }
            True(back.Progress == 0 && back.Accuracy == 50, "the least");
            string path = Path.Combine(dir, Settings.FileName);
            File.WriteAllText(path, "{ \"Progress\": 700, \"Accuracy\": -4, \"Language\": null }");
            Settings odd = Settings.Load(dir); True(odd.Progress == 95 && odd.Accuracy == 50 && odd.Language == "", "kept within reason");
            File.WriteAllText(path, "{"); True(Settings.Load(dir).Accuracy >= 50, "unreadable");
        }));

        Test("the limits of an attempt can be typed", () =>
        {
            var typed = new Settings();
            string Of(string progress, string accuracy) { bool a = typed.TypeProgress(progress), b = typed.TypeAccuracy(accuracy); return a + " " + typed.Progress + " " + b + " " + typed.Accuracy.ToString(CultureInfo.InvariantCulture); }
            Equal("True 23 True 97.35", Of("23", "97.35"));
            Equal("True 24 True 96.5", Of(" 23.7 % ", "96,5"), "a percent sign, spaces and a comma are fine");
            Equal("False 24 False 96.5", Of("", "abc"), "what is no number changes nothing");
            Equal("False 24 False 96.5", Of("NaN", "Infinity"));
            Equal("True 95 True 99.9", Of("400", "100"), "the most"); Equal("True 0 True 50", Of("-3", "2"), "the least");
        });

        Test("an attempt can need a tenth of a percent more", () => ByRule(() =>
        {
            Settings.Now.Progress = 10; Settings.Now.TypeAccuracy("97.4");
            // 9 of 10 perfect and one early perfect: 97.5%.
            bool Meant() { var run = Tried(9, 0, "FailMiss", 0.5f); run.Hit("EarlyPerfect"); return run.Attempt; }
            True(Meant(), "97.5% is over 97.4%"); Settings.Now.TypeAccuracy("97.5"); True(!Meant(), "and not over 97.5%");
        }));

        Test("the language is the game's until one is chosen, and English when it is neither", () =>
        {
            var settings = new Settings();
            True(settings.Korean(true) && !settings.Korean(false), "the game's");
            settings.Language = "ko"; True(settings.Korean(false), "Korean");
            settings.Language = "en"; True(!settings.Korean(true), "English");
            settings.Language = "ja"; True(!settings.Korean(true), "one it does not have");
        });

        Test("the shortcut is a key with Ctrl, Alt or Cmd, or a function key", () =>
        {
            var settings = new Settings();
            foreach (string chord in new[] { "Alt+S", "Ctrl+Shift+Alpha1", "Cmd+S", "F5", "Shift+F12" }) { True(settings.ChooseShortcut(chord), chord); Equal(chord, settings.Shortcut); }
            foreach (string chord in new[] { "S", "Shift+S", "F", "", null }) True(!settings.ChooseShortcut(chord), chord ?? "none");
            Equal("Shift+F12", settings.Shortcut, "what it was");
        });

        Test("the made up record adds up", () => ByRule(() =>
        {
            Diary diary = Stats.Dev.Samples.Make(out Book book);
            Tally main = book.Main;
            // As many as https://tuforums.com/profile/25 has: 332 of 256 levels, 87 of them pure perfects, each in its year but for those from before 2024.
            Equal("304+28 83+4 154+8 12408", main.Clears + "+" + book.Speed.Clears + " " + main.PurePerfects + "+" + book.Speed.PurePerfects + " " + main.NoMissClears + "+" + book.Speed.NoMissClears + " " + main.Streak);
            Equal("188 98 46", string.Join(" ", new[] { 2024, 2025, 2026 }.Select(y => diary.Sum(new DateTime(y, 1, 1), new DateTime(y + 1, 1, 1))).Select(b => b.Main.Clears + b.Speed.Clears)));
            long Cleared(Tally of, int m) => of.Maps.TryGetValue("map" + m, out MapTally map) ? map.Clears : 0;
            Equal("", string.Join(", ", Stats.Dev.Samples.Levels.Where((l, m) => l.Clears.Split(',').Length != Cleared(main, m) + Cleared(book.Speed, m)).Select(l => l.Title)), "levels cleared more or less often");
            Equal(256, Stats.Dev.Samples.Levels.Length, "maps cleared");
            List<Clear> Log(Tally of) => of.Maps.Values.SelectMany(m => m.Log).ToList();
            Equal("304 83 154, 28 4 8", string.Join(", ", new[] { main, book.Speed }.Select(Log).Select(l => l.Count + " " + l.Count(c => c.Pure) + " " + l.Count(c => c.NoMiss))), "each clear by itself");
            Equal(main.ClearHits.Values.Sum(), Log(main).Sum(c => c.Hits.Values.Sum()));
            // Put up with 237 for both of them together.
            Dictionary<string, long> signed = main.Maps.Values.Single(m => m.Title.StartsWith("1KXYZ")).Log.Single().Hits;
            Equal(237L, signed["PerfectMinus"] + signed["PerfectPlus"]); True(signed["PerfectMinus"] > 50 && signed["PerfectPlus"] > 50, signed["PerfectMinus"] + " and " + signed["PerfectPlus"]);
            // His clear of HALL, https://tuforums.com/profile/25.
            string[] hard = Stats.Dev.Samples.Levels[0].Clears.Split(' ');
            Equal(string.Join(" ", hard.Skip(3).Take(2).Append(hard[6])), string.Join(" ", new[] { "VeryEarly", "EarlyPerfect", "LatePerfect" }.Select(m => main.Maps["map0"].Log.Single().Hits.TryGetValue(m, out long n) ? n : 0)));
            var others = Stats.Dev.Samples.Judged.Where(j => j.Margin != "XPerfect" && !j.Margin.StartsWith("Perfect")).ToList();
            Equal(string.Join(" ", others), string.Join(" ", others.Select(j => (j.Margin, main.ClearHits[j.Margin] + book.Speed.ClearHits[j.Margin]))), "judgements of the clears");
            Equal(1457771L, main.ClearHits.Values.Sum() + book.Speed.ClearHits.Values.Sum(), "tiles of the clears");
            Equal("16 False", book.Keys.Keys.Count + " " + new[] { main, book.Practice, book.Speed }.Any(t => t.Hits.ContainsKey("Multipress")));
            True(main.XAcc > 0.995f && main.ClearAttempts == main.Attempts && book.Speed.TopSpeed == 2f, main.XAcc + " " + main.ClearAttempts + " " + main.Attempts + " " + book.Speed.TopSpeed);
            MapTally hall = main.Favourite;
            True(hall.Title == "HALL" && hall.Clears == 1 && hall.PurePerfects == 0 && hall.Seconds + book.Practice.Maps["map0"].Seconds is double both && both > 40 * 3600 && both < 65 * 3600, hall.Title + " " + hall.Clears + " " + hall.Seconds / 3600);
            True(main.Deaths > 10000 && main.Deaths < 20000 && hall.Deaths > 200 && hall.Deaths < 400, main.Deaths + " deaths, " + hall.Deaths + " of them in HALL");
            Equal("Hello (BPM) 2021", book.Speed.Favourite.Title, "the map most played sped up");
            True(main.MapsTried > 650 && main.MapsTried < 750 && main.MapsCleared > 200 && main.MapsCleared <= 256 && main.MapsTried == main.Maps.Count, main.MapsCleared + " maps cleared of " + main.MapsTried);
            True(main.Deaths % 10 != 0 && main.Attempts % 10 != 0, main.Deaths + " deaths in " + main.Attempts + " are too round to be true");
            True(book.Seconds > 2150 * 3600 && book.Seconds < 2250 * 3600 && book.Practice.Seconds > book.Seconds * 0.6, book.Practice.Seconds / 3600 + " hours in practice of " + book.Seconds / 3600);
            foreach (Tally tally in new[] { main, book.Practice, book.Speed })
                True(tally.Presses / tally.Seconds is double rate && rate > 12 && rate < 33 && tally.Seconds / tally.Attempts is double each && each > 25 && each < 300, tally.Presses / tally.Seconds + " keys a second, " + tally.Seconds / tally.Attempts + " seconds a run");
            // What a run takes is what its map has, as far as it got.
            for (int m = 0; m < 12; m++)
            {
                var known = Stats.Dev.Samples.Levels[m];
                MapTally map = main.Maps["map" + m];
                double rest = map.Seconds - map.Clears * known.Seconds, each = map.Deaths > 0 ? rest / map.Deaths / known.Seconds : 0.5;
                True(map.Attempts == map.Deaths + map.Clears && each > 0.1 && each < 0.99, map.Title + ": " + map.Deaths + " deaths, at " + each + " of it, " + map.Clears + " clears");
            }
            Equal(book.Seconds, main.Seconds + book.Practice.Seconds + book.Speed.Seconds);
            foreach (Tally tally in new[] { main, book.Practice, book.Speed })
                True(tally.HitPresses / (double)tally.Hits.Values.Sum() is double more && more >= 1 && more < 1.005, tally.HitPresses + " keys for " + tally.Hits.Values.Sum() + " judgements");
            True(main.ClearPresses >= main.ClearHits.Values.Sum(), "and of the clears");
            Equal("2024-01-01 22", book.Since + " " + book.BusiestHour);
            for (DateTime day = new DateTime(2024, 1, 1); day <= DateTime.Today.AddDays(1); day = day.AddDays(1))
                if (diary.At(day) is Book on) True(on.LongestSession < 20 * 3600 && day <= DateTime.Today && on.Hours.All(h => h <= 3600), day + ": " + on.LongestSession / 3600 + ", " + on.Hours.Max());
            double open = Stats.Dev.Samples.Instances(true).Sum(i => i.Seconds) / 3600;
            True(open > (book.Seconds + book.Editor.Seconds) / 3600 && open < 2800, open + " hours the game was open");
            Equal("연습 실전 베타 대회", string.Join(" ", Stats.Dev.Samples.Instances(true).OrderByDescending(i => i.Seconds).Select(i => i.Name)));
            True(Stats.Dev.Samples.Instances(true)[0].Seconds > book.Practice.Seconds, "the instance to practise in was open for as long as was practised");
            var keys = book.Keys;
            True(Math.Abs(keys.Presses - 118e6) < 4e6, keys.Presses + " keypresses");
            True(Math.Abs(keys.KeysPerSecond - 15) < 0.5, keys.KeysPerSecond + " keys a second");
            Equal("E P 2 = 1 Backspace Tab \\ Space RAlt . C Caps LShift Enter RShift", string.Join(" ", keys.Keys.OrderByDescending(k => k.Value).Select(k => k.Key)), "the keys by use");
            True(Math.Abs(keys.Keys["E"] / (double)keys.Presses - 0.1754) < 0.002, "the share of the first");
            Equal("50 Lenient, 60 Lenient, 70 Lenient, 75 Lenient, 80 Normal, 85 Normal, 90 Normal, 95 Strict, 100 Strict", string.Join(", ", book.Practice.ByPitch.Select(p => p.Key + " " + p.Value.Difficulty)));
            True(book.Practice.Presses > keys.Presses * 0.55, book.Practice.Presses + " keypresses in practice, " + main.Presses + " in attempts");
            // Every period has editing and a longest combo of its own.
            Book[] periods = new[] { Reach.Week, Reach.Month, Reach.Year }.Select(r => diary.Sum(Period.Of(r, new DateTime(2026, 6, 17)))).Append(book).ToArray();
            foreach (Func<Book, double> of in new Func<Book, double>[] { b => b.Editor.Seconds, b => b.Editor.TilesPlaced, b => b.Editor.TilesDeleted, b => b.Editor.EventsPlaced, b => b.Editor.EventsDeleted, b => b.Editor.Decorations })
                True(of(periods[0]) > 0 && Enumerable.Range(1, 3).All(i => of(periods[i]) > of(periods[i - 1])), "edited in a week, a month, a year and ever: " + string.Join(", ", periods.Select(of)));
            True(diary.Sum(Period.Of(Reach.Week, DateTime.Today)).Editor.Any && periods[0].Main.Streak > 0 && periods.All(p => p.Main.Streak <= main.Streak && p.Practice.Streak <= 9871), "this week has some, and combos: " + string.Join(", ", periods.Select(p => p.Main.Streak + " " + p.Practice.Streak)));
            True(book.Practice.PureSections > 0 && book.LongestSession < 86400, book.Practice.PureSections + " " + book.LongestSession);
        }));
    }
}
