using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;
using UnityEngine.UI;

using Il2CppObject = Il2CppSystem.Object;

namespace HeartopiaMod
{
    public partial class HeartopiaComplete
    {
        private static bool PetPlayLogsEnabled => MasterLogPetPlay;

        private bool petPlayAutoCatEnabled = false;
        private bool petPlayAutoDogEnabled = false;
        private bool petPlayAutoWashEnabled = false;
        private bool petPlayRuntimeReadyLogged = false;
        private float petPlayNextResolverProbeAt = 0f;
        private float petPlayNextAutoTickAt = 0f;
        private int petPlayCatAnswerCount = 0;
        private int petPlayDogAnswerCount = 0;
        private IntPtr petPlayAuraMeowTeaseQteMethod = IntPtr.Zero;
        private IntPtr petPlayAuraDogTeaseQteMethod = IntPtr.Zero;
        private uint petPlayLastCatNetId = 0U;
        private int petPlayLastCatQte = -1;
        private string petPlayLastCatSprite = string.Empty;
        private IntPtr petPlayLastCatQuestionCell = IntPtr.Zero;
        private float petPlayLastCatAnswerAt = -999f;
        private uint petPlayLastDogNetId = 0U;
        private int petPlayLastDogRound = -1;
        private float petPlayLastDogAnswerAt = -999f;
        private float petPlayNextDogRoundScanAt = 0f;
        private float petPlayNextActiveQuestionFailureLogAt = 0f;
        private float petPlayNextCatQuestionScanAt = 0f;
        private float petPlayNextWashTickAt = 0f;
        private float petPlayLastWashClickAt = -999f;
        private uint petPlayLastWashPetNetId = 0U;
        private int petPlayWashClickCount = 0;
        private bool petPlayWashClickLocked = false;
        private bool petPlayWashSawButtonHidden = false;
        private IntPtr petPlayAuraPetBathingRoundStartMethod = IntPtr.Zero;

        // ---- Headless cat play (background session, no game-mode/UI entry) ----
        private enum PetPlayHeadlessCatState
        {
            Idle,
            Starting,
            Active
        }

        private PetPlayHeadlessCatState petPlayHeadlessCatState = PetPlayHeadlessCatState.Idle;
        private uint petPlayHeadlessCatNetId = 0U;
        private float petPlayHeadlessCatStartSentAt = 0f;
        private float petPlayHeadlessCatLastActivityAt = 0f;
        // The server's TeaseCatStartResultEvent only lands once the cat has physically WALKED OVER to
        // the player (MeowConst.TeaseArriveDistance) — that can take far longer than a network ack.
        // A short timeout here used to end the FSM while the real session was still coming up, and
        // with "Auto Cat Play" off that silently disabled the QTE answering (the handler gates on
        // headless-active OR the toggle). Keep this only as a lost-session safety net.
        private const float PetPlayHeadlessCatStartTimeoutSeconds = 60f;
        private int petPlayHeadlessCatAnswerCount = 0;
        private int petPlayHeadlessCatLastExitReason = -1;
        private bool petPlayHeadlessCatHooksRegistered = false;
        // > 0 while the post-session UI suppression grace window is still running (-1 = not pending).
        private float petPlayHeadlessCatSuppressUntil = -1f;
        private IntPtr petPlayAuraMeowBeginTeaseMethod = IntPtr.Zero;
        private IntPtr petPlayAuraMeowCancelTeaseMethod = IntPtr.Zero;

        // ---- Pet care list (My Pets rows with per-pet Play / Wash) ----
        private sealed class PetCareEntry
        {
            public uint NetId;
            public string Name = string.Empty;
            public bool IsDog;
            public int Fullness = -1;
            public int Vitality = -1;
            public int VitalityMax = -1;   // baseMaxVitalityPoint; -1 = table unreadable
            public int Chemistry = -1;
            public int MotionsTotal = -1;
            public int MotionsUnlocked = -1;
            public int MotionsLearned = -1;
            public string Message = string.Empty;
            public int BreedId;
            public int EyeId;
            public int WhiteId;
            public int Sex;
        }

        private readonly List<PetCareEntry> petCareEntries = new List<PetCareEntry>();
        private bool petCareListVisible = false;
        private string petCareListStatus = string.Empty;
        private float petCareNextScanAllowedAt = 0f;
        private int petCareDogTeaseVitalityCost = -1;
        // Auto stats refresh: there are NO value-change EventCenter events for vitality/fullness
        // (UpdateVitality/UpdateFullness just write component data), so while the list is visible a
        // round-robin poll reloads one pet per interval; feed/favor events trigger immediate reloads.
        private int petCareStatsCursor = 0;
        private float petCareNextAutoStatsAt = 0f;
        private int petCareStatsBurstRemaining = 0;
        private bool petCareAutoHooksRegistered = false;
        private const string PetFeedEndResultEventName = "XDTDataAndProtocol.Events.PetFeedEndResultEvent";
        private const string PetFavorChangedEventName = "XDTDataAndProtocol.Events.PetFavorChangedEvent";
        // Global begin (no pet id). Per-netId end; snapshot NetId is the pet.
        private const string PetInteractionBeginResultEventName = "XDTDataAndProtocol.Events.PetInteractionBeginResultEvent";
        private const string PetInteractionEndResultEventName = "XDTDataAndProtocol.Events.PetInteractionEndResultEvent";
        private const int PetInteractionResultEventBytes = 8;

        // ---- Headless dog training (protocol-only, no game mode / panels) ----
        private enum PetPlayHeadlessDogState
        {
            Idle,
            Preparing,
            Beginning,
            Active
        }

        private PetPlayHeadlessDogState petPlayHeadlessDogState = PetPlayHeadlessDogState.Idle;
        private uint petPlayHeadlessDogNetId = 0U;
        private string petPlayHeadlessDogName = string.Empty;
        private int petPlayHeadlessDogLearningId = 0;
        private string petPlayHeadlessDogLearningName = string.Empty;
        private float petPlayHeadlessDogPhaseSentAt = 0f;
        private float petPlayHeadlessDogLastActivityAt = 0f;
        private float petPlayHeadlessDogAwaitingSince = 0f;
        private float petPlayHeadlessDogNextCachePollAt = 0f;
        private bool petPlayHeadlessDogAwaitingAnswer = false;
        private bool petPlayHeadlessDogPerformanceSeen = false;
        private int petPlayHeadlessDogPreActionMotionId = 0;
        private float petPlayHeadlessDogAnswerNotBefore = -1f;
        private int petPlayHeadlessDogNotReadyRetries = 0;

        // ---- Train-until-learned loop: repeats Play sessions on one pet until every unlocked
        // action is learned; when the pet runs out of energy it feeds the ENERGY item (the pet-feed
        // "hobby tool": TableDogfooditem.isHobbyTool / TableCatfooditem.catHobbyTool — Energy Dog
        // Food / Energy Fish Jerky) via BeginFeed's HobbyToolNetId parameter. ----
        private enum PetCareTrainLoopPhase
        {
            Idle,
            WaitSession,
            Delay,
            FeedPrepare,
            Feeding
        }

        private bool petCareTrainLoopEnabled = false;
        // Session-only, not saved. While on, the loop keeps starting sessions until the energy-snack
        // scan finds nothing. Turning it off latches WaitSession so the headless session finishes
        // and the next one is not armed; Delay/FeedPrepare/Feeding stop the loop immediately.
        private bool petCareTrainKeepWhileEnergyFood = false;
        private bool petCareTrainLoopStopAfterSession = false;
        private PetCareTrainLoopPhase petCareTrainLoopPhase = PetCareTrainLoopPhase.Idle;
        private uint petCareTrainLoopNetId = 0U;
        private bool petCareTrainLoopIsDog = false;
        private string petCareTrainLoopName = string.Empty;
        private float petCareTrainLoopNextActionAt = 0f;
        private float petCareTrainLoopFeedSentAt = 0f;
        private uint petCareTrainLoopPendingToolNetId = 0U;
        private int petCareTrainLoopFeedAttempts = 0;
        private int petCareTrainLoopSessions = 0;
        private int petCareTrainLoopZeroSessions = 0;
        private int petCareTrainLoopLastVitality = -1;
        private bool petCareTrainLoopForceFeed = false;
        private int petCareTrainLoopLastTipId = 0;
        private float petCareTrainLoopLastTipAt = -999f;
        private bool petCareTipHookRegistered = false;
        // Feeding a pet that is standing away from the player takes several seconds: it must walk
        // over, THEN play the eating animation, and only then does energy actually rise. So the loop
        // waits an approach grace, then polls energy until it climbs above the pre-feed value (the
        // pet has arrived and eaten) — confirmed early by the "Energy increased" tip (259). After
        // that a short settle lets the eating animation finish before the next tease.
        // The server syncs the vitality COMPONENT early (mid-eat), so an energy-value poll fires while
        // the pet is still eating and "occupied". The real "done eating, now free" signal is the
        // "Energy increased!" tip (259), dispatched from PetFeedEndNetworkEvent at the END of the
        // eating animation. So the loop WAITS for that tip; the energy poll is tracking only, and a
        // timeout is the fallback if the tip never arrives.
        private const float PetCareFeedMaxWaitSeconds = 18f;   // fallback if no "Energy increased" tip
        private const float PetCareFeedConfirmedSeconds = 1.5f; // short settle after the tip (pet is free)
        private float petCareTrainLoopNextFeedPollAt = 0f;
        private bool petCareTrainLoopPendingReject = false;

        // ---- Standalone energy feed (the MY PETS row's "Energy" button). Same three protocol
        // steps the train loop's FeedPrepare/Feeding phases use — PrepareFeed, then BeginFeed with
        // an EMPTY foods list and the energy item in the HobbyToolNetId slot — but reachable
        // WITHOUT arming the train loop. Tick-driven like every other pet-care flow (this file has
        // no coroutines); shares the tip hook and the "Energy increased" (259) completion signal.
        //
        // Deliberately NOT part of IsPetCareEntryActiveSession: it IS part of
        // TryGetPetCareBusyLabel, so a feed greys out Play/Wash/Energy everywhere, but no "Stop"
        // button appears for it. There is nothing to stop — the feed is two sends and a wait that
        // always ends on the tip or PetCareFeedMaxWaitSeconds. ----
        private enum PetCareEnergyFeedPhase
        {
            Idle,
            Prepare,
            Feeding
        }

        private PetCareEnergyFeedPhase petCareEnergyFeedPhase = PetCareEnergyFeedPhase.Idle;
        private uint petCareEnergyFeedNetId = 0U;
        private uint petCareEnergyFeedToolNetId = 0U;
        private string petCareEnergyFeedItemName = string.Empty;
        private float petCareEnergyFeedNextActionAt = 0f;
        private float petCareEnergyFeedSentAt = 0f;
        private float petCareEnergyFeedNextPollAt = 0f;
        private int petCareEnergyFeedStartVitality = -1;
        // baseMaxVitalityPoint from TableKittyThemes / TableDogThemes — the same cap CatFeedPanel
        // gates its tool slot on (it toasts 10133 instead of feeding a pet at full energy). -1 =
        // not resolved yet, 0 = resolved-but-unreadable (do not gate on it).
        private int petCareMaxVitalityCat = -1;
        private int petCareMaxVitalityDog = -1;
        // A read attempted before TableData is live fails; without this the retry would re-walk the
        // whole table on every stats load.
        private float petCareMaxVitalityNextRetryAt = 0f;

        // ---- Headless pet (PetProtocolManager.Pet). One in-flight pet. Not an active session:
        // it joins TryGetPetCareBusyLabel so the other row actions block, and it does not join
        // IsPetCareEntryActiveSession, so the row does not show Stop. There is no client cancel.
        // Pet all dogs / Pet all cats is a queue of netIds on this same session. Pending entries
        // count as "petting". Stop drops only the pets not yet sent.
        private enum PetCarePetPhase
        {
            Idle,
            Beginning,
            Refused,
            InProgress
        }

        private PetCarePetPhase petCarePetPhase = PetCarePetPhase.Idle;
        private uint petCarePetNetId = 0U;
        private float petCarePetPhaseSentAt = 0f;
        private const float PetCarePetBeginTimeoutSeconds = 6f;
        private const float PetCarePetEndTimeoutSeconds = 30f;
        private readonly List<uint> petCarePetQueue = new List<uint>();
        private bool petCarePetQueueDogs;
        private bool petCarePetQueueInFlight;
        private int petCarePetQueueIndex;
        private int petCarePetQueueTotal;

        // PetProtocolManager.EndFeedResult dispatches Tip(259) when the feed raised vitality.
        private const int PetTipEnergyIncreased = 259;
        // UITipEvent (ScriptsRefactory.DataAndProtocol.Events): tipId(int)@0. AnimalProtocolManager.Tip
        // dispatches it carrying the exact cat tease-begin reject reason.
        private const string UITipEventName = "ScriptsRefactory.DataAndProtocol.Events.UITipEvent";
        // Meow tease-begin reject tip ids (from MeowProtocolManager.BeginTeaseResult).
        private const int MeowTipVitalityLow = 11022;   // needs energy -> feed energy item
        private const int MeowTipAllLearned = 11023;    // nothing left to learn -> done
        private const int MeowTipOccupied = 11015;      // pet busy -> wait
        private const int MeowTipOtherTeasing = 11024;  // another cat is being teased -> wait
        private const int MeowTipHungry = 11026;        // needs normal food -> stop (loop only feeds energy)
        private const int MeowTipOwnerStamina = 11033;  // player stamina low -> stop (shared with dog)
        // Dog PrepareTease reject tip ids (PetProtocolManager.PrepareTeaseResult).
        private const int DogTipInvalid = 249;
        private const int DogTipFeatureNotOpen = 1000;
        private const int DogTipPlayerOccupied = 271;   // pet/player busy -> wait
        private const int DogTipPetOccupied = 231;      // pet busy (still eating) -> wait
        private const int DogTipHungry = 240;           // needs normal food -> stop
        private const int DogTipNoVitality = 248;       // needs energy -> feed energy item
        // BeginPetResult tips (dispatched after PetInteractionBeginResultEvent). Dog and cat
        // use different ids for the same PetInteractionBeginResult. Not on the begin event itself.
        private const int PetTipDogAngry = 239;
        private const int PetTipDogPetBusy = 231;
        private const int PetTipDogPlayerBusy = 270;
        private const int PetTipDogHungry = 240;
        private const int PetTipDogInvalid = 241;
        private const int PetTipCatAngry = 11014;
        private const int PetTipCatPetBusy = 11015;
        private const int PetTipCatPlayerBusy = 11019;
        private const int PetTipCatHungry = 11025;
        private const int PetTipCatInvalid = 11016;
        private const int PetTipNoStamina = 11033;
        private const int PetTipFeatureClosed = 1000;

        // ---- Dog session trace (Auto vs Headless comparison): logs every server event, dog motion
        // change, panel state change and answer send with timestamps while a dog context is active.
        private int petPlayDogTraceLastMotionId = -1;
        private uint petPlayDogTraceLastPanelNetId = 0U;
        private int petPlayDogTraceLastPanelRound = -1;
        private int petPlayDogTraceLastPanelState = -1;

        // Detailed dog-session trace — gated by the Logging tab's "Pet Play" switch like all other
        // PetPlay logs, and only while a dog context (auto or headless) is active.
        private void DogTraceLog(string message)
        {
            if (!PetPlayLogsEnabled
                || (!this.petPlayAutoDogEnabled && this.petPlayHeadlessDogState == PetPlayHeadlessDogState.Idle))
            {
                return;
            }

            try
            {
                ModLogger.Msg("[PetPlay][dog] t=" + Time.unscaledTime.ToString("F2") + " " + message);
            }
            catch
            {
            }
        }

        private static string FormatPetTeaseQteResult(int result)
        {
            switch (result)
            {
                case 0: return "Invalid";
                case 1: return "Success";
                case 2: return "Failure";
                case 3: return "NotReady";
                case 4: return "Timeout";
                default: return "result" + result;
            }
        }
        private int petPlayHeadlessDogAnswerCount = 0;
        private int petPlayHeadlessDogSuccessCount = 0;
        private int petPlayHeadlessDogFailCount = 0;
        private bool petPlayHeadlessDogHooksRegistered = false;
        private IntPtr petPlayAuraPetPrepareTeaseMethod = IntPtr.Zero;
        private IntPtr petPlayAuraPetEndTeaseMethod = IntPtr.Zero;
        private IntPtr petPlayAuraPetBeginTeaseMethod = IntPtr.Zero;
        private IntPtr petPlayAuraPetBathingBeginMethod = IntPtr.Zero;
        private IntPtr petPlayAuraPetBathingCancelMethod = IntPtr.Zero;
        private IntPtr petPlayAuraPetPetMethod = IntPtr.Zero;

        // ---- Headless pet wash (protocol-only round loop) ----
        private enum PetPlayHeadlessWashState
        {
            Idle,
            Beginning,
            Rounds
        }

        private PetPlayHeadlessWashState petPlayHeadlessWashState = PetPlayHeadlessWashState.Idle;
        private uint petPlayHeadlessWashNetId = 0U;
        private string petPlayHeadlessWashName = string.Empty;
        private int petPlayHeadlessWashRoundTotal = 0;
        private int petPlayHeadlessWashRoundIndex = 0;
        private float petPlayHeadlessWashPhaseSentAt = 0f;
        private float petPlayHeadlessWashLastActivityAt = 0f;
        private float petPlayHeadlessWashNextRoundAt = -1f;
        private bool petPlayHeadlessWashHooksRegistered = false;


        private void EnsurePetPlayRuntimePatches()
        {
            bool catQteVisible = this.petPlayAutoCatEnabled && Time.unscaledTime < this.petPlayLastCatAnswerAt + 1.2f;
            bool dogQteVisible = this.petPlayAutoDogEnabled && Time.unscaledTime < this.petPlayLastDogAnswerAt + 1.2f;
            bool washActive = this.petPlayAutoWashEnabled && Time.unscaledTime < this.petPlayLastWashClickAt + 2f;
            bool active = catQteVisible || dogQteVisible || washActive;
            if (!active && (this.petPlayRuntimeReadyLogged || Time.unscaledTime < 18f))
            {
                return;
            }

            if (Time.unscaledTime < this.petPlayNextResolverProbeAt)
            {
                return;
            }

            this.petPlayNextResolverProbeAt = Time.unscaledTime + (active ? 2f : 8f);

            try
            {
                bool catReady = !this.petPlayAutoCatEnabled;
                string catStatus = "Cat auto play idle.";
                if (catQteVisible)
                {
                    catReady = true;
                    catStatus = "Cat question-state active.";
                }

                bool dogReady = !this.petPlayAutoDogEnabled;
                string dogStatus = "Dog auto play idle.";
                if (dogQteVisible)
                {
                    dogReady = this.EnsureAuraMonoDogTeaseQteMethod(out dogStatus);
                }

                bool ready = catReady && dogReady;
                if (!ready || ready != this.petPlayRuntimeReadyLogged)
                {
                    this.LogPetPlayResolverProbe(catStatus, dogStatus);
                }

                this.petPlayRuntimeReadyLogged = ready;
            }
            catch (Exception ex)
            {
                this.PetPlayLog("Runtime probe error: " + (ex.InnerException ?? ex).Message);
            }
        }

        private void UpdatePetPlayAutomation()
        {
            // Runs before the "nothing active" bail-out: the grace window outlives the session it
            // belongs to, and leaving it latched would keep the game's cat-play panels suppressed.
            this.TickHeadlessCatSuppressionGrace();

            bool headlessCatActive = this.petPlayHeadlessCatState != PetPlayHeadlessCatState.Idle;
            bool headlessDogActive = this.petPlayHeadlessDogState != PetPlayHeadlessDogState.Idle;
            bool headlessWashActive = this.petPlayHeadlessWashState != PetPlayHeadlessWashState.Idle;
            bool trainLoopActive = this.petCareTrainLoopPhase != PetCareTrainLoopPhase.Idle;
            bool energyFeedActive = this.petCareEnergyFeedPhase != PetCareEnergyFeedPhase.Idle;
            bool pettingActive = this.petCarePetPhase != PetCarePetPhase.Idle;
            if (!this.petPlayAutoCatEnabled && !this.petPlayAutoDogEnabled && !this.petPlayAutoWashEnabled
                && !headlessCatActive && !headlessDogActive && !headlessWashActive && !trainLoopActive
                && !energyFeedActive && !pettingActive)
            {
                return;
            }

            // Register the QTE event hooks once a pet-play automation is active. Cat answers straight
            // from the CatPlayQuestionForUiEvent payload; dog round-begin (per-netId) kicks the resolver.
            this.EnsurePetPlayEventHooks();

            if (Time.unscaledTime < this.petPlayNextAutoTickAt)
            {
                return;
            }

            this.petPlayNextAutoTickAt = Time.unscaledTime + 0.12f;

            if (this.petPlayAutoCatEnabled || headlessCatActive)
            {
                // When the CatPlayQuestionForUiEvent hook is live, answers come from the event
                // handler (no scan). Fall back to the UI scan only until the detour installs.
                if (!this.IsGameEventHookInstalled(CatPlayQuestionForUiEventName))
                {
                    this.TryAutoAnswerCatPlayFromQuestionState();
                }
            }

            if (headlessCatActive)
            {
                this.UpdateHeadlessCatPlay();
            }

            if (headlessDogActive)
            {
                this.UpdateHeadlessDogPlay();
            }

            if (headlessWashActive)
            {
                this.UpdateHeadlessWash();
            }

            if (trainLoopActive)
            {
                this.UpdatePetCareTrainLoop();
            }

            if (energyFeedActive)
            {
                this.UpdatePetCareEnergyFeed();
            }

            if (pettingActive)
            {
                this.UpdatePetCarePetting();
            }

            if (this.petPlayAutoDogEnabled)
            {
                // Register the full dog event pack in auto mode too — the handlers no-op for the
                // headless FSM but their [dog] trace lines make Auto vs Headless runs comparable.
                this.EnsureHeadlessDogEventHooks();

                // Dog choice needs the live learning/motion state, so the resolver still runs here —
                // the per-netId TeaseDogRoundBeginEvent just clears the throttle so it answers
                // promptly. Scans on its own timer when the hook isn't installed.
                this.TryAutoAnswerDogPlayFromUi();
            }

            if (this.petPlayAutoWashEnabled)
            {
                this.TryAutoPetWash();
            }
        }

        // AuraMono ONLY (XDT* protocol statics — managed reflection is dead on this game).
        private bool TryInvokeCatTeaseQte(uint catNetId, int qteValue)
        {
            return this.TryInvokeAuraMonoCatTeaseQte(catNetId, qteValue);
        }

        private bool TryInvokeDogTeaseQte(uint dogNetId, bool encourage)
        {
            return this.TryInvokeAuraMonoDogTeaseQte(dogNetId, encourage);
        }

        // ---- Event-driven QTE (see docs/GAME_EVENTS.md): the cat question is a GLOBAL event we
        // answer straight from its payload; dog round-begin is a PER-netId event that kicks the
        // existing resolver (the encourage/ignore choice needs the dog's live learning/motion). ----
        private const string CatPlayQuestionForUiEventName = "XDTDataAndProtocol.Events.CatPlayQuestionForUiEvent";
        // CatPlayQuestionForUiEvent: catHandle(uint)@0, questionId(MeowQteType=byte)@4, duration(float)@8 → 12 bytes.
        private const int CatPlayQuestionForUiEventBytes = 12;
        private const string TeaseDogRoundBeginEventName = "XDTDataAndProtocol.Events.TeaseDogRoundBeginEvent";

        // ---- Headless cat play events (all GLOBAL dispatch from MeowProtocolManager) ----
        // TeaseCatStartResultEvent: catHandle(uint)@0, success(bool)@4 → 8 bytes padded.
        private const string TeaseCatStartResultEventName = "XDTDataAndProtocol.Events.TeaseCatStartResultEvent";
        private const int TeaseCatStartResultEventBytes = 8;
        // TeaseCatEndEvent: catHandle@0, motionId@4, motionExpResult@8, motionExpAddition@12,
        // chemistryAddition@16, extraChemistryAddition@20 → 24 bytes. Dispatched only when the
        // session finish reason != Cancel (CancelTease ends silently).
        private const string TeaseCatEndEventName = "XDTDataAndProtocol.Events.TeaseCatEndEvent";
        private const int TeaseCatEndEventBytes = 24;
        // CatPlayExitForUiEvent: catHandle@0, 6×int, reason(MeowTeaseFinishReason int)@28 → 32 bytes.
        // TrackingCatPlay opens CatPlayResultPanel on it — suppressed while headless is active.
        private const string CatPlayExitForUiEventName = "XDTDataAndProtocol.Events.CatPlayExitForUiEvent";
        private const int CatPlayExitForUiEventBytes = 32;
        // CatPlayPromoteForUiEvent: skillId@0, learned(bool)@4, currentScore@8, deltaScore@12 → 16 bytes.
        // TrackingCatPlay opens CatPlayTipPanel on it — suppressed while headless is active.
        private const string CatPlayPromoteForUiEventName = "XDTDataAndProtocol.Events.CatPlayPromoteForUiEvent";
        private const int CatPlayPromoteForUiEventBytes = 16;

        // ---- Headless dog training events ----
        // PetTeasePrepareResultEvent / PetTeaseBeginResultEvent (GLOBAL): netId(uint)@0, isSucceed(bool)@4 → 8 bytes.
        // PetTeaseBeginResultEvent is also what always-on TrackingDogPlay latches the dog netId from
        // (to open the result panel at session end) — suppressed while headless dog play is active.
        private const string PetTeasePrepareResultEventName = "XDTDataAndProtocol.Events.PetTeasePrepareResultEvent";
        private const string PetTeaseBeginResultEventName = "XDTDataAndProtocol.Events.PetTeaseBeginResultEvent";
        private const int PetTeaseResultEventBytes = 8;
        // PetTeaseQteResultEvent (per-netId): result(PetTeaseQteResult int)@0, isSelfPet(bool)@4 → 8 bytes.
        private const string PetTeaseQteResultEventName = "XDTDataAndProtocol.Events.PetTeaseQteResultEvent";
        private const int PetTeaseQteResultEventBytes = 8;
        // TeaseDogPlayEvent (per-netId, empty payload): the dog PERFORMED its round motion — this is
        // the same signal DogPlayStatusPanel opens the answer window on. Judge the motion NOW.
        private const string TeaseDogPlayEventName = "XDTDataAndProtocol.Events.TeaseDogPlayEvent";
        // PetTeaseEndResultEvent (per-netId): petHandle@0 + inline serverData PetTeaseEndNetworkEvent
        // {Result@4, Reason@8, Pet@12, LearningId@16, LearningExp@20, LearningGrowth@24, LearnedGrowth@28} → 32 bytes.
        private const string PetTeaseEndResultEventName = "XDTDataAndProtocol.Events.PetTeaseEndResultEvent";
        private const int PetTeaseEndResultEventBytes = 32;

        // ---- Headless wash events ----
        // PetBathBeginResultClientEvent (GLOBAL): Result(PetBathingBeginResult int)@0, petHandle@4, roundTotal@8 → 12 bytes.
        private const string PetBathBeginResultClientEventName = "XDTDataAndProtocol.Events.PetBathBeginResultClientEvent";
        private const int PetBathBeginResultClientEventBytes = 12;
        // PetBathClickResultClientEvent (GLOBAL): isSucceed(bool)@0, petHandle@4, roundIndex@8, roundDuration(float)@12 → 16 bytes.
        private const string PetBathClickResultClientEventName = "XDTDataAndProtocol.Events.PetBathClickResultClientEvent";
        private const int PetBathClickResultClientEventBytes = 16;
        // PetBathRoundEndClientEvent (per-netId): IsLastRound(bool)@0 → 1 byte.
        private const string PetBathRoundEndClientEventName = "XDTDataAndProtocol.Events.PetBathRoundEndClientEvent";
        private const int PetBathRoundEndClientEventBytes = 1;
        // PetBathEndResultClientEvent (per-netId): empty payload, dispatched on bathing Success.
        private const string PetBathEndResultClientEventName = "XDTDataAndProtocol.Events.PetBathEndResultClientEvent";

        private bool petPlayEventHooksRegistered;

        private void EnsurePetPlayEventHooks()
        {
            if (this.petPlayEventHooksRegistered)
            {
                return;
            }

            this.petPlayEventHooksRegistered = true;
            this.RegisterGameEventHook(CatPlayQuestionForUiEventName, CatPlayQuestionForUiEventBytes, this.OnCatPlayQuestionEvent);
            this.RegisterGameEventHookByNetId(TeaseDogRoundBeginEventName, 0, this.OnTeaseDogRoundBeginEvent);
        }

        // Cat QTE question appeared — answer directly. MeowQteType {Up=0,Down=1,Shake=2} maps 1:1 to
        // the answer enum MeowTeaseQteType, so qteValue == (int)questionId (no sprite scan needed).
        private void OnCatPlayQuestionEvent(GameEventSnapshot e)
        {
            bool headlessActive = this.petPlayHeadlessCatState != PetPlayHeadlessCatState.Idle;
            if (!this.petPlayAutoCatEnabled && !headlessActive)
            {
                return;
            }

            uint catNetId = e.ReadUInt32(0);
            int qteValue = e.ReadByte(4);
            if (catNetId == 0U)
            {
                return;
            }

            bool headlessCat = headlessActive && catNetId == this.petPlayHeadlessCatNetId;
            if (headlessCat)
            {
                // A QTE for our cat IS proof the session is live — the start ack can lag behind (it
                // only arrives once the cat has walked over), so confirm the FSM from the question
                // itself instead of waiting for it.
                if (this.petPlayHeadlessCatState == PetPlayHeadlessCatState.Starting)
                {
                    this.petPlayHeadlessCatState = PetPlayHeadlessCatState.Active;
                    this.PetPlayLog("Headless cat play: first QTE arrived - session confirmed active (no start ack needed).");
                }

                this.petPlayHeadlessCatLastActivityAt = Time.unscaledTime;
            }

            // One answer per (cat, qte) within a short window — the event normally fires once per
            // question, but guard against any duplicate dispatch.
            if (catNetId == this.petPlayLastCatNetId
                && qteValue == this.petPlayLastCatQte
                && Time.unscaledTime - this.petPlayLastCatAnswerAt < 0.85f)
            {
                return;
            }

            this.petPlayLastCatNetId = catNetId;
            this.petPlayLastCatQte = qteValue;
            this.petPlayLastCatAnswerAt = Time.unscaledTime;

            if (this.TryInvokeCatTeaseQte(catNetId, qteValue))
            {
                this.petPlayCatAnswerCount++;
                if (headlessCat)
                {
                    this.petPlayHeadlessCatAnswerCount++;
                    this.SetPetCareMessage(catNetId, "Playing: " + this.petPlayHeadlessCatAnswerCount + " QTE answered...");
                }
                this.PetPlayLog("Cat QTE answered via event netId=" + catNetId + " type=" + qteValue + (headlessCat ? " (headless)" : string.Empty) + ".");
            }
        }

        // Dog round began (per-netId) — clear the resolver throttle so the next automation tick
        // answers immediately instead of waiting up to the scan interval. The choice itself is
        // resolved by TryAutoAnswerDogPlayFromUi from the dog's live state.
        private void OnTeaseDogRoundBeginEvent(GameEventSnapshot e)
        {
            this.DogTraceLog("EVENT RoundBegin netId=" + e.NetId
                + " playHook=" + this.IsGameEventHookInstalled(TeaseDogPlayEventName));

            // Headless dog training: a round began for our dog — arm the answer poll (no UI panel
            // exists to read the round from). Snapshot the dog's current motion as the baseline so
            // the motion-watch fallback can detect the NEW performance of this round.
            if (this.petPlayHeadlessDogState != PetPlayHeadlessDogState.Idle
                && e.NetId == this.petPlayHeadlessDogNetId)
            {
                if (this.petPlayHeadlessDogState == PetPlayHeadlessDogState.Beginning)
                {
                    this.petPlayHeadlessDogState = PetPlayHeadlessDogState.Active;
                }

                this.petPlayHeadlessDogAwaitingAnswer = true;
                this.petPlayHeadlessDogPerformanceSeen = false;
                this.petPlayHeadlessDogAnswerNotBefore = -1f;
                this.petPlayHeadlessDogNotReadyRetries = 0;
                this.petPlayHeadlessDogAwaitingSince = Time.unscaledTime;
                this.petPlayHeadlessDogNextCachePollAt = Time.unscaledTime + 0.1f;
                this.petPlayHeadlessDogLastActivityAt = Time.unscaledTime;
            }

            if (!this.petPlayAutoDogEnabled)
            {
                return;
            }

            this.petPlayNextDogRoundScanAt = 0f;
            this.petPlayLastDogRound = -1; // a new round began — allow re-answering this dog
            this.PetPlayLog("Dog round-begin event netId=" + e.NetId + " -> kicking resolver.");
        }

        // ---- Headless cat play: protocol-only session (BeginTease → server QTE pushes → TeaseQte
        // answers → natural end). No client game mode is entered, so the status panels never open
        // (they are mode-gated via UIEventBridge). The two reactive popups that WOULD open from the
        // always-on TrackingPanel — CatPlayResultPanel (exit) and CatPlayTipPanel (promote) — are
        // suppressed at the dispatch detour while the session runs. Question bubbles stay visible
        // as live feedback. See .research-record/PET_QTE_HEADLESS_REPORT.md. ----

        private void StartHeadlessCatPlayForTarget(uint catNetId, string catName)
        {
            if (this.petPlayHeadlessCatState != PetPlayHeadlessCatState.Idle || catNetId == 0U)
            {
                return;
            }

            this.EnsurePetPlayEventHooks();
            this.EnsureHeadlessCatEventHooks();

            // TeaseCatEndEvent is the ONLY natural end signal for a headless session, and the two
            // suppressed UI events are the only thing keeping CatPlayResultPanel off the screen. If
            // the hook pool refused them the session silently runs to its 45s watchdog and the game's
            // "Playtime Ended" panel pops — say so out loud (not through the gated PetPlayLog).
            if (!this.IsGameEventHookInstalled(TeaseCatEndEventName))
            {
                ModLogger.Warning("[PetPlay] Headless cat play: TeaseCatEndEvent hook is NOT installed"
                    + " (event-hook slot pool exhausted) — the session cannot end on its own and the"
                    + " game's result panel cannot be suppressed.");
            }

            this.petPlayHeadlessCatNetId = catNetId;
            this.petPlayHeadlessCatAnswerCount = 0;
            this.petPlayHeadlessCatLastExitReason = -1;
            this.SetHeadlessCatUiSuppression(true);

            if (!this.TryInvokeCatBeginTease(catNetId))
            {
                this.SetHeadlessCatUiSuppression(false);
                this.petPlayHeadlessCatNetId = 0U;
                this.SetPetCareMessage(catNetId, "Play start failed (protocol unavailable).");
                return;
            }

            this.petPlayHeadlessCatState = PetPlayHeadlessCatState.Starting;
            this.petPlayHeadlessCatStartSentAt = Time.unscaledTime;
            this.petPlayHeadlessCatLastActivityAt = Time.unscaledTime;
            this.SetPetCareMessage(catNetId, "Play: asking server...");
            this.PetPlayLog("Headless cat play: BeginTease sent netId=" + catNetId + " name=" + catName + ".");
        }

        private void StopHeadlessCatPlay(string reason)
        {
            if (this.petPlayHeadlessCatState == PetPlayHeadlessCatState.Idle)
            {
                return;
            }

            // CancelTease ends silently: EndTeaseResult skips the exit/end UI events for
            // reason == Cancel, so no result panel and no TeaseCatEndEvent will follow.
            this.TryInvokeCatCancelTease(this.petPlayHeadlessCatNetId);
            this.FinishHeadlessCatPlay("Stopped (" + reason + ") after " + this.petPlayHeadlessCatAnswerCount + " answers.");
        }

        private void FinishHeadlessCatPlay(string status)
        {
            uint endedNetId = this.petPlayHeadlessCatNetId;
            this.petPlayHeadlessCatState = PetPlayHeadlessCatState.Idle;
            this.petPlayHeadlessCatNetId = 0U;
            // Hold the UI suppression a few seconds past the session instead of dropping it here: on
            // the CancelTease paths (Stop / watchdog / start timeout) a non-Cancel finish may already
            // be in flight from the server, and that exit event opens CatPlayResultPanel the moment it
            // is forwarded. UpdatePetPlayAutomation lifts the suppression when the window expires.
            this.petPlayHeadlessCatSuppressUntil = Time.unscaledTime + PetPlayHeadlessCatSuppressGraceSeconds;
            if (endedNetId != 0U)
            {
                this.SetPetCareMessage(endedNetId, status);
                this.RefreshPetCareEntryStats(endedNetId);
                this.OnPetCareTrainLoopSessionFinished(endedNetId, this.petPlayHeadlessCatAnswerCount);
            }
            this.PetPlayLog("Headless cat play: " + status);
        }

        private void EnsureHeadlessCatEventHooks()
        {
            if (this.petPlayHeadlessCatHooksRegistered)
            {
                return;
            }

            this.petPlayHeadlessCatHooksRegistered = true;
            this.RegisterGameEventHook(TeaseCatStartResultEventName, TeaseCatStartResultEventBytes, this.OnTeaseCatStartResultEvent);
            this.RegisterGameEventHook(TeaseCatEndEventName, TeaseCatEndEventBytes, this.OnTeaseCatEndEvent);
            this.RegisterGameEventHook(CatPlayExitForUiEventName, CatPlayExitForUiEventBytes, this.OnCatPlayExitForUiEvent);
            this.RegisterGameEventHook(CatPlayPromoteForUiEventName, CatPlayPromoteForUiEventBytes, this.OnCatPlayPromoteForUiEvent);
        }

        // Suppress-forward is toggled ONLY for the headless session window so normal UI-mode play
        // keeps its result/tip panels. Our own handlers still see suppressed dispatches (the detour
        // reads the payload before deciding whether to forward).
        private void SetHeadlessCatUiSuppression(bool on)
        {
            this.petPlayHeadlessCatSuppressUntil = -1f;
            this.SetGameEventHookSuppressForward(CatPlayExitForUiEventName, on);
            this.SetGameEventHookSuppressForward(CatPlayPromoteForUiEventName, on);
        }

        // Trailing-event grace window: a session ended with CancelTease can still be answered by the
        // server with a real finish (Quit/MaxFailed/…), whose CatPlayExitForUiEvent would pop the
        // result panel. Keep suppressing for this long after the FSM goes Idle.
        private const float PetPlayHeadlessCatSuppressGraceSeconds = 5f;

        private void TickHeadlessCatSuppressionGrace()
        {
            if (this.petPlayHeadlessCatSuppressUntil < 0f
                || Time.unscaledTime < this.petPlayHeadlessCatSuppressUntil)
            {
                return;
            }

            this.SetHeadlessCatUiSuppression(false);
        }

        private void OnTeaseCatStartResultEvent(GameEventSnapshot e)
        {
            if (this.petPlayHeadlessCatState != PetPlayHeadlessCatState.Starting
                || e.ReadUInt32(0) != this.petPlayHeadlessCatNetId)
            {
                return;
            }

            if (e.ReadBool(4))
            {
                this.petPlayHeadlessCatState = PetPlayHeadlessCatState.Active;
                this.petPlayHeadlessCatLastActivityAt = Time.unscaledTime;
                this.SetPetCareMessage(this.petPlayHeadlessCatNetId, "Playing: session accepted - cat is coming, waiting for first QTE...");
                this.PetPlayLog("Headless cat play: server accepted BeginTease netId=" + this.petPlayHeadlessCatNetId + ".");
            }
            else
            {
                // Server rejected (hungry/tired/stamina/occupied/…) — the game shows its own toast.
                this.FinishHeadlessCatPlay("Start rejected by server (see game toast).");
            }
        }

        private void OnTeaseCatEndEvent(GameEventSnapshot e)
        {
            if (this.petPlayHeadlessCatState == PetPlayHeadlessCatState.Idle
                || e.ReadUInt32(0) != this.petPlayHeadlessCatNetId)
            {
                return;
            }

            int motionId = e.ReadInt32(4);
            int motionExpAddition = e.ReadInt32(12);
            int chemistryAddition = e.ReadInt32(16) + e.ReadInt32(20);
            string reasonText = this.petPlayHeadlessCatLastExitReason >= 0
                ? FormatMeowTeaseFinishReason(this.petPlayHeadlessCatLastExitReason)
                : "?";
            this.FinishHeadlessCatPlay("Ended (" + reasonText + "): answers=" + this.petPlayHeadlessCatAnswerCount
                + " motion=" + motionId + " exp+=" + motionExpAddition + " chem+=" + chemistryAddition + ".");
        }

        // Suppressed from the UI while headless — we still read the finish reason for the summary.
        private void OnCatPlayExitForUiEvent(GameEventSnapshot e)
        {
            if (this.petPlayHeadlessCatState == PetPlayHeadlessCatState.Idle)
            {
                if (this.petPlayHeadlessCatSuppressUntil >= 0f)
                {
                    // Server finished the session after we cancelled it — the grace window ate the
                    // panel. Worth a line: this is the trace that told us the cancel path races.
                    this.PetPlayLog("Headless cat play: late exit event (reason "
                        + FormatMeowTeaseFinishReason(e.ReadInt32(28)) + ") arrived after the session"
                        + " closed - result panel suppressed by the grace window.");
                }

                return;
            }

            if (e.ReadUInt32(0) != this.petPlayHeadlessCatNetId)
            {
                return;
            }

            this.petPlayHeadlessCatLastExitReason = e.ReadInt32(28);
            this.petPlayHeadlessCatLastActivityAt = Time.unscaledTime;
        }

        private void OnCatPlayPromoteForUiEvent(GameEventSnapshot e)
        {
            if (this.petPlayHeadlessCatState == PetPlayHeadlessCatState.Idle)
            {
                return;
            }

            // Skill/exp promote tick (tip panel suppressed) — counts as session activity and gives
            // the row a progress line: skillId@0, learned(bool)@4, currentScore@8, deltaScore@12.
            this.petPlayHeadlessCatLastActivityAt = Time.unscaledTime;
            int skillId = e.ReadInt32(0);
            bool learned = e.ReadBool(4);
            int currentScore = e.ReadInt32(8);
            int deltaScore = e.ReadInt32(12);
            this.SetPetCareMessage(this.petPlayHeadlessCatNetId,
                "Playing: " + this.petPlayHeadlessCatAnswerCount + " answered · skill " + skillId
                + " exp +" + deltaScore + " (" + currentScore + ")" + (learned ? " · LEARNED!" : string.Empty));
        }

        private void UpdateHeadlessCatPlay()
        {
            float now = Time.unscaledTime;
            if (this.petPlayHeadlessCatState == PetPlayHeadlessCatState.Starting
                && now - this.petPlayHeadlessCatStartSentAt > PetPlayHeadlessCatStartTimeoutSeconds)
            {
                // Cancel too — otherwise a session that DID start server-side keeps running orphaned.
                this.TryInvokeCatCancelTease(this.petPlayHeadlessCatNetId);
                this.FinishHeadlessCatPlay("Start timeout: no session within "
                    + PetPlayHeadlessCatStartTimeoutSeconds.ToString("F0") + "s - cancelled.");
            }
            else if (this.petPlayHeadlessCatState == PetPlayHeadlessCatState.Active
                && now - this.petPlayHeadlessCatLastActivityAt > 45f)
            {
                this.TryInvokeCatCancelTease(this.petPlayHeadlessCatNetId);
                this.FinishHeadlessCatPlay("Watchdog: no QTE activity for 45s — cancelled.");
            }
        }

        private static string FormatMeowTeaseFinishReason(int reason)
        {
            switch (reason)
            {
                case 0: return "Quit";
                case 1: return "Offline";
                case 2: return "MaxTargetMotionCount";
                case 3: return "MaxFailedCount";
                case 4: return "MaxMotionLearnedCount";
                case 5: return "Cancel";
                default: return "reason" + reason;
            }
        }

        // AuraMono ONLY (XDT* protocol statics — managed reflection is dead on this game).
        private bool TryInvokeCatBeginTease(uint catNetId)
        {
            return this.TryInvokeAuraMonoMeowUIntMethod("BeginTease", ref this.petPlayAuraMeowBeginTeaseMethod, catNetId);
        }

        private bool TryInvokeCatCancelTease(uint catNetId)
        {
            return this.TryInvokeAuraMonoMeowUIntMethod("CancelTease", ref this.petPlayAuraMeowCancelTeaseMethod, catNetId);
        }

        private unsafe bool TryInvokeAuraMonoMeowUIntMethod(string methodName, ref IntPtr methodCache, uint netId)
        {
            try
            {
                if (methodCache == IntPtr.Zero)
                {
                    if (!this.EnsureAuraMonoApiReady() || !this.AttachAuraMonoThread())
                    {
                        this.PetPlayLog("Aura Meow." + methodName + " unavailable: AuraMono API not ready.");
                        return false;
                    }

                    IntPtr protocolClass = this.FindAuraMonoClassByFullName("XDTDataAndProtocol.ProtocolService.Meow.MeowProtocolManager");
                    if (protocolClass == IntPtr.Zero)
                    {
                        this.PetPlayLog("Aura Meow." + methodName + " unavailable: MeowProtocolManager class not found.");
                        return false;
                    }

                    methodCache = this.FindAuraMonoMethodOnHierarchy(protocolClass, methodName, 1);
                }

                if (methodCache == IntPtr.Zero || auraMonoRuntimeInvoke == null)
                {
                    this.PetPlayLog("Aura Meow." + methodName + " unavailable: method not resolved.");
                    return false;
                }

                IntPtr exc = IntPtr.Zero;
                IntPtr* args = stackalloc IntPtr[1];
                args[0] = (IntPtr)(&netId);
                auraMonoRuntimeInvoke(methodCache, IntPtr.Zero, (IntPtr)args, ref exc);
                if (exc != IntPtr.Zero)
                {
                    this.PetPlayLog("Aura Meow." + methodName + " netId=" + netId + " exc=0x" + exc.ToInt64().ToString("X"));
                    return false;
                }

                return true;
            }
            catch (Exception ex)
            {
                this.PetPlayLog("Aura Meow." + methodName + " exception: " + ex.Message);
                return false;
            }
        }

        // ================= My Pets list (per-pet Play / Wash rows) =================

        private void RefreshPetCareList()
        {
            if (Time.realtimeSinceStartup < this.petCareNextScanAllowedAt)
            {
                return;
            }

            this.petCareNextScanAllowedAt = Time.realtimeSinceStartup + 1.5f;
            this.EnsurePetCareAutoRefreshHooks();

            Dictionary<uint, string> oldMessages = new Dictionary<uint, string>();
            foreach (PetCareEntry old in this.petCareEntries)
            {
                if (old != null && old.NetId != 0U && !string.IsNullOrEmpty(old.Message))
                {
                    oldMessages[old.NetId] = old.Message;
                }
            }

            this.petCareEntries.Clear();

            List<PetFeedTarget> pets = new List<PetFeedTarget>();
            this.TryCollectPetFeedPetList(false, pets, out int catCount, out string catStatus);
            this.TryCollectPetFeedPetList(true, pets, out int dogCount, out string dogStatus);

            foreach (PetFeedTarget pet in pets)
            {
                if (pet == null || pet.NetId == 0U || pet.IsMine != true)
                {
                    continue;
                }

                PetCareEntry entry = new PetCareEntry
                {
                    NetId = pet.NetId,
                    Name = pet.Name ?? string.Empty,
                    IsDog = pet.IsDog,
                    Fullness = pet.CurrentFullness,
                    BreedId = pet.BreedId,
                    EyeId = pet.EyeId,
                    WhiteId = pet.WhiteId,
                    Sex = pet.Sex
                };
                this.TryLoadPetCareStats(entry);
                this.TryLoadPetCareMotionCounts(entry);
                if (oldMessages.TryGetValue(entry.NetId, out string oldMessage))
                {
                    entry.Message = oldMessage;
                }

                this.petCareEntries.Add(entry);
            }

            this.petCareListStatus = "mine=" + this.petCareEntries.Count + " scanned=" + (catCount + dogCount);
            this.PetPlayLog("Pet care list: " + this.petCareListStatus + " catStatus=" + catStatus + " dogStatus=" + dogStatus);
        }

        // Fills vitality / fullness / chemistry (growth) / name from PetSystem.GetPetComponentData
        // via the Mono bridge. AuraMono ONLY: managed reflection over EcsClient/XDT* types is dead
        // code on this game (user rule — see prefer-auramono memory / TYPE_RESOLUTION.md).
        private bool TryLoadPetCareStats(PetCareEntry entry)
        {
            if (entry == null || entry.NetId == 0U)
            {
                return false;
            }

            return this.TryLoadPetCareStatsAuraMono(entry);
        }

        private unsafe bool TryLoadPetCareStatsAuraMono(PetCareEntry entry)
        {
            try
            {
                if (!this.EnsureAuraMonoApiReady() || !this.AttachAuraMonoThread()
                    || auraMonoRuntimeInvoke == null || auraMonoObjectGetClass == null)
                {
                    return false;
                }

                if (!this.TryResolveAuraMonoModule("XDTGameSystem.GameplaySystem.Pet.PetSystem", out IntPtr petSystemObj)
                    || petSystemObj == IntPtr.Zero)
                {
                    this.PetPlayLog("Pet care stats: AuraMono PetSystem module unavailable.");
                    return false;
                }

                IntPtr petSystemClass = auraMonoObjectGetClass(petSystemObj);
                IntPtr getDataMethod = this.FindAuraMonoMethodOnHierarchy(petSystemClass, "GetPetComponentData", 2);
                if (getDataMethod == IntPtr.Zero)
                {
                    this.PetPlayLog("Pet care stats: AuraMono GetPetComponentData(2) unavailable.");
                    return false;
                }

                if (!this.TryGetPetFeedAuraEntityTypeValue(entry.IsDog, out int entityTypeValue, out string enumStatus))
                {
                    this.PetPlayLog("Pet care stats: entity type value unavailable: " + enumStatus);
                    return false;
                }

                uint netId = entry.NetId;
                IntPtr exc = IntPtr.Zero;
                IntPtr* args = stackalloc IntPtr[2];
                args[0] = (IntPtr)(&entityTypeValue);
                args[1] = (IntPtr)(&netId);
                IntPtr dataObj = auraMonoRuntimeInvoke(getDataMethod, petSystemObj, (IntPtr)args, ref exc);
                if (exc != IntPtr.Zero || dataObj == IntPtr.Zero)
                {
                    return false;
                }

                // Boxed PetComponentData return — pin while member reads allocate (sgen moves).
                uint dataPin = AuraMonoPinNew(dataObj);
                try
                {
                    bool any = false;
                    if (this.TryGetNestedMonoIntMember(dataObj, out int vitality, "animalComponentData", "vitality"))
                    {
                        entry.Vitality = vitality;
                        // Species-wide cap, cached after the first successful table read.
                        int maxVitality = this.GetPetMaxVitality(entry.IsDog);
                        entry.VitalityMax = maxVitality > 0 ? maxVitality : -1;
                        any = true;
                    }

                    if (this.TryGetNestedMonoIntMember(dataObj, out int fullness, "animalComponentData", "fullness"))
                    {
                        entry.Fullness = fullness;
                        any = true;
                    }

                    if (this.TryGetMonoIntMember(dataObj, "chemistry", out int chemistry))
                    {
                        entry.Chemistry = chemistry;
                        any = true;
                    }

                    if (string.IsNullOrEmpty(entry.Name)
                        && this.TryGetMonoObjectMember(dataObj, "animalComponentData", out IntPtr animalObj) && animalObj != IntPtr.Zero
                        && this.TryGetMonoStringMember(animalObj, "name", out string petName) && !string.IsNullOrEmpty(petName))
                    {
                        entry.Name = petName;
                    }

                    return any;
                }
                finally
                {
                    AuraMonoPinFree(dataPin);
                }
            }
            catch (Exception ex)
            {
                this.PetPlayLog("Pet care stats (aura) netId=" + entry.NetId + " exception: " + ex.Message);
                return false;
            }
        }

        // One pet per interval keeps the OnGUI-path cost negligible; a "burst" (after favor-changed
        // or a finished session) walks the whole list quickly.
        private void TickPetCareAutoStatsRefresh()
        {
            if (this.petCareEntries.Count == 0 || Time.unscaledTime < this.petCareNextAutoStatsAt)
            {
                return;
            }

            float interval = this.petCareStatsBurstRemaining > 0 ? 0.15f : 0.7f;
            this.petCareNextAutoStatsAt = Time.unscaledTime + interval;
            if (this.petCareStatsBurstRemaining > 0)
            {
                this.petCareStatsBurstRemaining--;
            }

            if (this.petCareStatsCursor >= this.petCareEntries.Count)
            {
                this.petCareStatsCursor = 0;
            }

            PetCareEntry entry = this.petCareEntries[this.petCareStatsCursor];
            this.petCareStatsCursor++;
            if (entry != null)
            {
                this.TryLoadPetCareStats(entry);
            }
        }

        private void EnsurePetCareAutoRefreshHooks()
        {
            if (this.petCareAutoHooksRegistered)
            {
                return;
            }

            this.petCareAutoHooksRegistered = true;
            // Feeding finished for a specific pet (per-netId) — its fullness/vitality just changed.
            this.RegisterGameEventHookByNetId(PetFeedEndResultEventName, 4, this.OnPetCareFeedEndEvent);
            // Own-pet chemistry grew (global, payload = delta only, no netId) — burst-refresh all rows.
            this.RegisterGameEventHook(PetFavorChangedEventName, 4, this.OnPetCareFavorChangedEvent);
            // Pet(uint) replies. Installed with the list scan so both detours are up before a click.
            // The tip hook is the existing UITipEvent registration — BeginPetResult toasts after the begin event.
            this.RegisterGameEventHook(PetInteractionBeginResultEventName, PetInteractionResultEventBytes, this.OnPetInteractionBeginResultEvent);
            this.RegisterGameEventHookByNetId(PetInteractionEndResultEventName, PetInteractionResultEventBytes, this.OnPetInteractionEndResultEvent);
            this.EnsurePetCareTipHook();
        }

        private void OnPetCareFeedEndEvent(GameEventSnapshot e)
        {
            // Just refresh stats. The Feeding phase does NOT end on this event: it arrives before the
            // pet has walked over and eaten, so energy hasn't moved yet. The loop instead polls
            // energy (and listens for the "Energy increased" tip) to detect the real eating.
            this.RefreshPetCareEntryStats(e.NetId);
        }

        private void OnPetCareFavorChangedEvent(GameEventSnapshot e)
        {
            this.petCareStatsBurstRemaining = this.petCareEntries.Count;
            this.petCareNextAutoStatsAt = 0f;
        }

        private void RefreshPetCareEntryStats(uint netId)
        {
            if (netId == 0U)
            {
                return;
            }

            for (int i = 0; i < this.petCareEntries.Count; i++)
            {
                PetCareEntry entry = this.petCareEntries[i];
                if (entry != null && entry.NetId == netId)
                {
                    this.TryLoadPetCareStats(entry);
                    this.TryLoadPetCareMotionCounts(entry);
                    break;
                }
            }
        }

        // Counts the pet's learning motions: unlocked / total and how many of the unlocked ones are
        // already learned. Dogs gate unlocks on growth (TableDogLearningMotion.unlockGrowth); cat
        // motions have no unlock gate (TableKittyLearningMotion has no such field) — all count as
        // unlocked. Loaded on list refresh and after sessions — not in the per-second stats poll
        // (it enumerates the whole motion list via AuraMono).
        private void TryLoadPetCareMotionCounts(PetCareEntry entry)
        {
            if (entry == null || entry.NetId == 0U)
            {
                return;
            }

            try
            {
                List<PetCareMotionInfo> motions = new List<PetCareMotionInfo>(24);
                if (!this.TryCollectPetMotionsAuraMono(entry.NetId, entry.IsDog, motions, out int growth, out _) || motions.Count == 0)
                {
                    return;
                }

                // Cats: build the set of learning ids still locked at this growth (chemistry) from
                // the growth-level table; dogs use the per-motion unlockGrowth field.
                HashSet<int> catLockedIds = null;
                if (!entry.IsDog && this.TryGetCatGrowthLevels(out List<KeyValuePair<int, int>> levels))
                {
                    catLockedIds = new HashSet<int>();
                    foreach (KeyValuePair<int, int> level in levels)
                    {
                        // Key = needGrowth, Value = learningID unlocked at that level.
                        if (level.Value != 0 && growth < level.Key)
                        {
                            catLockedIds.Add(level.Value);
                        }
                    }
                }

                int unlocked = 0;
                int learned = 0;
                for (int i = 0; i < motions.Count; i++)
                {
                    PetCareMotionInfo motion = motions[i];
                    bool locked = entry.IsDog
                        ? (this.TryGetDogLearningMotionUnlockGrowth(motion.Id, out int unlockGrowth) && growth < unlockGrowth)
                        : (catLockedIds != null && catLockedIds.Contains(motion.Id));
                    if (locked)
                    {
                        continue;
                    }

                    unlocked++;
                    if (motion.Exp > 0 && motion.Exp >= motion.Exp2Learn)
                    {
                        learned++;
                    }
                }

                entry.MotionsTotal = motions.Count;
                entry.MotionsUnlocked = unlocked;
                entry.MotionsLearned = learned;
            }
            catch (Exception ex)
            {
                this.PetPlayLog("Pet care motion counts netId=" + entry.NetId + " exception: " + ex.Message);
            }
        }

        private void SetPetCareMessage(uint netId, string message)
        {
            if (netId == 0U)
            {
                return;
            }

            for (int i = 0; i < this.petCareEntries.Count; i++)
            {
                PetCareEntry entry = this.petCareEntries[i];
                if (entry != null && entry.NetId == netId)
                {
                    entry.Message = message ?? string.Empty;
                    break;
                }
            }
        }

        private bool TryGetPetCareBusyLabel(out string busy)
        {
            if (this.petPlayHeadlessCatState != PetPlayHeadlessCatState.Idle)
            {
                busy = "cat play";
                return true;
            }

            if (this.petPlayHeadlessDogState != PetPlayHeadlessDogState.Idle)
            {
                busy = "dog training";
                return true;
            }

            if (this.petPlayHeadlessWashState != PetPlayHeadlessWashState.Idle)
            {
                busy = "washing";
                return true;
            }

            if (this.petCareTrainLoopPhase != PetCareTrainLoopPhase.Idle)
            {
                busy = "train loop";
                return true;
            }

            if (this.petCareEnergyFeedPhase != PetCareEnergyFeedPhase.Idle)
            {
                busy = "energy feed";
                return true;
            }

            // Pending queue entries count as petting so the next send cannot overlap this session.
            if (this.petCarePetPhase != PetCarePetPhase.Idle || this.petCarePetQueue.Count > 0)
            {
                busy = "petting";
                return true;
            }

            busy = string.Empty;
            return false;
        }

        private bool IsPetCareEntryActiveSession(uint netId)
        {
            return netId != 0U
                && ((this.petPlayHeadlessCatState != PetPlayHeadlessCatState.Idle && this.petPlayHeadlessCatNetId == netId)
                    || (this.petPlayHeadlessDogState != PetPlayHeadlessDogState.Idle && this.petPlayHeadlessDogNetId == netId)
                    || (this.petPlayHeadlessWashState != PetPlayHeadlessWashState.Idle && this.petPlayHeadlessWashNetId == netId)
                    || (this.petCareTrainLoopPhase != PetCareTrainLoopPhase.Idle && this.petCareTrainLoopNetId == netId));
        }

        private void StopPetCareActiveSession()
        {
            this.StopPetCareTrainLoop("Train loop stopped by user after " + this.petCareTrainLoopSessions + " sessions.");

            if (this.petPlayHeadlessCatState != PetPlayHeadlessCatState.Idle)
            {
                this.StopHeadlessCatPlay("user");
            }

            if (this.petPlayHeadlessDogState != PetPlayHeadlessDogState.Idle)
            {
                this.TryInvokePetEndTease(this.petPlayHeadlessDogNetId);
                this.FinishHeadlessDogPlay("Training stopped by user after " + this.petPlayHeadlessDogAnswerCount + " rounds.");
            }

            if (this.petPlayHeadlessWashState != PetPlayHeadlessWashState.Idle)
            {
                this.TryInvokePetBathingCancel(this.petPlayHeadlessWashNetId);
                this.FinishHeadlessWash("Wash cancelled by user.");
            }
        }

        private void OnPetCarePlayClicked(PetCareEntry entry)
        {
            if (entry == null || entry.NetId == 0U)
            {
                return;
            }

            if (this.TryGetPetCareBusyLabel(out string busy))
            {
                this.SetPetCareMessage(entry.NetId, "Busy: " + busy + " already in progress.");
                return;
            }

            this.TryLoadPetCareStats(entry);

            // Either checkbox runs the loop. "Train until all learned" stops when every unlocked
            // action is learned. "Keep training while energy food remains" keeps that same loop
            // going until the energy-snack scan finds nothing. Play is what arms it; the checkbox
            // alone does not start a session.
            if (this.petCareTrainLoopEnabled || this.petCareTrainKeepWhileEnergyFood)
            {
                this.ArmPetCareTrainLoop(entry);
                this.SetPetCareMessage(entry.NetId, "Train loop: starting...");
                return;
            }

            // Same client-side pre-checks the game's interact command does (TeasePetCommand):
            // hungry = fullness <= 0 for owned pets; dog energy = vitality < teaseVitalityPointDecrease.
            if (entry.Fullness == 0)
            {
                this.SetPetCareMessage(entry.NetId, "Pet is hungry - feed it before playing.");
                return;
            }

            if (entry.IsDog)
            {
                int teaseCost = this.GetDogTeaseVitalityCost();
                if (teaseCost > 0 && entry.Vitality >= 0 && entry.Vitality < teaseCost)
                {
                    this.SetPetCareMessage(entry.NetId, "Not enough energy for play (" + entry.Vitality + "/" + teaseCost + " needed).");
                    return;
                }

                this.StartHeadlessDogPlay(entry.NetId, entry.Name);
            }
            else
            {
                if (entry.Vitality == 0)
                {
                    this.SetPetCareMessage(entry.NetId, "Not enough energy for play.");
                    return;
                }

                this.StartHeadlessCatPlayForTarget(entry.NetId, entry.Name);
            }
        }

        private void OnPetCareWashClicked(PetCareEntry entry)
        {
            if (entry == null || entry.NetId == 0U)
            {
                return;
            }

            if (this.TryGetPetCareBusyLabel(out string busy))
            {
                this.SetPetCareMessage(entry.NetId, "Busy: " + busy + " already in progress.");
                return;
            }

            this.StartHeadlessWash(entry.NetId, entry.Name);
        }

        // ================= Headless pet (MY PETS row button) =================
        // PetProtocolManager.Pet(uint) sends PetInteractionBeginNetworkCommand. The game's own
        // OnExecuteAsync is what enters PlayerStatePetPet and the petting camera; this path does not.

        private void OnPetCarePetClicked(PetCareEntry entry)
        {
            if (entry == null || entry.NetId == 0U)
            {
                return;
            }

            if (this.TryGetPetCareBusyLabel(out string busy))
            {
                this.SetPetCareMessage(entry.NetId, "Busy: " + busy + " already in progress.");
                return;
            }

            // Idle and nothing queued: drop leftover index bookkeeping so this pet is not prefixed.
            this.ResetPetCarePetQueueBookkeeping();
            this.TrySendPetCarePet(entry);
        }

        // Shared send for the row button and the species queue. The row click checks
        // TryGetPetCareBusyLabel first. Later queue pets call this only after the previous
        // session is idle, so the queue's own "petting" flag does not block the next send.
        private bool TrySendPetCarePet(PetCareEntry entry)
        {
            if (entry == null || entry.NetId == 0U)
            {
                return false;
            }

            this.TryLoadPetCareStats(entry);
            if (entry.Fullness == 0)
            {
                this.SetPetCarePetProgress(entry.NetId, "Pet is hungry - feed it before petting.");
                return false;
            }

            if (!this.TryInvokeAuraMonoPetUIntMethod("Pet", ref this.petPlayAuraPetPetMethod, entry.NetId))
            {
                this.SetPetCarePetProgress(entry.NetId, "Pet start failed (protocol unavailable).");
                return false;
            }

            this.petCarePetPhase = PetCarePetPhase.Beginning;
            this.petCarePetNetId = entry.NetId;
            this.petCarePetPhaseSentAt = Time.unscaledTime;
            this.SetPetCarePetProgress(entry.NetId, "Petting: asking server...");
            this.PetPlayLog("Pet: Pet sent netId=" + entry.NetId + ".");
            return true;
        }

        private void OnPetCarePetAllClicked(bool dogs)
        {
            if (this.IsPetCarePetQueueStopTarget(dogs))
            {
                int pending = this.petCarePetQueue.Count;
                this.petCarePetQueue.Clear();
                if (pending == 0)
                {
                    return;
                }

                if (this.petCarePetPhase == PetCarePetPhase.Idle)
                {
                    this.ResetPetCarePetQueueBookkeeping();
                    this.PetPlayLog("Pet queue stopped.");
                    return;
                }

                this.PetPlayLog("Pet queue stopped; the in-flight pet still runs until the server ends it.");
                return;
            }

            this.StartPetCarePetQueue(dogs);
        }

        private bool IsPetCarePetQueueStopTarget(bool dogs)
        {
            if (this.petCarePetQueueDogs != dogs || (this.petCarePetQueue.Count == 0 && !this.petCarePetQueueInFlight))
            {
                return false;
            }

            if (this.petCarePetQueue.Count > 0)
            {
                return true;
            }

            return this.petCarePetPhase != PetCarePetPhase.Idle;
        }

        private void StartPetCarePetQueue(bool dogs)
        {
            if (!this.petCareListVisible)
            {
                return;
            }

            if (this.TryGetPetCareBusyLabel(out string busy))
            {
                this.petCareListStatus = "Busy: " + busy + " already in progress.";
                this.PetPlayLog("Pet queue refused: " + busy + " already in progress.");
                return;
            }

            this.petCarePetQueue.Clear();
            for (int i = 0; i < this.petCareEntries.Count; i++)
            {
                PetCareEntry entry = this.petCareEntries[i];
                if (entry == null || entry.IsDog != dogs || entry.NetId == 0U)
                {
                    continue;
                }

                this.TryLoadPetCareStats(entry);
                if (entry.Fullness == 0)
                {
                    continue;
                }

                this.petCarePetQueue.Add(entry.NetId);
            }

            if (this.petCarePetQueue.Count == 0)
            {
                string none = dogs ? "No dogs to pet." : "No cats to pet.";
                this.petCareListStatus = none;
                this.PetPlayLog(none);
                return;
            }

            this.petCarePetQueueDogs = dogs;
            this.petCarePetQueueTotal = this.petCarePetQueue.Count;
            this.petCarePetQueueIndex = 0;
            this.petCarePetQueueInFlight = false;
            this.TryStartNextPetCarePetFromQueue();
        }

        // Takes the next netId only while the session is idle. A netId that left the list is
        // dropped. Hungry and invoke failures finish that pet and keep walking. The 30s watchdog
        // does not call this.
        private void TryStartNextPetCarePetFromQueue()
        {
            if (this.petCarePetPhase != PetCarePetPhase.Idle)
            {
                return;
            }

            while (this.petCarePetQueue.Count > 0)
            {
                uint netId = this.petCarePetQueue[0];
                this.petCarePetQueue.RemoveAt(0);
                this.petCarePetQueueIndex++;
                PetCareEntry entry = this.FindPetCareEntry(netId);
                if (entry == null || entry.NetId == 0U)
                {
                    continue;
                }

                // Set before Pet() so a synchronous end still sees this pet as the queue's.
                this.petCarePetQueueInFlight = true;
                if (!this.TrySendPetCarePet(entry))
                {
                    this.petCarePetQueueInFlight = false;
                    continue;
                }

                // A synchronous end may already have advanced or cleared the queue.
                return;
            }

            this.ResetPetCarePetQueueBookkeeping();
        }

        private void ResetPetCarePetQueueBookkeeping()
        {
            this.petCarePetQueue.Clear();
            this.petCarePetQueueDogs = false;
            this.petCarePetQueueInFlight = false;
            this.petCarePetQueueIndex = 0;
            this.petCarePetQueueTotal = 0;
        }

        private void SetPetCarePetProgress(uint netId, string message)
        {
            this.SetPetCareMessage(netId, this.FormatPetQueueProgress(message));
        }

        private string FormatPetQueueProgress(string message)
        {
            if (this.petCarePetQueueTotal <= 0 || this.petCarePetQueueIndex <= 0 || string.IsNullOrEmpty(message))
            {
                return message;
            }

            string index = this.petCarePetQueueIndex.ToString() + "/" + this.petCarePetQueueTotal.ToString();
            if (string.Equals(message, "Petting...", StringComparison.Ordinal))
            {
                return "Petting " + index + "...";
            }

            if (message.StartsWith("Petting:", StringComparison.Ordinal))
            {
                return "Petting " + index + message.Substring("Petting".Length);
            }

            return index + " " + message;
        }

        private void OnPetInteractionBeginResultEvent(GameEventSnapshot e)
        {
            // Global event, no pet id. Only the one session we just sent is in Beginning.
            if (this.petCarePetPhase != PetCarePetPhase.Beginning || this.petCarePetNetId == 0U)
            {
                return;
            }

            // Do not finish here. BeginPetResult dispatches the tip after this hook returns,
            // and that tip is what names a refusal.
            if (e.ReadBool(0))
            {
                this.petCarePetPhase = PetCarePetPhase.InProgress;
                this.petCarePetPhaseSentAt = Time.unscaledTime;
                this.SetPetCarePetProgress(this.petCarePetNetId, "Petting...");
                return;
            }

            this.petCarePetPhase = PetCarePetPhase.Refused;
            this.SetPetCarePetProgress(this.petCarePetNetId, "Pet refused.");
        }

        private void OnPetInteractionEndResultEvent(GameEventSnapshot e)
        {
            if (this.petCarePetPhase == PetCarePetPhase.Idle || e.NetId != this.petCarePetNetId)
            {
                return;
            }

            // showCleanToast (@4) stays with the game.
            this.FinishPetCarePetting(DescribePetInteractionEnd(e.ReadInt32(0)), true);
        }

        private void UpdatePetCarePetting()
        {
            float waited = Time.unscaledTime - this.petCarePetPhaseSentAt;
            if (this.petCarePetPhase == PetCarePetPhase.Beginning || this.petCarePetPhase == PetCarePetPhase.Refused)
            {
                if (waited > PetCarePetBeginTimeoutSeconds)
                {
                    this.FinishPetCarePetting("Pet start timed out.", true);
                }

                return;
            }

            if (this.petCarePetPhase == PetCarePetPhase.InProgress && waited > PetCarePetEndTimeoutSeconds)
            {
                // The server may still hold the player. Do not send another Pet().
                this.FinishPetCarePetting("Pet timed out — the server may still have the player busy until it ends the interaction.", false);
            }
        }

        private void FinishPetCarePetting(string message, bool continueQueue)
        {
            if (this.petCarePetPhase == PetCarePetPhase.Idle)
            {
                return;
            }

            uint netId = this.petCarePetNetId;
            bool fromQueue = this.petCarePetQueueInFlight;
            this.petCarePetPhase = PetCarePetPhase.Idle;
            this.petCarePetNetId = 0U;
            this.petCarePetQueueInFlight = false;
            if (!continueQueue)
            {
                this.petCarePetQueue.Clear();
            }

            if (netId != 0U)
            {
                if (!string.IsNullOrEmpty(message))
                {
                    string shown = (fromQueue && continueQueue) ? this.FormatPetQueueProgress(message) : message;
                    this.SetPetCareMessage(netId, shown);
                }

                this.RefreshPetCareEntryStats(netId);
            }

            this.PetPlayLog("Pet: " + message);
            if (fromQueue && continueQueue)
            {
                this.TryStartNextPetCarePetFromQueue();
                return;
            }

            if (this.petCarePetQueue.Count == 0)
            {
                this.ResetPetCarePetQueueBookkeeping();
            }
        }

        // PetInteractionEndResult: 0 Invalid, 1 GoodMood, 2 BadMood, 3 Angry,
        // 4 VeryHappy, 5 Happy, 6 Good, 7 Bad, 8 Angry. 4-8 counted; 1-3 finished without counting.
        private static string DescribePetInteractionEnd(int result)
        {
            switch (result)
            {
                case 0: return "Petting finished (invalid).";
                case 1: return "Petting finished (good mood) - did not count.";
                case 2: return "Petting finished (bad mood) - did not count.";
                case 3: return "Petting finished (angry) - did not count.";
                case 4: return "Petted (very happy).";
                case 5: return "Petted (happy).";
                case 6: return "Petted.";
                case 7: return "Petted (bad mood).";
                case 8: return "Petted (angry).";
                default: return "Petting finished (result " + result + ").";
            }
        }

        // Begin-failure tips only. Any other id stays on the train-loop / energy path.
        private static bool TryDescribePetCarePetTip(int tipId, out string message)
        {
            switch (tipId)
            {
                case PetTipDogAngry:
                case PetTipCatAngry:
                    message = "Pet is angry - petting unavailable.";
                    return true;
                case PetTipDogPetBusy:
                case PetTipCatPetBusy:
                    message = "Pet is busy - petting unavailable.";
                    return true;
                case PetTipDogPlayerBusy:
                case PetTipCatPlayerBusy:
                    message = "Player is busy - petting unavailable.";
                    return true;
                case PetTipNoStamina:
                    message = "No player stamina for petting.";
                    return true;
                case PetTipDogHungry:
                case PetTipCatHungry:
                    message = "Pet is hungry - feed it before petting.";
                    return true;
                case PetTipDogInvalid:
                case PetTipCatInvalid:
                    message = "Petting unavailable (invalid).";
                    return true;
                case PetTipFeatureClosed:
                    message = "Petting unavailable (feature closed).";
                    return true;
                default:
                    message = null;
                    return false;
            }
        }

        // ================= Standalone energy feed (MY PETS row button) =================

        // True when feeding this pet an energy snack would be a no-op: the game refuses it at full
        // vitality (CatFeedPanel toasts 10133), so the row button greys out instead of sending a
        // feed that can only time out.
        //
        // Reads the cap STORED ON THE ENTRY, never GetPetMaxVitality: the UI calls this for every
        // row on every gated frame, and the resolver walks a Mono table. TryLoadPetCareStatsAuraMono
        // already stamps VitalityMax beside Vitality, so the value here is exactly as fresh as the
        // energy it is compared against. VitalityMax <= 0 means the table would not read — no gate.
        private static bool IsPetCareEntryEnergyFull(PetCareEntry entry)
        {
            return entry != null
                && entry.Vitality >= 0
                && entry.VitalityMax > 0
                && entry.Vitality >= entry.VitalityMax;
        }

        private void OnPetCareEnergyFeedClicked(PetCareEntry entry)
        {
            if (entry == null || entry.NetId == 0U)
            {
                return;
            }

            if (this.TryGetPetCareBusyLabel(out string busy))
            {
                this.SetPetCareMessage(entry.NetId, "Busy: " + busy + " already in progress.");
                return;
            }

            // The row's cached stats can be a poll cycle stale; the full-energy check is worth a
            // fresh read, exactly as OnPetCarePlayClicked does before its own gates.
            this.TryLoadPetCareStats(entry);

            if (IsPetCareEntryEnergyFull(entry))
            {
                this.SetPetCareMessage(entry.NetId,
                    "Energy is already full (" + entry.Vitality + "/" + entry.VitalityMax + ").");
                return;
            }

            if (!this.TryFindPetEnergyFood(entry.IsDog, out uint toolNetId, out string itemName, out int itemVitality, out string findStatus))
            {
                this.SetPetCareMessage(entry.NetId, "No energy food in bag or warehouse (" + findStatus + ").");
                this.PetPlayLog("Energy feed: no energy item for " + (entry.IsDog ? "dog" : "cat") + " netId=" + entry.NetId + " - " + findStatus + ".");
                return;
            }

            if (!this.TryInvokePetFeedPrepareAuraMono(entry.NetId, out string prepStatus))
            {
                this.SetPetCareMessage(entry.NetId, "Feed prepare failed (" + prepStatus + ").");
                this.PetPlayLog("Energy feed: prepare failed netId=" + entry.NetId + " - " + prepStatus + ".");
                return;
            }

            this.EnsurePetCareTipHook();
            this.petCareEnergyFeedPhase = PetCareEnergyFeedPhase.Prepare;
            this.petCareEnergyFeedNetId = entry.NetId;
            this.petCareEnergyFeedToolNetId = toolNetId;
            this.petCareEnergyFeedItemName = itemName ?? string.Empty;
            this.petCareEnergyFeedStartVitality = entry.Vitality;
            this.petCareEnergyFeedNextActionAt = Time.unscaledTime + 0.25f;
            this.SetPetCareMessage(entry.NetId, "Feeding '" + itemName + "' (+" + itemVitality + " energy)...");
            this.PetPlayLog("Energy feed: '" + itemName + "' item netId=" + toolNetId + " -> pet netId=" + entry.NetId
                + " (energy " + entry.Vitality + ", +" + itemVitality + ").");
        }

        // Mirrors the train loop's FeedPrepare/Feeding phases (PetCareTrainLoopDecideNextStep and
        // UpdatePetCareTrainLoop) without the session bookkeeping: prepare, begin with a tool-only
        // payload, then wait for the pet to walk over and eat.
        private void UpdatePetCareEnergyFeed()
        {
            float now = Time.unscaledTime;
            switch (this.petCareEnergyFeedPhase)
            {
                case PetCareEnergyFeedPhase.Prepare:
                    if (now < this.petCareEnergyFeedNextActionAt)
                    {
                        return;
                    }

                    // Empty foods list + the energy item in BeginFeed's HobbyToolNetId slot.
                    if (!this.TryInvokePetFeedBeginAuraMono(this.petCareEnergyFeedNetId, new List<uint>(), this.petCareEnergyFeedToolNetId, out string beginStatus))
                    {
                        this.FinishPetCareEnergyFeed("Energy feed failed (" + beginStatus + ").", false);
                        return;
                    }

                    this.petCareEnergyFeedPhase = PetCareEnergyFeedPhase.Feeding;
                    this.petCareEnergyFeedSentAt = now;
                    this.petCareEnergyFeedNextPollAt = now + 1f;
                    return;

                case PetCareEnergyFeedPhase.Feeding:
                    // The "Energy increased" tip (259) is the precise finish and is handled in
                    // OnPetCareTipEvent; this poll is the backstop for a dropped tip, and the
                    // timeout is the backstop for a pet that never walked over at all.
                    if (now >= this.petCareEnergyFeedNextPollAt)
                    {
                        this.petCareEnergyFeedNextPollAt = now + 1f;
                        this.RefreshPetCareEntryStats(this.petCareEnergyFeedNetId);
                        PetCareEntry fedEntry = this.FindPetCareEntry(this.petCareEnergyFeedNetId);
                        if (fedEntry != null && fedEntry.Vitality > this.petCareEnergyFeedStartVitality)
                        {
                            this.FinishPetCareEnergyFeed(
                                "Energy " + this.petCareEnergyFeedStartVitality + " -> " + fedEntry.Vitality
                                + " ('" + this.petCareEnergyFeedItemName + "').", true);
                            return;
                        }
                    }

                    if (now - this.petCareEnergyFeedSentAt > PetCareFeedMaxWaitSeconds)
                    {
                        this.RefreshPetCareEntryStats(this.petCareEnergyFeedNetId);
                        this.FinishPetCareEnergyFeed(
                            "Energy did not change within " + PetCareFeedMaxWaitSeconds.ToString("F0") + "s - is the pet reachable?", false);
                    }

                    return;
            }
        }

        private void FinishPetCareEnergyFeed(string message, bool success)
        {
            if (this.petCareEnergyFeedPhase == PetCareEnergyFeedPhase.Idle)
            {
                return;
            }

            uint netId = this.petCareEnergyFeedNetId;
            this.petCareEnergyFeedPhase = PetCareEnergyFeedPhase.Idle;
            this.petCareEnergyFeedNetId = 0U;
            this.petCareEnergyFeedToolNetId = 0U;
            this.petCareEnergyFeedStartVitality = -1;
            if (netId != 0U && !string.IsNullOrEmpty(message))
            {
                this.SetPetCareMessage(netId, message);
            }
            this.PetPlayLog("Energy feed " + (success ? "done" : "ended") + " netId=" + netId + ": " + message);
        }

        // ================= Train-until-learned loop =================

        private void ArmPetCareTrainLoop(PetCareEntry entry)
        {
            this.EnsurePetCareTipHook();
            this.petCareTrainLoopNetId = entry.NetId;
            this.petCareTrainLoopIsDog = entry.IsDog;
            this.petCareTrainLoopName = entry.Name ?? string.Empty;
            this.petCareTrainLoopSessions = 0;
            this.petCareTrainLoopFeedAttempts = 0;
            this.petCareTrainLoopZeroSessions = 0;
            this.petCareTrainLoopForceFeed = false;
            this.petCareTrainLoopPendingReject = false;
            this.petCareTrainLoopStopAfterSession = false;
            this.petCareTrainLoopLastTipId = 0;
            this.petCareTrainLoopLastVitality = entry.Vitality;
            this.petCareTrainLoopPhase = PetCareTrainLoopPhase.Delay;
            this.petCareTrainLoopNextActionAt = Time.unscaledTime;
            FeatureLog.Life("PetPlay", "train loop armed for " + (entry.IsDog ? "dog" : "cat") + " netId=" + entry.NetId);
        }

        private void EnsurePetCareTipHook()
        {
            if (this.petCareTipHookRegistered)
            {
                return;
            }

            this.petCareTipHookRegistered = true;
            this.RegisterGameEventHook(UITipEventName, 4, this.OnPetCareTipEvent);
        }

        // Captures the game's tip toasts so the cat train loop can read the EXACT reject reason
        // (energy / all-learned / busy / hungry / stamina) instead of blindly feeding. Only the meow
        // tease-begin reject codes are recorded, and only while a cat train loop is running.
        private void OnPetCareTipEvent(GameEventSnapshot e)
        {
            bool petting = this.petCarePetPhase != PetCarePetPhase.Idle;
            if (this.petCareTrainLoopPhase == PetCareTrainLoopPhase.Idle
                && this.petCareEnergyFeedPhase == PetCareEnergyFeedPhase.Idle
                && !petting)
            {
                return;
            }

            int tipId = e.ReadInt32(0);

            // Refusal tips arrive after the begin hook. Only beginning/refused; an in-progress
            // tip is not a begin failure. Unmapped ids fall through to the train/energy path.
            if (this.petCarePetPhase == PetCarePetPhase.Refused || this.petCarePetPhase == PetCarePetPhase.Beginning)
            {
                if (TryDescribePetCarePetTip(tipId, out string petMessage))
                {
                    this.FinishPetCarePetting(petMessage, true);
                    return;
                }
            }

            if (this.petCareTrainLoopPhase == PetCareTrainLoopPhase.Idle
                && this.petCareEnergyFeedPhase == PetCareEnergyFeedPhase.Idle)
            {
                return;
            }

            // Same "done eating" signal as the train loop's, for the standalone row feed.
            if (tipId == PetTipEnergyIncreased && this.petCareEnergyFeedPhase == PetCareEnergyFeedPhase.Feeding)
            {
                this.FinishPetCareEnergyFeed("Energy restored with '" + this.petCareEnergyFeedItemName + "'.", true);
                return;
            }

            // "Energy increased" (cats and dogs) — the pet has arrived and eaten; energy is up. This
            // is the exact "done eating" signal, so end the Feeding wait immediately with a short
            // settle for the animation. The energy poll in the Feeding phase is the backstop.
            if (tipId == PetTipEnergyIncreased && this.petCareTrainLoopPhase == PetCareTrainLoopPhase.Feeding)
            {
                this.petCareTrainLoopFeedAttempts = 0;
                this.petCareTrainLoopPhase = PetCareTrainLoopPhase.Delay;
                this.petCareTrainLoopNextActionAt = Time.unscaledTime + PetCareFeedConfirmedSeconds;
                this.PetPlayLog("Train loop: 'Energy increased' tip - pet ate, resuming in " + PetCareFeedConfirmedSeconds.ToString("F1") + "s.");
                return;
            }

            // Record the tease-begin reject reason (dog and cat) for the session-finished handler.
            switch (tipId)
            {
                case MeowTipVitalityLow:
                case MeowTipAllLearned:
                case MeowTipOccupied:
                case MeowTipOtherTeasing:
                case MeowTipHungry:
                case MeowTipOwnerStamina:   // == Dog... NoStamina 11033
                case DogTipInvalid:
                case DogTipFeatureNotOpen:
                case DogTipPlayerOccupied:
                case DogTipPetOccupied:
                case DogTipHungry:
                case DogTipNoVitality:
                    this.petCareTrainLoopLastTipId = tipId;
                    this.petCareTrainLoopLastTipAt = Time.unscaledTime;
                    break;
            }
        }

        private void StopPetCareTrainLoop(string message)
        {
            this.petCareTrainLoopStopAfterSession = false;
            if (this.petCareTrainLoopPhase == PetCareTrainLoopPhase.Idle)
            {
                return;
            }

            uint netId = this.petCareTrainLoopNetId;
            this.petCareTrainLoopPhase = PetCareTrainLoopPhase.Idle;
            this.petCareTrainLoopNetId = 0U;
            if (netId != 0U && !string.IsNullOrEmpty(message))
            {
                this.SetPetCareMessage(netId, message);
            }
            this.PetPlayLog("Train loop: " + message);
        }

        // False edge of "Keep training while energy food remains". Does not cancel the headless
        // cat or dog session (no EndTease / CancelTease). WaitSession finishes on the server;
        // any phase that has not started a session stops the loop so the next one is not armed.
        private void OnPetCareTrainKeepWhileEnergyFoodTurnedOff()
        {
            if (this.petCareTrainLoopPhase == PetCareTrainLoopPhase.WaitSession)
            {
                this.petCareTrainLoopStopAfterSession = true;
                this.PetPlayLog("Train loop: keep-training off - finishing the current session, then stopping.");
                return;
            }

            if (this.petCareTrainLoopPhase == PetCareTrainLoopPhase.Delay
                || this.petCareTrainLoopPhase == PetCareTrainLoopPhase.FeedPrepare
                || this.petCareTrainLoopPhase == PetCareTrainLoopPhase.Feeding)
            {
                this.StopPetCareTrainLoop("Train loop stopped: keep-training switched off.");
            }
        }

        private void ReschedulePetCareTrainLoopDecide(float delaySeconds, string reason)
        {
            this.petCareTrainLoopPendingReject = false;
            this.petCareTrainLoopPhase = PetCareTrainLoopPhase.Delay;
            this.petCareTrainLoopNextActionAt = Time.unscaledTime + delaySeconds;
            this.PetPlayLog("Train loop: " + reason);
        }

        // Called from the cat/dog session Finish paths so the loop can schedule the next step.
        private void OnPetCareTrainLoopSessionFinished(uint netId, int answersInSession)
        {
            if (this.petCareTrainLoopPhase != PetCareTrainLoopPhase.WaitSession
                || netId != this.petCareTrainLoopNetId)
            {
                return;
            }

            // Checkbox went off during this session: the headless run already reached its server
            // end. Stop here so Decide never arms another one.
            if (this.petCareTrainLoopStopAfterSession)
            {
                this.StopPetCareTrainLoop("Train loop stopped: keep-training switched off.");
                return;
            }

            if (answersInSession > 0)
            {
                this.petCareTrainLoopZeroSessions = 0;
                this.petCareTrainLoopPhase = PetCareTrainLoopPhase.Delay;
                this.petCareTrainLoopNextActionAt = Time.unscaledTime + 2.5f;
                return;
            }

            this.petCareTrainLoopZeroSessions++;

            // The reject TIP (UITipEvent) is dispatched AFTER the PetTease*ResultEvent that triggered
            // this Finish, so it hasn't been captured yet on this same drain. Defer the reason check a
            // fraction of a second so the tip lands first.
            this.petCareTrainLoopPendingReject = true;
            this.petCareTrainLoopPhase = PetCareTrainLoopPhase.Delay;
            this.petCareTrainLoopNextActionAt = Time.unscaledTime + 0.4f;
        }

        private void EvaluatePetCareTrainReject(float nowArg)
        {
            // Cats have NO client-side energy threshold (unlike dogs). Instead of guessing, read the
            // exact reject reason from the game's tip toast (UITipEvent) captured during the session.
            if (!this.petCareTrainLoopIsDog)
            {
                int tip = Time.unscaledTime - this.petCareTrainLoopLastTipAt < 4f ? this.petCareTrainLoopLastTipId : 0;
                this.petCareTrainLoopLastTipId = 0;

                switch (tip)
                {
                    case MeowTipAllLearned:
                        if (this.petCareTrainKeepWhileEnergyFood)
                        {
                            this.ReschedulePetCareTrainLoopDecide(2.5f, "cat learned every action - energy food remains, continuing.");
                            return;
                        }
                        this.StopPetCareTrainLoop("Train loop DONE: cat has learned every available action.");
                        return;
                    case MeowTipOwnerStamina:
                        if (this.petCareTrainKeepWhileEnergyFood)
                        {
                            this.ReschedulePetCareTrainLoopDecide(5f, "stamina low - energy food remains, retrying.");
                            return;
                        }
                        this.StopPetCareTrainLoop("Train loop stopped: your stamina is too low - rest first.");
                        return;
                    case MeowTipHungry:
                        if (this.petCareTrainKeepWhileEnergyFood)
                        {
                            this.ReschedulePetCareTrainLoopDecide(2f, "cat hungry - energy food remains, feeding one snack.");
                            return;
                        }
                        this.StopPetCareTrainLoop("Train loop stopped: cat is hungry - feed it normal food first.");
                        return;
                    case MeowTipOccupied:
                    case MeowTipOtherTeasing:
                        // Temporarily busy — just wait and retry, no feeding.
                        if (this.petCareTrainLoopZeroSessions >= 8 && !this.petCareTrainKeepWhileEnergyFood)
                        {
                            this.StopPetCareTrainLoop("Train loop stopped: cat stays busy.");
                            return;
                        }
                        this.petCareTrainLoopPhase = PetCareTrainLoopPhase.Delay;
                        this.petCareTrainLoopNextActionAt = Time.unscaledTime + 5f;
                        this.PetPlayLog("Train loop: cat busy (tip " + tip + ") - waiting 5s.");
                        return;
                    case MeowTipVitalityLow:
                    default:
                        // Low energy (or no tip captured) — feed the energy item and retry. The
                        // feedAttempts guard stops if energy is already maxed (real cause is elsewhere).
                        if (this.petCareTrainLoopZeroSessions >= 8 && !this.petCareTrainKeepWhileEnergyFood)
                        {
                            this.StopPetCareTrainLoop("Train loop stopped: cat won't start even after feeding.");
                            return;
                        }
                        this.petCareTrainLoopForceFeed = true;
                        this.petCareTrainLoopPhase = PetCareTrainLoopPhase.Delay;
                        this.petCareTrainLoopNextActionAt = Time.unscaledTime + 2f;
                        this.PetPlayLog("Train loop: cat needs energy (tip " + (tip == 0 ? "none" : tip.ToString()) + ") - feeding.");
                        return;
                }
            }

            // Dog: read the exact reject reason from the tip toast (same idea as the cat path). The
            // common case right after an energy feed is PetOccupied (231) — the dog is still eating;
            // just retry shortly instead of blaming energy or giving up.
            int dogTip = Time.unscaledTime - this.petCareTrainLoopLastTipAt < 4f ? this.petCareTrainLoopLastTipId : 0;
            this.petCareTrainLoopLastTipId = 0;

            switch (dogTip)
            {
                case DogTipHungry:
                    if (this.petCareTrainKeepWhileEnergyFood)
                    {
                        this.ReschedulePetCareTrainLoopDecide(2f, "dog hungry - energy food remains, feeding one snack.");
                        return;
                    }
                    this.StopPetCareTrainLoop("Train loop stopped: dog is hungry - feed it normal food first.");
                    return;
                case MeowTipOwnerStamina: // 11033 NoStamina (player)
                    if (this.petCareTrainKeepWhileEnergyFood)
                    {
                        this.ReschedulePetCareTrainLoopDecide(5f, "stamina low - energy food remains, retrying.");
                        return;
                    }
                    this.StopPetCareTrainLoop("Train loop stopped: your stamina is too low - rest first.");
                    return;
                case DogTipInvalid:
                case DogTipFeatureNotOpen:
                    if (this.petCareTrainKeepWhileEnergyFood)
                    {
                        this.ReschedulePetCareTrainLoopDecide(5f, "dog train rejected (tip " + dogTip + ") - energy food remains, retrying.");
                        return;
                    }
                    this.StopPetCareTrainLoop("Train loop stopped: dog can't train (tip " + dogTip + ").");
                    return;
                case DogTipPetOccupied:
                case DogTipPlayerOccupied:
                    // Busy (still finishing the eating animation) — NOT a real failure. Retry with a
                    // progressive delay so we don't spam prepare while the animation plays out.
                    if (this.petCareTrainLoopZeroSessions >= 12 && !this.petCareTrainKeepWhileEnergyFood)
                    {
                        this.StopPetCareTrainLoop("Train loop stopped: dog stays busy.");
                        return;
                    }
                    float busyDelay = Mathf.Min(3f + this.petCareTrainLoopZeroSessions * 1.5f, 7f);
                    this.petCareTrainLoopPhase = PetCareTrainLoopPhase.Delay;
                    this.petCareTrainLoopNextActionAt = Time.unscaledTime + busyDelay;
                    this.PetPlayLog("Train loop: dog busy (tip " + dogTip + ") - retry in " + busyDelay.ToString("F1") + "s.");
                    return;
                case DogTipNoVitality:
                default:
                    // Low energy (or no tip captured) — the pre-check usually catches dog energy, but
                    // fall back to feeding on a run of failures; the feedAttempts guard bounds it.
                    if (this.petCareTrainLoopZeroSessions >= 6 && !this.petCareTrainKeepWhileEnergyFood)
                    {
                        this.StopPetCareTrainLoop("Train loop stopped: sessions keep failing (busy, or nothing left to learn).");
                        return;
                    }
                    this.petCareTrainLoopForceFeed = dogTip == DogTipNoVitality || this.petCareTrainLoopZeroSessions % 3 == 0;
                    float backoff = Mathf.Min(4f + this.petCareTrainLoopZeroSessions * 2f, 12f);
                    this.petCareTrainLoopPhase = PetCareTrainLoopPhase.Delay;
                    this.petCareTrainLoopNextActionAt = Time.unscaledTime + backoff;
                    this.PetPlayLog("Train loop: empty dog session #" + this.petCareTrainLoopZeroSessions + " (tip " + (dogTip == 0 ? "none" : dogTip.ToString()) + ") - retry in " + backoff.ToString("F0") + "s.");
                    return;
            }
        }

        private void UpdatePetCareTrainLoop()
        {
            float now = Time.unscaledTime;
            switch (this.petCareTrainLoopPhase)
            {
                case PetCareTrainLoopPhase.Delay:
                    if (now < this.petCareTrainLoopNextActionAt)
                    {
                        return;
                    }

                    if (this.petCareTrainLoopPendingReject)
                    {
                        this.petCareTrainLoopPendingReject = false;
                        this.EvaluatePetCareTrainReject(now);
                    }
                    else
                    {
                        this.PetCareTrainLoopDecideNextStep(now);
                    }
                    break;

                case PetCareTrainLoopPhase.FeedPrepare:
                    if (now < this.petCareTrainLoopNextActionAt)
                    {
                        return;
                    }

                    // Prepare was sent; now begin the feed with ONLY the energy item (hobby tool slot).
                    if (!this.TryInvokePetFeedBeginAuraMono(this.petCareTrainLoopNetId, new List<uint>(), this.petCareTrainLoopPendingToolNetId, out string beginStatus))
                    {
                        this.StopPetCareTrainLoop("Train loop stopped: energy feed failed (" + beginStatus + ").");
                        return;
                    }

                    this.petCareTrainLoopPhase = PetCareTrainLoopPhase.Feeding;
                    this.petCareTrainLoopFeedSentAt = now;
                    this.petCareTrainLoopNextFeedPollAt = now + 1f;
                    break;

                case PetCareTrainLoopPhase.Feeding:
                {
                    float sinceFeed = now - this.petCareTrainLoopFeedSentAt;

                    // Tracking only: refresh stats so feedAttempts resets once the server applies the
                    // energy (mid-eat). This does NOT resume the loop — the "Energy increased!" tip
                    // (259, handled in OnPetCareTipEvent) at the end of the animation does that.
                    if (now >= this.petCareTrainLoopNextFeedPollAt)
                    {
                        this.petCareTrainLoopNextFeedPollAt = now + 1f;
                        this.RefreshPetCareEntryStats(this.petCareTrainLoopNetId);
                        PetCareEntry fedEntry = this.FindPetCareEntry(this.petCareTrainLoopNetId);
                        if (fedEntry != null && fedEntry.Vitality > this.petCareTrainLoopLastVitality)
                        {
                            this.petCareTrainLoopFeedAttempts = 0;
                        }
                    }

                    if (sinceFeed > PetCareFeedMaxWaitSeconds)
                    {
                        // No "Energy increased" tip arrived — judge with whatever we have.
                        this.RefreshPetCareEntryStats(this.petCareTrainLoopNetId);
                        this.petCareTrainLoopPhase = PetCareTrainLoopPhase.Delay;
                        this.petCareTrainLoopNextActionAt = now + 0.5f;
                        this.PetPlayLog("Train loop: no 'Energy increased' tip within " + PetCareFeedMaxWaitSeconds.ToString("F0") + "s of feeding - judging.");
                    }
                    break;
                }
            }
        }

        private PetCareEntry FindPetCareEntry(uint netId)
        {
            for (int i = 0; i < this.petCareEntries.Count; i++)
            {
                if (this.petCareEntries[i] != null && this.petCareEntries[i].NetId == netId)
                {
                    return this.petCareEntries[i];
                }
            }

            return null;
        }

        private void PetCareTrainLoopDecideNextStep(float now)
        {
            uint netId = this.petCareTrainLoopNetId;
            this.RefreshPetCareEntryStats(netId);

            PetCareEntry entry = this.FindPetCareEntry(netId);
            if (entry == null)
            {
                this.StopPetCareTrainLoop("Train loop stopped: pet not in list anymore.");
                return;
            }

            if (!this.petCareTrainKeepWhileEnergyFood
                && entry.MotionsTotal >= 0 && entry.MotionsUnlocked >= 0 && entry.MotionsLearned >= entry.MotionsUnlocked)
            {
                this.StopPetCareTrainLoop("Train loop DONE: all " + entry.MotionsUnlocked + " unlocked actions learned (sessions=" + this.petCareTrainLoopSessions + ").");
                return;
            }

            int dogCost = entry.IsDog ? this.GetDogTeaseVitalityCost() : 0;
            bool lowEnergy = entry.IsDog
                ? (dogCost > 0 && entry.Vitality >= 0 && entry.Vitality < dogCost)
                : entry.Vitality == 0;
            bool hungry = entry.Fullness == 0;

            if (lowEnergy || hungry || this.petCareTrainLoopForceFeed)
            {
                this.petCareTrainLoopForceFeed = false;
                if (this.petCareTrainLoopFeedAttempts >= 3 && !this.petCareTrainKeepWhileEnergyFood)
                {
                    this.StopPetCareTrainLoop("Train loop stopped: feeding did not restore energy (attempts=" + this.petCareTrainLoopFeedAttempts + ").");
                    return;
                }

                if (!this.TryFindPetEnergyFood(entry.IsDog, out uint toolNetId, out string foodName, out int foodVitality, out string findStatus))
                {
                    this.StopPetCareTrainLoop(this.petCareTrainKeepWhileEnergyFood
                        ? ("Train loop stopped: energy food used up (" + findStatus + ").")
                        : ("Train loop stopped: no energy food in bag (" + findStatus + ")."));
                    return;
                }

                this.petCareTrainLoopFeedAttempts++;
                this.petCareTrainLoopLastVitality = entry.Vitality;
                this.petCareTrainLoopPendingToolNetId = toolNetId;
                this.SetPetCareMessage(netId, "Feeding '" + foodName + "' (+"+ foodVitality + " energy)...");
                this.PetPlayLog("Train loop: feeding energy item '" + foodName + "' netId=" + toolNetId + " to pet " + netId + ".");

                if (!this.TryInvokePetFeedPrepareAuraMono(netId, out string prepStatus))
                {
                    this.StopPetCareTrainLoop("Train loop stopped: feed prepare failed (" + prepStatus + ").");
                    return;
                }

                this.petCareTrainLoopPhase = PetCareTrainLoopPhase.FeedPrepare;
                this.petCareTrainLoopNextActionAt = now + 0.25f;
                return;
            }

            // Energy and food are fine — run the next training session (postpone while any other
            // headless session is still winding down).
            if (this.petPlayHeadlessCatState != PetPlayHeadlessCatState.Idle
                || this.petPlayHeadlessDogState != PetPlayHeadlessDogState.Idle
                || this.petPlayHeadlessWashState != PetPlayHeadlessWashState.Idle)
            {
                this.petCareTrainLoopNextActionAt = now + 2f;
                return;
            }

            if (this.petCareTrainKeepWhileEnergyFood)
            {
                if (!this.TryFindPetEnergyFood(entry.IsDog, out uint sessionToolNetId, out string sessionFoodName, out int sessionVitality, out string sessionFindStatus))
                {
                    this.StopPetCareTrainLoop("Train loop stopped: energy food used up (" + sessionFindStatus + ").");
                    return;
                }

                this.PetPlayLog("Train loop: energy food remains ('" + sessionFoodName + "' +" + sessionVitality + ", netId=" + sessionToolNetId + ").");
            }

            this.petCareTrainLoopSessions++;
            this.petCareTrainLoopLastTipId = 0; // fresh reject reason for this session
            this.petCareTrainLoopPhase = PetCareTrainLoopPhase.WaitSession;
            if (entry.IsDog)
            {
                this.StartHeadlessDogPlay(netId, entry.Name);
                if (this.petPlayHeadlessDogState == PetPlayHeadlessDogState.Idle)
                {
                    this.StopPetCareTrainLoop("Train loop stopped: dog session failed to start.");
                }
            }
            else
            {
                this.StartHeadlessCatPlayForTarget(netId, entry.Name);
                if (this.petPlayHeadlessCatState == PetPlayHeadlessCatState.Idle)
                {
                    this.StopPetCareTrainLoop("Train loop stopped: cat session failed to start.");
                }
            }
        }

        // Finds an ENERGY pet item. These are NOT foods: PetSystem sorts hobby-tool items
        // (TableDogfooditem.isHobbyTool / TableCatfooditem.catHobbyTool — Energy Dog Food / Energy
        // Fish Jerky) into a separate _toolItems list exposed via GetTools(); the food collectors
        // never see them. InitFoods(EntityType) scans the BACKPACK AND THE WAREHOUSE in one pass.
        // Prefers the lowest-vitality item to conserve stronger snacks.
        private unsafe bool TryFindPetEnergyFood(bool isDog, out uint itemNetId, out string itemName, out int vitality, out string status)
        {
            itemNetId = 0U;
            itemName = string.Empty;
            vitality = 0;
            status = "not scanned";

            try
            {
                if (!this.EnsureAuraMonoApiReady() || !this.AttachAuraMonoThread()
                    || auraMonoRuntimeInvoke == null || auraMonoObjectGetClass == null)
                {
                    status = "AuraMono API unavailable";
                    return false;
                }

                if (!this.TryResolveAuraMonoModule("XDTGameSystem.GameplaySystem.Pet.PetSystem", out IntPtr petSystemObj)
                    || petSystemObj == IntPtr.Zero)
                {
                    status = "PetSystem unavailable";
                    return false;
                }

                IntPtr petSystemClass = auraMonoObjectGetClass(petSystemObj);
                IntPtr initFoodsMethod = this.FindAuraMonoMethodOnHierarchy(petSystemClass, "InitFoods", 1);
                IntPtr getToolsMethod = this.FindAuraMonoMethodOnHierarchy(petSystemClass, "GetTools", 0);
                if (initFoodsMethod == IntPtr.Zero || getToolsMethod == IntPtr.Zero)
                {
                    status = "InitFoods(1)/GetTools unavailable initFoods=0x" + initFoodsMethod.ToInt64().ToString("X")
                        + " getTools=0x" + getToolsMethod.ToInt64().ToString("X");
                    return false;
                }

                if (!this.TryGetPetFeedAuraEntityTypeValue(isDog, out int entityTypeValue, out string enumStatus))
                {
                    status = "entity type unavailable: " + enumStatus;
                    return false;
                }

                IntPtr exc = IntPtr.Zero;
                IntPtr* initArgs = stackalloc IntPtr[1];
                initArgs[0] = (IntPtr)(&entityTypeValue);
                auraMonoRuntimeInvoke(initFoodsMethod, petSystemObj, (IntPtr)initArgs, ref exc);
                if (exc != IntPtr.Zero)
                {
                    status = "InitFoods failed exc=0x" + exc.ToInt64().ToString("X");
                    return false;
                }

                exc = IntPtr.Zero;
                IntPtr toolsObj = auraMonoRuntimeInvoke(getToolsMethod, petSystemObj, IntPtr.Zero, ref exc);
                if (exc != IntPtr.Zero || toolsObj == IntPtr.Zero)
                {
                    status = "GetTools failed exc=0x" + exc.ToInt64().ToString("X");
                    return false;
                }

                uint toolsPin = AuraMonoPinNew(toolsObj);
                List<IntPtr> items = new List<IntPtr>(8);
                List<uint> itemPins = new List<uint>(8);
                try
                {
                    if (!this.TryEnumerateAuraMonoCollectionItems(toolsObj, items, itemPins) || items.Count == 0)
                    {
                        status = "no energy items in backpack or warehouse";
                        return false;
                    }

                    foreach (IntPtr toolObj in items)
                    {
                        if (toolObj == IntPtr.Zero
                            || !this.TryGetMonoUInt32Member(toolObj, "NetId", out uint toolNetId) || toolNetId == 0U
                            || !this.TryGetMonoIntMember(toolObj, "Count", out int toolCount) || toolCount <= 0)
                        {
                            continue;
                        }

                        this.TryGetMonoIntMember(toolObj, "Vitality", out int toolVitality);
                        if (itemNetId == 0U || toolVitality < vitality)
                        {
                            itemNetId = toolNetId;
                            vitality = toolVitality;
                            if (!this.TryGetMonoStringMember(toolObj, "Name", out itemName) || string.IsNullOrEmpty(itemName))
                            {
                                itemName = this.TryGetMonoIntMember(toolObj, "StaticId", out int toolStaticId)
                                    ? ("#" + toolStaticId)
                                    : "energy item";
                            }
                        }
                    }

                    status = itemNetId != 0U ? ("found among " + items.Count + " tool items") : "tool items unreadable";
                    return itemNetId != 0U;
                }
                finally
                {
                    AuraMonoPinFree(toolsPin);
                    FreeAuraMonoPins(itemPins);
                }
            }
            catch (Exception ex)
            {
                status = "energy item scan exception: " + ex.Message;
                return false;
            }
        }

        // ================= Headless dog training (protocol-only) =================
        // PrepareTease -> BeginTease(learningId) -> per-round TeaseDogRoundBeginEvent arms a
        // DogTeaseCache poll -> TeaseQte(encourage = ActionConfig == ActionFormal) -> server ends
        // with PetTeaseEndResultEvent (CompleteActions / TooManyMistakes) or we EndTease.
        // PetTeaseBeginResultEvent is suppressed while active so the always-on TrackingDogPlay never
        // latches our session (its end handler would open CatPlayResultPanel).

        private void StartHeadlessDogPlay(uint dogNetId, string dogName)
        {
            if (this.petPlayHeadlessDogState != PetPlayHeadlessDogState.Idle || dogNetId == 0U)
            {
                return;
            }

            this.EnsurePetPlayEventHooks();
            this.EnsureHeadlessDogEventHooks();

            if (!this.TryPickDogLearningMotion(dogNetId, out int learningId, out string learningName, out string pickStatus))
            {
                this.SetPetCareMessage(dogNetId, pickStatus);
                this.PetPlayLog("Headless dog play aborted: " + pickStatus);
                return;
            }

            this.petPlayHeadlessDogNetId = dogNetId;
            this.petPlayHeadlessDogName = dogName ?? string.Empty;
            this.petPlayHeadlessDogLearningId = learningId;
            this.petPlayHeadlessDogLearningName = learningName ?? string.Empty;
            this.petPlayHeadlessDogAnswerCount = 0;
            this.petPlayHeadlessDogSuccessCount = 0;
            this.petPlayHeadlessDogFailCount = 0;
            this.petPlayHeadlessDogAwaitingAnswer = false;
            this.petPlayHeadlessDogPerformanceSeen = false;
            this.petPlayHeadlessDogAnswerNotBefore = -1f;
            this.petPlayHeadlessDogNotReadyRetries = 0;

            // The dog performs its table preAction (e.g. sniffing) BEFORE the judged motion each
            // round — knowing it lets the motion-watch skip the prepare phase without the play event.
            this.petPlayHeadlessDogPreActionMotionId = 0;
            if (this.TryGetDogLearningMotionData(learningId, out _, out int preActionMotionId, out _))
            {
                this.petPlayHeadlessDogPreActionMotionId = preActionMotionId;
            }

            this.PetPlayLog("Headless dog hooks installed: play=" + this.IsGameEventHookInstalled(TeaseDogPlayEventName)
                + " roundBegin=" + this.IsGameEventHookInstalled(TeaseDogRoundBeginEventName)
                + " qteResult=" + this.IsGameEventHookInstalled(PetTeaseQteResultEventName)
                + " end=" + this.IsGameEventHookInstalled(PetTeaseEndResultEventName)
                + " preAction=" + this.petPlayHeadlessDogPreActionMotionId + ".");
            this.SetGameEventHookSuppressForward(PetTeaseBeginResultEventName, true);

            if (!this.TryInvokePetPrepareTease(dogNetId))
            {
                this.SetGameEventHookSuppressForward(PetTeaseBeginResultEventName, false);
                this.petPlayHeadlessDogNetId = 0U;
                this.SetPetCareMessage(dogNetId, "Training start failed (protocol unavailable).");
                return;
            }

            this.petPlayHeadlessDogState = PetPlayHeadlessDogState.Preparing;
            this.petPlayHeadlessDogPhaseSentAt = Time.unscaledTime;
            this.petPlayHeadlessDogLastActivityAt = Time.unscaledTime;
            this.SetPetCareMessage(dogNetId, "Training: preparing '" + this.petPlayHeadlessDogLearningName + "' (" + pickStatus + ")...");
            this.PetPlayLog("Headless dog play: PrepareTease sent netId=" + dogNetId + " learningId=" + learningId + " (" + pickStatus + ").");
        }

        private void FinishHeadlessDogPlay(string status)
        {
            uint endedNetId = this.petPlayHeadlessDogNetId;
            this.petPlayHeadlessDogState = PetPlayHeadlessDogState.Idle;
            this.petPlayHeadlessDogNetId = 0U;
            this.petPlayHeadlessDogAwaitingAnswer = false;
            this.SetGameEventHookSuppressForward(PetTeaseBeginResultEventName, false);
            if (endedNetId != 0U)
            {
                this.SetPetCareMessage(endedNetId, status);
                this.RefreshPetCareEntryStats(endedNetId);
                this.OnPetCareTrainLoopSessionFinished(endedNetId, this.petPlayHeadlessDogAnswerCount);
            }
            this.PetPlayLog("Headless dog play: " + status);
        }

        private void EnsureHeadlessDogEventHooks()
        {
            if (this.petPlayHeadlessDogHooksRegistered)
            {
                return;
            }

            this.petPlayHeadlessDogHooksRegistered = true;
            this.RegisterGameEventHook(PetTeasePrepareResultEventName, PetTeaseResultEventBytes, this.OnPetTeasePrepareResultEvent);
            this.RegisterGameEventHook(PetTeaseBeginResultEventName, PetTeaseResultEventBytes, this.OnPetTeaseBeginResultEvent);
            this.RegisterGameEventHookByNetId(TeaseDogPlayEventName, 0, this.OnTeaseDogPlayEventHeadless);
            this.RegisterGameEventHookByNetId(PetTeaseQteResultEventName, PetTeaseQteResultEventBytes, this.OnPetTeaseQteResultEvent);
            this.RegisterGameEventHookByNetId(PetTeaseEndResultEventName, PetTeaseEndResultEventBytes, this.OnPetTeaseEndResultEvent);
        }

        private void OnPetTeasePrepareResultEvent(GameEventSnapshot e)
        {
            this.DogTraceLog("EVENT PrepareResult netId=" + e.ReadUInt32(0) + " ok=" + e.ReadBool(4));

            if (this.petPlayHeadlessDogState != PetPlayHeadlessDogState.Preparing
                || e.ReadUInt32(0) != this.petPlayHeadlessDogNetId)
            {
                return;
            }

            if (!e.ReadBool(4))
            {
                this.FinishHeadlessDogPlay("Training rejected by server (hungry/energy/occupied - see toast).");
                return;
            }

            if (!this.TryInvokePetBeginTease(this.petPlayHeadlessDogNetId, this.petPlayHeadlessDogLearningId))
            {
                this.TryInvokePetEndTease(this.petPlayHeadlessDogNetId);
                this.FinishHeadlessDogPlay("BeginTease invoke failed (see log).");
                return;
            }

            this.petPlayHeadlessDogState = PetPlayHeadlessDogState.Beginning;
            this.petPlayHeadlessDogPhaseSentAt = Time.unscaledTime;
            this.petPlayHeadlessDogLastActivityAt = Time.unscaledTime;
        }

        private void OnPetTeaseBeginResultEvent(GameEventSnapshot e)
        {
            this.DogTraceLog("EVENT BeginResult netId=" + e.ReadUInt32(0) + " ok=" + e.ReadBool(4));

            if (this.petPlayHeadlessDogState != PetPlayHeadlessDogState.Beginning
                || e.ReadUInt32(0) != this.petPlayHeadlessDogNetId)
            {
                return;
            }

            if (!e.ReadBool(4))
            {
                this.FinishHeadlessDogPlay("Training begin rejected (motion locked/unavailable - see toast).");
                return;
            }

            this.petPlayHeadlessDogState = PetPlayHeadlessDogState.Active;
            this.petPlayHeadlessDogLastActivityAt = Time.unscaledTime;
            this.SetPetCareMessage(this.petPlayHeadlessDogNetId, "Training '" + this.petPlayHeadlessDogLearningName + "' running...");
            this.PetPlayLog("Headless dog play: session active netId=" + this.petPlayHeadlessDogNetId + ".");
        }

        private void OnPetTeaseQteResultEvent(GameEventSnapshot e)
        {
            this.DogTraceLog("EVENT QteResult netId=" + e.NetId + " result=" + FormatPetTeaseQteResult(e.ReadInt32(0)));

            if (this.petPlayHeadlessDogState == PetPlayHeadlessDogState.Idle
                || e.NetId != this.petPlayHeadlessDogNetId)
            {
                return;
            }

            // PetTeaseQteResult: 0 Invalid, 1 Success, 2 Failure, 3 NotReady, 4 Timeout.
            int result = e.ReadInt32(0);
            if (result == 1)
            {
                this.petPlayHeadlessDogSuccessCount++;
            }
            else if (result == 2 || result == 4)
            {
                this.petPlayHeadlessDogFailCount++;
            }
            else if (result == 3)
            {
                // NotReady: the server did NOT count the answer — we fired before the answer window
                // opened. Re-arm and retry after a beat (bounded, in case the window truly is shut).
                if (this.petPlayHeadlessDogNotReadyRetries < 4)
                {
                    this.petPlayHeadlessDogNotReadyRetries++;
                    this.petPlayHeadlessDogAwaitingAnswer = true;
                    this.petPlayHeadlessDogAwaitingSince = Time.unscaledTime;
                    this.petPlayHeadlessDogAnswerNotBefore = Time.unscaledTime + 0.7f;
                    this.PetPlayLog("Headless dog answer was NotReady - retry " + this.petPlayHeadlessDogNotReadyRetries + " in 0.7s.");
                }
                else
                {
                    this.PetPlayLog("Headless dog answer NotReady retry limit reached - waiting for next round.");
                }
            }

            if (result == 1 || result == 2 || result == 4)
            {
                // Success = the answer was ACCEPTED by the server (comes for encourage and ignore
                // alike); Failure/Timeout = the round was missed.
                this.SetPetCareMessage(this.petPlayHeadlessDogNetId,
                    "Training '" + this.petPlayHeadlessDogLearningName + "': " + (result == 1 ? "answered" : "missed")
                    + " (answered=" + this.petPlayHeadlessDogSuccessCount + " missed=" + this.petPlayHeadlessDogFailCount + ")");
            }

            this.petPlayHeadlessDogLastActivityAt = Time.unscaledTime;
        }

        private void OnPetTeaseEndResultEvent(GameEventSnapshot e)
        {
            this.DogTraceLog("EVENT End netId=" + e.NetId + " result=" + e.ReadInt32(4)
                + " reason=" + FormatPetTeaseEndReason(e.ReadInt32(8))
                + " learningId=" + e.ReadInt32(16) + " exp=" + e.ReadInt32(20)
                + " growth=" + e.ReadInt32(24) + "/" + e.ReadInt32(28));

            if (this.petPlayHeadlessDogState == PetPlayHeadlessDogState.Idle
                || e.NetId != this.petPlayHeadlessDogNetId)
            {
                return;
            }

            int result = e.ReadInt32(4);
            int reason = e.ReadInt32(8);
            int learningExp = e.ReadInt32(20);
            this.FinishHeadlessDogPlay("Training ended (" + FormatPetTeaseEndReason(reason) + ", result=" + result + "): '" + this.petPlayHeadlessDogLearningName
                + "' rounds=" + this.petPlayHeadlessDogAnswerCount
                + " answered=" + this.petPlayHeadlessDogSuccessCount
                + " missed=" + this.petPlayHeadlessDogFailCount
                + " exp=" + learningExp + ".");
        }

        private void UpdateHeadlessDogPlay()
        {
            float now = Time.unscaledTime;
            switch (this.petPlayHeadlessDogState)
            {
                case PetPlayHeadlessDogState.Preparing:
                case PetPlayHeadlessDogState.Beginning:
                    if (now - this.petPlayHeadlessDogPhaseSentAt > 6f)
                    {
                        this.TryInvokePetEndTease(this.petPlayHeadlessDogNetId);
                        this.FinishHeadlessDogPlay("Training start timeout (no server response).");
                    }
                    break;

                case PetPlayHeadlessDogState.Active:
                    if (this.petPlayHeadlessDogAwaitingAnswer && now >= this.petPlayHeadlessDogNextCachePollAt)
                    {
                        this.petPlayHeadlessDogNextCachePollAt = now + 0.15f;
                        this.TryAnswerHeadlessDogRound(now);
                        if (this.petPlayHeadlessDogAwaitingAnswer && now - this.petPlayHeadlessDogAwaitingSince > 15f)
                        {
                            // Final safety: something kept the round pending — drop it, next round re-arms.
                            this.petPlayHeadlessDogAwaitingAnswer = false;
                            this.PetPlayLog("Headless dog round dropped (pending >15s).");
                        }
                    }

                    if (now - this.petPlayHeadlessDogLastActivityAt > 45f)
                    {
                        this.TryInvokePetEndTease(this.petPlayHeadlessDogNetId);
                        this.FinishHeadlessDogPlay("Watchdog: no training activity for 45s - ended.");
                    }
                    break;
            }
        }

        private struct PetCareMotionInfo
        {
            public int Id;
            public int Exp;
            public int Exp2Learn;
            public string Name;
        }

        // The dog performed its round motion — judge NOW, exactly when the game's own answer window
        // opens (this is what makes the working Auto Dog Train correct: the panel it reads updates
        // on this event, so the motion data is the round's performance, not idle/stale state).
        private void OnTeaseDogPlayEventHeadless(GameEventSnapshot e)
        {
            this.DogTraceLog("EVENT Play netId=" + e.NetId + " (answer window opens)");

            if (this.petPlayHeadlessDogState != PetPlayHeadlessDogState.Active
                || e.NetId != this.petPlayHeadlessDogNetId)
            {
                return;
            }

            this.petPlayHeadlessDogPerformanceSeen = true;
            this.petPlayHeadlessDogLastActivityAt = Time.unscaledTime;
            // Human-ish beat before answering: the server opens the answer window with this same
            // message — replying in the exact frame races the round-state commit (NotReady).
            this.petPlayHeadlessDogAnswerNotBefore = Time.unscaledTime + 0.5f;
        }

        // Answers the armed round with the SAME choice resolver the working Auto Dog Train uses
        // (learning-table + live dog motion; all AuraMono) — just with our known learningId instead
        // of reading it from the DogPlayStatusPanel (which never opens headless). Judged only after
        // the performance signal (TeaseDogPlayEvent) or, as a backstop, 4s after round begin.
        private void TryAnswerHeadlessDogRound(float now)
        {
            if (!this.petPlayHeadlessDogAwaitingAnswer)
            {
                return;
            }

            uint dogNetId = this.petPlayHeadlessDogNetId;
            float sinceArm = now - this.petPlayHeadlessDogAwaitingSince;

            // Trace the dog's motion while the round runs — DIAGNOSTIC ONLY. The performance motion
            // syncs ~5s BEFORE the server opens the answer window (proven by the Auto-vs-Headless
            // trace), so judging by motion fires into a closed window and the server discards the
            // answer. The ONLY valid answer gate is TeaseDogPlayEvent (what DogPlayStatusPanel uses).
            if (this.TryGetDogComponentMotionId(dogNetId, out int liveMotionId, out _)
                && liveMotionId != this.petPlayDogTraceLastMotionId)
            {
                this.DogTraceLog("dog motion " + this.petPlayDogTraceLastMotionId + " -> " + liveMotionId
                    + " (preAction=" + this.petPlayHeadlessDogPreActionMotionId + ")");
                this.petPlayDogTraceLastMotionId = liveMotionId;
            }

            if (!this.petPlayHeadlessDogPerformanceSeen)
            {
                if (sinceArm > 12f)
                {
                    // No Play event — the answer window never opened; nothing valid to send.
                    this.petPlayHeadlessDogAwaitingAnswer = false;
                    this.DogTraceLog("no Play event within 12s - skipping round");
                }

                return;
            }

            if (now < this.petPlayHeadlessDogAnswerNotBefore)
            {
                return;
            }

            bool encourage;
            string choiceStatus;
            bool resolved = this.TryResolveDogQteChoiceForLearning(dogNetId, this.petPlayHeadlessDogLearningId, out encourage, out choiceStatus)
                || this.TryResolveDogQteChoiceFromMotion(dogNetId, out encourage, out choiceStatus);

            if (!resolved)
            {
                if (now - this.petPlayHeadlessDogAnswerNotBefore < 2f)
                {
                    return; // retry on the next poll tick — motion may not be readable yet
                }

                // Window is open but the choice is unresolvable — a deliberate "ignore" beats a timeout.
                encourage = false;
                choiceStatus = "unresolved -> ignore (" + choiceStatus + ")";
            }

            this.DogTraceLog("SEND TeaseQte(" + (encourage ? "encourage" : "ignore") + ") headless, sinceRound=" + sinceArm.ToString("F1")
                + "s perfSeen=" + this.petPlayHeadlessDogPerformanceSeen + " retries=" + this.petPlayHeadlessDogNotReadyRetries);
            if (this.TryInvokeDogTeaseQte(dogNetId, encourage))
            {
                this.petPlayHeadlessDogAwaitingAnswer = false;
                this.petPlayHeadlessDogAnswerCount++;
                this.petPlayHeadlessDogLastActivityAt = now;
                this.SetPetCareMessage(dogNetId,
                    "Training '" + this.petPlayHeadlessDogLearningName + "': round " + this.petPlayHeadlessDogAnswerCount
                    + " -> " + (encourage ? "encourage" : "ignore") + "...");
                this.PetPlayLog("Headless dog QTE answered action=" + (encourage ? "encourage" : "ignore")
                    + " perfSeen=" + this.petPlayHeadlessDogPerformanceSeen + " t=" + sinceArm.ToString("F1") + "s " + choiceStatus + ".");
            }
        }

        // Picks the user's requested learning motion: first an unfinished (started but not learned)
        // one; otherwise the first available (unlocked) one.
        private bool TryPickDogLearningMotion(uint dogNetId, out int learningId, out string learningName, out string status)
        {
            learningId = 0;
            learningName = string.Empty;

            List<PetCareMotionInfo> motions = new List<PetCareMotionInfo>(24);
            if (!this.TryCollectDogMotions(dogNetId, motions, out int growth, out status))
            {
                return false;
            }

            if (motions.Count == 0)
            {
                status = "No trainable motions found.";
                return false;
            }

            int unfinishedIndex = -1;
            int notBegunIndex = -1;
            int firstUnlockedIndex = -1;
            int lockedCount = 0;

            for (int i = 0; i < motions.Count; i++)
            {
                PetCareMotionInfo motion = motions[i];
                if (this.TryGetDogLearningMotionUnlockGrowth(motion.Id, out int unlockGrowth) && growth < unlockGrowth)
                {
                    lockedCount++;
                    continue;
                }

                if (firstUnlockedIndex < 0)
                {
                    firstUnlockedIndex = i;
                }

                if (motion.Exp > 0 && motion.Exp < motion.Exp2Learn && unfinishedIndex < 0)
                {
                    unfinishedIndex = i;
                }
                else if (motion.Exp == 0 && notBegunIndex < 0)
                {
                    notBegunIndex = i;
                }
            }

            int pickedIndex;
            if (unfinishedIndex >= 0)
            {
                pickedIndex = unfinishedIndex;
                status = "continuing unfinished";
            }
            else if (notBegunIndex >= 0)
            {
                pickedIndex = notBegunIndex;
                status = "starting new";
            }
            else if (firstUnlockedIndex >= 0)
            {
                pickedIndex = firstUnlockedIndex;
                status = "all learned - repeating";
            }
            else
            {
                status = "No unlocked motions (locked=" + lockedCount + ", growth=" + growth + ").";
                return false;
            }

            learningId = motions[pickedIndex].Id;
            learningName = string.IsNullOrEmpty(motions[pickedIndex].Name) ? ("#" + learningId) : motions[pickedIndex].Name;
            return true;
        }

        // AuraMono ONLY (managed reflection over XDT* types is dead on this game).
        private bool TryCollectDogMotions(uint dogNetId, List<PetCareMotionInfo> motions, out int growth, out string status)
        {
            return this.TryCollectPetMotionsAuraMono(dogNetId, true, motions, out growth, out status);
        }

        private unsafe bool TryCollectPetMotionsAuraMono(uint dogNetId, bool isDog, List<PetCareMotionInfo> motions, out int growth, out string status)
        {
            growth = 0;
            status = "AuraMono motion list unavailable.";

            try
            {
                if (!this.EnsureAuraMonoApiReady() || !this.AttachAuraMonoThread()
                    || auraMonoRuntimeInvoke == null || auraMonoObjectGetClass == null)
                {
                    status = "AuraMono API unavailable.";
                    return false;
                }

                if (!this.TryResolveAuraMonoModule("XDTGameSystem.GameplaySystem.Pet.PetSystem", out IntPtr petSystemObj)
                    || petSystemObj == IntPtr.Zero)
                {
                    status = "AuraMono PetSystem module unavailable.";
                    return false;
                }

                IntPtr petSystemClass = auraMonoObjectGetClass(petSystemObj);
                IntPtr getMotionsMethod = this.FindAuraMonoMethodOnHierarchy(petSystemClass, "GetMotionDatas", 2);
                if (getMotionsMethod == IntPtr.Zero)
                {
                    status = "AuraMono GetMotionDatas unavailable.";
                    return false;
                }

                if (!this.TryGetPetFeedAuraEntityTypeValue(isDog, out int entityTypeValue, out string enumStatus))
                {
                    status = "AuraMono entity type unavailable: " + enumStatus;
                    return false;
                }

                uint netId = dogNetId;
                IntPtr exc = IntPtr.Zero;

                // growth (chemistry) for the unlock check.
                IntPtr getDataMethod = this.FindAuraMonoMethodOnHierarchy(petSystemClass, "GetPetComponentData", 2);
                if (getDataMethod != IntPtr.Zero)
                {
                    IntPtr* dataArgs = stackalloc IntPtr[2];
                    dataArgs[0] = (IntPtr)(&entityTypeValue);
                    dataArgs[1] = (IntPtr)(&netId);
                    IntPtr dataObj = auraMonoRuntimeInvoke(getDataMethod, petSystemObj, (IntPtr)dataArgs, ref exc);
                    if (exc == IntPtr.Zero && dataObj != IntPtr.Zero)
                    {
                        uint dataPin = AuraMonoPinNew(dataObj);
                        try
                        {
                            this.TryGetMonoIntMember(dataObj, "chemistry", out growth);
                        }
                        finally
                        {
                            AuraMonoPinFree(dataPin);
                        }
                    }

                    exc = IntPtr.Zero;
                }

                IntPtr* args = stackalloc IntPtr[2];
                args[0] = (IntPtr)(&entityTypeValue);
                args[1] = (IntPtr)(&netId);
                IntPtr motionsObj = auraMonoRuntimeInvoke(getMotionsMethod, petSystemObj, (IntPtr)args, ref exc);
                if (exc != IntPtr.Zero || motionsObj == IntPtr.Zero)
                {
                    status = "AuraMono GetMotionDatas failed exc=0x" + exc.ToInt64().ToString("X");
                    return false;
                }

                uint motionsPin = AuraMonoPinNew(motionsObj);
                List<IntPtr> items = new List<IntPtr>(24);
                List<uint> itemPins = new List<uint>(24);
                try
                {
                    if (!this.TryEnumerateAuraMonoCollectionItems(motionsObj, items, itemPins) || items.Count == 0)
                    {
                        status = "AuraMono motion list empty.";
                        return false;
                    }

                    for (int i = 0; i < items.Count; i++)
                    {
                        IntPtr motionObj = items[i];
                        if (motionObj == IntPtr.Zero)
                        {
                            continue;
                        }

                        if (!this.TryGetMonoIntMember(motionObj, "id", out int id) || id == 0)
                        {
                            continue;
                        }

                        this.TryGetMonoIntMember(motionObj, "exp", out int exp);
                        this.TryGetMonoIntMember(motionObj, "exp2Learn", out int exp2Learn);
                        this.TryGetMonoStringMember(motionObj, "name", out string name);
                        motions.Add(new PetCareMotionInfo
                        {
                            Id = id,
                            Exp = exp,
                            Exp2Learn = exp2Learn,
                            Name = name
                        });
                    }

                    status = "AuraMono motions=" + motions.Count + " growth=" + growth;
                    return motions.Count > 0;
                }
                finally
                {
                    AuraMonoPinFree(motionsPin);
                    FreeAuraMonoPins(itemPins);
                }
            }
            catch (Exception ex)
            {
                status = "AuraMono motion collect exception: " + ex.GetType().Name + ": " + ex.Message;
                return false;
            }
        }

        // Static table data — cache resolved values so repeated count/pick passes cost nothing.
        private readonly Dictionary<int, int> petCareUnlockGrowthCache = new Dictionary<int, int>();
        // Cat motions unlock by GROWTH LEVEL (TableMeowGrowthLevel.needGrowth -> learningID), not by
        // a per-motion field. Cache the (needGrowth, learningId) level rows once (static table).
        private List<KeyValuePair<int, int>> petCareCatGrowthLevels;

        // Reads TableData.TableMeowGrowthLevels (static dict<int, TableMeowGrowthLevel>) via AuraMono
        // into (needGrowth, learningID) pairs. Cached — the table is static. A cat learning motion
        // is UNLOCKED once the pet's chemistry (growth) reaches the needGrowth of the level that
        // grants it; motions not granted by any level are unlocked from the start.
        private unsafe bool TryGetCatGrowthLevels(out List<KeyValuePair<int, int>> levels)
        {
            if (this.petCareCatGrowthLevels != null)
            {
                levels = this.petCareCatGrowthLevels;
                return levels.Count > 0;
            }

            levels = new List<KeyValuePair<int, int>>();
            try
            {
                if (!this.EnsureAuraMonoApiReady() || !this.AttachAuraMonoThread())
                {
                    return false;
                }

                IntPtr tableDataClass = this.TryGetPetFeedAuraMonoTableDataClass();
                if (tableDataClass == IntPtr.Zero
                    || !this.TryGetAuraMonoStaticObjectField(tableDataClass, "TableMeowGrowthLevels", out IntPtr dictObj)
                    || dictObj == IntPtr.Zero)
                {
                    return false;
                }

                List<IntPtr> entries = new List<IntPtr>(24);
                List<uint> entryPins = new List<uint>(24);
                try
                {
                    if (!this.TryEnumerateAuraMonoCollectionItems(dictObj, entries, entryPins) || entries.Count == 0)
                    {
                        return false;
                    }

                    foreach (IntPtr kvObj in entries)
                    {
                        if (kvObj == IntPtr.Zero
                            || (!this.TryGetMonoObjectMember(kvObj, "Value", out IntPtr rowObj)
                                && !this.TryGetMonoObjectMember(kvObj, "value", out rowObj))
                            || rowObj == IntPtr.Zero)
                        {
                            continue;
                        }

                        this.TryGetMonoIntMember(rowObj, "needGrowth", out int needGrowth);
                        this.TryGetMonoIntMember(rowObj, "learningID", out int learningId);
                        if (learningId != 0)
                        {
                            levels.Add(new KeyValuePair<int, int>(needGrowth, learningId));
                        }
                    }
                }
                finally
                {
                    FreeAuraMonoPins(entryPins);
                }

                this.petCareCatGrowthLevels = levels;
                return levels.Count > 0;
            }
            catch (Exception ex)
            {
                this.PetPlayLog("Cat growth levels read exception: " + ex.Message);
                this.petCareCatGrowthLevels = levels; // cache the empty result to avoid re-scanning
                return false;
            }
        }

        // AuraMono ONLY: table row via the Mono bridge ("unlockGrowth" resolves to the int property
        // getter — the backing field is a ushort).
        private bool TryGetDogLearningMotionUnlockGrowth(int learningId, out int unlockGrowth)
        {
            if (this.petCareUnlockGrowthCache.TryGetValue(learningId, out unlockGrowth))
            {
                return unlockGrowth >= 0;
            }

            try
            {
                if (this.TryGetAuraMonoDogLearningMotion(learningId, out IntPtr tableObj, out _)
                    && tableObj != IntPtr.Zero
                    && this.TryGetMonoIntMember(tableObj, "unlockGrowth", out unlockGrowth))
                {
                    this.petCareUnlockGrowthCache[learningId] = unlockGrowth;
                    return true;
                }
            }
            catch
            {
            }

            unlockGrowth = 0;
            return false;
        }

        // The exact client-side energy gate the game's TeasePetCommand uses:
        // vitality < TableDogThemes.First().teaseVitalityPointDecrease. AuraMono ONLY.
        private int GetDogTeaseVitalityCost()
        {
            if (this.petCareDogTeaseVitalityCost >= 0)
            {
                return this.petCareDogTeaseVitalityCost;
            }

            int auraCost = this.GetDogTeaseVitalityCostAuraMono();
            if (auraCost >= 0)
            {
                this.petCareDogTeaseVitalityCost = auraCost;
            }

            return auraCost;
        }

        private int GetDogTeaseVitalityCostAuraMono()
        {
            return this.GetPetThemeTableIntAuraMono("TableDogThemes", "teaseVitalityPointDecrease");
        }

        // baseMaxVitalityPoint — the cap CatFeedPanel._InitData reads (TableKittyThemes for cats,
        // TableDogThemes for dogs) and gates its energy-tool slot on: at vitality >= max the game
        // toasts 10133 instead of feeding. Cached per species; 0 means "table unreadable", which
        // callers must treat as no gate rather than as a cap of zero.
        private int GetPetMaxVitality(bool isDog)
        {
            int cached = isDog ? this.petCareMaxVitalityDog : this.petCareMaxVitalityCat;
            if (cached >= 0)
            {
                return cached;
            }

            if (Time.unscaledTime < this.petCareMaxVitalityNextRetryAt)
            {
                return 0;
            }

            int resolved = this.GetPetThemeTableIntAuraMono(isDog ? "TableDogThemes" : "TableKittyThemes", "baseMaxVitalityPoint");
            if (resolved < 0)
            {
                // Leave the cache unset so a read that failed before the tables were live retries,
                // but not before the backoff — this runs off the stats poll.
                this.petCareMaxVitalityNextRetryAt = Time.unscaledTime + 10f;
                return 0;
            }

            if (isDog)
            {
                this.petCareMaxVitalityDog = resolved;
            }
            else
            {
                this.petCareMaxVitalityCat = resolved;
            }

            return resolved;
        }

        // Reads one int off the FIRST row of a TableData theme dictionary — the game's own idiom
        // for these single-row config tables (TableData.TableDogThemes.First().Value). AuraMono
        // ONLY: TableData is an embedded-Mono type absent from interop. -1 = unreadable.
        private int GetPetThemeTableIntAuraMono(string tableFieldName, string rowFieldName)
        {
            try
            {
                if (!this.EnsureAuraMonoApiReady() || !this.AttachAuraMonoThread() || auraMonoClassFromName == null)
                {
                    return -1;
                }

                // TableData lives in the EcsClient image at global namespace (same resolution
                // chain as TryGetAuraMonoDogLearningMotion).
                IntPtr ecsImage = this.FindAuraMonoImage(new string[] { "EcsClient", "EcsClient.dll" });
                IntPtr tableDataClass = ecsImage != IntPtr.Zero ? auraMonoClassFromName(ecsImage, string.Empty, "TableData") : IntPtr.Zero;
                if (tableDataClass == IntPtr.Zero)
                {
                    tableDataClass = this.FindAuraMonoClassAcrossLoadedAssemblies(string.Empty, "TableData");
                }
                if (tableDataClass == IntPtr.Zero)
                {
                    return -1;
                }

                if (!this.TryGetAuraMonoStaticObjectField(tableDataClass, tableFieldName, out IntPtr dictObj) || dictObj == IntPtr.Zero)
                {
                    return -1;
                }

                List<IntPtr> entries = new List<IntPtr>(4);
                List<uint> entryPins = new List<uint>(4);
                try
                {
                    if (!this.TryEnumerateAuraMonoCollectionItems(dictObj, entries, entryPins) || entries.Count == 0)
                    {
                        return -1;
                    }

                    for (int i = 0; i < entries.Count; i++)
                    {
                        IntPtr kvObj = entries[i];
                        if (kvObj == IntPtr.Zero)
                        {
                            continue;
                        }

                        if ((this.TryGetMonoObjectMember(kvObj, "Value", out IntPtr rowObj)
                                || this.TryGetMonoObjectMember(kvObj, "value", out rowObj))
                            && rowObj != IntPtr.Zero
                            && this.TryGetMonoIntMember(rowObj, rowFieldName, out int value))
                        {
                            return value;
                        }

                        break;
                    }

                    return -1;
                }
                finally
                {
                    FreeAuraMonoPins(entryPins);
                }
            }
            catch
            {
                return -1;
            }
        }

        private static string FormatPetTeaseEndReason(int reason)
        {
            switch (reason)
            {
                case 0: return "Quit";
                case 1: return "CompleteActions";
                case 2: return "TooManyMistakes";
                default: return "reason" + reason;
            }
        }

        // ================= Headless pet wash (protocol-only) =================
        // PetBathinghBegin [sic] -> begin result (Success carries roundTotal; Failed = already
        // clean / on cooldown) -> per round: PetBathingRoundStart -> click result (roundIndex,
        // duration) -> per-netId round end (IsLastRound) -> next round -> per-netId end event.
        // The PetBathPanel never opens (it is GamePetBathMode-gated), so no wash UI appears.

        private void StartHeadlessWash(uint petNetId, string petName)
        {
            if (this.petPlayHeadlessWashState != PetPlayHeadlessWashState.Idle || petNetId == 0U)
            {
                return;
            }

            this.EnsureHeadlessWashEventHooks();

            this.petPlayHeadlessWashNetId = petNetId;
            this.petPlayHeadlessWashName = petName ?? string.Empty;
            this.petPlayHeadlessWashRoundTotal = 0;
            this.petPlayHeadlessWashRoundIndex = -1;
            this.petPlayHeadlessWashNextRoundAt = -1f;

            if (!this.TryInvokePetBathingBegin(petNetId))
            {
                this.petPlayHeadlessWashNetId = 0U;
                this.SetPetCareMessage(petNetId, "Wash start failed (protocol unavailable).");
                return;
            }

            this.petPlayHeadlessWashState = PetPlayHeadlessWashState.Beginning;
            this.petPlayHeadlessWashPhaseSentAt = Time.unscaledTime;
            this.petPlayHeadlessWashLastActivityAt = Time.unscaledTime;
            this.SetPetCareMessage(petNetId, "Wash: asking server...");
            this.PetPlayLog("Headless wash: PetBathinghBegin sent netId=" + petNetId + ".");
        }

        private void FinishHeadlessWash(string status)
        {
            uint endedNetId = this.petPlayHeadlessWashNetId;
            this.petPlayHeadlessWashState = PetPlayHeadlessWashState.Idle;
            this.petPlayHeadlessWashNetId = 0U;
            this.petPlayHeadlessWashNextRoundAt = -1f;
            if (endedNetId != 0U)
            {
                this.SetPetCareMessage(endedNetId, status);
                this.RefreshPetCareEntryStats(endedNetId);
            }
            this.PetPlayLog("Headless wash: " + status);
        }

        private void EnsureHeadlessWashEventHooks()
        {
            if (this.petPlayHeadlessWashHooksRegistered)
            {
                return;
            }

            this.petPlayHeadlessWashHooksRegistered = true;
            this.RegisterGameEventHook(PetBathBeginResultClientEventName, PetBathBeginResultClientEventBytes, this.OnPetBathBeginResultEvent);
            this.RegisterGameEventHook(PetBathClickResultClientEventName, PetBathClickResultClientEventBytes, this.OnPetBathClickResultEvent);
            this.RegisterGameEventHookByNetId(PetBathRoundEndClientEventName, PetBathRoundEndClientEventBytes, this.OnPetBathRoundEndEvent);
            this.RegisterGameEventHookByNetId(PetBathEndResultClientEventName, 0, this.OnPetBathEndResultEvent);
        }

        private void OnPetBathBeginResultEvent(GameEventSnapshot e)
        {
            if (this.petPlayHeadlessWashState != PetPlayHeadlessWashState.Beginning
                || e.ReadUInt32(4) != this.petPlayHeadlessWashNetId)
            {
                return;
            }

            // PetBathingBeginResult: 0 Failed, 1 Success, 2 FeatureNotOpen, 3 PetOccupying,
            // 4 PlayerOccupying, 5 NoStamina, 6 Hungry, 7 NotAtHome.
            int result = e.ReadInt32(0);
            switch (result)
            {
                case 1:
                    this.petPlayHeadlessWashRoundTotal = e.ReadInt32(8);
                    this.petPlayHeadlessWashState = PetPlayHeadlessWashState.Rounds;
                    this.petPlayHeadlessWashLastActivityAt = Time.unscaledTime;
                    this.petPlayHeadlessWashNextRoundAt = Time.unscaledTime + 0.35f;
                    this.SetPetCareMessage(this.petPlayHeadlessWashNetId, "Washing: 0/" + this.petPlayHeadlessWashRoundTotal + " rounds...");
                    break;
                case 0:
                    this.FinishHeadlessWash("Pet is already clean - wash unavailable.");
                    break;
                case 3:
                    this.FinishHeadlessWash("Pet is busy - wash unavailable.");
                    break;
                case 4:
                    // The player, not the pet — so switching pets will not help. Usually a bath
                    // session left open by an earlier start whose reply never arrived.
                    this.FinishHeadlessWash("Player is busy - wash unavailable.");
                    break;
                case 5:
                    this.FinishHeadlessWash("No player stamina for washing.");
                    break;
                case 6:
                    this.FinishHeadlessWash("Pet is hungry - feed it before washing.");
                    break;
                case 7:
                    this.FinishHeadlessWash("Washing works only at home.");
                    break;
                default:
                    this.FinishHeadlessWash("Wash unavailable (result " + result + ").");
                    break;
            }
        }

        private void OnPetBathClickResultEvent(GameEventSnapshot e)
        {
            if (this.petPlayHeadlessWashState != PetPlayHeadlessWashState.Rounds
                || e.ReadUInt32(4) != this.petPlayHeadlessWashNetId
                || !e.ReadBool(0))
            {
                return;
            }

            this.petPlayHeadlessWashRoundIndex = e.ReadInt32(8);
            this.petPlayHeadlessWashLastActivityAt = Time.unscaledTime;
            this.petPlayHeadlessWashNextRoundAt = -1f;
            this.SetPetCareMessage(this.petPlayHeadlessWashNetId,
                "Washing: round " + (this.petPlayHeadlessWashRoundIndex + 1) + "/" + this.petPlayHeadlessWashRoundTotal + "...");
        }

        private void OnPetBathRoundEndEvent(GameEventSnapshot e)
        {
            if (this.petPlayHeadlessWashState != PetPlayHeadlessWashState.Rounds
                || e.NetId != this.petPlayHeadlessWashNetId)
            {
                return;
            }

            this.petPlayHeadlessWashLastActivityAt = Time.unscaledTime;
            if (!e.ReadBool(0))
            {
                // Next scrub — the game waits for the player's click here; keep a human-ish beat.
                this.petPlayHeadlessWashNextRoundAt = Time.unscaledTime + 0.4f;
            }
        }

        private void OnPetBathEndResultEvent(GameEventSnapshot e)
        {
            if (this.petPlayHeadlessWashState == PetPlayHeadlessWashState.Idle
                || e.NetId != this.petPlayHeadlessWashNetId)
            {
                return;
            }

            this.FinishHeadlessWash("Washed! (" + this.petPlayHeadlessWashRoundTotal + " rounds done)");
        }

        private void UpdateHeadlessWash()
        {
            float now = Time.unscaledTime;
            if (this.petPlayHeadlessWashState == PetPlayHeadlessWashState.Beginning)
            {
                if (now - this.petPlayHeadlessWashPhaseSentAt > 6f)
                {
                    // Giving up is not enough: a Begin the server accepted but whose reply we never
                    // saw leaves the session OPEN, and every later Begin then answers PetOccupying /
                    // PlayerOccupying — for EVERY pet, because it is the player that stays busy.
                    // Observed 2026-08-23: one silent start wedged washing for both pets until a
                    // Cancel was sent by hand. The game's own PetBathStartCommand does exactly this,
                    // firing PetBathingCancel from its RPC timeout callback.
                    this.TryInvokePetBathingCancel(this.petPlayHeadlessWashNetId);
                    this.FinishHeadlessWash("Wash start timeout (no server response) - session cancelled.");
                }
            }
            else if (this.petPlayHeadlessWashState == PetPlayHeadlessWashState.Rounds)
            {
                if (this.petPlayHeadlessWashNextRoundAt >= 0f && now >= this.petPlayHeadlessWashNextRoundAt)
                {
                    this.petPlayHeadlessWashNextRoundAt = -1f;
                    if (!this.TryInvokePetBathingRoundStart(this.petPlayHeadlessWashNetId))
                    {
                        this.TryInvokePetBathingCancel(this.petPlayHeadlessWashNetId);
                        this.FinishHeadlessWash("Wash round invoke failed (see log).");
                        return;
                    }

                    this.petPlayHeadlessWashLastActivityAt = now;
                }

                if (now - this.petPlayHeadlessWashLastActivityAt > 30f)
                {
                    this.TryInvokePetBathingCancel(this.petPlayHeadlessWashNetId);
                    this.FinishHeadlessWash("Wash watchdog: no progress for 30s - cancelled.");
                }
            }
        }

        // ================= PetProtocolManager invokers (managed -> AuraMono fallback) =================

        // AuraMono ONLY (XDT* protocol statics — managed reflection is dead on this game).
        private bool TryInvokePetPrepareTease(uint netId)
        {
            return this.TryInvokeAuraMonoPetUIntMethod("PrepareTease", ref this.petPlayAuraPetPrepareTeaseMethod, netId);
        }

        private bool TryInvokePetEndTease(uint netId)
        {
            return this.TryInvokeAuraMonoPetUIntMethod("EndTease", ref this.petPlayAuraPetEndTeaseMethod, netId);
        }

        // NB: the game method name really is "PetBathinghBegin" (typo in game code).
        private bool TryInvokePetBathingBegin(uint netId)
        {
            return this.TryInvokeAuraMonoPetUIntMethod("PetBathinghBegin", ref this.petPlayAuraPetBathingBeginMethod, netId);
        }

        private bool TryInvokePetBathingCancel(uint netId)
        {
            return this.TryInvokeAuraMonoPetUIntMethod("PetBathingCancel", ref this.petPlayAuraPetBathingCancelMethod, netId);
        }

        private unsafe bool TryInvokeAuraMonoPetUIntMethod(string methodName, ref IntPtr methodCache, uint netId)
        {
            try
            {
                if (methodCache == IntPtr.Zero)
                {
                    if (!this.EnsureAuraMonoApiReady() || !this.AttachAuraMonoThread())
                    {
                        this.PetPlayLog("Aura Pet." + methodName + " unavailable: AuraMono API not ready.");
                        return false;
                    }

                    IntPtr protocolClass = this.FindAuraMonoClassByFullName("XDTDataAndProtocol.ProtocolService.Pet.PetProtocolManager");
                    if (protocolClass == IntPtr.Zero)
                    {
                        this.PetPlayLog("Aura Pet." + methodName + " unavailable: PetProtocolManager class not found.");
                        return false;
                    }

                    methodCache = this.FindAuraMonoMethodOnHierarchy(protocolClass, methodName, 1);
                }

                if (methodCache == IntPtr.Zero || auraMonoRuntimeInvoke == null)
                {
                    this.PetPlayLog("Aura Pet." + methodName + " unavailable: method not resolved.");
                    return false;
                }

                IntPtr exc = IntPtr.Zero;
                IntPtr* args = stackalloc IntPtr[1];
                args[0] = (IntPtr)(&netId);
                auraMonoRuntimeInvoke(methodCache, IntPtr.Zero, (IntPtr)args, ref exc);
                if (exc != IntPtr.Zero)
                {
                    this.PetPlayLog("Aura Pet." + methodName + " netId=" + netId + " exc=0x" + exc.ToInt64().ToString("X"));
                    return false;
                }

                return true;
            }
            catch (Exception ex)
            {
                this.PetPlayLog("Aura Pet." + methodName + " exception: " + ex.Message);
                return false;
            }
        }

        // AuraMono ONLY.
        private bool TryInvokePetBeginTease(uint netId, int learningId)
        {
            return this.TryInvokeAuraMonoPetBeginTease(netId, learningId);
        }

        private unsafe bool TryInvokeAuraMonoPetBeginTease(uint netId, int learningId)
        {
            try
            {
                if (this.petPlayAuraPetBeginTeaseMethod == IntPtr.Zero)
                {
                    if (!this.EnsureAuraMonoApiReady() || !this.AttachAuraMonoThread())
                    {
                        return false;
                    }

                    IntPtr protocolClass = this.FindAuraMonoClassByFullName("XDTDataAndProtocol.ProtocolService.Pet.PetProtocolManager");
                    if (protocolClass == IntPtr.Zero)
                    {
                        return false;
                    }

                    this.petPlayAuraPetBeginTeaseMethod = this.FindAuraMonoMethodOnHierarchy(protocolClass, "BeginTease", 2);
                }

                if (this.petPlayAuraPetBeginTeaseMethod == IntPtr.Zero || auraMonoRuntimeInvoke == null)
                {
                    this.PetPlayLog("Aura Pet.BeginTease unavailable: method not resolved.");
                    return false;
                }

                IntPtr exc = IntPtr.Zero;
                IntPtr* args = stackalloc IntPtr[2];
                args[0] = (IntPtr)(&netId);
                args[1] = (IntPtr)(&learningId);
                auraMonoRuntimeInvoke(this.petPlayAuraPetBeginTeaseMethod, IntPtr.Zero, (IntPtr)args, ref exc);
                if (exc != IntPtr.Zero)
                {
                    this.PetPlayLog("Aura Pet.BeginTease netId=" + netId + " learningId=" + learningId + " exc=0x" + exc.ToInt64().ToString("X"));
                    return false;
                }

                return true;
            }
            catch (Exception ex)
            {
                this.PetPlayLog("Aura Pet.BeginTease exception: " + ex.Message);
                return false;
            }
        }

        private void TryAutoAnswerCatPlayFromQuestionState()
        {
            float nextScanDelay = Time.unscaledTime < this.petPlayLastCatAnswerAt + 1.2f ? 0.12f : 0.45f;
            if (Time.unscaledTime < this.petPlayNextCatQuestionScanAt)
            {
                return;
            }

            this.petPlayNextCatQuestionScanAt = Time.unscaledTime + nextScanDelay;

            if (!this.TryGetActiveCatPlayQuestion(out uint activeCatNetId, out int qteValue, out string spriteName, out _, out string questionStatus)
                || activeCatNetId == 0U)
            {
                this.petPlayLastCatNetId = 0U;
                this.petPlayLastCatQte = -1;
                this.petPlayLastCatSprite = string.Empty;
                this.petPlayLastCatQuestionCell = IntPtr.Zero;
                return;
            }

            if (activeCatNetId == this.petPlayLastCatNetId
                && qteValue == this.petPlayLastCatQte
                && string.Equals(spriteName, this.petPlayLastCatSprite, StringComparison.Ordinal)
                && Time.unscaledTime - this.petPlayLastCatAnswerAt < 0.85f)
            {
                return;
            }

            this.petPlayLastCatNetId = activeCatNetId;
            this.petPlayLastCatQte = qteValue;
            this.petPlayLastCatSprite = spriteName;
            this.petPlayLastCatQuestionCell = IntPtr.Zero;
            this.petPlayLastCatAnswerAt = Time.unscaledTime;

            bool protocolOk = this.TryInvokeCatTeaseQte(activeCatNetId, qteValue);
            if (protocolOk)
            {
                this.petPlayCatAnswerCount++;
                this.petPlayNextCatQuestionScanAt = Time.unscaledTime + 0.18f;
                this.PetPlayLog("Cat QTE answered via question state netId=" + activeCatNetId
                    + " type=" + qteValue
                    + " sprite=" + spriteName
                    + " net=True.");
            }
        }

        private bool TryGetActiveCatPlayQuestion(out uint catNetId, out int qteValue, out string spriteName, out IntPtr questionCellObj, out string status)
        {
            catNetId = 0U;
            qteValue = -1;
            spriteName = string.Empty;
            questionCellObj = IntPtr.Zero;
            status = "not checked";

            try
            {
                if (!this.TryGetAuraMonoTrackingCatPlay(out IntPtr catPlayObj, out status) || catPlayObj == IntPtr.Zero)
                {
                    return false;
                }

                if (!this.TryGetMonoObjectMember(catPlayObj, "_questionCells", out IntPtr questionCellsObj) || questionCellsObj == IntPtr.Zero)
                {
                    status = "TrackingCatPlay._questionCells unavailable.";
                    return false;
                }

                List<IntPtr> entries = new List<IntPtr>(4);
                List<uint> entryPins = new List<uint>();
                try
                {
                if (!this.TryEnumerateAuraMonoCollectionItems(questionCellsObj, entries, entryPins) || entries.Count == 0)
                {
                    status = "TrackingCatPlay has no active question cells.";
                    return false;
                }

                for (int i = 0; i < entries.Count; i++)
                {
                    IntPtr entryObj = entries[i];
                    if (entryObj == IntPtr.Zero)
                    {
                        continue;
                    }

                    if (!this.TryReadCatQuestionEntryNetId(entryObj, out uint entryNetId) || entryNetId == 0U)
                    {
                        continue;
                    }

                    if (!this.TryGetCatQuestionEntryValue(entryObj, out IntPtr entryCellObj) || entryCellObj == IntPtr.Zero)
                    {
                        continue;
                    }

                    uint cellPin = AuraMonoPinNew(entryCellObj);
                    if (cellPin == 0U)
                    {
                        continue;
                    }

                    entryPins.Add(cellPin);
                    if (this.TryReadCatQuestionEntrySprite(entryObj, out string entrySprite)
                        && this.TryMapCatQteSprite(entrySprite, out int entryQte))
                    {
                        catNetId = entryNetId;
                        qteValue = entryQte;
                        spriteName = entrySprite;
                        questionCellObj = IntPtr.Zero;
                        status = "active question sprite=" + entrySprite + ".";
                        return true;
                    }
                }

                status = "active question entries had no readable sprite/qte.";
                return false;
                }
                finally
                {
                    FreeAuraMonoPins(entryPins);
                }
            }
            catch (Exception ex)
            {
                status = "active question exception: " + ex.Message;
                return false;
            }
        }

        private bool TryGetCatQuestionEntryValue(IntPtr entryObj, out IntPtr cellObj)
        {
            cellObj = IntPtr.Zero;
            return entryObj != IntPtr.Zero
                && ((this.TryGetMonoObjectMember(entryObj, "Value", out cellObj) && cellObj != IntPtr.Zero)
                    || (this.TryGetMonoObjectMember(entryObj, "value", out cellObj) && cellObj != IntPtr.Zero)
                    || (this.TryGetMonoObjectMember(entryObj, "_value", out cellObj) && cellObj != IntPtr.Zero));
        }

        private bool TryReadCatQuestionEntryNetId(IntPtr entryObj, out uint catNetId)
        {
            catNetId = 0U;
            if (entryObj == IntPtr.Zero)
            {
                return false;
            }

            if (this.TryGetMonoUInt32Member(entryObj, "Key", out catNetId)
                || this.TryGetMonoUInt32Member(entryObj, "key", out catNetId)
                || this.TryGetMonoUInt32Member(entryObj, "_key", out catNetId))
            {
                return true;
            }

            if ((this.TryGetMonoObjectMember(entryObj, "Key", out IntPtr keyObj)
                    || this.TryGetMonoObjectMember(entryObj, "key", out keyObj)
                    || this.TryGetMonoObjectMember(entryObj, "_key", out keyObj))
                && this.TryUnboxMonoUInt32(keyObj, out catNetId))
            {
                return true;
            }

            return false;
        }

        private bool TryReadCatQuestionEntrySprite(IntPtr entryObj, out string spriteName)
        {
            spriteName = string.Empty;
            if (entryObj == IntPtr.Zero)
            {
                return false;
            }

            if (!this.TryGetCatQuestionEntryValue(entryObj, out IntPtr cellObj) || cellObj == IntPtr.Zero)
            {
                return false;
            }

            if (this.TryGetMonoObjectMember(cellObj, "_icon", out IntPtr iconObj) && iconObj != IntPtr.Zero)
            {
                if (this.TryGetMonoStringMember(iconObj, "SpriteName", out spriteName)
                    || this.TryGetMonoStringMember(iconObj, "spriteName", out spriteName)
                    || this.TryGetMonoStringMember(iconObj, "_spriteName", out spriteName))
                {
                    return true;
                }
            }

            return false;
        }

        private bool TryMapCatQteSprite(string spriteName, out int qteValue)
        {
            qteValue = -1;
            if (string.IsNullOrEmpty(spriteName))
            {
                return false;
            }

            string lower = spriteName.ToLowerInvariant();
            if (lower.Contains("ui_cat_play_up"))
            {
                qteValue = 0;
                return true;
            }

            if (lower.Contains("ui_cat_play_down"))
            {
                qteValue = 1;
                return true;
            }

            if (lower.Contains("ui_cat_play_shake"))
            {
                qteValue = 2;
                return true;
            }

            return false;
        }

        private bool TryGetAuraMonoTrackingCatPlay(out IntPtr catPlayObj, out string status)
        {
            catPlayObj = IntPtr.Zero;
            if (!this.TryGetAuraMonoTrackingPanel(out IntPtr trackingPanelObj, out status) || trackingPanelObj == IntPtr.Zero)
            {
                return false;
            }

            if (!this.TryGetMonoObjectMember(trackingPanelObj, "_catPlay", out catPlayObj) || catPlayObj == IntPtr.Zero)
            {
                status = "TrackingPanel._catPlay unavailable.";
                return false;
            }

            status = "TrackingCatPlay ready.";
            return true;
        }

        private unsafe bool TryGetAuraMonoTrackingPanel(out IntPtr trackingPanelObj, out string status)
        {
            return this.TryGetAuraMonoUiView("XDTGame.UI.Panel.TrackingPanel", "TrackingPanel", out trackingPanelObj, out status);
        }

        private unsafe bool TryGetAuraMonoUiView(string viewTypeName, string viewLabel, out IntPtr viewObj, out string status, bool allowServiceDicFallback = true)
        {
            viewObj = IntPtr.Zero;
            status = viewLabel + " not resolved.";

            try
            {
                if (!this.EnsureAuraMonoApiReady() || !this.AttachAuraMonoThread())
                {
                    status = "AuraMono API not ready.";
                    return false;
                }

                if (!this.TryGetAuraMonoUiManagerObject(out IntPtr uiManagerObj, out status, allowServiceDicFallback) || uiManagerObj == IntPtr.Zero)
                {
                    return false;
                }

                IntPtr uiManagerClass = auraMonoObjectGetClass != null ? auraMonoObjectGetClass(uiManagerObj) : IntPtr.Zero;
                IntPtr getViewMethod = this.FindAuraMonoMethodOnHierarchy(uiManagerClass, "GetView", 1);
                if (getViewMethod == IntPtr.Zero || auraMonoRuntimeInvoke == null)
                {
                    status = "UI manager GetView(Type) unavailable.";
                    return false;
                }

                if (!this.TryCreateAuraMonoSystemTypeObject(viewTypeName, out IntPtr viewTypeObj) || viewTypeObj == IntPtr.Zero)
                {
                    status = viewLabel + " System.Type unavailable.";
                    return false;
                }

                // viewTypeObj is a freshly-created System.Type mono object, not cached/pinned. There is
                // no mono_gc_disable on this sgen (moving) build, so the GC can relocate/collect it
                // between creation and the GetView invoke that consumes it -> native AV. This periodic
                // GetView poll (e.g. the instrument hotkey guard, every TTL) is exactly the real,
                // no-ProcDump "occasional crash while AFK" the breadcrumbs localized here. Pin it.
                uint viewTypePin = AuraMonoPinNew(viewTypeObj);
                try
                {
                    IntPtr exc = IntPtr.Zero;
                    IntPtr* args = stackalloc IntPtr[1];
                    args[0] = viewTypeObj;
                    viewObj = auraMonoRuntimeInvoke(getViewMethod, uiManagerObj, (IntPtr)args, ref exc);
                    if (exc != IntPtr.Zero || viewObj == IntPtr.Zero)
                    {
                        status = "UIManager.GetView(" + viewLabel + ") returned null.";
                        viewObj = IntPtr.Zero;
                        return false;
                    }

                    status = viewLabel + " ready.";
                    return true;
                }
                finally
                {
                    AuraMonoPinFree(viewTypePin);
                }
            }
            catch (Exception ex)
            {
                status = viewLabel + " exception: " + ex.Message;
                viewObj = IntPtr.Zero;
                return false;
            }
        }

        // The resolved UIManager pinned across frames. It is a per-world singleton, and resolving
        // it (especially the Managers._serviceDic enumeration fallback) is heavy and was a crash
        // source — so cache it once, return the pinned pointer thereafter, and let
        // AuraMonoObjectCache re-resolve only after a world-epoch change or GC collection.
        private AuraMonoObjectCache cachedAuraMonoUiManagerObj;

        private bool TryGetAuraMonoUiManagerObject(out IntPtr uiManagerObj, out string status, bool allowServiceDicFallback = true)
        {
            // Fast path: pinned, world-epoch-validated cache — no per-frame invoke/enumeration.
            if (this.cachedAuraMonoUiManagerObj.TryGet(out uiManagerObj))
            {
                status = "UIManager (cached).";
                return true;
            }

            uiManagerObj = IntPtr.Zero;
            status = "UI manager not resolved.";

            try
            {
                IntPtr uiManagerClass = this.FindAuraMonoClassByFullName("XDTGame.Core.UIManager");
                if (uiManagerClass != IntPtr.Zero)
                {
                    IntPtr getInstanceMethod = this.FindAuraMonoMethodOnHierarchy(uiManagerClass, "get_Instance", 0);
                    if (getInstanceMethod != IntPtr.Zero && auraMonoRuntimeInvoke != null)
                    {
                        IntPtr exc = IntPtr.Zero;
                        uiManagerObj = auraMonoRuntimeInvoke(getInstanceMethod, IntPtr.Zero, IntPtr.Zero, ref exc);
                        if (exc == IntPtr.Zero && uiManagerObj != IntPtr.Zero)
                        {
                            this.cachedAuraMonoUiManagerObj.Set(uiManagerObj);
                            status = "UIManager.Instance ready.";
                            return true;
                        }
                    }
                }

                if (!allowServiceDicFallback)
                {
                    status = "UIManager.Instance unavailable (serviceDic fallback disabled).";
                    return false;
                }

                if (this.TryGetAuraMonoUiManagerFromManagersServiceDic(out uiManagerObj, out status))
                {
                    this.cachedAuraMonoUiManagerObj.Set(uiManagerObj);
                    return true;
                }

                return false;
            }
            catch (Exception ex)
            {
                status = "UI manager exception: " + ex.Message;
                uiManagerObj = IntPtr.Zero;
                return false;
            }
        }

        private bool TryGetAuraMonoUiManagerFromManagersServiceDic(out IntPtr uiManagerObj, out string status)
        {
            uiManagerObj = IntPtr.Zero;
            status = "Managers._serviceDic not resolved.";

            IntPtr managersClass = this.FindAuraMonoClassByFullName("XDTGame.Framework.Managers");
            if (managersClass == IntPtr.Zero)
            {
                status = "Managers class unavailable.";
                return false;
            }

            if ((!this.TryGetAuraMonoStaticObjectField(managersClass, "_serviceDic", out IntPtr serviceDicObj) || serviceDicObj == IntPtr.Zero)
                && (!this.TryGetAuraMonoStaticObjectField(managersClass, "serviceDic", out serviceDicObj) || serviceDicObj == IntPtr.Zero))
            {
                status = "Managers._serviceDic unavailable.";
                return false;
            }

            List<IntPtr> entries = new List<IntPtr>(16);
            List<uint> entryPins = new List<uint>(16);
            try
            {
                if (!this.TryEnumerateAuraMonoCollectionItems(serviceDicObj, entries, entryPins) || entries.Count == 0)
                {
                    status = "Managers._serviceDic empty.";
                    return false;
                }

                for (int i = 0; i < entries.Count; i++)
                {
                    IntPtr entryObj = entries[i];
                    if (entryObj == IntPtr.Zero)
                    {
                        continue;
                    }

                    if ((!this.TryGetMonoObjectMember(entryObj, "Value", out IntPtr serviceObj) || serviceObj == IntPtr.Zero)
                        && (!this.TryGetMonoObjectMember(entryObj, "value", out serviceObj) || serviceObj == IntPtr.Zero)
                        && (!this.TryGetMonoObjectMember(entryObj, "_value", out serviceObj) || serviceObj == IntPtr.Zero))
                    {
                        continue;
                    }

                    if ((!this.TryGetMonoObjectMember(serviceObj, "manager", out IntPtr managerObj) || managerObj == IntPtr.Zero)
                        && (!this.TryGetMonoObjectMember(serviceObj, "_manager", out managerObj) || managerObj == IntPtr.Zero))
                    {
                        continue;
                    }

                    // The class-name read and GetView lookup below allocate (boxing/strings), so a
                    // GC could move managerObj before we return it. Pin it for the rest of the loop
                    // body (freed with the rest in finally; the caller pins it again via the cache).
                    entryPins.Add(AuraMonoPinNew(managerObj));

                    IntPtr managerClass = auraMonoObjectGetClass != null ? auraMonoObjectGetClass(managerObj) : IntPtr.Zero;
                    string managerName = managerClass != IntPtr.Zero ? this.GetAuraMonoClassDisplayName(managerClass) : string.Empty;
                    bool looksLikeUiManager = managerName.EndsWith("UIManager", StringComparison.Ordinal)
                        || managerName.EndsWith(".UIManager", StringComparison.Ordinal)
                        || this.FindAuraMonoMethodOnHierarchy(managerClass, "GetView", 1) != IntPtr.Zero;
                    if (!looksLikeUiManager)
                    {
                        continue;
                    }

                    uiManagerObj = managerObj;
                    status = "UI manager resolved via Managers._serviceDic: " + managerName + ".";
                    return true;
                }

                status = "Managers._serviceDic had no UI manager.";
                return false;
            }
            finally
            {
                FreeAuraMonoPins(entryPins);
            }
        }

        private void TryAutoAnswerDogPlayFromUi()
        {
            float nextScanDelay = Time.unscaledTime < this.petPlayLastDogAnswerAt + 1.2f ? 0.12f : 1.25f;
            if (Time.unscaledTime < this.petPlayNextDogRoundScanAt)
            {
                return;
            }

            this.petPlayNextDogRoundScanAt = Time.unscaledTime + nextScanDelay;

            // Skip AuraMono panel scan if no dog session has been active recently (avoids
            // scanning a non-existent/destroyed DogPlayStatusPanel on every tick).
            bool dogSessionRecentlyActive = this.petPlayLastDogAnswerAt > 0f
                && Time.unscaledTime - this.petPlayLastDogAnswerAt < 60f;
            if (!dogSessionRecentlyActive && this.petPlayLastDogNetId == 0U && this.petPlayLastDogRound < 0)
            {
                // First-ever scan is allowed; let it through. Subsequent cold scans get throttled.
            }

            if (!this.TryGetActiveDogPlayRound(out uint dogNetId, out int round, out string dogStatus) || dogNetId == 0U)
            {
                this.petPlayLastDogNetId = 0U;
                this.petPlayLastDogRound = -1;
                return;
            }

            if (dogNetId == this.petPlayLastDogNetId && round == this.petPlayLastDogRound)
            {
                return;
            }

            if (!this.TryResolveDogQteChoice(dogNetId, round, out bool encourage, out string choiceStatus))
            {
                if (Time.unscaledTime >= this.petPlayNextActiveQuestionFailureLogAt)
                {
                    this.petPlayNextActiveQuestionFailureLogAt = Time.unscaledTime + 3f;
                    this.PetPlayLog("Dog QTE choice unavailable: " + choiceStatus + ".");
                }
                return;
            }

            this.DogTraceLog("SEND TeaseQte(" + (encourage ? "encourage" : "ignore") + ") auto, panelRound=" + round);
            bool protocolOk = this.TryInvokeDogTeaseQte(dogNetId, encourage);
            if (protocolOk)
            {
                this.petPlayLastDogNetId = dogNetId;
                this.petPlayLastDogRound = round;
                this.petPlayLastDogAnswerAt = Time.unscaledTime;
                this.petPlayNextDogRoundScanAt = Time.unscaledTime + 0.18f;
                this.petPlayDogAnswerCount++;
                this.PetPlayLog("Dog QTE answered netId=" + dogNetId + " round=" + round + " action=" + (encourage ? "encourage" : "ignore") + " directNet=" + protocolOk + " " + choiceStatus + ".");
            }
        }

        // DogTeaseCacheComponent is not read anymore: its only access path was managed
        // EntityDataOpt reflection, which is dead on this game (AuraMono-only rule). The choice is
        // resolved from the learning table + the dog's live motion instead (both AuraMono).
        private bool TryResolveDogQteChoice(uint dogNetId, int round, out bool encourage, out string status)
        {
            encourage = true;

            if (this.TryResolveDogQteChoiceFromLearningTable(dogNetId, out encourage, out string learningTableStatus))
            {
                status = learningTableStatus;
                return true;
            }

            if (this.TryResolveDogQteChoiceFromMotion(dogNetId, out encourage, out string motionStatus))
            {
                status = motionStatus;
                return true;
            }

            status = learningTableStatus + " " + motionStatus;
            return false;
        }

        private bool TryResolveDogQteChoiceFromLearningTable(uint dogNetId, out bool encourage, out string status)
        {
            encourage = true;

            if (!this.TryGetDogPlayPanelLearningId(out int learningId, out string learningStatus) || learningId <= 0)
            {
                status = learningStatus;
                return false;
            }

            return this.TryResolveDogQteChoiceForLearning(dogNetId, learningId, out encourage, out status);
        }

        // Shared choice core (Auto Dog Train + headless): encourage when the dog's live motion IS
        // the trained motion (table motionID match, or the motion's requireLearningId matches).
        private bool TryResolveDogQteChoiceForLearning(uint dogNetId, int learningId, out bool encourage, out string status)
        {
            encourage = true;
            status = "DogLearningMotion PreAction unavailable.";

            if (learningId <= 0)
            {
                status = "learningId unavailable.";
                return false;
            }

            if (!this.TryGetDogLearningMotionData(learningId, out int targetMotionId, out int preAction, out string learningDataStatus))
            {
                status = learningDataStatus + " learningId=" + learningId;
                return false;
            }

            if (!this.TryGetDogComponentMotionId(dogNetId, out int dogMotionId, out string motionStatus) || dogMotionId <= 0)
            {
                status = motionStatus + " learningId=" + learningId + " targetMotionId=" + targetMotionId + " preAction=" + preAction;
                return false;
            }

            bool hasDogMotionInfo = this.TryGetDogMotionLearningInfo(dogMotionId, out int requireLearningId, out bool teaseNotLearningMotion, out string dogMotionStatus);
            encourage = dogMotionId == targetMotionId || (hasDogMotionInfo && requireLearningId == learningId);
            status = "choiceSource=DogLearningMotion learningId=" + learningId + " targetMotionId=" + targetMotionId + " preAction=" + preAction + " dogMotionId=" + dogMotionId + " requireLearningId=" + (hasDogMotionInfo ? requireLearningId.ToString() : "?") + " teaseNotLearning=" + (hasDogMotionInfo ? teaseNotLearningMotion.ToString() : "?") + " action=" + (encourage ? "encourage" : "ignore") + " dogMotionInfo=" + dogMotionStatus;
            return true;
        }

        // AuraMono ONLY (EcsClient TableData — managed reflection is dead on this game).
        private bool TryGetDogLearningMotionData(int learningId, out int motionId, out int preAction, out string status)
        {
            return this.TryGetDogLearningMotionDataAuraMono(learningId, out motionId, out preAction, out status);
        }

        private unsafe bool TryGetDogLearningMotionDataAuraMono(int learningId, out int motionId, out int preAction, out string status)
        {
            motionId = 0;
            preAction = 0;
            status = "AuraMono TableDogLearningMotion unavailable.";

            try
            {
                if (!this.TryGetAuraMonoDogLearningMotion(learningId, out IntPtr tableObj, out status))
                {
                    return false;
                }

                bool hasMotion = this.TryGetMonoIntMember(tableObj, "motionID", out motionId);
                bool hasPreAction = this.TryGetMonoIntMember(tableObj, "PreAction", out preAction)
                    || this.TryGetMonoIntMember(tableObj, "_PreAction", out preAction);
                if (!hasMotion || !hasPreAction)
                {
                    status = "AuraMono TableDogLearningMotion fields unreadable motion=" + hasMotion + " preAction=" + hasPreAction + ".";
                    return false;
                }

                status = "AuraMono TableDogLearningMotion motionID=" + motionId + " PreAction=" + preAction;
                return motionId > 0;
            }
            catch (Exception ex)
            {
                status = "AuraMono TableDogLearningMotion exception: " + ex.GetType().Name + ": " + ex.Message;
                return false;
            }
        }

        private unsafe bool TryGetAuraMonoDogLearningMotion(int learningId, out IntPtr tableObj, out string status)
        {
            tableObj = IntPtr.Zero;
            status = "AuraMono TableDogLearningMotion unavailable.";

            if (learningId <= 0 || !this.EnsureAuraMonoApiReady() || !this.AttachAuraMonoThread() || auraMonoClassFromName == null || auraMonoRuntimeInvoke == null)
            {
                return false;
            }

            IntPtr ecsImage = this.FindAuraMonoImage(new string[] { "EcsClient", "EcsClient.dll" });
            IntPtr tableDataClass = ecsImage != IntPtr.Zero ? auraMonoClassFromName(ecsImage, string.Empty, "TableData") : IntPtr.Zero;
            if (tableDataClass == IntPtr.Zero && ecsImage != IntPtr.Zero)
            {
                tableDataClass = auraMonoClassFromName(ecsImage, "EcsClient", "TableData");
            }
            if (tableDataClass == IntPtr.Zero)
            {
                tableDataClass = this.FindAuraMonoClassAcrossLoadedAssemblies(string.Empty, "TableData");
            }
            if (tableDataClass == IntPtr.Zero)
            {
                tableDataClass = this.FindAuraMonoClassAcrossLoadedAssemblies("EcsClient", "TableData");
            }
            if (tableDataClass == IntPtr.Zero)
            {
                status = "AuraMono TableData class unavailable.";
                return false;
            }

            IntPtr getMethod = this.FindAuraMonoMethodOnHierarchy(tableDataClass, "GetDogLearningMotion", 2);
            if (getMethod == IntPtr.Zero)
            {
                status = "AuraMono TableData.GetDogLearningMotion unavailable.";
                return false;
            }

            bool needException = false;
            IntPtr* args = stackalloc IntPtr[2];
            args[0] = (IntPtr)(&learningId);
            args[1] = (IntPtr)(&needException);
            IntPtr exc = IntPtr.Zero;
            tableObj = auraMonoRuntimeInvoke(getMethod, IntPtr.Zero, (IntPtr)args, ref exc);
            if (exc != IntPtr.Zero || tableObj == IntPtr.Zero)
            {
                status = "AuraMono TableDogLearningMotion missing learningId=" + learningId + " exc=0x" + exc.ToInt64().ToString("X");
                return false;
            }

            status = "AuraMono TableDogLearningMotion ready.";
            return true;
        }

        // AuraMono ONLY (EcsClient TableData — managed reflection is dead on this game).
        private bool TryGetDogMotionLearningInfo(int dogMotionId, out int requireLearningId, out bool teaseNotLearningMotion, out string status)
        {
            return this.TryGetDogMotionLearningInfoAuraMono(dogMotionId, out requireLearningId, out teaseNotLearningMotion, out status);
        }

        private unsafe bool TryGetDogMotionLearningInfoAuraMono(int dogMotionId, out int requireLearningId, out bool teaseNotLearningMotion, out string status)
        {
            requireLearningId = 0;
            teaseNotLearningMotion = false;
            status = "AuraMono TableDogmotion unavailable.";

            try
            {
                if (dogMotionId <= 0 || !this.EnsureAuraMonoApiReady() || !this.AttachAuraMonoThread() || auraMonoClassFromName == null || auraMonoRuntimeInvoke == null)
                {
                    return false;
                }

                IntPtr ecsImage = this.FindAuraMonoImage(new string[] { "EcsClient", "EcsClient.dll" });
                IntPtr tableDataClass = ecsImage != IntPtr.Zero ? auraMonoClassFromName(ecsImage, string.Empty, "TableData") : IntPtr.Zero;
                if (tableDataClass == IntPtr.Zero && ecsImage != IntPtr.Zero)
                {
                    tableDataClass = auraMonoClassFromName(ecsImage, "EcsClient", "TableData");
                }
                if (tableDataClass == IntPtr.Zero)
                {
                    tableDataClass = this.FindAuraMonoClassAcrossLoadedAssemblies(string.Empty, "TableData");
                }
                if (tableDataClass == IntPtr.Zero)
                {
                    tableDataClass = this.FindAuraMonoClassAcrossLoadedAssemblies("EcsClient", "TableData");
                }
                if (tableDataClass == IntPtr.Zero)
                {
                    status = "AuraMono TableData class unavailable.";
                    return false;
                }

                IntPtr getMethod = this.FindAuraMonoMethodOnHierarchy(tableDataClass, "GetDogmotion", 2);
                if (getMethod == IntPtr.Zero)
                {
                    status = "AuraMono TableData.GetDogmotion unavailable.";
                    return false;
                }

                bool needException = false;
                IntPtr* args = stackalloc IntPtr[2];
                args[0] = (IntPtr)(&dogMotionId);
                args[1] = (IntPtr)(&needException);
                IntPtr exc = IntPtr.Zero;
                IntPtr tableObj = auraMonoRuntimeInvoke(getMethod, IntPtr.Zero, (IntPtr)args, ref exc);
                if (exc != IntPtr.Zero || tableObj == IntPtr.Zero)
                {
                    status = "AuraMono TableDogmotion missing id=" + dogMotionId + " exc=0x" + exc.ToInt64().ToString("X");
                    return false;
                }

                if (!this.TryGetMonoIntMember(tableObj, "requireLearningId", out requireLearningId))
                {
                    status = "AuraMono TableDogmotion.requireLearningId unreadable.";
                    return false;
                }

                this.TryGetMonoBoolMember(tableObj, "teaseNotLearningMotion", out teaseNotLearningMotion);
                status = "AuraMono TableDogmotion requireLearningId=" + requireLearningId + " teaseNotLearning=" + teaseNotLearningMotion;
                return true;
            }
            catch (Exception ex)
            {
                status = "AuraMono TableDogmotion exception: " + ex.GetType().Name + ": " + ex.Message;
                return false;
            }
        }

        private bool TryResolveDogQteChoiceFromMotion(uint dogNetId, out bool encourage, out string status)
        {
            encourage = true;
            status = "dog motion fallback unavailable.";

            if (!this.TryGetDogPlayPanelLearningId(out int learningId, out string learningStatus) || learningId <= 0)
            {
                status = learningStatus;
                return false;
            }

            if (!this.TryGetDogComponentMotionId(dogNetId, out int dogMotionId, out string motionStatus) || dogMotionId <= 1)
            {
                status = motionStatus + " learningId=" + learningId;
                return false;
            }

            encourage = dogMotionId == learningId;
            status = "choiceSource=DogMotion learningId=" + learningId + " dogMotionId=" + dogMotionId;
            return true;
        }

        private bool TryGetDogPlayPanelLearningId(out int learningId, out string status)
        {
            learningId = 0;
            status = "DogPlayStatusPanel._learningId unavailable.";

            try
            {
                if (!this.TryGetAuraMonoUiView("XDTGame.UI.Panel.DogPlayStatusPanel", "DogPlayStatusPanel", out IntPtr panelObj, out status)
                    || panelObj == IntPtr.Zero)
                {
                    return false;
                }

                if (!this.TryGetMonoIntMember(panelObj, "_learningId", out learningId))
                {
                    status = "DogPlayStatusPanel._learningId unavailable.";
                    return false;
                }

                status = "DogPlayStatusPanel learningId=" + learningId;
                return learningId > 0;
            }
            catch (Exception ex)
            {
                status = "DogPlayStatusPanel learningId exception: " + ex.GetType().Name + ": " + ex.Message;
                return false;
            }
        }

        // AuraMono ONLY (DataCenter/DogComponentData — managed reflection is dead on this game).
        private bool TryGetDogComponentMotionId(uint dogNetId, out int motionId, out string status)
        {
            return this.TryGetDogComponentMotionIdAuraMono(dogNetId, out motionId, out status);
        }

        private bool TryGetDogComponentMotionIdAuraMono(uint dogNetId, out int motionId, out string status)
        {
            motionId = 0;
            status = "AuraMono DogComponent unavailable.";

            try
            {
                if (dogNetId == 0U)
                {
                    status = "AuraMono DogComponent netId unavailable.";
                    return false;
                }

                if (!this.TryGetAuraMonoEntityObjectByNetId(dogNetId, out IntPtr entityObj) || entityObj == IntPtr.Zero)
                {
                    status = "AuraMono dog entity unavailable for netId " + dogNetId + ".";
                    return false;
                }

                List<uint> componentPins = new List<uint>();
                try
                {
                    if (!this.TryResolveDogComponentAuraMono(entityObj, componentPins, out IntPtr dogComponentObj, out string componentStatus))
                    {
                        status = componentStatus;
                        return false;
                    }

                    if (this.TryReadDogMotionIdFromDogComponentAuraMono(dogComponentObj, out motionId, out string motionStatus))
                    {
                        status = motionStatus;
                        return motionId > 0;
                    }

                    status = motionStatus;
                    return false;
                }
                finally
                {
                    FreeAuraMonoPins(componentPins);
                }
            }
            catch (Exception ex)
            {
                status = "AuraMono DogComponent motion exception: " + ex.GetType().Name + ": " + ex.Message;
                return false;
            }
        }

        private bool TryResolveDogComponentAuraMono(IntPtr entityObj, List<uint> pins, out IntPtr componentObj, out string status)
        {
            componentObj = IntPtr.Zero;
            status = "AuraMono DogComponent missing.";
            if (pins == null || entityObj == IntPtr.Zero || auraMonoObjectGetClass == null || auraMonoRuntimeInvoke == null)
            {
                return false;
            }

            if (!this.TryInvokeAuraMonoZeroArg(entityObj, out IntPtr componentsObj, "GetAllComponents") || componentsObj == IntPtr.Zero)
            {
                status = "AuraMono dog entity GetAllComponents unavailable.";
                return false;
            }

            List<IntPtr> components = new List<IntPtr>();
            if (!this.TryEnumerateAuraMonoCollectionItems(componentsObj, components, pins) || components.Count <= 0)
            {
                status = "AuraMono dog entity has no components.";
                return false;
            }

            for (int i = 0; i < components.Count && i < 128; i++)
            {
                IntPtr candidate = components[i];
                if (candidate == IntPtr.Zero)
                {
                    continue;
                }

                string className = this.GetAuraMonoClassDisplayName(auraMonoObjectGetClass(candidate));
                if (string.IsNullOrEmpty(className))
                {
                    continue;
                }

                if (className.EndsWith(".DogComponent", StringComparison.OrdinalIgnoreCase)
                    || string.Equals(className, "DogComponent", StringComparison.OrdinalIgnoreCase)
                    || className.IndexOf("DogComponent", StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    uint pin = i < pins.Count ? pins[i] : 0U;
                    if (pin == 0U)
                    {
                        componentObj = IntPtr.Zero;
                        status = "AuraMono DogComponent pin failed.";
                        return false;
                    }

                    componentObj = candidate;
                    status = "AuraMono DogComponent ready.";
                    return true;
                }
            }

            status = "AuraMono dog entity is missing DogComponent.";
            return false;
        }

        private bool TryReadDogMotionIdFromDogComponentAuraMono(IntPtr dogComponentObj, out int motionId, out string status)
        {
            motionId = 0;
            status = "AuraMono DogComponent motionId unavailable.";
            if (dogComponentObj == IntPtr.Zero)
            {
                return false;
            }

            if (this.TryGetMonoIntMember(dogComponentObj, "currentMotionId", out motionId) && motionId > 0)
            {
                status = "AuraMono DogComponent currentMotionId=" + motionId;
                return true;
            }

            if (this.TryGetMonoObjectMember(dogComponentObj, "_animalMotionComponent", out IntPtr animalMotionComponentObj)
                && animalMotionComponentObj != IntPtr.Zero
                && this.TryGetMonoIntMember(animalMotionComponentObj, "motionId", out motionId)
                && motionId > 0)
            {
                status = "AuraMono DogComponent animalMotion.motionId=" + motionId;
                return true;
            }

            if (this.TryGetNestedMonoIntMember(dogComponentObj, out motionId, "_petComponentData", "animalComponentData", "motionId") && motionId > 0)
            {
                status = "AuraMono DogComponent _petComponentData.motionId=" + motionId;
                return true;
            }

            if (this.TryGetNestedMonoIntMember(dogComponentObj, out motionId, "_data", "petComponentData", "animalComponentData", "motionId") && motionId > 0)
            {
                status = "AuraMono DogComponent _data.motionId=" + motionId;
                return true;
            }

            if (this.TryGetNestedMonoIntMember(dogComponentObj, out motionId, "_animalComponentData", "motionId") && motionId > 0)
            {
                status = "AuraMono DogComponent _animalComponentData.motionId=" + motionId;
                return true;
            }

            return false;
        }

        private bool TryGetNestedMonoIntMember(IntPtr rootObj, out int value, params string[] memberPath)
        {
            value = 0;
            if (rootObj == IntPtr.Zero || memberPath == null || memberPath.Length == 0)
            {
                return false;
            }

            IntPtr current = rootObj;
            for (int i = 0; i < memberPath.Length - 1; i++)
            {
                if (!this.TryGetMonoObjectMember(current, memberPath[i], out IntPtr next) || next == IntPtr.Zero)
                {
                    return false;
                }

                current = next;
            }

            return this.TryGetMonoIntMember(current, memberPath[memberPath.Length - 1], out value);
        }

        private bool TryGetActiveDogPlayRound(out uint dogNetId, out int round, out string status)
        {
            dogNetId = 0U;
            round = -1;
            status = "not checked";

            try
            {
                if (!this.TryGetAuraMonoUiView("XDTGame.UI.Panel.DogPlayStatusPanel", "DogPlayStatusPanel", out IntPtr panelObj, out status)
                    || panelObj == IntPtr.Zero)
                {
                    return false;
                }

                if (!this.TryGetMonoUInt32Member(panelObj, "_netId", out dogNetId) || dogNetId == 0U)
                {
                    status = "DogPlayStatusPanel._netId unavailable.";
                    return false;
                }

                if (!this.TryGetMonoIntMember(panelObj, "_roundState", out int roundState))
                {
                    status = "DogPlayStatusPanel._roundState unavailable.";
                    return false;
                }

                if (!this.TryGetMonoIntMember(panelObj, "_round", out round))
                {
                    round = 0;
                }

                if (dogNetId != this.petPlayDogTraceLastPanelNetId
                    || round != this.petPlayDogTraceLastPanelRound
                    || roundState != this.petPlayDogTraceLastPanelState)
                {
                    this.DogTraceLog("panel netId=" + dogNetId + " round=" + round + " state=" + roundState
                        + " (0=None 1=Ready 2=Play 3=End)");
                    this.petPlayDogTraceLastPanelNetId = dogNetId;
                    this.petPlayDogTraceLastPanelRound = round;
                    this.petPlayDogTraceLastPanelState = roundState;
                }

                if (roundState != 2)
                {
                    status = "DogPlayStatusPanel not in Play state: state=" + roundState + " round=" + round + ".";
                    return false;
                }

                status = "DogPlayStatusPanel active: netId=" + dogNetId + " round=" + round + " state=" + roundState + ".";
                return true;
            }
            catch (Exception ex)
            {
                status = "active dog round exception: " + ex.Message;
                return false;
            }
        }

        private void TryAutoPetWash()
        {
            float scanDelay = this.petPlayWashClickLocked ? 0.1f : 0.28f;
            if (Time.unscaledTime < this.petPlayNextWashTickAt)
            {
                return;
            }

            this.petPlayNextWashTickAt = Time.unscaledTime + scanDelay;

            if (!this.TryGetActivePetBathState(out uint petNetId, out bool skillButtonActive, out bool roundActive, out string status) || petNetId == 0U)
            {
                this.petPlayWashClickLocked = false;
                this.petPlayWashSawButtonHidden = false;
                this.petPlayLastWashPetNetId = 0U;
                return;
            }

            if (this.petPlayWashClickLocked)
            {
                if (Time.unscaledTime - this.petPlayLastWashClickAt > 20f)
                {
                    this.petPlayWashClickLocked = false;
                    this.petPlayWashSawButtonHidden = false;
                    this.PetPlayLog("Pet bath lock timeout reset netId=" + petNetId + ".");
                }
                else
                {
                    if (!skillButtonActive)
                    {
                        this.petPlayWashSawButtonHidden = true;
                    }

                    if (this.petPlayWashSawButtonHidden && skillButtonActive && !roundActive)
                    {
                        this.petPlayWashClickLocked = false;
                        this.petPlayWashSawButtonHidden = false;
                    }

                    return;
                }
            }

            if (!skillButtonActive || roundActive)
            {
                return;
            }

            if (!this.TryInvokePetBathingRoundStart(petNetId))
            {
                return;
            }

            this.petPlayLastWashPetNetId = petNetId;
            this.petPlayLastWashClickAt = Time.unscaledTime;
            this.petPlayWashClickCount++;
            this.petPlayWashClickLocked = true;
            this.petPlayWashSawButtonHidden = false;
            this.petPlayNextWashTickAt = Time.unscaledTime + 0.35f;
            this.PetPlayLog("Pet bath click netId=" + petNetId + " total=" + this.petPlayWashClickCount + " " + status + ".");
        }

        private bool TryGetActivePetBathState(out uint petNetId, out bool skillButtonActive, out bool roundActive, out string status)
        {
            petNetId = 0U;
            skillButtonActive = false;
            roundActive = false;
            status = "PetBathPanel not found.";

            try
            {
                if (!this.TryGetAuraMonoUiView("XDTGame.UI.Panel.PetBathPanel", "PetBathPanel", out IntPtr panelObj, out status)
                    || panelObj == IntPtr.Zero)
                {
                    return false;
                }

                if (!this.TryGetMonoUInt32Member(panelObj, "_petNetId", out petNetId) || petNetId == 0U)
                {
                    status = "PetBathPanel._petNetId unavailable.";
                    return false;
                }

                this.TryGetMonoBoolMember(panelObj, "_roundStart", out roundActive);
                if (!this.TryGetPetBathPanelSkillButtonActive(panelObj, out skillButtonActive, out string buttonStatus))
                {
                    status = buttonStatus;
                    return false;
                }

                status = "PetBathPanel netId=" + petNetId
                    + " roundActive=" + roundActive
                    + " skillButton=" + skillButtonActive
                    + " " + buttonStatus;
                return true;
            }
            catch (Exception ex)
            {
                status = "PetBathPanel exception: " + ex.Message;
                return false;
            }
        }

        private bool TryGetPetBathPanelSkillButtonActive(IntPtr panelObj, out bool active, out string status)
        {
            active = false;
            status = "skill_main_hold_widget unavailable.";

            if (panelObj == IntPtr.Zero)
            {
                return false;
            }

            if (!this.TryReadAuraMonoObjectField(panelObj, out IntPtr uiObj, "ui")
                || uiObj == IntPtr.Zero)
            {
                status = "PetBathPanel.ui unavailable.";
                return false;
            }

            if (!this.TryReadAuraMonoObjectField(uiObj, out IntPtr skillWidgetObj, "skill_main_hold_widget")
                || skillWidgetObj == IntPtr.Zero)
            {
                status = "PetBathPanel.skill_main_hold_widget unavailable.";
                return false;
            }

            if (!this.TryInvokeAuraMonoZeroArg(skillWidgetObj, out IntPtr gameObjectObj, "get_gameObject")
                || gameObjectObj == IntPtr.Zero)
            {
                status = "skill_main_hold_widget.gameObject unavailable.";
                return false;
            }

            if (!this.ModTryAuraMonoReadBoolProperty(gameObjectObj, "get_activeInHierarchy", out active))
            {
                status = "skill_main_hold_widget.activeInHierarchy unreadable.";
                return false;
            }

            status = "skill_main_hold_widget.active=" + active;
            return true;
        }

        // AuraMono ONLY (XDT* protocol static — managed reflection is dead on this game).
        private bool TryInvokePetBathingRoundStart(uint petNetId)
        {
            return this.TryInvokeAuraMonoPetBathingRoundStart(petNetId);
        }

        private bool EnsureAuraMonoPetBathingRoundStartMethod(out string status)
        {
            status = "AuraMono pet bath protocol unavailable.";
            if (this.petPlayAuraPetBathingRoundStartMethod != IntPtr.Zero)
            {
                status = "AuraMono pet bath protocol ready.";
                return true;
            }

            try
            {
                if (!this.EnsureAuraMonoApiReady() || !this.AttachAuraMonoThread())
                {
                    status = "AuraMono API not ready.";
                    return false;
                }

                IntPtr protocolClass = this.FindAuraMonoClassByFullName("XDTDataAndProtocol.ProtocolService.Pet.PetProtocolManager");
                if (protocolClass == IntPtr.Zero)
                {
                    status = "PetProtocolManager class unavailable.";
                    return false;
                }

                this.petPlayAuraPetBathingRoundStartMethod = this.FindAuraMonoMethodOnHierarchy(protocolClass, "PetBathingRoundStart", 1);
                status = "AuraMono pet bath class=0x" + protocolClass.ToInt64().ToString("X")
                    + " roundStart=0x" + this.petPlayAuraPetBathingRoundStartMethod.ToInt64().ToString("X");
                return this.petPlayAuraPetBathingRoundStartMethod != IntPtr.Zero;
            }
            catch (Exception ex)
            {
                status = "AuraMono pet bath exception: " + ex.Message;
                return false;
            }
        }

        private unsafe bool TryInvokeAuraMonoPetBathingRoundStart(uint petNetId)
        {
            if (!this.EnsureAuraMonoPetBathingRoundStartMethod(out string status) || this.petPlayAuraPetBathingRoundStartMethod == IntPtr.Zero)
            {
                this.PetPlayLog("Aura pet bath unavailable: " + status);
                return false;
            }

            IntPtr exc = IntPtr.Zero;
            IntPtr* args = stackalloc IntPtr[1];
            args[0] = (IntPtr)(&petNetId);
            auraMonoRuntimeInvoke(this.petPlayAuraPetBathingRoundStartMethod, IntPtr.Zero, (IntPtr)args, ref exc);
            bool ok = exc == IntPtr.Zero;
            if (!ok)
            {
                this.PetPlayLog("Aura pet bath netId=" + petNetId + " exc=0x" + exc.ToInt64().ToString("X"));
            }

            return ok;
        }

        private bool TryGetAuraMonoCharacterObject(out IntPtr characterObj)
        {
            characterObj = IntPtr.Zero;
            if (!this.EnsureAuraMonoApiReady() || !this.AttachAuraMonoThread())
            {
                return false;
            }

            IntPtr characterClass = this.FindAuraMonoClassByFullName("XDTLevelAndEntity.Game.GameMode.Character");
            if (characterClass == IntPtr.Zero)
            {
                return false;
            }

            IntPtr getCharacterMethod = this.FindAuraMonoMethodOnHierarchy(characterClass, "get_character", 0);
            if (getCharacterMethod != IntPtr.Zero && auraMonoRuntimeInvoke != null)
            {
                IntPtr exc = IntPtr.Zero;
                characterObj = auraMonoRuntimeInvoke(getCharacterMethod, IntPtr.Zero, IntPtr.Zero, ref exc);
            }

            if (characterObj == IntPtr.Zero)
            {
                this.TryGetAuraMonoStaticObjectField(characterClass, "_character", out characterObj);
            }

            return characterObj != IntPtr.Zero;
        }

        private bool TryGetAuraMonoLocalPlayerObject(out IntPtr playerObj)
        {
            playerObj = IntPtr.Zero;
            if (!this.TryGetAuraMonoCharacterObject(out IntPtr characterObj) || characterObj == IntPtr.Zero)
            {
                return false;
            }

            return (this.TryGetMonoObjectMember(characterObj, "Player", out playerObj) || this.TryGetMonoObjectMember(characterObj, "player", out playerObj))
                && playerObj != IntPtr.Zero;
        }

        private bool TryFindAuraMonoPlayerState(string classNameEndsWith, List<uint> pins, out IntPtr stateObj)
        {
            stateObj = IntPtr.Zero;
            if (pins == null || string.IsNullOrEmpty(classNameEndsWith) || !this.TryGetAuraMonoCharacterObject(out IntPtr characterObj) || characterObj == IntPtr.Zero)
            {
                return false;
            }

            if (!this.TryGetMonoObjectMember(characterObj, "bodyFsMachine", out IntPtr fsMachineObj) || fsMachineObj == IntPtr.Zero)
            {
                return false;
            }

            if (!this.TryGetMonoObjectMember(fsMachineObj, "PlayerStates", out IntPtr statesObj) || statesObj == IntPtr.Zero)
            {
                return false;
            }

            List<IntPtr> states = new List<IntPtr>(96);
            if (!this.TryEnumerateAuraMonoCollectionItems(statesObj, states, pins))
            {
                return false;
            }

            for (int i = 0; i < states.Count; i++)
            {
                IntPtr candidate = states[i];
                if (candidate == IntPtr.Zero || auraMonoObjectGetClass == null)
                {
                    continue;
                }

                string displayName = this.GetAuraMonoClassDisplayName(auraMonoObjectGetClass(candidate));
                if (displayName.EndsWith(classNameEndsWith, StringComparison.Ordinal)
                    || displayName.EndsWith("." + classNameEndsWith, StringComparison.Ordinal))
                {
                    uint pin = i < pins.Count ? pins[i] : 0U;
                    if (pin == 0U)
                    {
                        stateObj = IntPtr.Zero;
                        return false;
                    }

                    stateObj = candidate;
                    return true;
                }
            }

            return false;
        }

        private bool EnsureAuraMonoCatTeaseQteMethod(out string status)
        {
            status = "AuraMono cat protocol unavailable.";
            if (this.petPlayAuraMeowTeaseQteMethod != IntPtr.Zero)
            {
                status = "AuraMono cat protocol ready.";
                return true;
            }

            try
            {
                if (!this.EnsureAuraMonoApiReady() || !this.AttachAuraMonoThread())
                {
                    status = "AuraMono API not ready.";
                    return false;
                }

                IntPtr protocolClass = this.FindAuraMonoClassByFullName("XDTDataAndProtocol.ProtocolService.Meow.MeowProtocolManager");
                if (protocolClass == IntPtr.Zero)
                {
                    status = "MeowProtocolManager class unavailable.";
                    return false;
                }

                this.petPlayAuraMeowTeaseQteMethod = this.FindAuraMonoMethodOnHierarchy(protocolClass, "TeaseQte", 2);
                status = "AuraMono cat protocol class=0x" + protocolClass.ToInt64().ToString("X")
                    + " teaseQte=0x" + this.petPlayAuraMeowTeaseQteMethod.ToInt64().ToString("X");
                return this.petPlayAuraMeowTeaseQteMethod != IntPtr.Zero;
            }
            catch (Exception ex)
            {
                status = "AuraMono cat protocol exception: " + ex.Message;
                return false;
            }
        }

        private bool EnsureAuraMonoDogTeaseQteMethod(out string status)
        {
            status = "AuraMono dog protocol unavailable.";
            if (this.petPlayAuraDogTeaseQteMethod != IntPtr.Zero)
            {
                status = "AuraMono dog protocol ready.";
                return true;
            }

            try
            {
                if (!this.EnsureAuraMonoApiReady() || !this.AttachAuraMonoThread())
                {
                    status = "AuraMono API not ready.";
                    return false;
                }

                IntPtr protocolClass = this.FindAuraMonoClassByFullName("XDTDataAndProtocol.ProtocolService.Pet.PetProtocolManager");
                if (protocolClass == IntPtr.Zero)
                {
                    status = "PetProtocolManager class unavailable.";
                    return false;
                }

                this.petPlayAuraDogTeaseQteMethod = this.FindAuraMonoMethodOnHierarchy(protocolClass, "TeaseQte", 2);
                status = "AuraMono dog protocol class=0x" + protocolClass.ToInt64().ToString("X")
                    + " teaseQte=0x" + this.petPlayAuraDogTeaseQteMethod.ToInt64().ToString("X");
                return this.petPlayAuraDogTeaseQteMethod != IntPtr.Zero;
            }
            catch (Exception ex)
            {
                status = "AuraMono dog protocol exception: " + ex.Message;
                return false;
            }
        }

        private unsafe bool TryInvokeAuraMonoCatTeaseQte(uint catNetId, int qteValue)
        {
            if (!this.EnsureAuraMonoCatTeaseQteMethod(out string status) || this.petPlayAuraMeowTeaseQteMethod == IntPtr.Zero)
            {
                this.PetPlayLog("Aura cat QTE unavailable: " + status);
                return false;
            }

            // Must pass int32-sized value: MeowQteType is an enum (int32), not byte.
            // Passing a byte* here causes mono_runtime_invoke to read 3 extra stack bytes → crash.
            int qteInt = Mathf.Clamp(qteValue, 0, 2);
            IntPtr exc = IntPtr.Zero;
            IntPtr* args = stackalloc IntPtr[2];
            args[0] = (IntPtr)(&catNetId);
            args[1] = (IntPtr)(&qteInt);
            auraMonoRuntimeInvoke(this.petPlayAuraMeowTeaseQteMethod, IntPtr.Zero, (IntPtr)args, ref exc);
            bool ok = exc == IntPtr.Zero;
            if (!ok)
            {
                this.PetPlayLog("Aura cat QTE netId=" + catNetId + " type=" + qteValue + " ok=False exc=0x" + exc.ToInt64().ToString("X"));
            }
            return ok;
        }

        private unsafe bool TryInvokeAuraMonoDogTeaseQte(uint dogNetId, bool encourage)
        {
            if (!this.EnsureAuraMonoDogTeaseQteMethod(out string status) || this.petPlayAuraDogTeaseQteMethod == IntPtr.Zero)
            {
                this.PetPlayLog("Aura dog QTE unavailable: " + status);
                return false;
            }

            IntPtr exc = IntPtr.Zero;
            IntPtr* args = stackalloc IntPtr[2];
            args[0] = (IntPtr)(&dogNetId);
            args[1] = (IntPtr)(&encourage);
            auraMonoRuntimeInvoke(this.petPlayAuraDogTeaseQteMethod, IntPtr.Zero, (IntPtr)args, ref exc);
            bool ok = exc == IntPtr.Zero;
            this.PetPlayLog("Aura dog QTE netId=" + dogNetId + " encourage=" + encourage + " ok=" + ok + (ok ? string.Empty : " exc=0x" + exc.ToInt64().ToString("X")));
            return ok;
        }

        private void LogPetPlayResolverProbe(string catStatus, string dogStatus)
        {
            try
            {
                IntPtr auraMeow = this.FindAuraMonoClassByFullName("XDTDataAndProtocol.ProtocolService.Meow.MeowProtocolManager");
                IntPtr auraPet = this.FindAuraMonoClassByFullName("XDTDataAndProtocol.ProtocolService.Pet.PetProtocolManager");
                this.EnsureAuraMonoPetBathingRoundStartMethod(out string washStatus);
                this.PetPlayLog("Resolver probe: aura meow/pet=0x" + auraMeow.ToInt64().ToString("X") + "/0x" + auraPet.ToInt64().ToString("X")
                    + " cat=" + catStatus + " dog=" + dogStatus + " wash=" + washStatus);
            }
            catch (Exception ex)
            {
                this.PetPlayLog("Resolver probe exception: " + ex.GetType().Name + ": " + ex.Message);
            }
        }

        private void PetPlayLog(string message)
        {
            if (!PetPlayLogsEnabled || string.IsNullOrEmpty(message))
            {
                return;
            }

            try
            {
                ModLogger.Msg("[PetPlay] " + message);
            }
            catch
            {
            }
        }
    }
}
