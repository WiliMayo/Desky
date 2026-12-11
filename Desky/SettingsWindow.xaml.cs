using System.Globalization;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using Desky.Pet;

namespace Desky;

/// <summary>Ventana de ajustes. Los cambios se aplican al pulsar Aceptar.</summary>
public partial class SettingsWindow : Window
{
    static readonly Corner[] Corners = [Corner.BottomRight, Corner.BottomLeft, Corner.TopRight, Corner.TopLeft];

    readonly PetManager manager;
    Strings text = Strings.Current;
    string? errorKey;   // para volver a escribir el error si cambia el idioma

    public SettingsWindow(PetManager manager)
    {
        InitializeComponent();
        this.manager = manager;
        var s = manager.Settings;

        LanguageBox.ItemsSource = Strings.Languages.Select(l => l.Name).ToList();
        LanguageBox.SelectedIndex = Math.Max(0, Array.FindIndex(Strings.Languages, l => l.Language == s.Language));
        text = Strings.For(s.Language);

        FillOptions(
            Array.IndexOf(PetManager.Behaviors, s.Behavior),
            Array.IndexOf(PetManager.Scales, s.Scale),
            Array.IndexOf(Corners, s.Sleep.Corner));
        ApplyTexts();

        SpeedSlider.Value = s.Speed;
        SpeedLabel.Text = SpeedSlider.Value.ToString("0.0", CultureInfo.CurrentCulture);
        TopmostBox.IsChecked = s.Topmost;
        BubblesBox.IsChecked = s.ShowBubbles;
        FullscreenBox.IsChecked = s.HideInFullscreen;
        StartupBox.IsChecked = SafeIsStartupEnabled();
        SleepBox.IsChecked = s.Sleep.Enabled;
        SleepStartBox.Text = s.Sleep.Start.ToString("HH\\:mm", CultureInfo.InvariantCulture);
        SleepEndBox.Text = s.Sleep.End.ToString("HH\\:mm", CultureInfo.InvariantCulture);
    }

    Language SelectedLanguage => Strings.Languages[Math.Max(0, LanguageBox.SelectedIndex)].Language;

    /// <summary>Rellena las listas con los nombres del idioma actual, conservando lo elegido.</summary>
    void FillOptions(int behavior, int size, int corner)
    {
        Fill(BehaviorBox, PetManager.Behaviors.Select(text.BehaviorName), behavior);
        Fill(SizeBox, text.SizeNames, size);
        Fill(CornerBox, Corners.Select(text.CornerName), corner);
    }

    static void Fill(ComboBox box, IEnumerable<string> labels, int selected)
    {
        box.ItemsSource = labels.ToList();
        box.SelectedIndex = Math.Max(0, selected);
    }

    void ApplyTexts()
    {
        Title = text.SettingsTitle;
        BehaviorTitle.Text = text.Behavior;
        SpeedTitle.Text = text.Speed;
        SizeTitle.Text = text.Size;
        GeneralTitle.Text = text.General;
        LanguageTitle.Text = text.LanguageLabel;
        TopmostBox.Content = text.AlwaysOnTopLong;
        BubblesBox.Content = text.BubblesLong;
        FullscreenBox.Content = text.HideInFullscreen;
        StartupBox.Content = text.StartWithWindows;
        SleepTitle.Text = text.SleepSection;
        SleepBox.Content = text.SleepEnabled;
        SleepFromText.Text = text.SleepFrom;
        SleepUntilText.Text = text.SleepUntil;
        SleepStartBox.ToolTip = text.SleepFromTip;
        SleepEndBox.ToolTip = text.SleepUntilTip;
        CornerTitle.Text = text.Corner;
        SkinsTitle.Text = text.SkinsSection;
        SkinsHelpText.Text = text.SkinsHelp;
        OpenSkinsButton.Content = text.OpenSkinsFolder;
        OkButton.Content = text.Ok;
        CancelButton.Content = text.Cancel;
        if (errorKey == nameof(Strings.BadTime)) ShowError(text.BadTime, errorKey);
        else if (errorKey == nameof(Strings.SameTime)) ShowError(text.SameTime, errorKey);
    }

    /// <summary>Al elegir otro idioma, la ventana se traduce enseguida (se guarda al pulsar Aceptar).</summary>
    void LanguageBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (BehaviorTitle is null) return;   // aún cargando el XAML
        var chosen = Strings.For(SelectedLanguage);
        if (chosen == text) return;
        text = chosen;
        FillOptions(BehaviorBox.SelectedIndex, SizeBox.SelectedIndex, CornerBox.SelectedIndex);
        ApplyTexts();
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
            ShowError(text.BadTime, nameof(Strings.BadTime));
            return;
        }
        if (SleepBox.IsChecked == true && start == end)
        {
            ShowError(text.SameTime, nameof(Strings.SameTime));
            return;
        }

        if (StartupBox.IsChecked != SafeIsStartupEnabled())
        {
            try
            {
                StartupRegistration.SetEnabled(StartupBox.IsChecked == true);
            }
            catch (Exception ex) when (ex is UnauthorizedAccessException or System.Security.SecurityException or IOException)
            {
                ShowError(string.Format(text.StartupFailed, ex.Message), null);
                return;
            }
        }

        var s = manager.Settings;
        s.Language = SelectedLanguage;
        s.Behavior = PetManager.Behaviors[BehaviorBox.SelectedIndex];
        s.Scale = PetManager.Scales[SizeBox.SelectedIndex];
        s.Speed = SpeedSlider.Value;
        s.Topmost = TopmostBox.IsChecked == true;
        s.ShowBubbles = BubblesBox.IsChecked == true;
        s.HideInFullscreen = FullscreenBox.IsChecked == true;
        s.Sleep.Enabled = SleepBox.IsChecked == true;
        s.Sleep.Start = start;
        s.Sleep.End = end;
        s.Sleep.Corner = Corners[CornerBox.SelectedIndex];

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

    void ShowError(string message, string? key)
    {
        errorKey = key;
        ErrorText.Text = message;
        ErrorText.Visibility = Visibility.Visible;
    }
}
