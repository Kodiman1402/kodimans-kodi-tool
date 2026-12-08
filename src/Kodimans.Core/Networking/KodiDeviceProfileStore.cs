using System.Security;
using System.Text.Json;

namespace Kodimans.Core.Networking;

/// <summary>Explicitly named device and endpoint only. No credentials or connection is stored.</summary>
public sealed record KodiDeviceProfile(Guid Id, string Name, string Endpoint)
{
    /// <summary>
    /// Eine Sprachausgabe liest den zugänglichen Namen eines Listeneintrags, den WPF aus
    /// <see cref="object.ToString"/> bildet. Deshalb steht hier nur der Profilname und nicht der
    /// technische Datensatz mit Kennung und Adresse.
    /// </summary>
    public override string ToString() => Name;
}

/// <summary>
/// Bounded local profile storage. Reparse-point checks are best effort and non-atomic;
/// callers must choose an application-owned directory. Concurrent writers are not coordinated.
/// </summary>
public sealed class KodiDeviceProfileStore
{
    public const int MaximumProfiles = 128;
    public const int MaximumBytes = 128 * 1024;
    private readonly string path;

    public KodiDeviceProfileStore(string path)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);
        this.path = Path.GetFullPath(path);
    }

    public async Task<IReadOnlyList<KodiDeviceProfile>> LoadAsync(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        CheckParent(cancellationToken);
        try
        {
            var attr = File.GetAttributes(path);
            if ((attr & (FileAttributes.Directory | FileAttributes.ReparsePoint)) != 0)
                throw new InvalidDataException("Profildatei ist kein direkt lesbarer Eintrag.");
            await using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read,
                4096, FileOptions.Asynchronous | FileOptions.SequentialScan);
            using var buffer = new MemoryStream();
            var chunk = new byte[4096];
            while (true)
            {
                var count = await stream.ReadAsync(chunk.AsMemory(), cancellationToken).ConfigureAwait(false);
                if (count == 0) break;
                if (buffer.Length + count > MaximumBytes) throw new InvalidDataException("Profildatei überschreitet das Größenlimit.");
                buffer.Write(chunk, 0, count);
            }
            using var doc = JsonDocument.Parse(buffer.GetBuffer().AsMemory(0, (int)buffer.Length), new JsonDocumentOptions { MaxDepth = 5 });
            if (!ExactFields(doc.RootElement, "version", "profiles") ||
                !doc.RootElement.TryGetProperty("version", out var version) || version.ValueKind != JsonValueKind.Number || !version.TryGetInt32(out var v) || v != 1 ||
                !doc.RootElement.TryGetProperty("profiles", out var list) || list.ValueKind != JsonValueKind.Array || list.GetArrayLength() > MaximumProfiles)
                throw new InvalidDataException("Profildatei ist ungültig.");
            var result = new List<KodiDeviceProfile>();
            foreach (var item in list.EnumerateArray())
            {
                cancellationToken.ThrowIfCancellationRequested();
                if (!ExactFields(item, "id", "name", "endpoint") ||
                    !item.TryGetProperty("id", out var id) || id.ValueKind != JsonValueKind.String || !id.TryGetGuid(out var guid) ||
                    !item.TryGetProperty("name", out var name) || name.ValueKind != JsonValueKind.String ||
                    !item.TryGetProperty("endpoint", out var endpoint) || endpoint.ValueKind != JsonValueKind.String)
                    throw new InvalidDataException("Profildatei enthält ungültige Einträge.");
                result.Add(new(guid, name.GetString()!, endpoint.GetString()!));
            }
            return Validate(result);
        }
        catch (FileNotFoundException) { return Array.Empty<KodiDeviceProfile>(); }
        catch (JsonException) { throw new InvalidDataException("Profildatei ist kein gültiges JSON."); }
    }

    public async Task SaveAsync(IReadOnlyList<KodiDeviceProfile> profiles, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var checkedProfiles = Validate(profiles);
        CheckParent(cancellationToken);
        try
        {
            var attr = File.GetAttributes(path);
            if ((attr & (FileAttributes.Directory | FileAttributes.ReparsePoint)) != 0)
                throw new InvalidDataException("Profildatei ist kein direkt beschreibbarer Eintrag.");
        }
        catch (FileNotFoundException) { }
        var directory = Path.GetDirectoryName(path)!;
        var temporary = Path.Combine(directory, ".profiles-" + Guid.NewGuid().ToString("N") + ".tmp");
        bool created = false;
        try
        {
            await using (var stream = new FileStream(temporary, FileMode.CreateNew, FileAccess.Write, FileShare.None,
                4096, FileOptions.Asynchronous | FileOptions.WriteThrough))
            {
                created = true;
                await JsonSerializer.SerializeAsync(stream, new { version = 1, profiles = checkedProfiles.Select(p => new { id = p.Id, name = p.Name, endpoint = p.Endpoint }) }, cancellationToken: cancellationToken).ConfigureAwait(false);
                if (stream.Length > MaximumBytes) throw new InvalidDataException("Profildatei überschreitet das Größenlimit.");
                await stream.FlushAsync(cancellationToken).ConfigureAwait(false);
            }
            cancellationToken.ThrowIfCancellationRequested();
            CheckParent(cancellationToken);
            File.Move(temporary, path, overwrite: true);
            created = false;
        }
        finally
        {
            if (created) { try { File.Delete(temporary); } catch (IOException) { } catch (UnauthorizedAccessException) { } catch (SecurityException) { } }
        }
    }

    private static IReadOnlyList<KodiDeviceProfile> Validate(IReadOnlyList<KodiDeviceProfile> profiles)
    {
        ArgumentNullException.ThrowIfNull(profiles);
        if (profiles.Count > MaximumProfiles) throw new InvalidDataException("Zu viele Geräteprofile.");
        var seen = new HashSet<Guid>();
        var copy = new List<KodiDeviceProfile>(profiles.Count);
        foreach (var profile in profiles)
        {
            if (profile is null || profile.Id == Guid.Empty || !seen.Add(profile.Id) ||
                string.IsNullOrWhiteSpace(profile.Name) || profile.Name.Length > 128 || profile.Name.Any(char.IsControl) ||
                !KodiHttpEndpoint.TryCreate(profile.Endpoint, out var endpoint) || endpoint is null)
                throw new InvalidDataException("Geräteprofil ist ungültig oder mehrfach vorhanden.");
            copy.Add(new(profile.Id, profile.Name, endpoint.JsonRpcUri.AbsoluteUri));
        }
        return copy.AsReadOnly();
    }

    private static bool ExactFields(JsonElement element, params string[] names)
    {
        if (element.ValueKind != JsonValueKind.Object) return false;
        var remaining = new HashSet<string>(names, StringComparer.Ordinal);
        foreach (var property in element.EnumerateObject()) if (!remaining.Remove(property.Name)) return false;
        return remaining.Count == 0;
    }

    private void CheckParent(CancellationToken token)
    {
        var directory = Path.GetDirectoryName(path) ?? throw new InvalidDataException("Profilordner fehlt.");
        var components = new Stack<string>();
        for (var item = new DirectoryInfo(directory); item is not null; item = item.Parent) components.Push(item.FullName);
        while (components.TryPop(out var component))
        {
            token.ThrowIfCancellationRequested();
            var attr = File.GetAttributes(component);
            if ((attr & FileAttributes.Directory) == 0 || (attr & FileAttributes.ReparsePoint) != 0)
                throw new InvalidDataException("Profilordner enthält einen Verweis oder ist nicht verfügbar.");
        }
    }
}
