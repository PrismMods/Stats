using System;
using System.Collections.Generic;
using System.Linq;
using PrismLib.UI.Toolkit;
using Stats.Core;
using UnityEngine;
using UnityEngine.UIElements;
using static PrismLib.UI.Toolkit.ReelKit;

namespace Stats.UI
{
    /// <summary>A place on a page that does something when it is clicked: it lights up a little under the pointer.</summary>
    internal sealed class Press
    {
        /// <summary>Lights what is there instead of a box behind it, given how much; null for the box.</summary>
        internal Action<float> Glow;
        private readonly VisualElement _box;
        private readonly Action _do;
        private float _lit;

        internal Press(VisualElement parent, Action act)
        {
            _box = Box("Press", parent);
            Round(_box, Looks.Corner);
            _do = act;
        }

        /// <summary>By its middle, as large as what is on it: it reaches a little further by itself.</summary>
        internal void Arrange(float centerX, float centerY, float width, float height)
        {
            float more = Mathf.Min(14f, height * 0.3f);
            Place(_box, centerX, centerY, width + more * 2f, height + more);
        }

        internal bool Lit { get; private set; }

        internal void Idle()
        {
            Lit = Over && _box.ContainsPoint(_box.WorldToLocal(Pointer));
            float was = _lit;
            _lit = Mathf.Lerp(_lit, Lit ? 1f : 0f, Follow(Glow == null ? 30f : 14f));
            if (!Lit && _lit < 0.002f) _lit = 0f;
            if (Glow == null) _box.style.backgroundColor = Alpha(Color.white, 0.07f * _lit);
            else if (_lit != was) Glow(_lit);
            if (Lit && StatsScreen.Clicked()) _do();
        }
    }

    /// <summary>One number in full: its value, how it came about, and what it is made of. Over the pages, until its heading is clicked.</summary>
    internal sealed class DetailPage : Page
    {
        private readonly Detail _of;
        private Label _value, _under, _list;
        private VisualElement _sign;
        private Press _back;
        // One for each list, that has it chosen.
        private Choices[] _lists;
        private Ranks _ranks;
        private float _valueRatio = float.NaN, _underRatio = float.NaN, _t;

        /// <summary>Which of its lists is shown.</summary>
        internal int List { get; private set; }

        internal DetailPage(Detail of, int list) : base(of.Look, of.Title)
        {
            _of = of;
            // These have names that the runs at 100% have as well.
            string part = of.Look.Accent == Looks.Practice.Accent ? Words.T("Practice") : of.Look.Accent == Looks.Speed.Accent ? Words.T("Speed trials") : "";
            if (part.Length > 0 && of.Title.IndexOf(part, System.StringComparison.OrdinalIgnoreCase) < 0) of.Under = of.Under.Length > 0 ? part + " · " + of.Under : part;
            List = Mathf.Clamp(list, 0, Mathf.Max(0, of.Lists.Count - 1));
        }
        public override float Length => Graph.Length;

        protected override void Create()
        {
            _back = new Press(Root, StatsScreen.Back);
            _sign = Box("Back", Root);
            _sign.generateVisualContent += context =>
            {
                Vector2 half = _sign.contentRect.size * 0.5f, reach = new Vector2(half.x * 0.45f, half.y * 0.8f);
                Painter2D pen = context.painter2D;
                pen.strokeColor = Color.white;
                pen.lineWidth = Mathf.Max(2f, half.y * 0.16f);
                pen.BeginPath();
                pen.MoveTo(half + new Vector2(reach.x, -reach.y)); pen.LineTo(half - new Vector2(reach.x, 0f)); pen.LineTo(half + reach);
                pen.Stroke();
            };
            Heading = new Headline(Root, Title, "");
            _value = Big.Text("Value", Root, _of.Value);
            _value.style.color = Look.Accent;
            _value.style.overflow = Overflow.Hidden;
            _value.style.textOverflow = TextOverflow.Ellipsis;
            _under = Caption(_of.Under);
            _of.Graph?.Create(Root);
            if (_of.Lists.Count == 0) return;
            if (_of.Lists.Count == 1)
            {
                // As the title of the graph beside it.
                _list = Text("List", Root, _of.Lists[0].Name, TextAnchor.MiddleLeft);
                _list.style.unityFontStyleAndWeight = FontStyle.Bold;
            }
            else _lists = _of.Lists.Select((_, i) => new Choices(Root, i, Choose, _of.Lists.Select(l => l.Name).ToArray()) { Shown = i == List }).ToArray();
            _ranks = new Ranks(Root, Look);
            _ranks.Show(_of.Lists[List].Rows);
        }

        private void Choose(int list)
        {
            _lists[List].Shown = false;
            _lists[List = list].Shown = true;
            _ranks.Show(_of.Lists[list].Rows);
        }

        protected override void Arrange(float width, float view)
        {
            ArrangeHeading(width, view);
            float sign = Heading.Size * 0.55f, reach = sign * 0.9f;
            Place(_sign, Side - reach, Heading.Middle, sign, sign);
            _back.Arrange(Side - reach * 1.4f + (Heading.Wide + reach * 1.4f) * 0.5f, Heading.Middle, Heading.Wide + reach * 1.4f, Heading.Size * 1.1f);
            float left = view - Top, inner = width - Side * 2f, y = Top + left * 0.12f;
            float size = Mathf.Max(Fit(_value, ref _valueRatio, left * 0.15f, inner), 22f), small = Fit(_under, ref _underRatio, Mathf.Max(14f, 22f * K), inner);
            Set(_value, size, Side + inner * 0.5f - Big.Margin(_of.Value) * size, y, inner, size * 1.4f);
            y += size * 0.6f;
            if (_of.Under.Length > 0) { Line(_under, small, y + small * 0.7f, inner); y += small * 1.5f; }
            y += 26f * K;
            float bottom = view * 0.955f, unit = Mathf.Clamp(18f * K, 13f, 24f);
            Rect graph = new Rect(Side, y, inner, bottom - y), list = graph;
            if (_ranks != null && _of.Graph != null)
            {
                // Beside each other, or in a narrow window the list under the graph.
                if (width > view * 1.05f) { graph.width = inner * 0.53f; list.xMin = Side + inner * 0.59f; }
                else { graph.height = (bottom - y) * 0.42f; list.yMin = graph.yMax + 20f * K; }
            }
            _of.Graph?.Arrange(graph.x, graph.y, graph.width, graph.height, K);
            if (_ranks == null) return;
            if (_list != null) Set(_list, unit * 1.15f, list.center.x, list.y + unit * 0.8f, list.width, unit * 1.6f);
            if (_lists != null)
                foreach (Choices one in _lists)
                {
                    float font = Mathf.Min(unit * 1.1f, list.width / one.Width);
                    one.Arrange(list.x + (one.Width - Choices.Inset * 2f) * font, list.y + unit * 0.8f, font);
                }
            float head = unit * Graph.Head;
            _ranks.Arrange(list.x, list.y + head, list.width, list.height - head, K);
        }

        public override void Pose(float t)
        {
            Heading.Pose(t);
            _sign.style.opacity = Motion.In(t, 0f);
            Motion.Rise(_value, t, 1f, 28f);
            Motion.Rise(_under, t, 2f);
            _of.Graph?.Pose(Mathf.Max(0f, t - 0.05f));
            if (_list != null) _list.style.opacity = Motion.In(t, 3f);
            if (_lists != null) foreach (Choices one in _lists) one.Pose(t, 3f);
            _ranks?.Pose(t);
        }

        public override void Idle()
        {
            base.Idle();
            // On a picture of the page there is nothing to go back to.
            _sign.style.display = Share.Busy ? DisplayStyle.None : DisplayStyle.Flex;
            _of.Graph?.Idle();
            if (_lists != null) _lists[List].Idle();
            _ranks?.Idle();
            _back.Idle();
            Size(_sign, _back.Lit ? 1.15f : 1f, _back.Lit ? 1.15f : 1f);
        }
    }

    /// <summary>Rows with a bar each, the longest first; the wheel and the arrow keys go through them. Only as many as are seen exist.</summary>
    internal sealed class Ranks
    {
        private const int Most = 24;
        // Rows to a notch of the wheel. On its own a slow one, of which a Mac sends a tenth, still goes one on; a trackpad's come frame by frame.
        private const float Notch = 1.5f, Apart = 0.05f;
        private sealed class Line { public VisualElement Box, Track, Bar; public Label Name, Said, Note; public Label[] Hits; public int Row = -1; }
        private static readonly Func<float> Wheel = () => Input.mouseScrollDelta.y;
        private static readonly Func<int> Steps = () => (Input.GetKeyDown(KeyCode.DownArrow) ? 1 : 0) - (Input.GetKeyDown(KeyCode.UpArrow) ? 1 : 0) + (Input.GetKeyDown(KeyCode.PageDown) ? 8 : 0) - (Input.GetKeyDown(KeyCode.PageUp) ? 8 : 0);
        private readonly VisualElement _clip, _mark;
        private readonly Line[] _lines;
        private List<Detail.Row> _rows;
        private double _most;
        // The first row in view, and the one it is on its way to; how long these rows have been there.
        private float _at, _to, _each, _width, _high, _font, _k, _t, _since = float.MinValue, _turned = float.MinValue;
        private int _seen;

        internal Ranks(VisualElement parent, ReelLook look)
        {
            _clip = Box("Rows", parent);
            _clip.style.overflow = Overflow.Hidden;
            _lines = Enumerable.Range(0, Most).Select(_ =>
            {
                var line = new Line { Box = Box("Row", _clip) };
                line.Name = Text("Name", line.Box, "", TextAnchor.MiddleLeft);
                line.Name.style.overflow = Overflow.Hidden;
                line.Name.style.textOverflow = TextOverflow.Ellipsis;
                line.Said = Text("Said", line.Box, "", TextAnchor.MiddleRight);
                line.Said.style.unityFontStyleAndWeight = FontStyle.Bold;
                line.Track = Box("Track", line.Box, look.Surface);
                line.Track.style.overflow = Overflow.Hidden;
                line.Bar = Fill(Box("Bar", line.Track, look.Accent));
                return line;
            }).ToArray();
            _mark = Box("Mark", parent, Color.white);
        }

        internal void Show(List<Detail.Row> rows)
        {
            bool first = _rows == null;
            _rows = rows;
            _most = rows.Max(r => r.Amount);
            _at = _to = 0f;
            if (first) return;
            _since = Time.unscaledTime;
            _t = 0f;
            Divide();
        }

        private int Last => Mathf.Max(0, _rows.Count - _seen);

        // Clears, with two lines to each.
        private bool Tall => _rows[0].Hits != null;

        internal void Arrange(float x, float y, float width, float height, float k)
        {
            _width = width;
            _high = height;
            _k = k;
            Place(_clip, x + width * 0.5f, y + height * 0.5f, width, height);
            // In the margin, beside what it is of.
            _mark.style.left = x + width + Mathf.Max(6f, 10f * k);
            _mark.style.top = y;
            _mark.style.width = 2f;
            Divide();
        }

        private void Divide()
        {
            // Whole rows only.
            _seen = Mathf.Clamp(Mathf.RoundToInt(_high / Mathf.Clamp(50f * _k, 34f, 70f) / (Tall ? 1.5f : 1f)), 1, Most - 1);
            _each = _high / _seen;
            _font = _each * (Tall ? 0.28f : 0.42f);
            _mark.style.height = Mathf.Max(20f, _high * Mathf.Min(1f, _seen / (float)_rows.Count));
            _to = Mathf.Min(_to, Last);
            _at = Mathf.Min(_at, Last);
            foreach (Line line in _lines) line.Row = -1;
            Lay();
        }

        private void Lay()
        {
            if (_each <= 0f) return;
            int first = Mathf.FloorToInt(_at);
            for (int i = 0; i < Most; i++)
            {
                Line line = _lines[i];
                int row = first + i;
                float y = (row - _at) * _each;
                bool seen = row < _rows.Count && y < _high - 0.5f;
                line.Box.style.display = seen ? DisplayStyle.Flex : DisplayStyle.None;
                if (!seen) { line.Row = -1; continue; }
                if (line.Row != row) Write(line, row);
                float there = Motion.In(_t, 3f + i);
                line.Box.style.opacity = there;
                Move(line.Box, 0f, Mathf.Round(y) + (1f - there) * 14f);
                if (_rows[row].Amount > 0) Page.Grow(line.Bar, (float)(_rows[row].Amount / _most) * OutExpo(Part(_t, 0.08f + 0.03f * i, 0.6f)));
            }
            _mark.style.display = Last > 0 ? DisplayStyle.Flex : DisplayStyle.None;
            if (Last > 0) Move(_mark, 0f, _at / Last * (_high - _mark.style.height.value.value));
            _mark.style.opacity = 0.35f * Motion.In(_t, 6f);
        }

        private void Write(Line line, int row)
        {
            line.Row = row;
            line.Name.text = _rows[row].Name;
            line.Said.text = _rows[row].Said;
            float middle = _each * (Tall ? 0.3f : 0.42f), said = _rows[row].Said.Length == 0 ? 0f : Measure(line.Said, line.Said.text) * _font * 1.08f + 4f, name = _width - said - (said > 0f ? _font : 0f);
            Place(line.Box, _width * 0.5f, _each * 0.5f, _width, _each);
            Set(line.Name, _font, name * 0.5f, middle, name, _font * 1.5f);
            Set(line.Said, _font, _width - said * 0.5f, middle, said, _font * 1.5f);
            line.Said.style.color = _rows[row].Pure ? Looks.Pure.Accent : Color.white;
            line.Track.style.display = _rows[row].Amount > 0 || Tall ? DisplayStyle.Flex : DisplayStyle.None;
            line.Bar.style.display = _rows[row].Amount > 0 ? DisplayStyle.Flex : DisplayStyle.None;
            Place(line.Track, _width * 0.5f, _each * (Tall ? 0.95f : 0.86f), _width, Tall ? 1f : Mathf.Max(2f, Mathf.Round(_each * 0.05f)));
            Judgements(line, _rows[row]);
        }

        // What a clear was made of under its name, each count in the colour and the place of its judgement, and its day at the right.
        private void Judgements(Line line, Detail.Row row)
        {
            if (line.Hits == null && row.Hits == null) return;
            if (line.Hits == null)
            {
                line.Hits = Enumerable.Range(0, 8).Select(_ => Text("Hit", line.Box, "", TextAnchor.MiddleLeft)).ToArray();
                line.Note = Text("Note", line.Box, "", TextAnchor.MiddleRight);
                line.Note.style.color = Looks.Quiet;
            }
            var counts = row.Hits == null ? new (long Count, Color Tint, float Wide)[0] : Judgement.Line(row.Hits);
            float y = _each * 0.68f, small = _font * 0.82f, x = 0f;
            line.Note.text = row.Note ?? "";
            // Measured on a text that is there already: one made just now has no size yet.
            float all = row.Hits == null || row.Note.Length == 0 ? 0f : Measure(line.Said, row.Note) * small + 4f, note = Mathf.Min(_width * 0.35f, all), one = _width * (all > 0f ? 0.62f : 1f) / Mathf.Max(1f, counts.Sum(c => c.Wide));
            // Five digits have room in the widest.
            float font = Mathf.Min(small, one * 1.7f / 3.6f);
            for (int i = 0; i < line.Hits.Length; i++)
            {
                line.Hits[i].text = i < counts.Length ? Format.Count(counts[i].Count) : "";
                if (i >= counts.Length) continue;
                line.Hits[i].style.color = Alpha(counts[i].Tint, counts[i].Count > 0 ? 1f : 0.35f);
                float wide = one * counts[i].Wide;
                Set(line.Hits[i], font, x + wide * 0.5f, y, wide, font * 1.5f);
                x += wide;
            }
            if (note > 0f) Set(line.Note, small * note / all, _width - note * 0.5f, y, note, small * 1.5f);
        }

        /// <summary>As the page comes; other rows chosen since come by themselves.</summary>
        internal void Pose(float t)
        {
            if (_since > float.MinValue) return;
            _t = t;
            Lay();
        }

        // wheel: up is positive.
        private void Turn(float wheel, float now)
        {
            if (Mathf.Abs(wheel) < 0.0001f) return;
            float rows = Mathf.Abs(wheel) * Notch;
            _to = Mathf.Clamp(_to - Mathf.Sign(wheel) * (now - _turned > Apart ? Mathf.Max(1f, rows) : rows), 0f, Last);
            _turned = now;
        }

        internal void Idle()
        {
            float before = _at, was = _t;
            if (_since > float.MinValue && _t < 1.5f) _t = Anim.Duration == 0 ? 1.5f : Time.unscaledTime - _since;
            Turn(Over ? InputGate.Exempt(Wheel) : 0f, Time.unscaledTime);
            _to = Mathf.Clamp(_to + InputGate.Exempt(Steps), 0f, Last);
            float to = Mathf.Round(_to);
            _at = Mathf.Abs(to - _at) < 0.003f ? to : Mathf.Lerp(_at, to, Follow(20f));
            if (_at != before || _t != was) Lay();
        }
    }
}
