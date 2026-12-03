using System;
using UnityEngine;
using UnityEngine.UI;

namespace HeartopiaMod
{
    // Warehouse Anywhere. BagPanel.InitPanel locks the warehouse tab from inside OnStart, while
    // lifeCycle is still Opening. UIView.Open assigns Opened and dispatches UIPanelOpenEvent only
    // after OnStart returns, and this mod's handlers run later on the event drain — so the first
    // apply is already past InitPanel. A feature tick that merely sees the bag GameObject is
    // earlier than that, which is why the old path waited three ticks.
    //
    // Spoof follows the bag session: on while the panel is Opened and visible, off on Closing
    // (GetView drops a Closing view), on hide, and when the world unloads. RefreshInHomelandEvent
    // re-applies the tab once if it fires during that session. The game does not re-lock the tab
    // on a timer, so there is no standing UI poll while the hooks are installed.
    //
    // If a probe still reads Opening, InitPanel may not have finished (a drain re-entered from
    // inside OnStart). The unlock stays pending and the existing pump retries until Opened or the
    // short window ends. It does not SetInteractable on an Opening read.
    internal static class WarehouseBypassFeature
    {
        private const string BanButtonRelativePath = "tabs/ban@btn";
        private const string TabBarRelativePath = "tabs/tabBar@w";
        private const string PanelOpenEventName = "XDTGame.Framework.UI.UIPanelOpenEvent";
        private const string PanelClosingEventName = "XDTGame.Framework.UI.UIPanelClosingEvent";
        private const string PanelCloseEventName = "XDTGame.Framework.UI.UIPanelCloseEvent";
        private const string PanelVisibilityEventName = "XDTGame.Framework.UI.UIPanelVisibilityChangedEvent";
        private const string HomelandEventName = "XDTDataAndProtocol.Events.RefreshInHomelandEvent";

        // Only while the panel hooks are not installed. The game does not re-lock on a timer.
        private const float FallbackProbeInterval = 0.75f;

        // Opening read, or the bag root was not ready for the ban hide. Not a standing poll.
        // Retries are spaced so a 60 Hz OnUpdate does not walk the bag every frame.
        private const float UnlockRetryWindowSeconds = 1f;
        private const float UnlockRetryGapSeconds = 0.2f;

        private enum CommitResult
        {
            Settled,
            RetrySoon,
            NotReady
        }

        private static bool loggedArchitectureNote;
        private static bool loggedMonoTabUnlock;
        private static bool loggedHooksRegistered;
        private static bool loggedHooksRefused;
        private static bool loggedUnlockGiveUp;
        private static bool hooksRegistered;
        private static bool sessionHooksLiveCached;
        private static bool bagSessionOpen;
        private static bool unlockApplied;
        private static bool sessionCatchUp;
        private static bool unlockPending;
        private static float unlockPendingSince = -1f;
        private static float nextUnlockRetryAt = -999f;
        private static float nextFallbackProbeAt = -999f;

        private static int cachedUiBagId;
        private static Transform cachedBanTransform;
        private static Transform cachedWarehouseTab;
        private static Graphic[] cachedWarehouseGraphics;
        private static Button[] cachedWarehouseButtons;
        private static Transform cachedTipTransform;
        private static Transform cachedMicroHomelandTransform;

        private static HeartopiaComplete sessionHost;

        internal static void ResetState()
        {
            HeartopiaComplete.warehouseHomelandSpoofActive = false;
            loggedArchitectureNote = false;
            bagSessionOpen = false;
            unlockApplied = false;
            loggedMonoTabUnlock = false;
            sessionCatchUp = true;
            unlockPending = false;
            unlockPendingSince = -1f;
            nextUnlockRetryAt = -999f;
            nextFallbackProbeAt = -999f;
            loggedUnlockGiveUp = false;
            InvalidateBagUiWalkCache();
            HeartopiaComplete.ModInvalidateUnityBagPanelCache();
        }

        internal static void LogMonoTabUnlockOnce(string message)
        {
            if (loggedMonoTabUnlock)
            {
                return;
            }

            loggedMonoTabUnlock = true;
            ModLogger.Msg(message);
        }

        internal static void ResetWarehouseBagSession()
        {
            InvalidateBagUiWalkCache();
        }

        internal static void Update(HeartopiaComplete host)
        {
            if (host == null)
            {
                return;
            }

            sessionHost = host;
            if (!host.WarehouseBypassEnabled)
            {
                if (bagSessionOpen || HeartopiaComplete.warehouseHomelandSpoofActive)
                {
                    EndBagSession(host);
                }

                unlockPending = false;
                unlockPendingSince = -1f;
                nextUnlockRetryAt = -999f;
                return;
            }

            host.EnsureWarehouseHomelandHook();
            EnsureSessionHooks(host);

            if (!host.IsWorldReady)
            {
                if (bagSessionOpen || HeartopiaComplete.warehouseHomelandSpoofActive)
                {
                    EndBagSession(host);
                }

                return;
            }

            float now = Time.unscaledTime;
            if (unlockPending && unlockPendingSince >= 0f && now >= unlockPendingSince + UnlockRetryWindowSeconds)
            {
                unlockPending = false;
                unlockPendingSince = -1f;
                nextUnlockRetryAt = -999f;
                if (!loggedUnlockGiveUp)
                {
                    loggedUnlockGiveUp = true;
                    ModLogger.Msg("[WarehouseBypass] Open unlock stopped retrying — bag was not Opened with its tab ready.");
                }
            }

            bool hooksLive = SessionHooksLive(host);
            bool dueFallback = false;
            if (!hooksLive && now >= nextFallbackProbeAt)
            {
                nextFallbackProbeAt = now + FallbackProbeInterval;
                dueFallback = true;
            }

            bool dueRetry = unlockPending && now >= nextUnlockRetryAt;
            if (!sessionCatchUp && !dueRetry && !dueFallback)
            {
                return;
            }

            bool catchUp = sessionCatchUp;
            sessionCatchUp = false;
            if (dueRetry)
            {
                nextUnlockRetryAt = now + UnlockRetryGapSeconds;
            }

            CommitResult result = TryCommitSession(host, forceUi: true);
            if (result == CommitResult.Settled)
            {
                unlockPending = false;
                unlockPendingSince = -1f;
                nextUnlockRetryAt = -999f;
            }
            else if (result == CommitResult.RetrySoon || (catchUp && result == CommitResult.NotReady))
            {
                ArmUnlockRetry(now);
            }
        }

        private static void EnsureSessionHooks(HeartopiaComplete host)
        {
            if (hooksRegistered)
            {
                return;
            }

            hooksRegistered = true;
            bool ok = host.RegisterGameEventHook(PanelOpenEventName, 0, OnWarehousePanelEvent)
                && host.RegisterGameEventHook(PanelClosingEventName, 0, OnWarehousePanelEvent)
                && host.RegisterGameEventHook(PanelCloseEventName, 0, OnWarehousePanelEvent)
                && host.RegisterGameEventHook(PanelVisibilityEventName, 0, OnWarehousePanelEvent)
                && host.RegisterGameEventHook(HomelandEventName, 0, OnWarehouseHomelandEvent);
            if (!ok)
            {
                if (!loggedHooksRefused)
                {
                    loggedHooksRefused = true;
                    ModLogger.Msg("[WarehouseBypass] UI panel event hooks refused — 0.75 s bag probe stays until they install.");
                }

                return;
            }

            if (!loggedHooksRegistered)
            {
                loggedHooksRegistered = true;
                ModLogger.Msg("[WarehouseBypass] Bag session hooks registered (UIPanel open/closing/close/visibility + RefreshInHomelandEvent).");
            }
        }

        private static bool SessionHooksLive(HeartopiaComplete host)
        {
            if (sessionHooksLiveCached)
            {
                return true;
            }

            sessionHooksLiveCached = host.IsGameEventHookInstalled(PanelOpenEventName)
                && host.IsGameEventHookInstalled(PanelClosingEventName)
                && host.IsGameEventHookInstalled(PanelCloseEventName)
                && host.IsGameEventHookInstalled(PanelVisibilityEventName);
            if (sessionHooksLiveCached)
            {
                ModLogger.Msg("[WarehouseBypass] Bag session hooks installed — closed-bag probe off.");
            }

            return sessionHooksLiveCached;
        }

        // panelType on these events is a System.Type the hook cannot read. Any panel signal
        // probes BagPanel once. Closing clears the spoof as soon as GetView drops the view.
        private static void OnWarehousePanelEvent(HeartopiaComplete.GameEventSnapshot snap)
        {
            HeartopiaComplete host = sessionHost;
            if (host == null || !host.WarehouseBypassEnabled || !host.IsWorldReady)
            {
                return;
            }

            CommitResult result = TryCommitSession(host, forceUi: false);
            if (result == CommitResult.Settled)
            {
                unlockPending = false;
                unlockPendingSince = -1f;
                nextUnlockRetryAt = -999f;
            }
            else
            {
                // One missed probe must not drop the open. Unavailable and Opening both retry
                // inside the short window; a settled close does not.
                ArmUnlockRetry(Time.unscaledTime);
            }
        }

        // Game BagPanel.RefreshInHomeLandEvent runs inside the dispatch trampoline, before this
        // drain. Re-apply once when that call may have locked the tab (spoof was still false).
        private static void OnWarehouseHomelandEvent(HeartopiaComplete.GameEventSnapshot snap)
        {
            HeartopiaComplete host = sessionHost;
            if (host == null || !host.WarehouseBypassEnabled || !host.IsWorldReady)
            {
                return;
            }

            if (!bagSessionOpen && !HeartopiaComplete.warehouseHomelandSpoofActive)
            {
                return;
            }

            CommitResult result = TryCommitSession(host, forceUi: true);
            if (result == CommitResult.RetrySoon)
            {
                ArmUnlockRetry(Time.unscaledTime);
            }
        }

        private static void ArmUnlockRetry(float now)
        {
            if (!unlockPending || unlockPendingSince < 0f)
            {
                unlockPendingSince = now;
                nextUnlockRetryAt = now;
                loggedUnlockGiveUp = false;
            }

            unlockPending = true;
        }

        private static CommitResult TryCommitSession(HeartopiaComplete host, bool forceUi)
        {
            HeartopiaComplete.WarehouseBagSessionProbe probe = host.ModProbeWarehouseBagSession();
            switch (probe)
            {
                case HeartopiaComplete.WarehouseBagSessionProbe.Unavailable:
                    return CommitResult.NotReady;
                case HeartopiaComplete.WarehouseBagSessionProbe.Opening:
                    return CommitResult.RetrySoon;
                case HeartopiaComplete.WarehouseBagSessionProbe.NotOpen:
                case HeartopiaComplete.WarehouseBagSessionProbe.OpenHidden:
                    EndBagSession(host);
                    return CommitResult.Settled;
                case HeartopiaComplete.WarehouseBagSessionProbe.OpenVisible:
                    HeartopiaComplete.warehouseHomelandSpoofActive = true;
                    bool rising = !bagSessionOpen;
                    if (rising)
                    {
                        bagSessionOpen = true;
                        unlockApplied = false;
                        loggedUnlockGiveUp = false;
                        InvalidateBagUiWalkCache();
                        ModLogger.Msg("[WarehouseBypass] Bag session open — homeland spoof on.");
                    }

                    // A later panel signal must not cancel a ban/tab edit that has not landed,
                    // and must not repeat it once it has. Homeland passes forceUi.
                    if ((rising || forceUi || !unlockApplied) && !ApplyUnlock(host))
                    {
                        return CommitResult.RetrySoon;
                    }

                    unlockApplied = true;
                    return CommitResult.Settled;
                default:
                    return CommitResult.NotReady;
            }
        }

        private static void EndBagSession(HeartopiaComplete host)
        {
            bool wasOpen = bagSessionOpen || HeartopiaComplete.warehouseHomelandSpoofActive;
            HeartopiaComplete.warehouseHomelandSpoofActive = false;
            bagSessionOpen = false;
            unlockApplied = false;
            if (!wasOpen || host == null)
            {
                return;
            }

            host.ModWarehouseOnBagClosed();
            ModLogger.Msg("[WarehouseBypass] Bag session closed — homeland spoof off.");
        }

        private static bool ApplyUnlock(HeartopiaComplete host)
        {
            bool banHidden = false;
            bool itemSelected = false;
            if (HeartopiaComplete.ModTryUnityFindActiveBagPanel(out GameObject bag) && bag != null)
            {
                BindUiCacheToBag(bag);
                banHidden = TryHideBanOverlay(bag.transform);
                TryEnableWarehouseTabUnity(bag.transform);
                itemSelected = QueryItemSelected(bag.transform);
                if (banHidden && !loggedArchitectureNote)
                {
                    loggedArchitectureNote = true;
                    ModLogger.Msg("[WarehouseBypass] UI bypass applied for this bag session (ban hidden, warehouse tab enabled).");
                }
            }

            bool monoOk = host.ModTryEnableWarehouseTabViaMono(itemSelected);
            return monoOk && banHidden;
        }

        private static void BindUiCacheToBag(GameObject bag)
        {
            int id = bag.GetInstanceID();
            if (id == cachedUiBagId)
            {
                return;
            }

            InvalidateBagUiWalkCache();
            cachedUiBagId = id;
        }

        private static void InvalidateBagUiWalkCache()
        {
            cachedUiBagId = 0;
            cachedBanTransform = null;
            cachedWarehouseTab = null;
            cachedWarehouseGraphics = null;
            cachedWarehouseButtons = null;
            cachedTipTransform = null;
            cachedMicroHomelandTransform = null;
        }

        private static bool QueryItemSelected(Transform bagRoot)
        {
            if (cachedTipTransform == null)
            {
                cachedTipTransform = FindChildTransformByName(bagRoot, "tip@w");
            }

            if (cachedMicroHomelandTransform == null)
            {
                cachedMicroHomelandTransform = FindChildTransformByName(bagRoot, "microHomeland@w");
            }

            return IsCachedTooltipActive(cachedTipTransform) || IsCachedTooltipActive(cachedMicroHomelandTransform);
        }

        private static bool IsCachedTooltipActive(Transform tip)
        {
            return tip != null && tip.gameObject.activeInHierarchy;
        }

        private static bool TryHideBanOverlay(Transform bagRoot)
        {
            if (cachedBanTransform == null)
            {
                cachedBanTransform = bagRoot.Find(BanButtonRelativePath) ?? FindChildTransformByName(bagRoot, "ban@btn");
                if (cachedBanTransform == null)
                {
                    return false;
                }
            }

            Transform banTransform = cachedBanTransform;
            if (banTransform == null)
            {
                return false;
            }

            banTransform.gameObject.SetActive(false);
            Button banButton = banTransform.GetComponent<Button>();
            if (banButton != null)
            {
                banButton.interactable = false;
            }

            Graphic banGraphic = banTransform.GetComponent<Graphic>();
            if (banGraphic != null)
            {
                banGraphic.raycastTarget = false;
            }

            return true;
        }

        private static void TryEnableWarehouseTabUnity(Transform bagRoot)
        {
            if (cachedWarehouseTab != null && cachedWarehouseGraphics != null && cachedWarehouseButtons != null)
            {
                ApplyCachedWarehouseTabInteractable();
                return;
            }

            Transform tabBarTransform = bagRoot.Find(TabBarRelativePath) ?? FindChildTransformByName(bagRoot, "tabBar@w");
            if (tabBarTransform == null || tabBarTransform.childCount < 2)
            {
                return;
            }

            Transform warehouseTabTransform = tabBarTransform.GetChild(1);
            cachedWarehouseTab = warehouseTabTransform;
            cachedWarehouseGraphics = warehouseTabTransform.GetComponentsInChildren<Graphic>(true);
            cachedWarehouseButtons = warehouseTabTransform.GetComponentsInChildren<Button>(true);
            ApplyCachedWarehouseTabInteractable();
        }

        private static void ApplyCachedWarehouseTabInteractable()
        {
            Graphic[] graphics = cachedWarehouseGraphics;
            if (graphics != null)
            {
                for (int i = 0; i < graphics.Length; i++)
                {
                    Graphic graphic = graphics[i];
                    if (graphic != null)
                    {
                        graphic.raycastTarget = true;
                    }
                }
            }

            Button[] buttons = cachedWarehouseButtons;
            if (buttons != null)
            {
                for (int i = 0; i < buttons.Length; i++)
                {
                    Button button = buttons[i];
                    if (button != null)
                    {
                        button.interactable = true;
                    }
                }
            }
        }

        internal static Transform FindChildTransformByName(Transform root, string nameFragment)
        {
            if (root == null || string.IsNullOrEmpty(nameFragment))
            {
                return null;
            }

            if (root.name.IndexOf(nameFragment, StringComparison.OrdinalIgnoreCase) >= 0)
            {
                return root;
            }

            for (int i = 0; i < root.childCount; i++)
            {
                Transform found = FindChildTransformByName(root.GetChild(i), nameFragment);
                if (found != null)
                {
                    return found;
                }
            }

            return null;
        }
    }
}
