using System;
using System.Collections.Generic;
using System.Reflection;
using System.Threading.Tasks;
using HarmonyLib;
using MonsterLove.StateMachine;
using Stats.Core;
using UnityEngine;

namespace Stats.Game
{
    /* Watches the game and turns what it sees into runs. A run opens when the level hands over control
       (state PlayerControl) and closes when that state ends, so time starts at the first tile and not
       while the level waits for its first key. Names of enum members are read at run time: their numbers
       differ between versions of the game. */
    internal static class Recorder
    {
        internal static string GameFolder;
        private static string _folder;
        internal static string Folder => _folder;
        private static Book _book = new Book();
        private static Diary _diary = new Diary();
        private static readonly object Lock = new object();
        private static Task _work = Task.CompletedTask;

        private static Run _run;
        private static bool _ending, _moments;
        private static float _progress;
        private static int _readFrame;
        private static readonly List<AnyKeyCode> Pressed = new List<AnyKeyCode>(32);
        private static readonly Dictionary<HitMargin, string> Margins = new Dictionary<HitMargin, string>();
        private static readonly Dictionary<int, string> Codes = new Dictionary<int, string>(), Labels = new Dictionary<int, string>();
        private static HarmonyLib.Harmony _harmony;
        private static readonly EditWatch Watch = new EditWatch();
        private static readonly Func<object, Dictionary<string, int>> ByKind = Kinds;
        private static Edits _edits = new Edits();
        private static readonly Frames Taken = new Frames();

        /// <summary>False when the last thing counted could not be written.</summary>
        internal static bool Saved { get; private set; } = true;

        internal static bool Playing => _run != null && !_ending;

        /// <summary>A level is on and not paused, so no window may take its keys.</summary>
        internal static bool LevelOn => scrController.instance != null && !scrController.instance.paused && (Playing || InLevel(scrController.instance));

        internal static void Load(string game)
        {
            GameFolder = game;
            _folder = System.IO.Path.Combine(game, "PrismStats");
            _book = Book.Load(_folder);
            _diary = Diary.Load(_folder);
            Settings.Now = Settings.Load(_folder);
        }

        internal static void SaveSettings() { if (!Settings.Now.Save(_folder)) Main.Log("Could not save the settings in " + _folder); }

        /// <summary>Seconds worked in the editor since the game started.</summary>
        internal static double Edited { get; private set; }

        /// <summary>The record as it stands this moment, with the run being played and the last edits.</summary>
        internal static T Read<T>(Func<Book, Diary, T> read)
        {
            _run?.Reach(_progress);
            DateTime now = DateTime.Now;
            lock (Lock) return read(_book.With(_run, _edits, now), _diary.With(_run, _edits, now));
        }

#if DEBUG
        /// <summary>Another record in place of the player's, for the self-test.</summary>
        internal static void Use(Book book, Diary diary, string folder) { _work.Wait(); lock (Lock) { _book = book; _diary = diary; _folder = folder; } }
        internal static void Settle() => _work.Wait();
        internal static Run Current => Playing ? _run : null;
#endif

        internal static void Install()
        {
            _harmony = new HarmonyLib.Harmony("PrismMods.Stats");
            foreach (var margin in (HitMargin[])Enum.GetValues(typeof(HitMargin))) Margins[margin] = margin.ToString();
            Patch(typeof(StateBehaviour), "ChangeState", new[] { typeof(Enum) }, nameof(StateChanged), false);
            Patch(typeof(scrMarginTracker), "AddHit", new[] { typeof(HitMargin) }, nameof(Hit), false);
            // Before the game acts on them: both end in a change of state, which closes the run.
            Patch(typeof(scrController), "OnPlayerDied", null, nameof(Died), true);
            Patch(typeof(scrController), "OnLandOnPortal", null, nameof(Landed), true);
            Patch(typeof(scnGame), "LoadLevel", null, nameof(OtherLevel), false);
            Patch(typeof(scnEditor), "NewLevel", null, nameof(OtherLevel), false);
            _moments = Patch(typeof(scrController), "ProcessKeyInputs", new[] { typeof(long) }, nameof(Moment), true);
        }

        private static bool Patch(Type type, string name, Type[] arguments, string with, bool before)
        {
            MethodInfo target = arguments == null ? AccessTools.Method(type, name) : AccessTools.Method(type, name, arguments);
            if (target == null) { Main.Log("This version of the game has no " + type.Name + "." + name + ": Stats counts without it."); return false; }
            var method = new HarmonyMethod(typeof(Recorder).GetMethod(with, BindingFlags.NonPublic | BindingFlags.Static));
            _harmony.Patch(target, before ? method : null, before ? null : method);
            return true;
        }

        internal static void Uninstall()
        {
            if (_harmony == null) return;
            foreach (MethodBase m in new List<MethodBase>(_harmony.GetPatchedMethods()))
                try { _harmony.Unpatch(m, HarmonyPatchType.All, _harmony.Id); }
                catch (Exception e) { Main.Log("Could not remove the patch on " + m.Name + ": " + e.Message); }
            _harmony = null;
        }

        private static void StateChanged(StateBehaviour __instance, Enum newState)
        {
            if (!(__instance is scrController controller)) return;
            // The hit that ends a run can follow the change of state it causes, so the run closes at the next tick.
            if (Playing) { ReadKeys(_run); _ending = true; }
            if (newState.ToString() != "PlayerControl" || !InLevel(controller)) return;
            // The game called: a mistake here must not cost it the rest of its frame.
            try { Close(); Open(controller); }
            catch (Exception e) { Main.Log("Could not count this run: " + e); }
        }

        private static bool InLevel(scrController controller)
        {
            if (controller == null || !controller.gameworld) return false;
            // Levels opened from the menu are played inside the editor's scene, in its play mode.
            scnEditor editor = scnEditor.instance;
            return editor == null || editor.playMode;
        }

        private static void Open(scrController controller)
        {
            scnEditor editor = scnEditor.instance;
            // What the game multiplies the chart's own pitch by.
            float speed = GCS.currentSpeedTrial * (editor != null ? editor.playbackSpeed : 1f);
            _progress = 0f;
            _run = Map.Begin(controller, speed);
            _run.Auto = RDC.auto;
            _run.Eased = GCS.difficulty != Difficulty.Strict;
            _run.Difficulty = GCS.difficulty.ToString();
#if DEBUG
            Main.Log($"run open: '{_run.Title}' by '{_run.Artist}' speed {speed} {_run.Pitch} tile {controller.currentSeqID} checkpoint {GCS.checkpointNum} auto {RDC.auto}");
#endif
        }

        private static void Close()
        {
            Run run = _run;
            if (run == null) return;
            // The press that ends a level ends its run before this frame's keys were read.
            if (!_ending) ReadKeys(run);
            _run = null;
            _ending = false;
            run.Reach(_progress);
#if DEBUG
            long keys = 0, hits = 0;
            foreach (var p in run.Keys) keys += p.Value;
            foreach (var p in run.Hits) hits += p.Value;
            Main.Log($"run closed: {run.Seconds:0.0} s, {keys} keys, {hits} hits, {run.Deaths} deaths, best {run.Best:0.000}, cleared {run.Cleared}, auto {run.Auto}");
#endif
            if (!run.Auto) Write(() => { _book.Add(run); return _diary.Add(run); }, () => run.Map = Map.Key(run));
        }

        // Hashing the chart and writing the file take milliseconds, so away from the game's own thread and in order.
        // add returns the month it changed.
        private static void Write(Func<string> add, Action before = null)
        {
            _work = _work.ContinueWith(_ =>
            {
                try
                {
                    before?.Invoke();
                    lock (Lock)
                    {
                        string month = add();
                        Saved = _book.Save(_folder) & _diary.Save(_folder, month);
                        if (!Saved) Main.Log("Could not save " + _folder);
                    }
                }
                catch (Exception e) { Main.Log("Could not add to the record: " + e); }
            }, TaskScheduler.Default);
        }

        private static void OtherLevel() => Watch.Forget();

        private static void WatchEditor()
        {
            scnEditor editor = scnEditor.instance;
            ADOFAI.LevelData level = editor != null && !editor.playMode && editor.customLevel != null ? editor.levelData : null;
            if (level == null)
            {
                // Not kept past the editor: a long level is large.
                if (editor == null) Watch.Forget();
                WriteEdits();
                return;
            }
            // With another window in front the editor is open, not worked in.
            if (Application.isFocused)
            {
                float worked = Math.Min(1f, Time.unscaledDeltaTime);
                _edits.Seconds += worked;
                Edited += worked;
            }
            Watch.Look(level, editor.customLevel.levelPath, level.isOldLevel ? level.pathData.Length : level.angleData.Count, level.decorations.Count, level.levelEvents.Count, ByKind, _edits);
            if (_edits.Seconds >= 60) WriteEdits();
        }

        private static Dictionary<string, int> Kinds(object level)
        {
            var kinds = new Dictionary<string, int>();
            foreach (ADOFAI.LevelEvent e in ((ADOFAI.LevelData)level).levelEvents)
            {
                string kind = e.eventType.ToString();
                kinds.TryGetValue(kind, out int n);
                kinds[kind] = n + 1;
            }
            return kinds;
        }

        private static void WriteEdits()
        {
            if (!_edits.Any) return;
            Edits done = _edits;
            _edits = new Edits();
            DateTime now = DateTime.Now;
            Write(() => { _book.Add(done, now); return _diary.Add(done, now); });
        }

        /// <summary>The run being played counts up to now, and everything is on disk when this returns.</summary>
        internal static void Finish()
        {
            Close();
            WriteEdits();
            _work.Wait(5000);
        }

        /// <summary>Starts from nothing, with the old record in a folder of its own. False when that could not be done, and nothing changed.</summary>
        internal static bool Reset()
        {
            Finish();
            lock (Lock)
            {
                if (Disk.SetAside(_folder, DateTime.Now) == null) return false;
                _book = new Book();
                _diary = new Diary();
                return true;
            }
        }

        internal static void Tick()
        {
            WatchEditor();
            Run run = _run;
            if (run == null) return;
            scrController controller = scrController.instance;
            // Not InLevel: gameworld is off in a free-roam part, and the run goes on.
            if (_ending || controller == null || scnEditor.instance != null && !scnEditor.instance.playMode) { Close(); return; }
            if (controller.paused) return;
            run.Tick(Time.unscaledDeltaTime);
            if (RDC.auto) run.Auto = true;
            if (GCS.difficulty != Difficulty.Strict) run.Eased = true;
            CheckNoFail(controller, run);
            if (controller.playerOne.failBar.overloadCounter <= 0f) run.Calm();
            float was = _progress;
            if (!run.Carried) _progress = controller.percentComplete;
            // Not of one that begins there: it still counts down.
            if (was < 0.5f && _progress >= 0.5f && _progress - was < 0.2f) Shoot(run, true);
            ReadKeys(run);
        }

        // What the game itself goes by when it saves no result for such a run.
        private static void CheckNoFail(scrController controller, Run run)
        {
            if (!run.Carried && controller.noFail && controller.playerOne.marginTracker.GetDeaths() > 0) run.Carried = true;
        }

        // Every key the game takes as a hit: once per frame, and with asynchronous input once per moment.
        private static void ReadKeys(Run run)
        {
            if (_readFrame == Time.frameCount) return;
            _readFrame = Time.frameCount;
            Read(run, false);
        }

        // With asynchronous input the game goes through a frame's key events moment by moment, and each wipes the last.
        private static void Moment(scrController __instance)
        {
            if (Playing && !__instance.paused && AsyncInputManager.keyDownMask.Count > 0) Read(_run, true);
        }

        private static void Read(Run run, bool moment)
        {
            RDInput.GetMainPressKeys(Pressed);
            foreach (AnyKeyCode key in Pressed)
                if (!_moments || key.value is AsyncKeyCode == moment) run.Press(Name(key), Time.unscaledTime);
        }

        private static string Name(AnyKeyCode key)
        {
            if (key.value is KeyCode code)
            {
                if (!Codes.TryGetValue((int)code, out string name)) Codes[(int)code] = name = KeyName.Of(code.ToString());
                return name;
            }
            if (key.value is AsyncKeyCode async)
            {
                // Keys the hook has no label for still differ by number.
                int id = async.label == SkyHook.KeyLabel.Unknown ? -1 - async.key : (int)async.label;
                if (!Labels.TryGetValue(id, out string name)) Labels[id] = name = id < 0 ? "Key " + async.key : KeyName.Of(async.label.ToString());
                return name;
            }
            return key.value?.ToString() ?? "?";
        }

        // The game switches autoplay on around each hit it makes by itself, also on a chart's autoplay tiles and holds,
        // and gives some of those a judgement like any other.
        private static void Hit(HitMargin hit) { if (_run != null && !RDC.auto && Margins.TryGetValue(hit, out string name)) _run.Hit(name); }

        private static void Died()
        {
            if (!Playing) return;
            _run.Die(_progress);
            Shoot(_run, false);
        }

        // A frame of the level for its page. Its key is known only later, and not on the game's own thread.
        private static void Shoot(Run run, bool half)
        {
            if (run.Auto || !Taken.Wants(run.File ?? run.Map, half)) return;
            string folder = _folder;
            UI.Frame.Take((pixels, wide, high) => _work = _work.ContinueWith(_ =>
            {
                try
                {
                    string path = Disk.Frame(folder, run.Map = Map.Key(run));
                    if (half || !System.IO.File.Exists(path)) Disk.WriteAll(path, UI.Frame.Jpg(pixels, wide, high));
                }
                catch (Exception e) { Main.Log("Could not keep a frame of the level: " + e); }
            }, TaskScheduler.Default));
        }

        private static void Landed()
        {
            // Also the end of a practised section: such a run is not a whole one (Map.Begin), so it is no clear.
            if (!Playing) return;
            CheckNoFail(scrController.instance, _run);
            _run.Clear();
        }
    }
}
