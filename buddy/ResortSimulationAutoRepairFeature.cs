using System;
using System.Collections;
using System.Collections.Generic;

namespace HeartopiaMod
{
    // Auto-repair Whimsy Resort objects whose durability is at or below the Extra-tab
    // trigger percent of effective max. Default 0 repairs only at durability zero.
    // Sends HomelandProtocolManager.Repair(uint) — the same static the resort Repair
    // button eventually puts on the wire — without occupying the player and without
    // PlayerStateRepair.StartRepair. Other eligibility matches repair@btn, plus a
    // skip while any child MetaPoint has OccupyNetId != 0 (the detail panel's
    // customer-in-use count). EventCenter hooks plus world-ready / toggle-on /
    // threshold-change catch-up drive the queue; MetaPoint updates already raise
    // SimulationObjectStatusChangedEvent on the parent. There is no OnUpdate scan.
    // One Repair is in flight at a time.
    public partial class HeartopiaComplete
    {
        private const string ResortAutoRepairTag = "ResortSimulationAutoRepair";
        private const string ResortAutoRepairWorldReadyName = "ResortSimulationAutoRepair";
        private const string ResortRepairResultEventName =
            "XDTDataAndProtocol.Events.RepairResultEvent";
        private const int ResortRepairResultEventBytes = 12;
        private const string ResortObjectStatusChangedEventName =
            "XDTDataAndProtocol.Events.SimulationObjectStatusChangedEvent";
        private const int ResortObjectStatusChangedEventBytes = 12;
        private const int ResortAutoRepairEcsEntityBytes = 32;
        private const int ResortAutoRepairInteractId = 988;
        private const int ResortAutoRepairObjectTypeRevenue = 1;
        private const int ResortAutoRepairObjectTypeRecovery = 2;
        private const int ResortAutoRepairObjectTypeBed = 4;
        private const int ResortAutoRepairMaintainSourceSquirrel = 2;
        private const int ResortAutoRepairAssistantTypeMaintenance = 1;
        private const int ResortAutoRepairAssistantPhaseReserved = 1;
        private const float ResortAutoRepairWaitSliceSeconds = 0.25f;
        private const float ResortAutoRepairAckTimeoutSeconds = 10f;

        private bool resortAutoRepairEnabled = true;
        private bool resortAutoRepairGuestEnabled = false;
        private int resortAutoRepairTriggerPercent = 0;
        private bool resortAutoRepairHooksRegistered;
        private bool resortAutoRepairResolveReady;
        private int resortAutoRepairWorldEpoch;
        private uint resortAutoRepairPendingNetId;
        private int resortAutoRepairHealedCount;
        private int resortAutoRepairWaitGeneration;
        private string resortAutoRepairStatus = "idle";

        private readonly List<uint> resortAutoRepairQueue = new List<uint>(32);
        private readonly HashSet<uint> resortAutoRepairQueued = new HashSet<uint>();
        private readonly HashSet<uint> resortAutoRepairRefused = new HashSet<uint>();
        private readonly List<uint> resortAutoRepairFurniturePins = new List<uint>(64);

        private IntPtr resortAutoRepairFurnitureClass;
        private IntPtr resortAutoRepairStaticIdGetter;
        private IntPtr resortAutoRepairProtocolClass;
        private IntPtr resortAutoRepairMethod;
        private IntPtr resortAutoRepairGetNetworkEntity;
        private IntPtr resortAutoRepairIsSimulationPlacedItem;
        private IntPtr resortAutoRepairIsCompleted;
        private IntPtr resortAutoRepairIsBuilding;
        private IntPtr resortAutoRepairEntityTryGetOpen;
        private IntPtr resortAutoRepairEntityHasOpen;
        private IntPtr resortAutoRepairEntityIsAlive;
        private IntPtr resortAutoRepairEntityGetNetId;
        private IntPtr resortAutoRepairDurabilityClass;
        private IntPtr resortAutoRepairMaintainClass;
        private IntPtr resortAutoRepairAssistantTaskClass;
        private IntPtr resortAutoRepairAssistantTargetClass;
        private IntPtr resortAutoRepairTryGetDurability;
        private IntPtr resortAutoRepairTryGetMaintain;
        private IntPtr resortAutoRepairTryGetAssistantTask;
        private IntPtr resortAutoRepairTryGetAssistantTarget;
        private IntPtr resortAutoRepairHasDurability;
        private IntPtr resortAutoRepairHasMaintain;
        private IntPtr resortAutoRepairTableDataClass;
        private IntPtr resortAutoRepairGetSimulationPutItem;
        private IntPtr resortAutoRepairPutItemClass;
        private IntPtr resortAutoRepairObjectTypeGetter;
        private IntPtr resortAutoRepairGetEffectiveMaxDurability;
        private IntPtr resortAutoRepairHomelandSystemClass;
        private IntPtr resortAutoRepairCheckInteractPermission;
        private IntPtr resortAutoRepairSimulationSystemClass;
        private IntPtr resortAutoRepairCanManage;
        private IntPtr resortAutoRepairTryGetMaintenanceState;
        private IntPtr resortAutoRepairIsInResortSimulation;
        private IntPtr resortAutoRepairGetUnixTime;
        private IntPtr resortAutoRepairEcsServiceClass;
        private IntPtr resortAutoRepairEcsTryGetOpen;
        private IntPtr resortAutoRepairAssistantFilterClass;
        private IntPtr resortAutoRepairInflatedFilterTryGet;
        private IntPtr resortAutoRepairFilterGetEntitiesCount;
        private IntPtr resortAutoRepairFilterGetEntity;
        private IntPtr resortAutoRepairNetworkEntityRefClass;
        private IntPtr resortAutoRepairNetworkEntityRefNetIdGetter;
        private IntPtr resortAutoRepairNetworkEntityRefEntityGetter;
        private IntPtr resortAutoRepairMetaPointClass;
        private IntPtr resortAutoRepairTryGetMetaPoint;
        private IntPtr resortAutoRepairEcsEntityClass;
        private IntPtr resortAutoRepairEntityGetWorld;
        private IntPtr resortAutoRepairEcsWorldClass;
        private IntPtr resortAutoRepairWorldGetEntityGetter;
        private IntPtr resortAutoRepairEntityGetterClass;
        private IntPtr resortAutoRepairGetChildren;
        private IntPtr resortAutoRepairEnumerableGetCount;
        private IntPtr resortAutoRepairEnumerableGetEnumerator;
        private IntPtr resortAutoRepairEnumeratorMoveNext;
        private IntPtr resortAutoRepairEnumeratorGetCurrent;
        private IntPtr resortAutoRepairEnumeratorDispose;

        internal string GetResortAutoRepairStatus()
        {
            return this.resortAutoRepairStatus;
        }

        private void SetResortAutoRepairEnabled(bool value)
        {
            if (value == this.resortAutoRepairEnabled)
            {
                return;
            }

            this.resortAutoRepairEnabled = value;
            this.OnResortAutoRepairToggleChanged(
                value,
                this.L("Auto-repair resort objects"));
        }

        private void SetResortAutoRepairGuestEnabled(bool value)
        {
            if (value == this.resortAutoRepairGuestEnabled)
            {
                return;
            }

            this.resortAutoRepairGuestEnabled = value;
            this.OnResortAutoRepairToggleChanged(
                value,
                this.L("Auto-repair guest resort objects"));
        }

        private void SetResortAutoRepairTriggerPercent(int value)
        {
            int clamped = value < 0 ? 0 : (value > 100 ? 100 : value);
            if (clamped == this.resortAutoRepairTriggerPercent)
            {
                return;
            }

            this.resortAutoRepairTriggerPercent = clamped;
            try { this.SaveKeybinds(false); } catch { }
            if (this.ResortAutoRepairAnyToggleOn())
            {
                this.CatchUpResortAutoRepair();
            }
        }

        private void OnResortAutoRepairToggleChanged(bool value, string label)
        {
            if (!value)
            {
                this.ClearResortAutoRepairStateIfActiveHotelToggleOff();
            }

            try { this.SaveKeybinds(false); } catch { }
            this.AddMenuNotification(
                label + ": " + (value ? this.L("On") : this.L("Off")),
                value ? new UnityEngine.Color(0.45f, 1f, 0.55f) : new UnityEngine.Color(1f, 0.55f, 0.55f));
            if (value)
            {
                this.CatchUpResortAutoRepair();
            }
        }

        private bool ResortAutoRepairAnyToggleOn()
        {
            return this.resortAutoRepairEnabled || this.resortAutoRepairGuestEnabled;
        }

        private void ClearResortAutoRepairStateIfActiveHotelToggleOff()
        {
            bool resolved = this.EnsureAuraMonoApiReady()
                && this.AttachAuraMonoThread()
                && this.TryResolveResortAutoRepairApis();
            if (resolved
                && this.TryResortAutoRepairIsInResort()
                && this.TryResortAutoRepairReadCanManage(out bool canManage))
            {
                bool activeOn = canManage
                    ? this.resortAutoRepairEnabled
                    : this.resortAutoRepairGuestEnabled;
                if (!activeOn)
                {
                    this.ClearResortAutoRepairState();
                    this.resortAutoRepairStatus = "idle";
                }

                return;
            }

            if (!this.ResortAutoRepairAnyToggleOn())
            {
                this.ClearResortAutoRepairState();
                this.resortAutoRepairStatus = "idle";
            }
        }

        private bool TryResortAutoRepairHotelRoleAllows()
        {
            if (!this.TryResortAutoRepairIsInResort()
                || !this.TryResortAutoRepairReadCanManage(out bool canManage))
            {
                return false;
            }

            return canManage
                ? this.resortAutoRepairEnabled
                : this.resortAutoRepairGuestEnabled;
        }

        private bool TryResortAutoRepairOnWorldReady()
        {
            if (!this.EnsureAuraMonoApiReady() || !this.AttachAuraMonoThread())
            {
                return false;
            }

            if (!this.TryResolveResortAutoRepairApis())
            {
                return false;
            }

            if (!this.resortAutoRepairHooksRegistered)
            {
                bool resultOk = this.RegisterGameEventHook(
                    ResortRepairResultEventName,
                    ResortRepairResultEventBytes,
                    this.OnResortAutoRepairResultEvent);
                bool statusOk = this.RegisterGameEventHook(
                    ResortObjectStatusChangedEventName,
                    ResortObjectStatusChangedEventBytes,
                    this.OnResortAutoRepairStatusChangedEvent);
                if (!resultOk || !statusOk)
                {
                    FeatureLog.Fail(ResortAutoRepairTag, "event hook registration refused");
                    return false;
                }

                this.resortAutoRepairHooksRegistered = true;
            }

            this.ResetResortAutoRepairWorldStateIfNeeded();
            if (this.ResortAutoRepairAnyToggleOn())
            {
                this.CatchUpResortAutoRepair();
            }

            FeatureLog.Life(ResortAutoRepairTag, "world-ready hooks installed");
            return true;
        }

        private void ResetResortAutoRepairWorldStateIfNeeded()
        {
            int epoch = AuraMonoWorldEpoch;
            if (epoch == this.resortAutoRepairWorldEpoch)
            {
                return;
            }

            this.resortAutoRepairWorldEpoch = epoch;
            this.ClearResortAutoRepairState();
        }

        private void ClearResortAutoRepairState()
        {
            this.resortAutoRepairPendingNetId = 0U;
            this.resortAutoRepairWaitGeneration++;
            this.resortAutoRepairQueue.Clear();
            this.resortAutoRepairQueued.Clear();
            this.resortAutoRepairRefused.Clear();
        }

        private void OnResortAutoRepairResultEvent(GameEventSnapshot e)
        {
            uint netId = e.ReadUInt32(0);
            int errorCode = e.ReadInt32(8);
            if (netId == 0U)
            {
                return;
            }

            this.ResetResortAutoRepairWorldStateIfNeeded();
            if (netId != this.resortAutoRepairPendingNetId)
            {
                return;
            }

            if (errorCode == 0)
            {
                return;
            }

            this.resortAutoRepairPendingNetId = 0U;
            this.resortAutoRepairWaitGeneration++;
            this.resortAutoRepairRefused.Add(netId);
            this.resortAutoRepairStatus = "refused " + netId;
            FeatureLog.Life(ResortAutoRepairTag, "repair refused netId=" + netId + " errorCode=" + errorCode);
            this.DrainResortAutoRepairQueue();
        }

        private void OnResortAutoRepairStatusChangedEvent(GameEventSnapshot e)
        {
            uint netId = e.ReadUInt32(0);
            if (netId == 0U || !this.ResortAutoRepairAnyToggleOn())
            {
                return;
            }

            if (!this.EnsureAuraMonoApiReady() || !this.AttachAuraMonoThread()
                || !this.TryResolveResortAutoRepairApis())
            {
                return;
            }

            this.ResetResortAutoRepairWorldStateIfNeeded();
            if (!this.TryResortAutoRepairHotelRoleAllows())
            {
                return;
            }

            this.HandleResortAutoRepairNetIdStatus(netId);
        }

        private void HandleResortAutoRepairNetIdStatus(uint netId)
        {
            bool pending = netId == this.resortAutoRepairPendingNetId;
            if (pending)
            {
                if (this.TryReadResortAutoRepairDurability(netId, out float value, out float effectiveMax)
                    && value >= effectiveMax)
                {
                    this.resortAutoRepairPendingNetId = 0U;
                    this.resortAutoRepairWaitGeneration++;
                    this.OnResortAutoRepairHealed(netId);
                    this.DrainResortAutoRepairQueue();
                    return;
                }

                return;
            }

            if (this.resortAutoRepairPendingNetId != 0U)
            {
                if (this.TryResortAutoRepairIsEligible(netId))
                {
                    this.EnqueueResortAutoRepair(netId);
                }

                return;
            }

            if (this.TryResortAutoRepairIsEligible(netId))
            {
                this.EnqueueResortAutoRepair(netId);
                this.DrainResortAutoRepairQueue();
            }
        }

        private void CatchUpResortAutoRepair()
        {
            if (!this.ResortAutoRepairAnyToggleOn())
            {
                return;
            }

            if (!this.EnsureAuraMonoApiReady() || !this.AttachAuraMonoThread()
                || !this.TryResolveResortAutoRepairApis())
            {
                return;
            }

            this.ResetResortAutoRepairWorldStateIfNeeded();
            if (!this.TryResortAutoRepairIsInResort()
                || !this.TryResortAutoRepairReadCanManage(out bool canManage))
            {
                this.resortAutoRepairStatus = "not managing hotel";
                return;
            }

            if (canManage)
            {
                if (!this.resortAutoRepairEnabled)
                {
                    this.resortAutoRepairStatus = "not managing hotel";
                    return;
                }
            }
            else if (!this.resortAutoRepairGuestEnabled)
            {
                this.resortAutoRepairStatus = "guest repair off";
                return;
            }

            FreeAuraMonoPins(this.resortAutoRepairFurniturePins);
            try
            {
                if (!this.TryAuraMonoGetComponentObjects(
                        this.resortAutoRepairFurnitureClass,
                        out List<IntPtr> components,
                        out bool infrastructureOk,
                        this.resortAutoRepairFurniturePins)
                    || !infrastructureOk
                    || components == null)
                {
                    this.resortAutoRepairStatus = "scan unavailable";
                    return;
                }

                for (int i = 0; i < components.Count; i++)
                {
                    IntPtr componentObj = components[i];
                    if (componentObj == IntPtr.Zero)
                    {
                        continue;
                    }

                    if (!this.TryHomelandFarmTryReadAuraMonoComponentNetId(componentObj, out uint netId)
                        || netId == 0U)
                    {
                        continue;
                    }

                    if (!this.TryInvokeAuraMonoIntGetter(
                            componentObj, this.resortAutoRepairStaticIdGetter, out int staticId)
                        || staticId <= 0)
                    {
                        continue;
                    }

                    if (!this.TryResortAutoRepairIsEligible(netId, staticId))
                    {
                        continue;
                    }

                    this.EnqueueResortAutoRepair(netId);
                }
            }
            finally
            {
                FreeAuraMonoPins(this.resortAutoRepairFurniturePins);
            }

            this.DrainResortAutoRepairQueue();
            if (this.resortAutoRepairPendingNetId == 0U && this.resortAutoRepairQueue.Count == 0)
            {
                this.resortAutoRepairStatus = this.resortAutoRepairHealedCount > 0
                    ? "healed " + this.resortAutoRepairHealedCount
                    : "idle";
            }
        }

        private void EnqueueResortAutoRepair(uint netId)
        {
            if (netId == 0U
                || netId == this.resortAutoRepairPendingNetId
                || this.resortAutoRepairRefused.Contains(netId)
                || !this.resortAutoRepairQueued.Add(netId))
            {
                return;
            }

            this.resortAutoRepairQueue.Add(netId);
        }

        private void DrainResortAutoRepairQueue()
        {
            if (!this.TryResortAutoRepairHotelRoleAllows() || this.resortAutoRepairPendingNetId != 0U)
            {
                return;
            }

            while (this.resortAutoRepairQueue.Count > 0)
            {
                uint netId = this.resortAutoRepairQueue[0];
                this.resortAutoRepairQueue.RemoveAt(0);
                this.resortAutoRepairQueued.Remove(netId);
                if (!this.TryResortAutoRepairIsEligible(netId))
                {
                    continue;
                }

                if (!this.TrySendResortAutoRepair(netId))
                {
                    continue;
                }

                this.resortAutoRepairPendingNetId = netId;
                this.resortAutoRepairStatus = "repairing " + netId;
                FeatureLog.Life(ResortAutoRepairTag, "Repair netId=" + netId);
                int generation = ++this.resortAutoRepairWaitGeneration;
                ModCoroutines.Start(this.WaitResortAutoRepairAck(netId, generation));
                return;
            }
        }

        private IEnumerator WaitResortAutoRepairAck(uint netId, int generation)
        {
            int epoch = this.resortAutoRepairWorldEpoch;
            float startedAt = UnityEngine.Time.unscaledTime;
            while (epoch == AuraMonoWorldEpoch
                && generation == this.resortAutoRepairWaitGeneration
                && this.resortAutoRepairPendingNetId == netId)
            {
                if (!this.ResortAutoRepairAnyToggleOn())
                {
                    yield break;
                }

                if (this.EnsureAuraMonoApiReady()
                    && this.AttachAuraMonoThread()
                    && this.TryResolveResortAutoRepairApis()
                    && this.TryResortAutoRepairIsInResort()
                    && this.TryResortAutoRepairReadCanManage(out bool canManage)
                    && !(canManage ? this.resortAutoRepairEnabled : this.resortAutoRepairGuestEnabled))
                {
                    yield break;
                }

                if (this.TryResortAutoRepairHasMaintain(netId))
                {
                    yield break;
                }

                if (UnityEngine.Time.unscaledTime - startedAt >= ResortAutoRepairAckTimeoutSeconds)
                {
                    if (this.resortAutoRepairPendingNetId == netId
                        && generation == this.resortAutoRepairWaitGeneration)
                    {
                        this.resortAutoRepairPendingNetId = 0U;
                        this.resortAutoRepairWaitGeneration++;
                        this.resortAutoRepairStatus = "timeout " + netId;
                        FeatureLog.Fail(ResortAutoRepairTag, "no ack netId=" + netId);
                        this.DrainResortAutoRepairQueue();
                    }

                    yield break;
                }

                yield return ModWait.Realtime(ResortAutoRepairWaitSliceSeconds);
            }
        }

        private void OnResortAutoRepairHealed(uint netId)
        {
            this.resortAutoRepairHealedCount++;
            this.resortAutoRepairStatus = "healed " + this.resortAutoRepairHealedCount;
            FeatureLog.Life(ResortAutoRepairTag, "repaired netId=" + netId);
        }

        private unsafe bool TrySendResortAutoRepair(uint netId)
        {
            if (!this.EnsureAuraMonoApiReady() || !this.AttachAuraMonoThread() || auraMonoRuntimeInvoke == null)
            {
                this.resortAutoRepairStatus = "AuraMono unavailable";
                return false;
            }

            IntPtr method = this.resortAutoRepairMethod;
            if (method == IntPtr.Zero || !AuraMonoMethodParamCountIs(method, 1U))
            {
                this.resortAutoRepairStatus = "HomelandProtocolManager.Repair unresolved";
                return false;
            }

            uint localNetId = netId;
            IntPtr* args = stackalloc IntPtr[1];
            args[0] = (IntPtr)(&localNetId);
            IntPtr exc = IntPtr.Zero;
            auraMonoRuntimeInvoke(method, IntPtr.Zero, (IntPtr)args, ref exc);
            if (exc != IntPtr.Zero)
            {
                this.resortAutoRepairStatus = "Repair exc=0x" + exc.ToInt64().ToString("X");
                FeatureLog.Fail(ResortAutoRepairTag, this.resortAutoRepairStatus);
                return false;
            }

            return true;
        }

        private bool TryResortAutoRepairIsEligible(uint netId)
        {
            if (!this.TryReadResortAutoRepairStaticId(netId, out int staticId))
            {
                return false;
            }

            return this.TryResortAutoRepairIsEligible(netId, staticId);
        }

        private bool TryResortAutoRepairIsEligible(uint netId, int staticId)
        {
            if (netId == 0U
                || staticId <= 0
                || this.resortAutoRepairRefused.Contains(netId)
                || !this.TryResortAutoRepairHotelRoleAllows())
            {
                return false;
            }

            if (!this.TryResortAutoRepairGetNetworkEntity(netId, out IntPtr entityObj) || entityObj == IntPtr.Zero)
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

                IntPtr unboxed = this.TryUnboxResortAutoRepairValueArg(entityObj);
                if (unboxed == IntPtr.Zero
                    || !this.TryResortAutoRepairEntityIsAlive(unboxed)
                    || !this.TryResortAutoRepairIsSimulationPlacedItem(unboxed)
                    || !this.TryResortAutoRepairGetUnixTime(out long now)
                    || !this.TryResortAutoRepairIsCompleted(unboxed, now)
                    || this.TryResortAutoRepairIsBuilding(unboxed, now))
                {
                    return false;
                }

                if (!this.TryReadResortAutoRepairPutItem(staticId, out int objectType, out float maxDurability)
                    || maxDurability <= 0f
                    || (objectType != ResortAutoRepairObjectTypeRevenue
                        && objectType != ResortAutoRepairObjectTypeRecovery
                        && objectType != ResortAutoRepairObjectTypeBed))
                {
                    return false;
                }

                if (!this.TryResortAutoRepairEntityHas(unboxed, this.resortAutoRepairHasDurability)
                    || !this.TryResortAutoRepairTryGetDurability(unboxed, out float durability)
                    || !this.TryResortAutoRepairGetEffectiveMaxDurability(netId, maxDurability, out float effectiveMax)
                    || effectiveMax <= 0f
                    || durability >= effectiveMax
                    || ((durability / effectiveMax) * 100f) > this.resortAutoRepairTriggerPercent)
                {
                    return false;
                }

                if (this.TryResortAutoRepairEntityHas(unboxed, this.resortAutoRepairHasMaintain)
                    || this.TryResortAutoRepairIsSquirrelMaintain(unboxed)
                    || this.TryResortAutoRepairObjectMaintenanceState(netId)
                    || this.TryResortAutoRepairHasReservedMaintenance(entityObj, netId)
                    || this.TryResortAutoRepairIsInUse(netId))
                {
                    return false;
                }
            }
            finally
            {
                AuraMonoPinFree(pin);
            }

            return this.TryResortAutoRepairCheckInteractPermission(netId);
        }

        private bool TryReadResortAutoRepairDurability(uint netId, out float value, out float effectiveMax)
        {
            value = 0f;
            effectiveMax = 0f;
            if (!this.TryReadResortAutoRepairStaticId(netId, out int staticId)
                || !this.TryReadResortAutoRepairPutItem(staticId, out _, out float maxDurability)
                || maxDurability <= 0f
                || !this.TryResortAutoRepairGetEffectiveMaxDurability(netId, maxDurability, out effectiveMax)
                || !this.TryResortAutoRepairGetNetworkEntity(netId, out IntPtr entityObj)
                || entityObj == IntPtr.Zero)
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

                IntPtr unboxed = this.TryUnboxResortAutoRepairValueArg(entityObj);
                return unboxed != IntPtr.Zero
                    && this.TryResortAutoRepairTryGetDurability(unboxed, out value);
            }
            finally
            {
                AuraMonoPinFree(pin);
            }
        }

        private bool TryReadResortAutoRepairStaticId(uint netId, out int staticId)
        {
            staticId = 0;
            FreeAuraMonoPins(this.resortAutoRepairFurniturePins);
            try
            {
                if (!this.TryAuraMonoGetComponentObjects(
                        this.resortAutoRepairFurnitureClass,
                        out List<IntPtr> components,
                        out bool infrastructureOk,
                        this.resortAutoRepairFurniturePins)
                    || !infrastructureOk
                    || components == null)
                {
                    return false;
                }

                for (int i = 0; i < components.Count; i++)
                {
                    IntPtr componentObj = components[i];
                    if (componentObj == IntPtr.Zero)
                    {
                        continue;
                    }

                    if (!this.TryHomelandFarmTryReadAuraMonoComponentNetId(componentObj, out uint found)
                        || found != netId)
                    {
                        continue;
                    }

                    return this.TryInvokeAuraMonoIntGetter(
                        componentObj, this.resortAutoRepairStaticIdGetter, out staticId)
                        && staticId > 0;
                }

                return false;
            }
            finally
            {
                FreeAuraMonoPins(this.resortAutoRepairFurniturePins);
            }
        }

        private bool TryResortAutoRepairHasMaintain(uint netId)
        {
            if (!this.TryResortAutoRepairGetNetworkEntity(netId, out IntPtr entityObj) || entityObj == IntPtr.Zero)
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

                IntPtr unboxed = this.TryUnboxResortAutoRepairValueArg(entityObj);
                return unboxed != IntPtr.Zero
                    && (this.TryResortAutoRepairEntityHas(unboxed, this.resortAutoRepairHasMaintain)
                        || this.TryResortAutoRepairObjectMaintenanceState(netId));
            }
            finally
            {
                AuraMonoPinFree(pin);
            }
        }

        private bool TryResolveResortAutoRepairApis()
        {
            if (this.resortAutoRepairResolveReady)
            {
                return true;
            }

            if (this.resortAutoRepairFurnitureClass == IntPtr.Zero)
            {
                this.resortAutoRepairFurnitureClass = this.FindAuraMonoClassByFullName(
                    "XDTLevelAndEntity.Gameplay.Component.Homeland.FurnitureBaseComponent");
                if (this.resortAutoRepairFurnitureClass == IntPtr.Zero)
                {
                    this.resortAutoRepairFurnitureClass = this.FindAuraMonoClassAnySpelling(
                        "XDTLevelAndEntity.Gameplay.Component.Homeland.FurnitureBaseComponent");
                }
            }

            if (this.resortAutoRepairFurnitureClass != IntPtr.Zero
                && this.resortAutoRepairStaticIdGetter == IntPtr.Zero)
            {
                this.resortAutoRepairStaticIdGetter = this.FindAuraMonoMethodOnHierarchy(
                    this.resortAutoRepairFurnitureClass, "get_StaticId", 0);
            }

            if (this.resortAutoRepairProtocolClass == IntPtr.Zero)
            {
                this.resortAutoRepairProtocolClass = this.FindAuraMonoClassByFullName(
                    "XDTDataAndProtocol.ProtocolService.Homeland.HomelandProtocolManager");
                if (this.resortAutoRepairProtocolClass == IntPtr.Zero)
                {
                    this.resortAutoRepairProtocolClass = this.FindAuraMonoClassAnySpelling(
                        "XDTDataAndProtocol.ProtocolService.Homeland.HomelandProtocolManager");
                }
            }

            if (this.resortAutoRepairProtocolClass != IntPtr.Zero && this.resortAutoRepairMethod == IntPtr.Zero)
            {
                this.resortAutoRepairMethod = this.FindAuraMonoMethodOnHierarchy(
                    this.resortAutoRepairProtocolClass, "Repair", 1);
            }

            if (this.resortAutoRepairGetNetworkEntity == IntPtr.Zero)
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
                    this.resortAutoRepairGetNetworkEntity = this.FindAuraMonoMethodOnHierarchy(
                        animalProtocol, "GetNetworkEntity", 1);
                }
            }

            IntPtr buildEndClass = this.FindAuraMonoClassInImages(
                "XDT.Scene.Shared.Modules.Build",
                "SimulationBuildEnd",
                AuraMonoAllGameImageNames);
            if (buildEndClass != IntPtr.Zero)
            {
                if (this.resortAutoRepairIsSimulationPlacedItem == IntPtr.Zero)
                {
                    this.resortAutoRepairIsSimulationPlacedItem = this.FindAuraMonoMethodOnHierarchy(
                        buildEndClass, "IsSimulationPlacedItem", 1);
                }

                if (this.resortAutoRepairIsCompleted == IntPtr.Zero)
                {
                    this.resortAutoRepairIsCompleted = this.FindAuraMonoMethodOnHierarchy(
                        buildEndClass, "IsCompleted", 2);
                }

                if (this.resortAutoRepairIsBuilding == IntPtr.Zero)
                {
                    this.resortAutoRepairIsBuilding = this.FindAuraMonoMethodOnHierarchy(
                        buildEndClass, "IsBuilding", 2);
                }
            }

            IntPtr coreExtensions = this.FindAuraMonoClassInImages(
                "XD.GameGerm.Ecs",
                "EcsEntityExtensions",
                AuraMonoAllGameImageNames);
            if (coreExtensions != IntPtr.Zero)
            {
                if (this.resortAutoRepairEntityTryGetOpen == IntPtr.Zero)
                {
                    this.resortAutoRepairEntityTryGetOpen = this.FindAuraMonoMethodOnHierarchy(
                        coreExtensions, "TryGet", 2);
                }

                if (this.resortAutoRepairEntityHasOpen == IntPtr.Zero)
                {
                    this.resortAutoRepairEntityHasOpen = this.FindAuraMonoMethodOnHierarchy(
                        coreExtensions, "Has", 1);
                }

                if (this.resortAutoRepairEntityIsAlive == IntPtr.Zero)
                {
                    this.resortAutoRepairEntityIsAlive = this.FindAuraMonoMethodOnHierarchy(
                        coreExtensions, "IsAlive", 1);
                }
            }

            if (this.resortAutoRepairEntityGetNetId == IntPtr.Zero)
            {
                IntPtr boostExtensions = this.FindAuraMonoClassInImages(
                    "XD.GameGerm.Ecs.Boost.Extensions",
                    "EcsEntityExtensions",
                    AuraMonoAllGameImageNames);
                if (boostExtensions != IntPtr.Zero)
                {
                    this.resortAutoRepairEntityGetNetId = this.FindAuraMonoMethodOnHierarchy(
                        boostExtensions, "GetNetId", 1);
                }
            }

            if (this.resortAutoRepairDurabilityClass == IntPtr.Zero)
            {
                this.resortAutoRepairDurabilityClass = this.FindAuraMonoClassInImages(
                    "XDT.Scene.Shared.SceneGameLogic.Simulation",
                    "SimulationObjectDurabilityComponent",
                    AuraMonoAllGameImageNames);
            }

            if (this.resortAutoRepairMaintainClass == IntPtr.Zero)
            {
                this.resortAutoRepairMaintainClass = this.FindAuraMonoClassInImages(
                    "XDT.Scene.Shared.SceneGameLogic.Simulation",
                    "SimulationObjectMaintainComponent",
                    AuraMonoAllGameImageNames);
            }

            if (this.resortAutoRepairAssistantTaskClass == IntPtr.Zero)
            {
                this.resortAutoRepairAssistantTaskClass = this.FindAuraMonoClassInImages(
                    "XDT.Scene.Shared.SceneGameLogic.Simulation",
                    "SimulationAssistantTaskComponent",
                    AuraMonoAllGameImageNames);
            }

            if (this.resortAutoRepairAssistantTargetClass == IntPtr.Zero)
            {
                this.resortAutoRepairAssistantTargetClass = this.FindAuraMonoClassInImages(
                    "XDT.Scene.Shared.SceneGameLogic.Simulation",
                    "SimulationAssistantTaskTargetProperty",
                    AuraMonoAllGameImageNames);
            }

            this.TryInflateResortAutoRepairEntityMethod(
                this.resortAutoRepairEntityTryGetOpen,
                this.resortAutoRepairDurabilityClass,
                2U,
                ref this.resortAutoRepairTryGetDurability);
            this.TryInflateResortAutoRepairEntityMethod(
                this.resortAutoRepairEntityTryGetOpen,
                this.resortAutoRepairMaintainClass,
                2U,
                ref this.resortAutoRepairTryGetMaintain);
            this.TryInflateResortAutoRepairEntityMethod(
                this.resortAutoRepairEntityTryGetOpen,
                this.resortAutoRepairAssistantTaskClass,
                2U,
                ref this.resortAutoRepairTryGetAssistantTask);
            this.TryInflateResortAutoRepairEntityMethod(
                this.resortAutoRepairEntityTryGetOpen,
                this.resortAutoRepairAssistantTargetClass,
                2U,
                ref this.resortAutoRepairTryGetAssistantTarget);
            this.TryInflateResortAutoRepairEntityMethod(
                this.resortAutoRepairEntityHasOpen,
                this.resortAutoRepairDurabilityClass,
                1U,
                ref this.resortAutoRepairHasDurability);
            this.TryInflateResortAutoRepairEntityMethod(
                this.resortAutoRepairEntityHasOpen,
                this.resortAutoRepairMaintainClass,
                1U,
                ref this.resortAutoRepairHasMaintain);

            if (this.resortAutoRepairMetaPointClass == IntPtr.Zero)
            {
                this.resortAutoRepairMetaPointClass = this.FindAuraMonoClassInImages(
                    "XDT.Scene.Shared.Modules.Meta",
                    "MetaPointComponent",
                    AuraMonoAllGameImageNames);
            }

            this.TryInflateResortAutoRepairEntityMethod(
                this.resortAutoRepairEntityTryGetOpen,
                this.resortAutoRepairMetaPointClass,
                2U,
                ref this.resortAutoRepairTryGetMetaPoint);

            if (this.resortAutoRepairEcsEntityClass == IntPtr.Zero)
            {
                this.resortAutoRepairEcsEntityClass = this.FindAuraMonoClassInImages(
                    "XD.GameGerm.Ecs",
                    "EcsEntity",
                    AuraMonoAllGameImageNames);
            }

            if (this.resortAutoRepairEcsEntityClass != IntPtr.Zero
                && this.resortAutoRepairEntityGetWorld == IntPtr.Zero)
            {
                this.resortAutoRepairEntityGetWorld = this.FindAuraMonoMethodOnHierarchy(
                    this.resortAutoRepairEcsEntityClass, "get_World", 0);
            }

            if (this.resortAutoRepairEcsWorldClass == IntPtr.Zero)
            {
                this.resortAutoRepairEcsWorldClass = this.FindAuraMonoClassInImages(
                    "XD.GameGerm.Ecs",
                    "EcsWorld",
                    AuraMonoAllGameImageNames);
            }

            if (this.resortAutoRepairEcsWorldClass != IntPtr.Zero
                && this.resortAutoRepairWorldGetEntityGetter == IntPtr.Zero)
            {
                this.resortAutoRepairWorldGetEntityGetter = this.FindAuraMonoMethodOnHierarchy(
                    this.resortAutoRepairEcsWorldClass, "get_EntityGetter", 0);
            }

            if (this.resortAutoRepairEntityGetterClass == IntPtr.Zero)
            {
                this.resortAutoRepairEntityGetterClass = this.FindAuraMonoClassInImages(
                    "XD.GameGerm.Ecs.Boost.Components",
                    "EntityGetter",
                    AuraMonoAllGameImageNames);
            }

            if (this.resortAutoRepairEntityGetterClass != IntPtr.Zero
                && this.resortAutoRepairGetChildren == IntPtr.Zero)
            {
                this.resortAutoRepairGetChildren = this.FindAuraMonoMethodOnHierarchy(
                    this.resortAutoRepairEntityGetterClass, "GetChildren", 2);
            }

            if (this.resortAutoRepairTableDataClass == IntPtr.Zero)
            {
                this.resortAutoRepairTableDataClass = this.FindAuraMonoClassByFullName("TableData");
                if (this.resortAutoRepairTableDataClass == IntPtr.Zero)
                {
                    this.resortAutoRepairTableDataClass = this.FindAuraMonoClassInImages(
                        string.Empty, "TableData", AuraMonoAllGameImageNames);
                }
            }

            if (this.resortAutoRepairTableDataClass != IntPtr.Zero
                && this.resortAutoRepairGetSimulationPutItem == IntPtr.Zero)
            {
                this.resortAutoRepairGetSimulationPutItem = this.FindAuraMonoMethodOnHierarchy(
                    this.resortAutoRepairTableDataClass, "GetSimulationPutItem", 2);
            }

            if (this.resortAutoRepairPutItemClass == IntPtr.Zero)
            {
                this.resortAutoRepairPutItemClass = this.FindAuraMonoClassByFullName("TableSimulationPutItem");
                if (this.resortAutoRepairPutItemClass == IntPtr.Zero)
                {
                    this.resortAutoRepairPutItemClass = this.FindAuraMonoClassInImages(
                        string.Empty, "TableSimulationPutItem", AuraMonoAllGameImageNames);
                }
            }

            if (this.resortAutoRepairPutItemClass != IntPtr.Zero
                && this.resortAutoRepairObjectTypeGetter == IntPtr.Zero)
            {
                this.resortAutoRepairObjectTypeGetter = this.FindAuraMonoMethodOnHierarchy(
                    this.resortAutoRepairPutItemClass, "get_objectType", 0);
            }

            if (this.resortAutoRepairGetEffectiveMaxDurability == IntPtr.Zero)
            {
                IntPtr viewHelper = this.FindAuraMonoClassByFullName(
                    "XDTGame.UI.Logics.Simulation.SimulationViewHelper");
                if (viewHelper == IntPtr.Zero)
                {
                    viewHelper = this.FindAuraMonoClassAnySpelling(
                        "XDTGame.UI.Logics.Simulation.SimulationViewHelper");
                }

                if (viewHelper != IntPtr.Zero)
                {
                    this.resortAutoRepairGetEffectiveMaxDurability = this.FindAuraMonoMethodOnHierarchy(
                        viewHelper, "GetEffectiveMaxDurability", 2);
                }
            }

            if (this.resortAutoRepairHomelandSystemClass == IntPtr.Zero)
            {
                this.resortAutoRepairHomelandSystemClass = this.FindAuraMonoClassByFullName(
                    "XDTGameSystem.GameplaySystem.Homeland.HomelandSystem");
                if (this.resortAutoRepairHomelandSystemClass == IntPtr.Zero)
                {
                    this.resortAutoRepairHomelandSystemClass = this.FindAuraMonoClassAnySpelling(
                        "XDTGameSystem.GameplaySystem.Homeland.HomelandSystem");
                }
            }

            if (this.resortAutoRepairHomelandSystemClass != IntPtr.Zero
                && this.resortAutoRepairCheckInteractPermission == IntPtr.Zero)
            {
                this.resortAutoRepairCheckInteractPermission = this.FindAuraMonoMethodOnHierarchy(
                    this.resortAutoRepairHomelandSystemClass, "CheckInteractPermission", 3);
            }

            if (this.resortAutoRepairSimulationSystemClass == IntPtr.Zero)
            {
                this.resortAutoRepairSimulationSystemClass = this.FindAuraMonoClassByFullName(
                    "XDTGameSystem.GameplaySystem.Simulation.SimulationSystem");
                if (this.resortAutoRepairSimulationSystemClass == IntPtr.Zero)
                {
                    this.resortAutoRepairSimulationSystemClass = this.FindAuraMonoClassAnySpelling(
                        "XDTGameSystem.GameplaySystem.Simulation.SimulationSystem");
                }
            }

            if (this.resortAutoRepairSimulationSystemClass != IntPtr.Zero)
            {
                if (this.resortAutoRepairCanManage == IntPtr.Zero)
                {
                    this.resortAutoRepairCanManage = this.FindAuraMonoMethodOnHierarchy(
                        this.resortAutoRepairSimulationSystemClass, "CanManageCurrentHotel", 0);
                }

                if (this.resortAutoRepairTryGetMaintenanceState == IntPtr.Zero)
                {
                    this.resortAutoRepairTryGetMaintenanceState = this.FindAuraMonoMethodOnHierarchy(
                        this.resortAutoRepairSimulationSystemClass, "TryGetObjectMaintenanceState", 2);
                }
            }

            if (this.resortAutoRepairIsInResortSimulation == IntPtr.Zero)
            {
                IntPtr modeUtil = this.FindAuraMonoClassByFullName(
                    "XDTLevelAndEntity.Game.GameMode.SimulationModeUtil");
                if (modeUtil == IntPtr.Zero)
                {
                    modeUtil = this.FindAuraMonoClassAnySpelling(
                        "XDTLevelAndEntity.Game.GameMode.SimulationModeUtil");
                }

                if (modeUtil != IntPtr.Zero)
                {
                    this.resortAutoRepairIsInResortSimulation = this.FindAuraMonoMethodOnHierarchy(
                        modeUtil, "IsInResortSimulation", 0);
                }
            }

            if (this.resortAutoRepairGetUnixTime == IntPtr.Zero)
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
                    this.resortAutoRepairGetUnixTime = this.FindAuraMonoMethodOnHierarchy(
                        timeClass, "GetUnixTime", 0);
                }
            }

            if (this.resortAutoRepairEcsServiceClass == IntPtr.Zero)
            {
                this.resortAutoRepairEcsServiceClass = this.FindAuraMonoClassByFullName(
                    "XDTDataAndProtocol.ProtocolService.EcsService");
            }

            if (this.resortAutoRepairEcsServiceClass != IntPtr.Zero
                && this.resortAutoRepairEcsTryGetOpen == IntPtr.Zero)
            {
                this.resortAutoRepairEcsTryGetOpen = this.FindAuraMonoMethodOnHierarchy(
                    this.resortAutoRepairEcsServiceClass, "TryGet", 2);
            }

            if (this.resortAutoRepairAssistantFilterClass == IntPtr.Zero
                && this.resortAutoRepairAssistantTargetClass != IntPtr.Zero)
            {
                IntPtr openFilter = this.FindAuraMonoClassInImages(
                    "XD.GameGerm.Ecs", "EcsFilter`1", AuraMonoAllGameImageNames);
                if (openFilter != IntPtr.Zero
                    && this.TryBindAuraMonoGenericClass(
                        openFilter,
                        new[] { this.resortAutoRepairAssistantTargetClass },
                        out IntPtr closedFilter))
                {
                    this.resortAutoRepairAssistantFilterClass = closedFilter;
                }
            }

            if (this.resortAutoRepairAssistantFilterClass != IntPtr.Zero)
            {
                if (this.resortAutoRepairFilterGetEntitiesCount == IntPtr.Zero)
                {
                    this.resortAutoRepairFilterGetEntitiesCount = this.FindAuraMonoMethodOnHierarchy(
                        this.resortAutoRepairAssistantFilterClass, "GetEntitiesCount", 0);
                }

                if (this.resortAutoRepairFilterGetEntity == IntPtr.Zero)
                {
                    this.resortAutoRepairFilterGetEntity = this.FindAuraMonoMethodOnHierarchy(
                        this.resortAutoRepairAssistantFilterClass, "GetEntity", 1);
                }
            }

            if (this.resortAutoRepairNetworkEntityRefClass == IntPtr.Zero)
            {
                this.resortAutoRepairNetworkEntityRefClass = this.FindAuraMonoClassInImages(
                    "XD.GameGerm.Ecs.Boost.Network",
                    "NetworkEntityRef",
                    AuraMonoAllGameImageNames);
            }

            if (this.resortAutoRepairNetworkEntityRefClass != IntPtr.Zero)
            {
                if (this.resortAutoRepairNetworkEntityRefNetIdGetter == IntPtr.Zero)
                {
                    this.resortAutoRepairNetworkEntityRefNetIdGetter = this.FindAuraMonoMethodOnHierarchy(
                        this.resortAutoRepairNetworkEntityRefClass, "get_NetId", 0);
                }

                if (this.resortAutoRepairNetworkEntityRefEntityGetter == IntPtr.Zero)
                {
                    this.resortAutoRepairNetworkEntityRefEntityGetter = this.FindAuraMonoMethodOnHierarchy(
                        this.resortAutoRepairNetworkEntityRefClass, "get_Entity", 0);
                }
            }

            this.resortAutoRepairResolveReady =
                this.resortAutoRepairFurnitureClass != IntPtr.Zero
                && this.resortAutoRepairStaticIdGetter != IntPtr.Zero
                && this.resortAutoRepairMethod != IntPtr.Zero
                && this.resortAutoRepairGetNetworkEntity != IntPtr.Zero
                && this.resortAutoRepairIsSimulationPlacedItem != IntPtr.Zero
                && this.resortAutoRepairIsCompleted != IntPtr.Zero
                && this.resortAutoRepairIsBuilding != IntPtr.Zero
                && this.resortAutoRepairEntityIsAlive != IntPtr.Zero
                && this.resortAutoRepairTryGetDurability != IntPtr.Zero
                && this.resortAutoRepairTryGetMaintain != IntPtr.Zero
                && this.resortAutoRepairTryGetAssistantTask != IntPtr.Zero
                && this.resortAutoRepairTryGetAssistantTarget != IntPtr.Zero
                && this.resortAutoRepairHasDurability != IntPtr.Zero
                && this.resortAutoRepairHasMaintain != IntPtr.Zero
                && this.resortAutoRepairMetaPointClass != IntPtr.Zero
                && this.resortAutoRepairTryGetMetaPoint != IntPtr.Zero
                && this.resortAutoRepairEntityGetWorld != IntPtr.Zero
                && this.resortAutoRepairWorldGetEntityGetter != IntPtr.Zero
                && this.resortAutoRepairGetChildren != IntPtr.Zero
                && this.resortAutoRepairEntityGetNetId != IntPtr.Zero
                && this.resortAutoRepairGetSimulationPutItem != IntPtr.Zero
                && this.resortAutoRepairObjectTypeGetter != IntPtr.Zero
                && this.resortAutoRepairGetEffectiveMaxDurability != IntPtr.Zero
                && this.resortAutoRepairCheckInteractPermission != IntPtr.Zero
                && this.resortAutoRepairCanManage != IntPtr.Zero
                && this.resortAutoRepairIsInResortSimulation != IntPtr.Zero
                && this.resortAutoRepairGetUnixTime != IntPtr.Zero
                && this.resortAutoRepairAssistantFilterClass != IntPtr.Zero
                && this.resortAutoRepairFilterGetEntitiesCount != IntPtr.Zero
                && this.resortAutoRepairFilterGetEntity != IntPtr.Zero
                && this.resortAutoRepairEcsTryGetOpen != IntPtr.Zero
                && AuraMonoMethodParamCountIs(this.resortAutoRepairMethod, 1U)
                && AuraMonoMethodParamCountIs(this.resortAutoRepairGetNetworkEntity, 1U)
                && AuraMonoMethodParamCountIs(this.resortAutoRepairIsSimulationPlacedItem, 1U)
                && AuraMonoMethodParamCountIs(this.resortAutoRepairIsCompleted, 2U)
                && AuraMonoMethodParamCountIs(this.resortAutoRepairIsBuilding, 2U)
                && AuraMonoMethodParamCountIs(this.resortAutoRepairEntityIsAlive, 1U)
                && AuraMonoMethodParamCountIs(this.resortAutoRepairGetSimulationPutItem, 2U)
                && AuraMonoMethodParamCountIs(this.resortAutoRepairGetEffectiveMaxDurability, 2U)
                && AuraMonoMethodParamCountIs(this.resortAutoRepairCheckInteractPermission, 3U)
                && AuraMonoMethodParamCountIs(this.resortAutoRepairCanManage, 0U)
                && AuraMonoMethodParamCountIs(this.resortAutoRepairIsInResortSimulation, 0U)
                && AuraMonoMethodParamCountIs(this.resortAutoRepairGetUnixTime, 0U)
                && AuraMonoMethodParamCountIs(this.resortAutoRepairTryGetMetaPoint, 2U)
                && AuraMonoMethodParamCountIs(this.resortAutoRepairEntityGetWorld, 0U)
                && AuraMonoMethodParamCountIs(this.resortAutoRepairWorldGetEntityGetter, 0U)
                && AuraMonoMethodParamCountIs(this.resortAutoRepairGetChildren, 2U)
                && AuraMonoMethodParamCountIs(this.resortAutoRepairEntityGetNetId, 1U);
            return this.resortAutoRepairResolveReady;
        }

        private unsafe void TryInflateResortAutoRepairEntityMethod(
            IntPtr openMethod,
            IntPtr typeArgClass,
            uint arity,
            ref IntPtr inflatedSlot)
        {
            if (inflatedSlot != IntPtr.Zero
                || openMethod == IntPtr.Zero
                || typeArgClass == IntPtr.Zero
                || auraMonoClassInflateGenericMethod == null
                || auraMonoClassGetType == null
                || auraMonoMetadataGetGenericInst == null)
            {
                return;
            }

            IntPtr typeArg = auraMonoClassGetType(typeArgClass);
            if (typeArg == IntPtr.Zero)
            {
                return;
            }

            IntPtr* typeArgs = stackalloc IntPtr[1];
            typeArgs[0] = typeArg;
            IntPtr genericInst = auraMonoMetadataGetGenericInst(1, (IntPtr)typeArgs);
            if (genericInst == IntPtr.Zero)
            {
                return;
            }

            MonoGenericContext context = new MonoGenericContext
            {
                class_inst = IntPtr.Zero,
                method_inst = genericInst
            };
            IntPtr inflated = auraMonoClassInflateGenericMethod(openMethod, ref context);
            if (inflated == IntPtr.Zero || !AuraMonoMethodParamCountIs(inflated, arity))
            {
                return;
            }

            if (auraMonoCompileMethod != null)
            {
                try { auraMonoCompileMethod(inflated); } catch { }
            }

            inflatedSlot = inflated;
        }

        private unsafe bool TryResortAutoRepairInflateFilterTryGet(out IntPtr inflatedMethod)
        {
            inflatedMethod = this.resortAutoRepairInflatedFilterTryGet;
            if (inflatedMethod != IntPtr.Zero)
            {
                return true;
            }

            if (this.resortAutoRepairEcsTryGetOpen == IntPtr.Zero
                || this.resortAutoRepairAssistantFilterClass == IntPtr.Zero
                || auraMonoClassInflateGenericMethod == null
                || auraMonoClassGetType == null
                || auraMonoMetadataGetGenericInst == null)
            {
                return false;
            }

            IntPtr serviceType = auraMonoClassGetType(this.resortAutoRepairAssistantFilterClass);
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
            inflatedMethod = auraMonoClassInflateGenericMethod(this.resortAutoRepairEcsTryGetOpen, ref context);
            if (inflatedMethod == IntPtr.Zero || !AuraMonoMethodParamCountIs(inflatedMethod, 2U))
            {
                inflatedMethod = IntPtr.Zero;
                return false;
            }

            if (auraMonoCompileMethod != null)
            {
                try { auraMonoCompileMethod(inflatedMethod); } catch { }
            }

            this.resortAutoRepairInflatedFilterTryGet = inflatedMethod;
            return true;
        }

        private unsafe bool TryResortAutoRepairEcsTryGetFilter(out IntPtr filterObj)
        {
            filterObj = IntPtr.Zero;
            if (!this.TryResortAutoRepairInflateFilterTryGet(out IntPtr inflated) || inflated == IntPtr.Zero)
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

        private unsafe bool TryResortAutoRepairIsInResort()
        {
            if (this.resortAutoRepairIsInResortSimulation == IntPtr.Zero
                || !AuraMonoMethodParamCountIs(this.resortAutoRepairIsInResortSimulation, 0U))
            {
                return false;
            }

            if (!TryAuraInvoke(
                    this.resortAutoRepairIsInResortSimulation,
                    IntPtr.Zero,
                    IntPtr.Zero,
                    out IntPtr boxed,
                    out _)
                || boxed == IntPtr.Zero
                || !this.TryUnboxMonoBoolean(boxed, out bool inResort))
            {
                return false;
            }

            return inResort;
        }

        private unsafe bool TryResortAutoRepairReadCanManage(out bool canManage)
        {
            canManage = false;
            if (this.resortAutoRepairCanManage == IntPtr.Zero
                || this.resortAutoRepairSimulationSystemClass == IntPtr.Zero
                || !AuraMonoMethodParamCountIs(this.resortAutoRepairCanManage, 0U))
            {
                return false;
            }

            IntPtr instance = this.TryGetAuraMonoDataModuleInstance(this.resortAutoRepairSimulationSystemClass);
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

                if (!TryAuraInvoke(this.resortAutoRepairCanManage, instance, IntPtr.Zero, out IntPtr boxed, out _)
                    || boxed == IntPtr.Zero
                    || !this.TryUnboxMonoBoolean(boxed, out canManage))
                {
                    canManage = false;
                    return false;
                }

                return true;
            }
            finally
            {
                AuraMonoPinFree(pin);
            }
        }

        private unsafe bool TryResortAutoRepairGetUnixTime(out long unixSeconds)
        {
            unixSeconds = 0L;
            if (this.resortAutoRepairGetUnixTime == IntPtr.Zero
                || !AuraMonoMethodParamCountIs(this.resortAutoRepairGetUnixTime, 0U))
            {
                return false;
            }

            if (!TryAuraInvoke(this.resortAutoRepairGetUnixTime, IntPtr.Zero, IntPtr.Zero, out IntPtr boxed, out _)
                || boxed == IntPtr.Zero
                || !this.TryUnboxMonoInt64(boxed, out unixSeconds))
            {
                return false;
            }

            return unixSeconds > 0L;
        }

        private unsafe bool TryResortAutoRepairGetNetworkEntity(uint netId, out IntPtr entityObj)
        {
            entityObj = IntPtr.Zero;
            if (netId == 0U
                || this.resortAutoRepairGetNetworkEntity == IntPtr.Zero
                || !AuraMonoMethodParamCountIs(this.resortAutoRepairGetNetworkEntity, 1U))
            {
                return false;
            }

            uint localNetId = netId;
            IntPtr* args = stackalloc IntPtr[1];
            args[0] = (IntPtr)(&localNetId);
            if (!TryAuraInvoke(
                    this.resortAutoRepairGetNetworkEntity,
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

        private IntPtr TryUnboxResortAutoRepairValueArg(IntPtr boxed)
        {
            if (boxed == IntPtr.Zero
                || auraMonoObjectUnbox == null
                || !this.TryAuraMonoBoxedIsValueType(boxed))
            {
                return IntPtr.Zero;
            }

            return auraMonoObjectUnbox(boxed);
        }

        private unsafe bool TryResortAutoRepairEntityIsAlive(IntPtr unboxedEntity)
        {
            if (unboxedEntity == IntPtr.Zero
                || this.resortAutoRepairEntityIsAlive == IntPtr.Zero
                || !AuraMonoMethodParamCountIs(this.resortAutoRepairEntityIsAlive, 1U))
            {
                return false;
            }

            IntPtr* args = stackalloc IntPtr[1];
            args[0] = unboxedEntity;
            if (!TryAuraInvoke(
                    this.resortAutoRepairEntityIsAlive,
                    IntPtr.Zero,
                    (IntPtr)args,
                    out IntPtr boxed,
                    out _)
                || boxed == IntPtr.Zero
                || !this.TryUnboxMonoBoolean(boxed, out bool alive))
            {
                return false;
            }

            return alive;
        }

        private unsafe bool TryResortAutoRepairIsSimulationPlacedItem(IntPtr unboxedEntity)
        {
            if (unboxedEntity == IntPtr.Zero
                || this.resortAutoRepairIsSimulationPlacedItem == IntPtr.Zero
                || !AuraMonoMethodParamCountIs(this.resortAutoRepairIsSimulationPlacedItem, 1U))
            {
                return false;
            }

            IntPtr* args = stackalloc IntPtr[1];
            args[0] = unboxedEntity;
            if (!TryAuraInvoke(
                    this.resortAutoRepairIsSimulationPlacedItem,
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

        private unsafe bool TryResortAutoRepairIsCompleted(IntPtr unboxedEntity, long nowUnixSeconds)
        {
            return this.TryResortAutoRepairBuildEndFlag(
                this.resortAutoRepairIsCompleted, unboxedEntity, nowUnixSeconds);
        }

        private unsafe bool TryResortAutoRepairIsBuilding(IntPtr unboxedEntity, long nowUnixSeconds)
        {
            return this.TryResortAutoRepairBuildEndFlag(
                this.resortAutoRepairIsBuilding, unboxedEntity, nowUnixSeconds);
        }

        private unsafe bool TryResortAutoRepairBuildEndFlag(IntPtr method, IntPtr unboxedEntity, long nowUnixSeconds)
        {
            if (method == IntPtr.Zero
                || unboxedEntity == IntPtr.Zero
                || !AuraMonoMethodParamCountIs(method, 2U))
            {
                return false;
            }

            long localNow = nowUnixSeconds;
            IntPtr* args = stackalloc IntPtr[2];
            args[0] = unboxedEntity;
            args[1] = (IntPtr)(&localNow);
            if (!TryAuraInvoke(method, IntPtr.Zero, (IntPtr)args, out IntPtr boxed, out _)
                || boxed == IntPtr.Zero
                || !this.TryUnboxMonoBoolean(boxed, out bool flag))
            {
                return false;
            }

            return flag;
        }

        private unsafe bool TryResortAutoRepairEntityHas(IntPtr unboxedEntity, IntPtr hasMethod)
        {
            if (unboxedEntity == IntPtr.Zero
                || hasMethod == IntPtr.Zero
                || !AuraMonoMethodParamCountIs(hasMethod, 1U))
            {
                return false;
            }

            IntPtr* args = stackalloc IntPtr[1];
            args[0] = unboxedEntity;
            if (!TryAuraInvoke(hasMethod, IntPtr.Zero, (IntPtr)args, out IntPtr boxed, out _)
                || boxed == IntPtr.Zero
                || !this.TryUnboxMonoBoolean(boxed, out bool has))
            {
                return false;
            }

            return has;
        }

        private unsafe bool TryResortAutoRepairTryGetDurability(IntPtr unboxedEntity, out float value)
        {
            value = 0f;
            if (!this.TryResortAutoRepairTryGetComponent(
                    unboxedEntity, this.resortAutoRepairTryGetDurability, out IntPtr boxed)
                || boxed == IntPtr.Zero)
            {
                return false;
            }

            uint pin = AuraMonoPinNew(boxed);
            try
            {
                return pin != 0U && this.TryGetMonoSingleMember(boxed, "Value", out value);
            }
            finally
            {
                AuraMonoPinFree(pin);
            }
        }

        private unsafe bool TryResortAutoRepairIsSquirrelMaintain(IntPtr unboxedEntity)
        {
            if (!this.TryResortAutoRepairTryGetComponent(
                    unboxedEntity, this.resortAutoRepairTryGetMaintain, out IntPtr boxed)
                || boxed == IntPtr.Zero)
            {
                return false;
            }

            uint pin = AuraMonoPinNew(boxed);
            try
            {
                if (pin == 0U || !this.TryReadResortAutoRepairByteField(boxed, "SourceType", out int sourceType))
                {
                    return false;
                }

                return sourceType == ResortAutoRepairMaintainSourceSquirrel;
            }
            finally
            {
                AuraMonoPinFree(pin);
            }
        }

        private unsafe bool TryResortAutoRepairTryGetComponent(
            IntPtr unboxedEntity,
            IntPtr tryGetMethod,
            out IntPtr boxedComponent)
        {
            boxedComponent = IntPtr.Zero;
            if (unboxedEntity == IntPtr.Zero
                || tryGetMethod == IntPtr.Zero
                || !AuraMonoMethodParamCountIs(tryGetMethod, 2U))
            {
                return false;
            }

            int hasValue = 0;
            IntPtr* args = stackalloc IntPtr[2];
            args[0] = unboxedEntity;
            args[1] = (IntPtr)(&hasValue);
            if (!TryAuraInvoke(tryGetMethod, IntPtr.Zero, (IntPtr)args, out boxedComponent, out _)
                || hasValue == 0
                || boxedComponent == IntPtr.Zero)
            {
                boxedComponent = IntPtr.Zero;
                return false;
            }

            return true;
        }

        private unsafe bool TryReadResortAutoRepairByteField(IntPtr boxed, string fieldName, out int value)
        {
            value = 0;
            if (boxed == IntPtr.Zero
                || auraMonoObjectGetClass == null
                || auraMonoFieldGetValueObject == null
                || auraMonoObjectUnbox == null)
            {
                return false;
            }

            IntPtr classPtr = auraMonoObjectGetClass(boxed);
            IntPtr field = this.FindAuraMonoFieldOnHierarchy(classPtr, fieldName);
            if (field == IntPtr.Zero)
            {
                return false;
            }

            IntPtr boxedField = auraMonoFieldGetValueObject(this.auraMonoRootDomain, field, boxed);
            if (boxedField == IntPtr.Zero || !this.TryAuraMonoBoxedIsValueType(boxedField))
            {
                return false;
            }

            IntPtr raw = auraMonoObjectUnbox(boxedField);
            if (raw == IntPtr.Zero)
            {
                return false;
            }

            value = *(byte*)raw;
            return true;
        }

        private unsafe bool TryReadResortAutoRepairPutItem(int staticId, out int objectType, out float maxDurability)
        {
            objectType = 0;
            maxDurability = 0f;
            if (staticId <= 0
                || this.resortAutoRepairGetSimulationPutItem == IntPtr.Zero
                || !AuraMonoMethodParamCountIs(this.resortAutoRepairGetSimulationPutItem, 2U))
            {
                return false;
            }

            int localId = staticId;
            int needException = 0;
            IntPtr* args = stackalloc IntPtr[2];
            args[0] = (IntPtr)(&localId);
            args[1] = (IntPtr)(&needException);
            if (!TryAuraInvoke(
                    this.resortAutoRepairGetSimulationPutItem,
                    IntPtr.Zero,
                    (IntPtr)args,
                    out IntPtr rowObj,
                    out _)
                || rowObj == IntPtr.Zero)
            {
                return false;
            }

            uint pin = AuraMonoPinNew(rowObj);
            try
            {
                if (pin == 0U)
                {
                    return false;
                }

                if (!this.TryInvokeAuraMonoIntGetter(rowObj, this.resortAutoRepairObjectTypeGetter, out objectType))
                {
                    return false;
                }

                return this.TryGetMonoSingleMember(rowObj, "maxDurability", out maxDurability);
            }
            finally
            {
                AuraMonoPinFree(pin);
            }
        }

        private unsafe bool TryResortAutoRepairGetEffectiveMaxDurability(
            uint netId,
            float configMax,
            out float effectiveMax)
        {
            effectiveMax = 0f;
            if (this.resortAutoRepairGetEffectiveMaxDurability == IntPtr.Zero
                || !AuraMonoMethodParamCountIs(this.resortAutoRepairGetEffectiveMaxDurability, 2U))
            {
                return false;
            }

            uint localNetId = netId;
            float localMax = configMax;
            IntPtr* args = stackalloc IntPtr[2];
            args[0] = (IntPtr)(&localNetId);
            args[1] = (IntPtr)(&localMax);
            if (!TryAuraInvoke(
                    this.resortAutoRepairGetEffectiveMaxDurability,
                    IntPtr.Zero,
                    (IntPtr)args,
                    out IntPtr boxed,
                    out _)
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

            effectiveMax = *(float*)raw;
            return true;
        }

        private unsafe bool TryResortAutoRepairCheckInteractPermission(uint netId)
        {
            if (this.resortAutoRepairCheckInteractPermission == IntPtr.Zero
                || this.resortAutoRepairHomelandSystemClass == IntPtr.Zero
                || !AuraMonoMethodParamCountIs(this.resortAutoRepairCheckInteractPermission, 3U))
            {
                return false;
            }

            IntPtr instance = this.TryGetAuraMonoDataModuleInstance(this.resortAutoRepairHomelandSystemClass);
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

                int interactId = ResortAutoRepairInteractId;
                uint localNetId = netId;
                int ugcSkillId = 0;
                IntPtr* args = stackalloc IntPtr[3];
                args[0] = (IntPtr)(&interactId);
                args[1] = (IntPtr)(&localNetId);
                args[2] = (IntPtr)(&ugcSkillId);
                if (!TryAuraInvoke(
                        this.resortAutoRepairCheckInteractPermission,
                        instance,
                        (IntPtr)args,
                        out IntPtr boxed,
                        out _)
                    || boxed == IntPtr.Zero
                    || !this.TryUnboxMonoBoolean(boxed, out bool allowed))
                {
                    return false;
                }

                return allowed;
            }
            finally
            {
                AuraMonoPinFree(pin);
            }
        }

        private unsafe bool TryResortAutoRepairObjectMaintenanceState(uint netId)
        {
            if (this.resortAutoRepairTryGetMaintenanceState == IntPtr.Zero
                || this.resortAutoRepairSimulationSystemClass == IntPtr.Zero
                || !AuraMonoMethodParamCountIs(this.resortAutoRepairTryGetMaintenanceState, 2U))
            {
                return false;
            }

            IntPtr instance = this.TryGetAuraMonoDataModuleInstance(this.resortAutoRepairSimulationSystemClass);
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

                uint localNetId = netId;
                int maintaining = 0;
                IntPtr* args = stackalloc IntPtr[2];
                args[0] = (IntPtr)(&localNetId);
                args[1] = (IntPtr)(&maintaining);
                if (!TryAuraInvoke(
                        this.resortAutoRepairTryGetMaintenanceState,
                        instance,
                        (IntPtr)args,
                        out IntPtr boxed,
                        out _)
                    || boxed == IntPtr.Zero
                    || !this.TryUnboxMonoBoolean(boxed, out bool ok)
                    || !ok)
                {
                    return false;
                }

                return maintaining != 0;
            }
            finally
            {
                AuraMonoPinFree(pin);
            }
        }

        private unsafe bool TryResortAutoRepairHasReservedMaintenance(IntPtr targetEntityObj, uint targetNetId)
        {
            if (!this.TryResortAutoRepairEcsTryGetFilter(out IntPtr filterObj) || filterObj == IntPtr.Zero)
            {
                return false;
            }

            uint filterPin = AuraMonoPinNew(filterObj);
            try
            {
                if (filterPin == 0U
                    || this.resortAutoRepairFilterGetEntitiesCount == IntPtr.Zero
                    || this.resortAutoRepairFilterGetEntity == IntPtr.Zero
                    || !AuraMonoMethodParamCountIs(this.resortAutoRepairFilterGetEntitiesCount, 0U)
                    || !AuraMonoMethodParamCountIs(this.resortAutoRepairFilterGetEntity, 1U))
                {
                    return false;
                }

                if (!TryAuraInvoke(
                        this.resortAutoRepairFilterGetEntitiesCount,
                        filterObj,
                        IntPtr.Zero,
                        out IntPtr countBoxed,
                        out _)
                    || countBoxed == IntPtr.Zero
                    || !this.TryUnboxMonoInt32(countBoxed, out int count)
                    || count <= 0)
                {
                    return false;
                }

                IntPtr targetUnboxed = this.TryUnboxResortAutoRepairValueArg(targetEntityObj);
                int index = 0;
                IntPtr* indexArgs = stackalloc IntPtr[1];
                for (int i = 0; i < count; i++)
                {
                    index = i;
                    indexArgs[0] = (IntPtr)(&index);
                    if (!TryAuraInvoke(
                            this.resortAutoRepairFilterGetEntity,
                            filterObj,
                            (IntPtr)indexArgs,
                            out IntPtr assistantObj,
                            out _)
                        || assistantObj == IntPtr.Zero)
                    {
                        continue;
                    }

                    uint assistantPin = AuraMonoPinNew(assistantObj);
                    try
                    {
                        if (assistantPin == 0U)
                        {
                            continue;
                        }

                        IntPtr assistantUnboxed = this.TryUnboxResortAutoRepairValueArg(assistantObj);
                        if (assistantUnboxed == IntPtr.Zero
                            || !this.TryResortAutoRepairEntityIsAlive(assistantUnboxed))
                        {
                            continue;
                        }

                        if (!this.TryResortAutoRepairTryGetComponent(
                                assistantUnboxed,
                                this.resortAutoRepairTryGetAssistantTask,
                                out IntPtr taskObj)
                            || !this.TryResortAutoRepairTryGetComponent(
                                assistantUnboxed,
                                this.resortAutoRepairTryGetAssistantTarget,
                                out IntPtr targetPropObj))
                        {
                            continue;
                        }

                        uint taskPin = AuraMonoPinNew(taskObj);
                        uint propPin = AuraMonoPinNew(targetPropObj);
                        try
                        {
                            if (taskPin == 0U || propPin == 0U)
                            {
                                continue;
                            }

                            if (!this.TryReadResortAutoRepairByteField(taskObj, "Type", out int taskType)
                                || !this.TryReadResortAutoRepairByteField(taskObj, "Phase", out int taskPhase)
                                || taskType != ResortAutoRepairAssistantTypeMaintenance
                                || taskPhase != ResortAutoRepairAssistantPhaseReserved)
                            {
                                continue;
                            }

                            if (this.TryResortAutoRepairTargetPropertyMatches(
                                    targetPropObj, targetUnboxed, targetNetId))
                            {
                                return true;
                            }
                        }
                        finally
                        {
                            AuraMonoPinFree(propPin);
                            AuraMonoPinFree(taskPin);
                        }
                    }
                    finally
                    {
                        AuraMonoPinFree(assistantPin);
                    }
                }

                return false;
            }
            finally
            {
                AuraMonoPinFree(filterPin);
            }
        }

        private bool TryResortAutoRepairTargetPropertyMatches(
            IntPtr targetPropObj,
            IntPtr targetUnboxed,
            uint targetNetId)
        {
            if (targetPropObj == IntPtr.Zero
                || auraMonoObjectGetClass == null
                || auraMonoFieldGetValueObject == null)
            {
                return false;
            }

            IntPtr classPtr = auraMonoObjectGetClass(targetPropObj);
            IntPtr field = this.FindAuraMonoFieldOnHierarchy(classPtr, "Value");
            if (field == IntPtr.Zero)
            {
                return false;
            }

            IntPtr boxedRef = auraMonoFieldGetValueObject(this.auraMonoRootDomain, field, targetPropObj);
            if (boxedRef == IntPtr.Zero)
            {
                return false;
            }

            uint pin = AuraMonoPinNew(boxedRef);
            try
            {
                if (pin == 0U)
                {
                    return false;
                }

                if (this.resortAutoRepairNetworkEntityRefNetIdGetter != IntPtr.Zero
                    && this.TryInvokeAuraMonoUIntGetter(
                        boxedRef, this.resortAutoRepairNetworkEntityRefNetIdGetter, out uint refNetId)
                    && refNetId != 0U)
                {
                    return refNetId == targetNetId;
                }

                return this.TryResortAutoRepairNetworkRefEntityMatches(boxedRef, targetUnboxed, targetNetId);
            }
            finally
            {
                AuraMonoPinFree(pin);
            }
        }

        private unsafe bool TryResortAutoRepairNetworkRefEntityMatches(
            IntPtr boxedRef,
            IntPtr targetUnboxed,
            uint targetNetId)
        {
            if (boxedRef == IntPtr.Zero
                || this.resortAutoRepairNetworkEntityRefEntityGetter == IntPtr.Zero
                || this.resortAutoRepairEntityGetNetId == IntPtr.Zero
                || !AuraMonoMethodParamCountIs(this.resortAutoRepairNetworkEntityRefEntityGetter, 0U)
                || !AuraMonoMethodParamCountIs(this.resortAutoRepairEntityGetNetId, 1U))
            {
                return false;
            }

            if (!TryAuraInvoke(
                    this.resortAutoRepairNetworkEntityRefEntityGetter,
                    boxedRef,
                    IntPtr.Zero,
                    out IntPtr entityObj,
                    out _)
                || entityObj == IntPtr.Zero)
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

                IntPtr unboxed = this.TryUnboxResortAutoRepairValueArg(entityObj);
                if (unboxed == IntPtr.Zero)
                {
                    return false;
                }

                IntPtr* args = stackalloc IntPtr[1];
                args[0] = unboxed;
                if (!TryAuraInvoke(
                        this.resortAutoRepairEntityGetNetId,
                        IntPtr.Zero,
                        (IntPtr)args,
                        out IntPtr boxedNetId,
                        out _)
                    || boxedNetId == IntPtr.Zero
                    || !this.TryUnboxMonoUInt32(boxedNetId, out uint entityNetId)
                    || entityNetId == 0U)
                {
                    return false;
                }

                return entityNetId == targetNetId;
            }
            finally
            {
                AuraMonoPinFree(pin);
            }
        }

        // Same occupancy the detail panel prints as current/slots: a child
        // MetaPoint with OccupyNetId != 0. Children come from
        // EntityGetter.GetChildren; MetaPoint is an ECS struct, so
        // Entities.GetComponents<T> (ViewComponent) is the wrong query.
        private unsafe bool TryResortAutoRepairIsInUse(uint furnitureNetId)
        {
            if (furnitureNetId == 0U
                || this.resortAutoRepairTryGetMetaPoint == IntPtr.Zero
                || this.resortAutoRepairEntityGetWorld == IntPtr.Zero
                || this.resortAutoRepairWorldGetEntityGetter == IntPtr.Zero
                || this.resortAutoRepairGetChildren == IntPtr.Zero)
            {
                return true;
            }

            if (!this.TryResortAutoRepairGetNetworkEntity(furnitureNetId, out IntPtr furnitureObj)
                || furnitureObj == IntPtr.Zero)
            {
                return true;
            }

            uint furniturePin = AuraMonoPinNew(furnitureObj);
            try
            {
                if (furniturePin == 0U)
                {
                    return true;
                }

                IntPtr furnitureUnboxed = this.TryUnboxResortAutoRepairValueArg(furnitureObj);
                if (furnitureUnboxed == IntPtr.Zero
                    || !this.TryResortAutoRepairEntityIsAlive(furnitureUnboxed))
                {
                    return true;
                }

                if (!TryAuraInvoke(
                        this.resortAutoRepairEntityGetWorld,
                        furnitureUnboxed,
                        IntPtr.Zero,
                        out IntPtr worldObj,
                        out _)
                    || worldObj == IntPtr.Zero)
                {
                    return true;
                }

                uint worldPin = AuraMonoPinNew(worldObj);
                try
                {
                    if (worldPin == 0U
                        || !TryAuraInvoke(
                            this.resortAutoRepairWorldGetEntityGetter,
                            worldObj,
                            IntPtr.Zero,
                            out IntPtr getterObj,
                            out _)
                        || getterObj == IntPtr.Zero)
                    {
                        return true;
                    }

                    uint getterPin = AuraMonoPinNew(getterObj);
                    try
                    {
                        if (getterPin == 0U)
                        {
                            return true;
                        }

                        byte policy = 0;
                        IntPtr* childArgs = stackalloc IntPtr[2];
                        childArgs[0] = furnitureUnboxed;
                        childArgs[1] = (IntPtr)(&policy);
                        if (!TryAuraInvoke(
                                this.resortAutoRepairGetChildren,
                                getterObj,
                                (IntPtr)childArgs,
                                out IntPtr enumerableObj,
                                out _)
                            || enumerableObj == IntPtr.Zero)
                        {
                            return true;
                        }

                        uint enumerablePin = AuraMonoPinNew(enumerableObj);
                        try
                        {
                            if (enumerablePin == 0U
                                || !this.TryResortAutoRepairEnsureChildWalkMethods(enumerableObj))
                            {
                                return true;
                            }

                            IntPtr enumerableSelf = this.TryUnboxResortAutoRepairValueArg(enumerableObj);
                            if (enumerableSelf == IntPtr.Zero
                                || !TryAuraInvoke(
                                    this.resortAutoRepairEnumerableGetCount,
                                    enumerableSelf,
                                    IntPtr.Zero,
                                    out IntPtr countBoxed,
                                    out _)
                                || countBoxed == IntPtr.Zero
                                || !this.TryUnboxMonoInt32(countBoxed, out int childCount))
                            {
                                return true;
                            }

                            if (childCount <= 0)
                            {
                                return false;
                            }

                            if (childCount > 256)
                            {
                                return true;
                            }

                            if (!TryAuraInvoke(
                                    this.resortAutoRepairEnumerableGetEnumerator,
                                    enumerableSelf,
                                    IntPtr.Zero,
                                    out IntPtr enumeratorObj,
                                    out _)
                                || enumeratorObj == IntPtr.Zero)
                            {
                                return true;
                            }

                            uint enumeratorPin = AuraMonoPinNew(enumeratorObj);
                            try
                            {
                                if (enumeratorPin == 0U
                                    || !this.TryResortAutoRepairEnsureEnumeratorMethods(enumeratorObj))
                                {
                                    return true;
                                }

                                IntPtr enumeratorSelf = this.TryUnboxResortAutoRepairValueArg(enumeratorObj);
                                if (enumeratorSelf == IntPtr.Zero)
                                {
                                    return true;
                                }

                                int walked = 0;
                                while (walked < childCount && walked < 256)
                                {
                                    walked++;
                                    if (!TryAuraInvoke(
                                            this.resortAutoRepairEnumeratorMoveNext,
                                            enumeratorSelf,
                                            IntPtr.Zero,
                                            out IntPtr movedBoxed,
                                            out _)
                                        || movedBoxed == IntPtr.Zero
                                        || !this.TryUnboxMonoBoolean(movedBoxed, out bool hasNext))
                                    {
                                        return true;
                                    }

                                    if (!hasNext)
                                    {
                                        break;
                                    }

                                    if (!TryAuraInvoke(
                                            this.resortAutoRepairEnumeratorGetCurrent,
                                            enumeratorSelf,
                                            IntPtr.Zero,
                                            out IntPtr childObj,
                                            out _)
                                        || childObj == IntPtr.Zero)
                                    {
                                        continue;
                                    }

                                    uint childPin = AuraMonoPinNew(childObj);
                                    try
                                    {
                                        if (childPin == 0U)
                                        {
                                            return true;
                                        }

                                        IntPtr childUnboxed = this.TryUnboxResortAutoRepairValueArg(childObj);
                                        if (childUnboxed == IntPtr.Zero
                                            || !this.TryResortAutoRepairEntityIsAlive(childUnboxed)
                                            || !this.TryResortAutoRepairTryGetComponent(
                                                childUnboxed,
                                                this.resortAutoRepairTryGetMetaPoint,
                                                out IntPtr metaBoxed)
                                            || metaBoxed == IntPtr.Zero)
                                        {
                                            continue;
                                        }

                                        uint metaPin = AuraMonoPinNew(metaBoxed);
                                        try
                                        {
                                            if (metaPin == 0U
                                                || !this.TryGetMonoUInt32Member(
                                                    metaBoxed, "OccupyNetId", out uint occupyNetId))
                                            {
                                                return true;
                                            }

                                            if (occupyNetId != 0U)
                                            {
                                                return true;
                                            }
                                        }
                                        finally
                                        {
                                            AuraMonoPinFree(metaPin);
                                        }
                                    }
                                    finally
                                    {
                                        AuraMonoPinFree(childPin);
                                    }
                                }

                                return false;
                            }
                            finally
                            {
                                if (this.resortAutoRepairEnumeratorDispose != IntPtr.Zero)
                                {
                                    IntPtr enumeratorSelf = this.TryUnboxResortAutoRepairValueArg(enumeratorObj);
                                    if (enumeratorSelf != IntPtr.Zero)
                                    {
                                        TryAuraInvoke(
                                            this.resortAutoRepairEnumeratorDispose,
                                            enumeratorSelf,
                                            IntPtr.Zero,
                                            out _,
                                            out _);
                                    }
                                }

                                AuraMonoPinFree(enumeratorPin);
                            }
                        }
                        finally
                        {
                            AuraMonoPinFree(enumerablePin);
                        }
                    }
                    finally
                    {
                        AuraMonoPinFree(getterPin);
                    }
                }
                finally
                {
                    AuraMonoPinFree(worldPin);
                }
            }
            finally
            {
                AuraMonoPinFree(furniturePin);
            }
        }

        private bool TryResortAutoRepairEnsureChildWalkMethods(IntPtr enumerableObj)
        {
            if (this.resortAutoRepairEnumerableGetCount != IntPtr.Zero
                && this.resortAutoRepairEnumerableGetEnumerator != IntPtr.Zero)
            {
                return AuraMonoMethodParamCountIs(this.resortAutoRepairEnumerableGetCount, 0U)
                    && AuraMonoMethodParamCountIs(this.resortAutoRepairEnumerableGetEnumerator, 0U);
            }

            if (enumerableObj == IntPtr.Zero || auraMonoObjectGetClass == null)
            {
                return false;
            }

            IntPtr enumerableClass = auraMonoObjectGetClass(enumerableObj);
            if (enumerableClass == IntPtr.Zero)
            {
                return false;
            }

            this.resortAutoRepairEnumerableGetCount = this.FindAuraMonoMethodOnHierarchy(
                enumerableClass, "get_Count", 0);
            this.resortAutoRepairEnumerableGetEnumerator = this.FindAuraMonoMethodOnHierarchy(
                enumerableClass, "GetEnumerator", 0);
            return this.resortAutoRepairEnumerableGetCount != IntPtr.Zero
                && this.resortAutoRepairEnumerableGetEnumerator != IntPtr.Zero
                && AuraMonoMethodParamCountIs(this.resortAutoRepairEnumerableGetCount, 0U)
                && AuraMonoMethodParamCountIs(this.resortAutoRepairEnumerableGetEnumerator, 0U);
        }

        private bool TryResortAutoRepairEnsureEnumeratorMethods(IntPtr enumeratorObj)
        {
            if (this.resortAutoRepairEnumeratorMoveNext != IntPtr.Zero
                && this.resortAutoRepairEnumeratorGetCurrent != IntPtr.Zero
                && this.resortAutoRepairEnumeratorDispose != IntPtr.Zero)
            {
                return AuraMonoMethodParamCountIs(this.resortAutoRepairEnumeratorMoveNext, 0U)
                    && AuraMonoMethodParamCountIs(this.resortAutoRepairEnumeratorGetCurrent, 0U)
                    && AuraMonoMethodParamCountIs(this.resortAutoRepairEnumeratorDispose, 0U);
            }

            if (enumeratorObj == IntPtr.Zero || auraMonoObjectGetClass == null)
            {
                return false;
            }

            IntPtr enumeratorClass = auraMonoObjectGetClass(enumeratorObj);
            if (enumeratorClass == IntPtr.Zero)
            {
                return false;
            }

            this.resortAutoRepairEnumeratorMoveNext = this.FindAuraMonoMethodOnHierarchy(
                enumeratorClass, "MoveNext", 0);
            this.resortAutoRepairEnumeratorGetCurrent = this.FindAuraMonoMethodOnHierarchy(
                enumeratorClass, "get_Current", 0);
            this.resortAutoRepairEnumeratorDispose = this.FindAuraMonoMethodOnHierarchy(
                enumeratorClass, "Dispose", 0);
            return this.resortAutoRepairEnumeratorMoveNext != IntPtr.Zero
                && this.resortAutoRepairEnumeratorGetCurrent != IntPtr.Zero
                && this.resortAutoRepairEnumeratorDispose != IntPtr.Zero
                && AuraMonoMethodParamCountIs(this.resortAutoRepairEnumeratorMoveNext, 0U)
                && AuraMonoMethodParamCountIs(this.resortAutoRepairEnumeratorGetCurrent, 0U)
                && AuraMonoMethodParamCountIs(this.resortAutoRepairEnumeratorDispose, 0U);
        }
    }
}
