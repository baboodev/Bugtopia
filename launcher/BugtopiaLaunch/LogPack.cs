using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Text;

namespace Bugtopia.Launch
{
    /// <summary>
    /// Packs every launcher, loader and mod log into one zip a user can send on.
    /// Crash dumps stay out: they are large, and a support zip of logs should stay small
    /// enough to attach. Files that another process still holds open are copied with
    /// shared read, so a running game does not empty the archive.
    /// </summary>
    public static class LogPack
    {
        public const string DefaultFileName = "bugtopia_logs.zip";
        private const int ArchiveKeep = 100;

        /// <summary>
        /// Writes <paramref name="zipPath"/>. Returns how many files went in.
        /// Missing paths are listed in <c>manifest.txt</c> and skipped.
        /// </summary>
        public static int Write(string zipPath, string storageRoot, IEnumerable<string> gameFolders, Action<string> log)
        {
            if (string.IsNullOrWhiteSpace(zipPath))
                throw new ArgumentException("Zip path is required.", nameof(zipPath));

            string dest = Path.GetFullPath(zipPath);
            string destDir = Path.GetDirectoryName(dest);
            if (!string.IsNullOrEmpty(destDir))
                Directory.CreateDirectory(destDir);

            var collected = new List<string>();
            var missing = new List<string>();
            var skipped = new List<string>();
            var entries = new List<(string Source, string Entry)>();
            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            void WantFile(string source, string entry)
            {
                if (string.IsNullOrWhiteSpace(source))
                    return;
                string full;
                try { full = Path.GetFullPath(source); }
                catch (Exception)
                {
                    missing.Add(source);
                    return;
                }

                if (string.Equals(full, dest, StringComparison.OrdinalIgnoreCase))
                    return;
                if (!File.Exists(full))
                {
                    missing.Add(full);
                    return;
                }
                if (!seen.Add(full))
                    return;
                entries.Add((full, entry.Replace('\\', '/')));
            }

            void WantNewestIn(string folder, string entryPrefix, int keep)
            {
                if (string.IsNullOrWhiteSpace(folder) || !Directory.Exists(folder))
                {
                    if (!string.IsNullOrWhiteSpace(folder))
                        missing.Add(folder);
                    return;
                }

                FileInfo[] files;
                try { files = new DirectoryInfo(folder).GetFiles(); }
                catch (Exception ex)
                {
                    skipped.Add(folder + " (" + ex.Message + ")");
                    return;
                }

                Array.Sort(files, CompareNewestFirst);
                int taken = 0;
                foreach (FileInfo file in files)
                {
                    if (IsDump(file.FullName))
                        continue;
                    if (taken >= keep)
                        break;
                    WantFile(file.FullName, entryPrefix + "/" + file.Name);
                    taken++;
                }
            }

            void WantLogsIn(string folder, string entryPrefix, bool recurse, bool logsOnly = true)
            {
                if (string.IsNullOrWhiteSpace(folder) || !Directory.Exists(folder))
                {
                    if (!string.IsNullOrWhiteSpace(folder))
                        missing.Add(folder);
                    return;
                }

                SearchOption depth = recurse ? SearchOption.AllDirectories : SearchOption.TopDirectoryOnly;
                string[] files;
                try { files = Directory.GetFiles(folder, "*", depth); }
                catch (Exception ex)
                {
                    skipped.Add(folder + " (" + ex.Message + ")");
                    return;
                }

                foreach (string file in files)
                {
                    if (IsDump(file))
                        continue;
                    if (logsOnly && !IsLogName(file))
                        continue;

                    string relative = Path.GetRelativePath(folder, file);
                    WantFile(file, entryPrefix + "/" + relative.Replace('\\', '/'));
                }
            }

            WantFile(KnownPaths.LauncherLogFile, "launcher/launcher.log");

            string data = KnownPaths.BugtopiaData;
            string logsDir = Path.Combine(data, "Logs");
            WantLogsIn(logsDir, "mod/Logs", recurse: false, logsOnly: false);
            WantNewestIn(Path.Combine(logsDir, "archive"), "mod/Logs/archive", ArchiveKeep);

            string globalRoot = string.IsNullOrWhiteSpace(storageRoot) ? KnownPaths.DefaultStorage : storageRoot;
            WantTree(globalRoot, "runtime");
            string cnRoot = StorageLayout.RootFor(
                globalRoot, new GameInstall(globalRoot, GameEdition.TapTapCn, GameInstall.CnProduct));
            if (!SamePath(cnRoot, globalRoot))
                WantTree(cnRoot, "runtime-cn");

            void WantTree(string root, string tree)
            {
                if (string.IsNullOrWhiteSpace(root) || !Directory.Exists(root))
                {
                    if (!string.IsNullOrWhiteSpace(root))
                        missing.Add(root);
                    return;
                }

                WantLogsIn(Path.Combine(root, "bin"), tree + "/bin", recurse: false);
                WantLogsIn(Path.Combine(root, "BepInEx"), tree + "/BepInEx", recurse: false);
            }

            WantFile(Path.Combine(KnownPaths.LocalLow, "xd", GameInstall.GlobalProduct, "Player.log"),
                     "unity/Heartopia/Player.log");
            WantFile(Path.Combine(KnownPaths.LocalLow, "xd", GameInstall.GlobalProduct, "Player-prev.log"),
                     "unity/Heartopia/Player-prev.log");
            WantFile(Path.Combine(KnownPaths.LocalLow, "xd", GameInstall.CnProduct, "Player.log"),
                     "unity/心动小镇/Player.log");
            WantFile(Path.Combine(KnownPaths.LocalLow, "xd", GameInstall.CnProduct, "Player-prev.log"),
                     "unity/心动小镇/Player-prev.log");

            if (gameFolders != null)
            {
                int index = 0;
                var used = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                foreach (string game in gameFolders)
                {
                    if (string.IsNullOrWhiteSpace(game))
                        continue;
                    index++;
                    string label = GameLabel(game, index, used);
                    WantLogsIn(Path.Combine(game, "BepInEx"), "game/" + label + "/BepInEx", recurse: false);
                }
            }

            string temp = dest + ".tmp";
            try
            {
                if (File.Exists(temp))
                    File.Delete(temp);

                using (var zip = ZipFile.Open(temp, ZipArchiveMode.Create))
                {
                    foreach (var item in entries)
                    {
                        try
                        {
                            AddFile(zip, item.Source, item.Entry);
                            collected.Add(item.Entry + "  <=  " + item.Source);
                        }
                        catch (Exception ex)
                        {
                            skipped.Add(item.Source + " (" + ex.Message + ")");
                        }
                    }

                    WriteManifest(zip, collected, missing, skipped);
                }

                if (File.Exists(dest))
                    File.Delete(dest);
                File.Move(temp, dest);
            }
            catch
            {
                try { if (File.Exists(temp)) File.Delete(temp); } catch (IOException) { }
                throw;
            }

            log?.Invoke("Packed " + collected.Count + " log file" + (collected.Count == 1 ? "" : "s") +
                        " into " + dest + ".");
            if (skipped.Count > 0)
                log?.Invoke(skipped.Count + " file" + (skipped.Count == 1 ? "" : "s") + " could not be read; see manifest.txt.");
            return collected.Count;
        }

        private static void AddFile(ZipArchive zip, string source, string entryName)
        {
            ZipArchiveEntry entry = zip.CreateEntry(entryName, CompressionLevel.SmallestSize);
            using Stream output = entry.Open();
            using var input = new FileStream(source, FileMode.Open, FileAccess.Read,
                                             FileShare.ReadWrite | FileShare.Delete);
            input.CopyTo(output);
        }

        private static void WriteManifest(ZipArchive zip, List<string> collected, List<string> missing, List<string> skipped)
        {
            var text = new StringBuilder();
            text.AppendLine("Bugtopia log pack");
            text.AppendLine("Written: " + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
            text.AppendLine();
            text.AppendLine("Collected (" + collected.Count + "):");
            foreach (string line in collected)
                text.AppendLine("  " + line);
            text.AppendLine();
            text.AppendLine("Missing (" + missing.Count + "):");
            foreach (string line in missing)
                text.AppendLine("  " + line);
            text.AppendLine();
            text.AppendLine("Skipped (" + skipped.Count + "):");
            foreach (string line in skipped)
                text.AppendLine("  " + line);

            ZipArchiveEntry entry = zip.CreateEntry("manifest.txt", CompressionLevel.SmallestSize);
            using var writer = new StreamWriter(entry.Open(), new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
            writer.Write(text.ToString());
        }

        private static int CompareNewestFirst(FileInfo a, FileInfo b)
        {
            int byTime = b.LastWriteTimeUtc.CompareTo(a.LastWriteTimeUtc);
            if (byTime != 0)
                return byTime;
            return string.Compare(b.Name, a.Name, StringComparison.OrdinalIgnoreCase);
        }

        private static bool IsDump(string path) =>
            Path.GetExtension(path).Equals(".dmp", StringComparison.OrdinalIgnoreCase);

        private static bool IsLogName(string path)
        {
            string name = Path.GetFileName(path);
            return name.EndsWith(".log", StringComparison.OrdinalIgnoreCase);
        }

        private static bool SamePath(string a, string b)
        {
            if (string.IsNullOrWhiteSpace(a) || string.IsNullOrWhiteSpace(b))
                return false;
            try
            {
                return string.Equals(Path.GetFullPath(a), Path.GetFullPath(b), StringComparison.OrdinalIgnoreCase);
            }
            catch (Exception)
            {
                return string.Equals(a, b, StringComparison.OrdinalIgnoreCase);
            }
        }

        private static string GameLabel(string folder, int index, HashSet<string> used)
        {
            string name;
            try { name = Path.GetFileName(Path.GetFullPath(folder).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar)); }
            catch (Exception) { name = null; }
            if (string.IsNullOrWhiteSpace(name))
                name = "game" + index;

            string label = name;
            int n = 2;
            while (!used.Add(label))
            {
                label = name + "-" + n;
                n++;
            }
            return label;
        }
    }
}
