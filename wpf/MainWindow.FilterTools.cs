using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using DisplayPresetPrototype;

namespace ShadePilotWpf
{
    public partial class MainWindow
    {
        TextBlock codeFeedback;
        string Local(string zh, string en) => UiLanguage.IsEnglish(settings.Language) ? en : zh;

        void BuildFilterTools(StackPanel root)
        {
            var modes = (StackPanel)root.Children[2];
            root.Children.Remove(modes);
            modes.Margin = new Thickness(0);
            var bar = new DockPanel { Margin = new Thickness(0,0,0,8) };
            bar.Children.Add(modes);
            var tools = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right };
            filterActions = tools;
            bar.Children.Add(tools);
            root.Children.Insert(2,bar);
            var share = sharePanel = ShareCard();
            var compare = CompareCard();
            share.Visibility = Visibility.Collapsed;
            void Toggle(Border panel)
            {
                if (comparing || viewingReference || originalShown) return;
                panel.Visibility = panel.IsVisible ? Visibility.Collapsed : Visibility.Visible;
                if (WindowState == WindowState.Normal && (Math.Abs(Height - 438) < 2 || Math.Abs(Height - 544) < 2 || Math.Abs(Height - 580) < 2))
                    Height = panel.IsVisible ? 580 : settings.SimpleStyleMode ? 438 : 544;
                if (share.IsVisible) shareCode.Focus();
            }
            Button Link(string title, RoutedEventHandler handler)
            {
                var b = new Button { Content = title, Style = (Style)FindResource("SPQuiet"), Padding = new Thickness(5,3,5,3), Tag = "filter-link" };
                b.Click += handler;
                tools.Children.Add(b);
                return b;
            }
            Link("快捷键", (_,__) => OpenHotkeys());
            Link("预设管理", (_,__) => OpenManager());
            Link("预设代码", (_,__) => Toggle(share));
            var more = Link(Local("更多","More"), (sender,__) =>
            {
                var button = (Button)sender;
                var menu = new ContextMenu { PlacementTarget = button, Placement = PlacementMode.Bottom };
                void Add(string zh, string en, Action run)
                {
                    var item = new MenuItem { Header = Local(zh,en) };
                    item.Click += (_,__) => run();
                    menu.Items.Add(item);
                }
                Add("一键优化", "Optimize", OptimizeStyle);
                Add("导出 LUT", "Export LUT", ExportLut);
                menu.IsOpen = true;
            });
            more.ToolTip = Local("优化与导出", "Optimization and export");
            root.Children.Insert(3, compare);
            root.Children.Insert(4, share);
            var parent = (Panel)StyleStatus.Parent;
            parent.Children.Remove(StyleStatus);
            StyleStatus.FontSize = 12;
            var hideEmpty = new Style(typeof(TextBlock));
            var empty = new Trigger { Property = TextBlock.TextProperty, Value = "" };
            empty.Setters.Add(new Setter(VisibilityProperty, Visibility.Collapsed));
            hideEmpty.Triggers.Add(empty);
            StyleStatus.Style = hideEmpty;
            StyleStatus.TextWrapping = TextWrapping.Wrap;
            StyleStatus.Margin = new Thickness(4,0,4,4);
            root.Children.Insert(5, StyleStatus);
        }

        Border ShareCard()
        {
            var card = Card("预设分享代码", out var panel);
            shareCode = new TextBox { Height = 62, AcceptsReturn = true, TextWrapping = TextWrapping.Wrap,
                VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
            System.Windows.Automation.AutomationProperties.SetName(shareCode, "ShadePilot preset code");
            panel.Children.Add(shareCode);
            var row = new WrapPanel { Margin = new Thickness(0,8,0,0) };
            row.Children.Add(B("导入代码", (_,__) => ImportCode()));
            row.Children.Add(B("导出当前", (_,__) =>
            {
                shareCode.Text = PresetCode.Export(Capture(SelectedPreset?.Name ?? "ShadePilot"));
                shareCode.Focus();
                shareCode.SelectAll();
                Feedback(Local("已生成当前参数的代码，可按 Ctrl+C 复制。","Code ready. Press Ctrl+C to copy."));
            }));
            panel.Children.Add(row);
            codeFeedback = Dynamic(new TextBlock { TextWrapping = TextWrapping.Wrap,
                Margin = new Thickness(0,8,0,0) }, TextBlock.ForegroundProperty, "Text");
            System.Windows.Automation.AutomationProperties.SetLiveSetting(codeFeedback,
                System.Windows.Automation.AutomationLiveSetting.Polite);
            panel.Children.Add(codeFeedback);
            shareCode.TextChanged += (_,__) => codeFeedback.Text = "";
            return card;
        }

        void Feedback(string text)
        {
            codeFeedback.Text = text;
            codeFeedback.BringIntoView();
        }

        void ImportCode()
        {
            StylePresetData preset;
            try { preset = PresetCode.Import(shareCode.Text.Trim()); }
            catch (Exception)
            {
                Feedback(Local("导入失败，请粘贴完整的 SP1、SP2 或 SP3 代码后重试。",
                    "Import failed. Paste a complete SP1, SP2 or SP3 code and try again."));
                shareCode.Focus();
                shareCode.SelectAll();
                return;
            }
            string name = preset.Name;
            for (int n = 2; styles.Items.Exists(x => string.Equals(x.Name, preset.Name, StringComparison.OrdinalIgnoreCase)); n++)
            {
                string suffix = $" ({n})";
                preset.Name = name.Substring(0, Math.Min(name.Length, 80 - suffix.Length)) + suffix;
            }
            styles.Items.Add(preset);
            try { styles.Save(); }
            catch (Exception)
            {
                styles.Items.Remove(preset);
                Feedback(Local("保存失败，请检查磁盘空间和写入权限后重试。","Save failed. Check disk space and write access."));
                return;
            }
            simpleApplyTimer.Stop();
            advancedApplyTimer.Stop();
            pendingSimpleState = pendingAdvancedState = null;
            ReloadPresets(preset);
            SyncSimplePresetBox();
            var prefix = name == preset.Name ? Local("已导入","Imported") : Local("重名，已另存为","Duplicate saved as");
            Feedback(Local($"{prefix}「{preset.Name}」，点击下方应用生效。",
                $"{prefix} “{preset.Name}”. Selected. Click Apply below to use it."));
        }
    }
}
