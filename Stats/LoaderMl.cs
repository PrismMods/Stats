extern alias ML;
using System.IO;
using System.Runtime.CompilerServices;
using ML::MelonLoader;
using ML::MelonLoader.Utils;
using PrismLib.Bootstrap;

[assembly: MelonInfo(typeof(Stats.LoaderMl), "Stats", "0.1.0", "PrismMods", "https://github.com/PrismMods/Stats")]
[assembly: MelonGame("7th Beat Games", "A Dance of Fire and Ice")]
[assembly: HarmonyDontPatchAll]

namespace Stats
{
    /* Entry point of the MelonLoader build: Mods/Stats.dll, shipped files in Mods/StatsFiles/ (see PrismModHost).
       No field or signature here may use a PrismLib.UI or Facet type: the class loads before ResolvePayload can find them. */
    public sealed class LoaderMl : MelonMod
    {
        private PrismModHost _host;

        // Early: UMMBridge lists the UMM mods before OnInitializeMelon, so a copy retired there would still run.
        public override void OnEarlyInitializeMelon()
        {
            _host = PrismModHost.Melon("Stats", Info.Version, Path.GetDirectoryName(MelonEnvironment.ModsDirectory));
            _host.Log = LoggerInstance.Msg;
            _host.Warning = LoggerInstance.Warning;
            _host.ResolvePayload();
            PrismBootstrap.SyncUi();   // before anything names a PrismLib.UI type
            _host.RetireUmmCopy();
        }

        public override void OnInitializeMelon() => Run(_host);

        [MethodImpl(MethodImplOptions.NoInlining)]
        private static void Run(PrismModHost host)
        {
            Main.Setup(host);
            Main.SetActive(true);
        }

        public override void OnUpdate() => Main.Update();
        public override void OnDeinitializeMelon() => Main.SetActive(false);
    }
}
