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

        AppPaths.MigrateFromExeFolder();
        StartupRegistration.MigrateFromRegistry();
        manager = new PetManager();
        manager.Start();
        if (e.Args.Contains("--ajustes", StringComparer.OrdinalIgnoreCase)) manager.OpenSettings();

        showRequestWait = ThreadPool.RegisterWaitForSingleObject(showRequest,
            (_, _) => Dispatcher.BeginInvoke(() => manager.ShowAll()),
            null, Timeout.Infinite, executeOnlyOnce: false);
    }

    /// <summary>
    /// Un error inesperado no debe cerrar a las mascotas sin avisar: se anota en
    /// error.log (junto a Desky.exe), se avisa una vez y la app sigue funcionando.
    /// </summary>
    void OnUnhandledException(object sender, System.Windows.Threading.DispatcherUnhandledExceptionEventArgs e)
    {
        e.Handled = true;
        try
        {
            System.IO.Directory.CreateDirectory(AppPaths.DataFolder);
            System.IO.File.AppendAllText(AppPaths.ErrorLog, $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] {e.Exception}\n\n");
        }
        catch (Exception) { /* sin registro, pero seguimos */ }

        if (errorShown) return;
        errorShown = true;
        MessageBox.Show(string.Format(Strings.Current.UnexpectedError, e.Exception.Message, AppPaths.ErrorLog), "Desky",
                        MessageBoxButton.OK, MessageBoxImage.Warning);
    }

    bool errorShown;

    protected override void OnSessionEnding(SessionEndingCancelEventArgs e)
    {
        // Al apagar o cerrar sesión puede que las ventanas no lleguen a cerrarse con normalidad.
        manager?.SaveSettings(quiet: true);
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
