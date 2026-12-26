using System;
using System.Collections.Generic;

namespace HeartopiaMod
{
    public partial class HeartopiaComplete
    {
        internal sealed class LiveFeatureStatusDetail
        {
            public string Label;
            public string Value;
        }

        internal sealed class LiveFeatureStatusEntry
        {
            public string Label;
            public string Summary;
            public List<LiveFeatureStatusDetail> Details;
        }

        // Every label CollectLiveFeatureStatusEntries can emit, in that order. The Settings
        // page lists these; a label missing here still draws, but has no toggle.
        private static readonly string[] StatusOverlayEntryLabels =
        {
            "Radar",
            "Birds",
            "Insects",
            "Foraging",
            "Aura Farm",
            "Combined Farm",
            "Fishing Farm",
            "Insect Farm",
            "Bird Farm",
            "Mass Cook",
            "Auto Cook Assist",
            "Auto Sell",
            "Homeland Farm",
            "Auto Puzzle",
            "Auto-collect finished puzzles",
            "Pet Care",
            "Auto Ice Skating",
            "Ice Skating Seq",
            "Auto Snow",
            "Auto Collect Snowballs",
            "Speed",
            "Noclip",
            "Bypass Overlap",
            "Bird Vacuum",
            "Auto Join Friend",
            "Anti AFK",
            "Fast Bubble Gen",
            "Bubbles Spawn At Player",
            "Auto Collect Bubbles",
            "Aura Farm: Dog Poop",
            "Auto-claim Animal Gifts",
            "Bunny Hop",
            "Analog Move",
            "Skip Show Off",
            "Quiet Popups",
            "Quiet BP Reward Popup",
            "Quiet Animal Cards",
            "Hide Mod UI/ESP In Photos",
            "Auto-Claim Event Rewards",
            "Hide Event Results Panel",
            "Emote Unlock",
            "Duo Unlock",
            "Paint Styles",
            "Free Rotate Unlock",
            "Foraging Anim",
            "Skip Craft/Dye Anim",
            "Auto-learn Recipes",
            "Auto-like Home",
            "Direct Craft Send",
            "Interact Obstacle Bypass",
            "Push Snap Fix",
            "Push Path Clear",
            "Push Obstacle Ahead",
            "Push Out Of Range",
            "Interact Build-Mode Bypass",
            "Pet Height Limit Bypass",
            "Minimap Zoom",
            "Persistent HUD",
            "Stranger Chat Bypass",
            "Chat Translate Unlock",
            "Resort Auto-Confirm",
            "Resort Shop Price Sort",
            "Resort Auto-Repair",
        };

        private static readonly HashSet<string> StatusOverlayEntryLabelSet =
            new HashSet<string>(StatusOverlayEntryLabels, StringComparer.Ordinal);

        // Labels the user turned off on Settings → Status Overlay. Empty = show everything.
        private readonly HashSet<string> statusOverlayHiddenLabels =
            new HashSet<string>(StringComparer.Ordinal);
        private bool statusOverlayCatalogGapLogged;

        private List<LiveFeatureStatusEntry> CollectStatusOverlayEntries()
        {
            List<LiveFeatureStatusEntry> all = this.CollectLiveFeatureStatusEntries();
            if (this.statusOverlayHiddenLabels.Count == 0 && this.statusOverlayCatalogGapLogged)
            {
                return all;
            }

            List<LiveFeatureStatusEntry> shown = new List<LiveFeatureStatusEntry>(all.Count);
            for (int i = 0; i < all.Count; i++)
            {
                LiveFeatureStatusEntry entry = all[i];
                if (entry == null)
                {
                    continue;
                }
                if (!this.statusOverlayCatalogGapLogged
                    && !string.IsNullOrEmpty(entry.Label)
                    && !StatusOverlayEntryLabelSet.Contains(entry.Label))
                {
                    this.statusOverlayCatalogGapLogged = true;
                    ModLogger.Msg("[UguiStatusOverlay] \"" + entry.Label
                        + "\" has no Settings toggle — add it to StatusOverlayEntryLabels");
                }
                if (string.IsNullOrEmpty(entry.Label) || !this.statusOverlayHiddenLabels.Contains(entry.Label))
                {
                    shown.Add(entry);
                }
            }
            return shown;
        }

        private string FormatSpeciesFilterStatus(int count)
        {
            return count.ToString() + " " + this.L("filtered");
        }

        internal List<LiveFeatureStatusEntry> CollectLiveFeatureStatusEntries()
        {
            List<LiveFeatureStatusEntry> entries = new List<LiveFeatureStatusEntry>(24);

            if (this.isRadarActive)
            {
                entries.Add(this.CreateLiveFeatureEntry("Radar", "Active"));
            }

            // Radar → Filter counts. Hidden from the overlay by the Settings → Status Overlay
            // checkboxes (same catalog labels). The in-menu LIVE rail is not filtered by those.
            int birdFilterCount = this.CountDisplayedRadarSpeciesFilter(this.radarBirdSpeciesFilter);
            if (this.radarBirdSpeciesFilter.Count > 0)
            {
                entries.Add(this.CreateLiveFeatureEntry("Birds", this.FormatSpeciesFilterStatus(birdFilterCount)));
            }

            int insectFilterCount = this.CountDisplayedRadarSpeciesFilter(this.radarInsectSpeciesFilter);
            if (this.radarInsectSpeciesFilter.Count > 0)
            {
                entries.Add(this.CreateLiveFeatureEntry("Insects", this.FormatSpeciesFilterStatus(insectFilterCount)));
            }

            if (this.autoFarmActive)
            {
                LiveFeatureStatusEntry foraging = this.CreateLiveFeatureEntry(
                    "Foraging",
                    this.GetForagingModeLabel());
                foraging.Details = new List<LiveFeatureStatusDetail>
                {
                    new LiveFeatureStatusDetail
                    {
                        Label = "Status",
                        Value = this.GetForagingStatusDisplayText(false),
                    },
                };
                entries.Add(foraging);
            }
            else if (this.auraFarmEnabled)
            {
                entries.Add(this.CreateLiveFeatureEntry("Aura Farm", "Running"));
            }

            // Listed BEFORE the three farms it drives: while it is coordinating, the farms' own
            // entries read "Active" even for the two that are paused, and this line is what explains
            // which one actually holds the tool.
            if (CombinedFarmFeature.IsCoordinating)
            {
                entries.Add(this.CreateLiveFeatureEntry(
                    "Combined Farm",
                    CombinedFarmFeature.GetLiveSummary(),
                    ("Targets", CombinedFarmFeature.GetLiveTargets()),
                    ("Tools", CombinedFarmFeature.GetLiveToolDurabilities())));
            }

            if (AutoFishingFarm.IsEnabled)
            {
                entries.Add(this.CreateLiveFeatureEntry(
                    "Fishing Farm",
                    "Active",
                    ("Status", AutoFishingFarm.GetLastStatus()),
                    ("Tool", AutoFishingFarm.GetLastToolStatus()),
                    ("Target", AutoFishingFarm.GetLastTargetStatus())));
            }

            if (InsectNetFarm.IsEnabled)
            {
                entries.Add(this.CreateLiveFeatureEntry(
                    "Insect Farm",
                    "Active",
                    ("Status", InsectNetFarm.GetLastStatus()),
                    ("Tool", InsectNetFarm.GetLastToolStatus()),
                    ("Caught", InsectNetFarm.GetSessionCatchCount().ToString())));
            }

            if (BirdNetFarm.IsEnabled)
            {
                entries.Add(this.CreateLiveFeatureEntry(
                    "Bird Farm",
                    "Active",
                    ("Status", BirdNetFarm.GetLastStatus()),
                    ("Tool", BirdNetFarm.GetLastToolStatus()),
                    ("Caught", BirdNetFarm.GetSessionCatchCount().ToString()),
                    ("Scared", BirdNetFarm.GetSessionScaredCount().ToString())));
            }

            if (this.netCookEnabled)
            {
                string massCookStatus = string.IsNullOrWhiteSpace(this.netCookStatus)
                    ? "Running"
                    : this.netCookStatus;
                entries.Add(this.CreateLiveFeatureEntry("Mass Cook", massCookStatus));
            }

            if (this.netCookAutoAssist)
            {
                int watching = this.netCookAssistTargets.Count;
                entries.Add(this.CreateLiveFeatureEntry(
                    "Auto Cook Assist",
                    watching > 0 ? ("Watching " + watching) : "On"));
            }

            if (this.autoSellEnabled)
            {
                entries.Add(this.CreateLiveFeatureEntry(
                    "Auto Sell",
                    string.IsNullOrWhiteSpace(this.autoSellStatus) ? "Enabled" : this.autoSellStatus));
            }

            if (this.homelandFarmAutoRunning)
            {
                entries.Add(this.CreateLiveFeatureEntry(
                    "Homeland Farm",
                    string.IsNullOrWhiteSpace(this.homelandFarmLastStatus)
                        ? "Running"
                        : this.homelandFarmLastStatus));
            }

            if (this.puzzleAutoEnabled)
            {
                string puzzleStatus = this.puzzleSolveRunning
                    ? "Solving..."
                    : "Waiting for puzzle target...";
                entries.Add(this.CreateLiveFeatureEntry("Auto Puzzle", puzzleStatus));
            }

            if (this.puzzleAutoCollect)
            {
                string collectSummary = string.IsNullOrWhiteSpace(this.puzzleLastCollectStatus)
                    ? ("On · collected " + this.puzzleCollectedCount)
                    : this.puzzleLastCollectStatus;
                entries.Add(this.CreateLiveFeatureEntry("Auto-collect finished puzzles", collectSummary));
            }

            if (this.petPlayAutoCatEnabled || this.petPlayAutoDogEnabled || this.petPlayAutoWashEnabled)
            {
                List<LiveFeatureStatusDetail> petDetails = new List<LiveFeatureStatusDetail>(3);
                if (this.petPlayAutoCatEnabled)
                {
                    petDetails.Add(new LiveFeatureStatusDetail { Label = "Cat Play", Value = "On" });
                }

                if (this.petPlayAutoDogEnabled)
                {
                    petDetails.Add(new LiveFeatureStatusDetail { Label = "Dog Train", Value = "On" });
                }

                if (this.petPlayAutoWashEnabled)
                {
                    petDetails.Add(new LiveFeatureStatusDetail { Label = "Pet Wash", Value = "On" });
                }

                LiveFeatureStatusEntry petCare = this.CreateLiveFeatureEntry("Pet Care", "Active");
                petCare.Details = petDetails;
                entries.Add(petCare);
            }

            if (this.autoIceSkatingEnabled)
            {
                entries.Add(this.CreateLiveFeatureEntry(
                    "Auto Ice Skating",
                    string.IsNullOrWhiteSpace(this.autoIceSkatingLastStatus)
                        ? "Active"
                        : this.autoIceSkatingLastStatus));
            }

            if (this.iceSkatingSequenceCoroutine != null)
            {
                entries.Add(this.CreateLiveFeatureEntry(
                    "Ice Skating Seq",
                    string.IsNullOrWhiteSpace(this.iceSkatingSequenceLastStatus)
                        ? "Running..."
                        : this.iceSkatingSequenceLastStatus));
            }

            if (this.autoSnowEnabled)
            {
                entries.Add(this.CreateLiveFeatureEntry("Auto Snow", "Active"));
            }

            // Auto collect snowballs owns its own toggle and scans machines in the background (it is not
            // part of a sculpt session), so it gets its own row next to Auto Snow — the same shape as
            // Auto Collect Bubbles below.
            if (this.autoSnowCollectEnabled)
            {
                entries.Add(this.CreateLiveFeatureEntry("Auto Collect Snowballs", "Active"));
            }

            if (this.gameSpeed != 1.0f)
            {
                entries.Add(this.CreateLiveFeatureEntry("Speed", string.Format("{0:F1}x", this.gameSpeed)));
            }

            if (this.noclipEnabled)
            {
                entries.Add(this.CreateLiveFeatureEntry("Noclip", "Active"));
            }

            if (this.bypassOverlapEnabled)
            {
                entries.Add(this.CreateLiveFeatureEntry("Bypass Overlap", "Active"));
            }

            if (this.birdVacuumEnabled)
            {
                entries.Add(this.CreateLiveFeatureEntry("Bird Vacuum", "Active"));
            }

            if (this.autoJoinFriendEnabled)
            {
                entries.Add(this.CreateLiveFeatureEntry("Auto Join Friend", "Active"));
            }

            if (this.antiAfkEnabled)
            {
                entries.Add(this.CreateLiveFeatureEntry("Anti AFK", "Active"));
            }

            if (this.fastBubbleGenEnabled)
            {
                entries.Add(this.CreateLiveFeatureEntry("Fast Bubble Gen", "Active"));
            }

            if (this.bubbleSpawnAtPlayerEnabled)
            {
                entries.Add(this.CreateLiveFeatureEntry("Bubbles Spawn At Player", "Active"));
            }

            if (this.autoBubbleCollectEnabled)
            {
                entries.Add(this.CreateLiveFeatureEntry("Auto Collect Bubbles", "Active"));
            }

            if (this.auraFarmEnabled)
            {
                entries.Add(this.CreateLiveFeatureEntry("Aura Farm: Dog Poop", this.GetPetPoopLiveSummary()));
            }

            if (this.IsWildVisitGiftAutoClaimActive)
            {
                entries.Add(this.CreateLiveFeatureEntry("Auto-claim Animal Gifts", this.GetWildVisitGiftLiveSummary()));
            }

            if (this.bunnyHopEnabled)
            {
                entries.Add(this.CreateLiveFeatureEntry("Bunny Hop", "Active"));
            }

            if (this.analogMoveBridgeEnabled)
            {
                entries.Add(this.CreateLiveFeatureEntry("Analog Move", "Active"));
            }

            if (this.skipShowOffAnimations)
            {
                entries.Add(this.CreateLiveFeatureEntry("Skip Show Off", "Active"));
            }

            if (this.quietCongratsPopups)
            {
                entries.Add(this.CreateLiveFeatureEntry("Quiet Popups", "Active"));
            }

            if (this.quietBpPayRewardPopup)
            {
                entries.Add(this.CreateLiveFeatureEntry("Quiet BP Reward Popup", "Active"));
            }

            if (this.quietAnimalCardPopups)
            {
                entries.Add(this.CreateLiveFeatureEntry("Quiet Animal Cards", "Active"));
            }

            if (this.hideModUiInPhotos || this.hideModEspInPhotos)
            {
                // One line for both gates, named for both — the ESP-only case must not read as a UI line.
                entries.Add(this.CreateLiveFeatureEntry("Hide Mod UI/ESP In Photos", "Active"));
            }

            if (this.activityRewardAutoClaim)
            {
                entries.Add(this.CreateLiveFeatureEntry("Auto-Claim Event Rewards", this.GetActivityRewardClaimStatus()));
            }

            if (this.activityHideEndPanel)
            {
                entries.Add(this.CreateLiveFeatureEntry("Hide Event Results Panel", "Active"));
            }

            if (this.emoteUnlockEnabled)
            {
                entries.Add(this.CreateLiveFeatureEntry("Emote Unlock", this.emoteUnlockStatus));
            }

            if (this.friendInteractUnlockEnabled)
            {
                entries.Add(this.CreateLiveFeatureEntry("Duo Unlock", this.friendInteractUnlockStatus));
            }

            if (this.paintStyleUnlockEnabled)
            {
                entries.Add(this.CreateLiveFeatureEntry("Paint Styles", this.paintStyleUnlockStatus));
            }

            if (this.freePlaceRotateUnlockEnabled)
            {
                entries.Add(this.CreateLiveFeatureEntry("Free Rotate Unlock", this.freePlaceRotateUnlockStatus));
            }

            if (this.foragingAnimEnabled && this.autoFarmActive)
            {
                entries.Add(this.CreateLiveFeatureEntry("Foraging Anim", this.foragingAnimStatus));
            }

            if (this.skipCraftDyeAnimations)
            {
                entries.Add(this.CreateLiveFeatureEntry("Skip Craft/Dye Anim", this.craftAnimSkipStatus));
            }

            if (this.autoLearnRecipes)
            {
                entries.Add(this.CreateLiveFeatureEntry("Auto-learn Recipes", this.autoLearnStatus));
            }

            if (this.autoLikeOwnHome)
            {
                entries.Add(this.CreateLiveFeatureEntry("Auto-like Home", this.homeLikeStatus));
            }

            if (this.craftDirectSendEnabled)
            {
                entries.Add(this.CreateLiveFeatureEntry("Direct Craft Send", this.craftDirectSendStatus));
            }

            if (this.interactObstacleBypassEnabled)
            {
                entries.Add(this.CreateLiveFeatureEntry("Interact Obstacle Bypass", this.interactObstacleStatus));
            }

            if (this.pushSnapFixEnabled)
            {
                entries.Add(this.CreateLiveFeatureEntry("Push Snap Fix", this.pushSnapFixStatus));
            }

            if (this.pushPathClearEnabled)
            {
                entries.Add(this.CreateLiveFeatureEntry("Push Path Clear", this.pushPathClearStatus));
            }

            if (this.pushObstacleAheadEnabled)
            {
                entries.Add(this.CreateLiveFeatureEntry("Push Obstacle Ahead", this.pushObstacleAheadStatus));
            }

            if (this.pushOutOfRangeEnabled)
            {
                entries.Add(this.CreateLiveFeatureEntry("Push Out Of Range", this.pushOutOfRangeStatus));
            }

            if (this.interactBuildModeBypassEnabled)
            {
                entries.Add(this.CreateLiveFeatureEntry("Interact Build-Mode Bypass", this.interactBuildModeStatus));
            }

            if (this.petHeightLimitBypassEnabled)
            {
                entries.Add(this.CreateLiveFeatureEntry("Pet Height Limit Bypass", this.petHeightLimitStatus));
            }

            if (this.miniMapZoomEnabled)
            {
                entries.Add(this.CreateLiveFeatureEntry("Minimap Zoom", this.miniMapZoomStatus));
            }

            if (this.persistentHudEnabled)
            {
                entries.Add(this.CreateLiveFeatureEntry("Persistent HUD", this.persistentHudLastStatus));
            }

            if (this.strangerChatBypassEnabled)
            {
                string strangerChatSummary = strangerChatFriendVisibleTrampoline != null
                    ? "Active"
                    : (this.strangerChatHookTried ? "Unavailable" : "Arming");
                entries.Add(this.CreateLiveFeatureEntry("Stranger Chat Bypass", strangerChatSummary));
            }

            if (this.chatForceTranslateEnabled)
            {
                string summary = "Active";
                if (this.chatForceTranslateSentCount > 0)
                {
                    summary = "Sent " + this.chatForceTranslateSentCount + " / ok " + this.chatForceTranslateSucceededCount;
                }

                entries.Add(this.CreateLiveFeatureEntry("Chat Translate Unlock", summary));
            }

            if (this.resortAutoConfirmPlacedEnabled || this.resortAutoConfirmLandEnabled)
            {
                string summary = this.resortAutoConfirmStatus;
                if (this.resortAutoConfirmPlacedEnabled && this.resortAutoConfirmLandEnabled)
                {
                    summary = "placed+land " + summary;
                }
                else if (this.resortAutoConfirmPlacedEnabled)
                {
                    summary = "placed " + summary;
                }
                else
                {
                    summary = "land " + summary;
                }

                entries.Add(this.CreateLiveFeatureEntry("Resort Auto-Confirm", summary));
            }

            if (this.simulationShopPriceSortEnabled)
            {
                entries.Add(this.CreateLiveFeatureEntry("Resort Shop Price Sort", this.simulationShopPriceSortStatus));
            }

            if (this.resortAutoRepairEnabled || this.resortAutoRepairGuestEnabled)
            {
                entries.Add(this.CreateLiveFeatureEntry("Resort Auto-Repair", this.resortAutoRepairStatus));
            }

            return entries;
        }

        private LiveFeatureStatusEntry CreateLiveFeatureEntry(string label, string summary, params (string detailLabel, string detailValue)[] details)
        {
            LiveFeatureStatusEntry entry = new LiveFeatureStatusEntry
            {
                Label = label,
                Summary = summary,
            };

            if (details != null && details.Length > 0)
            {
                entry.Details = new List<LiveFeatureStatusDetail>(details.Length);
                for (int i = 0; i < details.Length; i++)
                {
                    entry.Details.Add(new LiveFeatureStatusDetail
                    {
                        Label = details[i].detailLabel,
                        Value = details[i].detailValue,
                    });
                }
            }

            return entry;
        }

        private int CountLiveFeatureStatusLines(IReadOnlyList<LiveFeatureStatusEntry> entries)
        {
            int lineCount = 0;
            for (int i = 0; i < entries.Count; i++)
            {
                lineCount++;
                List<LiveFeatureStatusDetail> details = entries[i].Details;
                if (details != null)
                {
                    lineCount += details.Count;
                }
            }

            return lineCount;
        }

        private void ConsiderLiveFeatureStatusTextLengths(IReadOnlyList<LiveFeatureStatusEntry> entries, System.Action<string> consider)
        {
            for (int i = 0; i < entries.Count; i++)
            {
                LiveFeatureStatusEntry entry = entries[i];
                consider(entry.Summary);
                List<LiveFeatureStatusDetail> details = entry.Details;
                if (details == null)
                {
                    continue;
                }

                for (int j = 0; j < details.Count; j++)
                {
                    consider(details[j].Value);
                }
            }
        }
    }
}
