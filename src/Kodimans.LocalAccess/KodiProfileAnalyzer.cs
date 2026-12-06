using System.Security;
using System.Xml;
using System.Xml.Linq;

namespace Kodimans.LocalAccess;

public enum KodiProfileAnalysisState { Available, Partial, Unavailable, Invalid }

/// <summary>Profile names are untrusted metadata. No profile directory or lock information is exposed.</summary>
public sealed record KodiProfileInfo(int Id, string Name);
public sealed record KodiProfileAnalysis(KodiProfileAnalysisState State,
    IReadOnlyList<KodiProfileInfo> Profiles, string Message);

/// <summary>Read-only, bounded inspection of profiles.xml from an explicitly selected user-data directory.</summary>
public sealed class KodiProfileAnalyzer
{
    private const int MaxBytes = 1024 * 1024;
    private const int MaxProfiles = 256;
    private const int MaxNameCharacters = 256;
    private readonly IKodiFileSystem fileSystem;

    public KodiProfileAnalyzer(IKodiFileSystem? fileSystem = null) =>
        this.fileSystem = fileSystem ?? new KodiPhysicalFileSystem();

    public async Task<KodiProfileAnalysis> AnalyzeAsync(string userDataDirectory,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (string.IsNullOrWhiteSpace(userDataDirectory))
            return Result(KodiProfileAnalysisState.Unavailable, "Benutzerdatenverzeichnis nicht angegeben.");

        try
        {
            var filePath = Path.Combine(Path.GetFullPath(userDataDirectory), "profiles.xml");
            // Best-effort reparse check; this is not an atomic path-containment guarantee.
            var ancestors = new Stack<string>();
            for (var directory = new DirectoryInfo(Path.GetDirectoryName(filePath)!); directory is not null; directory = directory.Parent)
                ancestors.Push(directory.FullName);
            while (ancestors.TryPop(out var ancestor))
            {
                cancellationToken.ThrowIfCancellationRequested();
                if ((fileSystem.GetAttributes(ancestor) & FileAttributes.ReparsePoint) != 0)
                    return Result(KodiProfileAnalysisState.Unavailable, "Der Profilpfad enthält einen Verweis und wird nicht ausgewertet.");
            }
            if ((fileSystem.GetAttributes(filePath) & FileAttributes.ReparsePoint) != 0)
                return Result(KodiProfileAnalysisState.Unavailable, "profiles.xml ist ein Verweis und wird nicht ausgewertet.");
            await using var file = fileSystem.OpenRead(filePath);
            using var contents = new MemoryStream();
            var buffer = new byte[8192];
            while (true)
            {
                var read = await file.ReadAsync(buffer.AsMemory(0, buffer.Length), cancellationToken);
                if (read == 0) break;
                if (contents.Length + read > MaxBytes)
                    return Result(KodiProfileAnalysisState.Invalid, "profiles.xml überschreitet das Größenlimit von 1 MiB.");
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
            var document = await XDocument.LoadAsync(reader, LoadOptions.None, cancellationToken);
            cancellationToken.ThrowIfCancellationRequested();
            if (document.Root?.Name != "profiles")
                return Result(KodiProfileAnalysisState.Invalid, "profiles.xml hat kein erwartetes profiles-Wurzelelement.");

            var profiles = new List<KodiProfileInfo>();
            var ids = new HashSet<int>();
            var incomplete = false;
            foreach (var element in document.Root.Elements("profile"))
            {
                cancellationToken.ThrowIfCancellationRequested();
                if (profiles.Count >= MaxProfiles) { incomplete = true; break; }
                var nameElement = element.Element("name");
                var idElement = element.Element("id");
                if (nameElement is null || idElement is null || nameElement.HasElements || idElement.HasElements)
                { incomplete = true; continue; }
                var name = (string?)nameElement;
                var idText = (string?)idElement;
                if (!int.TryParse(idText, System.Globalization.NumberStyles.None,
                        System.Globalization.CultureInfo.InvariantCulture, out var id) || id < 0 ||
                    string.IsNullOrWhiteSpace(name) || name.Length > MaxNameCharacters ||
                    name.Any(char.IsControl) || !ids.Add(id))
                { incomplete = true; continue; }
                profiles.Add(new KodiProfileInfo(id, name));
            }
            if (profiles.Count == 0)
                return Result(KodiProfileAnalysisState.Invalid, "Keine gültigen Profileinträge in profiles.xml gefunden.");
            return new(incomplete ? KodiProfileAnalysisState.Partial : KodiProfileAnalysisState.Available,
                profiles.AsReadOnly(), incomplete
                    ? "Einige Profileinträge waren ungültig oder das Ausgabelimit wurde erreicht."
                    : "Profile aus profiles.xml gelesen; Verzeichnisse und Sperrdaten wurden nicht ausgewertet.");
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested) { throw; }
        catch (Exception ex) when (ex is FileNotFoundException or DirectoryNotFoundException)
        { return Result(KodiProfileAnalysisState.Unavailable, "profiles.xml ist nicht vorhanden."); }
        catch (Exception ex) when (ex is XmlException or InvalidDataException)
        { return Result(KodiProfileAnalysisState.Invalid, "profiles.xml ist ungültig oder enthält nicht erlaubte XML-Inhalte."); }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or SecurityException or ArgumentException or NotSupportedException)
        { return Result(KodiProfileAnalysisState.Unavailable, "profiles.xml konnte nicht gelesen werden."); }
    }

    private static KodiProfileAnalysis Result(KodiProfileAnalysisState state, string message) =>
        new(state, Array.Empty<KodiProfileInfo>(), message);
}
