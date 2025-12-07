using Avalonia.Input;
using HarmonyLib;
using Keen.Game2.Client.GameSystems.GPS;
using Keen.Game2.Client.GameSystems.PlayerControl;
using Keen.Game2.Client.UI.InGame;
using Keen.Game2.Game.SessionComponents;
using Keen.Game2.Simulation.GameSystems.Contracts;
using Keen.Game2.Simulation.GameSystems.Encounters;
using Keen.Game2.Simulation.GameSystems.GPS;
using Keen.Game2.Simulation.GameSystems.Ownership;
using Keen.Game2.Simulation.GameSystems.Player;
using Keen.Game2.Simulation.GameSystems.ProceduralGeneration;
using Keen.Game2.Simulation.GameSystems.Sun;
using Keen.Game2.Simulation.WorldObjects.CubeGrids;
using Keen.VRage.Core.Game.Components;
using Keen.VRage.Core.Game.GameSystems.ProceduralGeneration.Volume;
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
using System.Reflection.Metadata.Ecma335;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace SE2MoreAsteroidsPlugin.Patches
{
    [HarmonyPatch(typeof(SessionMarshal), nameof(SessionMarshal.InitSessionComponents))]
    public class SessionMarshalPatch
    {

        public static Session CURRENT_SESSION;

        public const float BASE_DENSITY = 0.0007f;

        public const float BASE_MULTIPLIER = 5.0f;

        public static ColonizationSectorProceduralGenerationDataSessionComponent? GetColonizationSessionComponent()
        {
            if (CURRENT_SESSION == null)
            {
                Log.Default.Info($"[{Plugin.Name}] SessionMarshalPatch GetColonizationSessionComponent : Fail - CURRENT_SESSION is null.");
                return null;
            }
            return CURRENT_SESSION.SessionComponents.Get<ColonizationSectorProceduralGenerationDataSessionComponent>();
        }

        public static bool DoOverrideProceduralDefinition()
        {
            if (CURRENT_SESSION == null)
            {
                Log.Default.Info($"[{Plugin.Name}] SessionMarshalPatch DoOverrideProceduralDefinition : Fail - CURRENT_SESSION is null.");
                return false;
            }
            var wsp = GetColonizationSessionComponent();
            if (wsp == null)
            {
                Log.Default.Info($"[{Plugin.Name}] SessionMarshalPatch DoOverrideProceduralDefinition : Fail - wsp is null.");
                return false;
            }


            ColonizationSectorProceduralGenerationDataDefinition? gmc;
            var definitionField = typeof(ColonizationSectorProceduralGenerationDataSessionComponent).GetField("_definition", BindingFlags.NonPublic | BindingFlags.Instance);
            if (definitionField != null)
            {
                gmc = definitionField.GetValue(wsp) as ColonizationSectorProceduralGenerationDataDefinition;
            }
            else
            {
                Log.Default.Info($"[{Plugin.Name}] SessionMarshalPatch GetGPSMarkersConfiguration : Fail - configurationField is null.");
                return false;
            }

            if (gmc == null)
            {
                Log.Default.Info($"[{Plugin.Name}] SessionMarshalPatch DoOverrideProceduralDefinition : Fail - gmc is null.");
                return false;
            }

            var densityProperty = typeof(VolumeDefinition).GetProperty("Density", BindingFlags.Public | BindingFlags.Instance);
            if (densityProperty == null)
            {
                Log.Default.Info($"[{Plugin.Name}] SessionMarshalPatch GetGPSMarkersConfiguration : Fail - densityProperty is null.");
                return false;
            }

            var density = BASE_DENSITY * BASE_MULTIPLIER;
            foreach (var key in gmc.SectorVolumes.Keys)
            {
                Log.Default.Info($"[{Plugin.Name}] SessionMarshalPatch DoOverrideProceduralDefinition : Sector {key} - Density = {gmc.SectorVolumes[key].Density} -> Value will change to {density}.");
                densityProperty.SetValue(gmc.SectorVolumes[key], density);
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

                if (DoOverrideProceduralDefinition())
                {
                    Log.Default.Info($"[{Plugin.Name}] SessionMarshalPatch MyPostfix : procedural values has changed.");
                }
                else
                {
                    Log.Default.Info($"[{Plugin.Name}] SessionMarshalPatch MyPostfix : fail to change procedural values.");
                }

            } 
            else
            {
                Log.Default.Info($"[{Plugin.Name}] SessionMarshalPatch MyPostfix : session is null.");

            }

        }

    }
}
