using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using Bugtopia.Launch;

namespace Bugtopia.Launcher
{
    /// <summary>
    /// In-process UI strings for the Win32 launcher. English keys are the current window text;
    /// a missing key falls back to that English. No satellite assemblies and no
    /// <c>CultureInfo.CurrentUICulture</c>: NativeAOT publishes with invariant globalization.
    /// Logs stay English; only window-facing text goes through here.
    /// </summary>
    internal static class Localization
    {
        internal const string SystemKey = "system";

        internal static readonly string[] SavedKeys = { SystemKey, "en", "es", "zh-CN", "pt-BR", "th", "ko" };

        /// <summary>Native-script names; never translated.</summary>
        internal static readonly string[] NativeNames = { null, "English", "Español", "简体中文", "Português (Brasil)", "ไทย", "한국어" };

        private static readonly Dictionary<string, string> Es = TableEs();
        private static readonly Dictionary<string, string> Zh = TableZh();
        private static readonly Dictionary<string, string> Pt = TablePt();
        private static readonly Dictionary<string, string> Th = TableTh();
        private static readonly Dictionary<string, string> Ko = TableKo();

        private static string saved = SystemKey;
        private static string active = "en";
        private static Dictionary<string, string> table;

        internal static string Saved => saved;
        internal static string Active => active;

        internal static void Apply(string languageKey)
        {
            saved = LauncherSettings.NormalizeLanguage(languageKey);
            active = saved == SystemKey ? MapSystem() : saved;
            table = TableFor(active);
        }

        internal static string T(string key)
        {
            if (string.IsNullOrEmpty(key) || table == null)
                return key ?? "";
            return table.TryGetValue(key, out string value) ? value : key;
        }

        internal static string F(string key, object a0) => Replace(T(key), a0, null, null);

        internal static string F(string key, object a0, object a1) => Replace(T(key), a0, a1, null);

        internal static string F(string key, object a0, object a1, object a2) => Replace(T(key), a0, a1, a2);

        /// <summary>Picker caption for a saved key, in the active UI language for System Default.</summary>
        internal static string Caption(string key)
        {
            key = LauncherSettings.NormalizeLanguage(key);
            if (key == SystemKey)
                return T("System Default");
            for (int i = 1; i < SavedKeys.Length; i++)
            {
                if (SavedKeys[i] == key)
                    return NativeNames[i];
            }
            return T("System Default");
        }

        internal static List<string> PickerLabels()
        {
            var labels = new List<string>(SavedKeys.Length);
            labels.Add(T("System Default"));
            for (int i = 1; i < NativeNames.Length; i++)
                labels.Add(NativeNames[i]);
            return labels;
        }

        internal static int SavedIndex()
        {
            for (int i = 0; i < SavedKeys.Length; i++)
            {
                if (SavedKeys[i] == saved)
                    return i;
            }
            return 0;
        }

        /// <summary>
        /// Window text for a Fail payload. Exact keys first, then prefixes that keep a path, tag,
        /// or OS error. Unknown text stays English.
        /// </summary>
        internal static string TranslateFail(string english)
        {
            if (string.IsNullOrEmpty(english) || table == null)
                return english ?? "";

            if (table.TryGetValue(english, out string exact))
                return exact;

            string mapped = TranslatePrefixed(english);
            return mapped ?? english;
        }

        private static string TranslatePrefixed(string english)
        {
            string hit = After(english, "Unknown command: ", "Unknown command: {0}");
            if (hit != null) return hit;
            hit = After(english, "No release tagged ", "No release tagged {0}.");
            if (hit != null) return hit;
            hit = After(english, "Set ", "Set {0} first.");
            if (hit != null && english.EndsWith(" first.", StringComparison.Ordinal))
                return F("Set {0} first.", T(english.Substring(4, english.Length - 11)));
            hit = After(english, "The game never became ready: ", "The game never became ready: {0}.");
            if (hit != null) return hit;
            hit = After(english, "No such archive: ", "No such archive: {0}");
            if (hit != null) return hit;
            hit = After(english, "BepInEx folder does not exist: ", "BepInEx folder does not exist: {0}");
            if (hit != null) return hit;
            hit = After(english, "Missing payload file: ", "Missing payload file: {0}");
            if (hit != null) return hit;
            hit = After(english, "No such Unity base libraries zip: ", "No such Unity base libraries zip: {0}");
            if (hit != null) return hit;
            hit = After(english, "Unity base libraries recovered from: ", "Unity base libraries recovered from: {0}");
            if (hit != null) return hit;
            if (english.StartsWith("Missing Unity base libraries (", StringComparison.Ordinal) &&
                english.EndsWith("). Choose the zip... or copy that file into unity-libs.", StringComparison.Ordinal))
            {
                int open = english.IndexOf('(');
                int close = english.IndexOf(')');
                if (open >= 0 && close > open)
                    return F("Missing Unity base libraries ({0}). Choose the zip... or copy that file into unity-libs.",
                        english.Substring(open + 1, close - open - 1));
            }
            hit = After(english, "Game folder does not exist: ", "Game folder does not exist: {0}");
            if (hit != null) return hit;
            hit = After(english, "Several Unity players in ", "Several Unity players in {0}.");
            if (hit != null) return hit;
            hit = After(english, "No such executable: ", "No such executable: {0}");
            if (hit != null) return hit;
            hit = After(english, "No such DLL: ", "No such DLL: {0}");
            if (hit != null) return hit;
            hit = After(english, "Download failed: ", "Download failed: {0}");
            if (hit != null) return hit;
            hit = After(english, "Could not reach the GitHub API: ", "Could not reach the GitHub API: {0}");
            if (hit != null) return hit;
            hit = After(english, "Could not start the elevated helper: ", "Could not start the elevated helper: {0}");
            if (hit != null) return hit;
            hit = After(english, "Profile directory not found: ", "Profile directory not found: {0}");
            if (hit != null) return hit;
            hit = After(english, "Target profile not found: ", "Target profile not found: {0}");
            if (hit != null) return hit;
            hit = After(english, "Cannot park active profile; folder already exists: ", "Cannot park active profile; folder already exists: {0}");
            if (hit != null) return hit;
            hit = After(english, "Failed to park current profile: ", "Failed to park current profile: {0}");
            if (hit != null) return hit;
            hit = After(english, "Failed to activate target profile: ", "Failed to activate target profile: {0}");
            if (hit != null) return hit;
            hit = After(english, "Profile folder not found: ", "Profile folder not found: {0}");
            if (hit != null) return hit;
            hit = After(english, "Missing runtime: ", "Missing runtime: {0} — run Prepare first.");
            if (hit != null) return hit;
            hit = After(english, "Missing generator: ", "Missing generator: {0} — run Prepare first.");
            if (hit != null) return hit;
            hit = After(english, "Only https URLs are supported here: ", "Only https URLs are supported here: {0}");
            if (hit != null) return hit;
            hit = After(english, "No host in ", "No host in {0}");
            if (hit != null) return hit;
            hit = After(english, "Game folder does not exist: ", "Game folder does not exist: {0}");
            if (hit != null) return hit;

            if (english.StartsWith("No Unity player in ", StringComparison.Ordinal) &&
                english.EndsWith(" (expected <name>.exe beside <name>_Data).", StringComparison.Ordinal))
            {
                string folder = english.Substring("No Unity player in ".Length,
                    english.Length - "No Unity player in ".Length - " (expected <name>.exe beside <name>_Data).".Length);
                return F("No Unity player in {0} (expected <name>.exe beside <name>_Data).", folder);
            }

            if (english.StartsWith("No BepInEx.Unity.IL2CPP.dll under ", StringComparison.Ordinal))
            {
                int cut = english.IndexOf(". This must be the ", StringComparison.Ordinal);
                if (cut > 0)
                    return F("No BepInEx.Unity.IL2CPP.dll under {0}. This must be the BepInEx-Unity.IL2CPP-win-x64 archive — the Unity.Mono and NET.Framework builds do not contain it.",
                             english.Substring("No BepInEx.Unity.IL2CPP.dll under ".Length, cut - "No BepInEx.Unity.IL2CPP.dll under ".Length));
            }

            if (english.StartsWith("No dotnet\\coreclr.dll beside ", StringComparison.Ordinal))
            {
                int cut = english.IndexOf(". It ships in the same archive", StringComparison.Ordinal);
                if (cut > 0)
                    return F("No dotnet\\coreclr.dll beside {0}. It ships in the same archive as BepInEx and holds the runtime the bootstrap hosts; unpack the whole archive, not just the BepInEx folder.",
                             english.Substring("No dotnet\\coreclr.dll beside ".Length, cut - "No dotnet\\coreclr.dll beside ".Length));
            }

            hit = TranslatePathFlavour(english, " is not a BepInEx Unity.IL2CPP win-x64 archive (",
                "{0} is not a BepInEx Unity.IL2CPP win-x64 archive ({1}).");
            if (hit != null) return hit;
            hit = TranslatePathFlavour(english, " is not a BepInEx Unity.IL2CPP win-x64 folder (",
                "{0} is not a BepInEx Unity.IL2CPP win-x64 folder ({1}).");
            if (hit != null) return hit;
            if (english.EndsWith(" is not a readable zip archive.", StringComparison.Ordinal))
            {
                return F("{0} is not a readable zip archive.",
                         english.Substring(0, english.Length - " is not a readable zip archive.".Length));
            }
            if (english.EndsWith(" is a BepInEx archive, not Unity base libraries.", StringComparison.Ordinal))
            {
                return F("{0} is a BepInEx archive, not Unity base libraries.",
                         english.Substring(0, english.Length - " is a BepInEx archive, not Unity base libraries.".Length));
            }
            if (english.EndsWith(" is not a Unity base libraries zip.", StringComparison.Ordinal))
            {
                return F("{0} is not a Unity base libraries zip.",
                         english.Substring(0, english.Length - " is not a Unity base libraries zip.".Length));
            }

            if (english.StartsWith("OpenProcess failed with error ", StringComparison.Ordinal) && english.EndsWith(".", StringComparison.Ordinal))
                return F("OpenProcess failed with error {0}.", english.Substring("OpenProcess failed with error ".Length).TrimEnd('.'));
            if (english.StartsWith("VirtualAllocEx failed with error ", StringComparison.Ordinal) && english.EndsWith(".", StringComparison.Ordinal))
                return F("VirtualAllocEx failed with error {0}.", english.Substring("VirtualAllocEx failed with error ".Length).TrimEnd('.'));
            if (english.StartsWith("WriteProcessMemory failed with error ", StringComparison.Ordinal) && english.EndsWith(".", StringComparison.Ordinal))
                return F("WriteProcessMemory failed with error {0}.", english.Substring("WriteProcessMemory failed with error ".Length).TrimEnd('.'));
            if (english.StartsWith("CreateRemoteThread failed with error ", StringComparison.Ordinal) && english.EndsWith(".", StringComparison.Ordinal))
                return F("CreateRemoteThread failed with error {0}.", english.Substring("CreateRemoteThread failed with error ".Length).TrimEnd('.'));

            if (english.StartsWith("Profile \"", StringComparison.Ordinal) && english.EndsWith("\" is already the active profile.", StringComparison.Ordinal))
                return F("Profile \"{0}\" is already the active profile.", Mid(english, 9, "\" is already the active profile.".Length));
            if (english.StartsWith("Profile \"", StringComparison.Ordinal) && english.EndsWith("\" already exists.", StringComparison.Ordinal))
                return F("Profile \"{0}\" already exists.", Mid(english, 9, "\" already exists.".Length));

            if (english.StartsWith("GitHub answered ", StringComparison.Ordinal))
                return TranslateGitHubAnswered(english);

            if (english.Contains(" returned HTTP ", StringComparison.Ordinal) && english.EndsWith(".", StringComparison.Ordinal))
            {
                int at = english.IndexOf(" returned HTTP ", StringComparison.Ordinal);
                return F("{0} returned HTTP {1}.", english.Substring(0, at), english.Substring(at + " returned HTTP ".Length).TrimEnd('.'));
            }

            if (english.StartsWith("Generation failed.", StringComparison.Ordinal) ||
                english.IndexOf(" See ", StringComparison.Ordinal) > 0 && english.IndexOf("interopgen.log", StringComparison.Ordinal) > 0)
            {
                int see = english.LastIndexOf(" See ", StringComparison.Ordinal);
                if (see > 0)
                {
                    string head = english.Substring(0, see);
                    string path = english.Substring(see + " See ".Length);
                    string headUi = head == "Generation failed." ? T("Generation failed.") : head;
                    return headUi + T(" See ") + path;
                }
            }

            if (english.EndsWith(" is still in the game folder and would boot BepInEx before the injection. Close the game and anything else holding that file, then try again.", StringComparison.Ordinal))
            {
                string proxy = english.Substring(0, english.IndexOf(" is still in the game folder", StringComparison.Ordinal));
                return F("{0} is still in the game folder and would boot BepInEx before the injection. Close the game and anything else holding that file, then try again.", proxy);
            }

            if (english.StartsWith("The injection as administrator failed - the lines above say why, and ", StringComparison.Ordinal) &&
                english.EndsWith(" keeps them.", StringComparison.Ordinal))
            {
                string path = english.Substring("The injection as administrator failed - the lines above say why, and ".Length);
                path = path.Substring(0, path.Length - " keeps them.".Length);
                return F("The injection as administrator failed - the lines above say why, and {0} keeps them.", path);
            }

            if (english.StartsWith("No release of ", StringComparison.Ordinal) && english.EndsWith(" has a plugin to install.", StringComparison.Ordinal))
            {
                string repo = english.Substring("No release of ".Length, english.Length - "No release of ".Length - " has a plugin to install.".Length);
                return F("No release of {0} has a plugin to install.", repo);
            }

            const string refusedTail = " Releases can also be downloaded by hand from ";
            int refusedAt = english.IndexOf(refusedTail, StringComparison.Ordinal);
            if (refusedAt > 0 && english.EndsWith(".", StringComparison.Ordinal))
            {
                string head = TranslateFail(english.Substring(0, refusedAt));
                string page = english.Substring(refusedAt + refusedTail.Length).TrimEnd('.');
                return head + T(" Releases can also be downloaded by hand from ") + page + ".";
            }

            const string offlineLead = "This build does not download anything. Fetch the BepInEx archive yourself and point the launcher at it:\n";
            if (english.StartsWith(offlineLead, StringComparison.Ordinal))
                return T("This build does not download anything. Fetch the BepInEx archive yourself and point the launcher at it:") + "\n" + english.Substring(offlineLead.Length);

            if (english.StartsWith("Could not ask the game's client to start it", StringComparison.Ordinal))
                return TranslateClientStart(english);

            if (english.StartsWith("coreclr_initialize failed: ", StringComparison.Ordinal))
                return F("coreclr_initialize failed: {0}", english.Substring("coreclr_initialize failed: ".Length));
            if (english.StartsWith("coreclr_create_delegate(", StringComparison.Ordinal))
                return english; // identifier-heavy; leave English

            return null;
        }

        private static string TranslateGitHubAnswered(string english)
        {
            // "GitHub answered 403 - the rate limit..."
            string rest = english.Substring("GitHub answered ".Length);
            int space = rest.IndexOf(' ');
            string status = space < 0 ? rest.TrimEnd('.') : rest.Substring(0, space);
            string hint = space < 0 ? "." : rest.Substring(space);
            string hintUi = hint switch
            {
                " - that token was not accepted." => T(" - that token was not accepted."),
                " - the rate limit for unauthenticated requests is 60 an hour; a token raises it to 5000." =>
                    T(" - the rate limit for unauthenticated requests is 60 an hour; a token raises it to 5000."),
                " - no such repository, or it is private and the token cannot see it." =>
                    T(" - no such repository, or it is private and the token cannot see it."),
                "." => ".",
                _ => hint,
            };
            return F("GitHub answered {0}", status) + hintUi;
        }

        private static string TranslateClientStart(string english)
        {
            // Keep the scheme and OS message; translate the surrounding sentence.
            const string mid = ":// links (";
            int schemeAt = english.IndexOf("Nothing answers ", StringComparison.Ordinal);
            int links = english.IndexOf(mid, StringComparison.Ordinal);
            int close = english.LastIndexOf("). Start the game from the client", StringComparison.Ordinal);
            if (schemeAt < 0 || links < 0 || close < 0)
                return T(english);
            string scheme = english.Substring(schemeAt + "Nothing answers ".Length, links - (schemeAt + "Nothing answers ".Length));
            string os = english.Substring(links + mid.Length, close - (links + mid.Length));
            return F("Could not ask the game's client to start it - is it installed? Nothing answers {0}:// links ({1}). Start the game from the client and tick \"I start the game myself\" instead.",
                     scheme, os);
        }

        private static string TranslatePathFlavour(string english, string mid, string formatKey)
        {
            int at = english.IndexOf(mid, StringComparison.Ordinal);
            if (at <= 0 || !english.EndsWith(").", StringComparison.Ordinal))
                return null;
            string path = english.Substring(0, at);
            string flavour = english.Substring(at + mid.Length, english.Length - (at + mid.Length) - 2);
            return F(formatKey, path, flavour);
        }

        private static string After(string english, string prefix, string formatKey)
        {
            if (!english.StartsWith(prefix, StringComparison.Ordinal))
                return null;
            string rest = english.Substring(prefix.Length);
            if (formatKey.EndsWith(".", StringComparison.Ordinal) && rest.EndsWith(".", StringComparison.Ordinal) &&
                !prefix.EndsWith(".", StringComparison.Ordinal))
                rest = rest.Substring(0, rest.Length - 1);
            if (formatKey.Contains("{0} — run Prepare first.", StringComparison.Ordinal) &&
                rest.EndsWith(" — run Prepare first.", StringComparison.Ordinal))
                rest = rest.Substring(0, rest.Length - " — run Prepare first.".Length);
            return F(formatKey, rest);
        }

        private static string Mid(string english, int start, int tail)
            => english.Substring(start, english.Length - start - tail);

        private static string Replace(string text, object a0, object a1, object a2)
        {
            if (a0 != null)
                text = text.Replace("{0}", a0.ToString());
            if (a1 != null)
                text = text.Replace("{1}", a1.ToString());
            if (a2 != null)
                text = text.Replace("{2}", a2.ToString());
            return text;
        }

        private static Dictionary<string, string> TableFor(string code) => code switch
        {
            "es" => Es,
            "zh-CN" => Zh,
            "pt-BR" => Pt,
            "th" => Th,
            "ko" => Ko,
            _ => null,
        };

        /// <summary>
        /// First Windows UI language, mapped onto the six launcher codes. Unmatched tags,
        /// including ru, zh-Hant and pt-PT, become English.
        /// </summary>
        private static string MapSystem()
        {
            foreach (string tag in PreferredUiLanguages())
                return MapTag(tag);
            return MapLangId(GetUserDefaultUILanguage());
        }

        private static string MapTag(string tag)
        {
            if (string.IsNullOrWhiteSpace(tag))
                return "en";
            tag = tag.Replace('_', '-');
            if (Starts(tag, "zh-Hans") || Eq(tag, "zh-CN") || Starts(tag, "zh-CN-"))
                return "zh-CN";
            if (Eq(tag, "es") || Starts(tag, "es-"))
                return "es";
            if (Eq(tag, "pt-BR") || Starts(tag, "pt-BR-"))
                return "pt-BR";
            if (Eq(tag, "th") || Starts(tag, "th-"))
                return "th";
            if (Eq(tag, "ko") || Starts(tag, "ko-"))
                return "ko";
            if (Eq(tag, "en") || Starts(tag, "en-"))
                return "en";
            return "en";
        }

        private static string MapLangId(ushort langid)
        {
            int primary = langid & 0x3ff;
            int sub = langid >> 10;
            return primary switch
            {
                0x04 => "zh-CN" is var _ && (sub == 0x02 || langid == 0x0804) ? "zh-CN" : "en", // zh-Hans / zh-CN; zh-Hant stays English
                0x0a => "es",
                0x16 => langid == 0x0416 ? "pt-BR" : "en",
                0x1e => "th",
                0x12 => "ko",
                0x09 => "en",
                _ => "en",
            };
        }

        private static bool Eq(string tag, string value) =>
            string.Equals(tag, value, StringComparison.OrdinalIgnoreCase);

        private static bool Starts(string tag, string prefix) =>
            tag.StartsWith(prefix, StringComparison.OrdinalIgnoreCase);

        private static unsafe List<string> PreferredUiLanguages()
        {
            var list = new List<string>();
            uint chars = 0, count = 0;
            GetUserPreferredUILanguages(MUI_LANGUAGE_NAME, &count, null, &chars);
            if (chars == 0)
                return list;
            char* buffer = stackalloc char[(int)chars];
            if (GetUserPreferredUILanguages(MUI_LANGUAGE_NAME, &count, buffer, &chars) == 0)
                return list;
            int i = 0;
            while (i < chars && buffer[i] != 0)
            {
                int start = i;
                while (i < chars && buffer[i] != 0)
                    i++;
                list.Add(new string(buffer, start, i - start));
                i++;
            }
            return list;
        }

        private const uint MUI_LANGUAGE_NAME = 0x8;

        [DllImport("kernel32.dll", ExactSpelling = true)]
        private static extern unsafe int GetUserPreferredUILanguages(uint dwFlags, uint* pulNumLanguages, char* pwszLanguagesBuffer, uint* pcchLanguagesBuffer);

        [DllImport("kernel32.dll", ExactSpelling = true)]
        private static extern ushort GetUserDefaultUILanguage();

        // Tables follow. Keys are the English UI strings.

        private static Dictionary<string, string> TableEs() => new Dictionary<string, string>(StringComparer.Ordinal)
        {
            { "System Default", "Predeterminado del sistema" },
            { "Expert mode", "Modo experto" },
            { "Detect", "Detectar" },
            { "Browse...", "Examinar..." },
            { "Choose the zip...", "Elegir el zip..." },
            { "Unity base libraries", "Bibliotecas base de Unity" },
            { "Unity base libraries zip", "Zip de bibliotecas base de Unity" },
            { "Missing Unity base libraries ({0}). Choose the zip... or copy that file into unity-libs.", "Faltan las bibliotecas base de Unity ({0}). Elige el zip... o copia ese archivo en unity-libs." },
            { "Unity base libraries recovered from: {0}", "Bibliotecas base de Unity recuperadas desde: {0}" },
            { "Game folder", "Carpeta del juego" },
            { "Interop assemblies", "Ensamblados de interop" },
            { "Cancel", "Cancelar" },
            { "Launch Heartopia", "Iniciar Heartopia" },
            { "Launch automatically", "Iniciar automáticamente" },
            { "I start the game myself", "Yo inicio el juego" },
            { "Copied", "Copiado" },
            { "Copy", "Copiar" },
            { "Stop waiting", "Dejar de esperar" },
            { "Failed.", "Error." },
            { "Continue", "Continuar" },
            { "Select folder", "Seleccionar carpeta" },
            { "Select file", "Seleccionar archivo" },
            { "Files", "Archivos" },
            { "Zip archives", "Archivos zip" },
            { "Could not copy to the clipboard.", "No se pudo copiar al portapapeles." },
            { "No Heartopia install found. Point at it with Browse.", "No se encontró Heartopia. Indícalo con Examinar." },
            { "An existing install already loads the mod, from {0}. Launch will ask before moving it here", "Una instalación existente ya carga el mod, desde {0}. Iniciar preguntará antes de moverla aquí" },
            { ", interop assemblies and all.", ", con los ensamblados de interop." },
            { ".", "." },
            { "Another loader", "Otro cargador" },
            { " is installed in the game folder and boots before this launcher can. Launch will ask before removing it.", " está instalado en la carpeta del juego y arranca antes que este lanzador. Iniciar preguntará antes de quitarlo." },
            { "Heartopia was not found automatically — press Detect, or point at it with Browse.", "No se encontró Heartopia automáticamente — pulsa Detectar, o indícalo con Examinar." },
            { "That folder is not an IL2CPP Heartopia build — point at the game with Browse.", "Esa carpeta no es una versión IL2CPP de Heartopia — indica el juego con Examinar." },
            { "Point at the BepInEx zip — Launch does everything after that.", "Indica el zip de BepInEx — Iniciar hace el resto." },
            { "Nothing else to press: Launch sets the rest up first, which takes several minutes.", "No hay nada más que pulsar: Iniciar prepara el resto, lo que tarda varios minutos." },
            { "Ready.", "Listo." },
            { "Not an IL2CPP build", "No es una versión IL2CPP" },
            { "Not found", "No encontrado" },
            { "Found {0} installs - Launch starts the one chosen here.", "Se encontraron {0} instalaciones - Iniciar usa la elegida aquí." },
            { "Found: {0}", "Encontrado: {0}" },
            { "Found", "Encontrado" },
            { "Checked once the game is found.", "Se comprueba cuando se encuentra el juego." },
            { "An existing install at {0} loads the mod. Launch will ask before moving it here", "Una instalación existente en {0} carga el mod. Iniciar preguntará antes de moverla aquí" },
            { " is installed here and boots first. Launch will ask before removing it.", " está instalado aquí y arranca primero. Iniciar preguntará antes de quitarlo." },
            { "Clean - nothing else loads into this game.", "Limpio - nada más se carga en este juego." },
            { "Installed", "Instalado" },
            { "Launch installs {0}.", "Iniciar instala {0}." },
            { "Not installed - Launch installs the archive you chose.", "No instalado - Iniciar instala el archivo que elegiste." },
            { "Not installed - Launch downloads it.", "No instalado - Iniciar lo descarga." },
            { "Not installed. Download {0}, then choose the zip.", "No instalado. Descarga {0} y luego elige el zip." },
            { "Not installed - choose the zip.", "No instalado - elige el zip." },
            { "Download it here", "Descárgalo aquí" },
            { "Installed - Launch updates it to {0}.", "Instalado - Iniciar lo actualiza a {0}." },
            { "Not built - Launch builds them, which takes several minutes, once.", "No generados - Iniciar los genera, lo que tarda varios minutos, una vez." },
            { "Expired - the game has changed since; Launch rebuilds them.", "Caducados - el juego ha cambiado; Iniciar los regenera." },
            { "Up to date", "Al día" },
            { "Wait for Heartopia", "Esperar a Heartopia" },
            { "Set up and wait", "Preparar y esperar" },
            { "Set up and launch", "Preparar e iniciar" },
            { "Waiting in {0}…", "Esperando en {0}…" },
            { "Launching in {0}…", "Iniciando en {0}…" },
            { "In game, press ", "En el juego, pulsa " },
            { " to open the mod menu.", " para abrir el menú del mod." },
            { "Detecting...", "Detectando..." },
            { "Folder holding BepInEx\\ and dotnet\\", "Carpeta con BepInEx\\ y dotnet\\" },
            { "Zip...", "Zip..." },
            { "Folder...", "Carpeta..." },
            { "Download", "Descargar" },
            { "Default", "Predeterminado" },
            { "No profiles found", "No se encontraron perfiles" },
            { "Create new profile", "Crear perfil nuevo" },
            { "New profile name", "Nombre del perfil nuevo" },
            { "Create", "Crear" },
            { "Newest release", "Versión más reciente" },
            { "Load versions", "Cargar versiones" },
            { "Install", "Instalar" },
            { "Force regenerate", "Forzar regeneración" },
            { "Prepare", "Preparar" },
            { "Generate interop", "Generar interop" },
            { "Heartopia Directory", "Directorio de Heartopia" },
            { "BepInEx source", "Origen de BepInEx" },
            { "Storage folder", "Carpeta de almacenamiento" },
            { "Save Profile", "Perfil de guardado" },
            { "Server", "Servidor" },
            { "Bugtopia build", "Versión de Bugtopia" },
            { "{0} uses {1}.", "{0} usa {1}." },
            { "The Unity.IL2CPP win-x64 archive — the zip as downloaded, or a folder already unpacked from it. ", "El archivo Unity.IL2CPP win-x64 — el zip tal como se descargó, o una carpeta ya extraída de él. " },
            { "Needed only until Prepare.", "Solo hace falta hasta Preparar." },
            { "The zip as downloaded, or a folder already unpacked from it: {0}. Not the Unity.Mono or NET.Framework edition. ", "El zip tal como se descargó, o una carpeta ya extraída de él: {0}. No la edición Unity.Mono ni NET.Framework. " },
            { "GAME", "JUEGO" },
            { "BEPINEX", "BEPINEX" },
            { "MOD", "MOD" },
            { "INTEROP", "INTEROP" },
            { "Not installed", "No instalado" },
            { "Not built", "No generado" },
            { "Expired", "Caducado" },
            { "Nothing installed yet.", "Aún no hay nada instalado." },
            { "Installed: {0}", "Instalado: {0}" },
            { " (pinned - launches will not move past it)", " (fijado - los inicios no pasarán de esta versión)" },
            { " - Launch updates it to {0}", " - Iniciar lo actualiza a {0}" },
            { " - press Load versions to pick another.", " - pulsa Cargar versiones para elegir otra." },
            { "No active profile yet.", "Aún no hay un perfil activo." },
            { "The game has not created its save folder yet.", "El juego aún no ha creado su carpeta de guardado." },
            { "Existing mod install", "Instalación de mod existente" },
            { "Move and clean up", "Mover y limpiar" },
            { "Remove and continue", "Quitar y continuar" },
            { "Try again", "Reintentar" },
            { "Installing.", "Instalando." },
            { "Building. Several minutes; the game starts by itself when it is done.", "Generando. Varios minutos; el juego se inicia solo al terminar." },
            { "Starting the game.", "Iniciando el juego." },
            { "Updating to {0}.", "Actualizando a {0}." },
            { "TapTap is starting the game.", "TapTap está iniciando el juego." },
            { "Waiting for the game to start.", "Esperando a que el juego se inicie." },
            { "Injecting into the game.", "Inyectando en el juego." },
            { "Waiting for administrator rights.", "Esperando derechos de administrador." },
            { "The game is already set up to load the mod.", "El juego ya está preparado para cargar el mod." },
            { "Another mod loader is installed in the game folder.", "Hay otro cargador de mods instalado en la carpeta del juego." },
            { "Move", "Mover" },
            { "into", "a" },
            { "The generated interop assemblies come with it, so nothing has to be rebuilt.", "Los ensamblados de interop generados vienen con ella, así que no hay que regenerar nada." },
            { "Delete from the game folder:", "Eliminar de la carpeta del juego:" },
            { "These are what start the old loader. While they are there it boots before this launcher can inject, and the mod cannot load twice.", "Estos archivos arrancan el cargador antiguo. Mientras estén, arranca antes de que este lanzador pueda inyectar, y el mod no puede cargarse dos veces." },
            { "Remove MelonLoader from the game folder:", "Quitar MelonLoader de la carpeta del juego:" },
            { "It boots before this launcher can inject, and nothing in it can be carried over. Any MelonLoader mods, and the settings under UserData, go with it.", "Arranca antes de que este lanzador pueda inyectar, y no se puede conservar nada. Los mods de MelonLoader y los ajustes en UserData se van con él." },
            { "A personal access token will get past this. It needs no scopes at all - it only raises the request limit - and it is kept in the launcher's settings file for next time.", "Un token de acceso personal permite continuar. No necesita ningún permiso - solo sube el límite de peticiones - y se guarda en el archivo de ajustes del lanzador para la próxima vez." },
            { " Releases can also be downloaded by hand from ", " Las versiones también se pueden descargar a mano desde " },
            { "Another operation is still running.", "Todavía hay otra operación en curso." },
            { "Unknown command: {0}", "Comando desconocido: {0}" },
            { "Run Prepare first.", "Ejecuta Preparar primero." },
            { "Generate the interop assemblies first.", "Genera primero los ensamblados de interop." },
            { "The game's Unity version could not be determined.", "No se pudo determinar la versión de Unity del juego." },
            { "No Heartopia install found - Steam libraries, TapTap and the usual folders were checked. Point at it with Browse.", "No se encontró Heartopia - se revisaron las bibliotecas de Steam, TapTap y las carpetas habituales. Indícalo con Examinar." },
            { "Left the existing install alone. The game still loads the mod from it - start the game the way you have been, or press Launch again and accept the move.", "Se dejó la instalación existente. El juego sigue cargando el mod desde ella - inicia el juego como hasta ahora, o pulsa Iniciar de nuevo y acepta el traslado." },
            { "{0} is still in the game folder and would boot BepInEx before the injection. Close the game and anything else holding that file, then try again.", "{0} sigue en la carpeta del juego y arrancaría BepInEx antes de la inyección. Cierra el juego y cualquier otra cosa que retenga ese archivo, e inténtalo de nuevo." },
            { "This build does not download anything. Fetch the BepInEx archive yourself and point the launcher at it:", "Esta versión no descarga nada. Obtén tú el archivo de BepInEx e indica el lanzador hacia él:" },
            { "No release tagged {0}.", "No hay ninguna versión etiquetada {0}." },
            { "No release of {0} has a plugin to install.", "Ninguna versión de {0} tiene un plugin para instalar." },
            { "Set {0} first.", "Indica {0} primero." },
            { "the unpacked BepInEx folder", "la carpeta de BepInEx extraída" },
            { "the game folder", "la carpeta del juego" },
            { "Stopped waiting for the game.", "Se dejó de esperar al juego." },
            { "The game never became ready: {0}.", "El juego no llegó a estar listo: {0}." },
            { "The injection as administrator failed - the lines above say why, and {0} keeps them.", "La inyección como administrador falló - las líneas de arriba dicen por qué, y {0} las conserva." },
            { "Generation failed.", "La generación falló." },
            { " See ", " Consulta " },
            { "BepInEx folder does not exist: {0}", "La carpeta de BepInEx no existe: {0}" },
            { "No BepInEx.Unity.IL2CPP.dll under {0}. This must be the BepInEx-Unity.IL2CPP-win-x64 archive — the Unity.Mono and NET.Framework builds do not contain it.", "No hay BepInEx.Unity.IL2CPP.dll en {0}. Debe ser el archivo BepInEx-Unity.IL2CPP-win-x64 — las versiones Unity.Mono y NET.Framework no lo contienen." },
            { "No dotnet\\coreclr.dll beside {0}. It ships in the same archive as BepInEx and holds the runtime the bootstrap hosts; unpack the whole archive, not just the BepInEx folder.", "No hay dotnet\\coreclr.dll junto a {0}. Viene en el mismo archivo que BepInEx y contiene el runtime que aloja el bootstrap; extrae el archivo entero, no solo la carpeta BepInEx." },
            { "{0} is not a BepInEx Unity.IL2CPP win-x64 archive ({1}).", "{0} no es un archivo BepInEx Unity.IL2CPP win-x64 ({1})." },
            { "{0} is not a BepInEx Unity.IL2CPP win-x64 folder ({1}).", "{0} no es una carpeta BepInEx Unity.IL2CPP win-x64 ({1})." },
            { "{0} is not a readable zip archive.", "{0} no es un archivo zip legible." },
            { "{0} is a BepInEx archive, not Unity base libraries.", "{0} es un archivo BepInEx, no bibliotecas base de Unity." },
            { "{0} is not a Unity base libraries zip.", "{0} no es un zip de bibliotecas base de Unity." },
            { "No such archive: {0}", "No existe el archivo: {0}" },
            { "Missing payload file: {0}", "Falta el archivo incluido: {0}" },
            { "No such Unity base libraries zip: {0}", "No existe el zip de bibliotecas base de Unity: {0}" },
            { "Game folder does not exist: {0}", "La carpeta del juego no existe: {0}" },
            { "Several Unity players in {0}.", "Hay varios reproductores de Unity en {0}." },
            { "No Unity player in {0} (expected <name>.exe beside <name>_Data).", "No hay reproductor de Unity en {0} (se esperaba <name>.exe junto a <name>_Data)." },
            { "GameAssembly.dll is missing — this is not an IL2CPP build.", "Falta GameAssembly.dll — esto no es una versión IL2CPP." },
            { "No such executable: {0}", "No existe el ejecutable: {0}" },
            { "The game process did not start.", "El proceso del juego no se inició." },
            { "Could not ask the game's client to start it - is it installed? Nothing answers {0}:// links ({1}). Start the game from the client and tick \"I start the game myself\" instead.", "No se pudo pedir al cliente del juego que lo inicie - ¿está instalado? Nada responde a enlaces {0}:// ({1}). Inicia el juego desde el cliente y marca \"Yo inicio el juego\"." },
            { "The elevated helper did not start.", "El auxiliar elevado no se inició." },
            { "Administrator rights were refused. The game runs as administrator, and only a process with the same rights can load the mod into it.", "Se rechazaron los derechos de administrador. El juego se ejecuta como administrador, y solo un proceso con los mismos derechos puede cargar el mod en él." },
            { "Could not start the elevated helper: {0}", "No se pudo iniciar el auxiliar elevado: {0}" },
            { "No such DLL: {0}", "No existe el DLL: {0}" },
            { "OpenProcess was denied. The game is running with higher privileges than this launcher - start both the same way.", "OpenProcess fue denegado. El juego se ejecuta con más privilegios que este lanzador - inicia ambos de la misma forma." },
            { "OpenProcess failed with error {0}.", "OpenProcess falló con el error {0}." },
            { "VirtualAllocEx failed with error {0}.", "VirtualAllocEx falló con el error {0}." },
            { "WriteProcessMemory failed with error {0}.", "WriteProcessMemory falló con el error {0}." },
            { "Could not resolve LoadLibraryW.", "No se pudo resolver LoadLibraryW." },
            { "CreateRemoteThread failed with error {0}.", "CreateRemoteThread falló con el error {0}." },
            { "LoadLibraryW returned NULL in the target. The usual causes are a bitness mismatch or a missing dependency of the injected DLL.", "LoadLibraryW devolvió NULL en el destino. Las causas habituales son un desajuste de bits o una dependencia ausente del DLL inyectado." },
            { "{0} returned HTTP {1}.", "{0} devolvió HTTP {1}." },
            { "Download failed: {0}", "La descarga falló: {0}" },
            { "Could not reach the GitHub API: {0}", "No se pudo contactar la API de GitHub: {0}" },
            { "GitHub answered {0}", "GitHub respondió {0}" },
            { " - that token was not accepted.", " - ese token no fue aceptado." },
            { " - the rate limit for unauthenticated requests is 60 an hour; a token raises it to 5000.", " - el límite para peticiones sin autenticar es 60 por hora; un token lo sube a 5000." },
            { " - no such repository, or it is private and the token cannot see it.", " - no existe ese repositorio, o es privado y el token no puede verlo." },
            { "Only https URLs are supported here: {0}", "Aquí solo se admiten URL https: {0}" },
            { "No host in {0}", "No hay host en {0}" },
            { "Missing runtime: {0} — run Prepare first.", "Falta el runtime: {0} — ejecuta Preparar primero." },
            { "Missing generator: {0} — run Prepare first.", "Falta el generador: {0} — ejecuta Preparar primero." },
            { "coreclr_initialize failed: {0}", "coreclr_initialize falló: {0}" },
            { "Profile name cannot be empty.", "El nombre del perfil no puede estar vacío." },
            { "Invalid profile name.", "Nombre de perfil no válido." },
            { "Profile name \"PC\" is reserved.", "El nombre de perfil \"PC\" está reservado." },
            { "Profile name contains invalid characters ( \\ / : * ? \" < > | ).", "El nombre del perfil contiene caracteres no válidos ( \\ / : * ? \" < > | )." },
            { "Profile \"{0}\" is already the active profile.", "El perfil \"{0}\" ya es el perfil activo." },
            { "Profile \"{0}\" already exists.", "El perfil \"{0}\" ya existe." },
            { "No profile selected.", "No hay ningún perfil seleccionado." },
            { "Profile directory not found: {0}", "No se encontró el directorio de perfiles: {0}" },
            { "Target profile not found: {0}", "No se encontró el perfil de destino: {0}" },
            { "Cannot park active profile; folder already exists: {0}", "No se puede aparcar el perfil activo; la carpeta ya existe: {0}" },
            { "Failed to park current profile: {0}", "No se pudo aparcar el perfil actual: {0}" },
            { "Failed to activate target profile: {0}", "No se pudo activar el perfil de destino: {0}" },
            { "Could not open the registry key for the zone server.", "No se pudo abrir la clave del registro del servidor de zona." },
            { "This build of the game has no server to choose.", "Esta versión del juego no tiene servidor que elegir." },
            { "Profile folder not found: {0}", "No se encontró la carpeta del perfil: {0}" },
            { "Storage root is required.", "Hace falta la raíz de almacenamiento." },
            { "{0} available", "{0} disponible" },
        };

        private static Dictionary<string, string> TableZh() => new Dictionary<string, string>(StringComparer.Ordinal)
        {
            { "System Default", "跟随系统" },
            { "Expert mode", "专家模式" },
            { "Detect", "检测" },
            { "Browse...", "浏览..." },
            { "Choose the zip...", "选择 zip..." },
            { "Unity base libraries", "Unity 基础库" },
            { "Unity base libraries zip", "Unity 基础库 zip" },
            { "Missing Unity base libraries ({0}). Choose the zip... or copy that file into unity-libs.", "缺少 Unity 基础库（{0}）。请选择 zip... 或将该文件复制到 unity-libs。" },
            { "Unity base libraries recovered from: {0}", "已从 {0} 恢复 Unity 基础库" },
            { "Game folder", "游戏文件夹" },
            { "Interop assemblies", "互操作程序集" },
            { "Cancel", "取消" },
            { "Launch Heartopia", "启动 Heartopia" },
            { "Launch automatically", "自动启动" },
            { "I start the game myself", "我自己启动游戏" },
            { "Copied", "已复制" },
            { "Copy", "复制" },
            { "Stop waiting", "停止等待" },
            { "Failed.", "失败。" },
            { "Continue", "继续" },
            { "Select folder", "选择文件夹" },
            { "Select file", "选择文件" },
            { "Files", "文件" },
            { "Zip archives", "Zip 压缩包" },
            { "Could not copy to the clipboard.", "无法复制到剪贴板。" },
            { "No Heartopia install found. Point at it with Browse.", "未找到 Heartopia。请用浏览指定。" },
            { "An existing install already loads the mod, from {0}. Launch will ask before moving it here", "已有安装会从 {0} 加载模组。启动前会询问是否将其移到这里" },
            { ", interop assemblies and all.", "，包括互操作程序集。" },
            { ".", "。" },
            { "Another loader", "其他加载器" },
            { " is installed in the game folder and boots before this launcher can. Launch will ask before removing it.", " 已安装在游戏文件夹中，并会先于本启动器启动。启动前会询问是否移除它。" },
            { "Heartopia was not found automatically — press Detect, or point at it with Browse.", "未能自动找到 Heartopia — 请按检测，或用浏览指定。" },
            { "That folder is not an IL2CPP Heartopia build — point at the game with Browse.", "该文件夹不是 IL2CPP 版 Heartopia — 请用浏览指定游戏。" },
            { "Point at the BepInEx zip — Launch does everything after that.", "请指定 BepInEx zip — 之后由启动完成其余步骤。" },
            { "Nothing else to press: Launch sets the rest up first, which takes several minutes.", "无需再按其他按钮：启动会先完成其余准备，这需要几分钟。" },
            { "Ready.", "就绪。" },
            { "Not an IL2CPP build", "不是 IL2CPP 版本" },
            { "Not found", "未找到" },
            { "Found {0} installs - Launch starts the one chosen here.", "找到 {0} 个安装 - 启动将使用此处所选的那个。" },
            { "Found: {0}", "已找到：{0}" },
            { "Found", "已找到" },
            { "Checked once the game is found.", "找到游戏后再检查。" },
            { "An existing install at {0} loads the mod. Launch will ask before moving it here", "位于 {0} 的现有安装会加载模组。启动前会询问是否将其移到这里" },
            { " is installed here and boots first. Launch will ask before removing it.", " 已安装在此处并会先启动。启动前会询问是否移除它。" },
            { "Clean - nothing else loads into this game.", "干净 - 没有其他内容会加载进此游戏。" },
            { "Installed", "已安装" },
            { "Launch installs {0}.", "启动将安装 {0}。" },
            { "Not installed - Launch installs the archive you chose.", "未安装 - 启动将安装你选择的压缩包。" },
            { "Not installed - Launch downloads it.", "未安装 - 启动将下载它。" },
            { "Not installed. Download {0}, then choose the zip.", "未安装。请下载 {0}，然后选择该 zip。" },
            { "Not installed - choose the zip.", "未安装 - 请选择 zip。" },
            { "Download it here", "点此下载" },
            { "Installed - Launch updates it to {0}.", "已安装 - 启动将更新到 {0}。" },
            { "Not built - Launch builds them, which takes several minutes, once.", "未生成 - 启动将生成它们，只需一次，约需几分钟。" },
            { "Expired - the game has changed since; Launch rebuilds them.", "已过期 - 游戏此后已更新；启动将重新生成。" },
            { "Up to date", "已是最新" },
            { "Wait for Heartopia", "等待 Heartopia" },
            { "Set up and wait", "准备并等待" },
            { "Set up and launch", "准备并启动" },
            { "Waiting in {0}…", "{0} 秒后等待…" },
            { "Launching in {0}…", "{0} 秒后启动…" },
            { "In game, press ", "在游戏中按 " },
            { " to open the mod menu.", " 打开模组菜单。" },
            { "Detecting...", "正在检测..." },
            { "Folder holding BepInEx\\ and dotnet\\", "包含 BepInEx\\ 和 dotnet\\ 的文件夹" },
            { "Zip...", "Zip..." },
            { "Folder...", "文件夹..." },
            { "Download", "下载" },
            { "Default", "默认" },
            { "No profiles found", "未找到配置档" },
            { "Create new profile", "新建配置档" },
            { "New profile name", "新配置档名称" },
            { "Create", "创建" },
            { "Newest release", "最新版本" },
            { "Load versions", "加载版本" },
            { "Install", "安装" },
            { "Force regenerate", "强制重新生成" },
            { "Prepare", "准备" },
            { "Generate interop", "生成互操作" },
            { "Heartopia Directory", "Heartopia 目录" },
            { "BepInEx source", "BepInEx 来源" },
            { "Storage folder", "存储文件夹" },
            { "Save Profile", "存档配置档" },
            { "Server", "服务器" },
            { "Bugtopia build", "Bugtopia 版本" },
            { "{0} uses {1}.", "{0} 使用 {1}。" },
            { "The Unity.IL2CPP win-x64 archive — the zip as downloaded, or a folder already unpacked from it. ", "Unity.IL2CPP win-x64 压缩包 — 下载得到的 zip，或已从中解压出的文件夹。" },
            { "Needed only until Prepare.", "仅在准备之前需要。" },
            { "The zip as downloaded, or a folder already unpacked from it: {0}. Not the Unity.Mono or NET.Framework edition. ", "下载得到的 zip，或已从中解压出的文件夹：{0}。不要使用 Unity.Mono 或 NET.Framework 版本。" },
            { "GAME", "游戏" },
            { "BEPINEX", "BEPINEX" },
            { "MOD", "模组" },
            { "INTEROP", "互操作" },
            { "Not installed", "未安装" },
            { "Not built", "未生成" },
            { "Expired", "已过期" },
            { "Nothing installed yet.", "尚未安装。" },
            { "Installed: {0}", "已安装：{0}" },
            { " (pinned - launches will not move past it)", "（已固定 - 启动不会越过此版本）" },
            { " - Launch updates it to {0}", " - 启动将更新到 {0}" },
            { " - press Load versions to pick another.", " - 按加载版本以选择其他版本。" },
            { "No active profile yet.", "尚无活动配置档。" },
            { "The game has not created its save folder yet.", "游戏尚未创建存档文件夹。" },
            { "Existing mod install", "已有模组安装" },
            { "Move and clean up", "移动并清理" },
            { "Remove and continue", "移除并继续" },
            { "Try again", "重试" },
            { "Installing.", "正在安装。" },
            { "Building. Several minutes; the game starts by itself when it is done.", "正在生成。需要几分钟；完成后游戏会自行启动。" },
            { "Starting the game.", "正在启动游戏。" },
            { "Updating to {0}.", "正在更新到 {0}。" },
            { "TapTap is starting the game.", "TapTap 正在启动游戏。" },
            { "Waiting for the game to start.", "正在等待游戏启动。" },
            { "Injecting into the game.", "正在注入游戏。" },
            { "Waiting for administrator rights.", "正在等待管理员权限。" },
            { "The game is already set up to load the mod.", "游戏已设置为加载该模组。" },
            { "Another mod loader is installed in the game folder.", "游戏文件夹中安装了其他模组加载器。" },
            { "Move", "移动" },
            { "into", "到" },
            { "The generated interop assemblies come with it, so nothing has to be rebuilt.", "已生成的互操作程序集会一并过来，因此无需重新生成。" },
            { "Delete from the game folder:", "从游戏文件夹删除：" },
            { "These are what start the old loader. While they are there it boots before this launcher can inject, and the mod cannot load twice.", "这些文件会启动旧加载器。只要它们还在，旧加载器就会在本启动器注入之前启动，而模组无法加载两次。" },
            { "Remove MelonLoader from the game folder:", "从游戏文件夹移除 MelonLoader：" },
            { "It boots before this launcher can inject, and nothing in it can be carried over. Any MelonLoader mods, and the settings under UserData, go with it.", "它会在本启动器注入之前启动，其中没有任何内容可以保留。MelonLoader 模组以及 UserData 下的设置都会一并删除。" },
            { "A personal access token will get past this. It needs no scopes at all - it only raises the request limit - and it is kept in the launcher's settings file for next time.", "个人访问令牌可以解决此问题。它不需要任何权限 - 只提高请求限额 - 并会保存在启动器设置文件中供下次使用。" },
            { " Releases can also be downloaded by hand from ", " 也可以从以下地址手动下载版本：" },
            { "Another operation is still running.", "另一项操作仍在进行。" },
            { "Unknown command: {0}", "未知命令：{0}" },
            { "Run Prepare first.", "请先运行准备。" },
            { "Generate the interop assemblies first.", "请先生成互操作程序集。" },
            { "The game's Unity version could not be determined.", "无法确定游戏的 Unity 版本。" },
            { "No Heartopia install found - Steam libraries, TapTap and the usual folders were checked. Point at it with Browse.", "未找到 Heartopia - 已检查 Steam 库、TapTap 和常用文件夹。请用浏览指定。" },
            { "Left the existing install alone. The game still loads the mod from it - start the game the way you have been, or press Launch again and accept the move.", "未改动现有安装。游戏仍会从那里加载模组 - 请按原来的方式启动游戏，或再次按启动并接受移动。" },
            { "{0} is still in the game folder and would boot BepInEx before the injection. Close the game and anything else holding that file, then try again.", "{0} 仍在游戏文件夹中，会在注入前启动 BepInEx。请关闭游戏以及其他占用该文件的程序，然后重试。" },
            { "This build does not download anything. Fetch the BepInEx archive yourself and point the launcher at it:", "此版本不会下载任何内容。请自行获取 BepInEx 压缩包，并让启动器指向它：" },
            { "No release tagged {0}.", "没有标签为 {0} 的版本。" },
            { "No release of {0} has a plugin to install.", "{0} 没有任何可安装插件的版本。" },
            { "Set {0} first.", "请先设置{0}。" },
            { "the unpacked BepInEx folder", "已解压的 BepInEx 文件夹" },
            { "the game folder", "游戏文件夹" },
            { "Stopped waiting for the game.", "已停止等待游戏。" },
            { "The game never became ready: {0}.", "游戏始终未就绪：{0}。" },
            { "The injection as administrator failed - the lines above say why, and {0} keeps them.", "以管理员身份注入失败 - 上面的记录说明了原因，{0} 中也保留了这些记录。" },
            { "Generation failed.", "生成失败。" },
            { " See ", " 请查看 " },
            { "BepInEx folder does not exist: {0}", "BepInEx 文件夹不存在：{0}" },
            { "No BepInEx.Unity.IL2CPP.dll under {0}. This must be the BepInEx-Unity.IL2CPP-win-x64 archive — the Unity.Mono and NET.Framework builds do not contain it.", "{0} 下没有 BepInEx.Unity.IL2CPP.dll。必须使用 BepInEx-Unity.IL2CPP-win-x64 压缩包 — Unity.Mono 和 NET.Framework 版本不含此文件。" },
            { "No dotnet\\coreclr.dll beside {0}. It ships in the same archive as BepInEx and holds the runtime the bootstrap hosts; unpack the whole archive, not just the BepInEx folder.", "{0} 旁边没有 dotnet\\coreclr.dll。它与 BepInEx 在同一压缩包中，包含引导程序托管的运行时；请解压整个压缩包，而不只是 BepInEx 文件夹。" },
            { "{0} is not a BepInEx Unity.IL2CPP win-x64 archive ({1}).", "{0} 不是 BepInEx Unity.IL2CPP win-x64 压缩包（{1}）。" },
            { "{0} is not a BepInEx Unity.IL2CPP win-x64 folder ({1}).", "{0} 不是 BepInEx Unity.IL2CPP win-x64 文件夹（{1}）。" },
            { "{0} is not a readable zip archive.", "{0} 不是可读取的 zip 压缩包。" },
            { "{0} is a BepInEx archive, not Unity base libraries.", "{0} 是 BepInEx 压缩包，不是 Unity 基础库。" },
            { "{0} is not a Unity base libraries zip.", "{0} 不是 Unity 基础库 zip。" },
            { "No such archive: {0}", "找不到压缩包：{0}" },
            { "Missing payload file: {0}", "缺少附带文件：{0}" },
            { "No such Unity base libraries zip: {0}", "找不到 Unity 基础库 zip：{0}" },
            { "Game folder does not exist: {0}", "游戏文件夹不存在：{0}" },
            { "Several Unity players in {0}.", "{0} 中有多个 Unity 播放器。" },
            { "No Unity player in {0} (expected <name>.exe beside <name>_Data).", "{0} 中没有 Unity 播放器（应在 <name>_Data 旁有 <name>.exe）。" },
            { "GameAssembly.dll is missing — this is not an IL2CPP build.", "缺少 GameAssembly.dll — 这不是 IL2CPP 版本。" },
            { "No such executable: {0}", "找不到可执行文件：{0}" },
            { "The game process did not start.", "游戏进程未能启动。" },
            { "Could not ask the game's client to start it - is it installed? Nothing answers {0}:// links ({1}). Start the game from the client and tick \"I start the game myself\" instead.", "无法请求游戏客户端启动它 - 是否已安装？没有程序响应 {0}:// 链接（{1}）。请从客户端启动游戏，并勾选“我自己启动游戏”。" },
            { "The elevated helper did not start.", "提权辅助进程未能启动。" },
            { "Administrator rights were refused. The game runs as administrator, and only a process with the same rights can load the mod into it.", "管理员权限被拒绝。游戏以管理员身份运行，只有具有相同权限的进程才能把模组加载进去。" },
            { "Could not start the elevated helper: {0}", "无法启动提权辅助进程：{0}" },
            { "No such DLL: {0}", "找不到 DLL：{0}" },
            { "OpenProcess was denied. The game is running with higher privileges than this launcher - start both the same way.", "OpenProcess 被拒绝。游戏的权限高于本启动器 - 请以相同方式启动两者。" },
            { "OpenProcess failed with error {0}.", "OpenProcess 失败，错误 {0}。" },
            { "VirtualAllocEx failed with error {0}.", "VirtualAllocEx 失败，错误 {0}。" },
            { "WriteProcessMemory failed with error {0}.", "WriteProcessMemory 失败，错误 {0}。" },
            { "Could not resolve LoadLibraryW.", "无法解析 LoadLibraryW。" },
            { "CreateRemoteThread failed with error {0}.", "CreateRemoteThread 失败，错误 {0}。" },
            { "LoadLibraryW returned NULL in the target. The usual causes are a bitness mismatch or a missing dependency of the injected DLL.", "目标进程中的 LoadLibraryW 返回 NULL。常见原因是位数不匹配，或注入的 DLL 缺少依赖。" },
            { "{0} returned HTTP {1}.", "{0} 返回 HTTP {1}。" },
            { "Download failed: {0}", "下载失败：{0}" },
            { "Could not reach the GitHub API: {0}", "无法访问 GitHub API：{0}" },
            { "GitHub answered {0}", "GitHub 返回 {0}" },
            { " - that token was not accepted.", " - 该令牌未被接受。" },
            { " - the rate limit for unauthenticated requests is 60 an hour; a token raises it to 5000.", " - 未认证请求的限额为每小时 60 次；令牌可提高到 5000。" },
            { " - no such repository, or it is private and the token cannot see it.", " - 没有该仓库，或它是私有的且令牌无法查看。" },
            { "Only https URLs are supported here: {0}", "此处仅支持 https URL：{0}" },
            { "No host in {0}", "{0} 中没有主机" },
            { "Missing runtime: {0} — run Prepare first.", "缺少运行时：{0} — 请先运行准备。" },
            { "Missing generator: {0} — run Prepare first.", "缺少生成器：{0} — 请先运行准备。" },
            { "coreclr_initialize failed: {0}", "coreclr_initialize 失败：{0}" },
            { "Profile name cannot be empty.", "配置档名称不能为空。" },
            { "Invalid profile name.", "配置档名称无效。" },
            { "Profile name \"PC\" is reserved.", "配置档名称 \"PC\" 为保留名称。" },
            { "Profile name contains invalid characters ( \\ / : * ? \" < > | ).", "配置档名称包含无效字符 ( \\ / : * ? \" < > | )。" },
            { "Profile \"{0}\" is already the active profile.", "配置档 \"{0}\" 已是当前配置档。" },
            { "Profile \"{0}\" already exists.", "配置档 \"{0}\" 已存在。" },
            { "No profile selected.", "未选择配置档。" },
            { "Profile directory not found: {0}", "找不到配置档目录：{0}" },
            { "Target profile not found: {0}", "找不到目标配置档：{0}" },
            { "Cannot park active profile; folder already exists: {0}", "无法搁置当前配置档；文件夹已存在：{0}" },
            { "Failed to park current profile: {0}", "搁置当前配置档失败：{0}" },
            { "Failed to activate target profile: {0}", "激活目标配置档失败：{0}" },
            { "Could not open the registry key for the zone server.", "无法打开区服的注册表项。" },
            { "This build of the game has no server to choose.", "此游戏版本没有可选服务器。" },
            { "Profile folder not found: {0}", "找不到配置档文件夹：{0}" },
            { "Storage root is required.", "必须指定存储根目录。" },
            { "{0} available", "{0} 可用" },
        };

        private static Dictionary<string, string> TablePt() => new Dictionary<string, string>(StringComparer.Ordinal)
        {
            { "System Default", "Padrão do sistema" },
            { "Expert mode", "Modo especialista" },
            { "Detect", "Detectar" },
            { "Browse...", "Procurar..." },
            { "Choose the zip...", "Escolher o zip..." },
            { "Unity base libraries", "Bibliotecas base do Unity" },
            { "Unity base libraries zip", "Zip das bibliotecas base do Unity" },
            { "Missing Unity base libraries ({0}). Choose the zip... or copy that file into unity-libs.", "Faltam as bibliotecas base do Unity ({0}). Escolha o zip... ou copie esse arquivo para unity-libs." },
            { "Unity base libraries recovered from: {0}", "Bibliotecas base do Unity recuperadas de: {0}" },
            { "Game folder", "Pasta do jogo" },
            { "Interop assemblies", "Assemblies de interop" },
            { "Cancel", "Cancelar" },
            { "Launch Heartopia", "Iniciar Heartopia" },
            { "Launch automatically", "Iniciar automaticamente" },
            { "I start the game myself", "Eu inicio o jogo" },
            { "Copied", "Copiado" },
            { "Copy", "Copiar" },
            { "Stop waiting", "Parar de esperar" },
            { "Failed.", "Falhou." },
            { "Continue", "Continuar" },
            { "Select folder", "Selecionar pasta" },
            { "Select file", "Selecionar arquivo" },
            { "Files", "Arquivos" },
            { "Zip archives", "Arquivos zip" },
            { "Could not copy to the clipboard.", "Não foi possível copiar para a área de transferência." },
            { "No Heartopia install found. Point at it with Browse.", "Nenhuma instalação do Heartopia encontrada. Aponte com Procurar." },
            { "An existing install already loads the mod, from {0}. Launch will ask before moving it here", "Uma instalação existente já carrega o mod, a partir de {0}. Iniciar perguntará antes de movê-la para cá" },
            { ", interop assemblies and all.", ", com os assemblies de interop." },
            { ".", "." },
            { "Another loader", "Outro carregador" },
            { " is installed in the game folder and boots before this launcher can. Launch will ask before removing it.", " está instalado na pasta do jogo e inicia antes deste lançador. Iniciar perguntará antes de removê-lo." },
            { "Heartopia was not found automatically — press Detect, or point at it with Browse.", "O Heartopia não foi encontrado automaticamente — pressione Detectar, ou aponte com Procurar." },
            { "That folder is not an IL2CPP Heartopia build — point at the game with Browse.", "Essa pasta não é uma versão IL2CPP do Heartopia — aponte o jogo com Procurar." },
            { "Point at the BepInEx zip — Launch does everything after that.", "Aponte o zip do BepInEx — Iniciar faz o resto." },
            { "Nothing else to press: Launch sets the rest up first, which takes several minutes.", "Não há mais nada para pressionar: Iniciar prepara o resto, o que leva vários minutos." },
            { "Ready.", "Pronto." },
            { "Not an IL2CPP build", "Não é uma versão IL2CPP" },
            { "Not found", "Não encontrado" },
            { "Found {0} installs - Launch starts the one chosen here.", "Foram encontradas {0} instalações - Iniciar usa a escolhida aqui." },
            { "Found: {0}", "Encontrado: {0}" },
            { "Found", "Encontrado" },
            { "Checked once the game is found.", "Verificado quando o jogo for encontrado." },
            { "An existing install at {0} loads the mod. Launch will ask before moving it here", "Uma instalação existente em {0} carrega o mod. Iniciar perguntará antes de movê-la para cá" },
            { " is installed here and boots first. Launch will ask before removing it.", " está instalado aqui e inicia primeiro. Iniciar perguntará antes de removê-lo." },
            { "Clean - nothing else loads into this game.", "Limpo - nada mais é carregado neste jogo." },
            { "Installed", "Instalado" },
            { "Launch installs {0}.", "Iniciar instala {0}." },
            { "Not installed - Launch installs the archive you chose.", "Não instalado - Iniciar instala o arquivo que você escolheu." },
            { "Not installed - Launch downloads it.", "Não instalado - Iniciar baixa o arquivo." },
            { "Not installed. Download {0}, then choose the zip.", "Não instalado. Baixe {0} e depois escolha o zip." },
            { "Not installed - choose the zip.", "Não instalado - escolha o zip." },
            { "Download it here", "Baixe aqui" },
            { "Installed - Launch updates it to {0}.", "Instalado - Iniciar atualiza para {0}." },
            { "Not built - Launch builds them, which takes several minutes, once.", "Não gerados - Iniciar gera, o que leva vários minutos, uma vez." },
            { "Expired - the game has changed since; Launch rebuilds them.", "Expirados - o jogo mudou desde então; Iniciar gera de novo." },
            { "Up to date", "Atualizado" },
            { "Wait for Heartopia", "Esperar o Heartopia" },
            { "Set up and wait", "Preparar e esperar" },
            { "Set up and launch", "Preparar e iniciar" },
            { "Waiting in {0}…", "Esperando em {0}…" },
            { "Launching in {0}…", "Iniciando em {0}…" },
            { "In game, press ", "No jogo, pressione " },
            { " to open the mod menu.", " para abrir o menu do mod." },
            { "Detecting...", "Detectando..." },
            { "Folder holding BepInEx\\ and dotnet\\", "Pasta com BepInEx\\ e dotnet\\" },
            { "Zip...", "Zip..." },
            { "Folder...", "Pasta..." },
            { "Download", "Baixar" },
            { "Default", "Padrão" },
            { "No profiles found", "Nenhum perfil encontrado" },
            { "Create new profile", "Criar perfil novo" },
            { "New profile name", "Nome do perfil novo" },
            { "Create", "Criar" },
            { "Newest release", "Versão mais recente" },
            { "Load versions", "Carregar versões" },
            { "Install", "Instalar" },
            { "Force regenerate", "Forçar regeneração" },
            { "Prepare", "Preparar" },
            { "Generate interop", "Gerar interop" },
            { "Heartopia Directory", "Diretório do Heartopia" },
            { "BepInEx source", "Origem do BepInEx" },
            { "Storage folder", "Pasta de armazenamento" },
            { "Save Profile", "Perfil de save" },
            { "Server", "Servidor" },
            { "Bugtopia build", "Versão do Bugtopia" },
            { "{0} uses {1}.", "{0} usa {1}." },
            { "The Unity.IL2CPP win-x64 archive — the zip as downloaded, or a folder already unpacked from it. ", "O arquivo Unity.IL2CPP win-x64 — o zip como foi baixado, ou uma pasta já extraída dele. " },
            { "Needed only until Prepare.", "Necessário só até Preparar." },
            { "The zip as downloaded, or a folder already unpacked from it: {0}. Not the Unity.Mono or NET.Framework edition. ", "O zip como foi baixado, ou uma pasta já extraída dele: {0}. Não a edição Unity.Mono nem NET.Framework. " },
            { "GAME", "JOGO" },
            { "BEPINEX", "BEPINEX" },
            { "MOD", "MOD" },
            { "INTEROP", "INTEROP" },
            { "Not installed", "Não instalado" },
            { "Not built", "Não gerado" },
            { "Expired", "Expirado" },
            { "Nothing installed yet.", "Nada instalado ainda." },
            { "Installed: {0}", "Instalado: {0}" },
            { " (pinned - launches will not move past it)", " (fixado - as inicializações não passam desta versão)" },
            { " - Launch updates it to {0}", " - Iniciar atualiza para {0}" },
            { " - press Load versions to pick another.", " - pressione Carregar versões para escolher outra." },
            { "No active profile yet.", "Ainda não há perfil ativo." },
            { "The game has not created its save folder yet.", "O jogo ainda não criou a pasta de save." },
            { "Existing mod install", "Instalação de mod existente" },
            { "Move and clean up", "Mover e limpar" },
            { "Remove and continue", "Remover e continuar" },
            { "Try again", "Tentar de novo" },
            { "Installing.", "Instalando." },
            { "Building. Several minutes; the game starts by itself when it is done.", "Gerando. Vários minutos; o jogo inicia sozinho quando terminar." },
            { "Starting the game.", "Iniciando o jogo." },
            { "Updating to {0}.", "Atualizando para {0}." },
            { "TapTap is starting the game.", "O TapTap está iniciando o jogo." },
            { "Waiting for the game to start.", "Esperando o jogo iniciar." },
            { "Injecting into the game.", "Injetando no jogo." },
            { "Waiting for administrator rights.", "Esperando direitos de administrador." },
            { "The game is already set up to load the mod.", "O jogo já está preparado para carregar o mod." },
            { "Another mod loader is installed in the game folder.", "Outro carregador de mods está instalado na pasta do jogo." },
            { "Move", "Mover" },
            { "into", "para" },
            { "The generated interop assemblies come with it, so nothing has to be rebuilt.", "Os assemblies de interop gerados vêm junto, então nada precisa ser gerado de novo." },
            { "Delete from the game folder:", "Excluir da pasta do jogo:" },
            { "These are what start the old loader. While they are there it boots before this launcher can inject, and the mod cannot load twice.", "Esses arquivos iniciam o carregador antigo. Enquanto estiverem lá, ele inicia antes deste lançador injetar, e o mod não pode carregar duas vezes." },
            { "Remove MelonLoader from the game folder:", "Remover o MelonLoader da pasta do jogo:" },
            { "It boots before this launcher can inject, and nothing in it can be carried over. Any MelonLoader mods, and the settings under UserData, go with it.", "Ele inicia antes deste lançador injetar, e nada nele pode ser aproveitado. Mods do MelonLoader e as configurações em UserData vão junto." },
            { "A personal access token will get past this. It needs no scopes at all - it only raises the request limit - and it is kept in the launcher's settings file for next time.", "Um token de acesso pessoal resolve isto. Ele não precisa de nenhum escopo - só aumenta o limite de pedidos - e fica no arquivo de configurações do lançador para a próxima vez." },
            { " Releases can also be downloaded by hand from ", " As versões também podem ser baixadas manualmente em " },
            { "Another operation is still running.", "Outra operação ainda está em andamento." },
            { "Unknown command: {0}", "Comando desconhecido: {0}" },
            { "Run Prepare first.", "Execute Preparar primeiro." },
            { "Generate the interop assemblies first.", "Gere os assemblies de interop primeiro." },
            { "The game's Unity version could not be determined.", "Não foi possível determinar a versão do Unity do jogo." },
            { "No Heartopia install found - Steam libraries, TapTap and the usual folders were checked. Point at it with Browse.", "Nenhuma instalação do Heartopia encontrada - as bibliotecas da Steam, o TapTap e as pastas usuais foram verificados. Aponte com Procurar." },
            { "Left the existing install alone. The game still loads the mod from it - start the game the way you have been, or press Launch again and accept the move.", "A instalação existente foi deixada como estava. O jogo ainda carrega o mod a partir dela - inicie o jogo como antes, ou pressione Iniciar de novo e aceite a mudança." },
            { "{0} is still in the game folder and would boot BepInEx before the injection. Close the game and anything else holding that file, then try again.", "{0} ainda está na pasta do jogo e iniciaria o BepInEx antes da injeção. Feche o jogo e qualquer outra coisa que esteja usando esse arquivo, depois tente de novo." },
            { "This build does not download anything. Fetch the BepInEx archive yourself and point the launcher at it:", "Esta versão não baixa nada. Obtenha o arquivo do BepInEx e aponte o lançador para ele:" },
            { "No release tagged {0}.", "Não há versão com a tag {0}." },
            { "No release of {0} has a plugin to install.", "Nenhuma versão de {0} tem um plugin para instalar." },
            { "Set {0} first.", "Defina {0} primeiro." },
            { "the unpacked BepInEx folder", "a pasta do BepInEx extraída" },
            { "the game folder", "a pasta do jogo" },
            { "Stopped waiting for the game.", "A espera pelo jogo foi interrompida." },
            { "The game never became ready: {0}.", "O jogo nunca ficou pronto: {0}." },
            { "The injection as administrator failed - the lines above say why, and {0} keeps them.", "A injeção como administrador falhou - as linhas acima dizem o motivo, e {0} as guarda." },
            { "Generation failed.", "A geração falhou." },
            { " See ", " Veja " },
            { "BepInEx folder does not exist: {0}", "A pasta do BepInEx não existe: {0}" },
            { "No BepInEx.Unity.IL2CPP.dll under {0}. This must be the BepInEx-Unity.IL2CPP-win-x64 archive — the Unity.Mono and NET.Framework builds do not contain it.", "Não há BepInEx.Unity.IL2CPP.dll em {0}. Precisa ser o arquivo BepInEx-Unity.IL2CPP-win-x64 — as versões Unity.Mono e NET.Framework não o contêm." },
            { "No dotnet\\coreclr.dll beside {0}. It ships in the same archive as BepInEx and holds the runtime the bootstrap hosts; unpack the whole archive, not just the BepInEx folder.", "Não há dotnet\\coreclr.dll ao lado de {0}. Ele vem no mesmo arquivo que o BepInEx e contém o runtime que o bootstrap hospeda; extraia o arquivo inteiro, não só a pasta BepInEx." },
            { "{0} is not a BepInEx Unity.IL2CPP win-x64 archive ({1}).", "{0} não é um arquivo BepInEx Unity.IL2CPP win-x64 ({1})." },
            { "{0} is not a BepInEx Unity.IL2CPP win-x64 folder ({1}).", "{0} não é uma pasta BepInEx Unity.IL2CPP win-x64 ({1})." },
            { "{0} is not a readable zip archive.", "{0} não é um arquivo zip legível." },
            { "{0} is a BepInEx archive, not Unity base libraries.", "{0} é um arquivo BepInEx, não bibliotecas base do Unity." },
            { "{0} is not a Unity base libraries zip.", "{0} não é um zip das bibliotecas base do Unity." },
            { "No such archive: {0}", "Arquivo inexistente: {0}" },
            { "Missing payload file: {0}", "Arquivo incluso ausente: {0}" },
            { "No such Unity base libraries zip: {0}", "Zip das bibliotecas base do Unity inexistente: {0}" },
            { "Game folder does not exist: {0}", "A pasta do jogo não existe: {0}" },
            { "Several Unity players in {0}.", "Há vários players Unity em {0}." },
            { "No Unity player in {0} (expected <name>.exe beside <name>_Data).", "Não há player Unity em {0} (esperado <name>.exe ao lado de <name>_Data)." },
            { "GameAssembly.dll is missing — this is not an IL2CPP build.", "GameAssembly.dll está ausente — isto não é uma versão IL2CPP." },
            { "No such executable: {0}", "Executável inexistente: {0}" },
            { "The game process did not start.", "O processo do jogo não iniciou." },
            { "Could not ask the game's client to start it - is it installed? Nothing answers {0}:// links ({1}). Start the game from the client and tick \"I start the game myself\" instead.", "Não foi possível pedir ao cliente do jogo para iniciá-lo - ele está instalado? Nada responde a links {0}:// ({1}). Inicie o jogo pelo cliente e marque \"Eu inicio o jogo\"." },
            { "The elevated helper did not start.", "O auxiliar elevado não iniciou." },
            { "Administrator rights were refused. The game runs as administrator, and only a process with the same rights can load the mod into it.", "Os direitos de administrador foram recusados. O jogo roda como administrador, e só um processo com os mesmos direitos pode carregar o mod nele." },
            { "Could not start the elevated helper: {0}", "Não foi possível iniciar o auxiliar elevado: {0}" },
            { "No such DLL: {0}", "DLL inexistente: {0}" },
            { "OpenProcess was denied. The game is running with higher privileges than this launcher - start both the same way.", "OpenProcess foi negado. O jogo está rodando com privilégios maiores que este lançador - inicie os dois da mesma forma." },
            { "OpenProcess failed with error {0}.", "OpenProcess falhou com o erro {0}." },
            { "VirtualAllocEx failed with error {0}.", "VirtualAllocEx falhou com o erro {0}." },
            { "WriteProcessMemory failed with error {0}.", "WriteProcessMemory falhou com o erro {0}." },
            { "Could not resolve LoadLibraryW.", "Não foi possível resolver LoadLibraryW." },
            { "CreateRemoteThread failed with error {0}.", "CreateRemoteThread falhou com o erro {0}." },
            { "LoadLibraryW returned NULL in the target. The usual causes are a bitness mismatch or a missing dependency of the injected DLL.", "LoadLibraryW retornou NULL no destino. As causas comuns são incompatibilidade de bits ou uma dependência ausente da DLL injetada." },
            { "{0} returned HTTP {1}.", "{0} retornou HTTP {1}." },
            { "Download failed: {0}", "O download falhou: {0}" },
            { "Could not reach the GitHub API: {0}", "Não foi possível alcançar a API do GitHub: {0}" },
            { "GitHub answered {0}", "O GitHub respondeu {0}" },
            { " - that token was not accepted.", " - esse token não foi aceito." },
            { " - the rate limit for unauthenticated requests is 60 an hour; a token raises it to 5000.", " - o limite para pedidos sem autenticação é 60 por hora; um token aumenta para 5000." },
            { " - no such repository, or it is private and the token cannot see it.", " - esse repositório não existe, ou é privado e o token não consegue vê-lo." },
            { "Only https URLs are supported here: {0}", "Aqui só há suporte a URLs https: {0}" },
            { "No host in {0}", "Não há host em {0}" },
            { "Missing runtime: {0} — run Prepare first.", "Runtime ausente: {0} — execute Preparar primeiro." },
            { "Missing generator: {0} — run Prepare first.", "Gerador ausente: {0} — execute Preparar primeiro." },
            { "coreclr_initialize failed: {0}", "coreclr_initialize falhou: {0}" },
            { "Profile name cannot be empty.", "O nome do perfil não pode ficar vazio." },
            { "Invalid profile name.", "Nome de perfil inválido." },
            { "Profile name \"PC\" is reserved.", "O nome de perfil \"PC\" é reservado." },
            { "Profile name contains invalid characters ( \\ / : * ? \" < > | ).", "O nome do perfil contém caracteres inválidos ( \\ / : * ? \" < > | )." },
            { "Profile \"{0}\" is already the active profile.", "O perfil \"{0}\" já é o perfil ativo." },
            { "Profile \"{0}\" already exists.", "O perfil \"{0}\" já existe." },
            { "No profile selected.", "Nenhum perfil selecionado." },
            { "Profile directory not found: {0}", "Diretório de perfis não encontrado: {0}" },
            { "Target profile not found: {0}", "Perfil de destino não encontrado: {0}" },
            { "Cannot park active profile; folder already exists: {0}", "Não é possível estacionar o perfil ativo; a pasta já existe: {0}" },
            { "Failed to park current profile: {0}", "Falha ao estacionar o perfil atual: {0}" },
            { "Failed to activate target profile: {0}", "Falha ao ativar o perfil de destino: {0}" },
            { "Could not open the registry key for the zone server.", "Não foi possível abrir a chave do registro do servidor da zona." },
            { "This build of the game has no server to choose.", "Esta versão do jogo não tem servidor para escolher." },
            { "Profile folder not found: {0}", "Pasta do perfil não encontrada: {0}" },
            { "Storage root is required.", "A raiz de armazenamento é obrigatória." },
            { "{0} available", "{0} disponível" },
        };

        private static Dictionary<string, string> TableTh() => new Dictionary<string, string>(StringComparer.Ordinal)
        {
            { "System Default", "ตามระบบ" },
            { "Expert mode", "โหมดผู้เชี่ยวชาญ" },
            { "Detect", "ตรวจหา" },
            { "Browse...", "เรียกดู..." },
            { "Choose the zip...", "เลือกไฟล์ zip..." },
            { "Unity base libraries", "ไลบรารีพื้นฐาน Unity" },
            { "Unity base libraries zip", "zip ไลบรารีพื้นฐาน Unity" },
            { "Missing Unity base libraries ({0}). Choose the zip... or copy that file into unity-libs.", "ไม่มีไลบรารีพื้นฐาน Unity ({0}) เลือก zip... หรือคัดลอกไฟล์นั้นไปที่ unity-libs" },
            { "Unity base libraries recovered from: {0}", "กู้คืนไลบรารีพื้นฐาน Unity จาก: {0}" },
            { "Game folder", "โฟลเดอร์เกม" },
            { "Interop assemblies", "แอสเซมบลี interop" },
            { "Cancel", "ยกเลิก" },
            { "Launch Heartopia", "เปิด Heartopia" },
            { "Launch automatically", "เปิดอัตโนมัติ" },
            { "I start the game myself", "ฉันเปิดเกมเอง" },
            { "Copied", "คัดลอกแล้ว" },
            { "Copy", "คัดลอก" },
            { "Stop waiting", "หยุดรอ" },
            { "Failed.", "ล้มเหลว" },
            { "Continue", "ดำเนินการต่อ" },
            { "Select folder", "เลือกโฟลเดอร์" },
            { "Select file", "เลือกไฟล์" },
            { "Files", "ไฟล์" },
            { "Zip archives", "ไฟล์ zip" },
            { "Could not copy to the clipboard.", "คัดลอกไปยังคลิปบอร์ดไม่ได้" },
            { "No Heartopia install found. Point at it with Browse.", "ไม่พบ Heartopia โปรดชี้ด้วยเรียกดู" },
            { "An existing install already loads the mod, from {0}. Launch will ask before moving it here", "มีการติดตั้งที่โหลดม็อดอยู่แล้ว จาก {0} การเปิดจะถามก่อนย้ายมาที่นี่" },
            { ", interop assemblies and all.", " รวมถึงแอสเซมบลี interop" },
            { ".", "" },
            { "Another loader", "ตัวโหลดอื่น" },
            { " is installed in the game folder and boots before this launcher can. Launch will ask before removing it.", " ติดตั้งอยู่ในโฟลเดอร์เกมและเริ่มก่อนตัวเปิดนี้ การเปิดจะถามก่อนลบออก" },
            { "Heartopia was not found automatically — press Detect, or point at it with Browse.", "ไม่พบ Heartopia โดยอัตโนมัติ — กดตรวจหา หรือชี้ด้วยเรียกดู" },
            { "That folder is not an IL2CPP Heartopia build — point at the game with Browse.", "โฟลเดอร์นั้นไม่ใช่ Heartopia แบบ IL2CPP — ชี้ไปที่เกมด้วยเรียกดู" },
            { "Point at the BepInEx zip — Launch does everything after that.", "ชี้ไปที่ zip ของ BepInEx — จากนั้นการเปิดจะทำส่วนที่เหลือ" },
            { "Nothing else to press: Launch sets the rest up first, which takes several minutes.", "ไม่ต้องกดอย่างอื่น: การเปิดจะตั้งค่าส่วนที่เหลือก่อน ซึ่งใช้เวลาหลายนาที" },
            { "Ready.", "พร้อม" },
            { "Not an IL2CPP build", "ไม่ใช่รุ่น IL2CPP" },
            { "Not found", "ไม่พบ" },
            { "Found {0} installs - Launch starts the one chosen here.", "พบการติดตั้ง {0} รายการ - การเปิดจะใช้รายการที่เลือกที่นี่" },
            { "Found: {0}", "พบ: {0}" },
            { "Found", "พบ" },
            { "Checked once the game is found.", "จะตรวจเมื่อพบเกมแล้ว" },
            { "An existing install at {0} loads the mod. Launch will ask before moving it here", "การติดตั้งที่ {0} โหลดม็อดอยู่ การเปิดจะถามก่อนย้ายมาที่นี่" },
            { " is installed here and boots first. Launch will ask before removing it.", " ติดตั้งอยู่ที่นี่และเริ่มก่อน การเปิดจะถามก่อนลบออก" },
            { "Clean - nothing else loads into this game.", "สะอาด - ไม่มีอย่างอื่นโหลดเข้าเกมนี้" },
            { "Installed", "ติดตั้งแล้ว" },
            { "Launch installs {0}.", "การเปิดจะติดตั้ง {0}" },
            { "Not installed - Launch installs the archive you chose.", "ยังไม่ติดตั้ง - การเปิดจะติดตั้งไฟล์ที่คุณเลือก" },
            { "Not installed - Launch downloads it.", "ยังไม่ติดตั้ง - การเปิดจะดาวน์โหลดให้" },
            { "Not installed. Download {0}, then choose the zip.", "ยังไม่ติดตั้ง ดาวน์โหลด {0} แล้วเลือกไฟล์ zip" },
            { "Not installed - choose the zip.", "ยังไม่ติดตั้ง - เลือกไฟล์ zip" },
            { "Download it here", "ดาวน์โหลดที่นี่" },
            { "Installed - Launch updates it to {0}.", "ติดตั้งแล้ว - การเปิดจะอัปเดตเป็น {0}" },
            { "Not built - Launch builds them, which takes several minutes, once.", "ยังไม่สร้าง - การเปิดจะสร้างให้ ใช้เวลาหลายนาที ครั้งเดียว" },
            { "Expired - the game has changed since; Launch rebuilds them.", "หมดอายุ - เกมเปลี่ยนไปแล้ว การเปิดจะสร้างใหม่" },
            { "Up to date", "เป็นปัจจุบัน" },
            { "Wait for Heartopia", "รอ Heartopia" },
            { "Set up and wait", "ตั้งค่าแล้วรอ" },
            { "Set up and launch", "ตั้งค่าแล้วเปิด" },
            { "Waiting in {0}…", "จะรอใน {0}…" },
            { "Launching in {0}…", "จะเปิดใน {0}…" },
            { "In game, press ", "ในเกม กด " },
            { " to open the mod menu.", " เพื่อเปิดเมนูม็อด" },
            { "Detecting...", "กำลังตรวจหา..." },
            { "Folder holding BepInEx\\ and dotnet\\", "โฟลเดอร์ที่มี BepInEx\\ และ dotnet\\" },
            { "Zip...", "Zip..." },
            { "Folder...", "โฟลเดอร์..." },
            { "Download", "ดาวน์โหลด" },
            { "Default", "ค่าเริ่มต้น" },
            { "No profiles found", "ไม่พบโปรไฟล์" },
            { "Create new profile", "สร้างโปรไฟล์ใหม่" },
            { "New profile name", "ชื่อโปรไฟล์ใหม่" },
            { "Create", "สร้าง" },
            { "Newest release", "รุ่นล่าสุด" },
            { "Load versions", "โหลดรุ่น" },
            { "Install", "ติดตั้ง" },
            { "Force regenerate", "บังคับสร้างใหม่" },
            { "Prepare", "เตรียม" },
            { "Generate interop", "สร้าง interop" },
            { "Heartopia Directory", "ไดเรกทอรี Heartopia" },
            { "BepInEx source", "แหล่ง BepInEx" },
            { "Storage folder", "โฟลเดอร์ที่เก็บ" },
            { "Save Profile", "โปรไฟล์เซฟ" },
            { "Server", "เซิร์ฟเวอร์" },
            { "Bugtopia build", "รุ่น Bugtopia" },
            { "{0} uses {1}.", "{0} ใช้ {1}" },
            { "The Unity.IL2CPP win-x64 archive — the zip as downloaded, or a folder already unpacked from it. ", "ไฟล์ Unity.IL2CPP win-x64 — zip ตามที่ดาวน์โหลด หรือโฟลเดอร์ที่แตกจากไฟล์นั้นแล้ว " },
            { "Needed only until Prepare.", "ใช้แค่จนกว่าจะเตรียม" },
            { "The zip as downloaded, or a folder already unpacked from it: {0}. Not the Unity.Mono or NET.Framework edition. ", "zip ตามที่ดาวน์โหลด หรือโฟลเดอร์ที่แตกจากไฟล์นั้นแล้ว: {0} ไม่ใช่รุ่น Unity.Mono หรือ NET.Framework " },
            { "GAME", "เกม" },
            { "BEPINEX", "BEPINEX" },
            { "MOD", "ม็อด" },
            { "INTEROP", "INTEROP" },
            { "Not installed", "ยังไม่ติดตั้ง" },
            { "Not built", "ยังไม่สร้าง" },
            { "Expired", "หมดอายุ" },
            { "Nothing installed yet.", "ยังไม่ได้ติดตั้ง" },
            { "Installed: {0}", "ติดตั้งแล้ว: {0}" },
            { " (pinned - launches will not move past it)", " (ปักหมุด - การเปิดจะไม่ข้ามรุ่นนี้)" },
            { " - Launch updates it to {0}", " - การเปิดจะอัปเดตเป็น {0}" },
            { " - press Load versions to pick another.", " - กดโหลดรุ่นเพื่อเลือกรุ่นอื่น" },
            { "No active profile yet.", "ยังไม่มีโปรไฟล์ที่ใช้งาน" },
            { "The game has not created its save folder yet.", "เกมยังไม่ได้สร้างโฟลเดอร์เซฟ" },
            { "Existing mod install", "การติดตั้งม็อดที่มีอยู่" },
            { "Move and clean up", "ย้ายและล้าง" },
            { "Remove and continue", "ลบแล้วดำเนินการต่อ" },
            { "Try again", "ลองอีกครั้ง" },
            { "Installing.", "กำลังติดตั้ง" },
            { "Building. Several minutes; the game starts by itself when it is done.", "กำลังสร้าง ใช้เวลาหลายนาที เกมจะเปิดเองเมื่อเสร็จ" },
            { "Starting the game.", "กำลังเปิดเกม" },
            { "Updating to {0}.", "กำลังอัปเดตเป็น {0}" },
            { "TapTap is starting the game.", "TapTap กำลังเปิดเกม" },
            { "Waiting for the game to start.", "กำลังรอให้เกมเปิด" },
            { "Injecting into the game.", "กำลังฉีดเข้าเกม" },
            { "Waiting for administrator rights.", "กำลังรอสิทธิ์ผู้ดูแล" },
            { "The game is already set up to load the mod.", "เกมถูกตั้งให้โหลดม็อดอยู่แล้ว" },
            { "Another mod loader is installed in the game folder.", "มีตัวโหลดม็อดอื่นติดตั้งในโฟลเดอร์เกม" },
            { "Move", "ย้าย" },
            { "into", "ไปที่" },
            { "The generated interop assemblies come with it, so nothing has to be rebuilt.", "แอสเซมบลี interop ที่สร้างแล้วจะตามมาด้วย จึงไม่ต้องสร้างใหม่" },
            { "Delete from the game folder:", "ลบจากโฟลเดอร์เกม:" },
            { "These are what start the old loader. While they are there it boots before this launcher can inject, and the mod cannot load twice.", "ไฟล์เหล่านี้เป็นตัวเริ่มตัวโหลดเก่า ขณะที่ยังอยู่ มันจะเริ่มก่อนที่ตัวเปิดนี้จะฉีดได้ และม็อดโหลดซ้ำไม่ได้" },
            { "Remove MelonLoader from the game folder:", "ลบ MelonLoader จากโฟลเดอร์เกม:" },
            { "It boots before this launcher can inject, and nothing in it can be carried over. Any MelonLoader mods, and the settings under UserData, go with it.", "มันเริ่มก่อนที่ตัวเปิดนี้จะฉีดได้ และไม่มีอะไรในนั้นที่ย้ายมาได้ ม็อดของ MelonLoader และการตั้งค่าใน UserData จะถูกลบไปด้วย" },
            { "A personal access token will get past this. It needs no scopes at all - it only raises the request limit - and it is kept in the launcher's settings file for next time.", "โทเค็นเข้าถึงส่วนบุคคลจะผ่านข้อนี้ได้ ไม่ต้องมีสิทธิ์ใด ๆ - แค่เพิ่มขีดจำกัดคำขอ - และจะเก็บในไฟล์ตั้งค่าของตัวเปิดไว้ใช้ครั้งหน้า" },
            { " Releases can also be downloaded by hand from ", " ดาวน์โหลดรุ่นด้วยตนเองได้ที่ " },
            { "Another operation is still running.", "ยังมีการทำงานอื่นอยู่" },
            { "Unknown command: {0}", "คำสั่งที่ไม่รู้จัก: {0}" },
            { "Run Prepare first.", "โปรดเตรียมก่อน" },
            { "Generate the interop assemblies first.", "โปรดสร้างแอสเซมบลี interop ก่อน" },
            { "The game's Unity version could not be determined.", "ระบุรุ่น Unity ของเกมไม่ได้" },
            { "No Heartopia install found - Steam libraries, TapTap and the usual folders were checked. Point at it with Browse.", "ไม่พบ Heartopia - ตรวจคลัง Steam, TapTap และโฟลเดอร์ทั่วไปแล้ว โปรดชี้ด้วยเรียกดู" },
            { "Left the existing install alone. The game still loads the mod from it - start the game the way you have been, or press Launch again and accept the move.", "ไม่ได้แตะการติดตั้งเดิม เกมยังโหลดม็อดจากที่นั่น - เปิดเกมแบบเดิม หรือกดเปิดอีกครั้งแล้วยอมรับการย้าย" },
            { "{0} is still in the game folder and would boot BepInEx before the injection. Close the game and anything else holding that file, then try again.", "{0} ยังอยู่ในโฟลเดอร์เกมและจะเริ่ม BepInEx ก่อนการฉีด ปิดเกมและสิ่งอื่นที่ถือไฟล์นั้น แล้วลองใหม่" },
            { "This build does not download anything. Fetch the BepInEx archive yourself and point the launcher at it:", "รุ่นนี้ไม่ดาวน์โหลดอะไร โปรดนำไฟล์ BepInEx มาเองแล้วชี้ตัวเปิดไปที่ไฟล์นั้น:" },
            { "No release tagged {0}.", "ไม่มีรุ่นที่ติดแท็ก {0}" },
            { "No release of {0} has a plugin to install.", "ไม่มีรุ่นของ {0} ที่มีปลั๊กอินให้ติดตั้ง" },
            { "Set {0} first.", "โปรดตั้ง{0}ก่อน" },
            { "the unpacked BepInEx folder", "โฟลเดอร์ BepInEx ที่แตกแล้ว" },
            { "the game folder", "โฟลเดอร์เกม" },
            { "Stopped waiting for the game.", "หยุดรอเกมแล้ว" },
            { "The game never became ready: {0}.", "เกมไม่พร้อม: {0}" },
            { "The injection as administrator failed - the lines above say why, and {0} keeps them.", "การฉีดในฐานะผู้ดูแลล้มเหลว - บรรทัดด้านบนบอกสาเหตุ และ {0} เก็บไว้" },
            { "Generation failed.", "การสร้างล้มเหลว" },
            { " See ", " ดู " },
            { "BepInEx folder does not exist: {0}", "ไม่มีโฟลเดอร์ BepInEx: {0}" },
            { "No BepInEx.Unity.IL2CPP.dll under {0}. This must be the BepInEx-Unity.IL2CPP-win-x64 archive — the Unity.Mono and NET.Framework builds do not contain it.", "ไม่มี BepInEx.Unity.IL2CPP.dll ใต้ {0} ต้องเป็นไฟล์ BepInEx-Unity.IL2CPP-win-x64 — รุ่น Unity.Mono และ NET.Framework ไม่มีไฟล์นี้" },
            { "No dotnet\\coreclr.dll beside {0}. It ships in the same archive as BepInEx and holds the runtime the bootstrap hosts; unpack the whole archive, not just the BepInEx folder.", "ไม่มี dotnet\\coreclr.dll ข้าง {0} ไฟล์นี้อยู่ในชุดเดียวกับ BepInEx และเป็นรันไทม์ที่บูตสแตรปใช้ โปรดแตกทั้งชุด ไม่ใช่แค่โฟลเดอร์ BepInEx" },
            { "{0} is not a BepInEx Unity.IL2CPP win-x64 archive ({1}).", "{0} ไม่ใช่ไฟล์ BepInEx Unity.IL2CPP win-x64 ({1})" },
            { "{0} is not a BepInEx Unity.IL2CPP win-x64 folder ({1}).", "{0} ไม่ใช่โฟลเดอร์ BepInEx Unity.IL2CPP win-x64 ({1})" },
            { "{0} is not a readable zip archive.", "{0} ไม่ใช่ไฟล์ zip ที่อ่านได้" },
            { "{0} is a BepInEx archive, not Unity base libraries.", "{0} เป็นไฟล์ BepInEx ไม่ใช่ไลบรารีพื้นฐาน Unity" },
            { "{0} is not a Unity base libraries zip.", "{0} ไม่ใช่ zip ไลบรารีพื้นฐาน Unity" },
            { "No such archive: {0}", "ไม่มีไฟล์นี้: {0}" },
            { "Missing payload file: {0}", "ไม่มีไฟล์ที่มากับตัวเปิด: {0}" },
            { "No such Unity base libraries zip: {0}", "ไม่มี zip ไลบรารีพื้นฐานของ Unity: {0}" },
            { "Game folder does not exist: {0}", "ไม่มีโฟลเดอร์เกม: {0}" },
            { "Several Unity players in {0}.", "มีตัวเล่น Unity หลายตัวใน {0}" },
            { "No Unity player in {0} (expected <name>.exe beside <name>_Data).", "ไม่มีตัวเล่น Unity ใน {0} (ควรมี <name>.exe คู่กับ <name>_Data)" },
            { "GameAssembly.dll is missing — this is not an IL2CPP build.", "ไม่มี GameAssembly.dll — นี่ไม่ใช่รุ่น IL2CPP" },
            { "No such executable: {0}", "ไม่มีไฟล์โปรแกรม: {0}" },
            { "The game process did not start.", "โปรเซสเกมไม่เริ่ม" },
            { "Could not ask the game's client to start it - is it installed? Nothing answers {0}:// links ({1}). Start the game from the client and tick \"I start the game myself\" instead.", "ขอให้ไคลเอนต์ของเกมเปิดให้ไม่ได้ - ติดตั้งแล้วหรือยัง ไม่มีอะไรรองรับลิงก์ {0}:// ({1}) เปิดเกมจากไคลเอนต์ แล้วติ๊ก \"ฉันเปิดเกมเอง\"" },
            { "The elevated helper did not start.", "ตัวช่วยที่ยกระดับสิทธิ์ไม่เริ่ม" },
            { "Administrator rights were refused. The game runs as administrator, and only a process with the same rights can load the mod into it.", "ถูกปฏิเสธสิทธิ์ผู้ดูแล เกมทำงานในฐานะผู้ดูแล และมีเพียงโปรเซสที่มีสิทธิ์เดียวกันที่โหลดม็อดเข้าไปได้" },
            { "Could not start the elevated helper: {0}", "เริ่มตัวช่วยที่ยกระดับสิทธิ์ไม่ได้: {0}" },
            { "No such DLL: {0}", "ไม่มี DLL: {0}" },
            { "OpenProcess was denied. The game is running with higher privileges than this launcher - start both the same way.", "OpenProcess ถูกปฏิเสธ เกมมีสิทธิ์สูงกว่าตัวเปิดนี้ - เปิดทั้งคู่ด้วยวิธีเดียวกัน" },
            { "OpenProcess failed with error {0}.", "OpenProcess ล้มเหลว รหัส {0}" },
            { "VirtualAllocEx failed with error {0}.", "VirtualAllocEx ล้มเหลว รหัส {0}" },
            { "WriteProcessMemory failed with error {0}.", "WriteProcessMemory ล้มเหลว รหัส {0}" },
            { "Could not resolve LoadLibraryW.", "หา LoadLibraryW ไม่พบ" },
            { "CreateRemoteThread failed with error {0}.", "CreateRemoteThread ล้มเหลว รหัส {0}" },
            { "LoadLibraryW returned NULL in the target. The usual causes are a bitness mismatch or a missing dependency of the injected DLL.", "LoadLibraryW ในเป้าหมายคืนค่า NULL สาเหตุทั่วไปคือบิตไม่ตรง หรือ DLL ที่ฉีดขาดไลบรารีที่ต้องใช้" },
            { "{0} returned HTTP {1}.", "{0} ส่งคืน HTTP {1}" },
            { "Download failed: {0}", "ดาวน์โหลดล้มเหลว: {0}" },
            { "Could not reach the GitHub API: {0}", "ติดต่อ GitHub API ไม่ได้: {0}" },
            { "GitHub answered {0}", "GitHub ตอบ {0}" },
            { " - that token was not accepted.", " - โทเค็นนั้นไม่ได้รับการยอมรับ" },
            { " - the rate limit for unauthenticated requests is 60 an hour; a token raises it to 5000.", " - ขีดจำกัดคำขอที่ไม่ยืนยันตัวตนคือ 60 ต่อชั่วโมง โทเค็นเพิ่มเป็น 5000" },
            { " - no such repository, or it is private and the token cannot see it.", " - ไม่มีคลังนั้น หรือเป็นแบบส่วนตัวและโทเค็นมองไม่เห็น" },
            { "Only https URLs are supported here: {0}", "ที่นี่รองรับเฉพาะ URL แบบ https: {0}" },
            { "No host in {0}", "ไม่มีโฮสต์ใน {0}" },
            { "Missing runtime: {0} — run Prepare first.", "ไม่มีรันไทม์: {0} — โปรดเตรียมก่อน" },
            { "Missing generator: {0} — run Prepare first.", "ไม่มีตัวสร้าง: {0} — โปรดเตรียมก่อน" },
            { "coreclr_initialize failed: {0}", "coreclr_initialize ล้มเหลว: {0}" },
            { "Profile name cannot be empty.", "ชื่อโปรไฟล์ว่างไม่ได้" },
            { "Invalid profile name.", "ชื่อโปรไฟล์ไม่ถูกต้อง" },
            { "Profile name \"PC\" is reserved.", "ชื่อโปรไฟล์ \"PC\" ถูกสงวนไว้" },
            { "Profile name contains invalid characters ( \\ / : * ? \" < > | ).", "ชื่อโปรไฟล์มีอักขระที่ใช้ไม่ได้ ( \\ / : * ? \" < > | )" },
            { "Profile \"{0}\" is already the active profile.", "โปรไฟล์ \"{0}\" เป็นโปรไฟล์ที่ใช้อยู่แล้ว" },
            { "Profile \"{0}\" already exists.", "มีโปรไฟล์ \"{0}\" อยู่แล้ว" },
            { "No profile selected.", "ยังไม่ได้เลือกโปรไฟล์" },
            { "Profile directory not found: {0}", "ไม่พบไดเรกทอรีโปรไฟล์: {0}" },
            { "Target profile not found: {0}", "ไม่พบโปรไฟล์ปลายทาง: {0}" },
            { "Cannot park active profile; folder already exists: {0}", "พักโปรไฟล์ที่ใช้อยู่ไม่ได้ โฟลเดอร์มีอยู่แล้ว: {0}" },
            { "Failed to park current profile: {0}", "พักโปรไฟล์ปัจจุบันไม่สำเร็จ: {0}" },
            { "Failed to activate target profile: {0}", "เปิดใช้โปรไฟล์ปลายทางไม่สำเร็จ: {0}" },
            { "Could not open the registry key for the zone server.", "เปิดคีย์รีจิสทรีของเซิร์ฟเวอร์โซนไม่ได้" },
            { "This build of the game has no server to choose.", "เกมรุ่นนี้ไม่มีเซิร์ฟเวอร์ให้เลือก" },
            { "Profile folder not found: {0}", "ไม่พบโฟลเดอร์โปรไฟล์: {0}" },
            { "Storage root is required.", "ต้องระบุรากที่เก็บ" },
            { "{0} available", "มี {0}" },
        };

        private static Dictionary<string, string> TableKo() => new Dictionary<string, string>(StringComparer.Ordinal)
        {
            { "System Default", "시스템 기본값" },
            { "Expert mode", "전문가 모드" },
            { "Detect", "검색" },
            { "Browse...", "찾아보기..." },
            { "Choose the zip...", "zip 선택..." },
            { "Unity base libraries", "Unity 기본 라이브러리" },
            { "Unity base libraries zip", "Unity 기본 라이브러리 zip" },
            { "Missing Unity base libraries ({0}). Choose the zip... or copy that file into unity-libs.", "Unity 기본 라이브러리({0})가 없습니다. zip을 선택하거나 해당 파일을 unity-libs에 복사하세요." },
            { "Unity base libraries recovered from: {0}", "Unity 기본 라이브러리 복구 위치: {0}" },
            { "Game folder", "게임 폴더" },
            { "Interop assemblies", "interop 어셈블리" },
            { "Cancel", "취소" },
            { "Launch Heartopia", "Heartopia 실행" },
            { "Launch automatically", "자동으로 실행" },
            { "I start the game myself", "게임을 직접 실행합니다" },
            { "Copied", "복사됨" },
            { "Copy", "복사" },
            { "Stop waiting", "대기 중지" },
            { "Failed.", "실패했습니다." },
            { "Continue", "계속" },
            { "Select folder", "폴더 선택" },
            { "Select file", "파일 선택" },
            { "Files", "파일" },
            { "Zip archives", "Zip 압축 파일" },
            { "Could not copy to the clipboard.", "클립보드에 복사하지 못했습니다." },
            { "No Heartopia install found. Point at it with Browse.", "Heartopia를 찾지 못했습니다. 찾아보기로 지정하세요." },
            { "An existing install already loads the mod, from {0}. Launch will ask before moving it here", "기존 설치가 {0}에서 모드를 이미 불러옵니다. 실행이 여기로 옮기기 전에 묻습니다" },
            { ", interop assemblies and all.", ", interop 어셈블리까지 포함합니다." },
            { ".", "." },
            { "Another loader", "다른 로더" },
            { " is installed in the game folder and boots before this launcher can. Launch will ask before removing it.", "이(가) 게임 폴더에 설치되어 이 런처보다 먼저 시작됩니다. 실행이 제거하기 전에 묻습니다." },
            { "Heartopia was not found automatically — press Detect, or point at it with Browse.", "Heartopia를 자동으로 찾지 못했습니다 — 검색을 누르거나 찾아보기로 지정하세요." },
            { "That folder is not an IL2CPP Heartopia build — point at the game with Browse.", "그 폴더는 IL2CPP Heartopia 빌드가 아닙니다 — 찾아보기로 게임을 지정하세요." },
            { "Point at the BepInEx zip — Launch does everything after that.", "BepInEx zip을 지정하세요 — 이후는 실행이 처리합니다." },
            { "Nothing else to press: Launch sets the rest up first, which takes several minutes.", "더 누를 것은 없습니다. 실행이 나머지를 먼저 준비하며 몇 분이 걸립니다." },
            { "Ready.", "준비됨." },
            { "Not an IL2CPP build", "IL2CPP 빌드가 아님" },
            { "Not found", "찾지 못함" },
            { "Found {0} installs - Launch starts the one chosen here.", "설치 {0}개를 찾았습니다 - 실행은 여기서 고른 것을 시작합니다." },
            { "Found: {0}", "찾음: {0}" },
            { "Found", "찾음" },
            { "Checked once the game is found.", "게임을 찾은 뒤에 확인합니다." },
            { "An existing install at {0} loads the mod. Launch will ask before moving it here", "{0}의 기존 설치가 모드를 불러옵니다. 실행이 여기로 옮기기 전에 묻습니다" },
            { " is installed here and boots first. Launch will ask before removing it.", "이(가) 여기에 설치되어 먼저 시작됩니다. 실행이 제거하기 전에 묻습니다." },
            { "Clean - nothing else loads into this game.", "깨끗함 - 이 게임에 다른 것이 로드되지 않습니다." },
            { "Installed", "설치됨" },
            { "Launch installs {0}.", "실행이 {0}을(를) 설치합니다." },
            { "Not installed - Launch installs the archive you chose.", "설치되지 않음 - 실행이 선택한 압축 파일을 설치합니다." },
            { "Not installed - Launch downloads it.", "설치되지 않음 - 실행이 다운로드합니다." },
            { "Not installed. Download {0}, then choose the zip.", "설치되지 않음. {0}을(를) 받은 뒤 zip을 선택하세요." },
            { "Not installed - choose the zip.", "설치되지 않음 - zip을 선택하세요." },
            { "Download it here", "여기서 다운로드" },
            { "Installed - Launch updates it to {0}.", "설치됨 - 실행이 {0}(으)로 업데이트합니다." },
            { "Not built - Launch builds them, which takes several minutes, once.", "생성되지 않음 - 실행이 한 번 생성하며 몇 분이 걸립니다." },
            { "Expired - the game has changed since; Launch rebuilds them.", "만료됨 - 이후 게임이 바뀌었습니다. 실행이 다시 생성합니다." },
            { "Up to date", "최신" },
            { "Wait for Heartopia", "Heartopia 대기" },
            { "Set up and wait", "준비한 뒤 대기" },
            { "Set up and launch", "준비한 뒤 실행" },
            { "Waiting in {0}…", "{0}초 후 대기…" },
            { "Launching in {0}…", "{0}초 후 실행…" },
            { "In game, press ", "게임에서 " },
            { " to open the mod menu.", " 키를 눌러 모드 메뉴를 엽니다." },
            { "Detecting...", "검색 중..." },
            { "Folder holding BepInEx\\ and dotnet\\", "BepInEx\\ 와 dotnet\\ 가 있는 폴더" },
            { "Zip...", "Zip..." },
            { "Folder...", "폴더..." },
            { "Download", "다운로드" },
            { "Default", "기본값" },
            { "No profiles found", "프로필이 없습니다" },
            { "Create new profile", "새 프로필 만들기" },
            { "New profile name", "새 프로필 이름" },
            { "Create", "만들기" },
            { "Newest release", "최신 릴리스" },
            { "Load versions", "버전 불러오기" },
            { "Install", "설치" },
            { "Force regenerate", "강제 재생성" },
            { "Prepare", "준비" },
            { "Generate interop", "interop 생성" },
            { "Heartopia Directory", "Heartopia 디렉터리" },
            { "BepInEx source", "BepInEx 원본" },
            { "Storage folder", "저장 폴더" },
            { "Save Profile", "세이브 프로필" },
            { "Server", "서버" },
            { "Bugtopia build", "Bugtopia 빌드" },
            { "{0} uses {1}.", "{0}은(는) {1}을(를) 사용합니다." },
            { "The Unity.IL2CPP win-x64 archive — the zip as downloaded, or a folder already unpacked from it. ", "Unity.IL2CPP win-x64 압축 파일 — 받은 그대로의 zip, 또는 이미 풀어 둔 폴더. " },
            { "Needed only until Prepare.", "준비 전까지만 필요합니다." },
            { "The zip as downloaded, or a folder already unpacked from it: {0}. Not the Unity.Mono or NET.Framework edition. ", "받은 그대로의 zip, 또는 이미 풀어 둔 폴더: {0}. Unity.Mono 또는 NET.Framework 에디션이 아닙니다. " },
            { "GAME", "게임" },
            { "BEPINEX", "BEPINEX" },
            { "MOD", "모드" },
            { "INTEROP", "INTEROP" },
            { "Not installed", "설치되지 않음" },
            { "Not built", "생성되지 않음" },
            { "Expired", "만료됨" },
            { "Nothing installed yet.", "아직 설치된 것이 없습니다." },
            { "Installed: {0}", "설치됨: {0}" },
            { " (pinned - launches will not move past it)", " (고정됨 - 실행이 이 빌드를 넘기지 않습니다)" },
            { " - Launch updates it to {0}", " - 실행이 {0}(으)로 업데이트합니다" },
            { " - press Load versions to pick another.", " - 다른 빌드를 고르려면 버전 불러오기를 누르세요." },
            { "No active profile yet.", "아직 활성 프로필이 없습니다." },
            { "The game has not created its save folder yet.", "게임이 아직 세이브 폴더를 만들지 않았습니다." },
            { "Existing mod install", "기존 모드 설치" },
            { "Move and clean up", "옮기고 정리" },
            { "Remove and continue", "제거하고 계속" },
            { "Try again", "다시 시도" },
            { "Installing.", "설치 중." },
            { "Building. Several minutes; the game starts by itself when it is done.", "생성 중. 몇 분이 걸리며, 끝나면 게임이 스스로 시작됩니다." },
            { "Starting the game.", "게임을 시작하는 중." },
            { "Updating to {0}.", "{0}(으)로 업데이트하는 중." },
            { "TapTap is starting the game.", "TapTap이 게임을 시작하는 중." },
            { "Waiting for the game to start.", "게임이 시작되기를 기다리는 중." },
            { "Injecting into the game.", "게임에 주입하는 중." },
            { "Waiting for administrator rights.", "관리자 권한을 기다리는 중." },
            { "The game is already set up to load the mod.", "게임이 이미 모드를 불러오도록 설정되어 있습니다." },
            { "Another mod loader is installed in the game folder.", "게임 폴더에 다른 모드 로더가 설치되어 있습니다." },
            { "Move", "이동" },
            { "into", "대상" },
            { "The generated interop assemblies come with it, so nothing has to be rebuilt.", "생성된 interop 어셈블리가 함께 오므로 다시 만들 필요가 없습니다." },
            { "Delete from the game folder:", "게임 폴더에서 삭제:" },
            { "These are what start the old loader. While they are there it boots before this launcher can inject, and the mod cannot load twice.", "이 파일들이 이전 로더를 시작합니다. 남아 있는 동안 이 런처가 주입하기 전에 시작되며, 모드는 두 번 로드될 수 없습니다." },
            { "Remove MelonLoader from the game folder:", "게임 폴더에서 MelonLoader 제거:" },
            { "It boots before this launcher can inject, and nothing in it can be carried over. Any MelonLoader mods, and the settings under UserData, go with it.", "이 런처가 주입하기 전에 시작되며, 그 안의 내용은 가져올 수 없습니다. MelonLoader 모드와 UserData 설정도 함께 삭제됩니다." },
            { "A personal access token will get past this. It needs no scopes at all - it only raises the request limit - and it is kept in the launcher's settings file for next time.", "개인 액세스 토큰이면 통과할 수 있습니다. 권한이 전혀 필요 없고 - 요청 한도만 올리며 - 다음을 위해 런처 설정 파일에 저장됩니다." },
            { " Releases can also be downloaded by hand from ", " 릴리스는 다음에서 직접 받을 수도 있습니다: " },
            { "Another operation is still running.", "다른 작업이 아직 진행 중입니다." },
            { "Unknown command: {0}", "알 수 없는 명령: {0}" },
            { "Run Prepare first.", "먼저 준비를 실행하세요." },
            { "Generate the interop assemblies first.", "먼저 interop 어셈블리를 생성하세요." },
            { "The game's Unity version could not be determined.", "게임의 Unity 버전을 확인할 수 없습니다." },
            { "No Heartopia install found - Steam libraries, TapTap and the usual folders were checked. Point at it with Browse.", "Heartopia를 찾지 못했습니다 - Steam 라이브러리, TapTap, 일반 폴더를 확인했습니다. 찾아보기로 지정하세요." },
            { "Left the existing install alone. The game still loads the mod from it - start the game the way you have been, or press Launch again and accept the move.", "기존 설치를 그대로 두었습니다. 게임은 여전히 거기에서 모드를 불러옵니다 - 이전처럼 게임을 시작하거나, 실행을 다시 누르고 이동을 수락하세요." },
            { "{0} is still in the game folder and would boot BepInEx before the injection. Close the game and anything else holding that file, then try again.", "{0}이(가) 아직 게임 폴더에 있어 주입 전에 BepInEx를 시작합니다. 게임과 그 파일을 잡고 있는 다른 프로그램을 닫은 뒤 다시 시도하세요." },
            { "This build does not download anything. Fetch the BepInEx archive yourself and point the launcher at it:", "이 빌드는 아무것도 다운로드하지 않습니다. BepInEx 압축 파일을 직접 받아 런처가 가리키게 하세요:" },
            { "No release tagged {0}.", "태그 {0}인 릴리스가 없습니다." },
            { "No release of {0} has a plugin to install.", "{0}에 설치할 플러그인이 있는 릴리스가 없습니다." },
            { "Set {0} first.", "먼저 {0}을(를) 지정하세요." },
            { "the unpacked BepInEx folder", "압축을 푼 BepInEx 폴더" },
            { "the game folder", "게임 폴더" },
            { "Stopped waiting for the game.", "게임 대기를 중지했습니다." },
            { "The game never became ready: {0}.", "게임이 준비되지 않았습니다: {0}." },
            { "The injection as administrator failed - the lines above say why, and {0} keeps them.", "관리자 주입에 실패했습니다 - 위 줄이 이유를 말하며, {0}에도 남아 있습니다." },
            { "Generation failed.", "생성에 실패했습니다." },
            { " See ", " 다음을 보세요: " },
            { "BepInEx folder does not exist: {0}", "BepInEx 폴더가 없습니다: {0}" },
            { "No BepInEx.Unity.IL2CPP.dll under {0}. This must be the BepInEx-Unity.IL2CPP-win-x64 archive — the Unity.Mono and NET.Framework builds do not contain it.", "{0} 아래에 BepInEx.Unity.IL2CPP.dll이 없습니다. BepInEx-Unity.IL2CPP-win-x64 압축 파일이어야 합니다 — Unity.Mono 및 NET.Framework 빌드에는 들어 있지 않습니다." },
            { "No dotnet\\coreclr.dll beside {0}. It ships in the same archive as BepInEx and holds the runtime the bootstrap hosts; unpack the whole archive, not just the BepInEx folder.", "{0} 옆에 dotnet\\coreclr.dll이 없습니다. BepInEx와 같은 압축 파일에 들어 있으며 부트스트랩이 호스트하는 런타임입니다. BepInEx 폴더만이 아니라 압축 파일 전체를 푸세요." },
            { "{0} is not a BepInEx Unity.IL2CPP win-x64 archive ({1}).", "{0}은(는) BepInEx Unity.IL2CPP win-x64 압축 파일이 아닙니다 ({1})." },
            { "{0} is not a BepInEx Unity.IL2CPP win-x64 folder ({1}).", "{0}은(는) BepInEx Unity.IL2CPP win-x64 폴더가 아닙니다 ({1})." },
            { "{0} is not a readable zip archive.", "{0}은(는) 읽을 수 있는 zip 압축 파일이 아닙니다." },
            { "{0} is a BepInEx archive, not Unity base libraries.", "{0}은(는) BepInEx 압축 파일이며 Unity 기본 라이브러리가 아닙니다." },
            { "{0} is not a Unity base libraries zip.", "{0}은(는) Unity 기본 라이브러리 zip이 아닙니다." },
            { "No such archive: {0}", "압축 파일이 없습니다: {0}" },
            { "Missing payload file: {0}", "포함된 파일이 없습니다: {0}" },
            { "No such Unity base libraries zip: {0}", "Unity 기본 라이브러리 zip이 없습니다: {0}" },
            { "Game folder does not exist: {0}", "게임 폴더가 없습니다: {0}" },
            { "Several Unity players in {0}.", "{0}에 Unity 플레이어가 여러 개 있습니다." },
            { "No Unity player in {0} (expected <name>.exe beside <name>_Data).", "{0}에 Unity 플레이어가 없습니다(<name>_Data 옆에 <name>.exe가 있어야 합니다)." },
            { "GameAssembly.dll is missing — this is not an IL2CPP build.", "GameAssembly.dll이 없습니다 — IL2CPP 빌드가 아닙니다." },
            { "No such executable: {0}", "실행 파일이 없습니다: {0}" },
            { "The game process did not start.", "게임 프로세스가 시작되지 않았습니다." },
            { "Could not ask the game's client to start it - is it installed? Nothing answers {0}:// links ({1}). Start the game from the client and tick \"I start the game myself\" instead.", "게임 클라이언트에 시작을 요청하지 못했습니다 - 설치되어 있습니까? {0}:// 링크에 응답하는 것이 없습니다({1}). 클라이언트에서 게임을 시작하고 \"게임을 직접 실행합니다\"를 선택하세요." },
            { "The elevated helper did not start.", "권한 상승 도우미가 시작되지 않았습니다." },
            { "Administrator rights were refused. The game runs as administrator, and only a process with the same rights can load the mod into it.", "관리자 권한이 거부되었습니다. 게임이 관리자로 실행되며, 같은 권한의 프로세스만 모드를 넣을 수 있습니다." },
            { "Could not start the elevated helper: {0}", "권한 상승 도우미를 시작하지 못했습니다: {0}" },
            { "No such DLL: {0}", "DLL이 없습니다: {0}" },
            { "OpenProcess was denied. The game is running with higher privileges than this launcher - start both the same way.", "OpenProcess가 거부되었습니다. 게임이 이 런처보다 높은 권한으로 실행 중입니다 - 둘 다 같은 방식으로 시작하세요." },
            { "OpenProcess failed with error {0}.", "OpenProcess가 오류 {0}(으)로 실패했습니다." },
            { "VirtualAllocEx failed with error {0}.", "VirtualAllocEx가 오류 {0}(으)로 실패했습니다." },
            { "WriteProcessMemory failed with error {0}.", "WriteProcessMemory가 오류 {0}(으)로 실패했습니다." },
            { "Could not resolve LoadLibraryW.", "LoadLibraryW를 찾지 못했습니다." },
            { "CreateRemoteThread failed with error {0}.", "CreateRemoteThread가 오류 {0}(으)로 실패했습니다." },
            { "LoadLibraryW returned NULL in the target. The usual causes are a bitness mismatch or a missing dependency of the injected DLL.", "대상에서 LoadLibraryW가 NULL을 반환했습니다. 흔한 원인은 비트 수 불일치 또는 주입한 DLL의 의존성 누락입니다." },
            { "{0} returned HTTP {1}.", "{0}이(가) HTTP {1}을(를) 반환했습니다." },
            { "Download failed: {0}", "다운로드 실패: {0}" },
            { "Could not reach the GitHub API: {0}", "GitHub API에 연결하지 못했습니다: {0}" },
            { "GitHub answered {0}", "GitHub 응답 {0}" },
            { " - that token was not accepted.", " - 그 토큰이 받아들여지지 않았습니다." },
            { " - the rate limit for unauthenticated requests is 60 an hour; a token raises it to 5000.", " - 인증되지 않은 요청 한도는 시간당 60회이며, 토큰은 5000으로 올립니다." },
            { " - no such repository, or it is private and the token cannot see it.", " - 해당 저장소가 없거나, 비공개라서 토큰이 볼 수 없습니다." },
            { "Only https URLs are supported here: {0}", "여기서는 https URL만 지원합니다: {0}" },
            { "No host in {0}", "{0}에 호스트가 없습니다" },
            { "Missing runtime: {0} — run Prepare first.", "런타임이 없습니다: {0} — 먼저 준비를 실행하세요." },
            { "Missing generator: {0} — run Prepare first.", "생성기가 없습니다: {0} — 먼저 준비를 실행하세요." },
            { "coreclr_initialize failed: {0}", "coreclr_initialize 실패: {0}" },
            { "Profile name cannot be empty.", "프로필 이름은 비울 수 없습니다." },
            { "Invalid profile name.", "잘못된 프로필 이름입니다." },
            { "Profile name \"PC\" is reserved.", "프로필 이름 \"PC\"는 예약되어 있습니다." },
            { "Profile name contains invalid characters ( \\ / : * ? \" < > | ).", "프로필 이름에 잘못된 문자가 있습니다 ( \\ / : * ? \" < > | )." },
            { "Profile \"{0}\" is already the active profile.", "프로필 \"{0}\"은(는) 이미 활성 프로필입니다." },
            { "Profile \"{0}\" already exists.", "프로필 \"{0}\"이(가) 이미 있습니다." },
            { "No profile selected.", "선택된 프로필이 없습니다." },
            { "Profile directory not found: {0}", "프로필 디렉터리를 찾지 못했습니다: {0}" },
            { "Target profile not found: {0}", "대상 프로필을 찾지 못했습니다: {0}" },
            { "Cannot park active profile; folder already exists: {0}", "활성 프로필을 보관할 수 없습니다. 폴더가 이미 있습니다: {0}" },
            { "Failed to park current profile: {0}", "현재 프로필을 보관하지 못했습니다: {0}" },
            { "Failed to activate target profile: {0}", "대상 프로필을 활성화하지 못했습니다: {0}" },
            { "Could not open the registry key for the zone server.", "존 서버 레지스트리 키를 열지 못했습니다." },
            { "This build of the game has no server to choose.", "이 게임 빌드에는 고를 서버가 없습니다." },
            { "Profile folder not found: {0}", "프로필 폴더를 찾지 못했습니다: {0}" },
            { "Storage root is required.", "저장 루트가 필요합니다." },
            { "{0} available", "{0} 사용 가능" },
        };
    }
}
