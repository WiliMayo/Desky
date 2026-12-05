using System.Globalization;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using Desky.Pet;

namespace Desky;

/// <summary>Ventana de ajustes. Los cambios se aplican al pulsar Aceptar.</summary>
public partial class SettingsWindow : Window
{
    static readonly (string Label, int Scale)[] Sizes =
        [("Pequeño", 1), ("Normal", 2), ("Grande", 3), ("Enorme", 4)];

    static readonly (string Label, Corner Corner)[] Corners =
    [
        ("Abajo a la derecha", Corner.BottomRight),
        ("Abajo a la izquierda", Corner.BottomLeft),
        ("Arriba a la derecha", Corner.TopRight),
        ("Arriba a la izquierda", Corner.TopLeft),
    ];

    readonly PetManager manager;

    public SettingsWindow(PetManager manager)
    {
        InitializeComponent();
        this.manager = manager;
        var s = manager.Settings;

        Fill(BehaviorBox, PetManager.Behaviors.Select(b => b.Label), Array.FindIndex(PetManager.Behaviors, b => b.Behavior == s.Behavior));
        Fill(SizeBox, Sizes.Select(x => x.Label), Array.FindIndex(Sizes, x => x.Scale == s.Scale));
        Fill(CornerBox, Corners.Select(c => c.Label), Array.FindIndex(Corners, c => c.Corner == s.Sleep.Corner));

        SpeedSlider.Value = s.Speed;
        SpeedLabel.Text = SpeedSlider.Value.ToString("0.0", CultureInfo.CurrentCulture);
        TopmostBox.IsChecked = s.Topmost;
        BubblesBox.IsChecked = s.ShowBubbles;
        StartupBox.IsChecked = SafeIsStartupEnabled();
        SleepBox.IsChecked = s.Sleep.Enabled;
        SleepStartBox.Text = s.Sleep.Start.ToString("HH\\:mm", CultureInfo.InvariantCulture);
        SleepEndBox.Text = s.Sleep.End.ToString("HH\\:mm", CultureInfo.InvariantCulture);
    }

    static void Fill(ComboBox box, IEnumerable<string> labels, int selected)
    {
        box.ItemsSource = labels.ToList();
        box.SelectedIndex = Math.Max(0, selected);
    }

    void SpeedSlider_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
    {
        // También salta mientras se carga el XAML, cuando la etiqueta aún no existe.
        if (SpeedLabel is not null) SpeedLabel.Text = e.NewValue.ToString("0.0", CultureInfo.CurrentCulture);
    }

    void OpenSkins_Click(object sender, RoutedEventArgs e) => PetManager.OpenSkinsFolder();

    // IsCancel solo cierra ventanas abiertas como diálogo; esta no lo es. (También responde a Esc.)
    void Cancel_Click(object sender, RoutedEventArgs e) => Close();

    void Accept_Click(object sender, RoutedEventArgs e)
    {
        if (!TryParseTime(SleepStartBox.Text, out var start) || !TryParseTime(SleepEndBox.Text, out var end))
        {
            ShowError("Escribe las horas de sueño como HH:mm, por ejemplo 23:00 y 07:30.");
            return;
        }
        if (SleepBox.IsChecked == true && start == end)
        {
            ShowError("La hora de dormir y la de despertar no pueden ser la misma.");
            return;
        }

        var s = manager.Settings;
        s.Behavior = PetManager.Behaviors[BehaviorBox.SelectedIndex].Behavior;
        s.Scale = Sizes[SizeBox.SelectedIndex].Scale;
        s.Speed = SpeedSlider.Value;
        s.Topmost = TopmostBox.IsChecked == true;
        s.ShowBubbles = BubblesBox.IsChecked == true;
        s.Sleep.Enabled = SleepBox.IsChecked == true;
        s.Sleep.Start = start;
        s.Sleep.End = end;
        s.Sleep.Corner = Corners[CornerBox.SelectedIndex].Corner;

        if (StartupBox.IsChecked != SafeIsStartupEnabled())
        {
            try
            {
                StartupRegistration.SetEnabled(StartupBox.IsChecked == true);
            }
            catch (Exception ex) when (ex is UnauthorizedAccessException or System.Security.SecurityException or IOException)
            {
                ShowError($"No se pudo cambiar el inicio con Windows: {ex.Message}");
                return;
            }
        }

        manager.ApplySettings();
        Close();
    }

    static bool TryParseTime(string text, out TimeOnly time) =>
        TimeOnly.TryParseExact(text.Trim(), ["H:mm", "HH:mm"], CultureInfo.InvariantCulture, DateTimeStyles.None, out time);

    static bool SafeIsStartupEnabled()
    {
        try { return StartupRegistration.IsEnabled(); }
        catch (Exception ex) when (ex is UnauthorizedAccessException or System.Security.SecurityException or IOException) { return false; }
    }

    void ShowError(string message)
    {
        ErrorText.Text = message;
        ErrorText.Visibility = Visibility.Visible;
    }
}
