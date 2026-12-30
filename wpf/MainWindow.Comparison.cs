using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using DisplayPresetPrototype;

namespace ShadePilotWpf
{
    public partial class MainWindow
    {
        Border sharePanel;
        Button heldPreview;
        Panel filterActions;
        int applyingStyles;
        Button originalButton, rememberButton, swapButton;

        bool comparing, viewingReference;
        SimpleAdjustmentState referenceSliders, draftSliders;
        StylePresetData referenceBase, draftBase;
        bool referenceCustom, draftCustom;

        Border CompareCard()
        {
            var panel = new StackPanel();
            var card = new Border { Child = panel, Style = (Style)FindResource("LPCard"),
                Padding = new Thickness(0,9,0,4), BorderThickness = new Thickness(0,1,0,0), Background = System.Windows.Media.Brushes.Transparent, Margin = new Thickness(0,0,0,5) };
            var row = new WrapPanel { HorizontalAlignment = HorizontalAlignment.Right };
            originalButton = new Button { MinWidth = 98, Margin = new Thickness(0,0,6,0) };
            originalButton.ToolTip = Local("仅对比软件画面风格，显示器硬件设置不变。","Compare software adjustments only. Hardware settings stay active.");
            ConnectHold(originalButton);
            comparisonRow = row;
            var shortcut = new Expander { Header = Local("原画快捷键","Shortcut"), VerticalAlignment = VerticalAlignment.Center };
            originalKey = new TextBox { Text = HotkeyText(settings.HoldOriginalModifiers, settings.HoldOriginalKey),
                Width = 119, IsReadOnly = true, TextAlignment = TextAlignment.Center };
            originalKey.PreviewKeyDown += CaptureOriginalKey;
            var keys = new StackPanel { Orientation = Orientation.Horizontal };
            keys.Children.Add(originalKey);
            keys.Children.Add(B("保存快捷键",(_,__)=> { settings.Save(); RegisterHotkeys(); }));
            hotkeyInfo = Dynamic(new TextBlock { MaxWidth = 242, TextWrapping = TextWrapping.Wrap, FontSize = 11 },TextBlock.ForegroundProperty,"Muted");
            var details = new StackPanel();
            details.Children.Add(keys);
            details.Children.Add(hotkeyInfo);
            details.Visibility = Visibility.Collapsed;
            shortcut.Expanded += (_,__) => details.Visibility = Visibility.Visible;
            shortcut.Collapsed += (_,__) => details.Visibility = Visibility.Collapsed;
            shortcut.SetResourceReference(Expander.ForegroundProperty,"Text");
            rememberButton = B("",(_,__) => {
                tempA = Capture("参考效果");
                referenceSliders = ReadSimpleState();
                referenceBase = simpleBaseState?.DeepClone();
                referenceCustom = simpleCustom;
                tempB = null;
                viewingReference = false;
                RenderComparison();
            });
            rememberButton.Margin = new Thickness(0);
            rememberButton.MinHeight = 38;
            rememberButton.MinWidth = 105;
            rememberButton.ToolTip = Local("保存一份临时参考，之后可以继续调整。","Keep this look as a temporary reference.");
            swapButton = new Button { MinWidth = 98, Margin = new Thickness(0,0,8,0) };
            ConnectHold(swapButton);
            row.Children.Add(swapButton);
            row.Children.Add(rememberButton);
            var actions = new DockPanel { LastChildFill = true };
            actions.Children.Add(shortcut);
            actions.Children.Add(row);
            panel.Children.Add(actions);
            panel.Children.Add(details);
            Deactivated += (_,__) => EndHold(heldPreview);
            RenderComparison();
            return card;
        }

        void ConnectHold(Button button)
        {
            button.PreviewMouseLeftButtonDown += (_,e) => {
                e.Handled = true;
                button.Focus();
                if (button.CaptureMouse()) BeginHold(button);
            };
            button.PreviewMouseLeftButtonUp += (_,e) => { e.Handled = true; EndHold(button); };
            button.LostMouseCapture += (_,__) => EndHold(button);
            button.LostKeyboardFocus += (_,__) => EndHold(button);
            button.PreviewKeyDown += (_,e) => {
                if (e.Key != Key.Space && e.Key != Key.Enter) return;
                e.Handled = true;
                if (!e.IsRepeat) BeginHold(button);
            };
            button.PreviewKeyUp += (_,e) => {
                if (e.Key != Key.Space && e.Key != Key.Enter) return;
                e.Handled = true;
                EndHold(button);
            };
        }

        async void BeginHold(Button button)
        {
            if (heldPreview != null || comparing || !sessionReady || applyingStyles > 0)
            {
                if (button.IsMouseCaptured) button.ReleaseMouseCapture();
                return;
            }
            if (originalShown || viewingReference)
            {
                if (button.IsMouseCaptured) button.ReleaseMouseCapture();
                if (originalShown) ToggleOriginal(); else await SwapComparison();
                return;
            }
            heldPreview = button;
            if (button == originalButton) ToggleOriginal();
            else
            {
                await SwapComparison();
                if (heldPreview == null && viewingReference) await SwapComparison();
            }
        }

        void EndHold(Button button)
        {
            if (button == null || heldPreview != button) return;
            heldPreview = null;
            if (button.IsMouseCaptured) button.ReleaseMouseCapture();
            if (comparing || exiting) return;
            if (originalShown) ToggleOriginal();
            else if (viewingReference) _ = SwapComparison();
        }

        void RenderComparison()
        {
            if (originalButton == null) return;
            bool editing = !originalShown && !viewingReference && !comparing;
            originalButton.Content = originalShown
                ? heldPreview == null ? Local("返回调整","Return") : Local("松开恢复","Release")
                : Local("按住看原画","Hold original");
            originalButton.IsEnabled = editing || originalShown || heldPreview == originalButton;
            rememberButton.Content = tempA == null ? Local("设为参考","Set reference") : Local("更新参考","Update ref.");
            rememberButton.IsEnabled = editing;
            swapButton.Content = viewingReference
                ? heldPreview == null ? Local("返回调整","Return") : Local("松开恢复","Release")
                : Local("按住看参考","Hold reference");
            swapButton.IsEnabled = tempA != null && (editing || viewingReference || heldPreview == swapButton);
            filterActions.IsEnabled = editing;
            sharePanel.IsEnabled = editing;
            simpleStyleCard.IsEnabled = advancedStyleCard.IsEnabled = !originalShown && !viewingReference && !comparing;
        }

        void CancelQueuedPreview()
        {
            simpleApplyTimer.Stop();
            advancedApplyTimer.Stop();
            pendingSimpleState = pendingAdvancedState = null;
        }

        async System.Threading.Tasks.Task SwapComparison()
        {
            if (comparing || tempA == null || originalShown || !sessionReady) return;
            CancelQueuedPreview();
            if (!viewingReference)
            {
                tempB = Capture("我的调整");
                draftSliders = ReadSimpleState();
                draftBase = simpleBaseState?.DeepClone();
                draftCustom = simpleCustom;
            }
            comparing = true;
            RenderComparison();
            try
            {
                if (await ApplyPresetAsync(viewingReference ? tempB : tempA)) {
                    viewingReference = !viewingReference;
                    simpleState = viewingReference ? referenceSliders : draftSliders;
                    simpleBaseState = (viewingReference ? referenceBase : draftBase)?.DeepClone();
                    simpleCustom = viewingReference ? referenceCustom : draftCustom;
                    SetSimpleStateControls();
                }
                else SetControls(viewingReference ? tempA : tempB);
            }
            finally { comparing = false; RenderComparison(); }
        }


        async void ToggleOriginal()
        {
            if (comparing || !sessionReady) return;
            CancelQueuedPreview();
            if (!originalShown)
            {
                beforeOriginal = Capture("切换原画前");
                try {
                    gamma.RestoreAll();
                    softwareSat.Restore();
                    recovery.SetSoftwareColorMayBeActive(false);
                    NotifyAniPilotFilterState(false);
                    originalShown = true;
                    if (heldPreview == null) StylePage.ScrollToTop();
                    StyleStatus.Text = "";
                } catch(Exception ex) { StyleStatus.Text = ex.Message; }
            }
            else if (beforeOriginal != null)
            {
                comparing = true;
                RenderComparison();
                try { await ApplyPresetAsync(beforeOriginal.DeepClone()); }
                finally { comparing = false; }
            }
            RenderComparison();
        }
    }
}
