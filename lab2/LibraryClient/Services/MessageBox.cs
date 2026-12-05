using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;

namespace LibraryClient.Services
{
    public enum MessageKind { Info, Warning, Error, Question }

    /// <summary>Модальне вікно повідомлення (в Avalonia немає вбудованого MessageBox).</summary>
    public static class MessageBox
    {
        public static async Task<bool> Show(Window owner, string text, string title,
                                            MessageKind kind = MessageKind.Info, bool yesNo = false)
        {
            var win = new Window
            {
                Title = title, Width = 400, SizeToContent = SizeToContent.Height, CanResize = false,
                WindowStartupLocation = WindowStartupLocation.CenterOwner, ShowInTaskbar = false
            };
            bool result = false;

            string symbol = kind == MessageKind.Error ? "✕" : kind == MessageKind.Warning ? "!" : kind == MessageKind.Question ? "?" : "i";
            Color color = kind == MessageKind.Error ? Color.Parse("#D93025") : kind == MessageKind.Warning ? Color.Parse("#F2A600") : Color.Parse("#1A73E8");
            var icon = new Border
            {
                Width = 36, Height = 36, CornerRadius = new CornerRadius(18), Background = new SolidColorBrush(color),
                Margin = new Thickness(0, 0, 14, 0), VerticalAlignment = VerticalAlignment.Top,
                Child = new TextBlock
                {
                    Text = symbol, Foreground = Brushes.White, FontSize = 20, FontWeight = FontWeight.Bold,
                    HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center
                }
            };
            var message = new TextBlock { Text = text, TextWrapping = TextWrapping.Wrap, VerticalAlignment = VerticalAlignment.Center };
            var top = new DockPanel { Margin = new Thickness(20, 20, 20, 10) };
            DockPanel.SetDock(icon, Dock.Left);
            top.Children.Add(icon);
            top.Children.Add(message);

            var buttons = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(10) };
            Button Make(string caption, bool value, string cls)
            {
                var b = new Button { Content = caption, IsDefault = value, MinWidth = 80 };
                b.Classes.Add(cls);
                b.Click += (s, e) => { result = value; win.Close(); };
                return b;
            }
            if (yesNo)
            {
                buttons.Children.Add(Make("Так", true, "primary"));
                buttons.Children.Add(Make("Ні", false, "secondary"));
            }
            else buttons.Children.Add(Make("OK", true, "primary"));

            var root = new StackPanel();
            root.Children.Add(top);
            root.Children.Add(buttons);
            win.Content = root;
            await win.ShowDialog(owner);
            return result;
        }
    }
}
