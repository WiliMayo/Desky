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
    MainWindow? pet;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        instanceMutex = new Mutex(initiallyOwned: true, $@"Local\{InstanceId}", out bool isFirst);
        showRequest = new EventWaitHandle(false, EventResetMode.AutoReset, $@"Local\{InstanceId}-show");

        if (!isFirst)
        {
            // Ya hay una abierta: se le pide que se muestre (por si estaba oculta) y esta se cierra.
            showRequest.Set();
            instanceMutex.Dispose();
            instanceMutex = null;
            Shutdown();
            return;
        }

        pet = new MainWindow();
        pet.Show();

        showRequestWait = ThreadPool.RegisterWaitForSingleObject(showRequest,
            (_, _) => Dispatcher.BeginInvoke(() => pet.ShowPet()),
            null, Timeout.Infinite, executeOnlyOnce: false);
    }

    protected override void OnSessionEnding(SessionEndingCancelEventArgs e)
    {
        // Al apagar o cerrar sesión puede que la ventana no llegue a cerrarse con normalidad.
        pet?.SaveSettings();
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
