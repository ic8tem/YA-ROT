using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;

namespace YaRot
{
    public class App : Application
    {
        public override void Initialize() => AvaloniaXamlLoader.Load(this);

        public override void OnFrameworkInitializationCompleted()
        {
            // un errore nell'interfaccia non deve chiudere il programma: si scrive in Dati/errori.txt e si va avanti
            Avalonia.Threading.Dispatcher.UIThread.UnhandledException += (_, e) => { ErrorLog.Write("interfaccia", e.Exception); e.Handled = true; };
            if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime d)
            {
                var s = AppSettings.Load();
                // 0.7.4: ogni pressione del mouse arrivata a una finestra va nel registro (pulsanti che non rispondono su Linux KDE)
                Avalonia.Input.InputElement.PointerPressedEvent.AddClassHandler<Avalonia.Controls.Window>((w, e) =>
                {
                    var p = e.GetPosition(w);
                    DiagLog.Write("premuto", $"{w.GetType().Name} «{w.Title}» {p.X:0},{p.Y:0} su {(e.Source as Avalonia.Visual)?.GetType().Name}");
                }, Avalonia.Interactivity.RoutingStrategies.Tunnel, true);
                if (CommandLine.ForceSetup) { s.FirstRunDone = false; DiagLog.Write("avvio", "--force-setup: prima configurazione di nuovo"); }
                Pal.Load(s.Schema);
                // il programma si chiude solo con «Chiudi YA-ROT» / × / chiusura della finestra principale: nascondere la mappa e
                // chiudere la striscia per passare alla mappa non deve mai far credere ad Avalonia che non ci siano più finestre
                d.ShutdownMode = ShutdownMode.OnExplicitShutdown;
                L.Init(MainWindow.Screenshots ? "it" : s.Language);   // le schermate del wiki sono in italiano
                d.MainWindow = new MainWindow(s);
            }
            base.OnFrameworkInitializationCompleted();
        }
    }
}
