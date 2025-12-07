using HarmonyLib;
using Keen.Game2.Game.Plugins;
using Keen.VRage.Library.Diagnostics;
using System.Reflection;

namespace SE2MoreAsteroidsPlugin
{

    public class Plugin : IPlugin, IDisposable
    {

        public const string Name = "SE2MoreAsteroidsPlugin";

        private Harmony _harmony = new(Name);

        public Plugin(PluginHost host)
        {
            Log.Default.Info($"[{Name}] Loading plugins.");

            try
            {

                _harmony.PatchAll(Assembly.GetExecutingAssembly());

            }
            catch (Exception e)
            {
                Log.Default.WriteLine($"[{Name}] Fail to initialize: {e}");
                return;
            }

            Log.Default.Info($"[{Name}] Finished loading plugins.");
        }

        public void Dispose()
        {
            Log.Default.Info($"[{Name}] Unloading plugins.");

            try
            {



            }
            catch (Exception e)
            {
                Log.Default.WriteLine($"[{Name}] Fail to dispose: {e}");
                return;
            }

            Log.Default.Info($"[{Name}] Unloaded plugins.");
        }

    }

}