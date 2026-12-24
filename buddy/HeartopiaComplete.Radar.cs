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
        private void PopulateRadarConfig(RadarConfigData data)
        {
            data.radarMarkerStyle = this.radarMarkerStyle;
            data.radarMaxDistance = this.radarMaxDistance;
            data.radarDisplayMode = this.radarDisplayMode;
            data.radarGameTrackLimit = this.radarGameTrackLimit;
            data.radarBigMapSpots = this.radarBigMapSpots;
            data.radarPlayerAvatarsAll = this.radarPlayerAvatarsAll;
            // Written as an explicit 0/1 from here on — only a pre-split file can still carry -1.
            data.radarPlayerNamesAll = this.radarPlayerNamesAll ? 1 : 0;
            data.resourceVisualEspEnabled = this.resourceVisualEspEnabled;
            data.resourceVisualEspStyle = this.resourceVisualEspStyle;
            data.resourceVisualEspShowDistance = this.resourceVisualEspShowDistance;
            data.resourceVisualEspShowConnector = this.resourceVisualEspShowConnector;
            data.resourceVisualEspShowOffscreen = this.resourceVisualEspShowOffscreen;
            data.resourceVisualEspShowGroundRing = this.resourceVisualEspShowGroundRing;
            data.resourceVisualEspScale = this.resourceVisualEspScale;
            data.resourceVisualEspOpacity = this.resourceVisualEspOpacity;
            data.resourceVisualEspMaxMarkers = this.resourceVisualEspMaxMarkers;
            data.priorityCapybaraSlab = this.priorityCapybaraSlab;
            data.priorityOakSlab = this.priorityOakSlab;
            data.showMushroomRadar = this.showMushroomRadar;
            data.showOysterMushroomRadar = this.showOysterMushroomRadar;
            data.showButtonMushroomRadar = this.showButtonMushroomRadar;
            data.showPennyBunRadar = this.showPennyBunRadar;
            data.showShiitakeRadar = this.showShiitakeRadar;
            data.showTruffleRadar = this.showTruffleRadar;
            data.showBlueberryRadar = this.showBlueberryRadar;
            data.showRaspberryRadar = this.showRaspberryRadar;
            data.showGlasswortRadar = this.showGlasswortRadar;
            data.showSeaGrapeRadar = this.showSeaGrapeRadar;
            data.showWakameRadar = this.showWakameRadar;
            data.showContaminatedRadar = this.showContaminatedRadar;
            data.showStoneRadar = this.showStoneRadar;
            data.showOreRadar = this.showOreRadar;
            data.showBranchRadar = this.showBranchRadar;
            data.showTreeRadar = this.showTreeRadar;
            data.showRareTreeRadar = this.showRareTreeRadar;
            data.showAppleTreeRadar = this.showAppleTreeRadar;
            data.showOrangeTreeRadar = this.showOrangeTreeRadar;
            data.showBambooRadar = this.showBambooRadar;
            data.showOakOakRadar = this.showOakOakRadar;
            data.showFluoriteRadar = this.showFluoriteRadar;
            data.showWildGiftAnimalRadar = this.showWildGiftAnimalRadar;
            data.showBubbleRadar = this.showBubbleRadar;
            data.showBirdRadar = this.showBirdRadar;
            data.showInsectRadar = this.showInsectRadar;
            data.showFishShadowRadar = this.showFishShadowRadar;
            data.showMeteorRadar = this.showMeteorRadar;
            data.showRepairKitRadar = this.showRepairKitRadar;
            data.showRepairKitAuraRadius = this.showRepairKitAuraRadius;
            data.showPetPoopRadar = this.showPetPoopRadar;
            data.showSnowPileRadar = this.showSnowPileRadar;
            data.showRolyPolyAcornRadar = this.showRolyPolyAcornRadar;
            data.showSantaTrailRadar = this.showSantaTrailRadar;
            data.showOtherPlayersRadar = this.showOtherPlayersRadar;
            data.eventGatherRadarEnabledIds = new List<int>();
            foreach (KeyValuePair<int, bool> entry in this.eventGatherRadarEnabled)
            {
                if (entry.Key > 0 && entry.Value)
                {
                    data.eventGatherRadarEnabledIds.Add(entry.Key);
                }
            }

            data.insectSpeciesFilter = new List<int>(this.radarInsectSpeciesFilterList);
            data.birdSpeciesFilter = new List<int>(this.radarBirdSpeciesFilterList);
            data.insectQuickLiveMode = (int)this.radarInsectQuickLiveMode;
            data.birdQuickLiveMode = (int)this.radarBirdQuickLiveMode;
        }

        private void ApplyRadarConfig(RadarConfigData data)
        {
            if (data == null) return;
            this.radarMarkerStyle = Mathf.Clamp(data.radarMarkerStyle, 0, 2);
            this.radarMaxDistance = Mathf.Clamp(data.radarMaxDistance <= 0f ? 75f : data.radarMaxDistance, 25f, 1000f);
            this.radarDisplayMode = Mathf.Clamp(data.radarDisplayMode, 0, 1);
            this.radarGameTrackLimit = Mathf.Clamp(data.radarGameTrackLimit <= 0 ? 5 : data.radarGameTrackLimit, 1, 30);
            this.radarBigMapSpots = data.radarBigMapSpots;
            this.radarPlayerAvatarsAll = data.radarPlayerAvatarsAll;
            // Pre-split configs have no names key (-1): the one old flag drove BOTH the avatar and the
            // name detours, so inherit it rather than silently dropping real names on upgrade.
            this.radarPlayerNamesAll = (data.radarPlayerNamesAll < 0)
                ? data.radarPlayerAvatarsAll
                : (data.radarPlayerNamesAll != 0);
            this.resourceVisualEspEnabled = data.resourceVisualEspEnabled;
            bool showGroundRing = data.resourceVisualEspShowGroundRing;
            int visualEspStyle = data.resourceVisualEspStyle;
            if (visualEspStyle == 3)
            {
                visualEspStyle = 0;
                showGroundRing = true;
            }

            this.resourceVisualEspStyle = Mathf.Clamp(visualEspStyle, 0, 2);
            this.resourceVisualEspShowDistance = data.resourceVisualEspShowDistance;
            this.resourceVisualEspShowConnector = data.resourceVisualEspShowConnector;
            this.resourceVisualEspShowOffscreen = data.resourceVisualEspShowOffscreen;
            this.resourceVisualEspShowGroundRing = showGroundRing;
            this.resourceVisualEspScale = Mathf.Clamp(data.resourceVisualEspScale <= 0f ? 1f : data.resourceVisualEspScale, 0.8f, 1.5f);
            this.resourceVisualEspOpacity = Mathf.Clamp(data.resourceVisualEspOpacity <= 0f ? 0.92f : data.resourceVisualEspOpacity, 0.35f, 1f);
            this.resourceVisualEspMaxMarkers = Mathf.Clamp(data.resourceVisualEspMaxMarkers <= 0 ? 120 : data.resourceVisualEspMaxMarkers, 20, 200);
            this.priorityCapybaraSlab = data.priorityCapybaraSlab;
            this.priorityOakSlab = data.priorityOakSlab;
            this.showMushroomRadar = data.showMushroomRadar;
            this.showOysterMushroomRadar = data.showOysterMushroomRadar;
            this.showButtonMushroomRadar = data.showButtonMushroomRadar;
            this.showPennyBunRadar = data.showPennyBunRadar;
            this.showShiitakeRadar = data.showShiitakeRadar;
            this.showTruffleRadar = data.showTruffleRadar;
            this.showBlueberryRadar = data.showBlueberryRadar;
            this.showRaspberryRadar = data.showRaspberryRadar;
            this.showGlasswortRadar = data.showGlasswortRadar;
            this.showSeaGrapeRadar = data.showSeaGrapeRadar;
            this.showWakameRadar = data.showWakameRadar;
            this.showContaminatedRadar = data.showContaminatedRadar;
            this.showStoneRadar = data.showStoneRadar;
            this.showOreRadar = data.showOreRadar;
            this.showBranchRadar = data.showBranchRadar;
            this.showTreeRadar = data.showTreeRadar;
            this.showRareTreeRadar = data.showRareTreeRadar;
            this.showAppleTreeRadar = data.showAppleTreeRadar;
            this.showOrangeTreeRadar = data.showOrangeTreeRadar;
            this.showBambooRadar = data.showBambooRadar;
            this.showOakOakRadar = data.showOakOakRadar;
            this.showFluoriteRadar = data.showFluoriteRadar;
            this.showWildGiftAnimalRadar = data.showWildGiftAnimalRadar;
            this.showBubbleRadar = data.showBubbleRadar;
            this.showBirdRadar = data.showBirdRadar;
            this.showInsectRadar = data.showInsectRadar;
            this.showFishShadowRadar = data.showFishShadowRadar;
            this.showMeteorRadar = data.showMeteorRadar;
            this.showRepairKitRadar = data.showRepairKitRadar;
            this.showRepairKitAuraRadius = data.showRepairKitAuraRadius;
            this.showPetPoopRadar = data.showPetPoopRadar;
            this.showSnowPileRadar = data.showSnowPileRadar;
            this.showRolyPolyAcornRadar = data.showRolyPolyAcornRadar;
            this.showSantaTrailRadar = data.showSantaTrailRadar;
            this.showOtherPlayersRadar = data.showOtherPlayersRadar;
            this.EnsureRolyPolyPhotoMarkerRegistered();
            this.EnsureSantaPhotoMarkerRegistered();
            this.eventGatherRadarEnabled.Clear();
            if (data.eventGatherRadarEnabledIds != null)
            {
                for (int i = 0; i < data.eventGatherRadarEnabledIds.Count; i++)
                {
                    int id = data.eventGatherRadarEnabledIds[i];
                    if (id > 0)
                    {
                        this.eventGatherRadarEnabled[id] = true;
                    }
                }
            }

            this.ReplaceRadarSpeciesFilter(data.insectSpeciesFilter, this.radarInsectSpeciesFilterList, this.radarInsectSpeciesFilter);
            this.ReplaceRadarSpeciesFilter(data.birdSpeciesFilter, this.radarBirdSpeciesFilterList, this.radarBirdSpeciesFilter);
            this.radarInsectQuickLiveMode = NormalizeRadarQuickLiveMode(data.insectQuickLiveMode);
            this.radarBirdQuickLiveMode = NormalizeRadarQuickLiveMode(data.birdQuickLiveMode);
            if (this.radarInsectQuickLiveMode != RadarQuickLiveMode.None
                || this.radarBirdQuickLiveMode != RadarQuickLiveMode.None)
            {
                this.radarCollectionFilterDirty = true;
            }
        }

        private string GetRadarSettingsPath()
        {
            return HelperPaths.GetFile("radar_settings.json");
        }

        private void SaveRadarSettings()
        {
            try
            {
                UnifiedConfigData data = this.LoadOrCreateUnifiedConfig();
                this.PopulateAllConfigSections(data);
                this.SaveUnifiedConfig(data);
                ModLogger.Msg("Radar settings saved.");
            }
            catch (Exception ex)
            {
                ModLogger.Msg("Error Saving Radar Settings: " + ex.Message);
                this.AddMenuNotification(this.L("Failed to save radar settings"), new Color(1f, 0.4f, 0.4f));
            }
        }

        private void QueueRadarSettingsSave()
        {
            this.pendingRadarSettingsSave = true;
            this.nextRadarSettingsSaveAt = Time.unscaledTime + 0.6f;
        }

        private void FlushPendingRadarSettingsSave()
        {
            if (!this.pendingRadarSettingsSave || Time.unscaledTime < this.nextRadarSettingsSaveAt)
            {
                return;
            }

            this.pendingRadarSettingsSave = false;
            this.SaveRadarSettings();
        }

        private void LoadRadarSettings()
        {
            this.EnsureRolyPolyPhotoMarkerRegistered();
            this.EnsureSantaPhotoMarkerRegistered();
            try
            {
                UnifiedConfigData config = this.LoadUnifiedConfig();
                if (config != null)
                {
                    this.ApplyRadarConfig(config.Radar);
                    ModLogger.Msg("Radar settings loaded.");
                    return;
                }
                string path = this.GetRadarSettingsPath();
                if (!File.Exists(path)) return;
                string[] lines = File.ReadAllLines(path);
                foreach (string line in lines)
                {
                    if (line.Contains("radarMarkerStyle"))
                    {
                        int v = (int)GetJsonFloat(line, "\"radarMarkerStyle\":");
                        this.radarMarkerStyle = Mathf.Clamp(v, 0, 2);
                    }
                    else if (line.Contains("radarMaxDistance"))
                    {
                        this.radarMaxDistance = Mathf.Clamp(GetJsonFloat(line, "\"radarMaxDistance\":"), 25f, 1000f);
                    }
                    else if (line.Contains("priorityCapybaraSlab"))
                    {
                        this.priorityCapybaraSlab = GetJsonFloat(line, "\"priorityCapybaraSlab\":") != 0f;
                    }
                    else if (line.Contains("priorityOakSlab"))
                    {
                        this.priorityOakSlab = GetJsonFloat(line, "\"priorityOakSlab\":") != 0f;
                    }
                }
                ModLogger.Msg("Radar settings loaded.");
            }
            catch (Exception ex)
            {
                ModLogger.Msg("Error Loading Radar Settings: " + ex.Message);
            }
        }


        private string GetMarkerDisplayTitle(RadarMarkerMetadata metadata)
        {
            if (metadata == null)
            {
                return string.Empty;
            }

            string localizedLabel = this.L(metadata.CanonicalLabel);
            if (this.radarMarkerStyle == 1)
            {
                return localizedLabel;
            }

            return metadata.IsCooldown
                ? metadata.Icon + " " + localizedLabel + " [CD]"
                : metadata.Icon + " " + localizedLabel;
        }

        private string NormalizeRadarIconSpriteKey(string key)
        {
            string normalized = (key ?? string.Empty).Trim().ToLowerInvariant();
            if (normalized.EndsWith(".png", StringComparison.Ordinal))
            {
                normalized = normalized.Substring(0, normalized.Length - 4);
            }
            return normalized;
        }

        private string GetRadarSpeciesIconIndexPath()
        {
            return HelperPaths.GetFile("radar_species_icons.txt", "Cache");
        }

        private void LoadRadarSpeciesIconIndex()
        {
            this.radarStaticIdToIconKey.Clear();
            try
            {
                string path = this.GetRadarSpeciesIconIndexPath();
                if (!File.Exists(path))
                {
                    return;
                }

                foreach (string rawLine in File.ReadAllLines(path))
                {
                    string line = (rawLine ?? string.Empty).Trim();
                    if (string.IsNullOrWhiteSpace(line))
                    {
                        continue;
                    }

                    string[] parts = line.Split(new[] { '|' }, 2);
                    if (parts.Length != 2)
                    {
                        continue;
                    }

                    if (!int.TryParse(parts[0], out int staticId) || staticId <= 0)
                    {
                        continue;
                    }

                    string spriteKey = this.NormalizeRadarIconSpriteKey(parts[1]);
                    if (string.IsNullOrWhiteSpace(spriteKey))
                    {
                        continue;
                    }

                    this.radarStaticIdToIconKey[staticId] = spriteKey;
                }
            }
            catch (Exception ex)
            {
                ModLogger.Msg("[RadarIconESP] Failed to load species icon index: " + ex.Message);
            }
        }

        private void SaveRadarSpeciesIconIndex()
        {
            try
            {
                string path = this.GetRadarSpeciesIconIndexPath();
                List<string> lines = this.radarStaticIdToIconKey
                    .Where(pair => pair.Key > 0 && !string.IsNullOrWhiteSpace(pair.Value))
                    .OrderBy(pair => pair.Key)
                    .Select(pair => pair.Key.ToString() + "|" + pair.Value)
                    .ToList();
                File.WriteAllLines(path, lines);
            }
            catch (Exception ex)
            {
                ModLogger.Msg("[RadarIconESP] Failed to save species icon index: " + ex.Message);
            }
        }

        private void RememberRadarStaticIdIconMapping(int staticId, string spriteKey)
        {
            string normalizedKey = this.NormalizeRadarIconSpriteKey(spriteKey);
            if (staticId <= 0 || string.IsNullOrWhiteSpace(normalizedKey))
            {
                return;
            }

            if (this.radarStaticIdToIconKey.TryGetValue(staticId, out string existing)
                && string.Equals(existing, normalizedKey, StringComparison.OrdinalIgnoreCase))
            {
                return;
            }

            this.radarStaticIdToIconKey[staticId] = normalizedKey;
            this.SaveRadarSpeciesIconIndex();
        }

        private bool TryGetRadarStaticIdIconKey(int staticId, out string spriteKey)
        {
            spriteKey = string.Empty;
            if (staticId <= 0)
            {
                return false;
            }

            return this.radarStaticIdToIconKey.TryGetValue(staticId, out spriteKey) && !string.IsNullOrWhiteSpace(spriteKey);
        }

        private void LogRadarSpeciesDebug(string key, string message, float cooldownSeconds = 4f)
        {
            if (!RadarIconEspDebugLoggingEnabled)
            {
                return;
            }

            if (string.IsNullOrWhiteSpace(key) || string.IsNullOrWhiteSpace(message))
            {
                return;
            }

            float now = Time.unscaledTime;
            if (this.radarSpeciesDebugNextLogAt.TryGetValue(key, out float nextAllowedAt) && now < nextAllowedAt)
            {
                return;
            }

            this.radarSpeciesDebugNextLogAt[key] = now + Mathf.Max(0.5f, cooldownSeconds);
            ModLogger.Msg("[RadarIconESP] " + message);
        }

        private void BubbleRadarLog(string message)
        {
            if (!BubbleRadarDebugLoggingEnabled || string.IsNullOrWhiteSpace(message))
            {
                return;
            }

            ModLogger.Msg("[BubbleRadar] " + message);
        }

        private void BubbleRadarLogThrottled(string key, string message, float cooldownSeconds = 4f)
        {
            if (!BubbleRadarDebugLoggingEnabled || string.IsNullOrWhiteSpace(key) || string.IsNullOrWhiteSpace(message))
            {
                return;
            }

            float now = Time.unscaledTime;
            if (this.bubbleRadarDebugNextLogAt.TryGetValue(key, out float nextAllowedAt) && now < nextAllowedAt)
            {
                return;
            }

            this.bubbleRadarDebugNextLogAt[key] = now + Mathf.Max(0.5f, cooldownSeconds);
            ModLogger.Msg("[BubbleRadar] " + message);
        }

        private string TryGetRadarIconKeyFromTargetName(string canonicalLabel, GameObject targetObject)
        {
            if (targetObject == null)
            {
                return string.Empty;
            }

            string rawName = (targetObject.name ?? string.Empty).Trim().ToLowerInvariant();
            if (string.IsNullOrWhiteSpace(rawName))
            {
                return string.Empty;
            }

            string normalizedName = rawName.Replace("(clone)", string.Empty).Trim();
            if (normalizedName.EndsWith("_t", StringComparison.Ordinal))
            {
                normalizedName = normalizedName.Substring(0, normalizedName.Length - 2);
            }

            // ⚠️ EVERY world bird and insect is spawned as "<prefab>_dots", and NO icon is named that
            // way — `icon_index.tsv` has 0 keys containing "_dots" against 227 plain
            // `ui_item_normal_p_insect_insect*`. So the derived key missed by one suffix and the
            // marker fell back to the generic category picture.
            //
            // Why it looked like "only the NEW species are broken": `radarStaticIdToIconKey` is a
            // LEARNED cache (radar_species_icons.txt), and nothing in the radar writes to it — it is
            // filled by the backpack/AutoSell/GameIcons pipelines. So every species already CAUGHT
            // had a correct cached icon and only the ones never held fell through to this path.
            //
            // The prefab number is NOT the staticId and cannot be computed from it: 83 of the 150
            // Insect rows disagree (51231 -> p_insect_insect1601, 51215 -> p_insect_insect221, and
            // p_insect_insect231 belongs to 51235). The object name is the only thing that names the
            // prefab directly, which is exactly why this path exists — it just has to shed "_dots".
            if (normalizedName.EndsWith("_dots", StringComparison.Ordinal))
            {
                normalizedName = normalizedName.Substring(0, normalizedName.Length - 5);
            }

            switch ((canonicalLabel ?? string.Empty).Trim())
            {
                case "Bird":
                    if (normalizedName.StartsWith("p_bird_bird", StringComparison.Ordinal))
                    {
                        return normalizedName;
                    }
                    break;
                case "Insect":
                    if (normalizedName.StartsWith("p_insect_insect", StringComparison.Ordinal))
                    {
                        if (normalizedName.IndexOf("_aquarium", StringComparison.Ordinal) >= 0)
                        {
                            return normalizedName;
                        }
                        return normalizedName;
                    }
                    break;
            }

            return string.Empty;
        }

        private IEnumerable<string> GetRadarIconKeyCandidates(string canonicalLabel, string specificIconKey)
        {
            HashSet<string> seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            List<string> candidates = new List<string>();

            void Add(string value)
            {
                string normalized = this.NormalizeRadarIconSpriteKey(value);
                if (string.IsNullOrWhiteSpace(normalized) || !seen.Add(normalized))
                {
                    return;
                }
                candidates.Add(normalized);
            }

            Add(specificIconKey);
            Add(this.GetRadarIconSpriteKey(canonicalLabel));

            // Snow Pile fallback: the snowball item icon may not be loaded in a town scene, so
            // the Snow sculpting hobby theme icon (AtlasEnum.Theme sprite ui_theme_icon_160) is
            // the next candidate — cropped out of its SpriteAtlas like the ui_dynamic_ keys.
            if (string.Equals((canonicalLabel ?? string.Empty).Trim(), "Snow Pile", StringComparison.Ordinal))
            {
                Add("ui_theme_icon_160");
            }

            if (!string.IsNullOrWhiteSpace(specificIconKey))
            {
                string key = this.NormalizeRadarIconSpriteKey(specificIconKey);
                if (key.EndsWith("_t", StringComparison.Ordinal))
                {
                    Add(key.Substring(0, key.Length - 2));
                }
                if (key.IndexOf("_aquarium", StringComparison.Ordinal) >= 0)
                {
                    Add(key.Replace("_aquarium", string.Empty));
                }

                if (key.StartsWith("p_bird_bird", StringComparison.Ordinal))
                {
                    string suffix = key.Substring("p_bird_bird".Length);
                    if (!string.IsNullOrWhiteSpace(suffix))
                    {
                        Add("p_birdphoto_birdphoto" + suffix);
                    }
                }
                else if (key.StartsWith("p_birdphoto_birdphoto", StringComparison.Ordinal))
                {
                    string suffix = key.Substring("p_birdphoto_birdphoto".Length);
                    if (!string.IsNullOrWhiteSpace(suffix))
                    {
                        Add("p_bird_bird" + suffix);
                    }
                }
            }

            return candidates;
        }

        private bool TryResolveRadarTargetSpecificIconKey(string canonicalLabel, GameObject targetObject, out string spriteKey)
        {
            spriteKey = string.Empty;
            if (targetObject == null)
            {
                return false;
            }

            int staticId = 0;
            uint netId = 0U;
            string debugType = (canonicalLabel ?? string.Empty).Trim();
            switch ((canonicalLabel ?? string.Empty).Trim())
            {
                case "Bird":
                    if (!this.TryResolveBirdStaticIdFromGameObject(targetObject, out staticId, out _)
                        && this.TryResolveBirdNetId(targetObject, out uint birdNetId, out _))
                    {
                        netId = birdNetId;
                        staticId = this.TryGetEntityStaticId(birdNetId);
                    }
                    else
                    {
                        this.TryResolveBirdNetId(targetObject, out netId, out _);
                    }
                    break;
                case "Insect":
                    if (this.TryResolveInsectNetId(targetObject, out uint insectNetId, out _))
                    {
                        netId = insectNetId;
                        staticId = this.TryGetEntityStaticId(insectNetId);
                    }
                    break;
            }

            if (this.TryGetRadarStaticIdIconKey(staticId, out spriteKey))
            {
                this.LogRadarSpeciesDebug(
                    debugType + "|mapped|" + staticId.ToString(),
                    debugType + " icon mapped: staticId=" + staticId + " netId=" + netId + " key=" + spriteKey);
                return true;
            }

            string nameDerivedKey = this.TryGetRadarIconKeyFromTargetName(canonicalLabel, targetObject);
            if (!string.IsNullOrWhiteSpace(nameDerivedKey))
            {
                spriteKey = nameDerivedKey;
                this.LogRadarSpeciesDebug(
                    debugType + "|name-derived|" + nameDerivedKey,
                    debugType + " icon candidate from object name: netId=" + netId + " key=" + nameDerivedKey);
                return true;
            }

            if (staticId > 0 || netId > 0U)
            {
                this.LogRadarSpeciesDebug(
                    debugType + "|unmapped|" + staticId.ToString() + "|" + netId.ToString(),
                    debugType + " icon fallback: staticId=" + staticId + " netId=" + netId + " reason=no species icon mapping");
            }
            else if (!string.IsNullOrWhiteSpace(debugType))
            {
                string objectName = targetObject.name ?? "unknown";
                this.LogRadarSpeciesDebug(
                    debugType + "|unresolved|" + objectName,
                    debugType + " icon fallback: could not resolve target identity from object=" + objectName,
                    6f);
            }

            return false;
        }

        private string GetRadarIconSpriteKey(string canonicalLabel)
        {
            switch ((canonicalLabel ?? string.Empty).Trim())
            {
                case "Oyster":
                    return "p_gather_pleurotus_00";
                case "Button":
                    return "p_gather_tricholoma_00";
                case "Penny Bun":
                    return "p_gather_boletus_00";
                case "Shiitake":
                    return "p_gather_shiitake_00";
                case "Truffle":
                case "Black Truffle":
                    return "p_gather_truffle_00";
                case "Honey Mushroom":
                    return "p_gather_honeyfungus_00";
                case "Hollow Tree":
                    return "p_dynamicbush_deadtree_00_step1";
                case "Blueberry":
                    return "p_fruit_blueberry";
                case "Raspberry":
                    return "p_fruit_raspberry";
                case "Glasswort":
                    return "p_gather_seaasparagus_00";
                case "Sea Grape":
                    return "p_gather_seagrape_00";
                case "Wakame":
                    return "p_dynamicbush_wakame_00";
                case "Contaminated":
                    // No item icon exists for sea-clean pollutants (world objects p_contaminant_seastone_*).
                    // The furniture/decoration garbage icon's bundle isn't loaded in the sea scene, so borrow
                    // a seashell from theme/gather/shell/ — SAME icon-bundle family as the berries/underwater
                    // gatherables that already load here (scallop = a recognizable seashell). Falls back to the
                    // hazard diamond while it loads.
                    return "p_gather_decadopecten_step00";
                // Pickable.normalPrefabId of Entity 7100 (oversea_tables Pickable table) - the bag-item icon
                // ui_item_normal_p_dogpoop_dogpoop001 exists in the icon index.
                case "Dog Poop":
                    return "p_dogpoop_dogpoop001";
                // Snowball item (staticId 5100, oversea_tables Snowball table): normalPrefabId
                // p_snowball_ball_1 -> ui_item_normal_p_snowball_ball_1 exists in the icon index.
                case "Snow Pile":
                    return "p_snowball_ball_1";
                // The game's own animal map paw — an atlas sprite, not an item icon, so the loader
                // crops it out of its SpriteAtlas (TryGetRadarIconFromSpriteAtlas).
                case "Gift Animal":
                    return WildVisitGiftIconSpriteName;
                case "Stone":
                    return "p_material_stone1";
                case "Ore":
                    return "p_material_stone2";
                // Material.normalPrefabId of the two roaming drops: 40006 Roaming Oak Timber and
                // 40026 Flawless Fluorite — same ui_item_normal_* family as the stones above.
                case "Oak-Oak":
                    return "p_material_wood3";
                case "Flawless Fluorite":
                    return "p_material_stone3";
                // Material.normalPrefabId of item 40001 (oversea_tables Material table) — same
                // ui_item_normal_* family as the stone/bamboo keys above, so the direct loader
                // fetches it like any other radar icon.
                case "Branch":
                    return "p_material_branch";
                case "Tree":
                    return "tree";
                case "Rare Tree":
                    return "rare_tree";
                // Material.normalPrefabId of item 40033 (oversea_tables Material table).
                case "Bamboo":
                    return "p_material_bamboo1";
                case "Apple Tree":
                    return "p_fruit_apple";
                case "Mandarin Tree":
                    return "p_fruit_citrus";
                default:
                    return this.EventGatherMeshForLabel(canonicalLabel) ?? string.Empty;
            }
        }

        private Texture2D GetRadarIconFallbackTexture(string canonicalLabel)
        {
            string key = "fallback:" + ((canonicalLabel ?? "unknown").Trim().ToLowerInvariant());
            if (this.radarIconEspTextures.TryGetValue(key, out Texture2D cached) && cached != null)
            {
                return cached;
            }

            switch ((canonicalLabel ?? string.Empty).Trim())
            {
                case "Tree":
                    return this.CreateRadarIconFallbackTexture(key, new Color(0.28f, 0.72f, 0.34f), new Color(0.43f, 0.24f, 0.08f), false, false, true);
                case "Rare Tree":
                    return this.CreateRadarIconFallbackTexture(key, new Color(0.92f, 0.78f, 0.25f), new Color(0.43f, 0.24f, 0.08f), true, false, true);
                case "Bamboo":
                    return this.CreateRadarIconFallbackTexture(key, new Color(0.45f, 0.9f, 0.5f), new Color(0.16f, 0.45f, 0.2f), false, false, true);
                case "Branch":
                    return this.CreateRadarIconFallbackTexture(key, new Color(0.80f, 0.64f, 0.38f), new Color(0.36f, 0.24f, 0.10f), false, false, true);
                case "Bubble":
                    return this.CreateRadarIconFallbackTexture(key, new Color(0.58f, 0.88f, 1f, 0.95f), new Color(0.24f, 0.56f, 0.94f, 0.85f), true, false, false);
                case "Bird":
                    return this.CreateRadarIconFallbackTexture(key, new Color(0.96f, 0.88f, 0.34f), new Color(1f, 0.98f, 0.7f), false, true, false);
                case "Insect":
                    return this.CreateRadarIconFallbackTexture(key, new Color(1f, 0.65f, 0.2f), new Color(0.54f, 0.24f, 0.05f), false, true, false);
                case "Fish Shadow":
                    return this.CreateRadarIconFallbackTexture(key, new Color(0.26f, 0.72f, 1f), new Color(0.08f, 0.3f, 0.55f), false, false, false);
                case "Meteor":
                    return this.CreateRadarIconFallbackTexture(key, new Color(1f, 0.55f, 0.15f), new Color(0.98f, 0.83f, 0.36f), false, true, false);
                case "Dog Poop":
                    return this.CreateRadarIconFallbackTexture(key, new Color(0.55f, 0.36f, 0.18f), new Color(0.3f, 0.18f, 0.08f), false, false, false);
                // NOTE: no "Contaminated" fallback on purpose — a fallback texture gets cached permanently
                // in metadata.ResourceVisualEspIconTexture on the first frame and short-circuits the async
                // game-icon (seashell) load. Returning null → the badge shows during load, then the real icon.
                default:
                    return null;
            }
        }

        // Crop one packed sprite out of whichever loaded SpriteAtlas holds it (e.g. the Map atlas, which is
        // up whenever the minimap is). Throttled per key through radarIconEspRetryAt; the result is cached
        // in radarIconEspTextures like every other radar icon. The crop is a UV-space Blit into a
        // sprite-sized RenderTexture and a full read of that — no pixel-rect math against the page, so
        // the platform's RenderTexture origin cannot flip or offset it.
        private bool TryGetRadarIconFromSpriteAtlas(string spriteName, out Texture2D texture)
        {
            texture = null;
            if (string.IsNullOrEmpty(spriteName))
            {
                return false;
            }

            if (this.radarIconEspRetryAt.TryGetValue(spriteName, out float retryAt) && Time.unscaledTime < retryAt)
            {
                return false;
            }

            this.radarIconEspRetryAt[spriteName] = Time.unscaledTime + 5f;
            try
            {
                var atlases = Resources.FindObjectsOfTypeAll<UnityEngine.U2D.SpriteAtlas>();
                if (atlases == null)
                {
                    return false;
                }

                for (int i = 0; i < atlases.Length; i++)
                {
                    UnityEngine.U2D.SpriteAtlas atlas = atlases[i];
                    if (atlas == null || atlas.spriteCount <= 0)
                    {
                        continue;
                    }

                    Sprite sprite = atlas.GetSprite(spriteName); // a clone — destroyed below
                    if (sprite == null)
                    {
                        continue;
                    }

                    try
                    {
                        Texture2D page = sprite.texture;
                        if (page == null || page.width <= 0 || page.height <= 0)
                        {
                            continue;
                        }

                        Rect r = sprite.textureRect;
                        int w = Mathf.Max(1, Mathf.RoundToInt(r.width));
                        int h = Mathf.Max(1, Mathf.RoundToInt(r.height));
                        RenderTexture rt = RenderTexture.GetTemporary(w, h, 0, RenderTextureFormat.ARGB32);
                        RenderTexture previous = RenderTexture.active;
                        Texture2D copy;
                        try
                        {
                            Graphics.Blit(page, rt,
                                new Vector2(r.width / page.width, r.height / page.height),
                                new Vector2(r.x / page.width, r.y / page.height));
                            RenderTexture.active = rt;
                            copy = new Texture2D(w, h, TextureFormat.RGBA32, false);
                            copy.ReadPixels(new Rect(0, 0, w, h), 0, 0);
                            copy.Apply();
                        }
                        finally
                        {
                            RenderTexture.active = previous;
                            RenderTexture.ReleaseTemporary(rt);
                        }

                        copy.hideFlags = HideFlags.DontUnloadUnusedAsset;
                        copy.wrapMode = TextureWrapMode.Clamp;
                        copy.filterMode = FilterMode.Bilinear;
                        this.radarIconEspTextures[spriteName] = copy;
                        this.radarIconEspRetryAt.Remove(spriteName);
                        FeatureLog.Once("RadarIconESP", "atlas:" + spriteName, "cropped '" + spriteName + "' (" + w + "x" + h
                            + ") from atlas '" + atlas.name + "' rotation=" + sprite.packingRotation);
                        texture = copy;
                        return true;
                    }
                    finally
                    {
                        UnityEngine.Object.Destroy(sprite);
                    }
                }
            }
            catch (Exception ex)
            {
                FeatureLog.Fail("RadarIconESP", "atlas crop for '" + spriteName + "' failed: " + ex.GetType().Name + ": " + ex.Message);
            }

            return false;
        }

        private bool TryResolveRadarIconFromLoadedSprites(string spriteKey, out Texture2D texture)
        {
            texture = null;
            try
            {
                string normalizedTarget = this.NormalizeAutoSellMatchKey(this.NormalizeRadarIconSpriteKey(spriteKey));
                if (string.IsNullOrWhiteSpace(normalizedTarget))
                {
                    return false;
                }

                Sprite[] sprites = Resources.FindObjectsOfTypeAll<Sprite>();
                if (sprites == null || sprites.Length == 0)
                {
                    return false;
                }

                for (int i = 0; i < sprites.Length; i++)
                {
                    Sprite sprite = sprites[i];
                    if (sprite == null || string.IsNullOrWhiteSpace(sprite.name))
                    {
                        continue;
                    }

                    string normalizedName = this.NormalizeAutoSellMatchKey(this.NormalizeRadarIconSpriteKey(sprite.name));
                    if (!string.Equals(normalizedName, normalizedTarget, StringComparison.OrdinalIgnoreCase))
                    {
                        continue;
                    }

                    Texture2D copy = this.CopySpriteTexture(sprite, "[RadarIconESP]");
                    if (copy == null)
                    {
                        continue;
                    }

                    texture = copy;
                    return true;
                }
            }
            catch
            {
            }

            return false;
        }

        private bool TryGetRadarIconTexture(string canonicalLabel, out Texture2D texture)
        {
            return this.TryGetRadarIconTexture(canonicalLabel, string.Empty, out texture);
        }

        private bool TryGetRadarIconTexture(string canonicalLabel, string specificIconKey, out Texture2D texture)
        {
            texture = null;
            foreach (string spriteKey in this.GetRadarIconKeyCandidates(canonicalLabel, specificIconKey))
            {
                string normalizedKey = this.NormalizeRadarIconSpriteKey(spriteKey);
                if (this.radarIconEspTextures.TryGetValue(normalizedKey, out texture) && texture != null)
                {
                    return true;
                }

                // Atlas sprites (ui_dynamic_*, ui_theme_icon_*) are not item icons: none of the item
                // loaders below can fetch them, and the loaded-sprite scan would copy the WHOLE atlas
                // page (CopySpriteTexture copies sprite.texture, which for a packed sprite is the
                // page). Crop them out of their SpriteAtlas instead, and never fall through to those
                // paths.
                if (normalizedKey.StartsWith("ui_dynamic_", StringComparison.Ordinal)
                    || normalizedKey.StartsWith("ui_theme_icon_", StringComparison.Ordinal))
                {
                    if (this.TryGetRadarIconFromSpriteAtlas(normalizedKey, out texture))
                    {
                        return true;
                    }

                    continue;
                }

                // Direct game loads land in the shared texture dictionary under the same
                // normalized keys — pick them up as soon as the async load completes.
                if (this.autoSellBagItemTextures.TryGetValue(normalizedKey, out texture) && texture != null)
                {
                    this.radarIconEspTextures[normalizedKey] = texture;
                    this.radarIconEspRetryAt.Remove(normalizedKey);
                    return true;
                }

                float nextRetryAt;
                if (!this.radarIconEspRetryAt.TryGetValue(normalizedKey, out nextRetryAt) || Time.unscaledTime >= nextRetryAt)
                {
                    if (this.TryLoadEmbeddedItemIcon(normalizedKey, out texture) && texture != null)
                    {
                        this.radarIconEspTextures[normalizedKey] = texture;
                        this.radarIconEspRetryAt.Remove(normalizedKey);
                        return true;
                    }

                    // Async direct load from the game's asset pipeline (request-once, throttled
                    // inside); the shared-dict check above picks it up on a later pass.
                    this.RequestGameItemIconByIconName(normalizedKey, normalizedKey);

                    if (this.TryResolveRadarIconFromLoadedSprites(normalizedKey, out texture) && texture != null)
                    {
                        this.radarIconEspTextures[normalizedKey] = texture;
                        this.radarIconEspRetryAt.Remove(normalizedKey);
                        return true;
                    }

                    this.radarIconEspRetryAt[normalizedKey] = Time.unscaledTime + 5f;
                }
            }

            // A species key is already requested (variant owls/bats included). The category
            // diamond below is cached forever by the ESP the moment it is returned — the same
            // reason Contaminated has no fallback. Leave the badge up until the portrait lands.
            if (!string.IsNullOrWhiteSpace(specificIconKey))
            {
                texture = null;
                return false;
            }

            texture = this.GetRadarIconFallbackTexture(canonicalLabel);
            return texture != null;
        }

        // NOTE: an IMGUI `DrawRadarIconEspOverlay` used to live here — a second, screen-space
        // implementation of the icon marker style. It had no callers: `radarMarkerStyle == 2` is
        // served by the world-space path (see below in this file), which superseded it. Deleted with
        // the IMGUI retirement; `TryGetRadarIconTexture` survives because the ESP beacon tags and the
        // world-space markers both still use it.

        private RadarMarkerMetadata GetMarkerMetadata(GameObject marker)
        {
            if (marker == null)
            {
                return null;
            }

            RadarMarkerMetadata metadata;
            if (this.markerMetadataById.TryGetValue(marker.GetInstanceID(), out metadata))
            {
                return metadata;
            }

            return null;
        }

        private void SetMarkerMetadata(GameObject marker, RadarMarkerMetadata metadata)
        {
            if (marker == null || metadata == null)
            {
                return;
            }

            this.markerMetadataById[marker.GetInstanceID()] = metadata;
        }

        private void RemoveMarkerMetadata(GameObject marker)
        {
            if (marker == null)
            {
                return;
            }

            this.markerMetadataById.Remove(marker.GetInstanceID());
        }

        private string GetMarkerCanonicalLabel(GameObject marker)
        {
            RadarMarkerMetadata metadata = this.GetMarkerMetadata(marker);
            if (metadata != null && !string.IsNullOrEmpty(metadata.CanonicalLabel))
            {
                return metadata.CanonicalLabel;
            }

            TextMesh label = marker != null ? marker.GetComponentInChildren<TextMesh>() : null;
            if (label == null || string.IsNullOrEmpty(label.text))
            {
                return string.Empty;
            }

            string[] lines = label.text.Split(new char[] { '\n' }, StringSplitOptions.None);
            string firstLine = lines.Length > 0 ? lines[0] : label.text;
            if (firstLine.EndsWith(" [CD]", StringComparison.Ordinal))
            {
                firstLine = firstLine.Substring(0, firstLine.Length - 5);
            }

            int firstSpace = firstLine.IndexOf(' ');
            if (firstSpace >= 0 && firstSpace < firstLine.Length - 1)
            {
                firstLine = firstLine.Substring(firstSpace + 1);
            }

            return firstLine.Trim();
        }

        private bool IsMarkerOnCooldown(GameObject marker)
        {
            RadarMarkerMetadata metadata = this.GetMarkerMetadata(marker);
            if (metadata != null)
            {
                return metadata.IsCooldown;
            }

            TextMesh label = marker != null ? marker.GetComponentInChildren<TextMesh>() : null;
            return label != null && !string.IsNullOrEmpty(label.text) && label.text.Contains("[CD]");
        }


        private Texture2D CreateRadarIconFallbackTexture(string key, Color primary, Color secondary, bool ring = false, bool diamond = false, bool addStem = false)
        {
            Texture2D texture = new Texture2D(32, 32, TextureFormat.RGBA32, false);
            texture.hideFlags = HideFlags.DontUnloadUnusedAsset;
            texture.wrapMode = TextureWrapMode.Clamp;
            texture.filterMode = FilterMode.Bilinear;

            Vector2 center = new Vector2(15.5f, 15.5f);
            for (int y = 0; y < 32; y++)
            {
                for (int x = 0; x < 32; x++)
                {
                    Color pixel = Color.clear;
                    float dx = x - center.x;
                    float dy = y - center.y;
                    float distance = Mathf.Sqrt(dx * dx + dy * dy);
                    float manhattan = Mathf.Abs(dx) + Mathf.Abs(dy);

                    if (diamond)
                    {
                        if (manhattan <= 10.5f)
                        {
                            pixel = primary;
                        }
                        if (manhattan <= 4.5f)
                        {
                            pixel = secondary;
                        }
                    }
                    else if (ring)
                    {
                        if (distance <= 11f && distance >= 7.5f)
                        {
                            pixel = primary;
                        }
                        else if (distance < 7.5f)
                        {
                            pixel = secondary;
                        }
                    }
                    else
                    {
                        if (distance <= 11f)
                        {
                            pixel = primary;
                        }
                        if (distance <= 5.5f)
                        {
                            pixel = secondary;
                        }
                    }

                    if (addStem && x >= 13 && x <= 18 && y >= 20 && y <= 30)
                    {
                        pixel = secondary;
                    }

                    texture.SetPixel(x, y, pixel);
                }
            }

            texture.Apply();
            this.radarIconEspTextures[key] = texture;
            return texture;
        }


        private void ResetRadarSettingsToDefaults()
        {
            this.radarMaxDistance = 75f;
            this.radarDisplayMode = 0;
            this.radarGameTrackLimit = 5;
            this.radarBigMapSpots = false;
            // radarPlayerAvatarsAll / radarPlayerNamesAll are deliberately NOT reset here: their controls
            // moved to Features -> Main, and a reset button should only clear the page it lives on. They
            // still ride in RadarConfigData purely for persistence.
            this.resourceVisualEspEnabled = true;
            this.resourceVisualEspStyle = 0;
            this.resourceVisualEspShowDistance = true;
            this.resourceVisualEspShowConnector = true;
            this.resourceVisualEspShowOffscreen = true;
            this.resourceVisualEspShowGroundRing = false;
            this.resourceVisualEspScale = 1f;
            this.resourceVisualEspOpacity = 0.92f;
            this.resourceVisualEspMaxMarkers = 120;
            this.QueueRadarSettingsSave();

            if (this.isRadarActive)
            {
                this.lastScanTime = 0f;
                this.bubbleRadarForceRefresh = true;
            }

            this.AddMenuNotification("Radar settings reset", new Color(0.55f, 0.88f, 1f));
        }


        private void CloseAllRadarDropdowns()
        {
            this.radarMushroomsDropdownOpen = false;
            this.radarBerriesDropdownOpen = false;
            this.radarEventsDropdownOpen = false;
            this.radarResourcesDropdownOpen = false;
            this.radarTreesDropdownOpen = false;
            this.radarDailyDropdownOpen = false;
            this.radarMiscDropdownOpen = false;
        }


        private string GetRadarSelectionSummary(List<string> selected)
        {
            if (selected == null || selected.Count == 0)
            {
                return this.L("None");
            }

            string joined = string.Join(", ", selected.Select(new Func<string, string>(this.L)).ToArray());
            const int maxLen = 30;
            if (joined.Length <= maxLen)
            {
                return joined;
            }

            return joined.Substring(0, maxLen - 3) + "...";
        }

        private void RemoveTrackedMarkersByNameContains(string targetNamePart)
        {
            if (string.IsNullOrEmpty(targetNamePart) || this.radarContainer == null)
            {
                return;
            }

            List<GameObject> markersToDestroy = new List<GameObject>();
            List<int> trackedIdsToRemove = new List<int>();

            foreach (KeyValuePair<int, GameObject> entry in this.trackedObjectMarkers)
            {
                GameObject marker = entry.Value;
                if (marker == null || !marker.name.StartsWith("TrackedMarker_"))
                {
                    continue;
                }

                GameObject target = null;
                foreach (KeyValuePair<GameObject, GameObject> mapping in this.markerToTarget)
                {
                    if (mapping.Key == marker)
                    {
                        target = mapping.Value;
                        break;
                    }
                }

                if (target != null && target.name.ToLower().Contains(targetNamePart))
                {
                    markersToDestroy.Add(marker);
                    trackedIdsToRemove.Add(entry.Key);
                }
            }

            foreach (GameObject marker in markersToDestroy)
            {
                this.markerToTarget.Remove(marker);
                Object.Destroy(marker);
            }

            foreach (int id in trackedIdsToRemove)
            {
                this.trackedObjectMarkers.Remove(id);
            }
        }

        private bool TryResolveManagedBubbleMarker(object bubbleComponent, out int markerId, out Vector3 position)
        {
            markerId = 0;
            position = Vector3.zero;
            if (bubbleComponent == null)
            {
                return false;
            }

            object componentData = this.TryGetManagedMemberValue(bubbleComponent, "ComponentData")
                ?? this.TryGetManagedMemberValue(bubbleComponent, "_componentData")
                ?? this.TryGetManagedMemberValue(bubbleComponent, "componentData");
            if (componentData == null)
            {
                return false;
            }

            int bubbleId = this.TryReadIntMember(componentData, "bubbleId", out int resolvedBubbleId) ? resolvedBubbleId : 0;
            uint netId = 0U;
            object entityObj = this.TryGetManagedMemberValue(bubbleComponent, "entity");
            if (entityObj != null)
            {
                if (!this.TryReadManagedNetIdMember(entityObj, "netId", out netId))
                {
                    this.TryInvokeManagedNetIdMethod(entityObj, "GetNetId", out netId);
                }

                if (this.TryGetObjectMember(entityObj, "position", out object entityPositionObj) && entityPositionObj is Vector3 entityPosition && entityPosition != Vector3.zero)
                {
                    position = entityPosition;
                }
                else if (this.TryGetObjectMember(entityObj, "worldPosition", out object entityWorldPositionObj) && entityWorldPositionObj is Vector3 entityWorldPosition && entityWorldPosition != Vector3.zero)
                {
                    position = entityWorldPosition;
                }
            }

            if (position == Vector3.zero && this.TryGetObjectMember(bubbleComponent, "transform", out object transformObj) && transformObj is Transform componentTransform && componentTransform != null)
            {
                position = componentTransform.position;
            }

            if (position == Vector3.zero && this.TryGetObjectMember(componentData, "bornPosition", out object bornPositionObj) && bornPositionObj is Vector3 bornPosition && bornPosition != Vector3.zero)
            {
                position = bornPosition;
            }

            if (position == Vector3.zero && this.TryGetObjectMember(componentData, "tarPosition", out object targetPositionObj) && targetPositionObj is Vector3 targetPosition && targetPosition != Vector3.zero)
            {
                position = targetPosition;
            }

            if (position == Vector3.zero && netId != 0U)
            {
                if (!this.TryGetEntityPositionByNetIdMono(netId, out position))
                {
                    this.TryGetEntityPositionByNetId(netId, out position);
                }
            }

            if (netId != 0U)
            {
                markerId = unchecked((int)netId);
            }
            else if (bubbleId != 0)
            {
                markerId = bubbleId;
            }
            else if (this.TryReadFloatMember(componentData, "bubbleLocationID", out float bubbleLocationId) && Math.Abs(bubbleLocationId) > 0.001f)
            {
                markerId = Mathf.RoundToInt(bubbleLocationId * 1000f);
            }

            if (markerId == 0 && position != Vector3.zero)
            {
                markerId = (Mathf.RoundToInt(position.x * 10f) * 397) ^ Mathf.RoundToInt(position.z * 10f);
            }

            return markerId != 0 && position != Vector3.zero;
        }

        private bool TryResolveAuraMonoBubbleEntityMarker(IntPtr entityObj, out int markerId, out Vector3 position)
        {
            markerId = 0;
            position = Vector3.zero;
            if (entityObj == IntPtr.Zero || !this.EnsureAuraMonoApiReady() || !this.AttachAuraMonoThread() || auraMonoObjectGetClass == null)
            {
                return false;
            }

            try
            {
                IntPtr entityClass = auraMonoObjectGetClass(entityObj);
                if (entityClass == IntPtr.Zero)
                {
                    return false;
                }

                IntPtr getAllComponentsMethod = this.FindAuraMonoMethodOnHierarchy(entityClass, "GetAllComponents", 0);
                if (getAllComponentsMethod == IntPtr.Zero || auraMonoRuntimeInvoke == null)
                {
                    return false;
                }

                IntPtr invokeExc = IntPtr.Zero;
                IntPtr componentsObj = auraMonoRuntimeInvoke(getAllComponentsMethod, entityObj, IntPtr.Zero, ref invokeExc);
                if (invokeExc != IntPtr.Zero || componentsObj == IntPtr.Zero)
                {
                    return false;
                }

                List<IntPtr> components = this.bubbleRadarAuraComponentsBuffer;
                List<uint> componentPins = new List<uint>();
                components.Clear();
                try
                {
                if (!this.TryEnumerateAuraMonoCollectionItems(componentsObj, components, componentPins) || components.Count <= 0)
                {
                    return false;
                }

                bool hasBubbleSignature = false;
                int bid = 0;
                int refreshType = 0;
                uint netId = 0U;
                for (int i = 0; i < components.Count && i < 96; i++)
                {
                    IntPtr componentObj = components[i];
                    if (componentObj == IntPtr.Zero)
                    {
                        continue;
                    }

                    string className = this.GetAuraMonoClassDisplayName(auraMonoObjectGetClass(componentObj));
                    if (string.IsNullOrEmpty(className) || className.IndexOf("Bubble", StringComparison.OrdinalIgnoreCase) < 0)
                    {
                        continue;
                    }

                    hasBubbleSignature = true;

                    if (className.IndexOf("BubbleLocationComponent", StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        if (!this.TryResolveAuraMonoBubbleLocation(componentObj, out position))
                        {
                            this.TryResolveAuraMonoBubbleLocationFromNestedData(componentObj, out position);
                        }
                    }
                    else if (className.IndexOf("BubbleIdComponent", StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        this.TryGetMonoInt32Member(componentObj, "bid", out bid);
                        this.TryGetMonoInt32Member(componentObj, "type", out refreshType);
                        if (netId == 0U)
                        {
                            this.TryGetMonoUInt32Member(componentObj, "netId", out netId);
                            if (netId == 0U)
                            {
                                this.TryGetMonoUInt32Member(componentObj, "_netId", out netId);
                            }
                        }
                    }
                }

                if (!hasBubbleSignature)
                {
                    return false;
                }

                if (netId == 0U)
                {
                    this.TryGetAuraMonoEntityNetId(entityObj, out netId);
                }

                if (position == Vector3.zero)
                {
                    this.TryGetAuraMonoEntityPosition(entityObj, out position);
                }

                if (position == Vector3.zero && netId != 0U)
                {
                    if (!this.TryGetEntityPositionByNetIdMono(netId, out position))
                    {
                        this.TryGetEntityPositionByNetId(netId, out position);
                    }
                }

                if (netId != 0U)
                {
                    markerId = unchecked((int)netId);
                }

                if (markerId == 0 && (bid != 0 || refreshType != 0))
                {
                    markerId = (bid * 397) ^ (refreshType * 31);
                }

                if (markerId == 0 && position != Vector3.zero)
                {
                    markerId = (Mathf.RoundToInt(position.x * 10f) * 397) ^ Mathf.RoundToInt(position.z * 10f);
                }

                return markerId != 0 && position != Vector3.zero;
                }
                finally
                {
                    FreeAuraMonoPins(componentPins);
                    components.Clear();
                }
            }
            catch (Exception ex)
            {
                this.BubbleRadarLogThrottled("aura-entity-resolve-error", "Aura bubble entity resolve error: " + ex.GetType().Name + " - " + ex.Message, 6f);
                return false;
            }
        }

        private bool TryResolveBubbleEntityMarker(object bubbleEntity, out int markerId, out Vector3 position)
        {
            markerId = 0;
            position = Vector3.zero;

            if (bubbleEntity == null)
            {
                return false;
            }

            try
            {
                if (this.cachedBubbleOptDataType == null)
                {
                    this.cachedBubbleOptDataType = this.FindLoadedType(
                        "XDT.Scene.Shared.Entity.EntityOptData.BubbleEntityOptData",
                        "Il2CppXDT.Scene.Shared.Entity.EntityOptData.BubbleEntityOptData",
                        "BubbleEntityOptData")
                        ?? this.FindLoadedTypeBySuffix("BubbleEntityOptData");
                }

                if (this.cachedBubbleOptDataType == null)
                {
                    return false;
                }

                if (this.cachedBubbleOptDataAsMethod == null)
                {
                    this.cachedBubbleOptDataAsMethod = this.cachedBubbleOptDataType.GetMethods(BindingFlags.Public | BindingFlags.Static)
                        .FirstOrDefault(m => m.Name == "As" && m.GetParameters().Length >= 1);
                }

                if (this.cachedBubbleOptDataAsMethod == null)
                {
                    return false;
                }

                ParameterInfo[] asParameters = this.cachedBubbleOptDataAsMethod.GetParameters();
                object[] asArgs = asParameters.Length >= 2
                    ? new object[] { bubbleEntity, Activator.CreateInstance(asParameters[1].ParameterType) }
                    : new object[] { bubbleEntity };
                object bubbleOptData = this.cachedBubbleOptDataAsMethod.Invoke(null, asArgs);
                if (bubbleOptData == null)
                {
                    return false;
                }

                if (this.cachedBubbleOptDataGetNetIdMethod == null)
                {
                    this.cachedBubbleOptDataGetNetIdMethod = this.cachedBubbleOptDataType.GetMethod("GetNetId", BindingFlags.Public | BindingFlags.Instance);
                }

                uint netId = 0U;
                if (this.cachedBubbleOptDataGetNetIdMethod != null)
                {
                    object netIdObj = this.cachedBubbleOptDataGetNetIdMethod.Invoke(bubbleOptData, null);
                    this.TryConvertToUInt(netIdObj, out netId);
                }

                if (this.cachedBubbleLocationComponentType == null)
                {
                    this.cachedBubbleLocationComponentType = this.FindLoadedType(
                        "XDT.Scene.Shared.Modules.Bubble.BubbleLocationComponent",
                        "Il2CppXDT.Scene.Shared.Modules.Bubble.BubbleLocationComponent",
                        "BubbleLocationComponent")
                        ?? this.FindLoadedTypeBySuffix("BubbleLocationComponent");
                }

                if (this.TryGetBubbleOptComponentValue(bubbleOptData, "BubbleLocationComponent", this.cachedBubbleLocationComponentType, out object locationCompObj)
                    && this.TryGetObjectMember(locationCompObj, "value", out object locationValueObj)
                    && locationValueObj is Vector3 locationVector)
                {
                    position = locationVector;
                }

                if (position == Vector3.zero && netId != 0U)
                {
                    if (!this.TryGetEntityPositionByNetIdMono(netId, out position))
                    {
                        this.TryGetEntityPositionByNetId(netId, out position);
                    }
                }

                if (netId != 0U)
                {
                    markerId = unchecked((int)netId);
                }

                if (markerId == 0)
                {
                    if (this.cachedBubbleIdComponentType == null)
                    {
                        this.cachedBubbleIdComponentType = this.FindLoadedType(
                            "XDT.Scene.Shared.Modules.Bubble.BubbleIdComponent",
                            "Il2CppXDT.Scene.Shared.Modules.Bubble.BubbleIdComponent",
                            "BubbleIdComponent")
                            ?? this.FindLoadedTypeBySuffix("BubbleIdComponent");
                    }

                    if (this.TryGetBubbleOptComponentValue(bubbleOptData, "BubbleIdComponent", this.cachedBubbleIdComponentType, out object bubbleIdCompObj))
                    {
                        int bid = this.TryReadIntMember(bubbleIdCompObj, "bid", out int bidValue) ? bidValue : 0;
                        int refreshType = this.TryReadIntMember(bubbleIdCompObj, "type", out int typeValue) ? typeValue : 0;
                        float bubbleLocationId = this.TryReadFloatMember(bubbleIdCompObj, "bubbleLocationId", out float locationIdValue) ? locationIdValue : 0f;
                        markerId = (bid * 397) ^ (refreshType * 31) ^ Mathf.RoundToInt(bubbleLocationId * 1000f);
                        if (markerId == 0)
                        {
                            markerId = (Mathf.RoundToInt(position.x * 10f) * 397) ^ Mathf.RoundToInt(position.z * 10f);
                        }
                    }
                }

                return markerId != 0 && position != Vector3.zero;
            }
            catch
            {
                return false;
            }
        }

        private bool ShouldRetainMissingBubbleSceneMarker(Vector3 scanOrigin, Vector3 lastKnownBubblePos)
        {
            float retainDistanceSqr = BubbleRadarSceneMissingRetainMinDistance * BubbleRadarSceneMissingRetainMinDistance;
            return (scanOrigin - lastKnownBubblePos).sqrMagnitude >= retainDistanceSqr;
        }

        private void SyncBubbleRadarMarkers(Vector3 scanOrigin, Material xRay, Material bg)
        {
            float now = Time.unscaledTime;
            // Feed the EntityRemoveEvent handler: fresh origin for its <25 m pickup gate + one-time hook install.
            this.bubbleRadarLastSyncOrigin = scanOrigin;
            this.bubbleRadarHasLastSyncOrigin = true;
            // TIER 1, once per session — reached only under `if (this.showBubbleRadar)`, so this
            // line is the proof the bubble category was switched on. Once(), not Life(): the sync
            // runs every radar tick.
            FeatureLog.Once("BubbleRadar", "first-sync", "bubble markers syncing — the bubble radar category is on");
            this.EnsureBubbleRemoveEventHook();
            float sinceLastRefresh = now - this._cachedBubbleRadarAt;
            bool snapshotEmpty = this.bubbleRadarSnapshotPositions.Count == 0;
            float rescanMoveThresholdSqr = BubbleRadarRescanMoveThreshold * BubbleRadarRescanMoveThreshold;
            bool movedFarEnough = this.bubbleRadarHasLastScanOrigin
                && (scanOrigin - this.bubbleRadarLastScanOrigin).sqrMagnitude >= rescanMoveThresholdSqr;
            bool shouldRefresh = this.bubbleRadarForceRefresh
                || (snapshotEmpty ? sinceLastRefresh > BubbleRadarEmptyRefreshInterval : sinceLastRefresh > BubbleRadarRefreshInterval)
                || (movedFarEnough && sinceLastRefresh > BubbleRadarMovedRefreshInterval);

            if (shouldRefresh)
            {
                Dictionary<int, Vector3> refreshedSnapshot = new Dictionary<int, Vector3>();
                bool refreshed = this.TryGetAllSpawnedBubblePositions(refreshedSnapshot, out string refreshStatus);
                bool sceneOnlySnapshot = !string.IsNullOrEmpty(refreshStatus)
                    && refreshStatus.IndexOf("Bubble scene scan", StringComparison.OrdinalIgnoreCase) >= 0
                    && refreshStatus.IndexOf("Bubble entity scan ready", StringComparison.OrdinalIgnoreCase) < 0
                    && refreshStatus.IndexOf("Bubble ECS scan resolved", StringComparison.OrdinalIgnoreCase) < 0
                    && refreshStatus.IndexOf("Bubble service ready", StringComparison.OrdinalIgnoreCase) < 0;
                bool retainedSnapshot = !string.IsNullOrEmpty(refreshStatus)
                    && refreshStatus.IndexOf("snapshot retained", StringComparison.OrdinalIgnoreCase) >= 0;

                if (refreshed)
                {
                    if (sceneOnlySnapshot)
                    {
                        foreach (int staleBubbleId in this.bubbleRadarSnapshotPositions.Keys.ToArray())
                        {
                            if (!refreshedSnapshot.ContainsKey(staleBubbleId))
                            {
                                Vector3 lastKnownBubblePos = this.bubbleRadarSnapshotPositions[staleBubbleId];
                                if (this.ShouldRetainMissingBubbleSceneMarker(scanOrigin, lastKnownBubblePos))
                                {
                                    continue;
                                }

                                this.RemoveBubbleTrackedMarker(staleBubbleId);
                                this.bubbleRadarSnapshotPositions.Remove(staleBubbleId);
                            }
                        }

                        foreach (KeyValuePair<int, Vector3> entry in refreshedSnapshot)
                        {
                            this.bubbleRadarSnapshotPositions[entry.Key] = entry.Value;
                        }
                    }
                    else
                    {
                        this.bubbleRadarSnapshotPositions.Clear();
                        foreach (KeyValuePair<int, Vector3> entry in refreshedSnapshot)
                        {
                            this.bubbleRadarSnapshotPositions[entry.Key] = entry.Value;
                        }
                    }
                }
                else if (sceneOnlySnapshot)
                {
                    if (this.ShouldRetainEmptyBubbleSceneSnapshot(scanOrigin))
                    {
                        refreshStatus += " | Empty scene scan retained last bubble snapshot.";
                    }
                    else
                    {
                        this.ClearBubbleTrackedMarkers();
                        this.bubbleRadarSnapshotPositions.Clear();
                    }
                }
                else if (!sceneOnlySnapshot && !retainedSnapshot)
                {
                    this.bubbleRadarSnapshotPositions.Clear();
                }

                this._cachedBubbleRadarAt = now;
                this.bubbleRadarLastScanOrigin = scanOrigin;
                this.bubbleRadarHasLastScanOrigin = true;
                this.bubbleRadarForceRefresh = false;
                this.BubbleRadarLogThrottled("refresh", "Bubble snapshot refresh " + (refreshed ? "ok" : "empty") + ". " + refreshStatus, 1.5f);
            }

            if (!shouldRefresh && now < this.nextBubbleMarkerSyncAt)
            {
                return;
            }

            this.nextBubbleMarkerSyncAt = now + BubbleRadarMarkerSyncInterval;
            float maxBubbleRange = Mathf.Max(BubbleRadarMaxDistance, this.radarMaxDistance);
            float maxBubbleRangeSqr = maxBubbleRange * maxBubbleRange;
            this.bubbleRadarSeenIds.Clear();

            // Bind anything new to its scene object first, so the loop below has something to read
            // a CURRENT position from. Without this every bubble stays at its spawn coordinate for
            // its whole life (measured 11.14 m of error — see ResolveBubbleLiveObjects).
            this.ResolveBubbleLiveObjects(this.bubbleRadarSnapshotPositions);

            foreach (int bubbleId in this.bubbleRadarSnapshotPositions.Keys.ToArray())
            {
                Vector3 bubblePos = this.bubbleRadarSnapshotPositions[bubbleId];
                bool hasSceneTarget = this.bubbleRadarSceneTargets.TryGetValue(bubbleId, out GameObject bubbleTarget);
                if (hasSceneTarget && !this.IsUsableBubbleSceneObject(bubbleTarget))
                {
                    if (this.ShouldRetainMissingBubbleSceneMarker(scanOrigin, bubblePos))
                    {
                        this.bubbleRadarSceneTargets.Remove(bubbleId);
                        hasSceneTarget = false;
                        bubbleTarget = null;
                    }
                    else
                    {
                        this.RemoveBubbleTrackedMarker(bubbleId);
                        this.bubbleRadarSnapshotPositions.Remove(bubbleId);
                        continue;
                    }
                }

                if (hasSceneTarget)
                {
                    bubblePos = bubbleTarget.transform.position;
                    this.bubbleRadarSnapshotPositions[bubbleId] = bubblePos;
                }
                else if (this.TryGetBubbleLivePosition(bubbleId, out Vector3 livePos))
                {
                    // The path that actually fires: bubbleRadarSceneTargets is keyed by instance id
                    // and the lookup above asks by bubbleId, so it has never hit once.
                    bubblePos = livePos;
                    this.bubbleRadarSnapshotPositions[bubbleId] = bubblePos;
                }

                if ((scanOrigin - bubblePos).sqrMagnitude > maxBubbleRangeSqr)
                {
                    continue;
                }

                this.bubbleRadarSeenIds.Add(bubbleId);
                this.bubbleRadarTrackedPositions[bubbleId] = bubblePos;
                this.bubbleRadarLastSeenAt[bubbleId] = now;

                if (this.trackedBubbleMarkers.TryGetValue(bubbleId, out GameObject existingMarker) && existingMarker != null)
                {
                    // The marker was placed once, at creation. A drifting bubble leaves it behind —
                    // and the farm reads marker positions, so the stale one is what it walks to.
                    try
                    {
                        if (existingMarker.transform.position != bubblePos)
                        {
                            existingMarker.transform.position = bubblePos;
                        }
                    }
                    catch
                    {
                        // A marker destroyed between the lookup and the move: the cleanup pass below
                        // drops it on this same tick.
                    }

                    continue;
                }

                GameObject bubbleMarker = this.CreateMarker(bubblePos, "bubble", xRay, bg, bubbleTarget);
                if (bubbleMarker == null)
                {
                    continue;
                }

                bubbleMarker.name = BubbleTrackedMarkerPrefix + bubbleId.ToString();
                this.trackedBubbleMarkers[bubbleId] = bubbleMarker;
            }

            this.radarCleanupTrackedIds.Clear();
            foreach (KeyValuePair<int, GameObject> tracked in this.trackedBubbleMarkers)
            {
                if (tracked.Value == null)
                {
                    this.radarCleanupTrackedIds.Add(tracked.Key);
                    continue;
                }

                if (this.bubbleRadarSeenIds.Contains(tracked.Key))
                {
                    continue;
                }

                if (!this.bubbleRadarLastSeenAt.TryGetValue(tracked.Key, out float lastSeenAt) || now - lastSeenAt > BubbleRadarMarkerGraceSeconds)
                {
                    this.radarCleanupTrackedIds.Add(tracked.Key);
                }
            }

            foreach (int bubbleId in this.radarCleanupTrackedIds)
            {
                this.RemoveBubbleTrackedMarker(bubbleId);
            }

            if (BubbleRadarDebugLoggingEnabled)
            {
                this.BubbleRadarLogThrottled(
                    "sync-summary",
                    "Marker sync complete. snapshot=" + this.bubbleRadarSnapshotPositions.Count.ToString()
                        + " inRange=" + this.bubbleRadarSeenIds.Count.ToString()
                        + " tracked=" + this.trackedBubbleMarkers.Count.ToString()
                        + " maxRange=" + maxBubbleRange.ToString("F0") + "m",
                    10f);
            }
        }

        private void RemoveBubbleTrackedMarker(int bubbleId)
        {
            if (this.trackedBubbleMarkers.TryGetValue(bubbleId, out GameObject marker) && marker != null)
            {
                this.RemoveMarkerMetadata(marker);
                this.RemoveTrackedMarkerMapping(marker);
                Object.Destroy(marker);
            }

            this.trackedBubbleMarkers.Remove(bubbleId);
            this.bubbleRadarTrackedPositions.Remove(bubbleId);
            this.bubbleRadarSceneTargets.Remove(bubbleId);
            this.bubbleRadarLastSeenAt.Remove(bubbleId);
        }

        private void ClearBubbleTrackedMarkers()
        {
            this.radarCleanupTrackedIds.Clear();
            foreach (KeyValuePair<int, GameObject> entry in this.trackedBubbleMarkers)
            {
                if (entry.Value != null)
                {
                    this.RemoveMarkerMetadata(entry.Value);
                    this.RemoveTrackedMarkerMapping(entry.Value);
                    Object.Destroy(entry.Value);
                }
                this.radarCleanupTrackedIds.Add(entry.Key);
            }

            foreach (int bubbleId in this.radarCleanupTrackedIds)
            {
                this.trackedBubbleMarkers.Remove(bubbleId);
            }

            this.bubbleRadarTrackedPositions.Clear();
            this.bubbleRadarSnapshotPositions.Clear();
            this.bubbleRadarSceneTargets.Clear();
            this.bubbleRadarSeenIds.Clear();
            this.bubbleRadarLastSeenAt.Clear();
        }

        private bool TryParseBubbleTrackedMarkerId(string markerName, out int bubbleId)
        {
            bubbleId = 0;
            if (string.IsNullOrEmpty(markerName) || !markerName.StartsWith(BubbleTrackedMarkerPrefix, StringComparison.Ordinal))
            {
                return false;
            }

            return int.TryParse(markerName.Substring(BubbleTrackedMarkerPrefix.Length), out bubbleId);
        }

        private bool TryGetRadarMarkerTrackedTarget(GameObject marker, out GameObject target)
        {
            target = null;
            if (marker == null)
            {
                return false;
            }

            foreach (KeyValuePair<GameObject, GameObject> mapping in this.markerToTarget)
            {
                if (mapping.Key != null && mapping.Key.name == marker.name)
                {
                    target = mapping.Value;
                    return target != null;
                }
            }

            return false;
        }

        private void SyncHideAndSeekMorphRadarMarkers(Vector3 scanOrigin, Material xRay, Material bg, float maxRange)
        {
            if (!this.showOtherPlayersRadar || this.radarContainer == null)
            {
                return;
            }

            float maxRangeSqr = maxRange * maxRange;
            this.hideAndSeekMorphSeenNetIds.Clear();
            this.hideAndSeekMorphCollectBuffer.Clear();
            this.TryCollectHideAndSeekMorphRadarSpots(this.hideAndSeekMorphCollectBuffer);

            for (int i = 0; i < this.hideAndSeekMorphCollectBuffer.Count; i++)
            {
                HideAndSeekMorphRadarSpot spot = this.hideAndSeekMorphCollectBuffer[i];
                if (spot.MarkerNetId == 0U || spot.Position.sqrMagnitude < 0.01f)
                {
                    continue;
                }

                if ((scanOrigin - spot.Position).sqrMagnitude > maxRangeSqr)
                {
                    continue;
                }

                this.hideAndSeekMorphSeenNetIds.Add(spot.MarkerNetId);
                this.hideAndSeekMorphTrackedPositions[spot.MarkerNetId] = spot.Position;

                if (this.trackedHideAndSeekMorphMarkers.TryGetValue(spot.MarkerNetId, out GameObject existingMarker) && existingMarker != null)
                {
                    continue;
                }

                GameObject morphMarker = this.CreateMarker(spot.Position, "otherplayermorph", xRay, bg, null);
                if (morphMarker == null)
                {
                    continue;
                }

                morphMarker.name = HideAndSeekMorphMarkerPrefix + spot.MarkerNetId.ToString();
                this.trackedHideAndSeekMorphMarkers[spot.MarkerNetId] = morphMarker;
            }

            this.radarCleanupTrackedIds.Clear();
            foreach (KeyValuePair<uint, GameObject> tracked in this.trackedHideAndSeekMorphMarkers)
            {
                if (tracked.Value == null || !this.hideAndSeekMorphSeenNetIds.Contains(tracked.Key))
                {
                    this.radarCleanupTrackedIds.Add((int)tracked.Key);
                }
            }

            for (int i = 0; i < this.radarCleanupTrackedIds.Count; i++)
            {
                this.RemoveHideAndSeekMorphMarker((uint)this.radarCleanupTrackedIds[i]);
            }
        }

        private void RemoveHideAndSeekMorphMarker(uint markerNetId)
        {
            if (this.trackedHideAndSeekMorphMarkers.TryGetValue(markerNetId, out GameObject marker) && marker != null)
            {
                this.RemoveMarkerMetadata(marker);
                Object.Destroy(marker);
            }

            this.trackedHideAndSeekMorphMarkers.Remove(markerNetId);
            this.hideAndSeekMorphTrackedPositions.Remove(markerNetId);
        }

        private void ClearHideAndSeekMorphMarkers()
        {
            this.radarCleanupTrackedIds.Clear();
            foreach (KeyValuePair<uint, GameObject> entry in this.trackedHideAndSeekMorphMarkers)
            {
                if (entry.Value != null)
                {
                    this.RemoveMarkerMetadata(entry.Value);
                    Object.Destroy(entry.Value);
                }

                this.radarCleanupTrackedIds.Add((int)entry.Key);
            }

            for (int i = 0; i < this.radarCleanupTrackedIds.Count; i++)
            {
                this.trackedHideAndSeekMorphMarkers.Remove((uint)this.radarCleanupTrackedIds[i]);
            }

            this.hideAndSeekMorphTrackedPositions.Clear();
            this.hideAndSeekMorphSeenNetIds.Clear();
            this.hideAndSeekMorphCollectBuffer.Clear();
        }

        // ── Snow pile markers (scan in SnowSculptureFeature.cs) ────────────────────────────────

        private const string SnowPileTrackedMarkerPrefix = "SnowPileMarker_";
        private readonly Dictionary<uint, GameObject> trackedSnowPileMarkers = new Dictionary<uint, GameObject>();
        private readonly HashSet<uint> snowPileSeenScratch = new HashSet<uint>();
        private readonly List<uint> snowPileScratchIds = new List<uint>();

        // Called from RunRadar every tick. The Misc row follows WeatherManager.IsSnow, not this
        // scan. Markers exist only while the toggle is on and ground snow is up.
        private void SyncSnowPileRadarMarkers(Vector3 scanOrigin, Material xRay, Material bg)
        {
            if (!this.showSnowPileRadar || !this.snowCoverLying)
            {
                if (this.trackedSnowPileMarkers.Count > 0)
                {
                    this.ClearSnowPileTrackedMarkers();
                }

                return;
            }

            if (!this.TryScanSnowPileEntities(out List<(uint netId, Vector3 pos)> found))
            {
                return;
            }

            this.snowPileSeenScratch.Clear();
            for (int i = 0; i < found.Count; i++)
            {
                uint netId = found[i].netId;
                this.snowPileSeenScratch.Add(netId);
                if (this.trackedSnowPileMarkers.TryGetValue(netId, out GameObject existing) && existing != null)
                {
                    continue;
                }

                GameObject marker = this.CreateMarker(found[i].pos, "snowpile", xRay, bg, null);
                if (marker == null)
                {
                    continue;
                }

                marker.name = SnowPileTrackedMarkerPrefix + netId.ToString();
                this.trackedSnowPileMarkers[netId] = marker;
            }

            this.snowPileScratchIds.Clear();
            foreach (KeyValuePair<uint, GameObject> tracked in this.trackedSnowPileMarkers)
            {
                if (tracked.Value == null || !this.snowPileSeenScratch.Contains(tracked.Key))
                {
                    this.snowPileScratchIds.Add(tracked.Key);
                }
            }

            for (int i = 0; i < this.snowPileScratchIds.Count; i++)
            {
                this.RemoveSnowPileTrackedMarker(this.snowPileScratchIds[i]);
            }
        }

        private static bool IsSnowPileTrackedMarkerName(string markerName)
        {
            return !string.IsNullOrEmpty(markerName)
                && markerName.StartsWith(SnowPileTrackedMarkerPrefix, StringComparison.Ordinal);
        }

        private void RemoveSnowPileTrackedMarker(uint netId)
        {
            if (this.trackedSnowPileMarkers.TryGetValue(netId, out GameObject marker) && marker != null)
            {
                this.RemoveMarkerMetadata(marker);
                this.RemoveTrackedMarkerMapping(marker);
                Object.Destroy(marker);
            }

            this.trackedSnowPileMarkers.Remove(netId);
        }

        private void ClearSnowPileTrackedMarkers()
        {
            foreach (KeyValuePair<uint, GameObject> entry in this.trackedSnowPileMarkers)
            {
                if (entry.Value != null)
                {
                    this.RemoveMarkerMetadata(entry.Value);
                    this.RemoveTrackedMarkerMapping(entry.Value);
                    Object.Destroy(entry.Value);
                }
            }

            this.trackedSnowPileMarkers.Clear();
        }

        private bool TryParseHideAndSeekMorphMarkerId(string markerName, out uint markerNetId)
        {
            markerNetId = 0U;
            if (string.IsNullOrEmpty(markerName) || !markerName.StartsWith(HideAndSeekMorphMarkerPrefix, StringComparison.Ordinal))
            {
                return false;
            }

            return uint.TryParse(markerName.Substring(HideAndSeekMorphMarkerPrefix.Length), out markerNetId);
        }

        private void TryCollectHideAndSeekMorphRadarSpots(List<HideAndSeekMorphRadarSpot> spots)
        {
            if (spots == null)
            {
                return;
            }

            spots.Clear();
            if (!this.TryResolveSelfPlayerNetId(out uint selfNetId))
            {
                selfNetId = 0U;
            }

            HashSet<uint> seen = new HashSet<uint>();
            this.TryCollectHideAndSeekMorphFromTracks(selfNetId, seen, spots);
            this.TryCollectHideAndSeekMorphFromRemotePlayers(selfNetId, seen, spots);
            this.TryCollectHideAndSeekMorphFromHiderPlacedPositions(selfNetId, seen, spots);
        }

        // Token: 0x06000017 RID: 23 RVA: 0x00004900 File Offset: 0x00002B00
        private void ToggleRadar()
        {
            this.isRadarActive = !this.isRadarActive;
            bool flag = !this.isRadarActive;
            if (flag)
            {
                this.Cleanup();
            }
            else
            {
                this.lastScanTime = Time.unscaledTime;
                this.bubbleRadarActivatedAt = Time.unscaledTime;
                this.bubbleRadarForceRefresh = true;
                this.nextBubbleMarkerSyncAt = -999f;
                this._cachedBubbleRadarAt = -999f;
                this.nextAuraBubbleScanAttemptAt = -999f;
                this.lastAuraBubbleScanSuccessAt = -999f;
                this.lastAuraBubbleScanFailureAt = -999f;
                this.bubbleRadarAuraConsecutiveFailures = 0;
                this.bubbleRadarHasLastScanOrigin = false;
                this.RunRadar();
            }
            ModLogger.Msg(this.isRadarActive ? "Radar Active" : "Radar Cleaned Up");
        }

        private bool AnyRadarLootToggleEnabled()
        {
            return this.IsAnyMushroomRadarEnabled()
                || this.IsAnyEventGatherRadarEnabled()
                || this.showGlasswortRadar || this.showSeaGrapeRadar || this.showWakameRadar || this.showContaminatedRadar
                || this.showBlueberryRadar || this.showRaspberryRadar || this.showStoneRadar || this.showOreRadar
                || this.showTreeRadar || this.showRareTreeRadar || this.showAppleTreeRadar || this.showOrangeTreeRadar
                || this.showOakOakRadar || this.showFluoriteRadar
                || this.showBubbleRadar || this.showBirdRadar || this.showInsectRadar || this.showFishShadowRadar || this.showMeteorRadar
                || this.showRepairKitRadar || this.showRepairKitAuraRadius
                || this.showOtherPlayersRadar || this.showPetPoopRadar || this.showWildGiftAnimalRadar
                || this.showSnowPileRadar
                || this.showRolyPolyAcornRadar
                || this.showSantaTrailRadar;
        }

        private bool IsAnyMushroomRadarEnabled()
        {
            return this.showMushroomRadar
                || this.showOysterMushroomRadar
                || this.showButtonMushroomRadar
                || this.showPennyBunRadar
                || this.showShiitakeRadar
                || this.showTruffleRadar;
        }

        private bool AreAllMushroomRadarsEnabled()
        {
            return this.showOysterMushroomRadar
                && this.showButtonMushroomRadar
                && this.showPennyBunRadar
                && this.showShiitakeRadar
                && this.showTruffleRadar;
        }

        // Token: 0x06000018 RID: 24 RVA: 0x00004964 File Offset: 0x00002B64
        private void CheckRadarAutoToggle()
        {
            bool flag = this.AnyRadarLootToggleEnabled();
            // REMOVED AUTO-ENABLE: Checking a radar type will NOT automatically turn on the radar
            // You must manually press the "ENABLE RADAR" button to activate
            bool flag3 = !flag && this.isRadarActive;
            if (flag3)
            {
                this.isRadarActive = false;
                this.Cleanup();
                ModLogger.Msg("Radar Auto-Disabled");
            }
            bool flag4 = !this.autoFarmActive;
            if (flag4)
            {
                bool flag5 = flag;
                if (flag5)
                {
                    this.autoFarmStatus = "READY";
                }
                else
                {
                    this.autoFarmStatus = "NO_TOGGLES";
                }
            }
        }

        // Token: 0x0600001A RID: 26 RVA: 0x00004B54 File Offset: 0x00002D54
        public void RunRadar()
        {
            bool flag = this.radarContainer == null;
            if (flag)
            {
                this.radarContainer = new GameObject("Universal_Mushroom_Radar");
                Object.DontDestroyOnLoad(this.radarContainer);
                this.RegisterPhotoSnapUiRoot(this.radarContainer, PhotoSnapUiRootKind.Esp); // Clean Photos
            }
            else
            {
                this.radarCleanupMarkers.Clear();
                foreach (KeyValuePair<GameObject, GameObject> keyValuePair in this.markerToTarget)
                {
                    bool flag2 = keyValuePair.Key == null || keyValuePair.Value == null;
                    if (flag2)
                    {
                        this.radarCleanupMarkers.Add(keyValuePair.Key);
                    }
                }
                foreach (GameObject key in this.radarCleanupMarkers)
                {
                    this.markerToTarget.Remove(key);
                }

                this.radarCleanupTrackedIds.Clear();
                foreach (KeyValuePair<int, GameObject> tracked in this.trackedObjectMarkers)
                {
                    if (tracked.Value == null)
                    {
                        this.radarCleanupTrackedIds.Add(tracked.Key);
                    }
                }
                foreach (int trackedId in this.radarCleanupTrackedIds)
                {
                    this.trackedObjectMarkers.Remove(trackedId);
                }

                this.radarDestroyBuffer.Clear();
                for (int i = this.radarContainer.transform.childCount - 1; i >= 0; i--)
                {
                    Transform child = this.radarContainer.transform.GetChild(i);
                    bool flag3 = child == null;
                    if (!flag3)
                    {
                        GameObject gameObject = child.gameObject;
                        // The route line lives across scans — UpdateMarkers refreshes it every frame.
                        if (gameObject.name == FarmWalkRouteLineName)
                        {
                            continue;
                        }

                        bool flag4 = gameObject.name.StartsWith("TrackedMarker_") || this.TryParseBubbleTrackedMarkerId(gameObject.name, out _)
                            || IsPetPoopTrackedMarkerName(gameObject.name)
                            || IsWildGiftAnimalTrackedMarkerName(gameObject.name)
                            || IsRepairKitTrackedMarkerName(gameObject.name)
                            || IsInsectRadarMarkerName(gameObject.name)
                            || IsBirdRadarMarkerName(gameObject.name)
                            || IsSnowPileTrackedMarkerName(gameObject.name)
                            || IsRolyPolyTrackedMarkerName(gameObject.name)
                            || IsSantaTrailTrackedMarkerName(gameObject.name);
                        bool flag5 = !flag4;
                        if (flag5)
                        {
                            this.radarDestroyBuffer.Add(gameObject);
                        }
                    }
                }
                foreach (GameObject gameObject2 in this.radarDestroyBuffer)
                {
                    this.RemoveMarkerMetadata(gameObject2);
                    Object.Destroy(gameObject2);
                }
            }

            Camera cam = Camera.main;
            if (cam == null)
            {
                return;
            }

            Il2CppBindingFlags bindingFlags = (Il2CppBindingFlags)62;
            Il2CppType type = Il2CppType.GetType("ScriptsRefactory.BaseService.RenderSystem.Brg.BrgManager, Client");
            Il2CppObject @object;
            if (type == null)
            {
                @object = null;
            }
            else
            {
                Il2CppFieldInfo field = type.GetField("_manager", bindingFlags);
                @object = ((field != null) ? (Il2CppObject)field.GetValue(null) : null);
            }
            Il2CppObject object2 = @object;
            this.EnsureRadarMaterials();
            Material material = this.radarLineMaterial;
            Material material2 = this.radarFillMaterial;
            if (material == null || material2 == null)
            {
                return;
            }
            Vector3 position = cam.transform.position;
            float radarDistanceLimit = Mathf.Max(25f, this.radarMaxDistance);
            // Land gatherables: LIVE scan, not the old hardcoded arrays. See ScanLandGatherables.
            this.ScanLandGatherables(position, material, material2, radarDistanceLimit);
            // -- Throttled GameObject scan for fish-shadow / meteor / other-player radars --
            // FindObjectsOfType<GameObject>() walks every scene object and was a ~2s hitch when insect
            // or bird radar was on. Those two categories no longer force it: their markers come from
            // Entities.GetComponents (SyncInsectRadarMarkers / SyncBirdRadarMarkers). The scene walk
            // stays only for name-matched props that have no component query — fish shadows, meteors,
            // and other-player skeletons. The result is not cached in a field: holding IL2CPP native
            // object wrappers across frames access-violates once Unity destroys them.
            bool needGOScan = this.showFishShadowRadar || this.showMeteorRadar || this.showOtherPlayersRadar;
            GameObject[] freshGOs = null;
            if (needGOScan && Time.unscaledTime - this._cachedRadarGameObjectsAt > RadarGOScanInterval)
            {
                freshGOs = Object.FindObjectsOfType<GameObject>();
                this._cachedRadarGameObjectsAt = Time.unscaledTime;
            }

            if (this.showBubbleRadar)
            {
                this.SyncBubbleRadarMarkers(position, material, material2);
            }
            else if (this.trackedBubbleMarkers.Count > 0 || this.bubbleRadarTrackedPositions.Count > 0)
            {
                this.ClearBubbleTrackedMarkers();
            }

            // Pet poop (PetPoopFeature.cs): view-component scan, markers keyed by netId.
            if (this.showPetPoopRadar)
            {
                this.SyncPetPoopRadarMarkers(position, material, material2);
            }
            else if (this.trackedPetPoopMarkers.Count > 0)
            {
                this.ClearPetPoopTrackedMarkers();
            }

            // Repair kits (RepairKitRadarFeature.cs): ToolRestorer snapshot, markers keyed by netId.
            // Aura-only still syncs so the scan drains; marker sync clears markers and returns.
            if (this.showRepairKitRadar || this.showRepairKitAuraRadius)
            {
                this.SyncRepairKitRadarMarkers(position, material, material2);
            }
            else if (this.trackedRepairKitMarkers.Count > 0 || this.repairKitEntries.Count > 0
                     || this.repairKitAuraRings.Count > 0)
            {
                this.ClearRepairKitRadarState();
            }

            // Visiting wild animals carrying a gift (WildAnimalVisitGiftFeature.cs): view-component
            // scan, markers keyed by netId and moved with the animal.
            if (this.showWildGiftAnimalRadar)
            {
                this.SyncWildGiftAnimalRadarMarkers(position, material, material2);
            }
            else if (this.trackedWildGiftAnimalMarkers.Count > 0)
            {
                this.ClearWildGiftAnimalTrackedMarkers();
            }

            // Snow pile (SnowSculptureFeature.cs): season-entity scan, markers keyed by netId.
            // The Misc row follows WeatherManager.IsSnow; this sync only places markers.
            this.SyncSnowPileRadarMarkers(position, material, material2);

            // Roly-Poly Acorn (RolyPolyPhotoMarkerFeature.cs): photographable colors only.
            // Markers keyed by staticId; map-pos fallback when the furniture is not streamed.
            if (this.showRolyPolyAcornRadar)
            {
                this.SyncRolyPolyRadarMarkers(position, material, material2);
            }
            else if (this.trackedRolyPolyMarkers.Count > 0)
            {
                this.ClearRolyPolyTrackedMarkers();
            }

            // Santa's Trail (SantaPhotoMarkerFeature.cs): current unphotographed Santa only.
            // Markers keyed by mapResourceId; map-pos fallback when the local entity is not streamed.
            if (this.showSantaTrailRadar)
            {
                this.SyncSantaTrailRadarMarkers(position, material, material2);
            }
            else if (this.trackedSantaTrailMarkers.Count > 0)
            {
                this.ClearSantaTrailTrackedMarkers();
            }

            // Insect markers: InsectComponent via GetComponents, not a scene walk. Showcase / vivarium
            // props used to ride in because their GameObject names looked like wild insects.
            if (this.showInsectRadar)
            {
                this.SyncInsectRadarMarkers(position, material, material2);
            }
            else if (this.trackedInsectRadarMarkers.Count > 0)
            {
                this.ClearInsectRadarMarkers();
            }

            // Bird markers: farm position cache when Auto Bird Farm already filled it, otherwise
            // the same GetComponents classes as bird presence. Neither path walks the scene.
            if (this.showBirdRadar)
            {
                this.SyncBirdRadarMarkers(position, material, material2);
            }
            else if (this.trackedBirdRadarMarkers.Count > 0)
            {
                this.ClearBirdRadarMarkers();
            }

            // Fish-shadow / meteor radar still name-matches the throttled scene snapshot.
            if ((this.showFishShadowRadar || this.showMeteorRadar) && freshGOs != null)
            {
                Vector3 scanOrigin = position;
                float maxMiscRange = Mathf.Max(25f, this.radarMaxDistance);

                foreach (GameObject candidate in freshGOs)
                {
                    try
                    {
                        if (candidate == null || candidate.name == null) continue;
                        if (!candidate.activeInHierarchy) continue;
                        if (Vector3.Distance(scanOrigin, candidate.transform.position) > maxMiscRange) continue;

                        string nameLower = candidate.name.ToLowerInvariant();
                        string markerType = null;

                        if (this.showFishShadowRadar && this.ShouldTrackFishShadowObject(candidate))
                            markerType = "fishshadow";
                        else if (this.showMeteorRadar && this.ShouldTrackMeteorObject(nameLower))
                            markerType = "meteor";

                        if (markerType == null) continue;

                        int instanceID = candidate.GetInstanceID();
                        if (!this.trackedObjectMarkers.ContainsKey(instanceID))
                        {
                            this.CreateMarker(candidate.transform.position, markerType, material, material2, candidate);
                            this.RegisterTrackedMarkerForTarget(instanceID, candidate);
                        }
                    }
                    catch { /* destroyed native object - skip silently */ }
                }
            }

            if (this.showOtherPlayersRadar && freshGOs != null)
            {
                float maxPlayerRange = Mathf.Max(25f, this.radarMaxDistance);
                for (int p = 0; p < freshGOs.Length; p++)
                {
                    try
                    {
                        GameObject candidate = freshGOs[p];
                        if (candidate == null || candidate.name == null)
                        {
                            continue;
                        }

                        if (this.IsLocalPlayerSkeletonGameObject(candidate))
                        {
                            continue;
                        }

                        if (!this.IsOtherPlayerSkeletonGameObject(candidate))
                        {
                            continue;
                        }

                        if (Vector3.Distance(position, candidate.transform.position) > maxPlayerRange)
                        {
                            continue;
                        }

                        int instanceId = candidate.GetInstanceID();
                        if (!this.trackedObjectMarkers.ContainsKey(instanceId))
                        {
                            this.CreateMarker(candidate.transform.position, "otherplayer", material, material2, candidate);
                            this.RegisterTrackedMarkerForTarget(instanceId, candidate);
                        }
                    }
                    catch
                    {
                    }
                }

                float morphMaxRange = Mathf.Max(25f, this.radarMaxDistance);
                this.SyncHideAndSeekMorphRadarMarkers(position, material, material2, morphMaxRange);
            }
            else if (this.trackedHideAndSeekMorphMarkers.Count > 0 || this.hideAndSeekMorphTrackedPositions.Count > 0)
            {
                this.ClearHideAndSeekMorphMarkers();
            }

            bool flag34 = object2 != null;
            if (this.IsAnyMushroomRadarEnabled()
                || this.showGlasswortRadar || this.showSeaGrapeRadar || this.showWakameRadar)
            {
                if (flag34)
                {
                    HashSet<string> hashSet = new HashSet<string>();
                    Il2CppReferenceArray<Il2CppFieldInfo> fields = object2.GetIl2CppType().GetFields(bindingFlags);
                    for (int n = 0; n < fields.Count; n++)
                    {
                        Il2CppObject value = fields[n].GetValue(object2);
                        Il2CppObject object3;
                        if (value == null)
                        {
                            object3 = null;
                        }
                        else
                        {
                            Il2CppFieldInfo field2 = value.GetIl2CppType().GetField("_brgData", bindingFlags);
                            object3 = ((field2 != null) ? field2.GetValue(value) : null);
                        }
                        Il2CppObject object4 = object3;
                        Il2CppObject object5;
                        if (object4 == null)
                        {
                            object5 = null;
                        }
                        else
                        {
                            Il2CppFieldInfo field3 = object4.GetIl2CppType().GetField("CycleEntities", bindingFlags);
                            object5 = ((field3 != null) ? field3.GetValue(object4) : null);
                        }
                        Il2CppObject object6 = object5;
                        bool flag30 = object6 != null;
                        if (flag30)
                        {
                            Il2CppType il2CppType = object6.GetIl2CppType();
                            int num5 = il2CppType.GetProperty("Count").GetValue(object6).Unbox<int>();
                            for (int num6 = 0; num6 < num5; num6++)
                            {
                                try
                                {
                                    Il2CppObject boxedIndex = this.BoxInt(num6);
                                    Il2CppObject object7 = il2CppType.GetMethod("get_Item").Invoke(object6, new Il2CppReferenceArray<Il2CppObject>(new Il2CppObject[]
                                    {
                                        boxedIndex
                                    }));
                                    string meshName = this.GetMeshName(object7, bindingFlags);
                                    string forageText = meshName.ToLower();
                                    // NOTE: the underwater gatherables (Glasswort/Sea Grape/Wakame) are NOT
                                    // found here — GetMeshName returns the Unity MESH asset name, not the
                                    // prefab name, so a prefab-name substring never matches. They are handled
                                    // by ScanUnderwaterGatherablesAura (live ECS scan, called below) instead.
                                    // ⚠️ THE DYNAMIC-BUSH FAMILY IS OWNED BY THE LIVE SCAN, NOT BY THIS PATH.
                                    //
                                    // This BRG mesh walk used to draw mushrooms and the event plants
                                    // too, and ScanLandGatherables draws them from the live components
                                    // — so every one of them got TWO markers on the same spot, with
                                    // two different labels ("Button" from the mesh name here,
                                    // "Mushroom" from the scan) and therefore two icons on the game
                                    // map. Reported as doubled markers.
                                    //
                                    // The live scan is the one that must win: it carries the entity
                                    // netId, so it can tell a ripe bush from one that is still
                                    // GROWING and hide the latter. This path sees only a mesh and
                                    // would happily mark a growing stub forever.
                                }
                                catch (System.Exception ex)
                                {
                                    ModLogger.Msg($"Error processing item {num6}: {ex.Message}");
                                }
                            }
                        }
                    }
                }
            }

            // Underwater gatherables (Glasswort/Sea Grape/Wakame) — see ScanUnderwaterGatherables.
            this.ScanUnderwaterGatherables(position, material, material2, radarDistanceLimit);

            // Daily-roaming advanced collectables (Oak-Oak / Flawless Fluorite) — same shared
            // collectable snapshot, see RoamingCollectableFinderFeature.cs.
            this.ScanRoamingCollectables(position, material, material2);

            // Contaminated places (sea-clean pollutants) — live SeaCleanMonsterComponent scan.
            this.ScanContaminatedRadar(position, material, material2, radarDistanceLimit);
        }

        // Radar markers for the underwater gatherables. They are "fruit"-family collectable produce
        // points (like berries): the ENTITY staticId is a map-resource point id (e.g. 388), NOT the
        // fruit item id — the item id is what the point PRODUCES. So we DON'T decode the entity staticId
        // (v2's mistake). Instead we reuse the proven, shared MapSpots collectable snapshot
        // (RefreshCollectableScan → mapResEntities, one CollectableObjectComponent scan, shared-throttled
        // so no extra cost / no second component sweep) and resolve each entry's produceId → item id via
        // the same TableData.GetMapResourceProduce path the map-spot icons use, matching 40601/40602/40603.
        // No own component scan here (v2 swept 4 classes incl. DynamicBush whose entities NRE on
        // get_position ~28×/s — that storm is gone).
        private const int UnderwaterGlasswortItemId = 40601;   // p_gather_seaasparagus_00
        private const int UnderwaterSeaGrapeItemId = 40602;    // p_gather_seagrape_00
        private const int UnderwaterWakameItemId = 40603;      // p_dynamicbush_wakame_00
        // Diagnostic: logs each in-range collectable's produceId/staticId/resolved item id under
        // [UnderwaterRadar]. Identity CONFIRMED live 2026-07-11 (produceId 701/702/703 → item
        // 40601/40602/40603, "marked 11"), so it's off now.
        internal static bool MasterLogUnderwaterRadar = false;


        // ── Live land gatherables (replaces the hardcoded coordinate arrays) ─────────────────────
        //
        // Item ids come from the game's own atlas dump, which the mod already prints on startup:
        //   40001 Branch · 40002 Timber · 40003 Quality Timber · 40004 Rare Timber
        //   40006 Roaming Oak Timber · 40021 Stone · 40022 Ore
        //   40101 Apple · 40201 Mandarin · 40501 Blueberry · 40502 Raspberry
        //
        // ⚠️ WHY THIS REPLACES ARRAYS. The arrays were 238 coordinates snapped by hand once. They
        // cannot know that an object moved, vanished or sank into geometry after a patch — the
        // radar drew a marker anyway, the farm walked to it, and there was nothing to collect. That
        // is the whole family of "final approach not walkable" / "under the node" failures on nodes
        // the walker reached perfectly.
        //
        // ⚠️ COOLDOWN IS NOW AUTHORITATIVE. Depletion used to be tracked by INDEX into those arrays
        // (rockCooldowns[r] and fifteen sibling dictionaries, all deleted) — a scheme that only
        // works while the point list is fixed and identical for everyone, and that could never see
        // a resource drained by another player or before login. entry.OnCooldown comes from the
        // live component's own inCold/availableNum, so it is simply right.
        //
        // ⚠️ SCOPE. The snapshot holds what is STREAMED around the player (~82 entities observed),
        // not the whole map. That is the correct set for walking and for a 120 m radar; it is NOT a
        // replacement for farmLocations, which are zone anchors used to decide where to travel next
        // and must stay hardcoded.
        private void ScanLandGatherables(Vector3 origin, Material line, Material fill, float maxRange)
        {
            this.TouchEventGatherPeriodGate(false);
            if (line == null || fill == null)
            {
                return;
            }

            // Shared snapshot + throttle with the map spots, the cold sync and the underwater radar.
            this.RefreshCollectableScan();
            if (this.mapResEntities == null || this.mapResEntities.Count == 0)
            {
                return;
            }

            float maxSqr = maxRange * maxRange;
            int marked = 0;
            // Drawn nothing because the resource is not collectable right now (cold, or a bush still
            // growing, or a bush with no verdict yet) — reported so "marked 4 of 142" never has to be
            // guessed at again.
            int hidden = 0;
            for (int i = 0; i < this.mapResEntities.Count; i++)
            {
                MapResEntity entry = this.mapResEntities[i];
                if ((entry.Position - origin).sqrMagnitude > maxSqr)
                {
                    continue;
                }

                // produceId -> dropped item; fall back to the entity staticId for families modelled
                // with the item id directly. Same resolution order the underwater scan uses.
                // Two different identities, and they must not be merged.
                //
                // Trees/bushes carry a produceId that maps to a real item: 101 -> 40001 Branch,
                // 203/207 -> 40003 Quality Timber (resolved live, not guessed).
                //
                // ⚠️ MUSHROOMS CARRY itemTypeID = 0. They are identified by the ENTITY staticId
                // instead — 130013 proved to be Penny Bun by matching a scanned position against
                // the farm's own "node:Penny Bun ... target=(196,79, 18,07, -9,13)" log line. The
                // old code merged the two by falling back to staticId and feeding both through one
                // item-id table, so a mushroom could only ever come out unmapped.
                int itemId = 0;
                if (entry.ProduceId > 0)
                {
                    this.TryGetProduceItemId(entry.ProduceId, out itemId);
                }

                bool known = false;
                string meshName = null;
                if (itemId > 0)
                {
                    meshName = ResolveLandGatherMeshName(itemId, this, out known);
                }

                // A resolved produce item that this table does not know (Honey Mushroom 48007,
                // Hollow Tree's PERCH01 gifts) must still fall through to the entity staticId.
                // A known item with its toggle off stays off: known is true and meshName is null.
                if (meshName == null && !known)
                {
                    meshName = ResolveLandGatherMeshByStaticId(entry.StaticId, this, out known);
                }
                // ⚠️ Key on the RAW pair, not the resolved itemId. "130013" looked like one unmapped
                // item; it is almost certainly an ENTITY staticId that 122 mushroom entities fall
                // back to because their itemTypeID is 0 — and a histogram keyed on the merged value
                // cannot show that, because the merge already threw the distinction away.
                if (MasterLogGatherScan)
                {
                    // Show the RESOLVED item id too: "101/12" alone never revealed that produce 101
                    // is Branch 40001, so every row needed a lookup elsewhere to mean anything.
                    string key = entry.ProduceId + "/" + entry.StaticId
                        + (itemId > 0 ? "=" + itemId : string.Empty);
                    // ⚠️ Three outcomes, not two. "(none)" used to mean BOTH "this id is not in the
                    // table" and "it is, but the toggle is off" — and one drive produced 852 rows of
                    // it, unreadable, because the two cases are the opposite of each other: one is
                    // work to do, the other is the user's own setting.
                    string verdict = meshName ?? (known ? "(off)" : "(unmapped)");
                    if (!this.landGatherIdHistogram.TryGetValue(key, out LandGatherIdStat stat))
                    {
                        stat = new LandGatherIdStat { Mesh = verdict };
                        this.landGatherNewIds = true;
                    }
                    else if (!string.Equals(stat.Mesh, verdict, StringComparison.Ordinal))
                    {
                        // ⚠️ The verdict is NOT a property of the id — it depends on the toggles,
                        // which the user flips between scans. Latching the first answer made the
                        // whole histogram read "(none)" forever after one scan taken with the
                        // radar switched off, while "marked 5" on the same line proved otherwise.
                        stat.Mesh = verdict;
                        this.landGatherNewIds = true;
                    }

                    stat.Count++;
                    this.landGatherIdHistogram[key] = stat;
                }

                if (meshName == null)
                {
                    continue;
                }

                // ⚠️ NOT COLLECTABLE => NO MARKER AT ALL, not a "_cooldown" one.
                //
                // Drawing spent resources in a dimmed variant made sense while a cooldown was the
                // only thing that could be wrong with a node. It is wrong for the dynamic bushes: a
                // mushroom that is still GROWING reads inCold=False on its component, so it was
                // drawn as an ordinary available marker — and everything downstream believed it, the
                // game map included. Hiding it here removes it from the ESP, from the game-map
                // track sync and from the farm's candidate set in one place, because all three read
                // these markers.
                if (this.IsGatherableHiddenFromMarkers(entry.NetId, entry.StaticId, entry.OnCooldown,
                        entry.Position))
                {
                    hidden++;
                    continue;
                }

                this.CreateMarker(entry.Position, meshName, line, fill, null);
                marked++;
            }

            // ⚠️ Histogram, not just a count. The first run reported "marked 204 of 206", which looked
            // like success but could not be: the id table below has no mushroom ids, yet 104 of the
            // 206 entities were CollectableObjectComponent (mushrooms and plants). Either the ids
            // resolve somewhere unexpected or those markers are wrong — a bare count cannot tell
            // the difference, so print every distinct id and where it landed.
            // Re-prints whenever a NEW id turns up, not once per session: walking into a mushroom
            // area after starting in a forest is exactly when the table needs checking, and a
            // latched one-shot said nothing at all about it.
            if (MasterLogGatherScan && this.landGatherNewIds)
            {
                this.landGatherNewIds = false;
                // ⚠️ ONLY THE NEW IDS. This printed the entire histogram on every new id, and the
                // histogram only grows — walking through a forest turned one log line into six
                // thousand characters and emptied the ring buffer of everything else. The trigger
                // is "a new id turned up"; the new ids are therefore the whole message.
                System.Text.StringBuilder sb = new System.Text.StringBuilder();
                int fresh = 0;
                foreach (KeyValuePair<string, LandGatherIdStat> kv in this.landGatherIdHistogram)
                {
                    if (this.landGatherLoggedIds.Contains(kv.Key))
                    {
                        continue;
                    }

                    this.landGatherLoggedIds.Add(kv.Key);
                    fresh++;
                    sb.Append(kv.Key).Append("->").Append(kv.Value.Mesh)
                        .Append('x').Append(kv.Value.Count).Append(' ');
                }

                ModLogger.Msg("[MapSpots] land radar: marked " + marked + " (hid " + hidden + " not collectable) of " + this.mapResEntities.Count
                    + " | " + fresh + " new id(s) of " + this.landGatherIdHistogram.Count
                    + ": " + sb.ToString().TrimEnd());
            }

            // ── Static fallback: only when the live scan found NOTHING to collect ────────────────
            //
            // The live scan sees only what has STREAMED IN around the player. That is the right set
            // while there is anything there — the entities are real, their depletion state is real,
            // and they include types the hand-authored arrays never had. But when the area is empty
            // (everything picked, or nothing streamed yet) the farm is left with no candidate at
            // all and relocates, when a perfectly good node may be sitting 200 m away.
            //
            // ⚠️ THE ARRAYS ARE NOT A SECOND OPINION — they are a LAST resort. They are hand-snapped
            // coordinates that cannot know an object moved, vanished or sank into geometry after a
            // patch; running them alongside the live scan would re-introduce exactly the phantom
            // nodes phase 2 removed. Hence: consulted ONLY at marked == 0, and only for positions
            // BEYOND the live coverage, so a live-empty patch of ground is never papered over with
            // a stale marker sitting right where the scan just looked.
            //
            // ⚠️ These coordinates cannot be refreshed from the design tables. All 913 tables were
            // searched (5674 columns) for a known resource position: zero hits. Placement lives in
            // the Unity scene, not the tables. The way to extend this list is the Gather Harvest
            // toggle (GatherCoordinateHarvestFeature.cs), which writes real scanned positions.
            if (marked == 0)
            {
                this.MarkStaticFallbackGatherables(origin, line, fill, maxRange);
            }
        }

        // Live coverage radius. Inside this the live scan is authoritative and the static list must
        // stay out of the way; only candidates further out are worth offering.
        private const float StaticFallbackMinDistance = 60f;

        private bool staticFallbackLogged;

        private void MarkStaticFallbackGatherables(Vector3 origin, Material line, Material fill, float maxRange)
        {
            int drawn = 0;
            // HARVESTED sets, not the old hand-authored arrays — see HarvestedGatherCoordinates.cs.
            // The eight original kinds plus bamboo; mushrooms are deliberately absent — see below.
            drawn += this.MarkStaticFallbackSet(HarvestedStonePositions, this.showStoneRadar, "stone", origin, line, fill, maxRange);
            drawn += this.MarkStaticFallbackSet(HarvestedOrePositions, this.showOreRadar, "ore", origin, line, fill, maxRange);
            drawn += this.MarkStaticFallbackSet(HarvestedTreePositions, this.showTreeRadar, "tree", origin, line, fill, maxRange);
            drawn += this.MarkStaticFallbackSet(HarvestedRareTreePositions, this.showRareTreeRadar, "rare_tree", origin, line, fill, maxRange);
            drawn += this.MarkStaticFallbackSet(HarvestedAppleTreePositions, this.showAppleTreeRadar, "apple_tree", origin, line, fill, maxRange);
            drawn += this.MarkStaticFallbackSet(HarvestedOrangeTreePositions, this.showOrangeTreeRadar, "orange_tree", origin, line, fill, maxRange);
            drawn += this.MarkStaticFallbackSet(HarvestedBlueberryPositions, this.showBlueberryRadar, "blueberry", origin, line, fill, maxRange);
            drawn += this.MarkStaticFallbackSet(HarvestedRaspberryPositions, this.showRaspberryRadar, "raspberry", origin, line, fill, maxRange);
            drawn += this.MarkStaticFallbackSet(HarvestedBambooPositions, this.showBambooRadar, "bamboo", origin, line, fill, maxRange);

            // ⚠️ NO STATIC FALLBACK FOR MUSHROOMS, and the reason generalises: a harvested point is
            // only a promise for species whose OBJECT STAYS PUT. Trees, stone, ore, berries and
            // bamboo do — pick one and the entity remains, on cooldown, at the same coordinates, so
            // a recorded position still names a real thing.
            //
            // Mushrooms do not. Measured 2026-08-19 over five hand-picks: every one ended
            // `removed from the world` — no cooldown, the entity is deleted. So a harvested mushroom
            // coordinate is a SPAWN POINT, and at any moment most spawn points are empty (one
            // full-map pass found 64 mushrooms across five species, which is a sample of the places
            // they can appear, not a list of where they are).
            //
            // Offering them anyway is worse than offering nothing: the farm walks tens of metres to
            // a coordinate with nothing on it, and one run put 30 such points on the game map at
            // once ("live scan empty — offered 59 candidate(s)"). The live scan is the only honest
            // source for a species that comes and goes.

            if (drawn > 0 && !this.staticFallbackLogged)
            {
                this.staticFallbackLogged = true;
                ModLogger.Msg("[MapSpots] land radar: live scan empty — offered " + drawn
                    + " candidate(s) from the static list beyond "
                    + StaticFallbackMinDistance.ToString("F0") + "m.");
            }
        }

        private int MarkStaticFallbackSet(Vector3[] positions, bool enabled, string meshName,
            Vector3 origin, Material line, Material fill, float maxRange)
        {
            if (!enabled || positions == null)
            {
                return 0;
            }

            float minSqr = StaticFallbackMinDistance * StaticFallbackMinDistance;
            float maxSqr = maxRange * maxRange;
            int drawn = 0;
            for (int i = 0; i < positions.Length; i++)
            {
                float sqr = (positions[i] - origin).sqrMagnitude;
                if (sqr < minSqr || sqr > maxSqr)
                {
                    continue;
                }

                // ⚠️ A harvested point is a promise the OBJECT is there — it knows nothing about
                // cooldowns, and it bypasses the live-scan hide entirely (no netId, no component
                // to ask). That bypass was the carousel: with the local patch marked empty, the
                // eight dead rare trees were re-offered from HERE beyond streaming range, walked,
                // abandoned at ~40 m on the verdict, stamped for 600 s — and offered again. The
                // persisted ledger DOES know: it carries the position and the absolute end of
                // every long cooldown heard, across restarts.
                if (this.TryGetPersistedColdAtPosition(positions[i], out _))
                {
                    continue;
                }

                this.CreateMarker(positions[i], meshName, line, fill, null);
                drawn++;
            }

            return drawn;
        }

        private bool landGatherNewIds;
        // produceId/staticId -> where it landed and how many carry it.
        private struct LandGatherIdStat
        {
            public string Mesh;
            public int Count;
        }

        private readonly Dictionary<string, LandGatherIdStat> landGatherIdHistogram = new Dictionary<string, LandGatherIdStat>();
        private readonly HashSet<string> landGatherLoggedIds = new HashSet<string>();

        // ENTITY staticId -> marker mesh, for the families whose itemTypeID is 0.
        //
        // Read from the decrypted design tables (tools/HeartopiaTables, table `Dynamicbush`), NOT
        // guessed. I had assigned species from the arithmetic of five observed ids, then 130010
        // appeared between two of them and I called the pattern broken. It was not — the table
        // shows the layout exactly:
        //
        //   130001 平菇丛   Oyster Mushroom      _dynamicBushType 1  (base)
        //   130002-04       变种平菇丛1-3        type 2              (bizarre variants)
        //   130005 香菇丛   Shiitake             type 1
        //   130006-08       变种香菇丛1-3        type 2
        //   130009 口蘑丛   Button Mushroom      type 1
        //   130010-12       变种口蘑丛1-3        type 2   <-- the "anomaly"
        //   130013 牛肝菌丛 Penny Bun            type 1
        //   130014-16       变种牛肝菌丛1-3      type 2
        //   130017 松露丛   Black Truffle        type 1
        //   130018 松茸丛   Matsutake            type 3
        //
        // Base species really are 130001 + 4n; the three ids after each are its bizarre variants.
        // Every species I had guessed turned out right — but only by luck, and one look at the
        // table would have settled it before any of the guessing.
        //
        // 130019-130028 are not mapped. 130019/21/23/25 were a previous season's foraging plants.
        // 130027/130028 were the Slab Mining dig sites (远古召唤); those radar toggles are gone.
        //
        // 42001 is 橡走走 Oak-Oak — a daily roamer owned by RoamingCollectableFinderFeature, so it
        // is deliberately NOT handled here.
        private static string ResolveLandGatherMeshByStaticId(int staticId, HeartopiaComplete self, out bool known)
        {
            known = true;

            // ⚠️ SPECIES NAMES, NOT A GENERIC "mushroom".
            //
            // CreateMarker derives the label, icon and colour by looking for these substrings
            // (pleurotus/tricholoma/boletus/shiitake/truffle), and the marker geometry is always a
            // primitive quad — the string is never used to load an asset, so naming it after the
            // species is free. Returning a generic "mushroom" here is what made this scan and the
            // BRG mesh scan disagree about the same object: one produced "Mushroom", the other
            // "Button", and the map ended up with two markers on one spot.
            switch (staticId)
            {
                // Mushrooms: base species and its three bizarre variants share one toggle.
                case 130001: case 130002: case 130003: case 130004:
                    return self.showOysterMushroomRadar || self.showMushroomRadar ? "p_gather_pleurotus_00" : null;
                case 130005: case 130006: case 130007: case 130008:
                    return self.showShiitakeRadar || self.showMushroomRadar ? "p_gather_shiitake_00" : null;
                case 130009: case 130010: case 130011: case 130012:
                    return self.showButtonMushroomRadar || self.showMushroomRadar ? "p_gather_tricholoma_00" : null;
                case 130013: case 130014: case 130015: case 130016:
                    return self.showPennyBunRadar || self.showMushroomRadar ? "p_gather_boletus_00" : null;
                case 130017:
                    return self.showTruffleRadar || self.showMushroomRadar ? "p_gather_truffle_00" : null;

                // Matsutake has no dedicated toggle of its own — master switch only.
                case 130018:
                    return self.showMushroomRadar ? "mushroom" : null;
            }

            // Festival Dynamicbush nodes (Honey Mushroom, Hollow Tree, later passes). Mesh and
            // the English label come from EventGatherProvider; a disabled toggle stays known so
            // the scan does not fall through to a generic mushroom marker.
            if (self.IsActiveEventGatherStaticId(staticId))
            {
                return self.IsEventGatherRadarEnabled(staticId) ? self.EventGatherMeshHintFor(staticId) : null;
            }

            known = false;
            return null;
        }

        // itemId -> marker mesh, gated by the same toggles the array loops used. Static so the
        // mapping stays one table rather than a chain buried in the scan loop.
        private static string ResolveLandGatherMeshName(int itemId, HeartopiaComplete self, out bool known)
        {
            switch (itemId)
            {
                case 40021: case 40022: case 40501: case 40502:
                case 40101: case 40201: case 40004: case 40033:
                case 40001: case 40002: case 40003: case 40006:
                    known = true;
                    break;
                default:
                    known = false;
                    break;
            }

            switch (itemId)
            {
                case 40021: return self.showStoneRadar ? "stone" : null;
                case 40022: return self.showOreRadar ? "ore" : null;
                case 40501: return self.showBlueberryRadar ? "blueberry" : null;
                case 40502: return self.showRaspberryRadar ? "raspberry" : null;
                case 40101: return self.showAppleTreeRadar ? "apple_tree" : null;
                case 40201: return self.showOrangeTreeRadar ? "orange_tree" : null;
                case 40033: return self.showBambooRadar ? "bamboo" : null;
                case 40004: return self.showRareTreeRadar ? "rare_tree" : null;

                // 40001 is 灌木枝 / "Branch" — what a plain bush drops. It is NOT timber and
                // does not come from trees; grouping it here is what put a log icon on every bush.
                case 40001: return self.showBranchRadar ? "branch" : null;

                // Ordinary timber: several drop ids, one marker.
                case 40002:
                case 40003:
                case 40006:
                    return self.showTreeRadar ? "tree" : null;
            }

            return null;
        }
        private void ScanUnderwaterGatherables(Vector3 origin, Material line, Material fill, float maxRange)
        {
            if (!this.showGlasswortRadar && !this.showSeaGrapeRadar && !this.showWakameRadar)
            {
                return;
            }

            if (line == null || fill == null)
            {
                return;
            }

            // Populate/refresh the shared collectable snapshot (shared throttle with map-spots + the
            // cooldown sync — whoever asks first runs the single CollectableObjectComponent scan).
            this.RefreshCollectableScan();
            if (this.mapResEntities == null || this.mapResEntities.Count == 0)
            {
                return;
            }

            float maxSqr = maxRange * maxRange;
            int found = 0;
            int diagInRange = 0;

            for (int i = 0; i < this.mapResEntities.Count; i++)
            {
                MapResEntity entry = this.mapResEntities[i];
                if ((entry.Position - origin).sqrMagnitude > maxSqr)
                {
                    continue;
                }

                diagInRange++;

                // Resolve the produced item id: produceId → drop item (berries: 103→40502). Fall back to
                // the entity staticId in case a plant is modeled with the item id directly.
                int itemId = 0;
                if (entry.ProduceId > 0)
                {
                    this.TryGetProduceItemId(entry.ProduceId, out itemId);
                }
                if (itemId <= 0)
                {
                    itemId = entry.StaticId;
                }

                string meshName = null;
                if (itemId == UnderwaterGlasswortItemId && this.showGlasswortRadar)
                {
                    meshName = "glasswort";
                }
                else if (itemId == UnderwaterSeaGrapeItemId && this.showSeaGrapeRadar)
                {
                    meshName = "seagrape";
                }
                else if (itemId == UnderwaterWakameItemId && this.showWakameRadar)
                {
                    meshName = "wakame";
                }

                // Diagnostic, narrowed to the fruit/bush family (40100-40999: apples, berries AND the
                // underwater plants 40601-603) so the log reveals the underwater ids without flooding
                // one line per stone/ore/tree every scan.
                if (MasterLogUnderwaterRadar && (meshName != null || (itemId >= 40100 && itemId <= 40999)))
                {
                    ModLogger.Msg("[UnderwaterRadar] collectable produceId=" + entry.ProduceId
                        + " staticId=" + entry.StaticId + " itemId=" + itemId
                        + (meshName != null ? " -> " + meshName : string.Empty));
                }

                if (meshName == null)
                {
                    continue;
                }

                this.CreateMarker(entry.Position, meshName, line, fill, null);
                found++;
            }

            if (MasterLogUnderwaterRadar)
            {
                ModLogger.Msg("[UnderwaterRadar] snapshot " + this.mapResEntities.Count + " collectables, "
                    + diagInRange + " in range, marked " + found + ".");
            }
        }

        // Token: 0x06000018 RID: 24 RVA: 0x00005598 File Offset: 0x00003798
        // Insect/bird radar markers. Keyed by entity netId (or a position hash when the only feed is
        // the bird farm's position list). No IL2CPP GameObject is stored — those wrappers go stale
        // across frames. The component scan itself is throttled to RadarGOScanInterval so RunRadar
        // calls from the UI cannot GetComponents every time they fire.
        private struct RadarCreatureSpot
        {
            public uint NetId;
            public int ItemId;
            public Vector3 Position;
        }

        private const string InsectRadarMarkerPrefix = "InsectRadarMarker_";
        private const string BirdRadarMarkerPrefix = "BirdRadarMarker_";
        private readonly Dictionary<uint, GameObject> trackedInsectRadarMarkers = new Dictionary<uint, GameObject>();
        private readonly Dictionary<uint, int> insectRadarMarkerItemIds = new Dictionary<uint, int>();
        private readonly Dictionary<uint, GameObject> trackedBirdRadarMarkers = new Dictionary<uint, GameObject>();
        private readonly Dictionary<uint, int> birdRadarMarkerItemIds = new Dictionary<uint, int>();
        private readonly List<RadarCreatureSpot> radarCreatureSpots = new List<RadarCreatureSpot>(64);
        private readonly HashSet<uint> radarCreatureSeen = new HashSet<uint>();
        private readonly List<uint> radarCreatureRemove = new List<uint>(32);
        private readonly List<uint> radarCreaturePins = new List<uint>(64);
        private readonly HashSet<uint> radarVivariumNetIds = new HashSet<uint>();
        private float nextInsectRadarComponentScanAt = -999f;
        private float nextBirdRadarComponentScanAt = -999f;

        private void SyncInsectRadarMarkers(Vector3 origin, Material line, Material fill)
        {
            float now = Time.unscaledTime;
            if (now < this.nextInsectRadarComponentScanAt)
            {
                return;
            }

            this.nextInsectRadarComponentScanAt = now + RadarGOScanInterval;
            if (!this.TryCollectInsectRadarSpots(this.radarCreatureSpots))
            {
                return;
            }

            this.ApplyCreatureRadarSpots(this.radarCreatureSpots, this.trackedInsectRadarMarkers, this.insectRadarMarkerItemIds,
                "insect", "Insect", InsectRadarMarkerPrefix, origin, line, fill);
        }

        private void SyncBirdRadarMarkers(Vector3 origin, Material line, Material fill)
        {
            // Auto Bird Farm already paid for a GetComponents (or photo-mode) scan and left positions
            // in _auraMonoBirdRadarPositions. Reuse that list instead of scanning again. It has no
            // netIds and no names, so a species allow-list still takes the component path below —
            // IsRadarBirdObjectAllowed / IsBirdSpeciesAllowed need an id the position list does not carry.
            if (BirdNetFarm.IsEnabled
                && this.radarBirdSpeciesFilter.Count == 0
                && this._auraMonoBirdRadarPositions.Count > 0)
            {
                this.SyncBirdRadarMarkersFromPositions(this._auraMonoBirdRadarPositions, origin, line, fill);
                return;
            }

            float now = Time.unscaledTime;
            if (now < this.nextBirdRadarComponentScanAt)
            {
                return;
            }

            this.nextBirdRadarComponentScanAt = now + RadarGOScanInterval;
            if (!this.TryCollectBirdRadarSpots(this.radarCreatureSpots))
            {
                return;
            }

            this.ApplyCreatureRadarSpots(this.radarCreatureSpots, this.trackedBirdRadarMarkers, this.birdRadarMarkerItemIds,
                "bird", "Bird", BirdRadarMarkerPrefix, origin, line, fill);
        }

        private void SyncBirdRadarMarkersFromPositions(List<Vector3> positions, Vector3 origin, Material line, Material fill)
        {
            this.radarCreatureSpots.Clear();
            this.radarCreatureSeen.Clear();
            for (int i = 0; i < positions.Count; i++)
            {
                Vector3 birdPosition = positions[i];
                if (birdPosition == Vector3.zero)
                {
                    continue;
                }

                uint key = RadarPositionMarkerKey(birdPosition);
                while (!this.radarCreatureSeen.Add(key))
                {
                    key++;
                    if (key == 0U)
                    {
                        key = 1U;
                    }
                }

                RadarCreatureSpot spot = new RadarCreatureSpot();
                spot.NetId = key;
                spot.ItemId = 0;
                spot.Position = birdPosition;
                this.radarCreatureSpots.Add(spot);
            }

            this.ApplyCreatureRadarSpots(this.radarCreatureSpots, this.trackedBirdRadarMarkers, this.birdRadarMarkerItemIds,
                "bird", "Bird", BirdRadarMarkerPrefix, origin, line, fill);
        }

        // Same discovery as TryGetLoadedInsectTargetsViaGetComponents (InsectComponent via
        // Entities.GetComponents, entity pinned for the field reads). Item id is read while the
        // entity is still pinned so the species allow-list matches IsRadarInsectObjectAllowed /
        // IsInsectNetIdAllowed without a second lookup. Returns false only when the query could
        // not run; an empty world is a successful scan so stale markers are dropped.
        private bool TryCollectInsectRadarSpots(List<RadarCreatureSpot> spots)
        {
            spots.Clear();
            if (!this.TryHomelandFarmIsAuraMonoGetComponentsReady(out _))
            {
                return false;
            }

            IntPtr insectClass = this.FindAuraMonoClassByFullName("XDTLevelAndEntity.Gameplay.Component.Insect.InsectComponent");
            if (insectClass == IntPtr.Zero)
            {
                insectClass = this.FindAuraMonoClassByFullName("ScriptsRefactory.LevelAndEntity.Gameplay.Component.Insect.InsectComponent");
            }

            if (insectClass == IntPtr.Zero)
            {
                return false;
            }

            this.CollectInsectVivariumNetIds(this.radarVivariumNetIds);
            this.EnsureEntityResIdMethods();

            FreeAuraMonoPins(this.radarCreaturePins);
            bool queried = this.TryAuraMonoGetComponentObjects(insectClass, out List<IntPtr> components, out bool infrastructureOk, this.radarCreaturePins);
            if (!infrastructureOk)
            {
                FreeAuraMonoPins(this.radarCreaturePins);
                return false;
            }

            if (!queried || components == null)
            {
                FreeAuraMonoPins(this.radarCreaturePins);
                return true;
            }

            bool filterSpecies = this.radarInsectSpeciesFilter.Count > 0;
            this.radarCreatureSeen.Clear();
            try
            {
                for (int i = 0; i < components.Count; i++)
                {
                    IntPtr componentObj = components[i];
                    if (componentObj == IntPtr.Zero)
                    {
                        continue;
                    }

                    IntPtr entityObj = IntPtr.Zero;
                    if ((!this.TryGetMonoObjectMember(componentObj, "entity", out entityObj) || entityObj == IntPtr.Zero)
                        && (!this.TryGetMonoObjectMember(componentObj, "_entity", out entityObj) || entityObj == IntPtr.Zero))
                    {
                        continue;
                    }

                    uint entityPin = AuraMonoPinNew(entityObj);
                    try
                    {
                        if (!this.TryGetAuraMonoEntityNetId(entityObj, out uint netId) || netId == 0U || !this.radarCreatureSeen.Add(netId))
                        {
                            continue;
                        }

                        if (this.radarVivariumNetIds.Contains(netId))
                        {
                            continue;
                        }

                        string entityName = null;
                        if (!this.TryGetMonoStringMember(entityObj, "name", out entityName))
                        {
                            this.TryGetMonoStringMember(entityObj, "_name", out entityName);
                        }

                        if (IsRadarInsectEntityNameDisplay(entityName))
                        {
                            continue;
                        }

                        if (!this.TryGetAuraMonoEntityPosition(entityObj, out Vector3 position) || position == Vector3.zero)
                        {
                            if (!this.TryGetEntityPositionByNetIdMono(netId, out position) && !this.TryGetEntityPositionByNetId(netId, out position))
                            {
                                continue;
                            }
                        }

                        if (position == Vector3.zero)
                        {
                            continue;
                        }

                        int itemId = 0;
                        this.TryGetCollectableStaticIdViaAura(entityObj, out itemId);
                        if (itemId <= 0)
                        {
                            TryGetInsectItemIdFromPrefabName(entityName, out itemId);
                        }

                        // Same allow-list as IsRadarInsectObjectAllowed. An empty filter allows every id,
                        // including 0 (name and res id both unread).
                        if (filterSpecies && !this.IsInsectSpeciesAllowed(itemId))
                        {
                            continue;
                        }

                        RadarCreatureSpot spot = new RadarCreatureSpot();
                        spot.NetId = netId;
                        spot.ItemId = itemId;
                        spot.Position = position;
                        spots.Add(spot);
                    }
                    finally
                    {
                        AuraMonoPinFree(entityPin);
                    }
                }
            }
            catch
            {
                // A moved mono object mid-walk. Keep the spots already scalarized.
            }
            finally
            {
                FreeAuraMonoPins(this.radarCreaturePins);
            }

            return true;
        }

        // InsectInVivariumComponent is the display/aquarium insect the old GameObject filter rejected
        // via GetComponent("InsectInVivariumComponent"). Wild InsectComponent entities are not in this set.
        private void CollectInsectVivariumNetIds(HashSet<uint> netIds)
        {
            netIds.Clear();
            IntPtr vivariumClass = this.FindAuraMonoClassByFullName("XDTLevelAndEntity.Gameplay.Component.Insect.InsectInVivariumComponent");
            if (vivariumClass == IntPtr.Zero)
            {
                vivariumClass = this.FindAuraMonoClassByFullName("ScriptsRefactory.LevelAndEntity.Gameplay.Component.Insect.InsectInVivariumComponent");
            }

            if (vivariumClass == IntPtr.Zero)
            {
                return;
            }

            List<uint> pins = new List<uint>();
            try
            {
                bool queried = this.TryAuraMonoGetComponentObjects(vivariumClass, out List<IntPtr> components, out bool infrastructureOk, pins);
                if (!infrastructureOk || !queried || components == null)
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

                    IntPtr entityObj = IntPtr.Zero;
                    if ((!this.TryGetMonoObjectMember(componentObj, "entity", out entityObj) || entityObj == IntPtr.Zero)
                        && (!this.TryGetMonoObjectMember(componentObj, "_entity", out entityObj) || entityObj == IntPtr.Zero))
                    {
                        continue;
                    }

                    uint entityPin = AuraMonoPinNew(entityObj);
                    try
                    {
                        if (this.TryGetAuraMonoEntityNetId(entityObj, out uint netId) && netId != 0U)
                        {
                            netIds.Add(netId);
                        }
                    }
                    finally
                    {
                        AuraMonoPinFree(entityPin);
                    }
                }
            }
            finally
            {
                FreeAuraMonoPins(pins);
            }
        }

        // BirdComponent / BirdScannableComponent / PerchBirdComponent — the same classes
        // TryFillBirdPresencePositions and TryCollectBirdFarmAuraBirdEntities query. Pins stay
        // local to this call. Species filtering uses IsBirdSpeciesAllowed, which is the allow-list
        // IsRadarBirdObjectAllowed applied through the prefab name on the old scene walk.
        private bool TryCollectBirdRadarSpots(List<RadarCreatureSpot> spots)
        {
            spots.Clear();
            if (!this.TryHomelandFarmIsAuraMonoGetComponentsReady(out _))
            {
                return false;
            }

            this.TryResolveAuraMonoBirdComponentClasses(out IntPtr birdComponentClass, out IntPtr birdScannableClass, out IntPtr perchBirdComponentClass, out _, out _);
            if (birdComponentClass == IntPtr.Zero && birdScannableClass == IntPtr.Zero && perchBirdComponentClass == IntPtr.Zero)
            {
                return false;
            }

            bool committed = false;
            bool filterSpecies = this.radarBirdSpeciesFilter.Count > 0;
            this.radarCreatureSeen.Clear();
            IntPtr[] classes = { birdComponentClass, birdScannableClass, perchBirdComponentClass };
            try
            {
                for (int c = 0; c < classes.Length; c++)
                {
                    IntPtr cls = classes[c];
                    if (cls == IntPtr.Zero)
                    {
                        continue;
                    }

                    FreeAuraMonoPins(this.radarCreaturePins);
                    bool queried = this.TryAuraMonoGetComponentObjects(cls, out List<IntPtr> components, out bool infrastructureOk, this.radarCreaturePins);
                    if (infrastructureOk)
                    {
                        committed = true;
                    }

                    if (!queried || components == null)
                    {
                        continue;
                    }

                    for (int i = 0; i < components.Count; i++)
                    {
                        IntPtr componentObj = components[i];
                        if (componentObj == IntPtr.Zero)
                        {
                            continue;
                        }

                        IntPtr entityObj = IntPtr.Zero;
                        if ((!this.TryGetMonoObjectMember(componentObj, "entity", out entityObj) || entityObj == IntPtr.Zero)
                            && (!this.TryGetMonoObjectMember(componentObj, "_entity", out entityObj) || entityObj == IntPtr.Zero))
                        {
                            continue;
                        }

                        uint entityPin = AuraMonoPinNew(entityObj);
                        try
                        {
                            bool hasNetId = this.TryGetAuraMonoEntityNetId(entityObj, out uint netId) && netId != 0U;
                            if (!hasNetId || this.radarCreatureSeen.Contains(netId))
                            {
                                continue;
                            }

                            string entityName = null;
                            if (!this.TryGetMonoStringMember(entityObj, "name", out entityName))
                            {
                                this.TryGetMonoStringMember(entityObj, "_name", out entityName);
                            }

                            if (IsRadarBirdEntityNameRejected(entityName))
                            {
                                this.radarCreatureSeen.Add(netId);
                                continue;
                            }

                            // Position miss does not consume the netId: another bird class on the
                            // same entity may still resolve a position.
                            if (!this.TryGetAuraMonoEntityPosition(entityObj, out Vector3 position) || position == Vector3.zero)
                            {
                                continue;
                            }

                            int itemId = this.TryReadBirdStaticIdViaAuraMonoObject(componentObj);
                            if (itemId <= 0)
                            {
                                TryGetBirdItemIdFromPrefabName(entityName, out itemId);
                            }

                            if (itemId <= 0 && filterSpecies)
                            {
                                itemId = this.TryReadBirdStaticIdViaAuraMono(entityObj);
                                if (itemId <= 0)
                                {
                                    itemId = this.TryGetEntityStaticId(netId);
                                }
                            }

                            if (filterSpecies && !this.IsBirdSpeciesAllowed(itemId))
                            {
                                this.radarCreatureSeen.Add(netId);
                                continue;
                            }

                            this.radarCreatureSeen.Add(netId);
                            RadarCreatureSpot spot = new RadarCreatureSpot();
                            spot.NetId = netId;
                            spot.ItemId = itemId;
                            spot.Position = position;
                            spots.Add(spot);
                        }
                        finally
                        {
                            AuraMonoPinFree(entityPin);
                        }
                    }
                }
            }
            catch
            {
                // A moved mono object mid-walk. Keep the spots already scalarized.
            }
            finally
            {
                FreeAuraMonoPins(this.radarCreaturePins);
            }

            return committed;
        }

        private void ApplyCreatureRadarSpots(
            List<RadarCreatureSpot> spots,
            Dictionary<uint, GameObject> markers,
            Dictionary<uint, int> itemIds,
            string meshName,
            string canonicalLabel,
            string namePrefix,
            Vector3 origin,
            Material line,
            Material fill)
        {
            this.radarCreatureSeen.Clear();
            float maxRange = Mathf.Max(25f, this.radarMaxDistance);
            float maxRangeSqr = maxRange * maxRange;
            for (int i = 0; i < spots.Count; i++)
            {
                RadarCreatureSpot spot = spots[i];
                if (spot.NetId == 0U || spot.Position == Vector3.zero)
                {
                    continue;
                }

                Vector3 delta = spot.Position - origin;
                if (delta.sqrMagnitude > maxRangeSqr)
                {
                    continue;
                }

                if (!this.radarCreatureSeen.Add(spot.NetId))
                {
                    continue;
                }

                GameObject existing;
                if (markers.TryGetValue(spot.NetId, out existing) && existing != null)
                {
                    existing.transform.position = spot.Position;
                    if (spot.ItemId > 0)
                    {
                        itemIds[spot.NetId] = spot.ItemId;
                        this.ApplyRadarCreatureMarkerIdentity(existing, canonicalLabel, spot.ItemId);
                    }

                    continue;
                }

                GameObject marker = this.CreateMarker(spot.Position, meshName, line, fill, null);
                if (marker == null)
                {
                    continue;
                }

                marker.name = namePrefix + spot.NetId.ToString();
                markers[spot.NetId] = marker;
                itemIds[spot.NetId] = spot.ItemId;
                this.ApplyRadarCreatureMarkerIdentity(marker, canonicalLabel, spot.ItemId);
            }

            this.radarCreatureRemove.Clear();
            foreach (KeyValuePair<uint, GameObject> tracked in markers)
            {
                if (tracked.Value == null || !this.radarCreatureSeen.Contains(tracked.Key))
                {
                    this.radarCreatureRemove.Add(tracked.Key);
                }
            }

            for (int i = 0; i < this.radarCreatureRemove.Count; i++)
            {
                uint key = this.radarCreatureRemove[i];
                GameObject marker;
                if (markers.TryGetValue(key, out marker) && marker != null)
                {
                    this.RemoveMarkerMetadata(marker);
                    Object.Destroy(marker);
                }

                markers.Remove(key);
                itemIds.Remove(key);
            }
        }

        private void ApplyRadarCreatureMarkerIdentity(GameObject marker, string canonicalLabel, int itemId)
        {
            if (marker == null || itemId <= 0)
            {
                return;
            }

            RadarMarkerMetadata metadata = this.GetMarkerMetadata(marker);
            if (metadata == null)
            {
                return;
            }

            metadata.MapSpeciesItemId = itemId;
            if (this.TryGetRadarStaticIdIconKey(itemId, out string iconKey) && !string.IsNullOrWhiteSpace(iconKey))
            {
                metadata.SpecificIconKey = iconKey;
                return;
            }

            EnsureRadarSpeciesIconKeys();
            Dictionary<int, string> keys = string.Equals(canonicalLabel, "Insect", StringComparison.Ordinal)
                ? radarInsectItemIconKeys
                : radarBirdItemIconKeys;
            string speciesKey;
            if (keys != null && keys.TryGetValue(itemId, out speciesKey) && !string.IsNullOrWhiteSpace(speciesKey))
            {
                metadata.SpecificIconKey = speciesKey;
            }
        }

        private void ClearInsectRadarMarkers()
        {
            this.ClearCreatureRadarMarkers(this.trackedInsectRadarMarkers, this.insectRadarMarkerItemIds);
        }

        private void ClearBirdRadarMarkers()
        {
            this.ClearCreatureRadarMarkers(this.trackedBirdRadarMarkers, this.birdRadarMarkerItemIds);
        }

        private void ClearCreatureRadarMarkers(Dictionary<uint, GameObject> markers, Dictionary<uint, int> itemIds)
        {
            foreach (KeyValuePair<uint, GameObject> entry in markers)
            {
                if (entry.Value != null)
                {
                    this.RemoveMarkerMetadata(entry.Value);
                    Object.Destroy(entry.Value);
                }
            }

            markers.Clear();
            itemIds.Clear();
        }

        private void DestroyCreatureRadarMarker(GameObject marker)
        {
            if (marker == null)
            {
                return;
            }

            this.UntrackCreatureRadarMarker(marker);
            this.RemoveMarkerMetadata(marker);
            Object.Destroy(marker);
        }

        private void UntrackCreatureRadarMarker(GameObject marker)
        {
            this.UntrackCreatureRadarMarker(this.trackedInsectRadarMarkers, this.insectRadarMarkerItemIds, marker);
            this.UntrackCreatureRadarMarker(this.trackedBirdRadarMarkers, this.birdRadarMarkerItemIds, marker);
        }

        private void UntrackCreatureRadarMarker(Dictionary<uint, GameObject> markers, Dictionary<uint, int> itemIds, GameObject marker)
        {
            if (marker == null || markers.Count == 0)
            {
                return;
            }

            uint removeKey = 0U;
            bool found = false;
            foreach (KeyValuePair<uint, GameObject> entry in markers)
            {
                if (entry.Value == marker)
                {
                    removeKey = entry.Key;
                    found = true;
                    break;
                }
            }

            if (!found)
            {
                return;
            }

            markers.Remove(removeKey);
            itemIds.Remove(removeKey);
        }

        private void DropComponentRadarMarkersRejectedBySpeciesFilter(bool insects)
        {
            Dictionary<uint, GameObject> markers = insects ? this.trackedInsectRadarMarkers : this.trackedBirdRadarMarkers;
            Dictionary<uint, int> itemIds = insects ? this.insectRadarMarkerItemIds : this.birdRadarMarkerItemIds;
            if (markers.Count == 0)
            {
                return;
            }

            this.radarCreatureRemove.Clear();
            foreach (KeyValuePair<uint, GameObject> entry in markers)
            {
                int itemId;
                itemIds.TryGetValue(entry.Key, out itemId);
                bool allowed = insects ? this.IsInsectSpeciesAllowed(itemId) : this.IsBirdSpeciesAllowed(itemId);
                if (allowed)
                {
                    continue;
                }

                this.radarCreatureRemove.Add(entry.Key);
            }

            for (int i = 0; i < this.radarCreatureRemove.Count; i++)
            {
                uint key = this.radarCreatureRemove[i];
                GameObject marker;
                if (markers.TryGetValue(key, out marker) && marker != null)
                {
                    this.RemoveMarkerMetadata(marker);
                    Object.Destroy(marker);
                }

                markers.Remove(key);
                itemIds.Remove(key);
            }

            if (insects)
            {
                this.nextInsectRadarComponentScanAt = -999f;
            }
            else
            {
                this.nextBirdRadarComponentScanAt = -999f;
            }
        }

        // Mono entity names are not Unity clone names. Only reject a string that already looks like
        // the old scene-object filter (display keywords, or a clone that is not p_insect_insect).
        private static bool IsRadarInsectEntityNameDisplay(string entityName)
        {
            if (string.IsNullOrEmpty(entityName))
            {
                return false;
            }

            string lower = entityName.ToLowerInvariant();
            if (lower.Contains("vivarium") || lower.Contains("vivaruim") || lower.Contains("aquarium")
                || lower.Contains("terrarium") || lower.Contains("insectarium") || lower.Contains("showcase"))
            {
                return true;
            }

            return lower.Contains("(clone)")
                && lower.Contains("p_insect")
                && !lower.Contains("p_insect_insect");
        }

        // Keeps ShouldTrackBirdObject's rejection of scanners and non-bird p_bird props when the
        // entity name is a Unity clone name. A plain entity name is not rejected.
        private static bool IsRadarBirdEntityNameRejected(string entityName)
        {
            if (string.IsNullOrEmpty(entityName))
            {
                return false;
            }

            string lower = entityName.ToLowerInvariant();
            if (lower.Contains("birdscanner"))
            {
                return true;
            }

            return lower.Contains("(clone)")
                && lower.Contains("p_bird")
                && !lower.Contains("p_bird_bird");
        }

        private static uint RadarPositionMarkerKey(Vector3 position)
        {
            int x = Mathf.RoundToInt(position.x * 4f);
            int y = Mathf.RoundToInt(position.y * 4f);
            int z = Mathf.RoundToInt(position.z * 4f);
            unchecked
            {
                uint key = (uint)(x * 73856093 ^ y * 19349663 ^ z * 83492791);
                return key == 0U ? 1U : key;
            }
        }

        private static bool IsInsectRadarMarkerName(string markerName)
        {
            return !string.IsNullOrEmpty(markerName)
                && markerName.StartsWith(InsectRadarMarkerPrefix, StringComparison.Ordinal);
        }

        private static bool IsBirdRadarMarkerName(string markerName)
        {
            return !string.IsNullOrEmpty(markerName)
                && markerName.StartsWith(BirdRadarMarkerPrefix, StringComparison.Ordinal);
        }

        private bool TryParseCreatureRadarMarkerKey(string markerName, out uint key)
        {
            key = 0U;
            if (string.IsNullOrEmpty(markerName))
            {
                return false;
            }

            string rest;
            if (markerName.StartsWith(InsectRadarMarkerPrefix, StringComparison.Ordinal))
            {
                rest = markerName.Substring(InsectRadarMarkerPrefix.Length);
            }
            else if (markerName.StartsWith(BirdRadarMarkerPrefix, StringComparison.Ordinal))
            {
                rest = markerName.Substring(BirdRadarMarkerPrefix.Length);
            }
            else
            {
                return false;
            }

            return uint.TryParse(rest, out key) && key != 0U;
        }

        private GameObject CreateMarker(Vector3 pos, string meshName, Material xRay, Material bg, GameObject targetObject = null)
        {
            bool flag = meshName.Contains("step0") || meshName.Contains("_cooldown") || meshName == "blueberry_cooldown" || meshName == "raspberry_cooldown";
            string text = meshName.ToLower();
            string text2 = "Mushroom";
            string icon = "?"; // Default mushroom icon
            Color endColor = Color.white;
            Color bgColor = new Color(0.5f, 0.5f, 0.5f, 0.7f); // Default gray background
            bool flag2 = meshName == "blueberry" || meshName == "blueberry_cooldown";
            if (flag2)
            {
                text2 = "Blueberry";
                icon = "?";
                endColor = new Color(0.3f, 0.5f, 1f); // Light blue
                bgColor = new Color(0.1f, 0.2f, 0.5f, 0.85f);
            }
            else
            {
                bool flag3 = meshName == "raspberry" || meshName == "raspberry_cooldown";
                if (flag3)
                {
                    text2 = "Raspberry";
                    icon = "?";
                    endColor = new Color(1f, 0.3f, 0.4f); // Light red
                    bgColor = new Color(0.5f, 0.1f, 0.15f, 0.85f);
                }
                else
                {
                    bool flag4 = meshName == "bubble";
                    if (flag4)
                    {
                        text2 = "Bubble";
                        icon = "?";
                        endColor = new Color(1f, 0.5f, 1f); // Light magenta
                        bgColor = new Color(0.4f, 0.1f, 0.4f, 0.85f);
                    }
                    else
                    {
                        bool flag5 = meshName == "insect";
                        if (flag5)
                        {
                            text2 = "Insect";
                            icon = "?";
                            endColor = new Color(1f, 0.8f, 0.4f); // Light orange
                            bgColor = new Color(0.5f, 0.3f, 0.1f, 0.85f);
                        }
                        else
                        {
                            bool flagBird = meshName == "bird";
                            if (flagBird)
                            {
                                text2 = "Bird";
                                icon = "?";
                                endColor = new Color(0.95f, 0.95f, 0.55f);
                                bgColor = new Color(0.45f, 0.35f, 0.08f, 0.85f);
                            }
                            else
                            {
                                if (meshName == "oakoak" || meshName == "oakoak_cooldown")
                                {
                                    text2 = "Oak-Oak";
                                    icon = "[Oa]";
                                    endColor = new Color(0.92f, 0.76f, 0.35f);
                                    bgColor = new Color(0.34f, 0.24f, 0.05f, 0.9f);
                                }
                                else if (meshName == "fluorite" || meshName == "fluorite_cooldown")
                                {
                                    text2 = "Flawless Fluorite";
                                    icon = "[Fl]";
                                    endColor = new Color(0.74f, 0.56f, 1f);
                                    bgColor = new Color(0.26f, 0.13f, 0.46f, 0.9f);
                                }
                                else if (meshName == "otherplayermorph")
                                {
                                    text2 = "Morph";
                                    icon = "[M]";
                                    endColor = new Color(1f, 0.72f, 0.38f);
                                    bgColor = new Color(0.42f, 0.22f, 0.08f, 0.9f);
                                }
                                else if (meshName == "otherplayer")
                                {
                                    text2 = "Player";
                                    icon = "[P]";
                                    endColor = new Color(0.45f, 0.88f, 1f);
                                    bgColor = new Color(0.08f, 0.22f, 0.42f, 0.9f);
                                }
                                else
                                {
                                bool flagRareTree = meshName == "rare_tree" || meshName == "rare_tree_cooldown";
                                if (flagRareTree)
                                {
                                    text2 = "Rare Tree";
                                    icon = "?";
                                    endColor = new Color(1f, 0.84f, 0f);
                                    bgColor = new Color(0.6f, 0.45f, 0.05f, 0.86f);
                                }

                                bool flagApple = meshName == "apple_tree" || meshName == "apple_tree_cooldown";
                                if (flagApple)
                                {
                                    text2 = "Apple Tree";
                                    icon = "[A]";
                                    endColor = new Color(1f, 0.45f, 0.45f);
                                    bgColor = new Color(0.15f, 0.35f, 0.1f, 0.85f);
                                }

                                bool flagOrange = meshName == "orange_tree" || meshName == "orange_tree_cooldown";
                                if (flagOrange)
                                {
                                    text2 = "Mandarin Tree";
                                    icon = "[M]";
                                    endColor = new Color(1f, 0.7f, 0.35f);
                                    bgColor = new Color(0.35f, 0.18f, 0.05f, 0.85f);
                                }

                                bool flagBamboo = meshName == "bamboo" || meshName == "bamboo_cooldown";
                                if (flagBamboo)
                                {
                                    text2 = "Bamboo";
                                    icon = "?";
                                    // Green, distinct from the blue timber markers standing next to it.
                                    endColor = new Color(0.45f, 0.9f, 0.5f);
                                    bgColor = new Color(0.08f, 0.34f, 0.12f, 0.86f);
                                }
                                else if (meshName == "branch" || meshName == "branch_cooldown")
                                {
                                    text2 = "Branch";
                                    icon = "?";
                                    // Warm brown, deliberately unlike the blue timber markers.
                                    endColor = new Color(0.78f, 0.62f, 0.36f);
                                    bgColor = new Color(0.30f, 0.20f, 0.08f, 0.86f);
                                }
                                else if (meshName == "tree" || meshName == "tree_cooldown")
                                {
                                    text2 = "Tree";
                                    icon = "?";
                                    endColor = new Color(0.72f, 0.86f, 1f);
                                    bgColor = new Color(0.05f, 0.22f, 0.72f, 0.86f);
                                }
                                else
                                {
                                    bool flag35 = meshName == "fishshadow" || meshName == "fish";
                                    if (flag35)
                                    {
                                        text2 = "Fish Shadow";
                                        icon = "[F]";
                                        endColor = new Color(0.2f, 0.6f, 1f); // Light blue
                                        bgColor = new Color(0.05f, 0.2f, 0.5f, 0.85f);
                                    }
                                    else
                                    {
                                        bool flagMeteorType = meshName == "meteor";
                                        if (flagMeteorType)
                                        {
                                            text2 = "Meteor";
                                            icon = "?";
                                            endColor = new Color(1f, 0.6f, 0.2f);
                                            bgColor = new Color(0.45f, 0.2f, 0.05f, 0.88f);
                                        }

                                        bool flagRockType = meshName == "stone" || meshName == "stone_cooldown";
                                        if (flagRockType)
                                        {
                                            text2 = "Stone";
                                            icon = "?";
                                            endColor = new Color(0.7f, 0.7f, 0.7f);
                                            bgColor = new Color(0.2f, 0.2f, 0.2f, 0.85f);
                                        }

                                        bool flagOreType = meshName == "ore" || meshName == "ore_cooldown";
                                        if (flagOreType)
                                        {
                                            text2 = "Ore";
                                            icon = "?";
                                            endColor = new Color(0.8f, 0.6f, 0.4f); // brownish
                                            bgColor = new Color(0.25f, 0.18f, 0.1f, 0.85f);
                                        }

                                        bool flag6 = text.Contains("pleurotus");
                                        if (flag6)
                                        {
                                            text2 = "Oyster";
                                            icon = "?";
                                            endColor = new Color(0.5f, 1f, 1f); // Light cyan
                                            bgColor = new Color(0.1f, 0.4f, 0.4f, 0.85f);
                                        }
                                        else
                                        {
                                            bool flag7 = text.Contains("tricholoma");
                                            if (flag7)
                                            {
                                                text2 = "Button";
                                                icon = "?";
                                                endColor = new Color(0.6f, 1f, 0.6f); // Light green
                                                bgColor = new Color(0.15f, 0.4f, 0.15f, 0.85f);
                                            }
                                            else
                                            {
                                                bool flag8 = text.Contains("boletus");
                                                if (flag8)
                                                {
                                                    text2 = "Penny Bun";
                                                    icon = "?";
                                                    endColor = new Color(0.9f, 0.7f, 1f); // Light purple
                                                    bgColor = new Color(0.35f, 0.2f, 0.5f, 0.85f);
                                                }
                                                else
                                                {
                                                    bool flag9 = text.Contains("shiitake");
                                                    if (flag9)
                                                    {
                                                        text2 = "Shiitake";
                                                        icon = "?";
                                                        endColor = new Color(1f, 0.7f, 0.5f); // Light orange-brown
                                                        bgColor = new Color(0.5f, 0.25f, 0.1f, 0.85f);
                                                    }
                                                    else
                                                    {
                                                        bool flag10 = text.Contains("truffle");
                                                        if (flag10)
                                                        {
                                                            text2 = "Truffle";
                                                            icon = "?";
                                                            endColor = new Color(1f, 1f, 0.5f); // Light yellow
                                                            bgColor = new Color(0.5f, 0.5f, 0.1f, 0.85f);
                                                        }
                                                        else if (text.Contains("honeyfungus"))
                                                        {
                                                            text2 = "Honey Mushroom";
                                                            icon = "[HM]";
                                                            endColor = new Color(1f, 0.78f, 0.25f);
                                                            bgColor = new Color(0.45f, 0.28f, 0.05f, 0.85f);
                                                        }
                                                        else if (text.Contains("deadtree"))
                                                        {
                                                            text2 = "Hollow Tree";
                                                            icon = "[HT]";
                                                            endColor = new Color(0.72f, 0.62f, 0.48f);
                                                            bgColor = new Color(0.28f, 0.22f, 0.14f, 0.85f);
                                                        }
                                                        else if (this.TryMatchEventGatherMeshLabel(text, out string eventGatherLabel))
                                                        {
                                                            text2 = eventGatherLabel;
                                                            icon = "[Ev]";
                                                            endColor = new Color(1f, 0.78f, 0.25f);
                                                            bgColor = new Color(0.45f, 0.28f, 0.05f, 0.85f);
                                                        }
                                                        else if (text.Contains("seaasparagus") || text.Contains("glasswort"))
                                                        {
                                                            text2 = "Glasswort";
                                                            icon = "[Gw]";
                                                            endColor = new Color(0.5f, 1f, 0.75f); // seafoam green
                                                            bgColor = new Color(0.1f, 0.4f, 0.28f, 0.85f);
                                                        }
                                                        else if (text.Contains("seagrape"))
                                                        {
                                                            text2 = "Sea Grape";
                                                            icon = "[Sg]";
                                                            endColor = new Color(0.65f, 0.85f, 1f); // light aqua
                                                            bgColor = new Color(0.12f, 0.3f, 0.5f, 0.85f);
                                                        }
                                                        else if (text.Contains("wakame"))
                                                        {
                                                            text2 = "Wakame";
                                                            icon = "[Wk]";
                                                            endColor = new Color(0.45f, 0.9f, 0.55f); // kelp green
                                                            bgColor = new Color(0.1f, 0.38f, 0.2f, 0.85f);
                                                        }
                                                        else if (text.Contains("contaminated"))
                                                        {
                                                            text2 = "Contaminated";
                                                            icon = "[!]";
                                                            endColor = new Color(0.7f, 1f, 0.2f); // toxic yellow-green
                                                            bgColor = new Color(0.32f, 0.4f, 0.05f, 0.88f);
                                                        }
                                                    }
                                                }
                                            }
                                        }
                                    }
                                }
                            }
                        }
                    }
                }
            }
                            }
            // Pet poop (PetPoopFeature.cs) - not part of the forage chain above.
            if (meshName == "petpoop")
            {
                text2 = "Dog Poop";
                icon = "?";
                endColor = new Color(0.72f, 0.52f, 0.3f); // brown
                bgColor = new Color(0.3f, 0.18f, 0.08f, 0.88f);
            }
            // Season snowdrift / replacement watcher (SnowSculptureFeature.cs).
            if (meshName == "snowpile")
            {
                text2 = "Snow Pile";
                icon = "?";
                endColor = new Color(0.85f, 0.95f, 1f); // snow white-blue
                bgColor = new Color(0.15f, 0.32f, 0.52f, 0.88f);
            }
            if (meshName == "repairkit")
            {
                text2 = "Repair Kit";
                icon = "?";
                endColor = new Color(0.45f, 0.85f, 0.95f);
                bgColor = new Color(0.08f, 0.28f, 0.36f, 0.88f);
            }
            if (meshName == "rolypoly")
            {
                text2 = "Roly-Poly Acorn";
                icon = "?";
                endColor = new Color(0.92f, 0.62f, 0.28f);
                bgColor = new Color(0.38f, 0.22f, 0.06f, 0.88f);
            }
            if (meshName == "santatrail")
            {
                text2 = "Santa's Trail";
                icon = "?";
                endColor = new Color(0.86f, 0.18f, 0.18f);
                bgColor = new Color(0.18f, 0.42f, 0.22f, 0.88f);
            }
            // Visiting wild animal with a gift (WildAnimalVisitGiftFeature.cs).
            if (meshName == "giftanimal")
            {
                text2 = "Gift Animal";
                icon = "?";
                endColor = new Color(1f, 0.6f, 0.78f); // gift-ribbon pink
                bgColor = new Color(0.42f, 0.12f, 0.26f, 0.88f);
            }
            if (text2 == "Mushroom" && text.Contains("dynamicbush") && !this.loggedUnknownForageMeshNames.Contains(meshName))
            {
                this.loggedUnknownForageMeshNames.Add(meshName);
                ModLogger.Msg("[RadarDebug] Unmapped forage mesh: " + meshName);
            }
            string canonicalLabel = text2;
            string specificIconKey = string.Empty;
            if (targetObject != null)
            {
                this.TryResolveRadarTargetSpecificIconKey(canonicalLabel, targetObject, out specificIconKey);
            }
            bool flag11 = flag;
            if (flag11)
            {
                endColor = new Color(1f, 0.3f, 0.3f); // Red for cooldown
                bgColor = new Color(0.5f, 0.05f, 0.05f, 0.9f); // Dark red background
            }
            if (this.ShouldUseModernRadarVisualEsp())
            {
                return this.CreateModernRadarMarkerAnchor(pos, canonicalLabel, icon, specificIconKey, flag, targetObject);
            }
            if (this.radarMarkerStyle == 2)
            {
                GameObject iconMarker = new GameObject("ItemMarker");
                iconMarker.transform.position = pos;
                iconMarker.transform.SetParent(this.radarContainer.transform);
                if (targetObject != null)
                {
                    iconMarker.name = "TrackedMarker_" + targetObject.GetInstanceID().ToString();
                    this.markerToTarget[iconMarker] = targetObject;
                }
                RadarMarkerMetadata iconMetadata = new RadarMarkerMetadata
                {
                    CanonicalLabel = canonicalLabel,
                    Icon = icon,
                    SpecificIconKey = specificIconKey,
                    IsCooldown = flag
                };
                this.SetMarkerMetadata(iconMarker, iconMetadata);
                if (this.IsResourceVisualEspLabel(canonicalLabel))
                {
                    return iconMarker;
                }
                if (meshName == "bubble")
                {
                    this.ConfigureBubbleMarkerRenderers(iconMarker);
                }
                return iconMarker;
            }
            // If user selected simple text markers, create a minimal label-only marker with a circle
            if (this.radarMarkerStyle == 1)
            {
                GameObject simpleMarker = new GameObject("ItemMarker");
                simpleMarker.transform.position = pos;
                simpleMarker.transform.SetParent(this.radarContainer.transform);
                if (targetObject != null)
                {
                    simpleMarker.name = "TrackedMarker_" + targetObject.GetInstanceID().ToString();
                    this.markerToTarget[simpleMarker] = targetObject;
                }
                RadarMarkerMetadata simpleMetadata = new RadarMarkerMetadata
                {
                    CanonicalLabel = canonicalLabel,
                    Icon = icon,
                    SpecificIconKey = specificIconKey,
                    IsCooldown = flag
                };
                this.SetMarkerMetadata(simpleMarker, simpleMetadata);
                if (this.IsResourceVisualEspLabel(canonicalLabel))
                {
                    return simpleMarker;
                }

                // Draw a simple circular ground marker using LineRenderer
                LineRenderer circle = simpleMarker.AddComponent<LineRenderer>();
                circle.material = xRay;
                circle.useWorldSpace = false;
                circle.startWidth = (circle.endWidth = 0.08f);
                int segments = 48;
                circle.positionCount = segments + 1;
                Color circleColor = endColor;
                circleColor.a = 0.85f;
                circle.startColor = (circle.endColor = circleColor);
                float radius = 0.8f;
                for (int s = 0; s <= segments; s++)
                {
                    float t = (float)s / (float)segments * 2f * 3.1415927f;
                    float x = Mathf.Cos(t) * radius;
                    float z = Mathf.Sin(t) * radius;
                    circle.SetPosition(s, new Vector3(x, 0.1f, z));
                }

                GameObject anchorSimple = new GameObject("LabelAnchor");
                anchorSimple.transform.SetParent(simpleMarker.transform);
                anchorSimple.transform.localPosition = new Vector3(0f, 1.8f, 0f);
                GameObject textGoSimple = new GameObject("Text");
                TextMesh textMeshSimple = textGoSimple.AddComponent<TextMesh>();
                textGoSimple.transform.SetParent(anchorSimple.transform);
                textGoSimple.transform.localPosition = Vector3.zero;
                textMeshSimple.text = this.GetMarkerDisplayTitle(simpleMetadata);
                textMeshSimple.color = endColor;
                textMeshSimple.fontStyle = (FontStyle)1;
                textMeshSimple.fontSize = 85;
                textMeshSimple.characterSize = 0.06f;
                textMeshSimple.anchor = (TextAnchor)4;
                if (meshName == "bubble")
                {
                    this.ConfigureBubbleMarkerRenderers(simpleMarker);
                }
                return simpleMarker;
            }

            GameObject gameObject = new GameObject("ItemMarker");
            gameObject.transform.position = pos;
            gameObject.transform.SetParent(this.radarContainer.transform);
            bool flag12 = targetObject != null;
            if (flag12)
            {
                gameObject.name = "TrackedMarker_" + targetObject.GetInstanceID().ToString();
                this.markerToTarget[gameObject] = targetObject;
            }
            RadarMarkerMetadata metadata = new RadarMarkerMetadata
            {
                CanonicalLabel = canonicalLabel,
                Icon = icon,
                SpecificIconKey = specificIconKey,
                IsCooldown = flag
            };
            this.SetMarkerMetadata(gameObject, metadata);

            if (this.IsResourceVisualEspLabel(canonicalLabel))
            {
                return gameObject;
            }

            LineRenderer lineRenderer = gameObject.AddComponent<LineRenderer>();
            lineRenderer.material = xRay;
            lineRenderer.useWorldSpace = false;
            lineRenderer.startWidth = (lineRenderer.endWidth = 0.08f);
            lineRenderer.positionCount = 5;
            endColor.a = 0.8f;
            lineRenderer.startColor = (lineRenderer.endColor = endColor);
            lineRenderer.SetPosition(0, new Vector3(-0.6f, 0.1f, -0.6f));
            lineRenderer.SetPosition(1, new Vector3(0.6f, 0.1f, -0.6f));
            lineRenderer.SetPosition(2, new Vector3(0.6f, 0.1f, 0.6f));
            lineRenderer.SetPosition(3, new Vector3(-0.6f, 0.1f, 0.6f));
            lineRenderer.SetPosition(4, new Vector3(-0.6f, 0.1f, -0.6f));
            GameObject gameObject2 = new GameObject("LabelAnchor");
            gameObject2.transform.SetParent(gameObject.transform);
            gameObject2.transform.localPosition = new Vector3(0f, 1.8f, 0f);
            GameObject gameObject3 = GameObject.CreatePrimitive((PrimitiveType)5);
            Object.Destroy(gameObject3.GetComponent<MeshCollider>());
            gameObject3.transform.SetParent(gameObject2.transform);
            gameObject3.transform.localPosition = Vector3.zero;
            gameObject3.transform.localScale = new Vector3(3.2f, 1.1f, 1f); // Slightly larger
            gameObject3.GetComponent<MeshRenderer>().material = bg;
            gameObject3.GetComponent<MeshRenderer>().material.color = bgColor; // Use colored background
            
            // Add subtle border effect
            GameObject border = GameObject.CreatePrimitive((PrimitiveType)5);
            Object.Destroy(border.GetComponent<MeshCollider>());
            border.transform.SetParent(gameObject2.transform);
            border.transform.localPosition = new Vector3(0f, 0f, 0.01f);
            border.transform.localScale = new Vector3(3.3f, 1.2f, 1f);
            border.GetComponent<MeshRenderer>().material = bg;
            border.GetComponent<MeshRenderer>().material.color = new Color(endColor.r * 0.8f, endColor.g * 0.8f, endColor.b * 0.8f, 0.6f);
            
            GameObject gameObject4 = new GameObject("Text");
            TextMesh textMesh = gameObject4.AddComponent<TextMesh>();
            gameObject4.transform.SetParent(gameObject2.transform);
            gameObject4.transform.localPosition = new Vector3(0f, 0f, -0.05f);
            textMesh.text = this.GetMarkerDisplayTitle(metadata);
            textMesh.color = endColor; // Use colored text
            textMesh.fontStyle = (FontStyle)1;
            textMesh.fontSize = 55; // Slightly larger font
            textMesh.characterSize = 0.065f;
            textMesh.anchor = (TextAnchor)4;
            if (meshName == "bubble")
            {
                this.ConfigureBubbleMarkerRenderers(gameObject);
            }
            return gameObject;
        }

        // Token: 0x0600001C RID: 28 RVA: 0x00005A64 File Offset: 0x00003C64
        private void UpdateMarkers()
        {
            bool flag = this.radarContainer == null;
            if (!flag)
            {
                Camera cam = Camera.main;
                if (cam == null)
                {
                    return;
                }
                Transform transform = cam.transform;
                Vector3 position = transform.position;
                this.SyncFarmWalkRouteLine(this.radarLineMaterial);
                for (int i = 0; i < this.radarContainer.transform.childCount; i++)
                {
                    Transform child = this.radarContainer.transform.GetChild(i);
                    bool flag2 = child == null;
                    if (!flag2)
                    {
                        GameObject gameObject = child.gameObject;
                        if (gameObject.name == FarmWalkRouteLineName)
                        {
                            continue;
                        }

                        bool isBubbleTrackedMarker = this.TryParseBubbleTrackedMarkerId(gameObject.name, out int bubbleTrackedId);
                        bool isHideAndSeekMorphMarker = this.TryParseHideAndSeekMorphMarkerId(gameObject.name, out uint hideAndSeekMorphTrackedId);
                        if (isBubbleTrackedMarker)
                        {
                            if (this.bubbleRadarSceneTargets.TryGetValue(bubbleTrackedId, out GameObject bubbleTarget)
                                && !this.IsUsableBubbleSceneObject(bubbleTarget))
                            {
                                if (this.bubbleRadarTrackedPositions.TryGetValue(bubbleTrackedId, out Vector3 lastTrackedBubblePos)
                                    && this.ShouldRetainMissingBubbleSceneMarker(position, lastTrackedBubblePos))
                                {
                                    this.bubbleRadarSceneTargets.Remove(bubbleTrackedId);
                                }
                                else
                                {
                                    this.RemoveBubbleTrackedMarker(bubbleTrackedId);
                                    this.bubbleRadarSnapshotPositions.Remove(bubbleTrackedId);
                                    goto IL_505;
                                }
                            }

                            if (!this.showBubbleRadar || !this.bubbleRadarTrackedPositions.TryGetValue(bubbleTrackedId, out Vector3 bubblePos))
                            {
                                this.RemoveBubbleTrackedMarker(bubbleTrackedId);
                                goto IL_505;
                            }

                            child.position = bubblePos;
                        }
                        else if (isHideAndSeekMorphMarker)
                        {
                            if (!this.showOtherPlayersRadar
                                || !this.hideAndSeekMorphTrackedPositions.TryGetValue(hideAndSeekMorphTrackedId, out Vector3 morphPos))
                            {
                                this.RemoveHideAndSeekMorphMarker(hideAndSeekMorphTrackedId);
                                goto IL_505;
                            }

                            child.position = morphPos;
                        }
                        else if (IsInsectRadarMarkerName(gameObject.name))
                        {
                            // No scene GameObject to follow. Position is written by the component scan.
                            if (!this.showInsectRadar)
                            {
                                this.DestroyCreatureRadarMarker(gameObject);
                                goto IL_505;
                            }
                        }
                        else if (IsBirdRadarMarkerName(gameObject.name))
                        {
                            if (!this.showBirdRadar)
                            {
                                this.DestroyCreatureRadarMarker(gameObject);
                                goto IL_505;
                            }
                        }

                        float num = Vector3.Distance(position, child.position);
                        float markerMaxDistance = isBubbleTrackedMarker
                            ? Mathf.Max(BubbleRadarMaxDistance, this.radarMaxDistance)
                            : Mathf.Max(25f, this.radarMaxDistance);
                        bool flag3 = num > markerMaxDistance;
                        if (flag3)
                        {
                            if (IsInsectRadarMarkerName(gameObject.name) || IsBirdRadarMarkerName(gameObject.name))
                            {
                                this.UntrackCreatureRadarMarker(gameObject);
                            }

                            this.RemoveMarkerMetadata(gameObject);
                            Object.Destroy(gameObject);
                            if (isBubbleTrackedMarker)
                            {
                                this.trackedBubbleMarkers.Remove(bubbleTrackedId);
                                this.bubbleRadarTrackedPositions.Remove(bubbleTrackedId);
                            }
                            if (isHideAndSeekMorphMarker)
                            {
                                this.RemoveHideAndSeekMorphMarker(hideAndSeekMorphTrackedId);
                            }
                            bool flag4 = gameObject.name.StartsWith("TrackedMarker_");
                            if (flag4)
                            {
                                this.RemoveTrackedMarkerMapping(gameObject);
                            }
                        }
                        else
                        {
                            bool flag7 = !isBubbleTrackedMarker && !isHideAndSeekMorphMarker && gameObject.name.StartsWith("TrackedMarker_");
                            if (flag7)
                            {
                                // Use name-based lookup: Il2Cpp managed wrapper identity differs on each cross-boundary access
                                GameObject gameObject2 = null;
                                foreach (KeyValuePair<GameObject, GameObject> kv in this.markerToTarget)
                                {
                                    if (kv.Key != null && kv.Key.name == gameObject.name)
                                    {
                                        gameObject2 = kv.Value;
                                        break;
                                    }
                                }
                                string trackedName = (gameObject2 != null && gameObject2.name != null) ? gameObject2.name.ToLowerInvariant() : string.Empty;
                                bool flag9 = gameObject2 != null && this.ShouldTrackInsectObject(trackedName);
                                bool flag10 = flag9 && !this.showInsectRadar;
                                if (flag10)
                                {
                                    Object.Destroy(gameObject);
                                    this.RemoveTrackedMarkerMapping(gameObject);
                                    goto IL_505;
                                }
                                bool flagBird = gameObject2 != null && this.ShouldTrackBirdObject(trackedName);
                                if (flagBird && !this.showBirdRadar)
                                {
                                    Object.Destroy(gameObject);
                                    this.RemoveTrackedMarkerMapping(gameObject);
                                    goto IL_505;
                                }
                                bool flagOtherPlayer = gameObject2 != null && this.IsOtherPlayerSkeletonGameObject(gameObject2);
                                if (flagOtherPlayer && !this.showOtherPlayersRadar)
                                {
                                    Object.Destroy(gameObject);
                                    this.RemoveTrackedMarkerMapping(gameObject);
                                    goto IL_505;
                                }
                                if (flagOtherPlayer && this.IsLocalPlayerSkeletonGameObject(gameObject2))
                                {
                                    Object.Destroy(gameObject);
                                    this.RemoveTrackedMarkerMapping(gameObject);
                                    goto IL_505;
                                }
                                bool flag11 = gameObject2 != null && this.ShouldTrackFishShadowObject(gameObject2);
                                if (flag11 && !this.showFishShadowRadar)
                                {
                                    Object.Destroy(gameObject);
                                    this.RemoveTrackedMarkerMapping(gameObject);
                                    goto IL_505;
                                }
                                bool flag12 = gameObject2 != null && this.ShouldTrackMeteorObject(trackedName);
                                if (flag12 && !this.showMeteorRadar)
                                {
                                    Object.Destroy(gameObject);
                                    this.RemoveTrackedMarkerMapping(gameObject);
                                    goto IL_505;
                                }
                                bool flag13 = gameObject2 != null && gameObject2.activeInHierarchy;
                                if (flag13)
                                {
                                    child.position = gameObject2.transform.position;
                                }
                                else
                                {
                                    Object.Destroy(gameObject);
                                    this.RemoveTrackedMarkerMapping(gameObject);
                                }
                            }
                            Transform transform2 = child.Find("LabelAnchor");
                            bool flag16 = transform2 != null;
                            if (flag16)
                            {
                                Vector3 labelToCamera = transform.position - transform2.position;
                                if (labelToCamera.sqrMagnitude > 0.0001f)
                                {
                                    transform2.LookAt(transform);
                                    transform2.Rotate(0f, 180f, 0f);
                                }
                                TextMesh componentInChildren = transform2.GetComponentInChildren<TextMesh>();
                                bool flag17 = componentInChildren != null;
                                if (flag17)
                                {
                                    float value = Vector3.Distance(transform.position, child.position);
                                    RadarMarkerMetadata metadata = this.GetMarkerMetadata(child.gameObject);
                                    bool flag18 = metadata != null;
                                    if (flag18)
                                    {
                                        componentInChildren.text = this.GetMarkerDisplayTitle(metadata) + "\n" + value.ToString("F0") + "m";
                                    }
                                    else
                                    {
                                        string[] array = componentInChildren.text.Split(new char[] { '\n' }, StringSplitOptions.None);
                                        if (array.Length != 0)
                                        {
                                            TextMesh textMesh = componentInChildren;
                                            textMesh.text = $"{array[0]}\n{value:F0}m";
                                        }
                                    }
                                }
                            }
                        }
                    }
                IL_505:;
                }
            }
        }

        private void ConfigureBubbleMarkerRenderers(GameObject markerRoot)
        {
            if (markerRoot == null)
            {
                return;
            }

            try
            {
                LineRenderer[] lines = markerRoot.GetComponentsInChildren<LineRenderer>(true);
                for (int i = 0; i < lines.Length; i++)
                {
                    LineRenderer line = lines[i];
                    if (line == null)
                    {
                        continue;
                    }

                    line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                    line.receiveShadows = false;
                    line.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off;
                    line.reflectionProbeUsage = UnityEngine.Rendering.ReflectionProbeUsage.Off;
                    line.allowOcclusionWhenDynamic = false;
                }

                MeshRenderer[] renderers = markerRoot.GetComponentsInChildren<MeshRenderer>(true);
                for (int i = 0; i < renderers.Length; i++)
                {
                    MeshRenderer renderer = renderers[i];
                    if (renderer == null)
                    {
                        continue;
                    }

                    renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                    renderer.receiveShadows = false;
                    renderer.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off;
                    renderer.reflectionProbeUsage = UnityEngine.Rendering.ReflectionProbeUsage.Off;
                    renderer.allowOcclusionWhenDynamic = false;

                    Material shared = renderer.sharedMaterial;
                    if (shared == null)
                    {
                        continue;
                    }

                    try
                    {
                        Material tuned = new Material(shared);
                        if (tuned.HasProperty("_ZTest"))
                        {
                            tuned.SetInt("_ZTest", 0);
                        }
                        if (tuned.HasProperty("_ZWrite"))
                        {
                            tuned.SetInt("_ZWrite", 0);
                        }
                        tuned.renderQueue = 5000;
                        renderer.material = tuned;
                    }
                    catch
                    {
                    }
                }
            }
            catch
            {
            }
        }

        private void RemoveTrackedMarkerMapping(GameObject marker)
        {
            if (marker == null)
            {
                return;
            }

            this.RemoveMarkerMetadata(marker);

            // Name-based removal: Il2Cpp wrapper reference may differ from stored key
            foreach (KeyValuePair<GameObject, GameObject> kv in this.markerToTarget.ToList<KeyValuePair<GameObject, GameObject>>())
            {
                if (kv.Key != null && kv.Key.name == marker.name)
                {
                    this.markerToTarget.Remove(kv.Key);
                    break;
                }
            }
            int removeId = -1;
            foreach (KeyValuePair<int, GameObject> tracked in this.trackedObjectMarkers)
            {
                if (tracked.Value == marker)
                {
                    removeId = tracked.Key;
                    break;
                }
            }
            if (removeId != -1)
            {
                this.trackedObjectMarkers.Remove(removeId);
            }
        }

        private void RegisterTrackedMarkerForTarget(int instanceId, GameObject target)
        {
            if (target == null)
            {
                return;
            }

            foreach (KeyValuePair<GameObject, GameObject> pair in this.markerToTarget)
            {
                if (pair.Value == target && pair.Key != null)
                {
                    this.trackedObjectMarkers[instanceId] = pair.Key;
                    return;
                }
            }

            foreach (KeyValuePair<GameObject, GameObject> pair in this.markerToTarget)
            {
                if (pair.Key == null || pair.Value == null)
                {
                    continue;
                }

                if (pair.Value.GetInstanceID() == instanceId)
                {
                    this.trackedObjectMarkers[instanceId] = pair.Key;
                    return;
                }
            }

            if (this.radarContainer != null)
            {
                string expectedName = "TrackedMarker_" + instanceId.ToString();
                for (int i = 0; i < this.radarContainer.transform.childCount; i++)
                {
                    Transform child = this.radarContainer.transform.GetChild(i);
                    if (child == null || child.gameObject == null)
                    {
                        continue;
                    }

                    GameObject marker = child.gameObject;
                    if (marker.name == expectedName)
                    {
                        this.trackedObjectMarkers[instanceId] = marker;
                        this.markerToTarget[marker] = target;
                        return;
                    }
                }
            }
        }

        private void EnsureRadarMaterials()
        {
            if (this.radarLineMaterial == null)
            {
                this.radarLineMaterial = new Material(Shader.Find("Hidden/Internal-Colored"));
                this.radarLineMaterial.SetInt("_ZTest", 0);
            }

            if (this.radarFillMaterial == null)
            {
                this.radarFillMaterial = new Material(Shader.Find("Hidden/Internal-Colored"));
                this.radarFillMaterial.SetInt("_ZTest", 0);
                this.radarFillMaterial.SetInt("_SrcBlend", 5);
                this.radarFillMaterial.SetInt("_DstBlend", 10);
                this.radarFillMaterial.SetInt("_ZWrite", 0);
            }
        }

        private bool TryLoadEmbeddedItemIcon(string key, out Texture2D texture)
        {
            texture = null;
            string normalizedKey = this.NormalizeAutoSellMatchKey(key);
            string embeddedFileName;
            switch (normalizedKey)
            {
                case "tree":
                    embeddedFileName = "tree.png";
                    break;
                case "rare_tree":
                    embeddedFileName = "rare_tree.png";
                    break;
                default:
                    return false;
            }

            try
            {
                Assembly assembly = typeof(HeartopiaComplete).Assembly;
                string[] resourceNames = assembly.GetManifestResourceNames();
                if (resourceNames == null || resourceNames.Length == 0)
                {
                    return false;
                }

                string resourceName = resourceNames.FirstOrDefault(name =>
                    !string.IsNullOrWhiteSpace(name) &&
                    name.EndsWith(".Assets." + embeddedFileName, StringComparison.OrdinalIgnoreCase));
                if (string.IsNullOrWhiteSpace(resourceName))
                {
                    resourceName = resourceNames.FirstOrDefault(name =>
                        !string.IsNullOrWhiteSpace(name) &&
                        name.EndsWith("." + embeddedFileName, StringComparison.OrdinalIgnoreCase));
                }
                if (string.IsNullOrWhiteSpace(resourceName))
                {
                    return false;
                }

                using (Stream stream = assembly.GetManifestResourceStream(resourceName))
                {
                    if (stream == null)
                    {
                        return false;
                    }

                    byte[] bytes = new byte[stream.Length];
                    int read = stream.Read(bytes, 0, bytes.Length);
                    if (read <= 0)
                    {
                        return false;
                    }

                    Texture2D loaded = new Texture2D(2, 2, TextureFormat.RGBA32, false);
                    if (!loaded.LoadImage(bytes))
                    {
                        Object.Destroy(loaded);
                        return false;
                    }

                    texture = loaded;
                    return true;
                }
            }
            catch
            {
                return false;
            }
        }

        private sealed class RadarMarkerMetadata
        {
            public string CanonicalLabel = string.Empty;
            public string Icon = string.Empty;
            public string SpecificIconKey = string.Empty;
            public bool IsCooldown;
            public Texture2D ResourceVisualEspIconTexture;
            public float ResourceVisualEspNextIconResolveAt;
            // Species ITEM id for the game-map track (bird -> birdphoto item, insect -> its own
            // item id). 0 = unresolved (retried on MapSpeciesNextResolveAt); >0 = resolved once
            // per marker (bird/insect markers are tracked, so the metadata persists).
            public int MapSpeciesItemId;
            public float MapSpeciesNextResolveAt;
        }

    }
}
