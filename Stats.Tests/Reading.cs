using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Stats.Core;

internal static partial class Program
{
    private static void Put(string path, string text)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path));
        File.WriteAllText(path, text);
    }

    private static void Reading()
    {
        Test("playtime per instance comes from Celestine Client's record", () => InFolder(game =>
        {
            Equal(0, Instances.Read(game).Count, "no record");
            string dir = Path.Combine(game, ".celestine-playtime");
            Put(Path.Combine(dir, "totals.json"),
                "{\"instances\":{\"26397875\":{\"seconds\":50,\"last\":null},\"steam\":{\"seconds\":7200},\"9\":{\"seconds\":3}},\"direct\":0,\"folded\":[\"26397875.steam.100.7\"]}");
            Put(Path.Combine(dir, "26397875.steam.100.7"), "..........");   // already in the totals
            Put(Path.Combine(dir, "26397875.steam.200.8"), "....");         // running now
            Put(Path.Combine(dir, "21638462.direct.300.9"), "..");
            Put(Path.Combine(dir, "junk"), "......"); Put(Path.Combine(dir, "a.b.c.d"), "......");
            Put(Path.Combine(game, ".celestine-instances", "21638462", "label"), "1.16.0 r88\n");
            Put(Path.Combine(game, ".celestine-version", "state.json"), "{\"build\":\"26397875\",\"label\":\"3.4.0 r150\"}");
            Equal("Steam 7200, 3.4.0 r150 70, 1.16.0 r88 10, Build 9 3", string.Join(", ", Instances.Read(game).Select(i => i.Name + " " + i.Seconds)));
            Put(Path.Combine(dir, "totals.json"), "{ broken");
            Equal(2, Instances.Read(game).Count, "the running sessions still show");
            foreach (string odd in new[] { "{\"folded\":[{}]}", "{\"instances\":{\"9\":{\"seconds\":\"soon\"}}}" })
            {
                Put(Path.Combine(dir, "totals.json"), odd);
                Equal(0, Instances.Read(game).Count, "a record nobody can make sense of is none");
            }
        }));

        Test("a chart without a song name goes by its folder", () =>
        {
            foreach (var (path, title) in new[] { ("/maps/My Song/main.adofai", "My Song"), ("/maps/My Song/Level.adofai", "My Song"), ("/maps/Night Walk - Someone/Night Walk.adofai", "Night Walk - Someone"), ("main.adofai", "main"), ("", ""), (null, "") })
                Equal(title, Chart.FileTitle(path), path);
        });

        Test("a chart is the same map wherever its file is, and another one when a tile differs", () =>
        {
            var angles = new List<float> { 0f, 90f, 180.5f };
            string key = Chart.Key("Author", "Artist", "Song", angles, null);
            Equal(key, Chart.Key("Author", "Artist", "Song", new List<float>(angles), null));
            True(key != Chart.Key("Author", "Artist", "Song", new List<float> { 0f, 90f, 180f }, null), "one angle");
            True(Chart.Key("ab", "c", "", null, "RRL") != Chart.Key("a", "bc", "", null, "RRL"), "fields do not run together");
            Equal((string)null, Chart.Key(null, "", null, null, null));
        });

        Test("titles lose their formatting", () =>
        {
            Equal("Song Name (Hard)", Chart.Plain("<color=#ff0000><b>Song</b></color>\nName  (Hard) "));
            Equal("a < b > c", Chart.Plain("a < b > c"));
            Equal("", Chart.Plain(null));
        });

        Test("a level's name keeps the look its author gave it", () =>
        {
            string Of(string song, string artist = null) => Chart.Styled(artist == null ? song : artist + " - " + song, song) ?? "none";
            Equal("<color=#FF5A5A>Song</color> Name (Hard)", Of("<color=#ff5a5a><b>Song</b></color>\nName  (Hard) "), "one line, and as bold as the rest");
            Equal("<color=#FF5A5A>A</color><color=#EEAACC>B</color> C", Of("<COLOR=\"#ff5a5a\">A</color><color=#eac>B</color> C"), "however it is written");
            Equal("<color=#FF8080>REX</color>", Of("REX</color>", "<color=#ff8080>Camellia"), "a colour that began at the artist");
            Equal("WYSI <size=50%>(When You See It)</size>", Of("WYSI <size=50>(When You See It)</size> "));
            Equal("<color=#FFA500><i>Go</i></color>", Of("<color=orange><i>Go</i></color>"));
            foreach (string song in new[] { null, "", "Song", "a < b > c", "<b>Song</b>", "<color=>Song</color>", "<color=#12>Song</color>", "Song</size>" }) Equal("none", Of(song), song ?? "null");
            Equal("none", Of("HALL</color>", "<color=#00000000>Frums"), "hidden, as the level shows it in its own way");
            Equal("none", Of("1KARUGA</size>", "<size=1>BilliumMoto"), "all of it as small");
            string dark = Of("<color=#202077>C</color>");
            int Part(int at) => Convert.ToInt32(dark.Substring(dark.IndexOf('#') + at, 2), 16);
            True(Part(5) > Part(1) + 40 && Part(1) > 0x50, dark + " is still blue, and can be read on a dark page");
            foreach (string song in new[] { "<color=#202077>C</color><color=#252585>I</color>  <size=20>x</size>", "I <3 <color=#fff>U</color>" }) Equal(Chart.Plain(song), Chart.Plain(Of(song)), "the same letters");
        });

        Test("a level's frame has a file of its own, whatever its key", () =>
        {
            Equal(Path.Combine("d", "frames", "C__0af3.jpg"), Disk.Frame("d", "C::0af3"));
            Equal("1-X.jpg", Path.GetFileName(Disk.Frame("d", "1-X")));
            string of = Path.GetFileName(Disk.Frame("d", "/a b/" + new string('x', 400) + "/main.adofai"));
            True(of.Length < 130 && of.EndsWith("main_adofai.jpg"), of);
        });

        Test("a frame from half-way in is taken once; until then one from where a run ended", () =>
        {
            var frames = new Frames();
            Equal("True False True False False", string.Join(" ", frames.Wants("a", false), frames.Wants("a", false), frames.Wants("a", true), frames.Wants("a", true), frames.Wants("a", false)));
            Equal(true, frames.Wants("b", true));
            Equal(false, frames.Wants(null, true) || frames.Wants(Run.Unsaved, true));
        });

        Test("a map's look is kept with its name", () =>
        {
            var tally = new Tally();
            var run = new Run("m", "REX", "A", 1f, new DateTime(2026, 1, 1)) { Style = "<color=#FF8080>REX</color>" }; run.Tick(5f);
            tally.Add(run);
            var sum = new Tally(); sum.Add(tally);
            Equal("<color=#FF8080>REX</color>", sum.Favourite.Style);
            True(Newtonsoft.Json.JsonConvert.SerializeObject(sum).Contains("Style") && !Newtonsoft.Json.JsonConvert.SerializeObject(new MapTally()).Contains("Style"), "written when there is one");
        });

        Test("numbers and times are short and grouped", () =>
        {
            Equal("0", Format.Count(0)); Equal("1,234,567", Format.Count(1234567)); Equal("987,654,321", Format.Count(987654321));
            Equal("59 s", Format.Time(59.9, false)); Equal("42초", Format.Time(42, true)); Equal("1 m", Format.Time(60, false)); Equal("45 m", Format.Time(45 * 60, false));
            Equal("9 h 40 m", Format.Time(9 * 3600 + 40 * 60, false)); Equal("1,817 h", Format.Time(1817 * 3600 + 1800, false));
            Equal("9시간 40분", Format.Time(9 * 3600 + 40 * 60, true)); Equal("45분", Format.Time(45 * 60, true)); Equal("1,817시간", Format.Time(1817 * 3600, true));
            Equal("12 AM", Format.Hour(0, false)); Equal("12 PM", Format.Hour(12, false)); Equal("9 PM", Format.Hour(21, false));
            Equal("오전 12시", Format.Hour(0, true)); Equal("오후 9시", Format.Hour(21, true));
            Equal("97.3%", Format.Percent(0.9734f)); Equal("98.0%", Format.Percent(0.98f)); Equal("100%", Format.Percent(1f)); Equal("99.9%", Format.Percent(0.9999f)); Equal("0%", Format.Percent(0f)); Equal("<0.1%", Format.Percent(0.0009f)); Equal("0.1%", Format.Percent(0.001f));
        });
    }
}
