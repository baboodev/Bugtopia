using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Reflection;

namespace Bugtopia.Launch
{
    /// <summary>A file the launcher carries and writes into the storage tree.</summary>
    public sealed class PayloadFile
    {
        public PayloadFile(string relativePath, Func<Stream> open, bool required = true)
        {
            RelativePath = relativePath;
            Open = open;
            Required = required;
        }

        /// <summary>Where it goes, relative to the storage root (e.g. <c>BepInEx\plugins\bugtopia.dll</c>).</summary>
        public string RelativePath { get; }

        public Func<Stream> Open { get; }

        /// <summary>A missing optional file is reported and skipped; a missing required one fails Prepare.</summary>
        public bool Required { get; }

        /// <summary>Reads a file the launcher embedded as a resource.</summary>
        public static PayloadFile FromResource(Assembly assembly, string resourceName, string relativePath,
                                               bool required = true)
        {
            return new PayloadFile(relativePath, () => assembly.GetManifestResourceStream(resourceName), required);
        }

        /// <summary>Reads a file from disk — how the tooling uses it before anything is embedded.</summary>
        public static PayloadFile FromDisk(string sourcePath, string relativePath, bool required = true)
        {
            return new PayloadFile(
                relativePath,
                () => File.Exists(sourcePath) ? File.OpenRead(sourcePath) : null,
                required);
        }
    }

    /// <summary>
    /// Lays the storage tree out from a user-supplied BepInEx archive plus the files the launcher
    /// carries. See docs/plans/2026-08-27-bepinex-injector.md section 5.1.
    /// </summary>
    public static class Payload
    {
        /// <summary>
        /// Checks that a folder the user picked really is an unpacked
        /// <c>BepInEx-Unity.IL2CPP-win-x64</c> archive, and says which file is missing when it is not.
        /// Unity.Mono and NET.* fail on the missing IL2CPP preloader; linux and macOS fail on the
        /// missing Windows CoreCLR; win-x86 has both files and is rejected by the PE machine of
        /// <c>dotnet\coreclr.dll</c>. A leftover Windows <c>coreclr.dll</c> next to
        /// <c>libcoreclr.so</c> or <c>libcoreclr.dylib</c> is a mixed tree and is rejected too.
        /// </summary>
        public static void ValidateSource(string sourceFolder, out string coreDir, out string runtimeDir)
        {
            if (string.IsNullOrWhiteSpace(sourceFolder) || !Directory.Exists(sourceFolder))
                throw new PayloadException("BepInEx folder does not exist: " + sourceFolder);

            string root = Path.GetFullPath(sourceFolder);

            // Accept both the archive root and the BepInEx folder inside it.
            coreDir = Path.Combine(root, "BepInEx", "core");
            if (!File.Exists(Path.Combine(coreDir, "BepInEx.Unity.IL2CPP.dll")))
                coreDir = Path.Combine(root, "core");

            if (!File.Exists(Path.Combine(coreDir, "BepInEx.Unity.IL2CPP.dll")))
            {
                throw new PayloadException(
                    "No BepInEx.Unity.IL2CPP.dll under " + root + ". This must be the " +
                    "BepInEx-Unity.IL2CPP-win-x64 archive — the Unity.Mono and NET.Framework builds " +
                    "do not contain it.");
            }

            // dotnet\ sits beside BepInEx\ in the archive; when the user picked the BepInEx folder
            // itself, it is one level up.
            runtimeDir = Path.Combine(root, "dotnet");
            if (!File.Exists(Path.Combine(runtimeDir, "coreclr.dll")))
            {
                DirectoryInfo parent = Directory.GetParent(root);
                if (parent != null)
                    runtimeDir = Path.Combine(parent.FullName, "dotnet");
            }

            if (!File.Exists(Path.Combine(runtimeDir, "coreclr.dll")))
            {
                throw new PayloadException(
                    "No dotnet\\coreclr.dll beside " + root + ". It ships in the same archive as " +
                    "BepInEx and holds the runtime the bootstrap hosts; unpack the whole archive, " +
                    "not just the BepInEx folder.");
            }

            string flavour = DescribeFolderRuntime(runtimeDir);
            if (flavour != Il2CppWinX64)
            {
                throw new PayloadException(
                    root + " is not a BepInEx Unity.IL2CPP win-x64 folder (" + flavour + ").");
            }
        }

        /// <summary>
        /// Opens a BepInEx zip and refuses anything that is not Unity.IL2CPP win-x64, before a
        /// single file is written. The managed <c>BepInEx.Unity.IL2CPP.dll</c> is i386 in every
        /// IL2CPP pack, so bitness is taken from <c>dotnet/coreclr.dll</c>.
        /// </summary>
        public static void ValidateArchive(string zipPath)
        {
            if (string.IsNullOrWhiteSpace(zipPath) || !File.Exists(zipPath))
                throw new PayloadException("No such archive: " + zipPath);

            ZipArchive zip;
            try
            {
                zip = ZipFile.OpenRead(zipPath);
            }
            catch (InvalidDataException)
            {
                throw new PayloadException(zipPath + " is not a readable zip archive.");
            }
            catch (IOException)
            {
                throw new PayloadException(zipPath + " is not a readable zip archive.");
            }

            using (zip)
            {
                string flavour = DescribeZipFlavour(zip);
                if (flavour != Il2CppWinX64)
                {
                    throw new PayloadException(
                        zipPath + " is not a BepInEx Unity.IL2CPP win-x64 archive (" + flavour + ").");
                }
            }
        }

        /// <summary>
        /// Unpacks a BepInEx archive, replacing whatever is in the target folder.
        ///
        /// Taking the zip rather than an unpacked folder is what lets the simple screen ask for the
        /// file exactly as it was downloaded: no unpacking step to explain, and no chance of
        /// pointing at the wrong level inside the result.
        /// </summary>
        public static void UnpackArchive(string zipPath, string targetFolder, Action<string> log = null)
        {
            log ??= delegate { };
            if (string.IsNullOrWhiteSpace(zipPath) || !File.Exists(zipPath))
                throw new PayloadException("No such archive: " + zipPath);

            ValidateArchive(zipPath);
            log("Unpacking " + zipPath);
            Directory.CreateDirectory(targetFolder);
            ZipFile.ExtractToDirectory(zipPath, targetFolder, overwriteFiles: true);
            log("Unpacked to " + targetFolder);
        }

        private const string Il2CppWinX64 = "Unity.IL2CPP win-x64";
        private const ushort ImageFileMachineI386 = 0x014C;
        private const ushort ImageFileMachineAmd64 = 0x8664;

        private static string DescribeZipFlavour(ZipArchive zip)
        {
            if (ZipHasFileName(zip, "BepInEx.Unity.Mono.dll"))
                return "Unity.Mono";
            if (ZipHasFileName(zip, "BepInEx.NET.CoreCLR.dll"))
                return "NET.CoreCLR";
            if (ZipHasFileName(zip, "BepInEx.NET.Framework.Launcher.exe"))
                return "NET.Framework";
            if (ZipHasFileName(zip, "libcoreclr.so"))
                return "Unity.IL2CPP linux";
            if (ZipHasFileName(zip, "libcoreclr.dylib"))
                return "Unity.IL2CPP macos";

            ZipArchiveEntry il2cpp = FindZipPath(zip, "BepInEx/core/BepInEx.Unity.IL2CPP.dll");
            ZipArchiveEntry coreclr = FindZipPath(zip, "dotnet/coreclr.dll");
            string flavour;
            if (il2cpp == null)
                flavour = "not Unity.IL2CPP";
            else if (coreclr == null)
                flavour = "not Unity.IL2CPP win-x64";
            else if (!TryReadZipPeMachine(coreclr, out ushort machine))
                flavour = "dotnet/coreclr.dll is not a Windows PE";
            else if (machine == ImageFileMachineI386)
                flavour = "Unity.IL2CPP win-x86";
            else if (machine != ImageFileMachineAmd64)
                flavour = "dotnet/coreclr.dll is not AMD64";
            else
                return Il2CppWinX64;

            if (ZipHasFileName(zip, "UnityEngine.CoreModule.dll"))
                return "Unity base libraries";
            return flavour;
        }

        private static string DescribeFolderRuntime(string runtimeDir)
        {
            if (File.Exists(Path.Combine(runtimeDir, "libcoreclr.so")))
                return "Unity.IL2CPP linux";
            if (File.Exists(Path.Combine(runtimeDir, "libcoreclr.dylib")))
                return "Unity.IL2CPP macos";

            string coreclr = Path.Combine(runtimeDir, "coreclr.dll");
            if (!TryReadFilePeMachine(coreclr, out ushort machine))
                return "dotnet\\coreclr.dll is not a Windows PE";
            if (machine == ImageFileMachineI386)
                return "Unity.IL2CPP win-x86";
            if (machine != ImageFileMachineAmd64)
                return "dotnet\\coreclr.dll is not AMD64";
            return Il2CppWinX64;
        }

        private static ZipArchiveEntry FindZipPath(ZipArchive zip, string relative)
        {
            string want = NormalizeZipName(relative);
            ZipArchiveEntry nested = null;
            foreach (ZipArchiveEntry entry in zip.Entries)
            {
                string name = NormalizeZipName(entry.FullName);
                if (name.EndsWith("/", StringComparison.Ordinal))
                    continue;
                if (string.Equals(name, want, StringComparison.OrdinalIgnoreCase))
                    return entry;
                if (nested == null && name.EndsWith("/" + want, StringComparison.OrdinalIgnoreCase))
                {
                    string prefix = name.Substring(0, name.Length - want.Length - 1);
                    if (prefix.IndexOf('/') < 0)
                        nested = entry;
                }
            }

            return nested;
        }

        private static bool ZipHasFileName(ZipArchive zip, string fileName)
        {
            foreach (ZipArchiveEntry entry in zip.Entries)
            {
                string name = NormalizeZipName(entry.FullName);
                int slash = name.LastIndexOf('/');
                string leaf = slash < 0 ? name : name.Substring(slash + 1);
                if (string.Equals(leaf, fileName, StringComparison.OrdinalIgnoreCase))
                    return true;
            }

            return false;
        }

        private static string NormalizeZipName(string name)
        {
            return (name ?? "").Replace('\\', '/').TrimStart('/');
        }

        private static bool TryReadZipPeMachine(ZipArchiveEntry entry, out ushort machine)
        {
            machine = 0;
            try
            {
                using Stream raw = entry.Open();
                using var copy = new MemoryStream();
                raw.CopyTo(copy);
                copy.Position = 0;
                return TryReadPeMachine(copy, out machine);
            }
            catch (IOException)
            {
                return false;
            }
            catch (InvalidDataException)
            {
                return false;
            }
        }

        private static bool TryReadFilePeMachine(string path, out ushort machine)
        {
            machine = 0;
            try
            {
                using FileStream stream = File.OpenRead(path);
                return TryReadPeMachine(stream, out machine);
            }
            catch (IOException)
            {
                return false;
            }
        }

        private static bool TryReadPeMachine(Stream stream, out ushort machine)
        {
            machine = 0;
            if (!stream.CanSeek || stream.Length < 64)
                return false;

            var header = new byte[64];
            if (stream.Read(header, 0, 64) < 64)
                return false;
            if (header[0] != 0x4D || header[1] != 0x5A)
                return false;

            int pe = BitConverter.ToInt32(header, 0x3C);
            if (pe < 0 || pe + 6 > stream.Length)
                return false;

            stream.Position = pe;
            var peHead = new byte[6];
            if (stream.Read(peHead, 0, 6) < 6)
                return false;
            if (peHead[0] != 0x50 || peHead[1] != 0x45 || peHead[2] != 0 || peHead[3] != 0)
                return false;

            machine = BitConverter.ToUInt16(peHead, 4);
            return true;
        }

        /// <summary>Reads the BepInEx build out of the archive, for the version stamp and the status line.</summary>
        public static string ReadBepInExVersion(string coreDir)
        {
            string dll = Path.Combine(coreDir, "BepInEx.Core.dll");
            if (!File.Exists(dll))
                return null;
            try
            {
                return System.Diagnostics.FileVersionInfo.GetVersionInfo(dll).ProductVersion;
            }
            catch (Exception)
            {
                return null;
            }
        }

        /// <summary>
        /// Copies <c>BepInEx\core</c> and <c>dotnet</c> into storage and writes the carried files.
        ///
        /// Both directories are copied rather than referenced in place: BepInEx will write its config,
        /// its logs, the plugin and 81 MB of interop next to <c>core</c>, and that must not land in
        /// whatever folder the user unpacked their download to. Copying <c>dotnet</c> too is not
        /// forced — only our own bootstrap reads it, by absolute path — but it makes the storage
        /// folder self-contained and the source folder disposable.
        /// </summary>
        public static void Prepare(string sourceFolder, StorageLayout storage,
                                   IEnumerable<PayloadFile> files, Action<string> log = null)
        {
            log ??= delegate { };
            ValidateSource(sourceFolder, out string coreDir, out string runtimeDir);

            foreach (string dir in new[]
                     {
                         storage.Root, storage.BepInExRoot, storage.Plugins, storage.Patchers,
                         storage.Config, storage.UnityLibs, storage.Bin
                     })
            {
                Directory.CreateDirectory(dir);
            }

            // An adopted install is its own source: its core and dotnet already sit where they are
            // being copied to, and File.Copy onto itself throws. Skipping is not a special case so
            // much as the honest answer to "copy this here".
            if (ExistingInstall.SamePath(coreDir, storage.Core))
            {
                log("  core: already in place");
            }
            else
            {
                log("Copying BepInEx core...");
                CopyDirectory(coreDir, storage.Core, log);
            }

            if (ExistingInstall.SamePath(runtimeDir, storage.Runtime))
            {
                log("  dotnet: already in place");
            }
            else
            {
                log("Copying the .NET runtime...");
                CopyDirectory(runtimeDir, storage.Runtime, log);
            }

            foreach (PayloadFile file in files ?? Array.Empty<PayloadFile>())
            {
                string target = Path.Combine(storage.Root, file.RelativePath);
                Directory.CreateDirectory(Path.GetDirectoryName(target));

                using Stream source = file.Open();
                if (source == null)
                {
                    if (file.Required)
                        throw new PayloadException("Missing payload file: " + file.RelativePath);
                    log("  skipped (not carried): " + file.RelativePath);
                    continue;
                }

                using FileStream destination = File.Create(target);
                source.CopyTo(destination);
                log("  " + file.RelativePath);
            }

            // The bootstrap prefers BUGTOPIA_STORAGE, which Play sets on the child process. This file
            // is the fallback that also makes a hand-driven injection work.
            File.WriteAllText(storage.InjectConfig, "storage=" + storage.Root + Environment.NewLine);

            ApplyLoggingDefaults(storage, log);

            log("Prepared: " + storage.Root);
        }

        /// <summary>
        /// Writes the carried files storage is missing, and - when <paramref name="replaceExisting"/>
        /// - replaces the ones that differ. Returns false when a file could not be written.
        ///
        /// <see cref="Prepare"/> writes them once, when the tree is laid out, and a prepared tree is
        /// never laid out again - so without this a newer launcher went on starting the bootstrap
        /// and the mod an older one had left. The caller replaces only when a different launcher ran
        /// here last (<see cref="StorageLayout.CarriedStamp"/>): replacing whatever differed on every
        /// launch also undid a mod DLL put in place by hand, every time. Once a launcher has run, what
        /// is installed is left alone, and a copy that no longer matches is logged as kept.
        ///
        /// A file the running game holds open cannot be replaced; that is logged and the installed
        /// copy is used, as with a failed mod update. The bytes go to a side file first and are moved
        /// over the old one, so a failed write never leaves half a DLL behind.
        /// </summary>
        public static bool RefreshCarried(StorageLayout storage, IEnumerable<PayloadFile> files,
                                          Action<string> log = null, bool replaceExisting = true)
        {
            log ??= delegate { };
            bool complete = true;

            foreach (PayloadFile file in files ?? Array.Empty<PayloadFile>())
            {
                string target = Path.Combine(storage.Root, file.RelativePath);
                string pending = target + ".new";

                try
                {
                    bool existed = File.Exists(target);
                    using (Stream carried = file.Open())
                    {
                        // Not carried by this build: the online one has no mod inside it.
                        if (carried == null || (existed && SameContent(carried, target)))
                            continue;
                    }

                    if (existed && !replaceExisting)
                    {
                        string kept = VersionOf(target);
                        log("  kept " + file.RelativePath + (kept != null ? " (" + kept + ")" : "") +
                            ": it differs from this launcher's copy, which already ran here - delete it " +
                            "to have that copy written again");
                        continue;
                    }

                    string before = existed ? VersionOf(target) : null;

                    Directory.CreateDirectory(Path.GetDirectoryName(target));
                    using (Stream source = file.Open())
                    using (FileStream destination = File.Create(pending))
                    {
                        source.CopyTo(destination);
                    }
                    File.Move(pending, target, overwrite: true);

                    string after = VersionOf(target);
                    log("  " + (existed ? "replaced " : "written ") + file.RelativePath +
                        (before != null && after != null ? ": " + before + " -> " + after
                         : after != null ? ": " + after
                         : ""));
                }
                catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
                {
                    TryDelete(pending);
                    complete = false;
                    log("  could not update " + file.RelativePath + " (" + ex.Message +
                        ") - the installed copy stays");
                }
            }
            return complete;
        }

        /// <summary>
        /// The version a PE file declares - product version first, since that carries the commit -
        /// or null when there is no file or it declares none.
        /// </summary>
        public static string VersionOf(string path)
        {
            try
            {
                if (!File.Exists(path))
                    return null;

                var info = System.Diagnostics.FileVersionInfo.GetVersionInfo(path);
                string version = !string.IsNullOrWhiteSpace(info.ProductVersion) ? info.ProductVersion : info.FileVersion;
                return string.IsNullOrWhiteSpace(version) ? null : version.Trim();
            }
            catch (Exception)
            {
                return null;
            }
        }

        private static bool SameContent(Stream carried, string path)
        {
            using FileStream installed = File.OpenRead(path);
            if (carried.CanSeek && carried.Length != installed.Length)
                return false;

            var a = new byte[81920];
            var b = new byte[81920];
            while (true)
            {
                int readA = carried.ReadAtLeast(a, a.Length, throwOnEndOfStream: false);
                int readB = installed.ReadAtLeast(b, b.Length, throwOnEndOfStream: false);
                if (readA != readB)
                    return false;
                if (readA == 0)
                    return true;
                if (!a.AsSpan(0, readA).SequenceEqual(b.AsSpan(0, readB)))
                    return false;
            }
        }

        private static void TryDelete(string path)
        {
            try
            {
                if (File.Exists(path))
                    File.Delete(path);
            }
            catch (Exception)
            {
            }
        }

        /// <summary>
        /// Copies a directory's files, skipping the XML documentation that ships beside BepInEx's
        /// assemblies — nothing reads it at runtime and it is four files of pure noise in the tree.
        /// </summary>
        private static void CopyDirectory(string source, string destination, Action<string> log)
        {
            Directory.CreateDirectory(destination);
            int copied = 0, skipped = 0;

            foreach (string file in Directory.EnumerateFiles(source))
            {
                if (string.Equals(Path.GetExtension(file), ".xml", StringComparison.OrdinalIgnoreCase))
                {
                    skipped++;
                    continue;
                }

                File.Copy(file, Path.Combine(destination, Path.GetFileName(file)), overwrite: true);
                copied++;
            }

            foreach (string dir in Directory.EnumerateDirectories(source))
                CopyDirectory(dir, Path.Combine(destination, Path.GetFileName(dir)), log);

            log($"  {Path.GetFileName(destination)}: {copied} files" +
                (skipped > 0 ? $" ({skipped} XML docs skipped)" : ""));
        }

        /// <summary>
        /// Settings a fresh BepInEx.cfg gets wrong for this mod, written during Prepare.
        ///
        /// <c>UnityLogListening</c> is the one that matters. Left at its default, the chainloader
        /// installs a Unity log handler before any plugin loads, and that pulls in Il2CppInterop's
        /// delegate support — which applies the ClassInjector hooks the mod's own HookTrim exists to
        /// suppress. Measured: with it on, HookTrim reports "TOO LATE" and 5 of 5 hooks install; with
        /// it off, it suppresses 2 and only 3 install. The console is off because this launcher has
        /// its own log pane and a stray console window is noise.
        /// </summary>
        private static readonly (string Section, string Key, string Value)[] LoggingDefaults =
        {
            ("Logging", "UnityLogListening", "false"),
            ("Logging.Console", "Enabled", "false"),
            ("Logging.Disk", "WriteUnityLog", "false"),
        };

        /// <summary>
        /// Applies <see cref="LoggingDefaults"/> to BepInEx.cfg, in place and without disturbing
        /// anything else. BepInEx keeps values for entries it has not bound yet, so writing these
        /// before its first run is enough — and editing rather than replacing means a config the user
        /// has since tuned keeps every other choice they made.
        /// </summary>
        public static void ApplyLoggingDefaults(StorageLayout storage, Action<string> log = null)
        {
            log ??= delegate { };
            string path = Path.Combine(storage.Config, "BepInEx.cfg");
            Directory.CreateDirectory(storage.Config);

            List<string> lines = File.Exists(path)
                ? new List<string>(File.ReadAllLines(path))
                : new List<string>();

            foreach ((string section, string key, string value) in LoggingDefaults)
            {
                if (SetIniValue(lines, section, key, value))
                    log($"  BepInEx.cfg [{section}] {key} = {value}");
            }

            File.WriteAllLines(path, lines);
        }

        /// <summary>Sets one key inside one section, adding either if missing. True when it changed.</summary>
        private static bool SetIniValue(List<string> lines, string section, string key, string value)
        {
            string header = "[" + section + "]";
            int sectionStart = -1;

            for (int i = 0; i < lines.Count; i++)
            {
                if (string.Equals(lines[i].Trim(), header, StringComparison.OrdinalIgnoreCase))
                {
                    sectionStart = i;
                    break;
                }
            }

            if (sectionStart < 0)
            {
                if (lines.Count > 0 && lines[lines.Count - 1].Trim().Length > 0)
                    lines.Add("");
                lines.Add(header);
                lines.Add(key + " = " + value);
                return true;
            }

            for (int i = sectionStart + 1; i < lines.Count; i++)
            {
                string line = lines[i];
                if (line.TrimStart().StartsWith("[", StringComparison.Ordinal))
                    break;

                int equals = line.IndexOf('=');
                if (equals < 0 || line.TrimStart().StartsWith("#", StringComparison.Ordinal))
                    continue;

                if (!string.Equals(line.Substring(0, equals).Trim(), key, StringComparison.OrdinalIgnoreCase))
                    continue;

                string current = line.Substring(equals + 1).Trim();
                if (string.Equals(current, value, StringComparison.OrdinalIgnoreCase))
                    return false;

                lines[i] = key + " = " + value;
                return true;
            }

            // Section exists, key does not: put it directly under the header.
            lines.Insert(sectionStart + 1, key + " = " + value);
            return true;
        }

        /// <summary>File name BepInEx expects in <c>unity-libs</c> for one Unity player version.</summary>
        public static string UnityLibsArchiveName(string unityVersion) =>
            string.IsNullOrWhiteSpace(unityVersion) ? null : unityVersion + ".zip";

        /// <summary>
        /// True when <see cref="ValidateUnityLibsZip"/> would accept the file: a readable zip that
        /// contains <c>UnityEngine.CoreModule.dll</c> and is not a BepInEx pack.
        /// </summary>
        public static bool IsValidUnityLibsZip(string zipPath)
        {
            try
            {
                ValidateUnityLibsZip(zipPath);
                return true;
            }
            catch (PayloadException)
            {
                return false;
            }
            catch (IOException)
            {
                return false;
            }
            catch (InvalidDataException)
            {
                return false;
            }
        }

        /// <summary>
        /// Refuses a zip that is not Unity base libraries. A BepInEx pack, a logs zip, and any
        /// archive without <c>UnityEngine.CoreModule.dll</c> fail here; the source file name is
        /// not required to be <c>{unityVersion}.zip</c>.
        /// </summary>
        public static void ValidateUnityLibsZip(string zipPath)
        {
            if (string.IsNullOrWhiteSpace(zipPath) || !File.Exists(zipPath))
                throw new PayloadException("No such Unity base libraries zip: " + zipPath);

            ZipArchive zip;
            try
            {
                zip = ZipFile.OpenRead(zipPath);
            }
            catch (InvalidDataException)
            {
                throw new PayloadException(zipPath + " is not a readable zip archive.");
            }
            catch (IOException)
            {
                throw new PayloadException(zipPath + " is not a readable zip archive.");
            }

            using (zip)
            {
                string flavour = DescribeZipFlavour(zip);
                if (flavour == Il2CppWinX64 || ZipHasFileName(zip, "BepInEx.Unity.IL2CPP.dll"))
                {
                    throw new PayloadException(
                        zipPath + " is a BepInEx archive, not Unity base libraries.");
                }

                if (!ZipHasFileName(zip, "UnityEngine.CoreModule.dll"))
                {
                    throw new PayloadException(zipPath + " is not a Unity base libraries zip.");
                }
            }
        }

        /// <summary>Deletes a partial or corrupt <c>{version}.zip</c> so recover or install can retry.</summary>
        public static void RemoveInvalidUnityLibsZip(StorageLayout storage, string unityVersion)
        {
            string name = UnityLibsArchiveName(unityVersion);
            if (name == null)
                return;

            string target = Path.Combine(storage.UnityLibs, name);
            if (!File.Exists(target) || IsValidUnityLibsZip(target))
                return;

            try
            {
                File.Delete(target);
            }
            catch (IOException)
            {
            }
            catch (UnauthorizedAccessException)
            {
            }
        }

        /// <summary>
        /// Puts a user-downloaded Unity base-libraries zip where BepInEx will find it. The destination
        /// is always <c>{unityVersion}.zip</c> — BepInEx matches <see cref="Path.GetFileName"/> of the
        /// resolved download URL, not the zip's original name on disk.
        /// </summary>
        public static void InstallUnityLibs(string zipPath, StorageLayout storage, string unityVersion, Action<string> log = null)
        {
            log ??= delegate { };
            if (string.IsNullOrWhiteSpace(zipPath))
                return;

            ValidateUnityLibsZip(zipPath);

            string name = UnityLibsArchiveName(unityVersion)
                          ?? throw new PayloadException("Unity version is required to install base libraries.");

            Directory.CreateDirectory(storage.UnityLibs);
            string target = Path.Combine(storage.UnityLibs, name);
            File.Copy(zipPath, target, overwrite: true);
            log("Unity base libraries: " + target);
        }

#if !BUGTOPIA_ONLINE
        /// <summary>
        /// Points BepInEx at the local zip only so a missing file fails immediately instead of waiting
        /// on the default hosted URL. Online builds leave the default <c>UnityBaseLibrariesSource</c>.
        /// </summary>
        public static void ApplyOfflineUnityLibsSource(StorageLayout storage, string unityVersion, Action<string> log = null)
        {
            log ??= delegate { };
            string name = UnityLibsArchiveName(unityVersion);
            if (name == null)
                return;

            string path = Path.Combine(storage.Config, "BepInEx.cfg");
            Directory.CreateDirectory(storage.Config);

            List<string> lines = File.Exists(path)
                ? new List<string>(File.ReadAllLines(path))
                : new List<string>();

            if (SetIniValue(lines, "IL2CPP", "UnityBaseLibrariesSource", name))
            {
                File.WriteAllLines(path, lines);
                log($"  BepInEx.cfg [IL2CPP] UnityBaseLibrariesSource = {name}");
            }
        }
#endif
    }

    public sealed class PayloadException : Exception
    {
        public PayloadException(string message) : base(message) { }
    }
}
