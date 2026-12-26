using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Reflection;
using PrismLib.UI.Toolkit;
using Stats.Core;
using UnityEngine;
using UnityEngine.UIElements;
using static PrismLib.UI.Toolkit.ReelKit;
using static Stats.UI.Words;

namespace Stats.UI
{
    /* The pages, in order. Each takes what it shows out of the record in its constructor: the record goes on
       changing while the pages are up. */
    internal static class Pages
    {
        internal const string Nothing = "Nothing here yet. Play a level, then open this again.";

        /// <summary>What a page without anything says: that nothing was done yet, or not in these days.</summary>
        private static string _nothing;
        private static string None(string yet) => _nothing ?? T(yet);

        internal static List<ReelSection> All(Book life, Diary diary, Period period, DateTime today, List<(string Name, double Seconds)> instances)
        {
            bool all = period.Reach == Reach.All;
            Book book = all ? life : diary.Sum(period);
            _nothing = all ? null : T("Nothing in this period.");
            var pages = new List<ReelSection>
            {
                new TitlePage(book.Seconds, None(Nothing), all ? Format.Date(book.Since, Korean) is string day && day.Length > 0 ? F("Tracking since {0}", day) : "" : period.Name(Korean)),
                new KeysPage(book.Keys),
                Judgement.Shown(book.Main.Hits).Count > 0 ? new JudgementsPage(book.Main, Settings.Now.ClearsOnly, None("No clears yet.")) : (ReelSection)new EmptyPage(Looks.Main, T("Judgements"), None(Nothing)),
                new DeathsPage(book.Main),
                book.Main.Attempts > 0 ? new ClearsPage(book.Main) : (ReelSection)new EmptyPage(Looks.Main, T("Clears"), None(Nothing)),
                book.Main.Favourite != null ? new MapPage(book.Main) : (ReelSection)new EmptyPage(Looks.Main, T("Favorite level"), None(Nothing)),
                book.Seconds > 0 ? OverTime(diary, period, today) : new EmptyPage(Looks.Main, T("Over time"), None(Nothing)),
                book.Seconds > 0 ? When(book, diary, period, today) : new EmptyPage(Looks.Main, T("When you play"), None(Nothing)),
                new TilesPage(Looks.Main, T("Extras"),
                    ("Runs", Format.Count(book.Main.Attempts), Details.Runs), ("Levels played", Format.Count(book.Main.Maps.Count), Details.MapsPlayed),
                    ("Longest perfect combo", Format.Count(book.Main.Streak), Details.Combo), ("Longest session", Format.Time(book.LongestSession, Korean), Details.Session),
                    ("Most days in a row", Format.Count(book.DayStreak), Details.DaysInRow), ("Favorite hour", book.BusiestHour is int hour ? Format.Hour(hour, Korean) : "–", Details.FavouriteHour)),
                book.Practice.Attempts > 0 ? new PracticePage(book.Practice) : (ReelSection)new EmptyPage(Looks.Practice, T("Practice"), None("No runs below 100% pitch or from partway yet.")),
                book.Speed.Attempts > 0 ? Trials(book.Speed) : new EmptyPage(Looks.Speed, T("Speed trials"), None("Nothing played above 100% pitch yet.")),
                Editor(book.Editor, today < period.To),
            };
            // Celestine Client keeps no days.
            if (all && instances.Count > 0) pages.Add(new PlaytimePage(instances));
            pages.Add(new SettingsPage());
            for (int i = 0; i < pages.Count; i++) ((Page)pages[i]).Number = (i + 1).ToString("00") + " / " + pages.Count.ToString("00");
            return pages;
        }

        private static Page OverTime(Diary diary, Period period, DateTime today)
        {
            var steps = period.Steps(diary.First ?? today, today, Korean).Select(s => (Step: s, Book: diary.Sum(s.From, s.To))).Select(s => (s.Step, s.Book.Seconds, s.Book.Main)).ToList();
            var parts = steps.Where(s => s.Main.XAcc.HasValue).Select(s => (double)s.Main.XAcc.Value).DefaultIfEmpty(1).ToList();
            return new GraphsPage(Looks.Main, T("Over time"),
                new Graph(Looks.Main, T("Time played"), T("None yet"), false, Axis.Time(steps.Max(s => s.Seconds)), v => Format.Tick(v, Korean),
                    steps.Select(s => new Graph.Point { Label = s.Step.Label, Name = s.Step.Name, Value = s.Seconds, Said = Format.Time(s.Seconds, Korean) })),
                new Graph(Looks.Main, T("Average XAcc"), T("None yet"), true, Axis.Share(parts.Min(), parts.Max()), v => (v * 100).ToString("0.#", System.Globalization.CultureInfo.InvariantCulture) + "%",
                    steps.Select(s => new Graph.Point { Label = s.Step.Label, Name = s.Step.Name, Value = s.Main.XAcc, Said = Accuracy(s.Main) })));
        }

        private static Page When(Book book, Diary diary, Period period, DateTime today)
        {
            var grid = new YearGrid(period, today, day => diary.At(day)?.Seconds ?? 0);
            string Say(DateTime day) => Format.Date(day, Korean) + " · " + (diary.At(day)?.Seconds is double played && played > 0 ? Format.Time(played, Korean) : T("not played"));
            string days = F(grid.Played == 1 ? "Played on {0} day" : "Played on {0} days", grid.Played), within = period.Reach == Reach.Year ? F("in {0}", period.From.Year) : T("in 12 months");
            return new WhenPage(Looks.Main, T("When you play"),
                new YearView(Looks.Main, grid, Korean ? within + " " + days : days + " " + within, day => period.Reach == Reach.All || day >= period.From && day < period.To, Say),
                ByHour(book));
        }

        internal static Graph ByHour(Book book) => new Graph(Looks.Main, T("Time played by hour of the day"), T("None yet"), false, Axis.Time(book.Hours.Max()), v => Format.Tick(v, Korean),
            book.Hours.Select((s, i) => new Graph.Point { Label = Format.Hour(i, Korean), Name = Format.Hour(i, Korean) + " – " + Format.Hour((i + 1) % 24, Korean), Value = s, Said = Format.Time(s, Korean) }), true);

        internal static string EventName(string kind) => OfGame("editor." + kind) ?? kind;

        internal static string Name(MapTally map) => string.IsNullOrEmpty(map.Title) || map.Title == "?" ? T("Untitled level") : map.Title;

        private static Page Trials(Tally tally) => new TilesPage(Looks.Speed, T("Speed trials"),
            ("Time", Format.Time(tally.Seconds, Korean), Details.SpeedTime), ("Keypresses", Format.Count(tally.Presses), Details.SpeedPresses),
            ("Deaths", Format.Count(tally.Deaths), Details.SpeedDeaths), ("Judgements", Format.Count(Judgement.Shown(tally.Hits).Sum(j => j.Count)), Details.SpeedJudgements), ("Average XAcc", Accuracy(tally), Details.SpeedAccuracy),
            ("Fastest clear", tally.TopSpeed > 0f ? Mathf.RoundToInt(tally.TopSpeed * 100f) + "%" : T("None yet"), Details.SpeedFastest),
            ("Clears", Format.Count(tally.Clears), Details.SpeedClears), ("Pure perfects", Format.Count(tally.PurePerfects), Details.SpeedPure),
            ("Most played level", tally.Favourite is MapTally map ? Name(map) : T("None yet"), Details.SpeedMap));

        internal static string Accuracy(Tally tally) => Accuracy(tally.XAcc);
        internal static string Accuracy(double? of) => of is double part ? (part * 100).ToString("0.00", System.Globalization.CultureInfo.InvariantCulture) + "%" : "–";

        /// <summary>live: these days are still going on.</summary>
        private static Page Editor(Edits edits, bool live)
        {
            if (!edits.Any) return new EmptyPage(Looks.Editor, T("Level editor"), None("Nothing made in the level editor yet."));
            var page = new TilesPage(Looks.Editor, T("Level editor"),
                ("Time editing", Format.Clock(edits.Seconds, Korean), Details.EditTime), ("Levels edited", Format.Count(edits.Levels.Count), Details.EditLevels),
                ("Tiles placed", Format.Count(edits.TilesPlaced), Details.TilesPlaced), ("Tiles deleted", Format.Count(edits.TilesDeleted), Details.TilesDeleted),
                ("Events placed", Format.Count(edits.EventsPlaced), Details.EventsPlaced), ("Events deleted", Format.Count(edits.EventsDeleted), Details.EventsDeleted),
                ("Decorations placed", Format.Count(edits.Decorations), Details.Decorations), ("Favorite event", edits.FavouriteEvent is string kind ? EventName(kind) : T("None yet"), Details.FavouriteEvent));
            double before = edits.Seconds - Game.Recorder.Edited;
            if (live) page.First = () => Format.Clock(before + Game.Recorder.Edited, Korean);
            return page;
        }
    }

    internal abstract class Page : ReelSection
    {
        internal string Number;
        protected readonly string Title;
        protected Headline Heading;
        protected float K, Side, Top;

        protected Page(ReelLook look, string title) { Look = look; Title = title; }

        private readonly List<Press> _clicks = new List<Press>();
        /// <summary>A place to click for these details, behind what is added after it; null when there are none.</summary>
        internal Press Opens(Open open)
        {
            if (open == null) return null;
            var press = new Press(Root, () => StatsScreen.Look(open));
            _clicks.Add(press);
            return press;
        }

        public override void Idle() { foreach (Press press in _clicks) press.Idle(); }

        protected Label Caption(string text, TextAnchor align = TextAnchor.MiddleLeft)
        {
            Label l = Text("Caption", Root, text, align);
            l.style.color = Looks.Quiet;
            return l;
        }

        /// <summary>Shows that much of a bar as long as its track, slid in from the left: nothing is laid out again.</summary>
        internal static void Grow(VisualElement bar, float part) => bar.style.translate = new Translate(UnityEngine.UIElements.Length.Percent((part - 1f) * 100f), 0f);

        /// <summary>How large things are, and the edge they all begin at. The marks of the pager are at the right.</summary>
        protected void Grid(float width, float view)
        {
            K = Scale(width, view);
            Side = Mathf.Max(44f, width * 0.07f);
        }

        /// <summary>The headline; Top is where the rest may start.</summary>
        protected void ArrangeHeading(float width, float view)
        {
            Grid(width, view);
            Top = Heading.Arrange(Side, Mathf.Max(view * 0.07f, TopBar.Bottom(width, view)), width - Side * 2f, Mathf.Min(view * 0.085f, 64f * K));
        }

        /// <summary>A line of text from the left edge.</summary>
        protected void Line(Label text, float size, float centerY, float width) => Set(text, size, Side + width * 0.5f, centerY, width, size * 1.4f);
        protected void BigLine(Label text, float size, float centerY, float width) => Set(text, size, Side + width * 0.5f - Big.Margin(text.text) * size, centerY, width, size * 1.4f);
    }

    /// <summary>The mod's name, and the hours.</summary>
    internal sealed class TitlePage : Page
    {
        private readonly double _seconds;
        private readonly string _none, _days;
        private Press _open;
        private Aura _light;
        private VisualElement _clip, _line, _arrow;
        private Label _word, _name, _time, _under, _since, _version;
        private float _size, _wordRatio = float.NaN, _nameRatio = float.NaN, _timeRatio = float.NaN, _underRatio = float.NaN, _sinceRatio = float.NaN;

        /// <summary>days: what the numbers are of.</summary>
        internal TitlePage(double seconds, string none, string days) : base(Looks.Main, "Stats") { _seconds = seconds; _none = none; _days = days; }
        private bool Any => _seconds > 0;
        public override float Length => 0.9f;

        protected override void Create()
        {
            _clip = Box("Word", Root);
            _clip.style.overflow = Overflow.Hidden;
            _word = Big.Text("Text", _clip, T("STATS"));
            _name = Big.Text("Name", Root, StatsScreen.Player(), TextAnchor.MiddleRight);
            // It is the player's own text, which may look like a tag.
            _name.enableRichText = false;
            _line = Box("Rule", Root, Looks.Rule);
            _line.style.transformOrigin = new TransformOrigin(0f, UnityEngine.UIElements.Length.Percent(50f));
            _open = Opens(Any ? Details.Played : null);
            _light = new Aura(Root, Format.Clock(_seconds, Korean), _open, _ => Look.Accent);
            _time = Big.Text("Time", Root, Format.Clock(_seconds, Korean));
            _time.style.color = Look.Accent;
            _under = Caption(!Any ? _none : T("played in levels"));
            _since = Caption(_days);
            _version = Caption("v" + Main.Version, TextAnchor.MiddleRight);
            _arrow = Box("Arrow", Root);
            _arrow.generateVisualContent += context =>
            {
                Painter2D pen = context.painter2D;
                pen.strokeColor = Looks.Quiet;
                pen.lineWidth = 1.5f;
                pen.BeginPath();
                pen.MoveTo(new Vector2(4f, 9f)); pen.LineTo(new Vector2(13f, 18f)); pen.LineTo(new Vector2(22f, 9f));
                pen.Stroke();
            };
        }

        protected override void Arrange(float width, float view)
        {
            Grid(width, view);
            float inner = width - Side * 2f, y = view * 0.17f;
            _size = Fit(_word, ref _wordRatio, view * 0.3f, inner);
            float high = _size * 1.2f;
            Place(_clip, (width - Headline.Slack) * 0.5f, y + high * 0.5f, inner + Headline.Slack, high);
            Set(_word, _size, Headline.Slack + inner * 0.5f - Big.Margin(_word.text) * _size, high * 0.5f, inner, high);
            // On the ground the word stands on, in what it leaves of the line.
            float ground = y + high * 0.5f + Big.Middle * _size, left = inner - _wordRatio * _size - 48f * K, called = Fit(_name, ref _nameRatio, Mathf.Max(18f, 40f * K), left);
            Set(_name, called, width - Side - left * 0.5f, ground - Big.Middle * called, left, called * 1.4f);
            y += high + 8f;
            Place(_line, width * 0.5f, y, inner, 1f);
            float size = Fit(_time, ref _timeRatio, view * 0.12f, inner), small = Fit(_under, ref _underRatio, Mathf.Max(15f, 23f * K), inner), since = Fit(_since, ref _sinceRatio, Mathf.Max(14f, 19f * K), inner);
            y += 28f * K + size * 0.6f;
            BigLine(_time, size, y, inner);
            _open?.Arrange(Side + _timeRatio * size * 0.5f, y, _timeRatio * size, size * 0.9f);
            _light.Arrange(_time, Side, y, size, inner);
            // Without a time its place is the text's.
            if (Any) y += size * 0.62f + small * 0.9f; else y += (small - size) * 0.6f;
            Line(_under, small, y, inner);
            Line(_since, since, y + small * 0.7f + since * 0.9f, inner);
            float foot = view - 36f;
            Set(_version, Mathf.Max(13f, 16f * K), width - Side - inner * 0.23f, foot, inner * 0.46f, 30f);
            Place(_arrow, width * 0.5f, foot, 26f, 26f);
        }

        public override void Pose(float t)
        {
            float rise = Motion.In(t, 0f);
            Move(_word, 0f, (1f - rise) * _size);
            Motion.Rise(_name, t, 3f);
            Size(_line, rise, 1f);
            string time = Format.Clock(_seconds * OutExpo(Part(t, 0.05f, 0.8f)), Korean);
            if (_time.text != time) _time.text = time;
            Motion.Rise(_time, t, 2f);
            if (!Any) _time.style.opacity = 0f;
            _light.Pose(Part(t, 0.85f, 0.05f));
            Motion.Rise(_under, t, 4f);
            Motion.Rise(_since, t, 5f);
            _version.style.opacity = _arrow.style.opacity = Motion.In(t, 7f);
        }
    }

    /// <summary>Every key counted, on a keyboard that lights up.</summary>
    internal sealed class KeysPage : Page
    {
        private readonly long _total;
        private readonly Dictionary<string, long> _keys;
        private readonly string _favourite, _average;
        private TypedNumber _number;
        private KeyboardHeat _keyboard;
        private Facts _facts;

        internal KeysPage(Tally tally) : base(Looks.Main, T("Keypresses"))
        {
            _total = tally.Presses;
            _keys = new Dictionary<string, long>(tally.Keys);
            _average = tally.KeysPerSecond > 0 ? tally.KeysPerSecond.ToString("0.0", CultureInfo.InvariantCulture) : "–";
            var most = tally.Keys.OrderByDescending(k => k.Value).FirstOrDefault();
            _favourite = most.Key != null ? most.Key + " · " + Format.Count(most.Value) : "–";
        }
        public override float Length => Mathf.Max(_number.Length, 0.05f + KeyboardHeat.Length);

        protected override void Create()
        {
            Heading = new Headline(Root, Title, Number);
            Press open = Opens(_total > 0 ? Details.Presses : null);
            _number = new TypedNumber(Root, _total, Color.white, Look.Accent) { Press = open };
            _keyboard = new KeyboardHeat(Root, Look, _keys);
            _facts = new Facts(this, (T("Favorite key"), _favourite, Details.FavouriteKey), (T("Average KPS"), _average, Details.KeysPerSecond), (T("Keys used"), Format.Count(_keys.Count), Details.KeysUsed));
        }

        protected override void Arrange(float width, float view)
        {
            ArrangeHeading(width, view);
            float left = view - Top, inner = width - Side * 2f;
            _number.Arrange(Side, Top + left * 0.13f, left * 0.18f, inner);
            _keyboard.Arrange(Side, Top + left * 0.54f, inner, left * 0.54f);
            _facts.Arrange(Side, inner, Top + left * 0.9f, Mathf.Min(30f * K, left * 0.055f));
        }

        public override void Pose(float t)
        {
            Heading.Pose(t);
            _number.Pose(t);
            _keyboard.Pose(Mathf.Max(0f, t - 0.05f));
            _facts.Pose(t, 6f);
        }

        public override void Idle() { base.Idle(); _keyboard.Idle(); }
    }

    internal static class Judgement
    {
        internal struct Kind { public string Margin, Name; public Color Tint; public bool Rainbow; public long Count; public double? Weight; }

        /// <summary>In the game's own order, words and colours, those that were ever hit.</summary>
        internal static List<Kind> Shown(Dictionary<string, long> hits)
        {
            var kinds = new List<Kind>();
            var shown = As(hits);
            foreach (string name in Known)
                if (shown.TryGetValue(name, out long count) && count > 0)
                    kinds.Add(new Kind { Margin = name, Name = Said(name), Tint = Tint(name), Rainbow = name == "XPerfect", Count = count, Weight = Tally.Weight(name) });
            return kinds;
        }

        /// <summary>With the perfects told apart as far as the player has the game do it.</summary>
        internal static Dictionary<string, long> As(Dictionary<string, long> hits) => Perfects.As(hits, Setting);
        // Not in every version of the game.
        private static readonly PropertyInfo Text = typeof(Persistence).GetProperty("hitMarginPerfectText");
        private static string Setting => Text?.GetValue(null)?.ToString();
        // Its word for XPerfect over the planets is the one for Perfect in Korean, told apart by its colour; its result screen has one of its own.
        private static string Said(string name) => (name == "XPerfect" ? OfGame("status.results.xPerfect") : null) ?? OfGame("HitMargin." + name) ?? name;
        // The game has no Perfect of its own since it tells three apart.
        private static Color Tint(string name) => Enum.TryParse(name, out HitMargin margin) || Enum.TryParse("PerfectMinus", out margin) ? RDConstants.data.hitMarginColoursUI.SelectByHitMargin(margin) : Color.white;

        /// <summary>The count of each, also of what was never hit, so that each always has the same place.</summary>
        internal static (long Count, Color Tint, float Wide)[] Line(Dictionary<string, long> hits)
        {
            string setting = Setting;
            var shown = Perfects.As(hits, setting);
            // From before the game told them apart there is one count.
            bool exact = Perfects.Exact(setting), signed = Perfects.Signed(setting), one = !exact && !signed || hits.ContainsKey("Perfect") && !hits.ContainsKey("XPerfect");
            return new[] { "TooEarly", "VeryEarly", "EarlyPerfect" }.Concat(one ? new[] { "Perfect" } : !signed ? new[] { "Perfect", "XPerfect" } : new[] { "PerfectMinus", exact ? "XPerfect" : "Perfect", "PerfectPlus" })
                .Concat(new[] { "LatePerfect", "VeryLate" })
                // Nearly all of them are of one kind.
                .Select(name => (shown.TryGetValue(name, out long n) ? n : 0, Tint(name), name == "XPerfect" || name == "Perfect" && !exact ? 2.1f : name.StartsWith("Perfect") ? 1.6f : name.Contains("Perfect") ? 1.2f : 1f)).ToArray();
        }

        // Not here: tiles the game hits by itself (Auto, Midspin), tiles passed over after a death, and what ends a run (Run.Ends).
        private static readonly string[] Known =
        {
            "TooEarly", "VeryEarly", "EarlyPerfect", "PerfectMinus", "Perfect", "XPerfect", "PerfectPlus", "LatePerfect", "VeryLate",
            "Multipress", "OverPress",
        };
    }

    /// <summary>The game's word for XPerfect is white with a soft rainbow for an edge, from the top down.</summary>
    internal static class Rainbow
    {
        private static readonly Color[] Stops = { Soft(0xF7, 0x4F, 0x4F), Soft(0xFF, 0x89, 0xC7), Soft(0xB9, 0x94, 0xFF), Soft(0x8B, 0xAD, 0xFF), Soft(0x00, 0x84, 0xFF) };
        private static Color Soft(byte r, byte g, byte b) => Color.Lerp(Color.white, new Color32(r, g, b, 255), 0.4f);

        private static Color At(float part)
        {
            float at = Mathf.Clamp01(part) * (Stops.Length - 1);
            int i = Mathf.Min((int)at, Stops.Length - 2);
            return Color.Lerp(Stops[i], Stops[i + 1], at - i);
        }

        /// <summary>Where the copies that make the edge are, for a text of size one.</summary>
        internal static Vector2 Off(int copy) => new Vector2(Mathf.Cos(copy * Mathf.PI / 4f), Mathf.Sin(copy * Mathf.PI / 4f)) * 0.04f;

        internal static Label[] Behind(VisualElement parent, string text)
        {
            var copies = new Label[8];
            for (int i = 0; i < copies.Length; i++)
            {
                copies[i] = Text("Rim", parent, text, TextAnchor.MiddleLeft);
                // Its colour is in its corners.
                copies[i].usageHints = UsageHints.DynamicTransform;
                copies[i].PostProcessTextVertices = glyphs =>
                {
                    foreach (TextElement.Glyph glyph in glyphs)
                    {
                        var corners = glyph.vertices;
                        float top = corners.Min(v => v.position.y), high = corners.Max(v => v.position.y) - top;
                        for (int n = 0; n < corners.Length; n++)
                        {
                            Vertex corner = corners[n];
                            corner.tint = At(high > 0f ? (corner.position.y - top) / high : 0f);
                            corners[n] = corner;
                        }
                    }
                };
            }
            return copies;
        }

        internal static void Across(MeshGenerationContext context) =>
            Backlight.Net(context, null, Stops.Length - 1, 1, context.visualElement.contentRect, (at, part) => (Vector2.zero, At(part.x)));
    }

    /// <summary>The accuracy, and a row for each judgement. Not how many there were: that is nearly the count of keys.</summary>
    internal sealed class JudgementsPage : Page
    {
        private sealed class Row { public Press Press; public long Count; public Label Name, Number, Share; public Label[] Rim; public VisualElement Track, Bar; public float NameRatio = float.NaN; }
        private readonly List<Judgement.Kind> _kinds;
        private readonly List<Row> _rows = new List<Row>();
        private readonly long _total, _most, _presses;
        private readonly string _accuracy, _none;
        private readonly bool _clears;
        private AccuracyNumber _number;
        private Label _caption;
        private Choices _of;
        private float _ratio = float.NaN;

        /// <summary>clears: of the runs that were cleared alone. none: said when there are none of those.</summary>
        internal JudgementsPage(Tally tally, bool clears, string none) : base(Looks.Main, T("Judgements"))
        {
            var hits = clears ? tally.ClearHits : tally.Hits;
            _clears = clears;
            _none = none;
            _kinds = Judgement.Shown(hits);
            _total = _kinds.Sum(k => k.Count);
            _most = _kinds.Select(k => k.Count).DefaultIfEmpty(1).Max();
            _accuracy = Pages.Accuracy(Tally.Accuracy(hits));
            _presses = clears ? tally.ClearPresses : tally.HitPresses;
        }
        public override float Length => _number?.Length ?? 0.6f;

        protected override void Create()
        {
            Heading = new Headline(Root, Title, Number);
            Press open = Opens(_kinds.Count > 0 ? Details.Accuracy : null);
            if (_kinds.Count > 0) _number = new AccuracyNumber(Root, _accuracy, _kinds) { Press = open };
            _caption = Caption(_number == null ? _none : T("Average XAcc") + " · " + T("Keypresses") + " " + Format.Count(_presses));
            _of = new Choices(Root, _clears ? 1 : 0, i => { Settings.Now.ClearsOnly = i == 1; StatsScreen.Again(); }, T("Real attempts"), T("Clears only"));
            foreach (Judgement.Kind kind in _kinds)
            {
                var row = new Row { Press = Opens(Details.Of(kind.Margin, kind.Name)), Count = kind.Count, Track = Box("Track", Root, Look.Surface) };
                row.Track.style.overflow = Overflow.Hidden;
                row.Bar = Fill(Box("Bar", row.Track, kind.Rainbow ? Color.clear : kind.Tint));
                if (kind.Rainbow) row.Bar.generateVisualContent += Rainbow.Across;
                row.Rim = kind.Rainbow ? Rainbow.Behind(Root, kind.Name) : new Label[0];
                row.Name = Text("Name", Root, kind.Name, TextAnchor.MiddleLeft);
                row.Name.style.color = kind.Tint;
                row.Number = Text("Count", Root, Format.Count(kind.Count), TextAnchor.MiddleRight);
                row.Number.style.unityFontStyleAndWeight = FontStyle.Bold;
                row.Share = Text("Share", Root, Format.Percent(kind.Count / (float)_total), TextAnchor.MiddleRight);
                row.Share.style.color = Looks.Quiet;
                _rows.Add(row);
            }
        }

        protected override void Arrange(float width, float view)
        {
            ArrangeHeading(width, view);
            float left = view - Top, inner = width - Side * 2f;
            // The choice is at the right of the number; in a narrow window both get smaller.
            float choice = Mathf.Min(Mathf.Max(14f, 20f * K), inner * 0.55f / _of.Width);
            _of.Arrange(width - Side, Top + left * 0.13f, choice);
            float size = _number?.Arrange(Side, Top + left * 0.13f, left * 0.18f, inner - _of.Width * choice) ?? 0f;
            float small = Fit(_caption, ref _ratio, Mathf.Max(14f, 22f * K), size > 0f ? inner : inner - _of.Width * choice), y = Top + left * 0.13f + (size > 0f ? size * 0.6f + small * 0.7f : 0f);
            Line(_caption, small, y, inner);
            y += small * 1.6f;
            float each = Mathf.Min((view * 0.95f - y) / _rows.Count, 60f * K), text = Mathf.Clamp(each * 0.55f, 11f, 24f * K), bar = Mathf.Clamp(each * 0.16f, 2f, 6f);
            foreach (Row row in _rows)
            {
                float middle = y + each * 0.5f;
                float name = Fit(row.Name, ref row.NameRatio, text, inner * 0.21f);
                Set(row.Name, name, Side + inner * 0.11f, middle, inner * 0.22f, each);
                for (int i = 0; i < row.Rim.Length; i++) Set(row.Rim[i], name, Side + inner * 0.11f + Rainbow.Off(i).x * name, middle + Rainbow.Off(i).y * name, inner * 0.22f, each);
                Place(row.Track, Side + inner * 0.46f, middle, inner * 0.46f, bar);
                Set(row.Number, text, Side + inner * 0.79f, middle, inner * 0.18f, each);
                Set(row.Share, text * 0.85f, Side + inner * 0.945f, middle, inner * 0.11f, each);
                row.Press.Arrange(Side + inner * 0.5f, middle, inner, each * 0.74f);
                y += each;
            }
        }

        public override void Pose(float t)
        {
            Heading.Pose(t);
            _number?.Pose(t);
            Motion.Rise(_caption, t, 3f);
            _of.Pose(t, 3f);
            for (int i = 0; i < _rows.Count; i++)
            {
                Row row = _rows[i];
                // As it moves the accuracy.
                float done = AccuracyNumber.Done(t, i), shown = Mathf.Clamp01(done * 2f);
                row.Name.style.opacity = row.Number.style.opacity = row.Share.style.opacity = row.Track.style.opacity = shown;
                foreach (Label rim in row.Rim) rim.style.opacity = shown;
                Grow(row.Bar, row.Count / (float)_most * done);
                string count = Format.Count((long)Math.Round(row.Count * (double)done));
                if (row.Number.text != count) row.Number.text = count;
            }
        }

        public override void Idle() { base.Idle(); _of.Idle(); }
    }

    /// <summary>One number, in the colour of a miss.</summary>
    internal sealed class DeathsPage : Page
    {
        private readonly long _deaths;
        private readonly (string, string, Open) _closest, _deadliest;
        private BigNumber _number;
        private Facts _facts;

        internal DeathsPage(Tally tally) : base(Looks.Deaths, T("Deaths in real attempts"))
        {
            _deaths = tally.Deaths;
            _closest = (T("Closest call"), tally.Closest > 0f ? Format.Percent(tally.Closest) : "–", Details.Closest);
            MapTally map = tally.Deadliest;
            _deadliest = (T("Deadliest level"), map != null ? Pages.Name(map) + " · " + Deaths(map.Deaths) : "–", Details.Deadliest);
        }
        public override float Length => _number.Length;

        protected override void Create()
        {
            Heading = new Headline(Root, Title, Number);
            Press open = Opens(_deaths > 0 ? Details.Deaths : null);
            _number = _deaths > 0 ? new BrokenNumber(Root, _deaths, Look.Accent) : (BigNumber)new TypedNumber(Root, 0, Look.Accent, Look.Accent);
            _number.Press = open;
            _facts = _deaths > 0 ? new Facts(this, _closest, _deadliest) : new Facts(this, (T("Deaths"), T("Not a single one"), null));
        }

        protected override void Arrange(float width, float view)
        {
            ArrangeHeading(width, view);
            float left = view - Top, inner = width - Side * 2f;
            _number.Arrange(Side, Top + left * 0.38f, left * 0.5f, inner);
            _facts.Arrange(Side, inner, Top + left * 0.86f, 30f * K);
        }

        public override void Pose(float t)
        {
            Heading.Pose(t);
            _number.Pose(t);
            _facts.Pose(t, 6f);
        }
    }

    /// <summary>The two counts side by side, each one there is; words for one there is none of.</summary>
    internal sealed class ClearsPage : Page
    {
        private readonly (long Count, string Name, Color Ink, Color Glow)[] _of;
        private readonly (string, string, Open) _attempts, _rate, _clean, _most;
        private const float Between = 0.22f;
        private readonly LitNumber[] _numbers = new LitNumber[2];
        private readonly Label[] _names = new Label[2], _none = new Label[2];
        private readonly float[] _ratios = { float.NaN, float.NaN }, _noneRatios = { float.NaN, float.NaN }, _starts = new float[2];
        private Facts _facts;

        internal ClearsPage(Tally tally) : base(Looks.Main, T("Clears"))
        {
            _of = new[] { (tally.Clears, T("Clears"), Looks.Silver, Looks.SilverLight), (tally.PurePerfects, T("Pure perfects"), Looks.Pure.Accent, Looks.GoldLight) };
            _attempts = (T("Levels attempted"), Format.Count(tally.MapsTried), Details.Attempted);
            _rate = (T("Level clear rate"), tally.MapsTried > 0 ? Format.Percent(tally.MapsCleared / (float)tally.MapsTried) : "–", Details.Cleared);
            _clean = (T("No-miss clears"), Format.Count(tally.NoMissClears), Details.NoMiss);
            MapTally map = tally.MostCleared;
            _most = (T("Most cleared level"), map != null ? Pages.Name(map) + " · " + Clears(map.Clears) : "–", Details.MostCleared);
        }
        public override float Length => Mathf.Max(0.8f, Enumerable.Range(0, 2).Max(i => _numbers[i] != null ? _starts[i] + _numbers[i].Length : 0f));

        protected override void Create()
        {
            Heading = new Headline(Root, Title, Number);
            bool any = _of[0].Count > 0;
            Backlight fog = null;
            Press[] open = _of.Select((of, i) => Opens(of.Count == 0 ? null : i == 0 ? Details.Clears : Details.Pure)).ToArray();
            // Without a clear there are only the words, and how often it was tried.
            for (int i = 0; i < (any ? 2 : 1); i++)
            {
                if (_of[i].Count > 0) _numbers[i] = new LitNumber(Root, fog = fog ?? new Backlight(Root), _of[i].Count, _of[i].Ink, _of[i].Glow) { Press = open[i] };
                else { _none[i] = Big.Text("None", Root, any ? T("None yet") : T("No clears yet")); _none[i].style.color = Looks.Quiet; }
                if (any) _names[i] = Caption(_of[i].Name);
            }
            // The second strikes after the first.
            if (_numbers[0] != null) _starts[1] = _numbers[0].Impact + Between - LitNumber.First;
            _facts = any ? new Facts(this, _attempts, _rate, _clean, _most) : new Facts(this, _attempts);
        }

        protected override void Arrange(float width, float view)
        {
            ArrangeHeading(width, view);
            float left = view - Top, inner = width - Side * 2f;
            float room = inner * 0.43f, y = Top + left * 0.38f, size = left * 0.36f;
            // Both as large as the longer one can be.
            foreach (LitNumber n in _numbers) if (n != null) size = n.Arrange(Side, y, size, room);
            for (int i = 0; i < 2; i++)
            {
                float x = Side + i * inner * 0.5f;
                _numbers[i]?.Arrange(x, y, size, room);
                if (_none[i] != null)
                {
                    float none = Fit(_none[i], ref _noneRatios[i], left * 0.12f, room);
                    Set(_none[i], none, x + room * 0.5f - Big.Margin(_none[i].text) * none, y, room, none * 1.4f);
                }
                if (_names[i] == null) continue;
                float name = Fit(_names[i], ref _ratios[i], Mathf.Max(14f, 26f * K), room);
                Set(_names[i], name, x + room * 0.5f, y + size * 0.58f + name * 0.8f, room, name * 1.4f);
            }
            _facts.Arrange(Side, inner, Top + left * 0.86f, 30f * K);
        }

        public override void Pose(float t)
        {
            Heading.Pose(t);
            for (int i = 0; i < 2; i++)
            {
                float own = t - _starts[i], after = _numbers[i] != null ? own - _numbers[i].Impact : own;
                _numbers[i]?.Pose(own);
                if (_none[i] != null) Motion.Rise(_none[i], after, 2f);
                if (_names[i] != null) Motion.Rise(_names[i], after, 1f, 26f);
            }
            _facts.Pose(_numbers[0] != null ? t - _numbers[0].Impact : t, 4f);
        }

        public override void Idle() { base.Idle(); foreach (LitNumber number in _numbers) number?.Idle(); }
    }

    /// <summary>The map with the most time in it.</summary>
    internal sealed class MapPage : Page
    {
        private readonly string _map, _style, _by;
        private readonly (string, string, Open)[] _values;
        private readonly byte[] _frame;
        private Banner _banner;
        private Press _open;
        private Aura _light;
        private Label _name, _artist;
        private Facts _facts;
        private float _nameRatio = float.NaN, _ratio = float.NaN;

        internal MapPage(Tally tally) : base(Looks.Main, T("Favorite level"))
        {
            MapTally map = tally.Favourite;
            _map = Pages.Name(map);
            _style = map.Style;
            _frame = StatsScreen.Frame(tally.Maps.First(m => m.Value == map).Key);
            _by = map.Artist ?? "";
            _values = new[]
            {
                (T("Time"), Format.Time(map.Seconds, Korean), Details.MapTime), (T("Real attempt count"), Format.Count(map.ClearAttempts), Details.MapAttempts), (T("Clears"), Format.Count(map.Clears), Details.MapClears),
                (T("Pure perfects"), Format.Count(map.PurePerfects), Details.MapPure), (T("Best run"), map.Best > 0f ? Format.Percent(map.Best) : "–", Details.MapBest),
            };
        }
        public override float Length => 1.4f;

        // White is what the game writes a name in.
        private bool Ours => _style?.Contains("<color") != true;

        /// <summary>A name its level gives no colours runs through ours, from its first letter to its last.</summary>
        private void Blend(Label text)
        {
            Color from = Look.Accent, to = Looks.Practice.Accent;
            // Its colour is in its corners.
            text.usageHints = UsageHints.DynamicTransform;
            text.PostProcessTextVertices = glyphs =>
            {
                float left = float.MaxValue, right = float.MinValue;
                foreach (TextElement.Glyph glyph in glyphs)
                    foreach (Vertex corner in glyph.vertices) { left = Mathf.Min(left, corner.position.x); right = Mathf.Max(right, corner.position.x); }
                foreach (TextElement.Glyph glyph in glyphs)
                {
                    var corners = glyph.vertices;
                    for (int n = 0; n < corners.Length; n++)
                    {
                        Vertex corner = corners[n];
                        corner.tint = Color.Lerp(from, to, (corner.position.x - left) / Mathf.Max(1f, right - left));
                        corners[n] = corner;
                    }
                }
            };
        }

        protected override void Create()
        {
            _banner = new Banner(Root, _frame);
            Heading = new Headline(Root, Title, Number);
            _open = Opens(Details.MapTime);
            _light = new Aura(Root, _map, _open, part => Ours ? Color.Lerp(Look.Accent, Looks.Practice.Accent, part) : Looks.Lining);
            _name = Big.Text("Name", Root, _style ?? _map);
            _name.enableRichText = _style != null;
            if (Ours) Blend(_name);
            _name.style.overflow = Overflow.Hidden;
            _name.style.textOverflow = TextOverflow.Ellipsis;
            _artist = Caption(_by);
            _facts = new Facts(this, _values);
        }

        protected override void Arrange(float width, float view)
        {
            ArrangeHeading(width, view);
            float left = view - Top, inner = width - Side * 2f, y = Top + left * 0.36f;
            float size = Mathf.Max(Fit(_name, ref _nameRatio, left * 0.26f, inner), 22f), small = Fit(_artist, ref _ratio, Mathf.Max(15f, 28f * K), inner);
            Set(_name, size, Side + inner * 0.5f - Big.Margin(_map) * size, y, inner, size * 1.4f);
            float wide = Mathf.Min(_nameRatio * size, inner);
            _open.Arrange(Side + wide * 0.5f, y, wide, size * 0.9f);
            _light.Arrange(_name, Side, y, size, wide);
            Line(_artist, small, y + size * 0.6f + small * 0.9f, inner);
            _facts.Arrange(Side, inner, Top + left * 0.86f, 30f * K);
        }

        public override void Pose(float t)
        {
            Heading.Pose(t);
            _banner.Pose(t);
            _light.Pose(Motion.Rise(_name, t, 1f, 28f));
            Motion.Rise(_artist, t, 3f);
            _facts.Pose(t, 5f);
        }
    }

    /// <summary>Two graphs, one over the other.</summary>
    internal sealed class GraphsPage : Page
    {
        private const float Later = 0.08f;
        private readonly Graph[] _graphs;

        internal GraphsPage(ReelLook look, string title, params Graph[] graphs) : base(look, title) { _graphs = graphs; }
        public override float Length => Graph.Length + Later;

        protected override void Create()
        {
            Heading = new Headline(Root, Title, Number);
            foreach (Graph graph in _graphs) graph.Create(Root);
        }

        protected override void Arrange(float width, float view)
        {
            ArrangeHeading(width, view);
            float gap = 22f * K, high = (view * 0.97f - Top - gap * _graphs.Length) / _graphs.Length;
            for (int i = 0; i < _graphs.Length; i++) _graphs[i].Arrange(Side, Top + gap + i * (high + gap), width - Side * 2f, high, K);
        }

        public override void Pose(float t)
        {
            Heading.Pose(t);
            for (int i = 0; i < _graphs.Length; i++) _graphs[i].Pose(Mathf.Max(0f, t - i * Later));
        }

        public override void Idle() { foreach (Graph graph in _graphs) graph.Idle(); }
    }

    /// <summary>A year of days, and the hours of the day under it.</summary>
    internal sealed class WhenPage : Page
    {
        private const float Later = 0.1f;
        private readonly YearView _year;
        private readonly Graph _hours;

        internal WhenPage(ReelLook look, string title, YearView year, Graph hours) : base(look, title) { _year = year; _hours = hours; }
        public override float Length => Graph.Length + Later;

        protected override void Create()
        {
            Heading = new Headline(Root, Title, Number);
            _hours.Create(Root);
            // Over it, for its tags.
            _year.Create(Root);
        }

        protected override void Arrange(float width, float view)
        {
            ArrangeHeading(width, view);
            float gap = 22f * K, top = Top + gap, room = view * 0.97f - top, year = _year.Arrange(Side, top, width - Side * 2f, room * 0.58f, K);
            _hours.Arrange(Side, top + year + gap, width - Side * 2f, room - year - gap, K);
        }

        public override void Pose(float t)
        {
            Heading.Pose(t);
            _year.Pose(t);
            _hours.Pose(Mathf.Max(0f, t - Later));
        }

        public override void Idle() { _year.Idle(); _hours.Idle(); }
    }

    /// <summary>Numbers on cards.</summary>
    internal sealed class TilesPage : Page
    {
        private readonly (string Caption, string Value, Open Open)[] _values;
        private Card[] _tiles;
        private float _next;
        /// <summary>The first card's value, when it goes on while the page is open.</summary>
        internal Func<string> First;

        internal TilesPage(ReelLook look, string title, params (string, string, Open)[] values) : base(look, title) { _values = values; }
        public override float Length => 0.8f;

        protected override void Create()
        {
            Heading = new Headline(Root, Title, Number);
            _tiles = _values.Select(v => new Card(Root, Look, v.Value, v.Caption, v.Open)).ToArray();
            if (First != null) _tiles[0].Counts();
        }

        protected override void Arrange(float width, float view)
        {
            ArrangeHeading(width, view);
            float y = Top + 24f * K, gap = Mathf.Max(6f, 10f * K);
            int across = width > view * 1.05f ? _tiles.Length == 10 ? 5 : _tiles.Length == 8 ? 4 : 3 : 2, down = (_tiles.Length + across - 1) / across;
            float wide = (width - Side * 2f - gap * (across - 1)) / across, high = (view * 0.93f - y - gap * (down - 1)) / down;
            for (int i = 0; i < _tiles.Length; i++)
                _tiles[i].Arrange(Side + i % across * (wide + gap), y + i / across * (high + gap), wide, high, 60f * K, Mathf.Max(14f, 19f * K), 34f * K);
        }

        public override void Pose(float t)
        {
            Heading.Pose(t);
            for (int i = 0; i < _tiles.Length; i++) _tiles[i].Pose(t, 2f + i);
        }

        public override void Idle()
        {
            foreach (Card tile in _tiles) tile.Idle();
            if (First == null || Time.unscaledTime < _next) return;
            _next = Time.unscaledTime + 0.25f;
            _tiles[0].Value = First();
        }
    }

    /// <summary>A kind of run there is none of.</summary>
    internal sealed class EmptyPage : Page
    {
        private readonly string _none;
        private Label _text;
        private float _ratio = float.NaN;

        internal EmptyPage(ReelLook look, string title, string none) : base(look, title) { _none = none; }
        public override float Length => 0.6f;

        protected override void Create()
        {
            Heading = new Headline(Root, Title, Number);
            _text = Caption(_none);
        }

        protected override void Arrange(float width, float view)
        {
            ArrangeHeading(width, view);
            float inner = width - Side * 2f, size = Fit(_text, ref _ratio, Mathf.Max(16f, 30f * K), inner);
            Line(_text, size, Top + 28f * K + size * 0.7f, inner);
        }

        public override void Pose(float t)
        {
            Heading.Pose(t);
            Motion.Rise(_text, t, 2f);
        }
    }

    /// <summary>How long each instance was open, from Celestine Client.</summary>
    internal sealed class PlaytimePage : Page
    {
        private const int Most = 7;
        private sealed class Row { public double Seconds; public string Name; public Label Left, Right; public VisualElement Track, Bar; public float LeftRatio = float.NaN; }
        private readonly List<Row> _rows;
        private double _most;
        private float _posed, _next;

        internal PlaytimePage(List<(string Name, double Seconds)> instances) : base(Looks.Main, T("Playtime by instance"))
        {
            _rows = instances.Take(instances.Count > Most ? Most - 1 : Most).Select(i => new Row { Name = i.Name, Seconds = i.Seconds }).ToList();
            if (instances.Count > Most) _rows.Add(new Row { Name = F("{0} more", instances.Count - _rows.Count), Seconds = instances.Skip(_rows.Count).Sum(i => i.Seconds) });
            _most = Math.Max(1, _rows.Max(r => r.Seconds));
        }
        public override float Length => 1f;

        protected override void Create()
        {
            Heading = new Headline(Root, Title, Number);
            foreach (Row row in _rows)
            {
                row.Track = Box("Track", Root, Look.Surface);
                row.Track.style.overflow = Overflow.Hidden;
                row.Bar = Fill(Box("Bar", row.Track, Look.Accent));
                row.Left = Text("Name", Root, row.Name, TextAnchor.LowerLeft);
                row.Left.style.unityFontStyleAndWeight = FontStyle.Bold;
                row.Right = Text("Time", Root, Format.Time(row.Seconds, Korean), TextAnchor.LowerRight);
            }
        }

        protected override void Arrange(float width, float view)
        {
            ArrangeHeading(width, view);
            float inner = width - Side * 2f, y = Top + 32f * K;
            float each = Mathf.Min((view * 0.94f - y) / _rows.Count, 130f * K), text = Mathf.Min(each * 0.34f, 32f * K), bar = Mathf.Clamp(each * 0.1f, 2f, 8f);
            foreach (Row row in _rows)
            {
                Set(row.Left, Fit(row.Left, ref row.LeftRatio, text, inner * 0.7f), Side + inner * 0.36f, y + text * 0.7f, inner * 0.72f, text * 1.4f);
                Set(row.Right, text, width - Side - inner * 0.14f, y + text * 0.7f, inner * 0.28f, text * 1.4f);
                Place(row.Track, width * 0.5f, y + text * 1.5f + bar * 0.5f, inner, bar);
                y += each;
            }
        }

        public override void Pose(float t)
        {
            _posed = t;
            Heading.Pose(t);
            for (int i = 0; i < _rows.Count; i++)
            {
                Row row = _rows[i];
                float shown = Motion.In(t, 2f + i), grown = OutExpo(Part(t, (2f + i) * Motion.Next, 0.7f));
                row.Left.style.opacity = row.Right.style.opacity = row.Track.style.opacity = shown;
                Grow(row.Bar, (float)(row.Seconds / _most) * grown);
                string time = Format.Time(row.Seconds * grown, Korean);
                if (row.Right.text != time) row.Right.text = time;
            }
        }

        // The instance being played goes on: Celestine Client writes it down every 5 seconds.
        public override void Idle()
        {
            if (_posed < Length || Time.unscaledTime < _next) return;
            _next = Time.unscaledTime + 5f;
            bool changed = false;
            foreach (var (name, seconds) in StatsScreen.Playtimes())
            {
                Row row = _rows.Find(r => r.Name == name);
                if (row == null || row.Seconds == seconds) continue;
                row.Seconds = seconds;
                changed = true;
            }
            if (!changed) return;
            _most = Math.Max(1, _rows.Max(r => r.Seconds));
            Pose(_posed);
        }
    }

    /// <summary>What the player can change, who made this, and what 7th Beat Games asks every mod to say.</summary>
    internal sealed class SettingsPage : Page
    {
        private const string Link = "https://github.com/PrismMods/Stats";
        private static readonly string[] Languages = { "", "en", "ko" };
        private sealed class Line { public Label Text; public float Ratio = float.NaN; public bool Head; public VisualElement Rule; }
        // A row of the settings: its name, and what stands at the right of it.
        private Label[] _names;
        private NumberField[] _values;
        private readonly float[] _ratios = { float.NaN, float.NaN, float.NaN, float.NaN, float.NaN };
        private Choices[] _less, _more;
        // _reload: null where the mod loader cannot do it.
        private Choices _language, _keys, _reload, _link;
        private Label _new;
        private VisualElement _both;
        private List<Line> _lines;

        internal SettingsPage() : base(Looks.Main, T("Settings")) { }
        public override float Length => 0.9f;

        protected override void Create()
        {
            Heading = new Headline(Root, Title, Number);
            _names = new[] { "Counted run: progress", "Real attempt: X-Accuracy", "Language", "Shortcut", "Reload Stats" }.Take(Main.Reload != null ? 5 : 4).Select(n => Text("Name", Root, T(n), TextAnchor.MiddleLeft)).ToArray();
            _values = new[]
            {
                new NumberField(Root, T("over {0}%"), "95.55", () => Settings.Now.Progress.ToString(CultureInfo.InvariantCulture), text => { if (Settings.Now.TypeProgress(text)) Game.Recorder.SaveSettings(); }),
                new NumberField(Root, T("over {0}%"), "95.55", () => Settings.Now.Accuracy.ToString(CultureInfo.InvariantCulture), text => { if (Settings.Now.TypeAccuracy(text)) Game.Recorder.SaveSettings(); }),
            };
            _less = new[] { new Choices(Root, -1, _ => Step(0, -1), "–"), new Choices(Root, -1, _ => Step(1, -1), "–") };
            _more = new[] { new Choices(Root, -1, _ => Step(0, 1), "+"), new Choices(Root, -1, _ => Step(1, 1), "+") };
            _new = Caption(T("For new runs"));
            _both = Box("Both", Root, Looks.Quiet);
            _language = new Choices(Root, Math.Max(0, Array.IndexOf(Languages, Settings.Now.Language)), i => { Settings.Now.Language = Languages[i]; StatsScreen.Again(); }, T("Same as the game"), "English", "한국어");
            _keys = new Choices(Root, StatsScreen.Recording ? 0 : -1, _ => StatsScreen.StartRecording(), StatsScreen.Recording ? T("Press a key with Ctrl, Alt or Cmd") : Main.Shortcut.Shown);
            // Once this click is over: a reload takes the window away.
            if (Main.Reload != null) _reload = new Choices(Root, -1, _ => { if (Main.Reload() is string why) StatsScreen.Again(why); }, T("Reload"));
            _link = new Choices(Root, -1, _ => Application.OpenURL(Link), "GitHub");
            _lines = new List<Line>();
            Add("Credits", F("Stats {0}, made by PrismMods with PrismLib and Harmony. GPL-3.0.", Main.Version), T("A Dance of Fire and Ice is a game by 7th Beat Games."));
            Add("Notes", T("This mod is unofficial. It is not made by or affiliated with 7th Beat Games."), T("Mods and mod loaders can crash the game or make it unstable."),
                T("After the game updates, delete your mod loader. Install it again once your mods support the new version."));
        }

        private void Add(string head, params string[] lines)
        {
            _lines.Add(new Line { Head = true, Text = Text("Head", Root, T(head), TextAnchor.MiddleLeft), Rule = Box("Rule", Root, Looks.Rule) });
            foreach (string line in lines) _lines.Add(new Line { Text = Caption(line) });
        }

        private void Step(int which, int way)
        {
            // From what is typed there, if it is not taken yet.
            _values[which].Leave();
            if (which == 0) Settings.Now.StepProgress(way); else Settings.Now.StepAccuracy(way);
            Game.Recorder.SaveSettings();
            _values[which].Say();
        }

        protected override void Arrange(float width, float view)
        {
            ArrangeHeading(width, view);
            const float row = 1.55f, gap = 0.7f, head = 1.4f;
            float inner = width - Side * 2f, right = width - Side, need = row * _names.Length + _lines.Sum(l => l.Head ? gap + head : 1f);
            float each = Mathf.Min((view * 0.97f - Top - 12f * K) / need, 38f * K), font = Mathf.Clamp(each * 0.6f, 11f, 24f), y = Top + 12f * K;
            float value = Mathf.Max(_values[0].Width, _values[1].Width) + 0.6f, wide = _less[0].Width + value + _more[0].Width;
            // The setting's name gets what its choices leave.
            float ask = Mathf.Min(font, inner * 0.62f / Mathf.Max(wide, Mathf.Max(_language.Width, _keys.Width)));
            for (int i = 0; i < _names.Length; i++)
            {
                Choices own = i == 2 ? _language : i == 3 ? _keys : _reload;
                float middle = y + each * row * 0.5f, room = inner - (i < 2 ? wide : own.Width) * ask - font;
                Set(_names[i], Fit(_names[i], ref _ratios[i], font, room), Side + room * 0.5f, middle, room, each * row);
                if (i >= 2) own.Arrange(right, middle, ask);
                else
                {
                    _more[i].Arrange(right, middle, ask);
                    _values[i].Arrange(right - (_more[i].Width - 0.3f + _values[i].Width) * ask, middle, ask);
                    _less[i].Arrange(right - (_more[i].Width + value) * ask, middle, ask);
                }
                y += each * row;
            }
            // Beside the names of the first two, behind a line that holds them together.
            float brace = Side + Mathf.Max(Measure(_names[0], _names[0].text), Measure(_names[1], _names[1].text)) * font + font * 0.8f, after = brace + font * 0.6f, free = right - wide * ask - font - after;
            _new.style.display = free > Measure(_new, _new.text) * font * 0.8f ? DisplayStyle.Flex : DisplayStyle.None;
            _both.style.display = _new.style.display;
            Place(_both, brace, Top + 12f * K + each * row, 1f, each * row + font * 0.6f);
            Set(_new, font * 0.8f, after + free * 0.5f, Top + 12f * K + each * row, free, each);
            foreach (Line line in _lines)
            {
                if (line.Head) { Place(line.Rule, width * 0.5f, y + each * gap * 0.5f, inner, 1f); y += each * gap; }
                float high = line.Head ? each * head : each;
                Set(line.Text, Fit(line.Text, ref line.Ratio, line.Head ? font : font * 0.85f, inner), Side + inner * 0.5f, y + high * 0.5f, inner, high);
                if (line == _lines[0]) _link.Arrange(right, y + high * 0.5f, font * 0.85f);
                y += high;
            }
        }

        public override void Pose(float t)
        {
            Heading.Pose(t);
            for (int i = 0; i < 2; i++)
            {
                _less[i].Pose(t, 1f + i);
                _more[i].Pose(t, 1f + i);
                _values[i].Pose(t, 1f + i);
            }
            for (int i = 0; i < _names.Length; i++) Motion.Rise(_names[i], t, 1f + i);
            Motion.Rise(_new, t, 2f);
            Motion.Rise(_both, t, 2f);
            _language.Pose(t, 3f);
            _keys.Pose(t, 4f);
            _reload?.Pose(t, 5f);
            _link.Pose(t, 4f);
            for (int i = 0; i < _lines.Count; i++)
            {
                Motion.Rise(_lines[i].Text, t, 4f + i);
                if (_lines[i].Head) _lines[i].Rule.style.opacity = Motion.In(t, 4f + i);
            }
        }

        public override void Idle()
        {
            foreach (Choices c in _less) c.Idle();
            foreach (Choices c in _more) c.Idle();
            foreach (NumberField n in _values) n.Idle();
            _language.Idle();
            _keys.Idle(); _reload?.Idle();
            _link.Idle();
        }
    }
}
