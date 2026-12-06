using System.Security;
using System.Text.Json;
using Kodimans.Core.Domain;
using Kodimans.Core.Security;

namespace Kodimans.Core.Networking;

/// <summary>
/// Bounded local device storage. Persisted are only the connection data entered by
/// the user; a password is never part of the file, only the key of an
/// <see cref="ICredentialStore"/> entry. Version, capabilities and last-seen are
/// runtime results and are deliberately not stored.
/// </summary>
/// <remarks>
/// Reparse-point checks are best effort and non-atomic; callers must choose an
/// application-owned directory. Concurrent writers are not coordinated.
/// </remarks>
public sealed class DeviceStore
{
    public const int MaximumDevices = 128;
    public const int MaximumBytes = 256 * 1024;
    public const int MaximumNameLength = 128;
    public const int MaximumHostLength = 253;

    private static readonly string[] s_requiredFields =
        ["id", "name", "host", "port", "transport", "source"];

    private static readonly string[] s_optionalFields =
        ["userName", "credentialKey"];

    private readonly string path;

    public DeviceStore(string path)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);
        this.path = Path.GetFullPath(path);
    }

    public async Task<IReadOnlyList<KodiDevice>> LoadAsync(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        CheckParent(cancellationToken);
        try
        {
            var attribute = File.GetAttributes(path);
            if ((attribute & (FileAttributes.Directory | FileAttributes.ReparsePoint)) != 0)
            {
                throw new InvalidDataException("Gerätedatei ist kein direkt lesbarer Eintrag.");
            }

            await using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read,
                4096, FileOptions.Asynchronous | FileOptions.SequentialScan);
            using var buffer = new MemoryStream();
            var chunk = new byte[4096];
            while (true)
            {
                var count = await stream.ReadAsync(chunk.AsMemory(), cancellationToken).ConfigureAwait(false);
                if (count == 0)
                {
                    break;
                }

                if (buffer.Length + count > MaximumBytes)
                {
                    throw new InvalidDataException("Gerätedatei überschreitet das Größenlimit.");
                }

                buffer.Write(chunk, 0, count);
            }

            using var document = JsonDocument.Parse(
                buffer.GetBuffer().AsMemory(0, (int)buffer.Length),
                new JsonDocumentOptions { MaxDepth = 6 });
            if (!ExactFields(document.RootElement, ["version", "devices"]) ||
                !document.RootElement.TryGetProperty("version", out var version) ||
                version.ValueKind != JsonValueKind.Number || !version.TryGetInt32(out var versionNumber) || versionNumber != 1 ||
                !document.RootElement.TryGetProperty("devices", out var list) ||
                list.ValueKind != JsonValueKind.Array || list.GetArrayLength() > MaximumDevices)
            {
                throw new InvalidDataException("Gerätedatei ist ungültig.");
            }

            var devices = new List<KodiDevice>(list.GetArrayLength());
            foreach (var item in list.EnumerateArray())
            {
                cancellationToken.ThrowIfCancellationRequested();
                devices.Add(ReadDevice(item));
            }

            return Validate(devices);
        }
        catch (FileNotFoundException)
        {
            return Array.Empty<KodiDevice>();
        }
        catch (DirectoryNotFoundException)
        {
            return Array.Empty<KodiDevice>();
        }
        catch (JsonException)
        {
            throw new InvalidDataException("Gerätedatei ist kein gültiges JSON.");
        }
    }

    public async Task SaveAsync(IReadOnlyList<KodiDevice> devices, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var checkedDevices = Validate(devices);
        CheckParent(cancellationToken);
        try
        {
            var attribute = File.GetAttributes(path);
            if ((attribute & (FileAttributes.Directory | FileAttributes.ReparsePoint)) != 0)
            {
                throw new InvalidDataException("Gerätedatei ist kein direkt beschreibbarer Eintrag.");
            }
        }
        catch (FileNotFoundException)
        {
        }

        var directory = Path.GetDirectoryName(path)!;
        var temporary = Path.Combine(directory, ".devices-" + Guid.NewGuid().ToString("N") + ".tmp");
        var created = false;
        try
        {
            await using (var stream = new FileStream(temporary, FileMode.CreateNew, FileAccess.Write, FileShare.None,
                4096, FileOptions.Asynchronous | FileOptions.WriteThrough))
            {
                created = true;
                var payload = new
                {
                    version = 1,
                    devices = checkedDevices.Select(device => new
                    {
                        id = device.Id,
                        name = device.Name,
                        host = device.Host,
                        port = device.Port,
                        transport = device.Transport == KodiTransport.Https ? "https" : "http",
                        userName = device.UserName,
                        credentialKey = device.CredentialKey,
                        source = device.Source.ToString(),
                    }),
                };
                await JsonSerializer.SerializeAsync(stream, payload, cancellationToken: cancellationToken).ConfigureAwait(false);
                if (stream.Length > MaximumBytes)
                {
                    throw new InvalidDataException("Gerätedatei überschreitet das Größenlimit.");
                }

                await stream.FlushAsync(cancellationToken).ConfigureAwait(false);
            }

            cancellationToken.ThrowIfCancellationRequested();
            CheckParent(cancellationToken);
            File.Move(temporary, path, overwrite: true);
            created = false;
        }
        finally
        {
            if (created)
            {
                try
                {
                    File.Delete(temporary);
                }
                catch (IOException)
                {
                }
                catch (UnauthorizedAccessException)
                {
                }
                catch (SecurityException)
                {
                }
            }
        }
    }

    private static KodiDevice ReadDevice(JsonElement element)
    {
        if (!FieldsMatch(element, s_requiredFields, s_optionalFields) ||
            !element.TryGetProperty("id", out var id) || id.ValueKind != JsonValueKind.String || !id.TryGetGuid(out var guid) ||
            !element.TryGetProperty("name", out var name) || name.ValueKind != JsonValueKind.String ||
            !element.TryGetProperty("host", out var host) || host.ValueKind != JsonValueKind.String ||
            !element.TryGetProperty("port", out var port) || port.ValueKind != JsonValueKind.Number || !port.TryGetInt32(out var portNumber) ||
            !element.TryGetProperty("transport", out var transport) || transport.ValueKind != JsonValueKind.String ||
            !element.TryGetProperty("source", out var source) || source.ValueKind != JsonValueKind.String)
        {
            throw new InvalidDataException("Gerätedatei enthält ungültige Einträge.");
        }

        var kind = transport.GetString() switch
        {
            "http" => KodiTransport.Http,
            "https" => KodiTransport.Https,
            _ => throw new InvalidDataException("Gerätedatei enthält einen unbekannten Transport."),
        };

        if (!Enum.TryParse<DeviceSource>(source.GetString(), ignoreCase: false, out var origin))
        {
            throw new InvalidDataException("Gerätedatei enthält eine unbekannte Herkunft.");
        }

        return new KodiDevice
        {
            Id = guid,
            Name = name.GetString()!,
            Host = host.GetString()!,
            Port = portNumber,
            Transport = kind,
            Source = origin,
            UserName = element.TryGetProperty("userName", out var userName) && userName.ValueKind == JsonValueKind.String
                ? userName.GetString()
                : null,
            CredentialKey = element.TryGetProperty("credentialKey", out var credentialKey) && credentialKey.ValueKind == JsonValueKind.String
                ? credentialKey.GetString()
                : null,
        };
    }

    private static IReadOnlyList<KodiDevice> Validate(IReadOnlyList<KodiDevice> devices)
    {
        ArgumentNullException.ThrowIfNull(devices);
        if (devices.Count > MaximumDevices)
        {
            throw new InvalidDataException("Zu viele Geräte.");
        }

        var seenIds = new HashSet<Guid>();
        var seenEndpoints = new HashSet<string>(StringComparer.Ordinal);
        var copy = new List<KodiDevice>(devices.Count);
        foreach (var device in devices)
        {
            if (device is null || device.Id == Guid.Empty || !seenIds.Add(device.Id))
            {
                throw new InvalidDataException("Gerät ist ungültig oder mehrfach vorhanden.");
            }

            var name = device.Name?.Trim();
            if (string.IsNullOrEmpty(name) || name.Length > MaximumNameLength || name.Any(char.IsControl))
            {
                throw new InvalidDataException("Gerätename ist ungültig.");
            }

            if (!Enum.IsDefined(device.Transport) || !Enum.IsDefined(device.Source))
            {
                throw new InvalidDataException("Gerät enthält einen unbekannten Transport oder eine unbekannte Herkunft.");
            }

            var (host, port) = NormalizeEndpoint(device.Host, device.Port);
            if (!seenEndpoints.Add($"{device.Transport}:{host}:{port}"))
            {
                throw new InvalidDataException("Gerät ist mit identischem Endpunkt mehrfach vorhanden.");
            }

            var userName = string.IsNullOrWhiteSpace(device.UserName) ? null : device.UserName.Trim();
            if (userName is not null && (userName.Length > MaximumNameLength || userName.Any(char.IsControl)))
            {
                throw new InvalidDataException("Benutzername ist ungültig.");
            }

            var credentialKey = string.IsNullOrWhiteSpace(device.CredentialKey) ? null : device.CredentialKey.Trim();
            if (credentialKey is not null && !CredentialKey.IsValid(credentialKey))
            {
                throw new InvalidDataException("Verweis auf Zugangsdaten ist ungültig.");
            }

            copy.Add(device with
            {
                Name = name,
                Host = host,
                Port = port,
                UserName = userName,
                CredentialKey = credentialKey,
            });
        }

        return copy.AsReadOnly();
    }

    private static (string Host, int Port) NormalizeEndpoint(string host, int port)
    {
        if (port is < 1 or > 65535)
        {
            throw new InvalidDataException("Port liegt außerhalb des zulässigen Bereichs.");
        }

        if (string.IsNullOrWhiteSpace(host))
        {
            throw new InvalidDataException("Host fehlt.");
        }

        var trimmed = host.Trim();
        if (trimmed.Length > MaximumHostLength ||
            trimmed.Any(char.IsControl) || trimmed.Any(char.IsWhiteSpace) ||
            trimmed.IndexOfAny(['/', '\\', '@', '?', '#']) >= 0)
        {
            throw new InvalidDataException("Host ist ungültig.");
        }

        try
        {
            var uri = new UriBuilder("http", trimmed, port, "/jsonrpc").Uri;
            if (string.IsNullOrWhiteSpace(uri.Host))
            {
                throw new InvalidDataException("Host ist ungültig.");
            }

            return (uri.Host.ToLowerInvariant(), uri.Port);
        }
        catch (UriFormatException)
        {
            throw new InvalidDataException("Host ist ungültig.");
        }
    }

    private static bool FieldsMatch(JsonElement element, string[] required, string[] optional)
    {
        if (element.ValueKind != JsonValueKind.Object)
        {
            return false;
        }

        var allowed = new HashSet<string>(required, StringComparer.Ordinal);
        allowed.UnionWith(optional);
        var present = new HashSet<string>(StringComparer.Ordinal);
        foreach (var property in element.EnumerateObject())
        {
            if (!allowed.Contains(property.Name) || !present.Add(property.Name))
            {
                return false;
            }
        }

        return required.All(present.Contains);
    }

    private static bool ExactFields(JsonElement element, params string[] names)
    {
        if (element.ValueKind != JsonValueKind.Object)
        {
            return false;
        }

        var remaining = new HashSet<string>(names, StringComparer.Ordinal);
        foreach (var property in element.EnumerateObject())
        {
            if (!remaining.Remove(property.Name))
            {
                return false;
            }
        }

        return remaining.Count == 0;
    }

    private void CheckParent(CancellationToken cancellationToken)
    {
        var directory = Path.GetDirectoryName(path) ?? throw new InvalidDataException("Geräteordner fehlt.");
        var components = new Stack<string>();
        for (var item = new DirectoryInfo(directory); item is not null; item = item.Parent)
        {
            components.Push(item.FullName);
        }

        while (components.TryPop(out var component))
        {
            cancellationToken.ThrowIfCancellationRequested();
            var attribute = File.GetAttributes(component);
            if ((attribute & FileAttributes.Directory) == 0 || (attribute & FileAttributes.ReparsePoint) != 0)
            {
                throw new InvalidDataException("Geräteordner enthält einen Verweis oder ist nicht verfügbar.");
            }
        }
    }
}
