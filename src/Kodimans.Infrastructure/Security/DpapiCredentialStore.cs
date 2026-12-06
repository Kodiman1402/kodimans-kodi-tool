using System.Runtime.Versioning;
using System.Security.Cryptography;
using System.Text;
using Kodimans.Core.Security;

namespace Kodimans.Infrastructure.Security;

/// <summary>
/// Speichert Zugangsdaten als DPAPI-Blob (<see cref="DataProtectionScope.CurrentUser"/>)
/// in je einer Datei pro Schlüssel.
/// </summary>
/// <remarks>
/// Auf der Platte liegt ausschließlich der verschlüsselte Blob; das Geheimnis
/// existiert nur entschlüsselt im Arbeitsspeicher und wird nach dem Kopieren
/// überschrieben. Die Bindung an den angemeldeten Benutzer verhindert, dass eine
/// kopierte Datei auf einem anderen Konto oder Rechner gelesen werden kann.
/// Reparse-Punkt-Prüfungen sind Best Effort und nicht atomar; parallele
/// Schreiber werden nicht koordiniert.
/// </remarks>
[SupportedOSPlatform("windows")]
public sealed class DpapiCredentialStore : ICredentialStore
{
    /// <summary>Dateiendung der verschlüsselten Einträge.</summary>
    public const string FileExtension = ".cred";

    /// <summary>Maximale Länge eines Geheimnisses in Zeichen.</summary>
    public const int MaximumSecretLength = 4096;

    /// <summary>Maximale Dateigröße eines Eintrags in Byte.</summary>
    public const int MaximumFileBytes = 64 * 1024;

    private static readonly byte[] s_entropy = Encoding.UTF8.GetBytes("KodimansAllInOne/CredentialStore/v1");

    private readonly string directory;

    public DpapiCredentialStore(string directory)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(directory);
        this.directory = Path.GetFullPath(directory);
    }

    /// <summary>Vollständiger Pfad des Ablageverzeichnisses.</summary>
    public string DirectoryPath => directory;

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
        EnsureDirectory();

        var plaintext = Encoding.UTF8.GetBytes(secret);
        byte[]? ciphertext = null;
        try
        {
            ciphertext = ProtectedData.Protect(plaintext, s_entropy, DataProtectionScope.CurrentUser);
            if (ciphertext.Length > MaximumFileBytes)
            {
                throw new InvalidDataException("Verschlüsselter Eintrag überschreitet das Größenlimit.");
            }

            var temporary = Path.Combine(directory, "." + key + "-" + Guid.NewGuid().ToString("N") + ".tmp");
            var created = false;
            try
            {
                await using (var stream = new FileStream(temporary, FileMode.CreateNew, FileAccess.Write, FileShare.None,
                    4096, FileOptions.Asynchronous | FileOptions.WriteThrough))
                {
                    created = true;
                    await stream.WriteAsync(ciphertext.AsMemory(), cancellationToken).ConfigureAwait(false);
                    await stream.FlushAsync(cancellationToken).ConfigureAwait(false);
                }

                cancellationToken.ThrowIfCancellationRequested();
                CheckParent(cancellationToken);
                File.Move(temporary, target, overwrite: true);
                created = false;
            }
            finally
            {
                if (created)
                {
                    TryDelete(temporary);
                }
            }
        }
        finally
        {
            CryptographicOperations.ZeroMemory(plaintext);
            if (ciphertext is not null)
            {
                CryptographicOperations.ZeroMemory(ciphertext);
            }
        }
    }

    public async Task<string?> RetrieveAsync(string key, CancellationToken cancellationToken = default)
    {
        CredentialKey.Validate(key);
        cancellationToken.ThrowIfCancellationRequested();
        var source = FilePath(key);
        CheckParent(cancellationToken);
        try
        {
            var attribute = File.GetAttributes(source);
            if ((attribute & (FileAttributes.Directory | FileAttributes.ReparsePoint)) != 0)
            {
                throw new InvalidDataException("Zugangsdateneintrag ist kein direkt lesbarer Eintrag.");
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

        byte[] ciphertext;
        await using (var stream = new FileStream(source, FileMode.Open, FileAccess.Read, FileShare.Read,
            4096, FileOptions.Asynchronous | FileOptions.SequentialScan))
        {
            if (stream.Length is 0 or > MaximumFileBytes)
            {
                throw new InvalidDataException("Zugangsdateneintrag hat eine unzulässige Größe.");
            }

            ciphertext = new byte[(int)stream.Length];
            var offset = 0;
            while (offset < ciphertext.Length)
            {
                var count = await stream.ReadAsync(ciphertext.AsMemory(offset), cancellationToken).ConfigureAwait(false);
                if (count == 0)
                {
                    throw new InvalidDataException("Zugangsdateneintrag ist unvollständig.");
                }

                offset += count;
            }
        }

        byte[]? plaintext = null;
        try
        {
            try
            {
                plaintext = ProtectedData.Unprotect(ciphertext, s_entropy, DataProtectionScope.CurrentUser);
            }
            catch (CryptographicException)
            {
                throw new InvalidDataException("Zugangsdateneintrag ist nicht entschlüsselbar.");
            }

            if (plaintext.Length > MaximumSecretLength * 4)
            {
                throw new InvalidDataException("Entschlüsselter Eintrag überschreitet das Längenlimit.");
            }

            return Encoding.UTF8.GetString(plaintext);
        }
        finally
        {
            CryptographicOperations.ZeroMemory(ciphertext);
            if (plaintext is not null)
            {
                CryptographicOperations.ZeroMemory(plaintext);
            }
        }
    }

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

    public Task<IReadOnlyList<string>> ListKeysAsync(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        CheckParent(cancellationToken);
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

    /// <summary>Legt das Ablageverzeichnis an, ohne zuvor Verweise zu durchqueren.</summary>
    private void EnsureDirectory()
    {
        if (Directory.Exists(directory))
        {
            return;
        }

        for (var item = new DirectoryInfo(directory); item is not null; item = item.Parent)
        {
            if (!item.Exists)
            {
                continue;
            }

            var attribute = File.GetAttributes(item.FullName);
            if ((attribute & FileAttributes.Directory) == 0 || (attribute & FileAttributes.ReparsePoint) != 0)
            {
                throw new InvalidDataException("Ablageordner enthält einen Verweis oder ist nicht verfügbar.");
            }

            break;
        }

        Directory.CreateDirectory(directory);
    }

    private void CheckParent(CancellationToken cancellationToken)
    {
        var components = new Stack<string>();
        for (var item = new DirectoryInfo(directory); item is not null; item = item.Parent)
        {
            components.Push(item.FullName);
        }

        while (components.TryPop(out var component))
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (!Directory.Exists(component))
            {
                continue;
            }

            var attribute = File.GetAttributes(component);
            if ((attribute & FileAttributes.Directory) == 0 || (attribute & FileAttributes.ReparsePoint) != 0)
            {
                throw new InvalidDataException("Ablageordner enthält einen Verweis oder ist nicht verfügbar.");
            }
        }
    }

    private static void TryDelete(string path)
    {
        try
        {
            File.Delete(path);
        }
        catch (IOException)
        {
        }
        catch (UnauthorizedAccessException)
        {
        }
        catch (System.Security.SecurityException)
        {
        }
    }
}
