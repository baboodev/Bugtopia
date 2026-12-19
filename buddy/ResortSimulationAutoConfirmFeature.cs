using System;
using System.Collections;
using System.Collections.Generic;

namespace HeartopiaMod
{
    // Auto-confirm finished Whimsy Resort construction. Two independent default-on toggles:
    // placed simulation items, and land/area unlock records. Confirm is the same
    // ConfirmBuildEndCommand the in-game confirm buttons send. EventCenter hooks wait until
    // remainingSeconds==0 / IsPendingConfirmation after buildEndUnixSeconds; catch-up scans
    // pick up jobs already waiting when a toggle turns on or the resort world becomes ready.
    // Homeland furniture is ignored.
    public partial class HeartopiaComplete
    {
        private const string ResortAutoConfirmTag = "ResortSimulationAutoConfirm";
        private const string ResortAutoConfirmWorldReadyName = "ResortSimulationAutoConfirm";
        private const string ResortBuildingStatusEventName =
            "XDTDataAndProtocol.Events.BuildingStatusChangedEvent";
        private const int ResortBuildingStatusEventBytes = 16;
        private const string ResortPlotUnlockEventName =
            "XDTDataAndProtocol.Events.PlotUnlockingBuildStatusChangedEvent";
        private const int ResortPlotUnlockEventBytes = 24;
        private const string ResortConfirmBuildEndCommandName =
            "XDT.Scene.Shared.Modules.Build.ConfirmBuildEndCommand";
        private const int ResortAutoConfirmEcsEntityBytes = 32;
        private const float ResortAutoConfirmWaitSliceSeconds = 0.25f;

        private bool resortAutoConfirmPlacedEnabled = true;
        private bool resortAutoConfirmLandEnabled = true;
        private bool resortAutoConfirmHooksRegistered;
        private int resortAutoConfirmWorldEpoch;
        private int resortAutoConfirmPlacedSent;
        private int resortAutoConfirmLandSent;
        private string resortAutoConfirmStatus = "idle";

        private readonly HashSet<uint> resortAutoConfirmPlacedInFlight = new HashSet<uint>();
        private readonly HashSet<uint> resortAutoConfirmLandInFlight = new HashSet<uint>();
        private readonly List<uint> resortAutoConfirmFurniturePins = new List<uint>(64);
        private readonly List<uint> resortAutoConfirmAnchorPins = new List<uint>(32);

        private IntPtr resortAutoConfirmFurnitureClass;
        private IntPtr resortAutoConfirmAnchorClass;
        private IntPtr resortAutoConfirmIsBuildingGetter;
        private IntPtr resortAutoConfirmAreaIdGetter;
        private IntPtr resortAutoConfirmGetNetworkEntity;
        private IntPtr resortAutoConfirmIsSimulationPlacedItem;
        private IntPtr resortAutoConfirmIsPendingConfirmation;
        private IntPtr resortAutoConfirmTryRead;
        private IntPtr resortAutoConfirmGetUnixTime;
        private IntPtr resortAutoConfirmGetUnixTimeMs;
        private IntPtr resortAutoConfirmCanManage;
        private IntPtr resortAutoConfirmSimulationSystemClass;
        private IntPtr resortAutoConfirmGetAnyEntity;
        private IntPtr resortAutoConfirmEntityGetNetId;
        private IntPtr resortAutoConfirmEcsTryGetOpen;
        private IntPtr resortAutoConfirmEcsServiceClass;
        private IntPtr resortAutoConfirmUnlockFilterClass;
        private IntPtr resortAutoConfirmTryGetFirst;
        private IntPtr resortAutoConfirmIntKeyClass;
        private IntPtr resortAutoConfirmInflatedFilterTryGet;

        internal string GetResortAutoConfirmStatus()
        {
            return this.resortAutoConfirmStatus;
        }

        private void SetResortAutoConfirmPlacedEnabled(bool value)
        {
            if (value == this.resortAutoConfirmPlacedEnabled)
            {
                return;
            }

            this.resortAutoConfirmPlacedEnabled = value;
            try { this.SaveKeybinds(false); } catch { }
            this.AddMenuNotification(
                this.L("Auto-confirm placed resort builds") + ": " + (value ? this.L("On") : this.L("Off")),
                value ? new UnityEngine.Color(0.45f, 1f, 0.55f) : new UnityEngine.Color(1f, 0.55f, 0.55f));
            if (value)
            {
                this.CatchUpResortAutoConfirmPlaced();
            }
        }

        private void SetResortAutoConfirmLandEnabled(bool value)
        {
            if (value == this.resortAutoConfirmLandEnabled)
            {
                return;
            }

            this.resortAutoConfirmLandEnabled = value;
            try { this.SaveKeybinds(false); } catch { }
            this.AddMenuNotification(
                this.L("Auto-confirm resort land unlock") + ": " + (value ? this.L("On") : this.L("Off")),
                value ? new UnityEngine.Color(0.45f, 1f, 0.55f) : new UnityEngine.Color(1f, 0.55f, 0.55f));
            if (value)
            {
                this.CatchUpResortAutoConfirmLand();
            }
        }

        private bool TryResortAutoConfirmOnWorldReady()
        {
            if (!this.EnsureAuraMonoApiReady() || !this.AttachAuraMonoThread())
            {
                return false;
            }

            if (!this.TryResolveResortAutoConfirmApis())
            {
                return false;
            }

            if (!this.resortAutoConfirmHooksRegistered)
            {
                bool buildingOk = this.RegisterGameEventHook(
                    ResortBuildingStatusEventName,
                    ResortBuildingStatusEventBytes,
                    this.OnResortBuildingStatusChangedEvent);
                bool plotOk = this.RegisterGameEventHook(
                    ResortPlotUnlockEventName,
                    ResortPlotUnlockEventBytes,
                    this.OnResortPlotUnlockingBuildStatusChangedEvent);
                if (!buildingOk || !plotOk)
                {
                    FeatureLog.Fail(ResortAutoConfirmTag, "event hook registration refused");
                    return false;
                }

                this.resortAutoConfirmHooksRegistered = true;
            }

            this.ResetResortAutoConfirmWorldStateIfNeeded();
            if (this.resortAutoConfirmPlacedEnabled)
            {
                this.CatchUpResortAutoConfirmPlaced();
            }

            if (this.resortAutoConfirmLandEnabled)
            {
                this.CatchUpResortAutoConfirmLand();
            }

            FeatureLog.Life(ResortAutoConfirmTag, "world-ready hooks installed");
            return true;
        }

        private void ResetResortAutoConfirmWorldStateIfNeeded()
        {
            int epoch = AuraMonoWorldEpoch;
            if (epoch == this.resortAutoConfirmWorldEpoch)
            {
                return;
            }

            this.resortAutoConfirmWorldEpoch = epoch;
            this.resortAutoConfirmPlacedInFlight.Clear();
            this.resortAutoConfirmLandInFlight.Clear();
        }

        private void OnResortBuildingStatusChangedEvent(GameEventSnapshot e)
        {
            uint entityNetId = e.ReadUInt32(0);
            bool isBuilding = e.ReadBool(4);
            long buildEndUnixSeconds = (long)e.ReadUInt64(8);
            if (entityNetId == 0U)
            {
                return;
            }

            if (!isBuilding)
            {
                this.resortAutoConfirmPlacedInFlight.Remove(entityNetId);
                return;
            }

            if (!this.resortAutoConfirmPlacedEnabled)
            {
                return;
            }

            this.ResetResortAutoConfirmWorldStateIfNeeded();
            if (!this.resortAutoConfirmPlacedInFlight.Add(entityNetId))
            {
                return;
            }

            if (!this.TryResortAutoConfirmCanManage()
                || !this.TryResortAutoConfirmIsSimulationPlacedItem(entityNetId))
            {
                this.resortAutoConfirmPlacedInFlight.Remove(entityNetId);
                return;
            }

            ModCoroutines.Start(this.WaitThenConfirmResortPlaced(entityNetId, buildEndUnixSeconds));
        }

        private void OnResortPlotUnlockingBuildStatusChangedEvent(GameEventSnapshot e)
        {
            uint recordNetId = e.ReadUInt32(0);
            bool isBuilding = e.ReadBool(8);
            long buildEndUnixSeconds = (long)e.ReadUInt64(16);
            if (recordNetId == 0U)
            {
                return;
            }

            if (!isBuilding)
            {
                this.resortAutoConfirmLandInFlight.Remove(recordNetId);
                return;
            }

            if (!this.resortAutoConfirmLandEnabled)
            {
                return;
            }

            this.ResetResortAutoConfirmWorldStateIfNeeded();
            if (!this.resortAutoConfirmLandInFlight.Add(recordNetId))
            {
                return;
            }

            ModCoroutines.Start(this.WaitThenConfirmResortLand(recordNetId, buildEndUnixSeconds));
        }

        private IEnumerator WaitThenConfirmResortPlaced(uint netId, long buildEndUnixSeconds)
        {
            int epoch = this.resortAutoConfirmWorldEpoch;
            while (this.resortAutoConfirmPlacedEnabled && epoch == AuraMonoWorldEpoch)
            {
                if (this.TryResortAutoConfirmGetUnixTime(out long now) && now >= buildEndUnixSeconds)
                {
                    break;
                }

                yield return ModWait.Realtime(ResortAutoConfirmWaitSliceSeconds);
            }

            if (!this.resortAutoConfirmPlacedEnabled || epoch != AuraMonoWorldEpoch)
            {
                this.resortAutoConfirmPlacedInFlight.Remove(netId);
                yield break;
            }

            // buildEndUnixSeconds is a coarse gate only: remainingSeconds can still be >0
            // after that unix second, and IsPendingConfirmation is true only at remaining==0.
            while (this.resortAutoConfirmPlacedEnabled
                && epoch == AuraMonoWorldEpoch
                && this.resortAutoConfirmPlacedInFlight.Contains(netId)
                && this.TryResortAutoConfirmViewEntityAlive(netId))
            {
                if (this.TryResortAutoConfirmIsPendingConfirmation(netId))
                {
                    this.TryConfirmResortPlacedNow(netId);
                    yield break;
                }

                yield return ModWait.Realtime(ResortAutoConfirmWaitSliceSeconds);
            }

            this.resortAutoConfirmPlacedInFlight.Remove(netId);
        }

        private IEnumerator WaitThenConfirmResortLand(uint recordNetId, long buildEndUnixSeconds)
        {
            int epoch = this.resortAutoConfirmWorldEpoch;
            while (this.resortAutoConfirmLandEnabled && epoch == AuraMonoWorldEpoch)
            {
                if (this.TryResortAutoConfirmGetUnixTime(out long now) && now >= buildEndUnixSeconds)
                {
                    break;
                }

                yield return ModWait.Realtime(ResortAutoConfirmWaitSliceSeconds);
            }

            if (!this.resortAutoConfirmLandEnabled || epoch != AuraMonoWorldEpoch)
            {
                this.resortAutoConfirmLandInFlight.Remove(recordNetId);
                yield break;
            }

            // Same two-phase wait: unix second first, then remainingSeconds==0 on the
            // unlock record. Land confirm still uses recordNetId, never the land-anchor.
            while (this.resortAutoConfirmLandEnabled
                && epoch == AuraMonoWorldEpoch
                && this.resortAutoConfirmLandInFlight.Contains(recordNetId)
                && this.TryResortAutoConfirmGetNetworkEntity(recordNetId, out _))
            {
                if (this.TryResortAutoConfirmRemainingSecondsZero(recordNetId))
                {
                    this.TryConfirmResortLandNow(recordNetId);
                    yield break;
                }

                yield return ModWait.Realtime(ResortAutoConfirmWaitSliceSeconds);
            }

            this.resortAutoConfirmLandInFlight.Remove(recordNetId);
        }

        private void CatchUpResortAutoConfirmPlaced()
        {
            if (!this.resortAutoConfirmPlacedEnabled)
            {
                return;
            }

            if (!this.EnsureAuraMonoApiReady() || !this.AttachAuraMonoThread()
                || !this.TryResolveResortAutoConfirmApis())
            {
                return;
            }

            this.ResetResortAutoConfirmWorldStateIfNeeded();
            if (!this.TryResortAutoConfirmCanManage())
            {
                return;
            }

            FreeAuraMonoPins(this.resortAutoConfirmFurniturePins);
            try
            {
                if (!this.TryAuraMonoGetComponentObjects(
                        this.resortAutoConfirmFurnitureClass,
                        out List<IntPtr> components,
                        out bool infrastructureOk,
                        this.resortAutoConfirmFurniturePins)
                    || !infrastructureOk
                    || components == null)
                {
                    return;
                }

                for (int i = 0; i < components.Count; i++)
                {
                    IntPtr componentObj = components[i];
                    if (componentObj == IntPtr.Zero)
                    {
                        continue;
                    }

                    if (!this.TryInvokeAuraMonoBoolGetter(
                            componentObj,
                            this.resortAutoConfirmFurnitureClass,
                            out bool isBuilding,
                            "get_IsBuilding")
                        || !isBuilding)
                    {
                        continue;
                    }

                    if (!this.TryHomelandFarmTryReadAuraMonoComponentNetId(componentObj, out uint netId)
                        || netId == 0U)
                    {
                        continue;
                    }

                    if (!this.TryResortAutoConfirmViewEntityAlive(netId))
                    {
                        continue;
                    }

                    if (!this.TryResortAutoConfirmIsPendingConfirmation(netId))
                    {
                        continue;
                    }

                    this.resortAutoConfirmPlacedInFlight.Add(netId);
                    this.TryConfirmResortPlacedNow(netId);
                }
            }
            finally
            {
                FreeAuraMonoPins(this.resortAutoConfirmFurniturePins);
            }
        }

        private void CatchUpResortAutoConfirmLand()
        {
            if (!this.resortAutoConfirmLandEnabled)
            {
                return;
            }

            if (!this.EnsureAuraMonoApiReady() || !this.AttachAuraMonoThread()
                || !this.TryResolveResortAutoConfirmApis())
            {
                return;
            }

            this.ResetResortAutoConfirmWorldStateIfNeeded();
            if (!this.TryResortAutoConfirmCanManage())
            {
                return;
            }

            FreeAuraMonoPins(this.resortAutoConfirmAnchorPins);
            try
            {
                if (!this.TryAuraMonoGetComponentObjects(
                        this.resortAutoConfirmAnchorClass,
                        out List<IntPtr> components,
                        out bool infrastructureOk,
                        this.resortAutoConfirmAnchorPins)
                    || !infrastructureOk
                    || components == null)
                {
                    return;
                }

                for (int i = 0; i < components.Count; i++)
                {
                    IntPtr componentObj = components[i];
                    if (componentObj == IntPtr.Zero)
                    {
                        continue;
                    }

                    if (!this.TryInvokeAuraMonoIntGetter(
                            componentObj, this.resortAutoConfirmAreaIdGetter, out int areaId)
                        || areaId <= 0)
                    {
                        continue;
                    }

                    if (!this.TryHomelandFarmTryReadAuraMonoComponentNetId(componentObj, out uint anchorNetId)
                        || anchorNetId == 0U
                        || !this.TryResortAutoConfirmViewEntityAlive(anchorNetId))
                    {
                        continue;
                    }

                    if (!this.TryResortAutoConfirmUnlockRecordNetId(areaId, out uint recordNetId)
                        || recordNetId == 0U)
                    {
                        continue;
                    }

                    if (!this.TryResortAutoConfirmRemainingSecondsZero(recordNetId))
                    {
                        continue;
                    }

                    this.resortAutoConfirmLandInFlight.Add(recordNetId);
                    this.TryConfirmResortLandNow(recordNetId);
                }
            }
            finally
            {
                FreeAuraMonoPins(this.resortAutoConfirmAnchorPins);
            }
        }

        private void TryConfirmResortPlacedNow(uint netId)
        {
            if (!this.resortAutoConfirmPlacedEnabled
                || !this.TryResortAutoConfirmCanManage()
                || !this.TryResortAutoConfirmIsPendingConfirmation(netId))
            {
                return;
            }

            if (this.TrySendResortConfirmBuildEnd(netId))
            {
                this.resortAutoConfirmPlacedSent++;
                this.resortAutoConfirmStatus = "placed confirmed " + this.resortAutoConfirmPlacedSent;
                FeatureLog.Life(ResortAutoConfirmTag, "placed ConfirmBuildEnd netId=" + netId);
            }
        }

        private void TryConfirmResortLandNow(uint recordNetId)
        {
            if (!this.resortAutoConfirmLandEnabled
                || !this.TryResortAutoConfirmCanManage()
                || !this.TryResortAutoConfirmGetNetworkEntity(recordNetId, out IntPtr entityObj)
                || entityObj == IntPtr.Zero)
            {
                return;
            }

            uint pin = AuraMonoPinNew(entityObj);
            try
            {
                if (pin == 0U || !this.TryResortAutoConfirmTryReadRemainingZero(entityObj))
                {
                    return;
                }
            }
            finally
            {
                AuraMonoPinFree(pin);
            }

            if (this.TrySendResortConfirmBuildEnd(recordNetId))
            {
                this.resortAutoConfirmLandSent++;
                this.resortAutoConfirmStatus = "land confirmed " + this.resortAutoConfirmLandSent;
                FeatureLog.Life(ResortAutoConfirmTag, "land ConfirmBuildEnd recordNetId=" + recordNetId);
            }
        }

        private bool TrySendResortConfirmBuildEnd(uint itemNetId)
        {
            Dictionary<string, object> fields = new Dictionary<string, object>
            {
                { "ItemNetId", itemNetId },
            };
            if (!this.TryAuraSendCommand(
                    ResortConfirmBuildEndCommandName,
                    fields,
                    AuraChannelReliable,
                    true,
                    out string status))
            {
                FeatureLog.Fail(ResortAutoConfirmTag, "ConfirmBuildEnd send failed: " + status);
                this.resortAutoConfirmStatus = "send failed";
                return false;
            }

            return true;
        }

        private bool TryResolveResortAutoConfirmApis()
        {
            if (this.resortAutoConfirmFurnitureClass == IntPtr.Zero)
            {
                this.resortAutoConfirmFurnitureClass = this.FindAuraMonoClassByFullName(
                    "XDTLevelAndEntity.Gameplay.Component.Homeland.FurnitureBaseComponent");
                if (this.resortAutoConfirmFurnitureClass == IntPtr.Zero)
                {
                    this.resortAutoConfirmFurnitureClass = this.FindAuraMonoClassAnySpelling(
                        "XDTLevelAndEntity.Gameplay.Component.Homeland.FurnitureBaseComponent");
                }
            }

            if (this.resortAutoConfirmAnchorClass == IntPtr.Zero)
            {
                this.resortAutoConfirmAnchorClass = this.FindAuraMonoClassByFullName(
                    "XDTLevelAndEntity.Gameplay.Component.Homeland.HomePutAreaAnchorComponent");
                if (this.resortAutoConfirmAnchorClass == IntPtr.Zero)
                {
                    this.resortAutoConfirmAnchorClass = this.FindAuraMonoClassAnySpelling(
                        "XDTLevelAndEntity.Gameplay.Component.Homeland.HomePutAreaAnchorComponent");
                }
            }

            if (this.resortAutoConfirmFurnitureClass != IntPtr.Zero
                && this.resortAutoConfirmIsBuildingGetter == IntPtr.Zero)
            {
                this.resortAutoConfirmIsBuildingGetter = this.FindAuraMonoMethodOnHierarchy(
                    this.resortAutoConfirmFurnitureClass, "get_IsBuilding", 0);
            }

            if (this.resortAutoConfirmAnchorClass != IntPtr.Zero
                && this.resortAutoConfirmAreaIdGetter == IntPtr.Zero)
            {
                this.resortAutoConfirmAreaIdGetter = this.FindAuraMonoMethodOnHierarchy(
                    this.resortAutoConfirmAnchorClass, "get_AreaId", 0);
            }

            if (this.resortAutoConfirmGetNetworkEntity == IntPtr.Zero)
            {
                IntPtr animalProtocol = this.FindAuraMonoClassByFullName(
                    "XDTDataAndProtocol.ProtocolService.Animal.AnimalProtocolManager");
                if (animalProtocol == IntPtr.Zero)
                {
                    animalProtocol = this.FindAuraMonoClassAnySpelling(
                        "XDTDataAndProtocol.ProtocolService.Animal.AnimalProtocolManager");
                }

                if (animalProtocol != IntPtr.Zero)
                {
                    this.resortAutoConfirmGetNetworkEntity = this.FindAuraMonoMethodOnHierarchy(
                        animalProtocol, "GetNetworkEntity", 1);
                }
            }

            if (this.resortAutoConfirmIsSimulationPlacedItem == IntPtr.Zero)
            {
                IntPtr buildEndClass = this.FindAuraMonoClassInImages(
                    "XDT.Scene.Shared.Modules.Build",
                    "SimulationBuildEnd",
                    AuraMonoAllGameImageNames);
                if (buildEndClass != IntPtr.Zero)
                {
                    this.resortAutoConfirmIsSimulationPlacedItem = this.FindAuraMonoMethodOnHierarchy(
                        buildEndClass, "IsSimulationPlacedItem", 1);
                }
            }

            if (this.resortAutoConfirmIsPendingConfirmation == IntPtr.Zero)
            {
                IntPtr confirmClass = this.FindAuraMonoClassByFullName(
                    "XDTLevelAndEntity.Gameplay.Interaction.Command.SimulationConfirmBuildCommand");
                if (confirmClass == IntPtr.Zero)
                {
                    confirmClass = this.FindAuraMonoClassAnySpelling(
                        "XDTLevelAndEntity.Gameplay.Interaction.Command.SimulationConfirmBuildCommand");
                }

                if (confirmClass != IntPtr.Zero)
                {
                    this.resortAutoConfirmIsPendingConfirmation = this.FindAuraMonoMethodOnHierarchy(
                        confirmClass, "IsPendingConfirmation", 2);
                }
            }

            if (this.resortAutoConfirmTryRead == IntPtr.Zero)
            {
                IntPtr progressClass = this.FindAuraMonoClassInImages(
                    "XDT.Scene.Shared.Modules.Build",
                    "SimulationBuildProgressView",
                    AuraMonoAllGameImageNames);
                if (progressClass != IntPtr.Zero)
                {
                    this.resortAutoConfirmTryRead = this.FindAuraMonoMethodOnHierarchy(
                        progressClass, "TryRead", 4);
                }
            }

            if (this.resortAutoConfirmGetUnixTime == IntPtr.Zero
                || this.resortAutoConfirmGetUnixTimeMs == IntPtr.Zero)
            {
                IntPtr timeClass = this.FindAuraMonoClassByFullName(
                    "XDTDataAndProtocol.ProtocolService.GameTimeUtility");
                if (timeClass == IntPtr.Zero)
                {
                    timeClass = this.FindAuraMonoClassAnySpelling(
                        "XDTDataAndProtocol.ProtocolService.GameTimeUtility");
                }

                if (timeClass != IntPtr.Zero)
                {
                    if (this.resortAutoConfirmGetUnixTime == IntPtr.Zero)
                    {
                        this.resortAutoConfirmGetUnixTime = this.FindAuraMonoMethodOnHierarchy(
                            timeClass, "GetUnixTime", 0);
                    }

                    if (this.resortAutoConfirmGetUnixTimeMs == IntPtr.Zero)
                    {
                        this.resortAutoConfirmGetUnixTimeMs = this.FindAuraMonoMethodOnHierarchy(
                            timeClass, "GetUnixTimeMs", 0);
                    }
                }
            }

            if (this.resortAutoConfirmSimulationSystemClass == IntPtr.Zero)
            {
                this.resortAutoConfirmSimulationSystemClass = this.FindAuraMonoClassByFullName(
                    "XDTGameSystem.GameplaySystem.Simulation.SimulationSystem");
                if (this.resortAutoConfirmSimulationSystemClass == IntPtr.Zero)
                {
                    this.resortAutoConfirmSimulationSystemClass = this.FindAuraMonoClassAnySpelling(
                        "XDTGameSystem.GameplaySystem.Simulation.SimulationSystem");
                }
            }

            if (this.resortAutoConfirmSimulationSystemClass != IntPtr.Zero
                && this.resortAutoConfirmCanManage == IntPtr.Zero)
            {
                this.resortAutoConfirmCanManage = this.FindAuraMonoMethodOnHierarchy(
                    this.resortAutoConfirmSimulationSystemClass, "CanManageCurrentHotel", 0);
            }

            if (this.resortAutoConfirmGetAnyEntity == IntPtr.Zero)
            {
                IntPtr entitiesClass = this.FindAuraMonoClassByFullName(
                    "XDTLevelAndEntity.BaseSystem.EntitiesManager.Entities");
                if (entitiesClass == IntPtr.Zero)
                {
                    entitiesClass = this.FindAuraMonoClassAnySpelling(
                        "XDTLevelAndEntity.BaseSystem.EntitiesManager.Entities");
                }

                if (entitiesClass != IntPtr.Zero)
                {
                    this.resortAutoConfirmGetAnyEntity = this.FindAuraMonoMethodOnHierarchy(
                        entitiesClass, "GetAnyEntity", 1);
                }
            }

            if (this.resortAutoConfirmEntityGetNetId == IntPtr.Zero)
            {
                IntPtr boostExtensions = this.FindAuraMonoClassInImages(
                    "XD.GameGerm.Ecs.Boost.Extensions",
                    "EcsEntityExtensions",
                    AuraMonoAllGameImageNames);
                if (boostExtensions != IntPtr.Zero)
                {
                    this.resortAutoConfirmEntityGetNetId = this.FindAuraMonoMethodOnHierarchy(
                        boostExtensions, "GetNetId", 1);
                }
            }

            if (this.resortAutoConfirmEcsServiceClass == IntPtr.Zero)
            {
                this.resortAutoConfirmEcsServiceClass = this.FindAuraMonoClassByFullName(
                    "XDTDataAndProtocol.ProtocolService.EcsService");
            }

            if (this.resortAutoConfirmEcsServiceClass != IntPtr.Zero
                && this.resortAutoConfirmEcsTryGetOpen == IntPtr.Zero)
            {
                this.resortAutoConfirmEcsTryGetOpen = this.FindAuraMonoMethodOnHierarchy(
                    this.resortAutoConfirmEcsServiceClass, "TryGet", 2);
            }

            if (this.resortAutoConfirmIntKeyClass == IntPtr.Zero)
            {
                this.resortAutoConfirmIntKeyClass = this.FindAuraMonoClassInImages(
                    "XD.GameGerm.Ecs", "IntKey", AuraMonoAllGameImageNames);
            }

            if (this.resortAutoConfirmUnlockFilterClass == IntPtr.Zero)
            {
                IntPtr unlockingClass = this.FindAuraMonoClassInImages(
                    "XDT.Scene.Shared.Modules.Build",
                    "ResortSimulationUnlockingAreaComponent",
                    AuraMonoAllGameImageNames);
                IntPtr openFilter = this.FindAuraMonoClassInImages(
                    "XD.GameGerm.Ecs", "EcsGroupedFilter`2", AuraMonoAllGameImageNames);
                if (unlockingClass != IntPtr.Zero
                    && this.resortAutoConfirmIntKeyClass != IntPtr.Zero
                    && openFilter != IntPtr.Zero
                    && this.TryBindAuraMonoGenericClass(
                        openFilter,
                        new[] { unlockingClass, this.resortAutoConfirmIntKeyClass },
                        out IntPtr closedFilter))
                {
                    this.resortAutoConfirmUnlockFilterClass = closedFilter;
                }
            }

            if (this.resortAutoConfirmUnlockFilterClass != IntPtr.Zero
                && this.resortAutoConfirmTryGetFirst == IntPtr.Zero)
            {
                // Dump signature is TryGetFirst(in TKey, out EcsEntity, bool needCheckOnlyOne = true).
                this.resortAutoConfirmTryGetFirst = this.FindAuraMonoMethodOnHierarchy(
                    this.resortAutoConfirmUnlockFilterClass, "TryGetFirst", 3);
                if (this.resortAutoConfirmTryGetFirst == IntPtr.Zero)
                {
                    this.resortAutoConfirmTryGetFirst = this.FindAuraMonoMethodOnHierarchy(
                        this.resortAutoConfirmUnlockFilterClass, "TryGetFirst", 2);
                }
            }

            bool placedReady = this.resortAutoConfirmFurnitureClass != IntPtr.Zero
                && this.resortAutoConfirmIsBuildingGetter != IntPtr.Zero
                && this.resortAutoConfirmGetNetworkEntity != IntPtr.Zero
                && this.resortAutoConfirmIsSimulationPlacedItem != IntPtr.Zero
                && this.resortAutoConfirmIsPendingConfirmation != IntPtr.Zero
                && this.resortAutoConfirmGetUnixTime != IntPtr.Zero
                && this.resortAutoConfirmCanManage != IntPtr.Zero
                && this.resortAutoConfirmGetAnyEntity != IntPtr.Zero;
            bool landReady = this.resortAutoConfirmAnchorClass != IntPtr.Zero
                && this.resortAutoConfirmAreaIdGetter != IntPtr.Zero
                && this.resortAutoConfirmTryRead != IntPtr.Zero
                && this.resortAutoConfirmGetUnixTimeMs != IntPtr.Zero
                && this.resortAutoConfirmUnlockFilterClass != IntPtr.Zero
                && this.resortAutoConfirmTryGetFirst != IntPtr.Zero
                && this.resortAutoConfirmIntKeyClass != IntPtr.Zero
                && this.resortAutoConfirmEntityGetNetId != IntPtr.Zero
                && this.resortAutoConfirmEcsTryGetOpen != IntPtr.Zero;
            return placedReady && landReady
                && AuraMonoMethodParamCountIs(this.resortAutoConfirmIsPendingConfirmation, 2U)
                && AuraMonoMethodParamCountIs(this.resortAutoConfirmTryRead, 4U)
                && AuraMonoMethodParamCountIs(this.resortAutoConfirmGetNetworkEntity, 1U)
                && AuraMonoMethodParamCountIs(this.resortAutoConfirmIsSimulationPlacedItem, 1U)
                && AuraMonoMethodParamCountIs(this.resortAutoConfirmCanManage, 0U)
                && AuraMonoMethodParamCountIs(this.resortAutoConfirmGetAnyEntity, 1U);
        }

        private unsafe bool TryResortAutoConfirmCanManage()
        {
            if (this.resortAutoConfirmCanManage == IntPtr.Zero
                || this.resortAutoConfirmSimulationSystemClass == IntPtr.Zero)
            {
                return false;
            }

            IntPtr instance = this.TryGetAuraMonoDataModuleInstance(this.resortAutoConfirmSimulationSystemClass);
            if (instance == IntPtr.Zero)
            {
                return false;
            }

            uint pin = AuraMonoPinNew(instance);
            try
            {
                if (pin == 0U)
                {
                    return false;
                }

                if (!TryAuraInvoke(this.resortAutoConfirmCanManage, instance, IntPtr.Zero, out IntPtr boxed, out _)
                    || boxed == IntPtr.Zero
                    || !this.TryUnboxMonoBoolean(boxed, out bool canManage))
                {
                    return false;
                }

                return canManage;
            }
            finally
            {
                AuraMonoPinFree(pin);
            }
        }

        private unsafe bool TryResortAutoConfirmGetUnixTime(out long unixSeconds)
        {
            unixSeconds = 0L;
            if (this.resortAutoConfirmGetUnixTime == IntPtr.Zero)
            {
                return false;
            }

            if (!TryAuraInvoke(this.resortAutoConfirmGetUnixTime, IntPtr.Zero, IntPtr.Zero, out IntPtr boxed, out _)
                || boxed == IntPtr.Zero
                || !this.TryUnboxMonoInt64(boxed, out unixSeconds))
            {
                return false;
            }

            return unixSeconds > 0L;
        }

        private unsafe bool TryResortAutoConfirmGetUnixTimeMs(out long unixMs)
        {
            unixMs = 0L;
            if (this.resortAutoConfirmGetUnixTimeMs == IntPtr.Zero)
            {
                return false;
            }

            if (!TryAuraInvoke(this.resortAutoConfirmGetUnixTimeMs, IntPtr.Zero, IntPtr.Zero, out IntPtr boxed, out _)
                || boxed == IntPtr.Zero
                || !this.TryUnboxMonoInt64(boxed, out unixMs))
            {
                return false;
            }

            return unixMs > 0L;
        }

        private unsafe bool TryResortAutoConfirmGetNetworkEntity(uint netId, out IntPtr entityObj)
        {
            entityObj = IntPtr.Zero;
            if (netId == 0U || this.resortAutoConfirmGetNetworkEntity == IntPtr.Zero)
            {
                return false;
            }

            uint localNetId = netId;
            IntPtr* args = stackalloc IntPtr[1];
            args[0] = (IntPtr)(&localNetId);
            if (!TryAuraInvoke(
                    this.resortAutoConfirmGetNetworkEntity,
                    IntPtr.Zero,
                    (IntPtr)args,
                    out entityObj,
                    out _)
                || entityObj == IntPtr.Zero)
            {
                return false;
            }

            return true;
        }

        private unsafe bool TryResortAutoConfirmIsSimulationPlacedItem(uint netId)
        {
            if (!this.TryResortAutoConfirmGetNetworkEntity(netId, out IntPtr entityObj) || entityObj == IntPtr.Zero)
            {
                return false;
            }

            uint pin = AuraMonoPinNew(entityObj);
            try
            {
                if (pin == 0U)
                {
                    return false;
                }

                IntPtr unboxedEntity = this.TryUnboxResortAutoConfirmValueArg(entityObj);
                if (unboxedEntity == IntPtr.Zero)
                {
                    return false;
                }

                IntPtr* args = stackalloc IntPtr[1];
                args[0] = unboxedEntity;
                if (!TryAuraInvoke(
                        this.resortAutoConfirmIsSimulationPlacedItem,
                        IntPtr.Zero,
                        (IntPtr)args,
                        out IntPtr boxed,
                        out _)
                    || boxed == IntPtr.Zero
                    || !this.TryUnboxMonoBoolean(boxed, out bool placed))
                {
                    return false;
                }

                return placed;
            }
            finally
            {
                AuraMonoPinFree(pin);
            }
        }

        private unsafe bool TryResortAutoConfirmIsPendingConfirmation(uint netId)
        {
            if (netId == 0U || this.resortAutoConfirmIsPendingConfirmation == IntPtr.Zero)
            {
                return false;
            }

            uint localNetId = netId;
            int requireOwner = 1;
            IntPtr* args = stackalloc IntPtr[2];
            args[0] = (IntPtr)(&localNetId);
            args[1] = (IntPtr)(&requireOwner);
            if (!TryAuraInvoke(
                    this.resortAutoConfirmIsPendingConfirmation,
                    IntPtr.Zero,
                    (IntPtr)args,
                    out IntPtr boxed,
                    out _)
                || boxed == IntPtr.Zero
                || !this.TryUnboxMonoBoolean(boxed, out bool pending))
            {
                return false;
            }

            return pending;
        }

        private unsafe bool TryResortAutoConfirmViewEntityAlive(uint netId)
        {
            if (netId == 0U || this.resortAutoConfirmGetAnyEntity == IntPtr.Zero)
            {
                return false;
            }

            uint localNetId = netId;
            IntPtr* args = stackalloc IntPtr[1];
            args[0] = (IntPtr)(&localNetId);
            if (!TryAuraInvoke(
                    this.resortAutoConfirmGetAnyEntity,
                    IntPtr.Zero,
                    (IntPtr)args,
                    out IntPtr entityObj,
                    out _)
                || entityObj == IntPtr.Zero)
            {
                return false;
            }

            return true;
        }

        private unsafe bool TryResortAutoConfirmTryReadRemainingZero(IntPtr entityObj)
        {
            if (entityObj == IntPtr.Zero
                || this.resortAutoConfirmTryRead == IntPtr.Zero
                || !this.TryResortAutoConfirmGetUnixTimeMs(out long nowMs))
            {
                return false;
            }

            float normalized = 0f;
            long remainingSeconds = 0L;
            long localNowMs = nowMs;
            IntPtr unboxedEntity = this.TryUnboxResortAutoConfirmValueArg(entityObj);
            if (unboxedEntity == IntPtr.Zero)
            {
                return false;
            }

            IntPtr* args = stackalloc IntPtr[4];
            args[0] = unboxedEntity;
            args[1] = (IntPtr)(&localNowMs);
            args[2] = (IntPtr)(&normalized);
            args[3] = (IntPtr)(&remainingSeconds);
            if (!TryAuraInvoke(
                    this.resortAutoConfirmTryRead,
                    IntPtr.Zero,
                    (IntPtr)args,
                    out IntPtr boxed,
                    out _)
                || boxed == IntPtr.Zero
                || !this.TryUnboxMonoBoolean(boxed, out bool readOk)
                || !readOk)
            {
                return false;
            }

            return remainingSeconds == 0L;
        }

        private bool TryResortAutoConfirmRemainingSecondsZero(uint recordNetId)
        {
            if (!this.TryResortAutoConfirmGetNetworkEntity(recordNetId, out IntPtr entityObj)
                || entityObj == IntPtr.Zero)
            {
                return false;
            }

            uint pin = AuraMonoPinNew(entityObj);
            try
            {
                return pin != 0U && this.TryResortAutoConfirmTryReadRemainingZero(entityObj);
            }
            finally
            {
                AuraMonoPinFree(pin);
            }
        }

        private unsafe bool TryResortAutoConfirmUnlockRecordNetId(int areaId, out uint recordNetId)
        {
            recordNetId = 0U;
            if (areaId <= 0
                || this.resortAutoConfirmUnlockFilterClass == IntPtr.Zero
                || this.resortAutoConfirmTryGetFirst == IntPtr.Zero
                || !this.TryResortAutoConfirmEcsTryGetFilter(out IntPtr filterObj)
                || filterObj == IntPtr.Zero)
            {
                return false;
            }

            uint filterPin = AuraMonoPinNew(filterObj);
            try
            {
                if (filterPin == 0U)
                {
                    return false;
                }

                // IntKey is a readonly struct with one int. TryGetFirst takes in TKey, so pass
                // a stack pointer. Boxing through object_new then unbox crashed on a moved pointer.
                int localKey = areaId;
                byte* entityBuffer = stackalloc byte[ResortAutoConfirmEcsEntityBytes];
                for (int i = 0; i < ResortAutoConfirmEcsEntityBytes; i++)
                {
                    entityBuffer[i] = 0;
                }

                int needCheckOnlyOne = 1;
                IntPtr* args = stackalloc IntPtr[3];
                args[0] = (IntPtr)(&localKey);
                args[1] = (IntPtr)entityBuffer;
                args[2] = (IntPtr)(&needCheckOnlyOne);
                int arity = AuraMonoMethodParamCountIs(this.resortAutoConfirmTryGetFirst, 3U) ? 3 : 2;
                if (arity == 2)
                {
                    args[2] = IntPtr.Zero;
                }

                if (!TryAuraInvoke(
                        this.resortAutoConfirmTryGetFirst,
                        filterObj,
                        (IntPtr)args,
                        out IntPtr boxedOk,
                        out _)
                    || boxedOk == IntPtr.Zero
                    || !this.TryUnboxMonoBoolean(boxedOk, out bool found)
                    || !found)
                {
                    return false;
                }

                return this.TryResortAutoConfirmReadEcsEntityNetId((IntPtr)entityBuffer, out recordNetId)
                    && recordNetId != 0U;
            }
            finally
            {
                AuraMonoPinFree(filterPin);
            }
        }

        private IntPtr TryUnboxResortAutoConfirmValueArg(IntPtr boxed)
        {
            if (boxed == IntPtr.Zero
                || auraMonoObjectUnbox == null
                || !this.TryAuraMonoBoxedIsValueType(boxed))
            {
                return IntPtr.Zero;
            }

            return auraMonoObjectUnbox(boxed);
        }

        private unsafe bool TryResortAutoConfirmEcsTryGetFilter(out IntPtr filterObj)
        {
            filterObj = IntPtr.Zero;
            if (this.resortAutoConfirmUnlockFilterClass == IntPtr.Zero
                || !this.TryResortAutoConfirmInflateFilterTryGet(out IntPtr inflated)
                || inflated == IntPtr.Zero)
            {
                return false;
            }

            IntPtr* serviceSlot = stackalloc IntPtr[1];
            serviceSlot[0] = IntPtr.Zero;
            int logErrorValue = 0;
            IntPtr* invokeArgs = stackalloc IntPtr[2];
            invokeArgs[0] = (IntPtr)serviceSlot;
            invokeArgs[1] = (IntPtr)(&logErrorValue);
            if (!TryAuraInvoke(inflated, IntPtr.Zero, (IntPtr)invokeArgs, out IntPtr boxed, out _)
                || boxed == IntPtr.Zero
                || !this.TryUnboxMonoBoolean(boxed, out bool ok)
                || !ok
                || serviceSlot[0] == IntPtr.Zero)
            {
                return false;
            }

            filterObj = serviceSlot[0];
            return true;
        }

        private unsafe bool TryResortAutoConfirmInflateFilterTryGet(out IntPtr inflatedMethod)
        {
            inflatedMethod = this.resortAutoConfirmInflatedFilterTryGet;
            if (inflatedMethod != IntPtr.Zero)
            {
                return true;
            }

            if (this.resortAutoConfirmEcsTryGetOpen == IntPtr.Zero
                || this.resortAutoConfirmUnlockFilterClass == IntPtr.Zero
                || auraMonoClassInflateGenericMethod == null
                || auraMonoClassGetType == null
                || auraMonoMetadataGetGenericInst == null)
            {
                return false;
            }

            IntPtr serviceType = auraMonoClassGetType(this.resortAutoConfirmUnlockFilterClass);
            if (serviceType == IntPtr.Zero)
            {
                return false;
            }

            IntPtr* typeArgs = stackalloc IntPtr[1];
            typeArgs[0] = serviceType;
            IntPtr genericInst = auraMonoMetadataGetGenericInst(1, (IntPtr)typeArgs);
            if (genericInst == IntPtr.Zero)
            {
                return false;
            }

            MonoGenericContext context = new MonoGenericContext
            {
                class_inst = IntPtr.Zero,
                method_inst = genericInst
            };
            inflatedMethod = auraMonoClassInflateGenericMethod(this.resortAutoConfirmEcsTryGetOpen, ref context);
            if (inflatedMethod == IntPtr.Zero || !AuraMonoMethodParamCountIs(inflatedMethod, 2U))
            {
                inflatedMethod = IntPtr.Zero;
                return false;
            }

            if (auraMonoCompileMethod != null)
            {
                try { auraMonoCompileMethod(inflatedMethod); } catch { }
            }

            this.resortAutoConfirmInflatedFilterTryGet = inflatedMethod;
            return true;
        }

        private unsafe bool TryResortAutoConfirmReadEcsEntityNetId(IntPtr unboxedEntity, out uint netId)
        {
            netId = 0U;
            if (unboxedEntity == IntPtr.Zero || this.resortAutoConfirmEntityGetNetId == IntPtr.Zero)
            {
                return false;
            }

            IntPtr* args = stackalloc IntPtr[1];
            args[0] = unboxedEntity;
            if (!TryAuraInvoke(
                    this.resortAutoConfirmEntityGetNetId,
                    IntPtr.Zero,
                    (IntPtr)args,
                    out IntPtr boxed,
                    out _)
                || boxed == IntPtr.Zero
                || !this.TryUnboxMonoUInt32(boxed, out netId))
            {
                return false;
            }

            return netId != 0U;
        }
    }
}
