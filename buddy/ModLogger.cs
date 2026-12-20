using System;
using System.Collections.Generic;
using System.IO;

// Log front. BepInExPlugin.Load installs BepInExLogAdapter as the sink.
public static class ModLogger
{
    private static Action<string> _msg;
    private static Action<string> _warn;

    public static void SetSinks(Action<string> msg, Action<string> warn)
    {
        _msg = msg;
        _warn = warn;
    }

    public static void Msg(string message)
    {
        _msg?.Invoke(message);
        RingAdd("INFO", message);
    }

    public static void Warning(string message)
    {
        _warn?.Invoke(message);
        RingAdd("WARN", message);
    }

    // Session log ring, for the bridge's log.tail.
    //
    // Reading the loader's own log FILE would mean racing the StreamWriter that is still appending
    // to it, from a different thread, with no shared lock. A ring the log front owns is race-free
    // and gives the agent the mod's lines only — not BepInEx's whole console.
    //
    // Allocated when the plugin host installs. 4096 lines is about five minutes of a chatty run
    // and costs well under a megabyte of strings. Each line has a monotonic seq so a caller can
    // poll with `since` and not miss the gap when the ring wraps.
    private const int RingCapacity = 4096;
    private static readonly object RingLock = new object();
    private static string[] _ring;
    private static long[] _ringSeq;
    private static int _ringNext;
    private static int _ringCount;
    private static long _ringHigh;

    internal readonly struct RingEntry
    {
        internal readonly long Seq;
        internal readonly string Text;

        internal RingEntry(long seq, string text)
        {
            this.Seq = seq;
            this.Text = text;
        }
    }

    internal static bool RingEnabled { get; private set; }

    internal static void EnableRing()
    {
        lock (RingLock)
        {
            if (_ring == null)
            {
                _ring = new string[RingCapacity];
                _ringSeq = new long[RingCapacity];
            }

            RingEnabled = true;
        }
    }

    private static void RingAdd(string level, string message)
    {
        if (!RingEnabled)
        {
            return;
        }

        try
        {
            string line = DateTime.Now.ToString("HH:mm:ss") + " [" + level + "] " + message;
            lock (RingLock)
            {
                if (_ring == null)
                {
                    return;
                }

                _ringHigh++;
                _ring[_ringNext] = line;
                _ringSeq[_ringNext] = _ringHigh;
                _ringNext = (_ringNext + 1) % _ring.Length;
                if (_ringCount < _ring.Length)
                {
                    _ringCount++;
                }
            }
        }
        catch
        {
            // A logging path must never throw into its caller.
        }
    }

    // Oldest-to-newest. `since` <= 0 keeps the previous "last max lines" behaviour. Otherwise only
    // lines with a greater seq are returned, still capped at max. `next` is the high-water seq,
    // including lines the filter dropped, so the caller's cursor does not stall on a filter.
    internal static RingEntry[] RingSnapshot(int max, string filter, long since, out long next)
    {
        List<RingEntry> matched = new List<RingEntry>(Math.Min(max, RingCapacity));
        lock (RingLock)
        {
            next = _ringHigh;
            if (_ring == null || _ringCount == 0)
            {
                return Array.Empty<RingEntry>();
            }

            int start = (_ringNext - _ringCount + _ring.Length) % _ring.Length;
            for (int i = 0; i < _ringCount; i++)
            {
                int slot = (start + i) % _ring.Length;
                string line = _ring[slot];
                if (line == null)
                {
                    continue;
                }

                long seq = _ringSeq[slot];
                if (since > 0 && seq <= since)
                {
                    continue;
                }

                if (!string.IsNullOrEmpty(filter)
                    && line.IndexOf(filter, StringComparison.OrdinalIgnoreCase) < 0)
                {
                    continue;
                }

                matched.Add(new RingEntry(seq, line));
            }
        }

        if (matched.Count <= max)
        {
            return matched.ToArray();
        }

        if (since > 0)
        {
            // A lagging caller gets the oldest page, and the cursor stops there so the rest is
            // still waiting. The unpaged path below keeps "last max" for callers that omit since.
            RingEntry[] head = matched.GetRange(0, max).ToArray();
            next = head[head.Length - 1].Seq;
            return head;
        }

        return matched.GetRange(matched.Count - max, max).ToArray();
    }
}

// BepInEx-backed sink; also mirrors to Logs/bugtopia.log under the mod's LocalLow root.
internal static class BepInExLogAdapter
{
    private static BepInEx.Logging.ManualLogSource _log;
    private static StreamWriter _fileLog;

    public static void Install(BepInEx.Logging.ManualLogSource log)
    {
        _log = log;
        try
        {
            // Was BaseDirectory\UserData — the GAME folder. That was always a write into a
            // Steam-managed directory, and it is doubly wrong now that the loader lives outside the
            // game folder: the log ended up nowhere near BepInEx's own. HelperPaths puts it beside
            // Config.xml and the crash breadcrumbs, and creates the folder itself.
            string path = Path.Combine(HeartopiaMod.HelperPaths.GetDirectory("Logs"), "bugtopia.log");
            string rotation = RotatePreviousLog(path);
            string prune = PruneArchive();
            _fileLog = new StreamWriter(path, append: true) { AutoFlush = true };
            _fileLog.WriteLine($"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] === session start {HeartopiaMod.ModBuildVersion.Display} ===");
            if (rotation != null)
            {
                _fileLog.WriteLine($"[{DateTime.Now:HH:mm:ss}] [INFO] [Log] {rotation}");
            }
            if (prune != null)
            {
                _fileLog.WriteLine($"[{DateTime.Now:HH:mm:ss}] [INFO] [Log] {prune}");
            }
        }
        catch (Exception ex)
        {
            _log?.LogWarning("Could not open Logs/bugtopia.log: " + ex.Message);
        }

        ModLogger.SetSinks(Msg, Warning);
    }

    // One log file per game launch. The previous session's bugtopia.log is MOVED into
    // Logs\archive\ under the time it was last written to (i.e. when that session ended).
    // The folder keeps the 100 newest files; older ones are deleted after rotation.
    //
    // Why per-launch and not per-size: the single appended file had reached 170 MB across 24 days,
    // which made "what did this session do" an offset hunt through session-start markers. A file
    // per launch answers that by its name.
    //
    // The current session always keeps the plain `bugtopia.log` name, so every doc, tool and
    // crash-report path that points at it stays correct.
    //
    // A rotation failure is NOT fatal: the file stays where it is and the session appends to it,
    // exactly like before. Losing a log to a locked file would be far worse than a long one.
    private static string RotatePreviousLog(string path)
    {
        try
        {
            FileInfo previous = new FileInfo(path);
            if (!previous.Exists || previous.Length == 0L)
            {
                return null;
            }

            string archiveDir = HeartopiaMod.HelperPaths.GetDirectory("Logs", "archive");
            string stamp = previous.LastWriteTime.ToString("yyyyMMdd-HHmmss");
            string target = Path.Combine(archiveDir, "bugtopia-" + stamp + ".log");
            // Two launches inside one second, or a restored backup, must not silently overwrite.
            for (int i = 2; i < 1000 && File.Exists(target); i++)
            {
                target = Path.Combine(archiveDir, "bugtopia-" + stamp + "-" + i + ".log");
            }

            if (File.Exists(target))
            {
                return "previous log NOT rotated (archive name collision) — appending instead";
            }

            long kb = previous.Length / 1024L;
            File.Move(path, target);
            return "previous session log rotated -> Logs\\archive\\" + Path.GetFileName(target)
                + " (" + kb + " KB)";
        }
        catch (Exception ex)
        {
            return "previous log NOT rotated (" + ex.Message + ") — appending instead";
        }
    }

    // Keep the 100 newest archive logs. A locked or undeletable file is left in place; the next
    // launch tries again. Failure here must not stop the session from opening its own log.
    private const int ArchiveKeep = 100;

    private static string PruneArchive()
    {
        try
        {
            string archiveDir = HeartopiaMod.HelperPaths.GetDirectory("Logs", "archive");
            if (!Directory.Exists(archiveDir))
            {
                return null;
            }

            FileInfo[] files = new DirectoryInfo(archiveDir).GetFiles();
            if (files.Length <= ArchiveKeep)
            {
                return null;
            }

            Array.Sort(files, CompareArchiveNewestFirst);
            int deleted = 0;
            int failed = 0;
            for (int i = ArchiveKeep; i < files.Length; i++)
            {
                try
                {
                    files[i].Delete();
                    deleted++;
                }
                catch
                {
                    failed++;
                }
            }

            if (deleted == 0 && failed == 0)
            {
                return null;
            }

            string line = "archive pruned to " + ArchiveKeep + " newest, deleted " + deleted;
            if (failed > 0)
            {
                line += ", " + failed + " could not be deleted";
            }
            return line;
        }
        catch (Exception ex)
        {
            return "archive prune failed (" + ex.Message + ")";
        }
    }

    private static int CompareArchiveNewestFirst(FileInfo a, FileInfo b)
    {
        int byTime = b.LastWriteTimeUtc.CompareTo(a.LastWriteTimeUtc);
        if (byTime != 0)
        {
            return byTime;
        }
        return string.Compare(b.Name, a.Name, StringComparison.OrdinalIgnoreCase);
    }

    private static void WriteFile(string level, string message)
    {
        try
        {
            _fileLog?.WriteLine($"[{DateTime.Now:HH:mm:ss}] [{level}] {message}");
        }
        catch
        {
        }
    }

    private static void Msg(string message)
    {
        _log?.LogInfo(message);
        WriteFile("INFO", message);
    }

    private static void Warning(string message)
    {
        _log?.LogWarning(message);
        WriteFile("WARN", message);
    }
}

// Circuit breaker for per-frame feature ticks. A tick that throws repeatedly goes into a
// cooldown instead of hammering (and log-spamming) every frame; after several cooldown cycles
// in a row it is disabled for the session. One successful tick resets the whole state.
// Usage (no allocations on the hot path):
//   if (breaker.ShouldRun(now)) {
//       try { Tick(); breaker.Success(); }
//       catch (Exception ex) { breaker.Failure("Name", ex, now); }
//   }
public struct FeatureBreakerState
{
    private const int FailuresPerCooldown = 5;
    private const float CooldownSeconds = 30f;
    private const int CooldownCyclesUntilDisable = 5;

    private int consecutiveFailures;
    private int cooldownCycles;
    private float retryAt;
    private bool disabled;

    public bool ShouldRun(float now) => !disabled && now >= retryAt;

    public void Success()
    {
        consecutiveFailures = 0;
        cooldownCycles = 0;
    }

    public void Failure(string name, System.Exception ex, float now)
    {
        consecutiveFailures++;
        if (consecutiveFailures == 1)
        {
            ModLogger.Msg("[" + name + "] tick exception: " + ex.Message);
        }
        if (consecutiveFailures < FailuresPerCooldown)
        {
            return;
        }

        consecutiveFailures = 0;
        cooldownCycles++;
        if (cooldownCycles >= CooldownCyclesUntilDisable)
        {
            disabled = true;
            ModLogger.Warning("[" + name + "] disabled for this session after repeated tick exceptions: " + ex.Message);
        }
        else
        {
            retryAt = now + CooldownSeconds;
            ModLogger.Warning("[" + name + "] cooling down " + (int)CooldownSeconds + "s after repeated tick exceptions (cycle " + cooldownCycles + "/" + CooldownCyclesUntilDisable + ").");
        }
    }
}

// Last-resort exception guard for the loader entry points (Update/LateUpdate/OnGUI).
// An exception escaping those callbacks travels through the IL2CPP/interop trampoline,
// where it can abort the process or silently kill the rest of the frame's features,
// so callers catch at the boundary and report here. Reports are throttled per
// site+exception so a fault that fires every frame cannot flood the log.
public static class ModEntryGuard
{
    private const int ThrottleMs = 5000;
    private static readonly Dictionary<int, int> _lastReportTick = new Dictionary<int, int>();

    public static void Report(string site, Exception ex)
    {
        try
        {
            int key = (site?.GetHashCode() ?? 0) ^ ((ex.GetType().GetHashCode() * 397) ^ (ex.Message?.GetHashCode() ?? 0));
            int now = Environment.TickCount;
            lock (_lastReportTick)
            {
                if (_lastReportTick.TryGetValue(key, out int last) && unchecked(now - last) < ThrottleMs)
                {
                    return;
                }
                _lastReportTick[key] = now;
            }
            ModLogger.Warning("[Guard] Unhandled exception in " + site + ": " + ex);
        }
        catch
        {
        }
    }
}
