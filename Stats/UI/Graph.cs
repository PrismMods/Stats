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
    /// <summary>One measure as bars or as a line. Pointing at it says the value there.</summary>
    internal sealed class Graph
    {
        /// <summary>Label is under the graph, Name and Said on the tag. No Value: nothing to measure there.</summary>
        internal struct Point { public string Label, Name, Said; public double? Value; }

        internal const float Length = 0.9f;
        private readonly ReelLook _look;
        private readonly string _heading, _nothing;
        private readonly bool _edges;
        private readonly Point[] _points;
        private readonly Axis _axis;
        private readonly Func<double, string> _tick;
        private readonly bool _line, _empty;
        private VisualElement _root, _tag;
        private Label _title, _none, _said;
        private Label[] _names, _ticks;
        private float _titleRatio = float.NaN, _noneRatio = float.NaN, _unit, _slot, _posed;
        private Rect _plot;
        private int _hover = -1;

        /// <summary>How far below the top the picture starts, in the size of its letters: air between the title and the first number.</summary>
        internal const float Head = 2.6f;

        /// <summary>edges: the names stand at the left edge of the bars, for bars that each reach from one edge to the next.</summary>
        internal Graph(ReelLook look, string title, string nothing, bool line, Axis axis, Func<double, string> tick, IEnumerable<Point> points, bool edges = false)
        {
            _look = look; _heading = title; _nothing = nothing; _line = line; _axis = axis; _tick = tick; _edges = edges;
            _points = points.ToArray();
            _empty = _points.All(p => !(p.Value > 0));
        }

        internal void Create(VisualElement parent)
        {
            _root = Box("Graph", parent);
            _root.generateVisualContent += Draw;
            _title = Text("Title", _root, _heading, TextAnchor.MiddleLeft);
            _title.style.unityFontStyleAndWeight = FontStyle.Bold;
            _names = _points.Select(p => p.Label).Select(l => Small(l, TextAnchor.MiddleCenter)).ToArray();
            _ticks = Enumerable.Range(0, _empty ? 0 : Mathf.RoundToInt((float)((_axis.High - _axis.Low) / _axis.Step)) + 1).Select(i => Small(_tick(_axis.Low + i * _axis.Step), TextAnchor.MiddleRight)).ToArray();
            _none = Text("None", _root, _empty ? _nothing : "", TextAnchor.MiddleCenter);
            _tag = Box("Tag", _root, Color.white);
            _tag.style.display = DisplayStyle.None;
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

        internal void Arrange(float left, float top, float width, float height, float k)
        {
            Place(_root, left + width * 0.5f, top + height * 0.5f, width, height);
            _unit = Mathf.Clamp(18f * k, 13f, 24f);
            float small = _unit * 0.88f, title = Fit(_title, ref _titleRatio, _unit * 1.15f, width);
            Set(_title, title, width * 0.5f, _unit * 0.8f, width, _unit * 1.6f);
            float side = _ticks.Length == 0 ? 0f : _ticks.Max(l => Measure(l, l.text)) * small, gap = _unit * 0.6f;
            if (side > 0f) side += gap;
            _plot = new Rect(side, _unit * Head, width - side, height - _unit * (Head + 1.7f));
            for (int i = 0; i < _ticks.Length; i++) Set(_ticks[i], small, (side - gap) * 0.5f, High(_axis.Low + i * _axis.Step), side - gap, small * 1.5f);
            _slot = _plot.width / _points.Length;
            // As many names as have room beside each other.
            float widest = _names.Max(l => Measure(l, l.text)) * small + gap;
            int every = new[] { 1, 2, 3, 4, 6, 12 }.FirstOrDefault(n => n * _slot >= widest);
            if (every == 0) every = 24;
            for (int i = 0; i < _names.Length; i++)
            {
                _names[i].style.display = i % every == 0 ? DisplayStyle.Flex : DisplayStyle.None;
                Set(_names[i], small, _plot.x + (_edges ? i : i + 0.5f) * _slot, _plot.yMax + _unit * 0.95f, widest, small * 1.5f);
            }
            Set(_none, Fit(_none, ref _noneRatio, _unit * 1.3f, _plot.width), _plot.center.x, _plot.center.y, _plot.width, _unit * 2f);
            PlaceTag();
            _root.MarkDirtyRepaint();
        }

        private float High(double value) => _plot.yMax - (float)((value - _axis.Low) / (_axis.High - _axis.Low)) * _plot.height;
        private float Across(int i) => _plot.x + (i + 0.5f) * _slot;

        internal void Pose(float t)
        {
            _posed = t;
            float shown = Motion.In(t, 2f);
            _title.style.opacity = _none.style.opacity = shown;
            foreach (Label l in _ticks) l.style.opacity = shown;
            foreach (Label l in _names) l.style.opacity = shown;
            _root.MarkDirtyRepaint();
        }

        internal void Idle()
        {
            int before = _hover;
            _hover = -1;
            if (Over && !_empty && _slot > 0f)
            {
                Vector2 at = _root.WorldToLocal(Pointer);
                if (at.x >= _plot.x && at.x < _plot.xMax && at.y >= 0f && at.y < _root.layout.height)
                {
                    _hover = Mathf.Min(_points.Length - 1, (int)((at.x - _plot.x) / _slot));
                    // A line has a value only where it has a dot: the nearest one.
                    if (_line) _hover = Enumerable.Range(0, _points.Length).Where(i => _points[i].Value.HasValue).OrderBy(i => Mathf.Abs(Across(i) - at.x)).First();
                }
            }
            if (_hover == before) return;
            _tag.style.display = _hover < 0 ? DisplayStyle.None : DisplayStyle.Flex;
            if (_hover >= 0) _said.text = _points[_hover].Name + " · " + _points[_hover].Said;
            PlaceTag();
            _root.MarkDirtyRepaint();
        }

        private void PlaceTag()
        {
            if (_hover >= 0) PlaceTag(_tag, _said, _unit, Across(_hover), High(_points[_hover].Value ?? _axis.Low), _plot.xMax);
        }

        /// <summary>Over the point, within the graph.</summary>
        internal static void PlaceTag(VisualElement tag, Label said, float unit, float x, float y, float width)
        {
            float size = unit * 0.95f, high = size * 1.6f, wide = Measure(said, said.text) * size + size * 1.2f, half = wide * 0.5f;
            Place(tag, Mathf.Clamp(x, half, Mathf.Max(half, width - half)), Mathf.Max(high * 0.5f, y - high * 0.5f - unit * 0.5f), wide, high);
            Round(tag, Looks.Corner);
            Set(said, size, half, high * 0.5f, wide, high);
        }

        private void Draw(MeshGenerationContext context)
        {
            if (_plot.width <= 0f || _plot.height <= 0f) return;
            Painter2D pen = context.painter2D;
            float shown = Motion.In(_posed, 2f), px = _unit / 18f;
            for (int i = 0; i < _ticks.Length; i++) Rule(High(_axis.Low + i * _axis.Step), i == 0 ? 0.32f : 0.1f);
            if (_empty) { Rule(_plot.yMax, 0.32f); return; }
            if (_line) Line(pen, px); else Bars(pen, px);

            void Rule(float y, float alpha)
            {
                pen.strokeColor = Alpha(Color.white, alpha * shown);
                pen.lineWidth = 1f;
                pen.BeginPath(); pen.MoveTo(new Vector2(_plot.x, y)); pen.LineTo(new Vector2(_plot.xMax, y)); pen.Stroke();
            }
        }

        private void Bars(Painter2D pen, float px)
        {
            float wide = Mathf.Min(24f * px, _slot * 0.7f), floor = _plot.yMax;
            for (int i = 0; i < _points.Length; i++)
            {
                if (!(_points[i].Value > 0)) continue;
                float grown = OutExpo(Part(_posed, 0.05f + 0.25f * i / _points.Length, 0.6f));
                // Little is still not nothing.
                float high = Mathf.Max(2f, floor - High(_points[i].Value.Value)) * grown, x = Across(i) - wide * 0.5f, y = floor - high;
                if (high < 0.5f) continue;
                pen.fillColor = i == _hover ? Color.Lerp(_look.Accent, Color.white, 0.55f) : _look.Accent;
                pen.BeginPath();
                pen.MoveTo(new Vector2(x, floor)); pen.LineTo(new Vector2(x, y)); pen.LineTo(new Vector2(x + wide, y)); pen.LineTo(new Vector2(x + wide, floor));
                pen.ClosePath();
                pen.Fill();
            }
        }

        private void Line(Painter2D pen, float px)
        {
            if (_hover >= 0)
            {
                pen.strokeColor = Alpha(Color.white, 0.35f);
                pen.lineWidth = 1f;
                pen.BeginPath(); pen.MoveTo(new Vector2(Across(_hover), _plot.y)); pen.LineTo(new Vector2(Across(_hover), _plot.yMax)); pen.Stroke();
            }
            // Drawn from the left, up to here.
            float until = _plot.x + _plot.width * OutExpo(Part(_posed, 0.05f, 0.8f));
            Vector2? last = null;
            pen.strokeColor = _look.Accent;
            pen.lineWidth = 2f * px;
            pen.lineJoin = LineJoin.Bevel;
            pen.BeginPath();
            for (int i = 0; i < _points.Length; i++)
            {
                if (!(_points[i].Value is double value)) continue;
                var at = new Vector2(Across(i), High(value));
                if (last == null) { if (at.x > until) break; pen.MoveTo(at); }
                else if (at.x <= until) pen.LineTo(at);
                else { pen.LineTo(Vector2.Lerp(last.Value, at, (until - last.Value.x) / (at.x - last.Value.x))); break; }
                last = at;
            }
            pen.Stroke();
            float dot = Mathf.Min(4f * px, _slot * 0.3f);
            for (int i = 0; i < _points.Length; i++)
            {
                if (!(_points[i].Value is double value) || Across(i) > until) continue;
                var at = new Vector2(Across(i), High(value));
                float r = i == _hover ? dot * 1.4f : dot;
                Mark(at, r + 2f * px, _look.Back);
                Mark(at, r, i == _hover ? Color.white : _look.Accent);
            }

            void Mark(Vector2 at, float r, Color fill)
            {
                pen.fillColor = fill;
                pen.BeginPath(); pen.MoveTo(at + new Vector2(-r, -r)); pen.LineTo(at + new Vector2(r, -r)); pen.LineTo(at + new Vector2(r, r)); pen.LineTo(at + new Vector2(-r, r)); pen.ClosePath(); pen.Fill();
            }
        }
    }
}
