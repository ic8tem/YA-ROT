using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;

namespace YaRot
{
    public class App : Application
    {
        public override void Initialize() => AvaloniaXamlLoader.Load(this);

        public override void OnFrameworkInitializationCompleted()
        {
            if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime d)
            {
                var s = AppSettings.Load();
                Pal.Load(s.Schema);
                d.MainWindow = new MainWindow(s);
            }
            base.OnFrameworkInitializationCompleted();
        }
    }
}
