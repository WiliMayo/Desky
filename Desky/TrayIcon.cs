using Forms = System.Windows.Forms;

namespace Desky;

/// <summary>
/// Icono en la bandeja del sistema. Su menú (y el del clic derecho sobre una mascota) los arma
/// <see cref="PetManager"/> cada vez que se abren, así siempre muestran el estado actual.
/// </summary>
internal sealed class TrayIcon : IDisposable
{
    readonly PetManager manager;
    readonly Forms.NotifyIcon icon;
    readonly Forms.ContextMenuStrip trayMenu = new();
    readonly Forms.ContextMenuStrip petMenu = new();

    public TrayIcon(PetManager manager)
    {
        this.manager = manager;

        trayMenu.Opening += (_, e) =>
        {
            Rebuild(trayMenu, null);
            e.Cancel = false;   // WinForms cancela la apertura si el menú estaba vacío
        };

        icon = new Forms.NotifyIcon
        {
            Text = "Desky",
            Icon = LoadIcon(),
            ContextMenuStrip = trayMenu,
            Visible = true,
        };
        icon.MouseDoubleClick += (_, e) =>
        {
            if (e.Button == Forms.MouseButtons.Left) manager.ToggleVisible();
        };
    }

    /// <summary>Menú de una mascota concreta, en la posición del cursor.</summary>
    public void ShowPetMenu(PetWindow pet)
    {
        Rebuild(petMenu, pet);
        petMenu.Show(Forms.Cursor.Position);
    }

    void Rebuild(Forms.ContextMenuStrip menu, PetWindow? pet)
    {
        foreach (var old in menu.Items.Cast<Forms.ToolStripItem>().ToList()) old.Dispose();
        menu.Items.Clear();
        manager.FillMenu(menu.Items, pet);
    }

    static System.Drawing.Icon LoadIcon()
    {
        var resource = System.Windows.Application.GetResourceStream(
            new Uri("pack://application:,,,/Resources/Ekoico.ico", UriKind.Absolute));
        using var stream = resource.Stream;
        return new System.Drawing.Icon(stream, Forms.SystemInformation.SmallIconSize);
    }

    public void Dispose()
    {
        icon.Visible = false;
        icon.Dispose();
        trayMenu.Dispose();
        petMenu.Dispose();
    }
}
