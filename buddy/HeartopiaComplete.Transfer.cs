using HarmonyLib;
using Il2CppInterop.Runtime;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using Il2CppInterop.Runtime.Runtime;
using MonoMod.RuntimeDetour;
using System;
using System.IO;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Text;
using System.Xml;
using System.Xml.Serialization;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

using UnityObject = UnityEngine.Object;
using Il2CppType = Il2CppSystem.Type;
using Il2CppFieldInfo = Il2CppSystem.Reflection.FieldInfo;
using Il2CppMethodInfo = Il2CppSystem.Reflection.MethodInfo;
using Il2CppPropertyInfo = Il2CppSystem.Reflection.PropertyInfo;
using Il2CppBindingFlags = Il2CppSystem.Reflection.BindingFlags;
using Il2CppObject = Il2CppSystem.Object;
using Object = UnityEngine.Object;


namespace HeartopiaMod
{
    public partial class HeartopiaComplete
    {
        // One-shot warehouse tab unlock. Caller retries while this returns false (bag still
        // Opening, or the tab widget was not readable yet). True means applied, or there is
        // nothing left to do (feature off, give-up, view already Closing/Closed).
        internal unsafe bool ModTryEnableWarehouseTabViaMono(bool itemSelected)
        {
            if (!this.warehouseBypassEnabled || this.warehouseMonoTabGiveUp)
            {
                return true;
            }

            if (!this.EnsureAuraMonoApiReady() || !this.AttachAuraMonoThread() || auraMonoRuntimeInvoke == null)
            {
                return false;
            }

            if (!this.ModTryResolveAuraMonoBagPanel(out IntPtr bagPanelObj) || bagPanelObj == IntPtr.Zero)
            {
                return false;
            }

            uint pin = AuraMonoPinNew(bagPanelObj);
            try
            {
                if (pin != 0U)
                {
                    IntPtr pinnedPanel = AuraMonoPinTarget(pin);
                    if (pinnedPanel != IntPtr.Zero)
                    {
                        bagPanelObj = pinnedPanel;
                    }
                }

                if (this.ModTryAuraMonoReadBagPanelLifeCycle(bagPanelObj, out int lifeCycle))
                {
                    // InitPanel locks the tab during Opening. Do not write over it until Opened.
                    if (lifeCycle == BagPanelLifeCycleOpening)
                    {
                        return false;
                    }

                    if (lifeCycle != BagPanelLifeCycleOpened)
                    {
                        return true;
                    }
                }

                return this.ModApplyWarehouseTabUnlock(bagPanelObj, itemSelected);
            }
            finally
            {
                AuraMonoPinFree(pin);
            }
        }

        private unsafe bool ModApplyWarehouseTabUnlock(IntPtr bagPanelObj, bool itemSelected)
        {
            try
            {
                if (!this.TryInvokeAuraMonoZeroArg(bagPanelObj, out IntPtr nodesObj, "get_nodes") || nodesObj == IntPtr.Zero)
                {
                    return false;
                }

                if (!this.TryReadAuraMonoObjectField(nodesObj, out IntPtr tabBarObj, "tabBar_widget") || tabBarObj == IntPtr.Zero)
                {
                    return false;
                }

                IntPtr tabBarClass = auraMonoObjectGetClass(tabBarObj);
                IntPtr getChildAt = this.FindAuraMonoMethodOnHierarchy(tabBarClass, "GetChildAt", 1);
                if (getChildAt == IntPtr.Zero)
                {
                    return false;
                }

                int warehouseIndex = 1;
                IntPtr exc = IntPtr.Zero;
                IntPtr* childArgs = stackalloc IntPtr[1];
                childArgs[0] = (IntPtr)(&warehouseIndex);
                IntPtr tabWidgetObj = auraMonoRuntimeInvoke(getChildAt, tabBarObj, (IntPtr)childArgs, ref exc);
                if (exc != IntPtr.Zero || tabWidgetObj == IntPtr.Zero)
                {
                    return false;
                }

                uint tabPin = AuraMonoPinNew(tabWidgetObj);
                try
                {
                if (tabPin != 0U)
                {
                    IntPtr pinnedTab = AuraMonoPinTarget(tabPin);
                    if (pinnedTab != IntPtr.Zero)
                    {
                        tabWidgetObj = pinnedTab;
                    }
                }

                IntPtr tabWidgetClass = auraMonoObjectGetClass(tabWidgetObj);
                IntPtr setInteractable = this.FindAuraMonoMethodOnHierarchy(tabWidgetClass, "SetInteractable", 1);
                if (setInteractable == IntPtr.Zero)
                {
                    return false;
                }

                int interactable = 1;
                exc = IntPtr.Zero;
                IntPtr* interactArgs = stackalloc IntPtr[1];
                interactArgs[0] = (IntPtr)(&interactable);
                auraMonoRuntimeInvoke(setInteractable, tabWidgetObj, (IntPtr)interactArgs, ref exc);
                if (exc != IntPtr.Zero)
                {
                    return false;
                }

                // InitPanel runs before the homeland spoof window opens and hides the warehouse
                // tab's unselected-state icon away from home; with ban@btn also hidden the tab
                // renders as an empty pill while the backpack tab is selected. Tab cells live
                // under the TabBarWidget's tab@list Content (not as direct children of tabBar@w),
                // so mirror the game's own chain on the TabWidget we already resolved:
                // GetChildAt(1).nodes.unselected_img.gameObject.SetActive(true).
                if (this.TryInvokeAuraMonoZeroArg(tabWidgetObj, out IntPtr tabNodesObj, "get_nodes") && tabNodesObj != IntPtr.Zero
                    && this.TryReadAuraMonoObjectField(tabNodesObj, out IntPtr unselectedImgObj, "unselected_img") && unselectedImgObj != IntPtr.Zero
                    && this.TryReadAuraMonoObjectField(unselectedImgObj, out IntPtr unselectedIconGo, "gameObject") && unselectedIconGo != IntPtr.Zero)
                {
                    IntPtr iconGoClass = auraMonoObjectGetClass(unselectedIconGo);
                    IntPtr setActiveMethod = iconGoClass != IntPtr.Zero ? this.FindAuraMonoMethodOnHierarchy(iconGoClass, "SetActive", 1) : IntPtr.Zero;
                    if (setActiveMethod != IntPtr.Zero)
                    {
                        int iconActive = 1;
                        exc = IntPtr.Zero;
                        IntPtr* iconArgs = stackalloc IntPtr[1];
                        iconArgs[0] = (IntPtr)(&iconActive);
                        auraMonoRuntimeInvoke(setActiveMethod, unselectedIconGo, (IntPtr)iconArgs, ref exc);
                        if (exc == IntPtr.Zero && !this.warehouseMonoTabIconLogged)
                        {
                            this.warehouseMonoTabIconLogged = true;
                            ModLogger.Msg("[WarehouseBypass] Warehouse tab unselected icon re-shown (unselected_img.gameObject.SetActive(true)).");
                        }
                    }
                }

                if (!this.warehouseMonoTabUnlockedLogged)
                {
                    this.warehouseMonoTabUnlockedLogged = true;
                    WarehouseBypassFeature.LogMonoTabUnlockOnce(
                        "[WarehouseBypass] Mono tab unlock OK — TabWidget.SetInteractable(true) on warehouse tab.");
                }

                // BagPanelLogic.OnStart caches ViewData.inHomeland from IsPlayerInHomeLand while
                // the bag is still Opening, before the homeland spoof turns on. Rewrite that
                // cache and refresh so the first single click reads true and shows the Store bar.
                if (!this.ModRewriteBagPanelHomelandCache(bagPanelObj))
                {
                    return false;
                }

                if (itemSelected)
                {
                    IntPtr bagPanelClass = auraMonoObjectGetClass(bagPanelObj);
                    IntPtr setBtnFrame = bagPanelClass != IntPtr.Zero ? this.FindAuraMonoMethodOnHierarchy(bagPanelClass, "SetBtnFrame", 1) : IntPtr.Zero;
                    if (setBtnFrame != IntPtr.Zero)
                    {
                        int frame = 1;
                        exc = IntPtr.Zero;
                        IntPtr* frameArgs = stackalloc IntPtr[1];
                        frameArgs[0] = (IntPtr)(&frame);
                        auraMonoRuntimeInvoke(setBtnFrame, bagPanelObj, (IntPtr)frameArgs, ref exc);
                        if (exc == IntPtr.Zero && !this.warehouseMonoMoveButtonLogged)
                        {
                            this.warehouseMonoMoveButtonLogged = true;
                            ModLogger.Msg("[WarehouseBypass] SetBtnFrame(1) — Store/Carry for selected item.");
                        }
                    }
                }

                return true;
                }
                finally
                {
                    AuraMonoPinFree(tabPin);
                }
            }
            catch (Exception ex)
            {
                this.warehouseMonoTabGiveUp = true;
                ModLogger.Msg("[WarehouseBypass] Mono tab unlock failed: " + ex.Message);
                return true;
            }
        }

        // Pin ViewData, write inHomeland true, then RefreshConditions so ban@btn / warehouse tab
        // follow the rewritten cache. Returns false while ViewData is not readable yet.
        private unsafe bool ModRewriteBagPanelHomelandCache(IntPtr bagPanelObj)
        {
            if (bagPanelObj == IntPtr.Zero
                || auraMonoFieldSetValue == null
                || auraMonoObjectGetClass == null
                || auraMonoRuntimeInvoke == null)
            {
                return false;
            }

            if (!this.TryInvokeAuraMonoZeroArg(bagPanelObj, out IntPtr viewDataObj, "get_ViewData")
                || viewDataObj == IntPtr.Zero)
            {
                return false;
            }

            uint viewDataPin = AuraMonoPinNew(viewDataObj);
            try
            {
                if (viewDataPin != 0U)
                {
                    IntPtr pinnedViewData = AuraMonoPinTarget(viewDataPin);
                    if (pinnedViewData != IntPtr.Zero)
                    {
                        viewDataObj = pinnedViewData;
                    }
                }

                IntPtr viewDataClass = this.FindAuraMonoClassByFullName("XDTGame.UI.Panel.BagPanelViewData");
                if (viewDataClass == IntPtr.Zero)
                {
                    viewDataClass = auraMonoObjectGetClass(viewDataObj);
                }

                IntPtr inHomelandField = viewDataClass != IntPtr.Zero
                    ? this.FindAuraMonoFieldOnHierarchy(viewDataClass, "inHomeland")
                    : IntPtr.Zero;
                if (inHomelandField == IntPtr.Zero)
                {
                    return false;
                }

                bool inHomeland = true;
                auraMonoFieldSetValue(viewDataObj, inHomelandField, (IntPtr)(&inHomeland));

                IntPtr bagPanelClass = auraMonoObjectGetClass(bagPanelObj);
                IntPtr refreshConditions = bagPanelClass != IntPtr.Zero
                    ? this.FindAuraMonoMethodOnHierarchy(bagPanelClass, "RefreshConditions", 0)
                    : IntPtr.Zero;
                if (refreshConditions == IntPtr.Zero)
                {
                    return false;
                }

                IntPtr exc = IntPtr.Zero;
                auraMonoRuntimeInvoke(refreshConditions, bagPanelObj, IntPtr.Zero, ref exc);
                return exc == IntPtr.Zero;
            }
            finally
            {
                AuraMonoPinFree(viewDataPin);
            }
        }

        internal void ModWarehouseOnBagClosed()
        {
            warehouseHomelandSpoofActive = false;
            this.warehouseMonoMoveButtonLogged = false;
            this.warehouseMonoTabIconLogged = false;
            ModInvalidateUnityBagPanelCache();
            WarehouseBypassFeature.ResetWarehouseBagSession();
        }

        // --- Scoped homeland spoof (full bag/warehouse page away from home) ---
        // BagPanel gates multi-select, the multipleChoose panel (move_mult/cancel_mult/full-stack
        // toggle, btnFrame frame 2) and the single-item move button on GameplayApi.IsPlayerInHomeLand().
        // BackPackSystem.MultiSelectItem / MoveMultiBackpackItems have no such gate and the server
        // accepts MoveBatchBackpackItems from anywhere (the mod's transfer feature relies on that),
        // so spoofing this one client check while the bag is open unlocks the whole native page.
        // The detour is installed lazily only while Warehouse Anywhere is enabled; its body is
        // allocation- and IO-free (PrivacyBlock pattern): read a static flag, else pure trampoline
        // forward, so world-change teardown calls are as safe as vanilla.
        private static readonly string[] WarehouseHomelandImageNames =
        {
            "XDTLevelAndEntity", "XDTLevelAndEntity.dll",
            "Client", "Client.dll",
            "Assembly-CSharp", "Assembly-CSharp.dll"
        };

        // True only while Warehouse Anywhere is on and the bag is Opened and visible.
        // Set from the panel-event drain, cleared on close, hide, toggle, and world unload.
        internal static volatile bool warehouseHomelandSpoofActive;

        private static NativeDetour warehouseHomelandDetour;
        private static WarehouseHomelandHookDelegate warehouseHomelandHookKeepAlive;
        private static WarehouseHomelandHookDelegate warehouseHomelandTrampoline;
        private bool warehouseHomelandHookTried;
        private float warehouseHomelandNextHookAttemptAt = -999f;

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate byte WarehouseHomelandHookDelegate();

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate IntPtr WarehouseHomelandCompileMethodDelegate(IntPtr method);

        internal bool WarehouseHomelandHookInstalled => warehouseHomelandTrampoline != null;

        private const string WarehouseHomelandWorldReadyCallbackName = "WarehouseBypassHomelandHook";

        // World-ready wrapper (LoadingClosedEvent): the install pass needs the XDTLevelAndEntity
        // image, which only exists once a world is up. Returns true when there is nothing left to
        // install, so the gate stops calling it.
        private bool TryWarehouseHomelandHookWorldReadyInstall()
        {
            if (warehouseHomelandTrampoline != null || this.warehouseHomelandHookTried)
            {
                return true;
            }

            this.warehouseHomelandNextHookAttemptAt = -999f;
            this.EnsureWarehouseHomelandHook();
            return warehouseHomelandTrampoline != null || this.warehouseHomelandHookTried;
        }

        internal void EnsureWarehouseHomelandHook()
        {
            if (warehouseHomelandTrampoline != null || this.warehouseHomelandHookTried)
            {
                return;
            }

            this.RegisterWorldReadyCallback(WarehouseHomelandWorldReadyCallbackName, this.TryWarehouseHomelandHookWorldReadyInstall);

            // Before the world exists the GameplayApi lookup below can only fail — the 5 s retry
            // used to spin against the login screen for as long as the user sat there.
            if (!this.IsWorldReady)
            {
                return;
            }

            if (Time.unscaledTime < this.warehouseHomelandNextHookAttemptAt)
            {
                return;
            }

            this.warehouseHomelandNextHookAttemptAt = Time.unscaledTime + 5f;

            try
            {
                if (!this.EnsureAuraMonoApiReady() || !this.AttachAuraMonoThread())
                {
                    return;
                }

                IntPtr monoModule = this.GetAuraMonoModuleHandle();
                WarehouseHomelandCompileMethodDelegate compile = monoModule != IntPtr.Zero
                    ? this.GetAuraMonoExport<WarehouseHomelandCompileMethodDelegate>(monoModule, "mono_compile_method")
                    : null;
                if (compile == null)
                {
                    this.warehouseHomelandHookTried = true;
                    ModLogger.Msg("[WarehouseBypass] mono_compile_method unavailable — homeland spoof off (tab-only bypass stays).");
                    return;
                }

                IntPtr cls = this.FindAuraMonoClassInImages("XDTLevelAndEntity.GameplaySystem", "GameplayApi", WarehouseHomelandImageNames);
                if (cls == IntPtr.Zero)
                {
                    cls = this.FindAuraMonoClassByFullName("XDTLevelAndEntity.GameplaySystem.GameplayApi");
                }

                if (cls == IntPtr.Zero)
                {
                    // Image not loaded yet (main menu) — retry on the 5s cadence.
                    return;
                }

                IntPtr method = this.FindAuraMonoMethodOnHierarchy(cls, "IsPlayerInHomeLand", 0);
                if (method == IntPtr.Zero)
                {
                    this.warehouseHomelandHookTried = true;
                    ModLogger.Msg("[WarehouseBypass] GameplayApi.IsPlayerInHomeLand() not found — homeland spoof off (tab-only bypass stays).");
                    return;
                }

                IntPtr nativePtr = compile(method);
                if (nativePtr == IntPtr.Zero)
                {
                    return;
                }

                this.warehouseHomelandHookTried = true;
                warehouseHomelandHookKeepAlive = WarehouseHomelandDetourBody;
                warehouseHomelandDetour = new NativeDetour(nativePtr, warehouseHomelandHookKeepAlive);
                warehouseHomelandTrampoline = warehouseHomelandDetour.GenerateTrampoline<WarehouseHomelandHookDelegate>();
                if (warehouseHomelandTrampoline == null)
                {
                    try { warehouseHomelandDetour?.Undo(); } catch { }
                    warehouseHomelandDetour = null;
                    warehouseHomelandHookKeepAlive = null;
                    ModLogger.Msg("[WarehouseBypass] trampoline unavailable for IsPlayerInHomeLand; detour reverted (tab-only bypass stays).");
                    return;
                }

                ModLogger.Msg("[WarehouseBypass] Hooked GameplayApi.IsPlayerInHomeLand @0x" + nativePtr.ToInt64().ToString("X")
                    + " — full page (multi-select, full-stack panel, move) active while bag is open.");
            }
            catch (Exception ex)
            {
                this.warehouseHomelandHookTried = true;
                ModLogger.Msg("[WarehouseBypass] homeland hook install failed: " + ex.Message);
            }
        }

        // Reverse-pinvoke body called from mono-compiled game code, including during world-change
        // teardown. Keep it allocation- and IO-free: read one static flag or forward via trampoline.
        private static byte WarehouseHomelandDetourBody()
        {
            if (warehouseHomelandSpoofActive)
            {
                return 1;
            }

            WarehouseHomelandHookDelegate trampoline = warehouseHomelandTrampoline;
            return trampoline != null ? trampoline() : (byte)0;
        }

        internal enum WarehouseBagSessionProbe
        {
            Unavailable = 0,
            NotOpen = 1,
            Opening = 2,
            OpenHidden = 3,
            OpenVisible = 4
        }

        // GetView returns null for Closing and Closed, and still returns the view during Opening.
        // OpenVisible is the only state that turns the homeland spoof on.
        internal unsafe WarehouseBagSessionProbe ModProbeWarehouseBagSession()
        {
            if (!this.ModTryGetAuraMonoBagView(out IntPtr bagPanelObj, out bool lookupFailed))
            {
                return lookupFailed
                    ? WarehouseBagSessionProbe.Unavailable
                    : WarehouseBagSessionProbe.NotOpen;
            }

            uint pin = AuraMonoPinNew(bagPanelObj);
            try
            {
                if (pin != 0U)
                {
                    IntPtr pinnedPanel = AuraMonoPinTarget(pin);
                    if (pinnedPanel != IntPtr.Zero)
                    {
                        bagPanelObj = pinnedPanel;
                    }
                }

                if (!this.ModTryAuraMonoReadBagPanelLifeCycle(bagPanelObj, out int lifeCycle))
                {
                    return WarehouseBagSessionProbe.Unavailable;
                }

                if (lifeCycle == BagPanelLifeCycleOpening)
                {
                    return WarehouseBagSessionProbe.Opening;
                }

                if (lifeCycle != BagPanelLifeCycleOpened)
                {
                    return WarehouseBagSessionProbe.NotOpen;
                }

                if (!this.ModTryAuraMonoBagPanelUiIsVisible(bagPanelObj))
                {
                    return WarehouseBagSessionProbe.OpenHidden;
                }

                return WarehouseBagSessionProbe.OpenVisible;
            }
            finally
            {
                AuraMonoPinFree(pin);
            }
        }

        private bool TrySendTransferBatch(Dictionary<uint, int> netIdToCounts, int sourceStorageType, out string error)
        {
            error = string.Empty;
            if (netIdToCounts == null || netIdToCounts.Count == 0)
            {
                error = "Nothing selected";
                return false;
            }

            if (netIdToCounts.Count > TransferBatchMaxCount)
            {
                error = "Too many stacks (max " + TransferBatchMaxCount + ")";
                return false;
            }

            int targetStorageType = this.GetTransferTargetStorageType(sourceStorageType);
            bool sent = this.TryInvokeMoveBatchBackpackItemsAuraMono(netIdToCounts, targetStorageType);
            if (!sent)
            {
                error = "MoveBatchBackpackItems unavailable";
                return false;
            }

            string destLabel = targetStorageType == 2 ? "Warehouse" : "Bag";
            ModLogger.Msg("[TRANSFER] Sent " + netIdToCounts.Count + " stack(s) to " + destLabel + " (targetStorageType=" + targetStorageType + ")");
            return true;
        }

        // Shared chunk loop for the feature "move X from warehouse" buttons (snow / sand / pumpkin
        // tabs): warehouse (EStorageType.Warehouse == 2) -> backpack, batches capped at
        // TransferBatchMaxCount. Same fail-fast semantics as TryMoveSnowballsWarehouseToBackpack:
        // the first failed chunk aborts and the error names how many stacks went out before it.
        private bool TrySendWarehouseStacksToBagChunked(
            Dictionary<uint, int> netIdToCounts,
            out int movedStacks,
            out int movedQty,
            out string error)
        {
            movedStacks = 0;
            movedQty = 0;
            error = string.Empty;
            if (netIdToCounts == null || netIdToCounts.Count == 0)
            {
                error = "Nothing to move";
                return false;
            }

            List<uint> keys = new List<uint>(netIdToCounts.Keys);
            for (int offset = 0; offset < keys.Count; offset += TransferBatchMaxCount)
            {
                Dictionary<uint, int> chunk = new Dictionary<uint, int>();
                int end = Math.Min(keys.Count, offset + TransferBatchMaxCount);
                for (int i = offset; i < end; i++)
                {
                    uint netId = keys[i];
                    chunk[netId] = netIdToCounts[netId];
                }

                if (!this.TrySendTransferBatch(chunk, 2, out error))
                {
                    if (string.IsNullOrEmpty(error))
                    {
                        error = "MoveBatchBackpackItems failed";
                    }
                    else if (movedStacks > 0)
                    {
                        error += " (after " + movedStacks + " stack(s))";
                    }

                    return false;
                }

                movedStacks += chunk.Count;
                foreach (int qty in chunk.Values)
                {
                    movedQty += qty;
                }
            }

            return true;
        }

        private Dictionary<uint, int> BuildTransferItemMapForSend(out string error)
        {
            error = string.Empty;
            Dictionary<uint, int> map = new Dictionary<uint, int>();
            int sourceStorageType = this.GetTransferScanStorageType();

            if (this.transferBatch.Count > 0)
            {
                foreach (KeyValuePair<uint, int> pair in this.transferBatch)
                {
                    if (pair.Key == 0U || pair.Value <= 0)
                    {
                        continue;
                    }

                    if (!this.TryGetTransferStackCount(pair.Key, out int maxCount, out bool isLocked) || isLocked)
                    {
                        continue;
                    }

                    int qty = Mathf.Clamp(pair.Value, 1, maxCount);
                    map[pair.Key] = qty;
                }
            }
            else
            {
                TransferItemEntry selected = this.GetSelectedTransferItemEntry();
                if (selected == null || selected.NetId == 0U)
                {
                    error = "Select an item first";
                    return null;
                }

                if (selected.IsLocked)
                {
                    error = "Selected item is locked";
                    return null;
                }

                int qty = Mathf.Clamp(this.transferQty, 1, Math.Max(1, selected.Count));
                map[selected.NetId] = qty;
            }

            if (map.Count == 0)
            {
                error = "No transferable stacks";
                return null;
            }

            if (map.Count > TransferBatchMaxCount)
            {
                error = "Too many stacks (max " + TransferBatchMaxCount + ")";
                return null;
            }

            return map;
        }

        private bool TryGetTransferStackCount(uint netId, out int count, out bool isLocked)
        {
            count = 0;
            isLocked = false;
            if (this.transferItems == null)
            {
                return false;
            }

            for (int i = 0; i < this.transferItems.Count; i++)
            {
                TransferItemEntry entry = this.transferItems[i];
                if (entry != null && entry.NetId == netId)
                {
                    count = Math.Max(1, entry.Count);
                    isLocked = entry.IsLocked;
                    return true;
                }
            }

            return false;
        }

        private void ExecuteTransferItems()
        {
            Dictionary<uint, int> map = this.BuildTransferItemMapForSend(out string error);
            if (map == null)
            {
                this.transferStatus = error;
                this.AddMenuNotification(error, new Color(1f, 0.55f, 0.55f));
                return;
            }

            if (map.Count > TransferBatchMaxCount)
            {
                this.ExecuteTransferItemsChunked();
                return;
            }

            int sourceStorageType = this.GetTransferScanStorageType();
            if (!this.TrySendTransferBatch(map, sourceStorageType, out error))
            {
                this.transferStatus = error;
                this.AddMenuNotification(error, new Color(1f, 0.55f, 0.55f));
                return;
            }

            string dest = this.GetTransferTargetStorageType(sourceStorageType) == 2 ? "Warehouse" : "Bag";
            int totalQty = 0;
            foreach (int qty in map.Values)
            {
                totalQty += qty;
            }

            string successMessage = "Sent " + map.Count + " stack(s), qty " + totalQty + " -> " + dest;
            this.transferStatus = successMessage;
            this.AddMenuNotification(successMessage, new Color(0.45f, 1f, 0.55f));
            this.FinalizeTransferSend(map, successMessage);
        }

        private void ExecuteTransferItemsChunked()
        {
            Dictionary<uint, int> fullMap = this.BuildTransferItemMapForSend(out string error);
            if (fullMap == null)
            {
                this.transferStatus = error;
                this.AddMenuNotification(error, new Color(1f, 0.55f, 0.55f));
                return;
            }

            int sourceStorageType = this.GetTransferScanStorageType();
            List<uint> keys = new List<uint>(fullMap.Keys);
            int sentStacks = 0;
            int sentQty = 0;
            for (int offset = 0; offset < keys.Count; offset += TransferBatchMaxCount)
            {
                Dictionary<uint, int> chunk = new Dictionary<uint, int>();
                int end = Math.Min(keys.Count, offset + TransferBatchMaxCount);
                for (int i = offset; i < end; i++)
                {
                    uint netId = keys[i];
                    chunk[netId] = fullMap[netId];
                }

                if (!this.TrySendTransferBatch(chunk, sourceStorageType, out error))
                {
                    this.transferStatus = error + " (after " + sentStacks + " stack(s))";
                    this.AddMenuNotification(this.transferStatus, new Color(1f, 0.75f, 0.45f));
                    return;
                }

                sentStacks += chunk.Count;
                foreach (int qty in chunk.Values)
                {
                    sentQty += qty;
                }
            }

            string dest = this.GetTransferTargetStorageType(sourceStorageType) == 2 ? "Warehouse" : "Bag";
            string successMessage = "Sent " + sentStacks + " stack(s), qty " + sentQty + " -> " + dest;
            this.transferStatus = successMessage;
            this.AddMenuNotification(successMessage, new Color(0.45f, 1f, 0.55f));
            this.FinalizeTransferSend(fullMap, successMessage);
        }

        private void FinalizeTransferSend(Dictionary<uint, int> sentMap, string statusMessage)
        {
            this.ApplyOptimisticTransferToItemList(sentMap);
            this.transferBatch.Clear();
            this.transferStatus = statusMessage;
            this.ScheduleTransferListRescan();
        }

        private void ApplyOptimisticTransferToItemList(Dictionary<uint, int> sentMap)
        {
            if (this.transferItems == null || sentMap == null || sentMap.Count == 0)
            {
                return;
            }

            uint? selectedNetId = null;
            if (this.selectedTransferIndex >= 0 && this.selectedTransferIndex < this.transferItems.Count)
            {
                TransferItemEntry selected = this.transferItems[this.selectedTransferIndex];
                if (selected != null && selected.NetId != 0U)
                {
                    selectedNetId = selected.NetId;
                }
            }

            for (int i = this.transferItems.Count - 1; i >= 0; i--)
            {
                TransferItemEntry entry = this.transferItems[i];
                if (entry == null || !sentMap.TryGetValue(entry.NetId, out int sentQty) || sentQty <= 0)
                {
                    continue;
                }

                entry.Count -= sentQty;
                if (entry.Count <= 0)
                {
                    this.transferItems.RemoveAt(i);
                    this.transferBatch.Remove(entry.NetId);
                }
                else if (this.transferBatch.TryGetValue(entry.NetId, out int batchQty))
                {
                    this.transferBatch[entry.NetId] = Mathf.Min(batchQty, entry.Count);
                }
            }

            this.selectedTransferIndex = -1;
            if (selectedNetId.HasValue)
            {
                for (int i = 0; i < this.transferItems.Count; i++)
                {
                    TransferItemEntry entry = this.transferItems[i];
                    if (entry != null && entry.NetId == selectedNetId.Value)
                    {
                        this.selectedTransferIndex = i;
                        this.transferQty = Mathf.Clamp(this.transferQty, 1, Math.Max(1, entry.Count));
                        break;
                    }
                }
            }
        }

        private void ScheduleTransferListRescan()
        {
            this.transferPendingRescanAt = Time.unscaledTime + 0.35f;
            this.transferPendingRescanRetries = 6;
        }

        private void ProcessPendingTransferListRescan()
        {
            if (this.transferPendingRescanRetries <= 0)
            {
                return;
            }

            // Phase 5: "user is looking at Bag / Warehouse" is the UGUI shell's tab now (the
            // IMGUI menu/tab gate is retired). Same cancel-when-hidden behavior.
            if (!this.IsUguiShellBagWarehouseTabActive())
            {
                this.transferPendingRescanRetries = 0;
                return;
            }

            if (Time.unscaledTime < this.transferPendingRescanAt)
            {
                return;
            }

            string statusMessage = this.transferStatus;
            this.transferItems = this.ScanTransferItems(updateStatus: false);
            this.transferStatus = statusMessage;
            this.transferPendingRescanRetries--;
            this.transferPendingRescanAt = Time.unscaledTime + 0.3f;
        }

        private int GetTransferScanStorageType()
        {
            return Mathf.Clamp(this.transferScanSource, 0, 1) == 1 ? 2 : 1;
        }

        private string GetTransferScanSourceLabel()
        {
            return this.transferScanSourceLabels[Mathf.Clamp(this.transferScanSource, 0, this.transferScanSourceLabels.Length - 1)];
        }

        private int GetTransferTargetStorageType(int sourceStorageType)
        {
            return sourceStorageType == 1 ? 2 : 1;
        }

        private List<TransferItemEntry> ScanTransferItems(bool updateStatus = true)
        {
            try
            {
                List<TransferItemEntry> items = new List<TransferItemEntry>();
                int inspected = 0;
                this.CollectTransferItemEntriesMono(items, ref inspected);
                items.Sort((a, b) => string.Compare(a.DisplayName, b.DisplayName, StringComparison.OrdinalIgnoreCase));
                if (updateStatus)
                {
                    this.transferStatus = items.Count > 0
                        ? (this.GetTransferScanSourceLabel() + ": " + items.Count + " stack(s), inspected=" + inspected)
                        : ("No items in " + this.GetTransferScanSourceLabel().ToLowerInvariant());
                }
                ModLogger.Msg("[TRANSFER] Scan " + this.GetTransferScanSourceLabel() + " found " + items.Count + " stack(s), inspected=" + inspected);
                return items;
            }
            catch (Exception ex)
            {
                if (updateStatus)
                {
                    this.transferStatus = "Scan failed: " + ex.Message;
                }
                ModLogger.Msg("[TRANSFER] Scan exception: " + ex.GetType().Name + ": " + ex.Message);
                return new List<TransferItemEntry>();
            }
        }

        private void CollectTransferItemEntriesMono(List<TransferItemEntry> items, ref int inspected)
        {
            this.CollectTransferItemEntriesMono(items, ref inspected, this.GetTransferScanStorageType());
        }

        private void CollectTransferItemEntriesMono(List<TransferItemEntry> items, ref int inspected, int storageTypeValue)
        {
            try
            {
                if (!this.TryResolveAuraMonoModule("XDTGameSystem.GameplaySystem.BackPack.BackPackSystem", out IntPtr backPackSystemObj) || backPackSystemObj == IntPtr.Zero)
                {
                    return;
                }

                IntPtr backPackClass = auraMonoObjectGetClass != null ? auraMonoObjectGetClass(backPackSystemObj) : IntPtr.Zero;
                IntPtr getAllItemMethod = this.FindAuraMonoMethodOnHierarchy(backPackClass, "GetAllItem", 1);
                bool getAllItemNeedsStorageType = true;
                if (getAllItemMethod == IntPtr.Zero)
                {
                    getAllItemMethod = this.FindAuraMonoMethodOnHierarchy(backPackClass, "GetAllItem", 0);
                    getAllItemNeedsStorageType = false;
                }
                if (getAllItemMethod == IntPtr.Zero || auraMonoRuntimeInvoke == null)
                {
                    return;
                }

                bool fromBackpack = storageTypeValue == 1;
                IntPtr exc = IntPtr.Zero;
                IntPtr itemListObj;
                unsafe
                {
                    IntPtr* args = stackalloc IntPtr[1];
                    args[0] = (IntPtr)(&storageTypeValue);
                    itemListObj = auraMonoRuntimeInvoke(getAllItemMethod, backPackSystemObj, getAllItemNeedsStorageType ? (IntPtr)args : IntPtr.Zero, ref exc);
                }
                if (exc != IntPtr.Zero || itemListObj == IntPtr.Zero)
                {
                    return;
                }

                List<IntPtr> backpackItems = new List<IntPtr>();
                List<uint> itemPins = new List<uint>();
                try
                {
                if (!this.TryEnumerateAuraMonoCollectionItems(itemListObj, backpackItems, itemPins))
                {
                    return;
                }

                foreach (IntPtr itemObj in backpackItems)
                {
                    inspected++;
                    if (itemObj == IntPtr.Zero || !this.TryGetDirectBackpackItemNetId(itemObj, out uint netId) || netId == 0U)
                    {
                        continue;
                    }

                    int count = 1;
                    int staticId = 0;
                    int entityType = 0;
                    int starRate = 0;
                    bool isLocked = false;
                    this.TryGetDirectBackpackItemCount(itemObj, out count);
                    this.TryGetDirectBackpackItemStaticId(itemObj, out staticId);
                    this.TryGetDirectBackpackItemEntityType(itemObj, out entityType);
                    this.TryGetDirectBackpackItemIsLocked(itemObj, out isLocked);
                    if (!this.TryGetAutoSellQualityComponentStar(netId, out starRate))
                    {
                        this.TryGetDirectBackpackItemStarRate(itemObj, out starRate);
                    }

                    string descriptor = this.GetDirectBackpackItemDescriptor(itemObj);

                    if (starRate <= 0 && this.IsAutoSellBirdPhotoDescriptor(descriptor))
                    {
                        if (this.TryGetAutoSellCachedUiStar(descriptor, count, out int uiStar))
                        {
                            starRate = uiStar;
                        }
                        else
                        {
                            int step = this.GetDirectBackpackItemStep(itemObj);
                            if (step >= 1 && step <= 5)
                            {
                                starRate = step;
                            }
                        }
                    }

                    this.AddTransferItemEntry(items, descriptor, netId, count, staticId, entityType, starRate, fromBackpack, isLocked);
                }
                }
                finally
                {
                    FreeAuraMonoPins(itemPins);
                }
            }
            catch (Exception ex)
            {
                ModLogger.Msg("[TRANSFER] Mono scan exception: " + ex.Message);
            }
        }

        private void AddTransferItemEntry(List<TransferItemEntry> items, string descriptor, uint netId, int count, int staticId, int entityType, int starRate, bool fromBackpack, bool isLocked)
        {
            if (netId == 0U || count <= 0)
            {
                return;
            }

            string matchKey = this.ExtractAutoSellMatchKeyFromDescriptor(descriptor);
            if (string.IsNullOrWhiteSpace(matchKey))
            {
                matchKey = staticId > 0 ? staticId.ToString() : netId.ToString();
            }

            int normalizedStar = this.NormalizeAutoSellStarRate(starRate);
            if (normalizedStar <= 0 && this.TryGetAutoSellCachedUiStar(matchKey, count, out int uiStar))
            {
                normalizedStar = uiStar;
            }

            string spriteName = this.GetAutoSellSpriteNameFromMatchKey(matchKey);
            string displayName = this.ResolveBagItemDisplayName(matchKey, staticId);
            this.RememberRadarStaticIdIconMapping(staticId, spriteName);
            items.Add(new TransferItemEntry
            {
                SpriteName = spriteName,
                DisplayName = displayName,
                MatchKey = matchKey,
                NetId = netId,
                Count = Math.Max(1, count),
                StaticId = staticId,
                EntityType = entityType,
                StarRate = normalizedStar,
                IsLocked = isLocked,
                FromBackpack = fromBackpack
            });
        }

        private bool TryGetTransferItemTexture(TransferItemEntry entry, out Texture2D texture)
        {
            texture = null;
            if (entry == null)
            {
                return false;
            }

            return this.TryGetAutoSellItemTexture(new AutoSellBagItemEntry
            {
                SpriteName = entry.SpriteName,
                MatchKey = entry.MatchKey,
                DisplayName = entry.DisplayName,
                NetId = entry.NetId,
                Count = entry.Count,
                StaticId = entry.StaticId,
                EntityType = entry.EntityType,
                StarRate = entry.StarRate,
                FromBackpack = entry.FromBackpack,
                FromWarehouse = !entry.FromBackpack
            }, out texture);
        }

        private TransferItemEntry GetSelectedTransferItemEntry()
        {
            if (this.transferItems == null || this.selectedTransferIndex < 0 || this.selectedTransferIndex >= this.transferItems.Count)
            {
                return null;
            }

            return this.transferItems[this.selectedTransferIndex];
        }

        private int GetTransferTilePickQuantity(TransferItemEntry entry, int itemIndex, out bool showOnTile)
        {
            showOnTile = false;
            if (entry == null || entry.NetId == 0U)
            {
                return 1;
            }

            int maxQty = Math.Max(1, entry.Count);
            if (this.transferBatch.TryGetValue(entry.NetId, out int batchQty))
            {
                showOnTile = true;
                return Mathf.Clamp(batchQty, 1, maxQty);
            }

            if (this.selectedTransferIndex == itemIndex)
            {
                showOnTile = true;
                return Mathf.Clamp(this.transferQty, 1, maxQty);
            }

            return 1;
        }

        private void SetTransferTilePickQuantity(TransferItemEntry entry, int itemIndex, int quantity)
        {
            if (entry == null || entry.NetId == 0U)
            {
                return;
            }

            if (quantity <= 0)
            {
                if (this.transferMultiSelectMode && this.transferBatch.Remove(entry.NetId))
                {
                    this.transferQty = 1;
                    if (this.selectedTransferIndex == itemIndex)
                    {
                        this.selectedTransferIndex = -1;
                    }
                    // (The IMGUI qty-hold clear that lived here is gone with the IMGUI stepper —
                    // the UGUI panel owns its own hold state, UguiBagWarehouseContent.cs.)
                }
                else if (!this.transferMultiSelectMode)
                {
                    this.transferQty = 1;
                }
                return;
            }

            int maxQty = Math.Max(1, entry.Count);
            int qty = Mathf.Clamp(quantity, 1, maxQty);
            this.transferQty = qty;
            if (this.transferMultiSelectMode && this.transferBatch.ContainsKey(entry.NetId))
            {
                this.transferBatch[entry.NetId] = qty;
            }
        }

        private void AdjustTransferTilePickQuantity(TransferItemEntry entry, int itemIndex, int delta)
        {
            if (entry == null)
            {
                return;
            }

            int current = this.GetTransferTilePickQuantity(entry, itemIndex, out _);
            this.SetTransferTilePickQuantity(entry, itemIndex, current + delta);
        }


        private void SelectTransferTile(TransferItemEntry entry, int itemIndex)
        {
            if (entry == null || entry.IsLocked)
            {
                return;
            }

            int maxQty = Math.Max(1, entry.Count);
            int pickQty = this.transferSelectFullStack ? maxQty : 1;
            this.selectedTransferIndex = itemIndex;
            if (this.transferMultiSelectMode)
            {
                if (this.transferBatch.TryGetValue(entry.NetId, out int batchQty))
                {
                    if (this.transferSelectFullStack)
                    {
                        this.transferQty = maxQty;
                        this.transferBatch[entry.NetId] = maxQty;
                    }
                    else
                    {
                        this.transferQty = Mathf.Clamp(batchQty, 1, maxQty);
                    }
                    return;
                }

                this.transferQty = pickQty;
                this.transferBatch[entry.NetId] = pickQty;
            }
            else
            {
                this.transferQty = pickQty;
                this.transferBatch.Clear();
            }
        }

        private string GetTransferTileStarLabel(TransferItemEntry entry)
        {
            if (entry == null || entry.StarRate <= 0)
            {
                return string.Empty;
            }

            return entry.StarRate + "*";
        }

        private sealed class TransferItemEntry
        {
            public string SpriteName = string.Empty;
            public string DisplayName = string.Empty;
            public string MatchKey = string.Empty;
            public uint NetId;
            public int Count;
            public int StaticId;
            public int EntityType;
            public int StarRate;
            public bool IsLocked;
            public bool FromBackpack;
        }

    }
}
