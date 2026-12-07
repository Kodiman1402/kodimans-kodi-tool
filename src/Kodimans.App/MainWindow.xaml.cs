using System.IO;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;

namespace Kodimans.App;

public partial class MainWindow : Window
{
    private readonly ShellViewModel _viewModel;
    private readonly IThemeSettings _themeSettings;
    private readonly CancellationTokenSource _windowCancellation = new();
    private AppTheme _theme = AppTheme.Dark;

    internal MainWindow(ShellViewModel viewModel, IThemeSettings themeSettings)
    {
        _viewModel = viewModel ?? throw new ArgumentNullException(nameof(viewModel));
        _themeSettings = themeSettings ?? throw new ArgumentNullException(nameof(themeSettings));
        InitializeComponent();
        DataContext = _viewModel;
        ThemeButton.IsEnabled = false;
        Loaded += OnLoaded;
    }

    private async void OnLoaded(object sender, RoutedEventArgs e)
    {
        Loaded -= OnLoaded;
        try
        {
            _theme = await _themeSettings.LoadAsync(_windowCancellation.Token);
            SetTheme(_theme);
        }
        catch (OperationCanceledException) when (_windowCancellation.IsCancellationRequested) { return; }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException or InvalidDataException or ArgumentException or NotSupportedException)
        {
            SetTheme(AppTheme.Dark);
            ThemeStatus.Text = "Einstellungen konnten nicht gelesen werden; dunkles Design ist aktiv.";
        }
        finally
        {
            if (!_windowCancellation.IsCancellationRequested) ThemeButton.IsEnabled = true;
        }
    }

    private async void ToggleTheme_Click(object sender, RoutedEventArgs e)
    {
        ThemeButton.IsEnabled = false;
        var selected = _theme == AppTheme.Dark ? AppTheme.Light : AppTheme.Dark;
        SetTheme(selected);
        ThemeStatus.Text = "Darstellung wird gespeichert …";
        try
        {
            await _themeSettings.SaveAsync(selected, _windowCancellation.Token);
            ThemeStatus.Text = "Darstellung gespeichert.";
        }
        catch (OperationCanceledException) when (_windowCancellation.IsCancellationRequested) { }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException)
        {
            ThemeStatus.Text = "Darstellung aktiv, konnte aber nicht gespeichert werden.";
        }
        finally
        {
            if (!_windowCancellation.IsCancellationRequested) ThemeButton.IsEnabled = true;
        }
    }

    private void SetTheme(AppTheme theme)
    {
        _theme = theme;
        ThemeSettings.Apply(Resources, theme);
        ThemeButton.Content = theme == AppTheme.Dark ? "Heller Modus" : "Dunkler Modus";
    }

    private void OnScanResultsChanged(object sender, TextChangedEventArgs e)
    {
        // Neues Analyseergebnis oben anzeigen, damit der jeweilige Befund sofort sichtbar ist
        // und nicht der immer gleiche Anfang der Prüfbasis erscheint.
        if (sender is TextBox box) box.ScrollToHome();
    }

    protected override void OnClosed(EventArgs e)
    {
        _windowCancellation.Cancel();
        _viewModel.CancelScan();
        _viewModel.Network.ShutdownSession();

        base.OnClosed(e);
    }
}
