using HarmonyLib;
using Keen.Game2.Client.GameSystems.GPS;
using Keen.Game2.Client.GameSystems.PlayerControl;
using Keen.Game2.Client.UI.InGame;
using Keen.Game2.Game.SessionComponents;
using Keen.Game2.Simulation.GameSystems.Contracts;
using Keen.Game2.Simulation.GameSystems.Encounters;
using Keen.Game2.Simulation.GameSystems.GPS;
using Keen.Game2.Simulation.GameSystems.Player;
using Keen.Game2.Simulation.GameSystems.Sun;
using Keen.VRage.Core.Game.Systems;
using Keen.VRage.DCS.Builders;
using Keen.VRage.DCS.Scenes;
using Keen.VRage.Input;
using Keen.VRage.Library.Diagnostics;
using Keen.VRage.Library.Mathematics;
using Keen.VRage.Library.Serialization.Validation;
using Keen.VRage.Library.Utils;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Threading.Tasks;

namespace SE2GPSPlugin.Patches
{
    [HarmonyPatch(typeof(SessionMarshal), nameof(SessionMarshal.InitSessionComponents))]
    public class SessionMarshalPatch
    {

        public static Session CURRENT_SESSION;

        public static ClientPlayersSessionComponent? GetPlayersSessionComponent()
        {
            if (CURRENT_SESSION == null)
            {
                Log.Default.Info($"[{Plugin.Name}] SessionMarshalPatch GetPlayersSessionComponent : Fail - CURRENT_SESSION is null.");
                return null;
            }
            return CURRENT_SESSION.SessionComponents.Get<ClientPlayersSessionComponent>();
        }

        public static GPSMarkerRenderSessionComponent? GetGPSMarkerRenderSessionComponent()
        {
            if (CURRENT_SESSION == null)
            {
                Log.Default.Info($"[{Plugin.Name}] SessionMarshalPatch GetGPSMarkerRenderSessionComponent : Fail - CURRENT_SESSION is null.");
                return null;
            }
            return CURRENT_SESSION.SessionComponents.Get<GPSMarkerRenderSessionComponent>();
        }

        public static Vector3D? GetAnchorPosition()
        {
            var pcc = GetPlayersSessionComponent();
            if (pcc == null)
            {
                Log.Default.Info($"[{Plugin.Name}] SessionMarshalPatch GetAnchorPosition : Fail - pcc is null.");
                return null;
            }
            return GPSMarkerHelpers.GetAnchorPosition(pcc.LocalPlayerController);
        }

        public static IPerPlayerData? GetPerPlayerData()
        {
            var gmr = GetGPSMarkerRenderSessionComponent();
            if (gmr == null)
            {
                Log.Default.Info($"[{Plugin.Name}] SessionMarshalPatch GetPerPlayerData : Fail - gmr is null.");
                return null;
            }

            var playerDataField = typeof(GPSMarkerRenderSessionComponent).GetField("_playerData", BindingFlags.NonPublic | BindingFlags.Instance);
            if (playerDataField != null)
            {
                var ppd = playerDataField.GetValue(gmr) as IPerPlayerData;
                return ppd;
            }
            else
            {
                Log.Default.Info($"[{Plugin.Name}] SessionMarshalPatch GetPerPlayerData : Fail - playerDataField is null.");
            }

            return null;
        }

        public static GPSMarkersConfiguration? GetGPSMarkersConfiguration()
        {
            var gmr = GetGPSMarkerRenderSessionComponent();
            if (gmr == null)
            {
                Log.Default.Info($"[{Plugin.Name}] SessionMarshalPatch GetGPSMarkersConfiguration : Fail - gmr is null.");
                return null;
            }

            var configurationField = typeof(GPSMarkerRenderSessionComponent).GetField("_configuration", BindingFlags.NonPublic | BindingFlags.Instance);
            if (configurationField != null)
            {
                var gmc = configurationField.GetValue(gmr) as GPSMarkersConfiguration;
                return gmc;
            }
            else
            {
                Log.Default.Info($"[{Plugin.Name}] SessionMarshalPatch GetGPSMarkersConfiguration : Fail - configurationField is null.");
            }

            return null;
        }

        public static ContractPerPlayerData? GetContractPerPlayerData()
        {
            var ppd = GetPerPlayerData();
            if (ppd == null)
            {
                Log.Default.Info($"[{Plugin.Name}] SessionMarshalPatch GetContractPerPlayerData : Fail - ppd is null.");
                return null;
            }
            var pcc = GetPlayersSessionComponent();
            if (pcc == null)
            {
                Log.Default.Info($"[{Plugin.Name}] SessionMarshalPatch GetContractPerPlayerData : Fail - pcc is null.");
                return null;
            }

            return ppd.GetPerPlayerData<ContractPerPlayerData>(pcc.LocalPlayerIdentity);
        }

        public static bool DoAddGpsMarker(string name)
        {
            var cpp = GetContractPerPlayerData();
            if (cpp == null)
            {
                Log.Default.Info($"[{Plugin.Name}] SessionMarshalPatch DoAddGpsMarker : Fail - cpp is null.");
                return false;
            }
            var loc = GetAnchorPosition();
            if (loc == null)
            {
                Log.Default.Info($"[{Plugin.Name}] SessionMarshalPatch DoAddGpsMarker : Fail - loc is null.");
                return false;
            }
            var gmc = GetGPSMarkersConfiguration();
            if (gmc == null)
            {
                Log.Default.Info($"[{Plugin.Name}] SessionMarshalPatch DoAddGpsMarker : Fail - gmc is null.");
                return false;
            }

            var totalMarks = cpp.HUDMarkers.Count(x => x.Id == ContractId.Null) + 1;

            var mark = new ContractHUDMarker();
            mark.Position = loc.Value;
            mark.Color = ColorSRGB.AliceBlue;
            mark.Name = $"CM-{totalMarks.ToString("0000")} : {name}";
            mark.GPSMarkerType = gmc.PlayerMadeMarkerType;
            mark.Icon = gmc.DefaultIcon;

            cpp.HUDMarkers.Add(mark);

            return true;
        }

        public static bool DoClearMarks()
        {
            var cpp = GetContractPerPlayerData();
            if (cpp == null)
            {
                Log.Default.Info($"[{Plugin.Name}] SessionMarshalPatch DoClearMarks : Fail - cpp is null.");
                return false;
            }
            var loc = GetAnchorPosition();
            if (loc == null)
            {
                Log.Default.Info($"[{Plugin.Name}] SessionMarshalPatch DoClearMarks : Fail - loc is null.");
                return false;
            }
            var gmc = GetGPSMarkersConfiguration();
            if (gmc == null)
            {
                Log.Default.Info($"[{Plugin.Name}] SessionMarshalPatch DoClearMarks : Fail - gmc is null.");
                return false;
            }

            int i = 0;
            while (cpp.HUDMarkers.Any(x => x.Id == ContractId.Null) && i < 100)
            {
                var targetToRemove = cpp.HUDMarkers.FirstOrDefault(x => x.Id == ContractId.Null);
                if (targetToRemove != null)
                {
                    cpp.HUDMarkers.Remove(targetToRemove);
                }
                else
                {
                    break;
                }
                i++;
            }

            return true;
        }

        public static bool DoRemoveLastMark()
        {
            var cpp = GetContractPerPlayerData();
            if (cpp == null)
            {
                Log.Default.Info($"[{Plugin.Name}] SessionMarshalPatch DoRemoveLastMark : Fail - cpp is null.");
                return false;
            }
            var loc = GetAnchorPosition();
            if (loc == null)
            {
                Log.Default.Info($"[{Plugin.Name}] SessionMarshalPatch DoRemoveLastMark : Fail - loc is null.");
                return false;
            }
            var gmc = GetGPSMarkersConfiguration();
            if (gmc == null)
            {
                Log.Default.Info($"[{Plugin.Name}] SessionMarshalPatch DoRemoveLastMark : Fail - gmc is null.");
                return false;
            }

            if (cpp.HUDMarkers.Any(x => x.Id == ContractId.Null))
            {
                var targetToRemove = cpp.HUDMarkers.OrderByDescending(x => x.Name).FirstOrDefault();
                if (targetToRemove != null)
                {
                    cpp.HUDMarkers.Remove(targetToRemove);
                }
            }

            return true;
        }

        [HarmonyPrefix]
        static void MyPrefix(ref Session session, ref EntityBuilder sessionComponents)
        {

            if (session != null)
            {
                Log.Default.Info($"[{Plugin.Name}] SessionMarshalPatch MyPrefix : session is not null.");

            }
            else
            {
                Log.Default.Info($"[{Plugin.Name}] SessionMarshalPatch MyPrefix : session is null.");
            }

        }

        [HarmonyPostfix]
        static void MyPostfix(ref Session session, ref EntityBuilder sessionComponents)
        {

            if (session != null)
            {
                Log.Default.Info($"[{Plugin.Name}] SessionMarshalPatch MyPostfix : session is not null.");

                CURRENT_SESSION = session;

            } 
            else
            {
                Log.Default.Info($"[{Plugin.Name}] SessionMarshalPatch MyPostfix : session is null.");

            }

        }

    }
}
