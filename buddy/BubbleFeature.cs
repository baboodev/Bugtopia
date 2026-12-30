using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using UnityEngine;

namespace HeartopiaMod
{
    public partial class HeartopiaComplete
    {
        // Bubble position is server-authoritative (the server spawns bubble ECS entities and syncs them
        // to the client via BubbleSyncSystem; daily/fishing-ship bubbles have no client-side request to
        // intercept, and the client senders CreateActivityBubble/CreateBubble are just requests). The
        // native-detour approaches to reposition the game's own bubbles either never fired (hook on the
        // unmanaged thunk) or hard-crashed (detour on the JITed body), so they were removed. The only
        // safe thing the mod can do is invoke CreateActivityBubble/CreateBubble ITSELF at the player
        // position — which is what Fast Bubble Gen and the spawn-bubble hotkey do.
        private const float BubbleSpawnHeightOffset = 0.35f;

        private bool bubbleMonoResolverLogged = false;
        private IntPtr bubbleMonoCreateActivityBubbleMethodPtr = IntPtr.Zero;
        private IntPtr bubbleMonoCreateBubbleMethodPtr = IntPtr.Zero;
        private IntPtr bubbleMonoActivityEventTimeCounterFieldPtr = IntPtr.Zero;
        private float bubbleSpawnRateAccumulator = 0f;
        private float nextBubbleFeaturePatchAttemptAt = -999f;
        private const float BubbleFeaturePatchRetryIntervalSeconds = 5f;

        // ActivityEventCreateMode values that may drive CreateActivityBubble / CreateBubble.
        // SeaFishing is 1 and stays excluded; BubbleParty is 4 and stays excluded.
        private const int BubbleActivityCreateModeFishTide = 2;
        private const int BubbleActivityCreateModeGlowwormParty = 3;
        private const int BubbleActivityCreateModeBirdWatchingParty = 8;
        private const int BubbleActivityCreateModePollutantCleanup = 9;

        // ActivityStatusType. Skip Ending (3) and anything else.
        private const int BubbleActivityStatusPreparing = 1;
        private const int BubbleActivityStatusPlaying = 2;

        private const string BubbleJoinActivityUiTipEventName = "XDTDataAndProtocol.Events.JoinActivityUITipEvent";
        private const int BubbleJoinActivityUiTipEventBytes = 4;
        private const string BubbleQuitActivityEventName = "XDTDataAndProtocol.Events.QuitActivityEvent";
        private const string BubbleFriendDataUpdatedEventName = "XDTDataAndProtocol.Events.FriendDataUpdatedEvent";
        private const int BubbleFriendDataUpdatedEventBytes = 8;

        // Cached gate. Only the int and the bools cross frames — never an ActivityEventInfo or table row.
        private bool bubbleActivityAllowed;
        private bool bubbleActivityWasInActivity;
        private bool bubbleActivityParticipantsReady;
        private bool bubbleActivityHasOtherParticipants;
        private int bubbleActivityStaticId;
        private int bubbleActivityGateEpoch = -1;
        private bool bubbleActivityJoinHookRegistered;
        private bool bubbleActivityQuitHookRegistered;
        private bool bubbleActivitySelfHookRegistered;
        private bool bubbleActivityFriendHookRegistered;
        private bool bubbleActivityGateResolveLogged;
        private IntPtr bubbleActivityTableDataClass = IntPtr.Zero;
        private IntPtr bubbleActivityGetEventMethod = IntPtr.Zero;
        private IntPtr bubbleActivityIsSelfInActivityMethod = IntPtr.Zero;
        private IntPtr bubbleActivityGetAllInfoMethod = IntPtr.Zero;
        private IntPtr bubbleActivityCheckPlayerMethod = IntPtr.Zero;
        private IntPtr bubbleFriendServiceClass = IntPtr.Zero;
        private IntPtr bubbleFriendGetFriendsMethod = IntPtr.Zero;
        private IntPtr bubblePlayerProtocolClass = IntPtr.Zero;
        private IntPtr bubbleTryGetPlayerShortIdMethod = IntPtr.Zero;

        private void InitializeBubbleFeature()
        {
            this.nextBubbleFeaturePatchAttemptAt = -999f;
            this.RegisterWorldReadyCallback("BubbleActivityGate", this.OnBubbleActivityGateWorldReady);
        }

        // Resolve the Mono spawn methods sooner (called when Fast Bubble Gen is toggled on).
        private void RequestBubbleFeatureImmediateRetry()
        {
            this.nextBubbleFeaturePatchAttemptAt = -999f;
        }

        private void ProcessBubbleFeatureOnUpdate()
        {
            // Fast Bubble Gen: spawn bubbles at the player on a custom rate.
            this.ProcessBubbleFeatureMonoRuntimeEffects();

            // Resolve the Mono spawn methods once (needed by Fast Bubble Gen + the spawn-bubble hotkey).
            if (this.bubbleMonoCreateActivityBubbleMethodPtr != IntPtr.Zero
                || this.bubbleMonoCreateBubbleMethodPtr != IntPtr.Zero)
            {
                return;
            }

            // World-ready gate (LoadingClosedEvent) — the bubble/activity classes only exist in a
            // live world, and the 5 s retry otherwise starts on the login screen.
            if (!this.IsWorldReady || Time.unscaledTime < this.nextBubbleFeaturePatchAttemptAt)
            {
                return;
            }

            this.nextBubbleFeaturePatchAttemptAt = Time.unscaledTime + BubbleFeaturePatchRetryIntervalSeconds;

            try
            {
                this.TryResolveBubbleFeatureMono();
            }
            catch (Exception ex)
            {
                ModLogger.Msg("[BubbleFeature] Mono resolve attempt failed: " + ex.Message);
            }
        }

        private void TryResolveBubbleFeatureMono()
        {
            if (!this.EnsureAuraMonoApiReady() || !this.AttachAuraMonoThread())
            {
                return;
            }

            try
            {
                if (this.bubbleMonoCreateActivityBubbleMethodPtr == IntPtr.Zero)
                {
                    IntPtr activityProtocolClass = this.FindAuraMonoClassByFullName(
                        "XDTDataAndProtocol.ProtocolService.ActivityEvent.ActivityEventProtocolManager");
                    if (activityProtocolClass != IntPtr.Zero)
                    {
                        this.bubbleMonoCreateActivityBubbleMethodPtr = this.FindAuraMonoMethodOnHierarchy(
                            activityProtocolClass,
                            "CreateActivityBubble",
                            1);
                    }
                }

                if (this.bubbleMonoCreateBubbleMethodPtr == IntPtr.Zero)
                {
                    IntPtr bubbleProtocolClass = this.FindAuraMonoClassByFullName(
                        "XDTDataAndProtocol.ProtocolService.Bubble.BubbleProtocolManager");
                    if (bubbleProtocolClass != IntPtr.Zero)
                    {
                        this.bubbleMonoCreateBubbleMethodPtr = this.FindAuraMonoMethodOnHierarchy(
                            bubbleProtocolClass,
                            "CreateBubble",
                            1);
                    }
                }

                if (this.bubbleMonoActivityEventTimeCounterFieldPtr == IntPtr.Zero)
                {
                    IntPtr moduleClass = this.FindAuraMonoClassByFullName(
                        "XDTLevelAndEntity.Game.Module.ActivityEvent.ActivityEventModule");
                    if (moduleClass != IntPtr.Zero)
                    {
                        this.bubbleMonoActivityEventTimeCounterFieldPtr = this.FindAuraMonoFieldOnHierarchy(
                            moduleClass,
                            "_timeCounter");
                        if (this.bubbleMonoActivityEventTimeCounterFieldPtr == IntPtr.Zero)
                        {
                            this.bubbleMonoActivityEventTimeCounterFieldPtr = this.FindAuraMonoFieldOnHierarchy(
                                moduleClass,
                                "timeCounter");
                        }
                    }
                }

                if (!this.bubbleMonoResolverLogged
                    && (this.bubbleMonoCreateActivityBubbleMethodPtr != IntPtr.Zero
                        || this.bubbleMonoCreateBubbleMethodPtr != IntPtr.Zero))
                {
                    this.bubbleMonoResolverLogged = true;
                    ModLogger.Msg(string.Format(
                        "[BubbleFeature] Mono resolver ready: CreateActivityBubble={0}, CreateBubble={1}, ActivityEvent._timeCounter={2}",
                        this.bubbleMonoCreateActivityBubbleMethodPtr != IntPtr.Zero,
                        this.bubbleMonoCreateBubbleMethodPtr != IntPtr.Zero,
                        this.bubbleMonoActivityEventTimeCounterFieldPtr != IntPtr.Zero));
                }
            }
            catch (Exception ex)
            {
                ModLogger.Msg("[BubbleFeature] Mono resolver failed: " + ex.Message);
            }
        }

        private void ProcessBubbleFeatureMonoRuntimeEffects()
        {
            if (!this.fastBubbleGenEnabled)
            {
                return;
            }

            if (!this.EnsureAuraMonoApiReady() || !this.AttachAuraMonoThread())
            {
                return;
            }

            this.TryProcessBubbleSpawnRateViaMono();
        }

        private unsafe void TryProcessBubbleSpawnRateViaMono()
        {
            // fastBubbleGenEnabled already passed in the caller. Outside an allowed activity, leave
            // the game's _timeCounter alone and do not send. Leave edges turn the toggle off.
            if (!this.bubbleActivityAllowed)
            {
                return;
            }

            if (!this.AllowBubbleSendByOtherParticipantGate())
            {
                return;
            }

            float ratePerMinute = Mathf.Clamp(this.bubbleBubblesPerMinute, 0f, 100f);
            if (ratePerMinute <= 0f || this.bubbleMonoCreateActivityBubbleMethodPtr == IntPtr.Zero)
            {
                return;
            }

            // Suppress the game's activity-event auto-spawn timer so it doesn't also emit bubbles at
            // random positions while we drive our own at the player. (Value-type write — GC-safe.)
            if (this.bubbleMonoActivityEventTimeCounterFieldPtr != IntPtr.Zero
                && this.TryResolveAuraMonoModule(
                    "XDTLevelAndEntity.Game.Module.ActivityEvent.ActivityEventModule",
                    out IntPtr moduleObj)
                && moduleObj != IntPtr.Zero
                && auraMonoFieldSetValue != null)
            {
                float zero = 0f;
                auraMonoFieldSetValue(moduleObj, this.bubbleMonoActivityEventTimeCounterFieldPtr, (IntPtr)(&zero));
            }

            float deltaSeconds = Mathf.Max(Time.deltaTime, 0f);
            this.bubbleSpawnRateAccumulator += ratePerMinute / 60f * deltaSeconds;

            while (this.bubbleSpawnRateAccumulator >= 1f)
            {
                if (!this.TryInvokeMonoCreateActivityBubbleAt(BubbleFeaturePatches.GetSpawnPositionAtPlayer()))
                {
                    break;
                }

                this.bubbleSpawnRateAccumulator -= 1f;
            }
        }

        private unsafe bool TryInvokeMonoCreateActivityBubbleAt(Vector3 spawn)
        {
            return this.TryInvokeMonoVector3BubbleMethod(this.bubbleMonoCreateActivityBubbleMethodPtr, spawn);
        }

        private unsafe bool TryInvokeMonoCreateBubbleAt(Vector3 spawn)
        {
            return this.TryInvokeMonoVector3BubbleMethod(this.bubbleMonoCreateBubbleMethodPtr, spawn);
        }

        private unsafe bool TryInvokeMonoVector3BubbleMethod(IntPtr methodPtr, Vector3 spawn)
        {
            if (methodPtr == IntPtr.Zero
                || auraMonoRuntimeInvoke == null
                || !this.AttachAuraMonoThread()
                || spawn == Vector3.zero)
            {
                return false;
            }

            try
            {
                IntPtr exc = IntPtr.Zero;
                IntPtr* args = stackalloc IntPtr[1];
                args[0] = (IntPtr)(&spawn);
                auraMonoRuntimeInvoke(methodPtr, IntPtr.Zero, (IntPtr)args, ref exc);
                return exc == IntPtr.Zero;
            }
            catch
            {
                return false;
            }
        }

        /// <summary>Keybind: spawn one bubble at the player.</summary>
        public bool TrySpawnBubbleOnKeybind()
        {
            if (!this.bubbleActivityAllowed)
            {
                return false;
            }

            if (!this.AllowBubbleSendByOtherParticipantGate())
            {
                return false;
            }

            if (!this.EnsureAuraMonoApiReady() || !this.AttachAuraMonoThread())
            {
                return false;
            }

            if (this.bubbleMonoCreateActivityBubbleMethodPtr == IntPtr.Zero
                && this.bubbleMonoCreateBubbleMethodPtr == IntPtr.Zero)
            {
                this.TryResolveBubbleFeatureMono();
            }

            Vector3 spawn = BubbleFeaturePatches.GetSpawnPositionAtPlayer();
            if (spawn == Vector3.zero)
            {
                return false;
            }

            if (this.TryInvokeMonoCreateActivityBubbleAt(spawn))
            {
                return true;
            }

            return this.TryInvokeMonoCreateBubbleAt(spawn);
        }

        // Hooks plus one joined-already read. False only while Mono or pinning is not ready, or a
        // hook has not been recorded yet, so the gate retries. An empty activity list is a finished
        // attempt: the cached id stays 0 and the next membership event can retry the walk.
        private bool OnBubbleActivityGateWorldReady()
        {
            int epoch = this.WorldReadyEpoch;
            if (this.bubbleActivityGateEpoch != epoch)
            {
                this.bubbleActivityGateEpoch = epoch;
                // World teardown while still inside an activity is a leave: drop the toggle so a
                // later join cannot resume generation from a leftover ON state.
                if (this.bubbleActivityWasInActivity || this.bubbleActivityAllowed)
                {
                    this.DisableFastBubbleGenToggle();
                }

                this.ClearBubbleActivityGate();
            }

            if (!this.EnsureAuraMonoApiReady() || !this.AttachAuraMonoThread()
                || !AuraMonoPinningAvailable || !AuraMonoGameDataLive)
            {
                return false;
            }

            this.TryResolveBubbleActivityGateMethods();
            this.EnsureBubbleActivityGateHooks();
            if (!this.bubbleActivityJoinHookRegistered
                || !this.bubbleActivityQuitHookRegistered
                || !this.bubbleActivitySelfHookRegistered
                || !this.bubbleActivityFriendHookRegistered)
            {
                return false;
            }

            if (!this.bubbleActivityGateResolveLogged
                && (this.bubbleActivityIsSelfInActivityMethod == IntPtr.Zero
                    || this.bubbleActivityGetAllInfoMethod == IntPtr.Zero
                    || this.bubbleActivityCheckPlayerMethod == IntPtr.Zero
                    || this.bubbleActivityGetEventMethod == IntPtr.Zero))
            {
                this.bubbleActivityGateResolveLogged = true;
                ModLogger.Msg("[BubbleFeature] Activity gate methods incomplete: IsSelfInActivity="
                    + (this.bubbleActivityIsSelfInActivityMethod != IntPtr.Zero)
                    + " GetAllActivityEventInfo=" + (this.bubbleActivityGetAllInfoMethod != IntPtr.Zero)
                    + " CheckPlayerInActivity=" + (this.bubbleActivityCheckPlayerMethod != IntPtr.Zero)
                    + " GetActivityEvent=" + (this.bubbleActivityGetEventMethod != IntPtr.Zero));
            }

            if (this.bubbleActivityStaticId == 0)
            {
                try
                {
                    this.TryReadJoinedBubbleActivity();
                }
                catch (Exception ex)
                {
                    ModLogger.Msg("[BubbleFeature] Joined-activity read failed: " + ex.Message);
                }
            }

            return true;
        }

        private void TryResolveBubbleActivityGateMethods()
        {
            if (this.activityEventSystemClass == IntPtr.Zero)
            {
                this.activityEventSystemClass = this.FindAuraMonoClassByFullName(
                    "XDTGameSystem.GameplaySystem.ActivityEvent.ActivityEventSystem");
                if (this.activityEventSystemClass == IntPtr.Zero)
                {
                    this.activityEventSystemClass = this.FindAuraMonoClassAcrossLoadedAssemblies(
                        "XDTGameSystem.GameplaySystem.ActivityEvent",
                        "ActivityEventSystem");
                }
            }

            if (this.activityEventSystemClass != IntPtr.Zero)
            {
                if (this.bubbleActivityIsSelfInActivityMethod == IntPtr.Zero)
                {
                    this.bubbleActivityIsSelfInActivityMethod = this.FindAuraMonoMethodOnHierarchy(
                        this.activityEventSystemClass, "IsSelfInActivity", 0);
                }

                if (this.bubbleActivityGetAllInfoMethod == IntPtr.Zero)
                {
                    this.bubbleActivityGetAllInfoMethod = this.FindAuraMonoMethodOnHierarchy(
                        this.activityEventSystemClass, "GetAllActivityEventInfo", 0);
                }

                if (this.bubbleActivityCheckPlayerMethod == IntPtr.Zero)
                {
                    this.bubbleActivityCheckPlayerMethod = this.FindAuraMonoMethodOnHierarchy(
                        this.activityEventSystemClass, "CheckPlayerInActivity", 2);
                }
            }

            if (this.bubbleActivityGetEventMethod == IntPtr.Zero)
            {
                if (this.bubbleActivityTableDataClass == IntPtr.Zero)
                {
                    this.bubbleActivityTableDataClass = this.FindAuraMonoTableDataClass();
                    if (this.bubbleActivityTableDataClass == IntPtr.Zero)
                    {
                        this.bubbleActivityTableDataClass = this.FindAuraMonoClassAcrossLoadedAssemblies(
                            string.Empty, "TableData");
                    }
                }

                if (this.bubbleActivityTableDataClass != IntPtr.Zero)
                {
                    this.bubbleActivityGetEventMethod = this.FindAuraMonoMethodOnHierarchy(
                        this.bubbleActivityTableDataClass, "GetActivityEvent", 2);
                }
            }

            this.TryResolveBubbleStarredFriendGateMethods();
        }

        private void TryResolveBubbleStarredFriendGateMethods()
        {
            if (this.bubbleFriendServiceClass == IntPtr.Zero)
            {
                this.bubbleFriendServiceClass = this.FindAuraMonoClassByFullName(
                    "XDTDataAndProtocol.ProtocolService.Social.IFriendService");
                if (this.bubbleFriendServiceClass == IntPtr.Zero)
                {
                    this.bubbleFriendServiceClass = this.FindAuraMonoClassAcrossLoadedAssemblies(
                        "XDTDataAndProtocol.ProtocolService.Social",
                        "IFriendService");
                }
            }

            if (this.bubbleFriendGetFriendsMethod == IntPtr.Zero)
            {
                if (this.bubbleFriendServiceClass != IntPtr.Zero)
                {
                    this.bubbleFriendGetFriendsMethod = this.FindAuraMonoMethodOnHierarchy(
                        this.bubbleFriendServiceClass, "GetFriends", 0);
                }

                if (this.bubbleFriendGetFriendsMethod == IntPtr.Zero)
                {
                    IntPtr friendClientClass = this.FindAuraMonoClassByFullName(
                        "ClientSystem.Social.Friend.FriendClientService");
                    if (friendClientClass == IntPtr.Zero)
                    {
                        friendClientClass = this.FindAuraMonoClassAcrossLoadedAssemblies(
                            "ClientSystem.Social.Friend",
                            "FriendClientService");
                    }

                    if (friendClientClass != IntPtr.Zero)
                    {
                        this.bubbleFriendGetFriendsMethod = this.FindAuraMonoMethodOnHierarchy(
                            friendClientClass, "GetFriends", 0);
                    }
                }
            }

            if (this.bubblePlayerProtocolClass == IntPtr.Zero)
            {
                this.bubblePlayerProtocolClass = this.FindAuraMonoClassByFullName(
                    "XDTDataAndProtocol.ProtocolService.Player.PlayerProtocolManager");
                if (this.bubblePlayerProtocolClass == IntPtr.Zero)
                {
                    this.bubblePlayerProtocolClass = this.FindAuraMonoClassAcrossLoadedAssemblies(
                        "XDTDataAndProtocol.ProtocolService.Player",
                        "PlayerProtocolManager");
                }
            }

            if (this.bubblePlayerProtocolClass != IntPtr.Zero
                && this.bubbleTryGetPlayerShortIdMethod == IntPtr.Zero)
            {
                this.bubbleTryGetPlayerShortIdMethod = this.FindAuraMonoMethodOnHierarchy(
                    this.bubblePlayerProtocolClass, "TryGetPlayerShortId", 2);
            }
        }

        private void EnsureBubbleActivityGateHooks()
        {
            if (!this.bubbleActivityJoinHookRegistered)
            {
                this.bubbleActivityJoinHookRegistered = this.RegisterGameEventHook(
                    BubbleJoinActivityUiTipEventName,
                    BubbleJoinActivityUiTipEventBytes,
                    this.OnBubbleActivityJoinTip);
            }

            if (!this.bubbleActivityQuitHookRegistered)
            {
                this.bubbleActivityQuitHookRegistered = this.RegisterGameEventHook(
                    BubbleQuitActivityEventName,
                    0,
                    this.OnBubbleActivityQuit);
            }

            // Append. Auto-decline owns this event at 0 bytes and reward auto-claim at 64.
            // Re-registering at 64 grows the shared snapshot and does not replace their handlers.
            if (!this.bubbleActivitySelfHookRegistered)
            {
                this.bubbleActivitySelfHookRegistered = this.RegisterGameEventHook(
                    ActivitySelfChangedEventName,
                    ActivityRewardSelfChangedPayloadBytes,
                    this.OnBubbleActivitySelfChanged);
            }

            if (!this.bubbleActivityFriendHookRegistered)
            {
                this.bubbleActivityFriendHookRegistered = this.RegisterGameEventHook(
                    BubbleFriendDataUpdatedEventName,
                    BubbleFriendDataUpdatedEventBytes,
                    this.OnBubbleFriendDataUpdated);
            }
        }

        private void ClearBubbleActivityGate()
        {
            this.bubbleActivityStaticId = 0;
            this.bubbleActivityAllowed = false;
            this.bubbleActivityWasInActivity = false;
            this.bubbleActivityParticipantsReady = false;
            this.bubbleActivityHasOtherParticipants = false;
        }

        // Leave must flip the persisted toggle, not only skip generation. The Features Main
        // checkbox re-syncs from this field; SaveKeybinds keeps the next session off as well.
        private void DisableFastBubbleGenToggle()
        {
            if (!this.fastBubbleGenEnabled)
            {
                return;
            }

            this.fastBubbleGenEnabled = false;
            this.bubbleSpawnRateAccumulator = 0f;
            try { this.SaveKeybinds(false); } catch { }
        }

        private void LeaveBubbleActivityGate()
        {
            this.DisableFastBubbleGenToggle();
            this.ClearBubbleActivityGate();
        }

        private void OnBubbleActivityJoinTip(GameEventSnapshot e)
        {
            int staticId = e.ReadInt32(0);
            this.ApplyBubbleActivityStaticId(staticId);
        }

        private void OnBubbleActivityQuit(GameEventSnapshot e)
        {
            // The event itself is the leave edge. ActivityEventInfo on the payload is not read.
            this.LeaveBubbleActivityGate();
        }

        // hasValue sits at payload offset 0 (corefx Nullable). Non-zero means the activity ended.
        // A zero payload can be dispatched before IsSelfInActivity is published, and the join tip
        // may already have stored the id in that same dispatch. A bare false does not clear.
        private void OnBubbleActivitySelfChanged(GameEventSnapshot e)
        {
            if (e.ReadByte(0) != 0)
            {
                this.LeaveBubbleActivityGate();
                return;
            }

            if (!this.TryReadBubbleActivityIsSelfInActivity(out bool inActivity))
            {
                return;
            }

            if (inActivity)
            {
                this.bubbleActivityWasInActivity = true;
                if (this.bubbleActivityStaticId == 0)
                {
                    this.TryReadJoinedBubbleActivity();
                }
                else
                {
                    this.RefreshBubbleActivityOtherParticipantGate();
                }

                return;
            }

            if (this.bubbleActivityWasInActivity)
            {
                this.LeaveBubbleActivityGate();
            }
        }

        private void OnBubbleFriendDataUpdated(GameEventSnapshot e)
        {
            if (!this.fastBubbleGenEnabled
                || !this.bubbleStopGenIfOtherParticipants
                || !this.bubbleKeepActiveIfStarredFriendsOnly)
            {
                return;
            }

            this.RefreshBubbleActivityOtherParticipantGate();
        }

        private bool TryReadBubbleActivityIsSelfInActivity(out bool inActivity)
        {
            inActivity = false;
            this.TryResolveBubbleActivityGateMethods();
            if (this.bubbleActivityIsSelfInActivityMethod == IntPtr.Zero
                || this.activityEventSystemClass == IntPtr.Zero
                || !this.EnsureAuraMonoApiReady()
                || !this.AttachAuraMonoThread()
                || !AuraMonoPinningAvailable
                || auraMonoRuntimeInvoke == null)
            {
                return false;
            }

            IntPtr instance = this.TryGetAuraMonoDataModuleInstance(this.activityEventSystemClass);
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

                return this.TryInvokePartySystemBool(
                    instance, this.bubbleActivityIsSelfInActivityMethod, out inActivity);
            }
            finally
            {
                AuraMonoPinFree(pin);
            }
        }

        private void TryReadJoinedBubbleActivity()
        {
            this.TryResolveBubbleActivityGateMethods();
            if (this.bubbleActivityGetAllInfoMethod == IntPtr.Zero
                || this.bubbleActivityCheckPlayerMethod == IntPtr.Zero
                || this.activityEventSystemClass == IntPtr.Zero
                || !this.EnsureAuraMonoApiReady()
                || !this.AttachAuraMonoThread()
                || !AuraMonoPinningAvailable
                || auraMonoRuntimeInvoke == null)
            {
                return;
            }

            if (!this.TryResolveSelfPlayerNetId(out uint selfNetId) || selfNetId == 0U)
            {
                return;
            }

            IntPtr instance = this.TryGetAuraMonoDataModuleInstance(this.activityEventSystemClass);
            if (instance == IntPtr.Zero)
            {
                return;
            }

            int chosenStaticId = 0;
            uint instancePin = AuraMonoPinNew(instance);
            try
            {
                if (instancePin == 0U)
                {
                    return;
                }

                if (!TryAuraInvoke(
                        this.bubbleActivityGetAllInfoMethod, instance, IntPtr.Zero, out IntPtr listObj, out _)
                    || listObj == IntPtr.Zero)
                {
                    return;
                }

                List<IntPtr> items = new List<IntPtr>();
                List<uint> pins = new List<uint>();
                pins.Add(AuraMonoPinNew(listObj));
                try
                {
                    if (pins[0] == 0U
                        || !this.TryEnumerateAuraMonoCollectionItems(listObj, items, pins)
                        || items.Count == 0)
                    {
                        return;
                    }

                    chosenStaticId = this.SelectJoinedBubbleActivityStaticId(instance, items, selfNetId);
                }
                finally
                {
                    FreeAuraMonoPins(pins);
                }
            }
            finally
            {
                AuraMonoPinFree(instancePin);
            }

            if (chosenStaticId != 0)
            {
                this.ApplyBubbleActivityStaticId(chosenStaticId);
            }
        }

        private int SelectJoinedBubbleActivityStaticId(IntPtr instance, List<IntPtr> items, uint selfNetId)
        {
            int chosenStaticId = 0;
            bool chosenPlaying = false;
            for (int i = 0; i < items.Count; i++)
            {
                IntPtr item = items[i];
                if (item == IntPtr.Zero
                    || !this.TryGetMonoUInt32Member(item, "NetId", out uint netId) || netId == 0U
                    || !this.TryGetMonoInt32Member(item, "StaticId", out int staticId) || staticId == 0
                    || !this.TryGetMonoInt32Member(item, "StatusType", out int status))
                {
                    continue;
                }

                if (status != BubbleActivityStatusPreparing && status != BubbleActivityStatusPlaying)
                {
                    continue;
                }

                bool playing = status == BubbleActivityStatusPlaying;
                if (chosenPlaying || (!playing && chosenStaticId != 0))
                {
                    continue;
                }

                if (!this.TryActivityRewardBool2Uint(
                        instance, this.bubbleActivityCheckPlayerMethod, netId, selfNetId, out bool inIt)
                    || !inIt)
                {
                    continue;
                }

                chosenStaticId = staticId;
                chosenPlaying = playing;
            }

            return chosenStaticId;
        }

        private void ApplyBubbleActivityStaticId(int staticId)
        {
            this.bubbleActivityStaticId = staticId;
            this.bubbleActivityAllowed = false;
            this.bubbleActivityParticipantsReady = false;
            this.bubbleActivityHasOtherParticipants = false;
            if (staticId == 0)
            {
                return;
            }

            if (this.TryReadBubbleActivityCreateMode(staticId, out int createMode)
                && IsBubbleActivityCreateModeAllowed(createMode))
            {
                this.bubbleActivityAllowed = true;
                this.RefreshBubbleActivityOtherParticipantGate();
            }
        }

        // Stop on: hold every send until ParticipantPlayers is exact (self present, count ==
        // CurNum). Other PlayerNetIds turn Fast Bubble Gen off, unless Keep Active If Starred
        // Friends Only is also on and every other participant is a starred friend. Stop off
        // skips the participant and friend reads.
        private bool AllowBubbleSendByOtherParticipantGate()
        {
            if (!this.bubbleStopGenIfOtherParticipants)
            {
                return true;
            }

            if (!this.bubbleActivityParticipantsReady)
            {
                this.RefreshBubbleActivityOtherParticipantGate();
            }

            return this.bubbleActivityParticipantsReady && !this.bubbleActivityHasOtherParticipants;
        }

        internal void RefreshBubbleActivityOtherParticipantGate()
        {
            if (!this.bubbleStopGenIfOtherParticipants)
            {
                this.bubbleActivityParticipantsReady = true;
                this.bubbleActivityHasOtherParticipants = false;
                return;
            }

            if (this.bubbleActivityStaticId == 0 || !this.bubbleActivityAllowed)
            {
                this.bubbleActivityParticipantsReady = false;
                this.bubbleActivityHasOtherParticipants = false;
                return;
            }

            if (!this.TryReadBubbleActivityOtherParticipants(out bool othersPresent))
            {
                this.bubbleActivityParticipantsReady = false;
                this.bubbleActivityHasOtherParticipants = false;
                return;
            }

            this.bubbleActivityParticipantsReady = true;
            this.bubbleActivityHasOtherParticipants = othersPresent;
            if (othersPresent)
            {
                this.DisableFastBubbleGenToggle();
            }
        }

        private bool TryReadBubbleActivityOtherParticipants(out bool othersPresent)
        {
            othersPresent = false;
            this.TryResolveBubbleActivityGateMethods();
            if (this.bubbleActivityGetAllInfoMethod == IntPtr.Zero
                || this.bubbleActivityCheckPlayerMethod == IntPtr.Zero
                || this.activityEventSystemClass == IntPtr.Zero
                || this.bubbleActivityStaticId == 0
                || !this.EnsureAuraMonoApiReady()
                || !this.AttachAuraMonoThread()
                || !AuraMonoPinningAvailable
                || auraMonoRuntimeInvoke == null)
            {
                return false;
            }

            if (!this.TryResolveSelfPlayerNetId(out uint selfNetId) || selfNetId == 0U)
            {
                return false;
            }

            IntPtr instance = this.TryGetAuraMonoDataModuleInstance(this.activityEventSystemClass);
            if (instance == IntPtr.Zero)
            {
                return false;
            }

            uint instancePin = AuraMonoPinNew(instance);
            try
            {
                if (instancePin == 0U)
                {
                    return false;
                }

                if (!TryAuraInvoke(
                        this.bubbleActivityGetAllInfoMethod, instance, IntPtr.Zero, out IntPtr listObj, out _)
                    || listObj == IntPtr.Zero)
                {
                    return false;
                }

                List<IntPtr> items = new List<IntPtr>();
                List<uint> pins = new List<uint>();
                pins.Add(AuraMonoPinNew(listObj));
                try
                {
                    if (pins[0] == 0U
                        || !this.TryEnumerateAuraMonoCollectionItems(listObj, items, pins)
                        || items.Count == 0)
                    {
                        return false;
                    }

                    return this.TryReadOtherParticipantsFromActivityList(
                        instance, items, selfNetId, out othersPresent);
                }
                finally
                {
                    FreeAuraMonoPins(pins);
                }
            }
            finally
            {
                AuraMonoPinFree(instancePin);
            }
        }

        private bool TryReadOtherParticipantsFromActivityList(
            IntPtr instance, List<IntPtr> items, uint selfNetId, out bool othersPresent)
        {
            othersPresent = false;
            for (int i = 0; i < items.Count; i++)
            {
                IntPtr item = items[i];
                if (item == IntPtr.Zero
                    || !this.TryGetMonoUInt32Member(item, "NetId", out uint netId) || netId == 0U
                    || !this.TryGetMonoInt32Member(item, "StaticId", out int staticId)
                    || staticId != this.bubbleActivityStaticId
                    || !this.TryGetMonoInt32Member(item, "StatusType", out int status))
                {
                    continue;
                }

                if (status != BubbleActivityStatusPreparing && status != BubbleActivityStatusPlaying)
                {
                    continue;
                }

                if (!this.TryActivityRewardBool2Uint(
                        instance, this.bubbleActivityCheckPlayerMethod, netId, selfNetId, out bool inIt)
                    || !inIt)
                {
                    continue;
                }

                return this.TryReadExactParticipantOthers(item, selfNetId, out othersPresent);
            }

            return false;
        }

        // Exact list: ParticipantPlayers readable, CurNum equals the enumerated count, self is
        // present. A short or self-less list is treated as not yet published.
        private bool TryReadExactParticipantOthers(IntPtr activityInfo, uint selfNetId, out bool othersPresent)
        {
            othersPresent = false;
            if (!this.TryGetMonoInt32Member(activityInfo, "CurNum", out int curNum) || curNum <= 0)
            {
                return false;
            }

            if (!this.TryGetMonoObjectMember(activityInfo, "ParticipantPlayers", out IntPtr playersObj)
                || playersObj == IntPtr.Zero)
            {
                return false;
            }

            List<IntPtr> players = new List<IntPtr>();
            List<uint> pins = new List<uint>();
            pins.Add(AuraMonoPinNew(playersObj));
            try
            {
                if (pins[0] == 0U
                    || !this.TryEnumerateAuraMonoCollectionItems(playersObj, players, pins)
                    || players.Count != curNum)
                {
                    return false;
                }

                bool sawSelf = false;
                bool starredException = this.bubbleStopGenIfOtherParticipants
                    && this.bubbleKeepActiveIfStarredFriendsOnly;
                HashSet<long> starredShortIds = null;
                for (int i = 0; i < players.Count; i++)
                {
                    IntPtr player = players[i];
                    if (player == IntPtr.Zero
                        || !this.TryGetMonoUInt32Member(player, "PlayerNetId", out uint playerNetId)
                        || playerNetId == 0U)
                    {
                        return false;
                    }

                    if (playerNetId == selfNetId)
                    {
                        sawSelf = true;
                        continue;
                    }

                    if (!starredException)
                    {
                        othersPresent = true;
                        continue;
                    }

                    if (starredShortIds == null
                        && !this.TryReadStarredFriendShortIds(out starredShortIds))
                    {
                        return false;
                    }

                    if (!this.TryBubbleResolvePlayerShortId(playerNetId, out long shortId))
                    {
                        return false;
                    }

                    if (!starredShortIds.Contains(shortId))
                    {
                        othersPresent = true;
                    }
                }

                return sawSelf;
            }
            finally
            {
                FreeAuraMonoPins(pins);
            }
        }

        // IFriendService.GetFriends via EcsService.TryGet. FriendProtocolManager.GetFriends is
        // not used: that wrapper returns an empty list when the service is missing.
        private bool TryReadStarredFriendShortIds(out HashSet<long> starredShortIds)
        {
            starredShortIds = null;
            this.TryResolveBubbleStarredFriendGateMethods();
            if (this.bubbleFriendServiceClass == IntPtr.Zero
                || !this.EnsureAuraMonoApiReady()
                || !this.AttachAuraMonoThread()
                || !AuraMonoPinningAvailable
                || auraMonoRuntimeInvoke == null)
            {
                return false;
            }

            if (!this.TryDailyClaimsAuraMonoEcsTryGet(
                    this.bubbleFriendServiceClass, false, out IntPtr serviceObj, out _)
                || serviceObj == IntPtr.Zero)
            {
                return false;
            }

            uint servicePin = AuraMonoPinNew(serviceObj);
            try
            {
                if (servicePin == 0U)
                {
                    return false;
                }

                IntPtr getFriends = this.bubbleFriendGetFriendsMethod;
                if (auraMonoObjectGetClass != null)
                {
                    IntPtr instanceClass = auraMonoObjectGetClass(serviceObj);
                    if (instanceClass != IntPtr.Zero)
                    {
                        IntPtr instanceMethod = this.FindAuraMonoMethodOnHierarchy(
                            instanceClass, "GetFriends", 0);
                        if (instanceMethod != IntPtr.Zero)
                        {
                            getFriends = instanceMethod;
                            this.bubbleFriendGetFriendsMethod = instanceMethod;
                        }
                    }
                }

                if (getFriends == IntPtr.Zero
                    || !TryAuraInvoke(getFriends, serviceObj, IntPtr.Zero, out IntPtr listObj, out _)
                    || listObj == IntPtr.Zero)
                {
                    return false;
                }

                List<IntPtr> items = new List<IntPtr>();
                List<uint> pins = new List<uint>();
                pins.Add(AuraMonoPinNew(listObj));
                try
                {
                    if (pins[0] == 0U)
                    {
                        return false;
                    }

                    int listCount = -1;
                    if (auraMonoObjectGetClass != null)
                    {
                        IntPtr listClass = auraMonoObjectGetClass(listObj);
                        IntPtr getCount = listClass != IntPtr.Zero
                            ? this.FindAuraMonoMethodOnHierarchy(listClass, "get_Count", 0)
                            : IntPtr.Zero;
                        if (getCount != IntPtr.Zero
                            && TryAuraInvoke(getCount, listObj, IntPtr.Zero, out IntPtr countBoxed, out _)
                            && countBoxed != IntPtr.Zero
                            && this.TryUnboxMonoInt32(countBoxed, out int counted)
                            && counted >= 0)
                        {
                            listCount = counted;
                        }
                    }

                    if (listCount == 0)
                    {
                        starredShortIds = new HashSet<long>();
                        return true;
                    }

                    if (!this.TryEnumerateAuraMonoCollectionItems(listObj, items, pins)
                        || items.Count == 0
                        || (listCount >= 0 && items.Count != listCount))
                    {
                        return false;
                    }

                    HashSet<long> starred = new HashSet<long>();
                    for (int i = 0; i < items.Count; i++)
                    {
                        IntPtr friend = items[i];
                        if (friend == IntPtr.Zero
                            || !this.TryReadAuraMonoInt64Field(friend, "ShortId", out long shortId)
                            || shortId == 0L
                            || !this.TryGetMonoBoolMember(friend, "IsStarred", out bool isStarred))
                        {
                            return false;
                        }

                        if (isStarred)
                        {
                            starred.Add(shortId);
                        }
                    }

                    starredShortIds = starred;
                    return true;
                }
                finally
                {
                    FreeAuraMonoPins(pins);
                }
            }
            finally
            {
                AuraMonoPinFree(servicePin);
            }
        }

        // static bool TryGetPlayerShortId(uint netId, out long shortId). Address of long storage
        // matches the Stealth Block invoke; a miss is unread, not "not a starred friend".
        private unsafe bool TryBubbleResolvePlayerShortId(uint netId, out long shortId)
        {
            shortId = 0L;
            this.TryResolveBubbleStarredFriendGateMethods();
            if (this.bubbleTryGetPlayerShortIdMethod == IntPtr.Zero
                || !this.EnsureAuraMonoApiReady()
                || !this.AttachAuraMonoThread()
                || auraMonoRuntimeInvoke == null)
            {
                return false;
            }

            uint netIdArg = netId;
            long resolved = 0L;
            IntPtr* args = stackalloc IntPtr[2];
            args[0] = (IntPtr)(&netIdArg);
            args[1] = (IntPtr)(&resolved);
            if (!TryAuraInvoke(
                    this.bubbleTryGetPlayerShortIdMethod, IntPtr.Zero, (IntPtr)args, out IntPtr boxed, out _)
                || boxed == IntPtr.Zero
                || !this.TryUnboxMonoBoolean(boxed, out bool ok)
                || !ok)
            {
                return false;
            }

            shortId = resolved;
            return shortId != 0L;
        }

        private static bool IsBubbleActivityCreateModeAllowed(int createMode)
        {
            return createMode == BubbleActivityCreateModeFishTide
                || createMode == BubbleActivityCreateModeGlowwormParty
                || createMode == BubbleActivityCreateModeBirdWatchingParty
                || createMode == BubbleActivityCreateModePollutantCleanup;
        }

        // TableData.GetActivityEvent(int id, bool needException). The row is pinned for the field
        // read and released before return.
        private unsafe bool TryReadBubbleActivityCreateMode(int staticId, out int createMode)
        {
            createMode = 0;
            if (staticId == 0)
            {
                return false;
            }

            this.TryResolveBubbleActivityGateMethods();
            if (this.bubbleActivityGetEventMethod == IntPtr.Zero
                || !this.EnsureAuraMonoApiReady()
                || !this.AttachAuraMonoThread()
                || !AuraMonoPinningAvailable)
            {
                return false;
            }

            int id = staticId;
            byte needException = 0;
            IntPtr* args = stackalloc IntPtr[2];
            args[0] = (IntPtr)(&id);
            args[1] = (IntPtr)(&needException);
            if (!TryAuraInvoke(this.bubbleActivityGetEventMethod, IntPtr.Zero, (IntPtr)args, out IntPtr row, out _)
                || row == IntPtr.Zero)
            {
                return false;
            }

            uint pin = AuraMonoPinNew(row);
            try
            {
                if (pin == 0U)
                {
                    return false;
                }

                return this.TryGetMonoInt32Member(row, "createMode", out createMode);
            }
            finally
            {
                AuraMonoPinFree(pin);
            }
        }

        // Player spawn position (always — there is no longer a "spawn at player" toggle; Fast Bubble Gen
        // and the hotkey always spawn at the player).
        public static class BubbleFeaturePatches
        {
            public static Vector3 GetSpawnPositionAtPlayer()
            {
                if (Instance == null)
                {
                    return Vector3.zero;
                }

                GameObject player = Instance.GetPlayerObject();
                if (player == null)
                {
                    return Vector3.zero;
                }

                Vector3 pos = player.transform.position;
                return pos + Vector3.up * BubbleSpawnHeightOffset;
            }
        }
    }
}
