using System.Text.RegularExpressions;
using System.Xml;

namespace Kodimans.LocalAccess;

public enum AddonInventoryState { Complete, Partial, Unavailable }
public sealed record KodiAddonDependency(string Id, string? MinimumVersion, bool Optional);
public sealed record KodiAddonInfo(string Id, string? Version, IReadOnlyList<KodiAddonDependency> Dependencies, string? Name = null);
public sealed record KodiAddonInventory(AddonInventoryState State, IReadOnlyList<KodiAddonInfo> Addons,
    int Skipped, IReadOnlyList<string> Notices);

/// <summary>
/// Read-only, bounded inspection of immediate add-on directories. Results are file metadata,
/// not proof that Kodi has enabled or loaded the add-on. Reparse-point checks are best effort
/// and cannot prevent a concurrent path replacement between inspection and opening.
/// </summary>
public sealed class KodiAddonInventoryAnalyzer
{
    private const int MaxDirectories = 5000;
    private const int MaxBytes = 256 * 1024;
    private const int MaxDependencies = 512;
    private const int MaxNameLength = 128;
    private static readonly Regex IdPattern = new(@"\A[A-Za-z0-9][A-Za-z0-9._-]{0,255}\z", RegexOptions.CultureInvariant | RegexOptions.NonBacktracking);
    private static readonly Regex VersionPattern = new(@"\A[A-Za-z0-9][A-Za-z0-9.+_~:-]{0,127}\z", RegexOptions.CultureInvariant | RegexOptions.NonBacktracking);

    public Task<KodiAddonInventory> AnalyzeAsync(string addonsDirectory, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(addonsDirectory);
        return Task.Run(() => Analyze(addonsDirectory, cancellationToken), cancellationToken);
    }

    private static KodiAddonInventory Analyze(string directory, CancellationToken token)
    {
        var addons = new List<KodiAddonInfo>();
        var notices = new HashSet<string>(StringComparer.Ordinal);
        var skipped = 0;
        try
        {
            var root = Path.GetFullPath(directory);
            // Check ancestors from the root down before touching a descendant through a known link.
            // The checks remain non-atomic if another process replaces a component concurrently.
            var ancestors = new Stack<string>();
            for (var ancestor = new DirectoryInfo(root); ancestor is not null; ancestor = ancestor.Parent)
                ancestors.Push(ancestor.FullName);
            while (ancestors.TryPop(out var ancestor))
            {
                token.ThrowIfCancellationRequested();
                if ((File.GetAttributes(ancestor) & FileAttributes.ReparsePoint) != 0)
                    return Unavailable("Der Pfad enthält einen Verweis; das Inventar wurde nicht gelesen.");
            }
            var count = 0;
            foreach (var child in Directory.EnumerateDirectories(root, "*", SearchOption.TopDirectoryOnly))
            {
                token.ThrowIfCancellationRequested();
                if (++count > MaxDirectories)
                {
                    notices.Add("Die Höchstzahl der Add-on-Verzeichnisse wurde erreicht; das Inventar ist unvollständig.");
                    skipped++;
                    break;
                }
                try
                {
                    if ((File.GetAttributes(child) & FileAttributes.ReparsePoint) != 0)
                    { skipped++; notices.Add("Verweise wurden ausgelassen."); continue; }
                    var manifest = Path.Combine(child, "addon.xml");
                    FileAttributes manifestAttributes;
                    try { manifestAttributes = File.GetAttributes(manifest); }
                    catch (FileNotFoundException) { skipped++; notices.Add("Verzeichnisse ohne addon.xml wurden nicht eingeordnet."); continue; }
                    catch (DirectoryNotFoundException) { skipped++; notices.Add("Verzeichnisse ohne addon.xml wurden nicht eingeordnet."); continue; }
                    if ((manifestAttributes & (FileAttributes.ReparsePoint | FileAttributes.Directory)) != 0)
                    { skipped++; notices.Add("Verweise wurden ausgelassen."); continue; }
                    var addon = ReadManifest(manifest, token);
                    if (addon is null)
                    { skipped++; notices.Add("Mindestens ein Manifest ist ungültig oder überschreitet eine Grenze."); }
                    else
                    {
                        addons.Add(addon);
                        if (addon.Version is null || addon.Dependencies.Any(x => x.MinimumVersion is null))
                            notices.Add("Mindestens eine Versionsangabe fehlt; Kompatibilität wurde nicht geprüft.");
                    }
                }
                catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or XmlException or ArgumentException or NotSupportedException)
                { skipped++; notices.Add("Mindestens ein Manifest konnte nicht sicher gelesen werden."); }
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException)
        {
            if (addons.Count == 0) return Unavailable("Add-on-Verzeichnis ist nicht verfügbar oder kann nicht gelesen werden.");
            skipped++;
            notices.Add("Das Verzeichnis konnte nicht vollständig gelesen werden.");
        }
        return new(skipped == 0 ? AddonInventoryState.Complete : AddonInventoryState.Partial,
            addons.AsReadOnly(), skipped, notices.ToArray());
    }

    private static KodiAddonInventory Unavailable(string notice) =>
        new(AddonInventoryState.Unavailable, Array.Empty<KodiAddonInfo>(), 0, new[] { notice });

    private static KodiAddonInfo? ReadManifest(string path, CancellationToken token)
    {
        using var source = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
        using var contents = new MemoryStream();
        var buffer = new byte[8192];
        int read;
        while ((read = source.Read(buffer, 0, Math.Min(buffer.Length, MaxBytes + 1 - (int)contents.Length))) > 0)
        {
            token.ThrowIfCancellationRequested();
            contents.Write(buffer, 0, read);
            if (contents.Length > MaxBytes) return null;
        }
        contents.Position = 0;
        var settings = new XmlReaderSettings
        {
            DtdProcessing = DtdProcessing.Prohibit,
            XmlResolver = null,
            MaxCharactersInDocument = MaxBytes,
            MaxCharactersFromEntities = 0,
            IgnoreComments = true
        };
        using var reader = XmlReader.Create(contents, settings);
        string? id = null, version = null, name = null;
        var dependencies = new List<KodiAddonDependency>();
        var rootSeen = false;
        var inRequires = false;
        while (reader.Read())
        {
            token.ThrowIfCancellationRequested();
            if (reader.NodeType == XmlNodeType.EndElement && reader.Depth == 1) inRequires = false;
            if (reader.NodeType != XmlNodeType.Element) continue;
            if (reader.Depth == 0)
            {
                if (rootSeen || reader.LocalName != "addon" || reader.NamespaceURI.Length != 0) return null;
                rootSeen = true;
                id = reader.GetAttribute("id");
                if (id is null || !IdPattern.IsMatch(id)) return null;
                version = reader.GetAttribute("version");
                if (version is not null && !VersionPattern.IsMatch(version)) return null;
                // Display name is optional local metadata; keep it only if bounded and free of control
                // characters so it cannot break the single-line inventory view.
                name = reader.GetAttribute("name");
                if (name is not null && (name.Length > MaxNameLength || name.Any(char.IsControl))) name = null;

            }
            else if (reader.Depth == 1)
            {
                inRequires = reader.LocalName == "requires" && reader.NamespaceURI.Length == 0 && !reader.IsEmptyElement;
            }
            else if (reader.Depth == 2 && inRequires && reader.LocalName == "import" && reader.NamespaceURI.Length == 0)
            {
                if (dependencies.Count >= MaxDependencies) return null;
                var dependencyId = reader.GetAttribute("addon");
                var minimumVersion = reader.GetAttribute("version");
                var optional = reader.GetAttribute("optional");
                if (dependencyId is null || !IdPattern.IsMatch(dependencyId) ||
                    (minimumVersion is not null && !VersionPattern.IsMatch(minimumVersion)) ||
                    (optional is not null && optional != "true" && optional != "false")) return null;
                dependencies.Add(new(dependencyId, minimumVersion, optional == "true"));
            }
        }
        return rootSeen && id is not null ? new(id, version, dependencies.AsReadOnly(), name) : null;
    }
}
