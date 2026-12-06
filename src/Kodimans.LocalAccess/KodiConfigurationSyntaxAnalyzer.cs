using System.Security;
using System.Xml;

namespace Kodimans.LocalAccess;

public enum KodiXmlSyntaxState { Valid, Invalid, Missing, Unavailable, TooLarge }

/// <summary>Syntax only; a valid XML document is not necessarily a valid Kodi configuration.</summary>
public sealed record KodiXmlSyntaxResult(string FileName, KodiXmlSyntaxState State, string Message);

/// <summary>Explicit, read-only inspection. Returned messages never contain source XML or parser exceptions.</summary>
public sealed class KodiConfigurationSyntaxAnalyzer
{
    private const int MaxBytes = 4 * 1024 * 1024;
    private static readonly string[] FileNames =
        ["guisettings.xml", "advancedsettings.xml", "sources.xml", "profiles.xml", "passwords.xml", "favourites.xml"];
    private readonly IKodiFileSystem fileSystem;

    public KodiConfigurationSyntaxAnalyzer(IKodiFileSystem? fileSystem = null) =>
        this.fileSystem = fileSystem ?? new KodiPhysicalFileSystem();

    /// <summary>Checks only the known filenames directly within the supplied userdata directory.</summary>
    public async Task<IReadOnlyList<KodiXmlSyntaxResult>> AnalyzeAsync(string userDataDirectory,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var results = new List<KodiXmlSyntaxResult>(FileNames.Length);
        if (string.IsNullOrWhiteSpace(userDataDirectory))
        {
            foreach (var name in FileNames)
                results.Add(new(name, KodiXmlSyntaxState.Unavailable, "Benutzerdatenverzeichnis nicht angegeben."));
            return results.AsReadOnly();
        }

        string directory;
        try { directory = Path.GetFullPath(userDataDirectory); }
        catch (Exception ex) when (ex is ArgumentException or NotSupportedException or IOException)
        {
            foreach (var name in FileNames)
                results.Add(new(name, KodiXmlSyntaxState.Unavailable, "Benutzerdatenverzeichnis ist ungültig."));
            return results.AsReadOnly();
        }

        foreach (var name in FileNames)
        {
            cancellationToken.ThrowIfCancellationRequested();
            results.Add(await InspectAsync(directory, name, cancellationToken).ConfigureAwait(false));
        }
        return results.AsReadOnly();
    }

    private async Task<KodiXmlSyntaxResult> InspectAsync(string directory, string name, CancellationToken token)
    {
        try
        {
            var path = Path.Combine(directory, name);
            // A best-effort check only: path attributes and opening are not atomic.
            var ancestors = new Stack<string>();
            for (var ancestor = new DirectoryInfo(directory); ancestor is not null; ancestor = ancestor.Parent)
                ancestors.Push(ancestor.FullName);
            while (ancestors.TryPop(out var ancestorPath))
            {
                token.ThrowIfCancellationRequested();
                if ((fileSystem.GetAttributes(ancestorPath) & FileAttributes.ReparsePoint) != 0)
                    return new(name, KodiXmlSyntaxState.Unavailable, "Der Verzeichnispfad enthält einen Verweis; Prüfung ausgelassen.");
            }
            var attributes = fileSystem.GetAttributes(path);
            if ((attributes & (FileAttributes.Directory | FileAttributes.ReparsePoint)) != 0)
                return new(name, KodiXmlSyntaxState.Unavailable, "Datei ist kein regulärer, direkt lesbarer Eintrag.");
            await using var file = fileSystem.OpenRead(path);
            using var contents = new MemoryStream();
            var buffer = new byte[8192];
            while (true)
            {
                var read = await file.ReadAsync(buffer.AsMemory(), token).ConfigureAwait(false);
                if (read == 0) break;
                if (contents.Length + read > MaxBytes)
                    return new(name, KodiXmlSyntaxState.TooLarge, "Datei überschreitet das Prüflimit von 4 MiB.");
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
            while (await reader.ReadAsync().ConfigureAwait(false)) token.ThrowIfCancellationRequested();
            token.ThrowIfCancellationRequested();
            return new(name, KodiXmlSyntaxState.Valid, "XML-Syntax gültig; Kodi-Inhalt und Bedeutung wurden nicht geprüft.");
        }
        catch (OperationCanceledException) when (token.IsCancellationRequested) { throw; }
        catch (Exception ex) when (ex is FileNotFoundException or DirectoryNotFoundException)
        { return new(name, KodiXmlSyntaxState.Missing, "Datei nicht vorhanden."); }
        catch (XmlException)
        { return new(name, KodiXmlSyntaxState.Invalid, "XML ist ungültig oder enthält nicht erlaubte DTD-Inhalte."); }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or SecurityException or ArgumentException or NotSupportedException)
        { return new(name, KodiXmlSyntaxState.Unavailable, "Datei konnte nicht geprüft werden."); }
    }
}
