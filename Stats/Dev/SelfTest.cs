#if DEBUG
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using HarmonyLib;
using PrismLib.UI.Toolkit;
using Stats.Core;
using Stats.Game;
using Stats.UI;
using UnityEngine;
using UnityEngine.UIElements;
using Words = Stats.UI.Words;

namespace Stats.Dev
{
    /* DEBUG builds only. With a file PrismStats/selftest in the game folder (its text: a folder to write to, then |levels, |editor, |work, |rest, |hard or |pictures), the game
       plays levels by itself, compares the record with what was pressed and what the game counted, takes a picture of
       every page and quits. It keeps its own record, not the player's. */
    internal sealed class SelfTest : MonoBehaviour
    {
        private static bool _looked;
        private static int _press = -1;
        private static KeyCode _key;
        private string _out, _what;
        private int _bad;
        private long _pressed;
        private readonly Dictionary<string, long> _byKey = new Dictionary<string, long>();
        private int[] _gameHits;
        private bool _gamePure, _partAuto;
        private static bool _control;
        private Run _last;
        private string _player;

        // Every level reads the player's own again as it loads, and only Strict makes a clear.
        private void Update() => GCS.difficulty = Difficulty.Strict;

        internal static void Tick()
        {
            if (_looked) return;
            _looked = true;
            string armed = Path.Combine(Recorder.GameFolder, "PrismStats", "selftest");
            if (!File.Exists(armed)) return;
            string folder = File.ReadAllText(armed).Trim();
            File.Delete(armed);
            Application.runInBackground = true;
            var go = new GameObject("StatsSelfTest");
            DontDestroyOnLoad(go);
            string[] what = folder.Split('|');
            var test = go.AddComponent<SelfTest>();
            test._out = what[0];
            test._what = what[1];
        }

        private void Say(string line) { File.AppendAllText(Path.Combine(_out, "selftest.log"), line + "\n"); Main.Log(line); }
        private void Check(bool ok, string what, string detail = "")
        {
            if (!ok) _bad++;
            Say((ok ? "PASS " : "FAIL ") + what + (detail == "" ? "" : "  [" + detail + "]"));
        }

        // A key down for one frame, as the game's own reading reports it.
        private static void AddCount(ButtonState state, ref int __result) { if ((int)state == 0 && Time.frameCount == _press) __result++; }
        private static void Control(ref bool __result) { __result |= _control; }
        // The player's own setting can be 1%, which takes minutes to a first tile.
        private static void Half(ref int __result) { if (_control) __result = 50; }

        // The mouse, for the Stats window alone: where it points, and one click.
        private static Vector2? _point;
        private static int _clickAt;
        private static void AtPoint() { if (_point is Vector2 at) { ReelKit.Pointer = at; ReelKit.Over = true; } }
        private static Queue<float> _wheel;
        private static int _wheelAt;
        private static float _wheelBy;
        // The same for everyone who asks in one frame.
        private static void Turned(ref Vector2 __result)
        {
            if (_wheel == null) return;
            if (_wheelAt != Time.frameCount) { _wheelAt = Time.frameCount; _wheelBy = _wheel.Count > 0 ? _wheel.Dequeue() : 0f; }
            __result = new Vector2(0f, _wheelBy);
        }
        private static void OneClick(ref bool __result) { if (_point != null) __result = Time.frameCount == _clickAt; }
        private static void AnyKey(ref bool __result) { if (Time.frameCount == _press) __result = true; }
        private static void AddKey(List<AnyKeyCode> __0, ButtonState __1)
        {
            if ((int)__1 == 0 && Time.frameCount == _press) __0.Add(new AnyKeyCode(_key, typeof(KeyCode), (a, b) => Equals(a, b)));
        }

        private IEnumerator Start()
        {
            Directory.CreateDirectory(_out);
            Application.logMessageReceived += (text, stack, type) =>
            {
                if ((type == LogType.Exception || type == LogType.Error) && (stack.Contains("Stats") || stack.Contains("Reel"))) Check(false, "no errors", text + " " + stack.Replace('\n', ' '));
            };
            var harmony = new HarmonyLib.Harmony("PrismMods.Stats.SelfTest");
            harmony.Patch(AccessTools.Method(typeof(RDInput), "GetMain"), postfix: new HarmonyMethod(typeof(SelfTest), nameof(AddCount)));
            harmony.Patch(AccessTools.Method(typeof(RDInput), "GetStateKeys"), postfix: new HarmonyMethod(typeof(SelfTest), nameof(AddKey)));
            harmony.Patch(AccessTools.Method(typeof(scrPlayer), "ValidInputWasTriggered"), postfix: new HarmonyMethod(typeof(SelfTest), nameof(AnyKey)));
            harmony.Patch(AccessTools.PropertyGetter(typeof(scnEditor), "holdingControl"), postfix: new HarmonyMethod(typeof(SelfTest), nameof(Control)));
            harmony.Patch(AccessTools.PropertyGetter(typeof(Persistence), "shortcutPlaySpeed"), postfix: new HarmonyMethod(typeof(SelfTest), nameof(Half)));
            harmony.Patch(AccessTools.Method(typeof(ReelStage), "Read"), postfix: new HarmonyMethod(typeof(SelfTest), nameof(AtPoint)));
            harmony.Patch(AccessTools.Method(typeof(ReelStage).Assembly.GetType("PrismLib.UI.Toolkit.ReelPager"), "Read"), new HarmonyMethod(typeof(SelfTest), nameof(AtPoint)));
            harmony.Patch(AccessTools.PropertyGetter(typeof(Input), "mouseScrollDelta"), postfix: new HarmonyMethod(typeof(SelfTest), nameof(Turned)));
            harmony.Patch(AccessTools.Method(typeof(StatsScreen), "Clicked"), postfix: new HarmonyMethod(typeof(SelfTest), nameof(OneClick)));
            string record = Path.Combine(_out, "record");
            var book = new Book();
            Recorder.Use(book, new Diary(), record);
            // Every run is one here, however short: what the rules leave out is tested without the game.
            Settings.Now = new Settings { Progress = 0, Accuracy = 0, Language = "en" };
            _player = Player();

            yield return Until(() => ADOBase.sceneName == "scnLevelSelect" && scrController.instance != null, 60f);
            yield return new WaitForSecondsRealtime(3f);
            Say("scene " + ADOBase.sceneName + ", screen " + Screen.width + "x" + Screen.height + ", window mode " + Screen.fullScreenMode);

            if (_what == "pictures")
            {
                yield return Pictures(record);
                Say("missing Korean: " + string.Join(" | ", Words.Missing));
                Check(Words.Missing.Count == 0, "every text has its Korean");
                Check(Icons.Missing.Count == 0, "every card has its icon", string.Join(", ", Icons.Missing));
                Done();
                yield break;
            }
            if (_what == "speed") { yield return Speed(harmony, record); yield break; }
            if (_what == "rest") { yield return Rest(book); yield break; }
            if (_what == "hard") { yield return Hard(book); yield break; }
            if (_what == "editor" || _what == "work") { yield return Editor(book); yield break; }
            foreach (var m in ((HitMargin[])Enum.GetValues(typeof(HitMargin))).Distinct())
            {
                var one = new Run("m", "", "", 1f, DateTime.Now); one.Hit("XPerfect"); one.Hit(m.ToString()); one.Clear();
                Check(one.Pure == HitMarginHelper.IsPerfect(m, false), "pure perfect with " + m + " as in the game", one.Pure.ToString());
            }
            yield return Level("1-1 at 100%, to death", () => Enter(1f), 5, book, Pitch.Main);
            Check(book.Main.Deaths == 1 && book.Main.Clears == 0, "one death, no clear", book.Main.Deaths + " " + book.Main.Clears);
            Check(book.Main.Closest > 0f && book.Main.Closest < 1f, "closest call", book.Main.Closest.ToString());
            yield return Level("1-1 at 90%, cleared", () => Enter(0.9f), int.MaxValue, book, Pitch.Practice);
            Check(book.Main.Attempts == 1 && book.Practice.Attempts == 1 && book.Speed.Attempts == 0, "90% went to practice alone");
            yield return Level("1-1 at 110%, cleared", () => Enter(1.1f), int.MaxValue, book, Pitch.Speed);
            Check(book.Main.Attempts == 1 && book.Practice.Attempts == 1 && book.Speed.Attempts == 1, "110% went to speed trials alone");
            Check(book.Main.Clears == 0 && book.Practice.Clears == 1 && book.Speed.Clears == 1 && Mathf.Abs(book.Speed.TopSpeed - 1.1f) < 0.001f, "their clears too, with the speed", book.Speed.TopSpeed.ToString());

            string chart = Chart();
            yield return Level("custom level at 100%, cleared", () => Custom(chart), int.MaxValue, book, Pitch.Main);
            MapTally custom = book.Main.Maps.Values.FirstOrDefault(m => m.Title == "Self test");
            Check(custom != null && custom.Clears == 1 && custom.Best == 1f, "the custom level is there under its title, cleared", string.Join(", ", book.Main.Maps.Select(m => m.Key + "=" + m.Value.Title)));
            Check(book.Main.Clears == 1 && book.Main.PurePerfects == 1, "one clear and one pure perfect at 100%", book.Main.Clears + " " + book.Main.PurePerfects);
            Check(book.Editor.Seconds == 0 && !book.Editor.Any, "playing is no work in the editor", book.Editor.Seconds.ToString("0.00"));
            Check(book.Since == DateTime.Now.ToString("yyyy-MM-dd"), "tracking since today", book.Since);
            Check(book.Main.Maps.Values.Any(m => m.Title.Length > 1 && m.Title != "Self test"), "the official level has its name", string.Join(", ", book.Main.Maps.Values.Select(m => m.Title)));

            Recorder.Settle();
            Check(Book.Load(record).ToJson() == book.ToJson(), "what is on disk is what is in memory");
            Book day = Diary.Load(record).Sum(Period.Of(Reach.Week, DateTime.Now));
            Check(Same(day, book), "this week's days add up to the same", Text(day) + " | " + Text(book));
            Check(Player() == _player, "the player's record was not touched");
            Say(book.ToJson());

            Done();
        }

        // Presses until a run is open.
        private static IEnumerator Begin(Action enter, Action loaded)
        {
            yield return Menu();
            enter();
            yield return Until(() => scrController.instance != null && scrController.instance.gameworld && ADOBase.sceneName != "scnLevelSelect", 20f);
            for (float end = Time.realtimeSinceStartup + 20f; !Recorder.Playing && Time.realtimeSinceStartup < end;)
            {
                yield return new WaitForSecondsRealtime(0.7f);
                // Loading a level switches autoplay off.
                loaded();
                _key = KeyCode.Space; _press = Time.frameCount + 1;
                yield return null; yield return null;
            }
        }

        private IEnumerator Rest(Book book)
        {
            string chart = Chart();
            yield return Begin(() => Custom(chart), () => RDC.auto = true);
            Check(Recorder.Playing && Recorder.Current.Auto, "autoplay plays");
            yield return new WaitForSecondsRealtime(1.5f);
            RDC.auto = false;   // half way: the run stays an autoplay run
            yield return Until(() => !Recorder.Playing, 15f);
            Recorder.Settle();
            Check(book.Main.Attempts == 0 && book.Main.Hits.Count == 0, "an autoplay run is not there, though it was switched off half way");

            yield return Begin(() => Custom(chart), () => { });
            Check(Recorder.Playing, "a run is open");
            StatsScreen.Toggle();
            Check(!StatsScreen.Open, "the window stays shut while a level is played");
            scrController c = scrController.instance;
            c.TogglePauseGame();
            yield return new WaitForSecondsRealtime(0.5f);
            Run run = Recorder.Current;
            double at = run != null ? run.Seconds : -1;
            yield return new WaitForSecondsRealtime(1f);
            Check(c.paused && run != null && run.Seconds == at, "a paused level's time stands still", "paused " + c.paused + " at " + at);
            StatsScreen.Toggle();
            yield return null; yield return null;
            Check(StatsScreen.Open, "the window opens over a paused level");
            Check(run != null && run.Seconds > 0 && Math.Abs(Of<double>(PageAt(0), "_seconds") - run.Seconds) < 0.01 && book.Main.Attempts == 0, "and counts the run so far", Of<double>(PageAt(0), "_seconds") + " " + run?.Seconds);
            StatsScreen.Close();
            c.TogglePauseGame();
            yield return null;
            Check(Recorder.Playing, "the run goes on after the pause; now the game quits");
            Done();
        }

        // What is placed and deleted, by the calls the editor's own buttons and keys make; then a chart with autoplay tiles.
        private IEnumerator Work(Book book, scnEditor editor, Func<IEnumerator> open, Func<IEnumerator> stop, string chart)
        {
            Recorder.Settle();
            // What the editor has counted by now is written when a level is played.
            Edits all = book.Editor;
            Check(all.TilesPlaced == 0 && all.TilesDeleted == 0 && all.EventsPlaced == 0 && all.Decorations == 0, "opening and playing levels places nothing", Newtonsoft.Json.JsonConvert.SerializeObject(all));
            IEnumerator Wait() { yield return null; yield return null; yield return null; }

            string State() => "selected " + editor.selectedFloors.Count + ", locked " + AccessTools.Field(typeof(scnEditor), "lockPathEditing").GetValue(editor) + ", playing " + editor.playMode + ", paused " + ADOBase.controller.paused;
            // In one frame, and by what the keys end in: Sapphire's play mode puts the editor's lock back on in every frame,
            // and stops the keys' own methods.
            void Do(Action act) { editor.LockPathEditing(false); act(); }
            void At(int tile, Action act) => Do(() => { editor.SelectFloor(editor.floors[tile], true); act(); });

            Say("before the first tile: " + State());
            for (int i = 0; i < 3; i++) { At(editor.floors.Count - 1, () => AccessTools.Method(typeof(scnEditor), "CreateFloor", new[] { typeof(float), typeof(bool), typeof(bool) }).Invoke(editor, new object[] { 0f, true, false })); yield return Wait(); }
            Check(editor.floors.Count == 28, "three tiles were placed", editor.floors.Count.ToString());
            Do(() => AccessTools.Method(typeof(scnEditor), "DeleteFloor").Invoke(editor, new object[] { editor.floors.Count - 1, true })); yield return Wait();
            Check(editor.floors.Count == 27, "one was deleted", editor.floors.Count.ToString());
            At(4, () => editor.AddEventAtSelected(ADOFAI.LevelEventType.Twirl)); yield return Wait();
            At(6, () => editor.AddEventAtSelected(ADOFAI.LevelEventType.Twirl)); yield return Wait();
            At(6, () => editor.AddEventAtSelected(ADOFAI.LevelEventType.SetSpeed)); yield return Wait();
            Check(editor.events.Count == 3, "three events are there", editor.events.Count.ToString());
            if (editor.events.Count != 3) { Done(); yield break; }
            Do(() => editor.RemoveEvent(editor.events[0], false)); yield return Wait();
            Do(() => editor.AddDecoration(ADOFAI.LevelEventType.AddText, -1)); yield return Wait();
            int there = editor.floors.Count;
            Do(() => editor.Undo()); yield return Wait(); Do(() => editor.Undo()); yield return Wait(); Do(() => editor.Redo()); yield return Wait();
            Say("after undo, undo, redo: " + there + " tiles were " + editor.floors.Count);

            Recorder.Finish();
            Recorder.Settle();
            string counted = all.TilesPlaced + " " + all.TilesDeleted + " " + all.EventsPlaced + " " + all.EventsDeleted + " " + all.Decorations + " " + all.FavouriteEvent + " " + all.Levels.Count;
            Check(counted == "3 1 3 1 1 Twirl 1", "placed and deleted, with undo and redo left out", counted);
            Say("time editing " + all.Seconds.ToString("0.0") + " s, in front " + Application.isFocused);
            StatsScreen.Toggle();
            yield return null; yield return null; yield return null;
            StatsScreen.Stage.Jump(11);
            yield return new WaitForSecondsRealtime(0.6f);
            string Shown() => Of<Label>(Of<Card[]>(PageAt(11), "_tiles")[0], "_name").text;
            string first = Shown();
            yield return new WaitForSecondsRealtime(2.2f);
            Check(first != Shown() || !Application.isFocused, "the time editing goes on in the open window", first + ", then " + Shown() + ", in front " + Application.isFocused);
            StatsScreen.Close();
            yield return null;

            // Tiles 6 to 11 play themselves, and 9 is a hold.
            string plain = File.ReadAllText(chart);
            File.WriteAllText(chart, plain.Replace("\"song\": \"<b>Self test</b>\"", "\"song\": \"\"").Replace("\"actions\": []", "\"actions\": [{\"floor\": 6, \"eventType\": \"AutoPlayTiles\", \"enabled\": true, \"showStatusText\": true}, " +
                "{\"floor\": 9, \"eventType\": \"Hold\", \"duration\": 0, \"distanceMultiplier\": 100, \"landingAnimation\": false}, " +
                "{\"floor\": 11, \"eventType\": \"Hold\", \"duration\": 0, \"distanceMultiplier\": 100, \"landingAnimation\": false}, " +
                "{\"floor\": 12, \"eventType\": \"AutoPlayTiles\", \"enabled\": false, \"showStatusText\": true}]"));
            // As after leaving without saving.
            AccessTools.Property(typeof(scnEditor), "unsavedChanges").SetValue(editor, false);
            yield return open();
            _partAuto = true;
            yield return Level("editor, with autoplay tiles", () => { editor.SelectFloor(editor.floors[0], true); editor.Play(); }, int.MaxValue, book, Pitch.Main, false, false);
            _partAuto = false;
            Run last = _last;
            long judged = last == null ? -1 : last.Hits.Values.Sum();
            Check(last != null && last.Cleared && judged == _pressed, "only tiles the player pressed for are judged", judged + " judged, " + _pressed + " pressed");
            string named = book.Main.Maps.Values.FirstOrDefault(m => m.File == chart)?.Title;
            Check(named == Path.GetFileName(Path.GetDirectoryName(chart)), "without a song name it goes by its folder", named);
            yield return stop();
            Check(book.Editor.TilesPlaced == 3 && book.Editor.EventsPlaced == 3, "opening another chart placed nothing");
            File.WriteAllText(chart, plain);
        }

        // Levels opened and played in the level editor.
        private IEnumerator Editor(Book book)
        {
            scrController.instance.GoToLevelEditor();
            yield return Until(() => ADOBase.sceneName == "scnEditor" && scnEditor.instance != null && scnEditor.instance.floors.Count > 1, 30f);
            yield return new WaitForSecondsRealtime(3f);
            scnEditor editor = scnEditor.instance;
            string chart = Chart();
            IEnumerator Open()
            {
                editor.OpenLevel(chart);
                yield return new WaitForSecondsRealtime(0.5f);
                yield return Until(() => editor.customLevel.levelPath == chart && !editor.isLoading, 15f);
                yield return new WaitForSecondsRealtime(1f);
            }
            IEnumerator Stop()
            {
                if (editor.playMode) editor.SwitchToEditMode(false);
                yield return new WaitForSecondsRealtime(1f);
            }
            void Play(int tile) { editor.SelectFloor(editor.floors[tile], true); editor.Play(); }
            string Maps(Tally t) => string.Join(", ", t.Maps.Select(m => m.Key.Substring(0, Math.Min(9, m.Key.Length)) + " '" + m.Value.Title + "' " + m.Value.Attempts + "/" + m.Value.ClearAttempts + "/" + m.Value.Clears + "/" + m.Value.PurePerfects));

            Say("a level never saved: file '" + editor.customLevel.levelPath + "', " + editor.floors.Count + " tiles");
            string record = Recorder.Folder;
            var blank = new Book();   // for what must not show in the numbers checked below
            if (_what == "editor")
            {
                Recorder.Use(blank, new Diary(), record + "-blank");
                yield return Level("editor, a level never saved", () => Play(0), int.MaxValue, blank, Pitch.Main, false, false);
                Check(blank.Main.Maps.TryGetValue(Run.Unsaved, out MapTally never) && never.Attempts == 1 && never.Clears == 1, "it is there without a file or a name", Maps(blank.Main));
                yield return Stop();
                Recorder.Use(book, new Diary(), record);
            }
            yield return Open();
            Check(editor.floors.Count == 25, "the chart is open in the editor", editor.customLevel.levelPath + ", " + editor.floors.Count + " tiles");
            Check(!Recorder.Playing && !Recorder.LevelOn, "editing is no run");

            if (_what == "work") { yield return Work(book, editor, Open, Stop, chart); Say(book.ToJson()); Done(); yield break; }

            yield return Level("editor, from the start to the end", () => Play(0), int.MaxValue, book, Pitch.Main, false, false);
            MapTally map = book.Main.Favourite;
            Check(map != null && map.Title == "Self test" && map.Artist == "Nobody" && map.File == chart && map.Clears == 1 && map.PurePerfects == 1 && map.ClearAttempts == 1, "it is a clear and a pure perfect under the chart's name", Maps(book.Main));
            yield return Stop();

            yield return Level("editor, one hit too soon", () => Play(0), 5, book, Pitch.Main, true, false);
            Check(book.Main.Clears == 2 && book.Main.PurePerfects == 1, "a clear, and no pure perfect", Maps(book.Main));
            yield return Stop();

            string before = Newtonsoft.Json.JsonConvert.SerializeObject(book.Main);
            yield return Level("editor, from tile 10 to the end", () => Play(10), int.MaxValue, book, Pitch.Practice, false, false);
            Check(Newtonsoft.Json.JsonConvert.SerializeObject(book.Main) == before, "a run from the middle changes none of the main numbers");
            Check(book.Practice.Attempts == 1 && book.Practice.ClearAttempts == 0 && book.Practice.Clears == 0 && book.Practice.PurePerfects == 0 && book.Practice.Hits.Count > 0 && book.Practice.Maps.Values.All(m => m.Best == 0f), "it is practice, and no clear", Maps(book.Practice));
            Check(book.Practice.NoMissSections == 1 && book.Practice.PureSections == 1, "a section played to its end, all perfect", book.Practice.NoMissSections + " " + book.Practice.PureSections);
            yield return Stop();

            yield return Level("editor, played with Ctrl at 50%", () => { _control = true; Play(0); _control = false; }, 5, book, Pitch.Practice, false, false);
            Check(book.Practice.Attempts == 2, "a run from the start at 50% is practice too");
            yield return Stop();

            long attempts = book.Main.Attempts, deaths = book.Main.Deaths;
            Play(0);
            RDC.auto = true;
            yield return Until(() => Recorder.Playing, 10f);
            Check(Recorder.Playing && Recorder.Current.Auto, "autoplay plays in the editor");
            yield return new WaitForSecondsRealtime(1f);
            yield return Shot("autoplay");
            yield return Stop();
            RDC.auto = false;
            Recorder.Settle();
            Check(!Recorder.Playing && book.Main.Attempts == attempts, "it counts for nothing, and stopping closes the run");

            // The same file with other tiles, as after an edit.
            File.WriteAllText(chart, File.ReadAllText(chart).Replace("\"angleData\": [0, ", "\"angleData\": [0, 0, "));
            yield return Open();
            Check(editor.floors.Count == 26, "the chart has a tile more", editor.floors.Count + " tiles");
            yield return Level("editor, the edited chart, to death", () => Play(0), 5, book, Pitch.Main, false, false);
            Check(book.Main.Maps.Count == 1 && book.Main.Attempts == attempts + 1 && book.Main.Deaths == deaths + 1 && book.Main.ClearAttempts == 3, "still one map, and a good run to a death is an attempt", Maps(book.Main));
            yield return Stop();

            Recorder.Use(blank, new Diary(), record + "-blank");
            Play(0);
            yield return Until(() => scrController.instance.gameworld, 10f);
            for (float end = Time.realtimeSinceStartup + 15f; !Recorder.Playing && Time.realtimeSinceStartup < end;) { _key = KeyCode.Space; _press = Time.frameCount + 1; yield return new WaitForSecondsRealtime(0.7f); }
            Run carried = Recorder.Current;
            scrController.instance.noFail = true;
            yield return MissTwo(scrController.instance);
            string hits = carried == null ? "no run" : string.Join(" ", carried.Hits.Select(h => h.Key + "=" + h.Value));
            Check(carried != null && carried.Carried && _missed > 0 && _reached >= 22, "editor, no-fail carried a run past two misses", _missed + " missed, tile " + _reached);
            Check(carried != null && carried.Hits.Values.Sum() is long before8 && before8 >= 5 && before8 <= 10, "and it is judged up to the first", hits);
            yield return Stop();
            Recorder.Use(book, new Diary(), record);
            Say(book.ToJson());
            Done();
        }

        // Key events of one frame, each at a moment of its own, as the game's keyboard hook delivers them.
        private static void Async(params (SkyHook.KeyLabel Label, ushort Key, bool Down)[] events)
        {
            long now = (DateTime.UtcNow - new DateTime(1970, 1, 1)).Ticks;
            foreach (var (label, key, down) in events)
            {
                now += 5000;
                object e = new SkyHook.SkyHookEvent();
                void Set(string field, object value) => AccessTools.Field(typeof(SkyHook.SkyHookEvent), field).SetValue(e, value);
                Set("TimeSec", now / 10000000); Set("TimeSubsecNano", (uint)(now % 10000000 * 100));
                Set("Type", down ? SkyHook.EventType.KeyPressed : SkyHook.EventType.KeyReleased); Set("Label", label); Set("Key", key);
                AsyncInputManager.keyQueue.Enqueue((SkyHook.SkyHookEvent)e);
            }
        }

        // Plays a run with no-fail to its end, all but tiles 8 and 9.
        private int _reached, _missed;
        private IEnumerator MissTwo(scrController c)
        {
            _reached = _missed = 0;
            for (float end = Time.realtimeSinceStartup + 25f; Recorder.Playing && Time.realtimeSinceStartup < end;)
            {
                _reached = Math.Max(_reached, c.currentSeqID);
                _missed = Math.Max(_missed, c.playerOne.marginTracker.GetDeaths());
                if ((_reached < 8 || _reached > 9) && c.planetarySystem.chosenPlanet.AutoShouldHitNow()) { _key = KeyCode.F; _press = Time.frameCount + 1; }
                yield return null;
            }
            yield return new WaitForSecondsRealtime(0.5f);
            Recorder.Settle();
        }

        // What a plain run does not meet.
        private IEnumerator Hard(Book book)
        {
            string chart = Chart();
            // The keyboard hook's keys below count only with the game's window in front: time for a click on it.
            yield return Until(() => Application.isFocused, 20f);
            yield return Begin(() => Custom(chart), () =>
            {
                StatsScreen.Toggle();
                Check(!StatsScreen.Open, "the window stays shut while a level waits for its first key");
                StatsScreen.Close();
                scrController.instance.noFail = true;
            });
            scrController c = scrController.instance;
            Run run = Recorder.Current;
            Check(run != null, "a run is open");
            if (run == null) { Done(); yield break; }
            yield return null; yield return null;
            Check(RDInput.asyncKeyboard.isActive, "asynchronous input is on");
            long before = run.Keys.Values.Sum();
            Async((SkyHook.KeyLabel.F, 3, true), (SkyHook.KeyLabel.J, 38, true), (SkyHook.KeyLabel.F, 3, false), (SkyHook.KeyLabel.K, 40, true), (SkyHook.KeyLabel.J, 38, false), (SkyHook.KeyLabel.K, 40, false));
            yield return null; yield return null; yield return null;
            // The game drops the hook's keys while its window is not in front, and takes them only while the player has control.
            Check(run.Keys.Values.Sum() - before == 3, "three keys within one frame are three presses", string.Join(" ", run.Keys.Select(k => k.Key + "=" + k.Value)) + ", before " + before
                + ", focused " + Application.isFocused + ", state " + c.stateMachine?.GetState() + ", hook " + RDInput.asyncKeyboard.isActive + ", left in the queue " + AsyncInputManager.keyQueue.Count);

            // As in a free-roam part.
            c.gameworld = false;
            yield return null; yield return null; yield return null;
            StatsScreen.Toggle();
            Check(!StatsScreen.Open, "the window stays shut in a free-roam part");
            StatsScreen.Close();
            c.gameworld = true;
            Check(Recorder.Current == run, "a free-roam part does not end the run");

            // Tiles 8 and 9 are missed, and no-fail goes on.
            yield return MissTwo(c);
            Check(_missed > 0 && _reached >= 22, "no-fail carried the run to the end", _missed + " missed, tile " + _reached + ", state " + c.stateMachine.GetState());
            MapTally map = book.Main.Favourite;
            Check(map != null && book.Main.Clears == 0 && map.Best > 0f && map.Best < 0.6f, "such a run is no clear and its best is where it missed", book.Main.Clears + " clears, best " + map?.Best);

            HitMarginLimit limit = GCS.hitMarginLimit;
            GCS.hitMarginLimit = HitMarginLimit.PurePerfectOnly;
            yield return Level("a hit too soon with Pure Perfect only", () => Custom(chart), 5, book, Pitch.Main, true);
            GCS.hitMarginLimit = limit;
            Check(book.Main.Deaths == 1, "and it is a death", book.Main.Deaths.ToString());

            yield return Menu();
            var field = Field();
            yield return null; yield return null; yield return null;
            Check(field.isFocused && StatsScreen.Typing, "typing in one of the game's text fields is seen", "focused " + field.isFocused);
            Destroy(field.gameObject);
            yield return null; yield return null;
            Check(!StatsScreen.Typing, "and so is its end");

            StatsScreen.Toggle();
            yield return null; yield return null;
            Check(StatsScreen.Open && Ui.AnyWindowOpen, "the window opens in the menu");
            AccessTools.Field(typeof(StatsScreen), "_stage").SetValue(null, null);
            yield return null; yield return null;
            Check(!StatsScreen.Open && !Ui.AnyWindowOpen, "a window that breaks closes, and the game has its keys back");
            Done();
        }

        private static TMPro.TMP_InputField Field()
        {
            var go = new GameObject("StatsSelfTestField", typeof(RectTransform), typeof(Canvas));
            var text = new GameObject("Text", typeof(RectTransform)).AddComponent<TMPro.TextMeshProUGUI>();
            text.transform.SetParent(go.transform, false);
            var field = go.AddComponent<TMPro.TMP_InputField>();
            field.textViewport = (RectTransform)go.transform;
            field.textComponent = text;
            field.ActivateInputField();
            return field;
        }

        private static string Player()
        {
            string path = Path.Combine(Recorder.GameFolder, "PrismStats", Book.FileName);
            return File.Exists(path) ? File.ReadAllText(path) : null;
        }

        private void Done()
        {
            System.Threading.Tasks.Task.WaitAll(_saving.ToArray());
            if (_saving.Any(t => !t.Result)) Check(false, "every picture is saved");
            Say(_bad == 0 ? "SELFTEST DONE, ALL PASS" : "SELFTEST DONE, " + _bad + " FAILED");
            Application.Quit();
        }

        private static IEnumerator Menu()
        {
            GCS.speedTrialMode = false;
            GCS.nextSpeedRun = 1f;
            if (ADOBase.sceneName == "scnLevelSelect") yield break;
            scrController.instance.QuitToMainMenu();
            yield return Until(() => ADOBase.sceneName == "scnLevelSelect" && scrController.instance != null, 20f);
            yield return new WaitForSecondsRealtime(1f);
        }

        private static IEnumerator Until(Func<bool> true_, float seconds)
        {
            float end = Time.realtimeSinceStartup + seconds;
            while (!true_() && Time.realtimeSinceStartup < end) yield return null;
        }

        private static void Enter(float speed)
        {
            scrController.instance.EnterLevel("1-1", speed != 1f);
            GCS.nextSpeedRun = speed;
        }

        private static void Custom(string chart) => scrController.instance.LoadCustomLevel(chart, "");

        private string Chart()
        {
            string file = Path.Combine(_out, "chart", "main.adofai");
            Directory.CreateDirectory(Path.GetDirectoryName(file));
            // The pitch is the chart's own and must not make this a speed trial.
            File.WriteAllText(file, "{\"angleData\": [" + string.Join(", ", Enumerable.Range(0, 24).Select(i => i % 8 < 6 ? 0 : 90)) + "], \"settings\": {\"version\": 13, \"artist\": \"Nobody\", \"song\": \"<b>Self test</b>\", \"author\": \"Stats\", " +
                "\"songFilename\": \"\", \"bpm\": 150, \"volume\": 100, \"offset\": 0, \"pitch\": 110, \"hitsound\": \"Kick\", \"countdownTicks\": 4}, \"actions\": [], \"decorations\": []}");
            return file;
        }

        // Plays until so many tiles are behind, then lets go; compares the run's counts with the game's.
        private IEnumerator Level(string what, Action enter, int tiles, Book book, Pitch pitch, bool early = false, bool menu = true)
        {
            long keys = book[pitch].Presses, hits = book[pitch].Hits.Values.Sum(), attempts = book[pitch].Attempts;
            var kinds = new Dictionary<string, long>(book[pitch].Hits);
            _pressed = 0; _byKey.Clear(); _gameHits = null;
            if (menu) yield return Menu();
            enter();
            yield return Until(() => scrController.instance != null && scrController.instance.gameworld && ADOBase.sceneName != "scnLevelSelect", 30f);
            float end = Time.realtimeSinceStartup + 45f, nudge = 0f, there = 0f;
            Run run = null;
            while (Time.realtimeSinceStartup < end)
            {
                yield return null;
                if (Recorder.Current != null) run = Recorder.Current;
                else if (run != null) break;
                scrController c = scrController.instance;
                if (c == null) continue;
                if (run == null)
                {
                    // The level waits for a first key.
                    if (Time.realtimeSinceStartup > nudge) { nudge = Time.realtimeSinceStartup + 1.5f; _key = KeyCode.Space; _press = Time.frameCount + 1; }
                    continue;
                }
                if (c.currentSeqID >= tiles && there == 0f) there = Time.realtimeSinceStartup;
                // A beat of the test's chart is 0.36 s: 40 degrees too soon.
                scrFloor on = c.playerOne.currFloor;
                bool byGame = _partAuto && on != null && (on.auto && on.holdLength > -1 || on.nextfloor != null && on.nextfloor.auto);
                bool due = byGame ? false : c.currentSeqID < tiles ? c.planetarySystem.chosenPlanet.AutoShouldHitNow() : early && Time.realtimeSinceStartup > there + 0.27f;
                if (due && c.currentSeqID >= tiles) { early = false; tiles = int.MaxValue; }
                if (due)
                {
                    _key = _pressed % 3 == 0 ? KeyCode.F : KeyCode.J;
                    _press = Time.frameCount + 1;
                    _pressed++;
                    string name = _key.ToString();
                    _byKey[name] = _byKey.TryGetValue(name, out long n) ? n + 1 : 1;
                }
                _gameHits = (int[])scrMistakesManager.marginTrackers[0].hitMarginsCount.Clone();
            }
            if (_gameHits == null) { Check(false, what + ": no run", "scene " + ADOBase.sceneName + " state " + scrController.instance?.stateMachine?.GetState()); yield break; }
            // After the hit that ends the level.
            int[] now = scrMistakesManager.marginTrackers[0].hitMarginsCount;
            if (now.Sum() >= _gameHits.Sum()) _gameHits = (int[])now.Clone();
            _gamePure = scrMistakesManager.marginTrackers[0].IsAllPurePerfect();
            float accuracy = scrMistakesManager.marginTrackers[0].percentXAcc;
            yield return new WaitForSecondsRealtime(0.5f);
            Recorder.Settle();
            _last = run;
            Check(run != null && book[pitch].Attempts == attempts + 1, what + ": one run", run == null ? "no run" : "speed " + run.Speed);
            if (run == null) yield break;
            Check(run.Keys.Values.Sum() == _pressed && _byKey.All(k => run.Keys.TryGetValue(k.Key, out long n) && n == k.Value), what + ": keys are those pressed",
                string.Join(" ", run.Keys.Select(k => k.Key + "=" + k.Value)) + " pressed " + _pressed);
            Check(book[pitch].Presses - keys == _pressed, what + ": keys are in the record");
            string game = "", ours = "";
            foreach (var m in ((HitMargin[])Enum.GetValues(typeof(HitMargin))).Distinct())
            {
                if (m.ToString() == "FailedFloor") continue;
                if (_gameHits[(int)m] != 0) game += m + "=" + _gameHits[(int)m] + " ";
                if (run.Hits.TryGetValue(m.ToString(), out long n)) ours += m + "=" + n + " ";
            }
            if (_partAuto) Say("autoplay tiles: game " + game + "| ours " + ours);
            else Check(game == ours, what + ": judgements are the game's", "game " + game + "| ours " + ours);
            Check(run.Pure == (run.Cleared && _gamePure), what + ": pure perfect as the game has it", "ours " + run.Pure + ", game " + _gamePure + ", cleared " + run.Cleared);
            // What ends a run is in the game's accuracy and not in ours.
            if (!_partAuto && !run.Hits.Keys.Any(Run.Ends))
            {
                var alone = new Tally();
                foreach (var hit in run.Hits) alone.Hits[hit.Key] = hit.Value;
                Check(alone.XAcc is float x && Mathf.Abs(x - accuracy) < 0.0005f, what + ": XAcc is the game's", alone.XAcc + " " + accuracy);
            }
            Check(run.Seconds > 1 && run.Seconds < 60, what + ": time", run.Seconds.ToString("0.0"));
        }

        private IEnumerator Pictures(string record)
        {
            yield return new WaitForSecondsRealtime(1f);
            float[] during = { 0.12f, 0.34f, 0.65f };
            foreach (bool korean in new[] { false, true })
            {
                Settings.Now.Language = korean ? "ko" : "en";
                if (Directory.Exists(record)) Directory.Delete(record, true);
                Diary diary = Sample(out Book sample, record);
                Recorder.Use(sample, diary, record);
                StatsScreen.Toggle();
                Check(StatsScreen.Open, "the window opens" + (korean ? " in Korean" : ""));
                if (!StatsScreen.Open) yield break;
                if (!korean) Say("large letters: " + Big.Used);
                yield return null; yield return null; yield return null;
                int pages = 0;
                while (true)
                {
                    StatsScreen.Stage.Jump(pages);
                    if (StatsScreen.Stage.Page != pages) break;
                    if (!korean)
                        foreach (float t in during)
                        {
                            StatsScreen.Stage.Jump(pages, t);
                            yield return Shot("en-" + (pages + 1) + "-at" + t.ToString("0.00"));
                        }
                    StatsScreen.Stage.Jump(pages);
                    // Measured with nothing else going on.
                    yield return null; yield return null;
                    float from = Time.realtimeSinceStartup; int frames = Time.frameCount;
                    if (!korean) yield return new WaitForSecondsRealtime(0.4f);
                    if (!korean) Say("page " + (pages + 1) + ": " + ((Time.realtimeSinceStartup - from) * 1000f / (Time.frameCount - frames)).ToString("0.0") + " ms a frame");
                    yield return Shot((korean ? "ko-" : "en-") + (pages + 1));
                    pages++;
                }
                Check(pages == (Instances.Read(Recorder.GameFolder).Count > 0 ? 14 : 13), "pages", pages.ToString());
                if (!korean) yield return Keys("");
                yield return Filter(sample, diary, korean ? "ko-" : "en-", !korean);
                // A narrow and a small window.
                foreach (var (name, w, h) in new[] { ("narrow", 620f, 760f), ("small", 760f, 440f) })
                {
                    var root = StatsScreen.Surface.Root;
                    root.style.right = root.style.bottom = UnityEngine.UIElements.StyleKeyword.Auto;
                    root.style.width = w; root.style.maxHeight = h;
                    yield return null; yield return null; yield return null; yield return null;
                    for (int i = 0; i < pages; i++)
                    {
                        StatsScreen.Stage.Jump(i);
                        yield return null; yield return null;
                        yield return Shot((korean ? "ko-" : "en-") + name + "-" + (i + 1));
                    }
                    if (!korean) yield return Keys(name + "-");
                    yield return Filter(sample, diary, (korean ? "ko-" : "en-") + name + "-", false);
                }
                StatsScreen.Close();
                yield return null;
                StatsScreen.Toggle();
                yield return null; yield return null; yield return null;
                yield return Pictures(record, korean ? "ko-" : "en-");
                yield return Choose(sample, korean ? "ko-" : "en-");
                yield return Reset(record, sample, korean ? "ko-" : "en-");
                StatsScreen.Close();
                yield return null;
            }
            Settings.Now.Language = "en";

            // The first time: nothing recorded.
            Recorder.Use(new Book(), new Diary(), record);
            StatsScreen.Toggle();
            yield return null; yield return null; yield return null;
            for (int i = 0; i < 13; i++) { StatsScreen.Stage.Jump(i); yield return null; yield return null; yield return Shot("empty-" + (i + 1)); }
            StatsScreen.Close();
            yield return null;

            // Escape closes it, through whichever mod asks first.
            StatsScreen.Toggle();
            yield return null; yield return null;
            yield return Scroll();
            Ui.CloseTop();
            yield return null; yield return null;
            Check(StatsScreen.Open && !Ui.AnyWindowOpen && StatsScreen.Surface.Root.resolvedStyle.display == DisplayStyle.Flex, "Escape gives the game its keys back while the window goes");
            yield return Until(() => !StatsScreen.Open, 1f);
            Check(!StatsScreen.Open, "Escape closes the window");
            StatsScreen.Toggle();
            yield return new WaitForSecondsRealtime(0.5f);
            Check(StatsScreen.Surface.Root.resolvedStyle.opacity == 1f, "the window has come in");
            yield return Click(BoxOf(Of<object>(Bar, "_close")));
            yield return Until(() => !StatsScreen.Open, 1f);
            _point = null;
            Check(!StatsScreen.Open && !Ui.AnyWindowOpen, "and so does its X");
        }

        // One notch, one page, at once; and a swipe's long tail turns no second one.
        private IEnumerator Scroll()
        {
            _point = StatsScreen.Surface.Root.worldBound.center;
            _wheel = new Queue<float>();
            var seen = new List<string>();
            IEnumerator Send(int due, params float[] frames)
            {
                foreach (float f in frames) _wheel.Enqueue(f);
                yield return null; yield return null;
                int soon = StatsScreen.Stage.Page;
                yield return new WaitForSecondsRealtime(1.6f);
                VisualElement page = ((ReelSection)PageAt(StatsScreen.Stage.Page)).Root;
                if (soon != due || StatsScreen.Stage.Page != due || Mathf.Abs(page.worldBound.y - StatsScreen.Surface.Root.worldBound.y) > 0.5f) seen.Add("page " + soon + ", then " + StatsScreen.Stage.Page + " at " + page.worldBound.y + " for " + due);
            }
            yield return Send(1, -1f);
            yield return Send(2, Enumerable.Range(0, 90).Select(i => -4f * Mathf.Pow(0.95f, i)).ToArray());
            yield return Send(1, 1f);
            yield return Send(0, 1f);
            yield return Send(0, 1f);
            _wheel = null;
            _point = null;
            Check(seen.Count == 0, "each push of the wheel turns one page", string.Join(" | ", seen));
        }

        private static readonly System.Diagnostics.Stopwatch Own = new System.Diagnostics.Stopwatch();
        private static void Before() => Own.Start();
        private static void After() => Own.Stop();

        // Every frame while something moves, not at rest. Own: what Stats' code takes of a frame; the rest is Unity's drawing and the game.
        private IEnumerator Frames(string what, float seconds)
        {
            var all = new List<float>(); var own = new List<float>();
            int collected = GC.CollectionCount(0);
            float from = Time.realtimeSinceStartup, last = from;
            while (last - from < seconds)
            {
                Own.Reset();
                yield return null;
                float now = Time.realtimeSinceStartup;
                all.Add((now - last) * 1000f); own.Add((float)Own.Elapsed.TotalMilliseconds);
                last = now;
            }
            float worst = all.Max(); int at = all.IndexOf(worst), over = all.Count(f => f > 12.5f);
            float mean = all.Average(), ownMean = own.Average(), ownWorst = own.Max();
            all.Sort();
            Say($"{what,-26} {all.Count,4} frames  mean {mean,5:0.0}  95% {all[(int)(all.Count * 0.95f)],5:0.0}  worst {worst,6:0.0} (no. {at})  over 12.5 ms: {over,3}  own {ownMean:0.0}, worst {ownWorst:0.0}  collections {GC.CollectionCount(0) - collected}");
        }

        // In the menu, and in the editor over the chart named in speed-chart.txt beside the output folder.
        private IEnumerator Speed(HarmonyLib.Harmony harmony, string record)
        {
            harmony.Patch(AccessTools.Method(typeof(StatsScreen), "Tick"), new HarmonyMethod(typeof(SelfTest), nameof(Before)), new HarmonyMethod(typeof(SelfTest), nameof(After)));
            Diary diary = Sample(out Book sample, record);
            Recorder.Use(sample, diary, record);
            int sync = QualitySettings.vSyncCount, rate = Application.targetFrameRate;
            Say("vsync " + sync + ", target " + rate + ", display " + Screen.currentResolution);
            string heavy = Path.Combine(Path.GetDirectoryName(_out), "speed-chart.txt");
            foreach (string where in new[] { "menu", "editor" })
            {
                if (where == "editor")
                {
                    if (!File.Exists(heavy)) break;
                    scrController.instance.GoToLevelEditor();
                    yield return Until(() => ADOBase.sceneName == "scnEditor" && scnEditor.instance != null && scnEditor.instance.floors.Count > 1, 30f);
                    yield return new WaitForSecondsRealtime(3f);
                    string chart = File.ReadAllText(heavy).Trim();
                    scnEditor.instance.OpenLevel(chart);
                    yield return new WaitForSecondsRealtime(1f);
                    yield return Until(() => scnEditor.instance.customLevel.levelPath == chart && !scnEditor.instance.isLoading, 60f);
                    yield return new WaitForSecondsRealtime(4f);
                }
                yield return Frames(where + " alone, as played", 1f);
                // As the player has it: frames that come too late.
                System.Reflection.FieldInfo active = AccessTools.Field(AccessTools.TypeByName("Sapphire.EditorIdle"), "_lastActive");
                StatsScreen.Toggle();
                yield return Frames(where + " opening, as played", 4f);
                float usual = 1000f / (float)Screen.currentResolution.refreshRateRatio.value;
                float began = Time.realtimeSinceStartup; int frames = Time.frameCount;
                yield return new WaitForSecondsRealtime(1f);
                float each = (Time.realtimeSinceStartup - began) * 1000f / (Time.frameCount - frames);
                Check(each < usual * 1.3f, "the open window keeps the display's frame rate in the " + where, each.ToString("0.0") + " ms a frame, display " + usual.ToString("0.0") + ", Sapphire " + (active != null));
                StatsScreen.Close();
                if (where == "editor" && active != null)
                {
                    yield return new WaitForSecondsRealtime(2.5f);
                    Check(Application.targetFrameRate != rate || QualitySettings.vSyncCount != sync, "and Sapphire saves power again once it is closed", Application.targetFrameRate + " " + QualitySettings.vSyncCount);
                    active.SetValue(null, Time.realtimeSinceStartup);
                }
                yield return new WaitForSecondsRealtime(0.3f);
                // Unlimited: what a frame really costs. Sapphire puts the rate back first.
                active?.SetValue(null, float.MaxValue);
                yield return null; yield return null;
                QualitySettings.vSyncCount = 0; Application.targetFrameRate = -1;
                yield return null; yield return null;
                yield return Frames(where + " alone", 1f);
                float from = Time.realtimeSinceStartup;
                StatsScreen.Toggle();
                Say($"opening takes {(Time.realtimeSinceStartup - from) * 1000f:0} ms at once");
                yield return Frames(where + " opening", 3.6f);
                object pager = Of<object>(StatsScreen.Stage, "_pager");
                int pages = Of<IList<ReelSection>>(StatsScreen.Stage, "_sections").Count;
                for (int i = 1; i < pages; i++)
                {
                    AccessTools.Method(pager.GetType(), "Go").Invoke(pager, new object[] { i });
                    yield return Frames(where + " to page " + (i + 1), 2.4f);
                }
                from = Time.realtimeSinceStartup;
                StatsScreen.Show(Period.Of(Reach.Month, DateTime.Now));
                Say($"another period takes {(Time.realtimeSinceStartup - from) * 1000f:0} ms at once");
                yield return Frames(where + " another period", 2f);
                QualitySettings.vSyncCount = sync; Application.targetFrameRate = rate;
                StatsScreen.Close();
                active?.SetValue(null, Time.realtimeSinceStartup);
                yield return null;
            }
            Check(Player() == _player, "the player's record was not touched");
            Done();
        }

        private static string Text(Book b) => string.Join(" / ", new[] { b.Main, b.Practice, b.Speed }.Select(t => $"{t.Seconds:0.0} {t.Attempts} {t.Deaths} {t.Clears} {t.Presses} {t.Hits.Values.Sum()} {t.Maps.Count}"));
        private static bool Same(Book a, Book b) => Text(a) == Text(b);

        private static T Of<T>(object of, string field) => (T)AccessTools.Field(of.GetType(), field).GetValue(of);
        private static object PageAt(int i) => Of<IList<ReelSection>>(StatsScreen.Stage, "_sections")[i];
        private static object Bar => AccessTools.Field(typeof(StatsScreen), "_bar").GetValue(null);
        private static VisualElement BoxOf(object pill) => Of<VisualElement>(pill, "Box");

        private static IEnumerator Click(VisualElement on)
        {
            _point = on.worldBound.center;
            _clickAt = Time.frameCount + 1;
            for (int i = 0; i < 5; i++) yield return null;
            yield return Until(() => Bar == null || ((TopBar)Bar).Rests, 2f);
        }

        // Each reach by a click, and its arrows as far as they go: the pages show what the days of that period add up to.
        private IEnumerator Filter(Book life, Diary diary, string prefix, bool every)
        {
            var reaches = Of<Array>(Bar, "_reaches");
            object back = Of<object>(Bar, "_back"), next = Of<object>(Bar, "_next"), reset = Of<object>(Bar, "_reset");
            Rect whole = StatsScreen.Surface.Root.worldBound;
            var wrong = new List<string>();
            void See()
            {
                Period period = Of<Period>(Bar, "_period");
                long due = (period.Reach == Reach.All ? life : diary.Sum(period)).Keys.Presses, shown = Of<long>(PageAt(1), "_total");
                string name = period.Reach + " " + period.Name(false);
                if (due != shown) wrong.Add(name + ": " + shown + " for " + due);
                float at = whole.xMin;
                var row = reaches.Cast<object>().Concat(period.Reach == Reach.All ? new object[0] : new[] { back, next }).Select(BoxOf).Concat(new[] { Of<Label>(Bar, "_name"), BoxOf(reset) }).ToList();
                foreach (VisualElement e in row)
                {
                    Rect box = e.worldBound;
                    if (box.xMin < at - 1f || box.xMax > whole.xMax || box.yMin < whole.yMin) wrong.Add(name + ": " + e.name + " at " + box + " after " + at);
                    at = box.xMax;
                }
                var heading = StatsScreen.Surface.Root.Query<VisualElement>("Heading").ToList().Where(h => h.worldBound.y >= whole.y && h.worldBound.y < whole.yMax).Select(h => h.worldBound.yMin).DefaultIfEmpty(float.MaxValue).Min();
                if (BoxOf(reset).worldBound.yMax > heading) wrong.Add(name + ": the bar reaches into the heading");
            }
            if (every)
            {
                // Paging through the weeks builds all pages each time.
                float longest = 0f, all = 0f;
                for (int i = 0; i < 12; i++)
                {
                    float from = Time.realtimeSinceStartup;
                    StatsScreen.Show(Period.Of(Reach.Week, DateTime.Today.AddDays(-7 * i)));
                    float took = (Time.realtimeSinceStartup - from) * 1000f;
                    longest = Mathf.Max(longest, took); all += took;
                    yield return null;
                    from = Time.realtimeSinceStartup;
                    yield return null;
                    longest = Mathf.Max(longest, (Time.realtimeSinceStartup - from) * 1000f);
                }
                Say($"another period: {all / 12f:0.0} ms to build, longest frame {longest:0.0} ms");
            }
            StatsScreen.Stage.Jump(6);
            for (int i = 1; i <= 4; i++)
            {
                yield return Click(BoxOf(reaches.GetValue(i % 4)));
                Reach reach = (Reach)(i % 4);
                if (Of<Period>(Bar, "_period").Reach != reach) wrong.Add("no " + reach);
                if (StatsScreen.Stage.Page != 6) wrong.Add("the page was turned");
                See();
                if (reach == Reach.All) break;
                foreach (int page in every ? new[] { 0, 6, 7, 8 } : new[] { 6 })
                {
                    StatsScreen.Stage.Jump(page);
                    _point = null;
                    yield return null; yield return null;
                    yield return Shot(prefix + reach + "-" + (page + 1));
                }
                StatsScreen.Stage.Jump(6);
                // The last steps back to the first day, from a period or two after it: the samples start years back, too far to walk.
                StatsScreen.Show(Period.Of(reach, diary.First.Value.AddDays(reach == Reach.Week ? 14 : reach == Reach.Month ? 62 : 366)));
                yield return null; yield return null;
                yield return Until(() => Bar == null || ((TopBar)Bar).Rests, 2f);
                int steps = 0, forth = 0;
                for (; steps < 60 && !Of<bool>(back, "Off"); steps++) { yield return Click(BoxOf(back)); See(); }
                Period first = Of<Period>(Bar, "_period");
                if (steps == 0 || first.From > diary.First || first.To <= diary.First) wrong.Add(reach + " stops at " + first.Name(false));
                yield return Click(BoxOf(back));
                if (Of<Period>(Bar, "_period").From != first.From) wrong.Add("past the first day");
                // Up to twelve periods back from today, and as many forth to where the arrow ends.
                StatsScreen.Show(Period.Of(reach, DateTime.Today));
                yield return null; yield return null;
                yield return Until(() => Bar == null || ((TopBar)Bar).Rests, 2f);
                for (steps = 0; steps < 12 && !Of<bool>(back, "Off"); steps++) { yield return Click(BoxOf(back)); See(); }
                while (!Of<bool>(next, "Off") && forth++ < 60) { yield return Click(BoxOf(next)); See(); }
                if (forth != steps) wrong.Add(reach + ": " + steps + " back, " + forth + " forth");
            }
            Check(wrong.Count == 0, prefix + "every week, month and year shows its own numbers, and the bar has its place", string.Join(" | ", wrong.Take(5)));

            // Pointing at a graph.
            foreach (var (page, name) in new[] { (6, "over-time"), (7, "when") })
            {
                StatsScreen.Stage.Jump(page);
                yield return null; yield return null;
                var graphs = page == 7 ? new[] { Of<Graph>(PageAt(page), "_hours") } : Of<Graph[]>(PageAt(page), "_graphs");
                if (page == 7) yield return Year(diary, Of<YearView>(PageAt(page), "_year"), Of<VisualElement>(graphs[0], "_root"), whole, prefix);
                foreach (Graph graph in graphs)
                {
                    var root = Of<VisualElement>(graph, "_root"); var tag = Of<VisualElement>(graph, "_tag"); var plot = Of<Rect>(graph, "_plot"); float slot = Of<float>(graph, "_slot");
                    var points = Of<Graph.Point[]>(graph, "_points");
                    var off = new List<string>();
                    for (int i = 0; i < points.Length; i++)
                    {
                        _point = root.LocalToWorld(new Vector2(plot.x + (i + 0.5f) * slot, plot.center.y));
                        yield return null; yield return null;
                        string said = Of<Label>(graph, "_said").text;
                        if (!Of<bool>(graph, "_line") || points[i].Value.HasValue) { if (said != points[i].Name + " · " + points[i].Said) off.Add(i + ": " + said); }
                        Rect box = tag.worldBound;
                        if (tag.resolvedStyle.display != DisplayStyle.Flex || box.xMin < whole.xMin || box.xMax > whole.xMax || box.yMin < root.worldBound.yMin - 1f) off.Add(i + " at " + box);
                    }
                    Check(off.Count == 0, prefix + name + ": pointing at each of " + points.Length + " says its value", string.Join(" | ", off.Take(4)));
                    _point = root.LocalToWorld(new Vector2(plot.x + (points.Length - 2.5f) * slot, plot.center.y));
                    yield return null; yield return null;
                    if (graph == graphs[0] || every) yield return Shot(prefix + name + "-point-" + Array.IndexOf(graphs, graph));
                }
                _point = null;
            }
        }

        // Every fifth day and the ends, by pointing at its square.
        private IEnumerator Year(Diary diary, YearView year, VisualElement below, Rect whole, string prefix)
        {
            var grid = Of<YearGrid>(year, "_grid"); var root = Of<VisualElement>(year, "_root"); var tag = Of<VisualElement>(year, "_tag"); var at = Of<Vector2>(year, "_at"); float step = Of<float>(year, "_step");
            var off = new List<string>();
            int days = (grid.To - grid.From).Days, lead = (grid.From - grid.At(0, 0)).Days;
            for (int i = 0; i < days; i = i == days - 1 ? days : Math.Min(days - 1, i + 5))
            {
                DateTime day = grid.From.AddDays(i);
                _point = root.LocalToWorld(at + new Vector2((lead + i) / 7 + 0.4f, (lead + i) % 7 + 0.4f) * step);
                yield return null; yield return null;
                double seconds = diary.At(day)?.Seconds ?? 0;
                string said = Of<Label>(year, "_said").text, due = Format.Date(day, Words.Korean) + " · " + (seconds > 0 ? Format.Time(seconds, Words.Korean) : Words.T("not played"));
                Rect box = tag.worldBound;
                if (!said.StartsWith(due) || grid.Level(day) > 0 != seconds > 0) off.Add(due + " is " + said);
                if (tag.resolvedStyle.display != DisplayStyle.Flex || box.xMin < whole.xMin || box.xMax > whole.xMax) off.Add(due + " at " + box);
                if (i == 355) yield return Shot(prefix + "year-point");
            }
            _point = root.LocalToWorld(at + new Vector2(0.4f, -1f) * step);
            yield return null; yield return null;
            if (tag.resolvedStyle.display != DisplayStyle.None) off.Add("a tag beside the days");
            if (root.worldBound.yMax > below.worldBound.yMin || root.worldBound.xMax > whole.xMax || at.x + step * grid.Weeks > root.layout.width + 1f) off.Add("no room: " + root.worldBound + ", then " + below.worldBound + ", squares to " + (at.x + step * grid.Weeks));   // the layout snaps to pixels, up to 0.75 here
            Check(off.Count == 0 && grid.Played > 3, prefix + "every square of the year is its day", grid.Played + " played, " + string.Join(" | ", off.Take(4)));
            _point = null;
        }

        // The pictures of one page and of all, by clicks; what they show is for the eye.
        private IEnumerator Pictures(string record, string prefix)
        {
            object share = Of<object>(Bar, "_share"), one = Of<object>(Bar, "_one"), every = Of<object>(Bar, "_every"), reset = Of<object>(Bar, "_reset"), month = Of<Array>(Bar, "_reaches").GetValue(2);
            bool Shown(object pill) => BoxOf(pill).resolvedStyle.display == DisplayStyle.Flex;
            string folder = Path.Combine(record, "pictures"), opened = null;
            string Note() => Of<Label>(Bar, "_name").text;
            Action<string> reveal = Share.Reveal;
            Share.Reveal = to => opened = to;
            StatsScreen.Stage.Jump(6);
            yield return Click(BoxOf(share));
            Check(Shown(one) && Shown(every) && !Shown(share) && !Shown(reset) && !Directory.Exists(folder), prefix + "share asks which pages");
            Rect whole = StatsScreen.Surface.Root.worldBound, a = BoxOf(one).worldBound, b = BoxOf(every).worldBound;
            Check(a.xMin > Of<Label>(Bar, "_name").worldBound.xMax - 0.5f && b.xMin > a.xMax && b.xMax <= whole.xMax, prefix + "and has room for it", a + " " + b);
            yield return Shot(prefix + "share-ask");
            yield return Click(StatsScreen.Surface.Root.Q("Reel"));
            Check(Shown(share) && Shown(reset) && !Share.Busy, prefix + "a click elsewhere takes it back");

            yield return Click(BoxOf(month));
            StatsScreen.Stage.Jump(6);
            yield return Click(BoxOf(share));
            yield return Click(BoxOf(one));
            Check(Share.Busy && !Shown(month) && !Shown(one), prefix + "the buttons are gone for the picture");
            yield return Until(() => !Share.Busy, 20f);
            yield return null; yield return null;
            string[] files = Directory.Exists(folder) ? Directory.GetFiles(folder, "*", SearchOption.AllDirectories) : new string[0];
            Check(files.Length == 1 && files[0].EndsWith(" page 7.png") && opened == folder && Note() == Words.T("Saved in the game's PrismStats/pictures folder"), prefix + "one page is one picture", string.Join(", ", files) + " | " + opened + " | " + Note());
            Check(Shown(month) && Shown(share) && !Shown(one) && StatsScreen.Stage.Page == 6, prefix + "and the buttons are back");
            if (files.Length == 1) File.Copy(files[0], Path.Combine(_out, prefix + "shared-month-7.png"), true);
            _point = null;
            yield return Shot(prefix + "share-saved");
            // Once is enough of a wait that long.
            if (!Words.Korean) yield return new WaitForSecondsRealtime(8.5f);
            if (!Words.Korean) Check(Note() == Of<Period>(Bar, "_period").Name(Words.Korean), prefix + "then the bar says the month again", Note());

            yield return Click(BoxOf(Of<Array>(Bar, "_reaches").GetValue(0)));
            StatsScreen.Stage.Jump(6);
            yield return Click(BoxOf(share));
            float from = Time.realtimeSinceStartup;
            yield return Click(BoxOf(every));
            yield return Until(() => !Share.Busy, 60f);
            float took = Time.realtimeSinceStartup - from;
            yield return null; yield return null;
            files = Directory.GetDirectories(folder).SelectMany(Directory.GetFiles).OrderBy(f => f, StringComparer.Ordinal).ToArray();
            var bad = new List<string>();
            foreach (string file in files)
            {
                var picture = new Texture2D(2, 2);
                picture.LoadImage(File.ReadAllBytes(file));
                Color32[] all = picture.GetPixels32();
                if (picture.width != Screen.width || picture.height != Screen.height) bad.Add(Path.GetFileName(file) + " " + picture.width + "x" + picture.height);
                if (all.Any(c => c.a != 255) || all.Distinct().Take(50).Count() < 50) bad.Add(Path.GetFileName(file) + " is see-through or empty");
                UnityEngine.Object.Destroy(picture);
                yield return null;
            }
            Check(files.Length == StatsScreen.Pages && bad.Count == 0 && files.Select(Path.GetFileName).SequenceEqual(Enumerable.Range(1, files.Length).Select(i => $"page {i:00}.png")), prefix + "all pages are " + StatsScreen.Pages + " pictures of the whole screen", files.Length + " in " + took.ToString("0.0") + " s " + string.Join(", ", bad));
            Check(StatsScreen.Stage.Page == 6 && opened == Path.GetDirectoryName(files.FirstOrDefault() ?? ""), prefix + "and the page that was open is back", StatsScreen.Stage.Page + " " + opened);
            foreach (string file in files) File.Copy(file, Path.Combine(_out, prefix + "shared-" + Path.GetFileName(file).Replace(' ', '-')), true);

            // No folder can be made where a file lies.
            Directory.Delete(folder, true);
            File.WriteAllText(folder, "");
            opened = null;
            yield return Click(BoxOf(share));
            yield return Click(BoxOf(one));
            yield return Until(() => !Share.Busy, 20f);
            yield return null; yield return null;
            Check(Note() == Words.T("Could not save the pictures. Try again.") && opened == null, prefix + "a disk that takes none is said", Note());
            File.Delete(folder);
            // Closed in the middle of it.
            yield return Click(BoxOf(share));
            yield return Click(BoxOf(every));
            StatsScreen.Close();
            yield return new WaitForSecondsRealtime(1f);
            Check(!Share.Busy && opened == null, prefix + "closing the window ends it");
            Share.Reveal = reveal;
            _point = null;
            StatsScreen.Toggle();
            yield return new WaitForSecondsRealtime(0.5f);
        }

        // The judgements of clears alone, and the last page: its two limits, and a language that changes every word at once.
        private IEnumerator Choose(Book life, string prefix)
        {
            string language = Settings.Now.Language, other = language == "ko" ? "en" : "ko";
            VisualElement Word(object choices, int i) => BoxOf(Of<Array>(choices, "_all").GetValue(i));
            foreach (int i in new[] { 1, 0 })
            {
                StatsScreen.Stage.Jump(2);
                yield return null; yield return null;
                yield return Click(Word(Of<object>(PageAt(2), "_of"), i));
                long due = Judgement.Shown(i == 1 ? life.Main.ClearHits : life.Main.Hits).Sum(k => k.Count), shown = Of<long>(PageAt(2), "_total");
                Check(StatsScreen.Stage.Page == 2 && Settings.Now.ClearsOnly == (i == 1) && shown == due, prefix + "the judgements are " + (i == 1 ? "of clears alone" : "of all attempts again"), shown + " for " + due);
                StatsScreen.Stage.Jump(2);
                if (i == 1) yield return Shot(prefix + "clears-only");
            }
            int last = StatsScreen.Pages;
            object Row(string field, int i) => Of<Array>(PageAt(last), field).GetValue(i);
            StatsScreen.Stage.Jump(last);
            yield return null; yield return null;
            yield return Click(Word(Row("_more", 0), 0));
            yield return Click(Word(Row("_more", 0), 0));
            yield return Click(Word(Row("_less", 0), 0));
            yield return Click(Word(Row("_more", 1), 0));
            Settings saved = Settings.Load(Recorder.Folder);
            Check(saved.Progress == 1 && saved.Accuracy == 50 && Of<TextField>(Row("_values", 0), "_field").value == "1", prefix + "both limits change by a click, and are saved", saved.Progress + " " + saved.Accuracy);
            Settings.Now.Progress = 0; Settings.Now.Accuracy = 0;
            foreach (string to in new[] { other, language })
            {
                yield return Click(Word(Of<object>(PageAt(last), "_language"), to == "en" ? 1 : 2));
                string title = Of<Label>(PageAt(0), "_word").text, bar = Of<Label>(Of<object>(Bar, "_share"), "Text").text;
                Check(StatsScreen.Stage.Page == last && Words.Korean == (to == "ko") && title == (to == "ko" ? "통계" : "STATS") && bar == (to == "ko" ? "공유" : "Share"), prefix + "the language is " + to + " at once", title + " " + bar);
            }
            _point = null;
        }

        // Two clicks, and not one, nor one and another elsewhere.
        private IEnumerator Reset(string record, Book life, string prefix)
        {
            object reset = Of<object>(Bar, "_reset"), year = Of<Array>(Bar, "_reaches").GetValue(1);
            string before = life.ToJson();
            Book Now() => Recorder.Read((b, d) => b);
            StatsScreen.Stage.Jump(3);
            yield return Click(BoxOf(reset));
            yield return Shot(prefix + "reset-sure");
            Check(Same(Now(), life) && Of<Label>(reset, "Text").text == Words.T("Click again to reset"), prefix + "one click on the reset only asks", Of<Label>(reset, "Text").text);
            yield return Click(BoxOf(year));
            yield return Click(BoxOf(reset));
            Check(Same(Now(), life), prefix + "a click elsewhere takes it back");
            yield return new WaitForSecondsRealtime(4.3f);
            yield return Click(BoxOf(reset));
            Check(Same(Now(), life), prefix + "and so does waiting");
            yield return new WaitForSecondsRealtime(0.5f);   // a double click does not reset
            yield return Click(BoxOf(reset));
            yield return new WaitForSecondsRealtime(3f);
            _point = null;
            yield return Shot(prefix + "reset-done");
            string kept = Directory.GetDirectories(record, "before reset *").FirstOrDefault();
            Check(Now().Main.Attempts == 0 && StatsScreen.Stage.Page == 0 && Of<long>(PageAt(1), "_total") == 0, prefix + "the second click starts from nothing");
            Check(kept != null && Book.Load(kept).ToJson() == before && Same(Diary.Load(kept).Sum(Period.Of(Reach.All, DateTime.Now)), life), prefix + "the old record is kept whole", kept);
            Check(Book.Load(record).Main.Attempts == 0 && Diary.Load(record).First == null, prefix + "and is gone from its place");
            Check(Player() == _player, prefix + "the player's own record was not touched");
        }

        // Each key by a click on its middle: the tag shows what the record has, lies on the page, and goes with the next click.
        private IEnumerator Keys(string prefix)
        {
            StatsScreen.Stage.Jump(1);
            yield return null; yield return null;
            object page = ((IList<ReelSection>)AccessTools.Field(typeof(ReelStage), "_sections").GetValue(StatsScreen.Stage))[1];
            object board = AccessTools.Field(typeof(KeysPage), "_keyboard").GetValue(page);
            T Get<T>(string field) => (T)AccessTools.Field(typeof(KeyboardHeat), field).GetValue(board);
            var root = Get<VisualElement>("_root"); var tag = Get<VisualElement>("_tag"); var text = Get<Label>("_count");
            var counts = Get<Dictionary<string, long>>("_counts");
            float cell = Get<float>("_cell");
            var wrong = new List<string>();
            Rect whole = StatsScreen.Surface.Root.worldBound;
            IEnumerator At(float x, float y, bool click) { _point = root.LocalToWorld(new Vector2(x, y) * cell); if (click) _clickAt = Time.frameCount + 1; yield return null; yield return null; }
            for (int i = 0; i < Keyboard.Keys.Count; i++)
            {
                Keyboard.Key k = Keyboard.Keys[i];
                yield return At(k.X + k.Width * 0.5f, k.Y + k.Height * 0.5f, true);
                string due = k.Name + " · " + Format.Count(counts.TryGetValue(k.Name, out long n) ? n : 0);
                Rect box = tag.worldBound;
                if (text.text != due || tag.resolvedStyle.display != DisplayStyle.Flex) wrong.Add(k.Name + ": " + text.text);
                else if (box.xMin < whole.xMin || box.xMax > whole.xMax || box.yMin < whole.yMin || box.yMax > whole.yMax || text.worldBound.width > box.width + 1f) wrong.Add(k.Name + " at " + box);
                if (k.Name == "K" || k.Name == "Esc" || k.Name == "Num+")
                {
                    yield return new WaitForSecondsRealtime(0.6f);
                    yield return Shot(prefix + "key-" + (k.Name == "Num+" ? "NumPlus" : k.Name));
                }
            }
            Check(wrong.Count == 0, prefix + "a click on each of " + Keyboard.Keys.Count + " keys shows its count", string.Join(", ", wrong.Take(5)));
            Keyboard.Key last = Keyboard.Keys[Keyboard.Keys.Count - 1], first = Keyboard.Keys[0];
            yield return At(last.X + last.Width * 0.5f, last.Y + last.Height * 0.5f, true);
            Check(tag.resolvedStyle.display == DisplayStyle.None, prefix + "a second click on it takes the tag away");
            yield return At(first.X + 0.5f, first.Y + 0.5f, false);
            Check(tag.resolvedStyle.display == DisplayStyle.None, prefix + "pointing alone opens none");
            yield return At(first.X + 0.5f, first.Y + 0.5f, true);
            yield return At(1.5f, 0.5f, true);
            Check(tag.resolvedStyle.display == DisplayStyle.None, prefix + "a click beside the keys takes it away");
            _point = null;
        }

        private readonly List<System.Threading.Tasks.Task<bool>> _saving = new List<System.Threading.Tasks.Task<bool>>();
        private IEnumerator Shot(string name)
        {
            // The frame after the change shows it.
            yield return null;
            yield return new WaitForEndOfFrame();
            Texture2D shot = ScreenCapture.CaptureScreenshotAsTexture();
            Color32[] pixels = shot.GetPixels32();
            uint wide = (uint)shot.width, high = (uint)shot.height;
            Destroy(shot);
            string path = Path.Combine(_out, name + ".png");
            // Beside the game, a few at a time: each is 20 MB until it is saved.
            while (_saving.Count(t => !t.IsCompleted) >= 4) yield return null;
            _saving.Add(System.Threading.Tasks.Task.Run(() => Share.Save(pixels, wide, high, path)));
            yield return null;
        }

        private static Diary Sample(out Book book, string record)
        {
            Diary diary = Samples.Make(out book);
            book.Save(record);
            for (int i = 0; i < 60; i++) diary.Save(record, DateTime.Today.AddMonths(-i).ToString("yyyy-MM"));
            return diary;
        }
    }
}
#endif
