using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Bugtopia.Launch
{
    /// <summary>
    /// The folders the user picked and the BepInEx build the storage tree was laid out from.
    ///
    /// The version stamp is not decoration: the interop generator reaches into private members of
    /// <c>Il2CppInteropManager</c>, so a BepInEx the launcher has not been checked against fails late
    /// and confusingly. Comparing the stamp against what is actually in <c>core</c> turns that into a
    /// line on the status panel.
    /// </summary>
    public sealed class LauncherSettings
    {
        [JsonPropertyName("gameFolder")]
        public string GameFolder { get; set; }

        [JsonPropertyName("bepInExSource")]
        public string BepInExSource { get; set; }

        /// <summary>
        /// The archive the user picked, when they picked one. Kept beside
        /// <see cref="BepInExSource"/> rather than instead of it: that is the folder the zip was
        /// unpacked into, which is the same path every time and so says nothing about what is in it.
        /// Null once a folder is chosen directly, or after a download - neither is a file anyone picked.
        /// </summary>
        [JsonPropertyName("bepInExArchive")]
        public string BepInExArchive { get; set; }

        [JsonPropertyName("storage")]
        public string Storage { get; set; }

        [JsonPropertyName("unityLibsZip")]
        public string UnityLibsZip { get; set; }

        /// <summary>
        /// Resolved storage tree roots from earlier runs, so a Unity-base-libraries zip in an old tree
        /// can still be recovered after the storage field names a different folder.
        /// </summary>
        [JsonPropertyName("storageTreeHistory")]
        public List<string> StorageTreeHistory { get; set; }

        [JsonPropertyName("preparedFrom")]
        public string PreparedFrom { get; set; }

        public const int StorageTreeHistoryCap = 8;

        /// <summary>
        /// Wait for the game to be started by something else - Steam, TapTap, a shortcut - instead of
        /// starting it. Everything before that is the same; only the last step of a launch changes.
        /// </summary>
        [JsonPropertyName("waitForGame")]
        public bool WaitForGame { get; set; }

        /// <summary>
        /// A GitHub personal access token, asked for only when the API turns the launcher away for
        /// a reason a token would fix. Needs no scopes: it exists to raise the anonymous rate limit
        /// of 60 requests an hour, not to reach anything private.
        /// </summary>
        [JsonPropertyName("gitHubToken")]
        public string GitHubToken { get; set; }

        /// <summary>
        /// A mod build chosen by hand in expert mode. While it is what is installed, the launch does
        /// not update past it — picking an old build to reproduce something, and having the next
        /// launch quietly undo that, would make the picker useless.
        /// </summary>
        [JsonPropertyName("pinnedMod")]
        public string PinnedMod { get; set; }

        /// <summary>The newest release seen by the update check, so the notice survives a restart.</summary>
        [JsonPropertyName("latestSeen")]
        public string LatestSeen { get; set; }

        /// <summary>
        /// When the update check last reached GitHub. Kept so it runs about once a day rather than
        /// on every launch: the anonymous API allows 60 requests an hour, and a launcher that spends
        /// one of them every time it opens is a launcher that asks for a token to answer a question
        /// nobody asked.
        /// </summary>
        [JsonPropertyName("lastUpdateCheck")]
        public DateTime? LastUpdateCheck { get; set; }

        /// <summary>
        /// Show every field and dropdown rather than the few steps a first run needs. Remembered,
        /// because someone who has turned it on has said something about how they want to work.
        /// </summary>
        [JsonPropertyName("expert")]
        public bool Expert { get; set; }

        /// <summary>
        /// UI language key: <c>system</c>, <c>en</c>, <c>es</c>, <c>zh-CN</c>, <c>pt-BR</c>,
        /// <c>th</c>, or <c>ko</c>. Missing, blank, or unknown loads as <c>system</c>.
        /// </summary>
        [JsonPropertyName("language")]
        public string Language { get; set; } = "system";

        /// <summary>
        /// Start the game on its own after three seconds when nothing is left to set up. On unless
        /// turned off: a file written before this existed has no such key, and the initialiser is
        /// what it gets.
        /// </summary>
        [JsonPropertyName("autoLaunch")]
        public bool AutoLaunch { get; set; } = true;

        /// <summary><c>%LocalLow%\Bugtopia</c> — the base; <c>runtime</c> and <c>runtime-cn</c> hang off it.</summary>
        public static string DefaultStorage => KnownPaths.DefaultStorage;

        public static string DefaultPath => KnownPaths.LauncherSettingsFile;

        /// <summary>Never throws: a corrupt or absent file just means an unconfigured launcher.</summary>
        public static LauncherSettings Load(string path = null)
        {
            path ??= DefaultPath;
            try
            {
                if (File.Exists(path))
                {
                    LauncherSettings loaded = JsonSerializer.Deserialize(File.ReadAllText(path), LauncherJson.Default.LauncherSettings)
                           ?? new LauncherSettings();
                    loaded.Language = NormalizeLanguage(loaded.Language);
                    return loaded;
                }
            }
            catch (Exception)
            {
            }
            return new LauncherSettings();
        }

        public void Save(string path = null)
        {
            path ??= DefaultPath;
            Language = NormalizeLanguage(Language);
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            File.WriteAllText(path, JsonSerializer.Serialize(this, LauncherJson.Default.LauncherSettings));
        }

        /// <summary>Canonical saved key. Blank or unknown is <c>system</c>.</summary>
        public static string NormalizeLanguage(string value)
        {
            if (string.IsNullOrWhiteSpace(value))
                return "system";
            if (value.Equals("system", StringComparison.OrdinalIgnoreCase))
                return "system";
            if (value.Equals("en", StringComparison.OrdinalIgnoreCase))
                return "en";
            if (value.Equals("es", StringComparison.OrdinalIgnoreCase))
                return "es";
            if (value.Equals("zh-CN", StringComparison.OrdinalIgnoreCase))
                return "zh-CN";
            if (value.Equals("pt-BR", StringComparison.OrdinalIgnoreCase))
                return "pt-BR";
            if (value.Equals("th", StringComparison.OrdinalIgnoreCase))
                return "th";
            if (value.Equals("ko", StringComparison.OrdinalIgnoreCase))
                return "ko";
            return "system";
        }
    }

    /// <summary>
    /// Source-generated serialisation. Required rather than preferred: the launcher publishes with
    /// NativeAOT, where the reflection-based serialiser has no metadata to work from.
    /// </summary>
    [JsonSourceGenerationOptions(WriteIndented = true)]
    [JsonSerializable(typeof(LauncherSettings))]
    [JsonSerializable(typeof(ProfileInfo))]
    public sealed partial class LauncherJson : JsonSerializerContext
    {
    }
}
