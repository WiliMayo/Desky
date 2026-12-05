using Forms = System.Windows.Forms;

namespace Desky;

/// <summary>
/// Icono en la bandeja del sistema con el menú de la mascota. El mismo menú se abre
/// al hacer clic derecho sobre ella, así siempre hay una forma de mostrarla o cerrarla.
/// </summary>
internal sealed class TrayIcon : IDisposable
{
    static readonly (string Label, int Scale)[] Sizes =
        [("Pequeño", 1), ("Normal", 2), ("Grande", 3), ("Enorme", 4)];

    static readonly (string Label, double Speed)[] Speeds =
        [("Lenta", 1.5), ("Normal", 2.5), ("Rápida", 4.0)];

    readonly Forms.NotifyIcon icon;
    readonly Forms.ContextMenuStrip menu = new();

    public TrayIcon(MainWindow pet)
    {
        var pauseItem = new Forms.ToolStripMenuItem("Pausar", null, (_, _) => pet.TogglePause());
        var topmostItem = new Forms.ToolStripMenuItem("Siempre encima", null, (_, _) => pet.ToggleTopmost());
        var sizeMenu = new Forms.ToolStripMenuItem("Tamaño");
        var speedMenu = new Forms.ToolStripMenuItem("Velocidad");
        var visibleItem = new Forms.ToolStripMenuItem("Ocultar", null, (_, _) => pet.ToggleVisible());
        var exitItem = new Forms.ToolStripMenuItem("Cerrar", null, (_, _) => pet.Close());

        foreach (var (label, scale) in Sizes)
            sizeMenu.DropDownItems.Add(new Forms.ToolStripMenuItem(label, null, (_, _) => pet.PetScale = scale) { Tag = scale });
        foreach (var (label, speed) in Speeds)
            speedMenu.DropDownItems.Add(new Forms.ToolStripMenuItem(label, null, (_, _) => pet.PetSpeed = speed) { Tag = speed });

        menu.Items.AddRange([pauseItem, topmostItem, sizeMenu, speedMenu, visibleItem,
                             new Forms.ToolStripSeparator(), exitItem]);

        // Los textos y las marcas se actualizan cada vez que se abre el menú.
        menu.Opening += (_, _) =>
        {
            pauseItem.Text = pet.IsPaused ? "Seguir el cursor" : "Pausar";
            pauseItem.Enabled = pet.IsVisible;
            topmostItem.Checked = pet.Topmost;
            visibleItem.Text = pet.IsVisible ? "Ocultar" : "Mostrar";
            foreach (Forms.ToolStripMenuItem item in sizeMenu.DropDownItems)
                item.Checked = (int)item.Tag! == pet.PetScale;
            foreach (Forms.ToolStripMenuItem item in speedMenu.DropDownItems)
                item.Checked = Math.Abs((double)item.Tag! - pet.PetSpeed) < 0.01;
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
