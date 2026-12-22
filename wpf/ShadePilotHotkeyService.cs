using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using DisplayPresetPrototype;

namespace ShadePilotWpf
{
    // Shared by the standalone window and the headless Runtime. UI windows never own hotkey lifetime.
    internal sealed class ShadePilotHotkeyService : IDisposable
    {
        private const int StyleBase = 3000;
        private const int Restore = 2199;
        private const int Cycle = 2198;
        private const int Original = 2197;

        private readonly StyleSettingsStore styles;
        private readonly AppSettingsStore settings;
        private readonly Action<StylePresetData> applyPreset;
        private readonly Action restore;
        private readonly Action cycle;
        private readonly Action toggleOriginal;
        private readonly Func<bool> isPaused;
        private readonly Dictionary<int, StylePresetData> presetActions = new();
        private readonly Dictionary<string, string> statuses = new(StringComparer.OrdinalIgnoreCase);
        private readonly List<int> registered = new();
        private IntPtr hwnd;

        public ShadePilotHotkeyService(
            StyleSettingsStore styles,
            AppSettingsStore settings,
            Action<StylePresetData> applyPreset,
            Action restore,
            Action cycle,
            Action toggleOriginal,
            Func<bool>? isPaused = null)
        {
            this.styles = styles;
            this.settings = settings;
            this.applyPreset = applyPreset;
            this.restore = restore;
            this.cycle = cycle;
            this.toggleOriginal = toggleOriginal;
            this.isPaused = isPaused ?? (() => false);
        }

        public int RegisteredCount => registered.Count;
        public IReadOnlyDictionary<string, string> Statuses => statuses;
        public string Summary => statuses.Values.Any(value => value.StartsWith("注册失败", StringComparison.Ordinal))
            ? string.Join("；", statuses.Where(pair => pair.Value.StartsWith("注册失败", StringComparison.Ordinal)).Select(pair => pair.Key + "：" + pair.Value))
            : $"后台快捷键已注册 {registered.Count} 项；Runtime 停止前保持有效。";

        public void Attach(IntPtr window)
        {
            hwnd = window;
            Register();
        }

        public void Register()
        {
            Unregister();
            statuses.Clear();
            if (hwnd == IntPtr.Zero)
            {
                StartupLog.Write("[HOTKEY] registration skipped: HWND=0");
                return;
            }

            var id = StyleBase;
            foreach (var preset in styles.Items ?? new List<StylePresetData>())
            {
                if (preset.HotkeyKey == 0) { id++; statuses[preset.Name] = "未设置"; continue; }
                RegisterOne(++id, preset.HotkeyModifiers, preset.HotkeyKey, preset.Name, preset);
            }
            RegisterOne(Restore, styles.RestoreHotkeyModifiers, styles.RestoreHotkeyKey, "恢复原始画面", null);
            RegisterOne(Cycle, styles.CycleHotkeyModifiers, styles.CycleHotkeyKey, "循环切换", null);
            RegisterOne(Original, settings.HoldOriginalModifiers, settings.HoldOriginalKey, "切换原画", null);
        }

        public bool HandleHotkey(int id)
        {
            if (isPaused()) return true;
            if (presetActions.TryGetValue(id, out var preset)) { applyPreset(preset); return true; }
            if (id == Restore) { restore(); return true; }
            if (id == Cycle) { cycle(); return true; }
            if (id == Original) { toggleOriginal(); return true; }
            return false;
        }

        public void Unregister()
        {
            if (hwnd != IntPtr.Zero)
                foreach (var id in registered) MonitorApi.UnregisterHotKey(hwnd, id);
            registered.Clear();
            presetActions.Clear();
        }

        private void RegisterOne(int id, uint modifiers, int key, string name, StylePresetData? preset)
        {
            if (key == 0) { statuses[name] = "未设置"; return; }
            if (MonitorApi.RegisterHotKey(hwnd, id, modifiers | 0x4000u, (uint)key))
            {
                registered.Add(id);
                if (preset is not null) presetActions[id] = preset;
                statuses[name] = "已注册，可在后台使用";
                StartupLog.Write($"[HOTKEY] {name} key={(System.Windows.Forms.Keys)key} registered id={id} hwnd=0x{hwnd.ToInt64():X} thread={Environment.CurrentManagedThreadId}");
            }
            else
            {
                var error = Marshal.GetLastWin32Error();
                statuses[name] = "注册失败，Win32 错误 " + error;
                StartupLog.Write($"[HOTKEY] {name} key={(System.Windows.Forms.Keys)key} failed win32={error} id={id} hwnd=0x{hwnd.ToInt64():X} thread={Environment.CurrentManagedThreadId}");
            }
        }

        public void Dispose() => Unregister();
    }
}
