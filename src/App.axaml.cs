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
                L.Init(MainWindow.Screenshots ? "it" : s.Language);   // le schermate del wiki sono in italiano
                d.MainWindow = new MainWindow(s);
            }
            base.OnFrameworkInitializationCompleted();
        }
    }
}
