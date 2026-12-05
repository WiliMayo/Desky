using System.Threading;
using System.Windows;

namespace Desky;

public partial class App : Application
{
    // Nombre único para detectar si ya hay una Desky abierta en esta sesión de Windows.
    const string InstanceId = "Desky-3f6b8a52-9d1e-4c7a-b2f0-6e5d4a1c8b97";

    Mutex? instanceMutex;
    EventWaitHandle? showRequest;
    RegisteredWaitHandle? showRequestWait;
    PetManager? manager;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        DispatcherUnhandledException += OnUnhandledException;
        // Las mascotas se ocultan y se cierran por separado: la app solo termina con "Cerrar Desky".
        ShutdownMode = ShutdownMode.OnExplicitShutdown;

        instanceMutex = new Mutex(initiallyOwned: true, $@"Local\{InstanceId}", out bool isFirst);
        showRequest = new EventWaitHandle(false, EventResetMode.AutoReset, $@"Local\{InstanceId}-show");

        if (!isFirst)
        {
            // Ya hay una abierta: se le pide que muestre sus mascotas (por si estaban ocultas) y esta se cierra.
            showRequest.Set();
            instanceMutex.Dispose();
            instanceMutex = null;
            Shutdown();
            return;
        }

        manager = new PetManager();
        manager.Start();
        if (e.Args.Contains("--ajustes", StringComparer.OrdinalIgnoreCase)) manager.OpenSettings();

        showRequestWait = ThreadPool.RegisterWaitForSingleObject(showRequest,
            (_, _) => Dispatcher.BeginInvoke(() => manager.ShowAll()),
            null, Timeout.Infinite, executeOnlyOnce: false);
    }

    /// <summary>
    /// Un error inesperado no debe cerrar a las mascotas sin avisar: se anota en
    /// %AppData%\Desky\error.log, se avisa una vez y la app sigue funcionando.
    /// </summary>
    void OnUnhandledException(object sender, System.Windows.Threading.DispatcherUnhandledExceptionEventArgs e)
    {
        e.Handled = true;
        try
        {
            string log = System.IO.Path.Combine(System.IO.Path.GetDirectoryName(AppSettings.FilePath)!, "error.log");
            System.IO.File.AppendAllText(log, $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] {e.Exception}\n\n");
        }
        catch (Exception) { /* sin registro, pero seguimos */ }

        if (errorShown) return;
        errorShown = true;
        MessageBox.Show($"Desky tuvo un error pero sigue funcionando:\n\n{e.Exception.Message}\n\n" +
                        "Los detalles están en %AppData%\\Desky\\error.log", "Desky",
                        MessageBoxButton.OK, MessageBoxImage.Warning);
    }

    bool errorShown;

    protected override void OnSessionEnding(SessionEndingCancelEventArgs e)
    {
        // Al apagar o cerrar sesión puede que las ventanas no lleguen a cerrarse con normalidad.
        manager?.SaveSettings();
        base.OnSessionEnding(e);
    }

    protected override void OnExit(ExitEventArgs e)
    {
        showRequestWait?.Unregister(null);
        showRequest?.Dispose();
        if (instanceMutex is not null)
        {
            instanceMutex.ReleaseMutex();
            instanceMutex.Dispose();
        }
        base.OnExit(e);
    }
}
