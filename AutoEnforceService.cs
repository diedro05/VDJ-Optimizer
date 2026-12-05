using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Win32;

namespace VirtualDJPerformanceOptimizer
{
    public sealed class OptimizerState
    {
        public bool AutoWatchEnabled { get; set; } = true;
        public bool StartWithWindows { get; set; } = false;
        public int AssignedThreads { get; set; } = 6;
        public string PriorityName { get; set; } = "AboveNormal";
        public string ActiveProfileName { get; set; } = "En Vivo / Cero Picos";
        public string VdjExePath { get; set; } = @"C:\Program Files\VirtualDJ\virtualdj.exe";
        public string SettingsXmlPath { get; set; } = VdjConfigEngine.GetDefaultSettingsXmlPath();
        public string Language { get; set; } = "en";
    }

    public sealed class ProcessApplyDetail
    {
        public int Pid { get; init; }
        public bool AffinityOk { get; init; }
        public string? AffinityError { get; init; }
        public bool PriorityOk { get; init; }
        public string? PriorityError { get; init; }
        public bool GeneralErrorOccurred { get; init; }
        public string? GeneralError { get; init; }

        public bool AnySuccess => AffinityOk || PriorityOk;
        public bool FullSuccess => AffinityOk && PriorityOk && !GeneralErrorOccurred;
    }

    public sealed class ApplyResult
    {
        public List<ProcessApplyDetail> Details { get; } = new();
        public int ProcessCount => Details.Count;
        public int SuccessCount => Details.Count(d => d.AnySuccess);
        public int FullSuccessCount => Details.Count(d => d.FullSuccess);
        public bool FullSuccess => ProcessCount > 0 && FullSuccessCount == ProcessCount;

        public string FormatSummary(int threads, string priorityName)
        {
            bool en = Localization.IsEnglish;
            if (ProcessCount == 0)
            {
                return en
                    ? $"Rule ready ({threads} threads / {priorityName}). VirtualDJ is not currently running."
                    : $"Regla lista ({threads} hilos / {priorityName}). VirtualDJ no está abierto actualmente.";
            }

            var issues = new List<string>();
            foreach (var d in Details)
            {
                if (!string.IsNullOrWhiteSpace(d.GeneralError))
                    issues.Add($"PID {d.Pid}: {d.GeneralError}");
                else
                {
                    if (!d.AffinityOk && !string.IsNullOrWhiteSpace(d.AffinityError))
                        issues.Add(en
                            ? $"PID {d.Pid} affinity failed ({d.AffinityError})"
                            : $"PID {d.Pid} afinidad falló ({d.AffinityError})");
                    if (!d.PriorityOk && !string.IsNullOrWhiteSpace(d.PriorityError))
                        issues.Add(en
                            ? $"PID {d.Pid} priority failed ({d.PriorityError})"
                            : $"PID {d.Pid} prioridad falló ({d.PriorityError})");
                }
            }

            if (issues.Count == 0)
            {
                return en
                    ? $"Applied to {FullSuccessCount} VirtualDJ process(es) ({threads} threads / {priorityName})."
                    : $"Aplicado a {FullSuccessCount} proceso(s) de VirtualDJ ({threads} hilos / {priorityName}).";
            }

            if (SuccessCount > 0)
            {
                return en
                    ? $"Partially applied ({SuccessCount}/{ProcessCount} processes): {string.Join("; ", issues)}"
                    : $"Aplicado parcialmente ({SuccessCount}/{ProcessCount} procesos): {string.Join("; ", issues)}";
            }

            return en
                ? $"Failed on {ProcessCount} VirtualDJ process(es): {string.Join("; ", issues)}"
                : $"Falló en {ProcessCount} proceso(s) de VirtualDJ: {string.Join("; ", issues)}";
        }
    }

    public sealed class AutoEnforceService : IDisposable
    {
        private const string RunRegistryKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
        private const string AppRunName = "VDJOptimizer";

        public static readonly string StateFolder = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "VirtualDJOptimizer");

        private static readonly string StateFilePath = Path.Combine(StateFolder, "state.json");
        private static readonly string CustomProfilePath = Path.Combine(StateFolder, "mi_perfil_vdj.json");

        private readonly HashSet<int> _configuredPids = new();
        private CancellationTokenSource? _watcherCts;
        private Task? _watcherTask;

        public OptimizerState State { get; private set; }
        public event Action<string>? StatusUpdated;
        public event Action? VirtualDjExited;

        public AutoEnforceService()
        {
            State = LoadState();
        }

        public static OptimizerState LoadState()
        {
            try
            {
                if (File.Exists(StateFilePath))
                {
                    string json = File.ReadAllText(StateFilePath);
                    var loaded = JsonSerializer.Deserialize<OptimizerState>(json);
                    if (loaded != null)
                        return loaded;
                }
            }
            catch { }
            return new OptimizerState();
        }

        public void SaveState()
        {
            try
            {
                Directory.CreateDirectory(StateFolder);
                string json = JsonSerializer.Serialize(State, new JsonSerializerOptions { WriteIndented = true });
                File.WriteAllText(StateFilePath, json);
            }
            catch { }
        }

        public void SetLanguage(string lang)
        {
            State.Language = string.Equals(lang, "en", StringComparison.OrdinalIgnoreCase) ? "en" : "es";
            Localization.SetLanguage(State.Language);
            SaveState();
        }

        public void SaveCustomProfile(VdjPerformanceProfile profile)
        {
            Directory.CreateDirectory(StateFolder);
            string json = JsonSerializer.Serialize(profile, new JsonSerializerOptions { WriteIndented = true });
            File.WriteAllText(CustomProfilePath, json);
        }

        public VdjPerformanceProfile? LoadCustomProfile()
        {
            if (!File.Exists(CustomProfilePath))
                return null;

            string json = File.ReadAllText(CustomProfilePath);
            return JsonSerializer.Deserialize<VdjPerformanceProfile>(json);
        }

        public ApplyResult UpdateRule(int threads, string priorityName, string profileName, string vdjExePath, string settingsXmlPath, bool autoWatch)
        {
            int maxThreads = Math.Min(64, Environment.ProcessorCount);
            State.AssignedThreads = Math.Clamp(threads, 1, maxThreads);
            State.PriorityName = priorityName;
            State.ActiveProfileName = profileName;
            if (!string.IsNullOrWhiteSpace(vdjExePath))
                State.VdjExePath = vdjExePath;
            if (!string.IsNullOrWhiteSpace(settingsXmlPath))
                State.SettingsXmlPath = settingsXmlPath;
            State.AutoWatchEnabled = autoWatch;

            SaveState();

            _configuredPids.Clear();
            ApplyResult result = ApplyToRunningInstances();

            if (State.AutoWatchEnabled)
                StartWatcher();
            else
                StopWatcher();

            return result;
        }

        public void StartWatcher()
        {
            if (_watcherTask != null && !_watcherTask.IsCompleted)
                return;

            _watcherCts = new CancellationTokenSource();
            CancellationToken ct = _watcherCts.Token;

            _watcherTask = Task.Run(async () =>
            {
                bool hadRunningVdj = Process.GetProcessesByName("virtualdj").Length > 0;
                using var timer = new PeriodicTimer(TimeSpan.FromMilliseconds(1500));
                while (await timer.WaitForNextTickAsync(ct))
                {
                    try
                    {
                        Process[] processes = Process.GetProcessesByName("virtualdj");
                        var alivePids = new HashSet<int>(processes.Select(p => p.Id));
                        _configuredPids.RemoveWhere(pid => !alivePids.Contains(pid));

                        if (hadRunningVdj && processes.Length == 0)
                        {
                            hadRunningVdj = false;
                            VirtualDjExited?.Invoke();
                        }
                        else if (processes.Length > 0)
                        {
                            hadRunningVdj = true;
                        }

                        foreach (Process proc in processes)
                        {
                            using (proc)
                            {
                                int pid = proc.Id;
                                if (_configuredPids.Contains(pid))
                                    continue;

                                await Task.Delay(1500, ct);

                                bool en = Localization.IsEnglish;
                                string profDisplay = Localization.LocalizeProfileName(State.ActiveProfileName);
                                var detail = ApplyToProcessIdDetailed(pid);
                                if (detail.AnySuccess)
                                {
                                    _configuredPids.Add(pid);
                                    if (detail.FullSuccess)
                                    {
                                        StatusUpdated?.Invoke(en
                                            ? $"Auto-applied ({profDisplay}): {State.AssignedThreads} threads / {State.PriorityName} [PID {pid}]"
                                            : $"Auto-aplicado ({profDisplay}): {State.AssignedThreads} hilos / {State.PriorityName} [PID {pid}]");
                                    }
                                    else
                                    {
                                        string err = detail.AffinityError ?? detail.PriorityError ?? detail.GeneralError ?? (en ? "partial error" : "error parcial");
                                        StatusUpdated?.Invoke(en
                                            ? $"Partially auto-applied [PID {pid}]: {err}"
                                            : $"Auto-aplicado parcial [PID {pid}]: {err}");
                                    }
                                }
                                else
                                {
                                    string err = detail.GeneralError ?? detail.AffinityError ?? detail.PriorityError ?? (en ? "denied by Windows" : "rechazado por Windows");
                                    StatusUpdated?.Invoke(en
                                        ? $"Auto-apply failed [PID {pid}]: {err}"
                                        : $"Falló auto-aplicar [PID {pid}]: {err}");
                                }
                            }
                        }
                    }
                    catch (OperationCanceledException) { break; }
                    catch (Exception ex)
                    {
                        StatusUpdated?.Invoke(Localization.IsEnglish
                            ? $"Watcher error: {ex.Message}"
                            : $"Error en vigilante: {ex.Message}");
                    }
                }
            }, ct);
        }

        public void StopWatcher()
        {
            try
            {
                _watcherCts?.Cancel();
                _watcherCts?.Dispose();
                _watcherCts = null;
            }
            catch { }
        }

        public ApplyResult ApplyToRunningInstances()
        {
            var result = new ApplyResult();
            foreach (Process proc in Process.GetProcessesByName("virtualdj"))
            {
                using (proc)
                {
                    var detail = ApplyToProcessIdDetailed(proc.Id);
                    result.Details.Add(detail);
                    if (detail.AnySuccess)
                        _configuredPids.Add(proc.Id);
                }
            }
            return result;
        }

        public ProcessApplyDetail ApplyToProcessIdDetailed(int pid)
        {
            bool en = Localization.IsEnglish;
            try
            {
                using Process proc = Process.GetProcessById(pid);
                if (proc.HasExited)
                {
                    return new ProcessApplyDetail
                    {
                        Pid = pid,
                        GeneralErrorOccurred = true,
                        GeneralError = en ? "process already exited" : "el proceso ya cerró"
                    };
                }

                int maxThreads = Math.Min(64, Environment.ProcessorCount);
                int count = Math.Clamp(State.AssignedThreads, 1, maxThreads);
                long mask = count >= 64 ? -1L : (1L << count) - 1L;

                bool affOk = false;
                string? affErr = null;
                try
                {
                    proc.ProcessorAffinity = (IntPtr)mask;
                    affOk = true;
                }
                catch (UnauthorizedAccessException)
                {
                    affErr = en ? "access denied / insufficient permissions" : "sin permisos o acceso denegado";
                }
                catch (InvalidOperationException)
                {
                    affErr = en ? "process exited or unavailable" : "el proceso terminó o no está disponible";
                }
                catch (Exception ex)
                {
                    affErr = ex.Message;
                }

                bool prioOk = false;
                string? prioErr = null;
                try
                {
                    proc.PriorityClass = ParsePriority(State.PriorityName);
                    prioOk = true;
                }
                catch (UnauthorizedAccessException)
                {
                    prioErr = en ? "insufficient permissions to change priority" : "sin permisos para cambiar prioridad";
                }
                catch (InvalidOperationException)
                {
                    prioErr = en ? "process exited or unavailable" : "el proceso terminó o no está disponible";
                }
                catch (Exception ex)
                {
                    prioErr = ex.Message;
                }

                return new ProcessApplyDetail
                {
                    Pid = pid,
                    AffinityOk = affOk,
                    AffinityError = affErr,
                    PriorityOk = prioOk,
                    PriorityError = prioErr
                };
            }
            catch (ArgumentException)
            {
                return new ProcessApplyDetail
                {
                    Pid = pid,
                    GeneralErrorOccurred = true,
                    GeneralError = en ? "process already exited" : "el proceso ya cerró"
                };
            }
            catch (UnauthorizedAccessException)
            {
                return new ProcessApplyDetail
                {
                    Pid = pid,
                    GeneralErrorOccurred = true,
                    GeneralError = en ? "insufficient permissions to open process" : "sin permisos para abrir el proceso"
                };
            }
            catch (Exception ex)
            {
                return new ProcessApplyDetail
                {
                    Pid = pid,
                    GeneralErrorOccurred = true,
                    GeneralError = ex.Message
                };
            }
        }

        public bool ApplyToProcessId(int pid) => ApplyToProcessIdDetailed(pid).AnySuccess;

        public static async Task<(bool CleanExit, int ForcedKills, List<string> Errors)> CloseVirtualDjGracefullyAsync(
            int gracefulWaitMs = 4000,
            Action<string>? onProgress = null)
        {
            bool en = Localization.IsEnglish;
            var errors = new List<string>();
            int forcedKills = 0;

            Process[] initialProcs = Process.GetProcessesByName("virtualdj");
            if (initialProcs.Length == 0)
                return (true, 0, errors);

            foreach (var p in initialProcs)
            {
                using (p)
                {
                    try
                    {
                        if (!p.HasExited)
                        {
                            p.CloseMainWindow();
                        }
                    }
                    catch (Exception ex)
                    {
                        errors.Add(en
                            ? $"PID {p.Id}: close request warning ({ex.Message})"
                            : $"PID {p.Id}: aviso al solicitar cierre ({ex.Message})");
                    }
                }
            }

            onProgress?.Invoke(en
                ? "Requesting clean close from VirtualDJ and saving data..."
                : "Solicitando cierre limpio a VirtualDJ y guardando datos...");

            int elapsed = 0;
            const int stepMs = 200;
            while (elapsed < gracefulWaitMs)
            {
                var remaining = Process.GetProcessesByName("virtualdj");
                bool anyAlive = false;
                foreach (var r in remaining)
                {
                    using (r)
                    {
                        if (!r.HasExited)
                            anyAlive = true;
                    }
                }
                if (!anyAlive)
                    return (true, 0, errors);

                await Task.Delay(stepMs);
                elapsed += stepMs;
            }

            onProgress?.Invoke(en
                ? "VirtualDJ did not respond to clean close; forcing close..."
                : "VirtualDJ no respondió al cierre limpio; forzando cierre...");
            var lingering = Process.GetProcessesByName("virtualdj");
            foreach (var lp in lingering)
            {
                using (lp)
                {
                    try
                    {
                        if (!lp.HasExited)
                        {
                            lp.Kill();
                            lp.WaitForExit(3000);
                            forcedKills++;
                        }
                    }
                    catch (Exception ex)
                    {
                        errors.Add(en
                            ? $"PID {lp.Id}: could not close ({ex.Message})"
                            : $"PID {lp.Id}: no se pudo cerrar ({ex.Message})");
                    }
                }
            }

            bool allClosed = Process.GetProcessesByName("virtualdj").Length == 0;
            return (allClosed && forcedKills == 0, forcedKills, errors);
        }

        public static ProcessPriorityClass ParsePriority(string name) => name switch
        {
            "High" => ProcessPriorityClass.High,
            "AboveNormal" => ProcessPriorityClass.AboveNormal,
            "Normal" => ProcessPriorityClass.Normal,
            "BelowNormal" => ProcessPriorityClass.BelowNormal,
            "Idle" => ProcessPriorityClass.Idle,
            _ => ProcessPriorityClass.AboveNormal
        };

        public void SetStartWithWindows(bool enable)
        {
            State.StartWithWindows = enable;
            SaveState();

            string? exePath = Environment.ProcessPath;
            if (string.IsNullOrWhiteSpace(exePath))
                return;

            using RegistryKey? key = Registry.CurrentUser.OpenSubKey(RunRegistryKey, writable: true);
            if (key == null)
                return;

            if (enable)
                key.SetValue(AppRunName, $"\"{exePath}\" --tray");
            else if (key.GetValue(AppRunName) != null)
                key.DeleteValue(AppRunName, throwOnMissingValue: false);
        }

        public string CreateOptimizedDesktopShortcut()
        {
            string? exePath = Environment.ProcessPath;
            if (string.IsNullOrWhiteSpace(exePath))
                throw new InvalidOperationException(Localization.IsEnglish
                    ? "Could not obtain current executable path."
                    : "No se pudo obtener la ruta del ejecutable actual.");

            string desktop = Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory);
            string shortcutPath = Path.Combine(desktop, "VirtualDJ (Optimizado).lnk");

            Type? shellType = Type.GetTypeFromProgID("WScript.Shell")
                ?? throw new InvalidOperationException("WScript.Shell is not available on this system.");

            dynamic shell = Activator.CreateInstance(shellType)!;
            dynamic shortcut = shell.CreateShortcut(shortcutPath);
            shortcut.TargetPath = exePath;
            shortcut.Arguments = "--launch";
            shortcut.WorkingDirectory = Path.GetDirectoryName(exePath);
            shortcut.Description = Localization.IsEnglish
                ? "Launches VirtualDJ with optimized CPU threads and priority"
                : "Inicia VirtualDJ con hilos de CPU y prioridad optimizados";

            if (File.Exists(State.VdjExePath))
                shortcut.IconLocation = $"{State.VdjExePath},0";

            shortcut.Save();
            return shortcutPath;
        }

        public void Dispose() => StopWatcher();
    }
}
