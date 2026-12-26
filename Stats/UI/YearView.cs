using System;
using System.Linq;
using PrismLib.UI.Toolkit;
using Stats.Core;
using UnityEngine;
using UnityEngine.UIElements;
using static PrismLib.UI.Toolkit.ReelKit;
using static Stats.UI.Words;

namespace Stats.UI
{
    /// <summary>A square for every day of a year, brighter for more. Pointing at one says the day.</summary>
    internal sealed class YearView
    {
        private static readonly float[] Shades = { 0f, 0.32f, 0.55f, 0.78f, 1f };
        private readonly ReelLook _look;
        private readonly YearGrid _grid;
        private readonly string _heading;
        private readonly Func<DateTime, string> _say;
        private readonly Func<DateTime, bool> _lit;
        private VisualElement _root, _legend, _spot, _tag;
        private VisualElement[] _weeks;
        private Label _title, _less, _more, _said;
        private Label[] _months, _days;
        private float _titleRatio = float.NaN, _unit, _step;
        private Vector2 _at;
        private DateTime? _hover;

        /// <summary>lit: the days of the period, when it is shorter than the year; the others are fainter.</summary>
        internal YearView(ReelLook look, YearGrid grid, string title, Func<DateTime, bool> lit, Func<DateTime, string> say)
        {
            _look = look; _grid = grid; _heading = title; _lit = lit; _say = say;
        }

        internal void Create(VisualElement parent)
        {
            _root = Box("Year", parent);
            _title = Text("Title", _root, _heading, TextAnchor.MiddleLeft);
            _title.style.unityFontStyleAndWeight = FontStyle.Bold;
            _months = _grid.Months(Korean).Select(m => Small(m.Label, TextAnchor.MiddleLeft)).ToArray();
            _days = (Korean ? new[] { "월", "수", "금" } : new[] { "Mon", "Wed", "Fri" }).Select(d => Small(d, TextAnchor.MiddleLeft)).ToArray();
            // A week is drawn once and then only moved.
            _weeks = Enumerable.Range(0, _grid.Weeks).Select(w =>
            {
                VisualElement week = Box("Week", _root);
                week.generateVisualContent += context =>
                {
                    for (int d = 0; d < 7; d++)
                    {
                        DateTime day = _grid.At(w, d);
                        if (_grid.Has(day)) Square(context.painter2D, 0f, d * _step, Alpha(Shade(_grid.Level(day)), _lit(day) ? 1f : 0.35f));
                    }
                };
                return week;
            }).ToArray();
            _less = Small(T("Less"), TextAnchor.MiddleRight);
            _more = Small(T("More"), TextAnchor.MiddleRight);
            _legend = Box("Legend", _root);
            _legend.generateVisualContent += context => { for (int i = 0; i < Shades.Length; i++) Square(context.painter2D, i * _step, 0f, Shade(i)); };
            _spot = Box("Spot", _root, Alpha(Color.white, 0.55f));
            _tag = Box("Tag", _root, Color.white);
            _spot.style.display = _tag.style.display = DisplayStyle.None;
            _said = Text("Said", _tag, "", TextAnchor.MiddleCenter);
            _said.style.color = _look.Back;
            _said.style.unityFontStyleAndWeight = FontStyle.Bold;

            Label Small(string text, TextAnchor align)
            {
                Label l = Text("Label", _root, text, align);
                l.style.color = Looks.Quiet;
                return l;
            }
        }

        private Color Shade(int level) => Color.Lerp(_look.Surface, _look.Accent, Shades[level]);
        private float Cell => _step - Mathf.Max(1.5f, _step * 0.16f);
        private float Corner => Mathf.Min(Looks.Corner, Cell * 0.1f);

        private void Square(Painter2D pen, float x, float y, Color fill)
        {
            float size = Cell, r = Corner;
            pen.fillColor = fill;
            pen.BeginPath();
            pen.MoveTo(new Vector2(x + r, y));
            pen.ArcTo(new Vector2(x + size, y), new Vector2(x + size, y + size), r);
            pen.ArcTo(new Vector2(x + size, y + size), new Vector2(x, y + size), r);
            pen.ArcTo(new Vector2(x, y + size), new Vector2(x, y), r);
            pen.ArcTo(new Vector2(x, y), new Vector2(x + size, y), r);
            pen.ClosePath();
            pen.Fill();
        }

        /// <summary>Returns how much of the height it took.</summary>
        internal float Arrange(float left, float top, float width, float max, float k)
        {
            _unit = Mathf.Clamp(18f * k, 13f, 24f);
            float small = _unit * 0.88f, title = Fit(_title, ref _titleRatio, _unit * 1.15f, width);
            Set(_title, title, width * 0.5f, _unit * 0.8f, width, _unit * 1.6f);
            float side = _days.Max(l => Measure(l, l.text)) * small + _unit * 0.7f;
            _step = Mathf.Max(3f, Mathf.Min((width - side) / _grid.Weeks, (max - _unit * 5.5f) / 7f));
            _at = new Vector2(side, _unit * 3.6f);
            float height = _at.y + _step * 7f + _unit * 1.9f;
            Place(_root, left + width * 0.5f, top + height * 0.5f, width, height);
            float free = float.MaxValue;
            var months = _grid.Months(Korean).ToArray();
            // From the last: a month too short for its name gives way to the next.
            for (int i = months.Length - 1; i >= 0; i--)
            {
                float x = _at.x + months[i].Week * _step, wide = Measure(_months[i], _months[i].text) * small;
                bool fits = x + wide <= free && x + wide <= width;
                _months[i].style.display = fits ? DisplayStyle.Flex : DisplayStyle.None;
                Set(_months[i], small, x + wide * 0.5f, _unit * 2.7f, wide, small * 1.5f);
                if (fits) free = x - _unit * 0.3f;
            }
            for (int i = 0; i < _days.Length; i++) Set(_days[i], small, side * 0.5f, _at.y + (i * 2 + 0.5f) * _step, side, small * 1.5f);
            for (int w = 0; w < _weeks.Length; w++)
            {
                Place(_weeks[w], _at.x + (w + 0.5f) * _step, _at.y + _step * 3.5f, _step, _step * 7f);
                _weeks[w].MarkDirtyRepaint();
            }
            float end = _at.x + _step * _grid.Weeks, row = _at.y + _step * 7f + _unit * 1.1f, more = Measure(_more, _more.text) * small, less = Measure(_less, _less.text) * small, gap = _unit * 0.5f, squares = _step * Shades.Length;
            Set(_more, small, end - more * 0.5f, row, more, small * 1.5f);
            Place(_legend, end - more - gap - squares * 0.5f, row + (_step - Cell) * 0.5f, squares, _step);
            Set(_less, small, end - more - gap - squares - gap - less * 0.5f, row, less, small * 1.5f);
            _legend.MarkDirtyRepaint();
            PlaceTag();
            return height;
        }

        internal void Pose(float t)
        {
            float shown = Motion.In(t, 1f);
            _title.style.opacity = _legend.style.opacity = _less.style.opacity = _more.style.opacity = shown;
            foreach (Label l in _months) l.style.opacity = shown;
            foreach (Label l in _days) l.style.opacity = shown;
            for (int w = 0; w < _weeks.Length; w++)
            {
                float part = OutExpo(Part(t, 0.03f + 0.3f * w / _weeks.Length, 0.4f));
                _weeks[w].style.opacity = part;
                Move(_weeks[w], 0f, (1f - part) * _step * 0.6f);
            }
        }

        internal void Idle()
        {
            DateTime? before = _hover;
            _hover = null;
            if (Over && _step > 0f)
            {
                Vector2 at = (_root.WorldToLocal(Pointer) - _at) / _step;
                if (at.x >= 0f && at.x < _weeks.Length && at.y >= 0f && at.y < 7f)
                {
                    DateTime day = _grid.At((int)at.x, (int)at.y);
                    if (_grid.Has(day)) _hover = day;
                }
            }
            if (_hover == before) return;
            _tag.style.display = _spot.style.display = _hover == null ? DisplayStyle.None : DisplayStyle.Flex;
            if (_hover != null) _said.text = _say(_hover.Value);
            PlaceTag();
        }

        private void PlaceTag()
        {
            if (!(_hover is DateTime day)) return;
            int days = (day - _grid.At(0, 0)).Days;
            Vector2 at = _at + new Vector2(days / 7, days % 7) * _step + Vector2.one * Cell * 0.5f;
            Place(_spot, at.x, at.y, Cell, Cell);
            Round(_spot, Corner);
            Graph.PlaceTag(_tag, _said, _unit, at.x, at.y - _step * 0.5f, _root.layout.width);
        }
    }
}
