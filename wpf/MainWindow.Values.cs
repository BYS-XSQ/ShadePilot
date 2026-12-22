using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace ShadePilotWpf
{
    public partial class MainWindow
    {
        void DecorateSlider(Slider slider, bool percent)
        {
            if (slider.Parent is not StackPanel panel) return;
            int index = panel.Children.IndexOf(slider);
            if (index < 1 || panel.Children[index-1] is not TextBlock label) return;
            panel.Children.RemoveAt(index-1);
            var header = new DockPanel { Margin = label.Margin };
            label.Margin = new Thickness(0);
            label.VerticalAlignment = VerticalAlignment.Center;
            label.TextTrimming = TextTrimming.CharacterEllipsis;
            label.ToolTip = label.Text;
            label.SetResourceReference(TextBlock.ForegroundProperty, "Text");
            var input = new TextBox {
                Tag = "compact-value", Width = percent ? 51 : 45, Height = 23, MinHeight = 23,
                FontFamily = new FontFamily("Consolas"), FontSize = 12,
                TextAlignment = TextAlignment.Center, VerticalContentAlignment = VerticalAlignment.Center,
                Padding = new Thickness(2,0,2,0), Style = (Style)FindResource("LPTextBox"),
                ToolTip = $"{label.Text}  {slider.Minimum} … {slider.Maximum}   ↵ / Esc"
            };
            System.Windows.Automation.AutomationProperties.SetName(input,label.Text);
            System.Windows.Automation.AutomationProperties.SetName(slider,label.Text);
            DockPanel.SetDock(input,Dock.Right);
            header.Children.Add(input);
            header.Children.Add(label);
            panel.Children.Insert(index-1,header);
            if (panel == MonitorControls)
            {
                panel.Children.Remove(slider);
                header.LastChildFill = true;
                header.Height = 38;
                label.Width = 76;
                header.Children.Add(slider);
                input.SetBinding(IsEnabledProperty, new System.Windows.Data.Binding("IsEnabled") { Source = slider });
            }
            slider.Margin = new Thickness(0);
            slider.Height = 21;
            slider.IsSnapToTickEnabled = panel != MonitorControls;
            input.ToolTipOpening += (_,__) => input.ToolTip = $"{label.Text}  {slider.Minimum} … {slider.Maximum}   ↵ / Esc";
            slider.TickFrequency = 1;
            slider.SmallChange = 1;
            void Refresh()
            {
                input.Text = Math.Round(slider.Value).ToString() + (percent && !input.IsKeyboardFocused ? "%" : "");
            }
            void Commit()
            {
                if (int.TryParse(input.Text.Trim().TrimEnd('%'), out var value))
                    slider.Value = Math.Clamp(value, slider.Minimum, slider.Maximum);
                Refresh();
            }
            input.PreviewMouseLeftButtonDown += (_,e) => {
                if (!input.IsKeyboardFocused) { input.Focus(); e.Handled = true; }
            };
            input.GotKeyboardFocus += (_,__) => { Refresh(); input.SelectAll(); };
            input.LostKeyboardFocus += (_,__) => Commit();
            input.PreviewKeyDown += (_,e) => {
                if (e.Key == Key.Enter || e.Key == Key.Escape)
                {
                    if (e.Key == Key.Enter) Commit(); else Refresh();
                    slider.Focus();
                }
                else if (e.Key == Key.Up || e.Key == Key.Down)
                {
                    int step = Keyboard.Modifiers.HasFlag(ModifierKeys.Shift) ? 10 : 1;
                    double start = int.TryParse(input.Text, out var v) ? v : slider.Value;
                    slider.Value = Math.Clamp(start + (e.Key == Key.Up ? step : -step), slider.Minimum, slider.Maximum);
                    Refresh();
                    input.SelectAll();
                }
                else return;
                e.Handled = true;
            };
            slider.ValueChanged += (_,__) => Refresh();
            Refresh();
        }
    }
}
