using System;
using System.Collections.Generic;
using UnityEngine;

namespace HeartopiaMod
{
    // Radar → Events → Santa's Trail. Marks the current unphotographed Wall-Climbing Santa:
    // Date 50284 live, activity 1160 alive, TryGetPhotoCheckinTarget succeeds, and
    // CompletedCount <= CurrentTargetIndex. Positions come from ClientLocalEntityManager
    // _entityNetIdDic[mapResourceId], then the session cache, then MapEntityPointsAsset.
    public partial class HeartopiaComplete
    {
        private const string SantaPhotoMarkerTag = "SantaPhotoMarker";
        internal const string SantaTrailCanonicalLabel = "Santa's Trail";
        private const string SantaTrailTrackedMarkerPrefix = "SantaTrailMarker_";
        private const string SantaTrailTakingPictureResultEventName = "XDTDataAndProtocol.Events.TakingPictureResult";
        private const string SantaTrailDataUpdatedHookName = "DataUpdated<PhotoCheckinActivityComponent>";
        private const string SantaTrailDataCreatedHookName = "DataCreated<PhotoCheckinActivityComponent>";
        private const string SantaTrailActivityComponentName =
            "XDT.Scene.Shared.Modules.OperationActivityCenter.PhotoCheckinActivityComponent";
        private const string SantaTrailClientLocalEntityManagerName =
            "XDTLevelAndEntity.GameplaySystem.ClientLocalEntity.ClientLocalEntityManager";
        private const int SantaTrailActivityId = 1160;
        private const int SantaTrailEventDateId = 50284;
        private const int SantaTrailTargetCount = 8;
        private const int SantaTrailFirstTargetId = 116001;
        private const int SantaTrailFirstMapResourceId = 11446;
        private const int SantaTrailFirstMapPosId = 10604;
        private const int SantaTrailFirstStaticId = 520830;
        private const int SantaTrailLastStaticId = 520832;
        // PhotoCheckinActivityComponent is four ints. The out slot is oversized so a later
        // field addition cannot write past the buffer (mono writes the whole value type).
        private const int SantaTrailPhotoCheckinStateStageSize = 64;

        private static readonly int[] SantaTrailStaticIdByIndex =
        {
            520830, 520831, 520832, 520830, 520832, 520830, 520830, 520831
        };

        private bool showSantaTrailRadar;
        private bool santaPhotoMarkerRegistered;
        private bool santaPhotoMarkerDirty = true;
        private bool santaTrailEventPeriodLive;
        private bool santaTrailEventPeriodKnown;
        private int santaTrailUiStamp;
        private int santaTrailUiAppliedStamp = -1;
        private int santaTrailTakingPicturePayloadBytes;
        private int santaTrailCurrentTargetIndexRaw = -1;
        private int santaTrailCompletedCountRaw = -1;
        private int santaTrailPhotoCheckinStateBytes;

        private IntPtr santaTrailCheckPeriod;
        private IntPtr santaTrailTakingPictureClass;
        private IntPtr santaTrailActivityComponentClass;
        private IntPtr santaTrailTryGetPhotoCheckinTarget;
        private IntPtr santaTrailIsActivityAlive;
        private IntPtr santaTrailManagersClass;

        private readonly Dictionary<int, Vector3> santaTrailLivePositions = new Dictionary<int, Vector3>();
        private readonly Dictionary<int, Vector3> santaTrailMapPositions = new Dictionary<int, Vector3>();
        private readonly Dictionary<int, GameObject> trackedSantaTrailMarkers = new Dictionary<int, GameObject>();
        private readonly HashSet<int> santaTrailWantedScratch = new HashSet<int>();
        private readonly List<int> santaTrailScratchIds = new List<int>();
        private bool santaTrailMapPositionsLoaded;

        private void EnsureSantaPhotoMarkerRegistered()
        {
            if (this.santaPhotoMarkerRegistered)
            {
                return;
            }

            this.santaPhotoMarkerRegistered = true;
            this.RegisterWorldReadyCallback(SantaPhotoMarkerTag, this.TryResolveSantaPhotoMarkerOnWorldReady);
        }

        private bool TryResolveSantaPhotoMarkerOnWorldReady()
        {
            if (!this.EnsureAuraMonoApiReady() || !this.AttachAuraMonoThread())
            {
                return false;
            }

            if (!this.TryResolveSantaPhotoMarkerApis())
            {
                return false;
            }

            if (!this.TryMeasureSantaTrailTakingPicturePayload(out this.santaTrailTakingPicturePayloadBytes)
                || this.santaTrailTakingPicturePayloadBytes <= 0)
            {
                return false;
            }

            if (!this.RegisterGameEventHook(
                    SantaTrailTakingPictureResultEventName,
                    this.santaTrailTakingPicturePayloadBytes,
                    this.OnSantaPhotoMarkerDirty))
            {
                FeatureLog.Fail(SantaPhotoMarkerTag, "TakingPictureResult hook registration refused — RunRadar remains the fallback");
            }

            if (!this.TryRegisterSantaTrailPhotoCheckinDataHooks())
            {
                FeatureLog.Fail(SantaPhotoMarkerTag, "PhotoCheckinActivityComponent DataUpdated/DataCreated hook registration refused — RunRadar remains the fallback");
            }

            this.RefreshSantaTrailEventPeriod();
            this.santaPhotoMarkerDirty = true;
            FeatureLog.Life(SantaPhotoMarkerTag, "world-ready resolve complete payload="
                + this.santaTrailTakingPicturePayloadBytes);
            return true;
        }

        private bool TryResolveSantaPhotoMarkerApis()
        {
            IntPtr timeClass = this.FindAuraMonoClassAnySpelling(
                "XDTDataAndProtocol.ProtocolService.GameTimeUtility");
            if (timeClass != IntPtr.Zero
                && (this.santaTrailCheckPeriod == IntPtr.Zero
                    || !AuraMonoMethodParamCountIs(this.santaTrailCheckPeriod, 1U)))
            {
                this.santaTrailCheckPeriod = this.FindAuraMonoMethodOnHierarchy(
                    timeClass, "CheckInSpecifiedTimePeriod", 1);
            }

            if (this.santaTrailTakingPictureClass == IntPtr.Zero)
            {
                this.santaTrailTakingPictureClass = this.FindAuraMonoClassByFullName(
                    SantaTrailTakingPictureResultEventName);
                if (this.santaTrailTakingPictureClass == IntPtr.Zero)
                {
                    this.santaTrailTakingPictureClass = this.FindAuraMonoClassAnySpelling(
                        SantaTrailTakingPictureResultEventName);
                }
            }

            if (this.santaTrailActivityComponentClass == IntPtr.Zero)
            {
                this.santaTrailActivityComponentClass = this.FindAuraMonoClassByFullName(
                    SantaTrailActivityComponentName);
                if (this.santaTrailActivityComponentClass == IntPtr.Zero)
                {
                    this.santaTrailActivityComponentClass = this.FindAuraMonoClassAnySpelling(
                        SantaTrailActivityComponentName);
                }
            }

            if (this.santaTrailActivityComponentClass != IntPtr.Zero)
            {
                if (!this.TryGetAuraMonoFieldRawOffset(
                        this.santaTrailActivityComponentClass, "CurrentTargetIndex", out this.santaTrailCurrentTargetIndexRaw))
                {
                    this.santaTrailCurrentTargetIndexRaw = -1;
                }

                if (!this.TryGetAuraMonoFieldRawOffset(
                        this.santaTrailActivityComponentClass, "CompletedCount", out this.santaTrailCompletedCountRaw))
                {
                    this.santaTrailCompletedCountRaw = -1;
                }

                if (!this.TryMeasureAuraMonoBlittableSize(
                        this.santaTrailActivityComponentClass, true, out this.santaTrailPhotoCheckinStateBytes))
                {
                    this.santaTrailPhotoCheckinStateBytes = 0;
                }
            }

            if (this.santaTrailManagersClass == IntPtr.Zero)
            {
                this.santaTrailManagersClass = this.FindSantaTrailManagersClass();
            }

            if (!this.TryEnsureDailyClaimsActivityService(out DailyClaimsServiceBinding binding, out _)
                || binding.AuraMono == IntPtr.Zero
                || auraMonoObjectGetClass == null)
            {
                return false;
            }

            IntPtr serviceClass = auraMonoObjectGetClass(binding.AuraMono);
            if (serviceClass == IntPtr.Zero)
            {
                return false;
            }

            if (this.santaTrailTryGetPhotoCheckinTarget == IntPtr.Zero
                || !AuraMonoMethodParamCountIs(this.santaTrailTryGetPhotoCheckinTarget, 3U))
            {
                this.santaTrailTryGetPhotoCheckinTarget = this.FindAuraMonoMethodOnHierarchy(
                    serviceClass, "TryGetPhotoCheckinTarget", 3);
            }

            if (this.santaTrailIsActivityAlive == IntPtr.Zero
                || !AuraMonoMethodParamCountIs(this.santaTrailIsActivityAlive, 1U))
            {
                this.santaTrailIsActivityAlive = this.FindAuraMonoMethodOnHierarchy(
                    serviceClass, "IsActivityAlive", 1);
            }

            IntPtr moduleObj = IntPtr.Zero;
            bool moduleOk = this.santaTrailManagersClass != IntPtr.Zero
                && this.TryResolveAuraMonoModuleViaManagersGetModule(
                    this.santaTrailManagersClass,
                    SantaTrailClientLocalEntityManagerName,
                    out moduleObj)
                && moduleObj != IntPtr.Zero;

            return this.santaTrailCheckPeriod != IntPtr.Zero
                && AuraMonoMethodParamCountIs(this.santaTrailCheckPeriod, 1U)
                && this.santaTrailTakingPictureClass != IntPtr.Zero
                && this.santaTrailActivityComponentClass != IntPtr.Zero
                && this.santaTrailCurrentTargetIndexRaw >= 0
                && this.santaTrailCompletedCountRaw >= 0
                && this.santaTrailPhotoCheckinStateBytes > 0
                && this.santaTrailPhotoCheckinStateBytes <= SantaTrailPhotoCheckinStateStageSize
                && this.santaTrailTryGetPhotoCheckinTarget != IntPtr.Zero
                && AuraMonoMethodParamCountIs(this.santaTrailTryGetPhotoCheckinTarget, 3U)
                && this.santaTrailIsActivityAlive != IntPtr.Zero
                && AuraMonoMethodParamCountIs(this.santaTrailIsActivityAlive, 1U)
                && moduleOk;
        }

        private IntPtr FindSantaTrailManagersClass()
        {
            foreach (string managerTypeName in new[]
            {
                "Managers",
                "XDTGame.Framework.Managers",
                "XDTGame.Core.Managers",
                "XDFramework.Core.Managers",
                "XDTLevelAndEntity.Managers",
                "XDTLevelAndEntity.Core.Managers"
            })
            {
                IntPtr managersClass = this.FindAuraMonoClassByFullName(managerTypeName);
                if (managersClass != IntPtr.Zero)
                {
                    return managersClass;
                }
            }

            return this.FindAuraMonoClassAcrossLoadedAssemblies(string.Empty, "Managers");
        }

        // TakingPictureResult carries a Texture2D, so the blittable-size helper cannot
        // measure the event. Size is the last live field offset plus that field's width.
        private bool TryMeasureSantaTrailTakingPicturePayload(out int payloadBytes)
        {
            payloadBytes = 0;
            if (this.santaTrailTakingPictureClass == IntPtr.Zero)
            {
                return false;
            }

            if (this.TryGetAuraMonoFieldRawOffset(
                    this.santaTrailTakingPictureClass, "capturedCameraRoll", out int rollRaw)
                && rollRaw >= 0
                && this.TryMeasureRolyPolyNullableSingleWidth(out int rollWidth)
                && rollWidth > 0)
            {
                payloadBytes = rollRaw + rollWidth;
                return payloadBytes > 0;
            }

            if (this.TryGetAuraMonoFieldRawOffset(
                    this.santaTrailTakingPictureClass, "photoCheckinTargetId", out int targetRaw)
                && targetRaw >= 0)
            {
                payloadBytes = targetRaw + 4;
                return payloadBytes > 0;
            }

            if (!this.TryGetAuraMonoFieldRawOffset(
                    this.santaTrailTakingPictureClass, "capturedAtGameUnixMs", out int lastRaw)
                || lastRaw < 0)
            {
                return false;
            }

            payloadBytes = lastRaw + 8;
            return payloadBytes > 0;
        }

        private bool TryRegisterSantaTrailPhotoCheckinDataHooks()
        {
            if (this.santaTrailActivityComponentClass == IntPtr.Zero
                || this.santaTrailPhotoCheckinStateBytes <= 0
                || this.santaTrailPhotoCheckinStateBytes > EventPayloadCap)
            {
                return false;
            }

            bool updated = this.TryRegisterDailyClaimsClosedDataHook(
                "ScriptsRefactory.DataAndProtocol.Events.DataUpdated`1",
                this.santaTrailActivityComponentClass,
                this.santaTrailPhotoCheckinStateBytes,
                SantaTrailDataUpdatedHookName,
                this.OnSantaPhotoMarkerDirty);
            bool created = this.TryRegisterDailyClaimsClosedDataHook(
                "ScriptsRefactory.DataAndProtocol.Events.DataCreated`1",
                this.santaTrailActivityComponentClass,
                this.santaTrailPhotoCheckinStateBytes,
                SantaTrailDataCreatedHookName,
                this.OnSantaPhotoMarkerDirty);
            return updated || created;
        }

        private void OnSantaPhotoMarkerDirty(GameEventSnapshot e)
        {
            this.santaPhotoMarkerDirty = true;
        }

        internal bool IsSantaTrailEventPeriodLive()
        {
            this.EnsureSantaPhotoMarkerRegistered();
            this.RefreshSantaTrailEventPeriod();
            return this.santaTrailEventPeriodLive;
        }

        private void RefreshSantaTrailEventPeriod()
        {
            bool live = false;
            if (this.santaTrailCheckPeriod != IntPtr.Zero
                && this.TrySantaTrailCheckPeriod(SantaTrailEventDateId, out bool inPeriod)
                && inPeriod
                && this.TrySantaTrailIsActivityAlive(out bool alive)
                && alive)
            {
                live = true;
            }

            if (!this.santaTrailEventPeriodKnown || this.santaTrailEventPeriodLive != live)
            {
                this.santaTrailEventPeriodKnown = true;
                this.santaTrailEventPeriodLive = live;
                this.santaTrailUiStamp++;
            }
        }

        private void TouchSantaTrailPhotoMarkerPeriodGate()
        {
            this.EnsureSantaPhotoMarkerRegistered();
            if (this.santaTrailCheckPeriod == IntPtr.Zero)
            {
                return;
            }

            this.RefreshSantaTrailEventPeriod();
        }

        private void SyncSantaTrailRadarMarkers(Vector3 scanOrigin, Material xRay, Material bg)
        {
            this.EnsureSantaPhotoMarkerRegistered();
            this.RefreshSantaTrailEventPeriod();

            if (!this.showSantaTrailRadar || !this.santaTrailEventPeriodLive)
            {
                if (this.trackedSantaTrailMarkers.Count > 0)
                {
                    this.ClearSantaTrailTrackedMarkers();
                }

                return;
            }

            FeatureLog.Once(SantaPhotoMarkerTag, "radar-first-sync",
                "Santa's Trail markers syncing — the Events toggle is on");

            this.santaTrailWantedScratch.Clear();
            if (this.santaPhotoMarkerDirty)
            {
                this.santaPhotoMarkerDirty = false;
            }

            this.TryLoadSantaTrailMapPositions();

            if (this.TryGetSantaTrailCurrentUnphotographedTarget(
                    out int mapResourceId,
                    out int mapPosId,
                    out int staticId)
                && this.TryResolveSantaTrailPosition(mapResourceId, mapPosId, out Vector3 position))
            {
                this.santaTrailWantedScratch.Add(mapResourceId);
                if (this.trackedSantaTrailMarkers.TryGetValue(mapResourceId, out GameObject existing) && existing != null)
                {
                    existing.transform.position = position;
                }
                else
                {
                    GameObject marker = this.CreateMarker(position, "santatrail", xRay, bg, null);
                    if (marker != null)
                    {
                        marker.name = SantaTrailTrackedMarkerPrefix + mapResourceId.ToString();
                        this.trackedSantaTrailMarkers[mapResourceId] = marker;
                        RadarMarkerMetadata metadata = this.GetMarkerMetadata(marker);
                        if (metadata != null)
                        {
                            metadata.MapSpeciesItemId = staticId;
                            this.SetMarkerMetadata(marker, metadata);
                        }
                    }
                }
            }

            this.santaTrailScratchIds.Clear();
            foreach (KeyValuePair<int, GameObject> tracked in this.trackedSantaTrailMarkers)
            {
                if (tracked.Value == null || !this.santaTrailWantedScratch.Contains(tracked.Key))
                {
                    this.santaTrailScratchIds.Add(tracked.Key);
                }
            }

            for (int i = 0; i < this.santaTrailScratchIds.Count; i++)
            {
                this.RemoveSantaTrailTrackedMarker(this.santaTrailScratchIds[i]);
            }
        }

        private bool TryGetSantaTrailCurrentUnphotographedTarget(
            out int mapResourceId,
            out int mapPosId,
            out int staticId)
        {
            mapResourceId = 0;
            mapPosId = 0;
            staticId = 0;
            if (!this.TrySantaTrailGetPhotoCheckinTarget(
                    out int currentTargetIndex,
                    out int completedCount,
                    out int targetId,
                    out int targetMapResourceId,
                    out int levelId))
            {
                return false;
            }

            if (completedCount > currentTargetIndex)
            {
                return false;
            }

            if (targetId < SantaTrailFirstTargetId
                || targetId >= SantaTrailFirstTargetId + SantaTrailTargetCount
                || targetMapResourceId < SantaTrailFirstMapResourceId
                || targetMapResourceId >= SantaTrailFirstMapResourceId + SantaTrailTargetCount
                || levelId != 1)
            {
                return false;
            }

            int index = targetMapResourceId - SantaTrailFirstMapResourceId;
            mapResourceId = targetMapResourceId;
            mapPosId = SantaTrailFirstMapPosId + index;
            staticId = SantaTrailStaticIdByIndex[index];
            return staticId >= SantaTrailFirstStaticId && staticId <= SantaTrailLastStaticId;
        }

        private bool TryResolveSantaTrailPosition(int mapResourceId, int mapPosId, out Vector3 position)
        {
            if (this.TryReadSantaTrailLivePosition(mapResourceId, out position))
            {
                this.santaTrailLivePositions[mapResourceId] = position;
                return true;
            }

            if (this.santaTrailLivePositions.TryGetValue(mapResourceId, out position))
            {
                return true;
            }

            return this.santaTrailMapPositions.TryGetValue(mapPosId, out position);
        }

        private bool TryReadSantaTrailLivePosition(int mapResourceId, out Vector3 position)
        {
            position = Vector3.zero;
            if (mapResourceId <= 0
                || this.santaTrailManagersClass == IntPtr.Zero
                || !this.EnsureAuraMonoApiReady()
                || !this.AttachAuraMonoThread()
                || !AuraMonoPinningAvailable)
            {
                return false;
            }

            List<uint> pins = new List<uint>();
            try
            {
                if (!this.TryResolveAuraMonoModuleViaManagersGetModule(
                        this.santaTrailManagersClass,
                        SantaTrailClientLocalEntityManagerName,
                        out IntPtr moduleObj)
                    || moduleObj == IntPtr.Zero)
                {
                    return false;
                }

                uint modulePin = AuraMonoPinNew(moduleObj);
                if (modulePin == 0U)
                {
                    return false;
                }

                pins.Add(modulePin);
                if (!this.TryGetMonoObjectMember(moduleObj, "_entityNetIdDic", out IntPtr dictObj)
                    || dictObj == IntPtr.Zero)
                {
                    return false;
                }

                uint dictPin = AuraMonoPinNew(dictObj);
                if (dictPin == 0U)
                {
                    return false;
                }

                pins.Add(dictPin);
                if (!this.TrySantaTrailDictionaryTryGetUInt(dictObj, mapResourceId, out uint netId)
                    || netId == 0U
                    || !this.TryGetAuraMonoEntityObjectByNetId(netId, out IntPtr entityObj)
                    || entityObj == IntPtr.Zero)
                {
                    return false;
                }

                uint entityPin = AuraMonoPinNew(entityObj);
                if (entityPin == 0U)
                {
                    return false;
                }

                pins.Add(entityPin);
                return this.TryGetAuraMonoEntityPosition(entityObj, out position);
            }
            catch (Exception ex)
            {
                FeatureLog.Fail(SantaPhotoMarkerTag, "live position read failed: " + ex.Message);
                return false;
            }
            finally
            {
                FreeAuraMonoPins(pins);
            }
        }

        private void TryLoadSantaTrailMapPositions()
        {
            if (this.santaTrailMapPositionsLoaded)
            {
                return;
            }

            List<uint> pins = new List<uint>();
            try
            {
                if (!this.TryGetAuraMonoManagerFromServiceDic("ConfigManager", pins, out IntPtr configManager)
                    || configManager == IntPtr.Zero)
                {
                    return;
                }

                if (!this.TryGetMonoObjectMember(configManager, "MainGameLvlConf", out IntPtr levelConfig)
                    || levelConfig == IntPtr.Zero)
                {
                    return;
                }

                uint levelPin = AuraMonoPinNew(levelConfig);
                if (levelPin == 0U)
                {
                    return;
                }

                pins.Add(levelPin);
                if (!this.TryGetMonoObjectMember(levelConfig, "MapEntityPointsAsset", out IntPtr pointsAsset)
                    || pointsAsset == IntPtr.Zero)
                {
                    return;
                }

                uint assetPin = AuraMonoPinNew(pointsAsset);
                if (assetPin == 0U)
                {
                    return;
                }

                pins.Add(assetPin);
                if (!this.TryGetMonoObjectMember(pointsAsset, "entityPoints", out IntPtr entityPoints)
                    || entityPoints == IntPtr.Zero)
                {
                    return;
                }

                uint pointsPin = AuraMonoPinNew(entityPoints);
                if (pointsPin == 0U)
                {
                    return;
                }

                pins.Add(pointsPin);
                List<IntPtr> pairs = new List<IntPtr>();
                List<uint> pairPins = new List<uint>();
                try
                {
                    if (!this.TryEnumerateAuraMonoCollectionItems(entityPoints, pairs, pairPins))
                    {
                        return;
                    }

                    for (int p = 0; p < pairs.Count; p++)
                    {
                        IntPtr pairObj = pairs[p];
                        if (pairObj == IntPtr.Zero
                            || !this.TryGetMonoObjectMember(pairObj, "asset", out IntPtr assetList)
                            || assetList == IntPtr.Zero)
                        {
                            continue;
                        }

                        uint assetListPin = AuraMonoPinNew(assetList);
                        if (assetListPin == 0U)
                        {
                            continue;
                        }

                        pins.Add(assetListPin);
                        List<IntPtr> assets = new List<IntPtr>();
                        List<uint> assetPins = new List<uint>();
                        try
                        {
                            if (!this.TryEnumerateAuraMonoCollectionItems(assetList, assets, assetPins))
                            {
                                continue;
                            }

                            for (int a = 0; a < assets.Count; a++)
                            {
                                IntPtr pointObj = assets[a];
                                if (pointObj == IntPtr.Zero
                                    || !this.TryGetMonoInt32Member(pointObj, "id", out int mapPosId)
                                    || mapPosId < SantaTrailFirstMapPosId
                                    || mapPosId >= SantaTrailFirstMapPosId + SantaTrailTargetCount)
                                {
                                    continue;
                                }

                                if (!this.TryGetMonoVector3Member(pointObj, "pos", out Vector3 pos))
                                {
                                    continue;
                                }

                                this.santaTrailMapPositions[mapPosId] = pos;
                            }
                        }
                        finally
                        {
                            FreeAuraMonoPins(assetPins);
                        }
                    }
                }
                finally
                {
                    FreeAuraMonoPins(pairPins);
                }

                this.santaTrailMapPositionsLoaded = this.santaTrailMapPositions.Count > 0;
            }
            catch (Exception ex)
            {
                FeatureLog.Fail(SantaPhotoMarkerTag, "map position read failed: " + ex.Message);
            }
            finally
            {
                FreeAuraMonoPins(pins);
            }
        }

        // TryGetPhotoCheckinTarget writes PhotoCheckinActivityComponent through an out slot.
        // The struct is wider than a pointer, so the slot is a 64-byte buffer, not an IntPtr.
        private unsafe bool TrySantaTrailGetPhotoCheckinTarget(
            out int currentTargetIndex,
            out int completedCount,
            out int targetId,
            out int mapResourceId,
            out int levelId)
        {
            currentTargetIndex = -1;
            completedCount = -1;
            targetId = 0;
            mapResourceId = 0;
            levelId = 0;
            if (this.santaTrailTryGetPhotoCheckinTarget == IntPtr.Zero
                || this.santaTrailCurrentTargetIndexRaw < 0
                || this.santaTrailCompletedCountRaw < 0
                || this.santaTrailPhotoCheckinStateBytes <= 0
                || !this.TryEnsureDailyClaimsActivityService(out DailyClaimsServiceBinding binding, out _)
                || binding.AuraMono == IntPtr.Zero
                || !this.AttachAuraMonoThread()
                || auraMonoRuntimeInvoke == null)
            {
                return false;
            }

            int activityId = SantaTrailActivityId;
            byte* stateBuf = stackalloc byte[SantaTrailPhotoCheckinStateStageSize];
            for (int i = 0; i < SantaTrailPhotoCheckinStateStageSize; i++)
            {
                stateBuf[i] = 0;
            }

            IntPtr targetObj = IntPtr.Zero;
            IntPtr* args = stackalloc IntPtr[3];
            args[0] = (IntPtr)(&activityId);
            args[1] = (IntPtr)stateBuf;
            args[2] = (IntPtr)(&targetObj);
            IntPtr exc = IntPtr.Zero;
            IntPtr boxed = auraMonoRuntimeInvoke(
                this.santaTrailTryGetPhotoCheckinTarget, binding.AuraMono, (IntPtr)args, ref exc);
            if (exc != IntPtr.Zero
                || boxed == IntPtr.Zero
                || targetObj == IntPtr.Zero)
            {
                return false;
            }

            uint boxedPin = AuraMonoPinNew(boxed);
            uint targetPin = AuraMonoPinNew(targetObj);
            try
            {
                if (boxedPin == 0U
                    || targetPin == 0U
                    || !this.TryUnboxMonoBoolean(boxed, out bool ok)
                    || !ok)
                {
                    return false;
                }

                if (this.santaTrailCurrentTargetIndexRaw + 4 > SantaTrailPhotoCheckinStateStageSize
                    || this.santaTrailCompletedCountRaw + 4 > SantaTrailPhotoCheckinStateStageSize)
                {
                    return false;
                }

                currentTargetIndex = *(int*)(stateBuf + this.santaTrailCurrentTargetIndexRaw);
                completedCount = *(int*)(stateBuf + this.santaTrailCompletedCountRaw);

                return this.TryGetMonoInt32Member(targetObj, "id", out targetId)
                    && this.TryGetMonoInt32Member(targetObj, "mapResourceId", out mapResourceId)
                    && this.TryGetMonoInt32Member(targetObj, "levelId", out levelId);
            }
            finally
            {
                AuraMonoPinFree(targetPin);
                AuraMonoPinFree(boxedPin);
            }
        }

        // Dictionary<int,uint>.TryGetValue(int, out uint): int key is pointer-to-value,
        // out uint is pointer-to-slot. No boxed key and no IDictionary.Contains(object).
        private unsafe bool TrySantaTrailDictionaryTryGetUInt(IntPtr dictObj, int key, out uint value)
        {
            value = 0U;
            if (dictObj == IntPtr.Zero
                || key <= 0
                || auraMonoObjectGetClass == null
                || auraMonoRuntimeInvoke == null
                || !AuraMonoPinningAvailable)
            {
                return false;
            }

            IntPtr dictClass = auraMonoObjectGetClass(dictObj);
            if (dictClass == IntPtr.Zero)
            {
                return false;
            }

            IntPtr method = this.FindAuraMonoMethodOnHierarchy(dictClass, "TryGetValue", 2);
            if (method == IntPtr.Zero || !AuraMonoMethodParamCountIs(method, 2U))
            {
                return false;
            }

            int localKey = key;
            uint localValue = 0U;
            IntPtr* args = stackalloc IntPtr[2];
            args[0] = (IntPtr)(&localKey);
            args[1] = (IntPtr)(&localValue);
            IntPtr exc = IntPtr.Zero;
            IntPtr boxed = auraMonoRuntimeInvoke(method, dictObj, (IntPtr)args, ref exc);
            if (exc != IntPtr.Zero || boxed == IntPtr.Zero)
            {
                return false;
            }

            uint boxedPin = AuraMonoPinNew(boxed);
            try
            {
                if (boxedPin == 0U
                    || !this.TryUnboxMonoBoolean(boxed, out bool ok)
                    || !ok
                    || localValue == 0U)
                {
                    return false;
                }

                value = localValue;
                return true;
            }
            finally
            {
                AuraMonoPinFree(boxedPin);
            }
        }

        private unsafe bool TrySantaTrailIsActivityAlive(out bool alive)
        {
            alive = false;
            if (this.santaTrailIsActivityAlive == IntPtr.Zero
                || !this.TryEnsureDailyClaimsActivityService(out DailyClaimsServiceBinding binding, out _)
                || binding.AuraMono == IntPtr.Zero
                || !this.AttachAuraMonoThread()
                || auraMonoRuntimeInvoke == null)
            {
                return false;
            }

            int activityId = SantaTrailActivityId;
            IntPtr* args = stackalloc IntPtr[1];
            args[0] = (IntPtr)(&activityId);
            IntPtr exc = IntPtr.Zero;
            IntPtr result = auraMonoRuntimeInvoke(
                this.santaTrailIsActivityAlive, binding.AuraMono, (IntPtr)args, ref exc);
            return exc == IntPtr.Zero && result != IntPtr.Zero && this.TryUnboxMonoBoolean(result, out alive);
        }

        private unsafe bool TrySantaTrailCheckPeriod(int periodId, out bool inPeriod)
        {
            inPeriod = false;
            if (this.santaTrailCheckPeriod == IntPtr.Zero
                || !this.AttachAuraMonoThread()
                || auraMonoRuntimeInvoke == null)
            {
                return false;
            }

            int id = periodId;
            IntPtr* args = stackalloc IntPtr[1];
            args[0] = (IntPtr)(&id);
            IntPtr exc = IntPtr.Zero;
            IntPtr result = auraMonoRuntimeInvoke(this.santaTrailCheckPeriod, IntPtr.Zero, (IntPtr)args, ref exc);
            return exc == IntPtr.Zero && result != IntPtr.Zero && this.TryUnboxMonoBoolean(result, out inPeriod);
        }

        private static bool IsSantaTrailTrackedMarkerName(string markerName)
        {
            return !string.IsNullOrEmpty(markerName)
                && markerName.StartsWith(SantaTrailTrackedMarkerPrefix, StringComparison.Ordinal);
        }

        private void RemoveSantaTrailTrackedMarker(int mapResourceId)
        {
            if (this.trackedSantaTrailMarkers.TryGetValue(mapResourceId, out GameObject marker) && marker != null)
            {
                this.RemoveMarkerMetadata(marker);
                this.RemoveTrackedMarkerMapping(marker);
                UnityEngine.Object.Destroy(marker);
            }

            this.trackedSantaTrailMarkers.Remove(mapResourceId);
        }

        private void ClearSantaTrailTrackedMarkers()
        {
            foreach (KeyValuePair<int, GameObject> pair in this.trackedSantaTrailMarkers)
            {
                if (pair.Value != null)
                {
                    this.RemoveMarkerMetadata(pair.Value);
                    this.RemoveTrackedMarkerMapping(pair.Value);
                    UnityEngine.Object.Destroy(pair.Value);
                }
            }

            this.trackedSantaTrailMarkers.Clear();
        }
    }
}
