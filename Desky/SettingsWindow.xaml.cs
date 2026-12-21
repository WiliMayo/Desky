using System.Globalization;
using System.IO;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Media;
using Desky.Pet;

namespace Desky;

/// <summary>Un gato que se añadirá al pulsar Aceptar.</summary>
public sealed class NewPet(string skin)
{
    public string Skin { get; } = skin;
    public string Name { get; set; } = "";
}

/// <summary>Ventana de ajustes. Los cambios se aplican al pulsar Aceptar.</summary>
public partial class SettingsWindow : Window
{
    static readonly Corner[] Corners = [Corner.BottomRight, Corner.BottomLeft, Corner.TopRight, Corner.TopLeft];

    readonly PetManager manager;
    Strings text = Strings.Current;
    string? errorKey;   // para volver a escribir el error si cambia el idioma

    // Cambios en los gatos que se aplican al pulsar Aceptar.
    readonly HashSet<PetWindow> catsToRemove = [];
    readonly List<NewPet> catsToAdd = [];
    readonly Dictionary<PetWindow, string> newNames = [];   // nombres cambiados de los gatos que ya están

    public SettingsWindow(PetManager manager)
    {
        InitializeComponent();
        this.manager = manager;
        var s = manager.Settings;
        manager.Skins.Refresh();   // por si hay pieles propias nuevas
        manager.PetsChanged += OnPetsChanged;
        Closed += (_, _) => manager.PetsChanged -= OnPetsChanged;
        Loaded += (_, _) => FitTabs();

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
        Fill(NewCatSkinBox, manager.Skins.Names.Select(text.SkinName), NewCatSkinBox.SelectedIndex);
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
        SettingsTab.Header = text.SettingsTab;
        CatsTab.Header = text.CatsTab;
        CatsHelpText.Text = text.CatsHelp;
        AddCatButton.Content = text.AddPet;
        ShowPets();
        SkinsTitle.Text = text.SkinsSection;
        SkinsHelpText.Text = text.SkinsHelp;
        OpenSkinsButton.Content = text.OpenSkinsFolder;
        OkButton.Content = text.Ok;
        CancelButton.Content = text.Cancel;
        if (errorKey == nameof(Strings.BadTime)) ShowError(text.BadTime, errorKey);
        else if (errorKey == nameof(Strings.SameTime)) ShowError(text.SameTime, errorKey);
        FitTabs();
    }

    /// <summary>
    /// Las dos pestañas, del alto de la más larga: así la ventana no cambia de tamaño al pasar de una
    /// a otra y nada se queda cortado. La de gatos crece con cada fila, así que se recalcula al cambiar
    /// la lista o el idioma.
    /// </summary>
    void FitTabs()
    {
        if (!IsLoaded || Tabs.SelectedContent is not FrameworkElement shown) return;
        var pages = Tabs.Items.OfType<TabItem>().Select(t => t.Content).OfType<FrameworkElement>().ToList();
        double tallest = 0;
        foreach (var page in pages)
        {
            page.MinHeight = 0;
            page.Measure(new Size(shown.ActualWidth + shown.Margin.Left + shown.Margin.Right, double.PositiveInfinity));
            tallest = Math.Max(tallest, page.DesiredSize.Height - page.Margin.Top - page.Margin.Bottom);
        }
        foreach (var page in pages) page.MinHeight = tallest;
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

    // ===================== Gatos =====================

    /// <summary>Gatos que quedarán al pulsar Aceptar.</summary>
    int CatCount => manager.Pets.Count(p => !catsToRemove.Contains(p)) + catsToAdd.Count;

    /// <summary>Si con los ajustes abiertos se quita o cambia un gato desde el menú, la lista se pone al día.</summary>
    void OnPetsChanged()
    {
        catsToRemove.RemoveWhere(p => !manager.Pets.Contains(p));
        foreach (var gone in newNames.Keys.Where(p => !manager.Pets.Contains(p)).ToList()) newNames.Remove(gone);
        while (catsToAdd.Count > 0 && CatCount > AppSettings.MaxPets) catsToAdd.RemoveAt(catsToAdd.Count - 1);
        ShowPets();
    }

    /// <summary>
    /// Una fila por gato (los actuales y los que se van a añadir): su dibujo, su nombre (se puede
    /// cambiar) y el botón de quitarlo.
    /// </summary>
    void ShowPets(bool focusLast = false)
    {
        CatsPanel.Children.Clear();
        TextBox? last = null;
        int number = 0;
        foreach (var pet in manager.Pets.Where(p => !catsToRemove.Contains(p)))
        {
            var current = pet;
            string name = newNames.TryGetValue(current, out var typed) ? typed : current.Settings.Name ?? "";
            CatsPanel.Children.Add(CatRow(++number, current.Settings.Skin, name,
                rename: n => newNames[current] = n,
                remove: () => { catsToRemove.Add(current); newNames.Remove(current); }, out last));
        }
        foreach (var added in catsToAdd.ToList())
        {
            var current = added;
            CatsPanel.Children.Add(CatRow(++number, current.Skin, current.Name,
                rename: n => current.Name = n,
                remove: () => catsToAdd.Remove(current), out last));
        }
        AddCatButton.IsEnabled = NewCatSkinBox.IsEnabled = CatCount < AppSettings.MaxPets;
        CatsCountText.Text = string.Format(text.CatsCount, CatCount, AppSettings.MaxPets);
        FitTabs();
        if (focusLast && last is not null) Dispatcher.BeginInvoke(() => last.Focus());
    }

    UIElement CatRow(int number, string skin, string name, Action<string> rename, Action remove, out TextBox nameBox)
    {
        var image = new Image
        {
            Source = manager.Skins.Get(skin)["Eko_stand"],
            Width = 32,
            Height = 32,
            Stretch = Stretch.Fill,
            ToolTip = text.SkinName(skin),
            VerticalAlignment = VerticalAlignment.Center,
        };
        RenderOptions.SetBitmapScalingMode(image, BitmapScalingMode.NearestNeighbor);

        nameBox = new TextBox
        {
            Text = name,
            MaxLength = PetSettings.MaxNameLength,
            Width = double.NaN,
            HorizontalContentAlignment = HorizontalAlignment.Left,
            VerticalAlignment = VerticalAlignment.Center,
            Margin = new Thickness(6, 0, 4, 0),
            ToolTip = text.CatName,
        };
        AutomationProperties.SetName(nameBox, $"{text.CatName} {number}");
        var box = nameBox;
        box.TextChanged += (_, _) => rename(box.Text);

        var removeButton = new Button
        {
            Content = "✕",
            FontSize = 10,
            Width = 20,
            Height = 20,
            Padding = new Thickness(0),
            VerticalAlignment = VerticalAlignment.Center,
            ToolTip = text.RemovePet,
            IsEnabled = CatCount > 1,   // siempre queda al menos uno
        };
        AutomationProperties.SetName(removeButton, $"{text.RemovePet} {number}");
        removeButton.Click += (_, _) => { remove(); ShowPets(); };

        var row = new DockPanel { Margin = new Thickness(0, 0, 10, 6) };
        DockPanel.SetDock(image, Dock.Left);
        DockPanel.SetDock(removeButton, Dock.Right);
        row.Children.Add(image);
        row.Children.Add(removeButton);
        row.Children.Add(nameBox);
        return row;
    }

    void AddCat_Click(object sender, RoutedEventArgs e)
    {
        if (CatCount >= AppSettings.MaxPets) return;
        catsToAdd.Add(new NewPet(manager.Skins.Names[Math.Max(0, NewCatSkinBox.SelectedIndex)]));
        ShowPets(focusLast: true);   // para escribirle el nombre enseguida
    }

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

        manager.ChangePets(catsToRemove, catsToAdd, newNames);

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
