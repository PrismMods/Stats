using System;
using System.IO;
using System.Runtime.CompilerServices;
using PrismLib.Bootstrap;
using UnityEngine;

namespace Stats
{
    /// <summary>What both loaders call. Counting is Game/Recorder.cs, the window UI/StatsScreen.cs.</summary>
    internal static class Main
    {
        internal static readonly PrismShortcut Shortcut = new PrismShortcut("Alt+S", () => Core.Settings.Now.Shortcut);
        private static PrismModHost _host;
        private static bool _active, _uiBroken, _broken;

        internal static string Version => _host.Version;
        internal static void Log(string message) => _host.Log(message);
        /// <summary>Loads the mod again from its file; says why when it can't. Null where the mod loader has no such thing.</summary>
        internal static Func<string> Reload => _host.Reload;

        internal static void Setup(PrismModHost host)
        {
            _host = host;
            // 7th Beat Games' modding rules: the game's own log must say it is modded.
            Debug.Log("This game is modded (Stats " + host.Version + ").");
            // Beside the mods, not in them: Celestine Client gives every instance its own Mods and UserData.
            string mods = host.ModsRoot.TrimEnd('/', '\\');
            Game.Recorder.Load(Path.GetDirectoryName(mods));
            Application.quitting += Game.Recorder.Finish;
        }

        internal static void SetActive(bool on)
        {
            if (on == _active) return;
            _active = on;
            if (on) { Game.Recorder.Install(); return; }
            Game.Recorder.Finish();
            Game.Recorder.Uninstall();
            if (!_uiBroken) Close();
        }

        /// <summary>For good: another copy of this mod is about to take its place.</summary>
        internal static void Unload()
        {
            SetActive(false);
            Application.quitting -= Game.Recorder.Finish;
            if (!_uiBroken) Silence();
        }

        internal static void Update()
        {
            if (!_active) return;
            if (!_broken)
                try { Game.Recorder.Tick(); }
                catch (Exception e) { _broken = true; _host.Warning("Counting is off until the game restarts: " + e); }
            if (_uiBroken) return;
            try { TickUi(); }
            // Mono never asks again for a missing reference, so without its libraries the window stays off this session.
            catch (Exception e)
            {
                _uiBroken = true;
                _host.Warning("The Stats window is off until the game restarts: " + e);
                // Left open it would keep every key from the game.
                try { Close(); } catch (Exception) { }
            }
        }

        internal static void Toggle()
        {
            if (!_uiBroken) Open();
        }

        // Apart from their callers, whose try can only catch a missing PrismLib.UI in a method it calls.
        [MethodImpl(MethodImplOptions.NoInlining)] private static void TickUi()
        {
            PrismGate.Tick("Stats", "PrismMods.Stats.Gate");
            if (!_updateBroken)
                try { TickUpdate(); }
                // After a reload the PrismLib.UI in memory may be older than this copy of the mod.
                catch (Exception e) { _updateBroken = true; _host.Warning("No updates until the game restarts: " + (e.InnerException ?? e).Message); }
            UI.StatsScreen.Tick();
#if DEBUG
            Dev.SelfTest.Tick();
#endif
        }
        private static bool _updateBroken;
        [MethodImpl(MethodImplOptions.NoInlining)] private static void TickUpdate() => SelfUpdate.It.Tick();
        [MethodImpl(MethodImplOptions.NoInlining)] private static void StopUpdate() => SelfUpdate.It.Dispose();
        [MethodImpl(MethodImplOptions.NoInlining)] private static void Open() => UI.StatsScreen.Toggle();
        [MethodImpl(MethodImplOptions.NoInlining)] private static void Close()
        {
            UI.StatsScreen.Close();
            if (!_updateBroken) try { StopUpdate(); } catch (Exception) { }
            PrismGate.Shutdown("Stats");
        }

        // The next copy says the language itself.
        [MethodImpl(MethodImplOptions.NoInlining)] private static void Silence()
        {
            if (PrismLib.UI.Toolkit.Words.Language?.Method.Module.Assembly == typeof(Main).Assembly) PrismLib.UI.Toolkit.Words.Language = null;
        }

        // A class of its own, which is not loaded before its first use: Main is, and may be without PrismLib.UI.
        private static class SelfUpdate
        {
            // PrismLib's own words, on this and its restart window; a Prism mod that set this already keeps it.
            static SelfUpdate() { var words = PrismLib.UI.Toolkit.Words.Language; if (words == null) PrismLib.UI.Toolkit.Words.Language = () => UI.Words.Korean ? "ko" : "en"; }
            private static readonly bool Melon = _host.AssetPrefix != _host.Id;
            internal static readonly PrismLib.UI.ModUpdate It = new PrismLib.UI.ModUpdate(_host.Id, _host.Version, _host.AssetPrefix,
                Melon ? _host.InstallRoot : _host.Payload, Melon ? "" : _host.Id + "/", _host.Log) { Auto = true };
        }
    }
}
