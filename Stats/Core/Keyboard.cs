using System.Collections.Generic;
using System.Globalization;

namespace Stats.Core
{
    /// <summary>One short name per key, whichever input the game reads: Unity's KeyCode and async input's KeyLabel differ.</summary>
    public static class KeyName
    {
        private static readonly Dictionary<string, string> Names = Table(
            "Escape Esc|Grave `|BackQuote `|Minus -|Equal =|Equals =|LeftBrace [|LeftBracket [|RightBrace ]|RightBracket ]|BackSlash \\|Backslash \\|" +
            "Semicolon ;|Apostrophe '|Quote '|Comma ,|Dot .|Period .|Slash /|CapsLock Caps|Return Enter|" +
            "LeftShift LShift|RightShift RShift|LControl LCtrl|LeftControl LCtrl|RControl RCtrl|RightControl RCtrl|LeftAlt LAlt|RightAlt RAlt|AltGr RAlt|" +
            "Super LMeta|LeftCommand LMeta|LeftApple LMeta|LeftMeta LMeta|LeftWindows LMeta|RightCommand RMeta|RightApple RMeta|RightMeta RMeta|RightWindows RMeta|" +
            "PrintScreen PrtSc|Print PrtSc|SysReq PrtSc|ScrollLock ScrLk|PauseBreak Pause|Insert Ins|Delete Del|PageUp PgUp|PageDown PgDn|" +
            "ArrowUp Up|UpArrow Up|ArrowDown Down|DownArrow Down|ArrowLeft Left|LeftArrow Left|ArrowRight Right|RightArrow Right|" +
            "NumLock NumLk|Numlock NumLk|KeypadSlash Num/|KeypadDivide Num/|KeypadAsterisk Num*|KeypadMultiply Num*|KeypadMinus Num-|KeypadPlus Num+|" +
            "KeypadDot Num.|KeypadPeriod Num.|KeypadEnter NumEnter|" +
            "MouseLeft Mouse 1|MouseRight Mouse 2|MouseMiddle Mouse 3|MouseX1 Mouse 4|MouseX2 Mouse 5|Mouse0 Mouse 1|Mouse1 Mouse 2|Mouse2 Mouse 3|Mouse3 Mouse 4|Mouse4 Mouse 5");

        private static Dictionary<string, string> Table(string text)
        {
            var names = new Dictionary<string, string>();
            foreach (string pair in text.Split('|'))
            {
                int space = pair.IndexOf(' ');
                names[pair.Substring(0, space)] = pair.Substring(space + 1);
            }
            for (int i = 0; i < 10; i++)
            {
                names["Alpha" + i] = i.ToString();
                names["Keypad" + i] = "Num" + i;
            }
            return names;
        }

        public static string Of(string name) => Names.TryGetValue(name, out string known) ? known : name;
    }

    /// <summary>Where each key lies on a full-size keyboard, in widths of a letter key from the top-left corner.</summary>
    public static class Keyboard
    {
        public struct Key { public string Name; public float X, Y, Width, Height; }

        public const float Width = 22.5f, Height = 6.25f;
        public static readonly List<Key> Keys = Lay();

        /// <summary>The key at a point of the board, or -1.</summary>
        public static int At(float x, float y) => Keys.FindIndex(k => x >= k.X && x < k.X + k.Width && y >= k.Y && y < k.Y + k.Height);

        // A row is its height on the board and, from the left, keys as "name" or "name:width"; "_:n" is a gap.
        private static List<Key> Lay()
        {
            var keys = new List<Key>();
            Row(0f, 0f, "Esc _:1 F1 F2 F3 F4 _:0.5 F5 F6 F7 F8 _:0.5 F9 F10 F11 F12");
            Row(1.25f, 0f, "` 1 2 3 4 5 6 7 8 9 0 - = Backspace:2");
            Row(2.25f, 0f, "Tab:1.5 Q W E R T Y U I O P [ ] \\:1.5");
            Row(3.25f, 0f, "Caps:1.75 A S D F G H J K L ; ' Enter:2.25");
            Row(4.25f, 0f, "LShift:2.25 Z X C V B N M , . / RShift:2.75");
            Row(5.25f, 0f, "LCtrl:1.25 LMeta:1.25 LAlt:1.25 Space:6.25 RAlt:1.25 RMeta:1.25 Menu:1.25 RCtrl:1.25");
            Row(0f, 15.25f, "PrtSc ScrLk Pause");
            Row(1.25f, 15.25f, "Ins Home PgUp");
            Row(2.25f, 15.25f, "Del End PgDn");
            Row(4.25f, 15.25f, "_:1 Up");
            Row(5.25f, 15.25f, "Left Down Right");
            Row(1.25f, 18.5f, "NumLk Num/ Num* Num-");
            Row(2.25f, 18.5f, "Num7 Num8 Num9");
            Row(3.25f, 18.5f, "Num4 Num5 Num6");
            Row(4.25f, 18.5f, "Num1 Num2 Num3");
            Row(5.25f, 18.5f, "Num0:2 Num.");
            keys.Add(new Key { Name = "Num+", X = 21.5f, Y = 2.25f, Width = 1f, Height = 2f });
            keys.Add(new Key { Name = "NumEnter", X = 21.5f, Y = 4.25f, Width = 1f, Height = 2f });
            return keys;

            void Row(float y, float x, string row)
            {
                foreach (string part in row.Split(' '))
                {
                    int colon = part.LastIndexOf(':');
                    float wide = colon > 0 ? float.Parse(part.Substring(colon + 1), CultureInfo.InvariantCulture) : 1f;
                    string name = colon > 0 ? part.Substring(0, colon) : part;
                    if (name != "_") keys.Add(new Key { Name = name, X = x, Y = y, Width = wide, Height = 1f });
                    x += wide;
                }
            }
        }
    }
}
