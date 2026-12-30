using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using System.Windows.Threading;
using DisplayPresetPrototype;
using Thickness=ShadePilotWpf.UiThickness;

namespace ShadePilotWpf
{
    public partial class MainWindow
    {
        readonly Dictionary<SimpleAdjustmentControl, Slider> simpleSliders = new();
        readonly DispatcherTimer simpleApplyTimer = new() { Interval = TimeSpan.FromMilliseconds(180) };
        readonly DispatcherTimer simpleSaveTimer = new() { Interval = TimeSpan.FromMilliseconds(700) };
        SimpleAdjustmentState simpleState = SimpleAdjustmentState.Neutral;
        StylePresetData simpleBaseState, pendingSimpleState;
        Border simpleStyleCard, advancedStyleCard, curveStyleCard;
        TextBlock simpleStatus;
        Button simpleModeButton, advancedModeButton;
        ComboBox simplePresetBox;
        bool syncingSimplePresetBox;
        bool simpleUiReady, simpleUpdating, simpleCustom, simpleInitialSelectionPending = true;

        void InitializeSimpleStyleUi()
        {
            var root = (StackPanel)StylePage.Content;
            advancedStyleCard = (Border)root.Children[2];
            curveStyleCard = ((curve?.Parent as Canvas)?.Parent as Grid)?.Parent as Border;

            var modeBar = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                HorizontalAlignment = HorizontalAlignment.Left,
                Margin = new Thickness(0, 0, 0, 8)
            };
            simpleModeButton = new Button { Content = "简约调整", MinWidth = 68, Margin = new Thickness(0, 0, 2, 0) };
            advancedModeButton = new Button { Content = "深度调整", MinWidth = 68 };
            simpleModeButton.Click += (_,__) => SetStyleMode(true, true);
            advancedModeButton.Click += (_,__) => SetStyleMode(false, true);
            modeBar.Children.Add(simpleModeButton);
            modeBar.Children.Add(advancedModeButton);
            root.Children.Insert(2, modeBar);

            simpleStyleCard = BuildSimpleStyleCard();
            root.Children.Insert(3, simpleStyleCard);
            simpleUiReady = true;
            InitializeAdvancedRealtimeApply();
            PresetBox.SelectionChanged += (_,__) => SyncSimplePresetBox();

            simpleState = new SimpleAdjustmentState
            {
                Brightness = Math.Clamp(settings.SimpleBrightness, -100, 100),
                DarkArea = Math.Clamp(settings.SimpleDarkArea, -100, 100),
                HighlightSuppression = Math.Clamp(settings.SimpleHighlightSuppression, 0, 100),
                Color = Math.Clamp(settings.SimpleColor, -100, 100),
                TonalDepth = Math.Clamp(settings.SimpleTonalDepth, -100, 100),
                Temperature = Math.Clamp(settings.SimpleTemperature, -100, 100)
            };
            SetSimpleStateControls();
            Closing += (_,__) => SaveSimpleSettingsOnExit();
            simpleApplyTimer.Tick += async (_,__) =>
            {
                simpleApplyTimer.Stop();
                var state = pendingSimpleState?.DeepClone();
                pendingSimpleState = null;
                if (state != null && sessionReady)
                    await ApplyPresetAsync(state);
            };
            simpleSaveTimer.Tick += (_,__) =>
            {
                simpleSaveTimer.Stop();
                SaveSimpleSettingsNow();
            };
            SetStyleMode(settings.SimpleStyleMode, false);
        }

        Border BuildSimpleStyleCard()
        {
            var card = new Border { Style = (Style)FindResource("LPCard"), Padding = new Thickness(0,4,0,8), BorderThickness = new Thickness(0), Background = Brushes.Transparent, Margin = new Thickness(0) };
            
            var panel = new StackPanel();
            var savedPresetRow = new Grid { Margin = new Thickness(0, 0, 0, 4) };
            savedPresetRow.ColumnDefinitions.Add(new ColumnDefinition());
            savedPresetRow.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            savedPresetRow.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            simplePresetBox = new ComboBox { Style = (Style)FindResource("LPCombo"), MinWidth = 100, HorizontalAlignment = HorizontalAlignment.Stretch };
            simplePresetBox.SelectionChanged += SimplePresetBox_SelectionChanged;
            savedPresetRow.Children.Add(simplePresetBox);
            var applyPreset = new Button { Content = "应用预设", Style = (Style)FindResource("LPPrimary"), MinWidth = 68, Margin = new Thickness(8, 0, 0, 0) };
            applyPreset.Click += ApplyStyle_Click;
            Grid.SetColumn(applyPreset, 1);
            savedPresetRow.Children.Add(applyPreset);
            var savePreset = new Button { Content = "保存当前", Style = (Style)FindResource("LPSecondary"), MinWidth = 68, Margin = new Thickness(8, 0, 0, 0) };
            savePreset.Click += (_,__) => SaveStyle();
            Grid.SetColumn(savePreset, 2);
            savedPresetRow.Children.Add(savePreset);
            panel.Children.Add(savedPresetRow);

            var grid = new UniformGrid { Columns = 2, HorizontalAlignment = HorizontalAlignment.Stretch };
            AddSimpleSlider(grid, SimpleAdjustmentControl.Brightness, "亮度", "让整体画面更亮或更暗", -100, 100, simpleState.Brightness);
            AddSimpleSlider(grid, SimpleAdjustmentControl.DarkArea, "暗部", "让阴影区域更容易看清", -100, 100, simpleState.DarkArea);
            AddSimpleSlider(grid, SimpleAdjustmentControl.HighlightSuppression, "高光压制", "压低明亮区域，减少灯光和天空刺眼", 0, 100, simpleState.HighlightSuppression);
            AddSimpleSlider(grid, SimpleAdjustmentControl.TonalDepth, "画面层次", "调整明暗对比和通透感", -100, 100, simpleState.TonalDepth);
            AddSimpleSlider(grid, SimpleAdjustmentControl.Color, "色彩", "自然或更鲜艳", -100, 100, simpleState.Color);
            AddSimpleSlider(grid, SimpleAdjustmentControl.Temperature, "色温", "冷色或暖色", -100, 100, simpleState.Temperature);
            panel.Children.Add(grid);

            var footer = new DockPanel { Margin = new Thickness(0, 6, 0, 0) };
            var reset = new Button { Content = "恢复默认", Style = (Style)FindResource("LPSecondary"), MinWidth = 70 };
            reset.Click += (_,__) => { ResetStyle(); ResetSimpleState(); };
            DockPanel.SetDock(reset, Dock.Right);
            footer.Children.Add(reset);
            simpleStatus = Dynamic(new TextBlock { VerticalAlignment = VerticalAlignment.Center, TextWrapping = TextWrapping.Wrap }, TextBlock.ForegroundProperty, "Muted");
            footer.Children.Add(simpleStatus);
            panel.Children.Add(footer);
            card.Child = panel;
            return card;
        }

        void SyncSimplePresetBox()
        {
            if (simplePresetBox == null) return;
            syncingSimplePresetBox = true;
            try
            {
                var selected = SelectedPreset;
                simplePresetBox.Items.Clear();
                foreach (var preset in styles.Items)
                    simplePresetBox.Items.Add(new ComboBoxItem { Content = preset.Name, Tag = preset });
                simplePresetBox.Items.Add(new ComboBoxItem { Content = Local("基于当前预设微调", "Adjust current preset"), IsEnabled = false, FontSize = 11 });
                foreach (var effect in new[] { "自然", "明亮", "暗部增强", "鲜艳", "清晰", "夜间" })
                    simplePresetBox.Items.Add(new ComboBoxItem { Content = UiLanguage.Translate(effect, settings.Language), Tag = effect });
                if (selected != null)
                    foreach (ComboBoxItem item in simplePresetBox.Items)
                        if (ReferenceEquals(item.Tag, selected)) { simplePresetBox.SelectedItem = item; break; }
                if (simplePresetBox.SelectedIndex < 0 && styles.Items.Count > 0)
                    simplePresetBox.SelectedIndex = 0;
            }
            finally { syncingSimplePresetBox = false; }
        }

        void SimplePresetBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (syncingSimplePresetBox || simplePresetBox?.SelectedItem is not ComboBoxItem selected) return;
            if (selected.Tag is string effect)
            {
                syncingSimplePresetBox = true;
                try { simplePresetBox.SelectedIndex = PresetBox.SelectedIndex; }
                finally { syncingSimplePresetBox = false; }
                ApplySimplePreset(effect);
                simpleStatus.Text = Local($"已微调 · {effect}", $"Adjusted · {UiLanguage.Translate(effect, settings.Language)}");
                return;
            }
            if (selected.Tag is not StylePresetData preset) return;
            syncingSimplePresetBox = true;
            try
            {
                foreach (ComboBoxItem item in PresetBox.Items)
                    if (ReferenceEquals(item.Tag, preset)) { PresetBox.SelectedItem = item; break; }
            }
            finally { syncingSimplePresetBox = false; }
        }

        void AddSimpleSlider(Panel parent, SimpleAdjustmentControl control, string label, string description, double minimum, double maximum, double initial)
        {
            var panel = new StackPanel { Margin = new Thickness(5,9,5,9), ToolTip = description };
            panel.Children.Add(new TextBlock { Text = label });
            var slider = new Slider
            {
                Margin = new Thickness(0), VerticalAlignment = VerticalAlignment.Center,
                Minimum = minimum,
                Maximum = maximum,
                Value = initial,
                SmallChange = 1,
                LargeChange = 10,
                Style = (Style)FindResource("LPSlider")
            };
            System.Windows.Automation.AutomationProperties.SetName(slider, label);
            slider.ValueChanged += (_,__) => SimpleSliderChanged(control);
            if (control == SimpleAdjustmentControl.Color || control == SimpleAdjustmentControl.Temperature)
            {
                var stops = control == SimpleAdjustmentControl.Color
                    ? new[] { "#879E99", "#68AAAD", "#79ABE4", "#B39CDB", "#E98062" }
                    : new[] { "#6897DF", "#9BB6D0", "#D8C5A6", "#E7B678", "#EF903F" };
                var track = new LinearGradientBrush { EndPoint = new Point(1,0) };
                for (int i=0; i<stops.Length; i++)
                    track.GradientStops.Add(new GradientStop((Color)ColorConverter.ConvertFromString(stops[i]), i/4d));
                slider.Background = track;
                slider.Tag = "spectrum";
            }
            panel.Children.Add(slider);
            parent.Children.Add(panel);
            simpleSliders[control] = slider;
            DecorateSlider(slider,false);
        }

        void SetStyleMode(bool simple, bool persist)
        {
            if (!simpleUiReady) return;
            settings.SimpleStyleMode = simple;
            if (persist) settings.Save();
            simpleStyleCard.Visibility = simple ? Visibility.Visible : Visibility.Collapsed;
            advancedStyleCard.Visibility = simple ? Visibility.Collapsed : Visibility.Visible;
            if (riskStatus != null) riskStatus.Visibility = simple ? Visibility.Collapsed : Visibility.Visible;
            if (curveStyleCard != null) curveStyleCard.Visibility = simple ? Visibility.Collapsed : Visibility.Visible;
            UpdateSimpleModeVisual();
        }

        void UpdateSimpleModeVisual()
        {
            if (simpleModeButton == null) return;
            simpleModeButton.Style = (Style)FindResource(settings.SimpleStyleMode ? "SPSelected" : "SPQuiet");
            advancedModeButton.Style = (Style)FindResource(settings.SimpleStyleMode ? "SPQuiet" : "SPSelected");
        }

        void SimpleSliderChanged(SimpleAdjustmentControl control)
        {
            if (simpleUpdating || loading || !simpleUiReady) return;
            simpleState = ReadSimpleState();
            simpleCustom = false;
            ApplySimpleDraft();
            ScheduleSimpleSettingsSave();
        }

        SimpleAdjustmentState ReadSimpleState() => new SimpleAdjustmentState
        {
            Brightness = (int)Math.Round(simpleSliders[SimpleAdjustmentControl.Brightness].Value),
            DarkArea = (int)Math.Round(simpleSliders[SimpleAdjustmentControl.DarkArea].Value),
            HighlightSuppression = (int)Math.Round(simpleSliders[SimpleAdjustmentControl.HighlightSuppression].Value),
            Color = (int)Math.Round(simpleSliders[SimpleAdjustmentControl.Color].Value),
            TonalDepth = (int)Math.Round(simpleSliders[SimpleAdjustmentControl.TonalDepth].Value),
            Temperature = (int)Math.Round(simpleSliders[SimpleAdjustmentControl.Temperature].Value)
        };

        void SetSimpleStateControls()
        {
            if (!simpleUiReady) return;
            simpleUpdating = true;
            simpleSliders[SimpleAdjustmentControl.Brightness].Value = simpleState.Brightness;
            simpleSliders[SimpleAdjustmentControl.DarkArea].Value = simpleState.DarkArea;
            simpleSliders[SimpleAdjustmentControl.HighlightSuppression].Value = simpleState.HighlightSuppression;
            simpleSliders[SimpleAdjustmentControl.Color].Value = simpleState.Color;
            simpleSliders[SimpleAdjustmentControl.TonalDepth].Value = simpleState.TonalDepth;
            simpleSliders[SimpleAdjustmentControl.Temperature].Value = simpleState.Temperature;
            simpleUpdating = false;
            UpdateSimpleStatus();
        }

        void ApplySimpleDraft()
        {
            if (simpleBaseState == null)
                simpleBaseState = (runtimeState ?? ReadStyleControls("简约基准")).DeepClone();
            var mapped = SimpleAdjustmentMapper.Apply(simpleState, simpleBaseState);
            runtimeState = mapped.DeepClone();
            SetControls(mapped);
            pendingSimpleState = mapped.DeepClone();
            simpleApplyTimer.Stop();
            simpleApplyTimer.Start();
            UpdateSimpleStatus();
        }

        void ApplySimplePreset(string name)
        {
            simpleState = name switch
            {
                "明亮" => new SimpleAdjustmentState { Brightness = 28 },
                "暗部增强" => new SimpleAdjustmentState { Brightness = 5, DarkArea = 35, TonalDepth = 6 },
                "鲜艳" => new SimpleAdjustmentState { Color = 35 },
                "清晰" => new SimpleAdjustmentState { TonalDepth = 10 },
                "夜间" => new SimpleAdjustmentState { Brightness = -10, DarkArea = 45, HighlightSuppression = 58, Color = -4, TonalDepth = -10, Temperature = -14 },
                _ => SimpleAdjustmentState.Neutral
            };
            simpleCustom = false;
            SetSimpleStateControls();
            ApplySimpleDraft();
            ScheduleSimpleSettingsSave();
        }

        void ResetSimpleAdjustments()
        {
            simpleState = SimpleAdjustmentState.Neutral;
            simpleCustom = false;
            SetSimpleStateControls();
            if (simpleBaseState == null)
                simpleBaseState = (runtimeState ?? ReadStyleControls("简约基准")).DeepClone();
            ApplySimpleDraft();
            ScheduleSimpleSettingsSave();
        }

        void ResetSimpleBaseFromPreset()
        {
            if (!simpleUiReady) return;
            simpleBaseState = (runtimeState ?? SelectedPreset)?.DeepClone();
            if (simpleInitialSelectionPending)
            {
                simpleInitialSelectionPending = false;
                UpdateSimpleStatus();
                return;
            }
            simpleState = SimpleAdjustmentState.Neutral;
            simpleCustom = false;
            SetSimpleStateControls();
            SaveSimpleSettingsNow();
        }

        void OnAdvancedStyleChanged()
        {
            if (!simpleUiReady || simpleUpdating || runtimeState == null) return;
            simpleBaseState = runtimeState.DeepClone();
            simpleState = SimpleAdjustmentState.Neutral;
            simpleCustom = true;
            SetSimpleStateControls();
            UpdateSimpleStatus();
            QueueAdvancedStyleApply();
        }

        void UpdateSimpleStatus()
        {
            if (simpleStatus == null) return;
            simpleStatus.Text = simpleCustom ? Local("深度参数已自定义", "Custom advanced settings") : Local("拖动预览 · 点击数值精准输入", "Drag to preview. Save to keep changes.");
        }

        void ScheduleSimpleSettingsSave()
        {
            simpleSaveTimer.Stop();
            simpleSaveTimer.Start();
        }

        void SaveSimpleSettingsNow()
        {
            if (!simpleUiReady) return;
            simpleState = ReadSimpleState();
            settings.SimpleBrightness = simpleState.Brightness;
            settings.SimpleDarkArea = simpleState.DarkArea;
            settings.SimpleHighlightSuppression = simpleState.HighlightSuppression;
            settings.SimpleColor = simpleState.Color;
            settings.SimpleTonalDepth = simpleState.TonalDepth;
            settings.SimpleTemperature = simpleState.Temperature;
            settings.Save();
        }

        void SaveSimpleSettingsOnExit() => SaveSimpleSettingsNow();

        void ResetSimpleState()
        {
            simpleState = SimpleAdjustmentState.Neutral;
            simpleCustom = false;
            simpleBaseState = runtimeState?.DeepClone();
            SetSimpleStateControls();
            SaveSimpleSettingsNow();
        }
    }
}
