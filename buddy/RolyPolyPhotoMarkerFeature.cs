using System;
using System.Collections.Generic;
using UnityEngine;

namespace HeartopiaMod
{
    // Radar → Events → Roly-Poly Acorn. Marks every currently photographable color:
    // Date 10444 live, that day's unlock period live, daily task Accepted.
    // Photographed = CanSubmit or Finished. Positions come from a pinned
    // FurnitureBaseComponent scan, then the session cache, then MapEntityPointsAsset.
    public partial class HeartopiaComplete
    {
        private const string RolyPolyPhotoMarkerTag = "RolyPolyPhotoMarker";
        internal const string RolyPolyAcornCanonicalLabel = "Roly-Poly Acorn";
        private const string RolyPolyTrackedMarkerPrefix = "RolyPolyMarker_";
        private const string RolyPolyTaskUpdatedEventName = "XDTDataAndProtocol.Events.TaskUpdated";
        private const int RolyPolyTaskUpdatedEventBytes = 8;
        private const string RolyPolyTakingPictureResultEventName = "XDTDataAndProtocol.Events.TakingPictureResult";
        private const int RolyPolyColorCount = 16;
        private const int RolyPolyFirstStaticId = 303088;
        private const int RolyPolyFirstTaskId = 1106501;
        private const int RolyPolyEventDateId = 10444;
        private const int RolyPolyFirstUnlockPeriodId = 10461;
        private const int RolyPolyFirstMapPosId = 10573;
        private const int RolyPolyTaskStateAccepted = 3;

        private bool showRolyPolyAcornRadar;
        private bool rolyPolyPhotoMarkerRegistered;
        private bool rolyPolyPhotoMarkerDirty = true;
        private bool rolyPolyEventPeriodLive;
        private bool rolyPolyEventPeriodKnown;
        private int rolyPolyUiStamp;
        private int rolyPolyUiAppliedStamp = -1;
        private int rolyPolyTakingPicturePayloadBytes;

        private IntPtr rolyPolyFurnitureClass;
        private IntPtr rolyPolyStaticIdGetter;
        private IntPtr rolyPolyOwnerIdGetter;
        private IntPtr rolyPolyGetTaskState;
        private IntPtr rolyPolyCheckPeriod;
        private IntPtr rolyPolyTakingPictureClass;

        private readonly Dictionary<int, Vector3> rolyPolyLivePositions = new Dictionary<int, Vector3>();
        private readonly Dictionary<int, Vector3> rolyPolyMapPositions = new Dictionary<int, Vector3>();
        private readonly Dictionary<int, GameObject> trackedRolyPolyMarkers = new Dictionary<int, GameObject>();
        private readonly HashSet<int> rolyPolyWantedScratch = new HashSet<int>();
        private readonly List<int> rolyPolyScratchIds = new List<int>();
        private readonly List<uint> rolyPolyFurniturePins = new List<uint>(96);
        private bool rolyPolyMapPositionsLoaded;

        private void EnsureRolyPolyPhotoMarkerRegistered()
        {
            if (this.rolyPolyPhotoMarkerRegistered)
            {
                return;
            }

            this.rolyPolyPhotoMarkerRegistered = true;
            this.RegisterWorldReadyCallback(RolyPolyPhotoMarkerTag, this.TryResolveRolyPolyPhotoMarkerOnWorldReady);
        }

        private bool TryResolveRolyPolyPhotoMarkerOnWorldReady()
        {
            if (!this.EnsureAuraMonoApiReady() || !this.AttachAuraMonoThread())
            {
                return false;
            }

            if (!this.TryResolveRolyPolyPhotoMarkerApis())
            {
                return false;
            }

            if (!this.RegisterGameEventHook(
                    RolyPolyTaskUpdatedEventName,
                    RolyPolyTaskUpdatedEventBytes,
                    this.OnRolyPolyPhotoMarkerDirty))
            {
                FeatureLog.Fail(RolyPolyPhotoMarkerTag, "TaskUpdated hook registration refused — RunRadar remains the fallback");
            }

            if (!this.TryMeasureRolyPolyTakingPicturePayload(out this.rolyPolyTakingPicturePayloadBytes)
                || this.rolyPolyTakingPicturePayloadBytes <= 0)
            {
                return false;
            }

            if (!this.RegisterGameEventHook(
                    RolyPolyTakingPictureResultEventName,
                    this.rolyPolyTakingPicturePayloadBytes,
                    this.OnRolyPolyPhotoMarkerDirty))
            {
                FeatureLog.Fail(RolyPolyPhotoMarkerTag, "TakingPictureResult hook registration refused — RunRadar remains the fallback");
            }

            this.RefreshRolyPolyEventPeriod();
            this.rolyPolyPhotoMarkerDirty = true;
            FeatureLog.Life(RolyPolyPhotoMarkerTag, "world-ready resolve complete payload="
                + this.rolyPolyTakingPicturePayloadBytes);
            return true;
        }

        private bool TryResolveRolyPolyPhotoMarkerApis()
        {
            if (this.rolyPolyFurnitureClass == IntPtr.Zero)
            {
                this.rolyPolyFurnitureClass = this.FindAuraMonoClassByFullName(
                    "XDTLevelAndEntity.Gameplay.Component.Homeland.FurnitureBaseComponent");
                if (this.rolyPolyFurnitureClass == IntPtr.Zero)
                {
                    this.rolyPolyFurnitureClass = this.FindAuraMonoClassAnySpelling(
                        "XDTLevelAndEntity.Gameplay.Component.Homeland.FurnitureBaseComponent");
                }
            }

            if (this.rolyPolyFurnitureClass == IntPtr.Zero)
            {
                return false;
            }

            if (this.rolyPolyStaticIdGetter == IntPtr.Zero
                || !AuraMonoMethodParamCountIs(this.rolyPolyStaticIdGetter, 0U))
            {
                this.rolyPolyStaticIdGetter = this.FindAuraMonoMethodOnHierarchy(
                    this.rolyPolyFurnitureClass, "get_StaticId", 0);
            }

            if (this.rolyPolyOwnerIdGetter == IntPtr.Zero
                || !AuraMonoMethodParamCountIs(this.rolyPolyOwnerIdGetter, 0U))
            {
                this.rolyPolyOwnerIdGetter = this.FindAuraMonoMethodOnHierarchy(
                    this.rolyPolyFurnitureClass, "get_OwnerId", 0);
            }

            IntPtr taskClass = this.FindAuraMonoClassByFullName(
                "XDTDataAndProtocol.ProtocolService.Task.TaskProtocolManager");
            if (taskClass == IntPtr.Zero)
            {
                taskClass = this.FindAuraMonoClassAnySpelling(
                    "XDTDataAndProtocol.ProtocolService.Task.TaskProtocolManager");
            }

            if (taskClass != IntPtr.Zero
                && (this.rolyPolyGetTaskState == IntPtr.Zero
                    || !AuraMonoMethodParamCountIs(this.rolyPolyGetTaskState, 1U)))
            {
                this.rolyPolyGetTaskState = this.FindAuraMonoMethodOnHierarchy(taskClass, "GetTaskState", 1);
            }

            IntPtr timeClass = this.FindAuraMonoClassAnySpelling(
                "XDTDataAndProtocol.ProtocolService.GameTimeUtility");
            if (timeClass != IntPtr.Zero
                && (this.rolyPolyCheckPeriod == IntPtr.Zero
                    || !AuraMonoMethodParamCountIs(this.rolyPolyCheckPeriod, 1U)))
            {
                this.rolyPolyCheckPeriod = this.FindAuraMonoMethodOnHierarchy(
                    timeClass, "CheckInSpecifiedTimePeriod", 1);
            }

            if (this.rolyPolyTakingPictureClass == IntPtr.Zero)
            {
                this.rolyPolyTakingPictureClass = this.FindAuraMonoClassByFullName(
                    RolyPolyTakingPictureResultEventName);
                if (this.rolyPolyTakingPictureClass == IntPtr.Zero)
                {
                    this.rolyPolyTakingPictureClass = this.FindAuraMonoClassAnySpelling(
                        RolyPolyTakingPictureResultEventName);
                }
            }

            return this.rolyPolyStaticIdGetter != IntPtr.Zero
                && AuraMonoMethodParamCountIs(this.rolyPolyStaticIdGetter, 0U)
                && this.rolyPolyOwnerIdGetter != IntPtr.Zero
                && AuraMonoMethodParamCountIs(this.rolyPolyOwnerIdGetter, 0U)
                && this.rolyPolyGetTaskState != IntPtr.Zero
                && AuraMonoMethodParamCountIs(this.rolyPolyGetTaskState, 1U)
                && this.rolyPolyCheckPeriod != IntPtr.Zero
                && AuraMonoMethodParamCountIs(this.rolyPolyCheckPeriod, 1U)
                && this.rolyPolyTakingPictureClass != IntPtr.Zero;
        }

        // TakingPictureResult carries a Texture2D, so the blittable-size helper cannot
        // measure the event. Size is the last live field offset plus that field's width.
        private bool TryMeasureRolyPolyTakingPicturePayload(out int payloadBytes)
        {
            payloadBytes = 0;
            if (this.rolyPolyTakingPictureClass == IntPtr.Zero)
            {
                return false;
            }

            if (this.TryGetAuraMonoFieldRawOffset(
                    this.rolyPolyTakingPictureClass, "capturedCameraRoll", out int rollRaw)
                && rollRaw >= 0
                && this.TryMeasureRolyPolyNullableSingleWidth(out int rollWidth)
                && rollWidth > 0)
            {
                payloadBytes = rollRaw + rollWidth;
                return payloadBytes > 0;
            }

            if (this.TryGetAuraMonoFieldRawOffset(
                    this.rolyPolyTakingPictureClass, "photoCheckinTargetId", out int targetRaw)
                && targetRaw >= 0)
            {
                payloadBytes = targetRaw + 4;
                return payloadBytes > 0;
            }

            if (!this.TryGetAuraMonoFieldRawOffset(
                    this.rolyPolyTakingPictureClass, "capturedAtGameUnixMs", out int lastRaw)
                || lastRaw < 0)
            {
                return false;
            }

            payloadBytes = lastRaw + 8;
            return payloadBytes > 0;
        }

        // Closed Nullable<float> width from live field offsets. CoreLib uses hasValue;
        // older Mono uses has_value. Blittable measure walks both declared fields.
        private bool TryMeasureRolyPolyNullableSingleWidth(out int width)
        {
            width = 0;
            IntPtr coreImage = this.FindAuraMonoImage(
                new[] { "mscorlib", "mscorlib.dll", "System.Private.CoreLib", "System.Private.CoreLib.dll" });
            if (coreImage == IntPtr.Zero || auraMonoClassFromName == null)
            {
                return false;
            }

            IntPtr open = auraMonoClassFromName(coreImage, "System", "Nullable`1");
            IntPtr single = auraMonoClassFromName(coreImage, "System", "Single");
            if (open == IntPtr.Zero
                || single == IntPtr.Zero
                || !this.TryBindAuraMonoGenericClass(open, new[] { single }, out IntPtr closed)
                || closed == IntPtr.Zero)
            {
                return false;
            }

            return this.TryMeasureAuraMonoBlittableSize(closed, false, out width) && width > 0;
        }

        private void OnRolyPolyPhotoMarkerDirty(GameEventSnapshot e)
        {
            this.rolyPolyPhotoMarkerDirty = true;
        }

        internal bool IsRolyPolyAcornEventPeriodLive()
        {
            this.EnsureRolyPolyPhotoMarkerRegistered();
            this.RefreshRolyPolyEventPeriod();
            return this.rolyPolyEventPeriodLive;
        }

        private void RefreshRolyPolyEventPeriod()
        {
            bool live = false;
            if (this.rolyPolyCheckPeriod != IntPtr.Zero
                && this.TryRolyPolyCheckPeriod(RolyPolyEventDateId, out bool inPeriod))
            {
                live = inPeriod;
            }

            if (!this.rolyPolyEventPeriodKnown || this.rolyPolyEventPeriodLive != live)
            {
                this.rolyPolyEventPeriodKnown = true;
                this.rolyPolyEventPeriodLive = live;
                this.rolyPolyUiStamp++;
            }
        }

        private void TouchRolyPolyPhotoMarkerPeriodGate()
        {
            this.EnsureRolyPolyPhotoMarkerRegistered();
            if (this.rolyPolyCheckPeriod == IntPtr.Zero)
            {
                return;
            }

            this.RefreshRolyPolyEventPeriod();
        }

        private void SyncRolyPolyRadarMarkers(Vector3 scanOrigin, Material xRay, Material bg)
        {
            this.EnsureRolyPolyPhotoMarkerRegistered();
            this.RefreshRolyPolyEventPeriod();

            if (!this.showRolyPolyAcornRadar || !this.rolyPolyEventPeriodLive)
            {
                if (this.trackedRolyPolyMarkers.Count > 0)
                {
                    this.ClearRolyPolyTrackedMarkers();
                }

                return;
            }

            FeatureLog.Once(RolyPolyPhotoMarkerTag, "radar-first-sync",
                "Roly-Poly Acorn markers syncing — the Events toggle is on");

            this.rolyPolyWantedScratch.Clear();
            // Event handlers only raise the dirty flag. RunRadar is the fallback refresh and
            // always rescans; the flag records that a TaskUpdated / TakingPictureResult arrived.
            if (this.rolyPolyPhotoMarkerDirty)
            {
                this.rolyPolyPhotoMarkerDirty = false;
            }

            this.TryScanRolyPolyFurniturePositions();
            this.TryLoadRolyPolyMapPositions();

            for (int i = 0; i < RolyPolyColorCount; i++)
            {
                if (!this.IsRolyPolyColorPhotographable(i))
                {
                    continue;
                }

                int staticId = RolyPolyFirstStaticId + i;
                if (!this.TryResolveRolyPolyPosition(staticId, i, out Vector3 position))
                {
                    continue;
                }

                this.rolyPolyWantedScratch.Add(staticId);
                if (this.trackedRolyPolyMarkers.TryGetValue(staticId, out GameObject existing) && existing != null)
                {
                    existing.transform.position = position;
                    continue;
                }

                GameObject marker = this.CreateMarker(position, "rolypoly", xRay, bg, null);
                if (marker == null)
                {
                    continue;
                }

                marker.name = RolyPolyTrackedMarkerPrefix + staticId.ToString();
                this.trackedRolyPolyMarkers[staticId] = marker;
                RadarMarkerMetadata metadata = this.GetMarkerMetadata(marker);
                if (metadata != null)
                {
                    metadata.MapSpeciesItemId = staticId;
                    this.SetMarkerMetadata(marker, metadata);
                }
            }

            this.rolyPolyScratchIds.Clear();
            foreach (KeyValuePair<int, GameObject> tracked in this.trackedRolyPolyMarkers)
            {
                if (tracked.Value == null || !this.rolyPolyWantedScratch.Contains(tracked.Key))
                {
                    this.rolyPolyScratchIds.Add(tracked.Key);
                }
            }

            for (int i = 0; i < this.rolyPolyScratchIds.Count; i++)
            {
                this.RemoveRolyPolyTrackedMarker(this.rolyPolyScratchIds[i]);
            }

        }

        private bool IsRolyPolyColorPhotographable(int index)
        {
            if (index < 0 || index >= RolyPolyColorCount)
            {
                return false;
            }

            int unlockPeriod = index == 0 ? RolyPolyEventDateId : (RolyPolyFirstUnlockPeriodId + index - 1);
            if (!this.TryRolyPolyCheckPeriod(RolyPolyEventDateId, out bool eventLive) || !eventLive)
            {
                return false;
            }

            if (!this.TryRolyPolyCheckPeriod(unlockPeriod, out bool dayLive) || !dayLive)
            {
                return false;
            }

            if (!this.TryRolyPolyGetTaskState(RolyPolyFirstTaskId + index, out int state))
            {
                return false;
            }

            return state == RolyPolyTaskStateAccepted;
        }

        private bool TryResolveRolyPolyPosition(int staticId, int index, out Vector3 position)
        {
            if (this.rolyPolyLivePositions.TryGetValue(staticId, out position))
            {
                return true;
            }

            int mapPosId = RolyPolyFirstMapPosId + index;
            return this.rolyPolyMapPositions.TryGetValue(mapPosId, out position);
        }

        private void TryScanRolyPolyFurniturePositions()
        {
            if (!this.EnsureAuraMonoApiReady() || !this.AttachAuraMonoThread() || !AuraMonoPinningAvailable)
            {
                return;
            }

            if (this.rolyPolyFurnitureClass == IntPtr.Zero
                || this.rolyPolyStaticIdGetter == IntPtr.Zero
                || this.rolyPolyOwnerIdGetter == IntPtr.Zero)
            {
                return;
            }

            FreeAuraMonoPins(this.rolyPolyFurniturePins);
            try
            {
                if (!this.TryAuraMonoGetComponentObjects(
                        this.rolyPolyFurnitureClass,
                        out List<IntPtr> components,
                        out bool infrastructureOk,
                        this.rolyPolyFurniturePins)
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

                    if (!this.TryInvokeAuraMonoIntGetter(componentObj, this.rolyPolyStaticIdGetter, out int staticId)
                        || staticId < RolyPolyFirstStaticId
                        || staticId >= RolyPolyFirstStaticId + RolyPolyColorCount)
                    {
                        continue;
                    }

                    if (!this.TryReadRolyPolyOwnerId(componentObj, out uint ownerId) || ownerId != 0U)
                    {
                        continue;
                    }

                    if ((!this.TryGetMonoObjectMember(componentObj, "entity", out IntPtr entityObj) || entityObj == IntPtr.Zero)
                        && (!this.TryGetMonoObjectMember(componentObj, "Entity", out entityObj) || entityObj == IntPtr.Zero))
                    {
                        continue;
                    }

                    uint entityPin = AuraMonoPinNew(entityObj);
                    try
                    {
                        if (entityPin == 0U)
                        {
                            continue;
                        }

                        if (!this.TryGetMonoVector3Member(entityObj, "position", out Vector3 position)
                            && !this.TryGetAuraMonoEntityPosition(entityObj, out position))
                        {
                            continue;
                        }

                        this.rolyPolyLivePositions[staticId] = position;
                    }
                    finally
                    {
                        AuraMonoPinFree(entityPin);
                    }
                }
            }
            catch (Exception ex)
            {
                FeatureLog.Fail(RolyPolyPhotoMarkerTag, "furniture scan failed: " + ex.Message);
            }
            finally
            {
                FreeAuraMonoPins(this.rolyPolyFurniturePins);
            }
        }

        private unsafe bool TryReadRolyPolyOwnerId(IntPtr componentObj, out uint ownerId)
        {
            ownerId = 0U;
            if (componentObj == IntPtr.Zero || this.rolyPolyOwnerIdGetter == IntPtr.Zero)
            {
                return false;
            }

            if (!TryAuraInvoke(this.rolyPolyOwnerIdGetter, componentObj, IntPtr.Zero, out IntPtr boxed, out _)
                || boxed == IntPtr.Zero
                || auraMonoObjectUnbox == null
                || !this.TryAuraMonoBoxedIsValueType(boxed))
            {
                return false;
            }

            IntPtr raw = auraMonoObjectUnbox(boxed);
            if (raw == IntPtr.Zero)
            {
                return false;
            }

            ownerId = *(uint*)raw;
            return true;
        }

        private void TryLoadRolyPolyMapPositions()
        {
            if (this.rolyPolyMapPositionsLoaded)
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
                                    || mapPosId < RolyPolyFirstMapPosId
                                    || mapPosId >= RolyPolyFirstMapPosId + RolyPolyColorCount)
                                {
                                    continue;
                                }

                                if (!this.TryGetMonoVector3Member(pointObj, "pos", out Vector3 pos))
                                {
                                    continue;
                                }

                                this.rolyPolyMapPositions[mapPosId] = pos;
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

                this.rolyPolyMapPositionsLoaded = this.rolyPolyMapPositions.Count > 0;
            }
            catch (Exception ex)
            {
                FeatureLog.Fail(RolyPolyPhotoMarkerTag, "map position read failed: " + ex.Message);
            }
            finally
            {
                FreeAuraMonoPins(pins);
            }
        }

        private unsafe bool TryRolyPolyGetTaskState(int taskId, out int state)
        {
            state = -1;
            if (this.rolyPolyGetTaskState == IntPtr.Zero
                || !this.AttachAuraMonoThread()
                || auraMonoRuntimeInvoke == null)
            {
                return false;
            }

            int id = taskId;
            IntPtr* args = stackalloc IntPtr[1];
            args[0] = (IntPtr)(&id);
            IntPtr exc = IntPtr.Zero;
            IntPtr result = auraMonoRuntimeInvoke(this.rolyPolyGetTaskState, IntPtr.Zero, (IntPtr)args, ref exc);
            return exc == IntPtr.Zero && result != IntPtr.Zero && this.TryUnboxMonoInt32(result, out state);
        }

        private unsafe bool TryRolyPolyCheckPeriod(int periodId, out bool inPeriod)
        {
            inPeriod = false;
            if (this.rolyPolyCheckPeriod == IntPtr.Zero
                || !this.AttachAuraMonoThread()
                || auraMonoRuntimeInvoke == null)
            {
                return false;
            }

            int id = periodId;
            IntPtr* args = stackalloc IntPtr[1];
            args[0] = (IntPtr)(&id);
            IntPtr exc = IntPtr.Zero;
            IntPtr result = auraMonoRuntimeInvoke(this.rolyPolyCheckPeriod, IntPtr.Zero, (IntPtr)args, ref exc);
            return exc == IntPtr.Zero && result != IntPtr.Zero && this.TryUnboxMonoBoolean(result, out inPeriod);
        }

        private static bool IsRolyPolyTrackedMarkerName(string markerName)
        {
            return !string.IsNullOrEmpty(markerName)
                && markerName.StartsWith(RolyPolyTrackedMarkerPrefix, StringComparison.Ordinal);
        }

        private void RemoveRolyPolyTrackedMarker(int staticId)
        {
            if (this.trackedRolyPolyMarkers.TryGetValue(staticId, out GameObject marker) && marker != null)
            {
                this.RemoveMarkerMetadata(marker);
                this.RemoveTrackedMarkerMapping(marker);
                UnityEngine.Object.Destroy(marker);
            }

            this.trackedRolyPolyMarkers.Remove(staticId);
        }

        private void ClearRolyPolyTrackedMarkers()
        {
            foreach (KeyValuePair<int, GameObject> pair in this.trackedRolyPolyMarkers)
            {
                if (pair.Value != null)
                {
                    this.RemoveMarkerMetadata(pair.Value);
                    this.RemoveTrackedMarkerMapping(pair.Value);
                    UnityEngine.Object.Destroy(pair.Value);
                }
            }

            this.trackedRolyPolyMarkers.Clear();
        }
    }
}
