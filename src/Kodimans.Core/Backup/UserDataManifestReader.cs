using System.IO.Compression;
using System.Text.Json;

namespace Kodimans.Core.Backup;

/// <summary>
/// Interner, strikter Leser des userdata-Manifests. Liest ausschließlich den vom Aufrufer
/// ausgewählten kanonischen Eintrag mit fester Obergrenze und ohne Extraktion. Exakt
/// <c>FormatVersion</c> und <c>Entries</c> sind erlaubt; jeder Eintrag benötigt genau
/// <c>Path</c>, <c>SizeBytes</c>, <c>Sha256</c> und einen ausdrücklichen UTC-<c>TimestampUtc</c>.
/// </summary>
internal static class UserDataManifestReader
{
    /// <summary>Liefert <c>null</c> bei Überschreitung, Längenabweichung oder ungültigem Inhalt; Abbruch wird weitergereicht.</summary>
    internal static async Task<BackupManifest?> TryReadAsync(ZipArchiveEntry entry, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        try
        {
            if (entry.Length < 0 || entry.Length > UserDataBackupVerifier.MaximumManifestBytes) return null;
            byte[] bytes;
            await using (var source = entry.Open())
            using (var buffer = new MemoryStream())
            {
                var scratch = new byte[8192];
                while (true)
                {
                    var count = await source.ReadAsync(scratch.AsMemory(), cancellationToken).ConfigureAwait(false);
                    if (count == 0) break;
                    if (buffer.Length + count > UserDataBackupVerifier.MaximumManifestBytes) return null;
                    buffer.Write(scratch, 0, count);
                }
                // Eine Längenabweichung deutet auf einen beschädigten Manifesteintrag hin.
                if (buffer.Length != entry.Length) return null;
                bytes = buffer.ToArray();
            }

            using var document = JsonDocument.Parse(bytes, new JsonDocumentOptions { MaxDepth = 8 });
            return TryReadManifest(document.RootElement, out var manifest) ? manifest : null;
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested) { throw; }
        catch (Exception exception) when (exception is InvalidDataException or JsonException or FormatException or
            NotSupportedException or IOException or ArgumentException or InvalidOperationException or OverflowException)
        {
            return null;
        }
    }

    private static bool TryReadManifest(JsonElement root, out BackupManifest? manifest)
    {
        manifest = null;
        if (!ReadFields(root, ["FormatVersion", "Entries"], out var rootFields) ||
            !rootFields["FormatVersion"].TryGetInt32(out int version) ||
            rootFields["Entries"].ValueKind != JsonValueKind.Array ||
            rootFields["Entries"].GetArrayLength() is < 1 or > BackupManifestValidator.MaximumEntries) return false;
        var entries = new List<BackupManifestEntry>();
        foreach (var value in rootFields["Entries"].EnumerateArray())
        {
            if (!ReadFields(value, ["Path", "SizeBytes", "Sha256", "TimestampUtc"], out var fields) ||
                fields["Path"].ValueKind != JsonValueKind.String || fields["Sha256"].ValueKind != JsonValueKind.String ||
                !fields["SizeBytes"].TryGetInt64(out long size) ||
                !TryReadUtcTimestamp(fields["TimestampUtc"], out var timestamp)) return false;
            entries.Add(new(fields["Path"].GetString()!, size, fields["Sha256"].GetString()!, timestamp));
        }
        manifest = new(version, entries.AsReadOnly());
        return true;
    }

    /// <summary>Ein Backup-Zeitstempel muss ein ausdrücklicher UTC-Zeitpunkt sein; lokale Abweichungen werden verworfen.</summary>
    private static bool TryReadUtcTimestamp(JsonElement element, out DateTimeOffset timestamp)
    {
        timestamp = default;
        if (element.ValueKind != JsonValueKind.String) return false;
        var text = element.GetString();
        if (text is null || !(text.EndsWith('Z') || text.EndsWith("+00:00", StringComparison.Ordinal))) return false;
        return element.TryGetDateTimeOffset(out timestamp) && timestamp.Offset == TimeSpan.Zero;
    }

    private static bool ReadFields(JsonElement value, string[] allowed, out Dictionary<string, JsonElement> fields)
    {
        fields = new(StringComparer.Ordinal);
        if (value.ValueKind != JsonValueKind.Object) return false;
        foreach (var property in value.EnumerateObject())
            if (!allowed.Contains(property.Name, StringComparer.Ordinal) || !fields.TryAdd(property.Name, property.Value)) return false;
        return fields.Count == allowed.Length;
    }
}
