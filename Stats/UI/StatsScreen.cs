using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using PrismLib.Bootstrap;
using PrismLib.UI.Toolkit;
using Stats.Core;
using Stats.Game;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UIElements;

namespace Stats.UI
{
    /// <summary>The window: built when it opens, so its numbers are new and play from the start, and gone when it closes.</summary>
    internal static class StatsScreen
    {
        /// <summary>What the player is called on Steam; empty when the game runs without it. Its library has another name on each system, so nothing here can refer to it.</summary>
        internal static string Player()
        {
#if DEMO || UNITY_EDITOR
            if (Demo) return Dev.Samples.Player;
#endif
            try
            {
                Type steam = AppDomain.CurrentDomain.GetAssemblies().Select(a => a.GetType("Steamworks.SteamClient")).FirstOrDefault(t => t != null);
                return steam?.GetProperty("IsValid")?.GetValue(null) is true ? steam.GetProperty("Name")?.GetValue(null) as string ?? "" : "";
            }
            catch (Exception) { return ""; }
        }

        private static Surface _surface;
        private static ReelStage _stage;
        private static TopBar _bar;
        // The pages of the last period stay in front for a frame, until those of the new one are laid out.
        private static VisualElement _pages, _leaving;
        // Comes and goes as Celestine's windows do; the pages rise that share of the window.
        private const float In = 0.22f, Out = 0.16f, Rise = 0.04f;
        private static float _there;   // 0 out of sight to 1 open
        private static bool _going;
        private static Period _period;
#if DEMO || UNITY_EDITOR
        // A made up record in place of the player's, which stays as it is; until the window closes.
        private static (Book Book, Diary Diary)? _sample;
        internal static bool Demo => _sample != null;
        internal static void ToggleDemo()
        {
            if (Demo) _sample = null; else { Diary diary = Dev.Samples.Make(out Book book); _sample = (book, diary); }
            PracticePage.Chosen = null;
            Show(Period.Of(Reach.All, DateTime.Now));
        }
        /// <summary>The picture of a level by its map's key; null when there is none.</summary>
        internal static byte[] Frame(string map) => Demo ? Dev.Samples.Frame() : Disk.ReadAll(Disk.Frame(Recorder.Folder, map));
        private static T Read<T>(Func<Book, Diary, T> read) => _sample is var (book, diary) ? read(book, diary) : Recorder.Read(read);
        internal static List<(string Name, double Seconds)> Playtimes() => Demo ? Dev.Samples.Instances(Words.Korean) : Instances.Read(Recorder.GameFolder);
#else
        internal const bool Demo = false;
        internal static byte[] Frame(string map) => Disk.ReadAll(Disk.Frame(Recorder.Folder, map));
        private static T Read<T>(Func<Book, Diary, T> read) => Recorder.Read(read);
        internal static List<(string Name, double Seconds)> Playtimes() => Instances.Read(Recorder.GameFolder);
#endif
        private static int _changed;
        // A number's details over the pages: what makes them, null while the pages are what is open, and how much of them is there.
        private static Open _opened;
        private static DetailPage _detail;
        private static ReelStage _details;
        // The ones of the last period stay until the new ones are there.
        private static VisualElement _over, _past;
        private static float _shown;
        private const float Turn = 0.16f;
        // Sapphire lowers the frame rate in the editor after a second without a key or the mouse, also under an open window,
        // whose animations would jerk. This is when it last saw one.
        private static FieldInfo _active;
        // Real keys and wheel, though a window withholds them from the game.
        private static readonly Action Polls = Poll;

        internal static bool Open => _surface != null;
#if DEBUG
        internal static ReelStage Stage => _stage;
        internal static Surface Surface => _surface;
#endif

        internal static void Tick()
        {
            InputGate.Exempt(Polls);
            if (_surface == null) return;
            // Hidden by Escape, whichever mod's handler took it: that is a way back from a number's details.
            if (!_surface.Visible && _opened != null && !_going) { _surface.Visible = true; Back(); }
            // The game has its input back, and the window is still seen to go.
            if (!_surface.Visible) { Leave(); _surface.Root.style.display = DisplayStyle.Flex; }
            if (!Arrive()) { Close(); return; }
            if (_going) return;   // as it was, and nothing on it takes a click
            _active?.SetValue(null, Time.realtimeSinceStartup);
            ReelStage front = _opened != null ? _details : _stage;
            front.Still = Anim.Duration == 0;
            front.Tick();
            Turned();
            if (_leaving != null && Time.frameCount > _changed && _pages.layout.width > 0f) { _leaving.RemoveFromHierarchy(); _leaving = null; }
            _bar.Tick();
        }

        // One step of the coming or going; false when it is gone.
        private static bool Arrive()
        {
            float to = _going ? 0f : 1f, seconds = (_going ? Out : In) * Facet.Anim.Speed;
            if (_there == to) return !_going;
            // Not a slow frame's whole time: the one that builds the pages is a long one.
            _there = seconds <= 0f ? to : Mathf.MoveTowards(_there, to, Mathf.Min(Time.unscaledDeltaTime, 0.034f) / seconds);
            float left = Mathf.Pow(1f - _there, 3f), height = _surface.Root.layout.height;
            _surface.Root.style.opacity = 1f - left;
            foreach (VisualElement e in new[] { _pages, _over ?? _pages, _bar.Root }) ReelKit.Move(e, 0f, float.IsNaN(height) ? 0f : Mathf.Round(left * Rise * height));
            return !_going || _there > 0f;
        }

        /// <summary>A number's details, over the page it is on.</summary>
        internal static void Look(Open open)
        {
            if (Share.Busy) return;   // the pages are having their pictures taken
            _opened = open;
            Detail(0);
        }

        /// <summary>From a number's details to the pages; at once for a picture of those.</summary>
        internal static void Back() => Back(false);
        internal static void Back(bool now)
        {
            _opened = null;
            if (now) _shown = 0f;
            Turned();
        }

        // list: which of its lists is shown.
        private static void Detail(int list)
        {
            _past?.RemoveFromHierarchy();
            _past = _over;
            _over = ReelKit.Fill(ReelKit.Box("Details", _surface.Root));
            _over.PlaceBehind(_bar.Root);
            _over.style.opacity = _shown = 0f;
            _detail = new DetailPage(Read((book, diary) => _opened(new Source(book, diary, _period, DateTime.Now))), list);
            _details = new ReelStage(_over, new ReelSection[] { _detail }, true);
        }

        // One step of the details' coming or going.
        private static void Turned()
        {
            if (_over == null) return;
            float to = _opened != null ? 1f : 0f, seconds = Turn * Facet.Anim.Speed;
            _shown = seconds <= 0f || Anim.Duration == 0 ? to : Mathf.MoveTowards(_shown, to, Mathf.Min(Time.unscaledDeltaTime, 0.034f) / seconds);
            _over.style.opacity = 1f - Mathf.Pow(1f - _shown, 3f);
            if (_shown < 1f && _opened != null) return;
            _past?.RemoveFromHierarchy();
            _past = null;
            if (_shown > 0f) return;
            _over.RemoveFromHierarchy();
            _over = null;
            _details = null;
            _detail = null;
        }

        /// <summary>Closes it as the player sees it: it fades, and until it is gone the game gets no click or key.</summary>
        internal static void Leave() { _going = true; StopRecording(); }

        // Past the gate that keeps input from everything but the window in front, which this is.
        private static readonly Func<bool> Click = () => Input.GetMouseButtonDown(0);
        internal static bool Clicked() => InputGate.Exempt(Click);

        private static void Poll()
        {
            bool pressed = Main.Shortcut.Pressed();   // asked every frame
            if (Recording) Record();
            else if (pressed && !Ui.TextFocused && !Typing) Toggle();
            else if (Input.GetKeyDown(KeyCode.Escape) && Ui.AnyWindowOpen) Ui.CloseTop();
            Ui.TickWheel(Input.mousePosition, Input.mouseScrollDelta.y);
        }

        /// <summary>The next keys pressed are the new shortcut; Escape leaves the old one.</summary>
        internal static bool Recording { get; private set; }
        // Claimed from every Prism mod: until it is let go, no mod closes a window on Escape.
        private const string Capture = "Stats/shortcut";
        private static readonly Action Taken = () => { StopRecording(); Again(); };
        internal static void StartRecording() { Facet.KeyCapture.Claim(Capture, Taken); Recording = true; Again(); }
        private static void StopRecording() { Recording = false; Facet.KeyCapture.Release(Capture); }
        private static void Record()
        {
            string chord = PrismShortcut.Read();
            if (chord == null || chord.Length > 0 && !Settings.Now.ChooseShortcut(chord)) return;
            StopRecording();
            if (chord.Length == 0) Ui.ConsumeEscape();
            Again();
        }

        // In one of the game's own fields, where Alt+S can be a letter (ś, ß).
        internal static bool Typing
        {
            get
            {
                GameObject at = EventSystem.current != null ? EventSystem.current.currentSelectedGameObject : null;
                return at != null && (at.TryGetComponent(out TMPro.TMP_InputField text) && text.isFocused || at.TryGetComponent(out UnityEngine.UI.InputField old) && old.isFocused);
            }
        }

        internal static void Toggle()
        {
            if (_surface != null)
            {
                if (_going) { _surface.Visible = true; _going = false; } else Leave();
                return;
            }
            // A level keeps its keys, also while it waits for the first one.
            if (Recorder.LevelOn) return;
            _surface = new Surface("Stats", Layer.Window) { BlocksGameInput = true };
            _there = 0f;
            _going = false;
            _surface.Root.style.opacity = 0f;
            _active = AppDomain.CurrentDomain.GetAssemblies().LastOrDefault(a => a.GetName().Name == "Sapphire")?.GetType("Sapphire.EditorIdle")?.GetField("_lastActive", BindingFlags.Static | BindingFlags.NonPublic);
            if (_active?.FieldType != typeof(float)) _active = null;
            Big.Load(_surface.Root);
            _bar = new TopBar(_surface.Root);
            Show(Period.Of(Reach.All, DateTime.Now), Recorder.Saved ? "" : Words.T("Could not save to PrismStats: new stats will be lost"));
            _surface.Visible = true;
        }

        /// <summary>The pages of a period, from the one that is open. note: said in the bar.</summary>
        internal static void Show(Period period, string note = "", bool fromStart = false)
        {
            _period = period;
            int page = _stage == null || fromStart ? 0 : _stage.Page;
            _leaving?.RemoveFromHierarchy();
            _leaving = _pages;
            _pages = ReelKit.Fill(ReelKit.Box("Pages", _surface.Root));
            _pages.SendToBack();
            // Goes on above them, for the strip they leave as they come up.
            VisualElement above = ReelKit.Box("Above", _pages, Looks.Main.Back);
            above.style.left = above.style.right = 0f;
            above.style.top = Length.Percent(-100f * Rise);
            above.style.height = Length.Percent(100f * Rise);
            _changed = Time.frameCount;
            DateTime? first = null;
            var instances = Playtimes();
            var pages = Read((book, diary) => { first = diary.First; return UI.Pages.All(book, diary, period, DateTime.Now, instances); });
            Pages = pages.Count - 1;
            _stage = new ReelStage(_pages, pages, true);
            _stage.Replay();
            if (page > 0) _stage.Jump(page, 0f);
            _bar.Set(period, first, note);
            // The same number of the other days.
            if (_opened != null) { if (fromStart) Back(true); else Detail(_detail.List); }
        }

        /// <summary>The open page anew, after a choice that changes what the pages say.</summary>
        internal static void Again(string note = "")
        {
            Recorder.SaveSettings();
            Show(_period, note);
        }

        internal static int Page => _stage.Page;
        /// <summary>Those that show something of the record: all but the last, which has the settings.</summary>
        internal static int Pages { get; private set; }

        /// <summary>For a picture: the page as it is when it has played, with nothing over it. False when the window is gone.</summary>
        internal static bool Pose(int page)
        {
            if (_surface == null) return false;
            (_opened != null ? _details : _stage).Jump(page);
            Dots(false);
            return true;
        }

        /// <summary>After the pictures: the page that was open, and the ones not seen yet still to play.</summary>
        internal static void Shared(int page, bool all, bool saved)
        {
            if (_surface == null) return;
            Dots(true);
            if (all) { _stage.Replay(); _stage.Jump(page); }
            _bar.Say(Words.T(saved ? "Saved in the game's PrismStats/pictures folder" : "Could not save the pictures. Try again."));
        }

        private static void Dots(bool shown)
        {
            VisualElement dots = _pages.Q("Dots");
            if (dots != null) dots.style.display = shown ? DisplayStyle.Flex : DisplayStyle.None;
        }

        internal static void Close()
        {
            if (_surface == null) return;
            _surface.Dispose();
            _surface = null;
            _stage = null;
            _bar = null;
            _pages = _leaving = _over = _past = null;
            _opened = null;
            _details = null;
            _detail = null;
            PracticePage.Chosen = null;
#if DEMO || UNITY_EDITOR
            _sample = null;
#endif
            StopRecording();
        }
    }
}
