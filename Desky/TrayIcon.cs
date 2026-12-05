using Forms = System.Windows.Forms;

namespace Desky;

/// <summary>
/// Icono en la bandeja del sistema con el menú de la mascota. El mismo menú se abre
/// al hacer clic derecho sobre ella, así siempre hay una forma de mostrarla o cerrarla.
/// </summary>
internal sealed class TrayIcon : IDisposable
{
    readonly Forms.NotifyIcon icon;
    readonly Forms.ContextMenuStrip menu = new();

    public TrayIcon(MainWindow pet)
    {
        var pauseItem = new Forms.ToolStripMenuItem("Pausar", null, (_, _) => pet.TogglePause());
        var topmostItem = new Forms.ToolStripMenuItem("Siempre encima", null, (_, _) => pet.Topmost = !pet.Topmost);
        var visibleItem = new Forms.ToolStripMenuItem("Ocultar", null, (_, _) => pet.ToggleVisible());
        var exitItem = new Forms.ToolStripMenuItem("Cerrar", null, (_, _) => pet.Close());

        menu.Items.AddRange([pauseItem, topmostItem, visibleItem, new Forms.ToolStripSeparator(), exitItem]);
        menu.Opening += (_, _) =>
        {
            pauseItem.Text = pet.IsPaused ? "Seguir el cursor" : "Pausar";
            pauseItem.Enabled = pet.IsVisible;
            topmostItem.Checked = pet.Topmost;
            visibleItem.Text = pet.IsVisible ? "Ocultar" : "Mostrar";
        };

        icon = new Forms.NotifyIcon
        {
            Text = "Desky",
            Icon = LoadIcon(),
            ContextMenuStrip = menu,
            Visible = true,
        };
        icon.MouseDoubleClick += (_, e) =>
        {
            if (e.Button == Forms.MouseButtons.Left) pet.ToggleVisible();
        };
    }

    public void ShowMenuAtCursor() => menu.Show(Forms.Cursor.Position);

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
        menu.Dispose();
    }
}
