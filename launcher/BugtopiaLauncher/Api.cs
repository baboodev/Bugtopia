using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Bugtopia.Launch;

namespace Bugtopia.Launcher
{
    /// <summary>
    /// The bridge between the page and everything the launcher can do.
    ///
    /// JSON is read with <see cref="JsonDocument"/> and written with <see cref="Utf8JsonWriter"/>
    /// rather than serialised from objects: both are reflection-free, so the whole surface survives
    /// NativeAOT without a serializer context per payload shape.
    /// </summary>
    internal sealed class Api
    {
        private readonly Action<string> send;
        private readonly IDialogs dialogs;
        private readonly LauncherSettings settings;
        private bool busy;

        internal Api(Action<string> send, IDialogs dialogs)
        {
            this.send = send;
            this.dialogs = dialogs;
            settings = LauncherSettings.Load();
            Localization.Apply(settings.Language);

            // Always looked for, not only when the saved folder is gone: with more than one install
            // the window offers the others, and it can only offer what it has found.
            DetectAndStore(announce: false);
        }

        /// <summary>Every install detection found, in the order it found them. Replaced whole, never edited.</summary>
        private volatile List<GameInstall> installs = new List<GameInstall>();

        /// <summary>
        /// Looks for the installs and keeps the chosen one. Quiet on startup — a detection nobody
        /// asked for should not put a line in the log every launch — and spoken when the button was
        /// pressed.
        ///
        /// The saved folder is the user's pick and stays while it is still a game: a detection that
        /// found two installs has no business swapping the one they chose for the one Steam lists
        /// first. Only a folder that is gone, or none at all, is replaced by the first one found.
        /// </summary>
        private string DetectAndStore(bool announce)
        {
            List<GameInstall> found = GameDetection.DetectAll();
            installs = found;

            if (announce)
            {
                if (found.Count == 0)
                {
                    Log("No Heartopia install found. Looked in:");
                    foreach (string candidate in GameDetection.SearchPaths())
                        Log("  " + candidate);
                }
                foreach (GameInstall install in found)
                    Log("Found " + install.Name + " at " + install.Folder);
            }

            if (GameDetection.IsGameFolder(settings.GameFolder) || found.Count == 0)
                return found.Count == 0 ? null : settings.GameFolder;

            settings.GameFolder = found[0].Folder;
            SafeSave();
            return settings.GameFolder;
        }

        /// <summary>
        /// The install the launcher is working with: the found one at the saved folder, or that folder
        /// described on its own when it was picked by hand. Null with no usable folder.
        /// </summary>
        private GameInstall CurrentInstall()
        {
            string folder = settings.GameFolder;
            if (string.IsNullOrWhiteSpace(folder))
                return null;

            foreach (GameInstall install in installs)
                if (SamePath(install.Folder, folder))
                    return install;
            return GameDetection.Describe(folder);
        }

        private static bool SamePath(string a, string b)
        {
            try
            {
                return string.Equals(Path.GetFullPath(a).TrimEnd('\\'), Path.GetFullPath(b).TrimEnd('\\'),
                                     StringComparison.OrdinalIgnoreCase);
            }
            catch (Exception)
            {
                return false;
            }
        }

        /// <summary>The save profiles of the build being launched: each build keeps its own.</summary>
        private Profiles CurrentProfiles() => new Profiles(CurrentInstall());

        // ---- dispatch --------------------------------------------------------

        private bool greeted;

        internal void Dispatch(string message)
        {
            string id = null;
            try
            {
                // The first request that arrives is proof the page loaded and the bridge works in
                // both directions — worth recording, because a launcher that fails before this has
                // no other way to say so.
                if (!greeted)
                {
                    greeted = true;
                    Log("ui ready");

#if BUGTOPIA_ONLINE
                    // Started only now: the page exists, so the answer has somewhere to land.
                    _ = Task.Run(CheckForUpdate);
#endif
                }

                using JsonDocument doc = JsonDocument.Parse(message);
                JsonElement root = doc.RootElement;
                id = root.TryGetProperty("id", out JsonElement idEl) ? idEl.GetString() : null;
                string cmd = root.GetProperty("cmd").GetString();
                JsonElement args = root.TryGetProperty("args", out JsonElement a) ? a : default;

                Handle(id, cmd, args);
            }
            catch (Exception ex)
            {
                Fail(id, ex.Message);
            }
        }

        private void Handle(string id, string cmd, JsonElement args)
        {
            switch (cmd)
            {
                case "state":
                    Reply(id, WriteState);
                    break;

                case "setPaths":
                    settings.GameFolder = Str(args, "game") ?? settings.GameFolder;
                    // A different folder picked here replaces whatever zip was unpacked, so the
                    // remembered archive goes with it rather than naming a file nothing now uses.
                    // The page sends the unchanged value on every other save, hence the comparison.
                    string pickedSource = Str(args, "source");
                    if (pickedSource != null &&
                        !string.Equals(pickedSource, settings.BepInExSource, StringComparison.OrdinalIgnoreCase))
                    {
                        settings.BepInExArchive = null;
                    }
                    settings.BepInExSource = pickedSource ?? settings.BepInExSource;
                    string pickedStorage = Str(args, "storage");
                    if (pickedStorage != null &&
                        !string.Equals(pickedStorage, settings.Storage, StringComparison.OrdinalIgnoreCase))
                    {
                        RememberStorageTreeRoot(StorageRoot());
                    }
                    settings.Storage = pickedStorage ?? settings.Storage;
                    SafeSave();
                    Reply(id, WriteState);
                    break;

                case "detectGame":
                    Reply(id, w => WriteValue(w, DetectAndStore(announce: true)));
                    break;

                case "pickFolder":
                    Reply(id, w => WriteValue(w, dialogs.PickFolder(Str(args, "title"), Str(args, "current"))));
                    break;

                case "pickFile":
                    Reply(id, w => WriteValue(w, dialogs.PickFile(
                        Str(args, "title"), Localization.T("Zip archives"), new[] { "zip" })));
                    break;

                case "useArchive":
                    string archive = Str(args, "path");
                    RunJob(id, "Unpack BepInEx", () => UseArchive(archive));
                    break;

                case "useUnityLibs":
                    string unityZip = Str(args, "path");
                    RunJob(id, "Install Unity libraries", () => UseUnityLibsZip(unityZip));
                    break;

                case "setExpert":
                    settings.Expert = args.ValueKind == JsonValueKind.Object &&
                                      args.TryGetProperty("value", out JsonElement e) &&
                                      e.ValueKind == JsonValueKind.True;
                    SafeSave();
                    dialogs.Resize(WindowWidth, WindowHeight(settings.Expert));
                    Reply(id, WriteState);
                    break;

                case "setWaitForGame":
                    settings.WaitForGame = args.ValueKind == JsonValueKind.Object &&
                                           args.TryGetProperty("value", out JsonElement wait) &&
                                           wait.ValueKind == JsonValueKind.True;
                    SafeSave();
                    Reply(id, WriteState);
                    break;

                // Not a job of its own: the job it stops is the one holding the launcher busy.
                case "stopWaiting":
                    stopWaiting = true;
                    Reply(id, w => WriteValue(w, null));
                    break;

                case "setAutoLaunch":
                    settings.AutoLaunch = args.ValueKind == JsonValueKind.Object &&
                                          args.TryGetProperty("value", out JsonElement flag) &&
                                          flag.ValueKind == JsonValueKind.True;
                    SafeSave();
                    Reply(id, WriteState);
                    break;

                case "setLanguage":
                    settings.Language = LauncherSettings.NormalizeLanguage(Str(args, "value"));
                    SafeSave();
                    Localization.Apply(settings.Language);
                    Reply(id, WriteState);
                    break;

                case "openUrl":
                    OpenUrl(Str(args, "url"));
                    Reply(id, w => WriteValue(w, null));
                    break;

                case "copyText":
                    bool copied = dialogs.CopyText(Str(args, "text"));
                    Reply(id, w => w.WriteBooleanValue(copied));
                    break;

                case "prepare":
                    RunJob(id, "Prepare", Prepare);
                    break;

                // Online only. An offline page hides every control that sends these, and should one
                // arrive anyway it is an unknown command.
#if BUGTOPIA_ONLINE
                case "downloadBepInEx":
                    RunJob(id, "Download BepInEx", DownloadBepInEx);
                    break;

                case "modReleases":
                    RunJob(id, "Load the release list", () =>
                    {
                        knownReleases = FetchReleases();
                        Log(knownReleases.Count + " releases with a plugin.");
                    });
                    break;

                case "installMod":
                    string wanted = Str(args, "tag");
                    RunJob(id, "Install the mod", () =>
                    {
                        InstallMod(RequireStorage(),
                                   string.IsNullOrWhiteSpace(wanted) ? "Installing the newest build"
                                                                     : "Installing " + wanted,
                                   wanted);

                        // Choosing a build by hand pins it; choosing "newest" hands it back.
                        settings.PinnedMod = string.IsNullOrWhiteSpace(wanted) ? null : wanted;
                        SafeSave();
                        if (settings.PinnedMod != null)
                            Log("Pinned to " + settings.PinnedMod + "; launches will not move past it.");
                    });
                    break;

#endif

                case "generateInterop":
                    bool force = args.ValueKind == JsonValueKind.Object &&
                                 args.TryGetProperty("force", out JsonElement f) && f.ValueKind == JsonValueKind.True;
                    RunJob(id, "Generate interop", () => GenerateInterop(force));
                    break;

                case "collectLogs":
                    CollectLogs(id);
                    break;

                case "play":
                    // Closes on success only. A launch that failed has something to say, and the
                    // window is the only place it can say it.
                    RunJob(id, "Launch", Launch, dialogs.Close);
                    break;

                case "confirmResult":
                    Answer(Str(args, "ticket"),
                           args.TryGetProperty("ok", out JsonElement ok) && ok.ValueKind == JsonValueKind.True,
                           Str(args, "value"));
                    Reply(id, w => WriteValue(w, null));
                    break;

                case "profiles":
                    Reply(id, w => WriteProfiles(w, CurrentProfiles().List()));
                    break;

                case "profileCreate":
                {
                    string created = Str(args, "name");
                    Log(CurrentProfiles().Create(created));
                    // Selected the moment it exists, as picking a profile from the list is: creating one
                    // and then finding the old one still active reads as the new one not having worked.
                    Log(CurrentProfiles().Switch(created));
                    Reply(id, w => WriteProfiles(w, CurrentProfiles().List()));
                    break;
                }

                case "profileSwitch":
                    Log(CurrentProfiles().Switch(Str(args, "name")));
                    Reply(id, w => WriteProfiles(w, CurrentProfiles().List()));
                    break;

                case "serverGet":
                    Reply(id, w => w.WriteNumberValue(CurrentProfiles().GetServer(Str(args, "profile"))));
                    break;

                case "serverSet":
                    CurrentProfiles().SetServer(Str(args, "profile"), args.GetProperty("value").GetInt32());
                    Log("Zone server set.");
                    Reply(id, w => w.WriteNumberValue(CurrentProfiles().GetServer(Str(args, "profile"))));
                    break;

                default:
                    Fail(id, "Unknown command: " + cmd);
                    break;
            }
        }

        // ---- jobs ------------------------------------------------------------

        /// <summary>The window the page is drawn in. Simple mode has a third less to show.</summary>
        internal const int WindowWidth = 667;

        // Simple mode is sized to what it actually shows, and an online build shows one row more:
        // the mod it fetches rather than carries.
        internal static int WindowHeight(bool expert) =>
            expert ? 800 : Downloads.PluginFromGitHub ? 690 : 610;

        /// <summary>Which view the window should open in, read before the window exists.</summary>
        internal bool Expert => settings.Expert;

        private void RunJob(string id, string name, Action work, Action then = null)
        {
            if (busy)
            {
                Fail(id, "Another operation is still running.");
                return;
            }

            busy = true;
            Event("busy", true);
            Log("=== " + name + " ===");

            _ = Task.Run(() =>
            {
                string error = null;
                try
                {
                    work();
                    Log(name + ": done.");
                }
                catch (Exception ex)
                {
                    error = ex.Message;
                    Log(name + " FAILED: " + ex.Message);
                }

                busy = false;
                Progress("")(0);   // whatever card was filling, stop
                Event("busy", false);
                if (error == null)
                {
                    Reply(id, WriteState);
                    then?.Invoke();
                }
                else
                {
                    Fail(id, error);
                }
            });
        }




        // ---- asking ----------------------------------------------------------

        /// <summary>A question put to the page. One at a time: <see cref="busy"/> serialises jobs.</summary>
        private sealed class Question
        {
            internal string Ticket;

            /// <summary>What the page said, or null when it was declined. Empty for a plain yes.</summary>
            internal TaskCompletionSource<string> Answer;
        }

        private volatile Question asked;
        private int askCount;

#if BUGTOPIA_ONLINE
        /// <summary>Releases the page has been shown, once someone asked for the list.</summary>
        private List<ModRelease> knownReleases = new List<ModRelease>();
#endif

        /// <summary>
        /// Asks the page a yes-or-no and blocks the job until it answers.
        ///
        /// In the page rather than a native message box: the questions this launcher asks list
        /// paths and files, and have to read like the rest of the window rather than like a system
        /// error. Blocking is the point — the answer gates everything after it — and costs nothing,
        /// because jobs already run off the window thread.
        /// </summary>
        private bool Confirm(string title, string text, string confirmLabel) =>
            Ask(Localization.T(title), text, Localization.T(confirmLabel), null, null) != null;

        /// <summary>
        /// The same dialog with a text field. Returns what was typed, or null when it was
        /// dismissed; an empty string means the field was left blank on purpose.
        /// </summary>
        private string AskText(string title, string text, string confirmLabel, string placeholder,
                               string initial)
        {
            return Ask(Localization.T(title), text, Localization.T(confirmLabel),
                       placeholder == null ? null : Localization.T(placeholder), initial ?? "");
        }

        private string Ask(string title, string text, string confirmLabel, string placeholder,
                           string initial)
        {
            var question = new Question
            {
                Ticket = "q" + (++askCount),
                Answer = new TaskCompletionSource<string>(TaskCreationOptions.RunContinuationsAsynchronously),
            };
            asked = question;

            send(Json(w =>
            {
                w.WriteStartObject();
                w.WriteString("event", "confirm");
                w.WriteString("ticket", question.Ticket);
                w.WriteString("title", title);
                w.WriteString("text", text);
                w.WriteString("confirmLabel", confirmLabel);
                if (placeholder != null)
                {
                    w.WriteString("placeholder", placeholder);
                    w.WriteString("initial", initial ?? "");
                }
                w.WriteEndObject();
            }));

            // No timeout: the dialog is modal and the user may take as long as they like. Should
            // the window go away first this thread simply stays parked, which costs nothing — it is
            // a background thread and does not hold the process open.
            return question.Answer.Task.GetAwaiter().GetResult();
        }

        /// <summary>The page's answer. A ticket that is not the outstanding one is ignored.</summary>
        private void Answer(string ticket, bool ok, string value)
        {
            Question question = asked;
            if (question == null || !string.Equals(ticket, question.Ticket, StringComparison.Ordinal))
                return;

            asked = null;
            question.Answer.TrySetResult(ok ? value ?? "" : null);
        }

        private void Prepare()
        {
            StorageLayout storage = RequireStorage();
            string source = Require(settings.BepInExSource, "the unpacked BepInEx folder");

            Payload.Prepare(source, storage, CarriedFiles(), Log);
            WriteCarriedStamp(storage);   // every carried file was just written by this launcher
            string game = settings.GameFolder;
            string unityVersion = string.IsNullOrWhiteSpace(game) ? null : GameSession.ReadUnityVersion(game);
            if (!string.IsNullOrWhiteSpace(settings.UnityLibsZip) && unityVersion != null)
                Payload.InstallUnityLibs(settings.UnityLibsZip, storage, unityVersion, Log);
#if !BUGTOPIA_ONLINE
            if (unityVersion != null)
                Payload.ApplyOfflineUnityLibsSource(storage, unityVersion, Log);
#endif

            Payload.ValidateSource(source, out string coreDir, out _);
            settings.PreparedFrom = Payload.ReadBepInExVersion(coreDir);
            SafeSave();
        }

        /// <summary>
        /// Takes a downloaded archive as the BepInEx source, unpacking it into storage. The zip is
        /// checked for Unity.IL2CPP win-x64 before extract, and the unpacked folder is checked again,
        /// so picking the wrong flavour is answered while the file picker is still on the user's mind.
        /// </summary>
        private void UseArchive(string zipPath)
        {
            StorageLayout storage = RequireStorage();
            string target = Path.Combine(storage.Root, "download", "bepinex");

            Payload.UnpackArchive(zipPath, target, Log);
            Payload.ValidateSource(target, out string coreDir, out _);

            settings.BepInExSource = target;
            settings.BepInExArchive = zipPath;
            SafeSave();
            Log("BepInEx " + (Payload.ReadBepInExVersion(coreDir) ?? "archive") + " is ready to install.");
        }

#if BUGTOPIA_ONLINE
        private void DownloadBepInEx()
        {
            StorageLayout storage = RequireStorage();
            // Unpacked beside the storage tree, so Prepare has a source folder and the user has
            // something to point at if they ever want to redo it by hand.
            string target = Path.Combine(storage.Root, "download", "bepinex");
            Downloads.FetchBepInEx(target, Log, Progress("bepinex"));

            settings.BepInExSource = target;
            settings.BepInExArchive = null;   // nothing the user picked, so nothing to name
            SafeSave();
        }

        private void DownloadUnityLibs()
        {
            StorageLayout storage = RequireStorage();
            string game = Require(settings.GameFolder, "the game folder");
            string version = GameSession.ReadUnityVersion(game)
                             ?? throw new InvalidOperationException("The game's Unity version could not be determined.");

            Downloads.FetchUnityLibraries(version, storage, Log, Progress("interop"));
        }
#endif

        /// <summary>
        /// Marks one card as working on something with no number to show, and says what.
        ///
        /// Interop generation is the case this exists for: minutes in a child process with nothing
        /// to report until it ends. Left to the progress bar alone it looks identical to a finished
        /// download that never cleared - which is what it looked like.
        /// </summary>
        private void Working(string target, string text)
        {
            send(Json(w =>
            {
                w.WriteStartObject();
                w.WriteString("event", "working");
                w.WriteString("target", target);
                w.WriteString("text", Localization.T(text));
                w.WriteEndObject();
            }));
        }

        /// <summary>
        /// Hands the page the state mid-job.
        ///
        /// Launch is one job, so without this the screen learns nothing until the whole chain ends:
        /// a card would fill to 100% and then sit there, still amber, while the next step ran. The
        /// steps are worth watching go green one at a time, which is the whole point of showing
        /// them.
        /// </summary>
        private void PushState()
        {
            send(Json(w =>
            {
                w.WriteStartObject();
                w.WriteString("event", "state");
                w.WritePropertyName("data");
                WriteState(w);
                w.WriteEndObject();
            }));
        }

        /// <summary>
        /// A progress reporter for one step of the screen. The fill is drawn in the card that is
        /// downloading, so what is filling and what it is filling for are the same thing on screen.
        /// </summary>
        private Action<int> Progress(string target)
        {
            return percent => send(Json(w =>
            {
                w.WriteStartObject();
                w.WriteString("event", "progress");
                w.WriteString("target", target);
                w.WriteNumber("value", percent);
                w.WriteEndObject();
            }));
        }

        /// <summary>
        /// Runs the generator in a child copy of this exe. It cannot run here: CoreCLR initialises
        /// once per process, and the window has to be able to do this again.
        /// </summary>
        private void GenerateInterop(bool force)
        {
            StorageLayout storage = RequireStorage();
            string game = Require(settings.GameFolder, "the game folder");

            if (!storage.IsPrepared)
                throw new InvalidOperationException("Run Prepare first.");

            EnsureUnityLibraries(storage, game);
#if !BUGTOPIA_ONLINE
            string unityVersion = GameSession.ReadUnityVersion(game);
            if (unityVersion != null)
                Payload.ApplyOfflineUnityLibsSource(storage, unityVersion, Log);
#endif

            // Launch runs this on every start, so say which of the three it is about to be: a cold
            // generation, a forced rebuild, or the hash check that usually finds nothing to do.
            Log(!storage.HasInterop
                ? "Generating the interop assemblies with BepInEx's own generator; a cold run takes " +
                  "several minutes."
                : force
                    ? "Regenerating the interop assemblies; this takes several minutes."
                    : "Checking the interop assemblies against the game.");

            var info = new ProcessStartInfo(Environment.ProcessPath)
            {
                UseShellExecute = false,
                CreateNoWindow = true,
                RedirectStandardError = true,
            };
            info.ArgumentList.Add(Program.VerbInterop);
            info.ArgumentList.Add("--game");
            info.ArgumentList.Add(game);
            info.ArgumentList.Add("--storage");
            info.ArgumentList.Add(storage.Root);
            info.ArgumentList.Add(force ? "--force" : "--generate");

            using Process child = Process.Start(info);
            string stderr = child.StandardError.ReadToEnd();
            child.WaitForExit();

            foreach (string line in ReadGeneratorLog(storage))
                Log("  " + line);

            if (child.ExitCode == CoreClrHost.ResultError)
            {
                throw new InvalidOperationException(
                    (string.IsNullOrWhiteSpace(stderr) ? "Generation failed." : stderr.Trim()) +
                    " See " + Path.Combine(storage.Bin, "interopgen.log"));
            }
        }

        private static IEnumerable<string> ReadGeneratorLog(StorageLayout storage)
        {
            string path = Path.Combine(storage.Bin, "interopgen.log");
            if (!File.Exists(path))
                yield break;

            using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
            using var reader = new StreamReader(stream);
            string line;
            while ((line = reader.ReadLine()) != null)
            {
                if (line.Length > 0)
                    yield return line;
            }
        }

        // ---- launch ----------------------------------------------------------

        /// <summary>
        /// Everything a launch needs, in the order it needs it, skipping whatever is already on
        /// disk. On a fresh machine that is: find the game, fetch BepInEx, lay out the storage tree,
        /// put the Unity base libraries in place, generate the interop assemblies, start the game.
        /// On every launch after, only the last step really runs — each of the others reduces to
        /// check that says it is already done, and the generator's own check is what notices a game
        /// update and rebuilds the interop for it.
        ///
        /// One job rather than a queue of the individual commands: a chain that stops halfway should
        /// say which step it was on and leave the rest unattempted, which a UI-driven sequence of
        /// separate jobs cannot promise. The buttons stay for running one step deliberately.
        /// </summary>
        private void Launch()
        {
            StorageLayout storage = RequireStorage();
            string game = EnsureGame();

            bool adoptedInterop = AdoptExistingInstall(storage, game);
            PushState();

            if (!storage.IsPrepared)
            {
                EnsureBepInExSource(storage);
                Working("bepinex", "Installing.");
                Prepare();
                PushState();
            }

            // A prepared tree is never laid out again, so this is what brings a newer launcher's
            // bootstrap - and, offline, its mod - into storage. Only when a different launcher ran here
            // last, though: after that the installed files are left as they are, so a mod DLL replaced
            // by hand stays replaced. Missing files are written either way. The record moves on only
            // once every file is in: one the running game held open gets another try next launch.
            string lastLauncher = ReadCarriedStamp(storage);
            bool newLauncher = lastLauncher != LauncherIdentity;
            if (newLauncher)
                Log("Launcher " + (lastLauncher ?? "(none recorded)") + " -> " + LauncherIdentity + ": writing its files.");
            if (Payload.RefreshCarried(storage, CarriedFiles(), Log, replaceExisting: newLauncher) && newLauncher)
                WriteCarriedStamp(storage);

            EnsurePlugin(storage);
            PushState();

            EnsureUnityLibraries(storage, game);

            // An adopted set was loading this game a moment ago, so it is taken as current and the
            // generator is not run at all: that would cost a CoreCLR boot and three passes over
            // GameAssembly.dll to reach the same answer. Only this launch skips it — the next one
            // checks as usual, so a set that predates a game update is caught then rather than never.
            if (adoptedInterop)
            {
                Log("Keeping the interop assemblies that came with the adopted install.");
            }
            else
            {
                Working("interop", "Building. Several minutes; the game starts by itself when it is done.");
                GenerateInterop(force: false);
            }

            PushState();
            Working("game", "Starting the game.");
            Play();
        }

        /// <summary>
        /// The game folder, found now if what is stored is not one. The constructor already tries
        /// this once, but a game installed since the window opened should not need a restart.
        /// </summary>
        private string EnsureGame()
        {
            if (GameDetection.IsGameFolder(settings.GameFolder))
                return settings.GameFolder;

            return DetectAndStore(announce: true)
                   ?? throw new InvalidOperationException(
                       "No Heartopia install found - Steam libraries, TapTap and the usual folders were " +
                       "checked. Point at it with Browse.");
        }

        /// <summary>
        /// Takes over an install that is already loading the mod, with the user's say-so, and
        /// refuses to start the game while one is still in the way.
        ///
        /// Not tidiness: a proxy DLL in the game folder boots BepInEx from inside
        /// <c>il2cpp_init</c>, long before the injection can happen, and the bootstrap will not
        /// start a second runtime in the same process. An old install does not sit alongside this
        /// launcher — it replaces it. Moving the tree instead of deleting it keeps the expensive
        /// part, the generated interop assemblies, so adopting one is far cheaper than starting over.
        /// </summary>
        /// <returns>True when the storage tree now has interop that did not have to be generated.</returns>
        private bool AdoptExistingInstall(StorageLayout storage, string game)
        {
            ExistingInstall install = ExistingInstall.Detect(game);
            if (!install.Found || install.IsAdopted(storage))
                return false;

            Log("Found an existing install: " +
                (install.HasMelonLoader ? "MelonLoader" : install.BepInExRoot ?? "no loader tree") +
                (install.ProxyName != null ? ", started by " + install.ProxyName : "") +
                (install.HasInterop ? ", interop present" : ""));

            if (!Confirm("Existing mod install", ConfirmAdopt(install, storage),
                         install.BepInExRoot != null ? "Move and clean up" : "Remove and continue"))
            {
                throw new InvalidOperationException(
                    "Left the existing install alone. The game still loads the mod from it - start " +
                    "the game the way you have been, or press Launch again and accept the move.");
            }

            Log("Adopting the existing install:");
            install.AdoptInto(storage, Log);

            // Whatever the individual steps reported, this is the question that decides whether the
            // game can be started: is anything still able to boot ahead of the injection?
            string blocker = ExistingInstall.Detect(game).ProxyName;
            if (blocker != null)
            {
                throw new InvalidOperationException(
                    blocker + " is still in the game folder and would boot BepInEx before the " +
                    "injection. Close the game and anything else holding that file, then try again.");
            }

            // Only a tree that was just adopted vouches for its interop. Clearing MelonLoader away
            // says nothing about whatever happens to be sitting in storage already.
            return install.BepInExRoot != null && storage.HasInterop;
        }

        /// <summary>
        /// What the confirmation asks. It names every path and every file rather than summarising:
        /// this moves a folder the user may keep deliberately where it is, and deletes files from
        /// the game folder, so the dialog has to be enough on its own to say no to.
        /// </summary>
        private static string ConfirmAdopt(ExistingInstall install, StorageLayout storage)
        {
            var text = new StringBuilder();
            text.Append(install.BepInExRoot != null
                ? Localization.T("The game is already set up to load the mod.")
                : Localization.T("Another mod loader is installed in the game folder."));

            if (install.BepInExRoot != null)
            {
                text.Append("\n\n").Append(Localization.T(install.CopiesInto(storage) ? "Copy" : "Move"))
                    .Append("\n    ").Append(install.BepInExRoot);
                if (install.RuntimeRoot != null)
                    text.Append("\n    ").Append(install.RuntimeRoot);
                text.Append("\n").Append(Localization.T("into")).Append("\n    ").Append(storage.Root);

                if (install.HasInterop)
                    text.Append("\n\n").Append(Localization.T("The generated interop assemblies come with it, so nothing has to be rebuilt."));
            }

            if (install.DoorstopFiles.Count > 0)
            {
                text.Append("\n\n").Append(Localization.T("Delete from the game folder:"));
                Names(text, install.DoorstopFiles);
                text.Append("\n\n").Append(Localization.T("These are what start the old loader. While they are there it boots before this launcher can inject, and the mod cannot load twice."));
            }

            if (install.HasMelonLoader)
            {
                text.Append("\n\n").Append(Localization.T("Remove MelonLoader from the game folder:"));
                Names(text, install.MelonLoaderEntries);
                text.Append("\n\n").Append(Localization.T("It boots before this launcher can inject, and nothing in it can be carried over. Any MelonLoader mods, and the settings under UserData, go with it."));
            }

            return text.ToString();
        }

        /// <summary>Lists paths by name, one per line, with a separator marking the folders.</summary>
        private static void Names(StringBuilder text, IReadOnlyList<string> paths)
        {
            foreach (string path in paths)
            {
                text.Append("\n    ").Append(Path.GetFileName(path));
                if (Directory.Exists(path))
                    text.Append(Path.DirectorySeparatorChar);
            }
        }

        /// <summary>
        /// An unpacked BepInEx archive to lay the tree out from. An online build fetches one when the
        /// user has not supplied it; an offline build has no download code at all, and says where
        /// to get the archive instead.
        /// </summary>
        private void EnsureBepInExSource(StorageLayout storage)
        {
            if (IsUsableSource(settings.BepInExSource))
                return;

            // An adopted install is its own source: core and dotnet are already in storage, so
            // Prepare has only the carried files left to write. This is also the path that lets
            // someone with an existing install and no archive get going at all.
            if (IsUsableSource(storage.Root))
            {
                Log("Using the adopted tree as the BepInEx source.");
                settings.BepInExSource = storage.Root;
                SafeSave();
                return;
            }

#if BUGTOPIA_ONLINE
            DownloadBepInEx();
#else
            throw new InvalidOperationException(
                "This build does not download anything. Fetch the BepInEx archive yourself and " +
                "point the launcher at it:\n" +
#if BUGTOPIA_NOLINK
                Downloads.BepInExDescription);
#else
                Downloads.BepInExUrl);
#endif
#endif
        }

        /// <summary>Whether a folder passes the same rules <see cref="Prepare"/> will apply to it.</summary>
        private static bool IsUsableSource(string folder)
        {
            try
            {
                Payload.ValidateSource(folder, out _, out _);
                return true;
            }
            catch (Exception)
            {
                return false;
            }
        }

        /// <summary>
        /// The mod itself. An offline build carries it and has already put that copy in place; an online
        /// build fetches it from its releases, where a missing plugin is simply what a fresh install
        /// looks like rather than something to fail over.
        /// </summary>
        private void EnsurePlugin(StorageLayout storage)
        {
#if BUGTOPIA_ONLINE
            string installed = GitHub.InstalledVersion(storage);
            bool missing = !File.Exists(storage.Plugin);

            // Asked here rather than trusting the background check to have finished. With the
            // countdown the window can be three seconds old when this runs, and a launch that
            // installs a version older than the one released ten minutes ago is worse than a launch
            // that spends one request finding out.
            if (!missing)
                RefreshLatestSeen(announce: false);

            bool outdated = !missing && ModUpdate(installed) != null;

            if (!(missing || outdated))
                return;

            if (missing)
            {
                InstallMod(storage, "No mod installed yet");
                return;
            }

            try
            {
                Working("mod", Localization.F("Updating to {0}.", settings.LatestSeen));
                InstallMod(storage, "A newer mod is out (" + (installed ?? "unknown") + " -> " +
                                    settings.LatestSeen + ")");
            }
            catch (Exception ex)
            {
                // The copy already installed works. A failed update is not a reason to keep someone
                // out of the game, so this is the one step in the chain that swallows its failure.
                Log("Could not update the mod: " + ex.Message + " - starting with " +
                    (installed ?? "the installed build") + ".");
            }
#endif
        }

        /// <summary>
        /// The release the mod would move to on the next launch, or null.
        ///
        /// Costs no request: the mod and the launcher ship in the same release, so the tag the daily
        /// update check already recorded is the newest mod as well.
        /// </summary>
        private string ModUpdate(string installed)
        {
#if BUGTOPIA_ONLINE
            if (string.IsNullOrWhiteSpace(installed))
                return null;

            if (GitHub.SameVersion(settings.PinnedMod, installed))
                return null;

            return GitHub.IsNewer(settings.LatestSeen, installed) ? settings.LatestSeen : null;
#else
            return null;
#endif
        }

#if BUGTOPIA_ONLINE
        /// <summary>
        /// Fetches the release list and installs the newest build.
        ///
        /// A token is asked for only when the API turns us away for a reason a token would fix -
        /// a bad one, or the anonymous rate limit - and a token that then works is remembered, so
        /// this is a question the user answers once rather than every launch.
        /// </summary>
        private void InstallMod(StorageLayout storage, string why, string tag = null)
        {
            Log(why + "; fetching it from " + GitHub.Repository + ".");

            List<ModRelease> releases = FetchReleases();
            ModRelease chosen = null;

            if (!string.IsNullOrWhiteSpace(tag))
            {
                foreach (ModRelease release in releases)
                {
                    if (string.Equals(release.Tag, tag, StringComparison.OrdinalIgnoreCase))
                    {
                        chosen = release;
                        break;
                    }
                }

                if (chosen == null)
                    throw new InvalidOperationException("No release tagged " + tag + ".");
            }
            else if (releases.Count > 0)
            {
                chosen = releases[0];
            }

            if (chosen == null)
            {
                throw new InvalidOperationException(
                    "No release of " + GitHub.Repository + " has a plugin to install.");
            }

            GitHub.Install(chosen, storage, Log, Progress("mod"));
        }

        /// <summary>
        /// The release list, asking for a GitHub token if the API turns us away for a reason a
        /// token would fix - a bad one, or the anonymous rate limit - and remembering one that then
        /// works, so this is a question the user answers once rather than every launch.
        /// </summary>
        private List<ModRelease> FetchReleases()
        {
            try
            {
                return GitHub.FetchReleases(settings.GitHubToken, Log);
            }
            catch (GitHubException refused) when (refused.NeedsToken)
            {
                string token = AskText(
                    "GitHub",
                    Localization.TranslateFail(refused.Message) + "\n\n" +
                    Localization.T("A personal access token will get past this. It needs no scopes at all - it only raises the request limit - and it is kept in the launcher's settings file for next time."),
                    "Try again",
                    "ghp_...",
                    settings.GitHubToken);

                if (string.IsNullOrWhiteSpace(token))
                {
                    throw new InvalidOperationException(
                        refused.Message + " Releases can also be downloaded by hand from " +
                        GitHub.ReleasesPage + ".");
                }

                List<ModRelease> releases = GitHub.FetchReleases(token, Log);
                settings.GitHubToken = token;
                SafeSave();
                return releases;
            }
        }
#endif

        /// <summary>
        /// Puts the Unity base libraries in unity-libs before the generator looks for them.
        ///
        /// BepInEx deletes unpacked <c>*.dll</c> and then requires a <c>{version}.zip</c> whose name
        /// matches the hosted URL. Recover copies that zip from older local trees; online builds may
        /// still download when recover finds nothing.
        /// </summary>
        private void EnsureUnityLibraries(StorageLayout storage, string game)
        {
            string unityVersion = GameSession.ReadUnityVersion(game)
                                  ?? throw new InvalidOperationException(
                                      "The game's Unity version could not be determined.");

            Payload.RemoveInvalidUnityLibsZip(storage, unityVersion);
            if (HasUnityLibraries(storage, unityVersion))
                return;

            // Prepare installs a chosen zip itself, so reaching this means the tree was laid out
            // before the user picked one.
            if (!string.IsNullOrWhiteSpace(settings.UnityLibsZip) && File.Exists(settings.UnityLibsZip))
            {
                Payload.InstallUnityLibs(settings.UnityLibsZip, storage, unityVersion, Log);
                if (HasUnityLibraries(storage, unityVersion))
                    return;
            }

            if (TryRecoverUnityLibsZip(storage, game, unityVersion))
                return;

#if BUGTOPIA_ONLINE
            DownloadUnityLibs();
            if (HasUnityLibraries(storage, unityVersion))
                return;
#endif
            throw new InvalidOperationException(MissingUnityLibsMessage(unityVersion));
        }

        private static string MissingUnityLibsMessage(string unityVersion) =>
            "Missing Unity base libraries (" + Payload.UnityLibsArchiveName(unityVersion) +
            "). Choose the zip... or copy that file into unity-libs.";

        private void UseUnityLibsZip(string zipPath)
        {
            if (string.IsNullOrWhiteSpace(zipPath) || !File.Exists(zipPath))
                throw new PayloadException("No such Unity base libraries zip: " + zipPath);

            StorageLayout storage = RequireStorage();
            string game = Require(settings.GameFolder, "the game folder");
            string unityVersion = GameSession.ReadUnityVersion(game)
                                  ?? throw new InvalidOperationException(
                                      "The game's Unity version could not be determined.");

            if (!Payload.IsValidUnityLibsZip(zipPath))
                throw new PayloadException("No such Unity base libraries zip: " + zipPath);

            settings.UnityLibsZip = zipPath;
            SafeSave();
            Payload.InstallUnityLibs(zipPath, storage, unityVersion, Log);
        }

        private bool TryRecoverUnityLibsZip(StorageLayout storage, string game, string unityVersion)
        {
            string name = Payload.UnityLibsArchiveName(unityVersion);
            foreach (string treeRoot in UnityLibsRecoverTreeRoots(game))
            {
                string source = Path.Combine(treeRoot, "BepInEx", "unity-libs", name);
                if (!Payload.IsValidUnityLibsZip(source))
                    continue;
                if (string.Equals(Path.GetFullPath(source),
                        Path.Combine(storage.UnityLibs, name), StringComparison.OrdinalIgnoreCase))
                    continue;

                Directory.CreateDirectory(storage.UnityLibs);
                string dest = Path.Combine(storage.UnityLibs, name);
                File.Copy(source, dest, overwrite: true);
                Log("Unity base libraries recovered from: " + source);
                return true;
            }

            return false;
        }

        private IEnumerable<string> UnityLibsRecoverTreeRoots(string game)
        {
            string bugtopia = KnownPaths.DefaultStorage;
            yield return Path.Combine(bugtopia, "runtime");
            yield return Path.Combine(bugtopia, "runtime-cn");

            string storageBase = StorageLayout.BaseOf(string.IsNullOrWhiteSpace(settings.Storage)
                ? LauncherSettings.DefaultStorage
                : settings.Storage);
            yield return Path.Combine(storageBase, "runtime");
            yield return Path.Combine(storageBase, "runtime-cn");

            if (settings.StorageTreeHistory != null)
            {
                foreach (string root in settings.StorageTreeHistory)
                {
                    if (!string.IsNullOrWhiteSpace(root))
                        yield return Path.GetFullPath(root);
                }
            }

            if (!string.IsNullOrWhiteSpace(game))
            {
                yield return game;
                string parent = Path.GetDirectoryName(game);
                if (!string.IsNullOrWhiteSpace(parent) && Directory.Exists(parent))
                {
                    foreach (string sibling in Directory.EnumerateDirectories(parent))
                        yield return sibling;
                }
            }
        }

        private void RememberStorageTreeRoot(string treeRoot)
        {
            if (string.IsNullOrWhiteSpace(treeRoot))
                return;

            treeRoot = Path.GetFullPath(treeRoot);
            settings.StorageTreeHistory ??= new List<string>();
            settings.StorageTreeHistory.RemoveAll(r =>
                string.Equals(Path.GetFullPath(r), treeRoot, StringComparison.OrdinalIgnoreCase));
            settings.StorageTreeHistory.Insert(0, treeRoot);
            if (settings.StorageTreeHistory.Count > LauncherSettings.StorageTreeHistoryCap)
                settings.StorageTreeHistory.RemoveRange(LauncherSettings.StorageTreeHistoryCap,
                    settings.StorageTreeHistory.Count - LauncherSettings.StorageTreeHistoryCap);
        }

        /// <summary>
        /// True only when <c>unity-libs\{unityVersion}.zip</c> exists and opens as a zip. Unpacked
        /// <c>*.dll</c> alone is not enough — BepInEx deletes those and then looks for that zip.
        /// </summary>
        private static bool HasUnityLibraries(StorageLayout storage, string unityVersion)
        {
            string name = Payload.UnityLibsArchiveName(unityVersion);
            if (name == null)
                return false;

            return Payload.IsValidUnityLibsZip(Path.Combine(storage.UnityLibs, name));
        }

        private void Play()
        {
            StorageLayout storage = RequireStorage();
            string game = Require(settings.GameFolder, "the game folder");

            if (!storage.IsPrepared)
                throw new InvalidOperationException("Run Prepare first.");
            if (!storage.HasInterop)
                throw new InvalidOperationException("Generate the interop assemblies first.");

            // Launch clears this before it gets here; the button on its own does not, so say what
            // will happen rather than letting the injection fail its guard unexplained.
            string proxy = ExistingInstall.Detect(game).ProxyName;
            if (proxy != null)
            {
                Log("Warning: " + proxy + " is still in the game folder. Another loader will boot " +
                    "from it before the injection, and the bootstrap refuses to start a second " +
                    "runtime - press Launch to clear that install out of the way.");
            }

            string exe = GameSession.FindGameExe(game);
            GameInstall install = CurrentInstall();

            // A build its client has to start - the CN one, which the client signs in first - is
            // asked for through the client, and then waited for like one started by hand.
            string startUri = settings.WaitForGame ? null : install?.LaunchUri;

            // Asked now, while the click that started this is the last thing that happened: a UAC
            // prompt raised by a window that is not in front only blinks on the taskbar, and by the
            // time the game is up, the game is in front.
            if (NeedsElevation(install, exe))
            {
                AttachElevated(storage, exe, startUri);
                return;
            }

            if (settings.WaitForGame || startUri != null)
            {
                Attach(storage, exe, startUri);
                return;
            }

            Log("Starting " + exe);

            Process process = GameSession.Start(exe, storage);
            Log("Started (pid " + process.Id + "); waiting for the IL2CPP runtime.");

            if (!GameSession.WaitUntilReady(process, TimeSpan.FromMinutes(2), out string reason, Log))
            {
                if (!process.HasExited)
                    process.Kill();
                throw new InvalidOperationException("The game never became ready: " + reason + ".");
            }

            Injector.Inject(process, storage.InjectDll);
            Log("Injected. The bootstrap's own account is in " + Path.Combine(storage.Bin, "bugtopia_inject.log"));
        }

        /// <summary>Set while a launch is waiting for the game; cleared by the window's Stop waiting.</summary>
        private volatile bool stopWaiting;

        /// <summary>
        /// Waits for the game to be started by something else and injects into it when it appears -
        /// so it can be started from Steam or TapTap, with their overlay and playtime intact, and the
        /// launcher only does the rest.
        ///
        /// Nothing about the injection needs the launcher to have created the process: the game is not
        /// started suspended either way, the bootstrap is injected once the window is up, and it finds
        /// its storage through bin\bugtopia_inject.cfg when BUGTOPIA_STORAGE is not in the environment.
        ///
        /// A game that never becomes ready is left alone here, unlike a launch that started it: it is
        /// the user's own session, not one this launcher may kill.
        ///
        /// With <paramref name="startUri"/>, the game's client is asked to start it first - the same
        /// wait follows, with no deadline, since the client may want a sign-in or an update before it
        /// gets to the game, and Stop waiting is there for a client that never does.
        /// </summary>
        private void Attach(StorageLayout storage, string exe, string startUri)
        {
            Process game = GameSession.FindRunning(exe);
            if (game != null)
            {
                Log("The game is already running (pid " + game.Id + ").");
            }
            else
            {
                // Asked before the wait is announced: a client that is not there fails here, and must
                // not leave the window showing Stop waiting for a wait that never began.
                if (startUri != null)
                {
                    GameSession.StartThroughClient(startUri);
                    Log("Asked TapTap to start the game: " + startUri);
                }

                stopWaiting = false;
                Event("waiting", true);
                Working("game", startUri != null ? "TapTap is starting the game." : "Waiting for the game to start.");
                Log(startUri != null
                    ? "Waiting for " + exe + "."
                    : "Waiting for " + exe + " - start the game however you like.");
                try
                {
                    DateTime since = DateTime.UtcNow, nextHeartbeat = DateTime.UtcNow.AddSeconds(30);
                    while ((game = GameSession.FindRunning(exe)) == null)
                    {
                        if (stopWaiting)
                            throw new InvalidOperationException("Stopped waiting for the game.");

                        if (DateTime.UtcNow >= nextHeartbeat)
                        {
                            Log($"still waiting for the game ({(DateTime.UtcNow - since).TotalSeconds:F0}s).");
                            nextHeartbeat = DateTime.UtcNow.AddSeconds(30);
                        }
                        Thread.Sleep(500);
                    }
                }
                finally
                {
                    Event("waiting", false);
                }
                Log("The game started (pid " + game.Id + ").");
            }

            if (Injector.IsModuleLoaded(game, storage.InjectDll))
            {
                Log("The bootstrap is already in that process - nothing to inject.");
                return;
            }

            Working("game", "Injecting into the game.");
            if (!GameSession.WaitUntilReady(game, TimeSpan.FromMinutes(2), out string reason, Log))
                throw new InvalidOperationException("The game never became ready: " + reason + ".");

            try
            {
                Injector.Inject(game, storage.InjectDll);
            }
            catch (InjectionException ex) when (ex.AccessDenied && !ElevatedInjection.IsElevated)
            {
                // A game nobody expected to be elevated, that is: the one already running is found by
                // the helper at once.
                Log("The game runs as administrator.");
                AttachElevated(storage, exe, startUri: null);
                return;
            }
            Log("Injected. The bootstrap's own account is in " + Path.Combine(storage.Bin, "bugtopia_inject.log"));
        }

        /// <summary>
        /// Whether the injection will need administrator rights: the game already running says so
        /// itself, by refusing to be opened; one not yet started is judged by its build.
        /// </summary>
        private static bool NeedsElevation(GameInstall install, string exe)
        {
            if (ElevatedInjection.IsElevated)
                return false;

            Process running = GameSession.FindRunning(exe);
            if (running != null)
                return !Injector.CanOpen(running);
            return install?.RunsElevated == true;
        }

        /// <summary>
        /// <see cref="Attach"/>, with the waiting and the injection done by a copy of the launcher
        /// running as administrator (<see cref="ElevatedInjection"/>): Windows asks first, then the
        /// client is asked to start the game, and the helper's log is relayed here until it is done.
        /// Stop waiting reaches the helper through a file, since this process cannot signal one with
        /// more rights than its own.
        /// </summary>
        private void AttachElevated(StorageLayout storage, string exe, string startUri)
        {
            Log("The game runs as administrator, so loading the mod into it needs administrator rights " +
                "as well - Windows will ask.");
            Working("game", "Waiting for administrator rights.");
            Process helper = ElevatedInjection.Start(exe, storage);
            Log("Waiting and injecting as administrator (pid " + helper.Id + ").");

            long position = 0;
            try
            {
                if (startUri != null && GameSession.FindRunning(exe) == null)
                {
                    GameSession.StartThroughClient(startUri);
                    Log("Asked TapTap to start the game: " + startUri);
                }

                stopWaiting = false;
                Event("waiting", true);
                Working("game", startUri != null ? "TapTap is starting the game." : "Waiting for the game to start.");
                try
                {
                    bool stopRequested = false;
                    while (!helper.WaitForExit(300))
                    {
                        ElevatedInjection.ForwardLog(storage, ref position, Log);
                        if (stopWaiting && !stopRequested)
                        {
                            ElevatedInjection.RequestStop(storage);
                            stopRequested = true;
                        }
                    }
                    ElevatedInjection.ForwardLog(storage, ref position, Log);
                }
                finally
                {
                    Event("waiting", false);
                }
            }
            catch (Exception)
            {
                // Never leave an administrator process waiting for a game behind a launch that failed.
                ElevatedInjection.RequestStop(storage);
                throw;
            }

            int result = helper.ExitCode;
            ElevatedInjection.Cleanup(storage);
            if (result == ElevatedInjection.ResultStopped)
                throw new InvalidOperationException("Stopped waiting for the game.");
            if (result != ElevatedInjection.ResultInjected)
            {
                throw new InvalidOperationException(
                    "The injection as administrator failed - the lines above say why, and " +
                    ElevatedInjection.LogFile(storage) + " keeps them.");
            }
            Log("Injected. The bootstrap's own account is in " + Path.Combine(storage.Bin, "bugtopia_inject.log"));
        }

        /// <summary>
        /// This launcher, as <see cref="StorageLayout.CarriedStamp"/> records it: version and commit,
        /// and the flavour. The flavour is part of it because offline and offline-nolink of one version
        /// carry different mods - moving between them has to swap the DLL, which the version alone
        /// would not.
        /// </summary>
        private static string LauncherIdentity => HeartopiaMod.ModBuildVersion.Informational + " " + LauncherFlavour;

#if BUGTOPIA_ONLINE
        private const string LauncherFlavour = "online";
#elif BUGTOPIA_NOLINK
        private const string LauncherFlavour = "offline-nolink";
#else
        private const string LauncherFlavour = "offline";
#endif

        private static string ReadCarriedStamp(StorageLayout storage)
        {
            try
            {
                return File.Exists(storage.CarriedStamp) ? File.ReadAllText(storage.CarriedStamp).Trim() : null;
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
            {
                return null;   // unreadable counts as unknown: the files are written, as for a new launcher
            }
        }

        private void WriteCarriedStamp(StorageLayout storage)
        {
            try
            {
                Directory.CreateDirectory(storage.Bin);
                File.WriteAllText(storage.CarriedStamp, LauncherIdentity + Environment.NewLine);
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
            {
                Log("Could not record the launcher version in storage: " + ex.Message);
            }
        }

        /// <summary>The files this exe carries, written into the storage tree by Prepare.</summary>
        private static IEnumerable<PayloadFile> CarriedFiles()
        {
            Assembly self = typeof(Api).Assembly;
            yield return PayloadFile.FromResource(self, "payload.bugtopia_inject.dll",
                                                  Path.Combine("bin", StorageLayout.InjectDllName));
            yield return PayloadFile.FromResource(self, "payload.BugtopiaInterop.dll",
                                                  Path.Combine("bin", StorageLayout.InteropShimName));

            // Optional rather than branched on: an online build does not embed the mod at all, so
            // the resource is simply not there and Prepare says so and carries on. A branch would
            // be unreachable code in one flavour or the other.
            yield return PayloadFile.FromResource(self, "payload.bugtopia.dll",
                                                  Path.Combine("BepInEx", "plugins", StorageLayout.PluginName),
                                                  required: !Downloads.PluginFromGitHub);
        }

        // ---- is there a newer launcher? --------------------------------------

#if BUGTOPIA_ONLINE
        /// <summary>
        /// How long a recorded answer is trusted before asking again.
        ///
        /// Not a day, which is what this was: releases here land minutes apart, and a launcher that
        /// last looked before the newest one existed spends the next twenty-four hours certain it is
        /// current — which is exactly what happened to v2.8.6. Ten minutes is a floor against a
        /// window being opened and closed repeatedly, not a schedule; one request per start is
        /// nothing against the sixty an hour the anonymous API allows.
        /// </summary>
        private static readonly TimeSpan UpdateCheckFloor = TimeSpan.FromMinutes(10);

        /// <summary>
        /// Asks the releases page what the newest build is, and remembers the answer.
        ///
        /// Quiet by construction. It never prompts for a token - the token dialog exists for
        /// someone who asked for a download and cannot have it, not for a question the launcher
        /// asked on its own - and a refusal or an unreachable network leaves a line in the log and
        /// nothing else. Nothing is downloaded either: replacing a running exe is not something to
        /// do behind someone's back, so this only says that a newer one exists.
        /// </summary>
        /// <param name="announce">Put a line in the log when this launcher itself is out of date.</param>
        private void RefreshLatestSeen(bool announce)
        {
            bool checkedRecently = settings.LastUpdateCheck.HasValue &&
                                   DateTime.UtcNow - settings.LastUpdateCheck.Value < UpdateCheckFloor;

            if (checkedRecently)
                return;

            try
            {
                List<ModRelease> releases = GitHub.FetchReleases(settings.GitHubToken, delegate { });
                if (releases.Count == 0)
                    return;

                settings.LastUpdateCheck = DateTime.UtcNow;
                settings.LatestSeen = releases[0].Tag;
                SafeSave();

                if (announce && GitHub.IsNewer(settings.LatestSeen, HeartopiaMod.ModBuildVersion.Numeric))
                {
                    Log("A newer build is available: " + settings.LatestSeen + " (this one is " +
                        HeartopiaMod.ModBuildVersion.Numeric + "). " + GitHub.ReleasesPage);
                }
            }
            catch (Exception ex)
            {
                // An update check is not worth a word to the user, and never worth a dialog.
                Log("Update check skipped: " + ex.Message);
            }
        }

        /// <summary>The background check at startup: refresh, then tell the page what changed.</summary>
        private void CheckForUpdate()
        {
            RefreshLatestSeen(announce: true);
            PushState();
        }
#endif

        // ---- state -----------------------------------------------------------

        private void WriteState(Utf8JsonWriter w)
        {
            w.WriteStartObject();
            w.WriteString("game", settings.GameFolder ?? "");

            // Which build that folder is, and the others there are to pick from. The folder picked by
            // hand is listed too when detection did not find it, so the list always holds the current
            // one - a dropdown that cannot show what is selected reads as a bug.
            GameInstall current = CurrentInstall();
            w.WriteString("gameName", current?.Name ?? "");
            w.WriteString("edition", current?.EditionId ?? "global");
            w.WriteBoolean("hasServer", current?.HasServerChoice ?? true);
            w.WriteStartArray("installs");
            List<GameInstall> found = installs;
            if (current != null && !found.Exists(i => SamePath(i.Folder, current.Folder)))
                WriteInstall(w, current);
            foreach (GameInstall install in found)
                WriteInstall(w, install);
            w.WriteEndArray();

            w.WriteString("source", settings.BepInExSource ?? "");
            // The file the user picked, for the simple screen, which has no path field: without it
            // "an archive was chosen" and "nothing happened" look exactly alike, since UseArchive
            // leaves BepInExSource pointing at the same unpack folder every time. Falls back to the
            // source folder, which is what a Folder... pick and an older settings file leave behind.
            w.WriteString("sourcePath",
                string.IsNullOrWhiteSpace(settings.BepInExArchive)
                    ? settings.BepInExSource ?? ""
                    : settings.BepInExArchive);
            w.WriteString("storage", StorageLayout.BaseOf(string.IsNullOrWhiteSpace(settings.Storage)
                ? LauncherSettings.DefaultStorage
                : settings.Storage));
            w.WriteString("defaultStorage", LauncherSettings.DefaultStorage);
            // Where this build's tree actually is: runtime or runtime-cn under the base above.
            w.WriteString("storageRoot", StorageRoot());
            w.WriteString("version", HeartopiaMod.ModBuildVersion.Display);
            // Both are online-only. Nothing in an offline build can learn about a newer one, and
            // LatestSeen left in the settings file by an online build - the two share
            // %LocalLow%\Bugtopia\launcher.json - must not resurrect the notice or its link.
            // Written empty rather than omitted, so the page gets the same shape from both builds.
#if BUGTOPIA_ONLINE
            w.WriteString("updateVersion",
                GitHub.IsNewer(settings.LatestSeen, HeartopiaMod.ModBuildVersion.Numeric)
                    ? settings.LatestSeen
                    : "");
            w.WriteString("releasesPage", GitHub.ReleasesPage);
#else
            w.WriteString("updateVersion", "");
            w.WriteString("releasesPage", "");
#endif
            w.WriteBoolean("pluginFromGitHub", Downloads.PluginFromGitHub);
            w.WriteBoolean("downloads", Downloads.Enabled);
            w.WriteBoolean("expert", settings.Expert);
            w.WriteString("language", LauncherSettings.NormalizeLanguage(settings.Language));
            w.WriteString("uiLanguage", Localization.Active);
            w.WriteBoolean("autoLaunch", settings.AutoLaunch);
            w.WriteBoolean("waitForGame", settings.WaitForGame);
            w.WriteString("bepInExVersion", Downloads.BepInExVersion);
            w.WriteString("bepInExDescription", Downloads.BepInExDescription);
            w.WriteString("preparedFrom", settings.PreparedFrom ?? "");

            string game = settings.GameFolder;
            string unity = string.IsNullOrWhiteSpace(game) ? null : GameSession.ReadUnityVersion(game);

            // The build without links carries no address at all: the window describes the archive
            // instead of linking it. Written empty rather than omitted, so the state has one shape.
#if BUGTOPIA_NOLINK
            w.WriteBoolean("noLink", true);
            w.WriteString("bepInExUrl", "");
#else
            w.WriteBoolean("noLink", false);
            w.WriteString("bepInExUrl", Downloads.BepInExUrl);
#endif
            w.WriteBoolean("gameOk", !string.IsNullOrWhiteSpace(game) && Directory.Exists(game) && unity != null);

            bool prepared = false, hasInterop = false;
            StorageLayout storage = null;
            try
            {
                storage = RequireStorage();
                prepared = storage.IsPrepared;
                hasInterop = storage.HasInterop;
            }
            catch (Exception)
            {
            }
            w.WriteBoolean("prepared", prepared);
            w.WriteBoolean("hasUnityLibs",
                storage != null && unity != null && HasUnityLibraries(storage, unity));
            w.WriteString("unityVersion", unity ?? "");
            w.WriteBoolean("hasInterop", hasInterop);
            w.WriteBoolean("hasPlugin", storage != null && File.Exists(storage.Plugin));
            string installedMod = storage == null ? null : GitHub.InstalledVersion(storage);
            w.WriteString("pluginVersion", GitHub.DisplayVersion(installedMod) ?? "");
            w.WriteString("modUpdate", ModUpdate(installedMod) ?? "");
            w.WriteString("pinnedMod", settings.PinnedMod ?? "");
            // Compared here, not on the page: a pinned tag reads "v2.8.3" and the DLL says
            // "2.8.3+46f9cfb" - the same build, never the same string.
            w.WriteBoolean("pluginPinned", GitHub.SameVersion(settings.PinnedMod, installedMod));
            w.WriteBoolean("interopStale", hasInterop && IsInteropStale(storage, game));

            // Written empty offline, so the page gets the same shape from both builds.
            w.WriteStartArray("modReleases");
#if BUGTOPIA_ONLINE
            foreach (ModRelease release in knownReleases)
            {
                w.WriteStartObject();
                w.WriteString("tag", release.Tag);
                w.WriteString("asset", release.AssetName);
                w.WriteEndObject();
            }
#endif
            w.WriteEndArray();

            // An install already loading the mod. Reported in full rather than as a flag because the
            // page has to be able to say which folder it found and what moving it would preserve.
            ExistingInstall existing = ExistingInstall.Detect(game);
            w.WriteStartObject("existing");
            w.WriteBoolean("found", existing.Found && !(storage != null && existing.IsAdopted(storage)));
            w.WriteString("proxy", existing.ProxyName ?? "");
            w.WriteString("root", existing.BepInExRoot ?? "");
            w.WriteBoolean("melon", existing.HasMelonLoader);
            w.WriteBoolean("plugin", existing.HasPlugin);
            w.WriteBoolean("interop", existing.HasInterop);
            w.WriteEndObject();
            w.WriteBoolean("busy", busy);
            w.WriteEndObject();
        }

        /// <summary>
        /// Whether the interop assemblies are older than the game they were built from.
        ///
        /// A timestamp comparison, not the real answer: the authoritative check is an MD5 over
        /// GameAssembly.dll and every unity-libs assembly, which is BepInEx's to compute and takes a
        /// hosted runtime to ask for. This is the cheap signal that can be had on every state read,
        /// and it is right about the case that actually happens - the game updated since. The
        /// generator still does the real check on the next launch, so a wrong answer here costs a
        /// line of text, not a stale install.
        /// </summary>
        private static bool IsInteropStale(StorageLayout storage, string game)
        {
            if (storage == null || string.IsNullOrWhiteSpace(game))
                return false;

            try
            {
                return File.GetLastWriteTimeUtc(Path.Combine(game, "GameAssembly.dll")) >
                       File.GetLastWriteTimeUtc(storage.InteropHash);
            }
            catch (Exception)
            {
                return false;
            }
        }

        private static void WriteInstall(Utf8JsonWriter w, GameInstall install)
        {
            w.WriteStartObject();
            w.WriteString("folder", install.Folder);
            w.WriteString("name", install.Name);
            w.WriteString("edition", install.EditionId);
            w.WriteEndObject();
        }

        private static void WriteProfiles(Utf8JsonWriter w, ProfileInfo info)
        {
            w.WriteStartObject();
            w.WriteBoolean("available", info.Available);
            w.WriteString("active", info.Active ?? "");
            w.WriteStartArray("profiles");
            foreach (string name in info.Profiles)
                w.WriteStringValue(name);
            w.WriteEndArray();
            w.WriteEndObject();
        }

        // ---- helpers ---------------------------------------------------------

        /// <summary>
        /// Asks where to write the zip on this thread, then packs on a worker. The dialog is
        /// modal and STA; the copy itself can wait on a log the game still holds open.
        /// Cancel is not a failure: the window stays as it was.
        /// </summary>
        private void CollectLogs(string id)
        {
            if (busy)
            {
                Fail(id, "Another operation is still running.");
                return;
            }

            string dest = dialogs.PickSaveFile("Save logs", LogPack.DefaultFileName, "Zip archives", new[] { "zip" });
            if (string.IsNullOrEmpty(dest))
            {
                Reply(id, WriteState);
                return;
            }

            if (!dest.EndsWith(".zip", StringComparison.OrdinalIgnoreCase))
                dest += ".zip";

            string zipPath = dest;
            RunJob(id, "Collect logs", () =>
            {
                var games = new List<string>();
                foreach (GameInstall install in installs)
                {
                    if (!string.IsNullOrWhiteSpace(install.Folder))
                        games.Add(install.Folder);
                }
                if (!string.IsNullOrWhiteSpace(settings.GameFolder) &&
                    !games.Exists(g => SamePath(g, settings.GameFolder)))
                    games.Add(settings.GameFolder);

                string storageBase = StorageLayout.BaseOf(string.IsNullOrWhiteSpace(settings.Storage)
                    ? LauncherSettings.DefaultStorage
                    : settings.Storage);
                LogPack.Write(zipPath, storageBase, games, Log);
            });
        }

        private StorageLayout RequireStorage() => new StorageLayout(StorageRoot());

        /// <summary>
        /// Where the build being launched keeps its tree: <c>runtime</c> or <c>runtime-cn</c> under
        /// the base folder <see cref="StorageLayout.RootFor"/> derives from the storage field.
        /// </summary>
        private string StorageRoot()
        {
            string root = string.IsNullOrWhiteSpace(settings.Storage)
                ? LauncherSettings.DefaultStorage
                : settings.Storage;
            return StorageLayout.RootFor(root, CurrentInstall());
        }

        private static string Require(string value, string what)
        {
            if (string.IsNullOrWhiteSpace(value))
                throw new InvalidOperationException("Set " + what + " first.");
            return value;
        }

        private void SafeSave()
        {
            try
            {
                settings.Save();
            }
            catch (Exception ex)
            {
                Log("Could not save settings: " + ex.Message);
            }
        }

        private static string Str(JsonElement args, string name) =>
            args.ValueKind == JsonValueKind.Object && args.TryGetProperty(name, out JsonElement v) &&
            v.ValueKind == JsonValueKind.String
                ? v.GetString()
                : null;

        private static void OpenUrl(string url)
        {
            if (string.IsNullOrWhiteSpace(url))
                return;
            try
            {
                Process.Start(new ProcessStartInfo(url) { UseShellExecute = true });
            }
            catch (Exception)
            {
            }
        }

        internal void ReportUnhandled(Exception ex) => Log("Unexpected error: " + ex.Message);

        // ---- wire ------------------------------------------------------------

        private void Reply(string id, Action<Utf8JsonWriter> writeData)
        {
            send(Json(w =>
            {
                w.WriteStartObject();
                w.WriteString("id", id);
                w.WriteBoolean("ok", true);
                w.WritePropertyName("data");
                writeData(w);
                w.WriteEndObject();
            }));
        }

        private void Fail(string id, string error)
        {
            send(Json(w =>
            {
                w.WriteStartObject();
                w.WriteString("id", id);
                w.WriteBoolean("ok", false);
                w.WriteString("error", Localization.TranslateFail(error));
                w.WriteString("errorLog", error ?? "");
                w.WriteEndObject();
            }));
        }

        private void Event(string name, bool value)
        {
            send(Json(w =>
            {
                w.WriteStartObject();
                w.WriteString("event", name);
                w.WriteBoolean("value", value);
                w.WriteEndObject();
            }));
        }

        /// <summary>Everything the panel shows also goes to a file — before the mod is up there is no other account.</summary>
        private void Log(string text)
        {
            string line = DateTime.Now.ToString("HH:mm:ss") + "  " + text;
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(KnownPaths.LauncherLogFile));
                File.AppendAllText(KnownPaths.LauncherLogFile, line + Environment.NewLine);
            }
            catch (IOException)
            {
            }

            send(Json(w =>
            {
                w.WriteStartObject();
                w.WriteString("event", "log");
                w.WriteString("text", line);
                w.WriteEndObject();
            }));
        }

        private static string Json(Action<Utf8JsonWriter> write)
        {
            using var buffer = new MemoryStream();
            using (var writer = new Utf8JsonWriter(buffer))
                write(writer);
            return Encoding.UTF8.GetString(buffer.ToArray());
        }

        private static void WriteValue(Utf8JsonWriter w, string value)
        {
            if (value == null)
                w.WriteNullValue();
            else
                w.WriteStringValue(value);
        }
    }
}
