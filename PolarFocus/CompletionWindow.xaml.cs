using System.Windows;

namespace PolarFocus;

public partial class CompletionWindow : Window
{
    internal CompletionWindow(bool isBreak, long minutes, int breakMinutes)
    {
        InitializeComponent();
        if (isBreak)
        {
            Heading.Text = "Перерыв завершён";
            Title = "Перерыв завершён · ASTAHOV FOCUS";
            BreakAction.Visibility = Visibility.Collapsed;
        }
        Summary.Text = $"Длительность · {minutes} мин";
        BreakAction.Content = $"Перерыв · {breakMinutes} мин";
    }

    private void StartBreak(object sender, RoutedEventArgs e) => DialogResult = true;

    private void Dismiss(object sender, RoutedEventArgs e) => DialogResult = false;
}
