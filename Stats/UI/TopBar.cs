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
    /// <summary>The row over every page: which days they are of, the pictures to share, the reset, and the way out.</summary>
    internal sealed class TopBar
    {
        private const float ArmedSeconds = 4f, ReadSeconds = 0.4f, SaidSeconds = 8f;
        // How long one word takes to give way to another, and how far they step, in heights of the letters.
        private const float Turn = 0.2f, Step = 0.7f;
        // Beside the words in their boxes, in heights of the letters.
        private const float Inset = 0.65f;
        private static readonly Color Danger = new Color(0.78f, 0.16f, 0.20f);
        private sealed class Pill
        {
            public VisualElement Box, Line;
            public Label Text;
            public string English;
            public Action Do;
            public bool On, Off, Shown;
            /// <summary>Width in heights of the letters; how much the pointer, a click, the choice and the reset's question light it.</summary>
            public float Wide, Lit, Hit, Chosen, Red;
            /// <summary>Where it belongs and where it is on its way there, middle and width; how much of it is there, and of its words.</summary>
            public float ToX, ToWide, X, Now, There, Said = 1f;
        }

        private readonly VisualElement _root;
        private readonly Pill[] _reaches, _all;
        private readonly Pill _back, _next, _share, _one, _every, _reset, _close;
#if DEMO || UNITY_EDITOR
        private readonly Pill _demo;
#endif
        private readonly Label _name;
        private Period _period;
        private float _armed = float.MinValue, _said = float.MaxValue, _nameRatio;
        // Asked which pages; the last look at whether they are being taken; and whether the reset asks for its second click.
        private bool _choosing, _taking, _asking;
        private Vector2 _size, _last;
        private float _font, _y, _named;

        internal VisualElement Root => _root;

        internal TopBar(VisualElement parent)
        {
            _root = Fill(Box("Top bar", parent));
            _reaches = new[] { (Reach.All, "All time"), (Reach.Year, "Year"), (Reach.Month, "Month"), (Reach.Week, "Week") }
                .Select(r => Add(r.Item2, () => StatsScreen.Show(_period.Turn(r.Item1, DateTime.Now)))).ToArray();
            _back = Arrow(-1);
            _next = Arrow(1);
            _name = Text("Period", _root, "", TextAnchor.MiddleLeft);
            _share = Add("Share", () => Choose(true));
            _one = Add("This page", () => Share.Take(false));
            _every = Add("All pages", () => Share.Take(true));
            _reset = Add("Reset stats", Reset);
            _close = Drawn(StatsScreen.Leave, (pen, half) =>
            {
                float reach = half.y * 0.36f;
                pen.MoveTo(half - Vector2.one * reach); pen.LineTo(half + Vector2.one * reach);
                pen.MoveTo(half + new Vector2(reach, -reach)); pen.LineTo(half + new Vector2(-reach, reach));
            });
            _reset.Box.style.overflow = Overflow.Hidden;   // its question comes out from under its edge
            _all = _reaches.Concat(new[] { _back, _next, _share, _one, _every, _reset, _close }).ToArray();
#if DEMO || UNITY_EDITOR
            _demo = Add("Demo", StatsScreen.ToggleDemo);
            _all = _all.Append(_demo).ToArray();
#endif
        }

        private Pill Add(string english, Action act)
        {
            var pill = new Pill { Box = Box("Pill", _root), Do = act, English = english };
            Round(pill.Box, Looks.Corner);
            pill.Text = Text("Text", pill.Box, "", TextAnchor.MiddleCenter);
            // Under the name of what is chosen.
            pill.Line = Box("Line", pill.Box, Color.white);
            return pill;
        }

        private Pill Arrow(int way) => Drawn(() => StatsScreen.Show(_period.Step(way)), (pen, half) =>
        {
            var reach = new Vector2(way * half.y * 0.2f, half.y * 0.36f);
            pen.MoveTo(half - reach); pen.LineTo(half + new Vector2(reach.x, 0f)); pen.LineTo(half + new Vector2(-reach.x, reach.y));
        });

        // A sign in place of words. half: of the box, which is its middle.
        private Pill Drawn(Action act, Action<Painter2D, Vector2> sign)
        {
            Pill pill = Add("", act);
            pill.Box.generateVisualContent += context =>
            {
                Vector2 half = pill.Box.contentRect.size * 0.5f;
                Painter2D pen = context.painter2D;
                pen.strokeColor = pill.Text.resolvedStyle.color;
                pen.lineWidth = Mathf.Max(1.5f, half.y * 0.1f);
                pen.BeginPath();
                sign(pen, half);
                pen.Stroke();
            };
            return pill;
        }

        /// <summary>first: the first day with anything on it. note: said in place of the period's name.</summary>
        internal void Set(Period period, DateTime? first, string note)
        {
            _period = period;
            for (int i = 0; i < _reaches.Length; i++) _reaches[i].On = i == (int)period.Reach;
            _back.Off = first == null || period.From <= first.Value;
            _next.Off = period.To > DateTime.Now;
            Name(note.Length > 0 ? note : period.Name(Korean));
            _said = float.MaxValue;
            Show();
        }

        /// <summary>Says something in place of the period's name, for a while.</summary>
        internal void Say(string note)
        {
            Name(note);
            _said = Time.unscaledTime;
            _size = Vector2.zero;
        }

        private void Name(string text)
        {
            if (_name.text == text) return;
            _name.text = text;
            _named = 0f;
        }

        private void Choose(bool on) { _choosing = on; Show(); }

        // While pictures are taken only the period is left, by its name.
        private void Show()
        {
            foreach (Pill p in _all)
            {
                // Each time, as the language can be another one since.
                string text = p.English.Length == 0 ? "" : T(p == _reset && _asking ? "Click again to reset" : p.English);
                if (p == _reset && p.Text.text != text) p.Said = 0f;
                p.Text.text = text;
                p.Shown = !_taking && (p == _back || p == _next ? _period.Reach != Reach.All : p == _one || p == _every ? _choosing : p == _share ? !_choosing && !_asking : p != _reset || !_choosing && !StatsScreen.Demo);
            }
#if DEMO || UNITY_EDITOR
            _demo.On = StatsScreen.Demo;
            _demo.Shown = !_taking && !_choosing && !_asking;
#endif
            _size = Vector2.zero;
        }

        private static float Font(float width, float view) => Mathf.Clamp(17f * Mathf.Min(width / 1400f, view / 780f), 13f, 22f);
        private static float Middle(float width, float view) => Mathf.Max(view * 0.035f, Font(width, view) * 1.25f);
        /// <summary>Where the pages may start.</summary>
        internal static float Bottom(float width, float view) => Middle(width, view) + Font(width, view) * 1.2f;

        private void Arrange()
        {
            float width = _size.x, font = Font(width, _size.y), y = Middle(width, _size.y), side = Mathf.Max(44f, width * 0.07f), inner = width - side * 2f;
            foreach (Pill p in _all) p.Wide = p == _back || p == _next || p == _close ? 1.9f : Measure(p.Text, p.Text.text) + Inset * 2f;
            _nameRatio = Measure(_name, _name.text);
            // Everything is as wide as the letters are high, so what does not fit gets smaller letters.
            bool all = _period.Reach == Reach.All;
            // Room for the reset's question too, so that nothing else moves when it asks.
            float reset = Measure(_reset.Text, T("Reset stats")) + Inset * 2f, ask = Measure(_reset.Text, T("Click again to reset")) + Inset * 2f;
            float right = Mathf.Max(_share.Wide + reset, _one.Wide + _every.Wide, ask) + 0.2f;
            float before = _reaches.Sum(p => p.Wide + 0.2f) + (all ? 0.6f : _back.Wide + _next.Wide + 1.4f), need = before + right + 0.6f + (all ? 0f : _nameRatio);
            font = Mathf.Min(font, inner / need);
            _font = font;
            _y = y;
            // The words, not the boxes around them, stand on the edges of the page.
            float x = side;
            // In the corner, clear of the words' edge.
            _close.ToX = width - Mathf.Max(side * 0.5f, font * 1.6f);
            _close.X = _close.ToX;
            _close.ToWide = _close.Now = 1.9f * font;
            if (_taking) { ReelKit.Set(_name, font * 1.2f, x + inner * 0.5f, y, inner, font * 2f); return; }
            x -= Inset * font;
            foreach (Pill p in _reaches) At(p, 0.2f);
            if (!all) { x += font * 0.6f; At(_back, 0f); At(_next, 0.8f); } else x += font * 0.6f;
            float room = side + inner - right * font - font * 0.6f - x, name = Fit(_name, ref _nameRatio, font, room);
            ReelKit.Set(_name, name, x + room * 0.5f, y, room, font * 1.8f);
            Pill last = _choosing ? _every : _reset, other = _choosing ? _one : _share;
            x = side + inner - (last.Wide - Inset + (_asking ? 0f : other.Wide + 0.2f)) * font;
#if DEMO || UNITY_EDITOR
            float back = x;
            x -= (_demo.Wide + 0.2f) * font;
            At(_demo, 0f);
            x = back;
#endif
            if (!_asking) At(other, 0.2f);
            At(last, 0f);

            void At(Pill p, float gap)
            {
                float wide = p.Wide * font;
                p.ToX = x + wide * 0.5f;
                p.ToWide = wide;
                // One that was not there is not on its way from anywhere.
                if (p.There <= 0f) { p.X = p.ToX; p.Now = wide; }
                x += wide + gap * font;
            }
        }

        private void Lay(Pill p)
        {
            Place(p.Box, p.X, _y, p.Now, _font * 1.8f);
            ReelKit.Set(p.Text, _font, p.Now * 0.5f, _font * 0.9f, p.ToWide, _font * 1.8f);
            Place(p.Line, p.Now * 0.5f, _font * 1.8f - 1f, p.Now - Inset * 2f * _font, 2f);
        }

        // at: at once, as for a picture, or in a window that is being resized.
        private void Settle(Pill p, bool at)
        {
            p.There = at ? p.Shown ? 1f : 0f : Mathf.MoveTowards(p.There, p.Shown ? 1f : 0f, Time.unscaledDeltaTime * (p.Shown ? 1f : 2f) / Turn);
            p.Box.style.display = p.There > 0f ? DisplayStyle.Flex : DisplayStyle.None;
            if (p.There <= 0f) return;
            float way = at ? 1f : Follow(22f), was = p.X, wide = p.Now;
            p.X = Mathf.Abs(p.ToX - p.X) < 0.1f ? p.ToX : Mathf.Lerp(p.X, p.ToX, way);
            p.Now = Mathf.Abs(p.ToWide - p.Now) < 0.1f ? p.ToWide : Mathf.Lerp(p.Now, p.ToWide, way);
            if (at || was != p.X || wide != p.Now || p.There < 1f) Lay(p);
            // What goes is gone before what comes is read.
            float part = Part(p.There, 0.4f, 0.6f), left = 1f - part;
            p.Box.style.opacity = part;
            Move(p.Box, left * left * Step * _font, 0f);
            p.Said = at ? 1f : Mathf.MoveTowards(p.Said, 1f, Time.unscaledDeltaTime / Turn);
            p.Text.style.opacity = p.Said;
        }

        private bool Armed => Time.unscaledTime - _armed < ArmedSeconds;

        private void Reset()
        {
            if (!Armed) { _armed = Time.unscaledTime; return; }
            // A double click came before the question could be read.
            if (Time.unscaledTime - _armed < ReadSeconds) return;
            _armed = float.MinValue;
            bool done = Game.Recorder.Reset();
            StatsScreen.Show(Period.Of(Reach.All, DateTime.Now), T(done ? "Your old stats are kept in the game's PrismStats folder" : "Could not reset the stats. Try again."), done);
        }

        /// <summary>After the pages, which find out where the pointer is.</summary>
        internal void Tick()
        {
            Vector2 size = _root.layout.size;
            if (float.IsNaN(size.x) || size.x < 10f) return;
            bool faded = Time.unscaledTime - _said > SaidSeconds;
            if (_taking != Share.Busy || faded)
            {
                _taking = Share.Busy;
                // Not when something was just said about the pictures.
                if (_taking || faded || _said == float.MaxValue)
                {
                    Name(_taking && _period.Reach == Reach.All ? T("All time") : _period.Name(Korean));
                    _said = float.MaxValue;
                }
                Show();
            }
            if (_asking != Armed)
            {
                _asking = Armed;
                Show();
            }
            if (size != _size) { _size = size; Arrange(); }
            bool at = _taking || size != _last;
            _last = size;
            foreach (Pill p in _all) Settle(p, at);
            _named = _taking ? 1f : Mathf.MoveTowards(_named, 1f, Time.unscaledDeltaTime / Turn);
            _name.style.opacity = _named;
            if (_taking) return;
            bool clicked = Over && StatsScreen.Clicked();
            Pill hit = null;
            foreach (Pill p in _all)
            {
                bool over = Over && !p.Off && p.Shown && p.Box.ContainsPoint(p.Box.WorldToLocal(Pointer)), red = p == _reset && _asking;
                if (over) hit = p;
                p.Lit = Mathf.Lerp(p.Lit, over ? 1f : 0f, Follow(30f));
                p.Hit = Mathf.Lerp(p.Hit, 0f, Follow(9f));
                p.Red = Mathf.Lerp(p.Red, red ? 1f : 0f, Follow(18f));
                p.Chosen = Mathf.Lerp(p.Chosen, p.On ? 1f : 0f, Follow(18f));
                // Under the question it is the time left to answer.
                float line = red ? 1f - Mathf.Clamp01((Time.unscaledTime - _armed) / ArmedSeconds) : p.Chosen;
                p.Line.style.opacity = red ? 0.7f : p.Chosen;
                Size(p.Line, line, 1f);
                p.Box.style.backgroundColor = p.Red > 0.01f ? Alpha(Color.Lerp(Danger, Color.white, 0.1f * p.Lit), p.Red) : Alpha(Color.white, 0.09f * p.Lit + 0.16f * p.Hit);
                Color ink = Alpha(Color.white, p.Off ? 0.18f : Mathf.Lerp(0.6f, 1f, Mathf.Max(p.Lit, p.Chosen, p.Red)));
                if (p.Text.style.color.value == ink) continue;
                p.Text.style.color = ink;
                p.Box.MarkDirtyRepaint();
            }
            if (clicked && hit != _reset) _armed = float.MinValue;
            if (clicked && _choosing) Choose(false);
            if (!clicked || hit == null) return;
            hit.Hit = 1f;
            hit.Do();
        }

#if DEBUG
        /// <summary>Nothing in it is on its way.</summary>
        internal bool Rests => _all.All(p => p.There == (p.Shown ? 1f : 0f) && (!p.Shown || p.X == p.ToX && p.Now == p.ToWide));
#endif
    }
}
