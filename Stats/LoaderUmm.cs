using PrismLib.Bootstrap;
using UnityEngine;
using UnityModManagerNet;

namespace Stats
{
    /// <summary>Entry point of the UMM build: Unity Mod Manager and Celestine call Load when the game opens. Both reload only a mod with an [EnableReloading] class.</summary>
    [EnableReloading]
    internal static class LoaderUmm
    {
        internal static bool Load(UnityModManager.ModEntry entry)
        {
            // Before anything names a PrismLib.UI type: one copy loads per session, so every mod folder's is made the newest first.
            PrismBootstrap.SyncUi();
            var host = PrismModHost.Umm(entry.Info.Id, entry.Info.Version, entry.Path);
            host.Log = entry.Logger.Log;
            host.Warning = entry.Logger.Warning;
            host.Reload = () => ModReload.Request(entry);
            Main.Setup(host);
            entry.OnToggle = (_, on) => { Main.SetActive(on); return true; };
            entry.OnUpdate = (_, __) => Main.Update();
            entry.OnGUI = _ =>
            {
                if (GUILayout.Button(UI.Words.F("Open Stats ({0})", Main.Shortcut.Shown), GUILayout.ExpandWidth(false))) Main.Toggle();
            };
            entry.OnUnload = _ => { Main.Unload(); return true; };
            return true;
        }
    }
}
