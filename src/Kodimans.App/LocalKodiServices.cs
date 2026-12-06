using Kodimans.LocalAccess;

namespace Kodimans.App;

/// <summary>Read-only detection of Kodi installations.</summary>
public interface ILocalKodiDetector
{
    Task<KodiDetectionResult> DetectAsync(IEnumerable<string>? roots, CancellationToken cancellationToken);
}

/// <summary>Read-only measurement, explicitly requested by the user.</summary>
public interface ILocalKodiSizeAnalyzer
{
    Task<KodiDirectorySizes> AnalyzeAsync(KodiInstallation installation, CancellationToken cancellationToken);
}

public interface ILocalKodiProfileAnalyzer
{
    Task<KodiProfileAnalysis> AnalyzeAsync(string userDataDirectory, CancellationToken cancellationToken);
}

public interface ILocalKodiConfigurationAnalyzer
{
    Task<IReadOnlyList<KodiXmlSyntaxResult>> AnalyzeAsync(string userDataDirectory, CancellationToken cancellationToken);
}

public interface ILocalKodiSourcesAnalyzer
{
    Task<KodiSourcesAnalysis> AnalyzeAsync(string userDataDirectory, CancellationToken cancellationToken);
}

public interface ILocalKodiLogAnalyzer
{
    Task<IReadOnlyList<KodiLogSummary>> AnalyzeAsync(string dataDirectory, CancellationToken cancellationToken);
}

internal sealed class LocalKodiLogAnalyzer(KodiLogAnalyzer analyzer) : ILocalKodiLogAnalyzer
{
    public Task<IReadOnlyList<KodiLogSummary>> AnalyzeAsync(string dataDirectory, CancellationToken cancellationToken) =>
        Task.Run(() => analyzer.AnalyzeAsync(dataDirectory, cancellationToken), cancellationToken);
}

internal sealed class LocalKodiSourcesAnalyzer(KodiSourcesAnalyzer analyzer) : ILocalKodiSourcesAnalyzer
{
    public Task<KodiSourcesAnalysis> AnalyzeAsync(string userDataDirectory, CancellationToken cancellationToken) =>
        Task.Run(() => analyzer.AnalyzeAsync(userDataDirectory, cancellationToken), cancellationToken);
}

public interface ILocalKodiAddonInventoryAnalyzer
{
    Task<KodiAddonInventory> AnalyzeAsync(string directory, CancellationToken cancellationToken);
}

internal sealed class LocalKodiAddonInventoryAnalyzer(KodiAddonInventoryAnalyzer analyzer) : ILocalKodiAddonInventoryAnalyzer
{
    public Task<KodiAddonInventory> AnalyzeAsync(string directory, CancellationToken cancellationToken) =>
        analyzer.AnalyzeAsync(directory, cancellationToken);
}

internal sealed class LocalKodiConfigurationAnalyzer(KodiConfigurationSyntaxAnalyzer analyzer) : ILocalKodiConfigurationAnalyzer
{
    public Task<IReadOnlyList<KodiXmlSyntaxResult>> AnalyzeAsync(string userDataDirectory, CancellationToken cancellationToken) =>
        Task.Run(() => analyzer.AnalyzeAsync(userDataDirectory, cancellationToken), cancellationToken);
}

internal sealed class LocalKodiDetector(KodiInstallationDetector detector) : ILocalKodiDetector
{
    public Task<KodiDetectionResult> DetectAsync(IEnumerable<string>? roots, CancellationToken cancellationToken) =>
        detector.DetectAsync(roots, cancellationToken);
}

internal sealed class LocalKodiSizeAnalyzer(KodiDirectorySizeAnalyzer analyzer) : ILocalKodiSizeAnalyzer
{
    public Task<KodiDirectorySizes> AnalyzeAsync(KodiInstallation installation, CancellationToken cancellationToken) =>
        analyzer.AnalyzeAsync(installation, cancellationToken);
}

internal sealed class LocalKodiProfileAnalyzer(KodiProfileAnalyzer analyzer) : ILocalKodiProfileAnalyzer
{
    public Task<KodiProfileAnalysis> AnalyzeAsync(string userDataDirectory, CancellationToken cancellationToken) =>
        Task.Run(() => analyzer.AnalyzeAsync(userDataDirectory, cancellationToken), cancellationToken);
}
