using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;

namespace HeartopiaMod
{
    // ============================================================================================
    // Simulation shop price sort — the Whimsy Resort build catalog
    // (SimulationBuildStatusPanel.shop_widget / SimulationCatalogPartLogic) lists items by
    // unlock, then orderIndex, then itemStaticId. This feature reorders that same list by the
    // card price (SimulationShopModifiers.GetPurchasePrice) while keeping unlocked items first.
    //
    // Hook: Mono NativeDetour on SimulationCatalogPartLogic.CompareShopItems (static, arity 2).
    // GetVisibleItems still builds and List.Sort's the vanilla list; Mono moves the valuetype
    // elements. The reverse-pinvoke body only reads the two unboxed ShopItemData args and the
    // main-thread price/unlock tables. No list walk, permute, pin, invoke, log, or allocation.
    // Paint catalog and homeland BuildStatusPanel are untouched. Installed on world-ready.
    // ============================================================================================
    public partial class HeartopiaComplete
    {
        private const string SimulationShopPriceSortTag = "SimulationShopPriceSort";
        private const string SimulationShopPriceSortWorldReadyName = "SimulationShopPriceSort";
        private const int SimulationShopPriceSortMinElemSize = 200;
        private const int SimulationShopPriceSortMaxElemSize = 512;
        private const int SimulationShopPriceSortValuetype = 0x11;
        private const int SimulationShopPriceSortCap = 2048;

        private bool simulationShopPriceSortEnabled;
        private string simulationShopPriceSortStatus = "Idle.";

        private static volatile bool simulationShopPriceSortActive;
        private static MonoMod.RuntimeDetour.NativeDetour simulationShopPriceSortDetour;
        private static SimulationShopPriceSortCompareDelegate simulationShopPriceSortHookKeepAlive;
        private static SimulationShopPriceSortCompareDelegate simulationShopPriceSortTrampoline;

        private static IntPtr simulationShopPriceSortRefreshUiMethod;
        private static IntPtr simulationShopPriceSortGetIsUnlock;
        private static IntPtr simulationShopPriceSortGetPurchasePrice;
        private static IntPtr simulationShopPriceSortModifiersClass;
        private static IntPtr simulationShopPriceSortDataModuleClass;
        private static IntPtr simulationShopPriceSortModifiersRefresh;
        private static int simulationShopPriceSortListItemsOffset = -1;
        private static int simulationShopPriceSortListSizeOffset = -1;
        private static int simulationShopPriceSortArrayHeader = -1;
        private static int simulationShopPriceSortElemSize;
        private static int simulationShopPriceSortNetIdOffset = -1;
        private static int simulationShopPriceSortOrderIndexOffset = -1;
        private static int simulationShopPriceSortPriceOffset = -1;
        private static int simulationShopPriceSortDiscountOffset = -1;
        private static int simulationShopPriceSortConditionUnlockOffset = -1;
        private static int simulationShopPriceSortStaticIdOffset = -1;
        private static int simulationShopPriceSortOrderedItemsOffset = -1;

        private static readonly uint[] simulationShopPriceSortCacheNetId = new uint[SimulationShopPriceSortCap];
        private static readonly int[] simulationShopPriceSortCachePrice = new int[SimulationShopPriceSortCap];
        private static readonly byte[] simulationShopPriceSortCacheUnlocked = new byte[SimulationShopPriceSortCap];
        private static volatile int simulationShopPriceSortCacheCount;

        private AuraMonoObjectCache simulationShopPriceSortPanelTypeCache;

        // Static comparer: Mono JIT passes each large ShopItemData by pointer (Win64 / x64).
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate int SimulationShopPriceSortCompareDelegate(IntPtr first, IntPtr second);

        private struct SimulationShopPriceSortKey
        {
            public bool Unlocked;
            public int Price;
            public int OrderIndex;
            public int StaticId;
        }

        public bool SimulationShopPriceSortEnabled
        {
            get { return this.simulationShopPriceSortEnabled; }
        }

        internal string GetSimulationShopPriceSortStatus()
        {
            return this.simulationShopPriceSortStatus;
        }

        private void SetSimulationShopPriceSortEnabled(bool value)
        {
            if (value == this.simulationShopPriceSortEnabled)
            {
                return;
            }

            this.simulationShopPriceSortEnabled = value;
            simulationShopPriceSortActive = value && simulationShopPriceSortDetour != null;
            try { this.SaveKeybinds(false); } catch { }
            this.AddMenuNotification(
                this.L("Sort resort shop by price") + ": " + (value ? this.L("On") : this.L("Off")),
                value ? new UnityEngine.Color(0.45f, 1f, 0.55f) : new UnityEngine.Color(1f, 0.55f, 0.55f));

            if (this.IsWorldReady)
            {
                this.TryInstallSimulationShopPriceSortOnWorldReady();
                this.TryFillSimulationShopPriceSortCache();
                this.TryRefreshSimulationShopPriceSortCatalog();
            }
        }

        private bool TryInstallSimulationShopPriceSortOnWorldReady()
        {
            if (simulationShopPriceSortDetour != null)
            {
                simulationShopPriceSortActive = this.simulationShopPriceSortEnabled;
                this.TryFillSimulationShopPriceSortCache();
                this.simulationShopPriceSortStatus = this.simulationShopPriceSortEnabled
                    ? "Active — reopen or refresh the resort shop to apply."
                    : "Ready.";
                return true;
            }

            try
            {
                if (!this.EnsureAuraMonoApiReady() || !this.AttachAuraMonoThread())
                {
                    return false;
                }

                IntPtr catalogClass = this.FindAuraMonoClassInAllLoadedImages(
                    "SimulationCatalogPartLogic", "XDTGame.UI.Logics.Simulation");
                IntPtr shopItemClass = this.FindAuraMonoClassInAllLoadedImages(
                    "ShopItemData", "XDTGameSystem.GameplaySystem.Shop");
                IntPtr modifiersClass = this.FindAuraMonoClassInAllLoadedImages(
                    "SimulationShopModifiers", "XDTGameSystem.GameplaySystem.Simulation");
                IntPtr dataModuleClass = this.FindAuraMonoClassInAllLoadedImages(
                    "SimulationShopDataModule", "XDTGameSystem.GameplaySystem.Simulation");
                IntPtr rewardClass = this.FindAuraMonoClassInAllLoadedImages(
                    "RewardData", "XDTGameSystem.Utilities");
                if (catalogClass == IntPtr.Zero || shopItemClass == IntPtr.Zero || modifiersClass == IntPtr.Zero
                    || dataModuleClass == IntPtr.Zero || rewardClass == IntPtr.Zero)
                {
                    return false;
                }

                IntPtr compare = this.FindAuraMonoMethodByParamTypes(
                    catalogClass, "CompareShopItems", 2,
                    new int[] { SimulationShopPriceSortValuetype, SimulationShopPriceSortValuetype },
                    SimulationShopPriceSortTag,
                    verifyParamTypeNameIndex: 0,
                    verifyParamTypeNameContains: "ShopItemData");
                IntPtr refreshUi = this.FindAuraMonoMethodOnHierarchy(catalogClass, "RefreshUI", 0);
                IntPtr getIsUnlock = this.FindAuraMonoMethodOnHierarchy(shopItemClass, "get_isUnlock", 0);
                IntPtr modifiersRefresh = this.FindAuraMonoMethodOnHierarchy(modifiersClass, "Refresh", 0);
                IntPtr getPurchasePrice = this.FindAuraMonoMethodByParamTypes(
                    modifiersClass, "GetPurchasePrice", 1,
                    new int[] { SimulationShopPriceSortValuetype },
                    SimulationShopPriceSortTag,
                    verifyParamTypeNameIndex: 0,
                    verifyParamTypeNameContains: "ShopItemData");
                if (compare == IntPtr.Zero || getIsUnlock == IntPtr.Zero
                    || getPurchasePrice == IntPtr.Zero || modifiersRefresh == IntPtr.Zero)
                {
                    this.SimulationShopPriceSortFail("catalog/price methods not resolved — game update?");
                    return true;
                }

                if (!this.TryResolveSimulationShopPriceSortLayout(shopItemClass, rewardClass, dataModuleClass))
                {
                    this.SimulationShopPriceSortFail("ShopItemData layout not resolved — game update?");
                    return true;
                }

                IntPtr nativePtr = this.ResolveBuildingMonoNative(catalogClass, "CompareShopItems", 2);
                if (nativePtr == IntPtr.Zero)
                {
                    this.SimulationShopPriceSortFail("CompareShopItems native entry not resolved — game update?");
                    return true;
                }

                simulationShopPriceSortRefreshUiMethod = refreshUi;
                simulationShopPriceSortGetIsUnlock = getIsUnlock;
                simulationShopPriceSortGetPurchasePrice = getPurchasePrice;
                simulationShopPriceSortModifiersClass = modifiersClass;
                simulationShopPriceSortDataModuleClass = dataModuleClass;
                simulationShopPriceSortModifiersRefresh = modifiersRefresh;

                simulationShopPriceSortHookKeepAlive = SimulationShopPriceSortCompareNative;
                simulationShopPriceSortDetour = new MonoMod.RuntimeDetour.NativeDetour(
                    nativePtr, simulationShopPriceSortHookKeepAlive);
                simulationShopPriceSortTrampoline =
                    simulationShopPriceSortDetour.GenerateTrampoline<SimulationShopPriceSortCompareDelegate>();
                if (simulationShopPriceSortTrampoline == null)
                {
                    try { simulationShopPriceSortDetour.Undo(); } catch { }
                    simulationShopPriceSortDetour = null;
                    simulationShopPriceSortHookKeepAlive = null;
                    this.SimulationShopPriceSortFail("no trampoline for CompareShopItems; detour reverted");
                    return true;
                }

                simulationShopPriceSortActive = this.simulationShopPriceSortEnabled;
                this.TryFillSimulationShopPriceSortCache();
                this.simulationShopPriceSortStatus = this.simulationShopPriceSortEnabled
                    ? "Active — reopen or refresh the resort shop to apply."
                    : "Ready.";
                FeatureLog.Life(SimulationShopPriceSortTag,
                    "hook installed: SimulationCatalogPartLogic.CompareShopItems @0x"
                    + nativePtr.ToInt64().ToString("X"));
                return true;
            }
            catch (Exception ex)
            {
                this.SimulationShopPriceSortFail("install threw: " + ex.Message);
                return true;
            }
        }

        private bool TryResolveSimulationShopPriceSortLayout(
            IntPtr shopItemClass, IntPtr rewardClass, IntPtr dataModuleClass)
        {
            if (auraMonoClassGetFieldFromName == null || auraMonoFieldGetOffset == null
                || auraMonoArrayNew == null || auraMonoArrayAddrWithSize == null
                || this.auraMonoRootDomain == IntPtr.Zero)
            {
                return false;
            }

            IntPtr coreImage = this.FindAuraMonoImage(
                new[] { "mscorlib", "mscorlib.dll", "System.Private.CoreLib", "System.Private.CoreLib.dll" });
            IntPtr openListClass = coreImage != IntPtr.Zero && auraMonoClassFromName != null
                ? auraMonoClassFromName(coreImage, "System.Collections.Generic", "List`1")
                : IntPtr.Zero;
            if (openListClass == IntPtr.Zero
                || !this.TryBindAuraMonoGenericClass(openListClass, new IntPtr[] { shopItemClass }, out IntPtr listClass)
                || listClass == IntPtr.Zero)
            {
                return false;
            }

            if (!this.TryGetSimulationShopPriceSortObjectFieldOffset(listClass, "_items", out simulationShopPriceSortListItemsOffset)
                || !this.TryGetSimulationShopPriceSortObjectFieldOffset(listClass, "_size", out simulationShopPriceSortListSizeOffset)
                || !this.TryGetSimulationShopPriceSortObjectFieldOffset(dataModuleClass, "_orderedItems", out simulationShopPriceSortOrderedItemsOffset)
                || !this.TryGetAuraMonoFieldRawOffset(shopItemClass, "netId", out simulationShopPriceSortNetIdOffset)
                || !this.TryGetAuraMonoFieldRawOffset(shopItemClass, "orderIndex", out simulationShopPriceSortOrderIndexOffset)
                || !this.TryGetAuraMonoFieldRawOffset(shopItemClass, "price", out simulationShopPriceSortPriceOffset)
                || !this.TryGetAuraMonoFieldRawOffset(shopItemClass, "discount", out simulationShopPriceSortDiscountOffset)
                || !this.TryGetAuraMonoFieldRawOffset(shopItemClass, "isConditionUnlock", out simulationShopPriceSortConditionUnlockOffset)
                || !this.TryGetAuraMonoFieldRawOffset(shopItemClass, "rewardData", out int rewardOffset)
                || !this.TryGetAuraMonoFieldRawOffset(rewardClass, "staticId", out int rewardStaticOffset))
            {
                return false;
            }

            simulationShopPriceSortStaticIdOffset = rewardOffset + rewardStaticOffset;
            IntPtr probe = auraMonoArrayNew(this.auraMonoRootDomain, shopItemClass, (UIntPtr)1);
            if (probe == IntPtr.Zero || auraMonoObjectGetClass == null || auraMonoArrayElementSize == null)
            {
                return false;
            }

            uint probePin = AuraMonoPinNew(probe);
            try
            {
                if (probePin != 0U)
                {
                    IntPtr pinnedProbe = AuraMonoPinTarget(probePin);
                    if (pinnedProbe != IntPtr.Zero)
                    {
                        probe = pinnedProbe;
                    }
                }

                IntPtr probeClass = auraMonoObjectGetClass(probe);
                int elemSize = probeClass == IntPtr.Zero ? 0 : auraMonoArrayElementSize(probeClass);
                if (elemSize < SimulationShopPriceSortMinElemSize
                    || elemSize > SimulationShopPriceSortMaxElemSize)
                {
                    return false;
                }

                IntPtr first = auraMonoArrayAddrWithSize(probe, elemSize, UIntPtr.Zero);
                if (first == IntPtr.Zero)
                {
                    return false;
                }

                int header = (int)(first.ToInt64() - probe.ToInt64());
                if (header < 2 * IntPtr.Size || header > 64)
                {
                    return false;
                }

                simulationShopPriceSortElemSize = elemSize;
                simulationShopPriceSortArrayHeader = header;
                return simulationShopPriceSortStaticIdOffset + 4 <= elemSize
                    && simulationShopPriceSortNetIdOffset + 4 <= elemSize
                    && simulationShopPriceSortOrderIndexOffset + 4 <= elemSize
                    && simulationShopPriceSortPriceOffset + 4 <= elemSize
                    && simulationShopPriceSortDiscountOffset + 4 <= elemSize
                    && simulationShopPriceSortConditionUnlockOffset < elemSize;
            }
            finally
            {
                if (probePin != 0U)
                {
                    AuraMonoPinFree(probePin);
                }
            }
        }

        private bool TryGetSimulationShopPriceSortObjectFieldOffset(IntPtr klass, string name, out int offset)
        {
            offset = -1;
            if (klass == IntPtr.Zero || auraMonoClassGetFieldFromName == null || auraMonoFieldGetOffset == null)
            {
                return false;
            }

            IntPtr field = auraMonoClassGetFieldFromName(klass, name);
            if (field == IntPtr.Zero)
            {
                return false;
            }

            offset = (int)auraMonoFieldGetOffset(field);
            return offset >= 2 * IntPtr.Size;
        }

        private void SimulationShopPriceSortFail(string message)
        {
            this.simulationShopPriceSortStatus = "Off — " + message;
            FeatureLog.Fail(SimulationShopPriceSortTag, message);
        }

        private void TryFillSimulationShopPriceSortCache()
        {
            simulationShopPriceSortCacheCount = 0;
            if (simulationShopPriceSortDataModuleClass == IntPtr.Zero
                || simulationShopPriceSortOrderedItemsOffset < 0
                || simulationShopPriceSortElemSize <= 0
                || simulationShopPriceSortArrayHeader < 0)
            {
                return;
            }

            try
            {
                if (!this.EnsureAuraMonoApiReady() || !this.AttachAuraMonoThread())
                {
                    return;
                }

                IntPtr module = this.TryGetAuraMonoDataModuleInstance(simulationShopPriceSortDataModuleClass);
                if (module == IntPtr.Zero)
                {
                    return;
                }

                IntPtr listObj = Marshal.ReadIntPtr(module, simulationShopPriceSortOrderedItemsOffset);
                if (listObj == IntPtr.Zero)
                {
                    return;
                }

                uint listPin = AuraMonoPinNew(listObj);
                uint itemsPin = 0U;
                uint modifiersPin = 0U;
                IntPtr modifiers = IntPtr.Zero;
                try
                {
                    if (listPin != 0U)
                    {
                        IntPtr pinnedList = AuraMonoPinTarget(listPin);
                        if (pinnedList != IntPtr.Zero)
                        {
                            listObj = pinnedList;
                        }
                    }

                    IntPtr items = Marshal.ReadIntPtr(listObj, simulationShopPriceSortListItemsOffset);
                    int count = Marshal.ReadInt32(listObj, simulationShopPriceSortListSizeOffset);
                    if (items == IntPtr.Zero || count <= 0)
                    {
                        return;
                    }

                    if (count > SimulationShopPriceSortCap)
                    {
                        count = SimulationShopPriceSortCap;
                    }

                    itemsPin = AuraMonoPinNew(items);
                    if (itemsPin != 0U)
                    {
                        IntPtr pinnedItems = AuraMonoPinTarget(itemsPin);
                        if (pinnedItems != IntPtr.Zero)
                        {
                            items = pinnedItems;
                        }
                    }

                    modifiers = this.TryCreateSimulationShopPriceSortModifiers();
                    if (modifiers != IntPtr.Zero)
                    {
                        modifiersPin = AuraMonoPinNew(modifiers);
                        if (modifiersPin != 0U)
                        {
                            IntPtr pinnedModifiers = AuraMonoPinTarget(modifiersPin);
                            if (pinnedModifiers != IntPtr.Zero)
                            {
                                modifiers = pinnedModifiers;
                            }
                        }
                    }

                    int filled = 0;
                    for (int i = 0; i < count; i++)
                    {
                        IntPtr elem = IntPtr.Add(items, simulationShopPriceSortArrayHeader + (i * simulationShopPriceSortElemSize));
                        uint netId = (uint)Marshal.ReadInt32(elem, simulationShopPriceSortNetIdOffset);
                        if (netId == 0U)
                        {
                            continue;
                        }

                        bool unlocked = Marshal.ReadByte(elem, simulationShopPriceSortConditionUnlockOffset) != 0;
                        if (simulationShopPriceSortGetIsUnlock != IntPtr.Zero)
                        {
                            this.TryInvokeSimulationShopPriceSortBool(elem, simulationShopPriceSortGetIsUnlock, out unlocked);
                        }

                        int price;
                        if (modifiers == IntPtr.Zero
                            || !this.TryInvokeSimulationShopPriceSortPurchasePrice(modifiers, elem, out price))
                        {
                            int rawPrice = Marshal.ReadInt32(elem, simulationShopPriceSortPriceOffset);
                            int discount = Marshal.ReadInt32(elem, simulationShopPriceSortDiscountOffset);
                            price = discount <= 0 ? rawPrice : (int)((float)rawPrice * (float)discount / 100f);
                        }

                        simulationShopPriceSortCacheNetId[filled] = netId;
                        simulationShopPriceSortCachePrice[filled] = price;
                        simulationShopPriceSortCacheUnlocked[filled] = unlocked ? (byte)1 : (byte)0;
                        filled++;
                    }

                    simulationShopPriceSortCacheCount = filled;
                }
                finally
                {
                    if (modifiersPin != 0U) { AuraMonoPinFree(modifiersPin); }
                    if (itemsPin != 0U) { AuraMonoPinFree(itemsPin); }
                    if (listPin != 0U) { AuraMonoPinFree(listPin); }
                }
            }
            catch (Exception ex)
            {
                simulationShopPriceSortCacheCount = 0;
                FeatureLog.Fail(SimulationShopPriceSortTag, "cache fill threw: " + ex.Message);
            }
        }

        private IntPtr TryCreateSimulationShopPriceSortModifiers()
        {
            if (simulationShopPriceSortModifiersClass == IntPtr.Zero
                || auraMonoObjectNew == null
                || auraMonoRuntimeObjectInit == null
                || simulationShopPriceSortModifiersRefresh == IntPtr.Zero)
            {
                return IntPtr.Zero;
            }

            IntPtr modifiers = auraMonoObjectNew(this.auraMonoRootDomain, simulationShopPriceSortModifiersClass);
            if (modifiers == IntPtr.Zero)
            {
                return IntPtr.Zero;
            }

            auraMonoRuntimeObjectInit(modifiers);
            if (!TryAuraInvoke(simulationShopPriceSortModifiersRefresh, modifiers, IntPtr.Zero, out _, out _))
            {
                return IntPtr.Zero;
            }

            return modifiers;
        }

        private unsafe void TryRefreshSimulationShopPriceSortCatalog()
        {
            if (simulationShopPriceSortRefreshUiMethod == IntPtr.Zero)
            {
                return;
            }

            try
            {
                if (!this.EnsureAuraMonoApiReady() || !this.AttachAuraMonoThread())
                {
                    return;
                }

                if (!this.TryFindSimulationShopPriceSortCatalog(out IntPtr catalog) || catalog == IntPtr.Zero)
                {
                    return;
                }

                if (!TryAuraInvoke(simulationShopPriceSortRefreshUiMethod, catalog, IntPtr.Zero,
                    out _, out string error))
                {
                    FeatureLog.Fail(SimulationShopPriceSortTag, "RefreshUI failed: " + error);
                }
            }
            catch (Exception ex)
            {
                FeatureLog.Fail(SimulationShopPriceSortTag, "RefreshUI threw: " + ex.Message);
            }
        }

        private unsafe bool TryFindSimulationShopPriceSortCatalog(out IntPtr catalog)
        {
            catalog = IntPtr.Zero;
            if (!this.TryPersistentHudResolveUiManager(out IntPtr uiManagerObj) || uiManagerObj == IntPtr.Zero)
            {
                return false;
            }

            IntPtr uiManagerClass = auraMonoObjectGetClass != null ? auraMonoObjectGetClass(uiManagerObj) : IntPtr.Zero;
            IntPtr getView = uiManagerClass != IntPtr.Zero
                ? this.FindAuraMonoMethodOnHierarchy(uiManagerClass, "GetView", 1)
                : IntPtr.Zero;
            if (getView == IntPtr.Zero)
            {
                return false;
            }

            if (!this.simulationShopPriceSortPanelTypeCache.TryGet(out IntPtr typeObj) || typeObj == IntPtr.Zero)
            {
                if (!this.TryCreateAuraMonoSystemTypeObjectFromClass(
                        "XDTGame.UI.Panel.SimulationBuildStatusPanel", out typeObj)
                    || typeObj == IntPtr.Zero)
                {
                    return false;
                }

                this.simulationShopPriceSortPanelTypeCache.Set(typeObj);
                if (!this.simulationShopPriceSortPanelTypeCache.TryGet(out typeObj) || typeObj == IntPtr.Zero)
                {
                    return false;
                }
            }

            IntPtr* args = stackalloc IntPtr[1];
            args[0] = typeObj;
            if (!TryAuraInvoke(getView, uiManagerObj, (IntPtr)args, out IntPtr panel, out _)
                || panel == IntPtr.Zero)
            {
                return false;
            }

            if (!this.TryGetMonoObjectMember(uiManagerObj, "_logicLayerDic", out IntPtr layerDic)
                || layerDic == IntPtr.Zero)
            {
                return false;
            }

            List<IntPtr> entries = new List<IntPtr>();
            List<uint> pins = new List<uint>();
            try
            {
                if (!this.TryEnumerateAuraMonoCollectionItems(layerDic, entries, pins))
                {
                    return false;
                }

                for (int i = 0; i < entries.Count; i++)
                {
                    IntPtr entry = entries[i];
                    if (entry == IntPtr.Zero
                        || !this.TryGetAuraMonoDictionaryEntryIntKey(entry, out int layerKey, out IntPtr layer)
                        || layerKey != 1
                        || layer == IntPtr.Zero)
                    {
                        continue;
                    }

                    if (!this.TryGetMonoObjectMember(layer, "logicStack", out IntPtr stack) || stack == IntPtr.Zero)
                    {
                        return false;
                    }

                    List<IntPtr> logics = new List<IntPtr>();
                    List<uint> logicPins = new List<uint>();
                    try
                    {
                        if (!this.TryEnumerateAuraMonoCollectionItems(stack, logics, logicPins))
                        {
                            return false;
                        }

                        for (int j = 0; j < logics.Count; j++)
                        {
                            IntPtr logic = logics[j];
                            if (logic == IntPtr.Zero || auraMonoObjectGetClass == null || auraMonoClassGetName == null)
                            {
                                continue;
                            }

                            IntPtr logicClass = auraMonoObjectGetClass(logic);
                            string logicName = logicClass == IntPtr.Zero
                                ? null
                                : Marshal.PtrToStringAnsi(auraMonoClassGetName(logicClass));
                            if (!string.Equals(logicName, "SimulationBuildStatusPanelLogic", StringComparison.Ordinal))
                            {
                                continue;
                            }

                            if (!this.TryGetMonoObjectMember(logic, "_catalogPartLogic", out catalog)
                                || catalog == IntPtr.Zero)
                            {
                                return false;
                            }

                            IntPtr catalogClass = auraMonoObjectGetClass(catalog);
                            string catalogName = catalogClass == IntPtr.Zero
                                ? null
                                : Marshal.PtrToStringAnsi(auraMonoClassGetName(catalogClass));
                            return string.Equals(catalogName, "SimulationCatalogPartLogic", StringComparison.Ordinal);
                        }
                    }
                    finally
                    {
                        FreeAuraMonoPins(logicPins);
                    }

                    return false;
                }
            }
            finally
            {
                FreeAuraMonoPins(pins);
            }

            return false;
        }

        private static int SimulationShopPriceSortCompareNative(IntPtr first, IntPtr second)
        {
            SimulationShopPriceSortCompareDelegate trampoline = simulationShopPriceSortTrampoline;
            if (!simulationShopPriceSortActive
                || first == IntPtr.Zero
                || second == IntPtr.Zero
                || simulationShopPriceSortNetIdOffset < 0
                || simulationShopPriceSortOrderIndexOffset < 0
                || simulationShopPriceSortStaticIdOffset < 0
                || simulationShopPriceSortPriceOffset < 0
                || simulationShopPriceSortDiscountOffset < 0
                || simulationShopPriceSortConditionUnlockOffset < 0)
            {
                return trampoline != null ? trampoline(first, second) : 0;
            }

            SimulationShopPriceSortKey left = ReadSimulationShopPriceSortKey(first);
            SimulationShopPriceSortKey right = ReadSimulationShopPriceSortKey(second);
            return CompareSimulationShopPriceSortKeys(left, right);
        }

        private static SimulationShopPriceSortKey ReadSimulationShopPriceSortKey(IntPtr item)
        {
            SimulationShopPriceSortKey key;
            key.OrderIndex = Marshal.ReadInt32(item, simulationShopPriceSortOrderIndexOffset);
            key.StaticId = Marshal.ReadInt32(item, simulationShopPriceSortStaticIdOffset);
            uint netId = (uint)Marshal.ReadInt32(item, simulationShopPriceSortNetIdOffset);
            if (!TryLookupSimulationShopPriceSortCache(
                    netId, simulationShopPriceSortCacheCount, out key.Unlocked, out key.Price))
            {
                key.Unlocked = Marshal.ReadByte(item, simulationShopPriceSortConditionUnlockOffset) != 0;
                int price = Marshal.ReadInt32(item, simulationShopPriceSortPriceOffset);
                int discount = Marshal.ReadInt32(item, simulationShopPriceSortDiscountOffset);
                key.Price = discount <= 0 ? price : (int)((float)price * (float)discount / 100f);
            }

            return key;
        }

        private static bool TryLookupSimulationShopPriceSortCache(
            uint netId, int cacheCount, out bool unlocked, out int price)
        {
            unlocked = false;
            price = 0;
            if (netId == 0U || cacheCount <= 0)
            {
                return false;
            }

            for (int i = 0; i < cacheCount; i++)
            {
                if (simulationShopPriceSortCacheNetId[i] == netId)
                {
                    unlocked = simulationShopPriceSortCacheUnlocked[i] != 0;
                    price = simulationShopPriceSortCachePrice[i];
                    return true;
                }
            }

            return false;
        }

        private unsafe bool TryInvokeSimulationShopPriceSortBool(IntPtr unboxedSelf, IntPtr method, out bool value)
        {
            value = false;
            if (unboxedSelf == IntPtr.Zero || method == IntPtr.Zero)
            {
                return false;
            }

            if (!TryAuraInvoke(method, unboxedSelf, IntPtr.Zero, out IntPtr boxed, out _)
                || boxed == IntPtr.Zero)
            {
                return false;
            }

            return this.TryUnboxMonoBoolean(boxed, out value);
        }

        private unsafe bool TryInvokeSimulationShopPriceSortPurchasePrice(
            IntPtr modifiers, IntPtr unboxedItem, out int price)
        {
            price = 0;
            if (modifiers == IntPtr.Zero || unboxedItem == IntPtr.Zero
                || simulationShopPriceSortGetPurchasePrice == IntPtr.Zero
                || auraMonoObjectUnbox == null)
            {
                return false;
            }

            IntPtr* args = stackalloc IntPtr[1];
            args[0] = unboxedItem;
            if (!TryAuraInvoke(simulationShopPriceSortGetPurchasePrice, modifiers, (IntPtr)args,
                out IntPtr boxed, out _)
                || boxed == IntPtr.Zero)
            {
                return false;
            }

            IntPtr raw = auraMonoObjectUnbox(boxed);
            if (raw == IntPtr.Zero)
            {
                return false;
            }

            price = *(int*)raw;
            return true;
        }

        private static int CompareSimulationShopPriceSortKeys(
            SimulationShopPriceSortKey first, SimulationShopPriceSortKey second)
        {
            int unlocked = second.Unlocked.CompareTo(first.Unlocked);
            if (unlocked != 0)
            {
                return unlocked;
            }

            int price = first.Price.CompareTo(second.Price);
            if (price != 0)
            {
                return price;
            }

            int order = first.OrderIndex.CompareTo(second.OrderIndex);
            if (order != 0)
            {
                return order;
            }

            return first.StaticId.CompareTo(second.StaticId);
        }
    }
}
