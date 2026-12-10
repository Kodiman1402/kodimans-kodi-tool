using System.Text;
using Kodimans.Core.Security;

namespace Kodimans.Infrastructure.Cross;

/// <summary>
/// Speichert Zugangsdaten im Klartext in je einer Datei pro Schlüssel.
/// </summary>
/// <remarks>
/// <para>
/// <b>Grenze:</b> Das Geheimnis liegt unverschlüsselt auf der Platte. Geschützt ist es nur
/// durch die Dateirechte (<c>0600</c>, Ordner <c>0700</c>) und damit gegen andere
/// Benutzerkonten desselben Rechners, nicht gegen Schadcode im angemeldeten Konto, nicht
/// gegen Sicherungskopien und nicht gegen ein ausgelesenes Laufwerk. Diese Ablage ist
/// deshalb nur für Systeme ohne Schlüsselbund gedacht und muss ausdrücklich gewählt werden;
/// <see cref="CrossCredentialStoreFactory"/> verlangt dafür <c>allowPlaintext: true</c>.
/// </para>
/// <para>
/// Unter Windows werden keine Unix-Rechte gesetzt; dort gilt die Zugriffssteuerung des
/// Benutzerprofils. Schreibvorgänge laufen über eine temporäre Datei und ein anschließendes
/// Ersetzen, damit kein halber Eintrag entsteht. Reparse-Punkt-Prüfungen sind Best Effort
/// und nicht atomar; parallele Schreiber werden nicht koordiniert.
/// </para>
/// </remarks>
public sealed class PlainFileCredentialStore : ICredentialStore
{
    /// <summary>Dateiendung der Einträge.</summary>
    public const string FileExtension = ".secret";

    /// <summary>Maximale Länge eines Geheimnisses in Zeichen.</summary>
    public const int MaximumSecretLength = 4096;

    /// <summary>Maximale Dateigröße eines Eintrags in Byte.</summary>
    public const int MaximumFileBytes = 16 * 1024;

    private readonly string directory;

    /// <param name="directory">Ablageordner; wird beim ersten Schreiben angelegt.</param>
    public PlainFileCredentialStore(string directory)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(directory);
        this.directory = Path.GetFullPath(directory);
    }

    /// <summary>Vollständiger Pfad des Ablageverzeichnisses.</summary>
    public string DirectoryPath => directory;

    /// <inheritdoc />
    public async Task StoreAsync(string key, string secret, CancellationToken cancellationToken = default)
    {
        CredentialKey.Validate(key);
        ArgumentNullException.ThrowIfNull(secret);
        if (secret.Length == 0)
        {
            throw new ArgumentException("Geheimnis ist leer.", nameof(secret));
        }

        if (secret.Length > MaximumSecretLength)
        {
            throw new ArgumentException("Geheimnis überschreitet das Längenlimit.", nameof(secret));
        }

        cancellationToken.ThrowIfCancellationRequested();
        var target = FilePath(key);
        SecureFileSystem.EnsureDirectory(directory);

        var plaintext = Encoding.UTF8.GetBytes(secret);
        try
        {
            if (plaintext.Length > MaximumFileBytes)
            {
                throw new ArgumentException("Geheimnis überschreitet das Größenlimit.", nameof(secret));
            }

            var temporary = Path.Combine(directory, "." + key + "-" + Guid.NewGuid().ToString("N") + ".tmp");
            var created = false;
            try
            {
                await using (var stream = new FileStream(temporary, FileMode.CreateNew, FileAccess.Write, FileShare.None,
                    4096, FileOptions.Asynchronous | FileOptions.WriteThrough))
                {
                    created = true;
                    SecureFileSystem.RestrictFile(temporary);
                    await stream.WriteAsync(plaintext.AsMemory(), cancellationToken).ConfigureAwait(false);
                    await stream.FlushAsync(cancellationToken).ConfigureAwait(false);
                }

                cancellationToken.ThrowIfCancellationRequested();
                File.Move(temporary, target, overwrite: true);
                created = false;
                SecureFileSystem.RestrictFile(target);
            }
            finally
            {
                if (created)
                {
                    SecureFileSystem.TryDelete(temporary);
                }
            }
        }
        finally
        {
            System.Security.Cryptography.CryptographicOperations.ZeroMemory(plaintext);
        }
    }

    /// <inheritdoc />
    public async Task<string?> RetrieveAsync(string key, CancellationToken cancellationToken = default)
    {
        CredentialKey.Validate(key);
        cancellationToken.ThrowIfCancellationRequested();
        var source = FilePath(key);
        byte[] plaintext;
        try
        {
            await using var stream = new FileStream(source, FileMode.Open, FileAccess.Read, FileShare.Read,
                4096, FileOptions.Asynchronous | FileOptions.SequentialScan);
            if (stream.Length is 0 or > MaximumFileBytes)
            {
                throw new InvalidDataException("Zugangsdateneintrag hat eine unzulässige Größe.");
            }

            plaintext = new byte[(int)stream.Length];
            var offset = 0;
            while (offset < plaintext.Length)
            {
                var count = await stream.ReadAsync(plaintext.AsMemory(offset), cancellationToken).ConfigureAwait(false);
                if (count == 0)
                {
                    throw new InvalidDataException("Zugangsdateneintrag ist unvollständig.");
                }

                offset += count;
            }
        }
        catch (FileNotFoundException)
        {
            return null;
        }
        catch (DirectoryNotFoundException)
        {
            return null;
        }

        try
        {
            if (plaintext.Length > MaximumSecretLength * 4)
            {
                throw new InvalidDataException("Zugangsdateneintrag überschreitet das Längenlimit.");
            }

            return Encoding.UTF8.GetString(plaintext);
        }
        finally
        {
            System.Security.Cryptography.CryptographicOperations.ZeroMemory(plaintext);
        }
    }

    /// <inheritdoc />
    public Task<bool> RemoveAsync(string key, CancellationToken cancellationToken = default)
    {
        CredentialKey.Validate(key);
        cancellationToken.ThrowIfCancellationRequested();
        var target = FilePath(key);
        try
        {
            var attribute = File.GetAttributes(target);
            if ((attribute & FileAttributes.Directory) != 0)
            {
                throw new InvalidDataException("Zugangsdateneintrag ist ein Verzeichnis.");
            }

            File.Delete(target);
            return Task.FromResult(true);
        }
        catch (FileNotFoundException)
        {
            return Task.FromResult(false);
        }
        catch (DirectoryNotFoundException)
        {
            return Task.FromResult(false);
        }
    }

    /// <inheritdoc />
    public Task<IReadOnlyList<string>> ListKeysAsync(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (!Directory.Exists(directory))
        {
            return Task.FromResult<IReadOnlyList<string>>(Array.Empty<string>());
        }

        var keys = new List<string>();
        foreach (var file in Directory.EnumerateFiles(directory, "*" + FileExtension, SearchOption.TopDirectoryOnly))
        {
            cancellationToken.ThrowIfCancellationRequested();
            var name = Path.GetFileNameWithoutExtension(file);
            if (CredentialKey.IsValid(name))
            {
                keys.Add(name);
            }
        }

        keys.Sort(StringComparer.Ordinal);
        return Task.FromResult<IReadOnlyList<string>>(keys.AsReadOnly());
    }

    private string FilePath(string key) => Path.Combine(directory, key + FileExtension);
}
