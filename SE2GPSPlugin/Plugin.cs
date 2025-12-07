using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using HarmonyLib;
using Keen.Game2.Client.GameSystems.GPS;
using Keen.Game2.Client.UI.HUD;
using Keen.Game2.Game.Plugins;
using Keen.VRage.Core;
using Keen.VRage.Core.Game.Systems;
using Keen.VRage.Library.Diagnostics;
using SE2GPSPlugin.Patches;
using System.Reflection;
using System.Windows.Input;

namespace SE2GPSPlugin
{
    public class Plugin : IPlugin, IDisposable
    {

        public const string Name = "SE2GPSPlugin";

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

                Log.Default.Info($"[{Name}] PreviewKeyDown Key = {e.Key} | KeyModifiers = {e.KeyModifiers}.");

                if (e.Key == Key.Home && e.KeyModifiers == KeyModifiers.Shift)
                {
                    var resultado = SessionMarshalPatch.CURRENT_SESSION != null;
                    Log.Default.Info($"[{Name}] CreateGPSCommand CanExecute ({resultado}).");
                    if (SessionMarshalPatch.CURRENT_SESSION != null)
                    {
                        Log.Default.Info($"[{Name}] CreateGPSCommand Execute.");

                        if (SessionMarshalPatch.DoAddGpsMarker("Player Custom GPS"))
                        {
                            Log.Default.Info($"[{Name}] CreateGPSCommand Success.");
                        }
                        else
                        {
                            Log.Default.Info($"[{Name}] CreateGPSCommand Fail.");
                        }
                    }
                }
                else if(e.Key == Key.End && e.KeyModifiers == KeyModifiers.Shift)
                {
                    var resultado = SessionMarshalPatch.CURRENT_SESSION != null;
                    Log.Default.Info($"[{Name}] ClearGPSCommand CanExecute ({resultado}).");
                    if (SessionMarshalPatch.CURRENT_SESSION != null)
                    {
                        Log.Default.Info($"[{Name}] ClearGPSCommand Execute.");

                        if (SessionMarshalPatch.DoClearMarks())
                        {
                            Log.Default.Info($"[{Name}] ClearGPSCommand Success.");
                        }
                        else
                        {
                            Log.Default.Info($"[{Name}] ClearGPSCommand Fail.");
                        }
                    }
                }
                else if(e.Key == Key.Delete && e.KeyModifiers == KeyModifiers.Shift)
                {
                    var resultado = SessionMarshalPatch.CURRENT_SESSION != null;
                    Log.Default.Info($"[{Name}] RemoveLastGPSCommand CanExecute ({resultado}).");
                    if (SessionMarshalPatch.CURRENT_SESSION != null)
                    {
                        Log.Default.Info($"[{Name}] RemoveLastGPSCommand Execute.");

                        if (SessionMarshalPatch.DoRemoveLastMark())
                        {
                            Log.Default.Info($"[{Name}] RemoveLastGPSCommand Success.");
                        }
                        else
                        {
                            Log.Default.Info($"[{Name}] RemoveLastGPSCommand Fail.");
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
