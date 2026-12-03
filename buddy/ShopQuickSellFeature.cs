using System;
using System.Runtime.InteropServices;
using UnityEngine;

namespace HeartopiaMod
{
    // Opens the game's player-inventory SELL UI (XDTGame.UI.Panel.ItemSellPanel) — the quick-sell /
    // recycle panel that backs RecycleProtocolManager.CmdQuickSell. This is NOT the shop BUY flow:
    // SalePanel (see ShopQuickBuyFeature.cs) is buy-only (ShopItemData -> SalePanel.Open). ItemSellPanel
    // has no item parameter; it self-populates from BackPackSystem.GetItems, so opening it needs no
    // netId/staticId/count input.
    //
    // Since the 2026-09-24 game update the panel is a view + PanelLogic pair
    // (XDTGame.UI.Logic.ItemSellPanelLogic, plus ManagementItemSellPanelLogic for the resort shop), and
    // the game opens it with the static ItemSellPanelLogic.Open(Intent) (UIEventBridge / DialogueNodeBranch).
    // A bare UIManager.OpenView<ItemSellPanel> now shows an empty shell with no list and no back handler
    // (ViewData.onBack is set by the logic) that the player cannot close. Older builds had no logic and
    // opened through OpenView(Type, Intent) — kept as the fallback.
    public partial class HeartopiaComplete
    {
        private const string ShopQuickSellPanelTypeName = "XDTGame.UI.Panel.ItemSellPanel";
        private const string ShopQuickSellLogicTypeName = "XDTGame.UI.Logic.ItemSellPanelLogic";

        private string shopQuickSellStatus = "Idle.";

        // Fashionwave / battle-pass TOKEN sell UI. The view is XDTGame.UI.Panel.BattlePassSellPanel;
        // it shows "Available in Fashionwave" items and sells them for the current period token via
        // RecycleProtocolManager.CmdBattlePassSell (same currency as Auto Sell "Festival For Tokens").
        // Since the 2026-12-03 update the view has no static Open(). The game opens the logic
        // (XDTGame.UI.Logic.BattlePassSellPanelLogic) with
        // M<IUIManager>.Inst.StartLogic<BattlePassSellPanelLogic>(intent)
        // (XDTGUI.Module.BattlePass.BattlePassUIModule). A bare OpenView of the panel is an empty
        // shell. No StartArgs object is passed: OnInitialize then sets sellMode=0 and the current
        // battle-pass period prefab, which is what the old 0-arg Open() did. Separate from
        // ItemSellPanel above, which is the COIN sell (CmdQuickSell).
        private const string TokenSellLogicTypeName = "XDTGame.UI.Logic.BattlePassSellPanelLogic";
        private string tokenSellPanelStatus = "Idle.";

        // XDT* types are AuraMono-only. The logic class declares neither static Open(Intent) nor
        // static StartLogic (2026-12-03 dump); those are still preferred when a build has one.
        // Otherwise UIManager.StartLogic(Type, Intent) — the non-generic body of
        // IUIManager.StartLogic<BattlePassSellPanelLogic> — with Intent.Get() and no StartArgs.
        private void StartTokenSellOpenPanel()
        {
            if (this.TryStartTokenSellPanel(out string error))
            {
                this.tokenSellPanelStatus = "Opened token sell panel.";
                this.AddMenuNotification(this.tokenSellPanelStatus, new Color(0.45f, 0.88f, 1f));
                return;
            }

            this.tokenSellPanelStatus = error ?? "Token sell open failed.";
            this.AddMenuNotification(this.tokenSellPanelStatus, new Color(1f, 0.55f, 0.45f));
        }

        private unsafe bool TryStartTokenSellPanel(out string error)
        {
            error = null;
            try
            {
                if (!this.EnsureAuraMonoApiReady() || !this.AttachAuraMonoThread() || auraMonoRuntimeInvoke == null)
                {
                    error = "Aura mono runtime not ready.";
                    return false;
                }

                IntPtr logicClass = this.FindAuraMonoClassByFullName(TokenSellLogicTypeName);
                if (logicClass == IntPtr.Zero)
                {
                    logicClass = this.FindAuraMonoClassInImages(
                        "XDTGame.UI.Logic",
                        "BattlePassSellPanelLogic",
                        new string[] { "XDTGameUI", "XDTGameUI.dll", "Client", "Client.dll" });
                }

                if (logicClass != IntPtr.Zero)
                {
                    // Declared on this class only. Hierarchy search would also see parents
                    // (PanelLogic / CPartLogicContainer), which are not the static openers.
                    IntPtr logicOpen = this.FindDeclaredAuraMonoMethod(logicClass, "Open", 1);
                    if (logicOpen != IntPtr.Zero)
                    {
                        return this.TryInvokeTokenSellLogicOpener(logicOpen, 1, "BattlePassSellPanelLogic.Open(Intent)", out error);
                    }

                    IntPtr logicStart = this.FindDeclaredAuraMonoMethod(logicClass, "StartLogic", 0);
                    if (logicStart != IntPtr.Zero)
                    {
                        return this.TryInvokeTokenSellLogicOpener(logicStart, 0, "BattlePassSellPanelLogic.StartLogic()", out error);
                    }
                }

                return this.TryStartTokenSellViaUiManager(out error);
            }
            catch (Exception ex)
            {
                error = "Token sell open exception: " + ex.GetType().Name;
                return false;
            }
        }

        // Static opener on the logic class. Open(Intent) is called with a null intent (no StartArgs),
        // matching ItemSellPanelLogic.Open. StartLogic() takes no argument.
        private unsafe bool TryInvokeTokenSellLogicOpener(IntPtr method, int argCount, string label, out string error)
        {
            error = null;
            IntPtr exc = IntPtr.Zero;
            if (argCount == 0)
            {
                auraMonoRuntimeInvoke(method, IntPtr.Zero, IntPtr.Zero, ref exc);
            }
            else
            {
                IntPtr* args = stackalloc IntPtr[1];
                args[0] = IntPtr.Zero;
                auraMonoRuntimeInvoke(method, IntPtr.Zero, (IntPtr)args, ref exc);
            }

            if (exc != IntPtr.Zero)
            {
                error = label + " raised an exception (no active period?).";
                return false;
            }

            return true;
        }

        // IUIManager.StartLogic<BattlePassSellPanelLogic>(Intent.Get()) with no StartArgs.
        // StartLogic<T>(Intent) only forwards to StartLogic(typeof(T), intent); invoke that 2-arg
        // method. Inflating the generic and mono_runtime_invoke-ing it is unsafe on this Mono.
        private unsafe bool TryStartTokenSellViaUiManager(out string error)
        {
            error = null;
            IntPtr uiManagerClass = this.FindAuraMonoClassByFullName("XDTGame.Core.UIManager");
            if (uiManagerClass == IntPtr.Zero)
            {
                uiManagerClass = this.FindAuraMonoClassInImages(
                    "XDTGame.Core",
                    "UIManager",
                    new string[] { "XDTGameUI", "XDTGameUI.dll", "XDTLevelAndEntity", "XDTLevelAndEntity.dll", "Client", "Client.dll" });
            }
            if (uiManagerClass == IntPtr.Zero)
            {
                error = "UIManager class not found.";
                return false;
            }

            IntPtr getInstanceMethod = this.FindAuraMonoMethodOnHierarchy(uiManagerClass, "get_Instance", 0);
            if (getInstanceMethod == IntPtr.Zero)
            {
                error = "UIManager.Instance getter not found.";
                return false;
            }

            IntPtr startLogicMethod = this.FindAuraMonoMethodOnHierarchy(uiManagerClass, "StartLogic", 2);
            if (startLogicMethod == IntPtr.Zero)
            {
                error = "UIManager.StartLogic(Type, Intent) not found.";
                return false;
            }

            IntPtr intentClass = this.FindAuraMonoClassByFullName("XDTGame.Framework.UI.Intent");
            if (intentClass == IntPtr.Zero)
            {
                intentClass = this.FindAuraMonoClassInImages(
                    "XDTGame.Framework.UI",
                    "Intent",
                    new string[] { "XDTGameUI", "XDTGameUI.dll", "Client", "Client.dll" });
            }
            if (intentClass == IntPtr.Zero)
            {
                error = "Intent class not found.";
                return false;
            }

            IntPtr intentGetMethod = this.FindAuraMonoMethodOnHierarchy(intentClass, "Get", 0);
            if (intentGetMethod == IntPtr.Zero)
            {
                error = "Intent.Get() not found.";
                return false;
            }

            if (!this.TryCreateAuraMonoSystemTypeObject(TokenSellLogicTypeName, out IntPtr typeObj) || typeObj == IntPtr.Zero)
            {
                error = "BattlePassSellPanelLogic Type object not found.";
                return false;
            }

            // Pin before the next invoke. Intent.Get() allocates, and get_Instance can too;
            // an unpinned Type or manager pointer is not a Mono root. Freed before return.
            uint typePin = AuraMonoPinNew(typeObj);
            uint managerPin = 0;
            uint intentPin = 0;
            try
            {
                IntPtr exc = IntPtr.Zero;
                IntPtr uiManagerObj = auraMonoRuntimeInvoke(getInstanceMethod, IntPtr.Zero, IntPtr.Zero, ref exc);
                if (exc != IntPtr.Zero || uiManagerObj == IntPtr.Zero)
                {
                    error = "UIManager instance unavailable.";
                    return false;
                }

                managerPin = AuraMonoPinNew(uiManagerObj);
                exc = IntPtr.Zero;
                IntPtr intentObj = auraMonoRuntimeInvoke(intentGetMethod, IntPtr.Zero, IntPtr.Zero, ref exc);
                if (exc != IntPtr.Zero)
                {
                    error = "Intent.Get() raised an exception.";
                    return false;
                }
                if (intentObj == IntPtr.Zero)
                {
                    error = "Intent.Get() returned null.";
                    return false;
                }

                intentPin = AuraMonoPinNew(intentObj);
                IntPtr typeArg = typePin != 0 ? AuraMonoPinTarget(typePin) : typeObj;
                IntPtr managerArg = managerPin != 0 ? AuraMonoPinTarget(managerPin) : uiManagerObj;
                IntPtr intentArg = intentPin != 0 ? AuraMonoPinTarget(intentPin) : intentObj;
                if (typeArg == IntPtr.Zero || managerArg == IntPtr.Zero || intentArg == IntPtr.Zero)
                {
                    error = "Token sell arguments lost before StartLogic.";
                    return false;
                }

                IntPtr* args = stackalloc IntPtr[2];
                args[0] = typeArg;
                args[1] = intentArg; // Intent.Get(), no StartArgs
                exc = IntPtr.Zero;
                IntPtr started = auraMonoRuntimeInvoke(startLogicMethod, managerArg, (IntPtr)args, ref exc);
                if (exc != IntPtr.Zero)
                {
                    error = "UIManager.StartLogic(Type, Intent) raised an exception (no active period?).";
                    return false;
                }
                if (started == IntPtr.Zero)
                {
                    error = "UIManager.StartLogic(Type, Intent) returned null.";
                    return false;
                }

                return true;
            }
            finally
            {
                AuraMonoPinFree(intentPin);
                AuraMonoPinFree(managerPin);
                AuraMonoPinFree(typePin);
            }
        }

        // Methods declared on `classPtr` only (mono_class_get_methods does not walk parents).
        private IntPtr FindDeclaredAuraMonoMethod(IntPtr classPtr, string methodName, int paramCount)
        {
            if (classPtr == IntPtr.Zero
                || auraMonoClassGetMethods == null
                || auraMonoMethodGetName == null
                || auraMonoMethodSignature == null
                || auraMonoSignatureGetParamCount == null)
            {
                return IntPtr.Zero;
            }

            IntPtr iter = IntPtr.Zero;
            while (true)
            {
                IntPtr method = auraMonoClassGetMethods(classPtr, ref iter);
                if (method == IntPtr.Zero)
                {
                    return IntPtr.Zero;
                }

                string name = Marshal.PtrToStringAnsi(auraMonoMethodGetName(method));
                if (!string.Equals(name, methodName, StringComparison.Ordinal))
                {
                    continue;
                }

                IntPtr signature = auraMonoMethodSignature(method);
                if (signature == IntPtr.Zero)
                {
                    continue;
                }

                if (unchecked((int)auraMonoSignatureGetParamCount(signature)) == paramCount)
                {
                    return method;
                }
            }
        }

        private void StartShopQuickSellOpenPanel()
        {
            const string successStatus = "Opened ItemSellPanel.";

            if (this.TryOpenSellPanelAura(successStatus, out string auraError))
            {
                this.shopQuickSellStatus = "Opened ItemSellPanel (aura).";
                this.AddMenuNotification(this.shopQuickSellStatus, new Color(0.45f, 0.88f, 1f));
                return;
            }

            this.shopQuickSellStatus = auraError ?? "Open failed.";
            this.AddMenuNotification(this.shopQuickSellStatus, new Color(1f, 0.55f, 0.45f));
        }


        // AuraMono path: XDTGame.UI.* are AuraMono-class-only (no interop stub). Primary: the static
        // ItemSellPanelLogic.Open(Intent) with a null intent (the game passes Intent.Get() / null and the
        // logic substitutes its own). Fallback for pre-2026-09-24 builds: UIManager.OpenView(Type, null).
        private unsafe bool TryOpenSellPanelAura(string successStatus, out string error)
        {
            error = null;
            if (this.EnsureAuraMonoApiReady() && this.AttachAuraMonoThread() && auraMonoRuntimeInvoke != null)
            {
                IntPtr logicClass = this.FindAuraMonoClassByFullName(ShopQuickSellLogicTypeName);
                if (logicClass == IntPtr.Zero)
                {
                    logicClass = this.FindAuraMonoClassInImages("XDTGame.UI.Logic", "ItemSellPanelLogic",
                        new string[] { "XDTGameUI", "XDTGameUI.dll" });
                }

                IntPtr openMethod = logicClass != IntPtr.Zero ? this.FindAuraMonoMethodOnHierarchy(logicClass, "Open", 1) : IntPtr.Zero;
                if (openMethod != IntPtr.Zero)
                {
                    IntPtr* args = stackalloc IntPtr[1];
                    args[0] = IntPtr.Zero; // Intent intent = null
                    IntPtr exc = IntPtr.Zero;
                    auraMonoRuntimeInvoke(openMethod, IntPtr.Zero, (IntPtr)args, ref exc);
                    if (exc == IntPtr.Zero)
                    {
                        return true;
                    }

                    error = "ItemSellPanelLogic.Open raised an exception.";
                    return false; // the logic exists: never fall back to the bare view on this build
                }
            }

            if (this.TryOpenAuraPanelByTypeNameViaMono(ShopQuickSellPanelTypeName, successStatus))
            {
                return true;
            }

            error = string.IsNullOrEmpty(this.forceOpenShopStatus)
                ? "aura ItemSellPanel open failed."
                : this.forceOpenShopStatus;
            return false;
        }
    }
}
