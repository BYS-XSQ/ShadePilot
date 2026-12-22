using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Threading;
using DisplayPresetPrototype;

namespace ShadePilotWpf
{
    internal sealed class ShadePilotRuntimeHost : IDisposable
    {
        private const int StyleBase = 3000;
        private const int Restore = 2199;
        private const int Cycle = 2198;
        private const int Original = 2197;
        private const int WmHotkey = 0x0312;

        private readonly List<PhysicalDisplay> displays = new List<PhysicalDisplay>();
        private readonly SessionRecoveryManager recovery = new SessionRecoveryManager();
        private readonly GammaRampController gamma = new GammaRampController();
        private readonly FullscreenColorController softwareColor = new FullscreenColorController();
        private readonly StyleSettingsStore styles = StyleSettingsStore.Load();
        private readonly AppSettingsStore settings = AppSettingsStore.Load();
        private readonly Dictionary<int, StylePresetData> hotkeys = new Dictionary<int, StylePresetData>();
        private readonly List<int> registered = new List<int>();
        private HwndSource source;
        private RuntimeControlEndpoint endpoint;
        private StudioRuntimeSessionClient studioSession;
        private ShadePilotHotkeyService hotkeyService;
        private AniPilotEventClient aniPilotEvents;
        private readonly RuntimeLaunchOptions launchOptions;
        private bool paused;
        private bool disposed;
        private int cycleIndex = -1;
        private string currentPresetName = string.Empty;

        public ShadePilotRuntimeHost(RuntimeLaunchOptions launchOptions)
        {
            this.launchOptions = launchOptions ?? throw new ArgumentNullException(nameof(launchOptions));
        }

        public async Task StartAsync()
        {
            StartupLog.Write("[RUNTIME] Core initialization begin");
            source = new HwndSource(new HwndSourceParameters("ShadePilot.Runtime")
            {
                Width = 1,
                Height = 1,
                PositionX = -32000,
                PositionY = -32000,
                WindowStyle = unchecked((int)0x80000000), // WS_POPUP; deliberately excludes WS_VISIBLE.
                ExtendedWindowStyle = 0x00000080 // WS_EX_TOOLWINDOW; keep the message-only host out of Alt+Tab.
            });
            source.AddHook(Hook);
            try
            {
                var found = await Task.Run(() =>
                {
                    var result = MonitorApi.Enumerate();
                    foreach (var display in result)
                    {
                        try { display.Refresh(); } catch { display.MarkProbeFailed(); }
                    }
                    return result;
                });
                displays.AddRange(found);
                if (recovery.HasDirtySession)
                {
                    if (!recovery.RestoreDirtySession(displays, gamma, softwareColor, out var error))
                        throw new InvalidOperationException("上次 ShadePilot 会话未能安全恢复：" + error);
                }
                recovery.BeginSession(displays, gamma);
                aniPilotEvents = new AniPilotEventClient();
                hotkeyService = new ShadePilotHotkeyService(
                    styles, settings,
                    preset => ApplyPresetAsync(preset),
                    RestoreStyle,
                    CycleStyles,
                    RestoreStyle,
                    () => paused);
                hotkeyService.Attach(source.Handle);
                endpoint = new RuntimeControlEndpoint("shadepilot", HandleCommand);
                endpoint.Start();
                StartupLog.Write("[RUNTIME] Core initialization success");
                studioSession = new StudioRuntimeSessionClient(launchOptions, HandleCommand);
                await studioSession.ConnectAsync();
                StartupLog.Write("[RUNTIME] Ready");
            }
            catch (Exception ex)
            {
                StartupLog.Write("[RUNTIME] Start failed", ex);
                Dispose();
                throw;
            }
        }

        private RuntimeControlResponse HandleCommand(string command)
        {
            if ((command ?? string.Empty).StartsWith("saturation:", StringComparison.OrdinalIgnoreCase))
            {
                if (!int.TryParse(command["saturation:".Length..], out var saturation)) return RuntimeControlResponse.Failed("饱和度参数无效。");
                try
                {
                    var normalized = Math.Max(0, Math.Min(100, saturation));
                    if (normalized == 50) softwareColor.Restore();
                    else { softwareColor.Apply(normalized * 2); recovery.SetSoftwareColorMayBeActive(true); }
                    return RuntimeControlResponse.Running(paused ? "paused" : "running");
                }
                catch (Exception ex) { return RuntimeControlResponse.Failed(ex.Message); }
            }
            if (string.Equals(command, "filter-state:enabled", StringComparison.OrdinalIgnoreCase))
            {
                aniPilotEvents?.SetFilterEnabled(true);
                return RuntimeControlResponse.Running(paused ? "paused" : "running");
            }
            if (string.Equals(command, "filter-state:disabled", StringComparison.OrdinalIgnoreCase))
            {
                aniPilotEvents?.SetFilterEnabled(false);
                return RuntimeControlResponse.Running(paused ? "paused" : "running");
            }
            switch ((command ?? string.Empty).Trim().ToLowerInvariant())
            {
                case "status": return RuntimeControlResponse.Running(paused ? "paused" : "running");
                case "pause": paused = true; return RuntimeControlResponse.Running("paused");
                case "resume": paused = false; return RuntimeControlResponse.Running("running");
                case "stop":
                    Application.Current.Dispatcher.BeginInvoke(new Action(() => Application.Current.Shutdown()));
                    return RuntimeControlResponse.Running("stopping");
                default: return RuntimeControlResponse.Failed("未知 Runtime 命令。");
            }
        }


        private IntPtr Hook(IntPtr hwnd, int message, IntPtr wParam, IntPtr lParam, ref bool handled)
        {
            if (message == WmHotkey)
            {
                handled = true;
                hotkeyService?.HandleHotkey(wParam.ToInt32());
            }
            return IntPtr.Zero;
        }

        private void CycleStyles()
        {
            var available = (styles.CyclePresetNames ?? new List<string>())
                .Select(name => styles.Items?.Find(preset => string.Equals(preset.Name, name, StringComparison.OrdinalIgnoreCase)))
                .Where(preset => preset is not null).ToList();
            if (available.Count == 0) return;
            var currentIndex = available.FindIndex(preset => string.Equals(preset.Name, currentPresetName, StringComparison.OrdinalIgnoreCase));
            if (currentIndex >= 0) cycleIndex = currentIndex;
            var nextIndex = (cycleIndex + 1) % available.Count;
            var nextPreset = available[nextIndex];
            StartupLog.Write($"[HOTKEY] F2 triggered\n[FILTER] CurrentPreset={currentPresetName} CurrentIndex={cycleIndex}\n[FILTER] NextPreset={nextPreset.Name} NextIndex={nextIndex}");
            cycleIndex = nextIndex;
            ApplyPresetAsync(nextPreset);
        }

        private async void ApplyPresetAsync(StylePresetData preset)
        {
            if (preset == null || displays.Count == 0) return;
            try
            {
                var targets = settings.SyncAllDisplays
                    ? displays.Select(x => x.DisplayDeviceName).Where(x => !string.IsNullOrWhiteSpace(x)).Distinct().ToList()
                    : new List<string> { displays[0].DisplayDeviceName };
                await Task.Run(() =>
                {
                    foreach (var target in targets)
                        gamma.ApplyToTarget(target, preset.Shadows, preset.Highlights, preset.Midtones,
                            preset.BlackPoint, preset.WhitePoint, preset.ContrastPivot, preset.Temperature,
                            preset.Tint, preset.Vibrance, preset.Exposure, preset.ShadowRange,
                            preset.HighlightRange, preset.TransitionSoftness);
                });
                var saturation = Math.Max(0, Math.Min(100, preset.Saturation));
                if (settings.SaturationBackend == 2 && saturation != 50)
                {
                    softwareColor.Apply(saturation * 2);
                    recovery.SetSoftwareColorMayBeActive(true);
                }
                currentPresetName = preset.Name ?? string.Empty;
                aniPilotEvents?.SetFilterEnabled(true);
                StartupLog.Write($"[FILTER] Apply result=success CurrentPreset={currentPresetName} CurrentIndex={cycleIndex}");
            }
            catch (Exception ex) { StartupLog.Write("Runtime preset failed", ex); }
        }

        private void RestoreStyle()
        {
            var gammaRestored = true;
            var softwareColorRestored = true;
            try { gamma.RestoreAll(); } catch (Exception ex) { gammaRestored = false; StartupLog.Write("Runtime restore failed", ex); }
            try { softwareColor.Restore(); recovery.SetSoftwareColorMayBeActive(false); } catch { softwareColorRestored = false; }
            if (gammaRestored && softwareColorRestored) aniPilotEvents?.SetFilterEnabled(false);
        }

        public void Dispose()
        {
            if (disposed) return;
            disposed = true;
            studioSession?.Dispose();
            endpoint?.Dispose();
            hotkeyService?.Dispose();
            RestoreStyle();
            if (recovery.HasDirtySession)
            {
                try
                {
                    if (recovery.RestoreCurrentSession(displays, gamma, softwareColor, out _)) recovery.MarkClean();
                }
                catch { }
            }
            foreach (var display in displays) display.Dispose();
            try { softwareColor.Dispose(); } catch { }
            source?.RemoveHook(Hook);
            source?.Dispose();
            aniPilotEvents?.Dispose();
        }
    }
}
