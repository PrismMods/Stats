using System.Collections.Generic;
using System.Linq;
using Stats.Core;

internal static partial class Program
{
    // SkyHook.KeyLabel, 3.4.0: what async input calls the keys.
    private const string Labels = "Escape F1 F2 F3 F4 F5 F6 F7 F8 F9 F10 F11 F12 Grave Alpha1 Alpha2 Alpha3 Alpha4 Alpha5 Alpha6 Alpha7 Alpha8 Alpha9 Alpha0 Minus Equal Backspace Tab Q W E R T Y U I O P LeftBrace RightBrace BackSlash CapsLock A S D F G H J K L Semicolon Apostrophe Enter LShift Z X C V B N M Comma Dot Slash RShift LControl Super LAlt Space RAlt RControl PrintScreen ScrollLock PauseBreak Insert Home PageUp Delete End PageDown ArrowUp ArrowLeft ArrowDown ArrowRight NumLock KeypadSlash KeypadAsterisk KeypadMinus Keypad1 Keypad2 Keypad3 Keypad4 Keypad5 Keypad6 Keypad7 Keypad8 Keypad9 Keypad0 KeypadDot KeypadPlus KeypadEnter";
    // The same keys in the same order as UnityEngine.KeyCode has them.
    private const string Codes = "Escape F1 F2 F3 F4 F5 F6 F7 F8 F9 F10 F11 F12 BackQuote Alpha1 Alpha2 Alpha3 Alpha4 Alpha5 Alpha6 Alpha7 Alpha8 Alpha9 Alpha0 Minus Equals Backspace Tab Q W E R T Y U I O P LeftBracket RightBracket Backslash CapsLock A S D F G H J K L Semicolon Quote Return LeftShift Z X C V B N M Comma Period Slash RightShift LeftControl LeftCommand LeftAlt Space RightAlt RightControl Print ScrollLock Pause Insert Home PageUp Delete End PageDown UpArrow LeftArrow DownArrow RightArrow Numlock KeypadDivide KeypadMultiply KeypadMinus Keypad1 Keypad2 Keypad3 Keypad4 Keypad5 Keypad6 Keypad7 Keypad8 Keypad9 Keypad0 KeypadPeriod KeypadPlus KeypadEnter";

    private static void Keyboard()
    {
        Test("both kinds of input give a key one name, and it is on the drawn keyboard", () =>
        {
            string[] labels = Labels.Split(' '), codes = Codes.Split(' ');
            Equal(labels.Length, codes.Length);
            var drawn = new HashSet<string>(Stats.Core.Keyboard.Keys.Select(k => k.Name));
            for (int i = 0; i < labels.Length; i++)
            {
                Equal(KeyName.Of(labels[i]), KeyName.Of(codes[i]), labels[i]);
                True(drawn.Contains(KeyName.Of(codes[i])), codes[i] + " is not drawn");
            }
            Equal(labels.Length, labels.Select(KeyName.Of).Distinct().Count(), "distinct names");
        });

        Test("other names of the same keys", () =>
        {
            foreach (string s in new[] { "LeftApple", "LeftMeta", "LeftWindows", "LeftCommand" }) Equal("LMeta", KeyName.Of(s));
            foreach (string s in new[] { "RightApple", "RightMeta", "RightWindows", "RightCommand" }) Equal("RMeta", KeyName.Of(s));
            Equal("PrtSc", KeyName.Of("SysReq")); Equal("Mouse 1", KeyName.Of("Mouse0")); Equal("Mouse 1", KeyName.Of("MouseLeft"));
            Equal("JoystickButton3", KeyName.Of("JoystickButton3"));
        });

        Test("no two drawn keys overlap, and all lie on the board", () =>
        {
            var keys = Stats.Core.Keyboard.Keys;
            Equal(keys.Count, keys.Select(k => k.Name).Distinct().Count(), "names");
            for (int i = 0; i < keys.Count; i++)
            {
                True(keys[i].X >= 0 && keys[i].Y >= 0 && keys[i].X + keys[i].Width <= Stats.Core.Keyboard.Width + 0.001f && keys[i].Y + keys[i].Height <= Stats.Core.Keyboard.Height + 0.001f, keys[i].Name + " is off the board");
                for (int j = i + 1; j < keys.Count; j++)
                    True(keys[i].X + keys[i].Width <= keys[j].X + 0.001f || keys[j].X + keys[j].Width <= keys[i].X + 0.001f
                        || keys[i].Y + keys[i].Height <= keys[j].Y + 0.001f || keys[j].Y + keys[j].Height <= keys[i].Y + 0.001f, keys[i].Name + " overlaps " + keys[j].Name);
            }
        });

        Test("a key is found by a point on it, and nothing between or beside the keys", () =>
        {
            string At(float x, float y) { int i = Stats.Core.Keyboard.At(x, y); return i < 0 ? null : Stats.Core.Keyboard.Keys[i].Name; }
            foreach (var k in Stats.Core.Keyboard.Keys) Equal(k.Name, At(k.X + k.Width * 0.5f, k.Y + k.Height * 0.5f));
            Equal("Esc", At(0f, 0f)); Equal(null, At(1.5f, 0.5f), "the gap after Esc"); Equal(null, At(-0.1f, 3f), "left of it"); Equal(null, At(5f, 7f), "below it");
        });

        Test("a run that began part of the way in is neither a best run nor a clear", () =>
        {
            var run = new Run("m", "T", "A", 1f, Noon, false);
            run.Reach(0.9f); run.Die(0.95f); run.Clear();
            Near(0, run.Best); Near(0, run.Closest); Equal(1, run.Deaths); True(!run.Cleared, "no clear");
        });
    }
}
