using System;
using System.Collections.Generic;
using System.Linq;
using Stats.Core;

internal static partial class Program
{
    private static void Editing()
    {
        Test("average XAcc weighs judgements as the game does", () =>
        {
            True(new Tally().XAcc == null, "nothing hit, no accuracy");
            float Of(params (string, long)[] hits)
            {
                var tally = new Tally();
                foreach (var (name, count) in hits) tally.Hits[name] = count;
                return tally.XAcc.Value;
            }
            Near(1, Of(("XPerfect", 5), ("PerfectMinus", 3), ("PerfectPlus", 2)));
            Near(0.75, Of(("EarlyPerfect", 1), ("LatePerfect", 1)));
            Near(0.4, Of(("VeryEarly", 1), ("VeryLate", 1)));
            Near(0.2, Of(("TooEarly", 1)));
            Near(1, Of(("XPerfect", 2), ("TooLate", 1), ("FailMiss", 1), ("FailOverload", 1)), "what ends a run is no part of how it was played");
            True(new Tally { Hits = { ["TooLate"] = 2 } }.XAcc == null, "only ends");
            Near(1, Of(("XPerfect", 1), ("Multipress", 9), ("OverPress", 9)), "extra presses are left out");
            Near((8 + 0.75 + 0.2) / 10, Of(("XPerfect", 8), ("EarlyPerfect", 1), ("TooEarly", 1)));
            True(new Tally { Hits = { ["Multipress"] = 3 } }.XAcc == null, "nothing that is weighed");
        });

        Test("the editor's tiles, events and decorations are counted as they come and go", () =>
        {
            var watch = new EditWatch(); var edits = new Edits(); object level = new();
            var kinds = new Dictionary<string, int>(); int reads = 0;
            void Look(int tiles, int decorations, object of = null, string file = "/a.adofai") =>
                watch.Look(of ?? level, file, tiles, decorations, kinds.Values.Sum(), _ => { reads++; return new Dictionary<string, int>(kinds); }, edits);

            kinds["Twirl"] = 4; Look(100, 7);
            True(edits.TilesPlaced == 0 && edits.EventsPlaced == 0 && edits.Decorations == 0 && edits.Levels.Count == 0, "what an opened level holds was not placed now");
            Look(101, 7); Look(111, 7); Look(108, 7);
            Equal(11L, edits.TilesPlaced, "one, then ten pasted"); Equal(3L, edits.TilesDeleted);
            kinds["Twirl"] = 6; kinds["SetSpeed"] = 1; Look(108, 9);
            Equal(2L, edits.Events["Twirl"]); Equal(3L, edits.EventsPlaced); Equal(2L, edits.Decorations); Equal("Twirl", edits.FavouriteEvent);
            kinds["Twirl"] = 1; Look(108, 4);
            Equal(5L, edits.EventsDeleted); Equal(3L, edits.EventsPlaced); Equal(2L, edits.Decorations);
            int before = reads; for (int i = 0; i < 50; i++) Look(108, 4); Equal(before, reads, "the events are gone through only when their number changes");
            Equal("/a.adofai", string.Join(",", edits.Levels));

            Look(50, 0, new object());
            True(edits.TilesPlaced == 11 && edits.TilesDeleted == 3, "undo and redo put another level in its place");
            watch.Forget(); Look(900, 80);
            True(edits.TilesPlaced == 11 && edits.Decorations == 2, "nor is a level that was loaded");
            Look(901, 80, null, null); Equal(1, edits.Levels.Count, "a level without a file has no name to count"); Equal(12L, edits.TilesPlaced);
        });

        Test("editor work adds up in the record and is there after a restart", () => InFolder(dir =>
        {
            Edits Some(string file) { var e = new Edits { Seconds = 30, TilesPlaced = 5, TilesDeleted = 1, EventsDeleted = 2, Decorations = 3 }; e.Events["Twirl"] = 4; e.Levels.Add(file); return e; }
            var book = new Book();
            True(!new Edits().Any && Some("x").Any && new Edits { Seconds = 1 }.Any, "any work");
            book.Add(Some("a"), Noon); book.Add(Some("a"), Noon); book.Add(Some("b"), Noon);
            True(book.Save(dir), "saved"); book = Book.Load(dir);
            Edits all = book.Editor;
            Near(90, all.Seconds); Equal(15L, all.TilesPlaced); Equal(3L, all.TilesDeleted); Equal(6L, all.EventsDeleted); Equal(9L, all.Decorations); Equal(12L, all.EventsPlaced); Equal(2, all.Levels.Count);
            Equal(0L, book.Main.Attempts); Equal(0, book.Days.Count, "editing is not playing");
        }));

        Test("tracking since: the first thing that counted, also for a record from before the date was kept", () => InFolder(dir =>
        {
            var book = new Book(); Equal(null, book.Since);
            var auto = NewRun(at: Noon.AddDays(-9)); auto.Auto = true; book.Add(auto); Equal(null, book.Since, "autoplay");
            var slow = NewRun(0.5f); slow.Hit("XPerfect"); book.Add(slow); Equal("2026-12-24", book.Since);
            book.Add(new Edits { Seconds = 5 }, Noon.AddDays(3)); book.Add(NewRun(at: Noon.AddDays(4))); Equal("2026-12-24", book.Since);
            var made = new Book(); made.Add(new Edits { Seconds = 5 }, Noon); Equal("2026-12-24", made.Since);
            System.IO.File.WriteAllText(System.IO.Path.Combine(dir, Book.FileName), "{\"Main\":{},\"Practice\":{},\"Speed\":{},\"Editor\":null,\"Days\":[\"2026-12-20\",\"2026-12-02\"]}");
            Book old = Book.Load(dir); Equal("2026-12-02", old.Since); True(old.Editor != null, "no editor part yet");
            Equal("December 24, 2026", Format.Date("2026-12-24", false)); Equal("2026년 12월 24일", Format.Date("2026-12-24", true)); Equal("", Format.Date("rubbish", false)); Equal("", Format.Date(null, true));
        }));
    }
}
