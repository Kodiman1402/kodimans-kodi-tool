using System.IO;
using System.Text.Json;
using System.Windows;
using System.Windows.Media;

namespace Kodimans.App;

internal enum AppTheme { Dark, Light }

internal interface IThemeSettings
{
    Task<AppTheme> LoadAsync(CancellationToken cancellationToken = default);
    Task SaveAsync(AppTheme theme, CancellationToken cancellationToken = default);
}

/// <summary>Theme preference is local to this application and never stored in Kodi.</summary>
internal sealed class ThemeSettings : IThemeSettings
{
    private const int MaxSettingsBytes = 4096;
    private readonly string _settingsPath;

    public ThemeSettings(string? settingsPath = null)
    {
        _settingsPath = settingsPath ?? Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "Kodimans All In One Tool", "settings.json");
    }

    public async Task<AppTheme> LoadAsync(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (!File.Exists(_settingsPath)) return AppTheme.Dark;
        await using var stream = new FileStream(_settingsPath, FileMode.Open, FileAccess.Read, FileShare.Read,
            4096, FileOptions.Asynchronous | FileOptions.SequentialScan);
        if (stream.Length > MaxSettingsBytes) throw new InvalidDataException("Die Einstellungsdatei ist zu groß.");
        using var document = await JsonDocument.ParseAsync(stream, cancellationToken: cancellationToken);
        if (document.RootElement.ValueKind != JsonValueKind.Object ||
            !document.RootElement.TryGetProperty("theme", out var theme) || theme.ValueKind != JsonValueKind.String)
            throw new InvalidDataException("Die Darstellungseinstellung ist ungültig.");
        return theme.GetString() switch
        {
            "dark" => AppTheme.Dark,
            "light" => AppTheme.Light,
            _ => throw new InvalidDataException("Die Darstellungseinstellung ist unbekannt.")
        };
    }

    public async Task SaveAsync(AppTheme theme, CancellationToken cancellationToken = default)
    {
        var directory = Path.GetDirectoryName(_settingsPath) ?? throw new InvalidOperationException("Einstellungsordner fehlt.");
        Directory.CreateDirectory(directory);
        var temporary = Path.Combine(directory, $".settings-{Guid.NewGuid():N}.tmp");
        try
        {
            await using (var stream = new FileStream(temporary, FileMode.CreateNew, FileAccess.Write, FileShare.None,
                4096, FileOptions.Asynchronous | FileOptions.WriteThrough))
            {
                await JsonSerializer.SerializeAsync(stream, new { theme = theme == AppTheme.Light ? "light" : "dark" },
                    cancellationToken: cancellationToken);
                await stream.FlushAsync(cancellationToken);
            }
            cancellationToken.ThrowIfCancellationRequested();
            File.Move(temporary, _settingsPath, overwrite: true);
        }
        finally
        {
            try { File.Delete(temporary); }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
        }
    }

    public static void Apply(ResourceDictionary resources, AppTheme theme)
    {
        var colors = theme == AppTheme.Dark
            ? new[] { "#101722", "#E9F0F6", "#172334", "#243247", "#AAB9C9", "#54D9C1", "#1D2B3C", "#C6D3DF", "#465970" }
            : new[] { "#F4F7FA", "#172435", "#E1E9F1", "#CCD9E7", "#354B60", "#006B5F", "#FFFFFF", "#354B60", "#65798C" };
        var keys = new[] { "PageBrush", "TextBrush", "SidebarBrush", "ButtonBrush", "MutedBrush", "AccentBrush", "CardBrush", "DetailBrush", "BorderBrush" };
        for (var i = 0; i < keys.Length; i++)
        {
            var brush = new SolidColorBrush((Color)ColorConverter.ConvertFromString(colors[i]));
            brush.Freeze();
            resources[keys[i]] = brush;
        }
    }
}
