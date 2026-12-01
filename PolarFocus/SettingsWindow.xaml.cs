using System.Globalization;
using System.IO;
using System.Security;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace PolarFocus;

public partial class SettingsWindow : Window
{
    private readonly Action preview;
    private readonly Settings initialSettings;
    private readonly TextBox[] presetInputs;
    private readonly bool? initialStartup;

    internal SettingsWindow(Settings settings, Action preview)
    {
        InitializeComponent();
        this.preview = preview;
        initialSettings = settings;
        presetInputs = [PresetInput1, PresetInput2, PresetInput3, PresetInput4];
        var minutes = settings.PresetMinutes();
        for (var index = 0; index < presetInputs.Length; index++)
            presetInputs[index].Text = minutes[index].ToString(CultureInfo.InvariantCulture);
        BreakInput.Text = settings.BreakMinutes.ToString(CultureInfo.InvariantCulture);
        foreach (var input in presetInputs.Append(BreakInput))
            input.TextChanged += (_, _) => Validate(out _, out _);
        PinSwitch.IsChecked = settings.Pin;
        SoundSwitch.IsChecked = settings.Sound;
        CompletionSwitch.IsChecked = settings.CompletionDialog;
        try
        {
            initialStartup = WindowsStartup.IsRegistered();
            StartupCheckBox.IsChecked = initialStartup;
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or SecurityException)
        {
            StartupCheckBox.IsEnabled = false;
            StartupCheckBox.Content = "Автозапуск недоступен";
        }
    }

    internal Settings? Result { get; private set; }

    private bool Validate(out int[] minutes, out int breakMinutes)
    {
        minutes = presetInputs.Select(ValidateField).ToArray();
        breakMinutes = ValidateField(BreakInput);
        var outsideRange = breakMinutes == 0 || minutes.Contains(0);
        var duplicate = !outsideRange && !Settings.AreValidPresets(minutes);
        SaveButton.IsEnabled = !outsideRange && !duplicate;
        DurationError.Text = outsideRange ? "Введите целое число от 1 до 180 в каждом поле."
            : duplicate ? "Для быстрого выбора нужны четыре разные длительности." : "";
        DurationError.Visibility = SaveButton.IsEnabled ? Visibility.Collapsed : Visibility.Visible;
        return SaveButton.IsEnabled;
    }

    private int ValidateField(TextBox input)
    {
        var minutes = FocusTimer.ParseDuration(input.Text);
        input.BorderBrush = (Brush)FindResource(minutes.HasValue ? "Line" : "Error");
        return minutes ?? 0;
    }

    private void PreviewSound(object sender, RoutedEventArgs e) => preview();

    private void Confirm(object sender, RoutedEventArgs e)
    {
        if (!Validate(out var minutes, out var breakMinutes))
            return;

        if (initialStartup is bool wasRegistered && StartupCheckBox.IsChecked is bool requested && requested != wasRegistered)
        {
            try
            {
                WindowsStartup.SetRegistered(requested);
            }
            catch (Exception error) when (error is IOException or UnauthorizedAccessException or SecurityException or InvalidOperationException)
            {
                var message = error is InvalidOperationException ? error.Message : "Windows не удалось изменить настройку автозапуска.";
                MessageBox.Show(this, message, "ASTAHOV FOCUS", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }
        }

        Result = initialSettings with
        {
            Pin = PinSwitch.IsChecked == true,
            Sound = SoundSwitch.IsChecked == true,
            CompletionDialog = CompletionSwitch.IsChecked == true,
            BreakMinutes = breakMinutes,
            Preset1 = minutes[0], Preset2 = minutes[1], Preset3 = minutes[2], Preset4 = minutes[3]
        };
        DialogResult = true;
    }
}
