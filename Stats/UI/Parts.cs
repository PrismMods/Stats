using System;
using System.Collections.Generic;
using System.Linq;
using PrismLib.UI.Toolkit;
using Stats.Core;
using System.Text.RegularExpressions;
using UnityEngine;
using UnityEngine.UIElements;
using static PrismLib.UI.Toolkit.ReelKit;

namespace Stats.UI
{
    /// <summary>A page's title rising out of its own line, its place among the pages, and a hairline under both.</summary>
    internal sealed class Headline
    {
        /// <summary>Beside a clipped text, so that its first letter keeps its soft edge.</summary>
        internal const float Slack = 4f;
        private readonly VisualElement _clip, _line;
        private readonly Label _label, _index;
        private float _size, _ratio = float.NaN;

        internal Headline(VisualElement parent, string title, string number)
        {
            _clip = Box("Heading", parent);
            _clip.style.overflow = Overflow.Hidden;
            _label = Big.Text("Title", _clip, title);
            _index = Text("Index", _clip, number, TextAnchor.MiddleRight);
            _index.style.color = Looks.Quiet;
            _line = Box("Rule", parent, Looks.Rule);
            _line.style.transformOrigin = new TransformOrigin(0f, UnityEngine.UIElements.Length.Percent(50f));
        }

        /// <summary>The title's own middle, height of its letters and width, once it is arranged.</summary>
        internal float Middle { get; private set; }
        internal float Size => _size;
        internal float Wide => _ratio * _size;

        /// <summary>Returns where the rest may start.</summary>
        internal float Arrange(float x, float y, float width, float max)
        {
            _size = Fit(_label, ref _ratio, max, width * 0.8f);
            Middle = y + _size * 0.675f;
            float high = _size * 1.35f, small = Mathf.Clamp(_size * 0.3f, 13f, 20f);
            Set(_label, _size, Slack + width * 0.5f - Big.Margin(_label.text) * _size, high * 0.5f, width, high);
            Set(_index, small, Slack + width * 0.5f, high * 0.5f, width, high);
            Place(_clip, x + (width - Slack) * 0.5f, y + high * 0.5f, width + Slack, high);
            Place(_line, x + width * 0.5f, y + high + 8f, width, 1f);
            return y + high + 8f;
        }

        internal void Pose(float t)
        {
            float rise = Motion.In(t, 0f);
            Move(_label, 0f, (1f - rise) * _size);
            _index.style.opacity = rise;
            ReelKit.Size(_line, rise, 1f);
        }
    }

    /// <summary>A few values in columns, each under its caption and a hairline. A click on one opens its details, if it has some.</summary>
    internal sealed class Facts
    {
        private sealed class Fact { public Press Press; public VisualElement Box, Line; public Label Caption, Value; public float CaptionRatio = float.NaN, ValueRatio = float.NaN; }
        private readonly List<Fact> _facts = new List<Fact>();

        internal Facts(Page page, params (string Caption, string Value, Open Open)[] facts)
        {
            foreach (var (caption, value, open) in facts)
            {
                var f = new Fact { Press = page.Opens(open), Box = Box("Fact", page.Root) };
                f.Line = Box("Rule", f.Box, Looks.Rule);
                f.Caption = Text("Caption", f.Box, caption, TextAnchor.MiddleLeft);
                f.Caption.style.color = Looks.Quiet;
                f.Value = Text("Value", f.Box, value, TextAnchor.MiddleLeft);
                f.Value.style.unityFontStyleAndWeight = FontStyle.Bold;
                f.Value.style.overflow = Overflow.Hidden;
                f.Value.style.textOverflow = TextOverflow.Ellipsis;
                _facts.Add(f);
            }
        }

        /// <summary>centerY is the middle of the row; size the value's.</summary>
        internal void Arrange(float left, float width, float centerY, float size)
        {
            // The hairlines end before the next begins.
            float gap = Mathf.Min(24f, width * 0.02f), each = (width + gap) / _facts.Count, inner = each - gap;
            float small = Mathf.Max(13f, size * 0.52f), pad = size * 0.35f, high = pad + small * 1.5f + size * 1.4f;
            for (int i = 0; i < _facts.Count; i++)
            {
                Fact f = _facts[i];
                Place(f.Box, left + i * each + inner * 0.5f, centerY, inner, high);
                f.Press?.Arrange(left + i * each + inner * 0.5f, centerY, inner, high);
                Place(f.Line, inner * 0.5f, 0.5f, inner, 1f);
                Set(f.Caption, Fit(f.Caption, ref f.CaptionRatio, small, inner), inner * 0.5f, pad + small * 0.75f, inner, small * 1.5f);
                // A very long title is cut short instead of shrunk to nothing.
                float big = Mathf.Max(Fit(f.Value, ref f.ValueRatio, size, inner), Mathf.Min(size, 15f));
                Set(f.Value, big, inner * 0.5f, high - size * 0.7f, inner, size * 1.4f);
            }
        }

        internal void Pose(float t, float order)
        {
            for (int i = 0; i < _facts.Count; i++) Motion.Rise(_facts[i].Box, t, order + i);
        }
    }

    /// <summary>Words in a row to click, the chosen one with a line under it, as in the bar at the top.</summary>
    internal sealed class Choices
    {
        // Beside each word, in heights of the letters.
        internal const float Inset = 0.6f;
        private const float Gap = 0.2f, High = 1.8f;
        private sealed class Choice { public VisualElement Box, Line; public Label Text; public float Lit; }
        private readonly VisualElement _root;
        private readonly Choice[] _all;
        private readonly Action<int> _do;
        private readonly int _on;

        /// <summary>on: the chosen one, or -1 for words that only do something.</summary>
        internal Choices(VisualElement parent, int on, Action<int> act, params string[] words)
        {
            _root = Box("Choices", parent);
            _on = on;
            _do = act;
            _all = words.Select((word, i) =>
            {
                var c = new Choice { Box = Box("Choice", _root) };
                Round(c.Box, Looks.Corner);
                c.Text = Text("Text", c.Box, word, TextAnchor.MiddleCenter);
                if (i == on) c.Line = Box("Line", c.Box, Color.white);
                return c;
            }).ToArray();
        }

        internal bool Shown { set => _root.style.display = value ? DisplayStyle.Flex : DisplayStyle.None; }

        /// <summary>In heights of the letters.</summary>
        internal float Width => _all.Sum(c => Measure(c.Text, c.Text.text) + Inset * 2f + Gap) - Gap;

        /// <summary>right: where the last word ends.</summary>
        internal void Arrange(float right, float centerY, float font)
        {
            float width = Width * font, high = High * font, x = 0f;
            Place(_root, right + Inset * font - width * 0.5f, centerY, width, high);
            foreach (Choice c in _all)
            {
                float wide = (Measure(c.Text, c.Text.text) + Inset * 2f) * font;
                Place(c.Box, x + wide * 0.5f, high * 0.5f, wide, high);
                Set(c.Text, font, wide * 0.5f, high * 0.5f, wide, high);
                if (c.Line != null) Place(c.Line, wide * 0.5f, high - 1f, wide - Inset * 2f * font, 2f);
                x += wide + Gap * font;
            }
        }

        internal void Pose(float t, float order) => Motion.Rise(_root, t, order);

        internal void Idle()
        {
            int hit = -1;
            for (int i = 0; i < _all.Length; i++)
            {
                Choice c = _all[i];
                bool over = Over && c.Box.ContainsPoint(c.Box.WorldToLocal(Pointer));
                if (over) hit = i;
                c.Lit = Mathf.Lerp(c.Lit, over ? 1f : 0f, Follow(30f));
                c.Box.style.backgroundColor = Alpha(Color.white, 0.09f * c.Lit);
                c.Text.style.color = Alpha(Color.white, i == _on ? 1f : over ? 0.95f : 0.6f);
            }
            if (hit >= 0 && hit != _on && StatsScreen.Clicked()) _do(hit);
        }
    }

    /// <summary>A number to type over, between the words around it.</summary>
    internal sealed class NumberField
    {
        // Beside the number, in heights of the letters.
        private const float Inset = 0.45f, Gap = 0.2f, High = 1.5f;
        private static readonly Func<bool> Escape = () => Input.GetKey(KeyCode.Escape);
        private readonly VisualElement _root, _box;
        private readonly Label _before, _after;
        private readonly TextField _field;
        private readonly string _widest;
        private readonly Func<string> _value;
        private string _was;   // what stood there when it was clicked, null while it is not
        private float _lit;

        /// <summary>words: with {0} where the number stands. widest: the longest number. type: takes what was typed; what it did not take goes back.</summary>
        internal NumberField(VisualElement parent, string words, string widest, Func<string> value, Action<string> type)
        {
            _widest = widest;
            _value = value;
            int at = words.IndexOf("{0}", StringComparison.Ordinal);
            _root = Box("Number", parent);
            _before = Text("Before", _root, words.Substring(0, at).TrimEnd(), TextAnchor.MiddleLeft);
            _after = Text("After", _root, words.Substring(at + 3), TextAnchor.MiddleLeft);
            _before.style.unityFontStyleAndWeight = _after.style.unityFontStyleAndWeight = FontStyle.Bold;
            _box = Box("Box", _root);
            Round(_box, Looks.Corner);
            _field = new TextField { name = "Field", maxLength = 6 };
            _field.style.position = Position.Absolute;
            _field.style.marginLeft = _field.style.marginRight = _field.style.marginTop = _field.style.marginBottom = 0f;
            _field.style.unityFontStyleAndWeight = FontStyle.Bold;
            // Only a click gives it the keys: Unity's arrow keys would go to the first field there is instead of turning the page.
            _field.Query<VisualElement>().ForEach(part => part.tabIndex = -1);
            Skin.When<TextField>(_field, Bare);
            Cursors.Set(_field, Cursors.Kind.Text);
            void Take()
            {
                if (_was == null) return;
                if (_field.value != _was) type(_field.value);
                Say();
                _was = _field.value;
            }
            _field.RegisterCallback<FocusInEvent>(_ => _was = _field.value);
            // Escape takes the focus away before the field hears of the key.
            _field.RegisterCallback<BlurEvent>(_ => { if (!InputGate.Exempt(Escape)) Take(); Say(); _was = null; });
            _field.RegisterCallback<KeyDownEvent>(e => { if (e.keyCode == KeyCode.Return || e.keyCode == KeyCode.KeypadEnter) _field.Blur(); }, TrickleDown.TrickleDown);
            _box.Add(_field);
            Say();
        }

        // Only its text and its caret.
        private static void Bare(TextField field)
        {
            Skin.Field(field);
            VisualElement input = field.Q(className: "unity-base-text-field__input") ?? field.Q("unity-text-input");
            if (input == null) return;
            // Or it would get its own box back, over this one, as soon as it is pointed at or clicked.
            Facet.Paint.Forget(input);
            input.style.backgroundColor = Color.clear;
            input.style.borderLeftWidth = input.style.borderRightWidth = input.style.borderTopWidth = input.style.borderBottomWidth = 0f;
            input.style.paddingLeft = input.style.paddingRight = input.style.paddingTop = input.style.paddingBottom = 0f;
            input.style.marginLeft = input.style.marginRight = input.style.marginTop = input.style.marginBottom = 0f;
            input.style.flexGrow = 1f;
            input.style.color = Color.white;
            foreach (VisualElement part in input.Query<VisualElement>().ToList()) 
            {
                part.style.unityTextAlign = TextAnchor.MiddleCenter;
                part.style.color = Color.white;
                if (part != input) part.style.height = Length.Percent(100f);   // else it is as high as the text, at the top
            }
        }

        /// <summary>Shows the value as it is now.</summary>
        internal void Say() => _field.SetValueWithoutNotify(_value());

        /// <summary>Takes what is being typed, and lets go of the keys.</summary>
        internal void Leave() { if (_was != null) _field.Blur(); }

        private float Number => Measure(_after, _widest) + Inset * 2f;
        private float Before => _before.text == "" ? 0f : Measure(_before, _before.text) + Gap;
        /// <summary>In heights of the letters.</summary>
        internal float Width => Before + Number + Gap + Measure(_after, _after.text);

        /// <summary>left: where its first word begins.</summary>
        internal void Arrange(float left, float centerY, float font)
        {
            float wide = Width * font, high = High * font, number = Number * font, x = Before * font, after = Measure(_after, _after.text) * font;
            Place(_root, left + wide * 0.5f, centerY, wide, high);
            Set(_before, font, x * 0.5f, high * 0.5f, x, high);
            Place(_box, x + number * 0.5f, high * 0.5f, number, high);
            Place(_field, number * 0.5f, high * 0.5f, number, high);
            _field.style.fontSize = font;
            Set(_after, font, x + number + Gap * font + after * 0.5f, high * 0.5f, after, high);
        }

        internal void Pose(float t, float order) => Motion.Rise(_root, t, order);

        internal void Idle()
        {
            bool over = Over && _box.ContainsPoint(_box.WorldToLocal(Pointer));
            if (!over && StatsScreen.Clicked()) Leave();
            _lit = Mathf.Lerp(_lit, _was != null ? 1f : over ? 0.5f : 0f, Follow(30f));
            _box.style.backgroundColor = Alpha(Color.white, 0.06f + 0.06f * _lit);
        }
    }

    /// <summary>A value on a flat card. Under the pointer it is lighter, with a line along its foot, and a click opens its details.</summary>
    internal sealed class Card
    {
        private readonly VisualElement _body, _edge, _icon;
        private readonly Label _name, _detail, _note;
        private readonly Color _still, _lit;
        private readonly Open _open;
        private float _hover, _nameRatio = float.NaN, _detailRatio = float.NaN, _in = 1f, _shown = 1f, _said = 1f, _noteRatio = float.NaN;

        /// <summary>caption: in English, by which it gets its icon. note: what the value is of, small at the top.</summary>
        internal Card(VisualElement parent, ReelLook look, string value, string caption, Open open, string note = null)
        {
            _open = open;
            _still = look.Surface;
            _lit = Color.Lerp(look.Surface, Color.white, 0.07f);
            _body = Box("Card " + caption, parent);
            _body.style.overflow = Overflow.Hidden;
            Round(_body, Looks.Corner);
            _icon = Icons.Make(_body, caption, look.Accent);
            _name = Big.Text("Name", _body, value, TextAnchor.LowerLeft);
            _detail = Text("Detail", _body, Words.T(caption), TextAnchor.LowerLeft);
            _detail.style.color = Looks.Quiet;
            if (note != null)
            {
                _note = Text("Note", _body, note, TextAnchor.MiddleLeft);
                _note.style.color = Alpha(Color.white, 0.45f);
            }
            _name.style.overflow = _detail.style.overflow = Overflow.Hidden;
            _name.style.textOverflow = _detail.style.textOverflow = TextOverflow.Ellipsis;
            _edge = Box("Edge", _body, look.Accent);
            _edge.style.transformOrigin = new TransformOrigin(0f, UnityEngine.UIElements.Length.Percent(50f));
        }

        /// <summary>For a number that goes on counting. It has room for any digits, so it keeps its size until there are more of them.</summary>
        internal string Value
        {
            set
            {
                if (_name.text == value) return;
                _name.text = value;
                if (Shape(value).Length <= _shape.Length) return;
                Counts();
                _again?.Invoke();
            }
        }
        /// <summary>Its value will go on counting.</summary>
        internal void Counts() { _shape = Shape(_name.text); _nameRatio = float.NaN; }
        // Two digits also where there is one: after a clock's 9 comes its 10.
        private static string Shape(string value) => Regex.Replace(value, "[0-9]+", number => new string('0', Mathf.Max(2, number.Length)));
        private string _shape = "";
        private Action _again;

        /// <summary>Another value than it was made with, fitted anew when it is next arranged.</summary>
        internal void Change(string value)
        {
            if (_name.text == value) return;
            _name.text = value;
            _nameRatio = float.NaN;
            _said = 0f;
        }

        /// <summary>1 when it is there, 0 when it is not.</summary>
        internal float Shown { set { _shown = value; _body.style.opacity = _in * _shown; } }

        internal void Arrange(float x, float y, float width, float height, float valueSize, float captionSize, float iconSize)
        {
            _again = () => Arrange(x, y, width, height, valueSize, captionSize, iconSize);
            if (_shape != "" && float.IsNaN(_nameRatio)) _nameRatio = Enumerable.Range(0, 10).Max(d => Measure(_name, _shape.Replace('0', (char)('0' + d))));
            Place(_body, x + width * 0.5f, y + height * 0.5f, width, height);
            float pad = Mathf.Min(22f, height * 0.16f), inner = width - pad * 2f;
            float big = Mathf.Max(Fit(_name, ref _nameRatio, Mathf.Min(valueSize, height * 0.3f), inner), Mathf.Min(14f, valueSize));
            float small = Mathf.Max(Fit(_detail, ref _detailRatio, captionSize, inner), Mathf.Min(13f, captionSize)), low = height - pad - small * 1.3f;
            Set(_name, big, width * 0.5f - Big.Margin(_name.text) * big, low - big * 0.6f, inner, big * 1.2f);
            Set(_detail, small, width * 0.5f, height - pad - small * 0.65f, inner, small * 1.3f);
            // In the corner over the text; where that is too low, beside the caption, which is the shorter line.
            float free = low - big * 1.2f - pad, icon = Mathf.Min(free, iconSize), middle = pad + icon * 0.5f;
            if (free < 14f) { icon = small * 1.2f; middle = height - pad - small * 0.65f; }
            Place(_icon, width - pad - icon * 0.5f, middle, icon, icon);
            if (_note != null)
            {
                // Beside the icon; without a line of its own there it would run into the value.
                float room = inner - icon * 1.3f, tiny = Fit(_note, ref _noteRatio, Mathf.Max(11f, captionSize * 0.8f), room);
                _note.style.display = free < tiny * 1.2f ? DisplayStyle.None : DisplayStyle.Flex;
                Set(_note, tiny, pad + room * 0.5f, middle, room, tiny * 1.4f);
            }
            Place(_edge, width * 0.5f, height - 1f, width, 2f);
        }

        internal void Pose(float t, float order)
        {
            _in = Motion.Rise(_body, t, order);
            if (_shown < 1f) Shown = _shown;
        }

        internal void Idle()
        {
            if (_said < 1f)
            {
                _said = Mathf.Min(1f, _said + Time.unscaledDeltaTime / 0.18f);
                _name.style.opacity = 0.2f + 0.8f * OutExpo(_said);
            }
            bool over = Over && _shown > 0.5f && _body.worldBound.Contains(Pointer);
            if (over && _open != null && StatsScreen.Clicked()) StatsScreen.Look(_open);
            _hover = Mathf.Lerp(_hover, over ? 1f : 0f, Follow(24f));
            _body.style.backgroundColor = Color.Lerp(_still, _lit, _hover);
            Size(_edge, _hover < 0.004f ? 0f : _hover, 1f);
        }
    }

    /// <summary>A whole keyboard, each key as bright as it was used. A click on a key shows its count on a tag, until the next click.</summary>
    internal sealed class KeyboardHeat
    {
        private const float Gap = 0.07f, Corner = 0.05f;
        private readonly VisualElement _root;
        private readonly ReelLook _look;
        private readonly Dictionary<string, long> _counts;
        private readonly long _most;
        private readonly VisualElement[] _keys;
        private readonly Label[] _names;
        private readonly VisualElement _tag;
        private readonly Label _count;
        private float _cell, _posed, _since;
        private int _hover = -1, _picked = -1;

        internal KeyboardHeat(VisualElement parent, ReelLook look, Dictionary<string, long> counts)
        {
            _look = look;
            _counts = new Dictionary<string, long>(counts);
            _most = Math.Max(1, Keyboard.Keys.Max(k => counts.TryGetValue(k.Name, out long n) ? n : 0));
            _root = Box("Keyboard", parent);
            _keys = Keyboard.Keys.Select(k => Box("Key", _root)).ToArray();
            // As on a keyboard: where they are says that they are of the number pad.
            _names = Keyboard.Keys.Select((k, i) => Text("Name", _keys[i], k.Name.StartsWith("Num") && k.Name != "NumLk" ? k.Name.Substring(3) : k.Name, TextAnchor.MiddleCenter)).ToArray();
            _tag = Box("Tag", _root, Color.white);
            _tag.style.display = DisplayStyle.None;
            _count = Text("Count", _tag, "", TextAnchor.MiddleCenter);
            _count.style.color = look.Back;
            _count.style.unityFontStyleAndWeight = FontStyle.Bold;
        }

        private long Count(int key) => _counts.TryGetValue(Keyboard.Keys[key].Name, out long n) ? n : 0;

        // By the square root: the few keys that do all the playing would leave the rest black otherwise.
        private float Heat(int key) => Mathf.Sqrt(Count(key) / (float)_most);

        internal void Arrange(float left, float centerY, float width, float height)
        {
            _cell = Mathf.Min(width / Keyboard.Width, height / Keyboard.Height);
            Place(_root, left + Keyboard.Width * _cell * 0.5f, centerY, Keyboard.Width * _cell, Keyboard.Height * _cell);
            for (int i = 0; i < _names.Length; i++)
            {
                Keyboard.Key k = Keyboard.Keys[i];
                float size = _cell * 0.36f, wide = Measure(_names[i], _names[i].text) * size, room = (k.Width - Gap * 3f) * _cell;
                if (wide > room) size *= room / wide;
                float across = (k.Width - Gap) * _cell, high = (k.Height - Gap) * _cell;
                Place(_keys[i], (k.X + k.Width * 0.5f) * _cell, (k.Y + k.Height * 0.5f) * _cell, across, high);
                Round(_keys[i], Mathf.Max(Looks.Corner, Corner * _cell));
                Set(_names[i], size, across * 0.5f, high * 0.5f, across, high);
                _names[i].style.display = _cell >= 16f ? DisplayStyle.Flex : DisplayStyle.None;
            }
            PlaceTag();
        }

        private void Pick(int key)
        {
            _picked = key;
            _since = Time.unscaledTime;
            _tag.style.display = key < 0 ? DisplayStyle.None : DisplayStyle.Flex;
            if (key >= 0) _count.text = Keyboard.Keys[key].Name + " · " + Format.Count(Count(key));
            PlaceTag();
            Paint();
        }

        private void PlaceTag()
        {
            if (_picked < 0 || _cell <= 0f) return;
            Keyboard.Key k = Keyboard.Keys[_picked];
            float size = Mathf.Max(15f, _cell * 0.6f), high = size * 1.6f, wide = Measure(_count, _count.text) * size + size * 1.2f;
            float x = Mathf.Clamp((k.X + k.Width * 0.5f) * _cell, wide * 0.5f, Keyboard.Width * _cell - wide * 0.5f), away = high * 0.5f + _cell * 0.08f;
            // Over its key; under it in the top row, which has the total above it.
            Place(_tag, x, k.Y < 1f ? (k.Y + k.Height) * _cell + away : k.Y * _cell - away, wide, high);
            Round(_tag, Looks.Corner);
            Set(_count, size, wide * 0.5f, high * 0.5f, wide, high);
        }

        internal const float Length = 0.9f;

        internal void Pose(float t)
        {
            _posed = t;
            for (int i = 0; i < _names.Length; i++)
            {
                float shown = Shown(i);
                _keys[i].style.opacity = shown;
                Move(_keys[i], 0f, (1f - shown) * 0.3f * _cell);
            }
            Paint();
        }

        private void Paint()
        {
            for (int i = 0; i < _keys.Length; i++)
            {
                float lit = Heat(i) * Lit(i);
                Color fill = Color.Lerp(_look.Surface, _look.Accent, lit);
                if (i == _hover || i == _picked) fill = Color.Lerp(fill, Color.white, i == _picked ? 0.5f : 0.25f);
                _keys[i].style.backgroundColor = fill;
                // Dark letters on the bright keys.
                _names[i].style.color = Alpha(lit > 0.6f || i == _picked ? _look.Back : Color.white, i == _picked ? 1f : Mathf.Lerp(0.28f, 1f, Mathf.Clamp01(lit * 6f)));
            }
        }

        // The board fades in from the left, then a wave of light runs over it.
        private float Shown(int key) => OutExpo(Part(_posed, Keyboard.Keys[key].X * 0.006f, 0.35f));
        private float Lit(int key) => OutExpo(Part(_posed, 0.12f + Keyboard.Keys[key].X * 0.012f, 0.45f));

        internal void Idle()
        {
            int before = _hover;
            _hover = -1;
            if (Over && _cell > 0f)
            {
                Vector2 at = _root.WorldToLocal(Pointer) / _cell;
                _hover = Keyboard.At(at.x, at.y);
                // The same key again, or beside the keys: away with it.
                if (StatsScreen.Clicked()) Pick(_hover == _picked ? -1 : _hover);
            }
            if (_hover != before) Paint();
            if (_picked < 0) return;
            float shown = OutExpo(Part(Time.unscaledTime, _since, 0.25f));
            _tag.style.opacity = shown;
            Move(_tag, 0f, (1f - shown) * _cell * 0.2f);
        }
    }
}
