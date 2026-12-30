using HarmonyLib;
using Il2CppInterop.Runtime;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using Il2CppInterop.Runtime.Runtime;
using System;
using System.IO;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Globalization;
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
        private string GetConfigPath()
        {
            HelperPaths.TryMigrateLegacyUserData(AppDomain.CurrentDomain.BaseDirectory);
            return HelperPaths.GetFile("Config.xml");
        }

        private string GetKeybindsPath()
        {
            return HelperPaths.GetFile("keybinds.json");
        }

        private UnifiedConfigData LoadUnifiedConfig()
        {
            try
            {
                string path = this.GetConfigPath();
                if (!File.Exists(path)) return null;
                string json = File.ReadAllText(path);
                if (string.IsNullOrWhiteSpace(json)) return null;
                XmlSerializer serializer = new XmlSerializer(typeof(UnifiedConfigData));
                UnifiedConfigData data;
                using (StringReader reader = new StringReader(json))
                {
                    data = serializer.Deserialize(reader) as UnifiedConfigData;
                }
                if (data == null) return null;
                if (data.Keybinds == null) data.Keybinds = new KeybindConfigData();
                if (data.UiTheme == null) data.UiTheme = new UiThemeConfigData();
                if (data.Radar == null) data.Radar = new RadarConfigData();
                if (data.BirdFarm == null) data.BirdFarm = new BirdFarmConfigData();
                if (string.IsNullOrWhiteSpace(data.Language)) data.Language = "en";
                if (data.CustomTeleports == null) data.CustomTeleports = new List<CustomTeleportEntry>();
                if (data.FishingRouteSpots == null) data.FishingRouteSpots = new List<CustomTeleportEntry>();
                if (data.LocationCategories == null) data.LocationCategories = new List<LocationCategoryEntry>();
                if (data.GameKeyOverrides == null) data.GameKeyOverrides = new List<GameKeyOverrideEntry>();
                return data;
            }
            catch (Exception ex)
            {
                ModLogger.Msg("Error loading unified config: " + ex.Message);
                return null;
            }
        }

        private UnifiedConfigData LoadOrCreateUnifiedConfig()
        {
            return this.LoadUnifiedConfig() ?? new UnifiedConfigData();
        }

        private void SaveUnifiedConfig(UnifiedConfigData data)
        {
            if (data == null) data = new UnifiedConfigData();
            string path = this.GetConfigPath();
            string directory = Path.GetDirectoryName(path);
            if (!string.IsNullOrEmpty(directory))
            {
                Directory.CreateDirectory(directory);
            }

            XmlSerializer serializer = new XmlSerializer(typeof(UnifiedConfigData));
            XmlWriterSettings settings = new XmlWriterSettings
            {
                Indent = true,
                IndentChars = "  ",
                NewLineChars = Environment.NewLine,
                NewLineHandling = NewLineHandling.Replace,
                Encoding = new UTF8Encoding(encoderShouldEmitUTF8Identifier: false)
            };
            using (FileStream stream = new FileStream(path, FileMode.Create, FileAccess.Write, FileShare.Read))
            using (XmlWriter writer = XmlWriter.Create(stream, settings))
            {
                serializer.Serialize(writer, data);
            }

            this.LogConfigChangesAfterSave(data);
        }

        private void PopulateKeybindConfig(KeybindConfigData data)
        {
            data.keyToggleMenu = (int)this.keyToggleMenu;
            data.darwinMenuHotkeyMigrated = this.darwinMenuHotkeyMigrated;
            data.keyToggleRadar = (int)this.keyToggleRadar;
            data.keyActionPanel = (int)this.keyActionPanel;
            data.keyAuraFarm = (int)this.keyAuraFarm;
            data.keyWaterWeedRadius = (int)this.keyWaterWeedRadius;
            data.keyForceWaterFlowers = (int)this.keyForceWaterFlowers;
            data.keyAutoFish = (int)this.keyAutoFish;
            data.keyAutoFishingTeleport = (int)this.keyAutoFishingTeleport;
            data.keyAutoFishShadowNet = (int)this.keyAutoFishShadowNet;
            data.keyBypassUI = (int)this.keyBypassUI;
            data.keyDisableAll = (int)this.keyDisableAll;
            data.keyInspectPlayer = (int)this.keyInspectPlayer;
            data.keyInspectMove = (int)this.keyInspectMove;
            data.keyAutoRepair = (int)this.keyAutoRepair;
            data.keyQuestWalk = (int)this.keyQuestWalk;
            data.keyAutoJoinFriend = (int)this.keyAutoJoinFriend;
            data.keyJoinPublic = (int)this.keyJoinPublic;
            data.keyJoinMyTown = (int)this.keyJoinMyTown;
            data.keyNoclip = (int)this.keyNoclip;
            data.keyCameraToggle = (int)this.keyCameraToggle;
            data.keyAutoIceSkating = (int)this.keyAutoIceSkating;
            data.keyAutoEat = (int)this.keyAutoEat;
            data.keyUseBait = (int)this.keyUseBait;
            data.keyUseAttractor = (int)this.keyUseAttractor;
            data.keyAntiAfk = (int)this.keyAntiAfk;
            data.keyBypassOverlap = (int)this.keyBypassOverlap;
            data.keyBirdVacuum = (int)this.keyBirdVacuum;
            data.keyAutoSnow = (int)this.autoSnowHotkey;
            data.keyAutoSand = (int)this.autoSandHotkey;
            data.sandModelTieCursor = this.sandModelTieCursor ?? string.Empty;
            data.keyAutoPumpkin = (int)this.autoPumpkinHotkey;
            data.keyAutoFurnitureRepair = (int)this.autoFurnitureRepairHotkey;
            data.autoFurnitureRepairEnabled = this.autoFurnitureRepairEnabled;
            data.keySeaCleanQte = (int)this.seaCleanQteHotkey;
            data.keyEquipSeaCleaner = (int)this.keyEquipSeaCleaner;
            data.seaCleanAutoRadius = this.seaCleanAutoRadius;
            data.seaCleanCleanNoDelay = this.seaCleanCleanNoDelay;
            data.cleanupBossAutoEnabled = this.cleanupBossAutoEnabled;
            data.cleanupNoBounceEnabled = this.cleanupNoBounceEnabled;
            data.autoCleanseCorruptedEnabled = this.autoCleanseCorruptedEnabled;
            data.hideSeaCleanBannerEnabled = this.hideSeaCleanBannerEnabled;
            data.disableOobTeleportEnabled = this.disableOobTeleportEnabled;
            data.noclipSyncPositionEnabled = this.noclipSyncPositionEnabled;
            data.instantTeleportEnabled = this.instantTeleportEnabled;
            data.instantTeleportWaitFieldLoaded = this.instantTeleportWaitFieldLoaded;
            data.useGameTeleport = this.useGameTeleport;
            data.interpolateTeleportJumps = this.interpolateTeleportJumps;
            data.interpolateTeleportJumpMeters = this.interpolateTeleportJumpMeters;
            data.interpolateTeleportJumpDelay = this.interpolateTeleportJumpDelay;
            data.swimSprintTweakEnabled = this.swimSprintTweakEnabled;
            data.swimSprintDurationSeconds = this.swimSprintDurationSeconds;
            data.swimSprintCooldownSeconds = this.swimSprintCooldownSeconds;
            data.swimSprintVerticalGuardEnabled = this.swimSprintVerticalGuardEnabled;
            data.jumpTuningEnabled = this.jumpTuningEnabled;
            data.jumpTuningHoldHeight = this.jumpTuningHoldHeight;
            data.jumpTuningTapHeight = this.jumpTuningTapHeight;
            data.jumpTuningGravity = this.jumpTuningGravity;
            data.jumpTuningFallSpeedLimit = this.jumpTuningFallSpeedLimit;
            this.SaveGameUiTimingsToConfig(data);
            this.SaveMiniMapZoomToConfig(data);
            data.keyGameSpeed1x = (int)this.keyGameSpeed1x;
            data.keyGameSpeed2x = (int)this.keyGameSpeed2x;
            data.keyGameSpeed5x = (int)this.keyGameSpeed5x;
            data.keyGameSpeed10x = (int)this.keyGameSpeed10x;
            data.keyEquipAxe = (int)this.keyEquipAxe;
            data.keyEquipNet = (int)this.keyEquipNet;
            data.keyEquipRod = (int)this.keyEquipRod;
            data.keyEquipSprinkler = (int)this.keyEquipSprinkler;
            data.keyEquipBirdScanner = (int)this.keyEquipBirdScanner;
            data.keyEquipPad = (int)this.keyEquipPad;
            data.keyAutoInsectFarm = (int)this.keyAutoInsectFarm;
            data.keyAutoBirdFarm = (int)this.keyAutoBirdFarm;
            data.keyMassCook = (int)this.keyMassCook;
            data.keyAutoPuzzle = (int)this.keyAutoPuzzle;
            data.keyAutoCatPlay = (int)this.keyAutoCatPlay;
            data.keyAutoDogTrain = (int)this.keyAutoDogTrain;
            data.keyAutoPetWash = (int)this.keyAutoPetWash;
            data.keyFeedAllCats = (int)this.keyFeedAllCats;
            data.keyFeedAllDogs = (int)this.keyFeedAllDogs;
            data.keySpawnBubble = (int)this.keySpawnBubble;
            data.keyFurnitureLightsOn = (int)this.keyFurnitureLightsOn;
            data.keyFurnitureLightsOff = (int)this.keyFurnitureLightsOff;
            data.noclipSpeed = this.noclipSpeed;
            data.areaLoadDelay = this.areaLoadDelay;
            data.auraCollectWaitTimeout = this.auraCollectWaitTimeout;
            data.foragingTeleportDelaySeconds = this.foragingTeleportDelaySeconds;
            data.stealthForagingEnabled = this.stealthForagingEnabled;
            data.farmWalkToNodeEnabled = this.farmWalkToNodeEnabled;
            data.farmWalkTrackCompareEnabled = this.farmWalkTrackCompareEnabled;
            data.farmWalkToAreaEnabled = this.farmWalkToAreaEnabled;
            data.farmWalkRepathHoldNearCorner = this.farmWalkRepathHoldNearCorner;
            data.farmWalkKeepFinalNode = this.farmWalkKeepFinalNode;
            data.farmWalkUseVehicleEnabled = this.farmWalkUseVehicleEnabled;
            data.farmWalkVehicleFixEnabled = this.farmWalkVehicleFixEnabled;
            data.farmWalkVehicleMinDistance = this.farmWalkVehicleMinDistance;
            data.farmWalkVehicleDismountDistance = this.farmWalkVehicleDismountDistance;
            data.farmWalkVehicleDelaySeconds = this.farmWalkVehicleDelaySeconds;
            data.farmWalkCornerReachFoot = this.farmWalkCornerReachFoot;
            data.farmWalkCornerReachVehicle = this.farmWalkCornerReachVehicle;
            data.farmWalkCornerReachSwim = this.farmWalkCornerReachSwim;
            data.resourceAutoRepairPauseSeconds = this.resourceAutoRepairPauseSeconds;
            data.gameSpeed = this.gameSpeed;
            data.fpsBypassEnabled = this.fpsBypassEnabled;
            data.fpsBypassTarget = this.fpsBypassTarget;
            data.fpsWatchdogDisabled = !this.fpsWatchdogEnabled; // inverted on purpose — see ConfigTypes
            data.fpsWatchdogHitchMs = this.fpsWatchdogHitchMs;
            data.fpsWatchdogLowFps = this.fpsWatchdogLowFps;
            data.lodOverrideMode = this.lodOverrideMode;
            data.lodCustomBias = this.lodCustomBias;
            data.lodCustomMaxLevel = this.lodCustomMaxLevel;
            data.gameLodFurnitureEnabled = this.gameLodFurnitureEnabled;
            data.gameLodFurnitureMaxObjects = this.gameLodFurnitureMaxObjects;
            data.gameLodFurnitureDistance = this.gameLodFurnitureDistance;
            data.gameLodFurnitureOwnHomeDistance = this.gameLodFurnitureOwnHomeDistance;
            data.gameLodFurnitureMeshDistance = this.gameLodFurnitureMeshDistance;
            data.gameLodBrgBiasEnabled = this.gameLodBrgBiasEnabled;
            data.gameLodBrgBias = this.gameLodBrgBias;
            data.gameLodVegetationEnabled = this.gameLodVegetationEnabled;
            data.gameLodVegetationPref = this.gameLodVegetationPref;
            data.gameLodVegetationMult = this.gameLodVegetationMult;
            data.gameLodVegetationBaselinePref = this.gameLodVegetationBaselinePref;
            data.gameLodVegetationTargetPref = this.gameLodVegetationTargetPref;
            data.gameLodVegetationApplyDuringLoad = this.gameLodVegetationApplyDuringLoad;
            data.gameLodSignificanceOffEnabled = this.gameLodSignificanceOffEnabled;
            data.gameLodNineCellEnabled = this.gameLodNineCellEnabled;
            data.gameLodNineCellMult = this.gameLodNineCellMult;
            data.gameLodShadowEnabled = this.gameLodShadowEnabled;
            data.gameLodShadowDistance = this.gameLodShadowDistance;
            data.gameLodTextureBudgetEnabled = this.gameLodTextureBudgetEnabled;
            data.gameLodTextureBudgetMb = this.gameLodTextureBudgetMb;
            data.gameLodBrgRebuildEnabled = this.gameLodBrgRebuildEnabled;
            data.gameLodHlodEnabled = this.gameLodHlodEnabled;
            data.gameLodHlodMult = this.gameLodHlodMult;
            data.gameLodXdLodEnabled = this.gameLodXdLodEnabled;
            data.ugcCacheRaiseLimitEnabled = this.ugcCacheRaiseLimitEnabled;
            data.ugcCacheTargetCapacity = this.ugcCacheTargetCapacity;
            data.customCameraFOVEnabled = this.customCameraFOVEnabled;
            data.cameraFOV = this.cameraFOV;
            data.hideJumpButtonEnabled = this.hideJumpButtonEnabled;
            data.noCollisionPlayerEnabled = this.noCollisionPlayerEnabled;
            data.noCollisionVehicleEnabled = this.noCollisionVehicleEnabled;
            data.bunnyHopEnabled = this.bunnyHopEnabled;
            data.analogMoveBridgeEnabled = this.analogMoveBridgeEnabled;
            data.skipShowOffAnimations = this.skipShowOffAnimations;
            data.quietCongratsPopups = this.quietCongratsPopups;
            data.quietBpPayRewardPopup = this.quietBpPayRewardPopup;
            data.quietPetPhotoResultPopup = this.quietPetPhotoResultPopup;
            data.quietAnimalCardPopups = this.quietAnimalCardPopups;
            data.hideModUiInPhotos = this.hideModUiInPhotos;
            data.hideModEspInPhotos = this.hideModEspInPhotos;
            data.emoteUnlockEnabled = this.emoteUnlockEnabled;
            data.paintStyleUnlockEnabled = this.paintStyleUnlockEnabled;
            data.freePlaceRotateUnlockEnabled = this.freePlaceRotateUnlockEnabled;
            data.furnitureDyePickerEnabled = this.furnitureDyePickerEnabled;
            data.friendInteractUnlockEnabled = this.friendInteractUnlockEnabled;
            data.foragingAnimEnabled = this.foragingAnimEnabled;
            data.farmNoRegrowthWait = this.farmNoRegrowthWait;
            data.skipCraftDyeAnimations = this.skipCraftDyeAnimations;
            data.autoLearnRecipes = this.autoLearnRecipes;
            data.uiInputAutoFocus = this.uiInputAutoFocus;
            data.wildAnimalAutoClaimVisitGifts = this.wildAnimalAutoClaimVisitGifts;
            data.wildAnimalFeedSkipFiveStarFood = this.wildAnimalFeedSkipFiveStarFood;
            data.wildAnimalFeedSkipRareFood = this.wildAnimalFeedSkipRareFood;
            data.wildAnimalFeedSkipEgg = this.wildAnimalFeedSkipEgg;
            data.wildAnimalFeedPreferSimpleFood = this.wildAnimalFeedPreferSimpleFood;
            data.autoLikeOwnHome = this.autoLikeOwnHome;
            data.craftDirectSendEnabled = this.craftDirectSendEnabled;
            data.interactObstacleBypassEnabled = this.interactObstacleBypassEnabled;
            data.pushSnapFixEnabled = this.pushSnapFixEnabled;
            data.pushPathClearEnabled = this.pushPathClearEnabled;
            data.pushObstacleAheadEnabled = this.pushObstacleAheadEnabled;
            data.pushOutOfRangeEnabled = this.pushOutOfRangeEnabled;
            data.interactBuildModeBypassEnabled = this.interactBuildModeBypassEnabled;
            data.petHeightLimitBypassEnabled = this.petHeightLimitBypassEnabled;
            data.persistentHudEnabled = this.persistentHudEnabled;
            data.vehicleBypassEnabled = this.vehicleBypassEnabled;
            data.warehouseBypassEnabled = this.warehouseBypassEnabled;
            data.strangerChatBypassEnabled = this.strangerChatBypassEnabled;
            data.chatForceTranslateEnabled = this.chatForceTranslateEnabled;
            data.chatTranslateForceAllLangs = this.chatTranslateForceAllLangs;
            data.blockTutorials = this.blockTutorials;
            data.partyAutoDeclineInvites = this.partyAutoDeclineInvites;
            data.partyAutoLeaveParties = this.partyAutoLeaveParties;
            data.activityAutoDeclineInvites = this.activityAutoDeclineInvites;
            data.activityAutoLeaveEvents = this.activityAutoLeaveEvents;
            data.activityRewardAutoClaim = this.activityRewardAutoClaim;
            data.activityHideEndPanel = this.activityHideEndPanel;
            // Logging tab (static flags, so no `this.`).
            data.MasterLogAuraFarm = MasterLogAuraFarm;
            data.MasterLogBirdFarm = MasterLogBirdFarm;
            data.MasterLogBirdFarmCrashTrace = MasterLogBirdFarmCrashTrace;
            data.MasterLogInsectFarm = MasterLogInsectFarm;
            data.MasterLogAutoFish = MasterLogAutoFish;
            data.MasterLogCombinedFarm = MasterLogCombinedFarm;
            data.MasterLogInstantCatch = MasterLogInstantCatch;
            data.MasterLogAutoFarm = MasterLogAutoFarm;
            data.MasterLogForagingTeleport = MasterLogForagingTeleport;
            data.MasterLogQuestAssistant = MasterLogQuestAssistant;
            data.MasterLogAutoEatRepair = MasterLogAutoEatRepair;
            data.MasterLogNpcTeleport = MasterLogNpcTeleport;
            data.MasterLogNetCook = MasterLogNetCook;
            data.MasterLogNetCookScan = MasterLogNetCookScan;
            data.MasterLogPuzzle = MasterLogPuzzle;
            data.MasterLogAutoSell = MasterLogAutoSell;
            data.MasterLogRadarIconEsp = MasterLogRadarIconEsp;
            data.MasterLogMapSpots = MasterLogMapSpots;
            data.MasterLogGatherScan = MasterLogGatherScan;
            data.MasterLogGatherHarvest = MasterLogGatherHarvest;
            data.MasterLogBubbleRadar = MasterLogBubbleRadar;
            data.MasterLogAutoBuy = MasterLogAutoBuy;
            data.MasterLogForceOpenShop = MasterLogForceOpenShop;
            data.MasterLogPetPlay = MasterLogPetPlay;
            data.MasterLogPetFeed = MasterLogPetFeed;
            data.MasterLogWildAnimalFeed = MasterLogWildAnimalFeed;
            data.MasterLogHomelandFarm = MasterLogHomelandFarm;
            data.MasterLogPadBuild = MasterLogPadBuild;
            data.MasterLogWildAnimalGift = MasterLogWildAnimalGift;
            data.MasterLogAutoIceSkating = MasterLogAutoIceSkating;
            data.MasterLogDailyQuestSubmit = MasterLogDailyQuestSubmit;
            data.MasterLogDailyClaims = MasterLogDailyClaims;
            data.MasterLogBirdPhotoSubmit = MasterLogBirdPhotoSubmit;
            data.MasterLogStrangerChat = MasterLogStrangerChat;
            data.MasterLogGameEvents = MasterLogGameEvents;
            data.MasterLogEntityEvents = MasterLogEntityEvents;
            data.MasterLogGameIcons = MasterLogGameIcons;
            data.MasterLogPersistentHud = MasterLogPersistentHud;
            data.MasterLogSandSculpture = MasterLogSandSculpture;
            data.MasterLogShowOffBypass = MasterLogShowOffBypass;
            data.MasterLogSnowSculpture = MasterLogSnowSculpture;
            data.MasterLogSnowAutoCollect = MasterLogSnowAutoCollect;
            data.MasterLogSeaCleanQte = MasterLogSeaCleanQte;
            data.MasterLogCorruptionCleanse = MasterLogCorruptionCleanse;
            data.MasterLogUnderwaterRadar = MasterLogUnderwaterRadar;
            data.MasterLogGameLod = MasterLogGameLod;
            data.MasterLogWorldStage = MasterLogWorldStage;
            data.MasterLogInputMap = MasterLogInputMap;
            data.MasterLogPartyAutoDecline = MasterLogPartyAutoDecline;
            data.MasterLogActivityAutoDecline = MasterLogActivityAutoDecline;
            data.MasterLogFpsWatchdog = MasterLogFpsWatchdog;
            data.MasterLogActionPanel = MasterLogActionPanel;
            data.MasterLogAutoLearn = MasterLogAutoLearn;
            data.MasterLogCraftAnimSkip = MasterLogCraftAnimSkip;
            data.MasterLogCraftDirectSend = MasterLogCraftDirectSend;
            data.MasterLogInteractObstacle = MasterLogInteractObstacle;
            data.MasterLogEmoteUnlock = MasterLogEmoteUnlock;
            data.MasterLogForagingAnim = MasterLogForagingAnim;
            data.MasterLogHomeLike = MasterLogHomeLike;
            data.MasterLogMusicPlayer = MasterLogMusicPlayer;
            data.MasterLogRepairThrowTrim = MasterLogRepairThrowTrim;
            data.MasterLogFurnitureAutoRepair = MasterLogFurnitureAutoRepair;
            data.MasterLogFurnitureLightRadius = MasterLogFurnitureLightRadius;
            data.MasterLogTutorialBlock = MasterLogTutorialBlock;
            data.MasterLogHomelandFarmEventDiag = MasterLogHomelandFarmEventDiag;
            // chatTranslateVerboseLog is deliberately NOT persisted — it is a diagnostic that
            // floods the log, so it always starts OFF and must be re-armed per session.
            data.autoIceSkatingEnabled = this.autoIceSkatingEnabled;
            data.autoIceSkatingMinUltimateScore = this.autoIceSkatingMinUltimateScore;
            data.pumpkinStageScore = this.pumpkinStageScore;
            data.autoIceSkatingOnlyX2Ultimate = this.autoIceSkatingOnlyX2Ultimate;
            data.autoIceSkatingLast30sUltimate = this.autoIceSkatingLast30sUltimate;
            data.autoIceSkatingPerfectMove = this.autoIceSkatingPerfectMove;
            data.autoIceSkatingPreferNewMove = this.autoIceSkatingPreferNewMove;
            data.iceSkatingChallengeEndScore = this.iceSkatingChallengeEndScore;
            data.shopBuyAllMaxPerItem = this.shopBuyAllMaxPerItem;
            data.shopBuyPicks = this.CopyShopBuyPicks();
            data.snowStartDelaySeconds = this.snowStartDelaySeconds;
            data.snowNextCycleDelaySeconds = this.snowNextCycleDelaySeconds;
            data.snowballUseLimit = this.snowballUseLimit;
            data.snowQteSuccessCount = this.snowQteSuccessCount;
            data.autoSnowCollectEnabled = this.autoSnowCollectEnabled;
            data.snowMachineScanSeconds = this.snowMachineScanSeconds;
            data.snowMachineScanRadius = this.snowMachineScanRadius;
            data.fastBubbleGenEnabled = this.fastBubbleGenEnabled;
            data.bubbleStopGenIfOtherParticipants = this.bubbleStopGenIfOtherParticipants;
            data.bubbleKeepActiveIfStarredFriendsOnly = this.bubbleKeepActiveIfStarredFriendsOnly;
            data.musicPlayerLoop = this.musicPlayerLoop;
            data.musicPlayerNetworkMode = this.musicPlayerNetworkMode;
            data.musicPlayerSourceGameRecords = this.musicPlayerSourceGameRecords;
            data.musicPlayerSelectedTrack = this.musicPlayerSelectedTrackName ?? string.Empty;
            data.bubbleBubblesPerMinute = this.bubbleBubblesPerMinute;
            data.bubbleSpawnAtPlayerEnabled = this.bubbleSpawnAtPlayerEnabled;
            data.autoBubbleCollectEnabled = this.autoBubbleCollectEnabled;
            data.autoBubbleCollectRadius = AutoBubbleCollectRadiusMeters;
            data.petFeedScanRadiusMeters = this.petFeedScanRadiusMeters;
            data.petFeedSkipRareFood = this.petFeedSkipRareFood;
            data.petFeedFoodByPet = this.SerializePetFeedFoodPrefs();
            // netCookInterval not saved anymore (COOK DELAY slider removed 2026-11-01).
            data.netCookScanRadiusMeters = this.netCookScanRadiusMeters;
            data.netCookAutoAssist = this.netCookAutoAssist;
            data.netCookAssistFriendsOnly = this.netCookAssistFriendsOnly;
            data.netCookMiniGameOnly = false; // legacy key — write false so a stale true never re-migrates
            data.netCookMoveIngredients = this.netCookMoveIngredients;
            data.netCookRememberStoves = this.netCookRememberStoves;
            data.netCookSlotManualMode = this.netCookSlotManualMode;
            data.netCookCookableOnly = this.netCookCookableOnly;
            data.netCookUnderFiveStarsOnly = this.netCookUnderFiveStarsOnly;
            data.netCookCookUntilFiveStarDish = this.netCookCookUntilFiveStarDish;
            data.netCookPreferUnderFiveIngredients = this.netCookPreferUnderFiveIngredients;
            data.netCookBatchCountInput = string.IsNullOrWhiteSpace(this.netCookBatchCountInput) ? "4" : this.netCookBatchCountInput;
            data.netCookSlotPrefs = this.SerializeNetCookSlotPrefs();
            data.netCookQualityLedger = this.SerializeNetCookQualityLedger();
            data.netCookCaptureOwnOnly = this.netCookCaptureOwnOnly;
            data.netCookCaptureRadiusOnly = this.netCookCaptureRadiusOnly;
            data.netCookUseAllIngredients = this.netCookUseAllIngredients;
            data.netCookCookQuantity = 1;
            data.homelandFarmWaterRadius = this.homelandFarmWaterRadius;
            data.homelandFarmWholePlot = this.homelandFarmWholePlot;
            data.homelandFarmAutoFertilizeEnabled = this.homelandFarmAutoFertilizeEnabled;
            data.homelandFarmPrivacyRadius = this.homelandFarmPrivacyRadius;
            data.homelandFarmAutoSyncDelaySeconds = this.homelandFarmAutoSyncDelaySeconds;
            data.autoFishScanTimeout = -1f;
            data.autoFishTeleportDelay = -1f;
            // While a fishing route is active the live range/toggles are the route's forced
            // values (200m, both on); persist the user's pre-route snapshot instead.
            data.autoFishFishShadowDetectRange = AutoFishingFarm.GetDetectRange();
            data.autoFishInstantCatchSendHz = -1f; // send rate is not persisted; always 0 at init
            data.autoFishInstantCatch = AutoFishingFarm.GetInstantCatchEnabled();
            data.autoFishAutoBaitEnabled = false;  // auto-bait toggle is not persisted; always off at start
            data.autoFishAutoBaitChoice = AutoFishingFarm.GetAutoBaitChoice();
            data.autoFishAutoBaitMax = AutoFishingFarm.GetAutoBaitMaxCount();
            data.autoFishAutoBaitNoFishSeconds = AutoFishingFarm.GetAutoBaitNoFishSeconds();
            data.autoFishSkipCatchAnim = AutoFishingFarm.GetSkipCatchAnimEnabled();
            data.autoFishSkipCastAnim = AutoFishingFarm.GetSkipCastAnimEnabled();
            data.autoFishSkipBaitAnim = AutoFishingFarm.GetSkipBaitAnimEnabled();
            data.trimBaitThrowAnimation = this.trimBaitThrowAnimation;
            data.autoFishKeepCameraAndHud = this.GetFishingCameraHudKeepEnabled();
            data.autoFishServerSide = this.GetServerSideFishingEnabled();
            data.locationsEmptyWaitSeconds = GatherLocationsFeature.EmptyWaitSeconds;
            data.locationsSettleGraceSeconds = GatherLocationsFeature.SettleGraceSeconds;
            data.locationsArriveDistanceMeters = GatherLocationsFeature.ArriveDistanceMeters;
            data.locationsWalkerEndAcceptMeters = GatherLocationsFeature.WalkerEndAcceptMeters;
            data.locationsStartNearest = GatherLocationsFeature.StartNearest;
            data.fishingRouteCustomOnly = false;
            data.autoFishReelMaxDuration = -1f;
            data.autoFishReelHoldDuration = -1f;
            data.autoFishReelPauseDuration = -1f;
            data.insectCatchCooldown = InsectNetFarm.GetCatchCooldown();
            data.insectScanRange = InsectNetFarm.GetScanRange();
            data.insectBatchSize = InsectNetFarm.GetBatchSize();
            data.insectSpawnNearPlayerEnabled = InsectNetFarm.GetSpawnNearPlayerEnabled();
            data.insectCatchPositionAheadEnabled = InsectNetFarm.GetCatchPositionAheadEnabled();
            data.insectsIgnoreAlert = this.insectsIgnoreAlert;
            data.combinedFarmEnabled = CombinedFarmFeature.GetCoordinationEnabled();
            data.combinedFarmRepairStowedTools = CombinedFarmFeature.GetRepairStowedToolsEnabled();
            data.combinedFarmPriorityOrder = CombinedFarmFeature.GetPriorityOrderKey();
            data.combinedFarmEmptySliceSeconds = CombinedFarmFeature.GetEmptySliceSeconds();
            data.combinedFarmPreemptConfirmSeconds = CombinedFarmFeature.GetPreemptConfirmSeconds();
            data.notificationsEnabled = this.notificationsEnabled;
            data.notificationPosition = this.notificationPosition;
            data.blockGameUiWhenMenuOpen = this.blockGameUiWhenMenuOpen;
            data.privacyBlockLogUploads = this.privacyBlockLogUploads;
            data.privacyBlockRoomMerges = this.privacyBlockRoomMerges;
            data.privacyBlockSpamReports = this.privacyBlockSpamReports;
            data.privacyBlockUploadCheat = this.privacyBlockUploadCheat;
            data.privacyBlockFriendVisitNotify = this.privacyBlockFriendVisitNotify;
            data.privacySteamDirectCheckout = this.privacySteamDirectCheckout;
            data.mapRevealBlockedPlayers = this.mapRevealBlockedPlayers;
            data.stealthBlockEnabled = this.stealthBlockEnabled;
            data.stealthBlockNotifyFriends = this.stealthBlockNotifyFriends;
            data.stealthBlockOwnedShortIds = new List<long>(this.stealthBlockOwnedShortIds);
            data.autoClickStartEnabled = this.autoClickStartEnabled;
            data.autoCloseAnnouncementEnabled = this.autoCloseAnnouncementEnabled;
            data.maxAutoEatAttempts = this.maxAutoEatAttempts;
            data.showStatusOverlay = this.showStatusOverlay;
            data.statusOverlayScale = this.GetStatusOverlayScale();
            data.statusOverlayPositionSet = this.statusOverlayPositionSet;
            data.statusOverlayX = this.statusOverlayX;
            data.statusOverlayY = this.statusOverlayY;
            data.statusOverlayHidden = new List<string>(this.statusOverlayHiddenLabels);
            data.hideIdEnabled = this.hideIdEnabled;
            data.customDisplayIdEnabled = this.customDisplayIdEnabled;
            data.customDisplayId = this.NormalizeCustomId(this.customDisplayId);
            data.antiAfkEnabled = this.antiAfkEnabled;
            data.mouseLookEnabled = this.mouseLookEnabled;
            data.showMouseLookCrosshair = this.showMouseLookCrosshair;
            data.antiAfkInterval = this.antiAfkInterval;
            data.autoRepairType = this.autoRepairType;
            data.autoRepairUseTarget = this.autoRepairUseTarget;
            data.autoEatFoodType = this.autoEatFoodType;
            data.autoEatCustomFoodName = this.autoEatCustomFoodName ?? "";
            data.repairTeleportBackEnabled = this.repairTeleportBackEnabled;
            data.autoRepairOnToastEnabled = this.autoRepairOnToastEnabled;
            data.autoRepairNoAnimationEnabled = this.autoRepairNoAnimationEnabled;
            data.autoRepairThrowAtFeetEnabled = this.autoRepairThrowAtFeetEnabled;
            data.autoRepairThrowOffsetX = this.autoRepairThrowOffsetX;
            data.autoRepairThrowOffsetY = this.autoRepairThrowOffsetY;
            data.autoRepairThrowOffsetZ = this.autoRepairThrowOffsetZ;
            data.trimRepairThrowAnimation = this.trimRepairThrowAnimation;
            data.repairThrowPathTrimMigrated = true;
            data.autoEatOnToastEnabled = this.autoEatOnToastEnabled;
            data.autoEatAutoTriggerEnabled = this.autoEatAutoTriggerEnabled;
            data.autoEatNoAnimationEnabled = this.autoEatNoAnimationEnabled;
            data.autoEatSkipLastPortionEnabled = this.autoEatSkipLastPortionEnabled;
            data.autoRepairTriggerPercent = this.autoRepairTriggerPercent;
            data.autoEatTriggerPercent = this.autoEatTriggerPercent;
            data.autoSellEnabled = this.autoSellEnabled;
            data.autoSellItemKey = this.autoSellItemKey ?? "";
            data.autoSellMaxPerStack = this.autoSellMaxPerStack;
            data.autoSellReserveCount = this.autoSellReserveCount;
            data.autoSellAllMatchingStacks = this.autoSellAllMatchingStacks;
            data.autoSellFullStack = this.autoSellFullStack;
            data.dailyQuestSubmitSkipFiveStar = this.dailyQuestSubmitSkipFiveStar;
            data.dailyQuestSubmitSkipFurniture = this.dailyQuestSubmitSkipFurniture;
            data.dailyClaimsAutoClaimEnabled = this.dailyClaimsAutoClaimEnabled;
            data.autoSellMatchFamily = this.autoSellMatchFamily;
            data.autoSellHideBagItems = this.autoSellHideBagItems;
            data.autoSellSelectedStaticId = this.autoSellSelectedStaticId;
            data.autoSellSelectedStar = this.autoSellSelectedStar;
            data.autoSellSelectInsects = this.autoSellSelectInsects;
            data.autoSellSelectFish = this.autoSellSelectFish;
            data.autoSellSelectBirds = this.autoSellSelectBirds;
            data.autoSellSelectFood = this.autoSellSelectFood;
            data.autoSellStarMax = this.autoSellStarMax;
            data.autoSellInterval = this.autoSellInterval;
            data.autoSellScanSource = this.autoSellScanSource;
            data.autoSellFestivalTokensEnabled = this.autoSellFestivalTokensEnabled;
        }

        private void ApplyResortAutoConfirmConfig(UnifiedConfigData config)
        {
            if (config == null)
            {
                return;
            }

            this.resortAutoConfirmPlacedEnabled = config.resortAutoConfirmPlacedEnabled;
            this.resortAutoConfirmLandEnabled = config.resortAutoConfirmLandEnabled;
            this.resortAutoRepairEnabled = config.resortAutoRepairEnabled;
            this.resortAutoRepairGuestEnabled = config.resortAutoRepairGuestEnabled;
            this.resortAutoRepairTriggerPercent = Mathf.Clamp(config.resortAutoRepairTriggerPercent, 0, 100);
            this.simulationShopPriceSortEnabled = config.simulationShopPriceSortEnabled;
            simulationShopPriceSortActive = this.simulationShopPriceSortEnabled && simulationShopPriceSortDetour != null;
            try
            {
                string path = this.GetConfigPath();
                if (!File.Exists(path))
                {
                    return;
                }

                string xml = File.ReadAllText(path);
                if (xml.IndexOf("resortAutoConfirmPlacedEnabled", StringComparison.Ordinal) < 0)
                {
                    this.resortAutoConfirmPlacedEnabled = true;
                }

                if (xml.IndexOf("resortAutoConfirmLandEnabled", StringComparison.Ordinal) < 0)
                {
                    this.resortAutoConfirmLandEnabled = true;
                }

                if (xml.IndexOf("resortAutoRepairEnabled", StringComparison.Ordinal) < 0)
                {
                    this.resortAutoRepairEnabled = true;
                }

                if (xml.IndexOf("resortAutoRepairGuestEnabled", StringComparison.Ordinal) < 0)
                {
                    this.resortAutoRepairGuestEnabled = false;
                }

                if (xml.IndexOf("resortAutoRepairTriggerPercent", StringComparison.Ordinal) < 0)
                {
                    this.resortAutoRepairTriggerPercent = 0;
                }

                if (xml.IndexOf("simulationShopPriceSortEnabled", StringComparison.Ordinal) < 0)
                {
                    this.simulationShopPriceSortEnabled = false;
                }
            }
            catch
            {
            }
        }

        private void ApplyKeybindConfig(KeybindConfigData data)
        {
            if (data == null) return;
            this.keyToggleMenu = (KeyCode)data.keyToggleMenu;
            this.darwinMenuHotkeyMigrated = data.darwinMenuHotkeyMigrated;
            this.keyToggleRadar = (KeyCode)data.keyToggleRadar;
            this.keyActionPanel = (KeyCode)data.keyActionPanel;
            this.keyAuraFarm = (KeyCode)data.keyAuraFarm;
            this.keyWaterWeedRadius = (KeyCode)data.keyWaterWeedRadius;
            this.keyForceWaterFlowers = (KeyCode)data.keyForceWaterFlowers;
            this.keyAutoFish = (KeyCode)data.keyAutoFish;
            this.keyAutoFishingTeleport = (KeyCode)data.keyAutoFishingTeleport;
            this.keyAutoFishShadowNet = (KeyCode)data.keyAutoFishShadowNet;
            this.keyBypassUI = (KeyCode)data.keyBypassUI;
            this.keyDisableAll = (KeyCode)data.keyDisableAll;
            this.keyInspectPlayer = (KeyCode)data.keyInspectPlayer;
            this.keyInspectMove = (KeyCode)data.keyInspectMove;
            this.keyAutoRepair = (KeyCode)data.keyAutoRepair;
            this.keyQuestWalk = (KeyCode)data.keyQuestWalk;
            this.keyAutoJoinFriend = (KeyCode)data.keyAutoJoinFriend;
            this.keyJoinPublic = (KeyCode)data.keyJoinPublic;
            this.keyJoinMyTown = (KeyCode)data.keyJoinMyTown;
            this.keyNoclip = (KeyCode)data.keyNoclip;
            this.keyCameraToggle = (KeyCode)data.keyCameraToggle;
            this.keyAutoIceSkating = (KeyCode)data.keyAutoIceSkating;
            this.keyAutoEat = (KeyCode)data.keyAutoEat;
            this.keyUseBait = (KeyCode)data.keyUseBait;
            this.keyUseAttractor = (KeyCode)data.keyUseAttractor;
            this.keyAntiAfk = (KeyCode)data.keyAntiAfk;
            this.keyBypassOverlap = (KeyCode)data.keyBypassOverlap;
            this.keyBirdVacuum = (KeyCode)data.keyBirdVacuum;
            this.autoSnowHotkey = (KeyCode)data.keyAutoSnow;
            this.autoSandHotkey = (KeyCode)data.keyAutoSand;
            this.sandModelTieCursor = data.sandModelTieCursor ?? string.Empty;
            this.autoPumpkinHotkey = (KeyCode)data.keyAutoPumpkin;
            this.autoFurnitureRepairHotkey = (KeyCode)data.keyAutoFurnitureRepair;
            this.autoFurnitureRepairEnabled = data.autoFurnitureRepairEnabled;
            this.seaCleanQteHotkey = (KeyCode)data.keySeaCleanQte;
            this.keyEquipSeaCleaner = (KeyCode)data.keyEquipSeaCleaner;
            this.seaCleanAutoRadius = data.seaCleanAutoRadius <= 0f
                ? SeaCleanAutoRadiusDefault
                : Mathf.Clamp(data.seaCleanAutoRadius, SeaCleanAutoRadiusMin, SeaCleanAutoRadiusMax);
            this.seaCleanCleanNoDelay = data.seaCleanCleanNoDelay;
            this.cleanupBossAutoEnabled = data.cleanupBossAutoEnabled;
            this.cleanupNoBounceEnabled = data.cleanupNoBounceEnabled;
            this.autoCleanseCorruptedEnabled = data.autoCleanseCorruptedEnabled;
            this.hideSeaCleanBannerEnabled = data.hideSeaCleanBannerEnabled;
            this.disableOobTeleportEnabled = data.disableOobTeleportEnabled;
            this.noclipSyncPositionEnabled = data.noclipSyncPositionEnabled;
            this.instantTeleportEnabled = data.instantTeleportEnabled;
            this.instantTeleportWaitFieldLoaded = data.instantTeleportWaitFieldLoaded;
            this.useGameTeleport = data.useGameTeleport;
            this.interpolateTeleportJumps = data.interpolateTeleportJumps;
            this.interpolateTeleportJumpMeters = data.interpolateTeleportJumpMeters <= 0f
                ? 15f
                : Mathf.Clamp(data.interpolateTeleportJumpMeters, 1f, 45f);
            this.interpolateTeleportJumpDelay = data.interpolateTeleportJumpDelay <= 0f
                ? 0.5f
                : Mathf.Clamp(data.interpolateTeleportJumpDelay, 0.1f, 5f);
            this.swimSprintTweakEnabled = data.swimSprintTweakEnabled;
            this.swimSprintDurationSeconds = data.swimSprintDurationSeconds <= 0f
                ? SwimSprintDurationDefault
                : Mathf.Clamp(data.swimSprintDurationSeconds, SwimSprintDurationMin, SwimSprintDurationMax);
            this.swimSprintCooldownSeconds = Mathf.Clamp(data.swimSprintCooldownSeconds, SwimSprintCooldownMin, SwimSprintCooldownMax);
            this.swimSprintVerticalGuardEnabled = data.swimSprintVerticalGuardEnabled;
            // 0/absent (pre-feature configs) falls back to the game default rather than clamping up
            // to the minimum — a stored 0 means "never edited", not "0.2 m jump".
            this.jumpTuningEnabled = data.jumpTuningEnabled;
            this.jumpTuningHoldHeight = data.jumpTuningHoldHeight <= 0f
                ? JumpTuningHoldHeightDefault
                : Mathf.Clamp(data.jumpTuningHoldHeight, JumpTuningHeightMin, JumpTuningHeightMax);
            this.jumpTuningTapHeight = data.jumpTuningTapHeight <= 0f
                ? JumpTuningTapHeightDefault
                : Mathf.Clamp(data.jumpTuningTapHeight, JumpTuningHeightMin, JumpTuningHeightMax);
            this.jumpTuningGravity = data.jumpTuningGravity <= 0f
                ? JumpTuningGravityDefault
                : Mathf.Clamp(data.jumpTuningGravity, JumpTuningGravityMin, JumpTuningGravityMax);
            this.jumpTuningFallSpeedLimit = data.jumpTuningFallSpeedLimit <= 0f
                ? JumpTuningFallLimitDefault
                : Mathf.Clamp(data.jumpTuningFallSpeedLimit, JumpTuningFallLimitMin, JumpTuningFallLimitMax);
            this.LoadGameUiTimingsFromConfig(data);
            this.LoadMiniMapZoomFromConfig(data);
            this.keyGameSpeed1x = (KeyCode)data.keyGameSpeed1x;
            this.keyGameSpeed2x = (KeyCode)data.keyGameSpeed2x;
            this.keyGameSpeed5x = (KeyCode)data.keyGameSpeed5x;
            this.keyGameSpeed10x = (KeyCode)data.keyGameSpeed10x;
            this.keyEquipAxe = (KeyCode)data.keyEquipAxe;
            this.keyEquipNet = (KeyCode)data.keyEquipNet;
            this.keyEquipRod = (KeyCode)data.keyEquipRod;
            this.keyEquipSprinkler = (KeyCode)data.keyEquipSprinkler;
            this.keyEquipBirdScanner = (KeyCode)data.keyEquipBirdScanner;
            this.keyEquipPad = (KeyCode)data.keyEquipPad;
            this.keyAutoInsectFarm = (KeyCode)data.keyAutoInsectFarm;
            this.keyAutoBirdFarm = (KeyCode)data.keyAutoBirdFarm;
            this.keyMassCook = (KeyCode)data.keyMassCook;
            this.keyAutoPuzzle = (KeyCode)data.keyAutoPuzzle;
            this.keyAutoCatPlay = (KeyCode)data.keyAutoCatPlay;
            this.keyAutoDogTrain = (KeyCode)data.keyAutoDogTrain;
            this.keyAutoPetWash = (KeyCode)data.keyAutoPetWash;
            this.keyFeedAllCats = (KeyCode)data.keyFeedAllCats;
            this.keyFeedAllDogs = (KeyCode)data.keyFeedAllDogs;
            this.keySpawnBubble = (KeyCode)data.keySpawnBubble;
            this.keyFurnitureLightsOn = (KeyCode)data.keyFurnitureLightsOn;
            this.keyFurnitureLightsOff = (KeyCode)data.keyFurnitureLightsOff;
            this.noclipSpeed = data.noclipSpeed;
            this.areaLoadDelay = data.areaLoadDelay;
            this.auraCollectWaitTimeout = Mathf.Clamp(
                data.auraCollectWaitTimeout > 0f ? data.auraCollectWaitTimeout : 12f,
                4f,
                30f);
            this.foragingTeleportDelaySeconds = Mathf.Clamp(data.foragingTeleportDelaySeconds, 0f, 10f);
            this.stealthForagingEnabled = data.stealthForagingEnabled;
            this.farmWalkToNodeEnabled = data.farmWalkToNodeEnabled;
            this.farmWalkTrackCompareEnabled = data.farmWalkTrackCompareEnabled;
            this.farmWalkToAreaEnabled = data.farmWalkToAreaEnabled;
            this.farmWalkRepathHoldNearCorner = data.farmWalkRepathHoldNearCorner;
            this.farmWalkKeepFinalNode = data.farmWalkKeepFinalNode;
            this.farmWalkUseVehicleEnabled = data.farmWalkUseVehicleEnabled;
            this.farmWalkVehicleFixEnabled = data.farmWalkVehicleFixEnabled;
            // Absent from a pre-existing Config.xml = the field's -1 initializer; fall back to the
            // default instead of the floor. 0 is a legal value (floor = 0).
            this.farmWalkVehicleMinDistance = data.farmWalkVehicleMinDistance < 0f
                ? 50f
                : Mathf.Clamp(data.farmWalkVehicleMinDistance,
                    FarmWalkVehicleMinDistanceFloor, FarmWalkVehicleMinDistanceCeiling);
            // 0 is legal (never get out for proximity). Absent = the field's -1 initializer.
            this.farmWalkVehicleDismountDistance = data.farmWalkVehicleDismountDistance < 0f
                ? 10f
                : Mathf.Clamp(data.farmWalkVehicleDismountDistance,
                    FarmWalkVehicleDismountFloor, FarmWalkVehicleDismountCeiling);

            // 0 is a legal value for the delay too: absent = the field's -1 initializer.
            this.farmWalkVehicleDelaySeconds = data.farmWalkVehicleDelaySeconds < 0f
                ? 0f
                : Mathf.Clamp(data.farmWalkVehicleDelaySeconds, FarmWalkVehicleDelayFloor, FarmWalkVehicleDelayCeiling);

            // 0 is a legal value for this one, so absence is a NEGATIVE sentinel (the field's own
            // initializer), not zero.
            this.farmWalkCornerReachFoot = data.farmWalkCornerReachFoot < 0f
                ? FarmWalkCornerReachDefault
                : Mathf.Clamp(data.farmWalkCornerReachFoot, FarmWalkCornerReachFloor, FarmWalkCornerReachCeiling);
            this.farmWalkCornerReachVehicle = data.farmWalkCornerReachVehicle < 0f
                ? FarmWalkCornerReachDefault
                : Mathf.Clamp(data.farmWalkCornerReachVehicle, FarmWalkCornerReachFloor, FarmWalkCornerReachCeiling);
            this.farmWalkCornerReachSwim = data.farmWalkCornerReachSwim < 0f
                ? FarmWalkCornerReachDefault
                : Mathf.Clamp(data.farmWalkCornerReachSwim, FarmWalkCornerReachFloor, FarmWalkCornerReachCeiling);
            // Belt and braces for a hand-edited Config.xml: the two modes cannot both be on.
            if (this.farmWalkToNodeEnabled && this.stealthForagingEnabled)
            {
                this.stealthForagingEnabled = false;
            }
            this.resourceAutoRepairPauseSeconds = data.resourceAutoRepairPauseSeconds;
            this.gameSpeed = data.gameSpeed;
            this.fpsBypassEnabled = data.fpsBypassEnabled;
            this.fpsBypassTarget = Mathf.Clamp(data.fpsBypassTarget <= 0 ? 144 : data.fpsBypassTarget, 30, 360);
            this.fpsWatchdogEnabled = !data.fpsWatchdogDisabled; // inverted on purpose — see ConfigTypes
            this.fpsWatchdogHitchMs = Mathf.Clamp(data.fpsWatchdogHitchMs <= 0 ? 120 : data.fpsWatchdogHitchMs, 40, 1000);
            this.fpsWatchdogLowFps = Mathf.Clamp(data.fpsWatchdogLowFps <= 0 ? 30 : data.fpsWatchdogLowFps, 10, 120);
            this.lodOverrideMode = Mathf.Clamp(data.lodOverrideMode, 0, 3);
            this.lodCustomBias = Mathf.Clamp(data.lodCustomBias <= 0f ? 1f : data.lodCustomBias, 0.25f, 16f);
            this.lodCustomMaxLevel = Mathf.Clamp(data.lodCustomMaxLevel, 0, 4);
            this.SyncLodOverrideAfterConfigLoad();
            this.gameLodFurnitureEnabled = data.gameLodFurnitureEnabled;
            this.gameLodFurnitureMaxObjects = data.gameLodFurnitureMaxObjects;
            this.gameLodFurnitureDistance = data.gameLodFurnitureDistance;
            this.gameLodFurnitureOwnHomeDistance = data.gameLodFurnitureOwnHomeDistance;
            this.gameLodFurnitureMeshDistance = data.gameLodFurnitureMeshDistance;
            this.gameLodBrgBiasEnabled = data.gameLodBrgBiasEnabled;
            this.gameLodBrgBias = data.gameLodBrgBias;
            this.gameLodVegetationEnabled = data.gameLodVegetationEnabled;
            this.gameLodVegetationPref = data.gameLodVegetationPref;
            this.gameLodVegetationMult = data.gameLodVegetationMult;
            this.gameLodVegetationBaselinePref = data.gameLodVegetationBaselinePref;
            this.gameLodVegetationTargetPref = data.gameLodVegetationTargetPref;
            this.gameLodVegetationApplyDuringLoad = data.gameLodVegetationApplyDuringLoad;
            this.gameLodSignificanceOffEnabled = data.gameLodSignificanceOffEnabled;
            this.gameLodNineCellEnabled = data.gameLodNineCellEnabled;
            this.gameLodNineCellMult = data.gameLodNineCellMult;
            this.gameLodShadowEnabled = data.gameLodShadowEnabled;
            this.gameLodShadowDistance = data.gameLodShadowDistance;
            this.gameLodTextureBudgetEnabled = data.gameLodTextureBudgetEnabled;
            this.gameLodTextureBudgetMb = data.gameLodTextureBudgetMb;
            this.gameLodBrgRebuildEnabled = data.gameLodBrgRebuildEnabled;
            this.gameLodHlodEnabled = data.gameLodHlodEnabled;
            this.gameLodHlodMult = data.gameLodHlodMult;
            this.gameLodXdLodEnabled = data.gameLodXdLodEnabled;
            this.SyncGameLodAfterConfigLoad();
            this.ugcCacheRaiseLimitEnabled = data.ugcCacheRaiseLimitEnabled;
            this.ugcCacheTargetCapacity = data.ugcCacheTargetCapacity;
            this.SyncUgcCacheAfterConfigLoad();
            this.customCameraFOVEnabled = data.customCameraFOVEnabled;
            this.cameraFOV = data.cameraFOV;
            this.hideJumpButtonEnabled = data.hideJumpButtonEnabled;
            this.noCollisionPlayerEnabled = data.noCollisionPlayerEnabled;
            this.noCollisionVehicleEnabled = data.noCollisionVehicleEnabled;
            this.bunnyHopEnabled = data.bunnyHopEnabled;
            this.analogMoveBridgeEnabled = data.analogMoveBridgeEnabled;
            this.skipShowOffAnimations = data.skipShowOffAnimations;
            this.quietCongratsPopups = data.quietCongratsPopups;
            this.quietBpPayRewardPopup = data.quietBpPayRewardPopup;
            this.quietPetPhotoResultPopup = data.quietPetPhotoResultPopup;
            this.quietAnimalCardPopups = data.quietAnimalCardPopups;
            this.hideModUiInPhotos = data.hideModUiInPhotos;
            this.hideModEspInPhotos = data.hideModEspInPhotos;
            this.emoteUnlockEnabled = data.emoteUnlockEnabled;
            this.paintStyleUnlockEnabled = data.paintStyleUnlockEnabled;
            this.freePlaceRotateUnlockEnabled = data.freePlaceRotateUnlockEnabled;
            this.furnitureDyePickerEnabled = data.furnitureDyePickerEnabled;
            this.friendInteractUnlockEnabled = data.friendInteractUnlockEnabled;
            this.foragingAnimEnabled = data.foragingAnimEnabled;
            this.farmNoRegrowthWait = data.farmNoRegrowthWait;
            this.skipCraftDyeAnimations = data.skipCraftDyeAnimations;
            this.autoLearnRecipes = data.autoLearnRecipes;
            this.uiInputAutoFocus = data.uiInputAutoFocus;
            this.wildAnimalAutoClaimVisitGifts = data.wildAnimalAutoClaimVisitGifts;
            this.wildAnimalFeedSkipFiveStarFood = data.wildAnimalFeedSkipFiveStarFood;
            this.wildAnimalFeedSkipRareFood = data.wildAnimalFeedSkipRareFood;
            this.wildAnimalFeedSkipEgg = data.wildAnimalFeedSkipEgg;
            this.wildAnimalFeedPreferSimpleFood = data.wildAnimalFeedPreferSimpleFood;
            this.autoLikeOwnHome = data.autoLikeOwnHome;
            this.craftDirectSendEnabled = data.craftDirectSendEnabled;
            this.interactObstacleBypassEnabled = data.interactObstacleBypassEnabled;
            this.pushSnapFixEnabled = data.pushSnapFixEnabled;
            this.pushPathClearEnabled = data.pushPathClearEnabled;
            this.pushObstacleAheadEnabled = data.pushObstacleAheadEnabled;
            this.pushOutOfRangeEnabled = data.pushOutOfRangeEnabled;
            this.interactBuildModeBypassEnabled = data.interactBuildModeBypassEnabled;
            this.petHeightLimitBypassEnabled = data.petHeightLimitBypassEnabled;
            this.persistentHudEnabled = data.persistentHudEnabled;
            // Plain assignment is enough: ApplyKeybindConfig only ever runs once, from LoadKeybinds
            // at startup (HeartopiaComplete.cs:533), so every retry/latch field is still at its
            // freshly-constructed value and the per-feature OnUpdate gates pick the flags up from
            // there. The install work itself is deferred to the world-ready gate.
            this.vehicleBypassEnabled = data.vehicleBypassEnabled;
            this.warehouseBypassEnabled = data.warehouseBypassEnabled;
            this.strangerChatBypassEnabled = data.strangerChatBypassEnabled;
            this.chatForceTranslateEnabled = data.chatForceTranslateEnabled;
            this.chatTranslateForceAllLangs = data.chatTranslateForceAllLangs;
            this.blockTutorials = data.blockTutorials;
            this.partyAutoDeclineInvites = data.partyAutoDeclineInvites;
            this.partyAutoLeaveParties = data.partyAutoLeaveParties;
            this.activityAutoDeclineInvites = data.activityAutoDeclineInvites;
            this.activityAutoLeaveEvents = data.activityAutoLeaveEvents;
            this.activityRewardAutoClaim = data.activityRewardAutoClaim;
            this.activityHideEndPanel = data.activityHideEndPanel;
            // Logging tab. A config written before these existed has them absent -> false, which is
            // now also the compiled default, so old and new configs agree.
            MasterLogAuraFarm = data.MasterLogAuraFarm;
            MasterLogBirdFarm = data.MasterLogBirdFarm;
            MasterLogBirdFarmCrashTrace = data.MasterLogBirdFarmCrashTrace;
            MasterLogInsectFarm = data.MasterLogInsectFarm;
            MasterLogAutoFish = data.MasterLogAutoFish;
            MasterLogCombinedFarm = data.MasterLogCombinedFarm;
            MasterLogInstantCatch = data.MasterLogInstantCatch;
            MasterLogAutoFarm = data.MasterLogAutoFarm;
            MasterLogForagingTeleport = data.MasterLogForagingTeleport;
            MasterLogQuestAssistant = data.MasterLogQuestAssistant;
            MasterLogAutoEatRepair = data.MasterLogAutoEatRepair;
            MasterLogNpcTeleport = data.MasterLogNpcTeleport;
            MasterLogNetCook = data.MasterLogNetCook;
            MasterLogNetCookScan = data.MasterLogNetCookScan;
            MasterLogPuzzle = data.MasterLogPuzzle;
            MasterLogAutoSell = data.MasterLogAutoSell;
            MasterLogRadarIconEsp = data.MasterLogRadarIconEsp;
            MasterLogMapSpots = data.MasterLogMapSpots;
            MasterLogGatherScan = data.MasterLogGatherScan;
            MasterLogGatherHarvest = data.MasterLogGatherHarvest;
            MasterLogBubbleRadar = data.MasterLogBubbleRadar;
            MasterLogAutoBuy = data.MasterLogAutoBuy;
            MasterLogForceOpenShop = data.MasterLogForceOpenShop;
            MasterLogPetPlay = data.MasterLogPetPlay;
            MasterLogPetFeed = data.MasterLogPetFeed;
            MasterLogWildAnimalFeed = data.MasterLogWildAnimalFeed;
            MasterLogHomelandFarm = data.MasterLogHomelandFarm;
            MasterLogPadBuild = data.MasterLogPadBuild;
            MasterLogWildAnimalGift = data.MasterLogWildAnimalGift;
            MasterLogAutoIceSkating = data.MasterLogAutoIceSkating;
            MasterLogDailyQuestSubmit = data.MasterLogDailyQuestSubmit;
            MasterLogDailyClaims = data.MasterLogDailyClaims;
            MasterLogBirdPhotoSubmit = data.MasterLogBirdPhotoSubmit;
            MasterLogStrangerChat = data.MasterLogStrangerChat;
            MasterLogGameEvents = data.MasterLogGameEvents;
            MasterLogEntityEvents = data.MasterLogEntityEvents;
            MasterLogGameIcons = data.MasterLogGameIcons;
            MasterLogPersistentHud = data.MasterLogPersistentHud;
            MasterLogSandSculpture = data.MasterLogSandSculpture;
            MasterLogShowOffBypass = data.MasterLogShowOffBypass;
            MasterLogSnowSculpture = data.MasterLogSnowSculpture;
            MasterLogSnowAutoCollect = data.MasterLogSnowAutoCollect;
            MasterLogSeaCleanQte = data.MasterLogSeaCleanQte;
            MasterLogCorruptionCleanse = data.MasterLogCorruptionCleanse;
            MasterLogUnderwaterRadar = data.MasterLogUnderwaterRadar;
            MasterLogGameLod = data.MasterLogGameLod;
            MasterLogWorldStage = data.MasterLogWorldStage;
            MasterLogInputMap = data.MasterLogInputMap;
            MasterLogPartyAutoDecline = data.MasterLogPartyAutoDecline;
            MasterLogActivityAutoDecline = data.MasterLogActivityAutoDecline;
            MasterLogFpsWatchdog = data.MasterLogFpsWatchdog;
            MasterLogActionPanel = data.MasterLogActionPanel;
            MasterLogAutoLearn = data.MasterLogAutoLearn;
            MasterLogCraftAnimSkip = data.MasterLogCraftAnimSkip;
            MasterLogCraftDirectSend = data.MasterLogCraftDirectSend;
            MasterLogInteractObstacle = data.MasterLogInteractObstacle;
            MasterLogEmoteUnlock = data.MasterLogEmoteUnlock;
            MasterLogForagingAnim = data.MasterLogForagingAnim;
            MasterLogHomeLike = data.MasterLogHomeLike;
            MasterLogMusicPlayer = data.MasterLogMusicPlayer;
            MasterLogRepairThrowTrim = data.MasterLogRepairThrowTrim;
            MasterLogFurnitureAutoRepair = data.MasterLogFurnitureAutoRepair;
            MasterLogFurnitureLightRadius = data.MasterLogFurnitureLightRadius;
            MasterLogTutorialBlock = data.MasterLogTutorialBlock;
            MasterLogHomelandFarmEventDiag = data.MasterLogHomelandFarmEventDiag;
            this.chatTranslateVerboseLog = false; // session-only diagnostic; never restored from config
            this.autoIceSkatingEnabled = data.autoIceSkatingEnabled;
            this.autoIceSkatingMinUltimateScore = Mathf.Clamp(data.autoIceSkatingMinUltimateScore, 0, AutoIceSkatingMinUltimateScoreSliderMax);
            this.pumpkinStageScore = Mathf.Clamp(data.pumpkinStageScore, 0, PumpkinPerfectScore);
            this.autoIceSkatingOnlyX2Ultimate = data.autoIceSkatingOnlyX2Ultimate;
            this.autoIceSkatingLast30sUltimate = data.autoIceSkatingLast30sUltimate;
            this.autoIceSkatingPerfectMove = data.autoIceSkatingPerfectMove;
            this.autoIceSkatingPreferNewMove = data.autoIceSkatingPreferNewMove;
            this.iceSkatingChallengeEndScore = Mathf.Clamp(
                data.iceSkatingChallengeEndScore > 0 ? data.iceSkatingChallengeEndScore : 1500,
                0,
                999999);
            this.shopBuyAllMaxPerItem = Mathf.Clamp(
                data.shopBuyAllMaxPerItem > 0 ? data.shopBuyAllMaxPerItem : 200,
                1,
                999999);
            this.ReplaceShopBuyPicks(data.shopBuyPicks);
            // Plain clamps (no >0 fallback): 0 is a legal user value for all three; configs saved
            // before these fields existed get the ConfigData initializers (0.3 / 0.5 / 0).
            this.snowStartDelaySeconds = Mathf.Clamp(data.snowStartDelaySeconds, SnowStartDelayMin, SnowStartDelayMax);
            this.snowNextCycleDelaySeconds = Mathf.Clamp(data.snowNextCycleDelaySeconds, SnowNextCycleDelayMin, SnowNextCycleDelayMax);
            this.snowballUseLimit = Mathf.Max(0, data.snowballUseLimit);
            this.snowQteSuccessCount = Mathf.Clamp(data.snowQteSuccessCount, SnowQteSuccessMin, SnowQteSuccessMax);
            // Auto collect snowballs: the toggle is persisted (unlike Auto Snow Sculpture), and the
            // two knobs are clamped to the same ranges the menu sliders use. A config saved before
            // these fields existed gets the ConfigData initializers (false / 2f / 30f).
            this.autoSnowCollectEnabled = data.autoSnowCollectEnabled;
            this.snowMachineScanSeconds = Mathf.Clamp(data.snowMachineScanSeconds, SnowMachineScanMin, SnowMachineScanMax);
            this.snowMachineScanRadius = Mathf.Clamp(data.snowMachineScanRadius, SnowMachineRadiusMin, SnowMachineRadiusMax);
            this.fastBubbleGenEnabled = data.fastBubbleGenEnabled;
            this.bubbleStopGenIfOtherParticipants = data.bubbleStopGenIfOtherParticipants;
            this.bubbleKeepActiveIfStarredFriendsOnly = data.bubbleKeepActiveIfStarredFriendsOnly;
            this.musicPlayerLoop = data.musicPlayerLoop;
            this.musicPlayerNetworkMode = data.musicPlayerNetworkMode;
            this.musicPlayerSourceGameRecords = data.musicPlayerSourceGameRecords;
            this.musicPlayerSelectedTrackName = data.musicPlayerSelectedTrack ?? string.Empty;
            this.bubbleBubblesPerMinute = Mathf.Clamp(data.bubbleBubblesPerMinute, 0f, 100f);
            this.bubbleSpawnAtPlayerEnabled = data.bubbleSpawnAtPlayerEnabled;
            this.autoBubbleCollectEnabled = data.autoBubbleCollectEnabled;
            // autoBubbleCollectRadius is fixed at AutoBubbleCollectRadiusMeters. The saved element is ignored.
            this.petFeedScanRadiusMeters = Mathf.Clamp(data.petFeedScanRadiusMeters > 0f ? data.petFeedScanRadiusMeters : PetFeedDefaultScanRadiusMeters, PetFeedMinScanRadiusMeters, PetFeedMaxScanRadiusMeters);
            this.petFeedSkipRareFood = data.petFeedSkipRareFood;
            this.DeserializePetFeedFoodPrefs(data.petFeedFoodByPet);
            // netCookInterval key is ignored on load (COOK DELAY slider removed 2026-11-01).
            this.netCookScanRadiusMeters = Mathf.Clamp(data.netCookScanRadiusMeters > 0f ? data.netCookScanRadiusMeters : NetCookDefaultScanRadiusMeters, NetCookMinScanRadiusMeters, NetCookMaxScanRadiusMeters);
            this.netCookAutoAssist = data.netCookAutoAssist || data.netCookMiniGameOnly; // legacy key migrates in
            this.netCookAssistFriendsOnly = data.netCookAssistFriendsOnly; // missing element keeps the ConfigTypes default (true)
            this.netCookMoveIngredients = data.netCookMoveIngredients;
            this.netCookRememberStoves = data.netCookRememberStoves;
            this.netCookSlotManualMode = data.netCookSlotManualMode;
            this.netCookCookableOnly = data.netCookCookableOnly;
            this.netCookUnderFiveStarsOnly = data.netCookUnderFiveStarsOnly;
            this.netCookCookUntilFiveStarDish = data.netCookCookUntilFiveStarDish;
            this.netCookPreferUnderFiveIngredients = data.netCookPreferUnderFiveIngredients;
            this.netCookBatchCountInput = data.netCookBatchCountInput;
            this.SyncNetCookBatchCountFromInput(); // normalizes and defaults "4" for a legacy Config.xml with no key
            this.DeserializeNetCookSlotPrefs(data.netCookSlotPrefs);
            this.DeserializeNetCookQualityLedger(data.netCookQualityLedger);
            this.netCookCaptureOwnOnly = data.netCookCaptureOwnOnly;
            this.netCookCaptureRadiusOnly = data.netCookCaptureRadiusOnly;
            this.netCookUseAllIngredients = data.netCookUseAllIngredients;
            this.ResetNetCookDishLimitToDefault();
            this.homelandFarmWaterRadius = Mathf.Clamp(data.homelandFarmWaterRadius > 0f ? data.homelandFarmWaterRadius : HomelandFarmDefaultWaterRadius, HomelandFarmMinWaterRadius, HomelandFarmMaxWaterRadius);
            this.homelandFarmWholePlot = data.homelandFarmWholePlot;
            this.homelandFarmAutoFertilizeEnabled = data.homelandFarmAutoFertilizeEnabled;
            this.homelandFarmPrivacyRadius = Mathf.Clamp(data.homelandFarmPrivacyRadius, HomelandFarmPrivacyMinRadius, HomelandFarmPrivacyMaxRadius);
            this.homelandFarmAutoSyncDelaySeconds = HomelandFarmAutoWave.ClampSyncDelaySeconds(
                data.homelandFarmAutoSyncDelaySeconds);
            this.saved_autoFishScanTimeout = data.autoFishScanTimeout;
            this.saved_autoFishTeleportDelay = data.autoFishTeleportDelay;
            this.saved_autoFishFishShadowDetectRange = data.autoFishFishShadowDetectRange;
            this.saved_autoFishReelMaxDuration = data.autoFishReelMaxDuration;
            this.saved_autoFishReelHoldDuration = data.autoFishReelHoldDuration;
            this.saved_autoFishReelPauseDuration = data.autoFishReelPauseDuration;
            if (data.insectCatchCooldown > 0f)
            {
                InsectNetFarm.SetCatchCooldown(data.insectCatchCooldown);
            }
            if (data.insectScanRange > 0f)
            {
                // Migration (2026-08-23): the scan-range ceiling dropped 100 -> 12 m, so a config
                // written by an older build can carry a value the slider can no longer produce.
                // SetScanRange clamps it anyway (that is what migrates the value); this only
                // reports the adjustment, and the clamped number is written back on the next save.
                // The legacy line parser below rides on the same setter clamp.
                float migratedInsectScanRange = Mathf.Clamp(data.insectScanRange, InsectNetFarm.ScanRangeMin, InsectNetFarm.ScanRangeMax);
                if (migratedInsectScanRange != data.insectScanRange)
                {
                    ModLogger.Msg($"[Config] Migrated insectScanRange {data.insectScanRange:F1} -> {migratedInsectScanRange:F1} (allowed range {InsectNetFarm.ScanRangeMin:F0}-{InsectNetFarm.ScanRangeMax:F0} m).");
                }
                InsectNetFarm.SetScanRange(migratedInsectScanRange);
            }
            if (data.autoFishFishShadowDetectRange > 0f)
            {
                AutoFishingFarm.SetDetectRange(data.autoFishFishShadowDetectRange);
            }
            AutoFishingFarm.SetInstantCatchEnabled(data.autoFishInstantCatch);
            // Send rate is intentionally not restored — always starts at 0 (detour handles instant catch).
            // Auto Bait: restore choice/max/window settings, but NEVER the enabled toggle (always off at start).
            AutoFishingFarm.SetAutoBaitChoice(data.autoFishAutoBaitChoice);
            if (data.autoFishAutoBaitMax >= 0)
            {
                AutoFishingFarm.SetAutoBaitMaxCount(data.autoFishAutoBaitMax);
            }
            if (data.autoFishAutoBaitNoFishSeconds > 0f)
            {
                AutoFishingFarm.SetAutoBaitNoFishSeconds(data.autoFishAutoBaitNoFishSeconds);
            }
            AutoFishingFarm.SetSkipCatchAnimEnabled(data.autoFishSkipCatchAnim);
            AutoFishingFarm.SetSkipCastAnimEnabled(data.autoFishSkipCastAnim);
            AutoFishingFarm.SetSkipBaitAnimEnabled(data.autoFishSkipBaitAnim);
            this.trimBaitThrowAnimation = data.trimBaitThrowAnimation;
            this.SetFishingCameraHudKeepEnabled(data.autoFishKeepCameraAndHud);
            this.SetServerSideFishingEnabled(data.autoFishServerSide);
            // >= 0 keeps a saved 0 (immediate hop); negative = absent → feature default.
            if (data.locationsEmptyWaitSeconds >= 0f)
            {
                GatherLocationsFeature.SetEmptyWaitSeconds(data.locationsEmptyWaitSeconds);
            }
            if (data.locationsSettleGraceSeconds >= 0f)
            {
                GatherLocationsFeature.SetSettleGraceSeconds(data.locationsSettleGraceSeconds);
            }
            if (data.locationsArriveDistanceMeters >= 0f)
            {
                GatherLocationsFeature.SetArriveDistanceMeters(data.locationsArriveDistanceMeters);
            }
            if (data.locationsWalkerEndAcceptMeters >= 0f)
            {
                GatherLocationsFeature.SetWalkerEndAcceptMeters(data.locationsWalkerEndAcceptMeters);
            }
            GatherLocationsFeature.SetStartNearest(data.locationsStartNearest);
            if (data.insectBatchSize > 0)
            {
                InsectNetFarm.SetBatchSize(data.insectBatchSize);
            }
            InsectNetFarm.SetSpawnNearPlayerEnabled(data.insectSpawnNearPlayerEnabled);
            InsectNetFarm.SetCatchPositionAheadEnabled(data.insectCatchPositionAheadEnabled);
            this.insectsIgnoreAlert = data.insectsIgnoreAlert;
            this.RequestCalmCreaturesApply();
            CombinedFarmFeature.SetCoordinationEnabled(data.combinedFarmEnabled);
            CombinedFarmFeature.SetRepairStowedToolsEnabled(data.combinedFarmRepairStowedTools);
            CombinedFarmFeature.SetPriorityOrderKey(data.combinedFarmPriorityOrder);
            if (data.combinedFarmEmptySliceSeconds > 0f)
            {
                CombinedFarmFeature.SetEmptySliceSeconds(data.combinedFarmEmptySliceSeconds);
            }
            if (data.combinedFarmPreemptConfirmSeconds > 0f)
            {
                CombinedFarmFeature.SetPreemptConfirmSeconds(data.combinedFarmPreemptConfirmSeconds);
            }
            this.notificationsEnabled = data.notificationsEnabled;
            this.notificationPosition = Mathf.Clamp(data.notificationPosition, 0, NotificationPositionOptions.Length - 1);
            this.blockGameUiWhenMenuOpen = data.blockGameUiWhenMenuOpen;
            this.privacyBlockLogUploads = data.privacyBlockLogUploads;
            this.privacyBlockRoomMerges = data.privacyBlockRoomMerges;
            this.privacyBlockSpamReports = data.privacyBlockSpamReports;
            this.privacyBlockUploadCheat = data.privacyBlockUploadCheat;
            this.privacyBlockFriendVisitNotify = data.privacyBlockFriendVisitNotify;
            this.privacySteamDirectCheckout = data.privacySteamDirectCheckout;
            this.mapRevealBlockedPlayers = data.mapRevealBlockedPlayers;
            this.stealthBlockEnabled = data.stealthBlockEnabled;
            this.stealthBlockNotifyFriends = data.stealthBlockNotifyFriends;
            this.stealthBlockOwnedShortIds.Clear();
            if (data.stealthBlockOwnedShortIds != null)
            {
                for (int i = 0; i < data.stealthBlockOwnedShortIds.Count; i++)
                {
                    long ownedShortId = data.stealthBlockOwnedShortIds[i];
                    if (ownedShortId != 0L && !this.stealthBlockOwnedShortIds.Contains(ownedShortId))
                    {
                        this.stealthBlockOwnedShortIds.Add(ownedShortId);
                    }
                }
            }
            this.autoClickStartEnabled = data.autoClickStartEnabled;
            this.autoCloseAnnouncementEnabled = data.autoCloseAnnouncementEnabled;
            this.maxAutoEatAttempts = data.maxAutoEatAttempts;
            this.showStatusOverlay = data.showStatusOverlay;
            this.statusOverlayScale = this.NormalizeUiScale(data.statusOverlayScale > 0f ? data.statusOverlayScale : 1f);
            this.statusOverlayPositionSet = data.statusOverlayPositionSet;
            this.statusOverlayX = data.statusOverlayX;
            this.statusOverlayY = data.statusOverlayY;
            this.statusOverlayHiddenLabels.Clear();
            if (data.statusOverlayHidden != null)
            {
                for (int i = 0; i < data.statusOverlayHidden.Count; i++)
                {
                    string hiddenLabel = data.statusOverlayHidden[i];
                    if (!string.IsNullOrEmpty(hiddenLabel))
                    {
                        this.statusOverlayHiddenLabels.Add(hiddenLabel);
                    }
                }
            }
            this.hideIdEnabled = data.hideIdEnabled;
            this.customDisplayId = this.NormalizeCustomId(data.customDisplayId);
            this.customDisplayIdEnabled = data.customDisplayIdEnabled || !string.IsNullOrEmpty(this.customDisplayId);
            this.antiAfkEnabled = data.antiAfkEnabled;
            this.mouseLookEnabled = data.mouseLookEnabled;
            this.showMouseLookCrosshair = data.showMouseLookCrosshair || !data.mouseLookEnabled;
            this.antiAfkInterval = Mathf.Clamp(data.antiAfkInterval, 5f, 9f);
            this.autoRepairType = Mathf.Clamp(data.autoRepairType, 0, this.autoRepairOptions.Length - 1);
            this.autoRepairUseTarget = Mathf.Clamp(data.autoRepairUseTarget > 0 ? data.autoRepairUseTarget : 2, 1, 3);
            this.autoEatFoodType = Mathf.Clamp(data.autoEatFoodType, 0, this.autoEatFoodOptions.Length - 1);
            this.autoEatCustomFoodName = data.autoEatCustomFoodName ?? "";
            this.repairTeleportBackEnabled = data.repairTeleportBackEnabled;
            this.autoRepairOnToastEnabled = data.autoRepairOnToastEnabled;
            this.autoRepairNoAnimationEnabled = data.autoRepairNoAnimationEnabled;
            this.autoRepairThrowAtFeetEnabled = data.autoRepairThrowAtFeetEnabled;
            this.autoRepairThrowOffsetX = Mathf.Clamp(data.autoRepairThrowOffsetX, -ToolRestorerThrowMaxOffset, ToolRestorerThrowMaxOffset);
            this.autoRepairThrowOffsetY = Mathf.Clamp(data.autoRepairThrowOffsetY, -ToolRestorerThrowMaxOffset, ToolRestorerThrowMaxOffset);
            this.autoRepairThrowOffsetZ = Mathf.Clamp(data.autoRepairThrowOffsetZ, -ToolRestorerThrowMaxOffset, ToolRestorerThrowMaxOffset);
            this.trimRepairThrowAnimation = data.trimRepairThrowAnimation;
            if (!data.repairThrowPathTrimMigrated)
            {
                // Pre-2026-08-06 config: the direct send used to be the primary path. The trimmed
                // game throw supersedes it — same speed in practice, but the game resolves the
                // landing spot itself (real ground raycast + parentNetId). Applied once; the flag
                // is written back on the next save, so a later manual switch back sticks.
                this.autoRepairNoAnimationEnabled = false;
                this.trimRepairThrowAnimation = true;
            }
            this.autoEatOnToastEnabled = data.autoEatOnToastEnabled;
            this.autoRepairTriggerPercent = Mathf.Clamp(data.autoRepairTriggerPercent > 0 ? data.autoRepairTriggerPercent : 10, 1, 100);
            bool hasAutoEatTriggerConfig = data.autoEatTriggerPercent > 0;
            this.autoEatAutoTriggerEnabled = hasAutoEatTriggerConfig && data.autoEatAutoTriggerEnabled;
            this.autoEatTriggerPercent = Mathf.Clamp(hasAutoEatTriggerConfig ? data.autoEatTriggerPercent : 20, 1, 100);
            this.autoEatNoAnimationEnabled = data.autoEatNoAnimationEnabled;
            this.autoEatSkipLastPortionEnabled = data.autoEatSkipLastPortionEnabled;
            bool hasAutoSellConfig = data.autoSellMaxPerStack > 0 || data.autoSellReserveCount > 0 || !string.IsNullOrWhiteSpace(data.autoSellItemKey);
            // Never auto-resume selling on boot/lobby load. The network sell path is only safe after the
            // player is fully in-world, so the user must enable it each session from the panel.
            this.autoSellEnabled = false;
            this.autoSellItemKey = data.autoSellItemKey ?? "";
            this.autoSellMaxPerStack = hasAutoSellConfig ? Mathf.Clamp(data.autoSellMaxPerStack, 0, 200) : 200;
            this.autoSellReserveCount = Mathf.Clamp(data.autoSellReserveCount, 0, 200);
            this.autoSellAllMatchingStacks = hasAutoSellConfig ? data.autoSellAllMatchingStacks : true;
            this.autoSellFullStack = hasAutoSellConfig ? data.autoSellFullStack : true;
            this.dailyQuestSubmitSkipFiveStar = data.dailyQuestSubmitSkipFiveStar;
            this.dailyQuestSubmitSkipFurniture = data.dailyQuestSubmitSkipFurniture;
            // Opt-in: auto-claim sends server commands with no user action, so a config written by
            // an older build (where the field is absent → false) must stay off.
            this.dailyClaimsAutoClaimEnabled = data.dailyClaimsAutoClaimEnabled;
            this.autoSellMatchFamily = hasAutoSellConfig ? data.autoSellMatchFamily : true;
            this.autoSellHideBagItems = hasAutoSellConfig && data.autoSellHideBagItems;
            this.autoSellSelectedStaticId = Mathf.Max(0, data.autoSellSelectedStaticId);
            this.autoSellSelectedStar = Mathf.Clamp(data.autoSellSelectedStar, 0, 5);
            this.autoSellSelectInsects = data.autoSellSelectInsects;
            this.autoSellSelectFish = data.autoSellSelectFish;
            this.autoSellSelectBirds = data.autoSellSelectBirds;
            this.autoSellSelectFood = data.autoSellSelectFood;
            // Absent on old configs, so the deserializer leaves 0. That is outside 1..5 and means 5.
            this.autoSellStarMax = (data.autoSellStarMax >= 1 && data.autoSellStarMax <= 5)
                ? data.autoSellStarMax
                : 5;
            this.autoSellInterval = Mathf.Clamp(
                data.autoSellInterval > 0f ? data.autoSellInterval : AutoSellIntervalMinSeconds,
                AutoSellIntervalMinSeconds,
                AutoSellIntervalMaxSeconds);
            this.autoSellScanSource = Mathf.Clamp(data.autoSellScanSource, 0, 2);
            this.autoSellFestivalTokensEnabled = data.autoSellFestivalTokensEnabled;
        }

        private void PopulateAllConfigSections(UnifiedConfigData data)
        {
            if (data == null) return;
            this.PopulateKeybindConfig(data.Keybinds);
            this.PopulateUiThemeConfig(data.UiTheme);
            this.PopulateRadarConfig(data.Radar);
            if (data.BirdFarm == null) data.BirdFarm = new BirdFarmConfigData();
            BirdNetFarm.PopulateBirdFarmConfig(data.BirdFarm);
            data.Language = string.IsNullOrWhiteSpace(this.selectedLanguage) ? "en" : this.selectedLanguage;
            data.resortAutoConfirmPlacedEnabled = this.resortAutoConfirmPlacedEnabled;
            data.resortAutoConfirmLandEnabled = this.resortAutoConfirmLandEnabled;
            data.resortAutoRepairEnabled = this.resortAutoRepairEnabled;
            data.resortAutoRepairGuestEnabled = this.resortAutoRepairGuestEnabled;
            data.resortAutoRepairTriggerPercent = this.resortAutoRepairTriggerPercent;
            data.simulationShopPriceSortEnabled = this.simulationShopPriceSortEnabled;

            data.CustomTeleports = new List<CustomTeleportEntry>();
            foreach (CustomTeleportEntry entry in this.customTeleportList)
            {
                if (entry == null) continue;
                data.CustomTeleports.Add(new CustomTeleportEntry
                {
                    name = (entry.name ?? "").Replace("\"", "").Replace("\\", ""),
                    position = entry.position
                });
            }

            data.LocationCategories = GatherLocationsFeature.ExportCategories();
            data.locationsLegacyMigrated = GatherLocationsFeature.LegacyMigrated;
            data.FishingRouteSpots = new List<CustomTeleportEntry>();
            data.GameKeyOverrides = this.ExportGameKeyOverrides();
        }

        private void SaveKeybinds(bool showNotification = true)
        {
            try
            {
                UnifiedConfigData data = this.LoadOrCreateUnifiedConfig();
                this.PopulateAllConfigSections(data);
                this.SaveUnifiedConfig(data);
                ModLogger.Msg("Keybinds Saved!");
                if (showNotification)
                {
                    this.AddMenuNotification("Keybinds saved", new Color(0.55f, 0.88f, 1f));
                }
            }
            catch (Exception ex)
            {
                ModLogger.Msg("Error Saving Keybinds: " + ex.Message);
                this.AddMenuNotification("Failed to save keybinds", new Color(1f, 0.4f, 0.4f));
            }
        }

        /// <summary>
        /// Silently saves every config section to the shared LocalLow config file.
        /// Called by subsystems (e.g. BirdNetFarm sliders) when their settings change.
        /// </summary>
        public void SaveAllSettings()
        {
            try
            {
                UnifiedConfigData data = this.LoadOrCreateUnifiedConfig();
                this.PopulateAllConfigSections(data);
                this.SaveUnifiedConfig(data);
            }
            catch (Exception ex)
            {
                ModLogger.Msg("[Config] SaveAllSettings error: " + ex.Message);
            }
        }

        private void LoadKeybinds()
        {
            try
            {
                // No file yet: this is the default the rest of the method keeps. A saved file
                // overwrites it in ApplyKeybindConfig, then CommitDarwinMenuHotkeyDefault may
                // move a still-default Insert.
                this.keyToggleMenu = HostOs.DefaultToggleMenuKey;
                UnifiedConfigData config = this.LoadUnifiedConfig();
                if (config != null)
                {
                    this.ApplyKeybindConfig(config.Keybinds);
                    this.ApplyResortAutoConfirmConfig(config);
                    this.CommitDarwinMenuHotkeyDefault(config);
                    // Game-key overrides can't be applied here — the InputActionAsset does not
                    // exist until a world does, so this only parks them on the world-ready gate.
                    this.ImportGameKeyOverrides(config.GameKeyOverrides);
                    ModLogger.Msg("Keybinds Loaded.");
                    this.AddMenuNotification("Keybinds loaded", new Color(0.55f, 0.88f, 1f));
                    return;
                }
                string path = this.GetKeybindsPath();
                if (File.Exists(path))
                {
                    string[] lines = File.ReadAllLines(path);
                    bool netCookAutoAssistSeen = false; // lets the new key win over the legacy netCookMiniGameOnly line
                    foreach (string line in lines)
                    {
                        if (line.Contains("keyToggleMenu")) this.keyToggleMenu = (KeyCode)GetJsonInt(line, "\"keyToggleMenu\":");
                        else if (line.Contains("keyToggleRadar")) this.keyToggleRadar = (KeyCode)GetJsonInt(line, "\"keyToggleRadar\":");
                        else if (line.Contains("keyActionPanel")) this.keyActionPanel = (KeyCode)GetJsonInt(line, "\"keyActionPanel\":");
                        else if (line.Contains("keyAuraFarm")) this.keyAuraFarm = (KeyCode)GetJsonInt(line, "\"keyAuraFarm\":");
                        else if (line.Contains("keyAutoFishFarm") || line.Contains("keyAutoFishingTeleport")) this.keyAutoFishingTeleport = (KeyCode)GetJsonInt(line, line.Contains("keyAutoFishFarm") ? "\"keyAutoFishFarm\":" : "\"keyAutoFishingTeleport\":");
                        else if (line.Contains("keyAutoFish")) this.keyAutoFish = (KeyCode)GetJsonInt(line, "\"keyAutoFish\":");
                        else if (line.Contains("keyAutoFishShadowNet")) this.keyAutoFishShadowNet = (KeyCode)GetJsonInt(line, "\"keyAutoFishShadowNet\":");
                        else if (line.Contains("keyBypassUI")) this.keyBypassUI = (KeyCode)GetJsonInt(line, "\"keyBypassUI\":");
                        else if (line.Contains("keyDisableAll")) this.keyDisableAll = (KeyCode)GetJsonInt(line, "\"keyDisableAll\":");
                        else if (line.Contains("keyInspectPlayer")) this.keyInspectPlayer = (KeyCode)GetJsonInt(line, "\"keyInspectPlayer\":");
                        else if (line.Contains("keyInspectMove")) this.keyInspectMove = (KeyCode)GetJsonInt(line, "\"keyInspectMove\":");
                        else if (line.Contains("keyAutoRepair")) this.keyAutoRepair = (KeyCode)GetJsonInt(line, "\"keyAutoRepair\":");
                        else if (line.Contains("keyQuestWalk")) this.keyQuestWalk = (KeyCode)GetJsonInt(line, "\"keyQuestWalk\":");
                        else if (line.Contains("keyAutoJoinFriend")) this.keyAutoJoinFriend = (KeyCode)GetJsonInt(line, "\"keyAutoJoinFriend\":");
                        else if (line.Contains("keySeaCleanQte")) this.seaCleanQteHotkey = (KeyCode)GetJsonInt(line, "\"keySeaCleanQte\":");
                        else if (line.Contains("keyAutoSnow")) this.autoSnowHotkey = (KeyCode)GetJsonInt(line, "\"keyAutoSnow\":");
                        else if (line.Contains("keyAutoSand")) this.autoSandHotkey = (KeyCode)GetJsonInt(line, "\"keyAutoSand\":");
                        else if (line.Contains("keyAutoPumpkin")) this.autoPumpkinHotkey = (KeyCode)GetJsonInt(line, "\"keyAutoPumpkin\":");
                        else if (line.Contains("keyAutoFurnitureRepair")) this.autoFurnitureRepairHotkey = (KeyCode)GetJsonInt(line, "\"keyAutoFurnitureRepair\":");
                        else if (line.Contains("autoFurnitureRepairEnabled")) this.autoFurnitureRepairEnabled = GetJsonInt(line, "\"autoFurnitureRepairEnabled\":") != 0;
                        else if (line.Contains("keyJoinPublic")) this.keyJoinPublic = (KeyCode)GetJsonInt(line, "\"keyJoinPublic\":");
                        else if (line.Contains("keyJoinMyTown")) this.keyJoinMyTown = (KeyCode)GetJsonInt(line, "\"keyJoinMyTown\":");
                        else if (line.Contains("keyAutoInsectFarm")) this.keyAutoInsectFarm = (KeyCode)GetJsonInt(line, "\"keyAutoInsectFarm\":");
                        else if (line.Contains("keyAutoBirdFarm")) this.keyAutoBirdFarm = (KeyCode)GetJsonInt(line, "\"keyAutoBirdFarm\":");
                        else if (line.Contains("keyMassCook")) this.keyMassCook = (KeyCode)GetJsonInt(line, "\"keyMassCook\":");
                        else if (line.Contains("keyAutoPuzzle")) this.keyAutoPuzzle = (KeyCode)GetJsonInt(line, "\"keyAutoPuzzle\":");
                        else if (line.Contains("keyAutoCatPlay")) this.keyAutoCatPlay = (KeyCode)GetJsonInt(line, "\"keyAutoCatPlay\":");
                        else if (line.Contains("keyAutoDogTrain")) this.keyAutoDogTrain = (KeyCode)GetJsonInt(line, "\"keyAutoDogTrain\":");
                        else if (line.Contains("keyAutoPetWash")) this.keyAutoPetWash = (KeyCode)GetJsonInt(line, "\"keyAutoPetWash\":");
                        else if (line.Contains("keyFeedAllCats")) this.keyFeedAllCats = (KeyCode)GetJsonInt(line, "\"keyFeedAllCats\":");
                        else if (line.Contains("keyFeedAllDogs")) this.keyFeedAllDogs = (KeyCode)GetJsonInt(line, "\"keyFeedAllDogs\":");
                        else if (line.Contains("keyFurnitureLightsOn")) this.keyFurnitureLightsOn = (KeyCode)GetJsonInt(line, "\"keyFurnitureLightsOn\":");
                        else if (line.Contains("keyFurnitureLightsOff")) this.keyFurnitureLightsOff = (KeyCode)GetJsonInt(line, "\"keyFurnitureLightsOff\":");
                        else if (line.Contains("keySpawnBubble")) this.keySpawnBubble = (KeyCode)GetJsonInt(line, "\"keySpawnBubble\":");
                        else if (line.Contains("keyCameraToggle")) this.keyCameraToggle = (KeyCode)GetJsonInt(line, "\"keyCameraToggle\":");
                        else if (line.Contains("keyAutoIceSkating")) this.keyAutoIceSkating = (KeyCode)GetJsonInt(line, "\"keyAutoIceSkating\":");
                        else if (line.Contains("keyNoclip")) this.keyNoclip = (KeyCode)GetJsonInt(line, "\"keyNoclip\":");
                        else if (line.Contains("noclipSpeed")) this.noclipSpeed = GetJsonFloat(line, "\"noclipSpeed\":");
                        // legacy noclipBoostMultiplier is ignored (boost slider removed)
                        else if (line.Contains("areaLoadDelay")) this.areaLoadDelay = GetJsonInt(line, "\"areaLoadDelay\":");
                        else if (line.Contains("auraCollectWaitTimeout")) this.auraCollectWaitTimeout = Mathf.Clamp(GetJsonFloat(line, "\"auraCollectWaitTimeout\":"), 4f, 30f);
                        else if (line.Contains("foragingTeleportDelaySeconds")) this.foragingTeleportDelaySeconds = Mathf.Clamp(GetJsonFloat(line, "\"foragingTeleportDelaySeconds\":"), 0f, 10f);
                        else if (line.Contains("resourceAutoRepairPauseSeconds")) this.resourceAutoRepairPauseSeconds = GetJsonFloat(line, "\"resourceAutoRepairPauseSeconds\":");
                        else if (line.Contains("gameSpeed")) this.gameSpeed = GetJsonFloat(line, "\"gameSpeed\":");
                        else if (line.Contains("fpsBypassEnabled")) this.fpsBypassEnabled = GetJsonInt(line, "\"fpsBypassEnabled\":") != 0;
                        else if (line.Contains("fpsBypassTarget")) this.fpsBypassTarget = Mathf.Clamp(GetJsonInt(line, "\"fpsBypassTarget\":"), 30, 360);
                        else if (line.Contains("lodOverrideMode")) this.lodOverrideMode = Mathf.Clamp(GetJsonInt(line, "\"lodOverrideMode\":"), 0, 3);
                        else if (line.Contains("lodCustomBias")) this.lodCustomBias = Mathf.Clamp(GetJsonFloat(line, "\"lodCustomBias\":"), 0.25f, 16f);
                        else if (line.Contains("lodCustomMaxLevel")) this.lodCustomMaxLevel = Mathf.Clamp(GetJsonInt(line, "\"lodCustomMaxLevel\":"), 0, 4);
                        else if (line.Contains("customCameraFOVEnabled")) this.customCameraFOVEnabled = GetJsonInt(line, "\"customCameraFOVEnabled\":") != 0;
                        else if (line.Contains("cameraFOV")) this.cameraFOV = GetJsonFloat(line, "\"cameraFOV\":");
                        else if (line.Contains("hideJumpButtonEnabled")) this.hideJumpButtonEnabled = GetJsonInt(line, "\"hideJumpButtonEnabled\":") != 0;
                        else if (line.Contains("noCollisionPlayerEnabled")) this.noCollisionPlayerEnabled = GetJsonInt(line, "\"noCollisionPlayerEnabled\":") != 0;
                        else if (line.Contains("noCollisionVehicleEnabled")) this.noCollisionVehicleEnabled = GetJsonInt(line, "\"noCollisionVehicleEnabled\":") != 0;
                        else if (line.Contains("bunnyHopEnabled")) this.bunnyHopEnabled = GetJsonInt(line, "\"bunnyHopEnabled\":") != 0;
                        else if (line.Contains("analogMoveBridgeEnabled")) this.analogMoveBridgeEnabled = GetJsonInt(line, "\"analogMoveBridgeEnabled\":") != 0;
                        else if (line.Contains("skipShowOffAnimations")) this.skipShowOffAnimations = GetJsonInt(line, "\"skipShowOffAnimations\":") != 0;
                        else if (line.Contains("quietCongratsPopups")) this.quietCongratsPopups = GetJsonInt(line, "\"quietCongratsPopups\":") != 0;
                        else if (line.Contains("quietBpPayRewardPopup")) this.quietBpPayRewardPopup = GetJsonInt(line, "\"quietBpPayRewardPopup\":") != 0;
                        else if (line.Contains("quietPetPhotoResultPopup")) this.quietPetPhotoResultPopup = GetJsonInt(line, "\"quietPetPhotoResultPopup\":") != 0;
                        else if (line.Contains("hideModUiInPhotos")) this.hideModUiInPhotos = GetJsonInt(line, "\"hideModUiInPhotos\":") != 0;
                        else if (line.Contains("hideModEspInPhotos")) this.hideModEspInPhotos = GetJsonInt(line, "\"hideModEspInPhotos\":") != 0;
                        else if (line.Contains("skipCraftDyeAnimations")) this.skipCraftDyeAnimations = GetJsonInt(line, "\"skipCraftDyeAnimations\":") != 0;
                        else if (line.Contains("autoLearnRecipes")) this.autoLearnRecipes = GetJsonInt(line, "\"autoLearnRecipes\":") != 0;
                        else if (line.Contains("uiInputAutoFocus")) this.uiInputAutoFocus = GetJsonInt(line, "\"uiInputAutoFocus\":") != 0;
                        else if (line.Contains("autoLikeOwnHome")) this.autoLikeOwnHome = GetJsonInt(line, "\"autoLikeOwnHome\":") != 0;
                        else if (line.Contains("craftDirectSendEnabled")) this.craftDirectSendEnabled = GetJsonInt(line, "\"craftDirectSendEnabled\":") != 0;
                        else if (line.Contains("interactObstacleBypassEnabled")) this.interactObstacleBypassEnabled = GetJsonInt(line, "\"interactObstacleBypassEnabled\":") != 0;
                        else if (line.Contains("interactBuildModeBypassEnabled")) this.interactBuildModeBypassEnabled = GetJsonInt(line, "\"interactBuildModeBypassEnabled\":") != 0;
                        else if (line.Contains("petHeightLimitBypassEnabled")) this.petHeightLimitBypassEnabled = GetJsonInt(line, "\"petHeightLimitBypassEnabled\":") != 0;
                        else if (line.Contains("persistentHudEnabled")) this.persistentHudEnabled = GetJsonInt(line, "\"persistentHudEnabled\":") != 0;
                        else if (line.Contains("autoIceSkatingMinUltimateScore")) this.autoIceSkatingMinUltimateScore = Mathf.Clamp(GetJsonInt(line, "\"autoIceSkatingMinUltimateScore\":"), 0, AutoIceSkatingMinUltimateScoreSliderMax);
                        else if (line.Contains("autoIceSkatingOnlyX2Ultimate")) this.autoIceSkatingOnlyX2Ultimate = GetJsonInt(line, "\"autoIceSkatingOnlyX2Ultimate\":") != 0;
                        else if (line.Contains("autoIceSkatingLast30sUltimate")) this.autoIceSkatingLast30sUltimate = GetJsonInt(line, "\"autoIceSkatingLast30sUltimate\":") != 0;
                        else if (line.Contains("autoIceSkatingPerfectMove")) this.autoIceSkatingPerfectMove = GetJsonInt(line, "\"autoIceSkatingPerfectMove\":") != 0;
                        else if (line.Contains("autoIceSkatingPreferNewMove")) this.autoIceSkatingPreferNewMove = GetJsonInt(line, "\"autoIceSkatingPreferNewMove\":") != 0;
                        else if (line.Contains("iceSkatingChallengeEndScore")) this.iceSkatingChallengeEndScore = Mathf.Clamp(GetJsonInt(line, "\"iceSkatingChallengeEndScore\":"), 0, 999999);
                        else if (line.Contains("shopBuyAllMaxPerItem")) this.shopBuyAllMaxPerItem = Mathf.Clamp(GetJsonInt(line, "\"shopBuyAllMaxPerItem\":"), 1, 999999);
                        else if (line.Contains("autoIceSkatingEnabled")) this.autoIceSkatingEnabled = GetJsonInt(line, "\"autoIceSkatingEnabled\":") != 0;
                        else if (line.Contains("fastBubbleGenEnabled")) this.fastBubbleGenEnabled = GetJsonInt(line, "\"fastBubbleGenEnabled\":") != 0;
                        else if (line.Contains("bubbleStopGenIfOtherParticipants")) this.bubbleStopGenIfOtherParticipants = line.IndexOf("true", StringComparison.OrdinalIgnoreCase) >= 0 || GetJsonInt(line, "\"bubbleStopGenIfOtherParticipants\":") != 0;
                        else if (line.Contains("bubbleKeepActiveIfStarredFriendsOnly")) this.bubbleKeepActiveIfStarredFriendsOnly = line.IndexOf("true", StringComparison.OrdinalIgnoreCase) >= 0 || GetJsonInt(line, "\"bubbleKeepActiveIfStarredFriendsOnly\":") != 0;
                        else if (line.Contains("bubbleBubblesPerMinute")) this.bubbleBubblesPerMinute = Mathf.Clamp(GetJsonFloat(line, "\"bubbleBubblesPerMinute\":"), 0f, 100f);
                        else if (line.Contains("snowStartDelaySeconds")) this.snowStartDelaySeconds = Mathf.Clamp(GetJsonFloat(line, "\"snowStartDelaySeconds\":"), SnowStartDelayMin, SnowStartDelayMax);
                        else if (line.Contains("snowNextCycleDelaySeconds")) this.snowNextCycleDelaySeconds = Mathf.Clamp(GetJsonFloat(line, "\"snowNextCycleDelaySeconds\":"), SnowNextCycleDelayMin, SnowNextCycleDelayMax);
                        else if (line.Contains("snowballUseLimit")) this.snowballUseLimit = Mathf.Max(0, GetJsonInt(line, "\"snowballUseLimit\":"));
                        else if (line.Contains("snowQteSuccessCount")) this.snowQteSuccessCount = Mathf.Clamp(GetJsonInt(line, "\"snowQteSuccessCount\":"), SnowQteSuccessMin, SnowQteSuccessMax);
                        else if (line.Contains("autoSnowCollectEnabled")) this.autoSnowCollectEnabled = GetJsonInt(line, "\"autoSnowCollectEnabled\":") != 0;
                        else if (line.Contains("snowMachineScanSeconds")) this.snowMachineScanSeconds = Mathf.Clamp(GetJsonFloat(line, "\"snowMachineScanSeconds\":"), SnowMachineScanMin, SnowMachineScanMax);
                        else if (line.Contains("snowMachineScanRadius")) this.snowMachineScanRadius = Mathf.Clamp(GetJsonFloat(line, "\"snowMachineScanRadius\":"), SnowMachineRadiusMin, SnowMachineRadiusMax);
                        else if (line.Contains("bubbleSpawnAtPlayerEnabled")) this.bubbleSpawnAtPlayerEnabled = GetJsonInt(line, "\"bubbleSpawnAtPlayerEnabled\":") != 0;
                        else if (line.Contains("autoBubbleCollectEnabled")) this.autoBubbleCollectEnabled = GetJsonInt(line, "\"autoBubbleCollectEnabled\":") != 0;
                        // legacy autoBubbleCollectRadius is ignored (fixed at AutoBubbleCollectRadiusMeters)
            else if (line.Contains("petFeedFoodByPet")) this.DeserializePetFeedFoodPrefs(GetJsonString(line, "\"petFeedFoodByPet\":"));
            else if (line.Contains("petFeedSkipRareFood")) this.petFeedSkipRareFood = line.IndexOf("true", StringComparison.OrdinalIgnoreCase) >= 0 || GetJsonInt(line, "\"petFeedSkipRareFood\":") != 0;
            else if (line.Contains("petFeedScanRadiusMeters")) this.petFeedScanRadiusMeters = Mathf.Clamp(GetJsonFloat(line, "\"petFeedScanRadiusMeters\":"), PetFeedMinScanRadiusMeters, PetFeedMaxScanRadiusMeters);
            // legacy netCookInterval line is skipped (COOK DELAY slider removed 2026-11-01)
            else if (line.Contains("netCookScanRadiusMeters")) this.netCookScanRadiusMeters = Mathf.Clamp(GetJsonFloat(line, "\"netCookScanRadiusMeters\":"), NetCookMinScanRadiusMeters, NetCookMaxScanRadiusMeters);
            else if (line.Contains("netCookAutoAssist"))
            {
                netCookAutoAssistSeen = true;
                this.netCookAutoAssist = line.IndexOf("true", StringComparison.OrdinalIgnoreCase) >= 0
                    || GetJsonInt(line, "\"netCookAutoAssist\":") != 0;
            }
            else if (line.Contains("netCookMiniGameOnly"))
            {
                bool legacy = line.IndexOf("true", StringComparison.OrdinalIgnoreCase) >= 0
                    || GetJsonInt(line, "\"netCookMiniGameOnly\":") != 0;
                if (!netCookAutoAssistSeen && legacy)
                {
                    this.netCookAutoAssist = true;
                }
            }
            // A missing key leaves the field at its default (true) — friends-only assist is ON unless saved off.
            else if (line.Contains("netCookAssistFriendsOnly")) this.netCookAssistFriendsOnly = line.IndexOf("true", StringComparison.OrdinalIgnoreCase) >= 0 || GetJsonInt(line, "\"netCookAssistFriendsOnly\":") != 0;
            else if (line.Contains("netCookMoveIngredients")) this.netCookMoveIngredients = line.IndexOf("true", StringComparison.OrdinalIgnoreCase) >= 0 || GetJsonInt(line, "\"netCookMoveIngredients\":") != 0;
            else if (line.Contains("netCookRememberStoves")) this.netCookRememberStoves = line.IndexOf("true", StringComparison.OrdinalIgnoreCase) >= 0 || GetJsonInt(line, "\"netCookRememberStoves\":") != 0;
            else if (line.Contains("netCookCaptureOwnOnly")) this.netCookCaptureOwnOnly = line.IndexOf("true", StringComparison.OrdinalIgnoreCase) >= 0 || GetJsonInt(line, "\"netCookCaptureOwnOnly\":") != 0;
            else if (line.Contains("netCookCaptureRadiusOnly")) this.netCookCaptureRadiusOnly = line.IndexOf("true", StringComparison.OrdinalIgnoreCase) >= 0 || GetJsonInt(line, "\"netCookCaptureRadiusOnly\":") != 0;
            else if (line.Contains("netCookUseAllIngredients")) this.netCookUseAllIngredients = line.IndexOf("true", StringComparison.OrdinalIgnoreCase) >= 0 || GetJsonInt(line, "\"netCookUseAllIngredients\":") != 0;
            else if (line.Contains("autoFishScanTimeout")) this.saved_autoFishScanTimeout = GetJsonFloat(line, "\"autoFishScanTimeout\":");
                        else if (line.Contains("autoFishTeleportDelay")) this.saved_autoFishTeleportDelay = GetJsonFloat(line, "\"autoFishTeleportDelay\":");
                        // Prefix-collision guard — the empty body is the point, do not delete it.
                        // These are Contains() probes, not exact key matches, so the legacy
                        // "autoFishInstantCatchSendHz" key also contains "autoFishInstantCatch" and
                        // would fall into the bool branch below, parsing a float send rate as an
                        // on/off flag. Matching it first swallows the line. There is nothing to
                        // restore: the send rate has no setter any more (AutoFishingFarm.cs).
                        else if (line.Contains("autoFishInstantCatchSendHz")) { }
                        else if (line.Contains("autoFishFishShadowDetectRange")) AutoFishingFarm.SetDetectRange(GetJsonFloat(line, "\"autoFishFishShadowDetectRange\":"));
                        else if (line.Contains("autoFishInstantCatch")) AutoFishingFarm.SetInstantCatchEnabled(GetJsonInt(line, "\"autoFishInstantCatch\":") != 0);
                        else if (line.Contains("autoFishAutoBaitNoFishSeconds")) AutoFishingFarm.SetAutoBaitNoFishSeconds(GetJsonFloat(line, "\"autoFishAutoBaitNoFishSeconds\":"));
                        else if (line.Contains("autoFishAutoBaitChoice")) AutoFishingFarm.SetAutoBaitChoice(GetJsonInt(line, "\"autoFishAutoBaitChoice\":"));
                        else if (line.Contains("autoFishAutoBaitMax")) AutoFishingFarm.SetAutoBaitMaxCount(GetJsonInt(line, "\"autoFishAutoBaitMax\":"));
                        else if (line.Contains("autoFishSkipCatchAnim")) AutoFishingFarm.SetSkipCatchAnimEnabled(GetJsonInt(line, "\"autoFishSkipCatchAnim\":") != 0);
                        else if (line.Contains("autoFishSkipCastAnim")) AutoFishingFarm.SetSkipCastAnimEnabled(GetJsonInt(line, "\"autoFishSkipCastAnim\":") != 0);
                        else if (line.Contains("autoFishSkipBaitAnim")) AutoFishingFarm.SetSkipBaitAnimEnabled(GetJsonInt(line, "\"autoFishSkipBaitAnim\":") != 0);
                        else if (line.Contains("autoFishKeepCameraAndHud")) this.SetFishingCameraHudKeepEnabled(GetJsonInt(line, "\"autoFishKeepCameraAndHud\":") != 0);
                        else if (line.Contains("autoFishServerSide")) this.SetServerSideFishingEnabled(GetJsonInt(line, "\"autoFishServerSide\":") != 0);
                        else if (line.Contains("autoFishReelMaxDuration")) this.saved_autoFishReelMaxDuration = GetJsonFloat(line, "\"autoFishReelMaxDuration\":");
                        else if (line.Contains("autoFishReelHoldDuration")) this.saved_autoFishReelHoldDuration = GetJsonFloat(line, "\"autoFishReelHoldDuration\":");
                        else if (line.Contains("autoFishReelPauseDuration")) this.saved_autoFishReelPauseDuration = GetJsonFloat(line, "\"autoFishReelPauseDuration\":");
                        else if (line.Contains("insectCatchCooldown")) InsectNetFarm.SetCatchCooldown(GetJsonFloat(line, "\"insectCatchCooldown\":"));
                        else if (line.Contains("insectScanRange")) InsectNetFarm.SetScanRange(GetJsonFloat(line, "\"insectScanRange\":"));
                        else if (line.Contains("insectBatchSize")) InsectNetFarm.SetBatchSize(GetJsonInt(line, "\"insectBatchSize\":"));
                        else if (line.Contains("insectSpawnNearPlayerEnabled")) InsectNetFarm.SetSpawnNearPlayerEnabled(GetJsonInt(line, "\"insectSpawnNearPlayerEnabled\":") != 0);
                        else if (line.Contains("insectCatchPositionAheadEnabled")) InsectNetFarm.SetCatchPositionAheadEnabled(GetJsonInt(line, "\"insectCatchPositionAheadEnabled\":") != 0);
                        else if (line.Contains("combinedFarmEnabled")) CombinedFarmFeature.SetCoordinationEnabled(GetJsonInt(line, "\"combinedFarmEnabled\":") != 0);
                        else if (line.Contains("combinedFarmRepairStowedTools")) CombinedFarmFeature.SetRepairStowedToolsEnabled(GetJsonInt(line, "\"combinedFarmRepairStowedTools\":") != 0);
                        else if (line.Contains("combinedFarmEmptySliceSeconds")) CombinedFarmFeature.SetEmptySliceSeconds(GetJsonFloat(line, "\"combinedFarmEmptySliceSeconds\":"));
                        else if (line.Contains("combinedFarmPreemptConfirmSeconds")) CombinedFarmFeature.SetPreemptConfirmSeconds(GetJsonFloat(line, "\"combinedFarmPreemptConfirmSeconds\":"));
                        else if (line.Contains("insectTeleportCooldown")) InsectNetFarm.SetCatchCooldown(GetJsonFloat(line, "\"insectTeleportCooldown\":"));
                        else if (line.Contains("insectScanTimeout")) InsectNetFarm.SetScanRange(GetJsonFloat(line, "\"insectScanTimeout\":"));
                        else if (line.Contains("keyAutoEat")) this.keyAutoEat = (KeyCode)GetJsonInt(line, "\"keyAutoEat\":");
                        else if (line.Contains("keyUseBait")) this.keyUseBait = (KeyCode)GetJsonInt(line, "\"keyUseBait\":");
                        else if (line.Contains("keyUseAttractor")) this.keyUseAttractor = (KeyCode)GetJsonInt(line, "\"keyUseAttractor\":");
                        else if (line.Contains("keyAntiAfk")) this.keyAntiAfk = (KeyCode)GetJsonInt(line, "\"keyAntiAfk\":");
                        else if (line.Contains("keyBypassOverlap")) this.keyBypassOverlap = (KeyCode)GetJsonInt(line, "\"keyBypassOverlap\":");
                        else if (line.Contains("keyBirdVacuum")) this.keyBirdVacuum = (KeyCode)GetJsonInt(line, "\"keyBirdVacuum\":");
                        else if (line.Contains("notificationsEnabled")) this.notificationsEnabled = GetJsonInt(line, "\"notificationsEnabled\":") != 0;
                        else if (line.Contains("blockGameUiWhenMenuOpen")) this.blockGameUiWhenMenuOpen = GetJsonInt(line, "\"blockGameUiWhenMenuOpen\":") != 0;
                        else if (line.Contains("showStatusOverlay")) this.showStatusOverlay = GetJsonInt(line, "\"showStatusOverlay\":") != 0;
                        else if (line.Contains("statusOverlayScale"))
                        {
                            float parsedOverlayScale = GetJsonFloat(line, "\"statusOverlayScale\":");
                            this.statusOverlayScale = this.NormalizeUiScale(parsedOverlayScale > 0f ? parsedOverlayScale : 1f);
                        }
                        else if (line.Contains("statusOverlayPositionSet")) this.statusOverlayPositionSet = GetJsonInt(line, "\"statusOverlayPositionSet\":") != 0;
                        else if (line.Contains("statusOverlayX")) this.statusOverlayX = GetJsonFloat(line, "\"statusOverlayX\":");
                        else if (line.Contains("statusOverlayY")) this.statusOverlayY = GetJsonFloat(line, "\"statusOverlayY\":");
                        else if (line.Contains("statusOverlayHidden"))
                        {
                            this.statusOverlayHiddenLabels.Clear();
                            string hiddenRaw = GetJsonString(line, "\"statusOverlayHidden\":");
                            if (!string.IsNullOrEmpty(hiddenRaw))
                            {
                                string[] hiddenParts = hiddenRaw.Split('|');
                                for (int hi = 0; hi < hiddenParts.Length; hi++)
                                {
                                    if (!string.IsNullOrEmpty(hiddenParts[hi]))
                                    {
                                        this.statusOverlayHiddenLabels.Add(hiddenParts[hi]);
                                    }
                                }
                            }
                        }
                        else if (line.Contains("maxAutoEatAttempts")) this.maxAutoEatAttempts = GetJsonInt(line, "\"maxAutoEatAttempts\":");
                        else if (line.Contains("autoClickStartEnabled")) this.autoClickStartEnabled = GetJsonInt(line, "\"autoClickStartEnabled\":") != 0;
                        else if (line.Contains("hideIdEnabled")) this.hideIdEnabled = GetJsonInt(line, "\"hideIdEnabled\":") != 0;
                        else if (line.Contains("customDisplayIdEnabled")) this.customDisplayIdEnabled = GetJsonInt(line, "\"customDisplayIdEnabled\":") != 0;
                        else if (line.Contains("customDisplayId")) this.customDisplayId = this.NormalizeCustomId(GetJsonString(line, "\"customDisplayId\":"));
                        else if (line.Contains("antiAfkEnabled")) this.antiAfkEnabled = GetJsonInt(line, "\"antiAfkEnabled\":") != 0;
                        else if (line.Contains("mouseLookEnabled")) this.mouseLookEnabled = GetJsonInt(line, "\"mouseLookEnabled\":") != 0;
                        else if (line.Contains("showMouseLookCrosshair")) this.showMouseLookCrosshair = GetJsonInt(line, "\"showMouseLookCrosshair\":") != 0;
                        else if (line.Contains("antiAfkInterval")) this.antiAfkInterval = Mathf.Clamp(GetJsonFloat(line, "\"antiAfkInterval\":"), 5f, 9f);
                        else if (line.Contains("autoRepairType")) this.autoRepairType = Mathf.Clamp(GetJsonInt(line, "\"autoRepairType\":"), 0, this.autoRepairOptions.Length - 1);
                        else if (line.Contains("autoRepairUseTarget")) this.autoRepairUseTarget = Mathf.Clamp(GetJsonInt(line, "\"autoRepairUseTarget\":"), 1, 3);
                        else if (line.Contains("autoRepairTriggerPercent")) this.autoRepairTriggerPercent = Mathf.Clamp(GetJsonInt(line, "\"autoRepairTriggerPercent\":"), 1, 100);
                        else if (line.Contains("autoEatFoodType")) this.autoEatFoodType = Mathf.Clamp(GetJsonInt(line, "\"autoEatFoodType\":"), 0, this.autoEatFoodOptions.Length - 1);
                        else if (line.Contains("repairTeleportBackEnabled")) this.repairTeleportBackEnabled = GetJsonInt(line, "\"repairTeleportBackEnabled\":") != 0;
                        else if (line.Contains("resortAutoConfirmPlacedEnabled")) this.resortAutoConfirmPlacedEnabled = line.IndexOf("true", StringComparison.OrdinalIgnoreCase) >= 0 || GetJsonInt(line, "\"resortAutoConfirmPlacedEnabled\":") != 0;
                        else if (line.Contains("resortAutoConfirmLandEnabled")) this.resortAutoConfirmLandEnabled = line.IndexOf("true", StringComparison.OrdinalIgnoreCase) >= 0 || GetJsonInt(line, "\"resortAutoConfirmLandEnabled\":") != 0;
                        else if (line.Contains("resortAutoRepairGuestEnabled")) this.resortAutoRepairGuestEnabled = line.IndexOf("true", StringComparison.OrdinalIgnoreCase) >= 0 || GetJsonInt(line, "\"resortAutoRepairGuestEnabled\":") != 0;
                        else if (line.Contains("resortAutoRepairTriggerPercent")) this.resortAutoRepairTriggerPercent = Mathf.Clamp(GetJsonInt(line, "\"resortAutoRepairTriggerPercent\":"), 0, 100);
                        else if (line.Contains("resortAutoRepairEnabled")) this.resortAutoRepairEnabled = line.IndexOf("true", StringComparison.OrdinalIgnoreCase) >= 0 || GetJsonInt(line, "\"resortAutoRepairEnabled\":") != 0;
                        else if (line.Contains("simulationShopPriceSortEnabled")) this.simulationShopPriceSortEnabled = line.IndexOf("true", StringComparison.OrdinalIgnoreCase) >= 0 || GetJsonInt(line, "\"simulationShopPriceSortEnabled\":") != 0;
                    }
                    this.ResetNetCookDishLimitToDefault();
                    this.SyncLodOverrideAfterConfigLoad();
                    this.ApplyDarwinMenuHotkeyDefault();
                    ModLogger.Msg("Keybinds Loaded.");
                    this.AddMenuNotification("Keybinds loaded", new Color(0.55f, 0.88f, 1f));
                }
                else
                {
                    this.ApplyDarwinMenuHotkeyDefault();
                }
            }
            catch (Exception ex)
            {
                ModLogger.Msg("Error Loading Keybinds: " + ex.Message);
                this.AddMenuNotification("Failed to load keybinds", new Color(1f, 0.4f, 0.4f));
            }
        }

        // Persists the one-shot Darwin move. Saves the object just loaded — not a full
        // PopulateAllConfigSections — so a startup migration cannot write defaulted sections
        // back over settings that have not been applied yet.
        private void CommitDarwinMenuHotkeyDefault(UnifiedConfigData config)
        {
            if (!HostOs.IsDarwin || config == null || config.Keybinds == null || config.Keybinds.darwinMenuHotkeyMigrated)
            {
                return;
            }

            bool moved = this.ApplyDarwinMenuHotkeyDefault();
            config.Keybinds.darwinMenuHotkeyMigrated = true;
            config.Keybinds.keyToggleMenu = (int)this.keyToggleMenu;
            try
            {
                this.SaveUnifiedConfig(config);
            }
            catch (Exception ex)
            {
                ModLogger.Msg("[Host] Darwin menu-hotkey migration was not saved: " + ex.Message);
            }

            if (moved)
            {
                ModLogger.Msg("[Host] Darwin — Toggle Menu moved from Insert to Backslash.");
            }
        }

        // Returns true when a stored Insert was the old default and is now Backslash.
        // A key the player already chose (anything else, including None and a later Insert)
        // is not touched. The flag is what makes the Insert choice stick after this once.
        private bool ApplyDarwinMenuHotkeyDefault()
        {
            if (!HostOs.IsDarwin || this.darwinMenuHotkeyMigrated)
            {
                return false;
            }

            this.darwinMenuHotkeyMigrated = true;
            if (this.keyToggleMenu != KeyCode.Insert)
            {
                return false;
            }

            this.keyToggleMenu = KeyCode.Backslash;
            return true;
        }


        private void QueueGameSpeedConfigSave()
        {
            this.pendingGameSpeedConfigSave = true;
            this.nextGameSpeedConfigSaveAt = Time.unscaledTime + 0.75f;
        }

        private void FlushPendingGameSpeedConfigSave()
        {
            if (!this.pendingGameSpeedConfigSave || Time.unscaledTime < this.nextGameSpeedConfigSaveAt)
            {
                return;
            }

            this.pendingGameSpeedConfigSave = false;
            try { this.SaveKeybinds(false); } catch { }
        }

        private bool TryConfigureIntentInt(object intent, string key, int value)
        {
            return this.TryInvokeIntentMethod(intent, "AddInt", new object[] { key, value });
        }

        private bool TryConfigureIntentBool(object intent, string key, bool value)
        {
            return this.TryInvokeIntentMethod(intent, "AddBool", new object[] { key, value });
        }


        // Shared implementation for BOTH rendering surfaces of the Keybinds reset — the IMGUI
        // RESET TO DEFAULTS button above and the UGUI Settings→Keybinds twin
        // (HeartopiaComplete.UguiKeybindsContent.cs) — extracted verbatim from the inline
        // DrawSettingsTab block. NOTE:
        // this resets more than keybinds — it also restores several Settings→Main fields
        // (notifications, ID display, FPS bypass, LOD override, status overlay), exactly as the
        // inline block always did.
        private void ResetKeybindSettingsToDefaults()
        {
            this.keyToggleMenu = HostOs.DefaultToggleMenuKey;
            if (HostOs.IsDarwin)
            {
                this.darwinMenuHotkeyMigrated = true;
            }
            this.keyToggleRadar = KeyCode.None;
            this.keyActionPanel = KeyCode.None;
            this.keyAuraFarm = KeyCode.None;
            this.keyWaterWeedRadius = KeyCode.None;
            this.keyForceWaterFlowers = KeyCode.None;
            this.keyAutoFish = KeyCode.None;
            this.keyAutoFishingTeleport = KeyCode.None;
            this.keyAutoFishShadowNet = KeyCode.None;
            this.keyBypassUI = KeyCode.None;
            this.keyDisableAll = KeyCode.None;
            this.keyInspectPlayer = KeyCode.None;
            this.keyInspectMove = KeyCode.None;
            this.keyAutoRepair = KeyCode.None;
            this.keyQuestWalk = KeyCode.None;
            this.keyAutoJoinFriend = KeyCode.None;
            this.keyNoclip = KeyCode.None;
            this.keyCameraToggle = KeyCode.None;
            this.keyAutoIceSkating = KeyCode.None;
            this.keyJoinPublic = KeyCode.None;
            this.keyJoinMyTown = KeyCode.None;
            this.keyAutoEat = KeyCode.None;
            this.keyUseBait = KeyCode.None;
            this.keyUseAttractor = KeyCode.None;
            this.keyAntiAfk = KeyCode.None;
            this.autoSnowHotkey = KeyCode.None;
            this.autoSandHotkey = KeyCode.None;
            this.autoPumpkinHotkey = KeyCode.None;
            this.autoFurnitureRepairHotkey = KeyCode.None;
            this.seaCleanQteHotkey = KeyCode.None;
            this.keyEquipSeaCleaner = KeyCode.None;
            this.keyBypassOverlap = KeyCode.None;
            this.keyBirdVacuum = KeyCode.None;
            this.keyGameSpeed1x = KeyCode.None;
            this.keyGameSpeed2x = KeyCode.None;
            this.keyGameSpeed5x = KeyCode.None;
            this.keyGameSpeed10x = KeyCode.None;
            this.keyEquipAxe = KeyCode.None;
            this.keyEquipNet = KeyCode.None;
            this.keyEquipRod = KeyCode.None;
            this.keyEquipSprinkler = KeyCode.None;
            this.keyEquipBirdScanner = KeyCode.None;
            this.keyEquipPad = KeyCode.None;
            this.keyAutoInsectFarm = KeyCode.None;
            this.keyAutoBirdFarm = KeyCode.None;
            this.keyMassCook = KeyCode.None;
            this.keyAutoPuzzle = KeyCode.None;
            this.keyAutoCatPlay = KeyCode.None;
            this.keyAutoDogTrain = KeyCode.None;
            this.keyAutoPetWash = KeyCode.None;
            this.keyFeedAllCats = KeyCode.None;
            this.keyFeedAllDogs = KeyCode.None;
            this.keySpawnBubble = KeyCode.None;
            this.keyFurnitureLightsOn = KeyCode.None;
            this.keyFurnitureLightsOff = KeyCode.None;
            this.notificationsEnabled = true;
            this.notificationPosition = 5;
            this.hideIdEnabled = false;
            this.customDisplayIdEnabled = false;
            this.customDisplayId = string.Empty;
            this.fpsBypassEnabled = false;
            this.fpsBypassTarget = 144;
            this.ApplyFpsBypass(false);
            this.fpsWatchdogEnabled = true;
            this.fpsWatchdogHitchMs = 120;
            this.fpsWatchdogLowFps = 30;
            this.ResetFpsWatchdogState();
            this.lodOverrideMode = 0;
            this.lodCustomBias = 1f;
            this.lodCustomMaxLevel = 0;
            this.RevertLodOverride();
            this.SetGameLodFurnitureEnabled(false);
            this.SetGameLodBrgBiasEnabled(false);
            this.SetGameLodVegetationEnabled(false);
            this.SetGameLodSignificanceOffEnabled(false);
            this.SetGameLodNineCellEnabled(false);
            this.SetGameLodShadowEnabled(false);
            this.SetGameLodTextureBudgetEnabled(false);
            this.SetGameLodBrgRebuildEnabled(false);
            this.SetGameLodHlodEnabled(false);
            this.SetGameLodXdLodEnabled(false);
            this.ugcCacheRaiseLimitEnabled = false;
            this.ugcCacheTargetCapacity = 500;
            this.nextUgcCacheApplyAt = 0f;
            this.gameLodFurnitureMaxObjects = 1500;
            this.gameLodFurnitureDistance = 150;
            this.gameLodFurnitureOwnHomeDistance = 9999;
            this.gameLodFurnitureMeshDistance = 1000;
            this.gameLodBrgBias = 2f;
            this.gameLodVegetationPref = 5;
            this.gameLodVegetationMult = 4f;
            this.gameLodVegetationTargetPref = 300;
            this.gameLodVegetationApplyDuringLoad = false;
            this.gameLodNineCellMult = 2f;
            this.gameLodShadowDistance = 300f;
            this.gameLodTextureBudgetMb = 2048;
            this.gameLodHlodMult = 2f;
            this.showStatusOverlay = false;
            this.statusOverlayScale = 1f;
            this.statusOverlayPositionSet = false;
            this.statusOverlayX = 0f;
            this.statusOverlayY = 0f;
            this.statusOverlayHiddenLabels.Clear();
            this.SaveKeybinds(false);
            this.AddMenuNotification(
                this.LF("Defaults restored (Toggle Menu: {0})", FormatKeybindLabel(this.keyToggleMenu)),
                new Color(1f, 0.75f, 0.75f));
        }


        private static string FormatKeybindLabel(KeyCode key)
        {
            switch (key)
            {
                case KeyCode.None:
                    return "None";
                case KeyCode.Backslash:
                    return "\\";
                case KeyCode.Mouse0:
                    return "LMB";
                case KeyCode.Mouse1:
                    return "RMB";
                case KeyCode.Mouse2:
                    return "MMB";
                case KeyCode.Mouse3:
                    return "Back";
                case KeyCode.Mouse4:
                    return "Forward";
                default:
                    if (key >= KeyCode.Mouse5 && key <= KeyCode.Mouse6)
                    {
                        return "Mouse" + ((int)key - (int)KeyCode.Mouse0 + 1);
                    }

                    string text = key.ToString();
                    if (text.StartsWith("Joystick", StringComparison.Ordinal))
                    {
                        return "Gamepad";
                    }

                    return text;
            }
        }

        private void ApplyActiveKeybind(string bindingLabel, KeyCode newKey)
        {
            switch (bindingLabel)
            {
                case "Toggle Menu": this.keyToggleMenu = newKey; break;
                case "Toggle Radar": this.keyToggleRadar = newKey; break;
                case "Action Panel": this.keyActionPanel = newKey; break;
                case "Aura Farm": this.keyAuraFarm = newKey; break;
                case "Water + Weed Radius": this.keyWaterWeedRadius = newKey; break;
                case "Force Water Flowers": this.keyForceWaterFlowers = newKey; break;
                case "Auto Fish Farm (Auto Teleport)": this.keyAutoFishingTeleport = newKey; break;
                case "Auto Fishing (Teleport)": this.keyAutoFishingTeleport = newKey; break;
                case "Auto Fish (No Teleport)": this.keyAutoFish = newKey; break;
                case "Fish Shadow Net":
                case "Auto Fish Shadow Net": this.keyAutoFishShadowNet = newKey; break;
                case "Bypass UI": this.keyBypassUI = newKey; break;
                case "Disable All": this.keyDisableAll = newKey; break;
                case "Inspect Player": this.keyInspectPlayer = newKey; break;
                case "Inspect Move": this.keyInspectMove = newKey; break;
                case "Auto Repair": this.keyAutoRepair = newKey; break;
                case "Quest Walk": this.keyQuestWalk = newKey; break;
                case "Auto Join Friend": this.keyAutoJoinFriend = newKey; break;
                case "Auto Snow Sculpture": this.autoSnowHotkey = newKey; break;
                case "Auto Sand Sculpture": this.autoSandHotkey = newKey; break;
                case "Auto Pumpkin Carving": this.autoPumpkinHotkey = newKey; break;
                case "Auto Furniture Repair": this.autoFurnitureRepairHotkey = newKey; break;
                case "Auto Sea Clean QTE": this.seaCleanQteHotkey = newKey; break;
                case "Equip Sea Cleaner": this.keyEquipSeaCleaner = newKey; break;
                case "Noclip": this.keyNoclip = newKey; break;
                case "Camera Toggle": this.keyCameraToggle = newKey; break;
                case "Auto Ice Skating": this.keyAutoIceSkating = newKey; break;
                case "Join Public": this.keyJoinPublic = newKey; break;
                case "Join My Town": this.keyJoinMyTown = newKey; break;
                case "Auto Eat": this.keyAutoEat = newKey; break;
                case "Use Bait": this.keyUseBait = newKey; break;
                case "Use Attractor": this.keyUseAttractor = newKey; break;
                case "Anti AFK": this.keyAntiAfk = newKey; break;
                case "Bypass Overlap": this.keyBypassOverlap = newKey; break;
                case "Bird Vacuum": this.keyBirdVacuum = newKey; break;
                case "Game Speed 1x": this.keyGameSpeed1x = newKey; break;
                case "Game Speed 2x": this.keyGameSpeed2x = newKey; break;
                case "Game Speed 5x": this.keyGameSpeed5x = newKey; break;
                case "Game Speed 10x": this.keyGameSpeed10x = newKey; break;
                case "Equip Axe": this.keyEquipAxe = newKey; break;
                case "Equip Net": this.keyEquipNet = newKey; break;
                case "Equip Rod": this.keyEquipRod = newKey; break;
                case "Equip Sprinkler": this.keyEquipSprinkler = newKey; break;
                case "Equip Bird Scanner": this.keyEquipBirdScanner = newKey; break;
                case "Equip Pad": this.keyEquipPad = newKey; break;
                case "Auto Insect Farm": this.keyAutoInsectFarm = newKey; break;
                case "Auto Bird Farm": this.keyAutoBirdFarm = newKey; break;
                case "Mass Cook": this.keyMassCook = newKey; break;
                case "Auto Puzzle": this.keyAutoPuzzle = newKey; break;
                case "Auto Cat Play": this.keyAutoCatPlay = newKey; break;
                case "Auto Dog Train": this.keyAutoDogTrain = newKey; break;
                case "Auto Pet Wash": this.keyAutoPetWash = newKey; break;
                case "Feed All Cats": this.keyFeedAllCats = newKey; break;
                case "Feed All Dogs": this.keyFeedAllDogs = newKey; break;
                case "Spawn Bubble": this.keySpawnBubble = newKey; break;
                case "Furniture Lights ON": this.keyFurnitureLightsOn = newKey; break;
                case "Furniture Lights OFF": this.keyFurnitureLightsOff = newKey; break;
            }

            this.keyBindingActive = "";
            this.keyBindAssignedAt = Time.unscaledTime;
            this.SaveKeybinds(false);
            this.AddMenuNotification(
                this.LF("{0}: {1}", this.L(bindingLabel), FormatKeybindLabel(newKey)),
                new Color(this.uiAccentR, this.uiAccentG, this.uiAccentB));
        }

        private void TryCaptureSideMouseKeybindOnUpdate()
        {
            if (string.IsNullOrEmpty(this.keyBindingActive))
            {
                return;
            }

            for (int button = 3; button <= 6; button++)
            {
                KeyCode mouseKey = KeyCode.Mouse0 + button;
                if (!Input.GetMouseButtonDown(button) && !Input.GetKeyDown(mouseKey))
                {
                    continue;
                }

                this.ApplyActiveKeybind(this.keyBindingActive, mouseKey);
                return;
            }
        }

        // --- Config snapshot logging ([Config] load / [Config] change) ---

        private SortedDictionary<string, string> _configLogBaseline;

        private static readonly HashSet<string> ConfigLogDeadKeybindScalars = new HashSet<string>(StringComparer.Ordinal)
        {
            "autoFishScanTimeout",
            "autoFishTeleportDelay",
            "autoFishInstantCatchSendHz",
            "autoFishReelMaxDuration",
            "autoFishReelHoldDuration",
            "autoFishReelPauseDuration",
            "fishingRouteCustomOnly",
            "netCookMiniGameOnly",
        };

        private static readonly HashSet<string> ConfigLogKeybindStringsWhenGroupOn = new HashSet<string>(StringComparer.Ordinal)
        {
            "autoSellItemKey",
            "autoEatCustomFoodName",
            "musicPlayerSelectedTrack",
            "netCookBatchCountInput",
            "netCookSlotPrefs",
            "combinedFarmPriorityOrder",
            "sandModelTieCursor",
        };

        private static readonly FieldInfo[] ConfigLogKeybindFields = typeof(KeybindConfigData).GetFields(BindingFlags.Public | BindingFlags.Instance);
        private static readonly FieldInfo[] ConfigLogRadarFields = typeof(RadarConfigData).GetFields(BindingFlags.Public | BindingFlags.Instance);
        private static readonly FieldInfo[] ConfigLogBirdFields = typeof(BirdFarmConfigData).GetFields(BindingFlags.Public | BindingFlags.Instance);
        private static readonly KeybindConfigData ConfigLogKeybindDefaults = new KeybindConfigData();
        private static readonly RadarConfigData ConfigLogRadarDefaults = new RadarConfigData();

        private void LogConfigStartupSnapshot()
        {
            try
            {
                UnifiedConfigData data = new UnifiedConfigData();
                this.PopulateAllConfigSections(data);
                SortedDictionary<string, string> map = this.BuildConfigSnapshotMap(data);
                foreach (KeyValuePair<string, string> entry in map)
                {
                    ModLogger.Msg("[Config] load " + entry.Key + "=" + entry.Value);
                }

                this._configLogBaseline = map;
            }
            catch (Exception ex)
            {
                ModLogger.Msg("[Config] load snapshot failed: " + ex.Message);
            }
        }

        private void LogConfigChangesAfterSave(UnifiedConfigData data)
        {
            try
            {
                if (this._configLogBaseline == null)
                {
                    return;
                }

                SortedDictionary<string, string> newMap = this.BuildConfigSnapshotMap(data);
                foreach (KeyValuePair<string, string> oldEntry in this._configLogBaseline)
                {
                    if (newMap.ContainsKey(oldEntry.Key))
                    {
                        continue;
                    }

                    string clearedValue = oldEntry.Value == "true" || oldEntry.Value == "false"
                        ? "false"
                        : string.Empty;
                    ModLogger.Msg("[Config] change " + oldEntry.Key + "=" + clearedValue);
                }

                foreach (KeyValuePair<string, string> entry in newMap)
                {
                    if (this._configLogBaseline.TryGetValue(entry.Key, out string prior)
                        && prior == entry.Value)
                    {
                        continue;
                    }

                    ModLogger.Msg("[Config] change " + entry.Key + "=" + entry.Value);
                }

                this._configLogBaseline = newMap;
            }
            catch (Exception ex)
            {
                ModLogger.Msg("[Config] change log failed: " + ex.Message);
            }
        }

        private SortedDictionary<string, string> BuildConfigSnapshotMap(UnifiedConfigData data)
        {
            SortedDictionary<string, string> map = new SortedDictionary<string, string>(StringComparer.Ordinal);
            if (data == null)
            {
                return map;
            }

            KeybindConfigData keybinds = data.Keybinds ?? new KeybindConfigData();
            this.AppendKeybindConfigLogLines(map, keybinds);
            this.AppendRadarConfigLogLines(map, data.Radar);
            this.AppendBirdFarmConfigLogLines(map, data.BirdFarm);
            this.AppendUiThemeConfigLogLines(map, data.UiTheme);
            this.AppendLocationCategoryLogLines(map, data.LocationCategories);
            return map;
        }

        private static string ConfigLogFormatFloat(float value)
        {
            return value.ToString("0.###", CultureInfo.InvariantCulture);
        }

        private static string ConfigLogFormatInt(int value)
        {
            return value.ToString(CultureInfo.InvariantCulture);
        }

        private static bool ConfigLogShouldSkipString(string value)
        {
            if (string.IsNullOrEmpty(value))
            {
                return false;
            }

            if (value.IndexOf('\\') >= 0 || value.IndexOf("://", StringComparison.Ordinal) >= 0)
            {
                return true;
            }

            return value[0] == '/';
        }

        private static string ConfigLogKeybindGroupKey(string fieldName)
        {
            if (string.IsNullOrEmpty(fieldName))
            {
                return fieldName;
            }

            int upperCount = 0;
            int secondUpperIndex = -1;
            for (int i = 0; i < fieldName.Length; i++)
            {
                if (!char.IsUpper(fieldName[i]))
                {
                    continue;
                }

                upperCount++;
                if (upperCount == 2)
                {
                    secondUpperIndex = i;
                    break;
                }
            }

            if (secondUpperIndex > 0)
            {
                return fieldName.Substring(0, secondUpperIndex);
            }

            if (fieldName.EndsWith("Enabled", StringComparison.Ordinal))
            {
                return fieldName.Substring(0, fieldName.Length - "Enabled".Length);
            }

            return fieldName;
        }

        private static bool ConfigLogTokenBoundaryPrefix(string fieldName, string groupKey)
        {
            if (string.IsNullOrEmpty(groupKey) || groupKey.Length < 4)
            {
                return false;
            }

            if (!fieldName.StartsWith(groupKey, StringComparison.Ordinal))
            {
                return false;
            }

            if (fieldName.Length == groupKey.Length)
            {
                return true;
            }

            return char.IsUpper(fieldName[groupKey.Length]);
        }

        private static bool ConfigLogShouldSkipKeybindField(FieldInfo field)
        {
            string name = field.Name;
            if (name.StartsWith("key", StringComparison.Ordinal) && field.FieldType == typeof(int))
            {
                return true;
            }

            if (name.EndsWith("Migrated", StringComparison.Ordinal))
            {
                return true;
            }

            if (name == "netCookQualityLedger" || name == "customDisplayId")
            {
                return true;
            }

            if (name == "stealthBlockOwnedShortIds")
            {
                return true;
            }

            if (ConfigLogDeadKeybindScalars.Contains(name))
            {
                return true;
            }

            return false;
        }

        private object ConfigLogGetKeybindFieldValue(KeybindConfigData data, FieldInfo field)
        {
            if (field.Name == "autoFishAutoBaitEnabled")
            {
                return AutoFishingFarm.GetAutoBaitEnabled();
            }

            if (field.Name == "netCookCookQuantity")
            {
                return this.netCookCookQuantity;
            }

            return field.GetValue(data);
        }

        private void AppendKeybindConfigLogLines(SortedDictionary<string, string> map, KeybindConfigData data)
        {
            Dictionary<string, List<FieldInfo>> fieldsByGroup = new Dictionary<string, List<FieldInfo>>(StringComparer.Ordinal);
            List<FieldInfo> masterLogFields = new List<FieldInfo>();
            List<FieldInfo> fpsWatchdogFields = new List<FieldInfo>();

            foreach (FieldInfo field in ConfigLogKeybindFields)
            {
                if (ConfigLogShouldSkipKeybindField(field))
                {
                    continue;
                }

                string name = field.Name;
                if (name.StartsWith("MasterLog", StringComparison.Ordinal) && field.FieldType == typeof(bool))
                {
                    masterLogFields.Add(field);
                    continue;
                }

                if (name.StartsWith("fpsWatchdog", StringComparison.Ordinal))
                {
                    fpsWatchdogFields.Add(field);
                    continue;
                }

                if (field.FieldType == typeof(List<ShopBuyPickEntry>))
                {
                    this.ConfigLogTryAddShopBuyPicks(map, (List<ShopBuyPickEntry>)field.GetValue(data));
                    continue;
                }

                if (field.FieldType == typeof(List<string>) && name == "statusOverlayHidden")
                {
                    continue;
                }

                if (field.FieldType != typeof(bool)
                    && field.FieldType != typeof(int)
                    && field.FieldType != typeof(float)
                    && field.FieldType != typeof(string)
                    && field.FieldType != typeof(float[]))
                {
                    continue;
                }

                string groupKey = ConfigLogKeybindGroupKey(name);
                if (!fieldsByGroup.TryGetValue(groupKey, out List<FieldInfo> list))
                {
                    list = new List<FieldInfo>();
                    fieldsByGroup[groupKey] = list;
                }

                list.Add(field);
            }

            HashSet<string> enabledGroups = new HashSet<string>(StringComparer.Ordinal);
            foreach (KeyValuePair<string, List<FieldInfo>> group in fieldsByGroup)
            {
                foreach (FieldInfo field in group.Value)
                {
                    if (field.FieldType != typeof(bool))
                    {
                        continue;
                    }

                    object raw = this.ConfigLogGetKeybindFieldValue(data, field);
                    if (raw is bool b && b)
                    {
                        enabledGroups.Add(group.Key);
                        break;
                    }
                }
            }

            if (AutoFishingFarm.GetAutoBaitEnabled())
            {
                enabledGroups.Add(ConfigLogKeybindGroupKey("autoFishAutoBaitEnabled"));
            }

            HashSet<string> loggedFields = new HashSet<string>(StringComparer.Ordinal);
            foreach (string groupKey in enabledGroups)
            {
                if (!fieldsByGroup.TryGetValue(groupKey, out List<FieldInfo> groupFields))
                {
                    continue;
                }

                foreach (FieldInfo field in groupFields)
                {
                    this.ConfigLogTryAddKeybindField(map, data, field, groupKey, groupOn: true, loggedFields);
                }

                foreach (KeyValuePair<string, List<FieldInfo>> other in fieldsByGroup)
                {
                    if (other.Key == groupKey)
                    {
                        continue;
                    }

                    foreach (FieldInfo field in other.Value)
                    {
                        if (loggedFields.Contains(field.Name))
                        {
                            continue;
                        }

                        if (!ConfigLogTokenBoundaryPrefix(field.Name, groupKey))
                        {
                            continue;
                        }

                        this.ConfigLogTryAddKeybindField(map, data, field, ConfigLogKeybindGroupKey(field.Name), groupOn: true, loggedFields);
                    }
                }
            }

            foreach (KeyValuePair<string, List<FieldInfo>> group in fieldsByGroup)
            {
                if (enabledGroups.Contains(group.Key))
                {
                    continue;
                }

                bool anyBool = false;
                foreach (FieldInfo field in group.Value)
                {
                    if (field.FieldType == typeof(bool))
                    {
                        anyBool = true;
                        break;
                    }
                }

                if (anyBool)
                {
                    continue;
                }

                foreach (FieldInfo field in group.Value)
                {
                    if (loggedFields.Contains(field.Name))
                    {
                        continue;
                    }

                    object live = this.ConfigLogGetKeybindFieldValue(data, field);
                    object def = field.GetValue(ConfigLogKeybindDefaults);
                    if (ConfigLogValuesEqual(live, def))
                    {
                        continue;
                    }

                    this.ConfigLogTryAddKeybindField(map, data, field, group.Key, groupOn: true, loggedFields);
                }
            }

            foreach (FieldInfo field in masterLogFields)
            {
                object raw = field.GetValue(data);
                if (raw is bool b && b)
                {
                    map["keybinds." + field.Name] = "true";
                }
            }

            foreach (FieldInfo field in fpsWatchdogFields)
            {
                this.ConfigLogTryAddKeybindField(map, data, field, "fpsWatchdog", groupOn: true, loggedFields);
            }

            bool statusOverlayOn = false;
            foreach (FieldInfo field in ConfigLogKeybindFields)
            {
                if (field.Name == "showStatusOverlay" && field.FieldType == typeof(bool))
                {
                    statusOverlayOn = (bool)field.GetValue(data);
                    break;
                }
            }

            if (statusOverlayOn)
            {
                foreach (FieldInfo field in ConfigLogKeybindFields)
                {
                    if (field.Name != "statusOverlayHidden")
                    {
                        continue;
                    }

                    List<string> hidden = field.GetValue(data) as List<string>;
                    if (hidden == null)
                    {
                        break;
                    }

                    for (int i = 0; i < hidden.Count; i++)
                    {
                        string label = hidden[i];
                        if (string.IsNullOrEmpty(label) || ConfigLogShouldSkipString(label))
                        {
                            continue;
                        }

                        map["statusOverlay.hidden." + label] = "true";
                    }

                    break;
                }
            }
        }

        private void ConfigLogTryAddShopBuyPicks(SortedDictionary<string, string> map, List<ShopBuyPickEntry> picks)
        {
            if (picks == null || picks.Count == 0)
            {
                return;
            }

            StringBuilder sb = new StringBuilder();
            for (int i = 0; i < picks.Count; i++)
            {
                ShopBuyPickEntry pick = picks[i];
                if (pick == null || pick.Count <= 0)
                {
                    continue;
                }

                if (sb.Length > 0)
                {
                    sb.Append(',');
                }

                sb.Append(ConfigLogFormatInt(pick.StoreId));
                sb.Append(':');
                sb.Append(ConfigLogFormatInt(pick.SlotId));
                sb.Append(':');
                sb.Append(ConfigLogFormatInt(pick.ItemId));
                sb.Append(':');
                sb.Append(ConfigLogFormatInt(pick.Count));
            }

            if (sb.Length == 0)
            {
                return;
            }

            map["keybinds.shopBuyPicks"] = sb.ToString();
        }

        private void ConfigLogTryAddKeybindField(
            SortedDictionary<string, string> map,
            KeybindConfigData data,
            FieldInfo field,
            string section,
            bool groupOn,
            HashSet<string> loggedFields)
        {
            string name = field.Name;
            if (loggedFields.Contains(name))
            {
                return;
            }

            Type type = field.FieldType;
            object value = this.ConfigLogGetKeybindFieldValue(data, field);

            if (type == typeof(bool))
            {
                bool b = value is bool && (bool)value;
                if (!groupOn || !b)
                {
                    if (name.StartsWith("fpsWatchdog", StringComparison.Ordinal))
                    {
                        map[section + "." + name] = b ? "true" : "false";
                        loggedFields.Add(name);
                    }

                    return;
                }

                map[section + "." + name] = "true";
                loggedFields.Add(name);
                return;
            }

            if (type == typeof(string))
            {
                if (!groupOn)
                {
                    return;
                }

                if (!ConfigLogKeybindStringsWhenGroupOn.Contains(name) && name != "petFeedFoodByPet")
                {
                    return;
                }

                string s = value as string ?? string.Empty;
                if (ConfigLogShouldSkipString(s))
                {
                    return;
                }

                if (string.IsNullOrEmpty(s))
                {
                    return;
                }

                map[section + "." + name] = s;
                loggedFields.Add(name);
                return;
            }

            if (type == typeof(int))
            {
                int i = value is int ? (int)value : 0;
                map[section + "." + name] = ConfigLogFormatInt(i);
                loggedFields.Add(name);
                return;
            }

            if (type == typeof(float))
            {
                float f = value is float ? (float)value : 0f;
                map[section + "." + name] = ConfigLogFormatFloat(f);
                loggedFields.Add(name);
                return;
            }

            if (type == typeof(float[]))
            {
                float[] arr = value as float[];
                if (arr == null || arr.Length == 0)
                {
                    return;
                }

                StringBuilder sb = new StringBuilder();
                for (int i = 0; i < arr.Length; i++)
                {
                    if (i > 0)
                    {
                        sb.Append(',');
                    }

                    sb.Append(ConfigLogFormatFloat(arr[i]));
                }

                map[section + "." + name] = sb.ToString();
                loggedFields.Add(name);
            }
        }

        private static bool ConfigLogValuesEqual(object live, object def)
        {
            if (live == null && def == null)
            {
                return true;
            }

            if (live is float lf && def is float df)
            {
                return Math.Abs(lf - df) < 0.0001f;
            }

            return Equals(live, def);
        }

        private void AppendRadarConfigLogLines(SortedDictionary<string, string> map, RadarConfigData data)
        {
            if (data == null)
            {
                data = new RadarConfigData();
            }

            bool anyBool = false;
            bool anyScalarDiff = false;
            foreach (FieldInfo field in ConfigLogRadarFields)
            {
                if (field.FieldType == typeof(bool))
                {
                    if ((bool)field.GetValue(data))
                    {
                        anyBool = true;
                        break;
                    }

                    continue;
                }

                if (field.FieldType == typeof(List<int>))
                {
                    continue;
                }

                object live = field.GetValue(data);
                object def = field.GetValue(ConfigLogRadarDefaults);
                if (!ConfigLogValuesEqual(live, def))
                {
                    anyScalarDiff = true;
                    break;
                }
            }

            if (!anyBool && !anyScalarDiff)
            {
                return;
            }

            foreach (FieldInfo field in ConfigLogRadarFields)
            {
                string name = field.Name;
                if (field.FieldType == typeof(bool))
                {
                    if ((bool)field.GetValue(data))
                    {
                        map["radar." + name] = "true";
                    }

                    continue;
                }

                if (field.FieldType == typeof(List<int>))
                {
                    if (name == "eventGatherRadarEnabledIds")
                    {
                        List<int> ids = field.GetValue(data) as List<int>;
                        if (ids != null && ids.Count > 0)
                        {
                            map["radar." + name] = ConfigLogJoinInts(ids);
                        }
                    }
                    else if (name == "insectSpeciesFilter" || name == "birdSpeciesFilter")
                    {
                        List<int> ids = field.GetValue(data) as List<int>;
                        map["radar." + name] = ids == null || ids.Count == 0 ? "all" : ConfigLogJoinInts(ids);
                    }

                    continue;
                }

                if (field.FieldType == typeof(int))
                {
                    map["radar." + name] = ConfigLogFormatInt((int)field.GetValue(data));
                }
                else if (field.FieldType == typeof(float))
                {
                    map["radar." + name] = ConfigLogFormatFloat((float)field.GetValue(data));
                }
            }
        }

        private static string ConfigLogJoinInts(List<int> ids)
        {
            StringBuilder sb = new StringBuilder();
            for (int i = 0; i < ids.Count; i++)
            {
                if (i > 0)
                {
                    sb.Append(',');
                }

                sb.Append(ConfigLogFormatInt(ids[i]));
            }

            return sb.ToString();
        }

        private void AppendBirdFarmConfigLogLines(SortedDictionary<string, string> map, BirdFarmConfigData data)
        {
            if (data == null)
            {
                data = new BirdFarmConfigData();
            }

            bool anyBool = false;
            foreach (FieldInfo field in ConfigLogBirdFields)
            {
                if (field.FieldType == typeof(bool) && (bool)field.GetValue(data))
                {
                    anyBool = true;
                    break;
                }
            }

            if (!anyBool)
            {
                return;
            }

            foreach (FieldInfo field in ConfigLogBirdFields)
            {
                string name = field.Name;
                if (field.FieldType == typeof(bool))
                {
                    if ((bool)field.GetValue(data))
                    {
                        map["birdFarm." + name] = "true";
                    }
                }
                else if (field.FieldType == typeof(int))
                {
                    map["birdFarm." + name] = ConfigLogFormatInt((int)field.GetValue(data));
                }
                else if (field.FieldType == typeof(float))
                {
                    map["birdFarm." + name] = ConfigLogFormatFloat((float)field.GetValue(data));
                }
            }
        }

        private void AppendUiThemeConfigLogLines(SortedDictionary<string, string> map, UiThemeConfigData data)
        {
            if (data == null || !data.uiLegacyTextRenderer)
            {
                return;
            }

            map["uiTheme.uiLegacyTextRenderer"] = "true";
        }

        private static readonly System.Text.RegularExpressions.Regex ConfigLogLocationIdPattern =
            new System.Text.RegularExpressions.Regex("^[A-Za-z0-9_-]+$", System.Text.RegularExpressions.RegexOptions.Compiled);

        private void AppendLocationCategoryLogLines(SortedDictionary<string, string> map, List<LocationCategoryEntry> categories)
        {
            if (categories == null)
            {
                return;
            }

            for (int i = 0; i < categories.Count; i++)
            {
                LocationCategoryEntry entry = categories[i];
                if (entry == null || !entry.enabledOnRoute)
                {
                    continue;
                }

                string id = entry.id ?? string.Empty;
                if (!ConfigLogLocationIdPattern.IsMatch(id))
                {
                    id = "category#" + i.ToString(CultureInfo.InvariantCulture);
                }

                map["locations." + id] = "true";
            }
        }


    }
}
