using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Documents;
using System.Windows.Media;

namespace ShadePilotWpf
{
    internal static class UiLanguage
    {
        public const string Chinese = "zh-CN";
        public const string English = "en-US";

        // The WPF surface is currently authored in XAML and code-behind rather
        // than resource bindings. Keeping the small UI vocabulary here lets us
        // add a language switch without touching display-control or preset data.
        static readonly Dictionary<string, string> EnglishText = new(StringComparer.Ordinal)
        {
            ["界面主题"] = "Theme", ["语言"] = "Language", ["简体中文"] = "Chinese",
            ["功能板块"] = "Sections", ["显示控制"] = "Display", ["画面风格"] = "Picture style",
            ["WPF 迁移版"] = "External display control", ["外部显示控制"] = "External display control",
            ["准星"] = "Crosshair", ["工具中心"] = "Tools", ["外部显示控制\n不注入游戏 · 不叠加画面"] = "External display control\nNo game injection · No overlay",
            ["显示器硬件参数与多屏同步设置"] = "Monitor controls and multi-display sync",
            ["显示器"] = "Display", ["重新检测"] = "Refresh", ["亮度"] = "Brightness", ["对比度"] = "Contrast",
            ["饱和度"] = "Saturation", ["饱和度后端"] = "Saturation backend", ["自动选择"] = "Automatic",
            ["显示器 DDC/CI"] = "Monitor DDC/CI", ["Windows 软件色彩"] = "Windows software color",
            ["拖动时实时应用"] = "Apply while dragging", ["同步所有显示器画面风格"] = "Sync style to all displays",
            ["应用全部"] = "Apply all", ["恢复启动值"] = "Restore startup values", ["参数已应用并回读确认。"] = "Parameters applied and read back.",
            ["预设、明暗曲线与色彩参数微调"] = "Presets, tone curve, and color controls",
            ["简约调整"] = "Simple adjustment", ["深度调整"] = "Advanced adjustment",
            ["用容易理解的方式调整画面感受，修改会实时预览。"] = "Adjust the look in simple terms with a live preview.",
            ["当前风格预设"] = "Current style preset", ["应用预设"] = "Apply preset", ["风格起点"] = "Style starting point",
            ["自然"] = "Natural", ["明亮"] = "Bright", ["暗部增强"] = "Shadow lift", ["鲜艳"] = "Vivid", ["清晰"] = "Clear", ["夜间"] = "Night",
            ["恢复默认"] = "Restore defaults", ["让整体画面更亮或更暗"] = "Make the whole image brighter or darker",
            ["让阴影区域更容易看清"] = "Make shadow areas easier to see", ["增强画面的边缘层次（不接入锐化）"] = "Enhance edge separation (no sharpening)",
            ["调整明暗对比和通透感"] = "Adjust contrast and clarity", ["自然或更鲜艳"] = "Natural or more vivid", ["冷色或暖色"] = "Cool or warm",
            ["应用风格"] = "Apply style", ["保存当前"] = "Save current", ["管理"] = "Manage", ["快捷键"] = "Hotkeys",
            ["导出 LUT"] = "Export LUT", ["一键优化"] = "Optimize", ["重置风格"] = "Reset style", ["实时色调曲线"] = "Live tone curve",
            ["提亮暗部"] = "Lift shadows", ["暗部"] = "Shadows", ["压低高光"] = "Lower highlights", ["中间调"] = "Midtones", ["黑位"] = "Black point",
            ["白位"] = "White point", ["中间对比"] = "Mid contrast", ["色温"] = "Temperature", ["色调"] = "Tint",
            ["自然色彩"] = "Vibrance", ["清晰度"] = "Clarity", ["高光压制"] = "Highlight suppression", ["压低明亮区域，减少灯光和天空刺眼"] = "Reduce bright areas and ease glare from lights and sky", ["画面层次"] = "Tonal depth", ["色彩"] = "Color", ["整体曝光"] = "Exposure", ["暗部范围"] = "Shadow range", ["高光范围"] = "Highlight range",
            ["过渡柔和"] = "Softness", ["柔和"] = "Soft", ["标准"] = "Standard", ["极限"] = "Extreme",
            ["自动切换、恢复策略与迁移状态"] = "Auto switching, recovery, and diagnostics",
            ["运行设置"] = "Run settings", ["开机启动"] = "Start with Windows", ["启动后最小化到托盘"] = "Minimize to tray on startup",
            ["关闭按钮退到后台"] = "Close button minimizes to tray", ["显示环境变化后自动重新应用"] = "Reapply after display changes",
            ["保存运行设置"] = "Save run settings", ["保存快捷键"] = "Save hotkey", ["切换原画"] = "Toggle original",
            ["保存为 A"] = "Save as A", ["保存为 B"] = "Save as B", ["查看 A"] = "View A", ["查看 B"] = "View B",
            ["原画 / A-B 画面对比"] = "Original / A-B comparison", ["临时 A/B 快照"] = "Temporary A/B snapshots",
            ["快捷键用于临时切换原画；A/B 用来保存并比较两组当前效果。"] = "Use a hotkey to toggle the original image; save and compare two live states with A/B.",
            ["游戏自动切换"] = "Game auto switching", ["启用前台游戏自动切换"] = "Enable foreground game switching",
            ["离开游戏后恢复进入前画面"] = "Restore the pre-game image when the game closes", ["游戏性能保护"] = "Game performance protection",
            ["添加规则"] = "Add rule", ["删除选中"] = "Delete selected", ["预设分享代码"] = "Preset share code",
            ["设置"] = "Settings", ["预设代码"] = "Preset code", ["画面对比"] = "Compare",
            ["导出当前"] = "Export current", ["导入代码"] = "Import code", ["环境诊断中心"] = "Environment diagnostics",
            ["重新诊断"] = "Diagnose again", ["复制结果"] = "Copy result", ["显示器参数已载入。"] = "Display parameters loaded.",
            ["准星自定义"] = "Crosshair customization", ["自定义并快速切换屏幕准星。"] = "Customize and quickly switch screen crosshairs.",
            ["准星模块加载失败"] = "Crosshair module failed to load", ["返回显示控制"] = "Back to display controls",
            ["本次功能未能正常初始化。显示控制、画面风格和工具中心仍可正常使用；请重新启动 ShadePilot 或查看日志。"] = "This feature could not initialize. Display, picture style, and tools remain available; restart ShadePilot or check the log.",
            ["开启准星"] = "Enable crosshair", ["目标显示器"] = "Target display", ["我的准星"] = "My crosshairs",
            ["轮换"] = "Cycle", ["预设"] = "Preset", ["当前准星"] = "Current crosshair", ["保存修改"] = "Save changes",
            ["参数修改会实时显示，保存用于记住当前设置。"] = "Changes preview live; save to remember the current settings.",
            ["颜色"] = "Color", ["透明度"] = "Opacity", ["整体大小"] = "Overall size", ["大小"] = "Size", ["长度"] = "Length",
            ["粗细"] = "Thickness", ["间距"] = "Gap", ["中心点"] = "Center dot", ["轮廓"] = "Outline", ["直径"] = "Diameter",
            ["线宽"] = "Line width", ["夹角"] = "Angle", ["位置"] = "Position", ["调整位置"] = "Adjust position", ["重置居中"] = "Reset center",
            ["取消"] = "Cancel", ["更多设置"] = "More settings", ["精确位置"] = "Precise position", ["编辑单个元素"] = "Edit elements",
            ["结构预览"] = "Structure preview", ["背景"] = "Background", ["缩放"] = "Zoom", ["中心辅助线"] = "Center guide",
            ["拖动元素调整位置"] = "Drag an element to adjust its position", ["元素属性"] = "Element properties", ["图层 / 元素"] = "Layers / elements",
            ["添加元素"] = "Add element", ["线"] = "Line", ["点"] = "Dot", ["圆环"] = "Ring", ["矩形"] = "Rectangle",
            ["PNG 图片"] = "PNG image", ["复制"] = "Duplicate", ["删除"] = "Delete", ["基础"] = "Basic", ["元素名称"] = "Element name",
            ["类型"] = "Type", ["显示此元素"] = "Show element", ["位置与变换"] = "Position & transform", ["旋转"] = "Rotation",
            ["外观"] = "Appearance", ["镜像"] = "Mirror", ["水平"] = "Horizontal", ["垂直"] = "Vertical", ["屏幕位置"] = "Screen position",
            ["屏幕 X"] = "Screen X", ["屏幕 Y"] = "Screen Y", ["自定义准星"] = "Custom crosshair", ["重置修改"] = "Reset changes",
            ["准星名称"] = "Crosshair name", ["结构来源"] = "Template", ["新建"] = "New",
            ["取消新建"] = "Cancel new", ["自定义"] = "Custom", ["选择准星颜色"] = "Choose crosshair color",
            ["重命名"] = "Rename", ["参与轮换"] = "Include in cycle", ["显示 / 隐藏"] = "Show / hide", ["下一个"] = "Next", ["上一个"] = "Previous",
            ["未设置"] = "Not set", ["原始"] = "Original", ["未知"] = "Unknown", ["确定"] = "OK", ["创建"] = "Create",
            ["导入 PNG"] = "Import PNG", ["选择颜色"] = "Choose color",
            ["色相"] = "Hue", ["常用颜色"] = "Common colors", ["当前颜色"] = "Current color", ["精确编辑（HEX / RGB）"] = "Precise editing (HEX / RGB)",
            ["预设管理"] = "Preset manager", ["名称"] = "Name", ["恢复缺失预设"] = "Restore missing presets", ["设为启动默认"] = "Set as startup default",
            ["删除预设"] = "Delete preset", ["保存预设修改"] = "Save preset changes", ["后台快捷键"] = "Background hotkeys", ["设置快捷键"] = "Set hotkey",
            ["清除"] = "Clear", ["参与循环的预设"] = "Presets in cycle", ["点击输入框后直接按组合键；Backspace 清除。"] = "Click the input and press a shortcut; Backspace clears it.",
            ["循环快捷键至少选择两个模式；其他快捷键不受影响。"] = "Select at least two presets for cycle switching; other hotkeys are unaffected.",
            ["保存当前画面风格"] = "Save current picture style", ["输入预设名称"] = "Enter a preset name"
            , ["选择预设后直接编辑组成元素。"] = "Choose a preset and edit its elements directly."
            , ["外部显示控制，不注入游戏。修改后点击保存。"] = "External display control. Click Save after making changes."
            , ["迁移状态"] = "Migration status"
            , ["WPF 主窗口、显示器硬件控制、预设读取与 Gamma 风格应用已接入。全局快捷键、托盘、A/B 对比、分享代码和自动切换后台逻辑将在下一阶段接入；当前不会替换稳定版。"] = "The WPF window, monitor controls, preset loading, and Gamma styling are connected. Global hotkeys, tray controls, A/B comparison, share codes, and background switching are also available."
            , ["勾选 = 参与快捷轮换"] = "Checked = include in quick cycle"
            , ["暂无参与轮换的预设"] = "No presets in the cycle"
            , ["* 表示当前有未保存修改"] = "* Unsaved changes"
            , ["直接切换到此预设"] = "Switch directly to this preset"
            , ["小绿点"] = "Small green dot"
            , ["白色十字"] = "White cross"
            , ["红色圆环"] = "Red ring"
            , ["小绿点：大小、颜色、透明度与轮廓。"] = "Small dot: size, color, opacity, and outline."
            , ["圆环：直径、线宽、颜色与位置。"] = "Ring: diameter, line width, color, and position."
            , ["十字准星：长度、粗细、间距、中心点与轮廓。"] = "Crosshair: length, thickness, gap, center dot, and outline."
            , ["Chevron：长度、角度、粗细与位置。"] = "Chevron: length, angle, thickness, and position."
            , ["开启后，拖动硬件滑块会在短暂防抖后自动写入。"] = "When enabled, hardware sliders are written automatically after a short debounce."
            , ["当前仅支持 Intel IGCL Sharpness；默认不自动应用，写入前会备份并在写入后回读。"] = "Intel IGCL Sharpness is currently supported; it is not applied automatically, and writes are backed up and read back."
            , ["简约基准"] = "Simple baseline"
            , ["当前后端不可用。"] = "The current backend is unavailable."
            , ["不支持"] = "Unsupported", ["不可用"] = "Unavailable", ["可用"] = "Available", ["开启"] = "Enabled", ["关闭"] = "Disabled"
            , ["输出"] = "Output", ["输入"] = "Input", ["滤镜"] = "Filter", ["强度"] = "Intensity", ["当前强度"] = "Current intensity", ["读取能力"] = "Read capabilities", ["写入并回读"] = "Write and read back", ["选择 Probe"] = "Select probe", ["选择控制器"] = "Select controller"
            , ["当前准星已进行自定义结构编辑；可调整颜色、透明度和位置，结构参数请进入高级编辑。"] = "This crosshair has a custom structure; adjust color, opacity, and position here, or use advanced editing for structure parameters."
            , ["外部显示控制，不注入游戏。"] = "External display control; no game injection."
            , ["正在调整位置 · 拖动准星或使用方向键微调"] = "Adjusting position · drag the crosshair or use the arrow keys"
            , ["正在调整位置：直接拖动屏幕上的准星，或使用方向键微调。完成不会自动保存预设。"] = "Adjusting position: drag the on-screen crosshair or use the arrow keys. Completion does not save the preset automatically."
            , ["正在调整位置：拖动屏幕上的准星；方向键微调，Enter 完成，Esc 取消。"] = "Adjusting position: drag the on-screen crosshair; use the arrow keys for fine adjustment, Enter to finish, or Esc to cancel."
            , ["已显示 · 未保存修改"] = "Visible · Unsaved changes", ["已显示 · 外部置顶层"] = "Visible · External topmost overlay", ["已关闭 · 未保存修改"] = "Disabled · Unsaved changes", ["已关闭 · 不占用游戏输入"] = "Disabled · Does not capture game input"
            , ["已取消位置编辑，恢复进入编辑前的位置。"] = "Position editing canceled; the position before editing was restored."
            , ["已重置居中；点击取消可恢复进入编辑前的位置。"] = "Centered; click Cancel to restore the position before editing."
            , ["已重置居中；点击保存修改可写入预设。"] = "Centered; click Save changes to write it to the preset."
            , ["位置已完成；点击保存修改可写入预设。"] = "Position editing finished; click Save changes to write it to the preset."
            , ["已保存准星修改"] = "Crosshair changes saved", ["已创建并保存新准星"] = "New crosshair created and saved", ["已保存当前预设"] = "Current preset saved"
            , ["已取消快捷键录制。"] = "Hotkey recording canceled.", ["快捷键已清除。"] = "Hotkey cleared.", ["快捷键已更新。"] = "Hotkey updated."
            , ["单键快捷键已更新；请注意可能与游戏或其他程序冲突。"] = "Single-key hotkey updated; it may conflict with the game or other programs."
            , ["快捷键冲突或注册失败，已保留原绑定。"] = "Hotkey conflict or registration failure; the previous binding was kept."
            , ["循环快捷键至少需要选择两个预设。"] = "Cycle hotkeys require at least two presets."
            , ["已保存。关闭窗口后立即生效。"] = "Saved. Changes take effect when the window closes."
            , ["已设为启动默认预设。启动时只会自动选中，不会自动改动显示参数。"] = "Set as the startup default preset. Startup only selects it and does not change display parameters."
            , ["已恢复软件画面；饱和度已回到中性 50，且未自动写入硬件。"] = "Software picture restored; saturation returned to neutral 50 without writing to hardware."
            , ["硬件参数已应用并确认。"] = "Hardware parameters applied and confirmed."
            , ["画面风格已应用。"] = "Picture style applied."
            , ["正在检测显示器…"] = "Detecting displays…", ["正在写入并回读确认…"] = "Writing and reading back…"
            , ["恢复失败："] = "Restore failed: ", ["应用失败："] = "Apply failed: ", ["写入失败："] = "Write failed: ", ["读取失败："] = "Read failed: ", ["导出失败："] = "Export failed: ", ["导入失败："] = "Import failed: "
            , ["导出失败"] = "Export failed", ["导入失败"] = "Import failed"
            , ["系统："] = "System: ", ["显示路径："] = "Display path: ", ["后台快捷键：等待注册"] = "Background hotkeys: waiting to register", ["显示器：等待检测"] = "Display: waiting for detection"
            , ["优先使用硬件饱和度，不支持时可选择 Windows 软件色彩；50 为中性。"] = "Hardware saturation is preferred; choose Windows software color when unsupported. 50 is neutral."
            , ["同步画面风格到所有显示器；硬件亮度和对比度仍只作用于当前显示器。"] = "Sync picture style to all displays; hardware brightness and contrast still affect only the current display."
            , ["选择需要调节的物理显示器。"] = "Choose the physical display to adjust."
            , ["调节显示器背光亮度，不等同于提亮暗部。"] = "Adjusts display backlight brightness; it does not lift shadows."
            , ["调节显示器硬件对比度；0 表示显示器量程中点。"] = "Adjusts hardware contrast; 0 is the display range midpoint."
            , ["选择预设；点击应用风格或使用后台快捷键生效。"] = "Choose a preset; click Apply style or use a background hotkey."
            , ["限制参数可调范围：柔和适合日常，标准兼顾效果，极限开放完整范围。"] = "Limits the adjustment range: Soft for daily use, Standard for balance, Extreme for the full range."
            , ["退出时始终恢复本次启动前的显示状态；异常退出将在下次启动自动恢复。"] = "Always restore the display state from before this session on exit. After an unexpected exit, it is restored automatically at next launch."
            , ["当前预设"] = "Current preset", ["+ 新建"] = "+ New", ["深色"] = "Dark", ["浅色"] = "Light", ["灰色"] = "Gray"
            , ["当前修改会实时预览；点击“保存当前”后才写入风格预设。"] = "Changes preview live; they are written to the picture-style preset only after Save current."
            , ["深度调整已改变当前曲线，简约参数显示为自定义。"] = "Advanced adjustment changed the current curve; simple controls are shown as custom."
            , ["已建立本次会话的启动基线。"] = "Startup baseline for this session has been created."
            , ["已恢复上次异常会话的显示状态，并建立新的启动基线。"] = "The previous unexpected-session display state was restored and a new startup baseline was created."
            , ["50 为中性值。软件后端会在内部换算为 Windows 的 100；可能与 DLSS FG、AFMF 或第三方插帧冲突。"] = "50 is neutral. The software backend converts it to Windows 100 internally; it may conflict with DLSS FG, AFMF, or third-party frame generation."
            , ["50 为显示器量程中点；应用时会换算到实际 DDC/CI 数值。退出时将仅恢复已验证的 VCP 0x8A 启动值。"] = "50 is the monitor range midpoint. It is converted to the actual DDC/CI value when applied; only verified VCP 0x8A startup values are restored on exit."
            , ["尚未执行 Gamma 操作。"] = "No Gamma operation has run yet."
            , ["横线"] = "Horizontal line", ["竖线"] = "Vertical line", ["十字线"] = "Cross line", ["中心点"] = "Center dot", ["圆环"] = "Ring", ["顶部"] = "Top", ["中线"] = "Center line", ["左斜线"] = "Left diagonal", ["右斜线"] = "Right diagonal"
            , ["雾紫"] = "Misty violet", ["极夜蓝"] = "Midnight blue", ["薄荷灰"] = "Mint gray", ["暖砂"] = "Warm sand", ["黑白极简"] = "Monochrome"
            , ["十字 + 中心点"] = "Cross + dot", ["T 形"] = "T shape", ["新建准星"] = "New crosshair", ["重置为模板"] = "Reset to template", ["完成"] = "Done", ["居中"] = "Center"
            , ["中心点大小"] = "Center dot size", ["轮廓粗细"] = "Outline thickness", ["单元素大小"] = "Element size", ["这里用于精确输入屏幕位置；日常调整可直接使用上方按钮。"] = "Enter an exact screen position here; use the buttons above for everyday adjustments."
            , ["勾选参与快捷轮换 · 按列表顺序循环"] = "Check to include in quick cycle · follows the list order", ["下一个准星"] = "Next crosshair", ["上一个准星"] = "Previous crosshair", ["改变实际屏幕准星的整体尺寸。"] = "Changes the overall size of the on-screen crosshair."
            , ["新线"] = "New line", ["新点"] = "New dot", ["新圆环"] = "New ring", ["新方框"] = "New rectangle", ["副本"] = "copy", ["PNG 导入失败："] = "PNG import failed: "
            , ["删除元素"] = "Delete element", ["删除此元素？此操作不可撤销。"] = "Delete this element? This cannot be undone.", ["删除准星"] = "Delete crosshair", ["重命名准星"] = "Rename crosshair", ["输入准星名称"] = "Enter crosshair name", ["另存为准星预设"] = "Save as crosshair preset"
            , ["请按快捷键…"] = "Press a hotkey…", ["正在录制快捷键：先按修饰键，再按主键；Esc 取消，Delete 清除。"] = "Recording hotkey: press modifiers first, then the main key; Esc cancels and Delete clears."
            , ["编辑"] = "Edit", ["+ 添加"] = "+ Add", ["不透明度"] = "Opacity", ["重置居中"] = "Reset center", ["下一个"] = "Next", ["上一个"] = "Previous", ["添加"] = "Add"
        };

        static readonly Dictionary<string, string> ChineseText = BuildReverse();

        static Dictionary<string, string> BuildReverse()
        {
            var result = new Dictionary<string, string>(StringComparer.Ordinal);
            foreach (var item in EnglishText)
                if (!result.ContainsKey(item.Value)) result[item.Value] = item.Key;
            return result;
        }

        public static string Normalize(string language) => string.Equals(language, English, StringComparison.OrdinalIgnoreCase) ? English : Chinese;
        public static bool IsEnglish(string language) => Normalize(language) == English;
        public static string Translate(string value, string language)
        {
            if (string.IsNullOrWhiteSpace(value)) return value;
            var map = IsEnglish(language) ? EnglishText : ChineseText;
            return map.TryGetValue(value, out var translated) ? translated : value;
        }

        public static string TranslateElementName(string value, string language)
        {
            var translated = Translate(value, language);
            if (!IsEnglish(language) || !string.Equals(translated, value, StringComparison.Ordinal)) return translated;
            if (value.StartsWith("十字线 ", StringComparison.Ordinal)) return "Cross line " + value.Substring("十字线 ".Length);
            if (value.StartsWith("Chevron 线", StringComparison.Ordinal)) return "Chevron line" + value.Substring("Chevron 线".Length);
            if (value.EndsWith(" 副本", StringComparison.Ordinal)) return TranslateElementName(value.Substring(0, value.Length - 3), language) + " copy";
            return value;
        }

        public static void Apply(DependencyObject root, string language)
        {
            if (root == null) return;
            foreach (var element in Descendants(root))
            {
                if (element is TextBlock textBlock) textBlock.Text = TranslateElementName(textBlock.Text, language);
                if (element is Run run) run.Text = Translate(run.Text, language);
                if (element is ContentControl content && content.Content is string contentText)
                    content.Content = Translate(contentText, language);
                if (element is HeaderedContentControl headered && headered.Header is string header)
                    headered.Header = Translate(header, language);
                if (element is HeaderedItemsControl headeredItems && headeredItems.Header is string itemsHeader)
                    headeredItems.Header = Translate(itemsHeader, language);
                if (element is TextBox { IsReadOnly: true } textBox)
                    textBox.Text = Translate(textBox.Text, language);
                if (element is FrameworkElement framework && framework.ToolTip is string tip)
                    framework.ToolTip = Translate(tip, language);
            }
        }

        static IEnumerable<DependencyObject> Descendants(DependencyObject root)
        {
            var seen = new HashSet<DependencyObject>();
            return Walk(root, seen);
        }

        static IEnumerable<DependencyObject> Walk(DependencyObject root, HashSet<DependencyObject> seen)
        {
            if (root == null || !seen.Add(root)) yield break;
            yield return root;
            var visualChildCount = 0;
            try
            {
                visualChildCount = VisualTreeHelper.GetChildrenCount(root);
            }
            catch (InvalidOperationException) { }
            catch (ArgumentException) { }
            for (var i = 0; i < visualChildCount; i++)
                foreach (var child in Walk(VisualTreeHelper.GetChild(root, i), seen)) yield return child;
            IEnumerable<DependencyObject> logicalChildren = Array.Empty<DependencyObject>();
            try
            {
                logicalChildren = LogicalTreeHelper.GetChildren(root)
                    .OfType<DependencyObject>()
                    .ToArray();
            }
            catch (InvalidOperationException) { }
            catch (ArgumentException) { }
            foreach (var dependencyChild in logicalChildren)
                foreach (var item in Walk(dependencyChild, seen)) yield return item;
        }
    }

    internal sealed class LanguageOption
    {
        public LanguageOption(string name, string code) { Name = name; Code = code; }
        public string Name { get; }
        public string Code { get; }
        public override string ToString() => Name;
    }
}
