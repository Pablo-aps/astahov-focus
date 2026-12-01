using System.Globalization;
using System.IO;
using System.Media;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;

namespace PolarFocus;

public partial class MainWindow : Window
{
    private readonly SettingsStore store = new(Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "PolarFocus", "settings.json"));
    private readonly DispatcherTimer ticker = new() { Interval = TimeSpan.FromMilliseconds(100) };
    private readonly FocusTimer session;
    private readonly RadioButton[] presets;
    private Settings settings;
    private SettingsWindow? settingsDialog;
    private SoundPlayer? chime;
    private bool compact;
    private bool isBreak;

    private bool IsSessionActive => session.State is TimerState.Running or TimerState.Paused;

    public MainWindow()
    {
        InitializeComponent();
        settings = store.Load();
        // On .NET 8 for Windows this clock is monotonic and includes sleep.
        session = new(() => Environment.TickCount64, settings.Minutes);
        presets = [Preset1, Preset2, Preset3, Preset4];
        ApplyDurations();
        DurationInput.Text = settings.Minutes.ToString(CultureInfo.InvariantCulture);
        MaxHeight = SystemParameters.WorkArea.Height;
        ticker.Tick += (_, _) => Refresh();
        ApplyPin();
        Refresh();
    }

    private void SelectPreset(object sender, RoutedEventArgs e)
    {
        if (((RadioButton)sender).Tag is int minutes && ReadDuration() != minutes)
            DurationInput.Text = minutes.ToString(CultureInfo.InvariantCulture);
    }

    private void DurationChanged(object sender, TextChangedEventArgs e)
    {
        if (session is null)
            return;
        if (ReadDuration() is int minutes)
        {
            isBreak = false;
            session.Reset(minutes);
        }
        Refresh();
    }

    private void SelectDurationText(object sender, KeyboardFocusChangedEventArgs e) => DurationInput.SelectAll();

    private int? ReadDuration() => FocusTimer.ParseDuration(DurationInput.Text);

    private void ToggleTimer(object sender, RoutedEventArgs e)
    {
        switch (session.State)
        {
            case TimerState.Running:
                session.Pause();
                if (session.State == TimerState.Paused)
                    ticker.Stop();
                break;
            case TimerState.Paused:
                session.Resume();
                ticker.Start();
                break;
            default:
                if (ReadDuration() is not int minutes)
                    return;
                var previous = settings;
                settings = settings with { Minutes = minutes };
                BeginSession(minutes, breakSession: false);
                if (previous != settings)
                    SaveSettings();
                return;
        }

        Refresh();
    }

    private void StartBreak(object sender, RoutedEventArgs e)
    {
        if (!IsSessionActive)
            BeginSession(settings.BreakMinutes, breakSession: true);
    }

    private void BeginSession(int minutes, bool breakSession)
    {
        isBreak = breakSession;
        session.Reset(minutes);
        session.Resume();
        ticker.Start();
        Refresh();
    }

    private void ResetTimer(object sender, RoutedEventArgs e)
    {
        if (session.TryComplete())
        {
            Render();
            ShowCompletion();
            return;
        }

        ticker.Stop();
        isBreak = false;
        session.Reset(ReadDuration() ?? settings.Minutes);
        Refresh();
    }

    private void Refresh()
    {
        var completed = session.TryComplete();
        Render();
        if (completed)
            ShowCompletion();
    }

    private void Render()
    {
        var state = session.State;
        var remaining = session.RemainingMilliseconds;
        var seconds = (remaining + 999) / 1000;
        var progress = 100d * (session.TotalMilliseconds - remaining) / session.TotalMilliseconds;
        var active = IsSessionActive;
        var duration = ReadDuration();
        var invalid = !active && duration is null;
        var time = invalid && state == TimerState.Ready ? "—:—" : $"{seconds / 60:00}:{seconds % 60:00}";
        var status = state switch
        {
            TimerState.Running => isBreak ? "Перерыв идёт" : "Фокус идёт",
            TimerState.Paused => isBreak ? "Перерыв на паузе" : "На паузе",
            TimerState.Completed => isBreak ? "Перерыв завершён" : "Сессия завершена",
            _ => "Готов к старту"
        };
        var action = state switch
        {
            TimerState.Running => "Пауза",
            TimerState.Paused => "Продолжить",
            _ => "Начать фокус"
        };

        SessionHeading.Text = isBreak ? "ПЕРЕРЫВ" : "СЕССИЯ ФОКУСА";
        TimerText.Text = MiniTimerText.Text = time;
        StatusText.Text = MiniStatusText.Text = invalid && state == TimerState.Ready ? "Укажите время" : status;
        StatusDot.Opacity = state == TimerState.Paused ? 0.6 : 1;
        Progress.Value = MiniProgress.Value = progress;
        PercentText.Text = $"{(int)progress}%";
        ActionText.Text = action;
        MiniPrimaryButton.ToolTip = action;
        AutomationProperties.SetName(PrimaryButton, action);
        AutomationProperties.SetName(MiniPrimaryButton, action);
        ActionIcon.Data = MiniActionIcon.Data = (Geometry)FindResource(state == TimerState.Running ? "Pause" : "Play");
        DurationPanel.IsEnabled = !active;
        BreakButton.IsEnabled = !active;
        PrimaryButton.IsEnabled = MiniPrimaryButton.IsEnabled = !invalid;
        ResetButton.Visibility = MiniResetButton.Visibility =
            state != TimerState.Ready ? Visibility.Visible : Visibility.Collapsed;
        DurationError.Text = invalid ? "Введите число от 1 до 180 минут." : "";
        DurationOutline.BorderBrush = (Brush)FindResource(invalid ? "Error" : "Line");
        foreach (var preset in presets)
            preset.IsChecked = duration == (int)preset.Tag;
    }

    private void ShowCompletion()
    {
        ticker.Stop();
        if (settings.Sound)
            PlayChime();
        if (!settings.CompletionDialog)
            return;
        if (WindowState == WindowState.Minimized)
            WindowState = WindowState.Normal;

        var dialog = new CompletionWindow(isBreak, session.TotalMilliseconds / 60_000, settings.BreakMinutes)
        {
            Owner = settingsDialog is { IsVisible: true } ? settingsDialog : this
        };
        if (dialog.ShowDialog() == true)
            BeginSession(settings.BreakMinutes, breakSession: true);
    }

    private void TogglePin(object sender, RoutedEventArgs e)
    {
        var pinned = PinButton.IsChecked == true;
        if (settings.Pin == pinned)
            return;

        settings = settings with { Pin = pinned };
        ApplyPin();
        SaveSettings();
    }

    private void ApplyPin()
    {
        Topmost = settings.Pin;
        PinButton.IsChecked = settings.Pin;
    }

    private void OpenSettings(object sender, RoutedEventArgs e)
    {
        settingsDialog = new(settings, PlayChime) { Owner = this, Topmost = Topmost };
        var updated = settingsDialog.ShowDialog() == true ? settingsDialog.Result : null;
        settingsDialog = null;
        if (updated is null || updated == settings)
            return;

        settings = updated;
        ApplyPin();
        ApplyDurations();
        Render();
        if (!settings.Sound)
            chime?.Stop();
        SaveSettings();
    }

    private void ApplyDurations()
    {
        var minutes = settings.PresetMinutes();
        for (var index = 0; index < presets.Length; index++)
        {
            presets[index].Tag = minutes[index];
            presets[index].Content = $"{minutes[index]} мин";
        }
        BreakButton.Content = $"Перерыв · {settings.BreakMinutes} мин";
    }

    private void PlayChime()
    {
        try
        {
            chime ??= new SoundPlayer(Application.GetResourceStream(
                new Uri("Assets/Chime.wav", UriKind.Relative)).Stream);
            chime.Play();
        }
        catch (Exception error) when (error is IOException or InvalidOperationException or TimeoutException)
        {
            SystemSounds.Exclamation.Play();
        }
    }

    private void SaveSettings()
    {
        if (!store.Save(settings))
            MessageBox.Show(this, "Не удалось записать настройки. Изменения действуют до закрытия приложения.",
                "ASTAHOV FOCUS", MessageBoxButton.OK, MessageBoxImage.Warning);
    }

    private void ToggleCompact(object sender, RoutedEventArgs e)
    {
        compact = !compact;
        FullView.Visibility = compact ? Visibility.Collapsed : Visibility.Visible;
        CompactView.Visibility = compact ? Visibility.Visible : Visibility.Collapsed;
        BrandTitle.FontSize = compact ? 16 : 20;

        var right = Left + ActualWidth;
        Width = compact ? 358 : 560;
        Height = compact ? 156 : 640;
        var work = SystemParameters.WorkArea;
        // Keep the new window around its current right edge, including on secondary monitors.
        Left = Math.Max(SystemParameters.VirtualScreenLeft, right - Width);
        Top = Math.Min(Top, work.Bottom - Math.Min(Height, MaxHeight));
        if (compact)
            MiniPrimaryButton.Focus();
        else
            PrimaryButton.Focus();
    }

    private void MinimizeWindow(object sender, RoutedEventArgs e) => WindowState = WindowState.Minimized;

    private void CloseWindow(object sender, RoutedEventArgs e) => Close();

    protected override void OnClosed(EventArgs e)
    {
        ticker.Stop();
        chime?.Stop();
        chime?.Dispose();
        base.OnClosed(e);
    }
}
