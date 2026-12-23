using System.Threading.Tasks;
using System.Threading;
using System.Net.Http;
using System.Collections.Generic;
using System.Linq;
using System.IO;
using System;
using System.Net;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Diagnostics;
using System.Windows.Threading;

namespace OldWinAI
{

    internal class Surface : Window
    {
        protected Settings config;
        protected static readonly Brush Navy = Paint("#10203B"), Muted = Paint("#51627C"),
            Teal = Paint("#007561"), Paper = Paint("#F1F5F9"), White = Brushes.White;
        protected static Brush Paint(string color) => (Brush)new BrushConverter().ConvertFromString(color);
        protected string T(string text) => text.Split('|')[config.Locale - 1];
        protected static Thickness Gap(double n) => new Thickness(0, 0, 0, n);
        protected static TextBlock LabelOf(string text, double size = 14, Brush ink = null) => new TextBlock()
        { Text = text, FontSize = size, Foreground = ink ?? Navy, VerticalAlignment = VerticalAlignment.Center, TextWrapping = TextWrapping.Wrap };

        protected static Button ButtonOf(string text, Action action, bool primary = false)
        {
            var button = new Button
            {
                Content = text,
                Padding = new Thickness(15, 7, 15, 7),
                MinHeight = 34,
                Background = primary ? Teal : White,
                Foreground = primary ? White : Navy,
                BorderBrush = primary ? Teal : Paint("#CAD5E2"),
                Margin = new Thickness(6, 0, 0, 0),
                Cursor = System.Windows.Input.Cursors.Hand
            };
            if (primary)
                button.IsEnabledChanged += (_, e) => button.Foreground = (bool)e.NewValue ? White : Muted;
            button.Click += (sender, args) => action();
            return button;
        }

        protected static StackPanel Row(params UIElement[] items)
        {
            var panel = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
            foreach (var item in items) panel.Children.Add(item);
            return panel;
        }

        protected static DockPanel Line(UIElement left, UIElement right)
        {
            var panel = new DockPanel();
            DockPanel.SetDock(right, Dock.Right);
            panel.Children.Add(right);
            panel.Children.Add(left);
            return panel;
        }

        protected static StackPanel Brand(ClientSpec spec)
        {
            using (var input = typeof(Surface).Assembly.GetManifestResourceStream(spec.Icon))
            {
                var svg = System.Xml.Linq.XDocument.Load(input);
                var path = svg.Descendants().Single(e => e.Name.LocalName == "path");
                var icon = new System.Windows.Shapes.Path
                {
                    Data = Geometry.Parse((string)path.Attribute("d")),
                    Fill = Paint((string)path.Attribute("fill") ?? "#151515"),
                    Stretch = Stretch.Uniform,
                    Width = 30,
                    Height = 30,
                    Margin = new Thickness(0, 0, 12, 0)
                };
                var title = LabelOf(spec.Name, 19);
                title.FontWeight = FontWeights.SemiBold;
                return Row(icon, title);
            }
        }

        protected Surface(Settings settings)
        {
            config = settings;
            Background = Paper;
            FontFamily = new FontFamily("Segoe UI, Microsoft YaHei UI, Microsoft JhengHei UI");
            FontSize = 14;
            UseLayoutRounding = true;
            Icon = BitmapDecoder.Create(new Uri("pack://application:,,,/oldwinai;component/oldwinai.ico"), BitmapCreateOptions.None, BitmapCacheOption.OnLoad).Frames.Last();
            WindowStartupLocation = WindowStartupLocation.CenterScreen;
        }
    }

}
