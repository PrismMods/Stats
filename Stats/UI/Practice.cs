using System;
using System.Collections.Generic;
using System.Linq;
using PrismLib.UI.Toolkit;
using Stats.Core;
using UnityEngine;
using UnityEngine.UIElements;
using static PrismLib.UI.Toolkit.ReelKit;
using static Stats.UI.Words;

namespace Stats.UI
{
    /// <summary>What was practised, at every pitch or at some of them.</summary>
    internal sealed class PracticePage : Page
    {
        /// <summary>The lowest and highest pitch shown, in percent; null is all of them. Kept until the window closes, also through days without them.</summary>
        internal static (int Lowest, int Highest)? Chosen;
        // The two cards about sections, there when 100% is one of the pitches, and the map's after them, which else has their room.
        private const int Sections = 6, Map = 8;
        private readonly Tally _all;
        private readonly int[] _pitches;
        private int _from, _to;
        private PitchSlider _slider;
        private Card[] _cards;
        private Rect _room;
        private int _across;
        private float _shown;

        internal PracticePage(Tally all) : base(Looks.Practice, T("Practice"))
        {
            _all = all;
            // All of the bar, however little of it has been played.
            _pitches = Enumerable.Range(1, 10).Select(i => i * 10).Union(all.ByPitch.Keys).OrderBy(p => p).ToArray();
            _to = _pitches.Length - 1;
            if (Chosen is var (lowest, highest) && _pitches.Any(p => p >= lowest && p <= highest))
            {
                _from = Array.FindIndex(_pitches, p => p >= lowest);
                _to = Array.FindLastIndex(_pitches, p => p <= highest);
            }
            _shown = Hundred ? 1f : 0f;
        }
        public override float Length => 0.8f;

        private bool Hundred => Array.IndexOf(_pitches, 100) is int at && at >= _from && at <= _to && at >= 0;
        // With what older versions counted, which has no pitch.
        private bool Every => _from == 0 && _to == _pitches.Length - 1;

        private (string Caption, string Value, Open Open)[] Values()
        {
            Tally of = Every ? _all : _all.Between(_pitches[_from], _pitches[_to]), sections = _all.Between(100, 100);
            MapTally map = of.Favourite;
            return new[]
            {
                ("Time", Format.Time(of.Seconds, Korean), Details.PracticeTime), ("Keypresses", Format.Count(of.Presses), Details.PracticePresses), ("Practice runs", Format.Count(of.Attempts), Details.PracticeRuns),
                ("Longest perfect combo", Format.Count(of.Streak), Details.PracticeCombo), ("Average XAcc", Pages.Accuracy(of), Details.PracticeAccuracy), ("Levels practiced", Format.Count(of.Maps.Count), Details.PracticeMaps),
                ("No-miss sections", Format.Count(sections.NoMissSections), Details.PracticeNoMiss), ("Pure perfect sections", Format.Count(sections.PureSections), Details.PracticePure),
                ("Most played level", map != null ? Pages.Name(map) : T("None yet"), Details.PracticeMap),
            };
        }

        protected override void Create()
        {
            Heading = new Headline(Root, Title, Number);
            _slider = new PitchSlider(Root, Look, _from, _to, Choose, _pitches.Select(p => p + "%").ToArray(),
                _pitches.Select(p => !_all.ByPitch.TryGetValue(p, out Tally played) ? null : played.Difficulty is string most ? T(most) : "").ToArray());
            _cards = Values().Select((v, i) => new Card(Root, Look, v.Value, v.Caption, v.Open, i >= Sections && i < Map ? T("100 pitch, Strict") : null)).ToArray();
        }

        private void Choose(int from, int to)
        {
            _from = from;
            _to = to;
            // At an end it stays at the end, also where that is another pitch.
            Chosen = Every ? ((int, int)?)null : (from == 0 && to > 0 ? int.MinValue : _pitches[from], to == _pitches.Length - 1 && from < to ? int.MaxValue : _pitches[to]);
            var values = Values();
            for (int i = 0; i < _cards.Length; i++) _cards[i].Change(values[i].Value);
            Lay();
        }

        protected override void Arrange(float width, float view)
        {
            ArrangeHeading(width, view);
            float y = Top + 24f * K;
            y += _slider.Arrange(Side, y, width - Side * 2f, K);
            _across = width > view * 1.05f ? 3 : 2;
            _room = new Rect(Side, y, width - Side * 2f, view * 0.93f - y);
            Lay();
        }

        // Place i of so many; the last one takes what is left of its row.
        private Rect Cell(int i, int count)
        {
            float gap = Mathf.Max(6f, 10f * K), wide = (_room.width - gap * (_across - 1)) / _across;
            int down = (count + _across - 1) / _across, column = i % _across, left = i == count - 1 ? _across - column : 1;
            float high = (_room.height - gap * (down - 1)) / down;
            return new Rect(_room.x + column * (wide + gap), _room.y + i / _across * (high + gap), wide * left + gap * (left - 1), high);
        }

        private void Lay()
        {
            float u = Mathf.SmoothStep(0f, 1f, _shown);
            for (int i = 0; i < _cards.Length; i++)
            {
                bool section = i >= Sections && i < Map;
                Rect with = Cell(i, _cards.Length), without = section ? with : Cell(i == Map ? Sections : i, _cards.Length - 2);
                Vector2 at = Vector2.Lerp(without.position, with.position, u), size = Vector2.Lerp(without.size, with.size, u);
                _cards[i].Arrange(at.x, at.y, size.x, size.y, 60f * K, Mathf.Max(14f, 19f * K), 34f * K);
                if (section) _cards[i].Shown = u;
            }
        }

        public override void Pose(float t)
        {
            Heading.Pose(t);
            _slider.Pose(t, 2f);
            for (int i = 0; i < _cards.Length; i++) _cards[i].Pose(t, 3f + i);
        }

        public override void Idle()
        {
            _slider.Idle();
            float to = Hundred ? 1f : 0f;
            if (_shown != to)
            {
                _shown = Anim.Duration == 0 ? to : Mathf.MoveTowards(_shown, to, UnityEngine.Time.unscaledDeltaTime / 0.22f);
                Lay();
            }
            foreach (Card card in _cards) card.Idle();
        }
    }

    /// <summary>From one pitch to another, with a stop at every tenth and at each that was played, as far apart as the others however close the pitches are.
    /// Those that were played have larger names, and under each is the difficulty most runs there were played on. The ends are dragged; a click on a pitch's name takes that one alone, and once more all of them.</summary>
    internal sealed class PitchSlider
    {
        private const float High = 72f, Small = 0.8f, Least = 10f;
        private readonly VisualElement _root, _track, _range;
        private readonly VisualElement[] _marks, _knobs;
        private readonly Label _caption;
        private readonly Label[] _names, _under;
        private readonly Action<int, int> _do;
        private readonly bool[] _played;
        private readonly int[] _at;
        private readonly float[] _x = new float[2], _lit = new float[2];
        private float _left, _step, _font, _high;
        // The end being dragged; Either when both are at one stop, until it is clear which way it goes.
        private const int None = -1, Either = 2;
        private int _held = None, _over = None;

        /// <summary>under: nothing for a pitch that was not played.</summary>
        internal PitchSlider(VisualElement parent, ReelLook look, int from, int to, Action<int, int> act, string[] names, string[] under)
        {
            _root = Box("Pitch", parent);
            _at = new[] { from, to };
            _do = act;
            _caption = Text("Caption", _root, T("Pitch"), TextAnchor.MiddleLeft);
            _caption.style.color = Looks.Quiet;
            _track = Box("Track", _root, Looks.Rule);
            _range = Box("Range", _root, look.Accent);
            _marks = names.Select(_ => Box("Mark", _root, Color.white)).ToArray();
            _names = names.Select(name => Text("Name", _root, name, TextAnchor.MiddleCenter)).ToArray();
            _played = under.Select(text => text != null).ToArray();
            _under = under.Select(text => Text("Difficulty", _root, text ?? "", TextAnchor.MiddleCenter)).ToArray();
            _knobs = new[] { 0, 1 }.Select(_ => Box("Knob", _root, look.Accent)).ToArray();
            foreach (VisualElement knob in _knobs) Round(knob, Looks.Corner);
        }

        /// <summary>How much room it takes under y.</summary>
        internal float Arrange(float x, float y, float width, float k)
        {
            _high = Mathf.Max(48f, High * k);
            _font = Mathf.Max(13f, 19f * k);
            float line = _high * 0.21f, below = _high * 0.54f;
            // As large as they all fit beside each other.
            float share = (width - (Measure(_caption, _caption.text) + 1.2f) * _font) / _names.Length;
            _font = Mathf.Clamp(share / (Enumerable.Range(0, _names.Length).Max(i => Wide(i) / _font) + 0.35f), Least, _font);
            float more = _under.Any(u => u.text != "") ? _font * 1.2f : 0f;
            Place(_root, x + width * 0.5f, y + (_high + more) * 0.5f, width, _high + more);
            float caption = Measure(_caption, _caption.text) * _font;
            Set(_caption, _font, caption * 0.5f, line, caption + 2f, _font * 1.4f);
            // The names stand under the middle of their marks.
            int last = _names.Length - 1;
            float half = Mathf.Max(Wide(0), Wide(last)) * 0.5f;
            _left = caption + 22f * k + half;
            _step = (width - half - _left) / last;
            Place(_track, _left + _step * last * 0.5f, line, _step * last, 2f);
            // As long as all of it, and scaled down: a short one would be rounded to the screen's pixels and that scaled up.
            Place(_range, _step * last * 0.5f, line, _step * last, 4f);
            _range.style.transformOrigin = new TransformOrigin(0f, UnityEngine.UIElements.Length.Percent(50f));
            for (int i = 0; i <= last; i++)
            {
                Place(_marks[i], _left + _step * i, line, 2f, Mathf.Round((_played[i] ? 12f : 6f) * Mathf.Max(0.8f, k)));
                Set(_names[i], Letters(i), _left + _step * i, below, Wide(i) + 2f, _font * 1.4f);
                Set(_under[i], _font * Small, _left + _step * i, below + _font * 1.2f, Wide(i) + 2f, _font * 1.4f);
            }
            for (int i = 0; i < 2; i++)
            {
                Place(_knobs[i], 0f, line, Mathf.Max(6f, 8f * k), Mathf.Max(16f, 24f * k));
                _x[i] = _step * _at[i];
            }
            Say();
            Draw();
            return _high + more;
        }

        private float Letters(int i) => _played[i] ? _font : _font * Small;
        private float Wide(int i) => Mathf.Max(Measure(_names[i], _names[i].text) * Letters(i), Measure(_under[i], _under[i].text) * _font * Small);

        private void Draw()
        {
            for (int i = 0; i < 2; i++)
            {
                Move(_knobs[i], _left + _x[i], 0f);
                Size(_knobs[i], 1f + 0.25f * _lit[i], 1f + 0.12f * _lit[i]);
            }
            Move(_range, _left + _x[0], 0f);
            Size(_range, Mathf.Max(0f, _x[1] - _x[0]) / (_step * (_names.Length - 1)), 1f);
        }

        // The chosen ends are always named, then the ends of it all, then whichever find room between those.
        private void Say()
        {
            var shown = new List<int>();
            foreach (int i in new[] { _at[0], _at[1], 0, _names.Length - 1 }.Concat(Enumerable.Range(0, _names.Length)))
                if (!shown.Contains(i) && shown.All(o => Mathf.Abs(o - i) * _step > (Wide(o) + Wide(i)) * 0.5f + _font * 0.5f)) shown.Add(i);
            for (int i = 0; i < _names.Length; i++)
            {
                bool within = i >= _at[0] && i <= _at[1];
                _names[i].style.opacity = shown.Contains(i) ? 1f : 0f;
                _names[i].style.color = Alpha(Color.white, i == _over ? 1f : (within ? 1f : 0.4f) * (_played[i] ? 1f : 0.5f));
                _under[i].style.opacity = shown.Contains(i) ? 1f : 0f;
                _under[i].style.color = Alpha(Color.white, within || i == _over ? 0.6f : 0.3f);
                _marks[i].style.opacity = (within ? 0.8f : 0.3f) * (_played[i] ? 1f : 0.6f);
            }
        }

        private void Go(int from, int to)
        {
            if (from == _at[0] && to == _at[1]) return;
            _at[0] = from;
            _at[1] = to;
            Say();
            _do(from, to);
        }

        internal void Pose(float t, float order) => Motion.Rise(_root, t, order);

        private static readonly Func<bool> Down = () => Input.GetMouseButton(0);

        internal void Idle()
        {
            Vector2 pointer = _root.WorldToLocal(Pointer);
            int last = _marks.Length - 1, stop = Mathf.Clamp(Mathf.RoundToInt((pointer.x - _left) / _step), 0, last);
            bool over = Over && _root.ContainsPoint(pointer) && pointer.x > _left - _font * 2f && pointer.x < _left + _step * last + _font * 2f;
            bool names = over && _held == None && pointer.y > _high * 0.4f;
            // The nearer end, and between two the one on its side.
            int near = _at[0] == _at[1] ? Either : Mathf.Abs(pointer.x - _left - _x[0]) <= Mathf.Abs(pointer.x - _left - _x[1]) ? 0 : 1;
            int named = names && Mathf.Abs(pointer.x - _left - _step * stop) < Wide(stop) * 0.5f + _font * 0.5f ? stop : None;
            if (named != _over) { _over = named; Say(); }
            if (over && StatsScreen.Clicked())
            {
                if (!names) _held = near;
                else if (named != None) { if (_at[0] == named && _at[1] == named) Go(0, last); else Go(named, named); }
            }
            if (_held != None && !InputGate.Exempt(Down)) _held = None;
            if (_held == Either && stop != _at[0]) _held = stop < _at[0] ? 0 : 1;
            if (_held == 0) Go(Mathf.Min(stop, _at[1]), _at[1]);
            else if (_held == 1) Go(_at[0], Mathf.Max(stop, _at[0]));
            for (int i = 0; i < 2; i++)
            {
                bool lit = _held == i || _held == Either || _held == None && over && !names && (near == i || near == Either);
                _x[i] = Mathf.Lerp(_x[i], _step * _at[i], Follow(28f));
                _lit[i] = Mathf.Lerp(_lit[i], lit ? 1f : 0f, Follow(24f));
            }
            Draw();
        }
    }
}
