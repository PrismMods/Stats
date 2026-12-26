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
    /// <summary>A large number from its left edge. Each page has its own kind, which arrives the way of what it counts and then stands still.</summary>
    internal abstract class BigNumber
    {
        private const float Line = 1.16f;
        /// <summary>What its letters give off under the pointer.</summary>
        internal const float Bright = 0.22f;
        protected readonly string Digits;
        /// <summary>As wide as the number and as high as its line.</summary>
        protected readonly VisualElement Area;
        protected float Em, Wide, High;
        /// <summary>Where each character begins, in font sizes, and where the last one ends.</summary>
        protected float[] Pens;
        protected readonly Halo Halo;
        protected Color Light;
        /// <summary>How much of the pointer's light is on it, 0 to 1.</summary>
        protected float Hover;
        private Press _press;
        private Label _probe;
        private float _still;

        protected BigNumber(VisualElement parent, string digits)
        {
            Digits = digits;
            Area = Box("Number", parent);
            Halo = new Halo(digits);
            // Under all of the characters, so that none lies in the light of the next.
            Area.generateVisualContent += context => Halo.Draw(context, i => Alpha(Light, Power(i)));
        }

        /// <summary>What is behind it to click, if anything.</summary>
        internal Press Press { set { _press = value; if (value != null && Big.Lights) value.Glow = Lit; } }
        protected virtual void Lit(float much) { Hover = much; Halo.Load(); Area.MarkDirtyRepaint(); }
        /// <summary>How much light a character gives off: none until it stands still.</summary>
        protected virtual float Power(int character) => Bright * Hover * _still;

        /// <summary>Seconds until it stands still.</summary>
        internal abstract float Length { get; }
        internal void Pose(float t)
        {
            _still = Part(t, Length - 0.2f, 0.2f);
            if (Hover > 0f) Area.MarkDirtyRepaint();
            Step(t);
        }
        protected abstract void Step(float t);
        /// <summary>After its size is known.</summary>
        protected abstract void Lay();

        protected Label Letters(VisualElement parent, string text, Color ink)
        {
            Label l = Big.Text("Text", parent, text);
            l.style.color = Light = ink;
            _probe = _probe ?? l;
            return l;
        }

        /// <summary>Returns the font size it fits at.</summary>
        internal float Arrange(float x, float centerY, float maxSize, float maxWidth)
        {
            Pens = Pens ?? Halo.Starts(_probe, Digits);
            float ratio = Before(Digits.Length);
            Em = Mathf.Min(maxSize, maxWidth / ratio);
            Wide = ratio * Em;
            High = Em * Line;
            Place(Area, x + Wide * 0.5f, centerY, Wide, High);
            _press?.Arrange(x + Wide * 0.5f, centerY, Wide, Em * 0.9f);
            Halo.Arrange(Pens, 0f, High * 0.5f, Em);
            Lay();
            return Em;
        }

        /// <summary>The width of the first characters, in font sizes.</summary>
        protected float Before(int count) => Pens[count];

        /// <summary>A text where it belongs in the number; x: of its box in the area.</summary>
        protected void Stand(Label text, float x = 0f) => Set(text, Em, x - Big.Margin(Digits) * Em + Wide, High * 0.5f, Wide * 2f, High);
    }

    /// <summary>The light the characters of a text give off, to lie under them.</summary>
    internal sealed class Halo
    {
        private readonly string _text;
        private Big.Letter[] _lights;
        private float[] _pens;
        private Vector2 _at;
        private float _em;

        internal Halo(string text) { _text = text; }

        /// <summary>Before they are to be seen: not in the middle of drawing, as it makes fonts and pictures.</summary>
        internal void Load() => _lights = _lights ?? _text.Select(Big.Light).ToArray();
        internal bool Drawn(int character) => _lights[character]?.Drawn != false;

        /// <summary>Where each character begins, in font sizes, and where the last one ends.</summary>
        internal static float[] Starts(Label probe, string text) => Enumerable.Range(0, text.Length + 1)
            // A space at the end is not measured, and what comes after it would begin where the space does.
            .Select(n => n == 0 ? 0f : text[n - 1] == ' ' ? Measure(probe, text.Substring(0, n) + ".") - Measure(probe, ".") : Measure(probe, text.Substring(0, n))).ToArray();

        /// <summary>left: of the first character's ink; centerY: of the line.</summary>
        internal void Arrange(float[] pens, float left, float centerY, float em)
        {
            _pens = pens; _em = em;
            _at = new Vector2(left - Big.Margin(_text) * em, centerY + Big.Middle * em);
        }

        internal void Draw(MeshGenerationContext context, Func<int, Color> light)
        {
            for (int i = 0; _pens != null && _lights != null && i < _text.Length; i++)
            {
                Color tint = light(i);
                if (tint.a <= 0f || _lights[i] == null) continue;
                Rect place = _lights[i].Place;
                Backlight.Net(context, _lights[i].Picture, 1, 1, new Rect(_at + new Vector2(_pens[i] + place.x, place.y) * _em, place.size * _em), (at, part) => (new Vector2(part.x, 1f - part.y), tint));
            }
        }
    }

    /// <summary>What a text on a page gives off under the pointer.</summary>
    internal sealed class Aura
    {
        private readonly VisualElement _area;
        private readonly string _text;
        private readonly Halo _halo;
        private float[] _pens;
        private float _wide, _much;

        /// <summary>Before the text itself, which it lies behind. light: from its first character, 0, to its last, 1.</summary>
        internal Aura(VisualElement parent, string text, Press press, Func<float, Color> light)
        {
            _text = text;
            _halo = new Halo(text);
            _area = Box("Light", parent);
            _area.generateVisualContent += context => _halo.Draw(context, i => Alpha(light((_pens[i] + _pens[i + 1]) * 0.5f / _pens[text.Length]), _pens[i + 1] <= _wide ? BigNumber.Bright * _much : 0f));
            if (press != null && Big.Lights) press.Glow = much => { _much = much; _halo.Load(); _area.MarkDirtyRepaint(); };
        }

        /// <summary>left: of its ink; width: what it is cut off at.</summary>
        internal void Arrange(Label label, float left, float centerY, float em, float width)
        {
            _pens = _pens ?? Halo.Starts(label, _text);
            _wide = width / em + 0.01f;
            Place(_area, left + width * 0.5f, centerY, width, em);
            _halo.Arrange(_pens, 0f, em * 0.5f, em);
        }

        internal void Pose(float part) => _area.style.opacity = part;
    }

    /// <summary>Typed key by key: each digit goes down and comes back up as a key does, a caret runs ahead.</summary>
    internal sealed class TypedNumber : BigNumber
    {
        private const float Press = 0.25f;
        private readonly Label[] _letters;
        private readonly float[] _starts, _ends;
        private readonly VisualElement _caret;
        private readonly Color _ink, _hot;
        private readonly float _typed;

        internal TypedNumber(VisualElement parent, long value, Color ink, Color hot) : base(parent, Format.Count(value))
        {
            _ink = ink; _hot = hot;
            _letters = Digits.Select(c => Letters(Area, c.ToString(), ink)).ToArray();
            _caret = Box("Caret", Area, hot);
            _starts = new float[_letters.Length];
            _ends = new float[_letters.Length];
            // A comma comes with the digit after it.
            float step = Mathf.Min(0.08f, 0.6f / Digits.Count(char.IsDigit)), at = 0.08f;
            for (int i = 0; i < _starts.Length; i++) { _starts[i] = at; if (char.IsDigit(Digits[i])) at += step; }
            _typed = _starts[_starts.Length - 1];
        }

        internal override float Length => _typed + 0.7f;

        protected override void Lay()
        {
            for (int i = 0; i < _letters.Length; i++) { Stand(_letters[i], Before(i) * Em); _ends[i] = Before(i + 1) * Em; }
            Place(_caret, 0f, High * 0.5f, Mathf.Max(2f, Em * 0.03f), Em * 0.76f);
        }

        protected override void Step(float t)
        {
            float at = 0f;
            for (int i = 0; i < _letters.Length; i++)
            {
                bool there = t >= _starts[i];
                float up = OutExpo(Part(t, _starts[i], Press));
                _letters[i].style.opacity = there ? 1f : 0f;
                _letters[i].style.color = Color.Lerp(_hot, _ink, up);
                Move(_letters[i], 0f, (1f - up) * Em * 0.1f);
                if (there) at = _ends[i];
            }
            Move(_caret, at + Em * 0.03f, 0f);
            // One more blink after the last key.
            float since = t - _typed;
            _caret.style.opacity = since < 0.25f || since > 0.42f && since < 0.62f ? 1f : 0f;
        }
    }

    /// <summary>The accuracy of the judgements that are there so far: one kind after another comes in and moves it, in its own colour.</summary>
    internal sealed class AccuracyNumber : BigNumber
    {
        private const float First = 0.06f, Next = 0.09f, Each = 0.3f, Settle = 0.4f;
        private readonly List<Judgement.Kind> _kinds;
        private readonly Label _text;

        /// <summary>accuracy: of all of them, as it stands at the end.</summary>
        internal AccuracyNumber(VisualElement parent, string accuracy, List<Judgement.Kind> kinds) : base(parent, accuracy)
        {
            _kinds = kinds;
            _text = Letters(Area, Digits, Color.white);
            Area.style.transformOrigin = new TransformOrigin(0f, UnityEngine.UIElements.Length.Percent(50f));
        }

        private static float Start(int kind) => First + kind * Next;
        /// <summary>How much of a kind is there, 0 to 1.</summary>
        internal static float Done(float t, int kind) => OutExpo(Part(t, Start(kind), Each));
        private float Last => Start(_kinds.Count - 1);
        internal override float Length => Last + Each + Settle;

        protected override void Lay() => Stand(_text);

        protected override void Step(float t)
        {
            int now = 0;
            double sum = 0, all = 0;
            for (int i = 0; i < _kinds.Count; i++)
            {
                if (t >= Start(i)) now = i;
                if (!(_kinds[i].Weight is double weight)) continue;
                double count = _kinds[i].Count * (double)Done(t, i);
                sum += weight * count; all += count;
            }
            string text = t >= Last + Each ? Digits : Pages.Accuracy(all > 0 ? sum / all : 0);
            if (_text.text != text) _text.text = text;
            _text.style.opacity = Part(t, First, 0.05f);
            _text.style.color = Color.Lerp(_kinds[now].Tint, Color.white, OutExpo(Part(t, Last + Next, Settle)));
            float size = 1f + 0.03f * (1f - OutExpo(Part(t, Start(now), Each)));
            Size(Area, size, size);
        }
    }

    /// <summary>Its digits come down out of the fog one after another; the last one strikes the light behind them.</summary>
    internal sealed class LitNumber : BigNumber
    {
        internal const float First = 0.2f;
        private const float Fall = 0.32f, Settle = 1.6f, Standing = 0.8f, Gravity = 1.5f;
        private struct Spark { public Vector2 From, Speed; public float Size, Life; }
        private readonly VisualElement[] _digits;
        private readonly Label[] _letters;
        private readonly Big.Lining[] _lined;
        // Where on the page each picture begins, in font sizes, for the clouds that pass before the light.
        private readonly Vector2[] _from;
        private readonly float[] _lit = new float[(Across + 1) * (Down + 1)];
        private const int Across = 12, Down = 15;
        private readonly VisualElement[] _pictures;
        private readonly float[] _lands;
        private readonly Spark[] _sparks = new Spark[44];
        private readonly Backlight _behind;
        private readonly int _lamp;
        private readonly Color _ink, _light, _edge;
        private float _t;
        private int _posed;

        /// <summary>behind: the fog of the page, which gets one more light.</summary>
        internal LitNumber(VisualElement parent, Backlight behind, long value, Color ink, Color light) : base(parent, Format.Count(value))
        {
            _ink = ink; _light = light;
            _edge = Color.Lerp(ink, Looks.Lining, 0.4f);
            Halo.Load();
            _behind = behind;
            _lamp = behind.Add();
            // A text's own scale is its size, so each has a box to come down in.
            _digits = Digits.Select(_ => Box("Digit", Area)).ToArray();
            _letters = Digits.Select((c, i) => Letters(_digits[i], c.ToString(), ink)).ToArray();
            // Over them the plain ones are white as they come down, and then cool off; a font that does not give its letters away has only those.
            _lined = Digits.Select(Big.Lined).ToArray();
            _from = new Vector2[_lined.Length];
            _pictures = _digits.Select((d, i) =>
            {
                VisualElement p = Box("Lined", d);
                p.SendToBack();
                if (_lined[i] != null) p.generateVisualContent += context => Lining(context, i);
                return p;
            }).ToArray();
            // A comma comes with the digit after it.
            float step = Mathf.Min(0.14f, 0.45f / Digits.Count(char.IsDigit)), at = First + Fall;
            _lands = new float[_letters.Length];
            for (int i = 0; i < _lands.Length; i++) { _lands[i] = at; if (char.IsDigit(Digits[i])) at += step; }
            Light = light;
            Area.generateVisualContent += Sparks;
        }

        /// <summary>When the last digit lands.</summary>
        internal float Impact => _lands[_lands.Length - 1];
        internal override float Length => Impact + Settle;

        protected override void Lay()
        {
            float[] pens = Pens;
            for (int i = 0; i < _letters.Length; i++)
            {
                Place(_digits[i], (pens[i] + pens[i + 1]) * 0.5f * Em, High * 0.5f, (pens[i + 1] - pens[i]) * Em, High);
                Stand(_letters[i]);
                if (_lined[i] == null) continue;
                Rect at = _lined[i].Near.Place;
                _from[i] = new Vector2(Area.style.left.value.value / Em + pens[i] - Big.Margin(Digits) + at.x, at.y);
                Place(_pictures[i], (at.center.x - Big.Margin(Digits)) * Em, High * 0.5f + (Big.Middle + at.center.y) * Em, at.width * Em, at.height * Em);
            }
            // The first letter's own margin is left out, as in Stand.
            float margin = Big.Margin(Digits);
            _behind.Arrange(_lamp, Digits, pens.Select(p => p - margin).ToArray(), Wide / Em, Area.style.left.value.value, Area.style.top.value.value + High * 0.5f + Big.Middle * Em, Em);
            var random = new System.Random(3);
            float Next(float from, float to) => Mathf.Lerp(from, to, (float)random.NextDouble());
            for (int i = 0; i < _sparks.Length; i++)
            {
                float x = Next(0f, Wide / Em), away = (x / (Wide / Em) - 0.5f) * 2f, angle = Next(-0.9f, 0.9f) + away * 0.6f, speed = Next(0.7f, 2.6f);
                _sparks[i] = new Spark { From = new Vector2(x, Next(-0.3f, 0.3f)), Speed = new Vector2(Mathf.Sin(angle), (i % 4 == 0 ? 0.5f : -1f) * Mathf.Cos(angle)) * speed, Size = Next(0.003f, 0.008f), Life = Next(0.35f, 1f) };
            }
        }

        /// <summary>How far everything around it is thrown by what lands, in pixels.</summary>
        internal float Shake(float t)
        {
            float sum = 0f;
            for (int i = 0; i < _lands.Length; i++)
                if (t > _lands[i]) sum += (i == _lands.Length - 1 ? 1f : 0.3f) * Mathf.Sin((t - _lands[i]) * 46f) * Mathf.Exp(-(t - _lands[i]) * 9f);
            return sum * Em * 0.035f;
        }

        protected override void Step(float t)
        {
            _posed = Time.frameCount;
            float hot = Hot(t);
            for (int i = 0; i < _letters.Length; i++)
            {
                float u = Part(t, _lands[i] - Fall, Fall), after = t - _lands[i];
                // From close before the eye, faster and faster; then it gives a little.
                float size = u < 1f ? 1f + 2.6f * (1f - u * u * u) : 1f - 0.06f * Mathf.Sin(after * 26f) * Mathf.Exp(-after * 9f);
                Size(_digits[i], size, size);
                _digits[i].style.opacity = u * u;
                float white = u < 1f ? 1f : hot;
                // It stays white until its picture is drawn; only what is not in motion waits for it.
                if (_lined[i] != null && !_lined[i].Drawn && t < Length) white = 1f;
                if (_lined[i] == null) { _letters[i].style.color = Color.Lerp(_ink, Color.white, white); continue; }
                _letters[i].style.color = Alpha(Color.white, white);
            }
            Move(Area, 0f, Shake(t));
            Shine(t);
        }

        // 1 as the last digit lands, and then less and less.
        private float Hot(float t) => Mathf.Exp(-Mathf.Max(0f, t - Impact) * 2.6f) * (1f - Part(t, Impact + 1f, 0.6f));

        // A first gleam to come out of, then more with each digit, and all of it with the last. From then on the fog drifts and the light in it breathes.
        private void Shine(float t)
        {
            _t = t;
            bool struck = t > Impact;
            float landed = _lands.Average(at => OutExpo(Part(t, at, 0.3f)));
            float power = 0.1f * Part(t, 0f, First + Fall) + (Standing - 0.1f) * landed * (struck ? 1f : 0.55f) + (struck ? 0.55f * Hot(t) : 0f);
            if (t > Length) power += 0.12f * (0.5f - 0.5f * Mathf.Cos((t - Length) * 1.1f));
            power += 0.15f * landed * Hover;
            _behind.Show(_lamp, power, 1f + (Backlight.Blown - 1f) * OutExpo(Part(t, Impact, Settle)), t);
            Area.MarkDirtyRepaint();
            foreach (VisualElement picture in _pictures) picture.MarkDirtyRepaint();
        }

        // Each comes on as its digit lands, flares up with the last, and then breathes.
        protected override float Power(int digit) => _t < Length && !Halo.Drawn(digit) ? 0f
            : OutExpo(Part(_t, _lands[digit], 0.3f)) * (0.18f * (0.85f + 0.15f * Mathf.Cos(Mathf.Max(0f, _t - Length) * 1.6f)) + (_t > Impact ? 0.14f * Hot(_t) : 0f) + 0.1f * Hover);

        protected override void Lit(float much)
        {
            base.Lit(much);
            // Else it is drawn again in every frame.
            if (Anim.Duration == 0) Shine(_t);
        }

        // The digit, and the light all round its edges: clouds of two sizes pass before it, one against the other, so it swells and dims from place to place and never comes back the same.
        private void Lining(MeshGenerationContext context, int i)
        {
            Big.Lining of = _lined[i];
            if (_t < Length && !of.Drawn) return;
            Rect whole = of.Near.Place, ink = of.Ink.Place;
            Vector2 Uv(Vector2 part) => new Vector2(part.x, 1f - part.y);
            Backlight.Net(context, of.Ink.Picture, 1, 1, new Rect((ink.position - whole.position) * Em, ink.size * Em), (at, part) => (Uv(part), Alpha(_ink * Mathf.Lerp(1.02f, 0.78f, part.y), 1f)));
            var over = new Rect(Vector2.zero, whole.size * Em);
            int n = 0;
            Backlight.Net(context, of.Far.Picture, Across, Down, over, (at, part) =>
            {
                Vector2 on = _from[i] + part * whole.size;
                float clear = 0.6f * Big.Bumps(on.x * 3.4f + _t * 0.62f, on.y * 3.4f + _t * 0.13f) + 0.4f * Big.Bumps(on.x * 6.5f - _t * 0.55f + 40f, on.y * 6.5f - _t * 0.38f + 17f);
                float light = _lit[n++] = Mathf.SmoothStep(0f, 1f, (clear - 0.2f) / 0.45f);
                return (Uv(part), Alpha(_edge, 0.28f + 0.72f * light));
            });
            n = 0;
            Backlight.Net(context, of.Near.Picture, Across, Down, over, (at, part) => (Uv(part), Alpha(_edge, 0.68f + 0.32f * _lit[n++])));
        }

        private void Sparks(MeshGenerationContext context)
        {
            float flown = _t - Impact;
            if (flown <= 0f || flown >= 1f) return;
            ReelMesh.Begin();
            // A streak of light along the number, there and gone.
            float flash = 1f - Part(flown, 0f, 0.5f);
            Gleam(new Vector2(Wide * 0.5f, High * 0.5f), new Vector2(Wide * 0.5f + Em * Mathf.Lerp(0.6f, 2.6f, OutExpo(Part(flown, 0f, 0.4f))), 0f), Em * 0.07f * flash, Alpha(Color.Lerp(_light, Color.white, 0.6f), flash * flash));
            foreach (Spark s in _sparks)
            {
                float left = 1f - flown / s.Life;
                if (left <= 0f) continue;
                // The fog slows them down.
                float gone = (1f - Mathf.Exp(-flown * 2.4f)) / 2.4f;
                Vector2 speed = s.Speed * Mathf.Exp(-flown * 2.4f) + new Vector2(0f, Gravity * flown);
                Vector2 at = s.From + s.Speed * gone + new Vector2(0f, 0.5f * Gravity * flown * flown);
                Gleam(new Vector2(at.x * Em, High * 0.5f + at.y * Em), speed.normalized * Em * (s.Size + 0.045f * speed.magnitude), Em * s.Size, Alpha(Color.Lerp(_light, Color.white, left), Mathf.Min(1f, left * 2f)));
            }
            ReelMesh.End(context);
        }

        // Bright in its middle and nothing at its ends.
        private static void Gleam(Vector2 at, Vector2 along, float thick, Color tint)
        {
            Vector2 across = new Vector2(-along.y, along.x).normalized * thick;
            int middle = ReelMesh.Point(at, tint), a = ReelMesh.Point(at + along, Alpha(tint, 0f)), b = ReelMesh.Point(at + across, Alpha(tint, 0f)),
                c = ReelMesh.Point(at - along, Alpha(tint, 0f)), d = ReelMesh.Point(at - across, Alpha(tint, 0f));
            ReelMesh.Triangle(middle, a, b); ReelMesh.Triangle(middle, b, c); ReelMesh.Triangle(middle, c, d); ReelMesh.Triangle(middle, d, a);
        }

        internal void Idle()
        {
            if (_posed != Time.frameCount && Anim.Duration != 0) Shine(_t + Time.unscaledDeltaTime);
        }
    }

    /// <summary>Falls, hits the ground and shatters; then its pieces are pulled back and it is whole again.</summary>
    internal sealed class BrokenNumber : BigNumber
    {
        private const float Land = 0.28f, Crack = 0.1f, Apart = 0.6f, Back = 0.45f, Late = 0.12f, Whole = Land + Apart + Late + Back, Glow = 0.35f, Gravity = 2.4f, Soft = 0.6f;
        private struct Piece { public Vector2 Middle, Way; public float Start, Home, Turn; }
        // One digit's part of a piece, in font sizes from the start of the line.
        private struct Bit { public int Piece; public Spot[] Outline; }
        private struct Splinter { public Vector2 Speed; public float Size, Turn, Life; }
        private readonly Color _ink;
        private readonly Label _whole;
        private readonly Splinter[] _splinters = new Splinter[16];
        private Big.Letter[] _shapes;
        private float[] _pens;
        private Piece[] _pieces;
        private List<Bit>[] _bits;
        private Vector2 _hit;
        private float _t, _ground;
        private Color _tint;
        private static readonly List<Vertex> Points = new List<Vertex>();
        private static readonly List<ushort> Order = new List<ushort>();

        internal BrokenNumber(VisualElement parent, long value, Color ink) : base(parent, Format.Count(value))
        {
            _ink = ink;
            _whole = Letters(Area, Digits, ink);
            _shapes = Digits.Select(Big.Shape).ToArray();
            // A font that cannot be cut stays whole.
            if (_shapes.Any(s => s == null)) { _shapes = null; return; }
            _whole.style.opacity = 0f;
            Area.generateVisualContent += Draw;
        }

        internal override float Length => _shapes != null ? Whole + Glow : Motion.Next + Motion.Seconds;

        protected override void Lay()
        {
            Stand(_whole);
            _ground = High * 0.5f + Big.Middle * Em;
            if (_shapes != null && _pieces == null) Cut(Enumerable.Range(0, Digits.Length).Select(i => Before(i) - Big.Margin(Digits)).ToArray());
        }

        // pens: where each digit begins.
        private void Cut(float[] pens)
        {
            _pens = pens;
            Rect[] places = _shapes.Select((s, i) => new Rect(_pens[i] + s.Place.x, s.Place.y, s.Place.width, s.Place.height)).ToArray();
            float left = places.Min(p => p.xMin), top = places.Min(p => p.yMin), right = places.Max(p => p.xMax), bottom = places.Max(p => p.yMax);
            // In the foot of one of its digits, a little left of the middle.
            int[] digits = Enumerable.Range(0, Digits.Length).Where(i => char.IsDigit(Digits[i])).ToArray();
            Rect under = places[digits[(digits.Length - 1) / 2]];
            _hit = new Vector2(under.center.x, under.yMax - 0.07f);

            var random = new System.Random(7);
            float Next(float from, float to) => Mathf.Lerp(from, to, (float)random.NextDouble());
            List<Spot[]> cut = Cracks.Cut(right - left, bottom - top, new Spot(_hit.x - left, _hit.y - top), 5);
            _pieces = new Piece[cut.Count];
            _bits = places.Select(_ => new List<Bit>()).ToArray();
            for (int i = 0; i < cut.Count; i++)
            {
                Spot[] outline = cut[i].Select(s => new Spot(s.X + left, s.Y + top)).ToArray();
                var middle = new Vector2(outline.Average(s => s.X), outline.Average(s => s.Y));
                Vector2 off = middle - _hit;
                float far = off.magnitude;
                _pieces[i] = new Piece
                {
                    // The far ones break last and are the first to come back.
                    Middle = middle, Start = Land + Mathf.Min(Crack, far * 0.12f), Home = Land + Apart + Mathf.Max(0f, Late - far * 0.12f),
                    Way = off.normalized * Mathf.Min(0.07f + far * 0.42f, 0.42f) + new Vector2(Next(-0.06f, 0.06f), Next(-0.07f, 0.03f)),
                    Turn = Next(-1f, 1f) * Mathf.Lerp(150f, 40f, far * 1.6f),
                };
                for (int d = 0; d < places.Length; d++)
                {
                    Spot[] inside = Cracks.Within(outline, places[d].xMin, places[d].yMin, places[d].xMax, places[d].yMax);
                    if (inside.Length > 0) _bits[d].Add(new Bit { Piece = i, Outline = inside });
                }
            }
            for (int i = 0; i < _splinters.Length; i++)
            {
                float angle = Next(-2.9f, -0.25f), speed = Next(0.5f, 1.7f);
                _splinters[i] = new Splinter { Speed = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * speed, Size = Next(0.008f, 0.024f), Turn = Next(-9f, 9f), Life = Next(0.4f, 0.8f) };
            }
        }

        protected override void Step(float t)
        {
            if (_shapes == null) { Motion.Rise(_whole, t, 1f); return; }
            _t = t;
            float down = Part(t, 0f, Land), since = Mathf.Max(0f, t - Land);
            // Faster and faster, then a short shake.
            float y = down < 1f ? -0.42f * (1f - down * down) : 0.02f * Mathf.Sin(since * 42f) * Mathf.Exp(-since * 13f);
            Move(Area, 0f, y * Em);
            Area.style.opacity = Part(t, 0f, 0.12f);
            // It lights up when it is whole again.
            _tint = t < Whole ? _ink : Color.Lerp(Color.white, _ink, 0.35f + 0.65f * Part(t, Whole, Glow));
            Area.MarkDirtyRepaint();
        }

        private void Draw(MeshGenerationContext context)
        {
            if (_pieces == null || _t <= 0f) return;
            for (int d = 0; d < _shapes.Length; d++) { Letter(d); Send(context, _shapes[d].Picture); }
            Splinters();
            Send(context, null);
        }

        private Vector2 At(Vector2 p) => new Vector2(p.x * Em, _ground + p.y * Em);

        // One digit, whole until it lands and after it is mended.
        private void Letter(int d)
        {
            Points.Clear(); Order.Clear();
            Rect place = _shapes[d].Place;
            place.x += _pens[d];
            if (_t >= Land && _t < Whole) { foreach (Bit bit in _bits[d]) One(bit, place); return; }
            Corner(place.xMin, place.yMin); Corner(place.xMax, place.yMin); Corner(place.xMax, place.yMax); Corner(place.xMin, place.yMax);
            Fan(0, 4);
            void Corner(float x, float y) => Point(At(new Vector2(x, y)), Uv(new Vector2(x, y), place), 1f);
        }

        // Its picture is upright, the page counts downwards.
        private static Vector2 Uv(Vector2 p, Rect place) => new Vector2(Mathf.Clamp01((p.x - place.x) / place.width), Mathf.Clamp01((place.yMax - p.y) / place.height));

        private void One(Bit bit, Rect place)
        {
            Piece piece = _pieces[bit.Piece];
            // Out at once and slower and slower, sinking a little; back faster and faster.
            float since = Part(_t, piece.Start, Apart), left = 1f - since, back = Part(_t, piece.Home, Back), far = (1f - left * left * left) * (1f - back * back * back);
            Vector2 off = (piece.Way + new Vector2(0f, 0.12f * since * since)) * far;
            float turn = piece.Turn * far;
            float sin = Mathf.Sin(turn * Mathf.Deg2Rad), cos = Mathf.Cos(turn * Mathf.Deg2Rad);
            int n = bit.Outline.Length, first = Points.Count;
            // Its edge fades out over about a pixel, half of it on each side.
            for (int ring = 0; ring < 2; ring++)
                for (int i = 0; i < n; i++)
                {
                    Vector2 p = V(bit.Outline[i]), a = Inward(p - V(bit.Outline[(i + n - 1) % n])), b = Inward(V(bit.Outline[(i + 1) % n]) - p);
                    p += (a + b) / Mathf.Max(0.4f, 1f + Vector2.Dot(a, b)) * ((ring == 0 ? Soft : -Soft) / Em);
                    Vector2 r = p - piece.Middle;
                    Point(At(piece.Middle + off + new Vector2(r.x * cos - r.y * sin, r.x * sin + r.y * cos)), Uv(p, place), ring == 0 ? 1f : 0f);
                }
            Fan(first, n);
            for (int i = 0; i < n; i++)
            {
                int j = (i + 1) % n;
                Triangle(first + i, first + n + i, first + n + j);
                Triangle(first + i, first + n + j, first + j);
            }
        }

        private void Splinters()
        {
            Points.Clear(); Order.Clear();
            float flown = _t - Land;
            if (flown <= 0f) return;
            foreach (Splinter s in _splinters)
            {
                float left = 1f - flown / s.Life;
                if (left <= 0f) continue;
                Vector2 at = _hit + s.Speed * flown + new Vector2(0f, Gravity * flown * flown);
                int first = Points.Count;
                for (int i = 0; i < 3; i++)
                {
                    float angle = s.Turn * flown + i * 2.1f + s.Life;
                    Point(At(at + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * s.Size), Vector2.zero, left);
                }
                Triangle(first, first + 1, first + 2);
            }
        }

        private static Vector2 V(Spot s) => new Vector2(s.X, s.Y);

        // Of an edge of a piece wound clockwise on screen.
        private static Vector2 Inward(Vector2 edge) => new Vector2(-edge.y, edge.x).normalized;

        private void Point(Vector2 at, Vector2 uv, float shown) =>
            Points.Add(new Vertex { position = new Vector3(at.x, at.y, Vertex.nearZ), uv = uv, tint = Alpha(_tint, shown) });

        private static void Fan(int first, int count) { for (int i = 2; i < count; i++) Triangle(first, first + i - 1, first + i); }

        // Unity shows only triangles wound clockwise.
        private static void Triangle(int a, int b, int c)
        {
            Vector3 p = Points[a].position, q = Points[b].position, r = Points[c].position;
            bool turned = (q.x - p.x) * (r.y - p.y) - (q.y - p.y) * (r.x - p.x) < 0f;
            Order.Add((ushort)a); Order.Add((ushort)(turned ? c : b)); Order.Add((ushort)(turned ? b : c));
        }

        private static void Send(MeshGenerationContext context, Texture picture)
        {
            if (Order.Count == 0) return;
            MeshWriteData mesh = context.Allocate(Points.Count, Order.Count, picture);
            foreach (Vertex p in Points) mesh.SetNextVertex(p);
            foreach (ushort i in Order) mesh.SetNextIndex(i);
        }
    }
}
