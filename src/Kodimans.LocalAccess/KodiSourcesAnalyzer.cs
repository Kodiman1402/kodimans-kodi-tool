using System.Security;
using System.Xml;

namespace Kodimans.LocalAccess;

public enum KodiSourcesAnalysisState { Available, Partial, Missing, Invalid, Unavailable, TooLarge }

/// <summary>Category is a fixed known Kodi element name, never content from the file.</summary>
public sealed record KodiSourceCategory(string Category, int Count);
public sealed record KodiSourcesAnalysis(KodiSourcesAnalysisState State,
    IReadOnlyList<KodiSourceCategory> Categories, string Message);

/// <summary>Counts direct source elements without returning source names, paths, or credentials.</summary>
public sealed class KodiSourcesAnalyzer
{
    private const int MaxBytes = 4 * 1024 * 1024;
    private static readonly string[] KnownCategories = ["video", "music", "pictures", "programs", "files"];
    private readonly IKodiFileSystem fileSystem;

    public KodiSourcesAnalyzer(IKodiFileSystem? fileSystem = null) =>
        this.fileSystem = fileSystem ?? new KodiPhysicalFileSystem();

    public async Task<KodiSourcesAnalysis> AnalyzeAsync(string userDataDirectory, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (string.IsNullOrWhiteSpace(userDataDirectory))
            return Result(KodiSourcesAnalysisState.Unavailable, "Benutzerdatenverzeichnis nicht angegeben.");
        try
        {
            var directory = Path.GetFullPath(userDataDirectory);
            var filePath = Path.Combine(directory, "sources.xml");
            // Best effort only; checking attributes and opening the file are not atomic.
            var ancestors = new Stack<string>();
            for (var item = new DirectoryInfo(directory); item is not null; item = item.Parent)
                ancestors.Push(item.FullName);
            while (ancestors.TryPop(out var ancestor))
            {
                cancellationToken.ThrowIfCancellationRequested();
                if ((fileSystem.GetAttributes(ancestor) & FileAttributes.ReparsePoint) != 0)
                    return Result(KodiSourcesAnalysisState.Unavailable, "Der Verzeichnispfad enthält einen Verweis; Prüfung ausgelassen.");
            }
            if ((fileSystem.GetAttributes(filePath) & (FileAttributes.Directory | FileAttributes.ReparsePoint)) != 0)
                return Result(KodiSourcesAnalysisState.Unavailable, "sources.xml ist kein regulärer, direkt lesbarer Eintrag.");

            await using var file = fileSystem.OpenRead(filePath);
            using var contents = new MemoryStream();
            var buffer = new byte[8192];
            while (true)
            {
                var read = await file.ReadAsync(buffer.AsMemory(), cancellationToken).ConfigureAwait(false);
                if (read == 0) break;
                if (contents.Length + read > MaxBytes)
                    return Result(KodiSourcesAnalysisState.TooLarge, "sources.xml überschreitet das Prüflimit von 4 MiB.");
                contents.Write(buffer, 0, read);
            }
            contents.Position = 0;
            var settings = new XmlReaderSettings
            {
                Async = true,
                DtdProcessing = DtdProcessing.Prohibit,
                XmlResolver = null,
                MaxCharactersInDocument = MaxBytes,
                MaxCharactersFromEntities = 0,
                IgnoreComments = true,
                IgnoreProcessingInstructions = true
            };
            using var reader = XmlReader.Create(contents, settings);
            var counts = new Dictionary<string, int>(StringComparer.Ordinal);
            string? category = null;
            var rootFound = false;
            var partial = false;
            while (await reader.ReadAsync().ConfigureAwait(false))
            {
                cancellationToken.ThrowIfCancellationRequested();
                if (reader.NodeType == XmlNodeType.Text && reader.Depth <= 2 && !string.IsNullOrWhiteSpace(reader.Value))
                    partial = true;
                if (reader.NodeType != XmlNodeType.Element) continue;
                if (reader.Depth == 0)
                {
                    if (reader.Name != "sources" || reader.NamespaceURI.Length != 0)
                        return Result(KodiSourcesAnalysisState.Invalid, "sources.xml hat kein erwartetes sources-Wurzelelement.");
                    rootFound = true;
                }
                else if (reader.Depth == 1)
                {
                    category = reader.NamespaceURI.Length == 0 && KnownCategories.Contains(reader.Name, StringComparer.Ordinal)
                        ? reader.Name : null;
                    if (category is null) { partial = true; continue; }
                    if (!counts.TryAdd(category, 0)) partial = true;
                }
                else if (reader.Depth == 2 && category is not null && reader.Name == "source" && reader.NamespaceURI.Length == 0)
                    counts[category]++;
                else if (reader.Depth == 2 && category is not null && (reader.Name != "default" || reader.NamespaceURI.Length != 0))
                    partial = true;
            }
            cancellationToken.ThrowIfCancellationRequested();
            if (!rootFound) return Result(KodiSourcesAnalysisState.Invalid, "sources.xml hat kein erwartetes sources-Wurzelelement.");
            var categories = KnownCategories.Where(counts.ContainsKey).Select(name => new KodiSourceCategory(name, counts[name])).ToArray();
            return new(partial ? KodiSourcesAnalysisState.Partial : KodiSourcesAnalysisState.Available,
                Array.AsReadOnly(categories), partial
                    ? "Unbekannte oder mehrfach vorkommende Kategorien: Übersicht möglicherweise unvollständig. Quellen wurden weder validiert noch auf Erreichbarkeit geprüft."
                    : "Gezählt wurden direkte source-Elemente. Quellen wurden weder validiert noch auf Erreichbarkeit geprüft.");
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested) { throw; }
        catch (Exception ex) when (ex is FileNotFoundException or DirectoryNotFoundException)
        { return Result(KodiSourcesAnalysisState.Missing, "sources.xml ist nicht vorhanden."); }
        catch (XmlException)
        { return Result(KodiSourcesAnalysisState.Invalid, "sources.xml ist ungültig oder enthält nicht erlaubte XML-Inhalte."); }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or SecurityException or ArgumentException or NotSupportedException)
        { return Result(KodiSourcesAnalysisState.Unavailable, "sources.xml konnte nicht gelesen werden."); }
    }

    private static KodiSourcesAnalysis Result(KodiSourcesAnalysisState state, string message) =>
        new(state, Array.Empty<KodiSourceCategory>(), message);
}
