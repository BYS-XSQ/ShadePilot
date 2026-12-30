using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using DisplayPresetPrototype;
using Ink = System.Drawing.Color;

namespace ShadePilotWpf
{
    public partial class MainWindow
    {
        WrapPanel comparisonRow;
        bool folded;

        static AppTheme SunsetTheme() => new AppTheme("暖砂",
            Ink.FromArgb(255,252,247), Ink.White, Ink.FromArgb(255,252,247), Ink.FromArgb(244,239,230),
            Ink.FromArgb(188,66,26), Ink.FromArgb(255,235,218), Ink.FromArgb(244,239,230),
            Ink.FromArgb(49,40,35), Ink.FromArgb(115,98,86), Ink.White);

        void InstallLandscape()
        {
            Landscape.Background = MountainScene();
            RefreshFoldLabel();
            PlaceOriginal();
        }

        void RefreshFoldLabel()
        {
            FoldButton.Content = folded ? Local("展开预览 ↓","Preview ↓") : Local("收起预览 ↑","Hide preview ↑");
        }

        void FoldScene(object sender, RoutedEventArgs e)
        {
            if (heldPreview != null || comparing) return;
            folded = !folded;
            RefreshFoldLabel();
            PlaceOriginal();
            if (!folded) Reveal(Landscape);
        }

        void PlaceOriginal()
        {
            Landscape.Visibility = folded ? Visibility.Collapsed : Visibility.Visible;
            if (folded)
            {
                SceneAction.Content = null;
                originalButton.Margin = new Thickness(0,0,5,0);
                originalButton.ClearValue(BackgroundProperty);
                originalButton.ClearValue(ForegroundProperty);
                originalButton.ClearValue(BorderBrushProperty);
                comparisonRow.Children.Insert(0, originalButton);
            }
            else
            {
                comparisonRow.Children.Remove(originalButton);
                originalButton.Background = new SolidColorBrush(Color.FromArgb(197,39,33,31));
                originalButton.Foreground = Brushes.White;
                originalButton.BorderBrush = new SolidColorBrush(Color.FromArgb(65,255,255,255));
                originalButton.Margin = new Thickness(0);
                SceneAction.Content = originalButton;
            }
        }

        void SwitchSurface(string page)
        {
            bool tools = page == "Tools";
            FoldButton.Visibility = tools ? Visibility.Collapsed : Visibility.Visible;
            Landscape.Visibility = tools || folded ? Visibility.Collapsed : Visibility.Visible;
            Reveal(tools ? ToolsPage : page == "Display" ? DisplayPage : StylePage);
        }

        static void Reveal(FrameworkElement target)
        {
            if (SystemParameters.ClientAreaAnimation && target.IsLoaded)
                target.BeginAnimation(OpacityProperty, new DoubleAnimation(.55,1,TimeSpan.FromMilliseconds(175))
                    { FillBehavior = FillBehavior.Stop, EasingFunction = new QuadraticEase() });
        }

        // The panel is a reference image. The active display LUT already affects it.
        internal static Brush MountainScene(StylePresetData preset = null)
        {
            var ramp = preset == null ? GammaRamp.CreateIdentity() :
                GammaRampController.BuildStyleRamp(GammaRamp.CreateIdentity(),preset.Shadows,preset.Highlights,
                    preset.Midtones,preset.BlackPoint,preset.WhitePoint,preset.ContrastPivot,preset.Temperature,
                    preset.Tint,preset.Vibrance,preset.Exposure,preset.ShadowRange,preset.HighlightRange,preset.TransitionSoftness);
            Color Tone(Color c) => Color.FromRgb((byte)(ramp.Red[c.R]>>8),(byte)(ramp.Green[c.G]>>8),(byte)(ramp.Blue[c.B]>>8));
            var scene = new DrawingGroup { ClipGeometry = new RectangleGeometry(new Rect(0,22,450,116)) };
            using (var dc = scene.Open())
            {
                var sky = new LinearGradientBrush { EndPoint = new Point(0,1) };
                sky.GradientStops.Add(new GradientStop(Tone(Color.FromRgb(150,174,185)),0));
                sky.GradientStops.Add(new GradientStop(Tone(Color.FromRgb(255,212,160)),.55));
                sky.GradientStops.Add(new GradientStop(Tone(Color.FromRgb(216,105,51)),1));
                dc.DrawRectangle(sky,null,new Rect(0,0,450,160));
                dc.DrawEllipse(new SolidColorBrush(Tone(Color.FromRgb(255,245,198))),null,new Point(284,68),36,36);
                long seed = 31;
                double RandomUnit() => (seed = seed*16807%2147483647)/2147483647.0;
                string[] colors = { "#BC8366","#A15C44","#6F4742","#44373A","#252831","#141E26" };
                for (int layer=0; layer<colors.Length; layer++)
                {
                    var ridge = new StreamGeometry();
                    using (var path = ridge.Open())
                    {
                        path.BeginFigure(new Point(0,160),true,true);
                        double noise = 0;
                        for (int x=0; x<=450; x++)
                        {
                            noise = noise*.88+(RandomUnit()-.5)*4;
                            double y = 82+layer*15+14*Math.Sin(x/53d+layer*2)+6*Math.Cos(x/21d+layer)
                                +noise-38*Math.Pow((x-240)/240d,2);
                            path.LineTo(new Point(x,y),false,false);
                            if (layer>=4 && RandomUnit()<.5)
                            {
                                path.LineTo(new Point(x+1,y-RandomUnit()*11-1),false,false);
                                path.LineTo(new Point(x+2,y+2),false,false);
                            }
                        }
                        path.LineTo(new Point(450,160),false,false);
                    }
                    dc.DrawGeometry(new SolidColorBrush(Tone((Color)ColorConverter.ConvertFromString(colors[layer]))),null,ridge);
                }
            }
            var brush = new DrawingBrush(scene) { Stretch = Stretch.UniformToFill };
            brush.Freeze();
            return brush;
        }
    }
}
