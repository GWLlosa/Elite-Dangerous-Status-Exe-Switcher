using System.Diagnostics;
using System.Text.Json;
using static System.Console;

namespace StateWatcher;

internal class Program
{
    // Matches the path shown in agent.md. Use a verbatim string with single backslashes.
    // Default status path (used if config is missing)
    private static string StatusPath = @"C:\Users\gwllo\Saved Games\Frontier Developments\Elite Dangerous\Status.json";

    // Default rules (canonical mapping of names to flag tests). The active Rules
    // array will be constructed at startup based on configuration (ordering and enabled/disabled).
    private static readonly StateRule[] DefaultRules = new[]
    {
        new StateRule("OnFootExterior", 0, (uint)FootFlags.OnFootExterior, 0, 0),
        new StateRule("OnFootStation", 0, (uint)FootFlags.OnFootInStation, 0, 0),
        new StateRule("OnFootHangar", 0, (uint)FootFlags.OnFootInHangar, 0, 0),
        new StateRule("OnFoot", 0, (uint)FootFlags.OnFoot, 0, 0),
        new StateRule("FsdJump", (uint)ShipFlags.FsdJump, 0, 0, 0),
        new StateRule("Supercruise", (uint)ShipFlags.Supercruise, 0, 0, 0),
        new StateRule("FsdCharging", (uint)ShipFlags.FsdCharging, 0, 0, 0),
        new StateRule("MassLocked", (uint)ShipFlags.FsdMassLocked, 0, 0, 0),
        new StateRule("Docked", (uint)ShipFlags.Docked, 0, 0, 0),
        new StateRule("Landed", (uint)ShipFlags.Landed, 0, 0, 0),
        new StateRule("InSRV", (uint)ShipFlags.InSrv, 0, 0, 0),
        new StateRule("InFighter", (uint)ShipFlags.InFighter, 0, 0, 0),
        new StateRule("InShip", (uint)ShipFlags.InMainShip, 0, 0, 0),
        new StateRule("Unknown", 0, 0, 0, 0),
    };

    // Active rules (populated at startup according to config ordering and enabled flags)
    private static StateRule[] Rules = Array.Empty<StateRule>();

    private static string[] AllStateExeNames = Array.Empty<string>();

    private static string? _currentState;

    static int Main(string[] args)
    {
        // Create the named mutex and take initial ownership if this instance created it.
        // This pattern prevents multiple instances from running.
        using var single = new Mutex(true, "Global\\EliteStatusWatcher_Mutex", out bool created);
        if (!created)
        {
            Error.WriteLine("Another watcher instance is already running.");
            return 2;
        }

        // Allow overriding the config file via command-line or environment variable for dev/test convenience.
        string? configPath = null;
        for (int i = 0; i < args.Length; i++)
        {
            if (args[i] == "--config" && i + 1 < args.Length)
            {
                configPath = args[i + 1];
                i++;
            }
            else if (args[i] == "--print-config")
            {
                // Will be handled after loading configuration
            }
        }
        var envCfg = Environment.GetEnvironmentVariable("STATEWATCHER_CONFIG");
        if (!string.IsNullOrWhiteSpace(envCfg)) configPath ??= envCfg;

        // Load configuration (if present) to override status path and to reorder/enable states.
        LoadConfiguration(configPath);

        WriteLine("StateWatcher starting…");
        WriteLine($"Watching: {StatusPath}");

    TryEvaluateAndApply();

        // Kill any existing stub processes from previous runs before we begin.
        KillAllStubs();

        var dir = Path.GetDirectoryName(StatusPath)!;
        var file = Path.GetFileName(StatusPath);

        using var fsw = new FileSystemWatcher(dir, file)
        {
            NotifyFilter = NotifyFilters.LastWrite | NotifyFilters.Size | NotifyFilters.CreationTime | NotifyFilters.FileName,
            IncludeSubdirectories = false,
            EnableRaisingEvents = true
        };

        var debounced = Debounce.Action(TimeSpan.FromMilliseconds(120), TryEvaluateAndApply);
        fsw.Changed += (_, __) => debounced();
        fsw.Created += (_, __) => debounced();
        fsw.Renamed += (_, __) => debounced();

        WriteLine("Press Ctrl+C to exit.");
        var quit = new ManualResetEvent(false);
        Console.CancelKeyPress += (s, e) => { e.Cancel = true; KillAllStubs(); quit.Set(); };
        quit.WaitOne();
        return 0;
    }

    private static void KillAllStubs()
    {
        try
        {
            foreach (var exe in AllStateExeNames)
            {
                var baseName = Path.GetFileNameWithoutExtension(exe);
                foreach (var p in Process.GetProcessesByName(baseName))
                {
                    try
                    {
                        if (!p.HasExited)
                        {
                            p.Kill(entireProcessTree: true);
                            p.WaitForExit(2000);
                        }
                    }
                    catch { }
                }
            }
        }
        catch { }
    }

    private static void TryEvaluateAndApply()
    {
        (uint f1, uint f2)? flags = TryReadFlags(StatusPath);
        if (flags is null) return;
        var (flags1, flags2) = flags.Value;

        var match = Rules.First(r => r.Matches(flags1, flags2));
        var nextState = match.Name;

        if (!string.Equals(nextState, _currentState, StringComparison.OrdinalIgnoreCase))
        {
            WriteLine($"State change: '{_currentState ?? "<none>"}' → '{nextState}'");
            ApplyState(nextState);
            _currentState = nextState;
        }
    }

    private static void LoadConfiguration(string? explicitConfigPath = null)
    {
        try
        {
            // Resolve config file path precedence:
            // 1. explicitConfigPath (from --config)
            // 2. environment variable STATEWATCHER_CONFIG
            // 3. the app base directory (deployed config)
            string? cfgFile = null;
            if (!string.IsNullOrWhiteSpace(explicitConfigPath)) cfgFile = explicitConfigPath;
            else
            {
                var env = Environment.GetEnvironmentVariable("STATEWATCHER_CONFIG");
                if (!string.IsNullOrWhiteSpace(env)) cfgFile = env;
            }
            if (string.IsNullOrWhiteSpace(cfgFile)) cfgFile = Path.Combine(AppContext.BaseDirectory, "statewatcher.json");
            WatcherConfig? cfg = null;
            if (File.Exists(cfgFile))
            {
                var json = File.ReadAllText(cfgFile);
                cfg = JsonSerializer.Deserialize<WatcherConfig>(json, new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
            }

            WriteLine($"Using config file: {cfgFile}");

            if (!string.IsNullOrWhiteSpace(cfg?.StatusPath))
            {
                StatusPath = cfg.StatusPath!;
            }

            // Build ordered rules according to config States ordering and enabled flags.
            var list = new List<StateRule>();
            if (cfg?.States != null && cfg.States.Length > 0)
            {
                // Treat the config list as the authoritative ordered list. Only include enabled states.
                foreach (var s in cfg.States)
                {
                    var found = DefaultRules.FirstOrDefault(r => r.Name.Equals(s.Name, StringComparison.OrdinalIgnoreCase));
                    if (found is null)
                    {
                        WriteLine($"Warning: config state '{s.Name}' not found in default rules; skipping.");
                        continue;
                    }
                    if (s.Enabled)
                    {
                        list.Add(found);
                    }
                }
            }
            else
            {
                // No config states provided: fall back to default rules (preserve original behavior).
                list.AddRange(DefaultRules);
            }

            Rules = list.ToArray();
            AllStateExeNames = Rules
                .Select(r => r.Name)
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .Select(n => Path.GetFileNameWithoutExtension(n) + ".exe")
                .ToArray();
        }
        catch (Exception ex)
        {
            Error.WriteLine($"Failed to load configuration: {ex.Message}");
            // Fall back to defaults
            Rules = DefaultRules;
            AllStateExeNames = Rules.Select(r => r.Name).Distinct(StringComparer.OrdinalIgnoreCase).Select(n => Path.GetFileNameWithoutExtension(n) + ".exe").ToArray();
        }
    }

    private static (uint, uint)? TryReadFlags(string path)
    {
        for (int i = 0; i < 8; i++)
        {
            try
            {
                using var fs = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
                using var sr = new StreamReader(fs);
                var json = sr.ReadToEnd();
                var payload = JsonSerializer.Deserialize<StatusPayload>(json, new JsonSerializerOptions
                {
                    PropertyNameCaseInsensitive = true
                });
                if (payload is null) return null;
                var f1 = payload.Flags ?? 0u;
                var f2 = payload.Flags2 ?? 0u;
                return (f1, f2);
            }
            catch (IOException) { Thread.Sleep(10 * (i + 1)); }
            catch (UnauthorizedAccessException) { Thread.Sleep(10 * (i + 1)); }
            catch (JsonException jx)
            {
                Error.WriteLine($"JSON parse error: {jx.Message}");
                return null;
            }
        }
        return null;
    }

    private static void ApplyState(string stateName)
    {
        // Store the current foreground window
        var prevForeground = Win32.GetForegroundWindow();
        uint prevThreadId = 0;
        if (prevForeground != IntPtr.Zero)
        {
            prevThreadId = Win32.GetWindowThreadProcessId(prevForeground, out _);
        }

        // Kill all other state stubs
        foreach (var exe in AllStateExeNames)
        {
            var baseName = Path.GetFileNameWithoutExtension(exe);
            if (baseName.Equals(stateName, StringComparison.OrdinalIgnoreCase)) continue;
            foreach (var p in Process.GetProcessesByName(baseName))
            {
                try
                {
                    if (!p.HasExited)
                    {
                        p.Kill(entireProcessTree: true);
                        p.WaitForExit(2000);
                    }
                }
                catch { }
            }
        }

        var desiredBase = stateName;
        Process? newProcess = null;

        if (!Process.GetProcessesByName(desiredBase).Any())
        {
            try
            {
                var exeName = desiredBase + ".exe";
                var localPath = Path.Combine(AppContext.BaseDirectory, exeName);
                var startInfo = new ProcessStartInfo
                {
                    FileName = File.Exists(localPath) ? localPath : exeName,
                    UseShellExecute = false,
                    CreateNoWindow = true,
                };
                newProcess = Process.Start(startInfo);
            }
            catch (Exception ex)
            {
                Error.WriteLine($"Failed to start {stateName}.exe: {ex.Message}");
                return;
            }
        }

        if (newProcess != null)
        {
            // Give the process a moment to create its window; keep trying for a short period.
            Thread.Sleep(100);

            try
            {
                // Wait for the process to become idle if possible, but don't fail on exceptions.
                try { newProcess.WaitForInputIdle(500); } catch { /* ignore - some processes may not support this */ }

                // Poll for a MainWindowHandle for up to 2 seconds.
                int waited = 0;
                while (!newProcess.HasExited && newProcess.MainWindowHandle == IntPtr.Zero && waited < 2000)
                {
                    Thread.Sleep(100);
                    waited += 100;
                    try { newProcess.Refresh(); } catch { }
                }

                if (newProcess.HasExited || newProcess.MainWindowHandle == IntPtr.Zero)
                {
                    // No window created for this process; skip focus attempt.
                    Error.WriteLine($"No GUI window found for '{stateName}' (pid {newProcess.Id}); skipping focus.");
                    return;
                }

                // We have a window handle; perform the attach/focus dance.
                var currentThreadId = Win32.GetCurrentThreadId();
                var newThreadId = Win32.GetWindowThreadProcessId(newProcess.MainWindowHandle, out _);

                bool attachedCurrent = false;
                bool attachedPrev = false;
                try
                {
                    if (currentThreadId != newThreadId)
                    {
                        attachedCurrent = Win32.AttachThreadInput(currentThreadId, newThreadId, true);
                    }
                    if (prevThreadId != 0 && prevThreadId != newThreadId)
                    {
                        attachedPrev = Win32.AttachThreadInput(prevThreadId, newThreadId, true);
                    }

                    Win32.ShowWindow(newProcess.MainWindowHandle, Win32.SW_SHOW);
                    Win32.SetForegroundWindow(newProcess.MainWindowHandle);

                    // Small delay to ensure window gets focus
                    Thread.Sleep(50);

                    if (prevForeground != IntPtr.Zero)
                    {
                        Win32.SetForegroundWindow(prevForeground);
                    }
                }
                finally
                {
                    if (attachedCurrent)
                    {
                        Win32.AttachThreadInput(currentThreadId, newThreadId, false);
                    }
                    if (attachedPrev)
                    {
                        Win32.AttachThreadInput(prevThreadId, newThreadId, false);
                    }
                }
            }
            catch (Exception ex)
            {
                Error.WriteLine($"Window focus operation failed: {ex.Message}");
            }
        }
    }
}
