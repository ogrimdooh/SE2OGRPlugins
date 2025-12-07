using HarmonyLib;
using Keen.Game2.Client.GameSystems.GPS;
using Keen.Game2.Client.GameSystems.PlayerControl;
using Keen.Game2.Client.UI.InGame;
using Keen.Game2.Client.UI.Library.Help.Tabs;
using Keen.Game2.Client.WorldObjects.CubeGrids;
using Keen.Game2.Game.SessionComponents;
using Keen.Game2.Simulation.GameSystems.Contracts;
using Keen.Game2.Simulation.GameSystems.Encounters;
using Keen.Game2.Simulation.GameSystems.GPS;
using Keen.Game2.Simulation.GameSystems.Ownership;
using Keen.Game2.Simulation.GameSystems.Player;
using Keen.Game2.Simulation.WorldObjects.CubeGrids.Damage;
using Keen.Game2.Simulation.WorldObjects.CubeBlocks;
using Keen.Game2.Simulation.WorldObjects.CubeGrids;
using Keen.VRage.Core.Game.Components;
using Keen.VRage.Core.Game.Systems;
using Keen.VRage.DCS.Builders;
using Keen.VRage.DCS.Scenes;
using Keen.VRage.Input;
using Keen.VRage.Library.Diagnostics;
using Keen.VRage.Library.Extensions;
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

namespace SE2NeedThatGridPlugin.Patches
{
    [HarmonyPatch(typeof(SessionMarshal), nameof(SessionMarshal.InitSessionComponents))]
    public class SessionMarshalPatch
    {

        public static Session CURRENT_SESSION;
        public static Session CURRENT_SERVER_SESSION;

        public static bool nextIsClient = false;

        public static ClientPlayersSessionComponent? GetPlayersSessionComponent()
        {
            if (CURRENT_SESSION == null)
            {
                Log.Default.Info($"[{Plugin.Name}] SessionMarshalPatch GetPlayersSessionComponent : Fail - CURRENT_SESSION is null.");
                return null;
            }
            return CURRENT_SESSION.SessionComponents.Get<ClientPlayersSessionComponent>();
        }

        public static OwnershipSessionComponent? GetOwnershipSessionComponent()
        {
            if (CURRENT_SESSION == null)
            {
                Log.Default.Info($"[{Plugin.Name}] SessionMarshalPatch GetOwnershipSessionComponent : Fail - CURRENT_SESSION is null.");
                return null;
            }
            return CURRENT_SESSION.SessionComponents.Get<OwnershipSessionComponent>();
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

        public static bool DoRemoveAllUnusedGrids()
        {            
            if (CURRENT_SERVER_SESSION == null)
            {
                Log.Default.Info($"[{Plugin.Name}] SessionMarshalPatch DoGetAllNearGrids : Fail - CURRENT_SERVER_SESSION is null.");
                return false;
            }
            if (CURRENT_SESSION == null)
            {
                Log.Default.Info($"[{Plugin.Name}] SessionMarshalPatch DoGetAllNearGrids : Fail - CURRENT_SESSION is null.");
                return false;
            }
            var pcc = GetPlayersSessionComponent();
            if (pcc == null)
            {
                Log.Default.Info($"[{Plugin.Name}] SessionMarshalPatch DoGetAllNearGrids : Fail - pcc is null.");
                return false;
            }
            var loc = GetAnchorPosition();
            if (loc == null)
            {
                Log.Default.Info($"[{Plugin.Name}] SessionMarshalPatch DoGetAllNearGrids : Fail - loc is null.");
                return false;
            }

            var grids = CURRENT_SERVER_SESSION.GetEntitiesOfType<CubeGridComponent>();

            foreach (var entity in grids)
            {

                var grid = entity.Get<CubeGridComponent>();

                var blocks = grid.CubeBlockStorage.GetAllCubeBlocks().ToHashSet();
                var total = blocks.Count;
                var functionalWorking = blocks.Count(x => (x as FunctionalBlockComponent)?.Working ?? false);

                Log.Default.Info($"[{Plugin.Name}] SessionMarshalPatch DoRemoveAllUnusedGrids : Access target grid : {grid.DisplayName}. Total blocks {total} | Working blocks {functionalWorking}.");

                if (functionalWorking == 0 || total == 1)
                {

                    if (total < 100)
                    {
                        Log.Default.Info($"[{Plugin.Name}] SessionMarshalPatch DoRemoveAllUnusedGrids : Remove : {grid.DisplayName}.");

                        CURRENT_SERVER_SESSION.MarkEntityForClose(entity);
                    }

                }

            }

            return true;
        }

        public static bool DoGetAllNearGrids()
        {
            if (CURRENT_SESSION == null)
            {
                Log.Default.Info($"[{Plugin.Name}] SessionMarshalPatch DoGetAllNearGrids : Fail - CURRENT_SESSION is null.");
                return false;
            }
            var pcc = GetPlayersSessionComponent();
            if (pcc == null)
            {
                Log.Default.Info($"[{Plugin.Name}] SessionMarshalPatch DoGetAllNearGrids : Fail - pcc is null.");
                return false;
            }
            var occ = GetOwnershipSessionComponent();
            if (occ == null)
            {
                Log.Default.Info($"[{Plugin.Name}] SessionMarshalPatch DoGetAllNearGrids : Fail - occ is null.");
                return false;
            }
            var loc = GetAnchorPosition();
            if (loc == null)
            {
                Log.Default.Info($"[{Plugin.Name}] SessionMarshalPatch DoGetAllNearGrids : Fail - loc is null.");
                return false;
            }

            var grids = CURRENT_SESSION.GetEntitiesOfType<CubeGridComponent>();
            var gridsQuery = grids.Where(x => IsNearTo(loc, x.Get<WorldTransformComponent>()?.WorldTransform.Position, 500));

            if (gridsQuery.Any())
            {

                foreach (var entity in gridsQuery)
                {

                    var grid = entity.Get<CubeGridComponent>();

                    Log.Default.Info($"[{Plugin.Name}] SessionMarshalPatch DoGetAllNearGrids : Access target grid : {grid.DisplayName}.");
                    /*
                    foreach (var c in entity.Components)
                    {
                        Log.Default.Info($"[{Plugin.Name}] SessionMarshalPatch DoGetAllNearGrids : Grid Components : {c.GetType().FullName}.");
                    }
                    */
                    var permissions = entity.Get<GridPermissionsComponent>();
                    if (permissions != null)
                    {
                        Log.Default.Info($"[{Plugin.Name}] SessionMarshalPatch DoGetAllNearGrids : Grid Permissions : {permissions.BuildPermissions}.");
                    }
                    else
                    {
                        Log.Default.Info($"[{Plugin.Name}] SessionMarshalPatch DoGetAllNearGrids : Fail - grid permissions not found.");
                    }

                    var ownership = entity.Get<OwnershipComponent>();
                    if (ownership != null)
                    {
                        if (ownership.Owner != pcc.LocalPlayerIdentity)
                        {

                            Log.Default.Info($"[{Plugin.Name}] SessionMarshalPatch DoGetAllNearGrids : Grid owner has been request to change to local player.");
                            var task = occ.RequestCreateOwnershipTransfer(ownership.Owner, pcc.LocalPlayerIdentity, entity);
                            task.GetAwaiter().OnCompleted(() => { 
                            
                                if (task.TryGetResult(out bool managedToCreateRequest))
                                {
                                    if (managedToCreateRequest)
                                    {
                                        Log.Default.Info($"[{Plugin.Name}] SessionMarshalPatch DoGetAllNearGrids : Grid owner change auto accept request.");
                                        var task2 = occ.RequestAcceptOwnershipTransfer(pcc.LocalPlayerIdentity, entity);
                                        task2.GetAwaiter().OnCompleted(() => {

                                            if (task2.TryGetResult(out bool managedToAcceptRequest))
                                            {
                                                if (managedToAcceptRequest)
                                                {
                                                    Log.Default.Info($"[{Plugin.Name}] SessionMarshalPatch DoGetAllNearGrids : Grid owner is changed to local player.");
                                                }
                                                else
                                                {
                                                    Log.Default.Info($"[{Plugin.Name}] SessionMarshalPatch DoGetAllNearGrids : Fail - managedToAcceptRequest is false.");
                                                }
                                            }
                                            else
                                            {
                                                Log.Default.Info($"[{Plugin.Name}] SessionMarshalPatch DoGetAllNearGrids : Fail - request task2 was fail.");
                                            }

                                        });
                                    }
                                    else
                                    {
                                        Log.Default.Info($"[{Plugin.Name}] SessionMarshalPatch DoGetAllNearGrids : Fail - managedToCreateRequest is false.");
                                    }
                                }
                                else
                                {
                                    Log.Default.Info($"[{Plugin.Name}] SessionMarshalPatch DoGetAllNearGrids : Fail - request task was fail.");
                                }
                            
                            });

                            /*
                            var ownerField = typeof(OwnershipComponent).GetField("_owner", BindingFlags.NonPublic | BindingFlags.Instance);
                            if (ownerField != null)
                            {
                                ownerField.SetValue(ownership, pcc.LocalPlayerIdentity);
                                Log.Default.Info($"[{Plugin.Name}] SessionMarshalPatch DoGetAllNearGrids : Grid owner has changed to local player.");
                            }
                            else
                            {
                                Log.Default.Info($"[{Plugin.Name}] SessionMarshalPatch DoGetAllNearGrids : Fail - ownerField is null.");
                            }*/
                        }
                        else
                        {
                            Log.Default.Info($"[{Plugin.Name}] SessionMarshalPatch DoGetAllNearGrids : Grid is owner by local player.");
                        }
                    }
                    else
                    {
                        Log.Default.Info($"[{Plugin.Name}] SessionMarshalPatch DoGetAllNearGrids : Fail - grid ownership not found.");
                    }

                }

            }
            else
            {
                Log.Default.Info($"[{Plugin.Name}] SessionMarshalPatch DoGetAllNearGrids : Fail - no grids around.");
                return false;
            }

            return true;
        }

        private static bool IsNearTo(Vector3D? from, Vector3D? to, double distance)
        {
            if (from == null || to == null)
            {
                return false;
            }
            return Vector3D.Distance(from.Value, to.Value) < distance;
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

                if (nextIsClient)
                {
                    CURRENT_SESSION = session;
                    nextIsClient = false;
                } 
                else
                {
                    CURRENT_SERVER_SESSION = session;
                    nextIsClient = true;
                }
            } 
            else
            {
                Log.Default.Info($"[{Plugin.Name}] SessionMarshalPatch MyPostfix : session is null.");

            }

        }

    }
}
