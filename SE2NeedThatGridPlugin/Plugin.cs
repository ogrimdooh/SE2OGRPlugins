using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using HarmonyLib;
using Keen.Game2.Game.Plugins;
using Keen.VRage.Library.Diagnostics;
using System.Reflection;
using SE2NeedThatGridPlugin.Patches;

namespace SE2NeedThatGridPlugin
{
    public class Plugin : IPlugin, IDisposable
    {

        public const string Name = "SE2NeedThatGridPlugin";

        private Harmony _harmony = new(Name);

        public Plugin(PluginHost host)
        {
            Log.Default.Info($"[{Name}] Loading plugins.");

            try
            {
                var mainWindowConstructor = Type.GetType("Keen.VRage.UI.AvaloniaInterface.Main.MainWindow, VRage.UI")?.GetConstructor(Type.EmptyTypes);
                var postFixMethod = typeof(Plugin)?.GetMethod(nameof(MainWindow_PostFix),
                    BindingFlags.Static | BindingFlags.Public);

                _harmony.Patch(mainWindowConstructor, postfix: postFixMethod);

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

        public static void MainWindow_PostFix(object __instance)
        {
            void PreviewKeyDown(object? sender, KeyEventArgs e)
            {

                if (e.Key == Key.PageDown && e.KeyModifiers == KeyModifiers.Shift)
                {
                    var resultado = SessionMarshalPatch.CURRENT_SESSION != null;
                    Log.Default.Info($"[{Name}] DoGetAllNearGrids CanExecute ({resultado}).");
                    if (SessionMarshalPatch.CURRENT_SESSION != null)
                    {
                        Log.Default.Info($"[{Name}] DoGetAllNearGrids Execute.");

                        if (SessionMarshalPatch.DoGetAllNearGrids())
                        {
                            Log.Default.Info($"[{Name}] DoGetAllNearGrids Success.");
                        }
                        else
                        {
                            Log.Default.Info($"[{Name}] DoGetAllNearGrids Fail.");
                        }
                    }
                }
                else if (e.Key == Key.Delete && e.KeyModifiers == KeyModifiers.Shift)
                {
                    var resultado = SessionMarshalPatch.CURRENT_SESSION != null;
                    Log.Default.Info($"[{Name}] DoRemoveAllUnusedGrids CanExecute ({resultado}).");
                    if (SessionMarshalPatch.CURRENT_SESSION != null)
                    {
                        Log.Default.Info($"[{Name}] DoRemoveAllUnusedGrids Execute.");

                        if (SessionMarshalPatch.DoRemoveAllUnusedGrids())
                        {
                            Log.Default.Info($"[{Name}] DoRemoveAllUnusedGrids Success.");
                        }
                        else
                        {
                            Log.Default.Info($"[{Name}] DoRemoveAllUnusedGrids Fail.");
                        }
                    }
                }

            }

            (__instance as Window)?.AddDisposableHandler(
                InputElement.KeyDownEvent,
                PreviewKeyDown,
                RoutingStrategies.Tunnel
            );
        }

    }
}
