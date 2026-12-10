// YA-ROT - avviso di aggiornamento: «Installa adesso / Più tardi» (Windows, setup firmato), «riavvia» (Linux portatile) o il
// collegamento alla pagina dei download (Mac e pacchetti di sistema). L'avviso automatico non ruba la tastiera: Invio vale «Più tardi».
using System.Diagnostics;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;

namespace YaRot
{
    public sealed class UpdateWindow : Window
    {
        public bool Install;

        public UpdateWindow(string title, string text, string okText, bool showLater)
        {
            Title = "YA-ROT – " + L.T("aggiornamento");
            Width = 460; SizeToContent = SizeToContent.Height; CanResize = false;
            Topmost = true; ShowActivated = false;
            WindowStartupLocation = WindowStartupLocation.CenterScreen;
            Background = Pal.B(Pal.Back);
            var sp = new StackPanel { Spacing = 10, Margin = new Thickness(18, 14) };
            sp.Children.Add(new TextBlock { Text = title, FontSize = 16, FontWeight = FontWeight.Bold, Foreground = Pal.B(Pal.Fore), TextWrapping = TextWrapping.Wrap });
            sp.Children.Add(new TextBlock { Text = text, FontSize = 13, Foreground = Pal.B(Pal.Fore), TextWrapping = TextWrapping.Wrap });
            var row = U.Row(U.Pill(okText, () => { Install = true; Close(); }, true));
            if (showLater) { var later = U.Pill("Più tardi", () => Close()); later.IsDefault = true; row.Children.Add(later); }
            row.HorizontalAlignment = HorizontalAlignment.Right;
            sp.Children.Add(row);
            Content = sp;
        }

        public static void OpenPage()
        {
            try { Process.Start(new ProcessStartInfo(Updater.Page) { UseShellExecute = true }); } catch { }
        }
    }
}
